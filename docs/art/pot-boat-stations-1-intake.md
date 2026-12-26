# Pot boat stations 1: what the game side has to do

The kit is `docs/art/rigs/pot-boat-stations-1/`: seven deck stations, lobsters and crabs at true size, twelve work clips for character rig 13, four key scenes
and two films. What the stations are for: `docs/design/pot-boat-stations.md`. Made and checked with plain Node only.
**No editor, no import and no game test has been run. Nothing under `Assets/` or `tools/` was changed.**

**Which boat.** Everything is laid out on the inshore hardtop of `fleet-finish-1`. Pull request 2018 brings her into the game. Today's hull still comes from the older
`docs/art/rigs/lobsterBoatVariantsIsoRig.js`: it has the hauler, but no pot table and no davit. Take the rail in after 2018. The stations and clips were also
checked against the boat as 2018 has her (at `86a77dd5`), and they fit. For the wheel take only `sit`: where one steps up to it is the boat's own point, y 0.98 with 2018,
which moved it so that the door can be used, and not the 0.633 written here. Leave the wheel's `at` as it is: seat and wheel are measured from it.

## 1. Take in

| What | From | Into |
|---|---|---|
| Station meshes, 7 stations in 3 states | `Art/deckStations.js`, see below | the deck furniture baker (`DeckGearMeshFleet.cs`) |
| Pots of the stack | nothing new: `potstack.lobster_wood` is the same pot. Only the two stops on the deck are new | **The game lays its pots across the boat; this station and its clips lay them lengthwise, a quarter turn apart.** The pile that is worked here is drawn at the station's place and turn with `{ tiers }`, not by the packer. Do not change `Orientation` in the stowage asset for it: `PotStackTests` allows lengthwise only on the punt |
| Station places | `data/boats/lobster_inshore_hardtop_northumberland.json`, and `data/stations.json` with stands, reserves and foot points | one small asset per hull |
| Lobsters and crabs as meshes, by size, claws out, in or held, 0, 1 or 2 bands, hens with eggs | `Art/deckCatch.js`, run after sea-life-2's scripts. There are no finished files here: in Node, `require('<kit>/lib/load.cjs').load().DC.mesh(kind, size, pose, { bands, hen })` gives one, its faces and materials in the form of `sea-life-2/held/` | the laid and held catch. The boat turns freely and pictures have eight headings only, so meshes are the better choice on her deck |
| The same as pictures, 8 headings | `sheets/Catch_lobster.png`, `Catch_crab.png`, `Catch_greencrab.png`; every row is named in `sheets.json` | beside today's `LobsterDeck.png`, `RockCrabDeck.png`, where a picture is what is needed |
| Twelve clips | `Art/characterIsoRig13.deckWork.js`, loaded after `characterIsoRig13.work.js`, before `.poses.js` | rig 13's list of add-ons, see below; numbers in `data/clips.json` |
| Things in the hand: herring, bait bag, measure, banding tool, wet and dry pot | `DeckStations.thing(name, options)`, materials from `DeckStations.matsOf(DeckStations.thing(...))`, 8 at most; the options are named row by row for `Things.png` in `sheets.json`. A pot is wet unless `{ wet: false }` is given: wet in `deckLand`, dry in the stack clips | props of those clips, see section 2 |
| Two ropes that change on every frame: `warp` in `deckHaul` (all frames), `hoist` in `deckLand` (frames 0 to 12) | drawn by the game itself. `warp`: from `from` through `p`, sagging to 0.22 m over the deck, to `to`. `hoist`: from `p`, half a metre over the pot's foot, up to `to`. `DeckStations.thing('warp' or 'hoist', { points })` has thickness and colour; `lib/scene.cjs` draws both | lines between those points |

**The mesh baker.** Global name `DeckStations`. Scripts that must run first, in this order: `deck-loop-kit/Art/isoSolid.js`, `deck-crate-kit/deckPotRig.js`,
`pot-boat-stations-1/Art/stationSolid.js`, `Art/crateOpen.js`. The baker takes these by their key in `RigCatalog`: `deckIsoSolid` is there; the other three need a row each
first (globals `DeckPot`, `StationSolid`, `DeckCrateOpen`), and the same three keys in `RigCatalogAssemblyTests.cs`. Then one entry per station and state
(`DeckGearMeshTests.cs` counts five in `DeckGearMeshFleet.All`: raise that number with the new ones):

