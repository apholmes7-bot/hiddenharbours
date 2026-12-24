# Finnigan’s Landing · exterior studies

![The whole region by day](proofs/region/whole-day.png)

[Region design, berth dimensions and piece budget](../../../design/main-port-city.md)

## The whole region

The joined waterfront now stands in its own country: the first chart’s neck of land between the North and East Rivers, with the West River across from it. The region is 1,280 × 720 m, in the game’s own view at 32 px to the metre. At full size that is 40,960 × 23,040 px. It is shown whole at one tenth, and cut at full size into 17 mini regions: the waterfront’s eight and nine more. [The region chart shows the cuts](proofs/region.png).

| Mini region | Size | By day | At dusk |
|---|---|---|---|
| Whole region, at one tenth | 1,280 × 720 m | [picture](proofs/region/whole-day.png) | [picture](proofs/region/whole-dusk.png) |
| 9 · North River bridge | 136 × 92 m, 4352 × 2944 px | [1×](proofs/region/9-north-bridge-day.png) | [1×](proofs/region/9-north-bridge-dusk.png) |
| 10 · West River | 136 × 100 m, 4352 × 3200 px | [1×](proofs/region/10-west-river-day.png) | [1×](proofs/region/10-west-river-dusk.png) |
| 11 · River shore | 76 × 136 m, 2432 × 4352 px | [1×](proofs/region/11-river-shore-day.png) | [1×](proofs/region/11-river-shore-dusk.png) |
| 12 · Old streets | 136 × 92 m, 4352 × 2944 px | [1×](proofs/region/12-old-streets-day.png) | [1×](proofs/region/12-old-streets-dusk.png) |
| 13 · Freight yards | 184 × 92 m, 5888 × 2944 px | [1×](proofs/region/13-freight-yards-day.png) | [1×](proofs/region/13-freight-yards-dusk.png) |
| 14 · East River bridge | 160 × 92 m, 5120 × 2944 px | [1×](proofs/region/14-east-bridge-day.png) | [1×](proofs/region/14-east-bridge-dusk.png) |
| 15 · Far bank | 116 × 92 m, 3712 × 2944 px | [1×](proofs/region/15-far-bank-day.png) | [1×](proofs/region/15-far-bank-dusk.png) |
| 16 · Rocky Point | 144 × 100 m, 4608 × 3200 px | [1×](proofs/region/16-rocky-point-day.png) | [1×](proofs/region/16-rocky-point-dusk.png) |
| 17 · Racetrack | 136 × 92 m, 4352 × 2944 px | [1×](proofs/region/17-racetrack-day.png) | [1×](proofs/region/17-racetrack-dusk.png) |

| Mini region | Buildings | Boats | Vehicles | Villager cells | Trees |
|---|---:|---:|---:|---:|---:|
| Waterfront | 111 | 162 | 135 | 297 | 533 |
| 9 · North River bridge | 0 | 8 | 5 | 6 | 29 |
| 10 · West River | 0 | 7 | 0 | 4 | 6 |
| 11 · River shore | 2 | 6 | 0 | 5 | 113 |
| 12 · Old streets | 15 | 0 | 10 | 27 | 58 |
| 13 · Freight yards | 3 | 0 | 10 | 11 | 29 |
| 14 · East River bridge | 0 | 12 | 4 | 12 | 9 |
| 15 · Far bank | 7 | 0 | 9 | 6 | 58 |
| 16 · Rocky Point | 0 | 5 | 3 | 9 | 65 |
| 17 · Racetrack | 0 | 0 | 10 | 27 | 19 |
| The rest | 24 | 74 | 39 | 63 | 4,455 |
| **All** | **162** | **274** | **225** | **467** | **5,374** |

“Waterfront” is the eight regions in the next section. “The rest” is the country between the cuts, shown in the whole picture only.

### How it is drawn

- **One plan.** `scene/plan-region.cjs` takes the waterfront’s plan as it is, in the waterfront’s own metres, and adds the rivers, roads, fields and links around it. `scene/regionLand.cjs` holds the shape of the land and the river beds. `scene/regionLife.cjs` places everything that stands or floats.
- **The land is one line.** The shore, the channels, the marsh and the banks come from the same few curves, so the chart, the ground and the placing agree.
- **Ground in squares.** Open country is drawn in 219 squares of 64 m. Shores and roads go through the full ground, road and tide kits. Plain field and deep water repeat one lit tile, which is what makes a map this size possible.
- **Bridges a lobster boat can pass.** `scene/regionBridge.cjs` draws the deck level and then steps its columns up by a set rule, so rails, posts and lamps stay upright. The rule is in `scene/regionLand.cjs`. People and cars take their height from it. The middle span is 24 m between piers and leaves 5.9 m of clear height at the highest spring tide. The 12 m lobster boat needs 5.85 m with her aerials up.
- **Banks only where the camera sees them.** The view is from the south, so red and earth banks show their faces on shores that face south. Shores that face north show their turf edge.

### Where the new pieces come from

| In the region | Rig and pass | Changed here |
|---|---|---|
| Two road bridges | `nmc-set-pieces-kit` route bridge, the town bridge’s own parts | One design used twice. Turned east–west, raised over the channel, 168 m with its ramps, on six piers. Walks widened to meet the street, channel lamps on the south side |
| Painted rows, school, clinic, brick terrace, flats | The town builder, as on the waterfront | New colours and fronts, SCHOOL and CLINIC boards |
| Nine old-street houses | `north-creek` creek house | New shapes and colours from its own options |
| Walk-up and terrace | `nmc-missing-buildings-kit` | Nothing |
| Seven more houses, two cottages, village store, hall, farmhouse, barn | Cumberland’s village, houses and resort kits | Nothing but the board on the hall |
| Three shore houses and the house by the brook | `rice-point-kit` | Nothing |
| Service station, truck shop, truck dealer, gym | `nmc-outskirts-1` | Boards lettered; another village’s name taken off |
| Timber store, sheds and racks | `plaza-stores`, `nmc-main-street-plaza-kit` | One small repair to the store’s shade |
| Lighthouse, oil house | `lighthouse-rig-kit-v2`, the coast tower | Its own clapboard and band options |
| Golf links, farm gear, fences, crops | `cmb-course-kit`, `cmb-yard-kit`, `island-yard-kit`, `yard-landscaping-kit` | Bunkers and hay stands arranged from the kits’ own grass and sand |
| Shore plants, land plants, trees, rocks, banks | `plants-shore-6`, `plants-land-6`, tree rig 7, coast 11 | Nothing |
| Oyster skiffs, lease scow, mussel boat, canoes, herons | Each from its newest standalone rig | Nothing |
| Fields, marsh, mud, bars and rivers | Ground pass 10 and terrain pass 9 with its tide | Nothing |

