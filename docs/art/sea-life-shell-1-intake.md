# Sea life, lobster, crabs and shellfish: what the game needs to take it in

The art is in `docs/art/rigs/sea-life-shell-1/`. Nothing in the game has been changed, and **nothing here has been run in the game**: it was
drawn and checked in Node, on a machine without Unity. Old rigs as at commit `e8646a78`.

## Decided: true size (2026-12-23)

An earlier choice kept today's big pot-deck animals, the laid lobster and rock crab, and the held lobster. Shown old beside new
(`review/gate.png`), the answer was "Use true size". So the game side **swaps in** `LobsterDeck`, `RockCrabDeck`, `GreenCrabDeck`,
`CatchItem2_lobster`, `CatchItem2_crab` and `Crust2Held_lobster` from `sheets/`, with the rest. The cells, pivots and frame order are
today's, so the slices stay as they are. Look at the deck in the game first thing: a lobster there is 13 pixels long and a green crab 5.

## Decided: live crabs and lobsters can be picked up (2026-12-23)

The answer to "only watched, or also picked up?" was "Picking up too". **The pictures are ready:** `Crust2Held_` and the mesh for the hand, `CatchItem2_` for
laying it down, for all three. **The rules are not built, and are the game side's:**

1. **One that is taken stays away.** `schedule` saves nothing, so by itself it would show the same animal again at once. Keep a small ledger of taken
   animals, keyed by place and slot, and draw none that is in it: `ClamHoleLedger.cs` does this for dug clams. This adds to the save, so it needs the
   save owner's yes. A taken animal stays away for **two game days** (decided 2026-12-23): 3,600 seconds of `totalSeconds`, not the next tide as for a clam.
2. **When it can be taken.** An animal leaves at 1.2 m, so with an arm shorter than that nobody ever catches one. We would allow the grab while it is rearing or
   defending, and lower `leaveMetres` in `vectors/numbers.json` until a slow approach works and a rush does not. Not one that is dug in or under its stone.
3. **Licence, size limit and nips** as for one from a pot: the same rules and the same gauge, or the pots lose their worth. Not ours to set.

## What the game side must do

1. **Load the rigs in the order in the README** and bake from them. The shared bake (`tools/flat-tones/bake-catch-pictures.cjs`) refuses a changed
   outline, so either its list of sheets that may move grows, or the sheets are copied from `sheets/`.
2. **The slicer** (`Assets/_Project/Art/Editor/CatchStorageSheetSlicer.cs`): add rows for `Crust2Held_greencrab`, `CatchItem2_greencrab`, `CatchItem2_quahog`,
   `CatchItem2_surfclam`; also `Crust2_greencrab_*`, `Crust2_*_rest`, `Crust2_*_feed`, `Shell2_quahog`, `Shell2_surfclam`, `Shell2Hand_quahog`, `Shell2Hand_surfclam`.
   A test turns red for any new file in `Fishing/Storage/`: add a test row for each.
3. **The bakers.** `Crustacean2.KINDS` now has a third animal, `greencrab`, and `POSES` has `rest` and `feed`: the storage baker reads both and will bake
   more files. `Shellfish2.KINDS` is unchanged on purpose, because the held-mesh baker would list quahog and surf clam twice. `hold('greencrab')`
   still answers with the lobster's weight, as today: the rig has no weight for a green crab.
4. **The mesh in the hand** (`RigMeshExtractor.cs`): read `Crustacean2.heldFaces(kind)` or `held/<kind>.json` in place of the old rig's private parts.
   170 faces for the lobster, 136 for the rock crab, 134 for the green crab. Then bake meshes and icons again.
5. **Lays.** `CatchKit2.item` asks for a walk with an angle; ours answers with a lay in the nearest heading, so it needs no change.
   For the four lays of a sheet ask for `pose: 'lay'`, `frame` 0 to 3.
