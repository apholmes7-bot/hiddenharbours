# Port St. Aubin: the plan

**Status: the four questions this plan asked are settled (see the end); it waits to be built.** Art and plan only. No game file reads any of this yet, and nothing here has been run in the game.
The numbers live in `docs/art/rigs/port-st-aubin-1/ground/plan.json`; this page says them in plain words. Every name but PORT ST. AUBIN is a proposal.

![The plan, north up](../art/rigs/port-st-aubin-1/review/01-plan-map.png)

## In one look

The river narrows, the hill turns red, a bell rings, and somebody on the quay calls to you in French.

You have left salt water behind. The swell is gone, the water is brown and it pushes at your bow. You smell cut wood before you see any. Round the point the river opens and the whole town stands there in one row: grey stone, tin roofs that turn up at the eaves, one silver spire.

People here build ships out of the woods behind them and send the rest of the woods away as planks. The walls are old, the people are not: they wear the coast's own caps, jackets and rubber boots, and a pickup stands by the market. It is busy, and it has been looked after.

## Why it is no other port

| | The city | New Scotland | East Point | **Port St. Aubin** |
|---|---|---|---|---|
| Built of | brick | grey granite, hipped | shingle and tar | **grey bedded stone and boards under bright tin** |
| Roofs | flat and gabled | slate hips | plain gables | **steep, bell cast: they turn up at the eaves, two rows of dormers** |
| Tallest thing | chimneys | the crane and the kirk's square tower | the ice tower and the light | **one thin silver spire, and a hull in frame** |
| Water | the harbour's green | deep blue sea loch | the open sea | **tea brown, running one way, no swell at all** |
| Trees | few | birch in the lee | none | **a hill of maple over the roofs, on fire in autumn** |
| What it moves | every trade | cargo | fish | **timber out, salt in, and ships it built itself** |
| In deep winter | open | open | open | **frozen: a road runs over the river** |

It is not a stage set of old Europe either. There is no castle, no cloister, no half timber and nobody in costume. People dress as they do in the towns next door, the bread goes round in a van, and bicycles lean on the wall. No year is claimed. The houses are the ones this kind of river has: thick walls whitewashed or bare, galleries to sit on, a summer kitchen, wood stacked to the sills.

## Where it lies

**The rectangle, in the shared frame's metres: x -4020 to -3060, y -160 to 400.** That is 960 x 560 m with its middle at (-3540, 120). The region's own metres have (0, 0) in the middle, so shared = own + (-3540, 120). 52 percent is water at mean tide, 45 at the lowest and 56 at the highest.

It is the place the world chart of 25 December gives it, 4,460 m from the home wharf. By the chart's own speeds that is 24 to 37 minutes under way, by boat. It is a voyage you plan.

| Door | Line | Leads to | State |
|---|---|---|---|
| East | x = -3060, from y -160 to y 260 | Timber Bay | open: 420 m of shared line, nearly all of it river |
| East, above that | x = -3060, from y 260 to y 400 | nobody yet | land; the woods go on |
| King's road, west | (-4020, 232), 4.6 m wide | the road on up the river | shut: a rail fence across it |
| Wood road, north | (-3716, 400), 2.8 m | the wood camps over the hill | shut: a felled log and a stack of cordwood |
| South shore road, west | (-4020, -142), 3 m | the far shore's own road, up the river | shut: a rail fence across it |
| South shore road, south | (-3310, -160), 3 m | **Kingsbridge**, when it stands | shut until then: a rail fence across it |

**The city to the south.** Kingsbridge, a city of grain and railways, is planned down the coast on the west side of Timber Bay; its north edge would lie along our south edge. A road between the two makes sense, and it is there already: the far shore's own road leaves our south edge at (-3310, -160), 250 m west of the corner where the three regions meet, on level ground at +3.6. It stays what it is, a narrow earth road for carts and people on foot. From it you cross to the town as the farmers do: on the scow while the river is open, over the ice in deep winter, and not at all in the eleven days when the ice is grey and goes out. So there will be a way here by land, but the good way in is still by water.

**No railway comes in.** Planks leave this town by ship because there is no other way out, and that is why the quay, the gang and the coasters are here. The rails end on the Kingsbridge side. If the city wants our timber, it goes down the river, or by sleigh in the deep of winter.

