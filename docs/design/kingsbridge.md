# Kingsbridge

*The rails come out of the forest and stop at the sea, and everything the inland country grows and makes is waiting there for a ship: yours.*

Kingsbridge is the third and last big city of the map, on the west side of Timber Bay between Port St. Aubin and Port Harding. It is flat and
long, and very tall in a few places. Finnigan's Landing is red brick on a neck of land, New Scotland is grey granite that climbs, and this is pale
concrete, iron and painted boards beside a railway yard.

A few words this page uses often. **The elevator** is the store for wheat, 48 m tall: it lifts the grain out of the railway cars, keeps it in its bins, and lets it run down into the ships. **The spouts** are the pipes it runs down through. **The gallery** is
the long iron house on legs that carries the wheat out over the pier. **The roundhouse** is where the engines sleep, in a half ring around a turntable. **The packet** is the small ship that carries passengers and mail along the coast; **the dragger** is the biggest of the fishing boats.

Status: plan and art, drawn and checked outside the game. Nothing of it is in the game. The files are in [`docs/art/rigs/kingsbridge-1/`](../art/rigs/kingsbridge-1/). What the game side
needs is in [the intake](../art/kingsbridge-1-intake.md).

## 1. Two ways to lay it out, and the one we took

![Two layouts](../art/rigs/kingsbridge-1/review/01-two-layouts.png)

**A, the comb** (taken). Three long piers reach east into a harbour of our own. The ships at work lie along the south sides, so the player sees the whole ship
and the train beside her; two berths are on north sides, for waiting and for oil and iron. Main Street starts at the station square, bends once, and then runs dead straight for 260 m to the water. The tall things stand north of their piers and hide only
their own back yards. The yard lies between the town and the mill, so the crossings are places where people meet.

**B, the long wharf.** One quay 650 m long faces south with every track in a row behind it. It has the finer line of rail. But its
piers point at the camera, so ships are seen end on and the spouts hide behind them; the elevators stand between the town and the water; and ten tracks cut
the town off from its own harbour.

**Recommended: A.** Ships and trains read from the side, and here they are seen from the side.

## 2. The plan

![The plan](../art/rigs/kingsbridge-1/review/02-plan-map.png)

| | |
|---|---|
| Region | 1,120 x 640 m, world x -4180 to -3060, y -800 to -160 |
| East edge | x -3060, where Timber Bay begins |
| North edge | y -160, flush with Port St. Aubin's south edge |
| Buildings | 119. Finnigan's Landing has 162, so 27 percent fewer |
| Ground | 716,800 m2 against 921,600 m2: 22 percent less |
| Track | 8.3 km, 25 tracks, smallest curve 70 m |
| Water | a fifth of the region |

The ground is lighter than Finnigan's Landing's. The pictures are not: they need about twice as much memory, because our buildings are bigger and nearly every one is its own design. The intake says how to bring that down.

The free ground was 1,280 x 820 m and we used less on purpose. The forest closes the west. In the south a thin screen of trees stands behind part of the last street, and beyond it lies the open ground we keep for an airfield.
Until that is built, a post-and-wire fence along the south edge should stop the player; the piece for it is drawn already.

*What we measured against.* The world chart and Port St. Aubin's plan were read on 25 December, each from a branch that was not yet part of the main line. Where this page gives their figures, read them again once both are in. How they were read stands in
`ground/neighbours.json`.

### The harbour

The coast runs almost on the region's edge and is shallow there, so the harbour is cut into the land behind two moles, long banks of piled stone, each with a light at its end. A ship comes in
between them, a tug takes her in the turning circle, 220 m across, and she is laid alongside.

*Draws* is how deep a ship reaches down into the water. The bed is counted from the middle water level; the lowest tide lies 2.2 m under that, and the highest 2.2 m over it.