6. **Place** live animals, den stones, clam holes, squirt, sink and beds. The live sheets are drawn over the sea picture at alpha 210, blended in linear light.
   The sink plays at 120 ms a frame; its last frame is empty.
7. **Port `schedule` and `react`** and test them against `vectors/`. `BenthicMovement.cs` has the words and the hash; nothing calls it yet.
8. **Plates:** no screen shows them yet. `FieldGuidePlate` finds all nine once `seaLifePlates.js` is loaded.
9. **The green crab on the pot deck faces the camera now,** like the rock crab. Today it alone looks away.

## Every sheet whose outline changed

Same cell, pivot, rows, columns and file name; different covered pixels.

- **Crustaceans:** `Crust2_lobster_` walk, rear, defend, flip; `Crust2_crab_` walk, rear, defend, sidle, burrow; `Crust2Held_lobster`, `Crust2Held_crab`;
  `CatchItem2_lobster`, `CatchItem2_crab`; `LobsterDeck`, `RockCrabDeck`, `GreenCrabDeck`
- **Shellfish:** `Shell2_`, `CatchItem2_` and `Shell2Hand_` for clam, mussel, oyster and scallop; `ClamHole`, `ClamSquirt`
- **Icons:** `ShellIcon_` green_crab, blue_mussel, american_oyster, sea_scallop, northern_quahog, atlantic_surf_clam

**Colours only, outline to the pixel as today:** `ShellIcon_lobster`, `ShellIcon_rock_crab`, `ShellIcon_soft_shell_clam`, and all 18 beds.

## Corrections to the brief

- The shell plate for the clam existed; it is drawn again in the new colours, its siphon half as long again.
- A green crab is 2 pixels of shell with 1 of leg a side. It is told from a rock crab by size and colour first, by shape on icon and plate.
- **A working rule that hurt:** a crab at rest has no feelers, so "only the feelers move" cannot hold. Its small claw stirs instead.
- **Another:** below 12 pixels an eye would be a dot, so no animal in the world has one. Plates and icons do.
- **Speeds.** 0.05 m/s for a crab walking forward and 0.16 for a green crab sidling made their feet slide. They are 0.075 and 0.085 now.

## Numbers that are ours

Every number of the behaviour is in one table, `vectors/numbers.json`, with its unit in its name. The tide, the clock, the lobster's 0.07 m/s and the 0.3 m
of water come from the brief. **Ours, to tune:** how often each goes out by day, dusk, night and winter; how long it stays; the claw display; and all
of the reaction (it notices at 2.5 m, defends at 1.8, leaves at 1.2, comes back after 20 seconds of quiet and is calm 15 later).

## Data proposals: a list, not a change

**How far the facts were checked (2026-12-23).** A number in brackets means that the page itself was opened and read. *Game file* means that the claim stands in
`Assets/_Project/Data/FishEcology/` and was not read at its source. *Not checked* means just that.

| Animal | Latin name (game file) | Size | Depth and ground | Hour |
|---|---|---|---|---|
| American lobster | *Homarus americanus* | 110 mm back shell: not checked. Up to 44 pounds [1] | rock, with shelter; now and then mud [1] | shelters by day, feeds at night (game file) |
| Rock crab | *Cancer irroratus* | males to 140 to 150 mm, females about 100 [2] | in the north mostly 0 to 20 m; sand, gravel and rock [2] | not checked |
| Green crab | *Carcinus maenas* | to 100 mm [3], so 65 is a middling one | under 6 m; sand, mud, pebbles, sheltered [3, 4] | day and night (game file) |
| Soft-shell clam | *Mya arenaria* | to 90 mm [5] | in holes under tidal beaches [5] | no hour |
| Blue mussel | *Mytilus edulis* | 2 to 4 inches grown [6], to 100 mm [5] | inshore [5] | no hour |
| American oyster | *Crassostrea virginica* | 3 to 5 inches on average [7], to 150 mm [5] | 2 to 10 m, brackish and salt [5] | no hour |
| Northern quahog | *Mercenaria mercenaria* | 100 mm: not checked. The quahaug in [5] is another clam, *Arctica islandica* | to 15 m, sand and mud (game file) | no hour |
| Atlantic surf clam | *Spisula solidissima* | to 175 mm [5] | sand bars, to 75 m [5] | no hour |
| Sea scallop | *Placopecten magellanicus* | seldom over 6 inches [8] | about 100 to 300 feet, sand and gravel [8] | no hour |

