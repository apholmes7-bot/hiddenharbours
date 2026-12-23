# Nine Mile Creek, the outskirts, pass 1: intake

For whoever puts it into the game. Source and bake: `docs/art/rigs/nmc-outskirts-1/`. Sizes, pivots, hashes, lamps, strings, signs and
the full placing plans, ground rows included, are in `bake/outskirts.json`; this page says what to do with them.
**Status: ready for the game side** (passed by the director's side on 23 December). **None of this has been run in the game.** It was made and checked with Node alone.

## Where the brief and the repository differ

1. **The station has paving.** The road network data (`NineMileCreekRoadNetwork.json`, section `forecourt`) already lays asphalt, the pump pad, a kerbed
   walk and eight painted stalls there. The pictures the pass was asked from show grass, so either they are older than that data or it is not
   being drawn. **Decided: the network's paving stays.** Leave out the pieces named in the plan's `skipWherePaved` and lay the rest: kerbs, drains,
   oil, tyre wear, puddles and snow. The review scenes show the station with this pass's own surfaces, which stand on the same lines.
2. **The game spaces things 32 px to a metre north as well as east**; only the inside of a picture is squashed. A concrete bay of
   128 x 72 px therefore covers 4 x 2.25 m of the map. The plans are written that way.
3. **The plant's east gable board and dock doors are edge on to this camera**, so no picture can show them. What stands out is the dock roof and the
   ice chute, and those are redrawn. The dock itself is told by its concrete, its tubs and its pallets.
4. **The hall's front door is in its west wall**, also edge on, under a hood a metre deep. The chairs cannot stand under it and be seen, so
   they lean on the south wall. The hall has a walk from its gate to its door now.
5. **The trailers at the camp already carry their own awnings**, so none was drawn over them; they got new roofs instead (below). The old couple at a8 already have a string of lights in the record.
6. The finish module that might have been borrowed (`cmb-finish`, branch `art/cumberland-2`) is not in the repository yet. This pass has its own, `lib/finish.cjs`.

## Swapping a building

- Same picture size, same pivot, same feet, same doors as today, so a swap moves nothing. The check holds each one to a frozen copy of today's picture.
- Take today's night and glow pictures off with it (`_glow`, `_signglow`, `_night`, `_nightLamps`, and the station's `SetPiece_*_glow_*`): they were
  drawn for the old windows and letters.
- **The station's three pieces were sheets of eight facings.** Only facing 4 is placed, and only facing 4 is drawn here. The day picture is exactly that cell.
- Lamps at `lampsUnchanged` in the JSON stay where they are, with one exception: **the store's four gooseneck lamps are gone** (its sign is now lit from
  inside), so take their four lights away. Its door light stays.
- The walk-in cutaway pictures are not touched. Colliders stay as they are.
- Import as the ones they replace: 32 px a unit, point filter, no compression, no mipmaps.

## The trailers' roofs

`camperRoofs` in the JSON: eight cut pictures, `campers/roof_a5` and so on, one for each painted trailer of Loop A. Lay each over the trailer's own day picture
(`liesOver`), at the same position, by its own pivot. Everything below the eave is today's, so the glow pictures still fit. The three aluminium trailers and the two fold-down ones are not touched.
None has a snow overlay.

## What lies over what, and when

From the bottom: day, snow, December, night glass, lit sign, December at night. Each overlay is cut to its ink and has its own pivot; put it at the
building's own position and it lands on the right pixel.

| Overlay | Show it |
|---|---|
| `snow` | when snow lies. The groups have one each too. |
| `night` | from dusk. Window glass only (two roof windows are lit on the plant, one each on the barn, the shed and the gym), unlit by the scene, in lamp-warm or tube-cool tones. Windows left dark are meant to be. |
| `sign` | from dusk. The lit box signs. `litSigns` in the JSON follows `docs/art/lit-sign-sidecar.md`. |
| `fest` | Hard Winter 10 to 18, as `docs/art/festive-lights.md` has it. Spruce rope and wreaths. No bulbs are painted: they are `stringLights`, for the game to hang. |
| `festNight` | with `fest`, over `night`. The hall's paper chains. |
| `light0` to `light3` | the open pool, by day, one after another and round again, 1.5 to 2 s each. Slow is the point. |

`campPoolClosed` takes the whole place of `campPool` when the camp shuts. The clothes line comes in for the winter: leave `campWash` out when snow lies.

