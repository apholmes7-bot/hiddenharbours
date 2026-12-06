# Carry and shellfish kit: two-hand containers and shellfish beds

Three containers the player lifts with both hands (a fish tray, a clam tote, a lobster crate), each empty, part full and
full in eight facings, with real sizes, weights and two grip points in data; and the shellfish beds for the island's
south-west ledge (a mussel bed and an oyster bed, full, part picked and bare, three variants each) as 2 m pieces that sit
side by side in any order. 32 px to the metre, scale 1, the 3/4 view at 40 degrees, flat stepped tones in patches of
four pixels or more (no dots, no specks), no outline, binary alpha, pivot on the ground. Day only: nothing here carries a
light.

## Run it

```
node docs/art/rigs/carry-shellfish-kit/bake.cjs                  # pictures, metas, sidecars, contract, set-piece rows, fixtures
node docs/art/rigs/carry-shellfish-kit/checks/check-kit.cjs      # every look rule and every wiring fact; exit 0 = pass
node docs/art/rigs/carry-shellfish-kit/review/contact-sheet.cjs  # review/contact-sheet.png
```

Node 18 or later, built-ins only. Two bakes give the same bytes; a new meta takes its GUID from its path (this kit's own
seed), a meta that exists keeps its GUID.

| File | What |
|---|---|
| `solid.js` | the solid renderer, copied from the deck catch kit (#1686, not on main) with one new shape, the open tub |
| `containers.js` | the fish tray, the clam tote and the lobster crate |
| `shellfishBeds.js` | the mussel and oyster beds |
| `lib/plan.cjs` | every picture and piece, for the bake, the checks and the sheet |
| `gameplay/<piece>.gameplay.json` | per piece: sizes, weights, grips per picture in pixels, footprints, joins |
| `Assets/_Project/Art/Sprites/DeckGear/Carry/carryShellfishKit.contract.json` | every picture's size, pivot and metres |

## The containers

| Piece | Id | Size (m) | Empty | Full | Part fill | Grips (m from the pivot) |
|---|---|---|---|---|---|---|
| Fish tray | `prop.carry_fish_tray` | 0.80 x 0.50 x 0.20 | 3.5 kg | 25 kg (about 21.5 kg of whole groundfish and ice) | 0.5 (14.3 kg) | (+-0.40, 0, 0.15): the hand hole in each end |
| Clam tote | `prop.carry_clam_tote` | 0.56 x 0.38 x 0.28, inside about 44 litres (a heaped bushel) | 2 kg | 29 kg (about 27 kg of soft-shell clams) | 0.5 (15.5 kg) | (+-0.28, 0, 0.215): the hand hole in each end |
| Lobster crate | `prop.carry_lobster_crate` | 0.90 x 0.60 x 0.35 | 9 kg | 45 kg (about 36 kg of live lobster) | 0.5 (27 kg) | (+-0.45, 0, 0.25): the rope handle on each end board |

- **One picture per state, on the ground and on a deck.** Nothing under a container changes how it looks: no shadow is
  painted (no painted light) and its foot is the same either way. So each state is one picture whose pivot is the ground
  under the middle of the container; on a deck the same pivot goes on the deck point. The row records both uses
  (`standsOn: ground, deck`). Pictures: `DeckGear/Carry/Carry<Piece>_<Empty|Part|Full>_<facing>.png`.
- **Facings.** The set-piece convention: rig dir d turns the piece d x 45 degrees counterclockwise, frames clockwise
  (frame k = rig dir (8 - k) % 8). Straight-on facings are the true 40 degree view; diagonal facings step depth 2:1 so
  every edge runs in even steps (a fifth shallower than true), as in the deck catch kit.
- **Grips.** On the set-piece row as anchors `gripL` and `gripR` (piece metres, the same convention as every other
  set-piece anchor), in every state. They are the carrier's left and right hand when standing at the +y long side and
  facing the container (toward -y): left hand at +x. The sidecar also gives both grips in each picture's pixels.
- **Carry facts** in each state's `GameplayJson`: `handsNeeded: 2` (the field the carry code reads as `IHandsNeeded`, as
  `ToolDef.HandsNeeded` and the bucket's hands-needed field do since #1717), `stance: tray` (the character rig's two-hand
  carry stance, the word `CharacterCarryPoseDef` rows use; it has no row for these yet), empty and full weight, the part
  fill fraction, the fill and the weight of that state.
