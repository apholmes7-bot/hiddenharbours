# Resort and harbour fittings, pass 1

What Cumberland and Rice Point are filled with where neither sister kit (`home-furniture-1`, `shop-fittings-1`) had it. `PIECES.md` lists every piece with its size, footprint and places;
`manifest.json` has every picture with its pivot. `../cumberland-rooms-1/bake.cjs` bakes them: only the sizes, colours and facings the plans use.

```
node docs/art/rigs/resort-and-harbour-fittings-1/review/look.cjs out.png 2 hearthStone 'diningTable:{"k":6}' 'wingChair:{}:W'
```

- **Built** with the stores kit's builders and the tavern kit's ramps, loaded and not edited. `lib/draw.cjs` is a copy of `shop-fittings-1`'s flat painter (commit `2b7f8362`): one tone a face, no
  light, so nothing speckles; `calm()` was added.
- **Goods** are pieces of their own, one kind each (`goods`, 0.3 m deep): take one away and that kind has run out. Shelves stand empty, with a lip for a card.
- **Lamps** have a second picture, `_lit`, with only the lamp's own glass changed. Modern: `lampFloorM`, `lampTableM`, `lampWallM`. Old: `lampBulb`, `lampPost`. Hearths and stoves have one too; only they flicker.
- **What burns stands under a flue**: `hearthBrick`, `hearthStone`, `castRange`, `potStove`, `boothStove`. `rangeElectric`, `fryer` and `grillTop` need none.

| file | holds |
|---|---|
| `fittings.js` | ramps, stamps, builders |
| `parts/a-club.js` | the golf club; shop shelves and goods; lamps; washrooms |
| `parts/b-nets.js` | the net loft |
| `parts/c-inn.js` | the inn; kitchens |
| `parts/d-marina-village.js` | the marina, the hall, the church, the store |
| `parts/e-farm-beach-harbour.js` | barns, beach, float, Rice Point's harbour and bunkhouse, garages |
| `parts/f-more.js` | what the rooms turned out to lack |

Not drawn, because a sister kit has it: outboard motors on a stand, the deli counter, washroom stalls, lockers, the kitchen range, sink and pass, office desk and filing drawers.
