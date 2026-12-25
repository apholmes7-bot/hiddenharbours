# East Point: the plan

**Status: proposed.** Art and plan only. No game file reads any of this yet, and nothing here has been run in the game.
The numbers live in `docs/art/rigs/east-point-1/ground/plan.json`; this page says them in plain words. Every name but EAST POINT is a proposal.

![The plan, north up](../art/rigs/east-point-1/review/01-plan-map.png)

## In one look

You come round the point at dawn into the noise of a working fleet: the light turning over your head, a long wall of great blocks, and behind it more masts than you have ever seen in one place. This is where fishing is done for a living.

It is the same red country as home, with the wind on it. The grass is short, the trees are few and lean one way, the shingles have gone silver and the iron has run. Nothing here is a ruin and nothing here is new.

## Why it is not Nine Mile Creek again

You already know how to use it, and it does not look like the place you learned on.

| | Nine Mile Creek | East Point |
|---|---|---|
| What you know already | a wharf, a buyer, ice, fuel, a yard, a street | the same six things, in the same order from the water |
| Shape of the harbour | a wharf in a creek, land all round | a basin built out into open water behind a wall of blocks |
| Wharf | timber cribs, small boats one deep | a plank pier 230 m long, big boats two and three deep |
| Sale | a buyer who pays you | a hall, a clock and a bell |
| Tallest thing | a gable roof | the ice tower, the light and the draggers' gallows |
| Street | gables to the street, painted | long silver fronts along a rail, over the roofs of the harbour |
| Trees | spruce behind the houses | none to speak of |
| Colour | painted boards | grey shingle and tar, and bright only where people work: nets, oilskins, twine |

The city is brick and does every trade. New Scotland is grey granite and moves cargo. East Point is timber, tar and red sandstone, and moves fish.

## Where it lies

**The rectangle, in the shared frame's metres: x 1900 to 2860, y -460 to 60.** That is 960 x 520 m with its middle at (2380, -200). East Point's own metres have (0, 0) in the middle, so shared = own + (2380, -200). 58 parts in a hundred are water at mean tide.

**The doors, each as a line in the shared frame:**

| Door | Line | Length | Leads to | Bed | State |
|---|---|---|---|---|---|
| West | x = 1900, from y -460 to y 60 | 520 m, the whole wall | the East Water | -4.00, flat | open. As the East Water ships today the two touch from y -420 to 60; if it moves to (1520, -200), as the Harbour Mouth plan asks, along all of it |
| North, west part | y = 60, from x 1900 to x 2280 | 380 m, the whole of that stretch | Harbour Mouth | -4.00, flat | open |
| North, east part | y = 60, from x 2280 to x 2860 | 580 m, the whole of that stretch | the strait | falls to -10 by x 2380, then flat | the fleet's way out. Shut until the strait is drawn: the edge holds you, the working boats leave and come back by it |
| South | y = -460, from x 1900 to x 2860 | 960 m | nobody yet | 4.0 to 6.4 m of water below mean tide | closed. A water region can be joined along it later without changing a sounding here |
| East | x = 2860. The road crosses it at y -112, 5.8 m wide, +7.4 | | the rest of the island, drawn by nobody | land | **shut**, a bar across the road |

**Does it cover a neighbour?**

| Neighbour | Its rectangle | Covered |
|---|---|---|
| Harbour Mouth | x 380 to 2280, y 60 to 498 | nothing. They touch along y = 60 |
| The East Water | x 1140 to 1900, y -420 to 100 | nothing. They touch along x = 1900 |
| The strait, west half, where the world chart of 24 December puts it | x 2280 to 3320, y -742 to 498 | **580 x 520 m of it.** Its place on that chart was made for an East Point 380 m wide |

**How that is solved.** The strait is ruled in size (two regions of about 1,040 x 1,240 m, about 2,460 m of sailing) but no picture of it exists, so it is the one that can move:

- **Strait, west half: x 2280 to 3320, y 60 to 1300.** Its south edge lies level with Harbour Mouth's. It meets Harbour Mouth's whole east edge and the whole of East Point's 580 m of open north shore, and covers neither.
- **Strait, east half: x 3320 to 4360, y -680 to 560.** The halves share a door 500 m long.
- **New Scotland moves 532 m north** in the frame, to y -680 to -120, so that its west wall meets the strait's east half along all its 560 m. Only its place on the chart changes. It still lies to the south-east of home, and nothing of it is built.
- The ferry's line (2280, 179), (2900, 420), (3320, 330), (4180, -490), (4360, -490) is 2,463 m long, against 2,447 m on the chart as it stands. She passes East Point's north shore at a distance and has the light on her right hand going out.
- South of the strait and east of x 2860 lies the rest of the island: that is where East Point's road goes, and it stays undrawn. The waters the chart offers north of the strait move up with it.

This is a proposal for the world chart, not a ruling. Nothing in East Point changes if the strait is placed another way, as long as no part of it lies south of y 60 between x 1900 and x 2860.

**There is no land between East Point and the city.** Harbour Mouth's ship lane runs out to sea just north of this place, so the road can only go east, to a part of the island nobody has drawn.

## Two ways in, and why the big boats use only one

The East Water is 4 m deep and is ruled to stay so. At the lowest tide that leaves 1.8 m.

- **A lobster boat, a Cape Islander or a skiff** crosses it on any tide and comes straight at the point from the west.
- **A side dragger (2.9 m)** can cross only for a bit more than half of a big tide, **a stern trawler (4.3 m)** for well under half.
- So the fleet goes by the **dug way**: from the strait, along the north shore, round the light and in at the gap. 40 m wide, bed -7.5. It is the only road a trawler has on every tide, and it is why the town is on this corner and not on a kinder one.

Off the point lie the **ledges**, awash at half tide, seals on them at low water. Whichever door you use, you steer for the light, leave the ledges on the harbour side of you, and only then does the breakwater open.

| Mark | Where | Shows |
|---|---|---|
| The light | (-232, 105) | one long white flash every eight seconds (proposed) |
| The fog signal | (-233, 93) | a blast of three seconds every half minute (proposed) |
| South head of the breakwater | (-242, -34) | red, to starboard coming in |
| North head | (-226, 34) | green, to port coming in |
| The ledge buoy | (-330, 40) | a bell |

## Ground, heights and water

| Place | Height or bed | Water at the lowest tide |
|---|---|---|
| Dug way, gap and outer basin | -7.5 | 5.3 m |
| Fleet wharf, south side; the landing quay | -7.2 | 5.0 m |
| Inner basin, and the fleet wharf's north side | -5.8 | 3.6 m |
| The small boats' corner | -4.2 | 2.0 m |
| Quays and the fleet wharf | +3.4 | dry by 1.2 m at the highest tide |
| Breakwater | +4.6 | |
| The street | +7.0 | |
| The row / the church / the point | +11.2 / +13.6 / +8.6 | |

Tide as everywhere: 2.2 m up and 2.2 m down. The sea comes from the south-east, so the land and the long arm of the breakwater take it and the inner basin lies still. In a gale a little swell may be let into the outer basin.

Walls, by their faces: the **landing quay** is rusted steel sheet pile under a concrete cope; the **fleet wharf** is planks on round piles, dark underneath; the **street's wall** is red sandstone. Nine Mile Creek's timber cribs are not used.

## How deep, and who may lie here

**Proposal: deep enough that every fishing boat in the game floats at the lowest tide, and no deeper.** The deepest is the stern trawler at 4.3 m. With 0.45 m kept under her she needs -6.95; the fleet's water is -7.2. Draughts are the ones the game itself grounds a boat on.

| Berth | Boats | Longest | Deepest | Under the keel at the lowest tide |
|---|---|---|---|---|
| The hall's quay, two berths | 1 each | 39 m | 4.3 m | 0.7 m |
| Under the ice chutes | 1 | 28 m | 3.05 m | 1.95 m |
| Fuel | 1 | 39 m | 4.3 m | 0.7 m |
| The plant's own | 1 | 25 m | 2.9 m | 0.7 m |
| Fleet wharf, first rank | 3 abreast | 39 m | 4.3 m | 0.7 m |
| Second to fourth rank | 3 abreast | 28 m | 3.05 m | 1.95 m |
| Fifth and sixth rank | 2 abreast | 28 and 25 m | 3.05 m | 1.95 m |
| Fleet wharf, north side | longliners and big lobster boats, 2 abreast | 15 m | 1.45 m | 2.15 m |
| One winter berth on the north side | 1 | 28 m | 3.05 m | 0.55 m |
| The yard's fitting-out berth | 1 | 28 m | 3.05 m | 1.95 m |
| **Your own berth**, at the floats | 1 | 14.6 m | 1.45 m | 0.55 m |
| The other floats | 5 | 13 m | 1.4 m | 0.6 m |