New drawing, and why nothing older could be extended: a **racetrack** with its rail, stand and judges’ box, a disused **siding** with two box cars and a tank car, and the **battery, shelter and fishing stand** in Battery Wood. No kit has them. All are built from the town builder’s own boxes, boards and shingles.

### Texture cost of the region

RGBA32, one facing, each cell once. The tile column counts each different 8 px tile once. It is a count, not a tested rebuild. Light is one channel, in the 32 px tiles that hold any.

| Group | Cells | Whole pictures, MiB | Different 8 px tiles, MiB | Light, MiB |
|---|---:|---:|---:|---:|
| Buildings of the port’s own | 22 | 11.74 | 4.56 | 0.26 |
| Bridges | 2 | 19.76 | 0.99 | 0.07 |
| Racetrack | 34 | 1.46 | 0.52 | 0.00 |
| Rail siding | 7 | 1.16 | 0.61 | 0.00 |
| Pieces from other kits | 142 | 28.45 | 10.09 | 0.59 |

The port’s own new art comes to 7.0 MiB, which brings the city to 34.1 of its 38. The last row is art other towns already use. It is not new, but this region must load it too.

### What changed on the waterfront

- **Trees cast shade.** The ground’s half-shade copy came out the same as full sun, so no tree threw a shadow in the last pictures. Leaf shade is now laid at the ground kit’s own strength, 55 parts in 100 of full shade. All eight day pictures are redrawn for this.
- **Streets run on.** The lanes that stopped at the waterfront’s top edge now come down from the old streets.
- **One track under the four cranes.** Each stood on its own short piece of rail. One crane and a stack of boxes moved up to 2.4 m to meet it.
- **A house out of the road.** The navy row house stood in the line of Cooper Street, now that the street runs through. It moved to the back row by the marinas. The first scene’s lean shed is left out, since it stood out on the back lane. It was never one of the 162.
- **Paths to walk.** A river walk follows the North River from Main Street, through Battery Wood, to Route 91. Short paths lead to the small bay, the playing field and the lighthouse door.
- **Trailers with their trucks.** Three that stood alone on the shore road are trucks now.
- **Lines ashore.** Five more boats at the Fish Quay are tied up. The bows of three boats were open in the pictures and are closed, and the green buoys no longer rust orange.
- **Small moves after a second look.** The Customs House stands 2.8 m further east, clear of the chart shop it cut into. The mole road opens on to the terminal yard, where a kerb had closed it. The power poles along the Long Quay stand between shop fronts, not before doors and signs.
- **A forklift off the brick.** The one by the boat shed stood with its forks on the promenade’s brick. It stands 1.2 m further back.
- Every other building and berth is where it was.

### What still reads wrong in the region

- The rail shed, the barns and some of the garages have no lit window at dusk.
- The service station, the truck dealer and the sheds light up cool green-white at dusk, from their own kits, beside the town’s warm windows.
- Two old-street houses keep a faint, thin orange line along the roof ridge at dusk.
- The bridges’ brick walks read a little like planks, as they do on the town bridge they come from. Paving changes in a hard line at each bridge end, and where the highway turns into Boatyard Hill.
- The clay of the racetrack repeats every 16 m.
- The golf bunkers are regular ovals. People on docks cast no shade on the boards.
- The stairs on the bunker tanks read as loose planks, and their handrails go orange at dusk.
- The wet band on the beaches ends in a hard upright edge in a few places. That is the shore kit’s, and is written down for a later job.
- The river flats dry at low water, so only small open boats lie on them. Keel boats are moored in the deeper water at the mouths.

Every mini region was looked at whole and at native size, by day and at dusk, and doubtful places at four times. A second look went over them again after the first round of mends. All 15 cuts between mini regions were drawn a second time in one go, by day and at dusk, and differ by no pixel. No fixed light in the region is brighter than the Exchange clock. The plan was checked by script for buildings that overlap, vehicles off the road, on its left side or on brick, people in water, moorings in the marked channels, and boats too tall for the bridge above them.

### Rebuild the region

```sh
scene/build.sh /tmp/landing region
for w in region region-joins port; do python3 scene/sheets.py /tmp/landing/out proofs $w; done
node scene/checks.cjs /tmp/landing/cells          # traffic on the right, nothing on brick
python3 chart.py && python3 scene/harbour_chart.py proofs
```

The ground took about 80 minutes here on four processes, and the pictures about 5 minutes more. The bank needs the palette pictures from LFS named under the waterfront’s own steps.

## The joined waterfront

![The whole waterfront by day](proofs/waterfront/whole-day.png)

The first key scene and the four harbour scenes are one waterfront, 741 × 264 m, in the game’s own view at 32 px to the metre. At full size that is 23,712 × 8,448 px, so it is cut into eight mini regions. [The plan shows the cuts](proofs/harbour-plan.png) and [the region chart shows where it lies](proofs/region.png).

