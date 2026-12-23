# Sea life, finfish 1: what the game side needs

Ten finfish drawn anew: Atlantic cod, winter flounder, haddock, mackerel, pollock, striped bass, Atlantic herring, rainbow
smelt, Atlantic tomcod and cunner. The art and how to bake it: `docs/art/rigs/sea-life-finfish-1/README.md`. None of
the steps below is done. No C#, scene, shader or asset was touched. There is no Unity where this was made: **nothing
here was seen in the game, and no game test was run.**

All ten are whole: every sheet in three sizes, icon cell, two plates, held faces and mouth points, and the two new
clips `turn` and `feed`. The kit's own checks pass on all ten; the starred ones fail on today's art, as they should.

## 1. What the game has to do

1. **Load the rig** after the coast species rig and bake the sheets. `CatchPass2KitTests` pins the old rig: leave it.
   The old bakers in `tools/flat-tones/` refuse a changed outline; use the kit's `tools/bake.cjs` or copy `sheets/`.
   Then build the catch item library again: it holds the tote fish and the length of every `tail` sheet, which
   `FishArtEverywhereTests` compares.
2. **Icons.** Copy the ten `icon-cells/FishIconCell_<sp>.png` to where `FishIconBuilder` looks
   (`docs/art/rigs/coast-species-kit/icon-cells/`) and build the icons. All ten are 39 to 41 px wide.
3. **Held fish.** Teach the held-prop baker to read `Finfish1.heldFaces(species)` or `held/<sp>.json`, bake ten meshes, and renew
   the counts in `HeldPropBakeTests` (today it counts bass at 87 faces; now 193). Light, gain and bias are the old
   rig's. Each material's `off` is -2, and the edge value is 1 m, which means: draw no inner edge line.
4. **Swimmers.** Pick the light, middle or heavy sheet instead of stretching the middle one by up to 15 %, which breaks
   the pixel grid. Play `turn` and `feed` where a fish has them.
   - `turn`, 6 columns of 100 ms, follows column 0 of the same row's `swim`. Columns 0 to 2 go to the next heading clockwise,
     3 to 5 to the one the other way. Go on with column 1 of the new row's `swim`.
   - `feed`, 4 columns of 150 ms.
5. **Mouth points.** Take over `FinfishAnchors.json`: same form as `FishIsoAnchors.json`, with `turn` and `feed` added.
6. **After the flop, stay on deck column 0.** Columns 1 to 3 are a small flop that leads back to it.
7. **Plates.** No screen shows them yet. Clear background, no words, no scale bar: the page adds those.

**Pixels per metre on the plates,** small and large page: cod 100, 200; flounder 200, 380; haddock 120, 240;
mackerel 160, 300; pollock 120, 220; bass 100, 180; herring 300, 560; smelt 380, 720; tomcod 320, 580; cunner 340, 620.
**The small haddock goes from 140 to 120:** its new outline came out 84 px wide in a room of 83. Smelt, tomcod and
cunner had none. The plate rig's JSON still says 140.

**Where the hand holds.** `gripU` is unchanged (0.95 for the tail, 0.13 for the gill, 0.5 for the cradle). It counts along the body,
snout to tail root. The new bodies are longer and their tails shorter, as on real fish, so the hand now closes on the thin
wrist of the tail. The fish hangs a few pixels higher or lower than before; the pivot is still the grip.

## 2. Every sheet whose outline changed

All 300 of today's sheets. For each fish, light, middle and heavy; states `swim dart thrash shadow roll jump deck gill tail cradle`.

