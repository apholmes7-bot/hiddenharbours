# The whole world as one chart

> **Status: a concept and a plan, offered to the director.** Nothing here is built and nothing under `Assets/` changes. The canon
> ([`../vision-and-pillars.md`](../vision-and-pillars.md)) wins, then [`world-map-plan.md`](world-map-plan.md). Every rectangle stands in
> the shared frame of [`../architecture/world-frame.md`](../architecture/world-frame.md): metres, x east, y north, the middle of Nine Mile
> Creek at 0, 0. The tables between the comment marks are written by `node docs/art/rigs/world-chart-1/tables.cjs` from the same data that
> draws the charts; `node docs/art/rigs/world-chart-1/checks/world.cjs --prove` tests them.
>
> All names marked *offered* are working names. Section 8 gives three for each new place.

The pictures: [`review/01-the-world.png`](../art/rigs/world-chart-1/review/01-the-world.png) first, on a phone. The full paper chart, five
metres to a dot, is [`chart/world-chart.png`](../art/rigs/world-chart-1/chart/world-chart.png); the plain one with numbers, sizes and doors
is [`chart/world-plan.png`](../art/rigs/world-chart-1/chart/world-plan.png).

## 1. The world in ten sentences

1. Home is a round red island in the middle of the chart, and everything the game has today lies on its south and east side.
2. In front of it is the bay: South Water, St Peters and East Water stand already, and **the Sunkers**, a garden of reefs, fills the empty middle.
3. East of the harbour is the strait, two regions wide and 22 minutes long for the tanker, with a light vessel in the middle and New Scotland at the end.
4. North of the strait lie **the Sand Islands**, the nearest far port, and then **the Banks**, where the fleet works a shoal in mid-ocean.
5. Beyond the Banks stands **Ironbound**, one rock with one light, and beyond that **the Northern Outport**, the farthest north.
6. South of the strait lies **the Smother**, a bank of fog that hides the shortest way home.
7. West of the bay the water turns brown in **the Freshet**, and a river leads up to **the River Port**.
8. In the south-west a race of tide, **the Rips**, guards **the Drownded Lands**, and behind them is **the Great Tides**, a harbour that empties twice a day.
9. All along the south runs one dark shore of forest, joined to New Scotland at its east end: the world's southern border.
10. Everywhere else the weather keeps the edge: ice in the north, ocean swell in the east, empty coast in the west.

## 2. The regions

