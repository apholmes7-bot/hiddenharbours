# Nine Mile Creek main street: the chandlery and two walk-in rooms

Three pictures for `keyscene.nmc_main_street`, each at its building's own facing in the record (dir 4, the street side to the
camera), 32 pixels a metre, one three-quarter view, flat tones:

| picture | what it is | footprint |
|---|---|---|
| `NmcMainStreet_chandlery.png` | `structure.nmc_chandlery`, the set piece the record names (`NmcSetPieces`, piece `chandlery`): cedar shake, eaves to the street, two shop windows either side of the door, the name board lettered CHANDLERY | 9 x 7 m |
| `NmcMainStreet_chandlery_night.png` | the chandlery at night: an overlay, same size and pivot, of the pixels its shop windows, its door lamp and the lamp's pool on the fascia change, as they look lit | |
| `NmcMainStreet_chandlery_room.png` | the chandlery's shop floor: the counter and till, a rod rack and shelves on the back wall, low shelves on the floor, bins of floats, and a door to the back store | 9 x 7 m |
| `NmcMainStreet_post_office_room.png` | the post office (`structure.nmc_main_street_post_office`): the lobby with its box wall, writing desk and bench; the counter with its screen; the sorting room with the sorting case, parcel shelves and mail sacks | 8.75 x 9.6 m |

The chandlery's outside is not a new drawing: it is the shared set-pieces kit's own model, baked here because that kit has not
baked it. No file of that kit is changed. The rooms are new (`nmcMainStreetRooms.js`): plain boxes with no texture, every part at
least 2 px on screen, drawn through the same camera and light pass as the building. The post office's outside is the main
street block already drawn for the scene; it is not redrawn here.

Each picture has a `.json` sidecar: size, the ground-point pivot, the footprint, and anchors in metres and pixels (the street
door, where a customer and the keeper stand, the rod rack, the back store door; for the post office the two wickets, the boxes,
the staff door, the desk and the bench). The chandlery's fascia is lettered with the rig's own words (`words.nmc_chandlery`, the set piece's `o.text`: CHANDLERY) in the town's 5 x 7 sign capitals, by the wholesale and homes kit's letterer, in the fascia's own navy; the hanging sign (`words.nmc_chandlery_sign`) has no words and stays blank. The building's sidecar also names its door lamp (`lights`) and its night overlay (`night`).

At dir 4 the street side faces the camera, so the building's +x is on the picture's left: a room lines up under its building
as drawn.

```bash
node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs
```

```bash
node docs/art/rigs/nmc-main-street-shops-kit/bake.cjs --check
```

```bash
node docs/art/rigs/nmc-main-street-shops-kit/review/contact-sheet.cjs
```

`review/pictures.png` shows the three at game size and at 4x.

## Light

The building is lit by the set-pieces kit's reference sky, with the light pass asked for flat tones. A room is lit by an
overcast sky with the pass's occlusion and sun maps off, so nothing inside throws a painted shadow. The pass reads an
occlusion resolution of 0 as its default, so the bake sets a room's sky visibility to full itself: every floor is one flat
tone, with no dark contact patches round the fixtures.

At night the building is relit under the wholesale and homes kit's night sky, once with its emitters on (the shop windows and the door lamp, the set piece's own after-dusk rule) and a lamp at the door shining as that kit's porch lamp does, once with both off; the pixels that differ, as lit, are the overlay. The game draws it over the building from dusk to dawn (`StoreFrontDef`, written by `NmcMainStreetShops`).

## What still reads wrong

- **The rooms are muted.** The overcast sky that removes the painted shadows also greys the wood and the goods.
- **The rod rack is small at game size:** eight rods, each 2 px wide, on a dark board. It reads as a rack at 4x; at 1x it is a row
  of pale and dark sticks.
- **The box wall has fifty doors, not two hundred.** A door has to sit at least 2 px from its neighbour.
- **The chandlery's outside is dim and mostly roof.** Its eaves are to the street, so the south view is two thirds roof, and its
  front wall is in shade under the kit's sky. The oar rack by the door is a tangle of thin sticks. These are the shared model's.
- **The lamp's pool is banded.** Flat stepped tones make the door lamp's light on the fascia three rings, not a soft fall-off.
- **One view only.** Both buildings stand at dir 4 in the record, so nothing else is baked.
- **The chandlery's back store is not drawn.** It is behind the wall with the door, under the cut line.
- **The counter is by the back wall,** not at the shared model's `counter` anchor (1.2 m inside the door), which would block the way in.

## Editor steps owed

1. Stand `NmcMainStreet_chandlery.png` at the record's place for `structure.nmc_chandlery` (pivot = the ground point), or bake that
   piece with the set-pieces kit's own sheet bake if eight facings are wanted.
2. Hook the two rooms to their buildings' doors, using the sidecars' anchors.
3. Move the rod counter to the chandlery room's `counter` and `rodRack` anchors and retire the stand-in house.