| Mini region | Size | By day | At dusk |
|---|---|---|---|
| Whole waterfront, at one sixth | 741 × 264 m | [picture](proofs/waterfront/whole-day.png) | [picture](proofs/waterfront/whole-dusk.png) |
| 1 · Battery Wood | 64 × 136 m, 2048 × 4352 px | [1×](proofs/waterfront/1-battery-wood-day.png) | [1×](proofs/waterfront/1-battery-wood-dusk.png) |
| 2 · The marinas | 204 × 136 m, 6528 × 4352 px | [1×](proofs/waterfront/2-marinas-day.png) | [1×](proofs/waterfront/2-marinas-dusk.png) |
| 3 · The Landing, the first key scene | 143 × 136 m, 4576 × 4352 px | [1×](proofs/waterfront/3-landing-day.png) | [1×](proofs/waterfront/3-landing-dusk.png) |
| 4 · The Fish Quay | 101 × 136 m, 3232 × 4352 px | [1×](proofs/waterfront/4-fish-quay-day.png) | [1×](proofs/waterfront/4-fish-quay-dusk.png) |
| 5 · The Long Quay | 229 × 136 m, 7328 × 4352 px | [1×](proofs/waterfront/5-long-quay-day.png) | [1×](proofs/waterfront/5-long-quay-dusk.png) |
| 6 · The Passenger Mole | 240 × 128 m, 7680 × 4096 px | [1×](proofs/waterfront/6-passenger-mole-day.png) | [1×](proofs/waterfront/6-passenger-mole-dusk.png) |
| 7 · The Fairway | 200 × 128 m, 6400 × 4096 px | [1×](proofs/waterfront/7-fairway-day.png) | [1×](proofs/waterfront/7-fairway-dusk.png) |
| 8 · The Turning Basin | 301 × 128 m, 9632 × 4096 px | [1×](proofs/waterfront/8-turning-basin-day.png) | [1×](proofs/waterfront/8-turning-basin-dusk.png) |

A window over each join at exact 4×: wood to marinas ([day](proofs/waterfront/join-wood-to-marinas-day-4x.png), [dusk](proofs/waterfront/join-wood-to-marinas-dusk-4x.png)), marinas to the Landing ([day](proofs/waterfront/join-marinas-to-landing-day-4x.png), [dusk](proofs/waterfront/join-marinas-to-landing-dusk-4x.png)), the Landing to the Fish Quay ([day](proofs/waterfront/join-landing-to-fish-quay-day-4x.png), [dusk](proofs/waterfront/join-landing-to-fish-quay-dusk-4x.png)), Fish Quay to Long Quay ([day](proofs/waterfront/join-fish-quay-to-long-quay-day-4x.png), [dusk](proofs/waterfront/join-fish-quay-to-long-quay-dusk-4x.png)).

| Mini region | Buildings | Boats and ships | Vehicles | Villager cells | Trees |
|---|---:|---:|---:|---:|---:|
| 1 · Battery Wood | 0 | 4 | 3 | 12 | 253 |
| 2 · The marinas | 33 | 42 | 20 | 107 | 80 |
| 3 · The Landing | 30 | 21 | 23 | 61 | 33 |
| 4 · The Fish Quay | 17 | 22 | 19 | 31 | 3 |
| 5 · The Long Quay | 25 | 18 | 53 | 33 | 6 |
| 6 · The Passenger Mole | 6 | 32 | 17 | 53 | 158 |
| 7 · The Fairway | 0 | 14 | 0 | 0 | 0 |
| 8 · The Turning Basin | 0 | 9 | 0 | 0 | 0 |
| **All** | **111** | **162** | **135** | **297** | **533** |

### How the scenes were joined

- **One road, one quay.** The shore road, the lane behind it, the promenade and the quay edge each run through in one line. The marinas’ street moved 24 m to meet it. Water Street now turns up to the shore road at the marinas’ last shop. The working yard is one surface from the freight shed to the last bonded store.
- **The quay steps out once**, by 14 m, where the Fish Quay ends and the 8 m water begins.
- **Battery Wood** is new. The headland road and the boardwalk run through it to the mole, with a red bank down to the cove.
- **Third row.** Some street buildings moved back to a third row, as the first scene has. Gardens, a net ground and a trailer yard fill the ground between. One shop was dropped where the marinas meet the Landing. No building was added.
- **No shop front twice on one screen.** Five were changed for this. The navy row house still repeats 44 m apart, and the ochre one 55 m.
- **Channel marks.** Green cans to port and red nuns to starboard, coming in.

### Newer kits taken up

The joined waterfront uses the newest rig of each kind on main: people from character rig 13, trees from tree rig 7, ground from ground pass 10, land plants from rig 6, the bank and rocks from coast 11, and the marks from the buoy kit. None of those kits was changed. The older single pictures further down still show character rig 12 and the older trees.

### What still reads wrong in the joined waterfront

- **Dark at dusk.** The freight, bonded and customs sheds, the tank yard, the sea baths and the small open boats have few lights or none of their own.
- **Repeats.** Yacht designs repeat along the mole. Two cold stores stand 88 m apart on the Long Quay.
- **Plain roofs.** The large flat roofs are bare grey from this height.
- **The cove bank faces east**, away from the view, so it shows only as a thin stepped red line.
- **Still water.** The sheltered water is flat and plain. The open water has a light chop. Moving water is the engine’s job.
- **Cuts through things.** A few boats and shop fronts cross a cut. Both halves match, but the mini regions would need to share them.
- **A strip of grass** shows between the freight shed and the fish yard.

Every mini region was looked at whole, reduced, by day and at dusk, and in parts at 1×. All 16 cut strips differ from the mini regions by no pixel. Not every part was viewed at 1×.

### Rebuild the joined waterfront

```sh
scene/build.sh /tmp/landing port
for w in port joins; do python3 scene/sheets.py /tmp/landing/out proofs $w; done
python3 chart.py && python3 scene/harbour_chart.py proofs
```

`plan-port.cjs` takes the five scene plans, moves them into place and adds what lies between. The ground and sea are drawn in 41 blocks, which took about 25 minutes here on four processes. `compose.py` lays any window of the plan, so a mini region can be recut without redrawing the ground. The `joins` step draws a strip across every cut in one go and compares it with the mini regions on both sides. The bank needs two palette pictures from LFS: `git lfs pull --include "Assets/_Project/Art/Terrain/CliffPx/CliffPx_palette*.png"`.

## The key scene

