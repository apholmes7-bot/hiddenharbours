# Nine Mile Creek main street: shop fronts for the shop kit

Five shop fronts and their ground floor rooms, in street order: a ship chandler and tackle shop, the restaurant and bar
(The Tide Table), a grocer, a hardware shop, a post office. The chandlery is the one the rod counter moves into, so the old
small green stand-in house can come out.

They are **presets of the shop kit's own rigs**, not new drawings. `nmcMainStreetShops.js` adds five named presets to
`Shopfront.PRESETS`; `shopfrontRig.js` draws the shells and `shopBuildingRig.js` the rooms, with the same camera, tones,
footprints and door registration as the general store or the tavern. No file of the shop kit is changed.

| preset | trade type | footprint | roof | cladding | window | board |
|---|---|---|---|---|---|---|
| `nmcChandlery` | chandlery | 7.5 x 10 m | steep gable, grey asphalt | blue clapboard | plate | blank, white |
| `nmcTideTable` | restaurant | 9 x 11 m, rear kitchen wing | gable, brown asphalt, chimney | white clapboard | bay | blank, red |
| `nmcGrocer` | generalStore | 8 x 10 m | false front | cream clapboard, striped awning | plate | blank, sage |
| `nmcHardware` | generalStore | 8.5 x 11 m | low gable, seamed metal | red board and batten | small panes | blank, cream |
| `nmcPostOffice` | postOffice | 7 x 8.5 m | false front | grey shingle | narrow | blank, blue |

Every front has living quarters above (upper windows), no lettering, no stall, patio, sandwich board or side loading door.

## Files

`bake.cjs` writes, to `Assets/_Project/Art/Sprites/NineMileCreek/MainStreetShops/`:

- `Shopfront_<preset>.png`: eight facings in a grid, cell i = the building turned 45 degrees x i (the shop kit's cell order),
  cropped to the union of the facings plus 1 px, pivot at the ground centre. `Shopfront_<preset>.json`: the sidecar with the
  cell size, crop, pivot and the door, board, ridge and chimney anchors per cell.
- `ShopLevel_<preset>_ground.png`: the ground floor room, eight facings, the same footprint as its shell.
- `nmcMainStreetShops.contract.json`: one entry per sheet with the fields of the shop kit's `shops.contract.json` entries.
- sliced `.meta` files (sprites `<stem>_d0` to `_d7`, 32 pixels a metre, point filter, no compression).

The folder is beside the shop kit's, not inside it, on purpose: the shop kit's slicer reports any sheet under
`Buildings/Shops` that its generated contract does not list, and that contract is written only by the editor's shop bake.

```bash
node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs
```

```bash
node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs --check
```

```bash
node docs/art/rigs/nmc-main-street-shops-kit/review/contact-sheet.cjs
```

`review/street.png` is the row at game size and at 2x, `review/facings.png` every facing of every front, `review/rooms.png`
the rooms from the street side.

## Editor steps owed (to make them shop kit builds proper)

1. Load `nmcMainStreetShops.js` after `shopfrontRig.js` in the shop kit's rig chain (`RigCatalog.ShopKit.cs`).
2. Add five builds to `ShopKit.ShopSet`, each `new Build(<preset>, <label>, <trade type>, <preset>, <size>, new[] { GroundLevel }, ...)`
   with the sizes in `nmcMainStreetShops.js`.
3. Run Hidden Harbours > Art > Bake Shops. It makes the same calls as `bake.cjs`, so the pictures are these; it writes them into
   `Buildings/Shops` with the generated contract. Then delete this staging folder, or keep it as the reference.
4. Move the rod counter into the chandlery room and retire the stand-in house.

## What still reads wrong

- **The door is flush with the wall, not recessed.** The shop front rig has no recessed entry; it needs a rig option.
- **No rod rack on the chandlery wall.** The room rig has no rod rack fixture. The room has the counter, shelves, the back
  store behind a door, and a stair; the rack on its east wall is the rig's oilskin rack.
- **Grocer and hardware share one room plan** (the general store's) at two sizes; the rig has no hardware trade.
- **Storey heights are 5 to 10 cm apart, not equal.** Chandlery and restaurant: floor 0.50 m, eave 6.29 m. Grocer and hardware:
  floor 0.55 m, eave 6.34 m. Post office: floor 0.60 m, eave 6.34 m. The heights come from each trade's room contract, so
  making them equal means changing the shop kit's numbers.
- **The restaurant's roof draws as a gable** although the preset asks for a gambrel, so roof shape varies only between gable
  and false front; the rest of the variety is pitch, width, cladding and colour.
- **Things that crowd a terraced row:** each flat's laundry pole and line stands to one side and overlaps the neighbour, each
  front brings its own pavement apron, and three fronts have a barrel by the door.
- **Painted shade and highlights, as in every shop kit sheet:** a ground shade beside the building, a pale reflection patch on
  the glass, and chipped paint flecks on the name boards (two tones on one face).
- The restaurant here is a plain two-storey clapboard building with a rear wing, not a converted manor.