No light is painted on any ground. No ground shadow is painted under a group: the game casts them. In the review scenes the grass, the road, dusk,
the lamp pools and those shadows are stand-ins.

## Draw order on the ground

`lay` 0 surfaces, 1 what is set in them (kerbs, drains, paint), 2 what is left on them (oil, tyres, water), 3 snow. Within a lay, the plan's own order. All of
it goes under everything that stands. `ploughHeapL` and `ploughHeapS` are the exception: they stand, sort and block like a group.
The surfaces butt together with no gap; the `Edge` strips lie outside them and come apart into the grass.

## Walking

A group blocks its footprint, which runs back (north) from its root; the root is the middle of its front edge. `colliderWorld` in the JSON gives the corners with the depth already
squashed. `pennantLine` blocks at its two posts only, and `fenceRun` and `fenceHung` along a 0.2 m strip. The check keeps every group off the doors, the roads and the ways named in it.
It does **not** know about vehicle routes, people's paths, or things other people have placed since: walk it in the scene.

## The plans

The station, the plant and the hall are in region plan metres, x east and y north. The wholesalers, the dealer and the shed are given from the building's own root, because the last two stand nowhere yet
and the first two have neighbours this pass did not survey: **boat gear has the Water Street walk in front of it, so its yard is on its east side; look before you lay it.**
At the plant, the court east of the building already has two yard lights, an ice box, tubs and a skip from the building step; the plan leaves them room.
At the station, `iceAndJugs`, `propaneCage`, `firewood` and `airCorner` take the place of today's `iceBox`, `propane`, `firewood` and `air`; keep their service anchors by moving them
to the new roots. Today's bench, bin, vacuum, picnic table and two lamps stay in use, moved a little. The semi lane, its lamp, the stop signs and the things by the stream are not touched.

## Tables

### Buildings

| Picture | Takes the place of | Size | Pivot, px from the top left | Sort line south of the root, m | Lies over it |
|---|---|---|---|---|---|
| `boatGear_day` | `NmcBoatGearWholesaler_exterior` | 413 x 414 | 206, 305 | 3.1 | snow, night, fest |
| `campPool_day` | `NmcCamp_poolArea` | 605 x 374 | 288, 242 | 3.9 | night, light0, light1, light2, light3 |
| `campPoolClosed_day` | `NmcCamp_poolArea` in winter | 605 x 374 | 288, 242 | 3.9 | snow |
| `communityHall_day` | `NmcCommunityHall_exterior` | 463 x 581 | 250, 386 | 5.95 | snow, night, fest, festNight |
| `creekCanopy_day` | `SetPiece_canopy` | 808 x 586 | 404, 232 | 2.06 | snow, night, sign, fest |
| `creekPylon_day` | `SetPiece_pylon` | 128 x 266 | 64, 194 | 0.6 | snow, sign, fest |
| `creekStore_day` | `SetPiece_store` | 688 x 555 | 291, 268 | 3.9 | snow, night, sign, fest |
| `fishPlant_day` | `NmcFishPlant_exterior` | 1653 x 788 | 785, 471 | 9.28 | snow, night, sign, fest |
| `fishingGear_day` | `NmcFishingGearWholesaler_exterior` | 610 x 556 | 305, 375 | 5.3 | snow, night, fest |
| `gymHall_day` | `NmcGymHall_exterior` | 545 x 409 | 272, 246 | 3.94 | snow, night, fest |
| `industrialShed_day` | `NmcIndustrialShed_exterior` | 673 x 515 | 336, 301 | 4.45 | snow, night, fest |
| `vehicleDealer_day` | `NmcVehicleDealer_exterior` | 559 x 389 | 279, 237 | 3.5 | snow, night, sign, fest |

### Groups