One picture, 143 × 84 m, in the game’s own view: 4576 × 2688 px, a little over two screens wide at 1920 px. It runs west to east from Spindle Row to the freight apron and south to north from the harbour to the third row of roofs. The same placements are lit at 14.00 and at 20.45. A smaller block came first, to prove the view and the scale beside two Nine Mile Creek buildings.

| Plate | Native | Exact 4× |
|---|---|---|
| Key scene, 14.00 | [1×](proofs/key-scene-day.png) | [4×](proofs/key-scene-day-4x.png) |
| Key scene, 20.45 | [1×](proofs/key-scene-dusk.png) | [4×](proofs/key-scene-dusk-4x.png) |
| Key scene, 20.45, a ring at every lamp’s own pixel | [1×](proofs/key-scene-dusk-lamps.png) | |
| Shopping block, 14.00 | [1×](proofs/gate-block-day.png) | [4×](proofs/gate-block-day-4x.png) |
| Shopping block, 20.45 | [1×](proofs/gate-block-dusk.png) | [4×](proofs/gate-block-dusk-4x.png) |
| Shopping block with rulers in metres | [2×](proofs/gate-block-scale.png) | |

### Scale

A metre is 32 px along the ground, both ways, and 24.5 px up a wall. A 1.80 m figure stands 44 px. The shop doors are the street builder’s own 1.24 × 2.33 m leaf, the size of the Nine Mile Creek chandlery’s door. Hotel doors are 2.85 m, Exchange doors 2.42 m.

| Building | Storeys, ground up, in metres | Cell, px | Colour, MiB |
|---|---|---:|---:|
| Latch & Keg | 4.25, 3.05 | 336 × 400 | 0.51 |
| Kettle Stores | 4.20, 2.70 | 305 × 387 | 0.45 |
| Bolt House | 4.20, 2.85 | 284 × 413 | 0.45 |
| Soundings House | 3.45, 3.45, 3.90, 3.20 | 776 × 731 | 2.16 |
| Tide Exchange | 3.90, 3.90, clock centre 13.40 | 670 × 719 | 1.84 |
| Beacon Chapel | nave 9.50 to the eaves, spires 31.05 | 472 × 858 | 1.54 |
| Freight shed | 5.60 to the eaves | 913 × 457 | 1.59 |
| Quay crane | jib head 20.50 | 591 × 724 | 1.63 |
| Post office | 4.40, 3.20 | 298 × 390 | 0.44 |
| Chandlery | 4.20, 3.00 | 288 × 385 | 0.42 |
| Nets & Twine | 4.20, 3.20 | 300 × 415 | 0.47 |
| Corner grocer | 4.20, 3.20, 3.10 | 365 × 531 | 0.74 |
| Sea Charts, corner shop | 4.20, 3.10, 3.00, 3.00 | 332 × 613 | 0.78 |
| Customs House | 4.40, 3.40, 3.20 | 398 × 538 | 0.82 |
| Rope & Canvas | 3.80, 3.20, 3.10 | 436 × 576 | 0.96 |
| Lamp & Wick | 4.20, 3.10, 3.00 | 202 × 508 | 0.39 |
| Salt & Staves | 3.80, 3.50 | 492 × 420 | 0.79 |
| Library | 4.60, 3.80 | 506 × 511 | 0.99 |
| Brick terrace, four houses | 3.40, 3.10 | 662 × 370 | 0.93 |
| Gable flats | 3.40, 2.90, 2.80 | 252 × 508 | 0.49 |
| Row houses, four | 3.20 and 2.90 to 3.10, one with a third at 2.80 | 184–186 × 354–433 | 1.08 |
| Flats with the fire stair | 3.60, 3.00, 3.00, 3.00 | 362 × 571 | 0.79 |
| Dry goods | 4.20, 3.00 | 270 × 457 | 0.47 |
| Druggist and boots | 4.20, 3.10, 3.00 | 426 × 507 | 0.82 |
| Baker | 4.20, 3.10 | 268 × 398 | 0.41 |
| Harbour Print | 4.20, 3.45 | 302 × 448 | 0.52 |
| Ship stores | 4.20, 3.10, 3.20 | 304 × 464 | 0.54 |
| Shopping block only: wool shop, savings bank, café | 4.20 and 2.90, 2.90; 4.20, 3.30; 4.20, 2.90 | | 1.47 |
| *Nine Mile Creek post office, for comparison* | 4.60 | 288 × 376 | |

Nine Mile Creek’s own two- and three-storey shop blocks run 4.20 to 4.30 m on the ground and 2.90 to 3.50 m above. The port’s shops stay in that range, with Kettle Stores and Bolt House a little lower upstairs.

### Where each piece comes from