| Berth | For | Bed, m | Water at the lowest tide, m | Under her keel then, m |
|---|---|---|---|---|
| The grain berth, under the spouts | 110 m, draws 6.5 | -10.4 | 8.2 | 1.7 |
| The waiting berth, north side of the grain pier | 92 m, draws 5.9 | -10.4 | 8.2 | 2.3 |
| The freight berth | 110 m, draws 6.5 | -10.4 | 8.2 | 1.7 |
| The freight pier's outer berth | 52 m, draws 4.2 | -10.4 | 8.2 | 4.0 |
| Oil, coal, iron and steel, freight pier north | 110 m, draws 6.5 | -10.4 | 8.2 | 1.7 |
| The paper berth | 92 m, draws 5.9 | -10.5 | 8.3 | 2.4 |
| The lumber berth | 62 m, draws 5.0 | -10.4 | 8.2 | 3.2 |
| The town quay: your own boat | 44 m, draws 3.2 | -7.6 | 5.4 | 2.2 |
| The tug basin, two abreast | 30 m, draws 4.3 | -7.0 | 4.8 | 0.5 |
| The fish quay | 24 m, draws 2.95 | -5.8 | 3.6 | 0.6 |

The bed is the highest spot found anywhere under the ship, read from the ground file. Three ships of 110 m can lie here at the same time, and smaller ones beside them.
The turning circle and the way in have their bed at -10.5 m, and never above -10.2.

### What must change in Timber Bay

We changed nothing of theirs.

**The chart as it stands already gives our ships their water:** its pool for this city is at -10.2 m across our whole way. We ask to keep only this strip of it, **197 m long and 70 m wide**, out to world x -2863, if
possible 30 cm deeper (about 4,000 m3 more). The rest of the pool, which is 370 m long in all, can be shore again, as it was in the chart before, because our ships turn inside our own harbour. So we need a quarter of it.

Counted from the natural shore, as it was before that pool was cut, the strip is 20,200 m2 and 86,400 m3 of digging: a bed at -10.5 m, dug 74 m wide so that 70 m are always free, with sides at one in three. The table says how far out each line must be dug.

| World y | Dig from x -3060 out to x | | World y | Dig from x -3060 out to x |
|---|---|---|---|---|
| -430 | -3002 | | -500 | -2870 |
| -440 | -2942 | | -510 | -2864 |
| -450 | -2884 | | -520 | -2862 |
| -460 | -2868 | | -530 | -2890 |
| -470 | -2872 | | -540 | -2950 |
| -480 | -2874 | | -550 | -3006 |
| -490 | -2872 | | -384 to -420, -560 to -754 | nothing: the natural shore |

Every 20 m along each strip, `ground/seams.json` gives three heights under `timber_bay_must_change`: the natural shore, what we need, and the chart as it stands. From the end of the way, the water out to the
outer anchorage is deep enough for the biggest ship. One mark moves: the bay's fairway buoy for this city, the one that marks the start of the way in, should stand 17 m further south, at world (-2560, -490). There it is on our
leading line: two green lamps, one on the end of the grain pier and one on top of the great elevator.

**The tide.** Port Harding's great tide stays out of this harbour: the world chart settles that in its section 11. Every depth on this page is for the tide we have at home.

**The water's colour.** By the chart (3.3) Timber Bay is tea brown from the rivers, and turns green along a line that lies far out, near world (-2230, -470). Our edge is on the brown side of it. Our pictures use the coast's
ordinary blue-grey, as a stand-in, so whoever builds the two must let the colour run on over the seam: brown in the bay and in our mouth, a little clearer in the basins behind the moles.

### By land

- **The railway** leaves west into the forest. Trains come and go; a person who follows the line is turned back at the west cabin, the signal house at the end of the yard.
- **The west road** leaves the same way. It is shut at the edge by a gate and a stack of ties: the bridge further on is being mended.
- **The road north** we do offer. Port St. Aubin's south shore road already ends at our edge, at world (-3310, -160). So the old coast road crosses the creek and meets it. Our
  piece is gravel, and lorries use it as far as the mill; beyond the edge it is an earth road for carts and people on foot. The long trucks never take it, so ships keep their work. In a hard winter, when the river is frozen, it is how Port St. Aubin is reached at all.
- **A path along the shore** goes south towards Cobb's Flats, as the chart wishes. Our land ends 180 m short of it, because we used less of the room. Until somebody draws that strip the path stops at our edge.

### Ground we kept free

Four pieces of flat ground carry nothing: no house, track, tree or lamp, and the land is level there already. One piece of the harbour is kept free too. All of it is outlined in violet on the plan. Nothing that belongs on them is drawn.

