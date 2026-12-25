'use strict';
/* offer.cjs: the cargo pier on East Point's strait side, as an OFFER. Nothing here is in the region's plan, its lists or its bake: the region is whole without it.
   Everything is in East Point's own metres (world = own + (2380, -200)); x east, y north, 32 px both ways on the map. A thing W wide and D deep covers W x D * 0.643 of the map.
   Two sizes of the same pier, for the same ship. `small` is the one recommended and drawn: a short head and four posts. `long` is the pier in the words of the world chart: a face as long as the ship. */
const FACE = 242, SHIP = { hull: 'tanker', what: 'the longest ship there is, 110 m', L: 110, B: 17.4, draught: 6.5, keel: 1, middle: 312, bow: 'E' };
const OFFER = {
  deck: 3.4, face: FACE, root: [302, 200],
  ship: Object.assign(SHIP, { y: FACE + .4 + SHIP.B * .643 / 2, yTrue: FACE + .4 + SHIP.B / 2 }),
  /* one lane of gravel over the hill, off the island road; it leaves the hay on its west side and the farmhouse 15 m to the east */
  road: { id: 'lane.epw_pier', width: 4.2, surface: 'gravel', pts: [[303, 98], [301.4, 112], [300, 128], [299.6, 146], [300, 164], [301.4, 182], [302, 200]], z: [7.5, 8.1, 8.7, 8.2, 6.9, 5.1, 3.4], passing: { at: [297.4, 122], size: [4, 14] } },
  hay: [[244, 106], [297, 106], [295.6, 146], [297, 171], [240, 168]],
  trestle: { x: [299, 305], y: [200, 233], carriage: 3.6, walk: 1.2, bents: 9 },
  small: { head: [284, 322, 233, FACE], breast: [[274, 240.6], [344, 240.6]], posts: [[250, 236.6], [374, 236.6]], gangways: [[275.4, 284], [322, 342.6]] },
  long: { head: [250, 374, 233, FACE], road: 5.8 },
  dig: { box: [254, 370, FACE, 248], bed: -9.9, what: 'a strip along the face taken down by less than half a metre, so that the chart\'s 7.7 m of water at the lowest tide is there under the whole of her' },
  derrick: { at: [298, 238.4], mast: 11, boom: 19, slew: -24, lift: 52, lifts_t: 5 },
  hose: { at: [291.2, 240.9] }, hut: { at: [318.4, 236.8], size: [4, 3.6] },
  pipe: { pts: [[291.2, 240.9], [300.1, 233], [300.1, 200], [298.4, 164], [297.8, 128], [299.4, 101.6], [282, 101.4], [282, 66], [274, 60]], what: 'two pipes on the west side of the trestle, then in the ground: under the verge of the lane, under the hill road once, and down the low bank to two low tanks' },
  tanks: [{ at: [262, 60], across: 9, high: 4.6 }, { at: [274, 60], across: 9, high: 4.6 }],   // behind the net loft, under the low bank: from the hill road the bank hides them
  lane: { region: 'region.strait_west', middle: [[2400, 179], [3380, 90]], half: 45, note: 'the strait\'s own plan; world metres' } };
module.exports = OFFER;