<!-- table: regions -->
| No. | Region | State | Kind | What you see | What you do there | Needed for | The job |
|---|---|---|---|---|---|---|---|
| 1 | **Nine Mile Creek** | stands | land and water | the working town, its wharf and its red shore | sell the catch, buy gear, take work | the first market and the road home | done |
| 2 | **St Peters Island** | stands | land and water | the first island, its bar, its light | learn to dig, row and read the tide | where the game begins | done |
| 3 | **Rice Point** | stands | land and water | red cliffs, fields and a shore road | dig, walk the shore, drive the road | the south coast of home | done |
| 4 | **Cumberland** | stands | land | a village, a resort and a marina on the point | rest, guest work, small boats | the road north | done |
| 5 | **East Water** | stands | water | the open east side of the bay | jig cod, set lobster gear | the first true fishing water | done |
| 6 | **South Water** | stands | water | the deep of the bay, whales in summer | fish the edge, watch whales | the way west and the way south | done |
| 7 | **Harbour Mouth** | drawn, not built | water | two lights, the buoyed way in, all the city's ships | pilot in, meet ships, fish the edges | every road by sea to the city | pictures and ground done, scene to build |
| 8 | **West River** | drawn, not built | land and water | a winding tidal river between farms | oysters, river fishing, slow boats | the river road to the city | pictures and ground done, scene to build |
| 9 | **Finnigan's Landing** | drawn, not built | land and water | the city, its quays and three rivers | the great market, the big yard | the late game's home port | plans done, scene to build |
| 10 | **New Scotland** | drawn, not built | land and water | grey granite, dark spruce, cranes | cargo, the great ships' yard | the far end of the strait | pictures and ground done, scene to build |
| 11 | **East Point** | another artist draws it | land and water | the fishing port | land big catches | the fleet's home | another artist draws it now |
| 12 | **Coddle Cove** | offered | land and water | the uncle's cove, a slip and one house | home, the bed, the first shed | the canon's home; it has no place in the frame yet | small |
| 13 | **Strait West** | ruled, not drawn | water | blue water, the light vessel, two ferries | keep a course, call at the light vessel | the first half of the strait | big (the first deep-water scene) |
| 14 | **Strait East** | ruled, not drawn | water | the long swell, the far light, granite rising | fish the drop, find the leading light | the second half of the strait | small once Strait West stands |
| 15 | **The Sunkers** | offered | water | reefs that rise twice a day, seals, one green island | thread the gut, lift pots, land on Governors Island | joins the empty middle of the bay, Governors Island and the reef | big (the seabed is the scene) |
| 16 | **The Smother** | offered | water | nothing; then a bell buoy, close | steer by ear, fish the cold hole | the fog that guards the south, and a blind short way home | small (one ground, much weather) |
| 17 | **The Banks** | offered | water | a pale shoal in mid-ocean, a town of boats at night | work the bank, meet the fleet, watch whales on the edge | the offshore game; joins the deep edge | big (the fleet is the scene) |
| 18 | **Ironbound** | offered | water | one black rock, one light, ten thousand birds, ice in spring | land the keeper's stores, follow the leads through the ice | the road to the northern outport | big (the rock and the ice) |
| 19 | **The Drownded Lands** | offered | water | miles of brown flat, stumps of a drowned wood, old ribs | walk the sea floor, dig, beat the tide back | the outer bay of the great-tides port | big (walked and sailed) |
| 20 | **The Rips** | offered | water | two headlands and a river of sea between them | wait for slack, ride the race, hide in an eddy | the only deep way to the great tides | big for the game (the current), small to draw |
| 21 | **The Freshet** | offered | water | brown river water meeting green sea along one line | take a pilot, dodge logs, net the run | the mouth of the river port | small |
| 22 | **The South Shore** | offered | land and water | a black wall of forest behind white fog | land once, find the hermit's light, look at the end of the world | the southern border you can touch | small (one landing; the rest is a line on the chart) |
| 23 | **The Sand Islands** | offered | land and water | low red and grey hills on a string of sand | smoked fish, seals, wind | the nearest far port | big |
| 24 | **The Northern Outport** | offered | land and water | bare rock, bright small houses on legs | dried fish, ice pilotage | the farthest north | big |
| 25 | **The Great Tides** | offered | land and water | a harbour with no water in it, twice a day | come on the flood, sit on the mud, leave on the next | the tide as a clock | big |
| 26 | **The River Port** | offered | land and water | grey quays, steep tin roofs, one silver spire | timber, small ships, winter ice | the inland world's door | big |
<!-- end table: regions -->

### 2.1 Sizes, doors and crossing times

Times are minutes of real play along the region's main crossing, at cruise. A game day is 30 of them. A door is the whole shared edge.

