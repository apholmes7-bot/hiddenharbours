# Island shelf history compaction proposal

PROPOSAL, nobody has accepted this.

**Decision:** do not ship destructive history pruning under the combined requirements
of unchanged v28 semantics, exact counted stock through blocked crossings, and
arbitrary reverse reads after save/reload. The current purchase-row representation
cannot give a history-size bound while retaining all distinct historical sale
instants. A checkpoint alone would not preserve reads before that checkpoint either.
This is the requested proposal fallback, not a new save format or a pruning fix.

The existing equal-key row folding remains useful but cannot bound history when
sales happen at distinct times. A disposable replay cache can reduce repeated work
while keeping v28, but it does not solve save growth. Those are separate outcomes.

## Scope and source

The review concerns PR 1554 at `45de7563bf6177a66757af6e9607056f49681053`.
This proposal is based on `bd571ba5c7015086c3518cf911f310ff08f8986f` and neither
modifies nor incorporates that PR's runtime changes. Its reserved-stock behaviour
was inspected and tested using the pinned source separately. Main does not yet
contain those reservation fields.

Reused contracts and implementations:

- `IslandStoreShelves.CountAt`, `ImportPurchases`, and `ExportPurchases` define timed
  stock reads and the saved purchase input.
- PR 1554's `DropBefore`, `Settle`, and `ReplayReservedDay` retain and replay the
  reservation history; `IslandStoreLedger.Replay` exposes actual daily deliveries.
- `StorePurchaseRowDto` has `ShopId`, `ShelfLineId`, `Units`, `Day`, and `Seconds`.
  It records a purchase, not a ledger or shelf-state snapshot.
- `StorePurchaseRows.ReplaceShop` already sorts and folds rows with identical day,
  seconds, shop, and line. `IslandShelvesHost.WritePurchases` uses this writer.
- `SaveMigration.CurrentVersion` is 28. Neither it nor any DTO changes here.

## Why the present retention is necessary and expensive

Once a reserved line has a purchase, `DropBefore` moves the retention threshold to
no later than that purchase's day minus the ledger lookback. Every later purchase
at that shop remains eligible for retention, including purchases from other lines.
Older rows before that warmup can still be pruned; the precise defect is that the
threshold cannot advance beyond the first retained reserved sale's warmup.

This cross-line retention has a reason. The truck scales all requested goods by
one capacity fraction. Dropping a grocery draw can change the fraction delivered
to rods, even though the grocery line has no reserved stock. A scheduled run is
not evidence of a complete replenishment: it can be blocked or capacity-limited.

For a changed read day, reserved stock replays from the first reserved sale's
warmup, then the ordinary ledger is separately settled over its moving lookback.
The per-good draw lookup and reserved replay callback scan the purchase list.
With D replayed days, G goods, L shelf lines, and N purchases, this entails work
on the order of D times (G + G*N + L + N), plus the ordinary bounded settle and
calendar queries. The same-day version cache helps repeated reads, not the next
day or a reverse day. These are operation counts, not wall-clock benchmarks.

## Tested counterexamples

All figures below are synthetic test inputs, not proposed balance. The simple
fixture uses a four-unit target, one unit of daily use, one-unit shelf items,
opening at 07:00, closing at 19:00, 1,800 seconds per day, and a four-day lookback.
The two-good capacity case gives both goods the same one-kg/one-litre unit.

| Candidate | Exact observation | Consequence |
|---|---|---|
| Merge two same-day sales at different times | Ordinary stock with sales at 20:00 and 22:00 is 2 at 21:00. Moving both units to 20:00 yields 1; moving both to 22:00 yields 3. All three histories end at 1. | End-of-day totals cannot preserve intermediate reverse reads. |
| Keep only the current stock after a full delivery | With one ordinary sale on day 0, both histories show 4 at the day-2 full delivery. A reverse read at day 0, 21:00 gives 2 with the sale and 3 without it. | A full top-up can erase a forward dependency, not the historical sale. |
| Discard ordinary-line purchases but keep rod sales | Four rods sold at opening and three grocery units at closing leave both back rooms empty. A four-unit truck on day 1 restores 2 rods. Erasing the groceries restores 3 instead (the rod delivery changes from 2 to 3.2 units). | Pruning must account for shared capacity, not just reserved-line ids. |
| Use the ordinary lookback during a long closure | One reserved rod sold on day 0 remains sold on day 80: count 3, including after export/fold/import. Removing its history gives 4. | Elapsed time is not a replenishment event. |
| Drop history after rods refill | Four reserved rods sold on day 0 refill to 4 on day 2. Reverse-reading day 0 after the sale still requires 0, whereas empty history gives 4. | Even a complete reserved refill cannot preserve arbitrary earlier reads after deletion. |
| Rely on existing save folding to bound growth | The writer preserves all 128 distinct sale instants in the base fixture. On the reserved-stock source, one rod sale followed by 64 legitimate daily grocery purchases leaves 65 saved rows after full deliveries and a day-100 prune attempt. | Equal-key folding is not a bound on distinct sales. |

