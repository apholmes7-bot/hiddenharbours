# Deck catch kit: on deck and in hand

Live lobster, rock crab and green crab at their true size on a deck, the lobster held in the player's hand, the slatted
lobster crate (empty, half, full, two high), and one pot-buoy mark per fisher. 32 px to the metre, scale 1, the 3/4 view at
40 degrees, flat stepped tones, no outline, binary alpha. Day only: nothing here carries a light, so there is no night
picture.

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
| `crate.js` | the lobster crate as an exact box ray caster (one flat tone per face, slat gaps one clean pixel row) |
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
| Lobster crate (`prop.lobster_crate`) | `LobsterCrate_<Empty Half Full>_<face>`, eight faces each | 0.9 x 0.6 x 0.35 m (+2.5 cm rope handles each end); 30 x 21 px long side on, 20 x 27 px end on, 34 x 30 px diagonal | the ground under the middle: (15,15), (10,18), (17,19). Anchor `top` at z 0.35 m |
| Lobster crates, two high (`prop.lobster_crate_stack`) | `LobsterCrateStack_<face>` | 0.9 x 0.6 x 0.70 m; 30 x 29, 20 x 35, 34 x 39 px | the ground under the lower crate: (15,23), (10,26), (17,28). Anchor `top` at z 0.70 m |
| Pot buoy marks (`buoy_marks`) | `DeckGear/Buoys/Marks/BuoyMark_<scheme>` | 10 x 32 px, the deck-loop buoy's own cell | (5,30) under the keel toggle, the deck-loop buoy's own pivot |

Footprints: deck catch blocks nothing; the crates block walk with their 0.9 x 0.6 m rectangle (per rig dir in the sidecar).
Sort line: deck catch and crates y-sort at the pivot; the held lobster draws with the hand that holds it.

**Headings.** Deck catch is never turned with the boat: `PotDeckWorkController` keeps every deck prop screen-upright
(`LateUpdate`, "never rotated") and `NpcPotDeck` places the catch as unrotated children. So the art carries the turn
itself: eight headings for the lobster (long, so its heading reads), four for the crabs (round, sideways walkers). E, NE
and SE are the mirrors of W, NW and SW (the key light is from above, so a mirror stays lit right).

**Crate facings** follow the set-piece convention: rig dir d turns the crate d x 45 degrees counterclockwise, dir 4 shows
the long side to the camera; frames run clockwise in the row (rig dir 0, 7, 6 ... 1).

## Set-piece rows

`Assets/_Project/Data/SetPieces/SetPiece_lobsterCrate.asset` (`prop.lobster_crate`, state `empty`, variants `state=half`
and `state=full`) and `SetPiece_lobsterCrateStack.asset` (`prop.lobster_crate_stack`), each with its identity fixture in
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

One scheme per fisher, none shared, none the player's. The eight schemes the deck-loop kit registers are kept verbatim
(`check-kit.cjs` reads them back from `deck-loop-kit/Art/buoyIsoRig.js`); three are new. Coats as the deck-loop buoy wears
them: `top` = spindle and ball, `sec` = upper float, `pri` = lower float; on the water the pot float's body is `pri`, its
band `sec`.

| Fisher | Harbour | Old scheme (what the data holds today) | New scheme |
|---|---|---|---|
| Leo Arsenault | Nine Mile Creek | LobsterBoat; pot-day float body green with the shared navy band | **LobsterBoat** (kept): red / white / black |
| Yvette Doiron | Nine Mile Creek | CoastalPacket; float body red, shared navy band | **CoastalPacket** (kept): dark red / green / cream |
| Marie Gallant | Nine Mile Creek | CapeIslander; float body blue, shared navy band | **CapeIslander** (kept): sage / navy / white |
| Ross MacDonald | Nine Mile Creek | SternTrawler; no pot day yet | **SternTrawler** (kept): slate / orange / white |
| Hughie Campbell | Nine Mile Creek | SideDragger; no pot day yet | **SideDragger** (kept): rust / yellow / navy |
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
- The pot floats on the water (`NpcPotDayDef.BuoyColour` plus one shared navy band) should take body = `pri`,
  band = `sec` from the fisher's scheme; that needs a per-fisher band colour in `NpcPotDayDef` and `PotFloatPaint`.
- The St Peters ambient fleet palette reuses the Nine Mile Creek fishers' float colours; it should draw from the unused
  schemes instead.

## What existed (not redrawn)

- `Assets/_Project/Art/Fishing/LobsterDeck.png`, `RockCrabDeck.png`, `GreenCrabDeck.png`: the 48 px keylined deck frames
  (cooked red lobster, outline), the shrunk icon above. Replaced in use by this kit's pictures once wired.
- The held lobster in `Assets/_Project/Data/Art/CatchItemLibrary.asset` (`Crust2Held_lobster`, a held mesh): a different
  path (catch held up for show), not touched.
- The deck-loop kit's buoy (`docs/art/rigs/deck-loop-kit/Art/buoyIsoRig.js`) and its eight schemes: kept; the marks here
  reuse its cell, pivot and silhouette.
- `Assets/_Project/Art/Sprites/Crate.png`: a generic 32 px box, not a lobster crate.
- Live shell colours from `docs/art/rigs/crustaceanRig2.js` (LIVE); hand tones from the character rig's fair skin.

## Look doubts

- LobsterBoat (red / white / black) and SideDragger (rust / yellow / navy) differ clearly in one coat only (the white or
  yellow upper float); both are approved schemes, kept as they are.
- SideDragger is the player's two colours in the other order (rust body, yellow band against yellow body, rust band); kept
  as approved, but a reader may take it for the player's at a distance.
- The green crab is 5 x 4 px: at true size it reads as a small green fleck, as it should, but not as a crab up close.
- The crate wood sits close to the dory's deck plank in value; on that plank it separates by its slat gaps and the lid's
  lit top rather than by its outline (there is none).