- **The lobster crate is the deck catch kit's crate.** Same 0.9 x 0.6 x 0.35 m, same weathered spruce and rope, same
  drawing code copied verbatim: its 24 pictures are the same pixels as #1686's `LobsterCrate_<Empty|Half|Full>_*`. It has
  its own id because it is the crate the player lifts; if both land, one picture set can serve both rows.
- **Wiring owed (gameplay, not done here):** a carriable component for a two-hand container (none ships two-handed yet:
  #1717 made the field and said so), reading these rows for weight and grips; a `CharacterCarryPoseDef` row per container
  for the `tray` stance; placing the pieces on decks and wharves.

## The shellfish beds

| Piece | Id | States | Variants |
|---|---|---|---|
| Mussel bed | `prop.stp_mussel_bed` | full, part picked, bare | a, b, c |
| Oyster bed | `prop.stp_oyster_bed` | full, part picked, bare | a, b, c |

- **The piece.** 64 x 40 px: 2.00 m across and 1.94 m deep on the ground (40 px at sin 40), north up, laid on a grid in
  steps of 64 px east and 40 px north. A bed does not turn: every one of the row's eight frames is the same picture,
  drawn at rig dir 0. Pivot: the middle of the near (south) edge. Layer floor, walk on, no collider.
  Pictures: `Shore/ShellfishBeds/<Mussel|Oyster>Bed_<Full|Part|Bare>_<A|B|C>.png`.
- **It lies on the terrain's own rock.** The piece paints only the shellfish, their crevices and the litter (empty
  valves and byssus for mussels, dead shell for oysters); bare rock is transparent, so the bed takes whatever rock the
  ground draws on the ledge. The sheet shows it on wet red sandstone (`#784a3a`, the rock kit's sandstone at its wet tide).
- **Built so no dot or speck can happen.** A grid of 2 x 2 px cells, every other column one pixel lower. Every cell is
  one flat tone, so every mark is a patch of four pixels or more. A covered cell is the lit tone where the cell above is
  bare rock (a clump's top), the near-side tone where the cell below is bare (its near side), else the mid tone; inside a
  clump some cells are a shell's lit back or a crevice. Three tones per bed. Litter on bare rock is a whole cell of one
  tone. The bottom cell of every odd column lies across the seam to the piece below: each half takes the tone of the cell
  it lies against in its own piece, so it is never a patch of two, whatever piece is beside it. A cell is covered where one noise value passes the state's threshold, the same noise for every state, so part
  picked is full with clumps taken out and bare keeps only spat and litter: the state swaps in place.
- **Any two pieces meet.** The noise is an edge noise that repeats every piece, blended into a variant noise from the
  cells touching the edge inward over 8 px; every mark depends only on its cell and the cells touching it. So any two
  pieces of one state, any variants, any side, join with no seam (the check proves every pair is exactly the two drawn as
  one), and only the outermost 2 px are the same in every piece, so a field shows no repeat. Two pieces of different states
  join with no dots and no specks, the denser one stopping at the seam (a picked edge).
- **Where.** Drawn for the West Ledges reef bench (`coast.stp_west_ledges`), which bares at a spring low. The picking
  rule's beds (`pickingbed.st_peters_mussels`, `pickingbed.st_peters_oysters`) stand at the bar-head beach in data today;
  placing these pieces, and moving or adding beds, is world-content work.

## No specks

Every patch of one colour is at least four pixels (8-connected, so a diagonal one-pixel line counts as one long patch).
The check fails on any smaller patch in any picture, in every bed tiled with itself, and in every pair of beds joined
side by side and one above the other (same state and mixed states).
- The beds are built of one-tone cells (above), so they meet it by construction.
- The fish tray and the clam tote ask the renderer for it (`minPatch: 4` in `solid.js`): a smaller patch takes the colour
  it shares the most edge with. The clams are larger (0.10 x 0.075 m, one flat tone each), and a vent slot is four pixels
  tall and one colour (the clams' side where the fill is over its middle, else the dark slot).
- **The lobster crate is the one exception.** It is the deck catch kit's crate (#1686) pixel for pixel, so the two still
  match; its pictures keep #1686's small patches (115 in its 24 pictures) and the check names it as excepted. Changing
  it here would make the two crates differ; the fix belongs in #1686's kit first.

Before this rule: the beds had 737 patches under four pixels (1474 pixels, 7.6% of their pixels), the fish tray and
clam tote 216 (481 pixels), the lobster crate 115. Now: 0 in the beds, 0 in the fish tray and clam tote, and the lobster
crate's 115 unchanged.

## Already on main (not edited)

- `Assets/_Project/Art/Sprites/DeckGear/Trays/tray.png` (`deck-loop-kit/Art/trayIsoRig.js`): a stack-nest tray, 0.72 x
  0.44 x 0.25 m, flat tones, eight facings, drawn empty (the catch is laid on by the game). No grips, no fill states.
- `Assets/_Project/Art/Sprites/Gear/FishTray.png` (`fishTrayRig.js`): the old front-on lobster tray with a keyline.
  `container.fish_tray` (`Data/Boats/Containers/FishTray.asset`) has no fill pictures wired.
- `Assets/_Project/Art/Fishing/DeckCrate.png` (`deck-crate-kit/deckCrateRig.js`): main's deck crate, 0.72 x 0.56 x 0.40 m,
  lid on, wired as the pot days' landing crate.
- `docs/art/rigs/shellfishRig.js`: single mussels and clams as items (keylined); its mussel and clam tones are used here.

## Look doubts

- The diagonal facings of the containers step depth 2:1, not sin 40: a fifth shallower than true.
- The fish in the tray are one or two pixels deep at the straight-on facings (depth is foreshortened): they read as a
  layer of fish, not as single fish.
- The bed texture is made of 2 x 2 px cells of one tone on a staggered grid; seen whole it reads as clumps of shell,
  seen at 4x the cells show as small squares and the stagger as one-pixel steps on the clump tops.

## In the game

- **Beds.** The four placed picking beds (`Data/PickingBeds/StPeters{WestLedge,LedgeBench,WestTrail}Mussels`,
  `StPetersWestTrailOysters`) draw these pictures: mussel variants A, B and C, oyster variant A (full and part picked). The state follows the
  stock left (`PickingBedDef.FullSprite` / `PartPickedSprite` / `BareSprite`, thresholds `FullAtOrAboveFraction` and
  `BareAtOrBelowFraction`). The pictures' pivot is moved to the middle of the piece in the game metas so the art centres on
  the bed's pick point; a re-bake from this kit would put it back on the near edge.
- **Containers.** `Data/Boats/Containers/FishTray.asset` (`container.fish_tray`, extended), `ClamTote.asset`
  (`container.clam_tote`) and `LobsterCrate.asset` (`container.lobster_crate`) carry the hands, capacity, weights,
  grips and standing pictures. The set-piece rows and their identity fixtures are not imported: the containers and beds
  are the game's existing Def types.
- **Held back.** `CarryLobsterCrate_Part_*` and `CarryLobsterCrate_Full_*` are not imported: their one- and two-pixel
  patches (the lobster through the slats) break the no-dots rule. The crate shows its empty picture at every fill until
  clean part and full pictures land.
- **Held back.** `MusselBed_Bare_*` and `OysterBed_Bare_*` are not imported: in the game camera their spat and litter
  read as scattered dots on the rock. A picked-out bed shows its part-picked picture until a bare picture without
  isolated cells lands (`PickingBedDef.BareSprite` falls back to the part-picked one).