| Piece | What it is | Footprint, m (across, deep) | Size | Pivot, px |
|---|---|---|---|---|
| `iceAndJugs` | ice box, water jugs, a crate of oil | 3.2 x 1 | 102 x 64 | 50, 63 |
| `propaneCage` | propane exchange with its bottles | 2.6 x 0.9 | 80 x 63 | 40, 63 |
| `airCorner` | air line, hose, bin and pail | 2.6 x 0.9 | 77 x 56 | 38, 55 |
| `firewood` | firewood by the armful | 2.8 x 0.9 | 90 x 58 | 49, 58 |
| `toteStacks` | fish tubs, washed and stacked | 3.6 x 1.5 | 114 x 89 | 56, 88 |
| `palletCorner` | pallets, flat and leaning | 3.4 x 1.4 | 105 x 54 | 51, 48 |
| `smokeBreak` | the smoke-break bench | 3 x 0.9 | 91 x 35 | 47, 32 |
| `washDown` | hose, brushes and boots by the drain | 3 x 0.8 | 95 x 41 | 43, 40 |
| `bottleCage` | gas bottles chained to a rail | 2.4 x 0.8 | 72 x 50 | 38, 48 |
| `fenceRun` | rail fence along the yard, 8 m | 8 x 0.3 | 257 x 49 | 129, 49 |
| `fenceHung` | post and wire along the yard, a coil and a float hung on it | 8 x 0.3 | 257 x 49 | 129, 49 |
| `hallChairs` | folding chairs and a table under the porch | 2.8 x 1 | 84 x 53 | 44, 52 |
| `hallBikes` | bicycles left at the rack | 3.4 x 1 | 110 x 35 | 52, 33 |
| `hallFlowers` | a flower bed someone minds | 3.8 x 1 | 115 x 34 | 61, 29 |
| `hallFlowersB` | the same hand: a second bed, another plan | 3.4 x 0.9 | 97 x 41 | 47, 37 |
| `hallNotice` | notice board, mailbox and newspaper box | 2.8 x 0.7 | 94 x 62 | 44, 62 |
| `hallFlagpole` | a flagpole with nothing on it, a bench at its foot | 2.4 x 0.9 | 86 x 181 | 45, 179 |
| `skiffOnTrailer` | a skiff on her trailer | 4 x 1.7 | 128 x 58 | 64, 58 |
| `outboardStand` | outboards on a stand | 2.8 x 0.9 | 90 x 54 | 42, 54 |
| `mooringGear` | buoys, chain and an anchor | 3 x 1 | 96 x 38 | 48, 36 |
| `potPile` | pots, buoys and warp | 3.8 x 1.3 | 116 x 74 | 58, 72 |
| `ropeAndHooks` | rope by the coil, gaffs and tubs | 3.2 x 1 | 95 x 54 | 48, 52 |
| `dealerFront` | planters and tyres set out to be seen | 3.4 x 0.9 | 110 x 42 | 56, 41 |
| `truckInPieces` | a truck in pieces | 4 x 1.6 | 126 x 68 | 62, 66 |
| `drumsAndScrap` | drums, tyres and a scrap bin | 3.6 x 1.2 | 110 x 42 | 54, 41 |
| `campBoater` | the paddlers: a canoe on trestles | 4 x 1.5 | 119 x 39 | 62, 38 |
| `campWash` | the family: a clothes line and small boots | 4 x 0.8 | 126 x 57 | 63, 56 |
| `campTable` | the old couple: a laid table and geraniums | 3 x 1.2 | 92 x 45 | 46, 44 |
| `campAnglers` | the anglers: rods, a tub and a fire box | 2.8 x 0.9 | 86 x 59 | 40, 58 |
| `pennantLine` | pennants over the parking row, 8 m | 8 x 0.2 | 254 x 107 | 127, 107 |

### Ground

