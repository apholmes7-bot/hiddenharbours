# Intake: shop maker, 1

Source: `docs/art/rigs/shop-maker-1/`. Sizes, pivots and squares: its `manifest.json`. For after the demo.

1. Import `pictures/` at 32 px per unit, point filter, no compression. Pivots count from the top left; an importer that counts from the bottom needs `height - y`.
2. Make one definition per row of `pieces`. `id` never changes. `size`, `pass`, `stands` and `free` use the placing tool's own words.
3. Picture = (heading of the arrow + heading of the building) mod 8. Arrow right, down, left, up is 0, 6, 4, 2.
4. Show the finish, then the goods strip over it at the same pivot: row 0 a few, 1 half, 2 full. Filling comes from stock and is not saved.
5. The chair, stool, rug, mat, plant and lamps are in `home-furniture-1`, whose cells run the other way round: cell = (4 - heading) mod 8.
6. Read `data/rules.json` into the placing tool and run `data/rooms.json` as its tests: each room names the verdict and the reasons expected.
   Refuse only what is impossible. Show a poor layout with `mark.cut` and let the player keep it.
7. Save for the building: region, size, state, colours, awning, name. Save for a piece: ground, kind, column, row, level, heading, finish, goods.
8. When a guest sits down, change the table to `bare` and draw its chairs by themselves.
9. Swap the shop from `let` to `clean` when the player opens it. Only `clean` has a `_night` picture.
10. Write the name on the four corners of `outsideAt.board`.
11. Goods: offer only the kinds in `goodsGroups`. `aside` is kept for later; do not import it.
12. The work in the shop needs the squares named under `work` in `data/rules.json`: behind the till, a bare counter beside it, the way to every shelf.

## To check on the game's side

Sorting of guests, chairs and tables; counters that join across finishes; legibility of the marks on each floor; the editor by touch and gamepad.
The sizes other than each region's own are not baked.