**An airfield** fits, along the south edge. Its runway is 900 by 30 m. Beside it there is room for an apron, two hangars, a small terminal, a freight shed, and cars, a bus and lorries, with a road in from the shore road that never crosses the apron, the paved ground where planes stand. It is
271 m from the great elevator, 256 m from the nearest track and 529 m from the mill's chimney. The ground falls almost 4 m from west to east, gently, a little more in the west: less than one metre in a hundred. What is built there should stay under 10 m, or it hides the shore road.

Where one can fly from here, and how long it takes, stands in section 12 of the world chart. A ticket can only be bought to a place the player has already reached by sea.

It fits, but not easily. Five things should be known before anybody builds it:

- **It runs close behind the town.** From the edge of the runway it is 36 m to the houses of Fifth Street, 38 m to the white church, which is 16 m tall, 44 m to the nurses' house and 45 m to the hospital, with only a thin screen of trees between, and none before the nurses' house. We recommend small planes, by day only.
- **Planes can use one end only.** The forest begins 62 m from the west end, so they come and go over the open bay in the east. The nearest trees beside the runway are 10 m from it.
- **It cannot grow.** The forest stops it in the west and the shore in the east. It cannot be widened either: the region ends 2 m from its south side.
- **The path along the shore crosses the end of it,** 36 m past the paving. It should be shut while a plane lands.
- **It takes the player's south edge.** If a big plane should ever land here, the airfield belongs in the empty land south of us, towards Cobb's Flats, and not in this region.

**Three lots for works of the player's own,** each on a road, with a yard beside it for loading and for the cars of whoever works there. A board says FOR SALE, and small pegs mark the corners.

| Lot | Works | Yard | What is good about it |
|---|---|---|---|
| Small, beside the tug basin, at the corner of Second Street | 24 x 16 m | 12 x 16 m, five cars | Close to your own berth. A sail loft, a bakery, a smokehouse |
| Middle, on the old coast road | 32 x 24 m | 13 x 24 m, two lorries and eight cars | Room behind it to grow. A cannery, a joinery. Lorries reach it; the long trucks do not |
| Big, above the yard | 48 x 32 m | 10 x 32 m, three lorries and ten cars | A siding can reach it: three railway cars of your own beside the works, on a curve of 90 m that crosses no road. The lane to it is one lorry wide |

**A quay and a small marina for private yachts,** off the park, on the quiet side of the harbour. The grain pier, the nearest quay for ships, is 97 m away. The fish quay is a nearer neighbour, 44 m to the west. Under the map on the plan there is a close look at the place. Nothing of it is drawn in the pictures.

The owner settled two things on 25 December 2026, when the three superyachts were drawn (pull request 2032, `docs/design/superyachts.md`). Their home port is the yacht quay planned at New Scotland, and Kingsbridge is their second port. And the digging for the largest, which had waited for her drawing, can go ahead.

*First, a quay with a small marina, after section 13 of the world chart:*

- **The yacht quay** is 120 m long. One yacht lies on its outside, and any of the three superyachts fits: 58, 78 or 104 m. Or two yachts of up to 50 m lie there. The great one of 104 m is 15.2 m broad and draws 4.4 m. She has 5.4 m of water at the lowest tide, at the berth and all the way in, so there is always a metre under her.
- **A small marina** lies behind it: one row of 15 boats, eleven of up to 12 m and four of up to 8 m. They lie to a narrow float along the quay, for at the lowest tide the quay stands more than five metres above the water. The quay keeps the waves off, so it has to be built solid and not on open posts. Boats come in round its west end.
- **Little is dug for this:** the great yacht's berth and her way into it, about 15 cm deeper than the basin was, some 900 cubic metres. It is in the height file already. The small boats need no digging.

*Later, only if it is wanted:*

- **More berths:** 31 instead of 15, on three floats, six of them for boats of 25 m. That takes about 3,100 cubic metres of digging, and a narrow strip beside the fish quay, so that the fishing boats pass clear of the long yachts. The room for it is kept free.

*For both:*

- **On foot** the quay reaches the path through the park. From there it is about 500 m along lit ways to the foot of Main Street, round the tug basin. The quay gets its own lamps when it is built. A lane for stores and taxis can come from the shore road, east of the hospital.
- **The fishing boats still get out.** They go round the west end of it, through the 44 m of water between it and the fish quay. The tugs and the player's own boat pass north of it all.