<!-- table: sizes -->
| No. | Region | Size, m | From x, y | To x, y | Neighbours and doors (side, metres of door) | Main crossing, m | Tanker | Packet | Cape boat | Dory, rowed |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | Nine Mile Creek | 760 x 560 | -380, -280 | 380, 280 | Rice Point west 360 by road; Cumberland north 760 by road; St Peters Island east 340; Harbour Mouth east 220; South Water south 760 | 191 | 1.7 | 1.4 | 1.1 | 1.6 |
| 2 | St Peters Island | 760 x 520 | 380, -460 | 1140, 60 | South Water west 180; Nine Mile Creek west 340; Harbour Mouth north 760; East Water east 520; The Sunkers south 760 | 760 | 7.0 | 5.7 | 4.3 | 6.2 |
| 3 | Rice Point | 760 x 360 | -1140, -280 | -380, 80 | Coddle Cove west 360 by road; Nine Mile Creek east 360 by road; South Water south 760 | 760 | 7.0 | 5.7 | 4.3 | 6.2 |
| 4 | Cumberland | 760 x 560 | -380, 280 | 380, 840 | West River north 760 by road; Harbour Mouth east 218; Finnigan's Landing east 342; Nine Mile Creek south 760 by road | 560 | 5.1 | 4.2 | 3.2 | 4.6 |
| 5 | East Water | 760 x 520 | 1140, -460 | 1900, 60 | St Peters Island west 520; Harbour Mouth north 760; East Point east 520; The Sunkers south 760 | 760 | 7.0 | 5.7 | 4.3 | 6.2 |
| 6 | South Water | 2,400 x 1,200 | -2020, -1480 | 380, -280 | The Drownded Lands west 500; The Freshet west 700; Coddle Cove north 880; Rice Point north 760; Nine Mile Creek north 760; The Sunkers east 1,020; St Peters Island east 180; The Rips south 1,000 | 2,408 | 22.1 | 18.1 | 13.7 | 19.8 |
| 7 | Harbour Mouth | 1,900 x 438 | 380, 60 | 2280, 498 | Nine Mile Creek west 220; Cumberland west 218; Finnigan's Landing north 1,280; Strait West east 438; St Peters Island south 760; East Water south 760; East Point south 380 | 1,584 | 14.5 | 11.9 | 9.0 | 13.0 |
| 8 | West River | 760 x 560 | -380, 840 | 380, 1400 | Finnigan's Landing east 378; Cumberland south 760 by road | 777 | 7.1 | 5.8 | 4.4 | 6.4 |
| 9 | Finnigan's Landing | 1,280 x 720 | 380, 498 | 1660, 1218 | Cumberland west 342; West River west 378; Harbour Mouth south 1,280 | 288 | 2.6 | 2.2 | 1.6 | 2.4 |
| 10 | New Scotland | 960 x 560 | 4360, -1212 | 5320, -652 | Strait East west 560 | 380 | 3.5 | 2.9 | 2.2 | 3.1 |
| 11 | East Point | 380 x 802 | 1900, -742 | 2280, 60 | The Sunkers west 282; East Water west 520; Harbour Mouth north 380; Strait West east 802; The Smother south 380 | 280 | 2.6 | 2.1 | 1.6 | 2.3 |
| 12 | Coddle Cove | 880 x 360 | -2020, -280 | -1140, 80 | The Freshet west 360; Rice Point east 360 by road; South Water south 880 | 423 | 3.9 | 3.2 | 2.4 | 3.5 |
| 13 | Strait West | 1,040 x 1,240 | 2280, -742 | 3320, 498 | East Point west 802; Harbour Mouth west 438; The Sand Islands north 1,040; Strait East east 770; The Banks east 470; The Smother south 1,040 | 1,230 | 11.3 | 9.2 | 7.0 | 10.1 |
| 14 | Strait East | 1,040 x 1,240 | 3320, -1212 | 4360, 28 | The Smother west 470; Strait West west 770; The Banks north 1,040; New Scotland east 560 | 1,217 | 11.1 | 9.1 | 6.9 | 10.0 |
| 15 | The Sunkers | 1,520 x 1,020 | 380, -1480 | 1900, -460 | South Water west 1,020; St Peters Island north 760; East Water north 760; The Smother east 738; East Point east 282; The South Shore south 1,520 | 1,268 | 11.6 | 9.5 | 7.2 | 10.4 |
| 16 | The Smother | 1,420 x 738 | 1900, -1480 | 3320, -742 | The Sunkers west 738; East Point north 380; Strait West north 1,040; Strait East east 470; The South Shore south 380 | 1,420 | 13.0 | 10.7 | 8.0 | 11.7 |
| 17 | The Banks | 1,800 x 1,120 | 3320, 28 | 5120, 1148 | Strait West west 470; The Sand Islands west 650; Ironbound north 1,400; Strait East south 1,040 | 1,106 | 10.1 | 8.3 | 6.3 | 9.1 |
| 18 | Ironbound | 1,400 x 1,100 | 3320, 1148 | 4720, 2248 | The Sand Islands west 550; The Northern Outport north 800; The Banks south 1,400 | 1,102 | 10.1 | 8.3 | 6.2 | 9.0 |
| 19 | The Drownded Lands | 1,200 x 1,000 | -3220, -1980 | -2020, -980 | The Great Tides west 560; The Freshet north 1,040; The Rips east 500; South Water east 500 | 1,208 | 11.1 | 9.1 | 6.8 | 9.9 |
| 20 | The Rips | 1,000 x 800 | -2020, -2280 | -1020, -1480 | The Drownded Lands west 500; South Water north 1,000 | 964 | 8.8 | 7.2 | 5.5 | 7.9 |
| 21 | The Freshet | 1,040 x 1,240 | -3060, -980 | -2020, 260 | The River Port west 420; South Water east 700; Coddle Cove east 360; The Drownded Lands south 1,040 | 1,232 | 11.3 | 9.2 | 7.0 | 10.1 |
| 22 | The South Shore | 1,900 x 520 | 380, -2000 | 2280, -1480 | The Sunkers north 1,520; The Smother north 380 | 280 | 2.6 | 2.1 | 1.6 | 2.3 |
| 23 | The Sand Islands | 1,040 x 1,200 | 2280, 498 | 3320, 1698 | The Banks east 650; Ironbound east 550; Strait West south 1,040 | 632 | 5.8 | 4.7 | 3.6 | 5.2 |
| 24 | The Northern Outport | 800 x 560 | 3640, 2248 | 4440, 2808 | Ironbound south 800 | 252 | 2.3 | 1.9 | 1.4 | 2.1 |
| 25 | The Great Tides | 800 x 560 | -4020, -1820 | -3220, -1260 | The Drownded Lands east 560 | 380 | 3.5 | 2.9 | 2.2 | 3.1 |
| 26 | The River Port | 960 x 560 | -4020, -160 | -3060, 400 | The Freshet east 420 | 422 | 3.9 | 3.2 | 2.4 | 3.5 |
<!-- end table: sizes -->