| In the scene | Rig and pass | Changed here |
|---|---|---|
| Three front shops | `main-street/nmcMainStreet.js` msBlock, with this kit’s own fronts in `frontages.cjs` | Awning depth on Latch & Keg |
| 25 town buildings, three of them in the shopping block only | The same msBlock, extended in `scene/townExt.cjs` | Wall and roof patterns that repeat every 4 m, side-gable, hip and mansard roofs, dormers, bay windows, a fire stair, a portico, chimney pots, clotheslines, loft doors, corner fronts |
| Hotel, Exchange, chapel, shed, crane | New kinds in `scene/cityLandmarks.js`, added to the town builder `plaza-stores/nmcStores.js` | See the reasons below |
| Post office and chandlery in the shopping block | Nine Mile Creek’s own, from the main street and set-piece kits. They are there for scale. The port has its own of each | Nothing |
| Lean shed | `north-creek/nmcCreekHouses.js` | Nothing |
| Streets, kerbs, crossings, brick, setts, slabs | `road-path-kit-v4`, class `town` | Two slab tones held down so none reads as a lit patch at dusk |
| Grass and sea | `terrain/pass9` and TerrainLight6 | Nothing |
| Quays, bollards, ladders, tyres, quay lamps | `wharf-rig-kit-v2`, concrete and block quays | Nothing |
| Park basin wall and landing steps | `nmc-set-pieces-kit` 1.4.0, river wall and wall stairs | Nothing |
| Floats, fingers, gangway | `nmc-marina-kit` on the wharf rig | Nothing |
| Boats | Side dragger, Cape Islander, lobster boat, harbour tug, sloop, sport skiff, cruiser, yacht tender, dory, punt, each from its newest standalone rig | Nothing |
| Deck barge | `deckBargeIsoRig.js`, landed on main since the last pictures | Nothing |
| 61 villager cells | `character/rig12`, 12.4 | Passers-by use the creator’s own clothing options |
| 23 vehicles | `road-fleet-kit-2`, `trailer-kit-2`, sedan, SUV, van, `modern2500-kit` and forklift kits | Dusk colours are matched, not relit |
| Trees | `treeIsoRig6.js`, pass 6 | Dusk colours are matched, not relit |
| Beds and hedges | `plaza-stores` 1.1, `tavern-street-kit` 1.1.0 | Nothing |
| Bandstand, fountain, benches, cafés, lamps, shelter, kiosk | `plaza-stores` 1.1, set pieces 1.4.0, `iso-rig-pack` | Nothing |
| Market stalls, bunting, string lights | `plaza-stores` awning, counter and goods parts, arranged in `scene/life.cjs` | New arrangement |
| Cargo and fishing gear | `fleet-cargo-kit`, `iso-rig-pack/wharf-decor-iso`, fish plant totes | Nothing |
| Gulls and the cormorant | `seagullIsoRig.js`, `cormorantIsoRig.js` | Nothing |

New pieces, and why nothing older could be extended:

- **Hotel, Exchange, chapel, shed.** The first studies were drawn in the fish plant’s builder, which is why they read as another style. No street rig has a setback hotel, a clock tower, twin spires or a sheet-roofed shed, so they were redrawn as new kinds of the town builder with its own stone, brick, sashes and shingles. Massing and storey heights are the first study’s.
- **Crane.** No crane exists in any kit. It uses the town builder’s timber, sheet and glass.
- **Stalls.** No kit has a market stall. These are shop awnings and shop counters without the shop.
- **Wake.** No boat kit paints one, and the game draws its own. The dashes behind the moving boats are a stand-in for the still picture.

### Texture cost

RGBA32, unpacked, one facing, one frame, each cell once however often it is placed.

| Group | Cells | Placed | Colour, MiB | Glow, MiB |
|---|---:|---:|---:|---:|
| Port buildings and crane | 30 | 32 | 23.03 | 21.44 |
| Lean shed | 1 | 1 | 0.10 | 0.10 |
| Boats, floats, quays | 24 | 35 | 7.58 | 5.09 |
| Vehicles | 23 | 23 | 1.45 | 1.45 |
| Street pieces, market, cargo | 54 | 89 | 1.20 | 0.32 |
| Planting | 15 | 40 | 0.70 | |
| People and birds | 75 | 76 | 0.34 | |

The first row is new to the game and so is 0.35 MiB of stalls and lights. The glow pictures are as large as the colour ones and almost empty. As one-channel masks the new ones, stalls included, take 5.43 MiB. Keeping only the 32 px tiles that hold any light, they take 0.78.

**The row buildings are planned as shared parts.** Their walls and roofs repeat every 4 m, so one swatch serves every building of the same material and roof shape. Windows, doors, chimneys, cornices and shopfronts are kept once and set down wherever they recur. `scene/parts.cjs` takes the 22 row buildings apart this way, puts them together again and compares them with the drawn cells:

| 22 row buildings | Colour, MiB |
|---|---:|
| As whole pictures | 12.85 |
| From 32 swatches and 11,246 parts, tiles of 8 px | 7.63 |
| From 32 swatches and 5,728 parts, tiles of 16 px | 10.15 |

No pixel differs after rebuilding, with either tile size. A repeated building adds no texture. A new design adds only the parts that no other building has, 0.19 MiB on average here and 0.08 to 0.42 across the 22. With shared parts and lit tiles, everything new in the scene comes to about 18.9 MiB, against 28.8 as whole pictures with full-size masks.

The 8 px split places about 26,000 parts for the 22 buildings. The game would have to batch them, and that cost has not been measured. The script counts and checks the parts. It does not export them.

### What still reads wrong

- Large flat roofs are plain grey from this height.
- The shadow under the front shops’ and the Exchange’s eaves has a ragged edge.
- The hotel hides the ground floor of the Customs House, and the clock tower hides the door of Rope & Canvas.
- The deck barge, skiff, cruiser, tenders, dory and punt have no glow picture, so they are dark at dusk.
- Two row houses, the navy and the ochre, stand twice in the third row, about 90 and 100 m apart.
- The landing steps look flat at dusk.
- The far lanes are quieter than the front: 48 of the 61 villager cells stand south of Upper Street.

### What changed after the first review

- **Trees at dusk.** The tree rig was right and this scene was wrong. The rig keeps a tree’s own greens under a dim sky on purpose, because the game lays its day and night colour over the whole picture afterwards. The scene had left that last step off the trees alone. They now take the same day-to-dusk colours as the vehicles, hedges and cargo. The tree kit is unchanged.
- **Crane.** It stands 8.4 m further east, with the barge. Its hook reaches 17.4 m, so a full turn stops 1.6 m short of the promenade’s end. The picture is 11 m wider to make room, with one more building on Upper Street and two row houses behind.
- **Post office and chandlery.** The port has its own, in the same places on Upper Street.
- **Shared parts.** The brick, stone, clapboard, shingle and slate patterns now repeat every 4 m, which moved single bricks and slates on most row buildings.

### Rebuild the scene

From this folder, with Node, Python, NumPy and Pillow, and the repository’s LFS art:

```sh
scene/build.sh /tmp/landing gate
scene/build.sh /tmp/landing key
for w in plates marked scale check; do python3 scene/sheets.py /tmp/landing/out proofs $w; done
node scene/parts.cjs key /tmp/landing/cells
```