- `FaceBuilderCall = "faces('bait','worked')"`, `MaterialsCall = "mats('bait','worked')"`, `PivotCall = "origin()"`. Always name `MaterialsCall`: `MATS` holds
  every material of all seven, far more than the 16 the shader takes; a single station needs 11 at most.
- `W`, `H`, `pivot`, `PX`, `GAIN`, `BIAS`, `LN`, `KEY`, `BAYER` and `defaultElev` are there. `CELLS[id]` has the smaller cell of each station.
- `wheel` has faces only in `full` (the loop of rope). Make no entry for `empty` and `worked`: the baker refuses a mesh without faces.
- In-between states are options of the same call, see the table in section 2. The crate needs three meshes, not nine: empty, 1 to 6 animals and 7 or 8 are drawn alike.

**The clip baker.** The file is not in `rig13/Art`, so the short form `Module13("...")` in `CharacterClipAddOn.cs` does not find it: give it a row of its own after `work`,
with the script's full path, the check `CharacterIso13.DECKWORK.VERSION==='1.0.0'`, and `CharacterIso13.DECKWORK.NAMES` twice: as the clips it adds and as the clips the game takes. Without the
second the baker leaves all twelve out and says nothing, because the `life` row already lists them as not taken. Every body the baker makes gets every clip, so filter in `ComposeV9`: only
the player and the pot boats' crews need these. `CharacterRig13KitTests.cs` counts 61 clips with a life of their own; with these it is 73.

## 2. The clips

Stand: where the worker's feet are, from the station's middle (`data/stations.json`). Events: the frame on which something changes hands.

| Clip | Station, stand | Frames x ms | Seconds | Events | In the right hand, first / last frame |
|---|---|---|---|---|---|
| `deckBait` | bait | 18 x 95 | 1.7 | herring 4, bag 6, filled 11, set 14 | nothing / nothing |
| `deckHaul` | rail | 10 x 105, loops | 1.05 | | the left hand on the valve, the right on the warp |
| `deckLand` | rail, `stand3` | 17 x 95 | 1.6 | take 7, down 12 | nothing / nothing |
| `deckPick` | rail, `stand2` | 17 x 95 | 1.6 | take 8 | nothing / animal |
| `deckMeasure` | sort | 19 x 100 | 1.9 | gauge 4, read 9, back 14 | animal / animal |
| `deckThrowBack` | sort | 14 x 85 | 1.2 | release 6, water 13 | animal / nothing |
| `deckBand` | band | 26 x 95 | 2.5 | down 3, tool 7, band 12, band 17, tool down 20, up 22 | animal / animal |
| `deckStow` | keep | 15 x 95 | 1.4 | release 8 | animal / nothing |
| `deckStack1`, `2` | stack | 13 x 95 | 1.2 | down 7 | pot in both arms / nothing |
| `deckStack3`, `4` | stack, begins 0.72 m behind it | 22 x 95 | 2.1 | down 16 | pot in both arms / nothing |
| the wheel | wheel, `sit` | rig 13's own `drive_helm_express_cruiser` | | | this boat's seat and wheel heights are that clip's |

`pins.life` says on every frame what each palm is on and where every thing lies. The skin baker does not keep these places: read them with
`CharacterIso13.LIFE.props(clip, frame, build)` into a `ClipPropTrack`, as the tavern clips do with their own list. Read the hand `both` as right, leave `warp` and `hoist` out (they are lines), and
for `animal` use only the place and turn, because its mesh depends on kind and size. Three things change their form during a clip, and the tavern's reader does not read that: `full` on the bag, `band` on
the tool and `wet` on the pot are the options of `DeckStations.thing`. Bake one mesh for each and change it on the frame where the field changes.

