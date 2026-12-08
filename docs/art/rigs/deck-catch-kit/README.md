# Deck catch kit: on deck and in hand

Live lobster, rock crab and green crab at their true size on a deck, the lobster held in the player's hand, the slatted
lobster crate (empty, half, full, two high), the wooden lath lobster pot (empty, with catch), and one pot-buoy mark per
fisher. 32 px to the metre, scale 1, the 3/4 view at 40 degrees, flat stepped tones, no outline, no dots, binary alpha. Day
only: nothing here carries a light, so there is no night picture.

**The view on the diagonals.** The crate and the pot show their top and their near side in every facing (look rule 4). On
the four straight-on facings they are the true 40 degree view. On the four diagonal facings the depth step is snapped to
2:1 (half a pixel of depth per pixel across, instead of sin 40 = 0.643) so every edge, slat and lath runs in even steps of
two pixels; heights are unchanged, so the diagonal pictures are about a fifth shallower than a true 40 degree view.

## Decided: what this kit writes over main, and what it holds back

The choices between this kit and main's own pictures (see "Duplicates on main" below) are made, and the bake applies them:

- **Taken:** the deck lobster and crabs, the held lobster, the pot and the buoy marks. Where main already draws the thing,
  the bake writes this kit's pixels into **main's own file** (`REPLACE` in `lib/plan.cjs`). The sheet keeps its size and its
  `.meta` (GUID, sprite ids, rects, pivots) is never written, so every reference to it stays put:

  | Main's file | Used by | Filled with |
  |---|---|---|
  | `Fishing/LobsterDeck.png` (8 cells 48 x 48, pivot 24,24) | `PotDeckWork.asset` lobster rules: crawl 0-5, rear 6, defend 7 | `Lobster_W` in the six crawl cells, `Lobster_S` for rear and defend |
  | `Fishing/RockCrabDeck.png`, `GreenCrabDeck.png` (same cells) | the crab rules | `RockCrab_S` / `GreenCrab_S` in every cell |
  | `Fishing/Storage/CatchItem2_lobster.png` (4 cells 64 x 64, pivot 32,40) | `CatchItemLibrary` laid lobster, four lay variants | `Lobster_W`, `_SW`, `_E`, `_NW` |
  | `Fishing/Storage/CatchItem2_crab.png` (same cells) | laid crab | `RockCrab_N`, `_E`, `_S`, `_W` |
  | `Fishing/Storage/Crust2Held_lobster.png` (8 facing rows x 2 frames, 64 x 64, grip 32,16) | the held lobster, player and fishers | `LobsterHeldBare_R` for facings N, NE, E, SE; `_L` for S, SW, W, NW (the carrier's own hand) |
  | `Fishing/PotWood.png`, `PotWoodWet.png` (44 x 36, pivot 22,32 = the front foot) | `LobsterTrap.asset` TrapSprite / TrapSpriteWet | `LobsterPot_Empty_SW` / `LobsterPot_Catch_SW`, bottom edge on the old foot line |

  The pictures are true size, so the deck animals are far smaller than the 48 px drawings they replace. The crawl cells all
  hold one still picture (this kit draws no crawl cycle), and rear and defend show the head-on view (no raised-claw pose).
  The buoy marks stay in their own folder: main's `DeckGear/Buoys/<scheme>.png` are the deck-loop kit's baked sheets, pinned by
  its recipes and contract and used by no data, so they are not written over here.
- **Held back, main kept:** the lobster crate and its two-high stack (`HOLD` in `lib/plan.cjs`). The kit still draws them
  (`plan(ctx, { withHeld: true })`, the review sheet) but writes no picture, set-piece row or fixture for them; main's
  `Fishing/DeckCrate.png` stays the crate.
  *For a later art pass:* to come back as the open, half, full and two-high states of main's crate, this crate has to be
  redrawn at main's size, 0.72 x 0.56 x 0.40 m instead of 0.9 x 0.6 x 0.35 m, with main's lid line, lighter wood and eight true
  40 degree turntable facings (not the 2:1 diagonals). Then it reads as main's crate opened, and can return as the wharf set
  pieces `prop.lobster_crate` and `prop.lobster_crate_stack`.
- **No change:** totes and buckets stay main's.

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
| Lobster crate (`prop.lobster_crate`), **held: drawn, not written** | `LobsterCrate_<Empty Half Full>_<face>`, eight faces each | 0.9 x 0.6 x 0.35 m; 28 x 21 px long side on (N, S), 20 x 27 px end on (W, E), 34 x 25 px diagonal | the ground under the middle: (14,15), (10,18), (17,17). Anchor `top` at z 0.35 m |
| Lobster crates, two high (`prop.lobster_crate_stack`), **held** | `LobsterCrateStack_<face>` | 0.9 x 0.6 x 0.70 m; 28 x 29, 20 x 35, 34 x 34 px | the ground under the lower crate: (14,23), (10,26), (17,26). Anchor `top` at z 0.70 m |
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
`Assets/_Project/Art/Sprites/DeckGear/Traps/wood.png`, in flat tones since main's flat pass, still with many one-pixel
dots; no data uses it. See "Duplicates on main" below.)