On a common day the wharf is half full. On a storm day all of it is, 16 big boats and 10 smaller ones.

## The harbour, from the water in

- **The landing quay** faces south, 246 m. From the west: fuel, the harbour office, the **auction hall** (56 m, nine doors on the quay), the **ice house** with its tower and chutes, the **plant** with its lorry court, the bait shed, the box store.
- **The fleet wharf** runs west from the shore, 230 x 16 m. Boats on both sides, the big ones to the south where you see them. Nets, drums, doors and gallows down the south edge; the crews' lockers on the north.
- **The small boats' corner** is a little red beach with two floats. Your berth is the first one you come to.
- **The yard** has a slip that runs east and west, so the boat on the cradle lies side on to you, one big shed, a winch house, an engine shop. No travel lift; that is the city's.
- **The net loft and the gear stores** stand in one long low line east of the basin, 115 m of silver shingle, with the drying field before them.
- **The street** runs along the top of a red wall, 7 m up, one side only. The other side is a rail, a gravel walk, and the whole harbour under it. Two stairs go down. Behind the shops a lane runs past sheds, washing, woodpiles and pots.
- **The hill** has a church and a small school, and the **row**: seven company houses built alike that have grown apart.
- **The point** has the light, its keeper's house and the fog signal, and on the lip of the cliff over the gap a **memorial** to those lost at sea: a plain red stone, a flat place for flowers, a bench. No names.
- **Round it**: hay, a potato field, pasture, wire and no hedges; low red cliffs; the old ice pond; tide pools; and a beach with two hulls gone to ribs.

46 buildings.

## Roads and feet

Asphalt from the island becomes the street. One hill road leads down. A lorry comes down, goes west behind the hall, turns by the fuel, and comes back east along the quay **one way**, past the hall, the ice and the plant's court, and out. It never meets another lorry on the quay. Vehicles keep to the right. The walk before the shops is boards; there is no brick here and no kerb.

The gear road goes on past the net loft to the yard and out along the south arm. On foot you can walk the whole of the breakwater, both heads.

Checked by code: every door reached dry from your berth, no bend for a lorry under 11 m, a court 27 m deep before the plant, no way under water at the highest tide.

## A day

| Hour | What you see and hear |
|---|---|
| 04:30 | Lights come on down the wharf one after another, then the first engine. The cafe opens |
| 05:00 | Boxes in rows down the hall and out on the quay. The bell: the sale runs down the rows till seven, by lamp and then by daylight |
| 07:00 | Reefer lorries leave up the hill. The fleet is away, the wharf half empty |
| 09:00 to 12:00 | Quiet, and gulls. Nets mended in the field, a hammer in the yard, school out at ten |
| 12:00 | The street: dinner at the cafe, the bank, twine and boots at the outfitter |
| 15:00 | First boats back, and the quay fills a second time. Hoists, ice down the chute, the plant's belts running |
| 18:00 | Evening on the wharf: hoses, wet planks, men and women sitting on boxes |
| 21:00 | Lamps on the wharf, the hall dark, the rooming house lit, the light turning |

**A storm day.** Nobody sails. The whole fleet is in, three abreast, every line doubled, spray over the breakwater. The hall is shut and the fishermen's hall is full.
**Winter.** The berths stay open. White roofs and a white hill, and every way people use trodden dark.

Who stands where at each hour, and every lamp post, are in `lists/people.json` and `lists/lamps.json`; four hours of it as maps:

![Who is where](../art/rigs/east-point-1/review/02-people-boats-lamps.png)

# What a player does here

Nine Mile Creek taught you to sell a few boxes. East Point is where you learn to do it for a living. You need nothing new to come in: the water lets you in by its depth, and the first time you will only watch.