`plan.cjs` and `plan-key.cjs` hold every placement in metres. `scene.cjs` draws the cells, `ground.cjs` the ground and sea, `compose.py` lays them back to front with the rigs’ own shadow masks. After a change to a road or path, redraw every ground strip: the road kit reseeds its cracks and patches across the whole network. A build from an empty folder gives the same pixels each time.

## The working harbour

![The Long Quay by day](proofs/harbour-long-quay-day.png)

Four more pictures in the same view and at the same scale, each at 14.00 and at 20.45. Nine Mile Creek’s wharf is the small harbour. This is the hub: it has a berth long enough for every hull in the fleet, up to the 110 m tanker, and for a 140 m visiting liner.

| Scene | Size | By day | At dusk | One window at exact 4× |
|---|---|---|---|---|
| The Long Quay: packet, tanker, three cranes, cold store, box park, bunkers, port control | 196 × 95 m, 6272 × 3040 px | [1×](proofs/harbour-long-quay-day.png) | [1×](proofs/harbour-long-quay-dusk.png) | [day](proofs/harbour-long-quay-day-detail-4x.png), [dusk](proofs/harbour-long-quay-dusk-detail-4x.png) |
| The Fish Quay: three jetties, fish hall, ice house with its chute, the big draggers and seiners | 134 × 94 m, 4288 × 3008 px | [1×](proofs/harbour-fish-quay-day.png) | [1×](proofs/harbour-fish-quay-dusk.png) | [day](proofs/harbour-fish-quay-day-detail-4x.png), [dusk](proofs/harbour-fish-quay-dusk-detail-4x.png) |
| The Passenger Mole: the liner at the terminal, 17 yachts stern-to behind it | 176 × 96 m, 5632 × 3072 px | [1×](proofs/harbour-passenger-mole-day.png) | [1×](proofs/harbour-passenger-mole-dusk.png) | [day](proofs/harbour-passenger-mole-day-detail-4x.png), [dusk](proofs/harbour-passenger-mole-dusk-detail-4x.png) |
| The marinas: small craft, great yachts, the floating bar, food stands, sea baths and bandstand | 204 × 111 m, 6528 × 3552 px | [1×](proofs/harbour-marinas-day.png) | [1×](proofs/harbour-marinas-dusk.png) | [day](proofs/harbour-marinas-day-detail-4x.png), [dusk](proofs/harbour-marinas-dusk-detail-4x.png) |

These four pictures are the scenes as first drawn, each on its own. The joined waterfront above replaces them as the layout. [The fleet on one scale](proofs/harbour-fleet-scale.png), with a trailer and a 1.8 m figure.

| Scene | Port buildings | Street buildings | Boats and ships | Vehicles | Villager cells |
|---|---:|---:|---:|---:|---:|
| Long Quay | 5 | 17 | 12 | 34 | 23 |
| Fish Quay | 3 | 17 | 21 | 19 | 29 |
| Passenger Mole | 2 | 4 | 24 | 15 | 43 |
| Marinas | 3 | 29 | 42 | 14 | 101 |

### What is new and where it comes from

| New | Rig | Built on |
|---|---|---|
| Visiting liner *Sable Queen*, 140 × 19.6 m | `scene/cityShips.js` | The gas tanker’s deck plating, rails and windows, at the same view and light |
| Yacht 245, 74.7 × 12.8 m, and Yacht 165, 50.3 × 9.4 m | `scene/cityShips.js` | The Expedition Yacht 120’s teak, glass and rails |
| Terminal, cold store, fish hall, ice house, port control, tanks, yacht club, marina office, boat shed | `scene/cityHarbour.js` | The town builder, `plaza-stores/nmcStores.js`: its stone, brick, sashes, sheet and signs |
| Tall quay crane in three poses, loading arms, pipe run, freight boxes, floodlight mast, gangways | `scene/cityHarbour.js` | The same builder, and the first scene’s crane |
| Floating bar, four food stands, sea baths, bandstand, fuel float, pontoons in any length | `scene/cityHarbour.js` | The same builder’s awnings, counters and tables. The deck planks and piles follow the marina kit |

The rest is the game’s own and is not changed: quays, jetties and small floats from the wharf and marina kits, the travel lift and hulls on the hard from the shipyard kit, and every other boat from its newest standalone rig. The freight, bonded and customs sheds are one shed with three signs. The 67 street buildings use designs already in the town set, plus Nine Mile Creek’s cannery lofts.

### Texture cost of the harbour

RGBA32, one facing, one frame, each cell once.

| Group | Cells | Whole pictures, MiB | Different 8 px tiles only, MiB |
|---|---:|---:|---:|
| Port buildings, gangway, loading arms, pipes, mast | 17 | 22.58 | 4.14 |
| Cranes, three poses | 3 | 6.91 | 1.06 |
| Floats | 8 | 4.85 | 1.15 |
| Pontoons | 9 | 9.37 | 0.35 |
| Freight boxes | 5 | 2.99 | 0.38 |
| **Port pieces together** | **42** | **46.71** | **7.02** |
| Liner and the two yachts | 5 | 31.94 | 3.06 |

Light, kept as one channel and only in the 32 px tiles that hold any, adds 1.14 MiB for the port pieces and 0.77 for the three hulls. The tile column is a count of different tiles, not a tested rebuild like the one for the row buildings. The liner’s picture is 4,525 px wide, over the 4,096 px that many phones allow, so she has to be cut into sections.

### What still reads wrong in the harbour

- The freight, bonded and customs sheds are dark at dusk, and so are the boat shed’s bay, the tank yard and the sea baths.
- Yacht designs repeat. The Expedition Yacht 120 is on the mole five times, in three colours.
- The larger yachts look plainer close up than the older 25 to 37 m ones.
- Nobody on the floats is sitting down.
- The yachts on the mole have no gangways to the walk, and only the larger vessels have mooring lines.
- The mole’s north side shows no wall, since this camera only sees faces that look south.
- The travel lift hides most of the boat shed’s door.
- The yard kit’s floodlight has no lit lens, so the harbour uses its own mast. That kit is unchanged.
- The gas tanker’s own rig draws the foot of her deckhouse outside the hull. It is moved in memory here, and the rig needs the fix in its own job.

