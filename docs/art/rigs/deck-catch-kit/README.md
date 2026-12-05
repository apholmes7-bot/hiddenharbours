# Deck catch kit: on deck and in hand

Live lobster, rock crab and green crab at their true size on a deck, the lobster held in the player's hand, the slatted
lobster crate (empty, half, full, two high), the wooden lath lobster pot (empty, with catch), and one pot-buoy mark per
fisher. 32 px to the metre, scale 1, the 3/4 view at 40 degrees, flat stepped tones, no outline, no dots, binary alpha. Day
only: nothing here carries a light, so there is no night picture.

**The view on the diagonals.** The crate and the pot show their top and their near side in every facing (look rule 4). On
the four straight-on facings they are the true 40 degree view. On the four diagonal facings the depth step is snapped to
2:1 (half a pixel of depth per pixel across, instead of sin 40 = 0.643) so every edge, slat and lath runs in even steps of
two pixels; heights are unchanged, so the diagonal pictures are about a fifth shallower than a true 40 degree view.

## Run it

Node 18 or later, built-ins only, from the repo root:

```
node docs/art/rigs/deck-catch-kit/bake.cjs                 # writes every picture, meta, sidecar, contract and set-piece row
node docs/art/rigs/deck-catch-kit/checks/check-kit.cjs     # proves the look rules and wiring; exit 0 = PASS
node docs/art/rigs/deck-catch-kit/review/contact-sheet.cjs # writes review/contact-sheet.png
```

The bake is byte for byte: a second run changes nothing, and `check-kit.cjs` re-runs it in memory and compares every file
on disk to it. A meta that exists keeps its GUID and sprite ids; a new meta's ids come from its asset path.

| File | What it is |
|---|---|
| `deckCatch.js` | the lobster, banded lobster, held lobster and the two crabs as hand-placed tone maps, with their palettes |
| `deckSolid.js` | the small renderer the crate and the pot share: solids by ray, thin lines (gaps, laths, bows) rasterised one pixel thick, a flatten pass with no dots |
| `crate.js` | the lobster crate: one box per crate, lid and side slat gaps as lines, rope handles, the catch seen through the gaps |
| `lobsterPot.js` | the wooden lath pot: sill, half-round arch and lath ends, lath gaps and oak bows as lines, netted entrances, the catch |
| `buoyMarks.js` | every pot-buoy scheme, the fisher table, and the buoy picture at the deck-loop buoy's own cell |
| `lib/plan.cjs` | the one list of pictures and pieces that the bake, the checks and the sheet all read |
| `lib/png.cjs`, `lib/meta.cjs` | PNG encode/decode; Unity metas (copied from the main street kit, ids derived from the path) |
| `gameplay/<piece>.gameplay.json` | per piece: size in metres and pixels, pivot, anchor, footprint, sort line, lights (none) |
| `sources.json` | sha256 of every script and of every picture's pixels |

## The pieces

All sizes at 32 px/m. "Pivot" is the pixel from the picture's top-left that the meta's custom pivot (alignment 9) sits on:
the piece's ground point.

