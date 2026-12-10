# ADR 0069 — Save v32: the player's pot stacks

- **Status:** Proposed (the project lead granted this save step, and only this one, on 2026-12-10; accepted by
  merging its PR). 0069 is the next number after 0068 on this branch; renumber freely, nothing in code depends on
  the number beyond comments.
- **Owner:** lead-architect
- **Touches:** Core save (`SaveData.PotStacks`, `SaveMigration` v31 -> v32, `PotStackRows.Heal`), Core traps
  (`PlayerPotStacks`, `PotStacksState`), `PotLocker.AddOwned` (a new pot is stowed), Fishing (`PlacedTrapService`
  set gate and haul, `PotDeckWorkController` square-away).

## In plain words

**What gets added to your save.** One list: where his own lobster pots stand, one row per stack: the spot (a wharf
spot, or a boat's deck), the trap, and how many. The pots he owns are still the one number they always were.

**What happens to your existing save.** It loads as before. The first time it loads, the lobster pots he owns and
has not set are stacked on his wharf spot at St Peters (as many as fit; any that do not stay in the locker as
today). His set pots stay on the bottom. Nothing else changes. Tide, wind and weather are still never stored.

**Going back to an older build.** An older build does not know the list; it ignores it, and his pots are all in
the locker again, as they were before stacks.

## Context

The stacks slice (no save change) made his pots physical: carried in both arms, stacked on his deck (which weighs
on the boat through the load ledger, ADR 0068) and on a wharf spot. Every load started empty. The project lead
granted the save step, with three conditions: one list written from the stacks' snapshot, an older save loading
exactly as before, and one tally of owned pots rather than two.

## Decision

1. **One list, one row per stack** (`List<PotStackRecord> PotStacks`: `SpotId`, `TrapDefId`, `Count`). Added in
   v32; the migration step only creates the empty list. Nothing else in the save moves.
2. **Owned stays the truth.** `PotStock` (the pot locker) is what he owns. Each pot is on the bottom
   (`PlacedTraps`), worked on a deck (the transient deck pot), in his arms, on a stack, or else in the locker
   (`PlayerPotStacks.Unplaced` = owned − set − worked − carried − stacked). A stack row never adds a pot.
3. **Written from the snapshot, just before every save** (`SaveSnapshotting`). The live stacks are a session copy;
   the save's rows are replaced from it. A pot in his arms is written back on the stack it came from, else on the
   nearest of his stacks of that trap with room; if none has room it is left out of the rows (still owned, so the
   next load stows it). The live game keeps it in his arms. No held-item kind is added.
4. **The load repair** (`PotStackRows.Heal`, asset-free, idempotent, run at every load): drops null, nameless and
   empty rows; merges a repeat of a spot with the same trap and drops one with another trap; then takes rows off
   from the end until no trap has more pots stacked than he owns and has not set.
5. **Placing an older save's pots is the stacks' job, not the migration's.** The migration cannot know where his
   wharf spot is (that is data). When the game binds to a save, the stacks stow the locker's lobster pots onto his
   wharf spots while they have room; the same happens whenever he comes to own more (`PotLocker.AddOwned`, so a
   purchase, a licence kit or a grant). Only the stacking trap (the one the stack art draws, `trap.lobster`) is
   stowed; the starter crab pot keeps the locker behaviour.
6. **Setting and hauling.** A fresh set takes a pot off the deck stack of the boat he skippers when it has one,
   else from his arms, else from the locker's remainder; a pot on a wharf stack cannot be set from a boat. A pot
   hauled and brought back for good (the deck square-away, or the legacy instant land) goes onto that deck stack
   when it has room, else back into the locker's remainder. The worked deck pot weighs as itself and is not in the
   stack, so a pot is never weighed twice.

## Consequences

- One more list in the save; small (a row per stack, a handful of stacks).
- A save written at a moment when the deck pot is being worked keeps that pot nowhere: as before stacks, it reads
  as in the locker after a load (the deck pot is transient, ADR 0020).
- The licence pot allowance is data (`PlayerPotStacksDef.LicenceTierPots`) and is still not enforced at a purchase,
  exactly as before this step.
- Any later change that bumps the save takes v33.