### 2.2 Who can reach it, and why

Nothing is locked. A boat is held back only by the sea she can stand, the tank she carries and the water under her. The small boats are
timed from the wharf at Nine Mile Creek. The longliner and the tanker draw too much for the home bay, so they are timed from the Harbour
Mouth and go west by the outside road, round the Smother and south of the reefs. "Longliner" uses the side dragger's figures, the nearest
hull the game has. "Fair days" means the sea there is often worse than she is safe in. "On the tide" means she touches at low water and
floats at high. "A day at the oars" is more than one game day each way.

<!-- table: who -->
| Region | From the home wharf, m | Dory, rowed | Skiff | Lobster boat | Longliner (from the city) | Tanker (from the city) |
|---|---|---|---|---|---|---|
| **New Scotland** | 4,518 | 37 min; fair days; a day at the oars | 26 min; fair days | 25 min | 17 min | 22 min |
| **Strait West** | 3,052 | 25 min; fair days | 18 min | 17 min | 7 min | 9 min |
| **Strait East** | 3,384 | 28 min; fair days | 19 min; fair days | 19 min | 9 min | 12 min |
| **The Sunkers** | 1,050 | 9 min | 6 min | 6 min; on the tide | 18 min | 24 min |
| **The Smother** | 2,276 | 19 min | 13 min | 12 min | 10 min | 13 min; on the tide |
| **The Banks** | 3,770 | 31 min; fair days; a day at the oars | 22 min; fair days | 21 min; fair days | 12 min | 16 min |
| **Ironbound** | 4,660 | 38 min; fair days; a day at the oars | 27 min; fair days | 26 min; fair days | 18 min | 24 min |
| **The Drownded Lands** | 3,900 | 32 min; fair days; a day at the oars | 22 min; fair days | 21 min; on the tide | 47 min; on the tide | 63 min; on the tide |
| **The Rips** | 2,600 | 21 min; fair days | 15 min; fair days | 14 min; on the tide | 40 min | 54 min |
| **The Freshet** | 3,400 | 28 min; fair days | 20 min | 19 min; on the tide | 49 min | 65 min; on the tide |
| **The South Shore** | 2,241 | 18 min; fair days | 13 min; on the tide | 12 min; on the tide | 20 min | 26 min |
| **The Sand Islands** | 3,548 | 29 min; fair days | 20 min | 19 min | 10 min | 14 min; on the tide |
| **The Northern Outport** | 5,559 | 46 min; fair days; a day at the oars | 32 min; fair days; needs a pump there | 30 min; fair days | 24 min | 32 min; on the tide |
| **The Great Tides** | 4,918 | 40 min; on the tide; fair days; a day at the oars | 28 min; on the tide; fair days; needs a pump there | 27 min; on the tide | 54 min; on the tide | no: too shallow |
| **The River Port** | 4,460 | 37 min; fair days; a day at the oars | 26 min | 24 min; on the tide | 54 min | 72 min; on the tide |
<!-- end table: who -->

## 3. The waters between

### 3.1 Seven ways, timed