One thing for whoever draws Kingsbridge: from the road east to the corner, some 245 m, our edge is a beach that the highest tides cover. The heights along the whole edge are in `ground/seams.json`.

The rectangle covers no neighbour. **Timber Bay is not drawn yet**; it is to be built together with this town, as simply as possible. The bed along the door takes the mean of the two rows of soundings the chart planned, one on each side of the line, so whoever draws Timber Bay meets us half way (`ground/seams.json`).

## The way in

1. **Timber Bay.** Two lamps in line, a green sea on one side of a line and a brown one on the other.
2. **The lower boom.** Logs chained end to end on the south side turn the drift timber out of the channel. Even so, keep a watch: a loose log is the danger here, not a rock.
3. **The point.** Grey rock, a white house on it with a lamp in its top, **PILOTES** on the board. A man on the float calls to you through a trumpet, in French, then in English. Two marks: a red nun on the foot of the point to starboard, a green can to port.
4. **The bend.** The river turns north west and gives your engine back to you off the rock. For a hundred metres you see only woods.
5. **It opens.** First the yard, with a ship standing in it like the ribs of a whale. Then the quay. Then the spire. A white board with a lamp stands on the wall under the church, and a second lamp hangs in the belfry above it. Keep the two in one line and you are in deep water from the bend to the quay.

**The current** runs east, toward the sea, all day. The tide holds it back or helps it: 1.1 metres a second against you in the channel on the ebb, half that at slack, almost nothing on the flood. Near the banks it is half as strong. So a rowing boat waits for the flood, or creeps up along the reeds; a small engine feels it; the packet pushes through it whenever her hours say. That is the whole lesson of the place: *come up with the tide, go home with the river.* It is taught gently: on your first two visits the river runs at half these speeds, and from the third on as written.

**The pilots** are for ships. A small boat needs none and is greeted all the same. For a deep ship, take one.

| Mark | Where (own metres) | Pass it | Shows (proposed) |
|---|---|---|---|
| The pilots' lamp | (302, 13) | | steady white; a red one under it when no pilot is to be had |
| Red nun | (306, -44) | to starboard | no light |
| Green can, the lower boom | (256, -92) | to port | no light |
| Green can, the slack side | (96, -26) | to port | no light |
| Leading board and lamp, the lower | (-102, 39) | in line with the upper | steady white |
| The upper: a lamp in the belfry | (-110, 41) | | steady white |

"To port" is on your left hand coming in, "to starboard" on your right.

## Depth, berths, and the biggest boat

The channel is scoured to 8.2 m under mean water, 52 m wide, from the door to the quay and past it. **At the lowest tide it still carries 5.8 m.**

| Berth | Longest | Deepest | Water at the lowest tide | Gear |
|---|---|---|---|---|
| **First berth: cargo boats on their rounds** | **68 m** | **5.0 m** | 5.6 m | **the stone crane, 5 tonnes at 9 m reach**, over a ship's fore deck; her holds with her own boom; bollards every 8 m; hand trucks |
| Second berth: island coasters, fuel | 42 m | 3.2 m | 5.4 m | a pole derrick, 1.5 tonnes; **a fuel tank with a hand pump**; planks and rollers |
| Timber berth: wooden coasters, two abreast | 36 m | 2.9 m | 5.4 m | skids from the stacks to the lip, rollers, tongs: loaded by hand |
| **Your own**, under the church | 14.6 m | 1.45 m | 5.8 m | iron rings, a ladder, steps |
| The float beside it: dories, skiffs | 10 m | 0.9 m | 4.5 m | cleats |
| The foundry's landing | 24 m | 1.8 m | 2.4 m; 1.9 m on the way in | a hand crane, 1 tonne |
| The pilots' float | 11 m | 1.3 m | 3.2 m | cleats |

**So the cargo boats' round can call here on any tide.** The coastal packet, 60 m and 5.0 m deep, floats at the first berth with 0.6 m under her at the very lowest. She lies there from six until noon on every working day the river is open. She turns off the quay: 170 m of river are clear between the wall and the upper boom. Nothing longer than 68 m should be sent, and no great ship.

**To lie and wait** there is an anchorage in mid river at (20, -84), silt and good holding, 92 m across, with at least 4.8 m of water at the lowest tide: for ships up to 60 m long and 4.3 m deep.

