# Island map 1: what the game side needs

Source: `docs/art/rigs/island-map-1/` (its README says how it is built and what still reads wrong). Nothing here has run in the game.
No scene, no save and no game file was changed.

## The sheets

All sheets are 632 by 356 dots, point filter, no compression, whole-number scale: 2 at 1280x720, 1 at 844x390. The suggested 600 by 410
does not fit 390 high; this size does, and shows the region from edge to edge. Each picture comes as `_day` and `_lamp`.

| Layer, bottom first | File in `sheets/` |
|---|---|
| paper | `island/paper`, `village/paper` |
| water | `island/water_low` or `island/water_high`, the same for `village` |
| land | `island/land`, `village/land` |
| frame | `island/frame`, `village/frame` |
| names, drawings, key | `island/names`, `village/names` |
| marks | `marks`: cells of 13 by 13, pivot 6,6; the order is in `manifest.json` |

`island_low`, `island_high`, `village_low`, `village_high` and `coast` are the same sheets already put together.
Switch the water layer on the tide, or fade between the two. High is +2.2 and low is -2.2, the tide of every region record.

## A position to a dot

    X = ax + k * x      Y = ay - k * y      each to the nearest whole dot, counted from the top left

| Sheet | ax | ay | k (dots a metre) | Takes |
|---|---|---|---|---|
| island | 316 | 178 | 0.8 | the position in St Peters |
| village | 258 | 208 | 3.2 | the position in St Peters |
| wharf, let in to the village sheet | -148 | 292 | 3.2 | the position in St Peters; use it when the dot falls inside 380,228 to 619,343 |
| coast | 309 | 224 | 0.25 | the position plus the region's `WorldOrigin` |

There is no 0.643 in the sum. A scene position and the painted ground share one frame, one metre to a unit both ways; only the pictures of
buildings are drawn shorter going north. The check shows it: the drawn roads lie on the painted roads at 88% of their dots, and at 26% if
north is stretched by 1/0.643. For the same reason a building on the map covers the ground it covers in the game.

On the village sheet, try the wharf's sum first; if its dot is not inside the let-in part, use the village sum. A village dot that falls
under the let-in part has no place on the sheet: show the island sheet there.
`places.json` holds 24 places with position, dots and mark. Its sums are the same numbers as above.

You are here: cell = 6 + heading, heading 0 to 7 = north, north-east and on clockwise.

## The calendar

Leaves are 248 by 304. `sheets/calendar/leaf_01` to `leaf_12` are the ruled year, twelve months of seven days. `season_01` to `season_04`
are the year as `GameConfig` stands today, 28 days a season. `calendar.json` gives the corner of each day's square, and which days have
the big tide, the small tide and the market. Lay the cells of `calendar/marks` (32 by 32) with their corner on the day's corner:
`gone` on days before today, `today`, `letter`. Tide and market are already printed.

To change the count, edit `data/calendar.json` and bake. Tide and market days follow from the count of days since a new game began.
With seven days a month, every month begins on a Monday, market day is always the 5th, and the big tide falls on the 1st of every second month.

`calendar/on_the_wall` is the prop: four cells of 15 by 20, one a season, front on, 32 dots a metre (0.41 by 0.53 m), pivot 7,0 at the nail.

## Names

Every name comes from a game file; `data/names.json` and `data/coast.json` say which. Missing from the files:

- a name for the water between St Peters, Nine Mile Creek and Cumberland. The East, South and West Water are still marked as working names.
  None is written on the sheet.
- names for the twelve months. March to February, and which months make a season, are a **proposal**.
- The titles THE VILLAGE and THE HOME SHORES are a **proposal**.

"Clam flats" stands for the flats nearest the village, where the scene's clam holes are; the files call them Bar-Head Flats.
"LeBlanc's Store" and "Aunt Ginny's" are the names people use in the game; the keys underneath are `general_store` and `ginny_cottage`.

## Not on the map because it is not standing

The village plan also has the teacher's cape, the nurse's ell, the boathouse, the root cellar, the ice house and the fog bell. The scene does
not, so they are left off. Run `tools/extract.cjs` and `bake.cjs` again when they are built; each needs a word in `data/names.json`.

## Things seen in the ground

- The bar does not meet itself: about 28 m of it lies under water even at low tide where the St Peters sheet ends and the Nine Mile Creek sheet begins.
  The coast sheet shows it as the height pictures have it.
- The painted main road is about 2 m wide, not the 4 m of its record. The village sheet draws the painted width.

## Open

- Is the map owned from day one, or bought? Drawn so that either works. Suggested: from day one.
- Does it show where you stand? Suggested: yes on land, no at sea.
- Should the calendar follow the ruling (twelve of seven) before the game's setting does? Both sets are baked.