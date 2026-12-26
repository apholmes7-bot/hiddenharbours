# New Scotland, the city

New Scotland grown from a small ferry port into the second big city of the map: a steep hill of grey granite turned to the sea, with a great boat yard, a row of warehouses, a street of shipping offices,
terraces of tall stone houses and a tram on a rope. The plan in plain words, and what a player does there, is [`docs/design/new-scotland-city.md`](../../../design/new-scotland-city.md); what the game
needs to take it in is [`docs/art/new-scotland-2-intake.md`](../../new-scotland-2-intake.md). Today's harbour, [`../new-scotland-1`](../new-scotland-1), is loaded here and never changed.

**The game was not run.** This was made without the game's engine, a graphics card or game code. Every check reads files and pictures only. No game test is claimed.

## What to look at

| Sheet | What it shows |
|---|---|
| [12, the whole city](review/12-the-whole-city.png) | both regions, by day; the city closer, at dusk |
| [5, the first picture](review/05-first-picture.png) | from the quay to the upper terraces, beside a piece of Finnigan's Landing |
| [9](review/09-key-scenes-day.png) and [10](review/10-key-scenes-evening.png), key scenes | thirteen windows of 25 x 14 m, the player's own view, at true size, and the ferry through the telescope, wider and smaller |
| [8, the ship](review/08-the-ship.png) | one hull through one year, and afloat |
| [7, new pieces](review/07-new-pieces.png) | a choice of the new buildings and machines |
| [6, in black](review/06-in-black.png) | the two cities told apart by shape alone, and one screen of each |
| [11, joins](review/11-joins.png) | where the two regions meet, the heights along the line, the soundings at the strait, today's road beside the grown one |
| [1](review/01-two-ways.png), [2](review/02-map.png), [3](review/03-climb-and-soundings.png), [4](review/04-one-day.png) | two ways to make room, the map, the climb and the soundings, one day |

The sheets show the game's own view with the pieces' own shadow masks laid over it, at tide +1.1. **The pieces themselves carry no cast shadow and no lamp light.**

## New here

507 pieces, each by day and at dusk, with its light, shadow, normals and heights, and with snow on them, but for the cats, the washing and other small things that need none. `bake/` holds them, one or more sheets for each part of the city, with `bake/manifest.json`.

- **The great yard**: the slip, one hull of 92 m in four stages and the same hull afloat, cradle, staging, shores, a hammerhead crane 34 m high at any heading, plate shop, foundry, mould loft, joiners' shed.
- **The quay and Office Street**: seven warehouses with hoists and iron bridges; an oil store of two tanks and a pump house on the cargo quay; customs house, two shipping offices, chart maker, telegraph, seamen's bank, the time ball.
- **The tram**: two cars, full and empty, both stations, stops, rails and rope, the engine house, the tea room at Halfway.
- **The rows**: twenty-nine terraces of two to four stone houses and a crescent of seven, no two alike; seven rows of shops with flats on High Street; five single houses in the gaps of today's streets.
- **The hill**: library, concert hall, hospital, school, a church with a spire and a round one, the look-out, allotments.
- **The works and the quarry**: smithy, cooperage, stone shed, laundry, small boat shed; derrick, drill, saw shed; the cut faces themselves.
- **Walls, stairs and small things**: terrace walls in runs of 7 to 19 m, with short pieces of 3 m, with cellar doors, spouts and railings; closes; the brook's culvert and fall; lamps, washing, pots, cats, goods, benches, leaves, ice; eleven small bronze plates with arrows, a trail to follow.
- **People at work**: gangs, riveters, crowds, a band, pupils, gardeners, made from the kits' own bodies and clothes.

## Reused, loaded and not edited

Today's New Scotland whole: its houses, quay, dry dock, market hall, light, ships and people. The house and town builders, ground (`ground-10`, `terrain/pass9`), streets (`road-path-kit-v4`), granite and boulders (`coast-11`),
trees, shore and land plants, people, vehicles, boats, marks, street furniture and market stalls, all as today's harbour already loads them.

`lib/faces2.cjs`, `lib/ground2.cjs` and `lib/scene.cjs` began as copies of the same files in `new-scotland-1`, because the city adds ground, cliffs and things to them.

## Stand-ins

- **Clothes and movements the people's kit lacks.** No hard hats, badge caps or leather aprons; nobody can kneel or swing a hammer. The list is in the intake page.
- **Snow** lies on the new pieces only. Vehicles, goods and market stalls from other kits have no winter picture, as today.
- **The ferry through the telescope** is a wider window, 66 x 37 m, shown at a little over a third of true size. The game has no such view yet.
- **The slip shows one hull.** Later orders would want others.
- **The sounds** are a list of words.
- **The airfield** is only room on the plan (sheet 1): its ground is not made and nothing of it is drawn. **The yacht quay, the marina and the helicopters' landing place** too (sheet 2): their water and their ground are there, their pieces are not.

## What still reads wrong

- **Today's cargo quay** still has wide, plain stretches between the ships and the new row. The oil store, birches and flower beds along the shore road, a stall, hauled-out boats and staff cars help; one plot by the water is empty on purpose.
- **Dusk is blue and rather dark**, as in all of today's pictures. The yard needs its lamps in the game to come alive.
- **The look-out** cannot show what one looks at: the camera faces north and the sea lies south.
- **Water is one flat colour** in these pictures: harbour, ponds and brook. The game's own water is not in them.
- **The streets run very level and very straight**, each on its wall, so from above the hill looks combed. The crescent, the closes and the tram break it, but only here and there.
- **Many lamp masts** stand before the hull on the slip, and the fore cradle looks a little like a fence.
- In snow the roofs of the crescent's outer houses are very smooth.
- Small goods on the paving stones read as colour before they read as things.

## Checks

    node checks/ground2.cjs --prove
    node checks/joins2.cjs --prove
    node checks/art2.cjs <cells> --prove

`--prove` puts one mistake into each check on purpose; each time it was caught. What each looks at is listed in the intake page.

## Make it again

    ./make.sh <work folder>                 everything, in about an hour and a half on four processors
    ./make.sh <work folder> scenes sheets   only some steps, from what is already in the work folder

The same seed gives the same picture. The little that has to be installed is named at the head of `make.sh`. The plan is `ground/places2.cjs`, set out by hand; everything else reads it.