| Piece | What it is | Lay | Size | Covers on the map, m |
|---|---|---|---|---|
| `slabP` | concrete bay, clean | 0 | 128 x 72 | 4 x 2.25 |
| `slabA` | concrete bay, weathered | 0 | 128 x 72 | 4 x 2.25 |
| `slabB` | concrete bay, cracked corner | 0 | 128 x 72 | 4 x 2.25 |
| `slabC` | concrete bay, a square cut out and refilled | 0 | 128 x 72 | 4 x 2.25 |
| `asphaltA` | asphalt, plain | 0 | 256 x 144 | 8 x 4.5 |
| `asphaltC` | asphalt, plain, a second one | 0 | 256 x 144 | 8 x 4.5 |
| `asphaltD` | asphalt, plain, a third one | 0 | 256 x 144 | 8 x 4.5 |
| `asphaltB` | asphalt with two patches and a sealed crack | 0 | 256 x 144 | 8 x 4.5 |
| `gravelA` | packed gravel | 0 | 256 x 144 | 8 x 4.5 |
| `asphaltEdgeN` | asphalt breaking up to the north | 0 | 256 x 18 | 8 x 0.5625 |
| `asphaltEdgeS` | asphalt breaking up to the south | 0 | 256 x 18 | 8 x 0.5625 |
| `asphaltEdgeW` | asphalt breaking up to the west | 0 | 26 x 144 | 0.8125 x 4.5 |
| `asphaltEdgeE` | asphalt breaking up to the east | 0 | 26 x 144 | 0.8125 x 4.5 |
| `gravelEdgeN` | gravel breaking up to the north | 0 | 256 x 18 | 8 x 0.5625 |
| `gravelEdgeS` | gravel breaking up to the south | 0 | 256 x 18 | 8 x 0.5625 |
| `gravelEdgeW` | gravel breaking up to the west | 0 | 26 x 144 | 0.8125 x 4.5 |
| `gravelEdgeE` | gravel breaking up to the east | 0 | 26 x 144 | 0.8125 x 4.5 |
| `gravelApron` | gravel that thins out into the grass | 0 | 256 x 112 | 8 x 3.5 |
| `earthTrack` | a way worn by feet, 4 m of it | 0 | 128 x 26 | 4 x 0.8125 |
| `flagWalk` | a walk of cast flags running north | 0 | 58 x 72 | 1.8125 x 2.25 |
| `pathFlags` | a walk of cast flags running east, 2.4 m | 0 | 77 x 38 | 2.40625 x 1.1875 |
| `wetConcrete` | concrete kept wet by the hose | 2 | 224 x 96 | 7 x 3 |
| `kerb` | kerb, 4 m, its face to the south | 1 | 128 x 12 | 4 x 0.375 |
| `kerbRed` | kerb, painted: no stopping | 1 | 128 x 12 | 4 x 0.375 |
| `kerbRamp` | kerb dropped for wheels | 1 | 128 x 26 | 4 x 0.8125 |
| `kerbSide` | kerb running north, 2.25 m of the map | 1 | 8 x 72 | 0.25 x 2.25 |
| `trenchDrain` | slot drain, 4 m | 1 | 128 x 9 | 4 x 0.28125 |
| `drain` | square drain in its wet hollow | 1 | 64 x 42 | 2 x 1.3125 |
| `manhole` | cast cover | 1 | 34 x 24 | 1.0625 x 0.75 |
| `baysPaint` | four parking bays, paint only | 1 | 340 x 104 | 10.625 x 3.25 |
| `hatchPaint` | keep-clear box, yellow | 1 | 192 x 72 | 6 x 2.25 |
| `edgePaint` | painted edge line, 8 m | 1 | 256 x 4 | 8 x 0.125 |
| `arrowPaint` | the way in | 1 | 40 x 84 | 1.25 x 2.625 |
| `forkliftBay` | the fork truck’s bay: red box, charger mark | 1 | 128 x 100 | 4 x 3.125 |
| `oilA` | oil at a pump | 2 | 84 x 44 | 2.625 x 1.375 |
| `oilB` | a drip, long since | 2 | 46 x 26 | 1.4375 x 0.8125 |
| `tyresTurn` | tyre wear, a turn | 2 | 200 x 120 | 6.25 x 3.75 |
| `tyresStraight` | tyre wear, straight up the yard | 2 | 64 x 144 | 2 x 4.5 |
| `puddleA` | standing water | 2 | 120 x 50 | 3.75 x 1.5625 |
| `puddleB` | standing water, small | 2 | 60 x 28 | 1.875 x 0.875 |
| `wetPrints` | wet footprints on a pool deck | 2 | 96 x 40 | 3 x 1.25 |
| `ploughHeapL` | ploughed heap, 6 m (blocks) | 3 | 192 x 40 | 6 x 1.25 |
| `ploughHeapS` | ploughed heap, 2.5 m (blocks) | 3 | 80 x 28 | 2.5 x 0.875 |
| `shovelledPath` | a shovelled way running north: banks each side, the path itself clear | 3 | 76 x 72 | 2.375 x 2.25 |
| `snowTracks` | tyre tracks pressed in snow | 3 | 84 x 144 | 2.625 x 4.5 |
| `snowEdgeN` | ploughed snow, thinning to the north | 3 | 256 x 42 | 8 x 1.3125 |
| `snowEdgeS` | ploughed snow, thinning to the south | 3 | 256 x 42 | 8 x 1.3125 |
| `snowEdgeW` | ploughed snow, thinning to the west | 3 | 56 x 144 | 1.75 x 4.5 |
| `snowEdgeE` | ploughed snow, thinning to the east | 3 | 56 x 144 | 1.75 x 4.5 |
| `snowPatchA` | snow the plough went round, 5 m | 3 | 160 x 74 | 5 x 2.3125 |
| `snowPatchB` | snow the plough went round, 3 m | 3 | 96 x 46 | 3 x 1.4375 |