**Sell at the auction.** The buyer at Nine Mile Creek pays at once and a little under. Here you put your boxes in the rows before dawn, chalk your boat's mark on them, and wait for the bell. The sale walks down the rows; a buyer looks, lifts a gill, nods. Big lots, fine fish and well iced boxes do best. A poor morning is possible: a glut, a wet floor of the same fish, three buyers instead of nine. Then you may take what is bid, carry the boxes to the plant next door, which always takes fish and never pays for beauty, or ice them and try tomorrow. So the whole day before it matters: what you fished for, how soon it was on ice, and whether you were at the wall by half past four.

**Get in on the sale first.** Nobody sells here on the first visit. The trade seal of the older story, or a word from a skipper you have worked for, puts your name on the slate.

**Gear and boats of the middle size.** The outfitter has oilskins and boots, the electrics shop a better sounder and a radio that reaches, the net loft hangs and mends nets, the gear stores have doors, wire and floats. The yard hauls you out, paints your bottom, looks at your engine and has a used Cape Islander or two standing ashore, for sale if you go and look at them. Lobster and crab licences are not sold here, nor anywhere, over a counter.

**A berth of your own.** Float one, the first berth you come to, 14.6 m long. You can lie there at the lowest tide, leave gear in a locker with your own mark on its door, sleep aboard or take a room up the street, and be at the sale without crossing the East Water in the dark. When you have a dragger she moves to the fleet wharf and lies in the ranks with the others: that is the day you belong here.

**Crew.** You find people where they are: at the cafe at half past four, on the net field in the forenoon, at the fishermen's hall when it blows. They look at your boat before they look at you. A side dragger wants five and has bunks for four.

**Work on others' boats.** Before you have a big boat you can go out in one. Skippers short of a hand say so on the board in the cafe. A day on deck teaches you the ground, the gear and the skipper's opinion of you. Ashore there is always a day's work: mending twine, icing boxes, scraping a hull, driving the forklift, and handling lines on a storm day, which nobody forgets.

**Things to find.**
- the two old hulls on the beach, and what the sand uncovers after a gale
- the tide pools under the south bank, at low water on a big tide only
- the seals on the ledges, and in summer a whale off the point: to watch and to photograph, never more
- the lightkeeper's log, which has the weather of every bad night there has been
- the memorial. Nothing to do there but stand. After a time someone tells you why a certain cup is never used in the cafe
- the seven houses of the row, and who changed what, and why the seventh never did
- the half-worn letters on the hall roof, which only make a word from the sea or from the church steps

**Reasons to come in each season.**

| Season | What brings you |
|---|---|
| Spring | The yard is full. Boats go down the slip one after another, and everybody is short of hands and of paint |
| Summer | Longest days, biggest landings, fog in the mornings: the horn and the bell bring you in. Nets all over the field. Cheapest fish and most boats to sail on |
| Autumn | The best fish and the worst weather. The strongest sales of the year; a hall full of people on the days nobody can go |
| Winter | The berths stay open when home is frozen in. Few boats go, so what is landed is wanted. The white hill, dark trodden ways, lamps at three in the afternoon, a dance in the fishermen's hall |

**What it asks of you (P5).** The way in is narrow and the sea is on the corner. In fog you steer by the horn and the bell. In a gale from the south-east the gap breaks, and the right thing is to have been in since yesterday.

**Which pillars it serves.** P1: the gap, the ledges, the storm day. P2: the step from one boat to a crew. P3: a port that works whether you are there or not. P4: you carry the boxes yourself until you can pay someone to. P5: warm windows behind a hard corner.

## Names, all of them proposals

Only EAST POINT is settled. No sign carries any of these. In the document and the lists they are plain descriptions so that you can change them freely.

| Thing | Called here | A name to consider |
|---|---|---|
| The dug way | the way | the Cut |
| The ledges | the ledges | the Washboards |
| The beach with the hulls | the beach of old hulls | Ribs Beach |
| The row | the row | the Seven |
| The buoy | the ledge buoy | Old Sexton, because she tolls |

None of them is a real place on this coast that I know of. That could not be checked against a chart from here, so check before you settle one.