| Fish | Sheets | States |
|---|---|---|
| cod | `Fish_cod_sm_*`, `Fish_cod_*`, `Fish_cod_lg_*` | all ten |
| flounder | `Fish_flounder_sm_*`, `Fish_flounder_*`, `Fish_flounder_lg_*` | all ten |
| haddock | `Fish_haddock_sm_*`, `Fish_haddock_*`, `Fish_haddock_lg_*` | all ten |
| mackerel | `Fish_mackerel_sm_*`, `Fish_mackerel_*`, `Fish_mackerel_lg_*` | all ten |
| pollock | `Fish_pollock_sm_*`, `Fish_pollock_*`, `Fish_pollock_lg_*` | all ten |
| bass | `Fish_bass_sm_*`, `Fish_bass_*`, `Fish_bass_lg_*` | all ten |
| herring | `Fish_herring_sm_*`, `Fish_herring_*`, `Fish_herring_lg_*` | all ten |
| smelt | `Fish_smelt_sm_*`, `Fish_smelt_*`, `Fish_smelt_lg_*` | all ten |
| tomcod | `Fish_tomcod_sm_*`, `Fish_tomcod_*`, `Fish_tomcod_lg_*` | all ten |
| cunner | `Fish_cunner_sm_*`, `Fish_cunner_*`, `Fish_cunner_lg_*` | all ten |

New: `Fish_<sp>[_sm or _lg]_turn.png` and `_feed.png` for all ten, 60 sheets.

<details><summary>The 300 names</summary>

