# Hidden Harbours — NPCs & Routines

> Module doc. Subordinate to `../vision-and-pillars.md` (CANON). The named core cast, their
> routine system, and the procedural "extras" all serve **P3 (A Living Working Coast)** above
> all, with strong ties to **P1 (The Sea Has Moods)** because routines react to the same tide,
> weather, and clock that drive the world. If this doc contradicts canon, canon wins.
>
> Sibling docs referenced: `world-and-regions.md` (where NPCs live),
> `time-tides-weather.md` (the clock/tide/weather these routines react to),
> `economy-and-business.md` (**hireable STAFF live there, not here**),
> `progression-and-housing.md`, `fish-and-content.md`, `boats-and-navigation.md`,
> and the ADRs `../adr/0002-procedural-vs-handcrafted.md`, `../adr/0003-data-driven-content.md`.

---

## 1. Purpose & the one hard boundary

This doc owns the **people of the coast**: the handcrafted named cast who give the world its
heart and its quests, the routine system that makes them *live* on a 24-hour clock, the
procedural background townsfolk who make the place feel populated, and the relationship/reputation
system that ties the player to them.

**The one hard boundary — NPCs vs STAFF.** There are two completely different concepts that both
look like "a person who works for you," and they must not bleed together:

| | **NPCs** (this doc) | **STAFF** (`economy-and-business.md`) |
|---|---|---|
| What they are | The inhabitants of the world: townsfolk, services, friends, rivals, family. | Employees you *hire and manage* to automate your operation (deckhands at scale, processing-plant workers, fleet captains). |
| Why they exist | P3 — the world feels alive and reactive. | P4 — "earn it, then automate it"; you delegate work you've mastered. |
| Owned by | **This doc** (routines, relationships, dialogue, the core cast). | **`economy-and-business.md`** (hiring, wages, productivity, management UI). |
| Overlap | A *named* NPC can become your *first* hireable deckhand as a story/relationship hook — but the moment hiring/management mechanics are involved, those mechanics are defined in the economy doc. | Generic crew you hire in bulk are STAFF, generated similarly to "extras" but owned by the economy doc. |

This doc may *reference* staff and *introduce* the first hireable character as a relationship
hook, but it does **not** define hiring, wages, or productivity. When in doubt, mechanics of
employment → economy doc; personality, routine, and friendship → here.

---

## 2. The routine system (P3 + P1)

### 2.1 Design goals

- **Everyone keeps a 24-hour schedule** tied to the same in-game clock that drives time, tide,
  and weather (`time-tides-weather.md`). The town visibly runs on its own rhythm whether or not
  the player is watching — shops open and close, the auction fills and empties, the tavern lights
  up at night, fishers leave at dawn and land their catch in the afternoon (P3).
- **Routines react to the world, not just the clock.** The same NPC behaves differently in a gale
  than in calm, at a spring low tide than a neap high, in winter than in summer, on a market day
  than a Sunday (P1). This reactivity is what separates a *living* coast from a diorama of people
  walking fixed loops.
- **Legible, not simulationist.** This is Stardew-grade readability, not a full agent AI. Players
  should be able to *learn* an NPC's habits ("the auctioneer is always at the market mid-morning;
  the shipwright drinks at the tavern after dark") and use that knowledge. Predictability is a
  feature.
- **Cheap on mobile.** Hundreds of potential characters across regions, but only a handful
  simulated in detail at any moment. See §7 (Implementation).

### 2.2 Core concepts

- **Anchors.** Every NPC has a small set of named **location anchors** — `home`, `work`, and a few
  social/utility spots (`tavern`, `market`, `wharf`, `church`, `keeper_lamp`, etc.). Anchors are
  authored points in region scenes (`world-and-regions.md`).
- **Schedule blocks.** A day is a list of **time blocks**, each saying *go to anchor X, do
  activity Y, between times T1–T2*. Activities are lightweight tags (`work`, `sell`, `eat`,
  `drink`, `sleep`, `walk`, `pray`, `mend_nets`, `tend_lamp`) that drive animation, interactability,
  and dialogue context — not a needs simulation.
- **Schedule selection by world-state.** An NPC doesn't have *one* schedule; it has a **prioritised
  list of conditional schedules**. Each tick of the day-planner, the game picks the
  **highest-priority schedule whose condition matches the current world-state** (weather, tide
  phase, season, day-of-week, story flags, relationship). This is the reactivity engine.
- **Day-of-week & calendar.** The canon has four seasons and a ~28-day moon (tide cycle). We layer
  a simple weekday cycle (for market days, a day of rest, tavern nights) on top — owned in spirit by
  `time-tides-weather.md`'s calendar; consumed here. **Market day** and **rest day** are the two
  weekdays that most reshape routines.
- **Needs/activities (light).** We model *activities*, not *needs*. An NPC "eats" because the
  schedule says lunch at noon, not because a hunger meter emptied. This is deliberate: it keeps
  behaviour authored, debuggable, and readable, and it keeps the CPU budget tiny.

### 2.3 Reactivity rules (how the world bends routines)

These are the conditions schedules switch on (P1 made social):

- **Weather.** In a **gale / storm / heavy sea**, fishers *don't put to sea* — they stay ashore,
  mend gear at the wharf, or crowd the tavern; the harbourmaster posts warnings; the lighthouse
  keeper is most active. In **fog / The Smother conditions**, similar. Calm fair weather = normal
  working day. (Weather states from `time-tides-weather.md`.)
- **Tide.** Tide-dependent work follows the water: a **clam-digger works the Drownded Lands only at
  low water** and retreats with the flood; fishers time departures/landings to the tide and the
  Fundy Rips slack windows; the harbourmaster's traffic advice shifts with the tide. Spring vs neap
  changes *who goes where* (spring lows draw diggers far out).
- **Season.** Different fisheries are in season (`fish-and-content.md`), so working NPCs target
  different grounds; winter shortens daylight and drives more tavern time; some routines (festivals,
  certain services) are seasonal.
- **Day-of-week.** **Market day** packs Nine Mile Creek — the auctioneer runs a full auction, the
  town is busy, more "extras" spawn. **Rest day** quiets the working waterfront and fills the
  church/tavern. Tavern nights draw the regulars.
- **Story / relationship.** Story flags can override routines (an NPC is "away" during a quest, or
  appears at a new anchor once unlocked). High relationship can add personal blocks (an NPC invites
  you fishing, keeps a stall slot for you).

A schedule's **condition** is any combination of the above; the planner resolves them by priority.

### 2.4 Pathfinding & movement

- NPCs **path between anchors** along the region's walkable navmesh / tile grid using A* (land) or,
  for working boats, simple waypoint routes on the water. Movement is point-to-point between
  anchors, not free wandering — cheaper and more readable.
- **Off-screen NPCs teleport-resolve.** When the player isn't in the region (or the NPC is far
  off-screen), we don't actually path them — we **snap them to wherever their current schedule block
  says they should be** when they next become visible. The simulation is *positional truth on
  demand*, not continuous. This is the key mobile optimisation (§7).
- **Doors, berths, and tide.** Pathing respects opening hours (a shop NPC can't path inside a closed
  building they don't own) and the tide layer (a foot route across the Drownded Lands flats is only
  passable at low water — the same rule that governs the player, `world-and-regions.md` §7).

### 2.5 Data-shape sketch (schedule as data)

Schedules are **authored data** (ScriptableObjects), not code, per
`../adr/0003-data-driven-content.md`. A sketch of the shape (illustrative JSON-ish; real form is a
ScriptableObject):

```jsonc
// NpcDefinition (ScriptableObject)
{
  "id": "auctioneer_marguerite",
  "displayNameKey": "npc.marguerite.name",        // localization key, not a literal string
  "homeRegion": "nine_mile_creek",
  "anchors": {
    "home":   { "region": "nine_mile_creek", "point": "marguerite_house" },
    "work":   { "region": "nine_mile_creek", "point": "auction_house_podium" },
    "tavern": { "region": "nine_mile_creek", "point": "tavern_corner_table" },
    "church": { "region": "nine_mile_creek", "point": "church_pew_3" }
  },
  "schedules": [
    // Highest priority first; planner picks the first whose `when` matches world-state.
    {
      "id": "storm_day",
      "priority": 100,
      "when": { "weather": ["gale", "storm"] },         // reactivity: no auction in a blow
      "blocks": [
        { "from": "06:00", "to": "09:00", "anchor": "home",   "activity": "idle" },
        { "from": "09:00", "to": "16:00", "anchor": "tavern", "activity": "drink" },
        { "from": "16:00", "to": "22:00", "anchor": "home",   "activity": "idle" },
        { "from": "22:00", "to": "06:00", "anchor": "home",   "activity": "sleep" }
      ]
    },
    {
      "id": "market_day",
      "priority": 80,
      "when": { "dayOfWeek": ["market"], "weather": ["calm", "fair", "breezy"] },
      "blocks": [
        { "from": "05:30", "to": "08:00", "anchor": "work",   "activity": "open_market" },
        { "from": "08:00", "to": "13:00", "anchor": "work",   "activity": "run_auction" }, // service window
        { "from": "13:00", "to": "14:00", "anchor": "tavern", "activity": "eat" },
        { "from": "14:00", "to": "17:00", "anchor": "work",   "activity": "settle_books" },
        { "from": "17:00", "to": "21:00", "anchor": "tavern", "activity": "drink" },
        { "from": "21:00", "to": "05:30", "anchor": "home",   "activity": "sleep" }
      ]
    },
    {
      "id": "rest_day",
      "priority": 70,
      "when": { "dayOfWeek": ["rest"] },
      "blocks": [
        { "from": "07:00", "to": "10:00", "anchor": "home",   "activity": "idle" },
        { "from": "10:00", "to": "12:00", "anchor": "church", "activity": "pray" },
        { "from": "12:00", "to": "22:00", "anchor": "tavern", "activity": "drink" },
        { "from": "22:00", "to": "07:00", "anchor": "home",   "activity": "sleep" }
      ]
    },
    {
      "id": "default",
      "priority": 0,                                    // fallback: always matches
      "when": {},
      "blocks": [
        { "from": "06:00", "to": "08:00", "anchor": "work",   "activity": "open_market" },
        { "from": "08:00", "to": "12:00", "anchor": "work",   "activity": "run_auction" },
        { "from": "12:00", "to": "13:00", "anchor": "tavern", "activity": "eat" },
        { "from": "13:00", "to": "17:00", "anchor": "work",   "activity": "settle_books" },
        { "from": "17:00", "to": "20:00", "anchor": "tavern", "activity": "drink" },
        { "from": "20:00", "to": "06:00", "anchor": "home",   "activity": "sleep" }
      ]
    }
  ]
}
```

