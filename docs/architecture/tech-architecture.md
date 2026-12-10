# Technical Architecture

> The systems backbone. How the game boots, how services talk, how content is data-driven,
> how the world stays deterministic enough to save reliably, and how it stays fast on the desktop
> baseline (ADR 0005) while staying portable to mobile later. §1, §2, §7 and §9 were corrected to
> the shipped reality on 2026-09-01 (lead-architect review).
> Companion docs: `architecture/project-structure.md`, `architecture/data-model.md`, the ADRs.

## 1. Guiding principles

1. **Data-driven content.** Fish, boats, regions, NPCs, recipes are *data* (ScriptableObjects),
   not code. Agents add content in parallel by adding assets. (`adr/0003`)
2. **Deterministic simulation.** Time, tide, weather, and the market are computed
   deterministically from `(seed, gameTime, fewStateValues)`. This means most of the world does
   **not** need saving — it can be *recomputed*. Saves stay small and robust. (P1 also benefits:
   the sea behaves lawfully, so players can learn it.)
3. **Decoupled modules talking through Core.** Feature modules never reach into each other; they
   communicate via Core interfaces and an EventBus. (`project-structure.md` §5)
4. **Composition over inheritance.** Boats, NPCs, and facilities are assembled from small
   components configured by data, not deep class trees.
5. **PC-first budgets, mobile-portable.** The target is 60 fps on a typical desktop/laptop GPU
   (ADR 0005); the discipline that keeps the later mobile port cheap stays — tight draw calls,
   pooled objects, texture-memory care, simulation throttled by distance/visibility.
6. **One perspective, one input abstraction.** Intent-based input so KB/mouse + gamepad today
   map to touch later without rewrites. (`design/ux-and-mobile-controls.md`)

## 2. Boot & lifetime

```
<start scene>.unity — StPeters.unity is build index 0 (the game opens there); Greybox is the M0 cove
   └─ the PERSISTENT CORE, baked into every start scene by PersistentCoreBuilder (App/Editor),
      each piece tagged PersistentObject → DontDestroyOnLoad, so no start scene can diverge:
        ├─ services root: GameRoot (the composition root — wires GameServices), GameClock,
        │     EnvironmentService, PlayerWallet, the glanceable HUD
        ├─ the on-foot Player, the dory (moored/disabled at start), the follow camera,
        │     the ControlSwitcher, the travel rig (RegionSceneLoader + RegionTravelCoordinator)
        ├─ GameRoot.Awake wires the services; the save is re-applied in Start (after every scene
        │     object's Awake) through SaveRestore → GameLoaded, the same sequence ShellFlow drives
        │     from the title page
        └─ region scenes (NineMileCreek, WestWater) are loaded ADDITIVELY by travel and receive
              this core; each also carries an inactive DevRegionBootstrap dev core so the owner
              can press Play in a region directly (it activates only when no persistent core exists)
```

There is **no `Bootstrap.unity`** — the June scaffold planned one; the shipped model bakes the core
into the start scene instead (`PersistentCoreBuilder`'s class note records why: #64 left St Peters
with no controllable player when the core lived only in the cove).

Use a lightweight **composition root** (a single installer that constructs services and injects
dependencies). A full DI framework (Zenject/VContainer) is optional — start with a simple manual
installer + a `ServiceLocator` exposed through Core interfaces. `lead-architect` owns this choice
(`adr` candidate).

## 3. Core services (the spine)

**Helm switches (2026-10-07):** `BoatAnchor` answers `IVesselWay` on the physics root and
pushes `IVesselWayListener` when its derived lamp regime changes. Holding uses the existing
`VesselWay.Moored`; stowed or dragging uses `UnderWay`. If a `MooredBoat` also lives on that
root, both providers return the same combined answer: a declared berth or a holding anchor wins.
Rebuilt lamps read that answer immediately; no way state is saved. `DeckIceBox` registers an
`IInteractable` on the player's own deck, at the new `InteractPriority.DeckStorage` rung (-10),
below doors (`Fixture`) and fuel work (`ToolTarget`). Both the box and the fuel tank register with
`Interactables` on enable and relinquish that registration on disable; priority only applies to
registered candidates. The switcher's helm-first ladder is unchanged.
The lid consumes the shared interact verb (ADR 0043); its old L read is removed. The dev I ice
scaffold remains as-is pending the input lane's PR 1; no binding or key is added.

