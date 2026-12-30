'use strict';
/* plans.cjs: where everything goes, in the region's plan metres (x east, y north).
   The game stands roots 32 px apart for each metre, north as well as east; only the inside of a picture is squashed (sin 40).
   So a concrete bay, 128 x 72 px, takes 4 x 2.25 m of the map, and a sheet of asphalt, 256 x 144 px, takes 8 x 4.5 m.
   ground: [piece, x, y] by the piece's middle, in drawing order. things: [what, x, y] by the root. A thing named SetPiece_x is
   today's own picture, kept (its new place is noted in the intake document where it moved). winter: more ground, laid last. */
const range = (a, b, s) => { const o = []; for (let v = a; v < b - 1e-6; v += s) o.push(+v.toFixed(3)); return o; };
const field = (key, x0, y0, nx, ny, w, h) => { const o = []; for (let j = 0; j < ny; j++) for (let i = 0; i < nx; i++) o.push([key, +(x0 + (i + 0.5) * w).toFixed(3), +(y0 + (j + 0.5) * h).toFixed(3)]); return o; };
/* a sealed yard: three plain sheets turn about, the mended one only where asked, so nothing comes round in one screen */
const tarmac = (x0, y0, nx, ny, mended) => { const o = field('asphaltA', x0, y0, nx, ny, 8, 4.5); o.forEach((g, i) => { g[0] = mended.includes(i) ? 'asphaltB' : ['asphaltD', 'asphaltA', 'asphaltC', 'asphaltD', 'asphaltD'][(i * 2 + (i / nx | 0) * 3) % 5]; }); return o; };
/* concrete bays: plain, but for the ones named by number */
const bays = (x0, y0, nx, ny, odd) => { const o = field('slabP', x0, y0, nx, ny, 4, 2.25); for (const i in odd) o[i][0] = odd[i]; return o; };
const sides = (x0, x1, y0, y1) => range(y0, y1, 4.5).flatMap(y => [['asphaltEdgeW', x0 - 0.4, y + 2.25], ['asphaltEdgeE', x1 + 0.4, y + 2.25]]);

const wharfRoad = { y: 92, half: 2.9 }, route91 = { x: -177.4, half: 2.9 };
/* The road network (NineMileCreekRoadNetwork.json, forecourt) already paves this lot: asphalt, the pump pad, the store's walk and the eight
   stalls. The surfaces below stand on the same lines. Where that paving is laid, leave out the pieces named in PAVED and keep the rest. */
const PAVED = ['asphaltA', 'asphaltB', 'asphaltC', 'asphaltD', 'slabP', 'slabA', 'slabB', 'slabC', 'asphaltEdgeW', 'asphaltEdgeE', 'baysPaint'];
const station = { skipWherePaved: PAVED, name: 'Creek Service', buildings: [['creekStore', -155, 139], ['creekCanopy', -154, 111], ['creekPylon', -168.8, 98.6]], roads: [wharfRoad, route91],
  ground: [...tarmac(-170, 95.4, 4, 8, [9, 28]), ...bays(-168, 100.3, 7, 8, { 4: 'slabC', 12: 'slabA', 20: 'slabB', 23: 'slabA', 33: 'slabA', 38: 'slabC' }), ...bays(-170, 131.2, 8, 2, { 1: 'slabA', 6: 'slabB', 10: 'slabA' }), ...sides(-170, -138, 95.4, 131.4),
    ...range(-170, -138, 4).map(x => ['kerb', x + 2, 131.1]), ['kerb', -168, 95.4], ['kerbRamp', -164, 95.2], ['kerbRamp', -160, 95.2], ['kerbRed', -156, 95.4], ['kerbRed', -152, 95.4], ['kerbRamp', -148, 95.2], ['kerbRamp', -144, 95.2], ['kerb', -140, 95.4],
    ['baysPaint', -160.2, 129.4], ['baysPaint', -149.7, 129.4], ...range(-166, -142, 4).map(x => ['trenchDrain', x + 2, 125.6]), ['manhole', -141.4, 122.4], ['drain', -141.2, 101.2], ['arrowPaint', -162, 98.2],
    ['oilA', -158.4, 107.8], ['oilA', -149.9, 109.6], ['oilB', -160.3, 127.9], ['oilB', -147.2, 128.4], ['tyresTurn', -160.2, 100.2], ['tyresTurn', -144.6, 100.4], ['tyresStraight', -156.2, 100.4], ['puddleA', -142.2, 127.4], ['puddleB', -166.4, 102.8], ['earthTrack', -171.4, 133.6], ['earthTrack', -167.6, 134]],
  things: [['iceAndJugs', -162.3, 134.1], ['propaneCage', -166.4, 134.3], ['SetPiece_bench', -159.3, 134.3], ['SetPiece_bin', -151.4, 134.3], ['firewood', -147.4, 134.1], ['airCorner', -142.2, 134.3], ['SetPiece_vacuum', -140.4, 137.6], ['SetPiece_dumpster', -140.8, 143.9], ['SetPiece_picnic', -172.2, 137.5], ['SetPiece_lampPole', -171.4, 118.2], ['SetPiece_lampPole', -136.6, 118.6], ...range(-164.1, -145, 2.6).map(x => ['SetPiece_wheelStop', x, 130.35])],
  // Eastbound fuel aisle at 121.3 m, 3.2 m clear through the ploughed edge.
  winter: [...range(-170, -138, 8).map(x => ['snowEdgeN', x + 4, 130.7]), ...range(95.4, 131, 4.5).flatMap(y => [['snowEdgeE', -169.2, y + 2.25], ...(y < 122.9 && y + 4.5 > 119.7 ? [] : [['snowEdgeW', -138.8, y + 2.25]])]), ['snowEdgeN', -154, 96.1], ['snowEdgeS', -166, 135.4], ['snowEdgeS', -142, 135.4], ['snowPatchA', -145.4, 126.8], ['snowPatchA', -161, 125.4], ['snowPatchB', -154.2, 101.4], ['snowPatchB', -142.6, 109.2], ['snowPatchB', -166, 108], ['snowTracks', -161, 124.6], ['shovelledPath', -155, 132.4], ['ploughHeapL', -166.4, 127.4], ['ploughHeapL', -141.4, 113.6], ['ploughHeapS', -140.4, 97.6]] };

