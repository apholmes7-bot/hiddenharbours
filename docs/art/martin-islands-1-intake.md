# Martin Islands 1: intake

For whoever puts it into the game. Art and plan: `docs/art/rigs/martin-islands-1/`. What the place is: `docs/design/martin-islands.md`.
**Status: proposed. None of this has been run in the game.** It was drawn and checked in Node on a machine with no editor and no graphics card. Nothing under `Assets/` or `tools/` was changed. What follows are notes; none of it is built.

| You need | It is in |
|---|---|
| Heights, still water and six splats, 2080 x 2400 at half a metre | `ground/MartinIslandsSeabed_HeightTex_plan.png`, `MartinIslandsSeabed_StillTex_plan.png`, `MartinIslandsSplatA` to `F` |
| The bar's two other places | `ground/MartinIslandsBarB_HeightTex_plan.png`, `..BarC..`, 1120 x 940 each; where they lie is in `plan.json` |
| Coast, channel, lots, berths, depths, doors, scene boxes | `ground/plan.json` |
| What each edge must meet | `ground/seams.json`, and the neighbours' own soundings in `ground/neighbours.json` |
| The red cliffs and the soft banks, lip and foot metre by metre | `ground/cliffs.json` |
| The new pictures and where each lies | `bake/martin-islands.json` and the four folders beside it: `buildings`, `pieces`, `people` (`mi_` in warm clothes, `mw_` the same people in winter clothes), `life` (birds and seals) |
| Where everything goes, and when it is there | `lists/placements.json` |
| Every light | `lists/lamps.json` |
| The card with the two range boards | `card/`: 9 layers, 4 examples put together, and `card.json` with the rule |
| People by job, with hours | `lists/people.json` |
| Sounds | `lists/sounds.json` (none of the files exists) |

## Settled for the first version

The director went with the recommended answers, passed on by the coordinating session on 25 December 2026.

1. **Number 22 on the chart is right.** The brief says box 23; the world chart gives that to Hollett's Harbour.
2. **By sea only.** The islands open when the strait or Gannet Head is in the game, whichever comes first. No door that jumps over water. The strait has been drawn on a branch of its own, and its northern edge meets this southern one: 4 cm apart on the average, 12 cm at most, where the water is 23 m deep. Gannet Head is not drawn; whoever draws it must meet `ground/seams.json`. Both edges here already follow the chart's soundings to the half centimetre.
3. **One place for the bar**, the first: `bar.mis_a`, the channel at x 40. The moving comes later, because it changes what is saved. The other two places are finished and can wait.
4. **Winter begins without the ice:** snow and an open channel. The way in is shut only when the ice crossing is there.
5. **The card with the two range boards is in the first version.** It is drawn: `card/`.

What was still open has been filled with what is recommended here. Say so if any of it is wrong:

- **The first winter.** Leave out `ice` and `ice_lines` in `placements.json`, and the four people of the ice boat, `worker.mis_mail_a` to `_d`. The island's own boats lie hauled up, as listed. The packet keeps calling, so that there is mail and somebody to sell to; her rows say `!winter` and have to be read as all year until the ice is there.
- **Everybody has the glass.** The game's rule is that nothing floats on the screen unless a real thing carries it, and that such things are earned. The card obeys the first half: it is what one sees in a hand glass. It should not have to be bought, for without it the way in is a guess.
- **In thick fog the glass shows grey**, and one goes by the bell and the stakes.
- **The turn and the inner pair of marks need no card.** The stakes stand close on both hands there and the water is quiet.

## What has to be built

Smallest first version in the right-hand column.