Applied by pixels instead (see "Decided" at the top): PotWood and PotWoodWet now hold the south-west view, its foot on the old foot line, so no data changes. The earlier data swap read: `TrapSprite` -> `LobsterPot_Empty_S`, `TrapSpriteWet` (the pot while it holds
animals) -> `LobsterPot_Catch_S`. Same scale (32 px/m) and the same half-round lath build; the new pivot is the ground
under the middle of the pot (the point `PotWorldPos` names, and the deck-loop TrapIso convention), so the art sits about
0.18 m further up the deck on screen than the old front-foot pivot put it. A placed pot (wharf, stacks) uses the
`prop.lobster_pot` set-piece row.

## Set-piece rows

The crate rows are held back (main keeps its crate); only the pot row is written. As first drafted: `Assets/_Project/Data/SetPieces/SetPiece_lobsterCrate.asset` (`prop.lobster_crate`, state `empty`, variants `state=half`
and `state=full`), `SetPiece_lobsterCrateStack.asset` (`prop.lobster_crate_stack`) and `SetPiece_lobsterPot.asset`
(`prop.lobster_pot`, state `empty`, variant `state=catch`), each with its identity fixture in
`Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/`. Layer raised, walk solid, mount ground, no light.

No data rows for the catch or the buoys: the Defs that would carry them (`DeckWorkDef` rules, `NpcPotDayDef`,
`BoatOwnerDef`) are gameplay data, not art data. The wiring each needs is listed below.

## The shrunk icon

The "shrunk icon" was `Assets/_Project/Art/Fishing/LobsterDeck.png` (384 x 48: eight 48 px frames, keylined, cooked red),
named by the lobster rule of `Assets/_Project/Data/Traps/PotDeckWork.asset` (and `RockCrabDeck.png`, `GreenCrabDeck.png`
the same way). On main today:
- The fishers' boats no longer shrink anything. `Assets/_Project/Code/App/NpcPotDeck.cs` draws the laid catch with
  `FishArtLibrary.LaidCatchSprite` (`Assets/_Project/Art/Fishing/Storage/CatchItem2_lobster.png`) and the animal in hand
  with `FishArtLibrary.HeldCatchSprite` (`Crust2Held_lobster.png`), both at true size; `NpcPotDayDef.CatchDrawScale` is
  marked "NO LONGER READ" (the pot days still hold 0.4). Her stowed catch stands as crates (`StowAsCrates`), drawn from
  `DeckCrateFacings`, else `LandingCrateSprite`, which all four pot days now point at main's own
  `Assets/_Project/Art/Fishing/DeckCrate.png` (`docs/art/rigs/deck-crate-kit/deckCrateRig.js`).
- The player's own deck work still draws `LobsterDeck.png` (and the two crab frames) at its native 48 px (about 1.5 m on
  the deck): `PotDeckWork.asset` is unchanged.