/* the plant's front wall meets the ground at y -49.3, its steps end at -49.8; the dock roof hangs to x -238 on the east side */
const plant = { name: 'North Shore Packers', buildings: [['fishPlant', -265, -40]], roads: [],
  ground: [...tarmac(-293, -62.8, 8, 3, [10, 21]), ...tarmac(-241.4, -49.3, 3, 6, [7]), ...range(-293, -229, 8).map(x => ['asphaltEdgeS', x + 4, -63]), ...range(-62.8, -49.5, 4.5).map(y => ['asphaltEdgeW', -293.4, y + 2.25]), ...range(-62.8, -49.5, 4.5).map(y => ['asphaltEdgeE', -228.6, y + 2.25]), ...range(-49.3, -22.5, 4.5).map(y => ['asphaltEdgeE', -217, y + 2.25]), ['asphaltEdgeS', -225.4, -49.5], ...range(-241.4, -218, 8).map(x => ['asphaltEdgeN', x + 4, -22.1]),
    ...bays(-241.4, -45, 2, 7, { 1: 'slabB', 4: 'slabA', 6: 'slabC', 11: 'slabA' }), ...bays(-291, -52.05, 4, 1, { 2: 'slabA' }), ['wetConcrete', -276.4, -51.8], ['drain', -273.6, -53], ['hatchPaint', -285.9, -54.4], ['forkliftBay', -258, -53.2], ['baysPaint', -250, -57.4], ['tyresTurn', -270.4, -57.2], ['tyresTurn', -232, -46.8], ['tyresStraight', -285, -58.6], ['tyresStraight', -231.4, -36], ['oilB', -257.4, -53], ['oilB', -268, -60], ['oilB', -228.8, -39], ['puddleA', -259.4, -60], ['puddleB', -223, -44], ['manhole', -255, -52.8]],
  things: [['toteStacks', -290.6, -50.4], ['palletCorner', -290.4, -55.2], ['washDown', -276.4, -50.2], ['smokeBreak', -267.8, -50.3], ['bottleCage', -262.6, -50.2], ['palletCorner', -235.8, -44.2], ['toteStacks', -235.6, -30.2], ['fenceRun', -289, -62.7], ['fenceHung', -281, -62.7], ['fenceRun', -273, -62.7], ['fenceRun', -265, -62.7], ['fenceRun', -257, -62.7]],
  winter: [...range(-293, -245, 8).map(x => ['snowEdgeN', x + 4, -62.2]), ...range(-49.3, -26, 4.5).map(y => ['snowEdgeW', -218, y + 2.25]), ['snowPatchA', -277, -57.6], ['snowPatchB', -266.5, -56.6], ['snowPatchA', -246, -54], ['snowPatchB', -231, -41], ['snowTracks', -279, -57.6], ['ploughHeapL', -274, -61], ['ploughHeapL', -238, -61.4], ['ploughHeapS', -219.6, -47.6], ['shovelledPath', -245, -51]] };

/* the lot's rail runs x -161.5 to -144.5, y 53.5 to 70.3, its gate in the west rail at y 62.8; the front door is in the west wall at
   (-159, 62.8). The south wall meets the ground at y 56.5. The town's own walk (walk.nmc_parish_hall) leaves from (-152, 71). */