| What | Full wish | First version |
|---|---|---|
| Region and scene records | `region.martin_islands`, one scene, loaded additively. Shared frame x 2280 to 3320, y 1100 to 2300; own + (2800, 1700) = shared | the same |
| A ground reader for the range | heights run -28 to 28: `height = -28 + 56 x code / 65535`, 16 bits | the same reader New Scotland needs, with other numbers |
| **The bar moves** | three states in the save: one number. The height patch is swapped, and the marks go to their `atByBar` places | state a, always. Second step: change the state only while the player is in another region |
| **A channel too shallow beside it** | the bed under the keel stops a boat, and the depth sounder tells it | the game's own grounding rule on these heights; nothing new |
| **The card with the range boards** | from the boat the boards are 70 to 370 m off, more than any small boat's screen shows, and in this camera two boards due north always stand one over the other. So a card at the top of the screen shows them while the boat is on the outer leg (y -470 to -168) and no more than 60 m to the side. It is three pictures of 124 x 124 px, one on the other: the view in its brass ring, the back mark, the front mark. The game moves the back mark sideways, 1.2 px for every metre the boat is off `channelX`, 24 px at most. On the line the red is one line; five metres off, the stripes stand a whole stripe apart; at the stakes the boards are clear of one another. By day, by night with both lamps lit, in winter, and in fog. The rule is in `card/card.json` | the day and the night pictures. **Without the card the way in is a guess** |
| **Smoke that leans with the wind** | three pictures each for a west and an east wind, and three for a calm, at every vent. Where the vents are: `vents` of the piece in `bake/martin-islands.json`. Which building smokes, and when: `smokes` in `placements.json` | the calm ones, always |
| **Barracks' roofs** | the roof stands higher as the hay comes in: pictures at 2.6, 3.3 and 3.9 m, called by the season | one picture for each barrack, as placed for late summer |
| **Mown hay on the ground** | a state of a field: standing, lying in rows, stubble. `lib/hay.cjs` draws the rows for the scenes only | the field's plain grass, with the haycocks on it |
| **A bright and a dim side on the hills** | in sunlight the turf of a hill is lifted a little on the side the sun is on and dimmed on the other, in three broad flat steps. `fall` in `lib/land.cjs` does it for the pictures, with `tilt` in `ground/field.cjs`; nothing of it is in the ground's textures | leave it out: the paler crown and the heather at the foot are in the ground itself. Or one small mask over the hills, for a sun in the west-north-west |
| **Ice** | ice as a ground that is there in one season and can be walked on. `lib/ice.cjs` draws it for the scenes only | none: see above |
| **The mail over the ice** | a boat that is hauled and rowed | the boat lies on the beach in winter |
| **Goods that are not in the game** | smoked herring and lamb out; lumber, firewood, potatoes, salt and paint in | smoked herring as one new good; lumber if it is there already |
| **The packet's call** | twice a week she comes on the tide, when it stands at -0.35 m or higher, stays four hours, leaves. What is marked `with` her in the lists (hoistman, hand truck, mail bags, gangplank) is there only while she is | two fixed days a week, always from nine to one. She floats in her pocket at any tide |
| **Lighters to the Roads** | the ship lies off, two lighters go out and back | the ship at anchor, the lighter at the wharf |
| **Things there only at low tide** | the ledges, their pools, the arches' floor, the seals. The pools hold their water when the tide has gone: their level is in the still-water map; each pool's place, size, depth and level is in `plan.json` under `land.pools.groups` | nothing to build where the ground follows the tide; the pools dry until the still water is read |
| **The herring run ends** | seasons finer than four: `early summer` and `late summer` part the summer at the end of the run. The same people have other work in each | read `early summer` as summer and leave `late summer` out. The words and the game's own: `spring` is EarlySpring, `summer` is HighSummer (`early summer` its days 1 to 14, `late summer` 15 to 28), `autumn` is TheTurn, `winter` is HardWinter. Every word is explained under `fields` in each list |
| **The wreck** | two pictures: bare from the first gale of autumn until spring, buried but for the tips of her ribs in spring and summer. Both carry their heights: the sea and the ice go over them | by season, as listed |
| **Blown sand** | a weather: a haze a hand high over the bars in a gale | none |
| **A boat to school** | three calls at the town's small berth and the hill stages, as listed; two children leave the west stage at half past eight and are home before half past three. In winter, when no boat runs, they walk the bar track | they stand on the stage at those hours |
| **The yard on the beach** | the player's boat goes up on rollers, the capstan is walked round, and she is mended in the open | the yard's ordinary menu at the capstan; the boat stays in the water |
| **Seals that see you** | heads go up when a boat comes near, and they slide off when it does not stop | the game's own haul-out at the place in `plan.json` under `seals`, below half tide; nobody nearer than 9 m |
| **Terns that scold** | two or three go up when somebody comes within 30 m, and settle again | they sit |
| **Supper for a hand in the hay; the bench in the hall in bad weather** | an hour's work and a meal; a place to wait out a gale | the hall is one of the game's ordinary places to wait; the hay has none |

## How it lies on the screen

- **The map is square, the picture is squashed.** Everything is placed at 32 px a metre both ways. A thing 10 m wide and 10 m deep covers 10 x 6.43 m of the map. Heights add 0.766 m of map for every metre up. Land height does not lift the ground: a drop shows by its face and by nothing else.
- **Walls.** The wharf's face hangs from its lip at y 248. The pieces are listed under `walls`; the last piece of a run is cut.
- **Boats beside a wall.** The sea is lower than the deck, so a boat is drawn `(3 - tide) x 0.766` m south of her place on the chart, and rides up and down by that rule. At the two hill stages the deck is 2.8 m.
- **Marks and piles that stand in the water** are placed by their foot at mean sea level (`z` 0). Their lower part is drawn wet and dark to the sea floor; the game's water covers it to the tide.
- **What hangs on a cliff or leans against it**, swallow holes, turf lips, undercuts, ribs of rock, is placed on the lip or on the foot line of `ground/cliffs.json`, with that height in `z`.
- **Arches and stacks** stand on the ledge, each at the height of the ground under it, 1.0 to 1.6 m below mean water: `z` in `placements.json`. Their legs reach down to it. Above mean water the openings end at 3.85 m (the large arch), 1.4 m (the low one), 2.95 and 2.2 m (the east arch); the floor of the large arch's opening is at about -1.0 m. A player may walk through when it is dry; the holes are open in the picture.
- **Order on the ground:** splat, planks, what is marked `flat`, then everything that stands, by its `sortY` where one is given and by its y where none is.
- **In winter** the ground is white except where people and wheels go. The scenes use the lists `RUTS`, `TRODDEN` and `BEFORE` in `lib/land.cjs`.
- **Stages.** The two hill stages stand on piles. Their faces are cut off below where the ground is, for the shore ends stand over the beach, and no foam runs along them.
- **Lamps.** No light is painted on the ground. `lamps.json` gives place, height, kind, colour and reach. Of 105 lights 71 stand indoors (`indoors: true`): they show as a lit window and reach only the step and the path before it, never the wall they stand behind. In the pictures no lamp lifts a thing above its own day colour. `night` is lit glass and lamp heads only, from dusk. The dark between the houses is meant.
- **Sheep, hens and gulls** are placed still. The game's own flock may walk instead of them.