One thing should be known: the back of the hospital and its garden look out over this water. A quiet marina suits them; music on deck at night does not.

**The name** comes from that road. It was the king's road once, and it crosses the creek on one small arch of field stones: the king's bridge. The railway came a hundred years
later and took the name for its station. Most people in town have never walked out to see it.

### Trucks

A tractor with a 16.3 m trailer drives from each of the six quays to the west road without once reversing. The grain and the paper pier are ten metres wider at their
ends so that she can turn there. Trucks keep right, and the brick walks are for feet.

### Main Street from above

It is fourteen metres wide, and it looked bare. Now a strip of brick runs down the middle in four pieces, with a kerb and with maples and mountain ash in beds of earth. The strip leaves gaps where the long trucks turn. Cars, vans and pick-ups stand along both kerbs, each where a player can see it and not behind a tree.
Behind the south walk, people who work by the quay leave their cars on a patch of cinders with a board fence.

The town bus is cream and blue-green, with seven windows and people in them. It stops at the foot of the street by a green shelter with a bench. It comes once an hour, waits twenty minutes and goes back up to the square.

### At night

A stranger can find the way at eleven at night. We walked every street, lane, path, platform, pier and quay of the plan half a metre at a time: there is never more than 8 m of black between one lit spot and the next, and the step of every house door has light, from the street or from a small lantern of its own. All of it comes from lamps that are drawn:
globes on Main Street and the squares, a shade on a timber pole in the side streets, tall steel lamps on the piers, lanterns on the platforms. No view of the game holds twenty of them.

These stay dark on purpose:

- the tracks of the yard, where only the tall masts burn;
- the road into the forest, the old coast road north of the mill, and the shore road past the hospital: country;
- the lookout, where people go to see the yard's lamps and the stars;
- the two moles, so that a ship sees only their own lights;
- the floor of the farmers' market, which is shut at night; the path over the school field; the path along the shore, and the scramble down to the creek;
- the ground we kept free.

### Deep winter

Timber Bay gets skim ice in a hard winter. The harbour stays open, but slowly. One tug breaks the basin and the way out at first light every morning. The mill's warm water
runs out beside the paper pier and keeps that slip clear. The log pond freezes hard, and the mill lives on what is stacked ashore. The dragger still goes out behind the tug, but the small boats lie idle at the quay, and Port St. Aubin's river is shut.
So this is when the trains matter most: they are the only thing on this whole coast that comes every day. Fish goes inland by them, coal and flour come out, and a ship that does get in is met by half the town.

## 3. What a player does here

**The voyage.** Kingsbridge is far. By the chart's own figures it is about half an hour from Nine Mile Creek in a boat of your own, an hour and twenty minutes from Finnigan's Landing in the packet, and about an hour and
forty in the biggest ship. You see it before you see land: a pale block standing straight out of the sea. Then the mill's stack with its thread of white. Then, low down, a line of roofs that never seems to
end. You steer for two green lamps, one above the other, and the stone arms take you in.

**Waiting your turn.** In autumn there are ships ahead of you. You drop anchor in Timber Bay, and the harbour master puts you on a list. You can wait on board, or take the small boat in, sell some fish, eat
something hot and look at the board outside the harbour office to see how far you have moved up. When your number comes, a tug whistles.

**When the spouts are free.** Outside the rush the big grain ship lies here four days of the week. On Wednesday and Saturday the spouts are yours without waiting. On Sunday the berth is free, but nobody works the piers. In the rush there is a ship every day, and under the ice one a week.

**Under the spouts.** The tug turns you and lays you alongside the grain pier. Above you a gallery on legs runs the whole length of the pier. You open a hatch, a spout swings
down, the man on the walk blows his whistle, and the wheat comes. Your work is to keep the ship level: which hatch, how long, when to shift to the next. The trimmers
below shovel it into the corners. Do it badly and she lists, and you wait while they put it right. Nobody shouts.

**An errand with the yard engine.** The yard is short of hands. You ride the little engine with its driver, throw the switches, and put three cars in the order the elevator wants
them. Later you may drive her yourself, at a walking pace, along one track.