const hall = { name: 'the community hall', buildings: [['communityHall', -153, 62.5]], roads: [],
  ground: [['gravelApron', -166.4, 62.2], ['pathFlags', -160.8, 62.8], ['pathFlags', -163.2, 62.8]],
  things: [['hallNotice', -164.9, 65.2], ['hallBikes', -164.7, 59.7], ['hallFlagpole', -167.4, 56.4], ['hallFlowers', -156.9, 56], ['hallChairs', -152.8, 56.2], ['hallFlowersB', -149, 56.1]],
  winter: [['ploughHeapS', -167.6, 59.6], ['ploughHeapS', -167.8, 65.2], ['snowPatchB', -163.4, 63.6]] };
/* yards for the ones that stand elsewhere, or nowhere yet: measured from the building's own root, at (0, 0) */
const boatYard = { name: 'boat gear', local: true, buildings: [['boatGear', 0, 0]], roads: [], ground: [['gravelA', 10.4, -1.2], ['gravelEdgeN', 10.4, 1.3], ['gravelEdgeS', 10.4, -3.7], ['gravelEdgeE', 14.8, -1.2]],
  things: [['skiffOnTrailer', 9.4, 0.2], ['outboardStand', 8.2, -2.6], ['mooringGear', 12.2, -2.8]], winter: [['snowEdgeS', 10.4, 0.5], ['ploughHeapS', 13.4, -0.4]] };
const fishingYard = { name: 'fishing gear', local: true, buildings: [['fishingGear', 0, 0]], roads: [], ground: [...field('gravelA', -13, -9.85, 4, 1, 8, 4.5), ...range(-13, 19, 8).map(x => ['gravelEdgeS', x + 4, -10.1]), ['gravelEdgeW', -13.4, -7.6], ['gravelEdgeE', 19.4, -7.6], ['tyresTurn', -3.4, -8], ['oilB', -5, -7.4], ['puddleB', 9.6, -8.6], ['earthTrack', 2, -6]],
  things: [['potPile', 12, -7.1], ['ropeAndHooks', 16.4, -5.8], ['potPile', -11.6, -5.8], ['mooringGear', -11.2, -8.6]], winter: [['snowEdgeN', -9, -9.4], ['snowEdgeN', 7, -9.4], ['snowEdgeN', 15, -9.4], ['snowPatchB', 5.4, -7.4], ['ploughHeapL', 14.4, -8.6]] };
const dealerYard = { name: 'the vehicle dealer', local: true, buildings: [['vehicleDealer', 0, 0]], roads: [], ground: [...tarmac(-16, -12.6, 4, 2, [5]), ...range(-16, 16, 8).map(x => ['asphaltEdgeS', x + 4, -12.8]), ...sides(-16, 16, -12.6, -3.6), ['baysPaint', -10.4, -10], ['baysPaint', 0.1, -10], ['arrowPaint', 9.6, -7.8], ['oilB', 5.6, -5.4]],
  things: [['dealerFront', -11.2, -3.9], ['pennantLine', -9.6, -11.5], ['pennantLine', -1.6, -11.5]], winter: [['snowEdgeE', -15.2, -5.9], ['snowEdgeE', -15.2, -10.4], ['snowEdgeW', 15.2, -5.9], ['snowPatchB', 7.4, -8.6], ['ploughHeapL', 11.8, -11]] };
const shedYard = { name: 'the industrial shed', local: true, buildings: [['industrialShed', 0, 0]], roads: [], ground: [...range(-13.4, -4.5, 4.5).flatMap(y => [['gravelA', -12, y + 2.25], ['asphaltD', -4, y + 2.25], [y < -10 ? 'asphaltB' : 'asphaltD', 4, y + 2.25], ['gravelA', 12, y + 2.25], ['gravelEdgeW', -16.4, y + 2.25], ['gravelEdgeE', 16.4, y + 2.25]]), ['gravelEdgeS', -12, -13.6], ['asphaltEdgeS', -4, -13.6], ['asphaltEdgeS', 4, -13.6], ['gravelEdgeS', 12, -13.6], ['tyresStraight', -2.8, -9.2], ['oilB', -9, -7.6], ['oilB', -12.6, -8.8], ['puddleA', 11, -11.4]],
  things: [['truckInPieces', -9.6, -6.4], ['drumsAndScrap', 13, -5.6], ['palletCorner', 13.2, -8.4]], winter: [['snowEdgeN', 4, -12.8], ['snowEdgeN', 12, -12.8], ['ploughHeapL', 4.6, -9], ['snowPatchA', -11.6, -11]] };
/* four households in Loop A. Their trailers, awnings and chairs stay where the record has them: the
   family and the paddlers live on the north side of theirs, so that is where their things are. */
const camp = { name: 'the campground', buildings: [['campPool', -37, -79.5]], roads: [], ground: [], things: [['campTable', 4.6, -62.2], ['campWash', -18, -53.2], ['campBoater', -17.4, -63.9], ['campAnglers', 12.4, -94.8]], winter: [], closedInWinter: { campPool: 'campPoolClosed' } };
module.exports = { station, plant, hall, boatYard, fishingYard, dealerYard, shedYard, camp, range, field, tarmac, bays, sides };