And the per-frame planner, in pseudocode:

```
function UpdateNpc(npc, world):
    schedule = SelectSchedule(npc, world)          // highest-priority matching `when`
    block    = schedule.BlockAt(world.timeOfDay)   // which time-block is current
    target   = npc.anchors[block.anchor]

    if npc.region == world.activeRegion and npc.isOnScreenOrNearby:
        # Fully simulated: path them there and play the activity.
        if not npc.AtOrPathingTo(target):
            npc.PathTo(target, respecting = [openingHours, tideLayer, navmesh])
        npc.PlayActivity(block.activity)            // anim, interactable state, dialogue context
    else:
        # Off-screen: don't path. Just record where they "are" for when we need them.
        npc.virtualPosition = target
        npc.currentActivity = block.activity

function SelectSchedule(npc, world):
    for s in npc.schedules ordered by priority desc:
        if Matches(s.when, world):                  // weather, tide, season, dayOfWeek, flags, rel
            return s
    return npc.defaultSchedule
```

The **service window** (e.g., `run_auction`, or a shop's `open` activity) is what the rest of the
game queries to know "is this service available right now?" — so opening hours emerge naturally from
the schedule rather than being a separate system. A player who shows up at the shipwright's at
midnight finds it dark because the shipwright is asleep at `home`, by the same data that drives the
animation.

---

### 2.6 ⭐ WHAT PHASE 1 ACTUALLY SHIPPED (M2-23, St Peters — 2026-08-12)

The engine is built and St Peters' villagers live one full day on it. This section is the **as-built
record**, and where it differs from the sketch above the sketch is the *target*, not the code.

**Shipped — the whole of it is DATA plus one pure function.**

| Piece | Where | What it is |
|---|---|---|
| `RoutineActivity` | `World/Routines` | the four activity tags (`Home` · `Work` · `Errand` · `Recreation`), append-only |
| `RoutineDef` + `RoutineEntry` | `World/Routines` | one asset per villager under `Data/Routines`, id `routine.snake_case`, naming its region with `RegionId`; a region reads its own days through `RoutineCatalog.LoadRegion`; a day is a list of `{StartHour, StationId, Activity, Why}` plus that person's walk speed and departure jitter |
| `RoutineStations` / `RoutineStationEntry` | `World/Routines` | the region's named places — position, stance, optional interior, which lane node it hangs off. **Emitted by the region builder, never hand-placed** |
| `RoutineLanes` + `RoutineLaneTree` | `World/Routines` | the walkable network, and the pure maths that walks it |
| `RoutineSchedule` | `World/Routines` | the pure time maths: which block, how long it has run, how long a walk takes, the seeded jitter |
| `RoutinePlanner` → `RoutinePlan` | `World/Routines` | resolves a def + a region into flat arrays; then `SampleAt(hour)` is pure and allocation-free |
| `VillagerRoutine` | `World/Routines` | the presenter: reads the pose, writes the transform, reveals/hides at a threshold |
| `RegionPassageDef` + `RegionVisitorsDirector` | `World` | an off-stage way between two regions (travel minutes, a landing each side); the visited region gets one visitor figure per person, drawn only while the resolver puts them there. Someone stepping ashore where the camera is looking is drawn only once their walk leaves the view or goes in at a door (`ArriveOutOfSight`, `ArrivalSight`; presentation only, where they are is unchanged) |
| `StPetersRoutines` | `App/Editor` | the island's stations and lanes, all DERIVED; validates both against the terrain |
| `RoutineDefsBuilder` | `App/Editor` | authors the six shipped routine assets from a reviewable table |

**Where the as-built differs from §2.4 and §7, and why.**

- **No A\* and no navmesh. The lanes are a TREE.** §2.4 asks for A\* on a walkable grid. A village's
  lanes radiate from where its life is, so a tree has exactly one path between any two places: nothing
  to search, nothing to allocate, and no tie-break to be non-deterministic about. Two of St Peters'
  three branches are literally the **painted dirt paths the terrain painter already paints**, so a
  villager on them walks on ground the world already draws as walked. The day a village genuinely needs
  a loop, this becomes a graph and gains a documented tie-break rule.
- **No tiers, and nothing "teleport-resolves".** §2.4/§7's three-tier model (active / nearby /
  dormant) exists to avoid ticking off-screen NPCs. Nothing ticks at all: a villager's position **is**
  `f(worldSeed, hourOfDay)`, so an off-screen or another-region villager costs nothing by construction
  and a region loading at 14:20 puts everybody mid-stride on the right leg with no snap. The tiering can
  still arrive as a *presentation* budget (how many bodies are instantiated) without touching this.
- **One schedule, not a prioritised conditional list.** §2.2's reactivity engine (storm day, market day,
  rest day) is the next phase. Every field above keeps its meaning inside a conditional set — a set is a
  list of these plus a `when` — so it grows rather than being replaced. Shipping the matrix first would
  have meant six variants per person with no way to see whether one honest day reads right.
- **Nothing is saved** (CLAUDE.md rule 5), and this deliberately includes mid-stride state. A pause, a
  reload or a region hop recomputes; there is no save-format change.
- **Departure jitter is a PERSONALITY, not noise.** It is seeded from
  `(worldSeed, routineId, entryIndex)` and the day index is deliberately *not* folded in, so the
  postmistress opens a few minutes past eight the same way every morning — which a player can learn
  (§2.1's "predictability is a feature") — and there is no discontinuity at midnight in the block that
  spans it.

**Not shipped, still §2's:** conditional schedules and every reactivity rule in §2.3 (weather, tide,
season, day-of-week, story flags); avoidance/separation between villagers; the procedural extras of §4;
the relationship layer of §5.

---

### 2.7 ⭐ THEY STOP TO TALK — as an OVERLAY, never as a change to the day (2026-08-17)

The Animal Crossing behaviour the owner ruled on (`dialogue-and-knowledge.md` §2): walk up to a
villager and she stops what she is doing and turns to face you. Built alongside the anchored speech
bubble.

**The load-bearing constraint is §2.6's purity, and it is untouched.** A routine is still a pure
function of `(worldSeed, gameTime)`. A conversation does not pause a schedule, shift a departure,
write anything down or touch the save. `ConversationHold` sits *on top* of `RoutinePlan.SampleAt`:

- **Holding.** She stands on the spot she stopped on and faces the player. Her schedule carries on
  without her, which is the point — a long chat makes her *late*.
- **Catching up.** On release the engine asks the clock where she should be **by now** and she walks
  back onto it at her own hurrying speed (`RoutineDef.CatchUpSpeedMultiplier`, per person, because an
  old skipper's hurry is not a clam digger's). She is visibly late and moving fast, and the moment she
  arrives the overlay ends and she is the pure function again — exactly, to the last bit.
- **Nothing persists.** Save/load and determinism never see any of it. `RoutineInterruptibilityTests`
  asserts that flipping every conversation-related field moves no pose by a single bit.

**"Stop if you can" is DATA, not a heuristic.** `RoutineEntry.Uninterruptible` is a flag per *block* —
default off, i.e. everyone stops, because the field records the **exception** and a routine authored
before this existed therefore keeps working. Tick it on a block that must not be interrupted (a lane
crossing, a timed beat). A refused stop is not a refused conversation: she keeps walking and the
bubble travels with her, which reads as *"on my way to the wharf!"*.
> ⚑ **OWNER TASTE, not guessed:** whether an uninterruptible block should also say a one-line
> brush-off is open. It is one authored line per block if the owner wants it, and the refusal path is
> already the place it plugs into.

**Facing is DERIVED, on ground bearings.** She turns through the eight-facing selection using
`IsoGround.BearingDegrees` — the world XY plane is the *squashed* ground plane (ADR 0034), so the
angle is un-squashed before it is taken. The error is zero on the cardinals and peaks at 12.56° near
the diagonals, which is why the tests check the diagonals.

**Range and disengage.** The conversation opens through the existing `Interactable` proximity path;
walking past reach (with hysteresis, so a half-step back is not being hung up on) closes the bubble
and releases her through the presenter's single completion path — no wedged `InteractionGate`.
Conversations indoors work through the same seam: the shelter answer is frozen for the duration, so
a villager cannot blink out of existence mid-sentence because her schedule has meanwhile taken her
out of her own front door.

**Not shipped:** the talk-bounce / emote animation while speaking (§5 Q1 of the dialogue doc) — that
is an art-lane rig ask, and until it lands she simply stands and faces you.