All clips but the haul begin and end at `idle` f0; the stack clips begin at
`carryCrateIdle` f0. Into and out of the hauling loop the game blends for a moment. Someone with a resting stance of their own passes through the rig's `stanceOut`
and `stanceIn`, as with its other clips.

**The third and the fourth pot are walked in.** Arms that lift a pot at the stand would lift it through the pile. So the worker begins 0.72 m behind the stand, lifts it there,
and takes three short steps. The figure is drawn in place and the game moves the body, as in the rig's own walks: `pins.travel.forward` is how many metres it has
come on each frame, also in `data/clips.json` as `forward_m`. That starting place is 0.4 m from the bait table's: nobody can work bait meanwhile.

**Nothing is there twice.** What a clip has in the hand must be off its station, and what it lets go must stand there. `station_shows` in `data/clips.json` says it frame by frame:

| While | Draw the station as |
|---|---|
| `deckBait` | `worked` with `{ bags: 1 }`, from frame 15 `{ bags: 2 }`; give the number of bags that lie there |
| `deckHaul` | `worked` with `{ noWarp: true }`: the warp is in the hand |
| `deckLand` | `empty`, from frame 14 `full` |
| `deckPick` | `full` |
| `deckMeasure` | `empty`, frames 4 to 14 with `{ noGauge: true }` |
| `deckBand` | `empty`, frames 7 to 19 with `{ noTool: true }`; the clip lays the animal on the table itself |
| `deckStow` | `worked` with `{ count: n }`, one more from frame 9; up to 8 |
| `deckStackN` | `{ tiers: n - 1 }`, from the frame after next from `down` on `{ tiers: n }` |

**The pot comes out of the water.** While the line runs, draw the rail with `{ noWarp: true, noPot: true }` (only the line, going down), then with `{ noWarp: true, drop: metres }`, from 1.35 where the pot breaks the
water to 0 at the davit; `deckLand` takes it from there. Bake a few steps, for example 1.25, 1.0, 0.75, 0.5, 0.25, 0.08, 0.04, 0.02 and 0, one mesh each, and change from one to the next, as the stack does by tiers: line,
bridle and the cut at the water are then right in every step. The pot comes up 0.42 m outside the davit (`rail.clear`), clear of her side, and swings in over the last 8 cm. It is cut off where the
water stands: `rail.sea` in the station's points, which is the deck's own height on this boat.

**Times.** One day's deck work is written in `StpLandryMoniquePotDay.asset`: 30 s a pot. Four animals at 2.5 (pick and measure), 2 (band) and 2 (stow), and 4 for bait fill it to
the last second. The first 0.4 of picking and of banding, all of stowing and the first 0.3 of baiting are walking (`NpcPotDeck.cs`), 16 s a pot. The clips at their own speed need 33 s: pick and
measure 3.5, band 2.5, stow 1.4, four times, and two bags 3.4. With those 16 s of walking that makes about 50 s a pot. Advice: let the deck work last that long, or take fewer animals a pot; to
fit into 30 s the clips would have to run at 2.4 times their speed, and look it. `DeckWalkSeconds` 2.5 is the walk from the rail to the wheel after the last pot, not a reserve. The player's
holds (`DeckWorkDef.cs`) are shorter: `BandSeconds` 0.7 fits one claw, frames 8 to 13; `BaitSeconds` 1.0 fits frames 4 to 14. Either play those frames, or let the hold last as long as the clip.

## 3. Code

