# ADR 0069 — Save v32: the player's pot stacks

- **Status:** Proposed. On 2026-12-10 the project lead answered "Yes allow it" to "a save step so your trap stacks
  are remembered and tied to the traps you own": this save step, and only this one. Accepted by merging its PR. 0069 is the next number after 0068 on this branch; renumber freely, nothing in code depends on
  the number beyond comments.
- **Owner:** lead-architect
- **Touches:** Core save (`SaveData.PotStacks`, `SaveMigration` v31 -> v32, `PotStackRows.Heal`), Core traps
  (`PlayerPotStacks`, `PotStacksState`), Player (`PotStackHands` "Bring a pot out"), Fishing (`PlacedTrapService`
  set gate and haul, `PotDeckWorkController` square-away).

## In plain words

**What gets added to your save.** One list: where his own lobster pots stand, one row per stack: the spot (a wharf
spot, or a boat's deck), the trap, and how many. The pots he owns are still the one number they always were.

**What happens to your existing save.** It loads exactly as before. Every pot he owns and has not set is in the
locker, and he can set it from any boat in any region, as today. Nothing moves onto a stack by itself, at a load or
at a purchase. When he wants a stack, he stands at his wharf spot at St Peters and chooses "Bring a pot out": each
press takes one pot from the locker onto the stack. His set pots stay on the bottom. Tide, wind and weather are
still never stored.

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
   nearest of his stacks of that trap with room; if none has room it is left out of the rows (still owned, so it is
   in the locker after a load). The live game keeps it in his arms. No held-item kind is added. A deck that is not
   live is never written above the count that was read for it.
4. **The load repair** (`PotStackRows.Heal`, asset-free, idempotent, run at every load): drops null, nameless and
   empty rows; merges a repeat of a spot with the same trap and drops one with another trap; then takes rows off
   from the end until no trap has more pots stacked than he owns and has not set. When a deck becomes live (its
   room is known), a row above that room is trimmed to it; the trimmed pots are in the locker, never lost.
5. **A pot reaches a stack only by his own act.** Nothing is stowed at a load, at a bind or at a purchase: an older
   save and a bought pot behave exactly as before this step (in the locker, settable as before). At his wharf spot
   he may "Bring a pot out": one locker pot of the stacking trap (`trap.lobster`, the kind the stack art draws)
   onto the stack per press. This is where the licence allowance applies: the pots out of the locker (set, worked,
   stacked, in arms) may not pass the tier's allowance. There is no "Put a pot away"; taking a pot off a stack and
   setting it is how a stacked pot goes back to work.
6. **Setting and hauling.** A fresh set takes a pot from the acting player's arms (the caller always passes his
   save key), else off the deck stack of the boat he skippers, else from the locker; a pot on a wharf stack cannot
   be set from a boat. A lobster pot hauled and brought back for good (the deck square-away, or the legacy instant
   land) goes onto that deck stack when it has room and an owned pot is left in the locker to put there; any other
   trap (the crab pot) goes to the locker. A load never puts a previous session's worked pot into the new save. The
   worked deck pot weighs as itself and is not in the stack, so a pot is never weighed twice; every deck being
   worked is counted (the counts are summed, none replaces another).
7. **His pot leaves his arms only through the stacks.** The generic put-down and stow paths refuse it; it is
   stacked, set over the side, or written back at a save.

## Not saved

- The pot in anyone's arms (written back onto a stack at a save; a load finds it there).
- The worked deck pot (transient, ADR 0020; it reads as in the locker after a load).
- The licence tier. It is player progress, but no save field is granted for it, and the licence he holds in the
  save (`license.lobster`) carries no tier yet, so the tier stays in data (`PlayerPotStacksDef.LicenceTier`) as a
  named debt.
- Where his wharf spots are, their size and how high a stack goes (data).
- Tide, wind, weather (recomputed, as always).

## Consequences

- One more list in the save; small (a row per stack, a handful of stacks).
- A save written at a moment when the deck pot is being worked keeps that pot nowhere: as before stacks, it reads
  as in the locker after a load (the deck pot is transient, ADR 0020).
- The licence pot allowance is data (`PlayerPotStacksDef.LicenceTierPots`). It applies where a pot leaves the
  locker for a stack, and is still not enforced at a purchase, exactly as before this step.
- Any later change that bumps the save takes v33.