| Piece | Pictures | Size | Pivot / anchor |
|---|---|---|---|
| Live lobster on the deck (`lobster`) | `DeckGear/DeckCatch/Lobster_<N NE E SE S SW W NW>` | body 0.32 m; 12 x 5 px side-on (0.38 x 0.16 m with the claws), 6 x 7 px end-on, 11 x 7 px diagonal | the middle of its footprint: (6,3) W and E, (3,4) N, (3,3) S, (6,3) NW and SW, (5,3) NE and SE |
| Banded lobster (`lobster_banded`) | `LobsterBanded_<8 headings>` | as above; a one-pixel pale band on each claw | as above |
| Lobster in the player's hand (`lobster_held`, `lobster_held_banded`) | `LobsterHeld_<L R>`, `LobsterHeldBanded_<L R>` | 10 x 8 px (0.31 x 0.25 m) | the grip (5,2): the middle of the hand across the back; pins to the character rig's hand anchor |
| Held lobster, no hand (`lobster_held_bare`, `lobster_held_bare_banded`) | `LobsterHeldBare_<L R>`, `LobsterHeldBareBanded_<L R>` | 10 x 8 px | the grip (5,2), for any carrier's own hand |
| Rock crab (`rock_crab`) | `RockCrab_<N E S W>` | carapace 0.13 m; 8 x 5 px (N/S, legs spread), 6 x 5 px (E/W) | the middle of its footprint: (4,3) N/S, (3,3) E/W |
| Green crab (`green_crab`) | `GreenCrab_<N E S W>` | carapace 0.08 m; 5 x 4 px (N/S), 4 x 4 px (E/W) | (3,2) N/S, (2,2) E/W |
| Lobster crate (`prop.lobster_crate`) | `LobsterCrate_<Empty Half Full>_<face>`, eight faces each | 0.9 x 0.6 x 0.35 m; 28 x 21 px long side on (N, S), 20 x 27 px end on (W, E), 34 x 25 px diagonal | the ground under the middle: (14,15), (10,18), (17,17). Anchor `top` at z 0.35 m |
| Lobster crates, two high (`prop.lobster_crate_stack`) | `LobsterCrateStack_<face>` | 0.9 x 0.6 x 0.70 m; 28 x 29, 20 x 35, 34 x 34 px | the ground under the lower crate: (14,23), (10,26), (17,26). Anchor `top` at z 0.70 m |
| Lobster pot (`prop.lobster_pot`) | `DeckGear/LobsterPot/LobsterPot_<Empty Catch>_<face>`, eight faces each | 0.9 x 0.55 x 0.40 m, half-round bow-top; 28 x 18 px long side on, 18 x 28 px end on, 32 x 23 px diagonal | the ground under the middle: (14,12), (9,19), (16,15). Anchor `top` at z 0.40 m |
| Pot buoy marks (`buoy_marks`) | `DeckGear/Buoys/Marks/BuoyMark_<scheme>` | 10 x 32 px, the deck-loop buoy's own cell | (5,30) under the keel toggle, the deck-loop buoy's own pivot |

Footprints: deck catch blocks nothing; the crates block walk with their 0.9 x 0.6 m rectangle, the pot with its
0.9 x 0.55 m one (per rig dir in the sidecar). Sort line: deck catch, crates and pot y-sort at the pivot; the held lobster
draws with the hand that holds it.

**Headings.** Deck catch is never turned with the boat: `PotDeckWorkController` keeps every deck prop screen-upright
(`LateUpdate`, "never rotated") and `NpcPotDeck` places the catch as unrotated children. So the art carries the turn
itself: eight headings for the lobster (long, so its heading reads), four for the crabs (round, sideways walkers). E, NE
and SE are the mirrors of W, NW and SW (the key light is from above, so a mirror stays lit right).

**Crate and pot facings** follow the set-piece convention: rig dir d turns the piece d x 45 degrees counterclockwise, dir
4 shows the long side (local +y, the show face) to the camera; frames run clockwise in the row (rig dir 0, 7, 6 ... 1).

**Crate tones.** One flat step of a weathered grey-brown wood ramp per face: lid 4, west / south-west 3, south 2, east /
south-east 1, one step darker than the first draft so the crate separates from the dory's pine deck (#937d60). Slat gaps
(four across the lid, two along each long side) are one-pixel lines showing the inside: a darker step, or the olive catch.

**Pot tones.** Grey weathered laths (cool, apart from the warm deck), oak bows and sill, a tarred-net entrance in each end.
Each lath is one flat step by the normal at its middle, so tones change only at a gap; a lath seen past the crown at a
glance takes the step of its neighbour and its gap is not drawn, so no one-pixel sliver sits on the silhouette.

## The lobster pot replaces the front-on pot

The pot in the game today is `Assets/_Project/Art/Fishing/PotWood.png` (and `PotWoodWet.png`), baked from
`docs/art/rigs/potRig.js` ("wood": the half-round bow-top lath parlour trap): one front-on picture in a 44 x 36 px cell,
pivot (22,32) at the front runner's foot (meta pivot 0.5, 0.111), body 32 px (1.0 m) wide, with a 1 px keyline. It is held
by `Assets/_Project/Data/Traps/LobsterTrap.asset` (`TrapDef`, `trap.lobster`) as `TrapSprite` and `TrapSpriteWet`, and drawn
by `PotDeckWorkController.RefreshPotSprite` (wet while the pot holds animals, dry once picked empty) at `PotWorldPos`, the
pot's place on the deck. (The deck-loop kit's `trapIsoRig.js` also bakes an eight-facing wooden bow-top, at
`Assets/_Project/Art/Sprites/DeckGear/Traps/wood.png`, with dither; no data uses it.)