**Something to find.** The king's bridge, on the old road, with letters cut low beside the arch, where only a wet pair of boots can reach them. And the lookout: children
come there after school to wave at the engine, and if you wave too, long enough, the driver answers with the horn. Twice a week the teacher brings the class up in time for the old whistle, and then even the grown-ups wave.

**The old engine.** Freight here is pulled by plain hard-worked diesels. But twice a week the passenger train comes in behind steam: one of two old sisters the railway could never bring itself to
part with. From half past eleven to half past two she stands at the open end of the platform. The driver polishes her brass, the teacher brings the class, and a man who fired her at sixteen tells you what
he told you last time. On Sundays she is washed at the roundhouse by whoever wants to help, and that can be you.

**A reason in every season.**

| Season | What happens |
|---|---|
| Spring | Rafts of logs come down to the pond. The mill needs a boat to help with the boom |
| Summer | Market days on Main Street. Farmers drive in for the day, and will buy anything with a shell on it |
| Autumn | The harvest. Trains day and night, ships waiting in the bay, the best freights of the year for whoever has a big hold |
| Winter | Steam and ice. The trains carry frozen fish inland, the rink is full, and any ship that gets in is news |

**The week.** The passenger train comes twice, with the old steam engine. The afternoon freight leaves for the inland country on every working day, when the children have come up to the lookout. The evening freight stops at the platform for the mail, and the night freight comes in after ten. At noon the mill's whistle goes and the whole city stops for its dinner.

### The three cities

They feed each other as a triangle, and every side of it is a full hold. This is the chart's own table, with paper added:

- **Kingsbridge to Finnigan's Landing:** wheat by the trainload, coal, iron and steel, oil from inland, and paper in rolls. Bread, stoves, tools and newspapers all begin here.
- **Kingsbridge to New Scotland:** flour, coal, iron and steel, oil, paper. No steel ship is built there without a train arriving here first.
- **New Scotland to Kingsbridge:** ship's engines and machinery, rope and chain, and granite for the railway's bridges.
- **Finnigan's Landing to Kingsbridge:** salt, sugar and tea, and fish for the inland trains.
- **Between those two,** as today: granite and engines one way, flour, coal and hardware the other.

The small ports are the stops on the way, and the trains give them a new buyer: shad and apples from Port Harding, lobster from Nine Mile Creek, salt cod from Hollett's Harbour. Somebody far inland, who
has never seen the sea, will eat them.

### The rows we would change

The table of goods in section 10.2 of the world chart already has a row for Kingsbridge. It fits this city as drawn, but for one thing: it has no paper mill. We would change these rows, all by adding.

| Port | Add to what it sends | Add to what it wants |
|---|---|---|
| **Kingsbridge** | Paper in rolls; boards by the shipload | Nothing: its list fits as it is |
| **The city** | | Paper; boards |
| **New Scotland** | | Paper |

Paper takes nothing from anybody; boards do. They would compete with Port St. Aubin's planks and New Scotland's sawn spruce. We recommend that ours go by the shipload to Finnigan's Landing only, which wants sawn wood, and that
the small ports go on buying from Port St. Aubin. The big squared timber stays Port St. Aubin's alone, so it keeps its reason.

The main places in the chart that name Kingsbridge would read differently:

| Where | What the chart says | With this plan |
|---|---|---|
| 2.5 and 10.1, the berth | One long quay on the bay itself, along x -3170, with a dug pool before it, 8.0 m at low tide; the oil ship at (-3160, -640) | Three piers inside a harbour of its own, 8.2 m at low tide, room for three ships of 110 m. The oil ship loads at (-3439, -390), the grain ship lies at (-3441, -520) |
| 2.1 and 2.5, the room | 1,280 x 820 m | 1,120 x 640 m |
| 7, memory | 113 MB for the ground | about 77 MB for the ground alone, counted the same way |
| 13 and its data, the pier for yachts | 120 x 8 m, its middle at world (-3334, -626), 15 boats of 12 m behind it. For a yacht of 104 m, guessed at 16 m broad and drawing 5 m, 2,400 m3 are dug | 120 x 10 m, its middle at world (-3320, -616), 14 m further east and 10 m further north. That leaves the fishing boats 44 m to pass instead of 30, and a bigger marina still fits behind it. Eleven boats of 12 m and four of 8 m, because the bed rises towards the east. The yacht as she is drawn needs less water than was guessed, so 900 m3 are enough, for her berth and her way in |
| 10.3, the rounds | The way ends at the old quay | About 280 m more each way: two minutes for the packet |
| 2, 2.1, 2.4, 3.1, 3.2 and the note under 10.1 | The quay the chart first proposed; one door in the bay's west side; a way on foot to Cobb's Flats | Three piers in a harbour of our own, where ships turn; one can cross from Timber Bay along our whole east side, 640 m; the shore path stops at our edge, for no land reaches Cobb's Flats yet |