From noon, and all Sunday, the first berth is free for your own cargo boat. On a working day the harbour master then calls the crane's two hands back for the afternoon. Bow to the west, against the river, like everybody.

## The town, from the water up

![The town and the quay](../art/rigs/port-st-aubin-1/review/02-plan-town.png)

- **The long quay**, 201 m of grey blocks facing south, 1.2 m above the highest tide. From the west: the crane and a scale, sacks of salt, casks of syrup and the harbour office, all along the first berth; then the second berth; then the timber: squared logs and stacks of pale deals, which are sawn planks, open to the wind, and the two warehouses behind them.
- **The church point** stands out into the river west of it: the church, its yard, the priest's house, and under its wall your berth. On the screen you see the spire from the crane at the west end of the quay and from the lower street as far as the smith's. Further east it is out of the picture, and only the bell is left.
- **The market square** opens at the crane's back: grey setts, which are squared paving stones, with one flagged way across, a pump, the market hall on posts of stone, a stair up.
- **The lower street** runs behind the quay on grey setts: inn, sail loft, smith, hall, bakery (BOULANGERIE), general store (MAGASIN GÉNÉRAL), post office (POSTE), shoemaker, three houses, one of them tall. The bakery's van, the post's van, a few bicycles.
- **The great stair**, 5 m wide, and two narrow ones climb the terrace wall. So does the hill street, for carts.
- **The upper street**: seventeen fronts in a row, among them the town hall, cheese, wool, notary, doctor and cooper. White, bare stone, yellow, blue, red, and one half in ivy.
- **Up the hill lane**: four houses, the school. Then the maples start.
- **The brook** comes down on the west side, held back in a mill pond, and turns the wool mill's wheel. The foundry stands at its mouth and casts stoves.
- **The yard** is east of the quay: a big shed, the mould loft, a forge, a steam box, a sawpit under its own roof, planks drying, and in the middle of it the ship.
- **The long farms** lie to the west, five of them, each a strip some forty metres wide from the woods to the water, house and barn at the road, an outdoor oven that five families share.
- **The sugar bush** is up behind, with its cabin and its wood road.
- **The far shore** is low and quiet: reeds, two farms, the landing, the boom master's hut, the big log boom with the winter's cut in it. A scow on a rope takes you over.

63 buildings in all, 45 of them in the town, on the brook and at the yard. The quay is the busy corner. The far shore and the shore path under the farms are the quiet ones.

**The ground, in heights:** quay +3.4, lower street +4.0, upper street +10, the school +13.6, the sugar cabin +16.4, the seat on the hill +17.6. The terrace wall between the two streets is six metres high.

## The yard

The largest boat yard of the far ports. It builds in wood, up to thirty metres, and it is always building one.

She lies along the river, bow to the east, and will go in sideways, as ships do where a river is narrow. Her keel is on blocks: the stem, sternpost and every frame up, the first strakes of plank on, daylight through the rest. Staging round her, shores under her, a carpet of shavings. When a plank is wanted it cooks in the steam box, then three men run it across the yard before it stiffens.

**Launch day** comes once a season while the river is open, on that season's biggest tide. The work stops, the forges are cold, the town comes down with its benches, the flags go up, the wedges are driven, and she goes. The next morning a new keel lies on the blocks. (The pictures hold the hull in frame, the empty ways and the flags. The sliding ship itself is not drawn; see the intake.)

## A day

| Hour | What you see and hear |
|---|---|
| 02:00 | One window lit in the whole lower street: the baker has the oven going |
| 05:00 | Bread. The street lamps are still on, the van is loading before the bakery, somebody cycles to work, the first woman is already at the door |
| 06:00 | The church bell, three times three. The bread girl's two notes along the quay. The packet is in: steam on her winch. Her pilot is rowed home by eight |
| 07:00 | The mill's whistle, one long breath. Mallets in the yard, the crane's pawl, and by nine some sixty people out of doors |
| On the tide | The timber gang works from two and a half hours before high water to two and a half after, so its hours move from day to day; never before six in the morning or after seven in the evening. Between times they sit on the stacks |
| 12:00 | Whistle, bell, silence. The packet goes down with the river. Then a ball on the setts |
| 13:00 to 18:00 | The second half. Two old men who built ships watch how it is done now |
| 18:00 | Whistle. The mill stops and the forges go dark; the last vans are home by half past six |
| 19:00 | A fiddle before the inn |
| 21:30 | Lamps on the streets, a watchman with a lantern on the quay |
| 22:30 | House by house the windows go dark; the inn an hour later. The doctor's red lamp burns all night |