```
Fish_cod_sm_swim.png
Fish_cod_sm_dart.png
Fish_cod_sm_thrash.png
Fish_cod_sm_shadow.png
Fish_cod_sm_roll.png
Fish_cod_sm_jump.png
Fish_cod_sm_deck.png
Fish_cod_sm_gill.png
Fish_cod_sm_tail.png
Fish_cod_sm_cradle.png
Fish_cod_swim.png
Fish_cod_dart.png
Fish_cod_thrash.png
Fish_cod_shadow.png
Fish_cod_roll.png
Fish_cod_jump.png
Fish_cod_deck.png
Fish_cod_gill.png
Fish_cod_tail.png
Fish_cod_cradle.png
Fish_cod_lg_swim.png
Fish_cod_lg_dart.png
Fish_cod_lg_thrash.png
Fish_cod_lg_shadow.png
Fish_cod_lg_roll.png
Fish_cod_lg_jump.png
Fish_cod_lg_deck.png
Fish_cod_lg_gill.png
Fish_cod_lg_tail.png
Fish_cod_lg_cradle.png
Fish_flounder_sm_swim.png
Fish_flounder_sm_dart.png
Fish_flounder_sm_thrash.png
Fish_flounder_sm_shadow.png
Fish_flounder_sm_roll.png
Fish_flounder_sm_jump.png
Fish_flounder_sm_deck.png
Fish_flounder_sm_gill.png
Fish_flounder_sm_tail.png
Fish_flounder_sm_cradle.png
Fish_flounder_swim.png
Fish_flounder_dart.png
Fish_flounder_thrash.png
Fish_flounder_shadow.png
Fish_flounder_roll.png
Fish_flounder_jump.png
Fish_flounder_deck.png
Fish_flounder_gill.png
Fish_flounder_tail.png
Fish_flounder_cradle.png
Fish_flounder_lg_swim.png
Fish_flounder_lg_dart.png
Fish_flounder_lg_thrash.png
Fish_flounder_lg_shadow.png
Fish_flounder_lg_roll.png
Fish_flounder_lg_jump.png
Fish_flounder_lg_deck.png
Fish_flounder_lg_gill.png
Fish_flounder_lg_tail.png
Fish_flounder_lg_cradle.png
Fish_haddock_sm_swim.png
Fish_haddock_sm_dart.png
Fish_haddock_sm_thrash.png
Fish_haddock_sm_shadow.png
Fish_haddock_sm_roll.png
Fish_haddock_sm_jump.png
Fish_haddock_sm_deck.png
Fish_haddock_sm_gill.png
Fish_haddock_sm_tail.png
Fish_haddock_sm_cradle.png
Fish_haddock_swim.png
Fish_haddock_dart.png
Fish_haddock_thrash.png
Fish_haddock_shadow.png
Fish_haddock_roll.png
Fish_haddock_jump.png
Fish_haddock_deck.png
Fish_haddock_gill.png
Fish_haddock_tail.png
Fish_haddock_cradle.png
Fish_haddock_lg_swim.png
Fish_haddock_lg_dart.png
Fish_haddock_lg_thrash.png
Fish_haddock_lg_shadow.png
Fish_haddock_lg_roll.png
Fish_haddock_lg_jump.png
Fish_haddock_lg_deck.png
Fish_haddock_lg_gill.png
Fish_haddock_lg_tail.png
Fish_haddock_lg_cradle.png
Fish_mackerel_sm_swim.png
Fish_mackerel_sm_dart.png
Fish_mackerel_sm_thrash.png
Fish_mackerel_sm_shadow.png
Fish_mackerel_sm_roll.png
Fish_mackerel_sm_jump.png
Fish_mackerel_sm_deck.png
Fish_mackerel_sm_gill.png
Fish_mackerel_sm_tail.png
Fish_mackerel_sm_cradle.png
Fish_mackerel_swim.png
Fish_mackerel_dart.png
Fish_mackerel_thrash.png
Fish_mackerel_shadow.png
Fish_mackerel_roll.png
Fish_mackerel_jump.png
Fish_mackerel_deck.png
Fish_mackerel_gill.png
Fish_mackerel_tail.png
Fish_mackerel_cradle.png
Fish_mackerel_lg_swim.png
Fish_mackerel_lg_dart.png
Fish_mackerel_lg_thrash.png
Fish_mackerel_lg_shadow.png
Fish_mackerel_lg_roll.png
Fish_mackerel_lg_jump.png
Fish_mackerel_lg_deck.png
Fish_mackerel_lg_gill.png
Fish_mackerel_lg_tail.png
Fish_mackerel_lg_cradle.png
Fish_pollock_sm_swim.png
Fish_pollock_sm_dart.png
Fish_pollock_sm_thrash.png
Fish_pollock_sm_shadow.png
Fish_pollock_sm_roll.png
Fish_pollock_sm_jump.png
Fish_pollock_sm_deck.png
Fish_pollock_sm_gill.png
Fish_pollock_sm_tail.png
Fish_pollock_sm_cradle.png
Fish_pollock_swim.png
Fish_pollock_dart.png
Fish_pollock_thrash.png
Fish_pollock_shadow.png
Fish_pollock_roll.png
Fish_pollock_jump.png
Fish_pollock_deck.png
Fish_pollock_gill.png
Fish_pollock_tail.png
Fish_pollock_cradle.png
Fish_pollock_lg_swim.png
Fish_pollock_lg_dart.png
Fish_pollock_lg_thrash.png
Fish_pollock_lg_shadow.png
Fish_pollock_lg_roll.png
Fish_pollock_lg_jump.png
Fish_pollock_lg_deck.png
Fish_pollock_lg_gill.png
Fish_pollock_lg_tail.png
Fish_pollock_lg_cradle.png
Fish_bass_sm_swim.png
Fish_bass_sm_dart.png
Fish_bass_sm_thrash.png
Fish_bass_sm_shadow.png
Fish_bass_sm_roll.png
Fish_bass_sm_jump.png
Fish_bass_sm_deck.png
Fish_bass_sm_gill.png
Fish_bass_sm_tail.png
Fish_bass_sm_cradle.png
Fish_bass_swim.png
Fish_bass_dart.png
Fish_bass_thrash.png
Fish_bass_shadow.png
Fish_bass_roll.png
Fish_bass_jump.png
Fish_bass_deck.png
Fish_bass_gill.png
Fish_bass_tail.png
Fish_bass_cradle.png
Fish_bass_lg_swim.png
Fish_bass_lg_dart.png
Fish_bass_lg_thrash.png
Fish_bass_lg_shadow.png
Fish_bass_lg_roll.png
Fish_bass_lg_jump.png
Fish_bass_lg_deck.png
Fish_bass_lg_gill.png
Fish_bass_lg_tail.png
Fish_bass_lg_cradle.png
Fish_herring_sm_swim.png
Fish_herring_sm_dart.png
Fish_herring_sm_thrash.png
Fish_herring_sm_shadow.png
Fish_herring_sm_roll.png
Fish_herring_sm_jump.png
Fish_herring_sm_deck.png
Fish_herring_sm_gill.png
Fish_herring_sm_tail.png
Fish_herring_sm_cradle.png
Fish_herring_swim.png
Fish_herring_dart.png
Fish_herring_thrash.png
Fish_herring_shadow.png
Fish_herring_roll.png
Fish_herring_jump.png
Fish_herring_deck.png
Fish_herring_gill.png
Fish_herring_tail.png
Fish_herring_cradle.png
Fish_herring_lg_swim.png
Fish_herring_lg_dart.png
Fish_herring_lg_thrash.png
Fish_herring_lg_shadow.png
Fish_herring_lg_roll.png
Fish_herring_lg_jump.png
Fish_herring_lg_deck.png
Fish_herring_lg_gill.png
Fish_herring_lg_tail.png
Fish_herring_lg_cradle.png
Fish_smelt_sm_swim.png
Fish_smelt_sm_dart.png
Fish_smelt_sm_thrash.png
Fish_smelt_sm_shadow.png
Fish_smelt_sm_roll.png
Fish_smelt_sm_jump.png
Fish_smelt_sm_deck.png
Fish_smelt_sm_gill.png
Fish_smelt_sm_tail.png
Fish_smelt_sm_cradle.png
Fish_smelt_swim.png
Fish_smelt_dart.png
Fish_smelt_thrash.png
Fish_smelt_shadow.png
Fish_smelt_roll.png
Fish_smelt_jump.png
Fish_smelt_deck.png
Fish_smelt_gill.png
Fish_smelt_tail.png
Fish_smelt_cradle.png
Fish_smelt_lg_swim.png
Fish_smelt_lg_dart.png
Fish_smelt_lg_thrash.png
Fish_smelt_lg_shadow.png
Fish_smelt_lg_roll.png
Fish_smelt_lg_jump.png
Fish_smelt_lg_deck.png
Fish_smelt_lg_gill.png
Fish_smelt_lg_tail.png
Fish_smelt_lg_cradle.png
Fish_tomcod_sm_swim.png
Fish_tomcod_sm_dart.png
Fish_tomcod_sm_thrash.png
Fish_tomcod_sm_shadow.png
Fish_tomcod_sm_roll.png
Fish_tomcod_sm_jump.png
Fish_tomcod_sm_deck.png
Fish_tomcod_sm_gill.png
Fish_tomcod_sm_tail.png
Fish_tomcod_sm_cradle.png
Fish_tomcod_swim.png
Fish_tomcod_dart.png
Fish_tomcod_thrash.png
Fish_tomcod_shadow.png
Fish_tomcod_roll.png
Fish_tomcod_jump.png
Fish_tomcod_deck.png
Fish_tomcod_gill.png
Fish_tomcod_tail.png
Fish_tomcod_cradle.png
Fish_tomcod_lg_swim.png
Fish_tomcod_lg_dart.png
Fish_tomcod_lg_thrash.png
Fish_tomcod_lg_shadow.png
Fish_tomcod_lg_roll.png
Fish_tomcod_lg_jump.png
Fish_tomcod_lg_deck.png
Fish_tomcod_lg_gill.png
Fish_tomcod_lg_tail.png
Fish_tomcod_lg_cradle.png
Fish_cunner_sm_swim.png
Fish_cunner_sm_dart.png
Fish_cunner_sm_thrash.png
Fish_cunner_sm_shadow.png
Fish_cunner_sm_roll.png
Fish_cunner_sm_jump.png
Fish_cunner_sm_deck.png
Fish_cunner_sm_gill.png
Fish_cunner_sm_tail.png
Fish_cunner_sm_cradle.png
Fish_cunner_swim.png
Fish_cunner_dart.png
Fish_cunner_thrash.png
Fish_cunner_shadow.png
Fish_cunner_roll.png
Fish_cunner_jump.png
Fish_cunner_deck.png
Fish_cunner_gill.png
Fish_cunner_tail.png
Fish_cunner_cradle.png
Fish_cunner_lg_swim.png
Fish_cunner_lg_dart.png
Fish_cunner_lg_thrash.png
Fish_cunner_lg_shadow.png
Fish_cunner_lg_roll.png
Fish_cunner_lg_jump.png
Fish_cunner_lg_deck.png
Fish_cunner_lg_gill.png
Fish_cunner_lg_tail.png
Fish_cunner_lg_cradle.png
```
</details>