To swap in (gameplay data, not done here): `TrapSprite` -> `LobsterPot_Empty_S`, `TrapSpriteWet` (the pot while it holds
animals) -> `LobsterPot_Catch_S`. Same scale (32 px/m) and the same half-round lath build; the new pivot is the ground
under the middle of the pot (the point `PotWorldPos` names, and the deck-loop TrapIso convention), so the art sits about
0.18 m further up the deck on screen than the old front-foot pivot put it. A placed pot (wharf, stacks) uses the
`prop.lobster_pot` set-piece row.

## Set-piece rows

`Assets/_Project/Data/SetPieces/SetPiece_lobsterCrate.asset` (`prop.lobster_crate`, state `empty`, variants `state=half`
and `state=full`), `SetPiece_lobsterCrateStack.asset` (`prop.lobster_crate_stack`) and `SetPiece_lobsterPot.asset`
(`prop.lobster_pot`, state `empty`, variant `state=catch`), each with its identity fixture in
`Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/`. Layer raised, walk solid, mount ground, no light.

No data rows for the catch or the buoys: the Defs that would carry them (`DeckWorkDef` rules, `NpcPotDayDef`,
`BoatOwnerDef`) are gameplay data, not art data. The wiring each needs is listed below.

## The shrunk icon

The "shrunk icon" is `Assets/_Project/Art/Fishing/LobsterDeck.png` (384 x 48: eight 48 px frames, keylined), named by the
lobster rule of `Assets/_Project/Data/Traps/PotDeckWork.asset` (and `RockCrabDeck.png`, `GreenCrabDeck.png` the same way).
The player's own deck work draws it at its native 48 px (about 1.5 m on the deck). The fishers' boats draw it smaller:
`Assets/_Project/Code/App/NpcPotDeck.cs` scales every crate slot by `NpcPotDayDef.CatchDrawScale` (constructor, line 108:
`_crates[g][j].transform.localScale = new Vector3(def.CatchDrawScale, def.CatchDrawScale, 1f);`) and the animal in hand
the same way (`Carry`, line 318: `float scale = sprite == _def.LandingCrateSprite ? 1f : _def.CatchDrawScale;`), with
`CatchDrawScale: 0.4` on `NmcArsenaultLeoPotDay.asset`, `NmcDoironYvettePotDay.asset` and `NmcGallantMariePotDay.asset`.
The landed crate is `Assets/_Project/Art/Sprites/Crate.png` (a 32 px generic box) via `LandingCrateSprite`.

Wiring owed (gameplay data and code, not done here): point the `PotDeckWork.asset` lobster, rock crab and green crab rules
at `Lobster_*`, `RockCrab_*`, `GreenCrab_*`; set `CatchDrawScale` to 1 on the three pot days (the new art is at true size);
point `LandingCrateSprite` at `LobsterCrate_Full_S` (or place `prop.lobster_crate` by state); hold `LobsterHeld_*` (or the
bare one with the rig's own hand) at the character rig's hand anchor in place of the scaled deck frame.

## Pot buoy marks

One scheme per fisher, none shared, none the player's, and none the player's colours the other way round. Seven of the
eight schemes the deck-loop kit registers are kept verbatim (`check-kit.cjs` reads them back from
`deck-loop-kit/Art/buoyIsoRig.js`); SideDragger is recoloured by the owner's ruling of 12-05 (it was the player's rust and
yellow swapped); three are new. Coats as the deck-loop buoy wears
them: `top` = spindle and ball, `sec` = upper float, `pri` = lower float; on the water the pot float's body is `pri`, its
band `sec`.