### Things that stand

**Creek Service** (region plan metres): `iceAndJugs` (-162.3, 134.1); `propaneCage` (-166.4, 134.3); `SetPiece_bench` (-159.3, 134.3); `SetPiece_bin` (-151.4, 134.3); `firewood` (-147.4, 134.1); `airCorner` (-142.2, 134.3); `SetPiece_vacuum` (-140.4, 137.6); `SetPiece_dumpster` (-140.8, 143.9); `SetPiece_picnic` (-172.2, 137.5); `SetPiece_lampPole` (-171.4, 118.2); `SetPiece_lampPole` (-136.6, 118.6); `SetPiece_wheelStop` (-164.1, 130.35); `SetPiece_wheelStop` (-161.5, 130.35); `SetPiece_wheelStop` (-158.9, 130.35); `SetPiece_wheelStop` (-156.3, 130.35); `SetPiece_wheelStop` (-153.7, 130.35); `SetPiece_wheelStop` (-151.1, 130.35); `SetPiece_wheelStop` (-148.5, 130.35); `SetPiece_wheelStop` (-145.9, 130.35).

**North Shore Packers** (region plan metres): `toteStacks` (-290.6, -50.4); `palletCorner` (-290.4, -55.2); `washDown` (-276.4, -50.2); `smokeBreak` (-267.8, -50.3); `bottleCage` (-262.6, -50.2); `palletCorner` (-235.8, -44.2); `toteStacks` (-235.6, -30.2); `fenceRun` (-289, -62.7); `fenceHung` (-281, -62.7); `fenceRun` (-273, -62.7); `fenceRun` (-265, -62.7); `fenceRun` (-257, -62.7).

**The community hall** (region plan metres): `hallNotice` (-164.9, 65.2); `hallBikes` (-164.7, 59.7); `hallFlagpole` (-167.4, 56.4); `hallFlowers` (-156.9, 56); `hallChairs` (-152.8, 56.2); `hallFlowersB` (-149, 56.1).

**The campground** (region plan metres): `campTable` (4.6, -62.2); `campWash` (-18, -53.2); `campBoater` (-17.4, -63.9); `campAnglers` (12.4, -94.8).

**Boat gear** (from the building’s own root): `skiffOnTrailer` (9.4, 0.2); `outboardStand` (8.2, -2.6); `mooringGear` (12.2, -2.8).

**Fishing gear** (from the building’s own root): `potPile` (12, -5.7); `ropeAndHooks` (16.4, -5.8); `potPile` (-11.6, -5.8); `mooringGear` (-11.2, -8.6).

**The vehicle dealer** (from the building’s own root): `dealerFront` (-11.2, -3.9); `pennantLine` (-9.6, -11.5); `pennantLine` (-1.6, -11.5).

**The industrial shed** (from the building’s own root): `truckInPieces` (-9.6, -6.4); `drumsAndScrap` (13, -5.6); `palletCorner` (13.2, -8.4).


### New lamps

Add to these the ones today's buildings already have (`lampsUnchanged`).

| Lamp | Kind | On | From the root, m (east, up the screen) | Height, m |
|---|---|---|---|---|
| `lamp.nmc_boat_gear_w` | incandescent | boatGear | -2.031, 0.406 | 3.3 |
| `lamp.nmc_boat_gear_e` | incandescent | boatGear | 2.063, 0.406 | 3.3 |
| `lamp.nmc_hall_board_w` | incandescent | communityHall | -1.156, -1.938 | 4 |
| `lamp.nmc_hall_board_e` | incandescent | communityHall | 1.156, -1.938 | 4 |
| `lamp.nmc_canopy_w` | led | creekCanopy | -8, 1.25 | 4.4 |
| `lamp.nmc_canopy_c` | led | creekCanopy | 0, 1.25 | 4.4 |
| `lamp.nmc_canopy_e` | led | creekCanopy | 8, 1.25 | 4.4 |
| `lamp.nmc_store_wall_w` | led | creekStore | -8.594, -2.125 | 2.3 |
| `lamp.nmc_store_wall_e` | led | creekStore | 8.594, -2.125 | 2.3 |
| `lamp.nmc_fishing_gear_w` | incandescent | fishingGear | -2.656, -0.375 | 3.4 |
| `lamp.nmc_fishing_gear_c` | incandescent | fishingGear | 0, -0.375 | 3.4 |
| `lamp.nmc_fishing_gear_e` | incandescent | fishingGear | 2.656, -0.375 | 3.4 |
| `lamp.nmc_dealer_bay` | metalHalide | vehicleDealer | 5.5, -1.031 | 3.4 |

