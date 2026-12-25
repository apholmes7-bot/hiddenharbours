# Hidden Harbours — Product Backlog

> **Status:** The structured seed backlog for the whole project, organized by **milestone (M0–M4)** and by
> **epic** within each. Canon: [`../docs/vision-and-pillars.md`](../docs/vision-and-pillars.md). Phasing:
> [`../docs/roadmap.md`](../docs/roadmap.md). The **full M0→M1 detail** (precise acceptance criteria, dependency
> order) lives in [`milestone-1-vertical-slice.md`](milestone-1-vertical-slice.md); this file gives the credible,
> well-organized superset an agent team pulls from — heaviest on M0/M1, lighter sketches for M2–M4.
>
> **Pillars:** **P1** The Sea Has Moods · **P2** From Dory to Dynasty · **P3** A Living Working Coast ·
> **P4** Earn It, Then Automate It · **P5** Cozy, but with Teeth.
>
> **Closing out M1?** [`plan-to-m1.md`](plan-to-m1.md) is the current audit + route to the vertical-slice
> sign-off, including the owner decisions that gate it and the M2/M3 feature freeze it recommends.

---

## How to use this backlog (multi-agent workflow)

**Owner-directed character work (2026-09-13):**
[`CW-01–04: character creator, wardrobe and purchases`](character-creator-and-wardrobe.md)
tracks the complete loop, its explicit fit contracts, production integration and acceptance.

**Owner-directed additions (2026-11-14): character traits and hunger.** Traits slice 1 (`TraitDef`,
`ITraitService`, save v18, Speedwalker / Charismatic / Patient Angler on existing seams) is the first
build; the creator traits page (a TRAITS step: pick exactly the allowance, read from the catalog) follows it;
change-at-bed, more traits and hunger are later slices (`roadmap.md` §0.5).

- **Pull the top unblocked item for your role.** Items are roughly ordered within a milestone; an item is
  workable once its noted dependencies are Done. Prefer earlier milestones — **honor milestone order** (the
  roadmap is the gate; later-phase work that jumps the queue gets redirected there).
- **Owner roles** (assign work to exactly these): `lead-architect`, `gameplay-systems`, `world-content`,
  `economy-sim`, `ui-ux`, `art-pipeline`, `audio`, `qa-test`, `tools-editor`.
- **Follow the Definition of Done.** For M0/M1, the DoD is in [`milestone-1-vertical-slice.md`](milestone-1-vertical-slice.md)
  §6 and each item carries explicit acceptance criteria there. For M2–M4, treat the **key AC** line here as the
  acceptance seed and write full criteria when the item is pulled into active work.
- **Coordinate via `../agents/coordination.md`** (claim/lock items, branch/PR conventions, review). Content
  assets (fish, commodities, recipes, regions, NPC data) are independent ScriptableObjects — author in parallel
  without code-merge conflicts; only the (rarely-touched, review-gated) enum/code files serialize.
- **ID scheme:** `M0-xx`, `M1-xx`, `M2-xx`, `M3-xx`, `M4-xx`. **M0/M1 items map to the `VS-xx` items** in the
  vertical-slice file (the cross-reference is noted); pull the detailed AC from there.
- **Cross-cutting tracks** (art, audio, tools, QA, performance, save-stability, localization) run through every
  milestone — see roadmap §3. They appear as epics here per milestone where they have concrete deliverables.

---

# M0 — Greybox Prototype

> **Goal:** prove the fishing→sell loop is fun with placeholder art. **Detail + AC:** the `VS-xx` items in
> [`milestone-1-vertical-slice.md`](milestone-1-vertical-slice.md) (M0-tagged). Internal only; the loop is
> human-playtested before proceeding.
>
> **PC-first note (ADR 0005): desktop baseline; mobile = later port.** VS items are left intact; where an AC below
> hard-codes a phone (e.g. M0-17 "mid-range phone", M0-01 "on device"), read it as the **desktop baseline** and
> KB/mouse/gamepad. Input intents (M0-02 / VS-02) are **unchanged** — only the bindings retarget. Full notes in
> [`milestone-1-vertical-slice.md`](milestone-1-vertical-slice.md).

### Epic M0-A — Project foundations (`lead-architect`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M0-01 | Unity project bootstrap & modules | lead-architect | 2D URP mobile project, asmdef boundaries, LFS, persistent-core + additive scenes | Builds & launches empty scene on device; modules compile, no cycles; LFS tracks art/audio | VS-01 |
| M0-02 | Input intents (touch-first) | lead-architect | `InputService` exposing Move/SetThrottle/SetHeading/Interact/Haul | Gameplay reads only intents; touch drives all five; remaps without code change | VS-02 |
| M0-03 | Save/load scaffold (versioned) | lead-architect | Tiny versioned save `{seed, gameTime, money, dayIndex}` | Quit/relaunch restores state exactly (gameTime as double); version checked + migration hook | VS-03 |

### Epic M0-B — The sea v0 (`gameplay-systems`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M0-04 | EnvironmentService v0 — clock + tide | gameplay-systems | `gameTime` clock + deterministic semidiurnal tide; sleep/skip; `OnDayRollover` | Tide reproducible from `(seed,gameTime)`; ~2 highs/2 lows/day walking ~50 min later; rollover fires once/midnight | VS-04 |

### Epic M0-C — The boat v0 (`gameplay-systems`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M0-05 | Dory controller v0 (kinematic) + follow-cam | gameplay-systems | Simple top-down move + pixel-perfect follow-cam at intimate zoom (no forces yet) | Board, putter the cove, return; smooth camera, no shimmer; one-thumb controllable | VS-07 |

### Epic M0-D — Fishing & fish v0 (`economy-sim` / `world-content` / `gameplay-systems` / `ui-ux`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M0-06 | FishSpecies schema (ScriptableObject) | economy-sim | The species data asset + sub-structs/enums, slice-scoped | Authorable in Inspector, no code; `id` unique; strings localized | VS-10 |
| M0-07 | Six Coddle Cove species (data) | world-content | cod, haddock, pollock, mackerel, rock-crab, blue-mussel | Pass validation; catchable by slice gear; ≥4/6 carry a real tide/time window | VS-11 |
| M0-08 | Catch resolver v0 | economy-sim | Context → weighted table (+miss/flotsam) → one fish + size roll | Diurnal fish absent at night; spot stable in a time bucket; sane catch mix | VS-12 |
| M0-09 | Fishing interaction v0 (one-thumb) | gameplay-systems + ui-ux | Spot→cast→bite→tension/landing/strain; cozy fail | Full catch one-thumb; lands to hold w/ juicy confirm; failure cozy | VS-13 |

### Epic M0-E — Economy v0 (`economy-sim` / `ui-ux`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M0-10 | Fish Buyer + supply/demand price | economy-sim | One market; `priceMult=clamp(1/(1+e·S/D),floor,1)`; sliced sells; daily recovery | Big lot depresses own price then recovers; glut species crash faster; floor respected | VS-15 |
| M0-11 | Sell screen (marginal-price slider) | ui-ux | Quantity slider showing marginal price + total; sell-all | Live marginal price matches coin received; self-glut visible pre-confirm | VS-18 |

### Epic M0-F — World & HUD v0 (`world-content` / `ui-ux`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M0-12 | Greybox Coddle Cove scene | world-content | Wharf, cottage (sleep/save), mooring, water, fishing spots; metric scale | Full M0 loop runnable end-to-end here; forgiving (no grounding) | VS-20 |
| M0-13 | HUD v0 — clock, tide gauge, money, hold | ui-ux | Glanceable top-band: time, tide (shape+number), money, hold fullness | Readable <1s without menus; redundant coding; no per-frame alloc | VS-17 |

### Epic M0-G — Pipeline, audio, tools, acceptance (`art-pipeline` / `audio` / `tools-editor` / `qa-test`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M0-14 | Placeholder-art convention + import-settings lock | art-pipeline | Greybox convention; PPU=32/Point/no-compression preset; "add an asset" checklist | Preset applied to all slice sprites; placeholders at metric scale; Pixel Perfect on | VS-23 |
| M0-15 | Ambient audio bed v0 | audio | Calm-sea + gulls; hull slap aboard | Bed audible on land/sea; engine layer aboard; volume sliders; no load errors | VS-27 |
| M0-16 | Tide/clock + content authoring tools | tools-editor | Editor time/tide scrubber + friendly FishSpecies drawers | Scrub time → tide/clock respond; author a species via inspectors; editor-only | VS-29 |
| M0-17 | M0 acceptance + human playtest of the loop | qa-test | Acceptance pass + owner/tester hands-on; core-loop smoke test | M0 loop passes end-to-end on a mid-range phone; smoke test passes; **written fun verdict + GO/POLISH/PIVOT** | VS-30 |