<!-- table: ways -->
| The way | From | To | Length, m | Tanker | Packet | Cape boat | Dory, rowed | Least water at low tide, m | New things on the way |
|---|---|---|---|---|---|---|---|---|---|
| **The strait** | Harbour Mouth | New Scotland | 2,447 | 22.4 | 18.4 | 13.9 | 20.1 | 8.0 | 9 |
| **The sand run** | Harbour Mouth | the Sand Islands | 1,478 | 13.5 | 11.1 | 8.4 | 12.1 | 3.6 | 5 |
| **The north road** | Harbour Mouth | the Northern Outport | 3,489 | 31.9 | 26.2 | 19.8 | 28.6 | 5.3 | 13 |
| **The south road** | Nine Mile Creek | the South Shore | 2,241 | 20.5 | 16.8 | 12.7 | 18.4 | dries | 10 |
| **The west road** | Nine Mile Creek | the River Port | 4,460 | 40.8 | 33.5 | 25.3 | 36.6 | 1.2 | 15 |
| **The tide road** | Nine Mile Creek | the Great Tides | 4,918 | 45.0 | 36.9 | 27.9 | 40.4 | dries | 17 |
| **The fog road** | New Scotland | Nine Mile Creek | 4,526 | 41.4 | 34.0 | 25.7 | 37.2 | 1.8 | 15 |
<!-- end table: ways -->

### 3.2 What comes up, minute by minute at the tanker's speed

The rule used: after the first sight, never less than a minute and a half and never more than four and a quarter between one new thing and
the next. A thing to see stands inside the tanker's own view (160 m of sea, top to bottom); a bell or a horn may be 460 m off. What moves
(ferries, whales, weather) is the game's own to move: the list says only where the chance of it is.

<!-- table: beats -->
**The strait**, Harbour Mouth to New Scotland: 0.4 the harbour lights close behind you · 3.1 lane buoy 1 · 6.0 the two ferries pass, at noon, inside the tide line: weed, gulls, porpoise · 9.0 the light vessel · 12.0 lane buoy 3 · 15.0 the whistle buoy · 17.9 the first flash of New Scotland's light · 20.3 the landfall bell · 22.3 grey rock and black trees.

**The sand run**, Harbour Mouth to the Sand Islands: 0.4 the harbour lights close behind you · 3.5 green water turns pale: sand below · 7.0 the bar bell · 9.2 the bar, and seals on the west spit · 11.9 bright houses, one at a time.

**The north road**, Harbour Mouth to the Northern Outport: 0.4 the harbour lights close behind you · 3.5 gannets working a shoal of herring · 6.6 the light vessel's lamp, low in the south · 9.5 the west bank buoy · 12.2 the first draggers, birds behind them · 14.9 the weather buoy · 17.4 the fleet's lights, a town on the sea · 19.5 the bottom falls away; the swell stands up · 21.2 Ironbound's horn, then ten thousand birds · 23.5 Ironbound light and its keeper · 26.9 the ice, early spring only · 28.5 the white cairn: the only way in · 31.0 colour, all at once, inside the rock.

**The south road**, Nine Mile Creek to the South Shore: 0.4 the wharf and its breakwater · 2.5 the gut through the bar · 4.3 off the shelf: the colour drops · 6.3 the outer bell · 8.4 the first ledge breathes: swell, foam, swell · 10.3 the Three Brothers · 13.8 the seal ledge · 15.7 the air goes cold and white · 18.2 surf, and no harbour · 20.5 the hermit's light.

**The west road**, Nine Mile Creek to the River Port: 0.4 the wharf and its breakwater · 2.5 the gut through the bar · 4.3 off the shelf: the colour drops · 7.1 lobster gear in long lines · 10.1 red cliffs and the shore road's lamps · 13.1 the bay's whales, in summer · 16.1 the uncle's cove, a slip and one house · 19.1 porpoise at the bow · 22.2 the cape goes by and the wind comes round it · 25.3 the deep turns green and shoal · 27.7 the line where brown water meets green · 30.5 loose logs: keep a watch · 33.5 the pilot's hut on stilts · 36.1 the log booms · 38.3 a silver spire over grey stone.