## An order that is whole at each step

1. **Ground, water, the channel with its marks, the bell and the card.** A place to find your way into.
2. **The wharf**, the freight shed, the store, your berth. Something to sell to.
3. **The smokehouse row** and the smell of the place: smoke, racks, the stringers.
4. **The north hill**: church, school, hall, fifteen houses, paths.
5. **The west and the east hill**, their stages, barracks, sheep, fields.
6. **The cliffs, the dunes, the long beach, the station, the wreck.**
7. **People by the hour**, the herring boats, the packet.
8. **The yard on the beach.** 9. **Winter, and the ice. The bar's other two places.**

## Memory

All that is in `bake/`, people, birds and seals with it, RGBA with nothing compressed. The ships of the fleet are not counted: the game has them.

| | MB |
|---|---|
| a summer day: colour alone | 37.7 |
| normals | 37.7 |
| heights | 37.7 |
| colour, normals and heights | 113.2 |
| the same with normals at half size and heights in two bytes | 66.1 |
| a summer night, all of it | 131.1 |
| everything | 142.6 |
| ground: height, still water, six splats at 2080 x 2400 | 133.3 |
| the bar's two other places: two height patches of 1120 x 940 | 4 |

Two ways down: normals at half size, and heights in one channel of two bytes. Nothing is lost by the second. Together they make 113.2 MB into 66.1. On disk the pictures are 3.6 MB. The card adds half a megabyte.

## What is a stand-in

- **The ice sheet and the mown hay** are drawn by code for the scenes. Neither is in `bake/`. The ice ends a hand above the highest tide; the landing, the yard and the ways carry snow only.
- **Moving water, surf, fog, wakes, smoke that drifts and lamp light** are painted for the scenes only. The surf follows the bar in long lines; the lines are in `lib/land.cjs` as offsets from the bar's crest, if the game wants the same.
- **The small boat** in scene 1 and the ships in the Roads wear their kits' present finish.
- **Birds and seals** come from kits that give no depth: their normals look straight at the camera, so a low lamp does not model them.
- **Clothes.** The kits lack these, and none was drawn: rolled-up sleeves and braces for the hay; a leather apron for the smokehouse; ice creepers, and a fur cap with ear flaps, for the ice crossing; a uniform cap and jacket for the life saving crew; a minister's collar; a sun bonnet; children's bathing things. Until then people wear what the kit has.
- **Poses.** Nobody in the kit pulls on a rope over the shoulder, strings a fish on a rod or treads hay. The nearest pose was used and the thing they hold was made here.

## Where the brief, the repository and this differ

1. **Number 22, not 23.** Settled, see above.
2. **"Tide of 2.2 m"** is taken as the other regions take it: 2.2 m up and 2.2 m down from mean water.
3. **Thirty-three houses**, where the brief says some thirty. All stand alone but four, two to three metres apart on the west hill: they belong to one family. The brief also asks for one screen with four houses in it, and a screen is 25 by 14 metres.
4. **A wind pump** and no windmill: the brief leaves the choice. It stands on the west hill and fills a tank for the houses and the sheep there.
5. **The world chart these edges follow is on its own branch**, not on main.

## Checked, and not checked

Checked by code, and each check shown to fail when its subject is spoilt: both seams against the neighbours' soundings; the least water in every berth, pocket and metre of the channel at the lowest tide, for all three places of the bar; the marks on the channel's line and the stakes at its edges, each time; no two boats, buildings or things in one another; nothing standing on a path or a track; doors reached on dry ground; nobody inside a thing, in another person, or aboard a boat that is out; nobody at work on a ship that is not there; every special word in the lists known and explained; smoke in the lists and in the pictures at the same hours; no light without a lamp; the card's two stripes one over the other on the line, and its boards clear of each other at the stakes; no half-clear pixel; no house like another; every picture the same bytes twice. That the islands cannot be taken for another port was judged by eye, on sheet 11, against East Point, St Peters, Nine Mile Creek and New Scotland. Hollett's Harbour, Port Harding and Port St. Aubin are only sketched so far, on the world chart, and were not set beside this: whoever draws them should hold them against sheet 11.

**Not checked, because it cannot be from here:** anything in the engine. Frame rate, sorting by the game's own rules, colliders, real light on the normals, how the channel feels in a sea, whether the marks can be found in fog, how long it takes to walk.