Cell, pivot, rows, columns, frame times and names are as today. `SPECIES` numbers are untouched, so weights and sizes are
too. A fish is drawn within 1 px of today's length, on every size.

## 3. What was wrong today, checked

The list in the brief held up. Measured: as black shapes cod differs from mackerel by 0.4 %, from bass by 1.6 % and from
pollock by 4.0 %; now the closest pair, haddock and pollock, differ by 13 %. Three corrections:

- Repeated swim frames are not only the light smelt's: 3 of the 10 fish have them, the flounder among them.
- The two plates today are not free of dots: the large cod plate has 191 crossed pixels.
- The flounder already lay eyes up and its icon was already 40 px wide; the other nine fail on both.

## 4. Colours changed

From the old rig's colour to the new one. Reasons: cod browner and paler-sided; flounder's fringe lighter, so its oval has an edge;
haddock purplish grey, away from cod and pollock; mackerel greener with silver sides; pollock a darker green back;
herring bluer; smelt a pale green back; tomcod's fins dark; cunner brown to rust.

| Fish | Back | Side | Belly | Fins |
|---|---|---|---|---|
| Cod | `#6c673b` to `#695f36` | `#7d7649` to `#97895a` | `#c2bc90` to `#d8d0ac` | `#54502c` to `#4f4526` |
| Flounder | `#5c4a34` to `#64502f` | `#6b5840` to `#806a42` | `#d9cfb6` to `#e2dac6` | `#4a3a28` to `#a08a5c` |
| Haddock | `#525f68` to `#5b5568` | `#697379` to `#a3a3ad` | `#cdd3d2` to `#dfdfda` | `#222b30` to `#3d3946` |
| Mackerel | `#27564a` to `#3c7f78` | `#7fa79c` to `#b9ccc8` | `#bcc6c2` to `#e6ebe6` | `#142e28` to `#7c8f92` |
| Pollock | `#48543f` to `#36472f` | `#55614f` to `#87937a` | `#c2c8ba` to `#d5d9ca` | `#222a1e` to `#29331f` |
| Bass | `#4a5c52` to `#46584c` | `#aab8b4` to `#b4c0ba` | `#e0e7e4` to `#e4e9e2` | `#3d4a45` to `#33413b` |
| Herring | `#2e4d61` to `#3a6480` | `#95adb5` to `#b9cad0` | `#dbe4e5` to `#e9efee` | `#3b5563` to `#71868f` |
| Smelt | `#4d6848` to `#7c9468` | `#a7b8b3` to `#c9d6d2` | `#dfe5e3` to `#ecefe8` | `#5d7166` to `#768a6c` |
| Tomcod | `#544c2a` to `#54482a` | `#857c4a` to `#8f7f4c` | `#c9bf8e` to `#d3c792` | `#4a4428` to `#3a2e16` |
| Cunner | `#33341a` to `#4a3a22` | `#56552a` to `#8a5a32` | `#8c7b4e` to `#c49a68` | `#45341d` to `#6d4526` |