### 2.8 ⭐ A VILLAGER AT A WHEEL — scheduled trips (road fleet PR 5, 2026-09-04)

Owner's ask: *"i want npcs to be able to enter and drive vehicles, lets set up some basic routes."*

**A trip is NOT a routine, and that separation is deliberate.** `RoutineActivity.Drive` is appended to
the tag vocabulary (append-only, index 4) and — like the other four — **nothing branches on it**: where a
machine goes and when is decided by `Vehicles.ScheduledTrip` off its own `VehicleTripDef` timetable.
Making the routine engine drive would give "where is she?" two answers that can disagree, which is
exactly what §2.2's tag rule exists to prevent.

**The engine is the same shape as this one, one body along.** `VehicleTripPlan.SampleAt(hour)` is a pure,
allocation-free function of the clock, like `RoutinePlan.SampleAt`; a block carries a DEPARTURE and no end
hour, like a `RoutineEntry`; the polyline walkers and the day maths both bodies read are now the same
code, moved down to Core (`Polyline`, `DaySchedule`) with this module delegating. A trip differs in
carrying TWO bodies on ONE timetable — the machine on her road and her driver on his few metres of gravel
— and in deriving six of its eight hours from how long each leg takes, so a road the owner lengthens
arrives later rather than teleporting to keep an authored arrival.