**Market day** is Saturday, from half past seven until half past one: eight stalls, some eighty people, a farm's pickup full of crates. Cheese, syrup, wool, bread, apples, potatoes, ironware, and smelt and eel. (The game's own market day is Friday; one day later, nobody has to choose. That is settled.) **Sunday** both bells swing over the whole river, the church lets out at eleven, and nobody works but those the river and the beasts need: the harbour master, the ferryman, the boom master, the pilots, the innkeeper, the doctor, the watchman, and whoever has hens or cows; in winter the snow shovellers, and in March the sugar cabin, since sap does not wait. Every forge and oven is cold. **In a storm** the quay is bare. By day three people are out of doors in the whole town: one runs, one waits under the eaves, and the pilot keeps his glass. The baker still opens his half door twice, and lamps burn at noon.

# What a player does here

**Come in.** You sell on the coast first and hear of it there: somebody wants salt cod where the river is brown. You come up on the flood, dodge a log or tow it to the boom master for a coin, answer the man on the float, and tie up under the church. The harbour master gives you a berth and tells you when to go.

**Buy and sell.** *They want:* salt cod, barrel herring, salt, coal, rope, sugar, tea. *They sell:* squared timber and deals, maple syrup and sugar, cheese, iron stoves, wool cloth, and small wooden ships. A smaller boat takes syrup, cheese and wool home. Timber needs a real hold, and the gang will load you only on the tide. Salt up, deals down is the first cargo round that pays both ways. *(What it pays is the owner's to set. There are no prices here.)*

**Have a ship built.** At first the yard only repairs: it hauls out, planks and caulks what you already own, up to 16 m, and the hull in frame is somebody else's. Later, as a step of its own, it builds for you: the river's own small wooden coaster, 18 m. You talk to the yard master, bring part of the timber yourself if you like, and order her. Her keel is laid the morning after the next launch, and she goes down the ways at the launch after that, a season later, or in spring if she was laid down in the Turn. Each time you come up the river she is further on: keel, frames, planks, deck. On the day, you are there. This is the only port where you watch a boat become one.

**Lend a hand.** Roll casks with the dockers. Row a letter over to the far shore. Hold the other end of a two metre saw. Drive a load of cordwood. Empty sap pails, all of them. Carry the bread round when the girl is ill, and learn every door in the town. Later you pay somebody to do these things, and you will know what the work is worth.

**Learn a little French.** People speak French to each other and to you first. They mean it kindly. A greeting answered in French is the first friendship here, and the signs teach you the words.

**Find, and photograph.**
- the hull from the head of the ways, daylight between her ribs
- the seat on the hill above the town, in the second week of the Turn
- the mill wheel with ice on it
- a heron in the reeds below the point
- the oven at two in the morning, seen through the only lit window
- the old cross by the king's road; whoever passes leaves fresh flowers
- the laid-up coaster in the ice, roofed over with boards, her stovepipe warm
- in the breakup, the river itself, going by in pieces

**A reason in each season.** Days are the game's, 28 to a season.

| | |
|---|---|
| **Early Spring** | Days 1 to 6: still white, the pans boil in the sugar cabin and there is syrup poured on snow. **Day 7: the ice goes out**, one day and one night of it. The river runs half as hard again until day 16. Days 8 to 14 the booms are opened, and the first ship up is met by the whole town |
| **High Summer** | Long evenings with a fiddle, hay in the strips, the yard at full noise, timber on every tide |
| **The Turn** | The hill goes red from the second week. The best timber, the new cheese, stoves wanted everywhere on the coast before winter. This is the season to see it first |
| **Hard Winter** | To day 9 the last ships leave. **Days 10 to 24 the river is ice**: a road marked with little spruces, sleighs with bells, smelt through a hole, skating on the mill pond. From day 25 the ice is grey and nobody walks on it, and up on the hill the sap has started |

**In deep winter you can still come.** Ice begins at the point; the tide keeps it open below. The pilots saw a lead, an open lane of water, to their float and lay their own boat up for the winter: you tie up in her place, with a boat of up to 11 m that draws no more than 1.3, and walk round the point by the lane. The marked road over the ice is further in: it runs from the quay's ramp to the south landing. No boat is ever lost to it: everybody is told a week ahead. A boat up to 16 m that stays is hauled up on the yard's slip; a bigger one lies in the ice at the quay, boarded over, and is yours again when it goes. *(The West River says nobody walks on its ice. This river is the exception, and on purpose: the road is marked, tested and nearly half a metre thick, and safe on the road and the ice round it. St Peters' lagoon freezes in the game first, and this river after it, by the same code.)*

**What it asks of you.** To read a river: when to push, when to wait, which side to creep up. To leave before you are frozen in.

**Which pillars it serves.** P1: a current you plan around, ice that opens and closes a road. P2: the yard, the first real cargo, a ship of your own from the keel up. P3: four hundred people with a day of their own, in their own language. P4: load it by hand, then pay the gang. P5: a hard current and a drifting log outside; bread, a stove and a lit window inside.

---

## With care: whose river it is

A river like this has been home to First Nations for thousands of years. **Nothing here shows or names a community, their clothing, their boats or their customs, and nothing was invented to fill that gap.** An empty place in the drawing is better than a wrong one, but it is still an empty place, and it should be said that it is.

Before a name is settled or a line of story written, ask **a reader from a nation of such a river**. What to ask:

1. **The river's name.** It has none here, on purpose. Should it carry one, whose is it to give, and in which language?
2. **The river mouth and the fishery.** Smelt through the ice, salmon and their season in Timber Bay: how may that be shown, and who should be seen doing it?
3. **The woods and the timber.** The town lives by cutting a forest. What would an honest telling say about whose forest?
4. **Maple sugar.** Who should tell where it comes from, and should the sugar cabin say anything about it?
5. **The winter road.** Who travels on the ice, and by what right and custom?
6. **Who lives here now.** Should somebody of that nation live and work in this town, and who would write that person?
7. **The empty place itself.** Is leaving it empty the right thing to ship, or should the region wait?

A second reader, a French speaker from such a river, for the greetings and the signs. Everything French in the pictures is a plain trade word.

## Names, all of them proposals

Only PORT ST. AUBIN is settled. None of these is on a sign or in a picture; in the lists the things are called by plain descriptions so that you can change them freely. The kind is the traditional one for such a river: a saint, a trade, or what the place looks like.

| Thing | Called here | A name to consider |
|---|---|---|
| The river | the river | none, until a reader has answered question 1 |
| The point at the bend | the point | Pointe aux Pilotes |
| The church and its point | the church, the church point | Saint-Aubin; Pointe de l'Église |
| The quay | the long quay | Quai du Bois |
| The two streets | lower, upper | Rue d'en Bas, Rue d'en Haut |
| The great stair | the great stair | Grand Escalier |
| The brook | the brook | Ruisseau du Moulin |
| The hill of maples | the hill | La Côte Rouge |
| The sugar bush | the sugar bush | L'Érablière |
| The road along the farms | the king's road | Chemin du Roi |

Several of these are common names on such rivers and are meant to be. Whether a real parish of this name lies on a real river could not be checked from here; look before a sign is painted.

## Settled

The four questions this page asked were answered on 25 December, each as recommended.

1. **The river freezes, with a marked road over it**, days 10 to 24 of Hard Winter, after St Peters' lagoon and with the same code. A road over a river is what no other port has.
2. **A boat of your own comes from this yard**: the river's own 18 m wooden coaster, one season on the blocks, from one launch day to the next (over the winter, if she was laid down in the Turn). In the first version the yard only repairs, and the hull in frame is somebody else's. What an order has to save is a separate step, for later.
3. **The current matters from the first visit, but softly**: half speeds until the third.
4. **Timber Bay is built with the town**, as simply as possible. This town touches no region the game has today, so without the bay nobody can get here; and the bay's brown line, its drifting logs and the two lamps are half of the arrival.

Market day stays Saturday.

**Smaller things, taken as recommended:** the lamps show as in the table of marks, all steady, red only when no pilot is to be had. The far shore's road is the road to Kingsbridge, and no railway comes in. A French speaker reads the greetings and the signs before they are used.

**Still open:** the seven questions for a reader from a nation of such a river. Until they are answered the river has no name, and no line of story is written about whose it is.