### Which engine does what

| Engine | Work | Where she sleeps |
|---|---|---|
| The freight diesel, blue-green and dusty with wheat | Grain, general freight, the long night train (two of her, back to back) | The roundhouse, or warm on the track beside it |
| The yard diesel, small and yellow | Puts cars in order, all day long | Wherever she stopped |
| The old steam engine, one of two sisters | The passenger train, twice a week | The roundhouse, always with a fire in one of them |

White steam comes from the old engine, the mill, the laundry and the noon whistle. A diesel gives a short dark breath when she pulls. The coal stage and the water tower are small, for two engines only; the diesels fill at an oil stand.

## 4. Names

Only *Kingsbridge* is decided. It stands on the station and on the harbour board. The others are proposals, and none is painted on anything: Main Street, Water Street, Harbour Road, Union Street, Second to
Fifth Street, Station Street, Rink Street, Bridge Street (the south end of the straight street that goes on as Harbour Road), Station Square, Railway Row, Tug Lane, the king's bridge, the old coast road.

## 5. With care

Many families from many places live and work here side by side. The art shows them by what they do today and never by costume. The churches are of several kinds, and none is given the place of honour.

This coast has been home to First Nations for thousands of years, the Mi'kmaq among them. We drew and named no community, clothing, boat or custom, and we filled that gap with nothing. Before this region is built, a reader from the
communities concerned should be asked:

1. Is it right to put a railway and a grain port on this shore of an invented coast without saying whose shore it was? How would they want that said, and by whom?
2. Should the creek, the point or the bay have a name in Mi'kmaw? Who may give it, and how should it be written and spoken?
3. Would they want anybody of their people shown at work here: in the yard, on the piers, at the mill, as many did work? If so, how?
4. The harbour is dug through a shore. Is there a place on it that must not be drawn as built over? The quay for yachts, off the park, would be the next thing built on it.
5. Is the story of the name, a king's road and a king's bridge, one they would want answered in the game?

The city is based on no real city: no real skyline, landmark or street was used. The name Kingsbridge was chosen for us, and it stays: the world chart looked it up. A town in the south of England and one small farming place in Ontario also carry it.

## 6. Questions we answered ourselves

These were open. We took the answer we would recommend, and drew it. Each can still be changed.

| Question | What we did | Why |
|---|---|---|
| Do the diesels carry a colour of their own? | Yes: blue-green for freight, yellow for the yard. No name, number or badge | You can tell them apart across the yard |
| Is there one old steam engine or two? | Two sisters who take turns | One can be warm in the roundhouse while the other is out, so there is always one to find |
| Which clock hands does the station show? | Four pictures of the hands, at 6:30, 10:40, noon and 8:40 in the evening | Enough for pictures. The game should turn two hands of its own |
| Can the player ride the passenger train out? | No. It comes, it stands, it leaves | There is nothing drawn beyond the forest, and a train that never takes you is better than one that takes you nowhere |
| Does the road from the west ever open? | No | The same reason |
| When may planes fly? | By day only, small ones | The runway passes close behind Fifth Street, the church and the hospital |
| How bright are the streets at eleven? | Bright enough to walk everywhere in town; country stays dark | A player who cannot see the way does not come back at night |
| Where exactly does the yacht quay stand? | Off the park, 14 m further east and 10 m further north than on the world chart, with room behind it for a bigger marina | It is the one deep corner without grain dust, cranes or trains, and the path to town is lit already |
| What are the lots sold as? | Bare ground, with a board and pegs. The siding is laid only when somebody pays for it | A track that leads to an empty field looks like a mistake |
