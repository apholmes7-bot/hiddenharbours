# ADR 0068 — Load aboard: one Core seam for what a boat carries

- **Status:** Accepted with the boat-load slice (`lead-architect`'s Core contract; second review's changes applied).
  0068 is used to stay clear of branches in flight; renumber freely, nothing in code depends on the number.
- **Owner:** lead-architect (seam), gameplay-systems (the ledger and its readers)
- **Touches:**
  - Core: `ILoadAboard`, `ILoadAboardSource`, and `BoatLoadSettings` on `GameConfig`.
  - Boats: `BoatLoadAboard`, `BoatLoadMath`, `DeckLoadWeight`, `DeckLoadAboardSource` (weighs a Core `IDeckLoad`),
    `BoatController`, `MeshHullDriver`, and `IHullAfloat`, a Boats-internal afloat reading that `BoatController`
    and `HullTideRide` give the drawer.
  - Fishing: `TrapDef.MassKg` / `MassIsAssumption` (each trap owns its mass), and `PotDeckWorkController` as a source.
  - App: `NpcPotStacks` weighs another fisher's stack by her day's `TrapDef`.
  - Art: the flat sea's cut in `IsoFacetHullRenderer` / `IsoFacetPropRenderer` and the facet shader's
    `HH_FLAT_SEA_CUT` variant.

## In plain words

A boat now knows how much she is carrying, and it changes how she handles and how low she sits. Anything that
puts weight aboard (the catch in the hold, pots on the deck, later crates or crew) reports it through one small
Core interface, and the boat adds it up. Nothing new is saved: the weight is recounted every tick from things
that are already saved.

## Context

The design (`boats-and-navigation.md` §3.5.1) asks for a laden boat to be slower by her power to weight, slower
to gather and lose way, duller on the helm, and drawn lower in the water. The weight comes from several modules
(Fishing owns the hold, the trap system owns pots, Economy will own cargo), and CLAUDE.md rule 4 forbids Boats from
reading their concrete classes. A seam is needed in Core.

## Decision

1. **`ILoadAboardSource`** (Core): one read, `float LoadAboardKg`. Anything that carries weight on a boat implements
   it. A source that is a disabled component counts nothing.
2. **`ILoadAboard`** (Core): `AddSource` / `RemoveSource`. The ledger takes masses; it is not a content lookup.
   - The boat's ledger implements it, and a module registers its source at run time without knowing what the boat is.
   - Sources on the boat or its children are also found on their own the first time the ledger resolves for a hull.
     The search stops at a child with a ledger of its own (a boat carried aboard), so nothing is counted twice.
   - A boat that publishes a Core `IDeckLoad` (another fisher's) is weighed through the `DeckLoadAboardSource`
     adapter, for her drawn sink only.
3. **Content owns its mass.** Each trap carries its own authored `TrapDef.MassKg` (lobster and crab 32 kg for now,
   both marked an assumption): one number per trap, no second constant.
   - The pot worked on the deck weighs its own `TrapDef`.
   - Another fisher's stacked deck weighs the `TrapDef` her day sets.
   - The pot stack def names its trap (`TrapDefId`) and carries no mass.
4. **The ledger** (`BoatLoadAboard`, Boats) sums the sources each physics tick and resolves the effect through pure
   maths (`BoatLoadMath`) against the `GameConfig.BoatLoad` policy.
   - Zero load is the empty boat bit for bit: every factor is exactly 1 and every offset exactly 0.
   - `BoatController` tells it her hull in `Awake` and on every `SetHull`, so a moored or parked boat is resolved for
     her own hull before anyone takes the helm.
5. **Derived, never saved** (rule 5). The sources' own state is what persists (the hold, the deck stack).
6. **Fuel is not counted as shipped** (`FuelKgPerLitre` = 0). Every powered hull starts brim-full, so any fuel
   weight would make no powered boat ever unladen. The switch stays as data; turning it on is the project
   lead's call, with that consequence stated.

## Consequences

- One place to add a new kind of weight: implement one property, register once.
- Readers are only in Boats: the helm's force pass (speed, inertia, turn) and the hull drawer (sink and trim).
- NPC boats move on kinematic paths and do not read the ledger's factors; their drawn sink needs only the
  ledger, a hull and a source on their root.
- **The flat-sea picture is in its own shader variant, and that has a cost.**
  - The flat sea draws a laden hull with a per-material local keyword (`HH_FLAT_SEA_CUT`). Only a laden hull that has
    read afloat on the flat sea for `FlatSeaSettleSeconds` (unscaled) turns it on, and a disabled drawer turns it off.
    Every other hull keeps the shipped program and early-Z.
  - The keyword is declared in the facet pass only. That pass compiles 6 variants instead of 3; the guard and
    reflection passes keep their 3.

## Alternatives considered

- **Each module pushes a mass into `BoatController` directly.** Rejected: couples Fishing and Economy to Boats'
  concrete class (rule 4), and two pushes for one item double-count with no owner to reconcile them.
- **Save the load.** Rejected: it duplicates state other systems already save, and the two could disagree.
- **A pot mass on the ledger or the stack def** (an earlier draft). Rejected in review: the mass belongs to the trap
  entity, and the ledger should not look up content.
