'use strict';
/* THE LAND BETWEEN THE HOUSES: the three places for sale, the paths, every lamp with its fitting, the hay, the bus. Region metres, x east, y north. Ids never change.
   The lane ends at the landing stage (472, 120); the brook runs from x 645 eastward. No road or path of this region crosses it, so there is no bridge. */
const { bend, hash, near, along, lengthOf } = require('./lines.cjs');
const PATHS = [
  { id: 'path.hbm_beach', name: 'the way to the beach', cls: 'footpath', w: 1.3, line: bend([[330, 98], [334, 84], [338, 72]]) },
  { id: 'path.hbm_cliff_steps', name: 'from the steps up the cliff to the city’s edge', cls: 'footpath', w: 1.2, line: bend([[-700, 168], [-700, 185], [-712, 190], [-724, 204], [-738, 219]]) },
  { id: 'path.hbm_bight_lot', name: 'the cart track round the bight', cls: 'track', w: 2.3, line: bend([[473.4, 120.6], [480, 127.5], [494, 135], [511, 140.6], [527, 144], [541, 146.4], [556, 148.5]]) },
  { id: 'path.hbm_wood_lot', name: 'the track off the road', cls: 'track', w: 2.3, line: bend([[199.4, 201], [208, 200.4], [218, 199], [228, 200]]) },
  { id: 'path.hbm_lane_lot', name: 'the gap in the verge', cls: 'track', w: 2.3, line: bend([[371, 97], [372, 102]]) }];
/* nothing is built on them: a board without words, stakes at the corners, rough grass mown by nobody. No price anywhere. `keep` is what the trees leave free */
const LOTS = [
  { id: 'lot.hbm_bight_dock', name: 'the lot at the bight', at: [575, 156.5], size: [40, 30], faces: 'W', way: 'path.hbm_bight_lot', board: [552.6, 150.6], ground: 'an old woodlot grown over with grass, raspberry and fireweed; two stumps', stumps: [[566, 158], [588, 147]], why: 'quiet water in front, the wood at its back; a walk of three minutes to the nearest lamp',
    dock: { from: [571, 126], to: [571, 86], width: 1.8, head: [571, 84.5], rule: 'the one place a dock fits; it comes later, and only two stakes show it now' } },
  { id: 'lot.hbm_lane', name: 'the lot on the lane', at: [372, 109], size: [20, 16], faces: 'S', way: 'path.hbm_lane_lot', board: [367.6, 101.9], ground: 'rough meadow, level, the far hayfield behind it', stumps: [], why: 'neighbours on both sides, the beach path a minute away' },
  { id: 'lot.hbm_wood_edge', name: 'the lot at the wood’s edge', at: [240, 203], size: [24, 16], faces: 'W', way: 'path.hbm_wood_lot', board: [226.6, 203.2], ground: 'meadow at the edge of the spruce, the highest and driest of the three', stumps: [[249, 207]], why: 'by the road: the nearest to the ferry and the city' }];
/* LAMPS beyond the terminal's own (src/terminal.cjs LAMPS and APPROACH). fitting: what is drawn and carries the light */
const W = 'warm', lamp = (id, where, at, fitting, h, reach, colour = W) => ({ id: 'lamp.hbm_' + id, where, at, fitting, h, reach, colour });
const LAMPS = [
  lamp('road_4', 'road', [191, 121], 'mast', 7.5, 14), lamp('road_5', 'road', [211.4, 102.2], 'mast', 7.5, 14),
  ...[[238.6, 96.4], [263.6, 96.2], [297, 99.8], [326.6, 102], [362.4, 101.8], [391.6, 95.4], [420, 84], [446.6, 82.2], [457.4, 101.6]].map((p, i) => lamp('lane_' + (i + 1), 'lane', p, 'pole', 4.2, 9)),
  lamp('stage_bight', 'landing stage', [471.8, 114], 'pole', 4.4, 11), lamp('stage_cliff', 'landing stage', [-697.9, 186.4], 'pole', 4.4, 10),
  lamp('shelter', 'terminal', [134, 160.8], 'shelter', 2.25, 5) ];
/* HAY. The older field is half made: the west end already in cocks, the rest in swaths (painted on the ground by scenes/world.cjs), a wagon loading; the far field still stands */
const COCKS = (() => { const o = []; for (let cy = 24; cy < 38; cy++) for (let cx = 42; cx < 49; cx++) { const x = (cx + .5 + (hash(cx, cy, 108) - .5) * .5) * 5.2, y = (cy + .5 + (hash(cx, cy, 109) - .5) * .5) * 5; if (hash(cx, cy, 111) < .8 && x < 250) o.push([+x.toFixed(2), +y.toFixed(2)]); } return o; })();
const HAY = { cocks: COCKS, wagon: [[262.5, 150.5]], bales: [[259.2, 146.6], [331.6, 161], [246.4, 189.4]] };
/* THE BUS: it comes down from the city, goes round the drop-off loop the one way, stands at the shelter with its door to the walk, and goes back. */
const BUS = { id: 'vehicle.hbm_bus', stop: { id: 'stop.hbm_terminal', at: [133.5, 164.9], heading: 90, door: [134.4, 162.9], shelter: [134, 160.8] }, rule: 'one bus; it waits for the ferry and the ferry does not wait for it', length: 8.9, width: 2.46 };
module.exports = { PATHS, LOTS, LAMPS, HAY, BUS, KEEP: LOTS.map(l => [l.at[0], l.at[1], l.size[0] / 2 + 1, l.size[1] / 2 + 1]).concat([[571, 133, 2.4, 9]]), onPath: (x, y) => PATHS.reduce((a, p) => Math.min(a, near(p.line, x, y).d - p.w / 2), 99) };