---

# M1 — Vertical Slice ("St Peters" — re-scoped 2026-08-01 per plan-to-m1 D2; the Cove is M2's home harbour. Epic ids and VS-xx mappings below are the original Coddle Cove framing)

> Coddle Cove was retired by the owner on 2026-12-24; St Peters is the home island. See the names table in [`vision-and-pillars.md`](../docs/vision-and-pillars.md) §5.3.

> **Goal:** make the loop *genuinely good* — the soft-launch candidate. **Detail + AC:** the M1-tagged `VS-xx`
> items + the Definition of Done in [`milestone-1-vertical-slice.md`](milestone-1-vertical-slice.md).
>
> **PC-first note (ADR 0005):** the M1 soft-launch is a **Steam / itch.io closed playtest** (not TestFlight), the
> perf/acceptance bars are the **desktop baseline**, and sailing comfort is validated on **KB/mouse + gamepad**.
> The touch/one-thumb validation moves to the later **mobile-port** pass — same intents, retargeted bindings.

### Epic M1-A — The sea v1 & boat force model (`gameplay-systems` / `lead-architect`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-01 | EnvironmentService v1 — wind, sea-state, FORCES sample | gameplay-systems | Full `EnvironmentSample` (wind/current/sea-state/depth/visibility) @4Hz | Bit-stable sample; wind varies smoothly + reads on HUD; gentle cove current | VS-05 |
| M1-02 | Boat as composable components (Hull/Engine/Hold/Gear) | lead-architect + gameplay-systems | `Boat` aggregate from SOs; Dory + Punt chassis data | Boats are data; swap via data only; no name special-casing; persists | VS-08 |
| M1-03 | **Dory force model v1 (the #1 risk — prototype first)** | gameplay-systems | Thrust + anisotropic drag + windage + speed-scaled rudder; inshore-forgiving | Drifts/sets with engine off; carries way; can't pivot at zero; one-thumb-comfortable | VS-09 |
| M1-04 | Tide-table tool + generation | gameplay-systems + ui-ux | HW/LW extrema finder + readable Cove tide-table panel (pauses time) | Correct upcoming highs/lows; agrees with HUD gauge; forecast exact | VS-06 |

### Epic M1-B — Economy & the first boat (`economy-sim` / `gameplay-systems`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-05 | Nine Mile Creek market basics + Shipwright buy flow | economy-sim + gameplay-systems | Nine Mile Creek spot price + buy the **Punt** (~1,800 ₲); switch active boat | Sell at a different price than the cove; buying Punt deducts coin, persists; low-funds blocked gracefully | VS-16 |
| M1-06 | Sell screen diegetic skin (chalkboard) | ui-ux | M1 polish of the sell flow (marginal price + total) | Diegetic skin; live total matches coin received; sell-all works | VS-18 |

### Epic M1-C — HUD v1 (read the sea) (`ui-ux`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-07 | HUD v1 — wind widget + compass + set-&-drift predictor | ui-ux | Wind direction/strength (redundant coding), compass, ghost-track drift arrow | Wind reads at a glance + animates before change; drift predictor shows course-over-ground; colourblind-safe | VS-19 |

### Epic M1-D — World, Ned & onboarding (`world-content` / `ui-ux`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-08 | Uncle Ned + onboarding flow | world-content + ui-ux | late Uncle Ned (brief prologue + his logbook); inherit the dory; teach-the-loop; 1–2 neighbours; dialogue panel | First-timer guided through one full loop; flags saved; warm/bittersweet Maritime tone | VS-21 |
| M1-09 | Minimal Nine Mile Creek scene | world-content | Short hop to a wharf with Fish Buyer + Shipwright + flavour buildings | Sail/transition cove→Nine Mile Creek; sell + buy Punt; harbour workable at any tide; clean load | VS-22 |

### Epic M1-E — Art pass (`art-pipeline`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-10 | Coddle Cove art pass — terrain, shoreline, water | art-pipeline | Tiles, animated water, **tide-aware moving shoreline**, day-night grade, cottage/wharf | Shoreline advances/retreats with `WaterLevel` (matches sim); water reads; recolours dawn→night; within budget | VS-24 |
| M1-11 | Character + NPC sprites (player, Ned, neighbours) | art-pipeline | ¾ 4-facing sheets: idle/walk/fish-haul/row-board/celebrate | Correct metric scale; clean anim, no jitter; atlased | VS-25 |
| M1-12 | Boat & fish sprites (Dory, Punt, 6 fish) | art-pipeline | Metric hulls + wake/spray + rotation; 6 fish sprites/icons | Punt visibly larger; speed-scaled wake; no shimmer; placeholder→final = ref swap | VS-26 |

### Epic M1-H — Splat-shaded ground (`art-pipeline`, owner-directed 2026-07-30, ADR 0028)
> The ground stops being a grid of repeated tiles and becomes a shader over the painted height
> field — the same move ADR 0010 made for the sea. Owner ruling: the tiled ground's visible
> repetition blocks his inspiration; this arc outranks other art polish.

| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-20 | TerrainSplat shader + surface on St Peters | art-pipeline | `HiddenHarbours/TerrainSplat` + full-region mesh; bands from the height field w/ soft meander edges; wet tide band; builder flag replaces ground/fringe tiles | No visible repetition at gameplay zoom; tide reveal (ADR 0012) unchanged; compile-guard + band-pin tests green; flag-off rebuild restores tiled coast | ADR 0028 PR 1 |
| M1-21 | Ground detail textures (6 materials) | art-pipeline | Hand-painted 128² tileables (grass/marram/sand/shingle/ripple/shelf), stochastic sampling | Seamless tiling; repeats invisible via hashed offsets; reads at 1:1 under day/night grade | ADR 0028 PR 2 |
| M1-22 | Transition dressing | art-pipeline | Wrack line at high-water mark, shell/pebble scatter at band edges | Scatter is deterministic from seed+position; no per-frame allocs | ADR 0028 PR 3 |
| M1-23 | Splat ground for Nine Mile Creek + Coddle Cove | art-pipeline | Other regions adopt the surface; retire superseded grids | Both regions read consistently; builders re-runnable (ADR 0019) | ADR 0028 PR 4 |

### Epic M1-F — Fishing polish & audio v1 (`gameplay-systems` / `ui-ux` / `audio`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-13 | Fishing polish & technique feel | gameplay-systems + ui-ux | Real-art juicy fight; tuned tension per size; haptics; first-cod triumph | First cod *feels* like a triumph; bigger fish weightier not twitchy; one-thumb holds | VS-14 |
| M1-14 | Reactive ambient + adaptive music v1 | audio | Beds by sea-state/wind/time; warm Cove theme; **rising-wind tell**; catch sting; "made it home" | Rising wind audible before danger (+HUD mirror); catch sting; home warmth; smooth cross-fades | VS-28 |

### Epic M1-G — Save, perf & acceptance (`lead-architect` / `qa-test`)
| ID | Title | Owner | One-liner | Key AC | Maps to |
|---|---|---|---|---|---|
| M1-15 | Save schema v1 + migration test | lead-architect | Extend save (boat+components, flags); migrate an M0 save | New payload round-trips; an old save loads without loss (migration test) | VS-03/VS-31 |
| M1-16 | Mobile performance pass (slice) | qa-test + lead-architect | Profile water/lighting/HUD/physics on a mid-range phone | Hits frame budget; no per-frame GC in hot path; one active boat dominates cost | (DoD) |
| M1-17 | M1 acceptance + external playtest (soft-launch readiness) | qa-test | DoD pass + TestFlight/closed group; validate sailing feel vs stick alternate | DoD green; testers complete + return; sailing judged fun/one-thumb; **soft-launch verdict + GO/POLISH/PIVOT** | VS-31 |

---

# M2 — The Working Coast

> **Goal:** a living inshore-and-mid coast with teeth and the first business steps. Early-Access shape. Sketch-
> level items; write full AC when pulled. Most depend on the M1 slice being Done.

### Epic M2-A — Danger & rescue (P5) (`gameplay-systems`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-01 | Grounding (draught vs water depth) | gameplay-systems | Touch-bottom → aground; soft (mud) vs hard (rock/holing); falling-tide gut-punch | Aground when draught>depth; float off on rising tide; depth-sounder telegraph; never a wipe |
| M2-02 | Broach / capsize (stability vs sea-state vs load) | gameplay-systems | Escalating heel→knockdown→capsize with recovery agency | Capsize rare + earned; clear warnings + recovery (slow, bow-to-sea, shed load); partial-load loss only |
| M2-03 | Taking on water / bilge | gameplay-systems | Holing/swamp/leak → ingress → pump counterplay | Bilge gauge; manual pump beats minor leaks; bad holing forces a run for shelter |
| M2-04 | Breakdown / fuel | gameplay-systems | Engine health/foul/out-of-fuel → lose propulsion; row/sail home (small boats) | Telegraphed (engine note/temp/gauge); maintenance prevents; small craft can row home |
| M2-05 | Rescue / tow set-piece | gameplay-systems + economy-sim | Self-recover / radio tow / harbour rescue / drift; gentle penalties | Always a way home; cost = time/money/partial-load; **no permadeath of boat or skipper** |

### Epic M2-B — Weather & wind v2 (P1) (`gameplay-systems`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-06 | Weather fronts (moving systems) | gameplay-systems | Deterministic scheduled fronts marching across regions | Same front hits regions at different times; build→peak→clear; forecastable with falling confidence |
| M2-07 | Fog & visibility | gameplay-systems | `fogDensity` caps visibility (sets up The Smother later) | Dense fog shrinks visible sea; flavor + minor fish/flotsam effect |
| M2-08 | Storms & sea-state escalation | gameplay-systems | Storm = peak of a deteriorating front; telegraphed | Barometer falls + radio warning + building swell before it hits ("warned, not ambushed") |
| M2-09 | Forecast tools (barometer / harbourmaster / radio) | gameplay-systems + world-content | Three escalating instruments give foresight | Barometer trend reliable; harbourmaster ~24–48h; radio live at sea |

### Epic M2-C — New regions (`world-content` / `tools-editor`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-10 | The Sunkers (reef field, grounding teeth) | world-content | Submerged rocks; tide-gauge landmarks; channels | Reefs surface at low water (safe forage) / hide at high (holing risk); teaches grounding cheaply |
| M2-11 | The Drownded Lands (walkable seabed) | world-content | Flats drain to walkable seabed at low water; returning-tide clock | On-foot seabed at low water; spring lows expose the rarest; flood is a lethal-but-survivable clock |
| M2-12 | Fundy Rips (tide-as-a-wall) | world-content | Narrows; current gated; slack-water transit window | Peak current a wall; only slack is safe; spring tides far worse |
| M2-13 | Nine Mile Creek — full town | world-content | Auction house, shops, shipwright, harbourmaster, named cast | Real town with services + named NPCs; the breathing-coast hub. **This is M1's wharf grown up, not a second settlement** — Nine Mile Creek was renamed to Nine Mile Creek (plan §7.10), so the coast has ONE mainland port |
| M2-14 | Seabed heightfields + tide-revealed geography tooling | tools-editor + world-content | Per-region tidal-height thresholds drive walkable/visual state | Same `WaterLevel` drives sim + visuals; authoring tool for thresholds |

### Epic M2-D — Boats, gear & upgrades (P2) (`gameplay-systems` / `economy-sim`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-15 | Cape Islander (T2) + Lobster Boat (T3) branch | gameplay-systems | The hub workboat + the shellfish specialist branch | Both purchasable; branch reads as a choice; metric scale on screen |
| M2-16 | Gear methods: longline + traps/pots | gameplay-systems | Soak-and-haul gear beyond the handline | Set/soak/haul loop; gear gates which species/volume (catch-context contract). Pots landed through M2-33 and the trap arc; the rest is the longline ([fishing methods plan](../docs/design/fishing-methods.md)) |
| M2-17 | Boat upgrades (engine/hull/hold/instruments/safety) | gameplay-systems + economy-sim | Component swaps at the shipwright; each mitigates a danger | Upgrades are data swaps; each maps to a danger (sounder→grounding, pump→ingress, etc.) |
| M2-47 | Ice fishing for smelt | gameplay-systems + world-content | In the Lock, walk out on the first frozen water, cut a hole, jig for smelt at night; a shack on the ice | Ice regional and seasonal, recomputed from (seed, time), never saved; going through is a cozy fail; a shack never strands a save; after M2-35 ([fishing-methods.md](../docs/design/fishing-methods.md)) |

### Epic M2-E — Market depth, storage & first refining (`economy-sim`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-18 | Full supply/demand market sim | economy-sim | Hourly+daily tick; demandMood walk; event shocks | Prices breathe over days; deterministic from `(seed, tick)`; cheap on mobile |
| M2-19 | NPC-fleet landings model | economy-sim | Aggregate supply curve lands fish without the player (P3) | Gluts/scarcity happen ashore; keyed to season/weather; not a full agent sim |
| M2-20 | Auction house + multiple buyers + first contracts | economy-sim | Consignment auction; specialty buyers; standing contracts | Different channels absorb gluts differently; a contract trades upside for stability |
| M2-21 | Storage (ice/well, cold storage) + perishability | economy-sim | Time-the-market + spoilage buffer | Freshness as timestamp survives save/time-skip; storage slows/arrests spoilage. **The terminus of M1's cold ladder** (bucket → ice → Ginny's freezer): **industrial freezing arrives as a purchasable building** sited on M2-J wharf frontage, and is what finally makes *holding stock to time the market* a strategy rather than a stopgap |
| M2-22 | First processing facilities (salt house, smokehouse) | economy-sim | Convert volatile raw → stable value-add (run by hand first) | Salt cod / smoked herring recipes; processing raises value + lowers elasticity + cuts spoilage |