**What agrees with the drawings:** a live lobster is olive green or greenish brown [1]; the rock crab's nine points a side and smooth oval shell [2]; the green crab's five sharp spines a
side and three round lobes between the eyes [3, 4]; the milky white clam and the yellowish white, V-shaped surf clam [5]; the scallop red brown above, white below [8].

**What corrects the brief:**
- **The sea scallop is smooth.** It "lacks the prominent ribbing" of other scallops [8]. The first drawing had strong ribs; plate and icon now have fine lines at the edge only.
- **The crusher claw has no fixed side.** Not read at a source: a web search found that it goes either way, more often left. Ours is on the right in every picture, as asked.
- **Oysters here lie at 2 to 10 m** [5], and dry out between tides only in warmer places [7]. The game's band starts at 0 and its text has them picked at low water. A choice, not a mistake,
  but he should know.
- **An oyster is given as "reddish-brown or purple"** in [5]; ours is grey white with a brown edge, as asked. Not changed.
- **The green crab's band** in the game goes to 10 m; [3] and [4] say under 6.

[1] <https://www.fisheries.noaa.gov/species/american-lobster>
[2] <https://www.dfo-mpo.gc.ca/species-especes/profiles-profils/atl-rock-crab-crabe-commun-eng.html>
[3] <https://www.dfo-mpo.gc.ca/species-especes/publications/ais-eae/identification-crabs-crabes-ec/index-eng.html>
[4] <https://www.dfo-mpo.gc.ca/species-especes/profiles-profils/europeangreencrab-crabevert-eng.html>
[5] <https://www.dfo-mpo.gc.ca/shellfish-mollusques/identification-eng.htm>
[6] <https://www.fisheries.noaa.gov/species/blue-mussel>
[7] <https://www.fisheries.noaa.gov/species/eastern-oyster>
[8] <https://www.fisheries.noaa.gov/species/atlantic-sea-scallop>

**Weights against the gauge.** `Data/Fish/*.asset` gives the weights, `Data/Traps/PotDeckWork.asset` the gauge, and `SIZES` in `crustaceanRig2.js` ties one to the other
(weight grows with the cube of the length: a lobster of 110 mm is 0.7 kg, a rock crab of 130 mm is 0.4 kg).

| Animal | Weights | What the rig says they measure | The gauge | They disagree by |
|---|---|---|---|---|
| Lobster | 0.4 to 4 kg | 91 to 197 mm | 62 to 140 mm, keep from 83 | a 140 mm lobster is 1.4 kg, so nothing over that can be gauged; one of 83 mm is 0.3 kg, below the lightest |
| Rock crab | 0.1 to 0.4 kg | 82 to 130 mm | 70 to 150 mm, keep from 102 | 150 mm would be 0.6 kg, 70 mm only 0.06 |
| Green crab | 0.02 to 0.1 kg | the rig has no weight for it | 35 to 90 mm, keep from 36 | cannot be told: propose a weight for the rig first |

**Decided (2026-12-23):** an ordinary lobster stops at 1.4 kg, which is 140 mm and the top of the gauge. The 4 kg one stays in the game as a rare find, over the gauge.
How rare is not said yet.

**Still proposals, each needs his yes:** (b) lightest lobster 0.2 kg, so that a short one under 83 mm can come up and go back; (c) rock crab 0.06 to 0.6 kg; (d) add a green crab to `SIZES`. The rock crab's 102 mm agrees
with the smallest legal size in most areas [2].