### Memory

| Building | Day picture | Overlays |
|---|---|---|
| boatGear | 0.65 MB, in place of the same | 0.73 MB |
| campPool | 0.86 MB, in place of the same | 0.35 MB |
| campPoolClosed | 0.86 MB, more | 0.73 MB |
| communityHall | 1.03 MB, in place of the same | 1.02 MB |
| creekCanopy | 1.81 MB, in place of the same | 1.10 MB |
| creekPylon | 0.13 MB, in place of the same | 0.14 MB |
| creekStore | 1.46 MB, in place of the same | 1.41 MB |
| fishPlant | 4.97 MB, in place of the same | 7.83 MB |
| fishingGear | 1.29 MB, in place of the same | 2.00 MB |
| gymHall | 0.85 MB, in place of the same | 1.09 MB |
| industrialShed | 1.32 MB, in place of the same | 1.94 MB |
| vehicleDealer | 0.83 MB, in place of the same | 0.94 MB |

Groups 1.2 MB, ground 2.0 MB, trailer roofs 0.4 MB. **Added in all: 23.7 MB** of the 45 MB asked for, at 4 bytes a pixel.

## What still reads wrong

- The finish turns up everywhere at the same strength. Seen side by side, the plant, the shed and the fishing gear roofs are plainly by one hand.
- The hall and the fishing gear roof have larger one-tone patches than before (the old ones were broken up by dotted lines, which is what was wrong with them).
- The flat roofs (the store, the canopy, the dealer) have a larger one-tone patch than before, where two sheets of one tone meet. The share of the commonest tone fell on all three.
- The gym hall's roof is the nearest to repeating itself: its two roof windows match. It passes, but only just.
- The pool's depth still changes in five steps, with uneven edges instead of three ruled ones. It is water by bands, not by blend.
- The pool at night is dark. The record has a lamp in the water; the game's light has to do that work.
- The ground sheets have few enough variants that a yard wider than about 40 m, such as the plant's, will show the same soft stain twice.
- The small lit box at the plant reads PACKERS where it read NORTH SHORE PACKERS: two-pixel letters do not fit the box twice. The full name is on the board right above.
- The trailers' walls and awnings still have today's frayed marks; only their roofs are new.
- The station's semi lane, bench, bin, picnic tables and lamp posts are still today's, and look older than what stands beside them.
- Where concrete meets asphalt the edge is ruled straight. True of a new forecourt, a little neat for an old one.

**The other outer scenes**, looked at on their review sheets and left alone:

| Scene | Same faults? |
|---|---|
| South shore | No. Dense, and the houses have patios and drives. Its two pools have the hard steps of water this one had. |
| Shore lane | The houses are good. The things in the yards stand singly at even distances, and each house stands on grass. |
| North creek | No. The best roofs out here. Its one steel barn roof has the plain full-length strips. |
| Town bridge | No. Lamps at even distances are right on a boardwalk. |
| The falls | Little is there yet: a lookout, rocks, a rail, a bench. |
| The landing | The shelter's small roof is one flat grey. |

## Questions for the director

1. **The hall's name board.** Blank, with a painted diamond at each end. What is it called?
2. **The flag.** The hall has a pole with nothing on it. Which flag, if any?
3. **The dealer's lit sign**, and **the shed's** and **the gym's** boards: blank but for a painted wheel, wrench and barbell. Names?
4. **Do the dealer, the shed and the gym hall get a place in town**, and where?
5. **The station's road sign has a blank price panel.** Prices, or does it stay blank?
6. **The plant's small lit box:** is PACKERS enough, or should the box go?
7. **The two wholesalers' boards** keep their plain words, BOAT GEAR WHOLESALE and FISHING GEAR WHOLESALE. Do these shops have names?
8. When does the camp shut the pool, and is the clothes line out all summer?