**The tide road**, Nine Mile Creek to the Great Tides: 0.4 the wharf and its breakwater · 2.5 the gut through the bar · 4.3 off the shelf: the colour drops · 7.1 lobster gear in long lines · 10.1 the deep: blue, slow, a whale's back in summer · 13.1 Gate Island's red light · 16.1 gannets, high and white · 19.0 the first standing wave · 22.0 the race, before you see it · 25.7 the Boiling Ground · 28.1 Gate Island light · 30.3 the bottom comes up: brown water · 33.4 the first withy · 35.0 the bones · 37.9 the last withy · 40.7 the weir, and herons · 43.2 tall wharves with no water under them.

**The fog road**, New Scotland to Nine Mile Creek: 2.0 the landfall bell · 4.0 shearwaters, low and fast · 7.1 a white wall lying on the sea · 10.4 the edge buoy · 12.7 no sky, no bow; the Loran drifts · 15.2 the cold-hole whistle · 17.8 cold rises: the hole below · 20.3 the Smother bell · 23.1 East Point's horn, a long way off to the right · 26.1 out into sun, and a reef close by · 29.0 jigging boats on East Water · 32.1 St Peters' light · 35.1 the island's back, green and red · 38.0 the harbour ships going in · 40.3 the wharf at home.
<!-- end table: beats -->

### 3.3 Kept: nine waters, each with a face of its own

<!-- table: waters -->
#### 13. Strait West

*Open for the first time, and still in sight of home.*

|  |  |
|---|---|
| Depth at low water | 7 to 41 m, mostly about 23 |
| Bottom | sand, then blue mud |
| Colour | green off the harbour, clear mid-blue by the light vessel |
| Swell | short and quick; it comes from the bay |
| Tide and current | sets a boat south on the ebb, north on the flood, half a knot: enough to miss a buoy |
| Weather | fair more days than not; the wind goes round to the west behind a front |
| Birds and animals | gannets on herring, porpoise in the tide line |
| Marks and lights | lane buoys 1 and 2, the light vessel with its deep horn |
| A thing to do | keep a compass course, wave to the ferries, take mail and papers to the light vessel's crew |
| A thing to find | a lost buoy adrift, with its lamp still turning |

#### 14. Strait East

*The bay lets go of you: one long swell, then rock.*

|  |  |
|---|---|
| Depth at low water | 19 to 50 m, mostly about 42 |
| Bottom | gravel and old shell |
| Colour | deep slate blue |
| Swell | long, slow, from the east; a big ship leans on it |
| Tide and current | weak in the middle, strong round New Scotland's head |
| Weather | rain that walks past in columns; clear cold after |
| Birds and animals | shearwaters, a sunfish in August |
| Marks and lights | lane buoys 3 and 5, the whistle buoy, the landfall bell |
| A thing to do | long-line the slope; pick up the far light by its two flashes |
| A thing to find | a crate of sound timber, worth the towing |

#### 15. The Sunkers

*A garden of rock that comes up for air twice a day.*

|  |  |
|---|---|
| Depth at low water | 2 to 65 m, mostly about 17 |
| Bottom | ledge, kelp, white sand in the gullies |
| Colour | bottle green over kelp, milk green over sand |
| Swell | broken by the ledges; it breathes on every rock |
| Tide and current | runs through the gut; the Three Brothers are the tide gauge, one showing go, two wait, three stay out |
| Weather | the best of the summer; fog on its south side |
| Birds and animals | seals on Governors Island, eider, lobster under every ledge |
| Marks and lights | the outer bell, the iron spindle |
| A thing to do | thread the gut at half tide, haul pots, land on Governors Island |
| A thing to find | a mooring ring on an island no one lives on |

#### 16. The Smother

*White, close, and full of sounds.*

|  |  |
|---|---|
| Depth at low water | 23 to 56 m, mostly about 38 |
| Bottom | soft grey mud and one cold hole |
| Colour | pewter under fog, black in the hole |
| Swell | low and oily, no wind to break it |
| Tide and current | slides west without a sign; only the bells tell you |
| Weather | fog four days in five, sun above it if you could climb |
| Birds and animals | a whale you hear breathe and never see |
| Marks and lights | the edge buoy, the cold-hole whistle, the Smother bell, East Point's horn |
| A thing to do | steer from sound to sound; fish the hole for what lives nowhere else |
| A thing to find | a boat at anchor in there, lamp lit, waiting it out: she will answer your horn |

#### 17. The Banks

*A shallow place in the middle of the ocean, with neighbours.*

