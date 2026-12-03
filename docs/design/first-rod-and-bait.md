# Counted rods and supply deliveries

The island store books four rods at 60 coins each. The rod line is plain data in the
existing shelf definition, ready for a fishing section to name by `line.fishing_rod`.
It still sells through the counter book; no purchase point or physical delivery is added.
The free rod, starting bait, and all existing physical shelf assignments remain as authored.

## Booked stock

`ReservedForSales` marks the rod line as a booked reserve. Its initial quantity is the
smaller of its shelf capacity and its share of the back-room target: four rods, using
10 percent of the hardware category and 1.25 units per rod. These units are supply
accounting quantities; this adds no boat hardware listing to the island store.

A sale removes its full quantity from this line. Background island consumption and
midnight do not consume or restore the reserve. On a delivery, the reserve receives
the same fraction of its own shortfall as the back room received of its order. A full
delivery restores four; a partial delivery restores only that fraction, a zero-load
run restores nothing, and excess never exceeds the booked share or shelf capacity.
Purchases made later on a delivery day remain deducted. Repeated reads do not deliver again.

The existing `IslandStoreLedger` replay reports each day's actual delivery to
`IslandStoreShelves`. The shelves reconstruct the reserve from purchase rows, then
cache the day's morning balance. A read before a purchase still gives the earlier
balance. Store stock belongs to the store; successive buyers consume the same reserve.
There is no new singleton or per-player state.

Other lines retain their existing background-consumption model. Their fractional
purchase accounting is not migrated by the reserved-line option.

## Purchase and save boundaries

The rod listing still spends 60 and grants gear ownership. Capelin still costs 20 for
ten and credits bait stock. Neither path places its purchase in a hand or paper bag.
The bag's current supply contract cannot safely represent either path by toggling a flag.
Physical sale and delivery remain separate work.

Existing version-26 `StorePurchases` rows hold the reserved sales; no saved field,
format, or migration is added. Reserved rows and other purchase rows needed to
reproduce their deliveries are retained beyond the normal lookback, including the
back-room warmup before the first reserved sale. An extended blocked crossing
cannot erase a sale or alter a past partial delivery. Replay work grows with elapsed
days since the first retained reserved sale and purchase count, only when the day or
purchases change. Reads within a settled day reuse the balance. A future compaction
must retain the delivered balance and replay boundary atomically; simply dropping
old reserved rows would invent stock again.

A physical-delivery save step must record the paid listing and lot, its exclusive
hand/bag/storage location, and restore those together with purse and shelf debit.
Existing rod ownership and bait rows alone do not establish that delivery contract.

## Verification

Existing `IslandStoreShelvesTests` covers zero, partial and full deliveries, repeated
reads, consecutive buyers, and a later sale on the delivery day. Existing
`IslandShelvesShippedTests` pins one sale to three remaining and four sales to zero,
through closing, the next opening, an extended blocked crossing, JSON reload, and
a full delivery restoring exactly four. The first capacity-limited delivery after an extended
blocked crossing restores only its fraction. Reverse reads preserve the blocked-night counts.

The real-tide rule for a reserved line is now exact constancy without sales; ordinary
consumable lines still must vary. `StoreSoldOutShippedTests` pins the reserve flag,
prices, count and listing wiring. Existing confirmation tests retain the 85 to 25 to 5
purse sequence and exact ownership/bait credits. The counted-listing validator accepts
gear as well as supply and bait, retaining uniqueness and seller checks.

The blocked-night reload fixture uses `SaveMigration.NewGame()` before recording
current purchases. A bare `new SaveData()` is unversioned, so the existing legacy
migration correctly clears its unsupported purchase rows. The old-game case still
starts at version 25 and checks exact gear, bait, money, seed and current schema
after migration; no production migration rule changes.

Saving folds purchases at the same shop, line, day and instant into one row with
their units summed. Four rods bought together therefore become one row holding
five supply units; four purchases at distinct instants remain four rows. The
blocked-night fixture checks the exact count, total quantity, per-row quantity,
shop, line, day and time before and after JSON reload and import. Both timings
retain the same exact blocked-night and delivery counts. The previous fixture's
per-purchase saved-row assumption contradicted the existing save contract; no
stock expectation or save behavior changes to correct it.

The refresh compiles current Core, Economy, Environment and World source and the
affected tests against Unity managed libraries. Standalone model tests use a
data-only ScriptableObject shim: the previous pruning code fails the mixed-line
regressions and the retained-input correction passes.

Native EditMode validation reproduced both saved-row-count failures in the previous
fixture while all 21 existing bag-and-purchase save cases passed. After correcting
the fixture, all 189 cases across 12 named classes passed with no failures or skips,
including the six blocked-night cases, JSON round trips, real-tide shelves, ledger
replay, stock rules, shelf purchases and seller/stock content guards. This repair
changes tests and documentation only. No new PlayMode run, visual verification,
physical purchase flow or first-week playthrough is claimed.

The replay keeps the same maximum-day guard as the dormant-stock retirement. Its
unchanged regression pins 44 calendar queries and dawn/dusk stock of 60/40, so adding
the per-day reserve callback cannot reintroduce integer wraparound at the final day.
