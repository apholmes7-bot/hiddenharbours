# Shop fittings, pass 1

What the shops, the restaurant, the wholesalers, the hall, the plant's front office and the wharf sheds of Nine Mile Creek are filled with. Global
`ShopFittings`. It extends the tavern kit (`tavern-flat-and-bar-kit`): the same builders, the same ramps with more colours added, the same 40 degree
camera, 32 pixels a metre. The rooms that use it are in `../nmc-rooms-1/`, which also bakes and checks it.

```
node docs/art/rigs/nmc-rooms-1/bake.cjs                                   every picture (pictures/) and the plans
node docs/art/rigs/shop-fittings-1/review/pieces.cjs out.png 3 counter 'wallShelf:{"goods":"bread"}'    look at some pieces, here three times as large
```

`PIECES.md` lists every piece: size, footprint, what it stands on, whether it blocks, and its places to stand, serve, sit, browse, cook and wash.

## How it is built

- **Bones and goods are apart.** `make(key, { goods, w, face, seed })` builds the bones, then asks a goods set what stands on each board. One wall shelf
  carries bread, books, sweets or medicine. A set has a shelf side, a table side and a list for units seen end on.
- **Goods are small pictures that always face the camera** ("stamps", in `parts/goods*.js`), stood at a real place in the piece, so a shelf turned against
  a side wall still shows what it holds. Everything else is real geometry.
- **One tone a face.** `lib/draw.cjs` has its own flat painter: a top is two steps lighter than a front, as in the tavern's day pictures. There is no light
  pass, so nothing speckles, and it draws the whole town in a few seconds. The tavern kit's clean-up runs last.
- **A facing is a turn of the piece** (`S`, `E`, `N`, `W`: the side its show face looks to). Only the facings the plans use are drawn.
- **Lamps** have two pictures: glass unlit, and `_lit` with only the lamp's own glass bright. Each gives its light point.

| File | Holds |
|---|---|
| `shopFittings.js` | the ramps, the stamp and piece tables, `make`, `foot`, `places` |
| `parts/goods.js`, `goods2.js` | the goods sets |
| `parts/bones.js` | counters, shelves, tables, window stage, the small things, lamps |
| `parts/trades.js`, `shops1.js`, `shops2.js` | what makes each trade, and each shop's one big thing |
| `parts/work.js` | offices, pallets, racks, hall, gym, sheds |
| `parts/closing.js` | cloths, chairs up, blinds, wreath, greenery |
| `borrowed/` | a copy of the other room session's home furniture; see its `NOTE.md` |

## What is not drawn here, because it exists

- **Home furniture** (`home:<key>` in the plans: armchair, long clock, trestle, chair stack, lectern, urn, stool, work bench, net frame, festive tree and
  others): the other room session's kit.
- **Toilets, basins, sinks, stoves, fridges, freezers** (`appliance:<key>`): `appliance-kit`.
- **The tavern's stools, high-top, lamps and coat stand** (`tavern:<key>`).
- **The gym's equipment:** already in the game.

## Drawn but not placed

The corner counter (no shop had room for one), the peg board, the door curtain and the bell over the door. A curtain or a bell needs a wall above the door,
and the street wall and the inner walls are cut low; hung there, they would float over the floor.

## What still reads wrong

- **Shelves against a side wall** are seen end on. The stepped shelf helps, but books on it look like loose piles, not rows.
- **The bicycle** is about a metre long, a child's size. At this scale its wheels lose their spokes and it reads by its frame only.
- **White goods on white shelves** (the pharmacy, the gallery) are pale at 1x.
- **The slicer, the scale and the mortar** are 15 pixels wide: you know them by where they stand.
- **The outboards on their rail** read as motors at 2x and as coloured blobs at 1x.