⭐ **A machine's heading and a walker's are different conventions**, and the shared primitive hands back a
raw DIRECTION so each caller states its own: a vehicle's is world-XY (`transform.up` is her nose,
the fleet's one convention) and a walker's is a GROUND bearing (the iso squash un-done, §2.6's own law).
They differ by up to 12.5°, and a body posed in the other one's is visibly crabbed.

⚠️ **A trip OWNS its driver's position for the whole day** — his two posts cover the ~22 hours he is not
travelling. So a driver's origin post has to be somewhere he can plausibly stand all day, which is a real
constraint on which villager can drive what: a machine parked beyond walking distance of every post
strands whoever is given it.

⚠️ **Nine Mile Creek still has no routine engine** (§2.6 is St Peters-only): no station table, no lane
tree, no `RoutineDef` asset. The creek's cast is anchored, and a scheduled trip is the first thing there
that reads the clock at all. Standing the routine engine up on the mainland is still its own
world-content lane.

⭐⭐ **A run may HAUL something (PR 6a, 2026-09-07).** Give the timetable a `TowedBodyId` and the day
grows two beats you can watch: the driver walks to the street-side release, the pin goes in and the legs
wind up, and the reverse at dusk (P3 — the coast shows its work). The trailer's own path down the road is
the player's own tow, one computation (`VehicleCouplingMath.FollowStep`), so a 53 cuts a corner exactly
as far for an NPC as it does for you.

⚠️ **There is no towing run at the creek yet, and the reason is ROADS.** A coupled pair cannot pivot in
a bay and a posed body cannot reverse, so both ends of a towing route have to be pull-throughs — she
leaves each bay on the heading she arrived on. The creek's roads are a tree, so every errand doubles
back: all three shipped runs measure 180.0° apart at both bays against the coupling's own 8.53° window.
A turning head at each end of one route unblocks it, and where that route goes is an owner ruling.
`NineMileCreekTowingTests` carries the measurement.

**The three runs the creek ships** (`NineMileCreekTrips`, all geometry derived, all hours on assets):

| who | machine | from | to | out | home |
|---|---|---|---|---|---|
| Wendell Arsenault, the fish buyer | Dually 3500 | the truck park | the buyers' gravel | 04:45 | 20:30 |
| Claudette Boudreau, the chandler | Hightop Van | her verge on Route 19 | the Route 91 pumps | 09:12 | 10:30 |
| Hector Bernard, the outboard man | Cabover Box | Wharf Road's verge by the dory yard | the Route 91 pumps | 14:18 | 16:06 |

**Three, and no more, on purpose** — `municipal-infrastructure.md` §3.4's negative test applies to roads
as much as to lamp posts: a road that reads as TRAFFIC is worse than one that reads as empty, and three
staggered departures from two ends of a village is what "used" looks like.

⚠️ **A village with no car park parks on the verge.** Nine Mile Creek authors vehicle ground only at its
two ends (the truck park, the laydown apron, the buyers' gravel), so the chandlery and the dory yard get
a derived pull-off instead: onto the grass on the driver's side, then a truck's length along it. The
offset is measured against passing traffic — half a carriageway, half a truck, half a metre of air —
because one run's road is another's front step. ⭐ And the leg out of a pull-off must run ALONG the verge
before it merges: aiming it at the road's nearest point parks the machine PERPENDICULAR to the road, with
her 6.7 m length lying across the carriageway and her tail a metre from the centre-line.

### 2.9 ⭐ A DAY THAT LEAVES THE REGION — cross-region routines, slice 1 (owner ask 2026-11-15)

The owner asked that villagers cross scenes for work, fishing and recreation, and that St Peters people
cross the bar to Nine Mile Creek to run errands, only while the bar is open, at an honest pace. Slice 1
is the logic and one example; no scene changed.

- **A block names its region** (`RoutineEntry.RegionId`, empty = the routine's own, so every existing
  asset keeps its meaning). A block whose region differs from the one before it is a **crossing**.
- **A day of the week can differ** (`RoutineDef.WeeklyDays`): on that weekday its blocks replace the
  ordinary day. It must start and end in the routine's own region, so midnight is never a seam. Its
  departures may move up to `DayJitterMinutes` from week to week, seeded from `(worldSeed, npc id, day)`
  and clamped with the person's own jitter so the day can never reorder.
- **A crossing is data** (`RegionCrossingDef`, `crossing.snake_case`, `Data/Regions/Crossings`): a near
  station and a path to the edge passage in the FROM region's frame, and a path from the passage to a far
  station in the TO region's frame. Its time is its length at the block's carrier speed
  (`CrossingSpeedMetresPerSecond`, 0 = their walk). The walker is in the FROM region until the seam and
  in the TO region after it, so **at every instant they are in exactly one region**.
- **The resolver** (`RoutineLegs` / `RoutineItinerary`) is a pure function of (routine, game time, seed,
  gate). A crossing asks `GameServices.CrossingGate` (Core `ICrossingGate`, always open until the
  tide-window slice) and waits at the near end while it is shut; a crossing pushes any later departure
  that falls before its arrival; one day of carry covers a crossing past midnight.
- **Presence**: `VillagerRoutine` asks the resolver only for a routine that ever leaves its region (every
  other villager runs exactly the code it did). While the resolver puts them elsewhere they are hidden and
  cannot be talked to; on a crossing in this region they are placed on the crossing path.
- **The rest of a crossing day here is an ordinary day's blocks** (`RoutinePlanner.OwnRegionStops`): each
  block keeps its doing's own place (a band part's spot, a bar place) and its arrive-by, exactly as
  `ResolveStops` makes them, so Junior plays from his own guitar spot on a Wednesday night as on any other
  (`JuniorCreekDaysTests`, 40 seeds x 7 days).
- **The example**: Junior Poirier's Wednesday — over the St Peters bar on the quad (5.5 m/s) at 08:30 to
  the Nine Mile Creek landing, fuel and the week's order at 10:30, back over at 11:30, a late dinner at 13:30, then the
  afternoon tide as any day. The bar as the game draws it is about 600 m from the bar head to the Nine Mile
  Creek landing (about 300 m on each side of the seam): six game hours on foot at his 1.35 m/s, about an
  hour and a half on the quad.
- **The creek's two stations** (`NmcRoutineStationsPatch`, root `NmcRoutineStations` in `NineMileCreek.unity`):
  `station.nine_mile_creek.bar_landing`, where the bar's axis meets the drawn coastline at the foot of the bar
  road, dry above spring high (the crossing's path ends there, so a tide-shut bar holds him ashore, not on the
  crest); and `station.nine_mile_creek.fuel_stop`, beside the forecourt's gas hose nearest the store.
- **Not yet**: the real bar window off the tide (a gate implementation), Nine Mile Creek's lanes for a
  visitor (so he is computed there but not drawn), the quad and cart as drawn carriers with real
  capacity, the supply arithmetic, and tide-aware departure hours.

### 2.10 ⭐ A SPEAKER WHO READS THE WEATHER (first-week slice 12, 2026-11-24)

- **What**: Basil Samson, the St Peters wharf watcher, ends every conversation with his read of TODAY'S
  wind: where it is from (nor'east, sou'west), how hard, whether it builds or eases by afternoon, and
  what that means for a man in a rowing dory. It teaches reading the wind (P1) with no HUD text.
- **Always true**: `WeatherRead` asks Core's wind law (`IWaveWindSource`) for the day's wind around the
  read hour and the outlook hour and only chooses words for what it gets. Nothing is saved; the pick of
  words is a hash of (worldSeed, day). His read of the wind stands all day.
- **The air** (from day 8, `AirFromDay`): on a day whose wind is fair, a short view when he is asked (fog, or rain
  or snow as thick) or a day of Hard Winter gives other outlook lines. So the same day can get another line when fog
  comes in or lifts. In thick air each says he can't see far and to leave the dory, in winter each speaks of the
  cold, and a wind that will be too much for a dory is always said outright. Of the night, of a wind that is here or of
  one that is past he says the same as in clear air, whole, and adds in thick air that he can't see far. Tests ask this
  of every line.
- **Data**: one `WeatherReadDef` per speaker (`weather_read.basil_samson`, next to his dialogue): the
  hours, the band edges in m/s (light air, breeze, fresh, too much for a dory, gale), the compass words
  and a handful of now and outlook lines per band. A `DialogueDef` opts in through its `WeatherRead`
  field; empty means nothing changes.
- **Not yet**: the tide in his read, a placed harbour wind vane for him to look at.

---

## 3. The handcrafted core cast

Fourteen named characters, sized and placed to match `world-and-regions.md` (the bulk live and work
in **Nine Mile Creek**; the **uncle** anchors the opening in **Coddle Cove**; the **lighthouse keeper**
holds the lonely end of the world at **Ironbound**). They are warm, weathered, North-Atlantic
working people — not quirky cartoons. Each entry gives **role · personality · daily-routine sketch ·
relationship to the player · questline/service hook.**

> Note on the uncle: Ned is the **departed figure who anchors the opening** — present at the very
> start (the tutorial / handover), then lost, with his memory and unfinished business threaded
> through the early game. You inherit his **cottage** in Coddle Cove and his memory; he still anchors
> the opening as required. **(Owner-ratified 2026 change — see the reconciliation block below.)**
>
> **St Peters opening + dropped inherited-dory (owner-ratified 2026, DECIDED — `../vision-and-pillars.md`
> §5.8, `world-and-regions.md` §6.0).** The arc is now **St Peters Island → [walk the tide-gated
> sandbar] → Nine Mile Creek (buy cod licence + rod; buy + repair a damaged dory) → Coddle Cove (sail
> the repaired dory home; home base).** The M1 opening described below (Aunt Ginny + Ned's logbook at
> Coddle Cove) is the **stand-in**; when St Peters is built (M2), the **start and onboarding relocate**
> to the island's **school**, and the **dialogue/onboarding system is reused, not rebuilt** — **no NPC
> here is deleted**.
> **✅ Reconciliation RESOLVED for the buy-and-repair beat (2026 — onboarding relocated to St Peters).**
> The owner **dropped the "inherit Uncle Ned's dory" framing**; your first boat is now a **plain damaged
> dory bought and put right**, not handed down. *(Amended 2026-11-23, superseding the 2026-07-25
> Nine Mile Creek wharf reading: she lies **beached on St Peters**, is **sold by Basil Samson**, and the
> player **mends her himself** at the island slip. The first week is St Peters alone, and **Ginny's
> word** at the island gate opens the way to Nine Mile Creek — canon §5.3/§5.8, ADR 0062.)* The onboarding has now
> been **relocated to the St Peters opening and reworked into the earned/buy-and-repair beat** (the
> dialogue/onboarding *system* was reused, not rebuilt, exactly as required): **Aunt Ginny** is placed at
> the St Peters island start (anchored by the cottage — no routine yet, that's M2) teaching the new loop,
> and **Ned is now a remembered presence** — his **letter** on the island, *no inherited dory* — read in
> place of the old Coddle-Cove logbook. The onboarding nudge walks the new arc end-to-end (dig clams →
> cross the bar → Nine Mile Creek cod-licence + rod → buy + **repair** the dory → sail home; *the 2026-11-23
> amendment reorders it to the island: rod, buy + mend the dory, cod licence, fish from her, Ginny's word,
> then the bar — a later onboarding task*). Content is **data**:
> the cast is authored as `NpcDef` + `DialogueDef` assets under `Data/NPCs` (one entity per file, stable
> ids `npc.aunt_ginny` / `npc.ned_letter`, `dialogue.ginny_first` / `dialogue.ned_letter`). The cottage +
> memory remain inherited. *(The legacy Coddle-Cove `WorldStrings` conversations are kept as a fallback —
> nothing is deleted — but the St Peters opening drives the data-driven path.)*
> **Still open for the M2 pass (not resolved here):** the *final* home of **Aunt Ginny** across the full
> arc — the St Peters **school** (with a real daily routine) vs the Coddle Cove hearth (§3.4). For the
> greybox opening she is simply **anchored** at the island start. **Intent:** *one* teaching-aunt and *one*
> (now **earned**) dory, placed to serve the arc.

### 3.1 Uncle Ned Coddle — *the one who left you everything*

- **Role:** Your late uncle; the man whose **cottage** (and memory) you inherit. The emotional origin
  of the game. Present in the opening hours (the handover / tutorial), then gone. *(The dory is no
  longer inherited — it is bought damaged and repaired at Nine Mile Creek; canon §5.8 and the reconciliation
  block above.)*
- **Personality:** Gruff, dry-humoured, endlessly capable; loved this coast more than he ever said.
  Taught by doing, not telling. The kind of man the whole harbour quietly respected.
- **Daily routine (opening only):** Up before dawn, out in the dory on the cove, in by afternoon to
  mend gear on the wharf, an early evening pipe on the cottage step, asleep with the gulls. His
  rhythm *becomes the rhythm the game teaches you*.
- **Relationship to player:** Family and mentor. The reason you're here. His absence is felt at the
  cottage, in his half-finished logbook, in neighbours' stories.
- **Hook:** The framing questline — **"Ned's Unfinished Lines."** His annotated charts, debts,
  half-mended traps, and a promise or two he didn't keep become a thread of small quests that
  gently introduce every system and every named NPC ("your uncle would've wanted…", "Ned owed me a
  favour…"). His logbook doubles as the player's early tutorial journal.

### 3.2 Marguerite Faye — *the auctioneer*

- **Role:** Runs the **fish auction** at Nine Mile Creek — the human face of the market
  (`economy-and-business.md`).
- **Personality:** Quick, sharp-tongued, fair to a fault, misses nothing. Has called every catch on
  this wharf for thirty years and can read a hold at a glance.
- **Daily routine:** Opens the market before dawn, runs the auction through the morning (full
  auction on **market day**), settles the books midday, a drink at the tavern at dusk, church on
  rest day. No auction in a gale.
- **Relationship to player:** Your gatekeeper to good prices. Starts brisk and transactional; warms
  into a shrewd ally who tips you off to demand swings as your standing grows.
- **Hook (service):** Selling at auction; later, **better fees, market intel, and priority slots**
  as relationship rises. Questline: **"Reading the Room"** — she teaches you to time the market
  (ties to supply/demand in `economy-and-business.md`).

### 3.3 Captain Reuben Stout — *the harbourmaster*

- **Role:** **Harbourmaster** of Nine Mile Creek — berths, port rules, forecasts, safety.
- **Personality:** Steady, weather-beaten, paternal; a former offshore skipper who's seen men not
  come back and takes the sea's danger seriously (P5). Slow to spook, impossible to bluff.
- **Daily routine:** Office at dawn, walks the wharf assigning berths and checking lines, posts the
  **forecast / storm warnings** (`time-tides-weather.md`), watches the harbour mouth in bad weather,
  tavern for one quiet pint at night. Most active and most stern when a blow is coming.
- **Relationship to player:** Your safety net and reality check. Issues warnings you ignore at your
  peril. Becomes a gruff protector who'll send a tow if you ground (ties to rescue,
  `boats-and-navigation.md`).
- **Hook (service):** **Forecasts, tide/berth info, and tow/rescue** when you're stranded. Questline:
  **"The Watch"** — earning his trust unlocks better forecasting (barometer/radio access) and,
  eventually, his old offshore charts.

### 3.4 Aunt Ginny Coddle — *the keeper of the home*

- **Role:** Ned's sister (your aunt) in **Coddle Cove**; the warm hearth of the home harbour and the
  player's softest landing.
- **Personality:** Kind, practical, fierce when she needs to be; feeds you whether you want it or
  not; the keeper of family memory and the one person who'll tell you the truth gently.
- **Daily routine:** Garden and kitchen at dawn, tends the cove cottages and neighbours through the
  day, on the step at dusk, early to bed. Rarely leaves the cove — she *is* home.
- **Relationship to player:** Family. Your emotional home base; cooks, mends, encourages, grieves Ned
  with you. The person you return to.
- **Hook (service):** Home comforts — **cooking/restoring, storage at the cottage, and the early
  tutorial of the home base** (`progression-and-housing.md`). Questline: **"Ned's Memory"** — she
  parcels out his story and his keepsakes as you prove yourself, the warm counterpart to his
  practical logbook.
- **St Peters reconciliation (phased M2 — see the §3 note):** Aunt Ginny is the natural **teaching
  aunt** of the St Peters prologue (compass + hand skills at the island **school**, the
  onboarding-that-relocates). Whether she *moves* with the player from the island to the Cove, or the
  island has her early and the Cove keeps the hearth version, is the **flagged reconciliation** to
  settle when M2 is scheduled — **do not resolve it silently**. Intent: one teaching-aunt, no
  duplicate.

### 3.5 Silas Boyne — *the shipwright*

- **Role:** Runs the **shipwright's yard** in Nine Mile Creek — boat purchase, repair, and upgrades
  (`boats-and-navigation.md`); the gatekeeper of the boat ladder (P2).
- **Personality:** Taciturn, perfectionist, talks more easily to hulls than to people; deeply proud,
  a little lonely. Will not sell you a boat you can't handle yet, and says so plainly.
- **Daily routine:** In the yard from early, planking and caulking all day (hammering you can hear
  across the harbour), a slow pint at the tavern after dark where he finally loosens up.
- **Relationship to player:** Your enabler of *tangible growth* — every rung up the boat ladder
  passes through Silas. Starts gruffly skeptical; becomes a craftsman who takes pride in outfitting
  you. The first big purchase from him is a P2 milestone.
- **Hook (service):** **Buying/upgrading/repairing boats** up the canon ladder (Dory → Punt → Cape
  Islander → … → Tanker). Questline: **"A Boat Worth Her Salt"** — restoring a derelict hull with him
  (a possible discounted/unique boat) teaches the upgrade system and earns a friend.

### 3.6 Odette Tranchemontagne — *the gear-shop owner / chandler*

- **Role:** Runs the **chandlery / gear shop** in Nine Mile Creek — rods, lines, traps, nets, bait,
  charts, and small equipment.
- **Personality:** Bright, chatty, mercantile in the friendliest way; knows what everyone bought and
  why; a magpie for new gear and gossip. The town's unofficial information exchange.
- **Daily routine:** Opens the shop mid-morning, works the counter through the day, restocks at dusk,
  tavern with the regulars. Busiest on market day; opens late on rest day.
- **Relationship to player:** Your outfitter and the warm, low-stakes face of progression — new gear
  unlocks new fishing. Easy to befriend; a reliable source of rumours and leads.
- **Hook (service):** **Gear/bait/trap/chart purchases and upgrades** (ties to `fish-and-content.md`
  methods and the chart layer in `world-and-regions.md` §4.1). Questline: **"Word on the Wharf"** —
  her gossip seeds many other NPCs' quests; she's the hub that points you outward.

### 3.7 Wallace "Wally" Pike — *the rival skipper*

- **Role:** A successful, ambitious **rival fisher** working the same grounds — the competitive
  needle of the living coast (P3, P5).
- **Personality:** Cocky, charismatic, not actually a villain — a sharp operator who got here first
  and lets you know it. Big laugh, sharp elbows, grudging respect underneath.
- **Daily routine:** Out early to the best marks (often beating you to them), lands a fat catch in
  the afternoon, holds court at the tavern at night. In a gale, he's the loud one daring others to
  go out — and the one who sometimes shouldn't.
- **Relationship to player:** Friendly rivalry that the player can steer toward respect or
  resentment. He benchmarks your progress (he's always a rung ahead early, then you catch him). A
  redemption/respect arc, not an enemy to defeat.
- **Hook (questline):** **"The Same Water"** — a running series of informal contests (biggest catch,
  fastest Rips transit, first to the new grounds) that pace the player against a peer, with a
  late beat where the rivalry turns to partnership or hard-won respect. Can foreshadow regions
  (he's been to the Banks before you).

### 3.8 Bram Tiller — *the tavern keeper*

- **Role:** Keeps the **tavern** in Nine Mile Creek — the town's social hub and the night-time heart of
  the living coast (P3).
- **Personality:** Warm, unflappable, a good listener with a long memory; everyone's confessor.
  Keeps the peace, knows everyone's troubles, never repeats them to the wrong person.
- **Daily routine:** Preps in the afternoon, runs the tavern from dusk till late (the one place that
  *fills* at night and in storms), sleeps in, light mornings. Busiest in foul weather, when the
  fleet stays ashore.
- **Relationship to player:** Your social anchor in town — where you meet NPCs, hear rumours, and
  decompress. Befriending Bram opens the social map of the whole cast.
- **Hook (service):** The tavern as **social/quest hub** — meeting point, rumour board, hot meals,
  morale. Questline: **"Last Call"** — helping Bram keep the tavern afloat (a community-stakes story)
  and using it as the board where many other NPCs' quests surface.

### 3.9 Mother Edie Vance — *the lighthouse keeper*

- **Role:** **Lighthouse keeper** at **Ironbound** — the lone human presence at the dangerous end of
  the world (`world-and-regions.md` §6.7).
- **Personality:** Weathered hermit, sparing with words, encyclopedic about the outer waters; half
  myth to the townsfolk. Not unfriendly — just long alone, and worth the effort to know.
- **Daily routine:** Tends the **lamp** at dusk and through the night (her most important hours),
  sleeps by day, keeps the light against the storms, watches the weather no one else dares. Her
  routine inverts the town's — awake when the sea is most dangerous.
- **Relationship to player:** A late-game mentor for the deadliest waters. Reaching her at all is an
  achievement (you need a weather-capable boat). Earns you survival knowledge of Ironbound and the
  Smother.
- **Hook (service/quest):** **"The Lamp and the Lost"** — gaining her trust yields her
  **hand-annotated charts of Ironbound and a route into The Smother** (the relationship-gated charts
  named in `world-and-regions.md` §4.1), plus tips on legendary fish and surviving the storm coast.

### 3.10 Harlan Boudreau — *the processing-plant owner*

- **Role:** Owns the **marine-supply / fish-processing plant** in Nine Mile Creek — the value-add /
  refining gateway (`economy-and-business.md`); the canon's "marine-supply/processing-plant owner."
- **Personality:** Shrewd, smooth, ambitious; a legitimate businessman who plays hardball and respects
  anyone who plays it well. Not crooked — just relentlessly commercial.
- **Daily routine:** At the plant early overseeing the line, lunches with buyers, works contracts in
  the afternoon, dines well. Busiest after the fleet lands; market day is his big day.
- **Relationship to player:** Your bridge from *catching* to *business* (P4) — buys raw catch in
  bulk, processes for value-add, and later contracts with your operation. Starts as a buyer; becomes
  a business peer (or a tough negotiator) as you scale.
- **Hook (service/quest):** **Processing/refining catch and bulk contracts** (the value-add economy,
  `economy-and-business.md`). Questline: **"Value Added"** — learning the refining chain and securing
  supply contracts; the on-ramp toward the freight/commerce endgame and the Shipping Lanes.

### 3.11 Pearl Tobin — *the first deckhand (hireable)*

- **Role:** A young, eager local from near Coddle Cove — the **first crew member the player can take
  on** as a relationship-and-story hook. *(Hiring/management mechanics: `economy-and-business.md`;
  her personality, routine, and bond: here.)*
- **Personality:** Keen, capable, a touch reckless; desperate to prove herself and get off the wharf
  and onto the water. Knew and idolised Ned. Loyal once you earn it.
- **Daily routine (before hire):** Hangs around the Coddle Cove / Nine Mile Creek wharves looking for a
  site, helps mend gear for coppers, watches the boats come in, tavern's quiet corner at night. After
  hire, her routine merges into your operation.
- **Relationship to player:** Your **first step from laborer toward owner** (P4) — the first person
  who works *with* you, then *for* you. A warm mentor-becomes-mentee arc that personalises the move
  into management.
- **Hook (quest/service):** **"A Site on Your Boat"** — a small questline to earn her trust and take
  her on as crew (introducing the *concept* of crew before the full STAFF system in
  `economy-and-business.md`). She can grow into a skipper of one of your boats in the fleet endgame.

### 3.12 Father Tomas Le Bris — *the parson / community keeper*

- **Role:** Keeps the **church/meeting house** in Nine Mile Creek and tends the town's spiritual and
  communal life — weddings, funerals, festivals, the rest-day gathering.
- **Personality:** Gentle, wise, quietly funny; carries the town's griefs (he buried Ned). A
  steadying presence who knows everyone's history and judges no one.
- **Daily routine:** Morning prayers, visits the sick and lonely through the day, leads the rest-day
  service, presides over **seasonal festivals**, evening reflection. His calendar marks the town's
  ceremonial rhythm.
- **Relationship to player:** The keeper of community and continuity; officiates the milestones and
  connects you to the town's heart. A source of comfort and of the town's collective memory of Ned.
- **Hook (quest/service):** **Festivals and community events** (seasonal town-life beats that make
  the coast feel inhabited, P3) and a grief/closure thread around Ned. Possible long-term:
  relationships/marriage and town-celebration arcs run through him.

### 3.13 Iris Halloran — *the buoy-tender / coast-tech* (instruments & the Smother)

> The Smother is now Bell Bank (owner, 2026-12-24). See the names table in [`vision-and-pillars.md`](../vision-and-pillars.md) §5.3.

- **Role:** Tends the **buoys, range markers, and navigation instruments** of the Banks, and is the
  town's expert on **sounders, radar, and fog navigation** — the technical key to the late-game
  instrument regions (`world-and-regions.md` §6.8, `boats-and-navigation.md`).
- **Personality:** Precise, curious, a tinkerer who trusts instruments over superstition; fascinated
  by **The Smother** where others are frightened of it. Dry wit, deep competence.
- **Daily routine:** Out servicing buoys and markers on fair days (a working-boat waypoint route),
  in her workshop calibrating gear on foul ones, late nights chasing fog data. Her routine tracks the
  weather closely (she's busiest before and after storms).
- **Relationship to player:** Your gateway to **instrument navigation** and thus to the Smother (the
  late-game instruments gate, canon). Befriending her demystifies the fog and unlocks the tech to
  brave it.
- **Hook (service/quest):** **Sells/installs sounder & radar-class instruments** and the
  **chart/route into The Smother** (complementing the keeper's hand-annotated route). Questline:
  **"Voices in the Fog"** — calibrating an instrument run into the Smother; the uncanny capstone's
  human on-ramp.

### 3.14 Old Joachim Furey — *the retired master & lorekeeper*

- **Role:** A retired offshore **master fisherman** who's worked every ground from the Sunkers to
  Ironbound — the living memory and informal mentor of the fishery; keeper of the coast's lore and
  legends (ties to legendary fish, `fish-and-content.md`).
- **Personality:** Garrulous, mischievous, prone to tall tales that turn out to be *mostly* true;
  proud, generous with hard-won knowledge to anyone who'll sit and listen. Knew Ned since they were
  boys.
- **Daily routine:** Morning walk along the wharf watching the fleet leave, whittling/mending on a
  favourite bench, holding court at the tavern by afternoon, early home. A fixture of the harbour's
  daily rhythm (P3).
- **Relationship to player:** The warm mentor-at-large — fills in the world's history, points you to
  legendary catches and hidden spots, and shares the unwritten lore the shops can't sell. A bridge
  to Ned's generation.
- **Hook (quest/service):** **Lore, tips, and legendary-fish leads** — his stories seed
  "white-whale" quests for rare/legendary species across the Banks, Ironbound, and the Smother.
  Questline: **"Tall Tales"** — chasing down whether his impossible fish stories are real (often the
  bread-crumb trail to legendaries in `fish-and-content.md`).

### 3.15 Core-cast summary table

| # | Name | Role | Home region | Primary hook |
|---|------|------|-------------|--------------|
| 1 | Uncle Ned Coddle | Departed uncle / origin | Coddle Cove (opening) | "Ned's Unfinished Lines" (framing) |
| 2 | Marguerite Faye | Auctioneer | Nine Mile Creek | Selling + market intel |
| 3 | Capt. Reuben Stout | Harbourmaster | Nine Mile Creek | Forecasts, berths, rescue |
| 4 | Aunt Ginny Coddle | Home keeper (family) | Coddle Cove | Home base + Ned's memory |
| 5 | Silas Boyne | Shipwright | Nine Mile Creek | Boat ladder (buy/upgrade) |
| 6 | Odette Tranchemontagne | Chandler / gear shop | Nine Mile Creek | Gear/bait/charts + rumours |
| 7 | Wallace "Wally" Pike | Rival skipper | Nine Mile Creek / at sea | "The Same Water" rivalry |
| 8 | Bram Tiller | Tavern keeper | Nine Mile Creek | Social/quest hub |
| 9 | Mother Edie Vance | Lighthouse keeper | Ironbound | Outer-water charts (Ironbound/Smother) |
| 10 | Harlan Boudreau | Processing-plant owner | Nine Mile Creek | Value-add + contracts |
| 11 | Pearl Tobin | First deckhand (hireable) | Coddle Cove | First crew (→ economy doc) |
| 12 | Father Tomas Le Bris | Parson / community | Nine Mile Creek | Festivals + closure on Ned |
| 13 | Iris Halloran | Buoy-tender / coast-tech | Nine Mile Creek / Banks | Instruments + route to Smother |
| 14 | Old Joachim Furey | Retired master / lorekeeper | Nine Mile Creek | Legendary-fish leads |

That is **14 named NPCs**: family (Ned, Ginny, plus Pearl as near-family), the town services
(auctioneer, harbourmaster, shipwright, chandler, tavern, parson, processor, coast-tech), the social
spice (rival), and the two lonely outer-edge mentors (lighthouse keeper, retired master). The mix
covers every service the game needs while keeping the town feeling like a real small community.

---

## 4. The procedural "EXTRAS" generator (P3)

Named NPCs give the world a heart; **extras** give it a *crowd*. The goal is a coast that feels
**populated and working** without authoring a hundred people — a busy market, dock workers shifting
crates, other skippers' boats coming and going, churchgoers on rest day, drinkers in the tavern at
night (P3). Extras are **flavour, not function**: they fill space, react to the world, and are
mostly non-interactive or shallowly interactive.

> **Extras vs STAFF — do not confuse.** Extras are *ambient background population* owned here. The
> *generic hireable crew* you employ in bulk (deckhands, plant workers) are **STAFF**, owned by
> `economy-and-business.md`. They may be generated with the *same techniques* described below (name
> pools, appearance variation), but a STAFF member is a managed employee with productivity and wages;
> an extra is set dressing. When an extra is "promoted" into something you hire, it crosses into the
> economy doc.

### 4.1 What the generator produces

- **Background townsfolk** wandering Nine Mile Creek (shoppers, gossipers, kids, churchgoers).
- **Dock/wharf workers** loading, unloading, mending nets, pushing barrows on the public wharf.
- **Other skippers & working boats** — ambient boat traffic on the water (entering/leaving harbour,
  working the grounds, transiting the Rips at slack) that makes the *sea* feel inhabited too, not
  just the town.
- **Auction/market crowd** on market day; **tavern regulars** at night; **clam-diggers** on the
  Drownded Lands at spring low.

### 4.2 How they're generated

- **Name pools.** Procedural names drawn from authored **Maritime/North-Atlantic name pools**
  (given-name + surname lists with the right regional flavour — Acadian-French, Irish, Scots,
  English Newfoundland blends, matching the canon vernacular). Generates plausible names like
  "Cyril Mercer," "Brigid Aucoin," "Ezra Crewe" without anyone authoring each. Name pools are
  localizable data assets.
- **Appearance variation.** A **layered paper-doll** system: a body/skin base + interchangeable
  sprite layers (hair, hat/sou'wester, oilskins/sweater/apron, boots, beard, a few palette swaps),
  combined randomly within **role-appropriate sets** (a dock worker gets oilskins and boots; a
  market shopper gets a coat and basket). A handful of layers combinatorially yields plenty of
  distinct-looking people on a tiny art budget (mobile-friendly, `art-and-audio-bible.md`).
- **Schedule templates.** Extras don't get bespoke schedules; they're assigned a **role-based
  schedule template** (`dock_worker`, `market_shopper`, `tavern_regular`, `churchgoer`,
  `clam_digger`, `ambient_skipper`) — the same conditional-schedule shape as named NPCs but shared
  across many instances, with light per-instance randomisation (start time jitter, which anchor in a
  set). Templates obey the same **reactivity rules** (§2.3): dock workers thin out in a storm,
  market crowds swell on market day, clam-diggers appear only at low water, ambient skippers stay in
  harbour in a gale. This is what makes the *crowd* feel like it reads the sea, not just the named
  cast.
- **Spawn budget & pooling.** Extras are spawned to a **per-region population budget** (e.g., N
  visible at once, scaled by region + time + weather + market day) from an **object pool**, and
  despawned/recycled as the player moves or the scene changes. They are ephemeral — not persisted as
  individuals between sessions (a dock worker today need not be the same one tomorrow), which keeps
  save data and memory tiny.
- **Shallow interactivity.** Most extras offer **ambient barks** (short, flavourful, context-aware
  one-liners pulled from pools — "Mind the tide's turning," "Wally's hold was full again, the
  show-off") rather than real dialogue trees. A few can be **lightly transactional or quest-relevant
  on demand** (a dock worker who'll sell you info, a digger who marks a clam bed) — but anything with
  persistent state or employment is promoted to a named NPC or to STAFF.

### 4.3 The authored↔procedural seam for people

Mirroring the world doc's seam (`world-and-regions.md` §3): **regions author "population anchors and
budgets"** (where crowds gather, how many, which templates), and the **extras generator fills them**.
A market square authors "up to 20 `market_shopper`/`tavern_regular` extras, peaking on market day,
none in a storm"; the generator pours plausible people into that bucket. Identity (named cast) is
authored; scale and variety (the crowd) is procedural — exactly the canon principle.

---

## 5. Relationship & reputation system

Two linked tracks, kept deliberately modest in scope and tied to pillars (no sprawling sim):

### 5.1 Personal relationships (with named NPCs)

- **A relationship/friendship level per named NPC** (a small points/heart-style scale, Stardew-legible
  — canon borrows Stardew's NPC-relationship skeleton, §4). Raised through **interaction**: chatting
  daily, completing their questlines, **helping with their work** (a tide-time favour, a needed
  catch, a delivery), and **gifts** (NPCs have liked/disliked items — fish, gear, processed goods —
  giving the catch economy a social outlet).
- **What it unlocks (kept concrete and pillar-serving):**
  - **Service improvements** — better auction fees/intel (Marguerite), better forecasts and rescue
    priority (Reuben), discounts/unique boat work (Silas), gear deals and leads (Odette), processing
    terms (Harlan).
  - **Gated content** — the relationship-locked charts (Edie's Ironbound/Smother charts; Iris's
    Smother route), legendary-fish leads (Joachim), the first crew member (Pearl).
  - **Story & warmth** — personal questlines, deeper dialogue, the Ned-memory threads (Ginny, Tomas),
    and town belonging.
  - **Long-term life beats** — festivals, and optionally companionship/marriage arcs via Father Tomas
    (scope-flagged; confirm with `progression-and-housing.md`).
- **Decay is gentle or absent.** Per the cozy promise (P5 / anti-pillar "not a grim survival sim"),
  relationships should not punish absence harshly — at most a soft, slow drift, never a grind to
  maintain. Friendship is a reward, not a chore.

### 5.2 Town reputation / standing (with the community as a whole)

- **A town-standing track** representing your reputation across the Sablewick Banks as a whole,
  separate from individual friendships. Raised by **landing good catches, fulfilling contracts,
  helping in community events/crises (a storm rescue, saving the tavern, a festival), and generally
  being a reliable presence** — and dented by failures that matter to the community (a botched
  contract, leaving someone in trouble).
- **What it unlocks:** **access and opportunity** — better contracts (`economy-and-business.md`), the
  right to buy certain property (`progression-and-housing.md`), respect from the rival (Wally),
  invitations to community events, and a general sense that the coast has come to *count on you*. It
  is the macro-expression of "earning your place" that the whole game is about (P2, P3).
- **Reputation as P4 enabler.** Standing is also a soft prerequisite for the **business/commerce
  endgame** (the Shipping Lanes' "business unlocks" gate, `world-and-regions.md` §6.9) — the town has
  to trust you before it lets you run its freight. This ties reputation directly into "earn it, then
  automate it."

### 5.3 Mechanisms summary

| Mechanism | Affects | Pillar | Owned/defined where |
|-----------|---------|--------|---------------------|
| Daily chat / dialogue | Personal relationship | P3 | Here |
| Gifts (liked/disliked items) | Personal relationship | P3 | Here (item likes); items in `fish-and-content.md` / `economy-and-business.md` |
| Helping with NPC work / favours | Personal relationship | P3, P4 | Here (hook); mechanics in relevant doc |
| Completing questlines | Personal + town | P2, P3 | Here (hooks); systems in relevant docs |
| Landing catches / fulfilling contracts | Town standing | P2, P4 | Town effect here; contracts in `economy-and-business.md` |
| Community events / crises (rescue, festival) | Town standing | P3, P5 | Here (events) + relevant docs |

Keep it tight: **two tracks, a handful of inputs, concrete unlocks, gentle decay.** Resist the urge
to build a relationship sim; build a relationship *layer* that makes the living coast feel like it
knows you.

### 5.4 As built: gifts, slice 1 (owner ask 2026-11-15)

"Some items can be gifted to npcs and npcs have preferences." What shipped, and what did not:

- **What can be given.** Catch he has: a fish by the gill, a handful of clams, and since 5.7 the same
  catch in his pails and his storage. It is giftable unless its species says otherwise
  (`FishSpeciesDef.Giftable`, default on), read through Core's `IGiftableFacts` so the world layer never
  names Fishing. Tools and pails themselves are never offered. Food is not an item he holds on main
  yet, so it has no flag; when it is, it answers through the same seam.
- **How it is offered.** Facing a villager you have MET (her completion flag is set) with something
  giftable, the press opens the interaction chooser: **Talk** first and selected, and a **Give
  &lt;item&gt;** row per item type beneath it ("Give Atlantic Cod (3)"; 5.7). Confirming the default
  talks and nothing moves; only picking a Give row gives. With nothing giftable there is no list and the
  press talks at once. A bare press never gives. The popup always names Talk. Her opening conversation
  is never skipped by a fish in your hand. Talk in the list is the owner's call (confirmed 2026-11-17).
  The faced villager is handed to the chooser as one thing (`ConversationChoice`) through
  `InteractChooser.OpenUnregistered`, whose confirm re-checks reach, facing and availability but not
  registration; a Give row re-reads what he has at the confirm.
- **The chooser switch.** With `GameConfig.InteractChooserEnabled` off, gifting is unreachable by
  design: there is no list to pick Give from, and a bare press never gives, so the press only talks.
- **Tastes are data** on the villager's `NpcDef.Gifts`: loved / liked / disliked by item id and by
  item tag (`catch`, and the fish category in snake case: `shellfish`, `inshore_groundfish`,
  `pelagic` ...). An id beats a tag; on a tie between tags the warmer wins. Nothing authored = she takes
  anything politely. The pure rule is `GiftRule`.
- **One gift per person per game day** (`GiftConfig.GiftsPerNpcPerDay`). A second gift that day is
  declined kindly and the catch stays in your hand. **Runtime only, not saved**: reload on the same
  day and she will take one more. Persisting it needs a save field, deferred while v22/v23 are in
  flight.
- **She says how she took it**, one line in her bubble, never a number or a heart: her own words for
  that reaction if she has them, else the shared lines on `GiftConfig`, picked by the game day.
- **What it moves.** An accepted gift records a relationship event, player to her
  (`GiftLoved +8`, `GiftLiked +4`, `GiftNeutral +2`, `GiftDisliked -3`, never rivalry; the owner's rows
  on the relationship config), applied at the next `ApplyDay` like every other event (nothing calls `ApplyDay` yet, and the graph is
not saved: relationships slice 2), and publishes
  `GiftGiven` (npc, item, reaction, day) on the EventBus for anything else that wants the moment.
- **First tastes authored:** Aunt Ginny loves cod (Ned's chowder), likes shellfish, dislikes green
  crab. Junior Poirier loves striped bass, likes pelagics, dislikes soft-shell clams (he digs them all
  day). Basil Samson loves haddock, likes inshore groundfish, dislikes cunner and tomcod (bait).

### 5.5 As built: gifts, slice 2 (the whole cast)

- **Every person has tastes.** All 27 people on `Data/NPCs` (everyone you Talk to; Ned's letter and the
  Rice Point wreck are Read things and take nothing) now love something, dislike something, and like a
  category or two. Each says all four tastes (loved, liked, neutral, disliked) in their own words; the
  shared lines on `GiftConfig` remain the fallback for a villager added later and for the refusal and
  declined-today answers nobody has overridden. A few tastes are written to rub against each other:
  Rene loves mackerel and Dougie, who shares his gable and tins pelagics all day, does not; the oyster
  man does not want oysters and the shopkeeper loves them; Sam and Rose like any catch at all.
- **The daily limit** is per person, per game day (the clock's day index), from
  `GiftConfig.GiftsPerNpcPerDay`. **Saved since v24** (5.6).
- **Still owed:** food and other items as gifts once they are items he can hold (the Give rows read
  catch only); the relationship graph applied and saved (relationships slice 2). (The pail and deck-tray
  pictures now refresh the moment a gift leaves them: 5.7.)

### 5.6 As built: gift days saved (v24 rows wired)

- `GiftLedger` binds to the live save object (`GameServices.Save.Current`), the catch record's pattern:
  binding loads `SaveData.NpcGiftDays` (the latest day's rows; a duplicate keeps the larger count, a row
  with no person or no count is skipped), and every accepted gift writes its person's row back. Only the
  current day's rows are kept: the first look on a new day drops the old ones, so the list never grows
  past the cast. A new game or another loaded save is a new object, so the ledger starts from its rows.
- Reloading on the same game day now remembers who has had their gift. A v23 save loads with no gift
  history. Nothing else is saved for gifts: the relationship event a gift records goes to the
  relationship service, whose graph is not saved yet (relationships slice 2).

### 5.7 As built: give from anywhere he keeps things (owner rule 2026-11-17)

The owner's rule: Give only shows what the player has, whether in his hands, in his backpack or in his
storage containers; with several of the same type it gives one of that type, unless he picks the action
again.

- **Where it looks** (`GiftInventory`, all through Core): his hands (the loose catch, then a pail he has
  picked up), then what he carries on his person (the belt pail, `GameServices.PlayerHold`; there is no
  backpack in the game yet, and when there is it answers here), then his storage containers
  (`PlayerStorage`, a new Core list: the persistent boat hold, registered by the travel coordinator, and
  Ginny's freezer, which registers itself). Region scenes' dev boats are not his and are not listed.
- **One row per item type.** Talk first and selected, then "Give Atlantic Cod" per giftable type, with a
  count when he has more than one anywhere: "Give Atlantic Cod (3)". Types are listed in the order first
  met on that walk, so what is in his hand comes first. The chooser's row cap
  (`GameConfig.InteractChooserMaxRows`, 6 by default) bounds the list: Talk plus five types; any further
  types are not shown until there is room.
- **One per pick.** A Give pick gives exactly one: from his hands first, then what he carries, then
  storage. Picking Give again gives another, under the same daily limit (one per person per day by
  default, so a second pick that day is declined kindly and nothing moves). Nothing giftable anywhere =
  no list; the press talks.
- **Taking one out of a container** uses the Core rebuild (`IHold` has no partial remove, the
  `SellService` / `CatchDisposal` pattern). A container whose capacity could not take the rest back (a
  belt pail whose gear is gone) is skipped, so a gift never loses catch.
- **The pictures follow the gift.** The pail picture (`HoldCatchFillSource`, Art) and the deck tray
  (`DeckContainerPresenter`, Boats) re-read their hold on `GiftGiven` as well as on a catch, a sale or a
  dump, so a fish he gives from the pail or off the boat leaves the picture the moment it is given.
  Subscribed on enable, unsubscribed on disable, event-time only
  (`GiftRefreshesContainerPicturesTests`).

### 5.8 As built: relationships grow and are saved (relationships slice 2, owner 2026-12-04)

"Yes build relationships properly, save change is fine." What shipped (ADR 0067):

- **The day applies.** At each midnight (`DayStarted`) `RelationshipDays` applies the day's recorded events,
  so a stage crossing is announced as `RelationshipStageChanged` the morning after. No clock, no dice.
- **Talk counts.** Every Talk with a person records `Talked`, player to her. The rule row on the relationship
  config makes it count once a day however often he talks: 1 point a day, so **ten days of talking to the same
  person makes her an Acquaintance** (from 10), 35 a Friend and 70 Close by talk alone. Gifts (5.4) now move
  too, on top: a loved gift is worth eight days of talk. Missed days only delay; nothing decays (5.1).
- **Saved since v29.** The strengths of every pair go in the save after each midnight and are laid over the
  shipped seeds on load. A save from before v29 loads everyone as seeded. Today's talk and gifts are applied
  at midnight, so a sleep (the save) carries them and a quit in the middle of a day loses that day's.
- **Still nothing on screen.** No number, bar or heart (the 2026-11-14 ruling). The first reader of a stage
  is the tavern's stair gate (its own branch); talk, routines and prices do not yet change with a stage.
- **Still owed:** the other event kinds (worked together, shared employer restored, custom given and
  diverted, introduced) are raised by nothing yet; helping with work and questlines (5.3) have no hook; town
  standing (5.2) is not built.

---

## 6. Dialogue approach (high level)

- **Data-driven & localizable from day one.** All dialogue is **data, not hard-coded strings**, keyed
  by localization IDs (`../adr/0003-data-driven-content.md`); the cast's display names and every line
  reference keys (see the `displayNameKey` in §2.5). Mobile ships in multiple languages; English is
  one locale, not the source of truth baked into logic.
- **Context-aware line selection.** An NPC's current line is chosen from a **pool filtered by
  context** — who they are, their **current activity** (the schedule block), **world-state** (weather,
  tide, season, market day), **relationship level**, and **story flags**. The harbourmaster says
  different things in a gale than in calm; the auctioneer greets a stranger differently than a trusted
  regular; everyone reacts to a spring low or a nor'easter. This is dialogue as another expression of
  the living, reactive coast (P1, P3) — the same world-state that bends routines also bends what people
  *say*.
- **Layered content depth.** Three tiers: **ambient barks** (one-liners, especially for extras and for
  named NPCs in passing), **conversational dialogue** (greetings, relationship-gated chat, reactive
  remarks), and **scripted questline dialogue** (authored beats for the core-cast hooks in §3).
- **Lightweight structure, room to grow.** Start with **simple branching / pooled lines** (Stardew-grade),
  authored as data assets per NPC, with the schema able to grow toward conditions, variables, and
  small choice trees without re-architecting. A node/graph dialogue tool can sit on top of the data
  later; the *format* is the commitment now, not a heavy engine.
- **Voice & tone.** Warm, weathered, grounded, lightly salted with the canon Maritime/Newfoundland
  vernacular (sunkers, rips, drownded, nor'easter, the banks) — *flavour, never caricature* (canon
  §5.1). Each named NPC has a consistent voice (Marguerite clipped and sharp; Joachim rambling and
  tall-tale; Reuben terse and steady) defined alongside their data.

---

## 7. Implementation notes

(Engineering shape only; defers to ADRs and sibling docs for specifics. Mobile-first per canon §5.6.)

- **Everything is a ScriptableObject.** `NpcDefinition`, `ScheduleDefinition`, `ScheduleTemplate`
  (for extras), `DialoguePool`/`DialogueSet`, name pools, and appearance-layer sets are all authored
  data assets (`../adr/0003-data-driven-content.md`). Designers add/edit NPCs and schedules without
  touching code.
- **Schedule = data, planner = code.** The conditional-schedule structure in §2.5 is pure data; a
  small **`RoutinePlanner`** system evaluates `SelectSchedule → BlockAt → target anchor` each tick
  (or less often — see below) and drives movement/animation/interactability. World-state inputs
  (time, tide phase, weather, season, day-of-week) come from the time/tide/weather sim
  (`time-tides-weather.md`) via a shared read-only world-state struct.
- **Tiered simulation for mobile.** Three tiers keep CPU/memory tiny:
  1. **Active (on-screen / current region):** fully simulated — pathfound movement, animation,
     interactable, dialogue.
  2. **Nearby (current region, off-screen):** schedule evaluated but **no pathfinding** — snapped to
     the current block's anchor (`virtualPosition`), ready to "pop in" correctly when seen.
  3. **Dormant (other regions):** not ticked at all; their position is *computed on demand* from
     schedule + clock the moment the player enters their region. NPCs are **positional truth on
     demand**, not a continuously running crowd. (§2.4)
- **Pathfinding.** A* on the region navmesh/tile grid for land NPCs; **waypoint/spline routes** for
  ambient working boats (cheaper than full nav on water). Pathing is **point-to-point between
  anchors** (not free roam), respects **opening hours and the tide layer** (`world-and-regions.md`
  §7), and is only ever run for **Active**-tier NPCs. Cap concurrent pathfinding queries; stagger
  re-paths; use a low planner tick rate (e.g., re-evaluate schedules a few times a game-hour, not
  every frame).
- **Extras = pooled & ephemeral.** Extras spawn from an **object pool** to a per-region/time/weather
  **population budget**, use **shared role templates** and the **layered paper-doll** for variety,
  emit **pooled barks**, and are **not persisted** between sessions. (§4)
- **Save data is light.** Persist per **named** NPC: relationship level, story/quest flags, and any
  unlocked-state. Do **not** persist extras or moment-to-moment positions (positions are recomputed
  from schedule + clock on load). Town standing is a few scalars. This keeps the save small and the
  load fast on mobile.
- **Localization-first text.** All names/dialogue via localization keys; no literal player-facing
  strings in code or logic (§6).
- **Anchors authored in scenes.** Location anchors (`home`, `work`, `tavern`, `keeper_lamp`, etc.)
  are placed in the region scenes (`world-and-regions.md` §9) and referenced by id from NPC data, so
  the same NPC data is scene-portable and designer-editable.

### 7.1 As built: a day that depends on the sea and the sky (beach life)

The first conditional days (the §2.5 idea) are the people of St Peters using their beach.

- **A day is a list of stops.** `RoutinePlanner.ResolveStops` turns a `RoutineDef` into stops (hour,
  station, tag); `RoutinePlanner.BuildFromStops` turns stops into the walked plan. A stop may hang
  off a lane junction by its own approach path, and two stops on the same strand are walked between
  directly. The authored day is those two steps with nothing in between.
- **One seam varies the day.** `VillagerRoutine` asks `IRoutineDaySource` once per game day for
  that day's plan; null means the authored day. The answer must be a pure function of the day, the
  world seed and the at-time environment, and must agree with the authored day at midnight, so
  nothing is saved and a load at any hour finds everybody where they would have been.
- **Beach life is data.** A `BeachDef` (`Data/Beaches/`, id `beach.*`) is the sand as lines running
  from above the highest tide down to the water: spots to stand, a walk along the tide line, and the
  flats the ebb bares. A `BeachActivityDef` (id `beachactivity.*`) is one thing people do there and
  its gates: hours, seasons, tide level, wind, sea state, fog, a chance per day, and how far above
  the water people keep. `Resources/BeachLifeLibrary` lists them in priority order.
- **Only free time is given to the beach.** An activity replaces a `Recreation` block and nothing
  else, so work, meals and sleep stay where the authored day has them. The gates are asked across
  the whole stay: people leave at the hour the weather turns or the tide comes over the flats, and
  everybody stands above the highest water of their stay plus the activity's clearance.
- **The water is entered on purpose, by data.** A `Wade` activity leaves the dry sand, stands in
  the shallows of a `Shallows` line and follows the edge as the tide moves it, then comes back out.
  Each standing place is found for the water at the time they stand there, and none is taken if the
  water over the ground would pass `DeepestWadeMetres` before they could be back on dry sand.
- **An activity can wait on art.** `WaitsOn` (a swim animation, a prop) keeps an authored activity
  in the library but out of the day; clearing the field is the whole of turning it on.
- **A gathering is one decision for everybody.** A `Gather` activity (a supper on the sand, an
  evening fire) is on or off for the whole village by one roll of the day, and its place is found
  once, from the activity's own hours, on a `Gatherings` line: everybody with free time stands in a
  ring round the same middle, facing it. At most one gathering is on in a day (the first in the
  library that is on).
- **The thing in the middle is read from the day's plans, not remembered.** While anybody is there
  (and for `CentreLingersMinutes` after, for a fire) `BeachLifeDirector` keeps one object at the
  middle and asks Core's `GroundPropPresentation` seam to draw it: the sprite sorted with the world
  and, when `CentreIsLit`, a glow that fades in with the dark. World names no Art type.
- **People talk at a gathering.** `BeachActivityDef.Talk` holds short exchanges; one is had per
  gathering, chosen by the day from those whose speakers are all standing there, as the same
  ambient bubbles the two-handers use. It waits while a `ConversationDef` exchange has the floor.
- **What the sim does not have yet.** No rain (fog and a rough sea stand for a poor day) and no
  temperature (season and hour stand for warmth).

---

## 8. Open questions / decisions deferred

- **Relationship depth & marriage/companionship.** Do we ship Stardew-style romance/marriage (via
  Father Tomas, §3.12), and with whom of the cast? Scope-sensitive; confirm with
  `progression-and-housing.md` and the roadmap before committing art/dialogue. (§5.1)
- **How interactive should extras be?** Pure flavour (barks only) vs occasionally transactional
  (sell info, mark a spot)? Risk: making extras too useful blurs the line with named NPCs and STAFF.
  Recommend starting barks-only and promoting specific needs to named NPCs. (§4.2)
- **Pearl's promotion path into STAFF.** Exactly where the hand-off happens between "named friend you
  crew with" (here) and "managed employee/skipper" (`economy-and-business.md`) needs a clean seam so
  she doesn't exist in two systems at once. Co-design with the economy doc. (§3.11, §1)
- **Reactivity richness vs authoring cost.** How many conditional schedule variants per named NPC is
  worth it? (Storm + market + rest + season + festival + relationship could explode the authoring
  matrix for 14 NPCs.) Need a sensible default set + only the high-value overrides. (§2.3)
- **Planner tick rate & path budget tuning.** Exact off-screen tick cadence, concurrent-path caps,
  and extras population budgets per region are **profiling-driven** on target mobile hardware; the
  tiers (§7) are the architecture, the numbers are TBD. 
- **Day-of-week / calendar ownership.** This doc assumes a weekday cycle (market day, rest day) layered
  on the canon seasons + moon. Confirm whether the calendar (and which day is market/rest) lives in
  `time-tides-weather.md` and is merely consumed here. (§2.2)
- **Cross-region NPC travel.** A couple of NPCs (Iris servicing Banks buoys; the rival at sea) move
  between regions. Confirm whether any *named* NPC needs to be simulated *across* a region boundary
  at once, or whether dormant-tier snapping is always sufficient. (§7)
- **Festival/event system home.** Father Tomas's seasonal festivals (§3.12) and community crises imply
  a town-event system. Does it live here (as NPC-driven routines/events) or in a dedicated
  events/progression doc? Flag for the roadmap. (§5.2)
- **Final name/voice pass.** Surnames and voices above are a first authored pass; run a consistency +
  localization + cultural-sensitivity review with the narrative pass (and reconcile with the
  named-place inventory in `world-and-regions.md` §10).
