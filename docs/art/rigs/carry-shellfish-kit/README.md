# Carry and shellfish kit: two-hand containers and shellfish beds

Three containers the player lifts with both hands (a fish tray, a clam tote, a lobster crate), each empty, part full and
full in eight facings, with real sizes, weights and two grip points in data; and the shellfish beds for the island's
south-west ledge (a mussel bed and an oyster bed, full, part picked and bare, three variants each) as 2 m ragged pieces
that stand alone or sit side by side in any order. 32 px to the metre, scale 1, the 3/4 view at 40 degrees, flat stepped tones in patches of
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
| `solid.js` | the solid renderer, copied from the deck catch kit (#1686, not on main); new here: the open tub, contents drawn as flat shapes (`fillArt`), the no-specks pass |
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
- **Seen straight on, the box shows its top.** On the four straight facings the near wall is one darker flat tone with
  nothing drawn on it (no rib, vent, board gap or handle) and its top row is the near rim, the lightest step; the far
  inside wall and the contents read with the rim as the top face. The diagonals keep their ribs, vents and board gaps.
- **Contents are drawn shapes.** The fish and the lobsters are flat shapes drawn on the contents (`fillArt` in
  `solid.js`), placed whole inside the opening: the true view would squash a fish to a stripe one or two pixels deep.
  The full fish tray holds four or five whole fish (cod and haddock, a dark back and a pale belly, heads and tails, on
  ice), the part tray two or three. The lobster crate is open at the top: the live lobster is a solid dark red mass seen
  from above over the rim, with bold flat shapes on it (a back and its claws): three full, one or two part. The clams
  stay in plan.
- **The lobster crate is redrawn here.** Same 0.9 x 0.6 x 0.35 m, same weathered spruce and rope as the deck catch kit's
  crate (#1686), but drawn open with the lobster seen from above, so its 24 pictures now differ from #1686's
  `LobsterCrate_<Empty|Half|Full>_*` (which stay as they are). It has its own id because it is the crate the player lifts;
  if both land, one picture set can serve both rows (this one, the newer drawing).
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
- **It lies on the terrain's own rock.** The piece paints only the shellfish and, on a bare bed, the scuffed patches and
  broken shell; bare rock is transparent, so the bed takes whatever rock the ground draws on the ledge. The colours lean
  to the ledge: a mussel bed is slate shell and dark weed-brown byssus, an oyster bed pale shell on dark rock. The sheet shows it on wet red sandstone (`#784a3a`, the rock kit's sandstone at its wet tide).
- **A patch that stands alone.** A bed is often placed by itself, so every piece is a ragged patch, not a block: it
  thins out toward the piece's edge, closed gaps of bare rock show through inside it (full two or more, part one or
  more), no straight run of its outline is longer than 6 px, there is no line one cell thick, and the 3 x 3 px corners are
  always bare.
- **Built so no dot or speck can happen.** A grid of 2 x 2 px cells, every other column one pixel lower. Every cell is
  one flat tone, so every mark is a patch of four pixels or more. A cell is covered where one noise value passes the
  state's threshold, the same noise for every state; each piece is then cleaned up on its own (one-cell holes filled,
  lines one cell thick taken off, small clumps dropped, long straight runs broken, a closed gap opened where too few are
  left), and part is kept inside full and bare inside part, so the state swaps in place. A covered cell is the near-side
  tone where the cell below is bare (one step darker than the mass, so it reads as the clump's near side and not as an
  outline), else the mass (mussel: slate shell or weed-brown byssus; oyster: dark rock between the shells). The light tone
  (a mussel's lit back, an oyster's pale shell) is laid only as whole groups of 2 x 2 cells, so every light patch holds a
  3 x 3 px square. The bottom cell of every odd column lies across the seam to the piece below: each half takes the tone
  of the cell it lies against in its own piece, so it is never a patch of two, whatever piece is beside it.
- **Bare.** A picked-out bed is one to four larger scuffed patches (the stain where the bed was scraped off), with broken
  shell clumps of 2 x 2 cells or more on some of them (slate with lit backs for mussels, pale shell for oysters). Nothing
  is scattered: a patch under 12 cells is dropped, and a shell cell in no clump is scuff.
- **Any two pieces meet.** The noise is an edge noise that repeats every piece, blended into a variant noise from the
  cells touching the edge inward over 8 px. In a field every cell takes its cover from its own piece cleaned up alone, and
  the only cells read across a seam (the seam cell, and the cell below for the near side) are pure edge noise, never
  changed. So any two pieces of one state, any variants, any side, put side by side are exactly what the field drawing
  makes (the check proves it for every pair: the seam cells and the near sides agree, whichever neighbour is there), and a
  field shows no repeat. Where they meet both thin out, so a seam is a ragged lane of rock with clumps running across it;
  a run of outline that touches a piece's top or bottom is kept to 3 px, so no pair of pieces, of any states, makes a
  straight run over 6 px or a speck across the seam (checked for every pair).
- **Where.** Drawn for the West Ledges reef bench (`coast.stp_west_ledges`), which bares at a spring low. The picking
  rule's beds (`pickingbed.st_peters_mussels`, `pickingbed.st_peters_oysters`) stand at the bar-head beach in data today;
  placing these pieces, and moving or adding beds, is world-content work.

## No specks

Every patch of one colour is at least four pixels (8-connected, so a diagonal one-pixel line counts as one long patch).
The check fails on any smaller patch in any picture, in every bed tiled with itself, and in every pair of beds joined
side by side and one above the other (same state and mixed states).
- The beds are built of one-tone cells (above), so they meet it by construction.
- All three containers ask the renderer for it (`minPatch: 4` in `solid.js`): a smaller patch takes the colour it
  shares the most edge with. The clams are larger (0.10 x 0.075 m, one flat tone each), a vent slot is four pixels tall
  and one colour (the clams' side where the fill is over its middle, else the dark slot), and every fish and lobster
  shape is drawn in runs of four pixels or more.
- No picture is excepted. The lobster crate, once #1686's pixels with 115 small patches, is redrawn here and held to the
  rule like the rest.

Before this rule: the beds had 737 patches under four pixels (1474 pixels, 7.6% of their pixels), the fish tray and
clam tote 216 (481 pixels), the lobster crate 115. Now: 0 everywhere.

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
- The fish and the lobsters are drawn flat on the contents at their drawn size in every facing, not in the true view
  (which would squash them to a stripe): a fish lies across the picture in every facing.
- The bed texture is made of 2 x 2 px cells of one tone on a staggered grid; seen whole it reads as clumps of shell,
  seen at 4x the cells show as small squares and the stagger as one-pixel steps on the clump tops.
- A bed's near side is one step darker than its mass along the foot of every clump; on the light ledge it reads as the
  clump's near face, on the dark ledge it almost disappears.