The reserved-stock operation-count fixture asks day 80 after a day-0 rod sale and
no deliveries. It makes exactly 86 run-availability calls: 81 days of reserved
replay plus 5 days of ordinary settle. Another hour on day 80 makes 0 calls; day 81
makes 87; reversing to day 80 makes 86 again. This confirms that the age-dependent
replay remains despite the same-day cache.

The checked-in `StorePurchaseHistoryContractTests` contains six cases covering
the main-compatible counterexamples and existing coincident whole-item folding.
All six pass on main and on the pinned reserved-stock source. Five additional
managed experiments against the pinned source verify the blocked-gap round trip,
reserved full-top-up reverse read, shared-capacity effect, replay counts, and
65-row retention. All eleven cases pass with zero failures or skips on that source.
The extra experiments use copied source outside the runtime tree; they are audit
evidence, not additional shipped tests or production code.

These are managed tests of the actual shelf, ledger, and row implementations with
a minimal data-object shim. They do not exercise native Unity import, real tide
assets, scene integration, or disk saves. No editor lease remained; no native
execution or performance measurement is claimed.

## What v28 can and cannot encode

For a fixed shelf line, each distinct sale instant introduces a stock step. Two
histories can have identical totals and identical later stock but different values
between those steps. A representation that removes the distinguishing instant
cannot answer both histories correctly at that earlier time. Repeating the
construction gives arbitrarily many independently distinguishable intervals.
The tests give concrete witnesses; the information loss, rather than a finite
test count, is why no general bounded list of the existing purchase rows suffices.

A synthetic current-deficit purchase is not an exact checkpoint. It changes the
day on which back-room draw occurs and may change shared delivery fractions.
It also provides no complete ledger state or history for earlier reads. Encoding
snapshots through magic shop/line ids, negative units, or special timestamps would
change the meaning of the schema even if the JSON member names stayed the same.
The present importer ignores unknown lines and invalid quantities and derives day
from seconds; such a convention would also need migration and reader changes.

Exact coincident-row normalization already exists. It preserves the tested integer
item counts and the existing save contract, but this proposal makes no new claim
that arbitrary double sums can be reordered bit-exactly. Any optimization must
retain the existing arithmetic order and rounding behaviour; never adjust an item
count assertion or tolerance to accommodate a different result.

## Recommended next design boundary

**Under unchanged v28 and unlimited reverse reads:** retain all required purchase
rows. Propose a disposable day/good/line index and a bounded replay-state cache to
reduce work. Each index must preserve the original per-day addition order. Cache
keys must include the purchase revision, replay origin, and relevant configuration;
imports, purchases (including historical purchases), and configuration changes
invalidate it. A cache miss or a read before a cached frontier uses the authoritative
history. Never serialize the cache or call it a save-size fix. Measure extra memory,
replay steps, and count equality before any runtime change.

**If bounded saved history is required:** first approve a historical-read horizon
or an authoritative archive. Then design a versioned checkpoint with a precise
end-of-day frontier, stable good/line identities, ledger levels, reserved balances,
the original replay/warmup semantics, and the relevant algorithm/content version.
The ordinary ledger's moving-lookback result must remain distinct from the
reserved replay state. A complete checkpoint can carry a deficit through an
indefinitely blocked crossing; it cannot reconstruct discarded pre-frontier
events. An archive keeps that information but moves its storage cost rather than
eliminating it. Neither option is approved or implemented here.

The future acceptance matrix must retain exact counts and ordered numeric state
for full and partial deliveries, mixed goods, long closures, seasonal target
changes, fractional item units, same-time and distinct-time sales, reverse reads,
import/export round trips, historical insertion, and changed configuration. Include
reads exactly at a sale and immediately before it. Test both ordinary moving
lookback and reserved warmup, failed loads, and unknown content. No data retuning,
new price, scene wiring, appearance change, or save migration is part of this PR.

**Unresolved design choice for the owning modules:** must all pre-checkpoint reads
remain exact after reload, or can a declared history horizon be approved? With the
current requirement, retain the information and pursue replay acceleration only.