| Fisher | Harbour | Old scheme (what the data holds today) | New scheme |
|---|---|---|---|
| Leo Arsenault | Nine Mile Creek | LobsterBoat; pot-day float body green with the shared navy band | **LobsterBoat** (kept): red / white / black |
| Yvette Doiron | Nine Mile Creek | CoastalPacket; float body red, shared navy band | **CoastalPacket** (kept): dark red / green / cream |
| Marie Gallant | Nine Mile Creek | CapeIslander; float body blue, shared navy band | **CapeIslander** (kept): sage / navy / white |
| Ross MacDonald | Nine Mile Creek | SternTrawler; no pot day yet | **SternTrawler** (kept): slate / orange / white |
| Hughie Campbell | Nine Mile Creek | SideDragger (rust / yellow / navy, the player's colours swapped); no pot day yet | **SideDragger** (recoloured): blue / cream / black |
| Monique Landry | St Peters | none on main; the open St Peters pot-boat work gives her LobsterBoat (Leo Arsenault's) and the player's yellow float | **StPetersRose** (new): pink / white / purple |
| Basil Samson | St Peters | none (licence #2, no boat or gear yet) | **SamsonLime** (new): green-lime / black / orange |
| Celeste Bernard | Nine Mile Creek | Tanker (rock crab, her skiff) | **Tanker** (kept): grey / red / black |
| Alma Boudreau | Nine Mile Creek | Dory | **Dory** (kept): brown / cream / red |
| Dan Peters | Nine Mile Creek | Punt | **Punt** (kept): teal / white / yellow |
| Armand Chiasson | St Peters (arrival skipper) | CapeIslander (Marie Gallant's), `Data/Boats/Skippers/StPetersArrivalSkipper.asset` | **ChiassonPurple** (new): purple / white / red |
| the player | - | GameConfig `PlayerPotFloatColour` yellow, band rust | unchanged (shown for comparison) |

Every new scheme differs from every other, and from the player's, in at least two of its three coats in order.

Changes owed (not made here, because they are gameplay data or code, or gated by a test this kit may not edit):
- Monique Landry's boat-owner row (open St Peters pot-boat work): `BuoyScheme` LobsterBoat -> StPetersRose, and her pot-day
  `BuoyColour` from the player's yellow (0.95, 0.72, 0.12) to StPetersRose's pink `#cf4f7c`. `BoatOwnerDef` schemes are
  checked against the deck-loop kit's baked schemes, so StPetersRose (and the other two) need baking into that kit first.
- Armand Chiasson: `BuoyScheme` CapeIslander -> ChiassonPurple. Basil Samson: SamsonLime when he gets an owner row.
- SideDragger's new colours (`#3a6ea5` / `#d8c8a0` / `#1d2226`) belong in the deck-loop kit's `buoyIsoRig.js` SCHEMES and
  its baked buoy; that kit is not this kit's to edit, so the deck-loop buoy still wears the old rust / yellow / navy.
- The pot floats on the water (`NpcPotDayDef.BuoyColour` plus one shared navy band) should take body = `pri`,
  band = `sec` from the fisher's scheme; that needs a per-fisher band colour in `NpcPotDayDef` and `PotFloatPaint`.
- The St Peters ambient fleet palette reuses the Nine Mile Creek fishers' float colours; it should draw from the unused
  schemes instead.

## What existed (not redrawn)

- `Assets/_Project/Art/Fishing/LobsterDeck.png`, `RockCrabDeck.png`, `GreenCrabDeck.png`: the 48 px keylined deck frames
  (cooked red lobster, outline), the shrunk icon above. Replaced in use by this kit's pictures once wired.
- The held lobster in `Assets/_Project/Data/Art/CatchItemLibrary.asset` (`Crust2Held_lobster`, a held mesh): a different
  path (catch held up for show), not touched.
- The deck-loop kit's buoy (`docs/art/rigs/deck-loop-kit/Art/buoyIsoRig.js`) and its eight schemes: seven kept, SideDragger
  recoloured here only; the marks reuse its cell, pivot and silhouette.
- `Assets/_Project/Art/Sprites/Crate.png`: a generic 32 px box, not a lobster crate.
- `Assets/_Project/Art/Fishing/PotWood.png` / `PotWoodWet.png` (`potRig.js`): the front-on keylined pot this kit's lobster pot
  replaces; `Assets/_Project/Art/Sprites/DeckGear/Traps/wood.png` (`trapIsoRig.js`): an eight-facing dithered bow-top no data
  uses. Neither is edited.
- Live shell colours from `docs/art/rigs/crustaceanRig2.js` (LIVE); hand tones from the character rig's fair skin.

## Look doubts

- The diagonal facings of the crate and the pot step depth 2:1, not sin 40 (see the top): a fifth shallower than true.
- The catch through the gaps is olive runs of two pixels or more on one-pixel gaps: it reads as "something inside", not as
  whole lobsters, at true size.
- The pot's long side on (N, S) has a straight top edge (the crown runs the length): it reads as a rounded top by its lath
  tones, lightest at the crown.
- The green crab is 5 x 4 px: at true size it reads as a small green fleck (the owner ruled this fine).