1. **Places turn with the boat.** Three sets of places are written today: `PotDeckOffset` and `KeeperRowOffset` in `PotDeckWork.asset`, which are in the world's axes and stay put when the boat turns; and for the neighbour `HaulerLocalMeters`, `BenchLocalMeters` and `CrateLocalMeters` in `StpLandryMoniquePotDay.asset`. All of them become the station places of the hull. Two more in that file go with them: `CrewStandLocalMeters` (-0.6, -3.5), where the player stands on coming aboard as a hand, is now inside the pile of pots, so move it to free deck; and the game's own pot at the rail (`PotRestAftOfHaulerMeters`, `_potMesh` in `NpcPotDeck.cs`) must be off wherever the rail station draws one, or two pots lie there in one another. The three pot days of the other harbour have boats of their own: they need their own station lists first, and stay as they are until then.
2. **One person to a station**, the player or one of the crew: a station is taken, then given back. `rail` has three stands for the one person working there.
3. **`NpcDeckStep` to stations:** Picking at `rail` then `sort`, Returning at `sort`, Banding at `band`, Stowing at `keep`, Baiting at `bait`.
4. **State of a station:** by what is there, as in the design page; for the stack always the number of pots, `{ tiers }`, for the crate the number of animals, `{ count }`.
5. **Animals by size, not one picture for all**, with the cut points of `docs/art/sea-life-2-intake.md`, which never cross the gauge: lobster 62 up to 82, 83 up to 93, 105 up to 121, 140 above; rock crab 70 up to 101, 102 up to 115, 130 above. The green crab has 45 and 80: change at 62. `catch_lies` in `data/stations.json` says where each lies; for the crate `catch_lies_by_number` has one list for up to 6 animals and one for 7 or 8, and n animals take the first n places.
6. **At true size, scale 1.** The neighbours take their animals from `FishArtLibrary.HeldCatchSprite` and `LaidCatchSprite`; the player's deck work takes `LobsterDeck.png` and the crab pictures through `PotDeckWork.asset`. Both should end at the same animals. `CatchDrawScale` is no longer read by anything.
7. **Crawling, rearing and defending** are drawn already, at true size: `sea-life-2/sheets/Crust2_*_walk.png`, `_rear.png`, `_defend.png`.
8. **The deck's reserves** (`LobsterInshoreHardtopNorthumberlandPotStowage.asset`): `rail` and `bait` lie in reserves that exist. `sort` stands in the strip kept clear before the door, in the lane along the starboard side and in the hauler's own reserve; the way to the door is then inboard of it, x below 0.66. `band`, `keep` and `stack` stand where the packer puts pots today: see item 14.
9. **How high to stack.** Four pots for a shoulder of 1.3 m or more. Monique Landry (1.18 m) misses the fourth by 0.35 m: three when she stacks alone. There is no clip for a fifth. Children can not do `deckPick`, `deckLand` or the third pot.
10. **Crates.** The live crate is the open one of `catch-storage-1`, drawn for the landing. The game shows shut crates so far, and Monique's keepers go by size into three of them, in a row down the middle of the deck (`GradeBreaksMm`, `CrateStepLocalMeters`), where the workers of the new stations stand. Here one open crate shows up to 8. Advice: keep counting the three sizes, draw one crate on deck, and sort at the landing. `NpcPotLanding.cs` lifts the three crates from those same places, so it changes too.
11. **The skipper at the rail** and the sternman at the sorting table are not in `crew-roles-and-trip-limits.md`. With two aboard, one of each has to do it.
12. **The way in.** The player's hands go through the same clips as the crew's. No second set.
13. **The wheelhouse opens over deck work** (settled, section 6). While anyone, the player or one of the crew, works at a station on deck and she shows SE, S or SW, she wears the cut she already has for going inside; in the other five headings she stays shut. Let it close again only a few degrees past the edge of those headings, or it will flicker when she yaws there.
14. **Pots first, then tables** (settled, section 6). She leaves with her 20 pots, the rail and the bait table. The sorting table, the banding table and the crate come out when four pots are left. By `DeckPotPacker.Fill` her piles empty in the order y -1.02, -3.21, -1.75, -2.48. The first and the third stand on the banding table or its worker, the third and the fourth on the crate or its worker, the second and the fourth on the stack's place. So at four left those four are carried from y -2.48 to the station's place, lengthwise, and then everything has room. The sorting table would have room from the start, but it narrows the way to the door and nothing is measured before there is a crate. When pots come aboard to stay, it goes the other way round: the tables are put away before a fifth pot is stacked.
15. **The close view while measuring** (settled, section 6). It shows the animal and the measure large while the brass is on the shell, frames 7 to 11 of `deckMeasure`, and nothing on the deck grows. It should show a hen's eggs too, which are three dark pixels on the deck. It is not drawn in this folder; the bodies of `DeckCatch.mesh` in the pose `held` and `DeckStations.thing('gauge')` are true to size and can be drawn at any scale.

