# ADR 0067 — Save v29: relationships grow and are saved

- **Status:** Proposed (owner 2026-12-04: "yes build relationships properly, save change is fine"; he accepts
  this ADR by merging its PR). 0065 may be free on main; 0067 is used to stay clear of branches in flight.
  Renumber freely; nothing in code depends on the number beyond comments.
- **Owner:** lead-architect
- **Touches:** Core save (`SaveData`, `SaveMigration`, new `SaveRowsV29.cs`), Core relationships (new
  `IRelationshipPersistence`, new `RelationshipDays`, `RelationshipService`, `RelationshipEventKind.Talked`),
  the relationship config asset (one rule row), the world's interactor (records a talk).

## In plain words

**What gets added to your save.** One list: how every pair of people in the web of ties stands, the player
included. Two names and a hidden number per pair. The number is never shown (owner ruling 2026-11-14).

**What happens to your existing save.** It loads as before, and everyone stands as the game seeds them, as if
the player had not yet got to know anyone. Nothing else changes. Tide, wind and weather are still never stored.

**Going back to an older build.** An older build does not know the list; if it saves a v29 file, everyone goes
back to seeded and everything else stays.

## Context

Relationships slice 1 (owner ruling 2026-11-14) built the web as deterministic arithmetic with a persistence
seam (`RelationshipGraph.Snapshot` / `Restore`) and left two things for slice 2: nothing called
`ApplyDay`, so recorded events (gifts) never moved anyone, and nothing was saved. npcs-and-routines.md §5.3
names daily chat as the first input to a personal relationship; the owner wants a Stardew-paced grind.

## Decision

### 1. The day tick

`RelationshipDays` (Core, self-installing like `CatchRecords`) listens on the `EventBus`:

- `DayStarted` (once per midnight, every midnight a rest sleeps through included): `ApplyDay()` on
  `GameServices.Relationships`, which announces each `RelationshipStageChanged`; then the web's snapshot is
  written into `ISaveService.Current`. Once a day, never per frame. No clock read, no randomness.
- `GameLoaded` (a load or a new game): the web is rebuilt from the seeds and the save's rows laid over them.
  A restore seeks the clock without replaying days, so nothing is applied on load.

The save seam is a separate optional interface, `IRelationshipPersistence` (`Snapshot`, `Restore`), so
`IRelationshipService` keeps its shape (the stair gate's `Stage(PlayerId, keeperId)` read is unchanged) and test
fakes of it compile unchanged.

### 2. Talk

`RelationshipEventKind.Talked = 9` (append-only). The world's interactor records one, player to that person,
whenever a Talk with a person (an `NpcDef` of kind Talk with an id) begins. The rule row's per-pair daily cap
makes it count once a day however often he talks. Shipped row: 1 point a unit, cap 1, never rivalry. With
Acquaintance from 10, ten days of talking to the same person makes them an Acquaintance; Friend (35) and
Close (70) take 35 and 70 by talk alone, sooner with gifts (the slice-1 gift rows, now applied). No decay
(§5.1: "gentle or absent"): a missed day only delays.

### 3. The field (appended to `SaveData` after `Photos`)

| Field | Type | Default |
|---|---|---|
| `RelationshipPairs` | `List<RelationshipPairDto>` | empty |
| `RelationshipPairDto.A` | `string` (person id, sorts first) | `""` |
| `RelationshipPairDto.B` | `string` (person id, sorts second) | `""` |
| `RelationshipPairDto.Strength` | `int` | 0 |

Shared world state, not per player: the player stands under `RelationshipGraph.PlayerId` for the whole crew.

### 4. Migration and repair

`if (SchemaVersion < 29) { RelationshipPairs = new(); SchemaVersion = 29; }`. Load repair (every load,
asset-free, idempotent): drop null rows, rows missing an id or naming one person twice; put each pair's ids in
ordinal order; keep the first row for a pair; keep rows in pair order. Never changes a strength; the graph
clamps to the config's bounds on restore.

### 5. Not saved

Events recorded since the last midnight. Sleep (the save) crosses midnight before it writes, so it carries
them; a mid-day quit loses that day's talk and gift movement. Saving the queue would need a second list and
a way to stop a mid-day apply from doubling a daily cap; not worth it now.

## Consequences

- One bump, one list; a few dozen rows at most today (three seed ties plus one row per person he has talked
  to or given to).
- Any other change in flight that also bumps the save must renumber to v30.
- Opening a v29 save in an older build loses the standing.
- Still not built: anything that READS a stage to change talk, routines or prices (the stair gate is the first
  reader, on its own branch); custom given/diverted, worked together, shared employer restored and introduced
  are still raised by nothing; town standing (§5.2).