| Service | Responsibility | Notes / determinism |
|---------|----------------|---------------------|
| **EventBus** | Typed, synchronous, main-thread notifications between modules; events are notifications, not transactions. A handler failure is logged once and later handlers and the publisher continue, without rethrowing. A request still needs its own explicit outcome. | Ordered, flattened snapshots preserve delegate removal and reentrancy semantics. Successful Publish allocates zero bus bytes after initialization; subscription changes and fault logging may allocate. Unexpected exception logs fail tests; injected faults require exact `LogAssert.Expect`, never ignored failures. [ADR 0052](../adr/0052-event-handler-isolation.md). |
| **TimeService** | The 24h clock, day/week/season/year, time scale, sleep/wait. `gameTime` is a `double` (in-game seconds). | The master clock everything derives from. |
| **EnvironmentService** | Computes **tide, wind, weather, sea state, visibility** from `(worldSeed, gameTime, region)`. Emits an `EnvironmentSample` per region per tick. | **Deterministic** → not saved, recomputed. (`design/time-tides-weather.md`) |
| **RegionService** | Additive load/unload of region scenes, the `MapGraph`, travel/transit, fog-of-war reveal state. | Reveal state is saved; geometry is authored. |
| **ContentDatabase** | Loads and indexes all ScriptableObject defs; lookup by id. | Read-only at runtime. |
| **EconomyService** | Market supply/demand sim tick, buyers, contracts, business/production/staff simulation. | Market state is **saved** (it's path-dependent). (`design/economy-and-business.md`) |
| **NpcDirector** | Drives NPC routines/schedules against time/tide/weather; tiered simulation (active/nearby/dormant). | Positions recomputed on demand for dormant NPCs. (`design/npcs-and-routines.md`) |
| **InputService** | Translates raw input → **intents** (`MoveIntent`, `ThrottleIntent`, `InteractIntent`, `SetHeadingIntent`). | Platform-swappable. **Landed 2026-09-02 as ADR 0043:** per-mode intent structs in Core (`WalkIntents`, `DeckIntents`, `DriveDemand`; `HelmIntents` in PR 1), one `IControlIntentSource<T>` read per mode per frame, bindings as data in `Data/Input/HiddenHarbours.inputactions`. |
| **SaveService** | Versioned save/load, autosave, app-suspend safety. | See §6. |
| **AudioDirector** | Adaptive ambient/music/SFX driven by region + EnvironmentSample. | (`design/art-and-audio-bible.md`) |

### Authored gull perches (O3 wave 1b)

Core's `IGullPerch` offers a stable id, ground point, screen point and host sort line.
`GullPerches` holds scene-lifetime offers and exclusive reservations in stable id order.
World's `GullPerch` registers on enable and unregisters on disable; it has no per-frame callback.
Art's `GullFlock` claims an offer on its existing decision tick and uses its landing and departure
states, releasing the reservation on departure, timeout, disable or host removal. The modules
reference Core only. Neither offers nor reservations are saved. See
[`wave-1b-placement.md`](../design/st-peters-key-scenes/wave-1b-placement.md) for the placement ruling.

## 4. The Environment → Boat force contract (P1, the signature loop)

`EnvironmentService` produces, each physics tick, a sample the boat physics consumes:

```csharp
public readonly struct EnvironmentSample {
    public readonly Vector2 WindVector;     // direction * strength (m/s)
    public readonly Vector2 CurrentVector;  // tidal current "set" (m/s)
    public readonly float   TideHeight;     // metres relative to chart datum
    public readonly SeaState SeaState;      // Glass … Storm
    public readonly float   Visibility;     // 0..1 (fog)
}
```

The boat reads its local sample and applies forces; this is what makes navigation a *skill*
(`design/boats-and-navigation.md`). Local **water depth = seabedHeight − tideHeight**; when a
boat's **draught > water depth → grounding** (ties tide to boats to regions in one clean number).

### 4.1 Tidal-exposure seam (on-foot walkability shares the grounding rule) — ADR 0009

The **same** water-level rule the boat uses for grounding also answers "is this spot submerged or
exposed at the current tide?" for the **on-foot** player — the falling-tide walkable seabed and the
St Peters tide-gated sandbar (`design/world-and-regions.md` §7, `design/time-tides-weather.md` §3.5).
Two additive Core pieces, both deterministic (recomputed from `(worldSeed, gameTime)`, never saved):

- **`IEnvironmentService.WaterLevelAt(double t)`** — the active region's deterministic water surface
  (m above datum). A **default interface method** returning `TideHeightAt(t)` (additive; existing
  implementers unchanged; overridable when a region offsets its water plane).
- **`Core.TidalExposure`** — pure helper: `WaterDepth(waterLevel, terrainElevation)`,
  `IsExposed(...)`, `IsSubmerged(...)`. The **one shared rule** the **world** (terrain authoring) and
  **gameplay** (walkability sim) both read, so the shoreline they draw and the seabed the player walks
  can never disagree. Built in the next wave; the seam is defined now.
- **`Core.ITidalTerrain` + `GameServices.TidalTerrain`** — the per-position **terrain-elevation source**
  (the "height map") that supplies the `terrainElevation` the helper above and the boat-grounding rule
  need. `ElevationAt(Vector2 worldPos)` returns authored ground height (m above datum, higher = drier),
  deterministic and unsaved. The **world** registers the active region's terrain via the optional,
  scene-scoped `GameServices.TidalTerrain` accessor (same pattern as `ActiveBoat`/`Licenses`); **gameplay**
  and the future **water depth-gradient shader** read it through Core, never referencing World. **Null =
  open water** (everywhere submerged / no walkable ground) — callers null-check rather than throw. Closes
  ADR 0009's "within-region elevation source" open question; world + gameplay can now build in parallel.
- **`GameServices.PlayerTransform`** — the **on-foot player's transform**, the mirror image of
  `TidalTerrain`: **App** registers (the persistent, `DontDestroyOnLoad` player, published by
  `RegionTravelCoordinator` on enable) and **World** reads, so region content can find the person walking
  it without referencing App (rule 4). It exists because a region scene is authored and **saved long
  before the player it will host exists**, and Unity does not serialize references across scenes at all —
  so region content physically *cannot* be wired to the persistent player at build time, and must resolve
  it at runtime. Published **once per core, not per arrival**: the carried player is the same transform
  before, during and after every hop, so there is nothing for an arrival event to re-bind. Optional and
  NOT part of `Ready` (null in EditMode, in a bare art scene, and in a region played directly with no
  persistent core) — consumers null-check, and "nobody published a player" means *carry on*, never a
  throw. **⚠ The getter launders Unity fake-null into a real null**, so a consumer's plain `!= null` is
  correct and a destroyed player can never be handed out as live; that matters because the reference this
  seam replaces is one that gets *destroyed*. `RegionTravelCoordinator.OnDisable` takes it back under the
  "whoever registers, unregisters" law below — guarded on `==` rather than `ReferenceEquals` precisely
  *because* the accessor launders, so `ReferenceEquals` could not recognise its own dead registration.
  First consumer: `World.BuildingInterior`, whose rooms opened only in the start scene before this.
  Pinned by `PlayerTransformRelayTests` + `InteriorTravelPlayTests`.
- **`Core.IFishSchools` + `Core.FishSchool`/`FishMark` + `GameServices.FishSchools`** — the **fish-school**
  seam (ADR 0025 S3): where "there are fish here" is asked and answered. A `FishSchool` is an *area*
  (centre + `RadiusMetres`) at a *depth in metres*, for a *while* (`[Start, End)` game seconds), carrying a
  `MarkCount` and a species-id set. **Gameplay** produces schools and reads `SchoolsAt` to raise the bite
  rate and weight the species roll; **UI** reads `MarksAt` to draw the sonar — one model, two readers, so
  the marks on the glass are literally the object that changes the fishing (the owner's honesty invariant).
  `MarkCount` is that invariant in one field: it is both how many fish the glass draws and the expected
  bite rate. Both calls fill a caller-owned list and allocate nothing (rule 7); depths cross the seam in
  **metres** and the presenter divides by the player's RANGE at paint time, so a normalised depth is never
  stored. Schools are **recomputed, never saved** (rule 5) — no DTO, no save field.
  **⚠ Unlike every other optional service on `GameServices`, this one is NEVER null**: absent a registered
  model it is `EmptyFishSchools`, an honest empty sea. That is deliberate — it is what lets the finder's UI
  and the fish model be built in parallel (the UI host draws an empty sonar with no model in the project,
  and the model swaps in with a single assignment), and it is the right shipped behaviour in a bare art
  scene, in EditMode, and in a region with no fish authored yet. Producers **clear the registration on
  disable** (assign null — the getter turns that back into the empty sea); the getter also checks Unity
  fake-null, so a destroyed MonoBehaviour producer degrades to the empty sea rather than throwing.
  **The producing model** (ADR 0025 S3a, gameplay-side) is `Fishing.FishSchoolModel` over
  `Fishing.FishSchoolMath`: a *pure function* of `(worldSeed, gameTime, place, weather, season)` — the
  world is diced into cells and time into slots, and each `(cell, slot)` is one hashed coin-flip gated by
  **location** (water deep enough), **weather** (sea state) and **date** (season), with everything else
  about the school drawn from the same key. No spawner, no `Update`, no timer, nothing saved. It is
  registered by `FishingController` (so schools exist whether or not any boat has a finder fitted) off the
  **same species array the catch resolver rolls from**, and the fishing path reads the registered seam —
  not its own instance — through `Fishing.SchoolInfluence`, which is what makes the honesty invariant
  structural rather than remembered. Tuning: `GameConfig.FishSchools`.
- **`IEnvironmentService.SeaState01At(double t)`** — the continuous sea state (0 glass .. 1 storm) at an
  **arbitrary** time; the weather twin of `TideHeightAt`, and additive in the same shape (a **default
  interface method** returning `Sample().SeaState01`, overridden by the real `EnvironmentService` with the
  pure `WeatherModel` evaluation). Needed by any consumer reasoning about a *span* rather than this
  instant: the fish-school sim decides a school from the weather at the moment it formed and then lets it
  stand for its whole window — reading "now" instead would make schools blink in and out as the wind
  wandered across a threshold, and the finder would faithfully draw the blinking.
- **`Core.IStandableSurface` + `Core.StandableSurfaces`** — the **standable-structure** seam: things
  BUILT (a wharf deck today; boat decks and washboards in M2) that a person stands *on*, whose standing
  height is their own rather than the seabed's. `TryGetDeckElevation(worldPos, out deck)` answers "am I
  over you, and how high is your deck" in **one** call — a query, not a `Rect` property, so a deck that
  MOVES and ROTATES is a later *implementation* rather than a contract change. Registrants add themselves
  to the static `StandableSurfaces` registry (many at once, so it mirrors `EventBus` rather than the
  single-slot `TidalTerrain` accessor) and relinquish on disable; **an empty registry is bit-identical to
  the pre-seam terrain-vs-water answer**. The whole rule is one substitution — `StandingElevation` picks
  the highest deck over a position, else the ground — feeding the existing `TidalExposure` maths, so
  `StandableSurfaces.OnFootDepth` is the **single composition** the walk gate, the sprint gate, the wade
  bands and the body's waterline all read. ⚠ **On-foot only:** never the water render, the
  boat-cross/grounding depth, the clam-baring or the seabed bake — a pier does not shoal the berth
  beneath it. Added because the St Peters wharf stands over a dredged −1.0 m slip in a tide-gated region,
  so the sim called the ratified disembark point 4.5 m of open sea at high water.
- **`Core.IStillWater` + `Core.StillWaterLevels` + `GameServices.StillWater`** — the **still-water** seam
  (ADR 0046): fresh water that stands ABOVE the tide, where the region-wide tide cannot reach — a pond, a
  brook's fresh reach. `StillLevelAt(worldPos)` answers the still surface in metres above chart datum, or
  `StillWaterLevels.None` (−∞) where there is none; `Map` hands the render the same R16 texture, rectangle
  and range the sim decodes (code 0 = none, on the height map's own scale). The ONE rule is
  `StillWaterLevels.Compose`: **water = max(tide, still)**, written as a comparison so "none" returns the
  tide bit for bit; depth stays `water − standing`, so the wade and swim bands apply to a pond unchanged
  and a built deck over a brook is still dry. `PaintedTidalTerrain` registers its map's still water beside
  the terrain and clears only its own; the accessor is **never null** (`EmptyStillWater.Instance`, the
  `IFishSchools` precedent), and **with no still map every answer is bit-identical to the tide-only
  read** — every region until PR 5 binds St Peters' map. DERIVED from the terrain plan, never painted by
  hand, never saved (rule 5). Readers: the on-foot composition (`StandableSurfaces.OnFootDepth` /
  `OnFootDepthNow`, `TidalWalkability`), and the water shader's fragment depth and the tidal faces
  (through `Art.StillWaterGlobals` and `Art/Shaders/Include/StillWater.hlsl`). ⚠ **Boats, clams, traps, fishing,
  vehicles and the sea's presenters stay on the tide** — ADR 0046 §6.2 gives the reason for each.
- **Villager anglers** (ADR 0053 §10–§11) — `Core.ICharacterFigureBeatStand` (a work clip with a place in
  time: state key, beat start on the figure's clock, optional scrub, held prop; priority driven > beat >
  work, the work gates); `Core.IAnglerStand` + `AnglerLook` (an NPC's `FishingState` read by pull, never
  the player's `FishingStateChanged`); `Core.IAnglerPresentationService` behind the static locator
  `AnglerPresentation.Service` (implemented in Player, which shares the line, splash, surfaced fish and
  fish-in-hand pieces with the player's presenter); `Core.IShoreCatchFacts` + `GameServices.ShoreCatch`
  (what a villager lands, presentation only, never null: `EmptyShoreCatchFacts.Instance`).
  `Core.FishingBeatMath` is the one phase → pose → state-key mapping for the player and every villager;
  `Core.AnglerTimeline` is a pure function of `(worldSeed, npc key hash, slot index, clock)` over an
  authored `AnglerScript`, O(1) at any game time, never saved (rule 5). `Core.FigureKeyHash` is the one
  stable key hash. FLAG lead-architect: new contracts.

### 4.2 Region display-name seam (UI reads names without referencing World) — ADR 0009

**`Core.RegionDisplayNames`** — a tiny static registry mapping a scene name / region id → player-facing
display name ("Coddle Cove", "Nine Mile Creek"). The **world** (owner of `RegionDef`) registers at boot;
the **UI** (Core-only) reads `Resolve(key, fallback)` so the crossing fade card titles correctly
(closes the ui-ux #54 follow-up) without a UI→World reference. Presentation metadata: unsaved, no
determinism concern.

### 4.3 Icon seam (UI shows the sprite for an id without referencing the owning module)

**`Core.IconRegistry`** — the icon twin of `RegionDisplayNames`: a tiny static registry mapping a stable
content **id** (a fish/clam species id, a `gear.*`/`license.*`/`boat.*` id, or a `ui.*` glyph key) →
its **icon sprite**. It exists because the sell screen / catch card / HUD see a `CatchItem` (Core, which
caches only id/name/value so Boats/Economy depend on Core alone) and the UI assembly references only
Core — so the UI cannot reach a `FishSpeciesDef.Sprite` (Fishing) or a gear/boat offer sprite (Economy)
directly. An authored **`Core.IconLibrary`** asset (one `Resources/IconLibrary.asset`, id → sprite rows)
is published into the registry at boot by the self-installing **`Core.IconRegistrar`**
(`RuntimeInitializeOnLoadMethod`, mirroring `SaveService` — no scene/builder wiring). The UI resolves
icons by id via `IconRegistry.Get(id)`; a null result (none registered / EditMode) falls back to the
text-only read (icon is reinforcement, never the only channel — accessibility §8). The fish/clam defs
also carry their own `FishSpeciesDef.Sprite` (assigned) — the library is the single Core-readable place
that *also* gathers the gear/licence/boat/coin/hold icons the UI lane doesn't own a sprite field for.
Presentation metadata: unsaved, no determinism concern.

### 4.4 Fishing-state contract (UI/audio read the rod through Core) — Rod Fishing v2, Wave 1

**`Core.FishingPhase` + `Core.FishingState` + `Core.FishingStateChanged`** — the Fishing module
publishes a read-only snapshot of the live rod interaction on the EventBus each phase transition and
fight tick; UI (the transient rod gauge, later VS-14's HUD) and audio consume it through Core only,
never referencing Fishing. The contract's rules:

- **`FishingPhase` is append-only.** VS-13's members are frozen at ints 0–7 (`Idle, Waiting, Bite,
  Fighting, Tending, Landed, Snapped, NoBite`); Rod Fishing v2 appended 8–12 (`WindBack, Cast,
  Sinking, FightDeep, FightSurface` — design/rod-fishing-v2-brainstorm.md §2–3). Never renumber.
  `Fighting` remains the **legacy single-phase fight** for species without a `RodFightDef` (the
  TrapDef→DeckWorkDef opt-in pattern); v2 species fight `FightDeep → FightSurface`. Consumers group
  "any fight" via `FishingState.IsFightPhase`, not by re-listing phases.
- **`FishingState` grows additively.** The VS-13 fields (`Phase, Tension01, Landing01, FishId,
  DisplayName, Category, WeightKg`) keep their exact semantics. v2 added three diegetic reads —
  `Depth01` (held position in the water column, §2.3), `SlackWindowOpen` (the PULL-now tell, §3),
  `RodBend01` (rod-curvature presentation read, distinct from the `Tension01` danger axis) — via a
  new full constructor; the original 7-arg constructor remains and defaults them neutral. Wave 3
  added `FishOffsetX/Y` (the line's far end, **fight phases only** — a pinned contract), and the
  presenter wave added four presentation reads the rod/line/bobber renderer runs on: `CastCharge01`
  (live wind-back charge / cast-flight progress), `CastAimX/Y` (the cast-path far end outside the
  fight — aim preview, flying line, resting bobber, legacy-fight hook spot) and `RigDepthM` (raw
  metres of line down on the weighted path — paces the count-the-fall sink ripples). Every earlier
  constructor still compiles and defaults the newer reads neutral.
- **Species fight personality is data**: `Fishing.RodFightDef` (Data/RodFights, ids `rodfight.*`,
  append-only) carries the tuning the pure `RodFightMath` (Wave 2) consumes. The fishing fight is
  real-time and RNG-injected — **not** part of the `(worldSeed, gameTime)` determinism contract,
  and never saved.

Guarded by `Assets/Tests/EditMode/FishingV2ContractTests.cs` (frozen ints, additive-struct,
Def invariants).

### 4.4a Load aboard (what a boat carries changes how she handles and sits) — ADR 0068 (Proposed)

**`Core.ILoadAboardSource`** (one read, `LoadAboardKg`) **+ `Core.ILoadAboard`** (`AddSource` / `RemoveSource`): any module puts weight on a boat without Boats knowing what it is; Boats' `BoatLoadAboard` ledger sums it each tick and the helm and hull drawer read the result. Derived, never saved; policy in `GameConfig.BoatLoad`.

### 4.5 The helm's footprint (overlays and the camera keep clear of the helm without referencing UI) — ADR 0050

**`Core.HelmFootprint` + `Core.HelmFootprintArea` + `Core.HelmFootprintChanged`** — one statement of
what the helm's UI covers at the bottom of the screen, in screen pixels (bottom-left origin): nothing,
a full-width band's height, or a card's rect. The helm host (`UI/HelmOverlayHost`) publishes today's
card, its window and title strip included, and says nothing with no helm in her hand, under hide-all
or with the window hidden; H2's band publishes `FullWidthBand(144·k)`. The readers keep clear through
Core only: the dev toast (`Player`), the interact popup and the HUD's nav cluster (`UI`), the quest note
(`World`), each via the shared `LiftToClear` (a band raises the floor; a card lifts only what reaches
it, above it, or beside it first for the nav cluster); and the camera (`App/CameraFollow`), which eases
the boat up by `GameConfig.HelmFootprint.CameraBandShare` of a full-width band (0.5, ruled), in metres
by the framing on screen, added with the look-ahead ahead of the feel, the snap and the clamp, and
never for a card. Change-detected, so a quiet frame is a struct compare. Presentation state: unsaved
(rule 5), nothing published headless, so every reader stands where it did.


### Wave wind history (ADR 0018, Stage A, 2026-10-13)

Core's additive `IWaveWindSource.WaveWindAt(double gameTimeSeconds)` returns a
`WaveWindSample` with wind vector and continuous sea state for any past world time,
including negative times at startup. `EnvironmentService` evaluates the active region's
wind law and dev override through this seam. `WaveMemory` averages fixed world-grid taps
in wavelength bands; `WaveFieldAnimator` bakes travel at the clock without frame history.
The bridge publishes one payload through `SharedWaveField` to both riders and seakeeping;
published trains are sampled at time zero. Before publication consumers evaluate the
same wind memory at the clock. `WaterSurface` uses the short band's wind for decorative
wind and chop. Settings live solely in `GameConfig.WaveField`; nothing is saved. See
ADR 0018's dated amendment for windows, causality, fallback and future-stage boundaries.

Intro-at-sea PR 2 adds two readings of the one clock tick. `IGameClock.TotalSeconds`
is the hour: calendar, tide, wind history, sun, moon, schools and routines. `FlowSeconds`
advances under `IsHeld` while the hour stands; pause stops both and the rate scales both.
Wave memory and swell shape use the hour, phase travel and living presentation use flow.
The readings are equal in ordinary play until a hold, and `SeekTo` equalises them again;
flow and the hold are never saved. Thus a held session's wave travel derives from
`(worldSeed, hour time, flow time)`. A future co-op clock sync must carry both readings
or equalise flow on joining; otherwise peers can see different wave phases.

Stage C composes a bay's `SwellClimateDef` after wind memory through
`GameServices.WithSwell`. World registers each region's climate and glass basins with
`GameServices.RegisterSwellClimate`; Core resolves them by `CurrentRegionId`.
`GameServices.FetchAt` carries wind growth and independent swell shelter in one value.
`WaveFetchSample.ForTrain` selects the system by slot, including in the bore's birth
read. The shader bridge publishes the same ocean bearing and basin data alongside
the unchanged eight-train payload. Swell, tide and wind remain recomputed, never saved.

### Birds belong to places (gulls, 2026-10-15)

The flock no longer gathers around the camera. Each place a bird keeps is a `BirdHauntDef`, one
file per place under `Data/Birds/Haunts/<Region>/`, with ids `birdhaunt.<region>_<place>` and
`birdroost.<region>_<place>`. Where and when sit on the place: region, kind, box, roost, shelter,
working hours, market day, tide, perches and away heading. How many sit in its list of birds, one
`BirdHauntEntry` per species id (only `bird.herring_gull` today). `Resources/BirdHauntLibrary.asset`
lists the places and holds the gull's `GullScheduleTuning`.

`GullSchedule` (pure, no engine) turns a place, the calendar (season, day, hour, market day) and the
sea (storm, visibility, tide) into how many birds it holds, from `(worldSeed, gameTime)` alone.
`GullRoster` gives each bird slot its place (at the haunt, at the roost, commuting or away) and its
spot. A bird left behind is where it was when the view comes back. `GullFlock` (Art) ticks the
roster `ScheduleTicksPerSecond` times a second and binds its pool of `MaxBirdsDrawn` drawn birds (the library's tuning, beside `MaxSchoolGullsInView`)
to the slots nearest the view.

The flock publishes those birds through Core's `IBirdPresence`. `GameServices.BirdPresence` is never
null: it falls back to `EmptyBirdPresence` when no flock is up. Audio's `GullCallPlayer` reads only
that seam (rule 4). It calls for the birds near the view, panned to the bird, quieter with distance,
and more often for feeding birds; its knobs are the director's `GullCallTuning`. The always-on gull
bed is gone. Nothing is saved: the schedule is recomputed from seed and time.

### NPC relationships (owner-directed 2026-11-14, slice 1)

Villagers have ties with each other that the player's actions shape. Core owns the contract:
`IRelationshipService` (reached as `GameServices.Relationships`, never null) answers `Stage(a, b)`,
takes `Record(RelationshipEvent)` and, once a day, `ApplyDay()`, which publishes one
`RelationshipStageChanged` per pair that crossed a stage. Behind it, `RelationshipGraph` is a pure POCO:
symmetric pair strengths seeded from the `RelationshipTieDef`s, moved only by recorded events priced
through the config's rule table (units summed per pair and kind, capped per day, applied kinds in
ascending order), so the same seeds and events give the same graph in any recording order (rule 5,
no dice). The event kinds cover the owner's three examples ahead of the systems that will raise
them: `WorkedTogether` (crew on one boat, M3), `SharedEmployerRestored` (the cannery, M3-30),
`CustomGiven` / `CustomDiverted` (the player's custom with a merchant, as a tie with
`RelationshipGraph.PlayerId`, and the passed-over merchant cooling), plus `Introduced`. **No visible
score, ever**: stages are noticed through talk, routines and opportunities. Slice 1 is in memory only
and nothing records events yet; slice 2 saves `Snapshot()` / `Restore()` and wires `ApplyDay` to
`DayStarted`.

### Character traits (owner-directed 2026-11-14)

A character picks two named traits (`GameConfig.TraitPicksPerCharacter`); each is a `TraitDef`
under `Data/Resources/Traits/` carrying small bonuses on existing seams, with no drawbacks. Core
owns the contract: `ITraitService` (reached as `GameServices.Traits`, never null) answers
`PlayerMultiplier(TraitStat)` for the local player from `SaveData.PlayerTraits`, and
`MultiplierFor(stat, ids)` for any character's list (co-op: each player has their own; only the
acting player's traits apply). `TraitMath` is the pure rule: additives on one stat sum, then
multipliers apply, floored at zero, combined in ordinal id order so the result is the same in every
pick order (rule 5: a fixed number from the save, no roll). With no traits every factor is the
literal 1 and `TraitMath.Apply` returns its input untouched, so a trait-less character is
bit-for-bit the old game. Feature modules read only their own stat: `PlayerWalkController`
(`WalkSpeed`, before the wade bands), `SellService.SellerPriceLevel` (`SellPrice`, shared by the
quote, the till and `Market.NextUnitPrice`, so the screen still shows the coin paid) and
`FishingController` (`BiteWait`, after the sea and school scales, never touching the RNG draw).
The service caches per-stat factors against a copy of the saved id list, so the walk's per-tick
read allocates nothing and a swapped save is picked up without an event. `PlayerTraitsChanged` is
published when the picks change.

### Explicit mesh character moves

`CharacterClipStateMap` in Core maps an explicit `CharacterClip` and carry key to an authored
skin state. Vaults include buckets, tray and pot; ladder, haul and deck work use their own states.
Null means the sprite retains the move. A key also requires a baked skin clip and MeshStates
permission. The player presenter reads `CharacterClipPlayer.Frame` and `HeadingDegrees`, including
quantity-driven seeks; it does not start another animation clock. Normal gait keeps its clock.

`CharacterClipPlayer.OwnsOnlySkinClaim` uses Core's internal `IsoCharacterSprite.SuspensionCount`:
only this clip's sole claim may pass the mesh fence. Fishing or another nested claimant retains
the sprite. These are presentation facts; no save field or simulation state changes. Compass
heading becomes a deck bearing aboard before the existing figure heading dial is applied.

Stern gear seeks its worker at order 90 after hull facing/rock (-110/-120); the rider consumes it
at 100 before choosing the single visible drawer. Its five order-100 peers retain their order.
The cast and fresh-bake lists enable the same 27 states; the cast presenter still refuses claimed
sprites and poses only stance/gait. No shipped cast caller plays these explicit moves yet.

### Region crossings: one world frame (ADR 0057, owner ruling 2026-11-15)

Regions are still separate scenes loaded additively, but each `RegionDef` now carries a `WorldOrigin`,
and the `Resources/WorldMap` asset lists the regions that form one world. The pure Core `WorldFrame`
(published on `GameServices.WorldFrame`) turns that into seams and boundaries. The persistent
`RegionTravelCoordinator` checks the mover (walker on foot, boat aboard) each physics step: past a shared
edge by `GameConfig.RegionCrossingHysteresisMetres` it travels to the neighbour and translates the mover
by `from.WorldOrigin - to.WorldOrigin` (same world point, same heading, same speed); past an edge facing
nothing it holds the mover at the edge. Keyed `RegionPassage` bands stand down in listed regions (the
arrival opening keeps its authored door). A foot crossing never moves the boat: she stays in her region
(`BoatRegionId`) and is hidden until the player returns. Core's `Whereabouts` / `IWorldWhereabouts`
(on `GameServices.Whereabouts`) report where the player and the boat are, for save and sleep. Layout
table and rules: [`world-frame.md`](world-frame.md).

### The player's storage containers (storage with memory, owner 2026-11-17, save v25)

Core `PlayerStorage` is the one list of the containers the player keeps things in (the boat's hold, the
freezer at Ginny's, a rod rack or gear locker at home); a reader in another lane (the gift rows) walks it
without naming a class. Contracts, all additive:

- `IStorageContainer` (`StorageId`, `StoragePriority`): a stable `storage.snake_case` id (`StorageIds`;
  the boat's hold is the fixed `storage.boat_hold`). The id is the container's SAVE KEY, so it is unique:
  registering a second live container under one id logs a warning, and `HomeStoragePlanTests` refuses a
  repeated id in the plan or in any placed scene or prefab.
- `IHold` stays an optional facet with `Register(IHold)` kept: `PlayerStorage.Get(i)` answers only catch
  holds (a rack reads null there), `GetContainer(i)` only named containers, `Find(id)` one by id. A type
  that is both registers through the generic `Register<T>` (one entry).
- **Order is deterministic**: priority (boat hold 10, home freezer 20, fixtures 50, an unnamed hold 100),
  then ordinal id; only exact ties keep listing order. That order is the Give rows' order and the container
  a gift comes from.
- **Lifetime: register on enable, unregister on destroy, never on disable** (the `GameServices.PlayerHold`
  rule: a region hop toggles roots, and a container that left on disable would vanish mid-crossing). A
  null or already-listed container is ignored, unlisting one not listed is a no-op, and one object is one
  entry whichever facet lists or unlists it. A destroyed scene container still counts until it is
  unlisted, but every getter and `Find` read it as null, so a rebuilt container under the same id is
  found (and is not warned about). Priority and id are read once, at listing. Reading is a count and an
  index, allocation-free. Tests: `PlayerStorageOrderTests`, `PlayerStorageCoverageTests`,
  `StoredContainersTests`, `SaveMigrationV25Tests`.
- `IHoldRemove.TryRemoveAt(index)` (on `ShipHold`, `GinnyFreezer`, `CamperFreezer`, `ClamBucket`): the gift take removes the
  one item and touches nothing else; a hold without it is still emptied and refilled.
- **The save is the source of truth.** The contents live in `SaveData.StoredContainers` (and food in v23
  `KitchenStores`) under the container's id; the scene object is a view that binds to its record by id on
  enable (a changed save), on start and on `GameLoaded`, not only on the load edge. A catch hold binds only
  once `GameServices.CatchFactory` exists (a restore without it rebuilds nothing); until then it stays
  unbound and refuses every change, so an empty view can never be written over the saved catch.
  `GameServices.Reset` still clears the list; whatever outlives a Reset registers again.

### Store purchases, special orders and the shopping bag on the save (save v26, schema only)

Save v26 adds the rows for three things the player does that cannot be recomputed: what he took off a
store shelf (`SaveData.StorePurchases`), special orders he has paid for (`SpecialOrders` with
`NextSpecialOrderNumber`, reserved) and his shopping bags (`ShoppingBags`). The rows are plain Core DTOs
(`Core/Save/SaveRowsV26.cs`); **no gameplay code reads or writes them yet**, and each later slice adds
behaviour only, with no further version. The load repair is asset-free and idempotent, and holds one rule
over all three: a load never destroys something the player paid for or owns (a paid order is always kept;
a bag row only sets aside goods that stay counted in `SupplyStock`). Field list and repair rules:
[`data-model.md`](data-model.md), save schema v26. Tests: `SaveMigrationV26Tests`.

### Clothes, rack sales, skills and rod fittings on the save (save v27, ADR 0064, schema only)

Save v27 adds four lists: each player's garments owned and worn (`SaveData.PlayerClothing`), what each
clothing rack has sold (`ClothingRackSales`), each player's skill experience (`PlayerSkills`) and the line and
reel each player has fitted to each rod he changed (`RodFittings`; empty = the rod's own part). Rows are
plain Core DTOs with ids and ints only (`Core/Save/SaveRowsV27.cs`), reached through four stateless,
null-safe helpers (`PlayerClothingRows`, `ClothingRackSaleRows`, `PlayerSkillRows`, `RodFittingRows`); **no gameplay code reads
or writes them yet**. The per-player lists are keyed by a stable player key (`SavePlayerKeys.Local`) from the
start, so co-op adds rows, never a migration of these. Field list and repair rules:
[`data-model.md`](data-model.md), save schema v27. Tests: `SaveMigrationV27Tests`.

### Hulls sort among the scenery (ADR 0059, accepted 2026-11-17)

A boat is an upright world object. Core's pure `HullSorting.OrderAt(waterlinePivotY)` gives her order:
the decor band's Y-sort at her waterline pivot (the boat root, `HullFootprint.Center`, which does not
ride the swell), `SortingBands.HullYieldRungs` (1) behind, the same rule as the mesh vehicles.
`HullSorting.OrderFor(HullFootprint)` reads the pivot off a footprint. Each boat sorts as one object
(step 3): `Boats/BoatSortingGroup` keeps one root `SortingGroup` at `HullSorting.OrderFor(pivot, input)`,
installed by `BoatHullSkinner` on both paths, so everything aboard (hull facets, deck, fittings, the
rider and his rod, containers, lamps) keeps its order inside the group, and `BoatVisualDef.SortingOrder`
is now local to it. A situational rule (the St Peters pier) is an `IHullSortingInput` the group asks,
never a second writer. Things that must reach the world from aboard (mooring line, anchor rode, haul
rope) escape with `HullSorting.EscapeTheBoat` (`sortAtRoot`).

Free effects never take a fixed order in the band's low floor (step 2). Core's `EffectSorting` is the
one table: an anchored effect (spray, splashes, buoys, an emergent shore plant, the NPC catch without a
skipper) sorts at `EffectSorting.OrderAt(effect, anchorY)`, the band's Y-sort at its emission point plus
its rungs; a carried one (the rod line two rungs behind the fisher, the rod splash one over him, an NPC pot boat's
gear at her rail one over her group) at `EffectSorting.OrderOver(effect, carrierOrder)`.
`EffectSortingTests` pins the table and guards the low floor (`DecorFloor` to `DecorFloor + 100`) against
new literals.

### Parked dwellings are facet meshes (ADR 0060, accepted 2026-11-19)

A home that does not move (the camper, the lot shed, later the houses) is the third door onto the facet
renderer, beside hulls and vehicles. The Core contracts live in `Core/Dwellings/`, all additive:

- `DwellingMeshDef` (id `dwelling.snake_case`, one per variant): the render payload (mesh, shell and
  interior ramps under the hull's two slot caps, light, dither, cell, measured azimuth) plus the room:
  `DwellingLevel[]` (rig level id, face tag, lid tag, enclosed, `BuildingInterior` storey, floor outline in
  rig metres), one `DwellingThreshold`, and `DwellingFixtureAnchor[]` (anchor id, verb, optional Def id,
  level, position, reach point, optional footprint). The rig says what a fixture is; the site plan says
  which instance it is and owns its save key.
- `DwellingMeshRules`: pure lookups, `CutFor(levels, levelId)` in the renderer's own `HullMeshDef.Cut`
  (unknown, open or tag-0 levels cut nothing), and `FirstRoomProblem`, the check the def's `IsUsable` and
  the bake's refusals share.
- `IDwellingMeshPresentationService` (`Install`, `AttachPart`, `DetachPart`, `Remove`) and its locator
  `DwellingMeshPresentation.Service`: still pose, no foam, no reflection. The caller sets the heading once
  from the site's ground bearing and sorts the dwelling once at `HullSorting.OrderAt` of its ground pivot;
  the cut is `as IHullCutaway`, driven only by `BuildingInterior`'s inside state.

Nothing here is saved. Tests: `DwellingMeshContractTests`.

## 5. Boat & entity architecture (composition)

**Character clothing interchange (CW-01, 2026-09-13).** Core now defines the version-1
`CharacterClothingCatalogue`, `CharacterClothingFitSpec`, `CharacterGarmentSpec` and
`CharacterAppearanceRecipe` contracts. Identity (`BuildId`, `FitId`, skin/hair/eye keys) is separate
from selected garment/colourway IDs. `CharacterGarmentDef` and `CharacterClothingFitDef` wrap the
same records in one-entity-per-file authoring assets; offline JSON uses the identical field names.
`CharacterClothingValidation` checks record versions, IDs, fit/section/coverage references,
combined slots and incompatible tags without mutating input. This is authoring validation, not
proof that Unity meshes, material ramps or seller stock resolve. It does not authorize ownership
or spending. CW-02 must introduce committed/preview appearance services through Core; Art applies
them, Economy owns purchase transactions, and UI consumes those seams. See
[the implementation sequence](../../backlog/character-creator-and-wardrobe.md) and
[ADR 0029](../adr/0029-character-colour-runtime-structure-baked.md).

These new transport records are not yet installed into `SaveData`. Its observed version remains
14 at this change's baseline; CW-02 must recheck it and ship a tested migration rather than
confusing the clothing interchange version with the save version.

A boat is a `Rigidbody2D` (Box2D-v3 backend in Unity 6.5) assembled from data-configured
components:

```
BoatEntity
├─ Hull        (mass, drag profile, stability, draught, hold capacity)   ← BoatHullDef
├─ Engine      (thrust, fuel burn) / Sail (for relevant tiers)           ← EngineDef
├─ Hold        (cargo/catch, HU capacity, spoilage timers)               ← runtime state
├─ GearMounts  (handline / longline / net / traps)                       ← GearDef[]
├─ Instruments (compass, depth sounder, radar/GPS)                       ← InstrumentDef[]
└─ Damage      (hull integrity, flooding, breakdown)                     ← runtime state
```

NPCs and facilities follow the same pattern: small components + a Def asset. This keeps systems
parallel-friendly (a new boat = a new Def + prefab, not new subclasses).

## 6. Save system

- **Save only what can't be recomputed.** Persisted: player (position, money, stamina, skills,
  licenses, inventory/hold), owned boats & upgrades, owned property & furnishings, **market
  state**, business/staff/production state, NPC relationships & quest/world flags, region reveal
  state, `worldSeed`, and `gameTime`. **Not persisted:** tide/wind/weather (recomputed from seed
  + time), authored geometry, dormant NPC positions (recomputed).
- **Versioned + migratable.** Every save carries a schema version; `SaveService` runs migrations
  forward. Plan for this from M0 — changing the save format mid-development is otherwise painful.
- **Mobile safety.** Autosave on day-end and on app-suspend (`OnApplicationPause`); the player can
  also save anywhere. Writes are atomic (write temp → rename) so a killed app never corrupts a save.
- **Format:** JSON via a stable DTO layer for readability/debuggability in M0; can move to a
  binary/compressed format later behind the same interface.
- **Schema v1 (VS-08, shipped).** The first concrete schema persists `schemaVersion`, `worldSeed`,
  `gameTime` (the master `double`), `money`, `dayIndex`, `ownedBoats` + `activeHullId`, and the
  onboarding flags — see `adr/0008-save-schema-and-versioning.md`. `SaveService` is a **self-installing**
  persistent service (`[RuntimeInitializeOnLoadMethod]`, no scene wiring) reached through Core via
  `GameServices.Save` (`ISaveService`). The VS-21 onboarding flags are **consolidated** off PlayerPrefs
  into this slot (`World.SaveFlagStore` backs `OnboardingFlags`). It captures money/time/seed on demand
  through the existing Core seams and learns the owned/active boat from the `BoatPurchased` /
  `ActiveBoatChanged` signals. Migration is forward-only via `SaveMigration`
  (v0→v1 is a no-op upgrade: empty fleet/flag lists + a version bump, scalars untouched; v1→v2 adds the
  licence/repair/gear lists and marks every already-owned boat repaired).
- **Load-restore (VS-08, shipped).** Loading a save no longer just fills `Current` — it is **re-applied to
  the live game** so a save resumes exactly where it was saved. `SaveService` exposes
  `ISaveService.LoadedExistingSave` (true only for a resumed game, so a *new* game keeps its authored start
  hour). The composition root hands to `Core.ShellFlow`, whose "enter the world" step runs
  `Core.SaveRestore.ApplyToLiveServices(...)` — the inverse of `SaveService.SnapshotLiveState` — which
  pushes the loaded blob back through the **same Core service APIs** gameplay uses (CLAUDE.md rule 4):
  - **Clock** → `IGameClock.SeekTo(double)` (additive, default-no-op interface method; `GameClock` seeks its
    backing time and re-baselines its rollover guards so it does **not** replay the skipped days).
  - **Money** → brought to the saved balance via `IWallet.Add(delta)` (so `MoneyChanged` fires for the HUD).
  - **Licences** → `ILicenseService.Grant(id)` (idempotent — the same call the vendor makes).
  - **Owned boats / repaired-boat state / gear** → read **live** off `ISaveService.Current`: `OwnedFleet`
    re-grants the saved active hull on the new `GameLoaded` signal (through its existing purchase-swap path),
    while `RepairLedger`/`PlayerGear` query the save directly — so simply loading the blob restores them.
  - **`GameLoaded`** (new `GameSignals` event, no payload) is published once after restore as the single edge
    lanes holding *derived* live state re-sync on. A new game raises it too, so subscribers have one code path.
  The **determinism invariant holds** (rule 5): tide/wind/weather are **never** restored — only the clock that
  drives them is, and the environment is recomputed from `(worldSeed, restored gameTime)`. Restore is
  service-injected + static, so the mapping is fully headless-testable (`SaveRestoreTests`), with a PlayMode
  round-trip + tide-determinism guard (`SaveLoadRestorePlayTests`).
- **The shell (M1 §7.8) — one boot path, two phases.** Boot does **not** land in the world. `GameRoot.Start()`
  calls `Core.ShellFlow.EnterTitle()`, which stops the clock (`IGameClock.IsPaused` — the project's ONE pause
  path, no second clock) and publishes `ShellPhaseChanged`; the save stays **unapplied** until the player picks
  **Continue** (`ShellFlow.ContinueGame()` → the restore above) or **New game**
  (`ISaveService.BeginNewGame()` → a fresh blob written to disk immediately, then the same restore with a null
  blob). The title is a **state of the persistent core, not a second scene**, so the persistent-core +
  additive-region contract (ADR 0004) does not fork; `GameRoot._bootToTitle` turns it off for the dev
  region-iteration cores. The UI side (`UI.ShellPresenter`, self-installing like `SaveService`) renders the
  phase, so App never references UI.
  - **Pause and settings.** `Core.ShellPause` stops the world on the same one path (`IGameClock.IsPaused`,
    restoring what it found) and `ShellFlow.WorldInputBlocked` — true at the title or under a pause menu —
    is what the player rig honours so the helm cannot be steered from behind a stopped clock. The four bus
    volumes come through `Core.IAudioMix` (`GameServices.AudioMix`, registered by `AudioDirector`), and
    settings persist in **PlayerPrefs** (`Core.GameSettings`), NOT the save: they belong to the machine, must
    survive New Game, and must not cost a schema version. **Quit to title** saves, then `App.ShellRestart`
    destroys every `PersistentObject` root and reloads the boot scene — the rebuilt core calls
    `EnterTitle()` itself, so there is still one path to the title, and a new game can never start on a
    half-played world.
  - **Whoever registers a service, unregisters it — and nothing else.** The launch-scoped singletons
    (`SaveService`, `AudioDirector`, `LicenseService`, the `CatchFactory` registrar) install themselves once
    per launch and deliberately **survive** the quit-to-title teardown; their bootstraps and their
    `Awake`/`OnEnable` registrations do not run a second time. So `GameRoot.OnDestroy` takes back only the
    slots `GameRoot` filled (clock, environment, wallet, config), each guarded on `ReferenceEquals` exactly as
    the singletons guard their own — never a wholesale `GameServices.Reset()`, which would strip the survivors
    for the rest of the launch (no save service at all: no Continue, no writes, a settings sheet claiming
    there is no sound). `GameServices.Reset()` remains for tests, which call it explicitly.
    Pinned by `ShellRestartPlayTests`.
  - Two consequences worth knowing before you add boot code: **`SaveService` refuses to write while at the
    title** (`SaveService.WritesAllowed`) — the live services still hold boot defaults, so an
    autosave-on-quit there would overwrite a real save with an empty one; and **anything that seeds itself
    from the save must do so on the `GameLoaded` edge, not in `Start()`** — at the title the loaded blob is
    the *outgoing* game's. `Core.SaveReady.Run(host, action)` is the one-liner for that (used by
    `StartingGear` / `StartingBait` / `StartingPots` / `FrontedFeeGrant`); `LicenseService` rebuilds its held
    set on the same edge.
  - **The title is a shot of the world, and it says which build it is.** There is no key art: the persistent
    core is already rendering the harbour behind the page, always at the authored start hour (the save is
    unapplied until the player chooses, so the light behind the title is always first light). The page is
    composed over it — a wash that is dense down the type column and thin over the harbour
    (`PaperUi.MakeWash` + `ShellGradient`, a vertex ramp so a gradient costs no texture) inside a letterbox
    frame — rather than a flat scrim that would spend the one picture we already have. In the corner,
    `UI.BuildInfo.StampLine` names the version and **which build** (`Application.buildGUID`, seven
    characters; "editor" where no build was made), which is §7.8's exit criterion: a playtest report that
    cannot be pinned to a build is worth very little. Moving the CAMERA to a composed title framing is a
    separate, App-lane question — the UI assembly reaches Core only, by design.
- **The player's save is never clobbered.** The one slot is `persistentDataPath/savegame.json`, which
  every checkout on a machine shares (the path is keyed on company and product, not on the folder). Two
  guarantees protect it.
  - **No test touches it.** `SaveService` opens `SaveStore.ActivePath`. That is the player's save, except
    under the editor's test runner, where each PlayMode run gets a file of its own:
    `<project>/Temp/TestRunSaves/<guid>/savegame.json`, which starts absent, so every run begins on a new game
    as CI always has. The PlayMode tests' run hook (`Tests.PlayMode.TestRunSave`, an assembly-level
    `PrebuildSetupWithTestData`) sets it before the runner enters play mode. It is handed over in a process
    environment variable (`SaveStore.TestRunSaveVariable`) because the service reads in `Awake` at
    BeforeSceneLoad, before any test or run callback exists, and entering play mode reloads the domain, so no
    static set beforehand would survive. The service keeps the path it opened, so the quit write as the runner
    leaves play mode lands in the run's file too. The hook disarms when the editor is back in edit mode, a
    cancelled run included, and again in the runner's cleanup. A built player compiles the branch out. Pinned
    by `SaveNeverClobberedPlayTests`, which drives every write path of the live service and is not
    GPU-gated, and by `SaveNeverClobberedTests`.
  - **A New Game keeps the game it erases.** Before `BeginNewGame` replaces the file, and before the first
    write over a save that existed but could not be read, `SaveStore.KeepReplaced` copies it, byte for byte,
    to `savegame.kept-1.json` beside it. Older copies move up one, and the one past
    `SaveStore.KeptGameCount` (3) is dropped. Every other write is unchanged. There is no in-game undo:
    recovery is by hand, renaming a kept copy back to `savegame.json`.

## 7. Tick & performance model

- **Three clocks:** Unity `Update` (rendering/input), `FixedUpdate` (boat physics), and a coarse
  **simulation tick** (~1–4 Hz) for economy/NPC/weather evolution. Heavy world simulation runs on
  the slow tick, not per frame.
- **Tiered simulation.** Only the active region simulates in detail; neighbours simulate coarsely;
  distant regions are statistical (the NPC fleet still "fishes" to move the market — as numbers,
  not agents). NPCs use Active/Nearby/Dormant tiers.
- **Desktop baseline (ADR 0005):** target 60 fps on a typical desktop/laptop GPU; keep the
  mobile-portability discipline — pooled sprites/objects, atlases, minimal overdraw on the water,
  draw-call discipline via SRP batching — so the later port does not start from zero. Rendering
  budgets are stated per feature in its PR body (rule 7); the water shader's cost has its own
  instrument (`WaveFieldCostReport`).
- **Time scaling:** fast-forward (sleep/wait) advances `gameTime` and runs catch-up sim ticks
  deterministically rather than real-time stepping.

## 8. Testing & CI

- **EditMode tests** for pure logic and **determinism** (e.g., tide height at a given
  `(seed, time)` is stable; market price formula; save round-trips). These are cheap and catch the
  scariest bugs.
- **PlayMode tests** for integration (boat applies environment forces; fishing yields a catch;
  scene load/unload).
- **CI (post-M0):** GameCI on GitHub Actions to build + run tests on PRs. `qa-test` owns this.

## 9. Multi-platform readiness (don't build now, don't block later)
- Input through `InputService` intents (the new Input System only — the legacy manager throws) →
  touch later is a new input map, not a rewrite. **2026-09-02:** the intent layer is ADR 0043 — the
  walk and the deck read intents from `HiddenHarbours.inputactions`; the helm and the verbs follow in
  its PR 1, the gamepad scheme in PR 2.
- UI built responsive (safe areas, anchors, scalable) so it reflows from desktop to phone/console.
- No hard assumptions about mouse/keyboard in gameplay code — gameplay reacts to *intents*.

## 10. Open questions (owned by `lead-architect`)
- DI framework (manual installer vs VContainer) — start manual, revisit if wiring gets heavy.
- Addressables adoption point for the content catalog.
  - On that migration list when it comes: the notebook's two `Resources` roots —
    `Assets/_Project/Art/UI/Resources` (the baked kit + the face) and
    `Assets/_Project/Data/Resources` (quest and knowledge Defs). The book is player-global and
    self-installing, so it has no region builder to bake references for it and no editor-only
    `AssetDatabase` lookup available in a player — `Resources` is the honest mechanism at this
    scale, and the thing an Addressables catalog would replace. `QuestContentValidationTests`
    pins that Defs live inside that root, because outside it the book shows an empty tab and
    says nothing.
- Networking/cloud-save: out of scope for now; keep SaveService behind an interface so a cloud
  backend can slot in later.