## 4. What reads wrong, or not well

- **With her bow towards us, the wheelhouse hides the work.** How much of a worker is seen, in percent (`lib/seen.cjs`):

  | | N | NE | E | SE | S | SW | W | NW |
  |---|---|---|---|---|---|---|---|---|
  | rail | 100 | 90 | 75 | 65 | **14** | 50 | 100 | 100 |
  | sort | 99 | 67 | 69 | 61 | **0** | **0** | 45 | 99 |
  | band | 89 | 100 | 98 | **0** | **0** | 78 | 76 | 68 |
  | keep | 80 | 98 | 99 | 63 | **10** | 68 | 74 | 69 |
  | the wheelhouse opened: rail | 100 | 90 | 75 | 65 | 50 | 100 | 100 | 100 |
  | opened: sort | 99 | 67 | 69 | 71 | **1** | 48 | 100 | 99 |
  | opened: band | 89 | 100 | 98 | 51 | **23** | 78 | 76 | 68 |
  | opened: keep | 80 | 98 | 99 | 99 | 62 | 68 | 74 | 69 |

  With pull request 2018, opened: rail S 67, sort SW 61, band SE 63 and S 31, keep S 73. The table counts the person. What the hands do is seen less: at E nothing of the banding, which is behind the
  worker's own back.
- In the pictures here the opened wheelhouse still leaves her mast, aerials and rail in the air. Pull request 2018 lifts them with the roof, so nothing is left to do.
- **A lobster of 62 mm is 7 pixels.** One sees that something small lies there, not what it is. Side on, even the middle ones look like little fish.
- Olive shells on her olive-grey deck stand out little. They are drawn a tone lighter there, and the tables are pale green so that they show.
- The hen's eggs show from every side, but as three dark pixels at true size. Whoever has to notice them needs the close view, item 15.
- The loop of rope on the wheel is hardly seen.
- While a pot goes down on the pile, light shows through the gap in small specks for three frames.
- No shadow is drawn under the tables; the game's deck furniture gets its own.

**Stand-ins in the pictures:** the sea, foam and wake are plain flat marks, not the game's water, and dawn is the game's own tint (`DayNightProfile`, 7 o'clock) laid over the picture.
The player is rig 13's fisher.
The day scene and the opened one show three at work at once, so that one sees more jobs; this boat carries two. Dawn and the closer one have two.

## 5. Checked, and not checked

`node docs/art/rigs/pot-boat-stations-1/checks/check.cjs --prove`: twenty-two checks pass, and each fails when its subject is spoiled. They measure the hands, feet and joins of all twelve
clips on five bodies, the pot against the pile, her side, the hauler and the davit's post, the room on deck against the boat's own walking outline, the clips' reach against the drawn stations, the animals' lengths, what the mesh baker
reads, and the sheets pixel by pixel. The palms are measured against the point the clip reaches for, not against every surface: a finger may still pass through an edge.

Not checked: anything in the game or the editor; the frame rate; any hull without a list in `data/boats/`; two people walking past each other; the clips while the boat rolls.

## 6. Settled

Three things were open when this was drawn. The owner has settled them:

1. **The wheelhouse opens while someone works on deck and her bow is towards us**, at SE, S and SW, with the cut she already has for going inside. Straight S still hides the sorting table; that one heading stays as it is. For the game side: section 3, item 13.
2. **She leaves with the pots, and only rail and bait table are out. The other tables come out as the piles go over the side.** With all stations out there is room for one pile of four, lying lengthwise; today four piles of up to five stand on her deck, 20 pots (`LobsterPotStack.asset`, `StpLandryMoniquePotDay.asset`). Item 14 says when each has room.
3. **An animal is drawn at true size on the deck, always, and a small close view shows shell and measure while the measure is on it.** On the deck 80 and 83 mm have different drawings, 7 and 10 pixels long, but nobody has to count them. Item 15.