Applied by pixels (see "Decided" at the top): the three deck sheets now hold this kit's pictures, so no rule changes. The earlier wiring note read: point the `PotDeckWork.asset` lobster, rock crab and green crab rules at
`Lobster_*`, `RockCrab_*`, `GreenCrab_*` (or at main's laid catch, whichever the owner keeps; see "Duplicates on main").
The NPC deck's crate and held lobster are wired to main's pictures already; nothing more is owed there.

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
| Monique Landry | St Peters | LobsterBoat (Leo Arsenault's), `Data/Boats/Skippers/StPetersLandryMonique.asset`; pot-day float pink (0.84, 0.32, 0.6) | **StPetersRose** (new): pink / white / purple |
| Basil Samson | St Peters | none (licence #2, no boat or gear yet) | **SamsonLime** (new): green-lime / black / orange |
| Celeste Bernard | Nine Mile Creek | Tanker (rock crab, her skiff) | **Tanker** (kept): grey / red / black |
| Alma Boudreau | Nine Mile Creek | Dory | **Dory** (kept): brown / cream / red |
| Dan Peters | Nine Mile Creek | Punt | **Punt** (kept): teal / white / yellow |
| Armand Chiasson | St Peters (arrival skipper) | CapeIslander (Marie Gallant's), `Data/Boats/Skippers/StPetersArrivalSkipper.asset` | **ChiassonPurple** (new): purple / white / red |
| the player | - | GameConfig `PlayerPotFloatColour` yellow, band rust | unchanged (shown for comparison) |

Every new scheme differs from every other, and from the player's, in at least two of its three coats in order.

Changes owed (not made here, because they are gameplay data or code, or gated by a test this kit may not edit):
- Monique Landry's boat-owner row: `BuoyScheme` LobsterBoat -> StPetersRose. Her pot-day `BuoyColour` has already left
  the player's yellow on main: it is pink (0.84, 0.32, 0.6), about `#d6529a`, close to StPetersRose's `#cf4f7c`; either
  pink reads as hers. `BoatOwnerDef` schemes are checked against the deck-loop kit's baked schemes
  (`BoatOwnerContentTests`, unchanged on main), so StPetersRose (and the other two) need baking into that kit first.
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
- `Assets/_Project/Art/Sprites/Crate.png`: a generic 32 px box, not a lobster crate (the pot days no longer use it).
- `Assets/_Project/Art/Fishing/PotWood.png` / `PotWoodWet.png` (`potRig.js`): the front-on keylined pot this kit's lobster pot
  replaces; `Assets/_Project/Art/Sprites/DeckGear/Traps/wood.png` (`trapIsoRig.js`): an eight-facing dithered bow-top no data
  uses. Neither is edited.
- Live shell colours from `docs/art/rigs/crustaceanRig2.js` (LIVE); hand tones from the character rig's fair skin.

## Duplicates on main (decided: see the top)

Main now has its own picture of four things this kit draws. Nothing of main's is edited or removed; the owner picks.

| Thing | Main | This kit | Suggest |
|---|---|---|---|
| Lobster crate | `Assets/_Project/Art/Fishing/DeckCrate.png` (`deck-crate-kit/deckCrateRig.js`, the fleet turntable; 0.72 x 0.56 x 0.40 m, lid on, 8 facings; wired as `LandingCrateSprite` and `DeckCrateFacings` on all four pot days) | `Assets/_Project/Art/Sprites/DeckGear/DeckCatch/LobsterCrate_*`, `LobsterCrateStack_*`, rows `prop.lobster_crate`, `prop.lobster_crate_stack` (`deckSolid.js`; 0.9 x 0.6 x 0.35 m, open top, empty / half / full, two high) | **Main's** on every deck: it is what the deck code and the pot days point at, and it is drawn on the same turntable as the boats. Keep this kit's crate only if open crates (half, full) and the two-high stack are wanted as wharf set pieces; otherwise retire it. |
| Lobster pot | `Assets/_Project/Art/Sprites/DeckGear/Traps/wood.png` (`deck-loop-kit/Art/trapIsoRig.js`, 8 facings, flat tones, many one-pixel dots; no data uses it) | `Assets/_Project/Art/Sprites/DeckGear/LobsterPot/LobsterPot_*`, row `prop.lobster_pot` | **This kit's**: flat, no dots. Neither is wired; `LobsterTrap.asset` still holds the front-on keylined `PotWood.png`, so the swap above still stands. |
| Lobster on deck | `Assets/_Project/Art/Fishing/Storage/CatchItem2_lobster.png` (true size, 4 variants, a few one-pixel dots; drawn by `NpcPotDeck` through `FishArtLibrary`) | `Assets/_Project/Art/Sprites/DeckGear/DeckCatch/Lobster_*`, `LobsterBanded_*` (8 facings, live olive, no dots) | **This kit's** by look (no dots, live olive, matches the catch seen in the crate), **main's** if one picture for every catch through `FishArtLibrary` matters more. Either way the player's deck still draws the keylined `LobsterDeck.png`. |
| Lobster in hand | `Assets/_Project/Art/Fishing/Storage/Crust2Held_lobster.png` (8 facings x 2 frames; the fishers' held catch) | `Assets/_Project/Art/Sprites/DeckGear/DeckCatch/LobsterHeld*_L`, `_R` | As the deck lobster: keep the held one from the same source as the deck one. |
| Pot buoys | `Assets/_Project/Art/Sprites/DeckGear/Buoys/<scheme>.png` (deck-loop kit, flat tones, one-pixel dots; the schemes `BoatOwnerDef` is tested against) | `Assets/_Project/Art/Sprites/DeckGear/Buoys/Marks/BuoyMark_<scheme>` (same cell and view, no dots, SideDragger recoloured, three new schemes) | **This kit's** for the look and the one-mark-per-fisher set, once the deck-loop kit bakes the new schemes; until then main's stay what the data points at. |

Side by side on the deck tone, main's crate and pot are lighter, newer wood; this kit's are greyer, weathered wood one
step darker (the owner's ruling of 12-05). The straight-on facings share one view; this kit's diagonals step 2:1 (see the
top), a little shallower than main's turntable diagonals. The buoys match in view, cell and tone.

## Look doubts

- The diagonal facings of the crate and the pot step depth 2:1, not sin 40 (see the top): a fifth shallower than true.
- The catch through the gaps is olive runs of two pixels or more on one-pixel gaps: it reads as "something inside", not as
  whole lobsters, at true size.
- The pot's long side on (N, S) has a straight top edge (the crown runs the length): it reads as a rounded top by its lath
  tones, lightest at the crown.
- The green crab is 5 x 4 px: at true size it reads as a small green fleck (the owner ruled this fine).