### Rebuild the harbour

```sh
for p in quay fish mole marina; do scene/build.sh /tmp/landing $p; done
for w in harbour fleet; do python3 scene/sheets.py /tmp/landing/out proofs $w; done
```

`plan-harbour.cjs` holds the four plans. The ground and sea took 3 to 5 minutes a scene here, on four processes. The liner alone takes about a minute and 0.8 GB of memory to draw. The fleet sheet also needs the `exp120_e` and `sloop88_e` cells, drawn with `node scene/harbour.cjs /tmp/landing/cells exp120_e sloop88_e`.

## First studies

The waterfront sheets below are superseded by the key scene. They are kept because the region note and the review refer to them. The chart is current.

| Plate | Native | Nearest-neighbour enlargement |
|---|---|---|
| Harbour chart | [1 metre per map pixel](proofs/region.png) | [4×](proofs/region-4x.png) |
| South-east waterfront, 14.00 | [1×](proofs/waterfront-day.png) | [4×](proofs/waterfront-day-4x.png) |
| Same placements, 22.30 | [1×](proofs/waterfront-night.png) | [4×](proofs/waterfront-night-4x.png) |
| Spindle Row in daylight and at dusk, with two Nine Mile Creek shops | [1×](proofs/shopping-block.png) | [4×](proofs/shopping-block-4x.png) |
| Hotel, Exchange and chapel with figures | [1×](proofs/landmarks.png) | [4×](proofs/landmarks-4x.png) |
| All nine new exterior studies, with footprint labels | [1×](proofs/kit.png) | [4×](proofs/kit-4x.png) |

The south camera sits at 40°. A metre across the picture is 32 native pixels. A metre away from the camera is foreshortened by sin(40°). The diagram above the port uses unsquashed plan metres. Its roofs indicate land use. The placement counts and walk lengths in the design note are proposals.

### What was drawn

In the supplied chandlery view, the roof spans about 304 screen pixels and the figure at its door is about 43 px tall. The baked comparison roof spans 304 opaque columns. The 44 px Ginny pose stands at the corresponding door in both exposures. The inn close-up supplies the roof reference: the light changes across whole shingles, and the dark lines continue in courses from chimney to eave. The brick corner and bookshop boards supply the city references for segmental and round arches, projecting sills, striped canvas and pools of warm light over the brick walk. The chandlery and post-office colour bakes and the main-street review boards opened as PNG images in this checkout.

The principal door leaves are 1.24 × 2.33 m, matching the chandlery. At this camera that is about 40 px wide and 57 px high. The separate transom fills the space up to the main-street shop head. The two comparison shops retain their original day cells. The shops and figures stay in exactly the same places across both exposures.

| Building | Storeys and street detail |
|---|---|
| Kettle Stores | 4.20 m shop, 2.70 m upper rooms. Three capped sash windows, a green striped awning and a dormer under a cross-ridge shingle roof. |
| Bolt House | 4.20 m shop, 2.85 m upper rooms. Blue clapboard, a pair of hooded sash windows, two chimneys and a green standing-seam roof. |
| Latch & Keg | 4.25 m public room, 3.05 m upper rooms. Four arched upper windows, right-hand door, bottle display, green public-house awning and a cream-lettered fascia below a hipped slate roof. |
| Soundings House | Two 3.45 m floors in the sandstone base, a 3.90 m brick setback and a 3.20 m top floor. Setbacks expose the terraces in the front-on view. |
| Tide Exchange | Two 3.90 m floors below the hipped roof. The clock centre is 13.40 m above the ground. |
| Beacon Chapel | One open nave, 9.50 m to the eaves. Side lancets and buttresses run the length of the close. The two spires reach 31.05 m including finials. |

The chandlery gives the roof calibration. Its 7.00 m building depth, 0.35 m eave and 2.40 m rise give a 3.85 m run and a 2.64 m drop from ridge to eave. At 40° and 32 px/m, that near slope projects to **144 px**, against **118 px** for the 4.80 m wall, a ratio of **1.22** before eave occlusion. In the bake the roof and fascia together occupy roughly 160 rows. Every shop uses the same camera and world units. Kettle’s roof turns its ridge along the street, Bolt’s standing seams follow the pitch away from its central ridge, and the public house has four roof planes. The short rear pitches use continuous laps where staggered shingle joints would collapse to isolated pixels.

The five villagers come from the original idle sheets for Ginny, Nan, the packer, the skipper and the deck boss. They retain their native poses and heights. Ginny’s three-quarter pose measures 44 opaque pixels from hat to soles. A 1.80 m standing reference projects to 44.1 px vertically at this camera angle (57.6 px before projection). Ginny stands beside the chandlery on Spindle Row and beside the chapel on the landmark plate.

All façades face south, with the same fixed 40° camera. The town parcels run north–south and east–west on the chart. On the waterfront sheet all three shop thresholds share a street grade with the hotel entrance, with a native villager beside each. The hotel is four storeys and each shop is two.

The shopping sheet shows 14.00 and 20.45 in one view. Lit glass uses stepped amber and cream tones, with dark sash bars and unoccupied rooms. Selected blinds obscure only the upper part of the glass. The two sign lamps on each shop light nearby surfaces according to distance in metres. Street lamps brighten the pavers and the kerb in the proof composite, allowing joints and brick colours to show through. The base colour cells carry no lamp pools. Bright hotel rooms, half-drawn blinds and dark guest rooms group by floor. At the plant, the lobby and active work areas stay lit, idle clerestory bays are dark and one office blind is drawn. The Exchange clock remains the brightest fixed point on the night approach.

### Texture cost of the first studies

One uncompressed native RGBA32 colour cell uses four bytes per pixel. The table includes transparent padding as drawn. An equally sized RGBA overlay would double that column. Figure, plant and comparison-shop cells already belong to their source kits.