|  |  |
|---|---|
| Depth at low water | 19 to 163 m, mostly about 33 |
| Bottom | pale sand and scallop shell; on the east side it ends |
| Colour | jade on the crown, ink over the edge |
| Swell | heaps up where it shoals; the crown breaks in a gale |
| Tide and current | goes round the bank like a clock, one turn to a tide |
| Weather | the first to blow and the last to clear; the weather buoy gives an hour's warning |
| Birds and animals | whales all along the deep edge in summer, birds behind every dragger |
| Marks and lights | the west bank buoy, the weather buoy, the fleet's own lights |
| A thing to do | drag, long-line, trade a day's bread for news with the fleet; watch whales |
| A thing to find | a town of forty lamps at night, and a radio that talks back |

#### 18. Ironbound

*The last light, then ice.*

|  |  |
|---|---|
| Depth at low water | 23 to 88 m, mostly about 50 |
| Bottom | black rock; three wrecks on one ledge |
| Colour | black-green, white at every edge |
| Swell | the biggest there is; it goes round the rock and meets itself |
| Tide and current | a race on both ends of the rock, a lee in the middle |
| Weather | hard; in early spring drift ice comes down from the north and shuts the straight way |
| Birds and animals | ten thousand seabirds in summer, seals on the floes in spring |
| Marks and lights | Ironbound light and horn |
| A thing to do | land the keeper's stores in the lee; follow the dark leads through the ice |
| A thing to find | the keeper, who will tell you which wreck was theirs |

#### 19. The Drownded Lands

*The sea goes out and forgets to take you with it.*

|  |  |
|---|---|
| Depth at low water | 0 to 67 m, mostly about 3 |
| Bottom | red-brown mud, clam beds, stumps |
| Colour | brown and silver |
| Swell | none; ripples a hand high |
| Tide and current | the whole region: it covers and bares every day, and the last hour comes in faster than a walk |
| Weather | soft rain, long light, mirages in high summer |
| Birds and animals | herons, plover by the thousand, eels in the channels |
| Marks and lights | withies in a line, the refuge marker on its hump |
| A thing to do | leave the boat, walk the sea floor, dig, and be back in time |
| A thing to find | the bones of a ship, and a wood that drowned standing |

#### 20. The Rips

*A river with no banks, running the wrong way.*

|  |  |
|---|---|
| Depth at low water | 2 to 68 m, mostly about 34 |
| Bottom | scoured rock, a hole and a sill |
| Colour | grey-green with white lines that stand still |
| Swell | standing waves on the ebb; flat as a plate for twenty minutes at slack |
| Tide and current | the strongest in the world of the game; boats go through at slack or not at all |
| Weather | wind against tide doubles it |
| Birds and animals | gannets, porpoise and big fish feeding in the seam |
| Marks and lights | Gate Island light: red over the race, white over the way in |
| A thing to do | wait in the eddy under Gate Island, then go |
| A thing to find | an old tide mill on South Head, its wheel still wet |

#### 21. The Freshet

*You smell the forest before you see it.*

|  |  |
|---|---|
| Depth at low water | 2 to 51 m, mostly about 10 |
| Bottom | silt over clay, sunk logs |
| Colour | tea brown on one side of a line, green on the other |
| Swell | dies on the bar |
| Tide and current | the river wins at low water, the sea at high |
| Weather | mild, thundery in high summer; skim ice in hard winter |
| Birds and animals | salmon and smelt in their seasons, ospreys |
| Marks and lights | the pilot's hut on stilts, two lamps in line up the river |
| A thing to do | take the pilot, net the run, pull drifting logs for the boom master |
| A thing to find | a raft with a cookhouse on it, coming down with the current |
<!-- end table: waters -->

### 3.4 Cut, or joined to a neighbour

<!-- table: cut -->
| Cut or joined | Why |
|---|---|
| West Water | the slot of the old plan lies on land and water other regions now hold |
| The middle of the bay | empty miles; joined into the Sunkers |
| Governors Island as a region of its own | one small island; it stands inside the Sunkers |
| The Shipping Lanes as a region | a lane is a line of buoys on the chart, not a place to load |
| The deep edge as a region | one side of the Banks |
| The coast behind the home island | nothing to do there that the bay does not do better |
| The sea east of New Scotland | the weather keeps it; it is the world's far wall |
<!-- end table: cut -->