### Epic M2-F — NPC routines & relationships (P3) (`world-content`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-23 | NPC daily routines | world-content | Named cast keep home/work schedules + a market/rest day | Town runs on its own rhythm; NPCs move on schedules keyed to the weekday |
| M2-24 | Dialogue system v2 + relationships | world-content + ui-ux | Richer dialogue; per-faction reputation hooks | Conversations advance relationships; reputation reads into prices/contracts |

### Epic M2-G — Progression currencies & housing (P2) (`world-content` / `ui-ux`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-25 | Licenses / proficiencies / reputation systems | world-content + ui-ux | The four proficiencies + license wallet + per-faction rep + unlock graph | Data-driven unlock graph; band-up coincides with a new capability; no global level |
| M2-26 | Housing: cottage refit + decor/Comfort + storage | world-content + ui-ux | Customize the cottage; light opt-in Comfort buff; sea-chest storage | Decor on a tile grid (metric); Comfort buff mild + never mandatory; uncle's cottage never taken |

### Epic M2-H — Map, art, audio, perf (cross-cutting) (`ui-ux` / `art-pipeline` / `audio` / `qa-test`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-27 | Map / chart UI + fog-of-war + tide-table tiers | ui-ux | Nautical chart, discovered-by-presence reveal, buyable charts, table tiers | Locked regions fogged; charts pre-reveal authored hazards; table horizon grows with tier |
| M2-28 | Region art passes (Sunkers / Drownded / Rips / Nine Mile Creek) | art-pipeline | Per-region grade + tide-driven visuals + bigger boats | Each region reads as its own mood; tide visuals match sim; metric scale holds |
| M2-29 | Weather/danger audio + town hum | audio | Storm/fog/region beds; danger cues; inhabited town | Storm/fog beds; aground/lost cues; Nine Mile Creek sounds populated |
| M2-30 | Streaming-at-passages + perf pass + save migration | qa-test + lead-architect | Stream clusters at passages; profile; migrate M1 saves | One/two regions resident; hits budget; old saves migrate |

### Epic M2-I — Owner-ratified 2026 additions (St Peters opening · lobster gear · weather/winter · wet tide)
> New design captured 2026 (the "St Peters batch"). All **M2-phased**; full design lives in the design docs.
> Honor milestone order — **none of this is M0/M1** (CLAUDE.md rule 8). The St Peters opening **prepends** the
> arc and **relocates** the existing onboarding; it does not delete the Coddle Cove opening — Coddle Cove is
> **reused** as the home base sailed to once the dory is bought + repaired.
> **Core seams already landed for this batch (ADR 0009):** the **tidal-exposure query**
> (`IEnvironmentService.WaterLevelAt` + `Core.TidalExposure.IsExposed/WaterDepth`) the world terrain and the
> on-foot walkability sim share for the falling-tide sandbar, and **`Core.RegionDisplayNames`** so the crossing
> fade card reads "Coddle Cove"/"Nine Mile Creek". Build M2-31/31b/31c against these; do not re-invent them.

| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-31 | St Peters Island opening (prologue region) | world-content | Tide-gated home island — 3 houses + school + general store; clam-dig at low water; **walk the tide-gated sandbar to Nine Mile Creek** | New starter region; **tide-gated SANDBAR to Nine Mile Creek** (low-water walking path; channels narrow as the tide falls) reads + works via the Core tidal-exposure seam; **clam-dig → walk sandbar → Nine Mile Creek** arc playable; **start + onboarding relocate here, reusing the dialogue/onboarding system** (`vision` §5.8, `world-and-regions` §6.0) |
| M2-32 | St Peters clam-dig (shovel + "two squirting holes") | gameplay-systems + world-content | Read the tell on bared flats, dig with a shovel; clam-licence gate (licence system = economy) | Passive "tend" dig (no tension fight); **licence-gated** (licence system owned by economy); the **first catch, before any rod**; reconcile shovel vs `ClamFork` tag (new tag = review-gated) (`fish-and-content` §3.5a) |
| M2-31b | Nine Mile Creek early-progression: cod licence + rod + **buy & repair a damaged dory** | economy-sim (+ gameplay-systems) | At Nine Mile Creek: buy a **cod fishing licence** + a **rod**; sell clams; **buy the damaged dory lying at the wharf and have her put right**, then sail her home | Minimal **licence system** (clam + cod licences) lands in economy; a **damaged** dory is sold at the wharf + made usable; arc completes by **sailing the repaired dory home** (`vision` §5.8, `progression-and-housing` §2.2/§3). ⚠️ **BLOCKED on two owner calls (2026-07-25 ruling: no shipwright in the region):** who sells her, and who repairs her — recommendation is *the player, by hand*. See `design/nine-mile-creek-wharf.md` §1 |
| M2-31c | Rework VS-21 onboarding: inherited dory → **earned + repaired** dory | world-content | The built M1 onboarding (`VS-21`: Ned's logbook + "inherit the dory" at the Cove) is **partly invalidated** by the dropped inherited-dory framing — rework the inherited-dory beat into a buy-and-repair beat | Cottage + Ned's memory stay inherited; the **dory beat becomes buy-and-repair**; dialogue/onboarding **reused, not rebuilt**; flagged in canon §5.8 + `npcs-and-routines` §3.1 (do **not** silently drop) |
| M2-33 | Lobster gear loop (trap+buoy, leave-helm gaff-haul, winch) | gameplay-systems | Set baited trap+buoy; lay alongside, **leave the helm to gaff & haul** (boat drifts); powered-winch upgrade | Hand-haul is a stamina action; winch automates it (P4); approach/drift reads as seamanship (P1/P5) (`boats-and-navigation` §6.3, `fish-and-content` §3.5b) |
| M2-34 | Weather v2: waves-push + traveling gusts | gameplay-systems | Wave-push force shoves the hull; moving gust cells you see coming | Wave-push adds to drift + broach (new FORCES field, save-compat bump); gust cells propagate + telegraph; deterministic (`time-tides-weather` §4.8) |
| M2-35 | Winter freezing (some regions) + lightning/heavy rain | gameplay-systems | Ice closes specific inshore water in Hard Winter (ice-strengthened hull pairs); rain/lightning as storm atmosphere/visibility | Regional + seasonal ice, **never save-stranding**; lightning atmosphere-first (strike mechanic stays an OQ) (`time-tides-weather` §4.8) |
| M2-36 | Wet-surface tide effects (~3–4 m range reveal) | art-pipeline | Wet glistening walls/pilings/flats revealed as the tide falls; drying over time | Extends the tide-aware shoreline; ~3–4 m `RegionTideProfile` range; the St Peters **tide-gated sandbar** is the gameplay case (`art-and-audio-bible` §6.1, `time-tides-weather` §3.5) |
| M2-39 ◐ | Diegetic interact highlight (shader, no UI) | art-pipeline + gameplay-systems | Facing-aware `IInteractable` candidate gets a subtle outline/rim shader; one bound input acts (pick up / place / grab) | **GAMEPLAY HALF DONE 2026-08-12** — `IInteractable` + `Interactables` registry + the pure `InteractResolver` (context → availability → reach → arc, then priority → distance → id) + `InteractVerb` dispatch, all in Core. **No new key**: the verb generalises E and is consulted *after* board/helm/step-ashore, so an empty registry is bit-for-bit the old behaviour. Exactly one candidate resolves, order-independently (all-permutations test). `WetBucketPoint` migrated off `F`. **STILL OPEN — art-pipeline:** the outline/rim shader itself; it rides the `InteractCandidateChanged` id and there is **no screen-space UI**, per (`deck-boarding-cleats-and-interact-capture` §3, `art/outline-interaction-language` §4.3) |
| M2-37 | Deck & washboard boarding (Space to climb) | gameplay-systems + art-pipeline | Walkable `DECK`/`WASHBOARD` polygons come from the **rig export** (ADR 0022 mechanism); Space climbs on/off where the hull supports it | Rig-data → Def, no hand transcription; deck rides the wave field under the player; no prompt on hulls without washboards (`deck-boarding-cleats-and-interact-capture` §2–3) |
| M2-38 ✅ | Cleats, ropes & toss-a-line mooring | gameplay-systems + world-content | Per-hull named `CLEATS` (rig data) + shore cleats; grab a line and **toss it with the fishing-cast verb**; made fast = the boat holds | **DONE 2026-08-06.** Toss reuses the cast verb — the pure `FlickCastMath` moved to Core so rope and rod share ONE function. A made-fast line constrains tide/wind drift (sim keeps computing; the rope restrains the result). **The tide law:** scope must cover the 3-D cleat-to-cleat gap and only the shore end holds still, so a falling tide eats a short line's reach until the loop slips — cozy fail, coil and retry. Canon: `boats-and-navigation` §9.6 |
> **Amended 2026-11-23 (canon §5.3/§5.8, ADR 0062) — M2-31, M2-31b and M2-31c.** The first week is
> lived on St Peters alone, and it is the game's demo. The broken dory lies **beached on St Peters**, is
> sold by **Basil Samson**, and is **mended by hand** at the island slip; the rod, bait and the cod licence
> are bought on the island; the other regions are closed by **weather only** (and wind-driven surf over the
> bar) until the island gate — dory mended, cod licence, a fish landed from the dory, shellfish sold, day 7
> or later, then Ginny's word. M2-31b's "at Nine Mile Creek … buy the damaged dory lying at the wharf" and
> its two blocked owner calls are superseded by this; the "walk the sandbar" beat in M2-31 now comes at
> the gate. New slices for the week are planned separately.

### Epic M2-J — Wharf buildings & the built waterfront (P2/P4) (`art-pipeline` / `gameplay-systems` / `economy-sim`)
> The owner's 2026 directive: **the wharf-building rig's elements become gameplay**, and industrial
> freezing arrives when the player starts buying buildings.
>
> **`docs/art/rigs/wharfBuildingRig.js` is a parametric building generator, and its presets are already the
> business ladder:** `netShed` / `redShed` / `tealShack` (**shack**) → `gambrelBarn` / **`iceHouse`**
> (**storage**) → `fishPlant` / `cannery` (**processing**). That is net shed → cold store → cannery: P4's
> whole arc, pre-authored. It is **not in `RigCatalog` and has never been baked** — no building rig is
> (`houseIsoRig`, `lighthouseIso` likewise); every building in the game today is a hand-made sprite.
>
> **Its builder surface is the building's data schema, not art options.** `type`, `shape`, `size`, `siding`,
> `base`, `body`, `roof`, `door`, `windows`, `cupola`, `dock`, `hvac`, `stacks`, `vents`, `sign`, `boom`,
> `weather`, `night`. Several of those are *already gameplay state*:
> - **`size` 0..1** → capacity / throughput. The upgrade axis.
> - **`weather` 0..1** → **condition**. Buildings decay and want maintenance — and `RepairLedger` already
>   does exactly this for the damaged dory.
> - **`night` + lit windows** → is it **running**? A dark plant is idle; a lit one is working.
> - **`stacks` 0..3 + smoke** → **visible production**. Smoke from your own stack is the best "the business
>   runs without me" tell there is (P3 + P4 in one image).
> - **`dock`** (raised loading dock + roll-up bays) and **`boom`** (roof hoist) → where boats unload; the
>   winch line M2-33 already opened.
> - **`sign`** — the rig ships a *blank* gable sign board, "letter it separately". **The player names their
>   business.**
> - **`body`** → livery: your buildings match each other.
>
> **The runtime seam is pre-built.** `anchors(dir, opts)` returns `{stacks[], door, ridge, Wd, Ln}` in cell
> px — attachment points for the smoke, glow and label layers. So smoke emitters and door interactables are
> **read from rig data, never hand-placed**: the same rule ADR 0022 set for hull props and M2-37 for deck
> polygons. **Rig data → Def, no hand transcription.**
>
> **And the two wharf rigs compose:** `wharfBuildingRig`'s own header says *"Buildings sit true on the Wharf
> tile kit."* So decking-as-frontage (M2-45) is an art-side invariant already, not something to invent.
>
> **Persistence is precedented:** ADR 0020 (`PlacedTraps`) established *store only irreducible facts,
> recompute the rest*. A sited building is `(defId, cell, region)` + its mutable state (condition, running);
> its **appearance is recomputed from the Def**, never saved.

| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M2-40 | Bake the wharf-building rig | art-pipeline | Add `wharfBuildingRig` to `RigCatalog`; bake the preset ladder across all 8 facings; export `anchors` alongside the sheets | All 7 presets bake at PPU=32 on the shared ¾ camera; **`anchors` ships as data** (stacks/door/ridge), not transcribed by hand; a building sits true on wharf-kit decking |
| M2-41 | `WharfBuildingDef` — the rig surface as data | lead-architect + economy-sim | One SO per building mirroring the rig axes (`type`/`size`/`body`/`sign`/`dock`/`stacks`…), plus cost, capacity and what it *does* | Authoring a new building = a new asset, no code (ADR 0003); the visual axes and the gameplay axes are **one** schema, so a bigger `size` really is more capacity; ids append-only |
| M2-42 | Buy & site a building (the ownership beat) | gameplay-systems + economy-sim | Purchase from the ladder, site it on wharf frontage, **name it** (the rig's blank sign) | Siting uses the M2-39 interact verb; persists on the ADR 0020 pattern (`defId`, cell, region + state; appearance recomputed); insufficient funds blocks gracefully; the sign carries the player's name for it |
| M2-43 | Buildings run, and wear | gameplay-systems + economy-sim | **Running** state drives lit windows + stack smoke; `weather` accrues as condition; maintenance restores it | You can tell at a glance across the harbour which of your buildings are working; condition decays deterministically and is repaired through the `RepairLedger` pattern; neglect costs throughput, never the building |
| M2-44 | The ladder's rungs do their jobs | economy-sim | **shack** = gear/net store · **storage/`iceHouse`** = the industrial cold store (M2-21's terminus) · **processing/`fishPlant`,`cannery`** = M2-22's salt house/smokehouse home | Each type unlocks the function its preset promises; the ice house is what finally makes holding stock to time the market a strategy; recipes/capacity are data |
| M2-45 | Player-built wharf decking | gameplay-systems + economy-sim | Buy and place `wharfKitRig` tiles over water; edges/corners autotile from neighbours; the deck is the **frontage** buildings site onto | Material **gated by water depth + tidal range** (P1 — a float where it's deep, a quay only where dredged; `Core.TidalExposure`/`WaterLevelAt`, ADR 0009/0014); occupancy saved, **edge flags recomputed at load, never stored** (rule 5); a built wharf is a real dock — boats moor and sell there |
| M2-46 | Bake the wharf tile kit | art-pipeline | Add `wharfKitRig` to `RigCatalog`; bake four materials × edge configurations; retire the flat `WharfDeck` tile | Every material/edge/corner variant bakes; **authored** wharves rebuild from the kit so the player-built version later is the same tiles, not a second system; waterline foam holds |

---

# M3 — Offshore & Enterprise

> **Goal:** open The Banks and turn laborer into owner (the first automation). Sketch-level; depends on M2.

### Epic M3-A — Offshore world & boats (P2/P5) (`world-content` / `gameplay-systems`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M3-01 | The Banks (open offshore grounds) | world-content | Big water, banks/shoals, weather buoy, edge-of-soundings; overnight steaming | Exposure replaces terrain danger; productive marks; set-a-course attaches here |
| M3-02 | Set-a-course fast travel | world-content + gameplay-systems | Plot a course → stylised passage w/ weather/fuel/risk check | First journey hand-sailed; later compressed; never trivializes tide/weather |
| M3-03 | Side Dragger (T4) + Stern Trawler (T5) | gameplay-systems | Offshore-seaworthy hulls; heavy inertia; gate The Banks | Inertia reads (wide turns, long stops); draught locks them out of shallow regions |
| M3-04 | Net / trawl gear + offshore instruments | gameplay-systems | Bulk net hauls; radar/GPS/sounder | Trawl = bulk volume; instruments restore awareness (sets up Smother later) |

### Epic M3-B — Staff & automation (P4 — the heart) (`economy-sim` / `gameplay-systems`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M3-05 | Hiring, wages, morale, skill growth | economy-sim | Recruit crew with skills/traits/wage; payroll on the daily settle | Wages clear on settle; morale from pay/schedule; staff improve on the job |
| M3-06 | AI work routines + policy system | gameplay-systems + economy-sim | Roles run data-driven routines bounded by world rules; player sets policies | A staffed **skipper runs a 2nd boat without you**, obeying tide/weather; policies are standing orders |
| M3-07 | Deckhand / processor / hauler / seller / manager roles | economy-sim | The role ladder from "help" to "stop micromanaging" | Each role automates a former hand job; manager reduces decision load (operate by exception) |
| M3-08 | Automation guardrail tuning | economy-sim + qa-test | Delegated output good-but-not-better than skilled hand-play | Staff take wages + a small quality/efficiency tax; hand-play stays meaningful |

### Epic M3-C — Production chains & contracts (`economy-sim`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M3-09 | Multi-facility production chains | economy-sim | Cannery / reduction plant / pack house; parallel recipes | Gluts become opportunity; chains raise value + stability; throughput/capacity upgrades |
| M3-10 | Reputation & contracts depth + mainland hooks | economy-sim | Standing/freight contracts; distant-market price hooks | Contracts = stable automatable income; rep modulates offers/prices |

### Epic M3-D — Management UX, offline, art/audio, perf (cross-cutting)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M3-11 | Management UIs (dashboard-first, manage-by-exception) | ui-ux | Summary cards + alerts feed; policy-over-clicks | Empire never means more tapping; depth ≤2 taps; thumb-glance management |
| M3-12 | Offline accrual (delegated ops, bounded) | lead-architect + economy-sim | Staffed sites/freight accrue while away, capped | Delegated income accrues to a cap; the *fun* verbs never auto-play; "while you were away" summary |
| M3-13 | Offshore art + crewed-deck sprites | art-pipeline | Big boats, banks, weather spectacle, busy decks | Crew visible on deck (visible progression); big hulls sectioned/atlased; budget held |
| M3-14 | Offshore/industry audio | audio | Engine voices scale with tier; busy decks; lonely offshore | Audible progression (outboard→diesel thrum); offshore loneliness reads |
| M3-15 | Fleet/abstraction perf + save scaling | lead-architect + qa-test | Abstract off-screen fleet; batched shift sim; bigger saves | A multi-boat empire stays cheap; save persists staff/facilities/freight |

### Epic M3-E — Owner-ratified 2026 additions (aquaculture · advanced rendering)
> New design captured 2026 (the "St Peters batch"). All **M3-phased** (advanced/late); design in the design docs,
> **except M3-16a and M3-16, re-phased by the owner on 2026-11-13.** He wrote: *"Lets keep doing work on the village ... i want to add more shellfish harvesting, mussell leases, oysters, scallops ..."*
> (the village is St Peters, which he confirmed), and answered *"Yes, your leans"* to the seat's leans: wild mussels and
> oysters by hand **now** (M3-16a); the first mussel lease **next** (M3-16), once
> [`mussel-lease-and-longline.md`](../docs/design/mussel-lease-and-longline.md) §8 items 2 to 4 are ruled (owed);
> **sea scallops are not in this epic**: they wait for the player trawl loop (the trawl arc out of Rice Point;
> net/trawl gear is M3-04), not the village.

| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M3-16a | Wild shellfish by hand at St Peters (blue mussel + oyster) — **NOW (owner ruling 2026-11-13)** | gameplay-systems + world-content | Pick wild blue mussels and oysters by hand at low water at St Peters, on the clam-dig pattern (M2-32) | Split out of M3-16 and pulled forward by the 2026-11-13 ruling; a **wild hand-gather**, not a lease and not a grown crop; low-water gated like the clam dig; species are data (rule 2) |
| M3-16 | Mussel/oyster aquaculture leasing — **NEXT, after M3-16a (owner ruling 2026-11-13); gated** | economy-sim + world-content | Lease water, set buoys-in-series + grow-ropes, season-grow the crop, harvest at maturity | **Gate:** `mussel-lease-and-longline.md` §8 items 2 to 4 (window + spots, storm damage, season shape) are **owed** and are ruled first. Lease cost + grow-timer + seasonal yield; **harvested from a lease** (not a wild catch roll); P4 owned-production (`fish-and-content` §3.5c + economy/progression docs) |
| M3-17 | Advanced rendering pass (3D-water→2D bake · dynamic + cloud shadows · parallax-underwater) | art-pipeline + lead-architect | Bake 3D water to the 2D surface; sun-driven dynamic shadows; drifting cloud shadows; shallow-water underwater preview | Holds one-perspective + PPU=32 + desktop budget; baked sculpt-light unchanged; shallow preview telegraphs hazards/forage (`art-and-audio-bible` §6.1) |

#### The realness pass (ADR 0027) — ten techniques taken from Unity's HDRP water, every one pixelized
> Owner-flagged 2026-07-28 (*"i can appreciate realness attributes, as long as the end look gets pixelated … i think
> i want reflections too"*). **ADR 0027 is Proposed** — `lead-architect` sign-off gates M3-20/21 (render plumbing) and
> M3-23 (the wave field). M3-18/19 are Tier A and can start on owner ratification alone.
> **Re-ordered 2026-07-28** after the owner named wave variability the priority: **M3-24 (tuning, no code) runs
> first**, and **M3-23 (the spectrum) moves from last to second** — it is the keystone for variance in sizes,
> directions, and crests that build and collapse. M3-21 stays **externally clocked** against the in-flight
> dynamic-wake PRs, not phase-ordered. Order: **M3-24 → M3-18 → M3-23 → M3-26 → M3-19 → M3-20 → M3-22**, with
> M3-21 in parallel. **M3-25 (dispersion) rides with M3-18** — wavelength and speed must land together.
> ⚠️ The re-order brings the Tier B risk forward: M3-23's feel verdict now lands *before* absorption/reflections,
> and a bad verdict stalls the queue behind it. M3-24 exists partly to de-risk that — if the knobs deliver most of
> the ask, M3-23 can be scoped down or deferred again **on evidence**.

| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M3-18 | Wave-field caustics · convergence (Jacobian) foam · sea-state band scaling (ADR 0027 P1) | art-pipeline | Caustics from `WaveFieldSample()` curvature instead of free-running noise; foam where the surface *pinches*, not only where it is tall; band wavelength grows with `_Chop` | `col.rgb`-only, no new uniform; shimmer lines up with the visible swell; crossing trains foam at their intersections; passthrough at strength 0. **Also carries the pixel-grid follow-up** (ADR 0027 "Pixelation"): give layers *deliberately different* grids — foam coarser than caustics — instead of one shared grid every edge snaps to |
| M3-19 ✅ | Seabed absorption — `_SeabedTex` bake + per-channel Beer-Lambert (ADR 0027 P4) — **SHIPPED 2026-07-29** | art-pipeline + lead-architect | Bake the seabed over the `_HeightTex` world rect so the shader composites the bottom itself; `T = exp(−σ·2d)` per channel; `_AbsorptionBands` quantizes | Retires `_ShallowTranslucency`/`_ShallowMinAlpha` and **dissolves §17.3's cancellation by construction**; painted `_DepthRamp` untouched; σ = 0 exact passthrough; headless twins (monotone, red-before-blue, 2× path). Spec: `design/water-rendering.md` §17.7. Bake tool: `Hidden Harbours ▸ Dev ▸ Bake Seabed Texture`, 1.0 MB per region at 512². ⚠️ **Owner still owes the bake** — the feature is inert until a `_SeabedTex` is baked + assigned and `_Turbidity` is dialled above 0 |
| M3-20 ✅ | Object reflections — `HHReflect` renderer list, wave-warped (ADR 0027 P5) — **SHIPPED 2026-07-29** | lead-architect + art-pipeline | Fourth filtered list into `_HHReflectTex`; mirror about the ADR 0026 ground-contact pivot; water shader warps the lookup by `WaveFieldSample()` | **Revisits ADR 0010 addendum 8** on the `IsoFacetHullFeature` precedent; zero-cost-when-idle honoured; reuses shipped `WaterReflection` sea-state curves; point-filtered RT + lookup snapped on the **world** PPU grid (⚠️ screen-snapping crawls on every camera pan); night-lit sources ride the §11.6 post-grade compensation. Spec: `design/water-rendering.md` §26. ⚠️ **Nothing ships reflective** — add a `ReflectiveObject` to a prefab, then raise `_ObjectReflectStrength`. Fidelity probe RULED: a flat mirrored silhouette is enough at PPU 32, no interior mask or self-occlusion needed |
| M3-21 | ~~Advected foam buffer for wake~~ ✅ **SHIPPED 2026-08-01** (ADR 0027 #6) | art-pipeline | Ping-pong RT anchored to a **world** cell grid: advect along the shared wind/current drift, decay on a half-life, inject where hulls work against the water — **horizontally** (speed through the water) **and vertically** (heave rate relative to the wave surface). **Adds** to the existing foam; `BoatWakeEmitter` stays | The 2026-07-29 deferral was **overturned by the owner on 2026-08-01**: *"the hull doesn't create realistic foam when bobbing."* Bobbing churn is a one-boat defect the emitter cannot serve (it keys on speed). Ships **OFF** — `_WakeFoamStrength` 0 **and** no `FoamInjector` in any scene. Live spec: `docs/design/water-rendering.md` §28 |
| M3-22 | Wind fetch from the height map (ADR 0027 P6) | art-pipeline → gameplay-systems | March upwind across `_HeightTex` to a **fixed** step cap; lee shores calm, exposed shores build; visual first, then into the field | ⚠️ Fixed iteration count only — `[unroll]` over a runtime bound is a guarded magenta trap; promotion into the field earns a C# twin + ADR 0018 amendment |
| M3-23 | Spectrum-shaped swell — JONSWAP weighting, directional spreading, wave groups (ADR 0027 P2 ⬆ was P6) | lead-architect + gameplay-systems | Replace flat train weighting in `_WaveFieldParams` so the sea produces **sets**; explicitly **not** an FFT | ⚠️ **Changes what hulls ride** — C# twin, headless determinism tests, ADR 0018 amendment, and an owner **feel verdict** taken against the ADR 0023 hull set. Delivers *variance in sizes* (JONSWAP), *directions* (continuous spreading, not 3 discrete axes) and *crests that build and collapse* (grouping) |
| M3-24 | **Tuning pass — the sea's variability is set LOW ON PURPOSE (ADR 0027 P0, NO CODE)** | art-pipeline + owner | ① **View the sea in a STORM first** — `_OceanSwellStrength` already ramps 0.05 (fog) → **0.16 (storm = its design default)**, so the calm look may be the system working. ② Only then raise `_WindChop` 0.07/0.4, `_Octave3Weight` 0.108/0.3, `_FoamEvolveSpeed` 0.1/0.25 | ⚠️ **This REVISES the owner's own art direction, it is not a bug fix** — `_FbmStrength` sits at 0.035–0.08 in **all 8** mood materials independently. ⚠️ **Edit target differs per prop:** `_FbmStrength`/`_OceanSwell*` are **mood-eased** — edit `Art/Materials/WaterPresets/*.mat`, NOT `Water.mat` (tuning them there does nothing). ⛔ `_FbmScale` 3.26 is **RULED DELIBERATE** (was 3.27 pre-`f2574a4`) — leave it. ⚠️ Never tune `_Chop`/`_Roughness`/`_Flow` — sim-pushed |
| M3-25 | Dispersion — wave speed DERIVED from wavelength, shallow-limited near shore (ADR 0027 P1, rides with M3-18) | art-pipeline → gameplay-systems | Per-octave speeds are hand-set independents (0.09/0.025/0.018) with no link to wavelength; derive `c = √(gλ/2π)`, shallow branch `c = √(g·d)` off the existing read-only depth | Unrelated rates are why a multi-scale sea reads as **stacked sliding layers** not one body. `_DispersionScale = 0` = today's speeds exactly. Waves slow + bunch approaching shore — ⚠️ may partly subsume §5.12's `_ShorewardBias`; **measure, don't assume**. Twin: monotone in λ, shallow branch → 0 at zero depth, branches agree at the transition |
| M3-26 | Capillary ripple band — wind- and steepness-gated (ADR 0027 P3) | art-pipeline | Finest band today is `_WindChopScale` 0.7 = **chop, not ripples**; add a ~0.08–0.15 m octave riding **on** the larger waves, on windward faces only | **Tier A permanently** — a ripple is surface texture, never a force, never in the field hulls ride. ⚠️ **Most alias-prone layer in the shader**: ~3 px at PPU=32, so world-grid quantized + threshold-dithered **and amplitude faded per discrete zoom tier** or it is pure shimmer. **Prototype the zoom fade first — if it can't be made stable, DROP the item** |

### Epic M3-F — Building lifecycle: repair, land, construction, the cannery (`economy-sim` / `world-content`)
> Owner-ruled 2026-08-19. **The ART LANDED FIRST** — the building lifecycle pass gives every iso building
> 7 construction phases and 4 states of dereliction, and four derelict buildings now stand at St Peters as
> scenery. **Full detail, the measured traps, and what the pass does NOT do:**
> [`building-lifecycle-gameplay.md`](building-lifecycle-gameplay.md). Nothing here is started; do not pull
> these before M3 (CLAUDE.md rule 8).
>
> ⚠️ M3-27 makes a building's state the first world fact that is **saved rather than recomputed from
> `(worldSeed, gameTime)`** — a save-format change, so `lead-architect` gates it. And every item inherits the
> pass's one measured trap: an unrecognised state id is *silently ignored* and draws a building in perfect
> repair, so anything reading a state out of a save needs the same refusal the bake already has.

| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M3-27 | Building repair — derelict → sound | economy-sim + gameplay-systems | Pay materials + cash to walk a derelict you own back up the decay ladder, one rung at a time | **P2.** State is SAVED and versioned; one rung per job (`ruin → collapsing → abandoned → neglected → sound`); cost scales with the rung; the art is a sprite swap through the existing kit; an unknown id from an old save is refused, never normalised to `sound` |
| M3-28 | Vacant lots you can buy | economy-sim + world-content | Named, priced parcels the player can own, which then permit building | **P2/P3.** ⚠️ There is NO land-ownership system today (a sweep finds only `BoatOwnerDef`) — this is a Core data-model change, ADR + `lead-architect` gate. A lot is a Def asset with a stable id, not code. The woodland clearing mechanism has to learn about buildings placed at RUNTIME |
| M3-29 | Erect a building phase by phase on a lot you own | gameplay-systems + economy-sim | Commission a build and watch it go up through the kit's seven construction phases | **P4.** The visible build IS the kit's `PHASES` ladder; advance gated on materials + game time, not a menu confirm; a stalled site is a real saved state (decay composes with phase). Depends on M3-28 |
| M3-30 | The cannery restart | economy-sim + world-content | Buy, repair and restart the fish plant that shut when the work went to the mainland — and employ the village | **P2/P3/P4.** Repair first (M3-27); runs on the M3 production-chain machinery, not a bespoke system; **employment must be VISIBLE** — villager routines that start at the cannery door; the village knows the difference; it must be possible to fail (P5) |

---

# M4 — Dynasty

> **Goal:** fleet command + freight empire + full content fill + multi-platform (1.0). Sketch-level; depends on M3.

### Epic M4-A — Commerce tier & fleet (P2/P4 capstone) (`gameplay-systems` / `economy-sim` / `world-content`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M4-01 | Coastal Packet (T6) + Coastal Tanker (T7) | gameplay-systems | The cargo/commerce hulls; tug-assisted docking; tide-window approaches | Ponderous, plan-every-turn; the scale fantasy fully paid off (a tanker dwarfs the dory) |
| M4-02 | The Shipping Lanes + mainland ports + freight | world-content + economy-sim | Lane network, off-map port nodes, freight runs/contracts | Bulk runs clear gluts at a premium; weather/risk along routes; one run can dwarf a week of local selling |
| M4-03 | Fleet command UX | ui-ux + gameplay-systems | Dispatch + direct a fleet (hand-steer optional) | Operate by exception; drop back into a dory for a quiet morning anytime |

### Epic M4-B — Apex frontiers (P1/P5 capstone) (`world-content` / `economy-sim`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M4-04 | Ironbound (storm coast) | world-content | Apex weather + rock-and-reef; rarest/legendary fish | The region that can sink you if you misjudge weather; the keeper NPC; runs parallel to commerce endgame |
| M4-05 | The Smother (fogbank) | world-content | Permanent fog; navigate by instrument/sound; cryptids | Unplayable on compass alone, navigable with radar+GPS; uncanny, optional, unforgettable |
| M4-06 | Legendary / cryptid catches | economy-sim + world-content | The 8 gated, named, memorable catches | Weight 0 until unlocked; long cooldown; one-off market footprint |

### Epic M4-C — Content fill & end-game economy (`world-content` / `economy-sim`)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M4-07 | Full 100-species content fill | world-content + economy-sim | Author the remaining species via the parallel-authoring workflow | Hits the category×rarity allocation; balance dashboard stays healthy; no merge conflicts |
| M4-08 | End-game economy balance + money sinks + prestige property | economy-sim + world-content | Keep late coin meaningful; the Captain's House/estate; upkeep/insurance | Anti-inflation pass; prestige sinks; late-game money still matters |

### Epic M4-D — Multi-platform & 1.0 (cross-cutting)
| ID | Title | Owner | One-liner | Key AC (seed) |
|---|---|---|---|---|
| M4-09 | Desktop/console port (intents → KBM + gamepad) | lead-architect + ui-ux | Map existing intents to mouse/keyboard + gamepad; responsive UI reflow | No separate UI codebase; same info set; cards reflow multi-column; assists carry over |
| M4-10 | Full art/audio fill (outer world + biggest hulls) | art-pipeline + audio | Ironbound/Smother/Lanes grades + T6/T7 sprites + full music/ambience | Outer-world moods land; biggest hulls atlased within texture budget |
| M4-11 | 1.0 perf / save-migration / certification | lead-architect + qa-test | Full-content profiling; old-save migration; store certification | Hits budget at full content; saves migrate; passes platform cert |

---

## Post-1.0 / flex (not scheduled)
- Endless outer-grounds procedural zone (off The Banks/Ironbound).
- DLC / seasonal-event fish (the 8-species flex reserve in the fish allocation).
- Deeper piracy/insurance economy beyond the light version.
- Any design "open question" feature that earns its way in after launch.

## Logged from the yard & landscaping lane (2026-08-20, unscheduled)

Raised rather than built, per rule 8. The yard data model (`YardPlan`, one polygon per property)
leaves room for all three; none of them is asked for yet.

- **Mowing / yard work as gameplay.** A yard's lawn STATE — kept, shaggy, gone to hay — with the
  player able to cut it. The splat design already allows a channel per yard, and the yard kit's
  `kept` axis (0..1, and not a paint fade: it moves paint, posts, tools, weed skirts, bed mulch,
  hedge clip and clump jitter together) is exactly the dial such a feature would drive. Would pair
  with property ownership; P4 (earn it, then automate it) if hiring somebody to cut it is the
  end state.
- **Gates that open and close.** The boundary already cuts a real gap at each gate, in the fence
  art and the collider together, so an opening gate is an animation and a collider toggle rather
  than new geometry. Wants a reason first — a yard the player is meant to be kept out of.
- **Hedges as an alternative boundary.** `YardFence.Hedge` exists as a value and the kit ships
  clipped runs, corners, balls and a cedar screen. What is missing is a ruling on whether a hedge
  blocks the player exactly as a fence does (it can, through the same `PropertyBoundary`) or reads
  as soft cover you can push through.
  ⚠ **Updated by S2 (2026-08-20): the style now BUILDS, and the default it builds is "blocks".**
  `hedgeRun`/`hedgeCorner` are baked and `YardDressing` places them behind a `PropertyBoundary`
  exactly like a fence. Nothing is decided yet because **no yard in either table is `Hedge`** — the
  tables use `None`, `PostRail`, `Picket`, `SplitRail` and `Wire`. The ruling is owed the moment the
  owner sets one, and the art is already there for him to try it with one word.

## Logged from the 2026-08-22 St Peters load (unscheduled)

- **`art-pipeline` · The reflective set is one over its budget on St Peters.** Loading the region
  logs `[ReflectionRegistry] 65 reflectors live, over the 64 cap`
  (`Assets/_Project/Code/Art/ReflectionRegistry.cs:57`, ADR 0027 #8).
  **Nothing is broken and nothing is dropped** — the cap is a *budget alarm, not a truncation*, and
  all 65 reflectors still draw correctly. Post-#599 the scene simply has one more reflective
  building than the number was chosen for, and 64 was picked as "far above any plausible authored
  set" back when a harbour was a boat, a wharf and a treeline.
  **This is a call, not a bug fix**, which is why it is logged rather than done. Either:
  1. **raise `MaxReflectors`** — but with a **measured** cost for the extra filtered-renderer pass
     and RT traffic, not an assumed one, since the constant's own doc-comment is the thing claiming
     the number does not matter; or
  2. **make one building non-reflective** — drop the `ReflectionRegistry.RenderingLayer` bit on the
     cannery, which is the newest arrival and the obvious candidate.

  Not urgent — the alarm is doing exactly what it was written to do, which is refuse to be silent.

## Logged from the gull-splash lane (2026-09-11, unscheduled)

The owner's ask on 2026-09-09 was **"fish react to it landing"**, and that is what shipped (PR 3 of
the seagull arc): a gull coming down on water publishes `GullSplashed` and the visible schools bolt.
Everything below was named by the drop's sidecar (`docs/art/rigs/gameplay/seagullIsoRig.gameplay.json`)
or is an obvious next want, and was **deliberately not built** — either because the thing it attaches
to does not exist in the game yet, or because the owner did not ask for it. Each was checked, not
assumed; the grep is quoted so the next lane does not repeat the search.

**The five flock attractors that have nothing to attach to.** `FLOCK.attractors` names six. Exactly
one — `shoal_surface` (weight 0.5) — points at something this game has, and that one is wired. The
other five are logged here:

- **`gutting` (1.0) — "catch handling on deck".** A `guttingTable` *prop* exists
  (`NineMileCreekDressing.cs:364`) and the character rig has a two-handed bench clip
  (`CharacterVisualDef.cs:125`), but **nothing publishes "gutting is happening here, now"** — there is
  no catch-handling activity with a position and a duration for a bird to fly to. Needs the activity
  first, then one line in `GullFlock.PulledToShoal`.
- **`chum` (1.0) — "discards over the side".** **Zero hits in the codebase.** There is no discard.
- **`open_tub` (0.8) — "fish tub with lid off (fishTubRig.js)".** ⚠ **The lid state the weight is
  conditioned on does not exist, and neither does the tub** — no `fishTub` anywhere in `Code/` or
  `Data/`. The charter's instruction was to wire this *only if* the tote actually has a lid state; it
  has neither a lid nor an object. Not built.
- **`trawler_wake` (0.7) — "stern trawler under way".** `SternTrawler` exists as a *hull*
  (`StPetersBuilder.cs:166`), but there is no wake behind a moving boat — the wake is the water lane's
  PR F — and nothing marks a trawler as under way. Two dependencies, neither landed.
- **`bait_bucket` (0.6) — "bucketRig.js bait".** Bait is flavour text on pot defs
  (`NineMileCreekBuilder.cs:462`) and a named bait shed. There is no bucket object with a world
  position.

**Things the owner did not ask for and that were not built** (rule 8 — logged, not snuck in):

- **A gull stealing a fish off the deck or out of a tote.** Reaches into the player's inventory; the
  dive yield shipped as a *picture* precisely because the owner's ask was about fish reacting, not
  about the player losing anything.
- **Gulls fouling traps or gear.** Same: it costs the player something, and nothing asked for it.
- **The dog reacting to the birds.** Cross-lane, unasked.
- **The rig's true `dive` stoop.** The sidecar's dive yield is rolled at `splash` f2, which is the
  frame the drop names. A bird that *folds and stoops* from height into the strike is a second arrival
  animation and a second chain in the table — an art/rig piece, not a wiring one.
- **The carried-fish sprite.** `dive_yield.catch_rig` names `fishIsoRig2.js` and the catch roll is
  live (p 0.35, herring/mackerel), and a bird that wins the roll **visibly carries it off** — she
  departs the water immediately rather than sitting on it. But she departs *empty-handed on screen*:
  nothing draws a fish in the bill, because that needs a bill-anchored attachment point in the
  seagull's own export, which the drop does not ship. The behaviour is right and the prop is missing.

**And one that is a real gap in the shipped thing:** `FishSchoolPresenter` is the only listener, so a
school that is not currently being presented does not flinch. That is correct for a picture and wrong
the day anything else wants to know a gull hit the water. `GullSplashLog` is already the registry
shape that fixes it (a late consumer reads the log rather than missing the signal) — it just is not
installed anywhere but the presenter yet.

⚠ **Fish bite rates are LEAVE** (owner, 2026-09-09). Nothing above may change the player's bite or
catch probability; every item here moves a picture. If a future lane finds that one of them seems to
require touching the bite roll, that is the signal to stop and ask, not to widen.

## Logged from the owner's world map (2026-09-26, unscheduled)

The owner numbered eight areas of the bay on 2026-09-26. The words, the table and the open questions
are in [`../docs/design/world-map-plan.md`](../docs/design/world-map-plan.md) §8 and §7 Q12–Q21. Each
line below is a later job, **logged, not scheduled**; its phase is proposed in §7 Q18, not decided.

- **The Nine Mile Creek terrain overhaul and its rivers** — *"the same overhaul terrain pass St.
  Peter’s got"*, several rivers for river fish, and the south-shore houses. After St Peters' terrain
  pass 9 (and world-map-plan §7 Q10, Q19).
- **Area 8's water** — the southern fishing grounds south of Nine Mile Creek, reached by sailing
  around St Peters Island. Which scene holds it: world-map-plan §7 Q15.
- **Rice Point's wharf, fleet and staff** — the unused wharf the player comes to own and grow, their
  own fleet with staff stationed there, several houses. P4.
- **Cumberland, the resort, the golf course and the marina business** — the marina purchasable, one
  of several in the game. The place is world-content's; the business is economy-sim's.
- **Charters** — *"Boat charters are an option as a business as well"*. economy-sim.
- **The lighthouse** — marks the harbour channel into the bay outside the city, at the end of the road
  past the resort.
- **The roads** — Nine Mile Creek to Rice Point; north from Nine Mile Creek through Cumberland, past
  the resort, to the lighthouse. Route 91 or a branch: world-map-plan §7 Q17; direction: Q13.
- **Fleets moving between areas, and the seasonal trap moves** — boats move between areas on their
  daily fishing; traps are moved through the season as the lobsters migrate. Joins
  [`settlement-population.md`](../docs/design/settlement-population.md) slice P4.

## Logged from the gulls lane (2026-10-15, unscheduled)

The owner's ask: the gulls followed the centre of the screen, and their sound never stopped. Gulls
now belong to places and hours, and their calls follow them (see `tech-architecture.md`, "Birds belong
to places"). Each item below was found on the way and is **logged, not built** (rule 8).

- **A possible sea-state mismatch.** `EnvironmentService.SeaState01At` (`Environment/EnvironmentService.cs:154-165`)
  samples the wind with the serialized `_activeWindProfile` (:163). `Sample()` (:80-83) uses
  `ActiveWindProfile` (:63-68) instead, which picks a wind-profile asset when one is set, and so does
  `WaveWindAt` (:120-126). With an asset set, the sea state the gulls read ahead can differ from the
  one the rest of the game samples. It is a one-line change in Environment, outside the gulls' files.
- **Only three perches are placed.** `GullPerch` sits three times in a scene, all in `StPeters.unity`:
  two at the cannery and one at the landing. The other key-scene gull pieces stay perch hints until
  their key scenes are banked.
- **No `VisibilityAt(t)`.** `IEnvironmentService` has no such call, so the schedule holds visibility
  at "now" for the length of a flight.
- **Single calls from the pack.** The audio pack could supply single-call clips, or onset marks, for
  the `Gulls` slot. Today each call plays a short stretch of the one clip in that slot, or one of the
  procedural loop's four phrases when the slot is empty.
- **Species files for the `bird.` ids.** Each place lists its birds by species id, and only
  `bird.herring_gull` is written and voiced. The ids do not yet resolve to a species file.
- **Fleet traffic.** Ambient-fleet landings could later drive the wharves' busy hours.
- **Later ideas.** A first-year (brown) juvenile sprite; gulls feeding at night under the cannery's
  lights.
- **Not this job's:** stealing fish, fouling gear, any bite or catch change, the five unattached
  attractors above, the dog, new art or animation.

## Polish (deep backlog)

Small, real, and not worth a branch of their own — pick one up when you are already in the file.
Nothing here blocks anything, and nothing here is a bug.

- **`Route 19` → `Route 91` wording.** The Nine Mile Creek through-road is called **Route 91**
  everywhere the fuel lane touches it (`FuelLadderTests`, `FuelStationContentValidationTests`,
  `NineMileCreekStationTests` — "the Route 91 forecourt"), but the older mainland/roads builder and
  the design docs still call it **Route 19**. One road, two names. Comments and strings only — no
  behaviour, no ids, no data.
  - Code/tests: `NineMileCreekMainland.cs:1031,1063`, `NineMileCreekRoads.cs:120,197`,
    `NineMileCreekMainlandTerrainTests.cs:395`
  - Docs (same sweep, or the rename just moves the inconsistency): `harbour-geography.md:57`,
    `nine-mile-creek-mainland.md:31,56,65`, `world-map-plan.md:77`

  ⚠ Four of these quote the phrase *"the overhead's Route 19"* as what the **owner** called it when
  naming the road from the aerial. If Route 91 is the correction, that attribution is what is being
  corrected — worth one line of confirmation before rewriting the quote, rather than silently
  putting a different number in the owner's mouth.