| Revised study | Native cell in pixels | Colour only, MiB |
|---|---:|---:|
| Kettle Stores | 318 × 401 | 0.49 |
| Bolt House | 298 × 427 | 0.49 |
| Latch & Keg | 350 × 415 | 0.55 |
| Soundings House | 787 × 674 | 2.02 |
| Tide Exchange | 662 × 669 | 1.69 |
| Beacon Chapel | 465 × 857 | 1.52 |
| Freight jib | 607 × 651 | 1.51 |
| Quay section | 392 × 222 | 0.33 |
| Terrace shade | 84 × 86 | 0.03 |
| **Nine colour cells** | | **8.63** |

For the three shops the colour cells plus full-sized overlays total about 3.05 MiB. The three landmarks with matching overlays total about 10.47 MiB. Both fit their existing allowances of 8 and 15 MiB respectively. The full kit’s **38 MiB** planning envelope includes the proposed pieces beyond these nine. Packing, sliced bays and actual residency need a local profile.

## Sources examined

Inventory at main revision `bf8e8e2fa`. Where a kit has no numbered release, the named source at this revision is the pass reviewed. The kit folders below are siblings unless a different location is given.

| Family | Current source and evidence |
|---|---|
| City and neighbouring regions | Project operating rules, vision §5.3 row 9 and bay amendment, roadmap, both art charters, harbour geography, world map plan and scene sizing. The region Defs supply the built rectangles. The island berth and routine surveys, mainland building inventory, dealer lot and gym notes distinguish placed facilities from proposals. |
| Export, look and light | Rig README and asset manifest, art bible §§2–6, ADRs 0004, 0013, 0016, 0031, 0034 and 0042, sprite light-mask brief and lit-sign sidecar. The source for shadow direction and additive local light is in the lighting ADRs. The supplied material included street-level and elevated waterfront views, a downtown map and a wider regional map. They informed the layout; all coastlines and art here were authored separately. |
| Shops and homes | Main street redraw 1.0, plaza props 1.2, main street rooms 1.0. Rendered the post-office exterior from its scene variant and the chandlery through its shop bake. Compared the original shop-building contract v1 with the village-return shop copy and its flat treatment. Village-return extends through phase 5, including outbuildings. Rendered the shared lifecycle framing phase through a wharf building. |
| Waterfront | Wharf buildings pass 2, wharf modules pass 2, marina sources manifest v1 plus gangways, shipyard adapter 1.0. Rendered a working shed from the same family as the cold store, a yard shed, the recreational float and its gangway. Reviewed the older wharf building and tile kits under docs/art; rendered the original quay tile. The older small sheds supply scale and weathering references. |
| Larger town facilities | Fish plant and fit-out 1.1.0, community hall 1.0.0, trades 1.2.0, wholesale/homes 1.0.0, missing buildings 1.4. Rendered the plant, hall, fuel tank, boat-gear wholesaler and restaurant/bar. The cannery lofts, walk-up and terrace are existing city-scale options. |
| Streets, ground and key scenes | Set pieces 1.4.0, street-and-shore 1.0, shore 0.1; rendered their props, vehicle and shore building. Reviewed the Falls, town bridge, main street and plaza scene compositions. Road/path has an original tile kit and a later v4 route kit; rendered a tile and the v4 capital street-role plan. The shoreline overview points to the iso ground sources; rendered ShoreIso2 ground. |
| Store fronts and glass | Rendered the current store and tavern front components under docs/art/store-front. Used the current nmc-warm-glass pane treatment and plant sign lettering in the capital studies. Older default hull and turf examples contain ordered patterns. They are comparison material. |
| Fleet | The requested new-hulls-*-kit folders are absent at this revision. The actual sources are standalone hull rigs plus gameplay walk records. Compared cargo packet, rescue lifeboat, tug, side dragger, mussel boat, dory, express cruiser and expedition yacht from their renderers. The hull layout spec defines the metric contract; the boat Defs supply gameplay lengths and drafts. New design cells use the existing material ramps. |

The current key scenes supply three specific precedents. The bridge keeps the public boardwalk readable below a traffic crossing. The plaza puts deliveries behind the shops. The plant has a public door and a separate intake side. Those arrangements carry through to the far-bank bridge, Spindle Row and the terminal.

## Reproduce the first studies

From the repository root, with Node, Python, Pillow, NumPy, DejaVu fonts and the repository’s LFS art available:

```sh
node docs/art/rigs/main-port-city-kit/render.cjs /tmp/landing-cells
python docs/art/rigs/main-port-city-kit/sheets.py /tmp/landing-cells
python docs/art/rigs/main-port-city-kit/chart.py
```

The street host builds the shop bays and roofs. The plant host builds the landmarks and pier pieces in memory. The scratch directory receives the cell pictures, projected pivot, window counts and sign/lamp anchor records. Only the review plates are written under proofs. Base art, night composites and annotation have separate jobs. Enlarge the finished plate once with nearest-neighbour sampling for 4×.

## Local import sequence

1. Start with the dated city plan and the chosen extent. Block out the coast, the point, the pocket bay and the three depth bands for leisure craft. Sweep the tanker and deep-keel sloop from the mouth to the berth at spring low, then check the service faces and shore steps separately.
2. Bake the approved south-view building bays, skyline pieces, jib and quay at 32 PPU. Preserve the centre-on-ground pivot, point filtering and model footprint. Use shared atlas cells for the long facades and quay. The large proof pictures are for review.
3. Place the street and shore pieces. Check that a worker can get from the quay to a shop without walking through a vehicle gate. Seat the gangway on its moving float, leave turning room at the breakwater head and keep the low bridge clear of the freight route.
4. Give occupied windows and fascia letters separate same-pivot overlays. Wire fixture anchors to the existing lamp kinds and schedules. Check the front-catch and back-rim channels and dynamic shadows with a moving lamp. Keep the pilotage lights distinct from the town lights.
5. For the walkable phase, fit doors, rooms, berths, vendors, guest rooms, crew stations and road connections. Profile the packed colour and lighting atlases on the target hardware.

The proofs establish layout and scale. Docking, walk times on the final streets, moving water, bridge clearance, signs in fog, texture residency and scene performance require the local editor. No Unity editor, GPU or C# toolchain was available here. The game and its tests were not run.