Under water each fish has its own cooler set (`wet` in the rig), at alpha 204.

## 5. Facts, and where they come from

**Opened** means the page itself was read. **Extract** means only a search engine's extract of it was seen, because
the page could not be reached from here. Treat an extract as a lead, not as proof.

Opened: NOAA Fisheries species pages for [cod](https://www.fisheries.noaa.gov/species/atlantic-cod),
[winter flounder](https://www.fisheries.noaa.gov/species/winter-flounder), [haddock](https://www.fisheries.noaa.gov/species/haddock),
[mackerel](https://www.fisheries.noaa.gov/species/atlantic-mackerel), [pollock](https://www.fisheries.noaa.gov/species/atlantic-pollock),
[striped bass](https://www.fisheries.noaa.gov/species/atlantic-striped-bass) and [herring](https://www.fisheries.noaa.gov/species/atlantic-herring);
FAO, *Gadiform fishes of the world* ([cod](https://www.fao.org/4/t0243e/T0243E07.pdf), [haddock and tomcod](https://www.fao.org/4/t0243e/T0243E08.pdf),
[pollock](https://www.fao.org/4/t0243e/T0243E09.pdf)); FAO, *Western Central Atlantic*, [cod family](https://www.fao.org/4/y4161e/y4161e27.pdf);
FAO, [Atlantic mackerel](https://www.fao.org/fi/static-media/FI/CDrom/ARTFIMED/ArtFiWeb/descript/Species/SCOSCSCO.HTML).

| Fish | Opened | Extract only | Not checked |
|---|---|---|---|
| Cod | 3 back and 2 belly fins, outline and lower fins at the throat (FAO drawing); upper jaw longer, large barbel; big head, blunt snout; clear side line; pale spotless belly | tail square to slightly hollow; side line pale | |
| Winter flounder | oval; eyes on the right; straight side line; small mouth; muddy to reddish brown | back fin starts at the eye; belly fringe highest in the middle; broad tail | that the tail's edge is rounded; how long to how wide |
| Haddock | tall pointed first back fin, 3 and 2 fins, slightly forked tail, dark blotch (FAO drawing); dark side line; small barbel | | |
| Mackerel | 20 to 30 wavy bars; back fins far apart, gap 1.5 times the first fin's groove; 5 finlets above and below; thin tail wrist | | depth of the fork; place of the lower fins |
| Pollock | 3 and 2 fins, forked tail (FAO drawing); lower jaw longer; pale side line; brownish green | | |
| Striped bass | 7 to 8 stripes from gill to tail; pale silver belly | back fins apart; lower jaw juts; moderately forked tail; about 3.3 times as long as deep | place of the lower fins |
| Herring | silver, blue or greenish-blue back | back fin at mid-back; deep fork; lower jaw juts | place of the lower fins |
| Smelt | | slender; tiny fin behind; deep fork; lower fins under or just behind the back fin; silver band | |
| Tomcod | rounded tail; lower fins with a thread; dark mottling; olive brown (FAO text) | 3 back and 2 belly fins | place of the lower fins |
| Cunner | | one long back fin; deep tail wrist; small mouth, thick lips; tail slightly rounded | place of the lower fins; one belly fin |

**Corrections to the brief's table:** pollock has a small chin barbel (NOAA; FAO: usually in the young). It is not drawn: at our sizes
it would be less than a pixel, and it would blur the difference from cod. FAO gives mackerel bars on the back only and nothing on the
belly, as drawn. NOAA also names a thin dark streak below the bars; it is left out.

## 6. Data proposals (nothing is changed here)

**Decided by the director:**

1. **A:** the four descriptions below, as written.
2. **C:** cunner is the easy summer fish at St Peters. Winter flounder's season stays as it is.
3. **D:** haddock also bites on the South Water Bank. It stays on the deep mud too, as today.
4. **Icons lie level,** as delivered, not on the diagonal.

Still to do on the game side: put A, C and D into the assets. The length ranges in B are for information: the game has no field for them.

**A. Four empty descriptions, approved** (`Flavor` in `Assets/_Project/Data/Fish/`), built on `docs/design/fish-and-content.md`:

| Asset | Words | Built on |
|---|---|---|
| `AtlanticCod` | The hold-filler. The fish that built every wharf on this coast. | line 375 |
| `Haddock` | Cod's cleaner cousin, with a dark thumbprint on each shoulder. The chip shop asks for it by name. | line 376 |
| `Mackerel` | The summer run. Easy buckets while it lasts, and a poor price when everyone has them. | line 395 |
| `AmericanLobster` | The prize of the inshore. Keep it alive in the well, or it is worth nothing. | line 384 |

**B. Length range and Latin name.** The game has no field for length. "Drawn" is the light and the heavy size today, for comparison.

| Fish | Latin name (`FishEcology/`) | Length, cm | Source | Drawn, cm |
|---|---|---|---|---|
| Atlantic cod | *Gadus morhua* | 40 to 120 | `fish-and-content.md` line 375 | 61 to 111 |
| Winter flounder | *Pseudopleuronectes americanus* | 25 to 60 proposed | upper end: NOAA (opened), "more than 2 feet"; lower end is our choice | 27 to 58 |
| Haddock | *Melanogrammus aeglefinus* | 35 to 70 | line 376 | 46 to 83 |
| Mackerel | *Scomber scombrus* | 25 to 40 | line 395 | 32 to 55 |
| Pollock | *Pollachius virens* | 40 to 90 | line 377 | 55 to 99 |
| Striped bass | *Morone saxatilis* | 45 to 120 | section 4.6 | 45 to 132 |
| Atlantic herring | *Clupea harengus* | 20 to 35 | line 396 | 22 to 37 |
| Rainbow smelt | *Osmerus mordax* | 13 to 22 | section 4.4 | 15 to 26 |
| Atlantic tomcod | *Microgadus tomcod* | 15 to 30 | FAO (opened): "rarely exceeds 30 cm", at most 36. Lower end: Connecticut DEEP, 6 to 10 inches (extract) | 18 to 32 |
| Cunner | *Tautogolabrus adspersus* | 15 to 30 | Maine DMR: usually 6 to 10 inches, rarely over a foot (extract) | 17 to 31 |

Haddock, mackerel, pollock, bass and smelt are drawn longer at the heavy end than the design table says. Their weights set the
size, so this is for the director to know, not something the art can change. NOAA gives haddock 1 to 3 feet, so the drawn
83 cm is a real fish; it gives mackerel at most 16.5 inches (42 cm), FAO 50 cm, so the heavy mackerel is a giant.

**C. A small, easy fish for St Peters in High Summer, approved: cunner.** Its season is already summer and autumn
(`Cunner.asset`, `Seasons: 6`), it lives around ledges, wrecks and pilings (`FishEcology/Cunner.asset`), and
`ShoreSpots/StPetersWharfHead.asset` already names it. It needs `region.st_peters` in its regions, and a scene that lists it as a catch. The
other way, not taken, was to open winter flounder's season to summer (`WinterFlounder.asset`, `Seasons: 5`, already at St Peters).
NOAA says it spawns inshore in winter and spring, which is what the present season follows. Not the other species, summer flounder.

**D. Haddock on hard ground, approved.** Its only ground is `SouthWaterDeepMud.asset`, soft mud at 70 m. Its own ecology file says firm sand, gravel,
pebbles and clay (from NOAA). So add `fish.haddock` to `SouthWaterBank.asset`: rock and gravel at 35 m in the same
region. That depth is in the Deep band, which haddock already has. `FishEcology/Haddock.asset` gives 40 to 150 m as typical, so 35 m is a
little shallow.

## 7. What still reads wrong

- **Smelt, tomcod, cunner and light herring** are 5 to 10 px. They show a dark back and a pale side, no more. Tomcod and
  cunner are brown on brown on a wooden deck.
- **Seen from ahead or behind** (rows N and S) a fish is mostly its back. Haddock's thumbprint, bass's stripes and pollock's line
  do not show there.
- **Mackerel** in the water has two or three bars, not twenty. Finer ones would run together.
- **Middle haddock:** thumbprint and side line touch. On the icon they are apart.
- **The light bass** has one stripe.
- **The hung flounder** seen from the side is 3 to 5 px wide: never a line, but narrow.
- **Icons at 18 px:** cod, flounder, mackerel and bass can be told apart; cod and tomcod cannot by outline, only by colour.
- **Bass plate:** below the middle, a stripe is two pixels thick for part of its length.

## 8. Oddities outside this folder (not touched)

- `docs/art/rigs/README.md` still asks for dither and a dark outline.
