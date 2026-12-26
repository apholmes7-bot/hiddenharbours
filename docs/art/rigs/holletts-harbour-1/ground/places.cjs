'use strict';
/* HOLLETT'S HARBOUR, the plan as data, set out by hand. Region metres: x east, y north, centre (0, 0). Heights in metres about mean sea level.
   build.cjs makes the ground files and plan.json from this; the scenes, the pictures, the lists and the checks read the same numbers.
   On the map a metre is 32 px both ways. A piece carries its own squash, so a thing W x D true metres covers W x D * 0.643 on the map.
   Every line of rock here is a LIP: where the rock drops to the south, its face hangs from the line and takes 0.766 m of map for every metre it falls (field.cjs). */
const P = module.exports = {}, edge = require('./gannet-head-edge.json');
P.SIZE = [800, 560]; P.X0 = -400; P.Y1 = 280; P.PER = 2; P.RANGE = [-64, 64]; P.TIDE = 2.2; P.PICTURE_TIDE = 1.1; P.ORIGIN = [4040, 2480]; P.DEPTH = 0.643; P.UP = 0.766;
P.frame = { rect: [3640, 2200, 4440, 2760], gannet_head: [3320, 1100, 4720, 2200] };
/* the bed along the sea door is the world chart's own row, but for one stretch: from x -262 to -168 the chart has the foot of a shore that is not there in this plan. It would lie along the line as a shoal
   with two metres over it, so there the bed is let down to 12 m */
P.seam = { x0: edge.x0, step: edge.step, let_down: { x: [-262, -168], above: -16, by: .34 } }; P.seam.bed = edge.bed.map((z, i) => { const x = edge.x0 + i * edge.step, q = P.seam.let_down; return x > q.x[0] && x < q.x[1] && z > q.above ? Math.round((q.above + (z - q.above) * q.by) * 1e3) / 1e3 : z; });
/* where the swell does not come, in the game's own terms: the middle and the half size of a box, and how far outside it the swell takes to be whole again. All the water behind the gap lies in it and none of the open coast */
P.shelter = { middle: [-34, 100], half: [128, 74], share: 0, feather: 30 };

/* ---- the lip of the land. From the west edge along the open cliffs, in through the gap, round the bowl, back by the Black Wall, and east ---- */
P.coast = [
  [-401, 28], [-372, 22], [-352, 30], [-330, 18], [-306, 4], [-284, 8], [-268, 24], [-250, 36], [-226, 30], [-210, 14], [-190, 0], [-164, -6], [-140, 2], [-124, 16], [-104, 21], [-86, 9], [-62, -4], [-36, -9], [-10, -13], [14, -13], [28, -13.8], [38, -13.2], [42.6, -14],
  /* the gap, west side: a nose of rock that stands out to sea with the light on its end, a wet cleft behind it, the second tooth, another cleft, and the third. Each lip runs across the way in, so
     each hangs a whole black face, and none stands level with one on the other side: whoever steers in has rock before the bow, first to the one hand and then to the other.
     Then the inside corner, and the back of the west head, which shows its top only */
  [42.2, -18.6], [43.1, -23], [42.8, -27.6], [46.4, -29.2], [50.2, -29.4], [53.7, -28.6], [53.9, -27], [52.8, -25.2], [53.5, -23.4], [53, -21.2], [50.8, -19.8], [47.4, -19.2], [46.4, -15.2], [47, -10.6], [46.6, -7.2], [49.4, -6.6], [52.4, -5.2], [52.8, -2.6], [52.2, .4], [52.5, 3], [51.4, 6.2], [48, 7.8], [43.8, 9], [42.6, 12.4], [43.6, 16.8], [43, 20], [46.8, 22], [47.2, 24], [45, 26.4], [34, 33], [20, 39], [6, 46], [-8, 55], [-18, 62], [-24, 69], [-32, 80], [-46, 88], [-64, 90], [-86, 88], [-106, 92], [-124, 96], [-144, 97], [-150, 98.4], [-153.2, 100.6], [-151.6, 103],
  /* the village shore, west to east */
  [-151.8, 108.4], [-154, 110.4], [-153, 113.2], [-150, 114.8], [-149.4, 117.6], [-138, 119], [-126, 121.5], [-124.6, 124], [-122.6, 126.4], [-125.2, 129], [-124.8, 132], [-122.4, 134.6], [-112, 136.6], [-104, 138], [-102, 140.8], [-104.8, 143.4], [-104, 146.4], [-101.4, 148.6], [-101.8, 151], [-88, 155], [-72, 161], [-54, 167], [-38, 170], [-18, 173], [2, 174.5], [40, 174.5], [72, 174], [79.6, 170.6], [83.6, 167.4], [84.2, 163.4], [88.6, 161.2], [90.2, 157], [87.8, 153.4], [89.6, 150.8],
  /* the east end of the bowl and the back of the Black Wall */
  [88, 148], [80, 138], [64, 130], [48, 126], [30, 122], [16, 119], [6, 116], [-3, 114], [-9, 110],
  /* the corner: low rock, then the wall itself */
  [-10.4, 104], [-10, 96.4], [-5, 91.4], [3, 88.6], [12, 87], [22, 81.6], [38, 75.6], [54, 71], [70, 66], [84, 59], [92, 50],
  /* the elbow's east side and the gap's, broken the same way */
  [91, 41], [86.4, 34.4], [81, 30.4], [75, 27.4], [71.6, 23.6], [72.2, 20.6], [71.4, 17.6], [74.4, 15.6], [80.6, 14.2], [81.4, 9], [80.4, 4.4], [76.4, 3.4], [71.8, 2], [71.1, -1.2], [72.2, -3.4], [71, -5.4], [70.9, -8.6], [75.4, -10], [81.4, -11], [82.2, -17], [81.4, -22.6], [76, -22.9], [71.4, -23.2], [69.7, -24.6], [70.6, -26.4], [69.3, -28.2], [74.6, -29.4], [80, -30.4], [88, -31], [104, -29], [126, -20], [148, -8], [164, -4.6], [170, -6], [176, -6.8], [183, -7.4], [188, -10], [196, -12], [220, -22], [246, -18], [268, 0], [290, 10], [316, 4], [340, -10], [366, -14], [384, -2], [401, 4],
  [401, 281], [-401, 281]];
P.gate = [[34, -44], [94, -44], [94, 32], [34, 32]];
P.village = [[-196, 96], [-196, 248], [112, 248], [112, 112], [30, 112], [30, 84], [-16, 84], [-60, 92]];

/* ---- the shelves: flat rock, where the rock allows a house. z: how high; later ones win ---- */
P.shelves = [
  /* the west head, for the light */
  { id: 'shelf.hol_light', shore: true, poly: [[0, -11.4], [14, -11], [28, -12.6], [39, -12.2], [48, -11.4], [48, 1], [55, 2.4], [55, 9], [24, 14], [0, 10]], z: 14 },
  { id: 'shelf.hol_nose', shore: true, poly: [[41, -11], [41, -31], [56, -31], [56, -18], [48, -18], [48, -11]], z: 13.2, rough: .2 },
  /* the buttresses of the gap */
  { id: 'shelf.hol_tooth_w', shore: true, poly: [[45.6, -11.4], [55, -9], [55, 2.4], [48, 1]], z: 11.6 }, { id: 'shelf.hol_tooth_w2', shore: true, poly: [[38, 18], [44, 16], [50, 20], [49, 27], [42, 31], [37, 26]], z: 11.4 },
  { id: 'shelf.hol_tooth_e', shore: true, poly: [[68, -33], [84, -33], [90, -29.4], [88.6, -26], [91, -22.6], [86, -20.4], [68, -21]], z: 10.6 }, { id: 'shelf.hol_tooth_e2', shore: true, poly: [[69, -12], [83, -13], [87, -11], [90.6, -8.4], [88.4, -3.6], [91.4, .2], [89, 5.4], [69, 5.4]], z: 15 }, { id: 'shelf.hol_tooth_e3', shore: true, poly: [[69, 17], [80, 12.4], [89, 12], [91.6, 15.4], [89.4, 18.8], [92, 23], [89, 27], [74, 28]], z: 12.4 },
  /* the lookout: a low shelf at the foot of the cliff */
  { id: 'shelf.hol_lookout', shore: true, poly: [[165, -14], [191, -14], [185, -2.6], [179, -.4], [171, -1]], z: 3.4, rough: .2 },
  /* at the water */
  { id: 'shelf.hol_yard', poly: [[-186, 102], [-176, 100.6], [-150, 97], [-146, 113], [-149, 131], [-152, 140], [-170, 140], [-184, 130], [-191, 116]], shore: true, z: 3.4, rough: .16 },
  { id: 'shelf.hol_shore_a', shore: true, poly: [[-156, 112], [-138, 114], [-120, 116], [-118, 130], [-120, 134], [-122, 144], [-142, 142], [-157, 139], [-160, 130]], z: 3.4, rough: .2 },
  { id: 'shelf.hol_shore_b', shore: true, poly: [[-128, 129], [-112, 131], [-98, 133], [-97, 148], [-101, 151], [-101, 160], [-118, 160], [-131, 156], [-130, 142]], z: 3.4, rough: .2 },
  { id: 'shelf.hol_shore_c', shore: true, poly: [[-108, 145], [-102, 146], [-88, 150], [-72, 156], [-54, 162], [-38, 165], [-18, 168], [4, 169], [8, 194], [-20, 193], [-40, 190], [-56, 187], [-74, 181], [-90, 175], [-110, 170]], z: 3.4, rough: .2 },
  { id: 'shelf.hol_wharf', shore: true, poly: [[0, 170], [40, 170], [72, 169], [88, 156], [94, 158], [99, 168], [101, 180], [94, 188], [78, 190.6], [58, 190], [34, 191.4], [30, 196], [0, 195]], z: 3.4, rough: .12 },
  /* the corner under the Black Wall: the first houses */
  { id: 'shelf.hol_corner_low', shore: true, poly: [[-20, 108], [-18, 93], [-8, 84], [3, 80], [12.6, 79], [16, 90], [15, 98], [6, 103], [0, 108], [-6, 112], [-11, 110]], z: 3.4, rough: .2 },
  { id: 'shelf.hol_corner', poly: [[-3, 103.4], [4, 98.6], [14, 94.8], [21, 93.4], [25, 98], [26, 107], [17, 115], [2, 115.4], [-3, 111]], z: 8, rough: .2 },
  /* the middle shelf, where most of the houses are */
  { id: 'shelf.hol_mid_a', poly: [[-172, 135.4], [-164, 133.6], [-150, 136], [-127, 139], [-125.8, 143.4], [-125.6, 152.6], [-121, 154.8], [-121, 158], [-140, 160], [-166, 158], [-176, 148]], z: 8, rough: .2 },
  { id: 'shelf.hol_mid_b', poly: [[-131, 152.2], [-117, 153.4], [-105, 155], [-101, 163], [-101, 178], [-118, 176], [-132, 172], [-134, 160]], z: 7.7, rough: .2 },
  { id: 'shelf.hol_mid_c', poly: [[-109, 164.6], [-104, 166], [-90, 170.4], [-74, 176.4], [-56, 182.4], [-40, 185.4], [-20, 188.4], [2, 190.4], [30, 191.8], [37, 197], [35, 211], [2, 211], [-20, 209], [-42, 206], [-58, 203], [-76, 197], [-92, 191], [-111, 188], [-113, 174]], z: 8, rough: .2 },
  /* the upper shelf */
  { id: 'shelf.hol_high_a', poly: [[-178, 156], [-168, 152.4], [-150, 154.4], [-130, 155.6], [-129, 162.8], [-124, 164.6], [-122.6, 170], [-122, 176], [-150, 172], [-172, 171], [-182, 164]], z: 12.3, rough: .3 },
  { id: 'shelf.hol_high_b', poly: [[-133, 167.6], [-124, 169], [-109.8, 171.6], [-108.6, 176.3], [-102, 181], [-102, 192], [-118, 190], [-130, 184], [-137, 176]], z: 12.1, rough: .3 },
  { id: 'shelf.hol_high_c', poly: [[-109, 182.4], [-92, 186.6], [-76, 192.4], [-58, 198.4], [-42, 201.4], [-20, 204.4], [2, 206.4], [30, 207.6], [38, 212], [36, 226], [-10, 227], [-34, 224], [-46, 216], [-62, 212], [-80, 207], [-98, 202], [-113, 194]], z: 12.3, rough: .3 },
  { id: 'shelf.hol_wind', poly: [[-131, 78], [-108, 75.6], [-88, 74], [-86, 81], [-106, 84], [-130, 85.6]], z: 10.8, rough: .3 },
  { id: 'shelf.hol_church', poly: [[-34, 223], [-26, 220.8], [-8, 222.4], [22, 222.6], [34, 226], [37, 236], [28, 243], [-10, 245], [-30, 241], [-37, 232]], z: 16, rough: .24 },
  /* low rock at the sea: the seals', and the black beach */
  { id: 'shelf.hol_flat_rocks', poly: [[-126, 14], [-104, 19], [-86, 7], [-82, 14], [-88, 26], [-118, 27]], z: 1.5, rough: 1 },
  { id: 'shelf.hol_black_beach', poly: [[266, -2], [290, 8], [318, 3], [314, 16], [288, 22], [270, 14]], z: 1.7, rough: .3, fall: { y: 12, per: .1 } }];

P.hills = [{ at: [204, 74], r: [58, 44], up: 12 }, { at: [318, 172], r: [70, 50], up: 9 }, { at: [150, 214], r: [50, 34], up: 5 }, { at: [-262, 104], r: [52, 44], up: 8 }, { at: [-336, 206], r: [60, 42], up: 9 }, { at: [-206, 236], r: [50, 32], up: 6 }, { at: [-40, 262], r: [120, 22], up: 5 }, { at: [60, 92], r: [26, 14], up: 1.5 }, { at: [40, 150], r: [70, 30], up: -3 }, { at: [-80, 86], r: [80, 12], up: -5 }, { at: [36, 116], r: [44, 9], up: -5 }];
P.hollows = [ // sheltered ground: peat, wet, bent fir
  { id: 'hollow.hol_west', poly: [[-240, 168], [-206, 160], [-196, 182], [-214, 200], [-246, 194]], z: 11 }, { id: 'hollow.hol_far_west', poly: [[-372, 120], [-326, 112], [-310, 136], [-340, 152], [-376, 146]], z: 9 },
  { id: 'hollow.hol_east', poly: [[116, 134], [146, 126], [160, 144], [142, 160], [118, 156]], z: 8 }, { id: 'hollow.hol_far_east', poly: [[250, 122], [296, 112], [312, 132], [284, 150], [252, 144]], z: 12 }, { id: 'hollow.hol_garden', poly: [[-200, 128], [-178, 132], [-176, 148], [-198, 150]], z: 9 }];
P.ponds = [
  { id: 'pond.hol_well', name: 'the well pond', c: [-66, 236], r: [17, 8], surface: 15.4, bed: 13.4, what: 'the village\'s water. Two pails and a hoop' },
  { id: 'pond.hol_gull', name: 'the gull pond', c: [118, 210], r: [24, 11], surface: 15.2, bed: 12.8, what: 'gulls wash the salt off here; skating from January' },
  { id: 'pond.hol_west', name: 'the long pond', c: [-298, 158], r: [34, 9], surface: 11.6, bed: 9.4, what: 'cotton grass round it' },
  { id: 'pond.hol_east', name: 'the lookout pond', c: [262, 92], r: [15, 8], surface: 16.2, bed: 14.8, what: 'small, black and cold' }];
P.woods = [
  { id: 'wood.hol_west', kind: 'stunted fir, waist to head high, combed by the wind', poly: [[-238, 170], [-208, 163], [-199, 182], [-215, 197], [-243, 192]] }, { id: 'wood.hol_far_west', kind: 'the same', poly: [[-370, 122], [-328, 115], [-314, 135], [-341, 149], [-373, 144]] },
  { id: 'wood.hol_east', kind: 'the same', poly: [[119, 136], [145, 129], [157, 144], [141, 157], [121, 154]] }, { id: 'wood.hol_far_east', kind: 'the same', poly: [[254, 124], [294, 115], [308, 132], [283, 147], [256, 142]] }];

/* ---- the sea bed: deep water, and where it is given a number ---- */
const ring = (x, y, r, n = 24) => Array.from({ length: n }, (_, i) => [+(x + r * Math.cos(i / n * 2 * Math.PI)).toFixed(2), +(y + r * Math.sin(i / n * 2 * Math.PI)).toFixed(2)]);
P.waters = [
  { id: 'water.hol_gap', name: 'the gap', poly: [[46, -70], [78, -70], [78, 24], [46, 24]], bed: -15, side: 5 },
  { id: 'water.hol_elbow', name: 'the elbow, under the Black Wall', poly: [[46, 16], [76, 16], [92, 42], [84, 52], [54, 62], [22, 73], [4, 80], [-16, 64], [6, 46], [34, 33]], bed: -14, side: 4 },
  { id: 'water.hol_bowl', name: 'the bowl', poly: [[-152, 98], [-124, 96], [-86, 88], [-46, 88], [-24, 69], [-12, 60], [6, 78], [-12, 100], [-10, 112], [30, 122], [80, 138], [90, 158], [72, 174], [-18, 173], [-54, 167], [-102, 151], [-126, 121], [-152, 117]], bed: -5.6, side: 9 },
  { id: 'water.hol_sill', name: 'the second narrows', poly: [[-16, 60], [6, 78], [-8, 94], [-14, 108], [-52, 108], [-34, 84]], bed: -10, side: 3.4 },
  { id: 'water.hol_turn', name: 'the turning place', poly: ring(-39, 126.5, 37), bed: -8.8, side: 3 },
  { id: 'water.hol_berth', name: 'the packet\'s water', poly: [[-14, 168], [80, 168], [83, 152], [74, 143], [40, 138], [-14, 134]], bed: -8.6, side: 1.2 },
  { id: 'water.hol_ground', name: 'the anchoring ground', poly: ring(262, -160, 60), bed: -24, side: 5, rough: .3 },
  { id: 'water.hol_berg', name: 'where the ice mountain has grounded', poly: ring(-214, -152, 34), bed: -30, side: 5, rough: .2 }];
P.shoals = [
  { id: 'rock.hol_seal', name: 'the seal rock', at: [134, -64], r: [13, 7], top: 1.9, foot: -24, what: 'dry but at the highest tides and in a storm; the swell goes white on it' },
  { id: 'rock.hol_sister', name: 'its sister', at: [156, -76], r: [7, 4], top: .7, foot: -24, what: 'covers at half tide' },
  { id: 'rock.hol_hidden_rock', name: 'the hidden rock', at: [-52, -70], r: [9, 6], top: -2.7, foot: -22, what: 'never dry; it breaks in any swell and says where it is' }];

/* ---- the way in ---- */
P.way = { id: 'way.hol_in', what: 'from Gannet Head\'s water to the wharf', bed: -7.6, pts: [[60.8, -281], [60.8, -120], [61.2, -40], [60.8, -12], [59.6, .4], [58, 14.6], [52.8, 27.9], [44.4, 39.3], [33.3, 48], [20, 55.6], [6, 63.4], [-7, 72.4], [-18, 84], [-27, 98], [-33, 112], [-39, 126.5]] };
P.anchorage = { id: 'anchorage.hol_outer', at: [262, -160], swing: 118, buoy: 'mooring.hol_outer', what: 'ships that do not fit: they lie to the big buoy, or to their own anchor beside it, and wait for the lighters. Open to the south: nobody lies here in a gale from that side' };

/* ---- built floors. A deck is level; a boardwalk runs square, in lengths of 2 and 4 m, with stairs where it climbs ---- */
const D = (id, x0, x1, y0, y1, z, what) => ({ id: 'deck.hol_' + id, poly: [[x0, y0], [x1, y0], [x1, y1], [x0, y1]], z, what });
const STAGE = { stage_1: [-139, 116.4], stage_2: [-111.4, 133.6], stage_3: [-90, 151.8], stage_4: [-69, 158.4], stage_5: [-46, 166], stage_6: [0.5, 87] };
P.stages = Object.entries(STAGE).map(([k, [x, y]]) => ({ id: 'stage.hol_' + k.slice(6), lot: 'lot.hol_' + k, head: [x, +(y - 2.6).toFixed(2)], z: 3.3 }));
P.decks = [D('wharf', 4, 76, 168, 175.4, 3.4, 'the wharf: government plain, planks on round piles')]
  .concat(Object.entries(STAGE).map(([k, [x, y]]) => D(k, x - 4, x + 4, y - 2.6, y + 4.2, 3.3, 'the stage\'s floor and its head')));
const W = (id, name, pts, z, o) => Object.assign({ id: 'walk.hol_' + id, name, width: 1.8, pts, z }, o);
P.walks = [
  W('low_a', 'the lower walk: from the yard past the first stage', [[-160, 123], [-123, 123], [-123, 140.2], [-99.6, 140.2], [-99.6, 158.6], [-84, 158.6], [-84, 165.8], [-62.4, 165.8], [-62.4, 172.4], [-36, 172.4], [-36, 176.6], [5, 176.6]], 3.6),
  W('mid_a', 'the middle walk: before and behind the houses', [[-166, 143], [-126.8, 143], [-126.8, 158.8], [-106.8, 158.8], [-106.8, 172.4], [-88, 172.4], [-88, 178.4], [-72, 178.4], [-72, 184.8], [-54, 184.8], [-54, 188.2], [-34, 188.2], [-34, 191], [-9, 191], [-9, 193], [26, 193]], 8.2),
  W('stair_a', 'the first stair', [[-133, 123], [-133, 131.4], [-133, 138.6], [-133, 143]], [3.6, 3.6, 8.2, 8.2]),
  W('stair_b', 'the second stair', [[-109.6, 140.2], [-109.6, 147.8], [-109.6, 155], [-109.6, 158.8]], [3.6, 3.6, 8.2, 8.2]),
  W('stair_c', 'the stage stair', [[-77, 165.8], [-77, 168.2], [-77, 175.4], [-77, 178.4]], [3.6, 3.6, 8.2, 8.2]),
  W('stair_d', 'the shop stair', [[-13, 176.6], [-13, 182], [-13, 189.2], [-13, 191]], [3.6, 3.6, 8.2, 8.2]),
  W('stair_e', 'the school stair', [[-51, 188.2], [-51, 193], [-51, 199.6], [-51, 202.4]], [8.2, 8.2, 12.5, 12.5]),
  W('stair_f', 'the west stair', [[-141, 143], [-141, 148.4], [-141, 155], [-141, 157.6]], [8.2, 8.2, 12.5, 12.5]),
  W('stair_g', 'the church stair', [[13, 193], [13, 200], [13, 206.6], [13, 210.4]], [8.2, 8.2, 12.5, 12.5]),
  W('stair_h', 'the last steps to the church', [[4, 210.4], [4, 216.4], [4, 222], [4, 223.4]], [12.5, 12.5, 16.2, 16.2]),
  W('corner', 'the corner\'s walk', [[-3, 99.4], [-1.6, 99.4]], 3.6),
  W('stair_i', 'the corner stair', [[-1.6, 99.4], [-1.6, 106.6], [-1.6, 107.8]], [3.6, 8.2, 8.2]), W('corner_up', 'the corner\'s upper walk', [[-1.6, 107.8], [21, 107.8]], 8.2)];
/* footpaths worn into the rock and the moss, a stake or a painted stone where they are hard to see */
const F = (id, name, width, pts, z, o) => Object.assign({ id: 'path.hol_' + id, name, width, pts, z }, o);
P.paths = [
  F('light', 'round the harbour to the light', 1.3, [[-161.2, 123], [-164, 124.2], [-179, 124.4], [-189, 116], [-196, 106], [-190, 92], [-166, 82], [-128, 79], [-92, 72], [-62, 58], [-40, 38], [-18, 16], [4, -2], [20, -6.6], [38, -7.4], [43.6, -11.4], [44.6, -18], [44.8, -24], [45.8, -27], [49.6, -27.5]], [3.6, 3.5, 3.5, 4.2, 6.8, 9.6, 11, 11.4, 11.8, 12.2, 12.6, 13.4, 14, 14, 14, 13.6, 13.2, 13.2, 13.2, 13.2]),
  F('corner', 'round the east end to the corner', 1.3, [[84, 180], [102, 178], [110, 164], [108, 146], [98, 130], [82, 120], [60, 112], [40, 106.6], [20, 107.4]], [3.4, 3.6, 6, 8.4, 9.6, 10.4, 10.6, 9.6, 8.1]),
  F('lookout', 'to the lookout over the ice', 1.2, [[110, 164], [134, 170], [160, 160], [180, 134], [188, 104], [200, 78], [196, 46], [186, 23], [183, 13], [180, 4], [178.4, -2]], [6, 9.4, 13.4, 17.6, 21.4, 25, 21, 14.6, 10, 5.6, 3.4]),
  F('high', 'along the upper shelf', 1.3, [[13, 210], [2, 209.4], [-20, 207.2], [-42, 203.8], [-51, 202.4], [-60, 200.4], [-76, 195], [-92, 189.4], [-106, 186], [-118, 178.4], [-124, 172], [-126, 164], [-134, 159], [-141, 157.4], [-168, 157]], 12.4),
  F('pond', 'to the well pond, and the barrens', 1.2, [[-60, 200.4], [-62, 212], [-66, 226]], [12.4, 14.4, 15.9]),
  F('berries', 'the berry path', 1.1, [[-66, 226], [-96, 232], [-134, 226], [-172, 214], [-196, 206], [-250, 206], [-290, 184], [-300, 172]], [15.9, 16.4, 17, 17, 15.6, 15, 13, 12.1]),
  F('goats', 'to the goats', 1.1, [[-168, 157], [-180, 166], [-186, 178], [-172, 192], [-160, 206], [-152, 220]], [12.4, 13, 13.4, 14.4, 15.8, 17]),
  F('church', 'to the church door', 1.6, [[4, 224.2], [-8, 225]], 16.1), F('graves', 'to the graveyard', 1.1, [[4, 224.4], [20, 227], [31, 230]], 16.1),
  F('gulls', 'to the gull pond', 1.1, [[31, 230], [58, 226], [86, 220], [97, 215]], [16.1, 16, 15.8, 15.5]),
  F('store', 'off the back of the wharf to the way round to the corner', 1.3, [[74.4, 175.8], [76.6, 178], [80, 179.6], [84, 180]], 3.4)];

/* ---- buildings. at: the middle of the front wall's foot (on the map). size: true metres, width and depth. h: top of the roof over the floor. Fronts look south, to the water and the player.
   posts: how far the floor stands out over the drop, true metres; the posts go down to the rock below ---- */
const L = (id, what, x, y, w, d, h, z, o) => Object.assign({ id: 'lot.hol_' + id, what, at: [x, y], size: [w, d], h, z, faces: 'S' }, o);
P.lots = [
  L('light', 'the light', 50, -25.8, 3.6, 3.6, 8.6, 13.2, { group: 'head' }), L('keeper', 'the light keeper\'s house', 30, -4.6, 8.2, 6, 6.4, 14, { group: 'head' }),
  L('yard', 'the yard\'s one shed, on the rock', -172, 116, 11, 8, 6.2, 3.4, { group: 'yard' }),
  ...Object.entries(STAGE).map(([k, [x, y]], i) => L(k, 'a fishing stage: its shed', x - 1.1, y, 5.4, 5, 4.4, 3.3, { group: 'stages', posts: 6 })),
  L('store_a', 'a store: nets and twine', -146.4, 126.4, 6.4, 5, 4.2, 3.6, { group: 'stores' }), L('store_b', 'a store: salt and barrels', -116.4, 143.2, 6, 5, 4.2, 3.6, { group: 'stores' }), L('store_c', 'a store, two storeys: twine loft over salt', -92, 161.4, 6.2, 5.4, 6.2, 3.6, { group: 'stores' }), L('store_d', 'a store: boat gear', -25.6, 180, 7, 5, 4.4, 3.6, { group: 'stores' }),
  L('shop', 'the merchant\'s shop', 25, 180, 12, 8, 7.8, 3.4, { group: 'wharf' }), L('freight', 'the wharf\'s store', 56, 179.6, 15, 7, 5.8, 3.4, { group: 'wharf' }),
  L('hall', 'the hall, for dances and suppers', -1, 195, 14, 8, 7.6, 8, { group: 'up' }), L('school', 'the one-room school', -31, 208.8, 9, 7, 6.8, 12.3, { group: 'up' }), L('church', 'the church', -8, 226.4, 8, 14, 17, 16, { group: 'up' }),
  /* the corner under the Black Wall: the first colour anybody sees */
  L('house_1', 'the first house: a box, mustard', 7.6, 99.8, 6.4, 5.8, 5.8, 8.2, { group: 'corner', kind: 'box', colour: 'mustard', posts: 1.6, gallery: 'E' }), L('house_2', 'a small house with a lean-to, sea green', -7.3, 96.5, 6.6, 4.8, 4.9, 3.4, { group: 'corner', kind: 'leanto', colour: 'tarn' }),
  /* the west side */
  L('house_3', 'a saltbox, oxide red', -159, 136.4, 6.6, 6.8, 6.4, 8.2, { group: 'west', kind: 'saltbox', colour: 'oxide', posts: 1.4, gallery: 'E' }), L('house_4', 'a box, cream with green trim', -147.6, 137.8, 6, 5.6, 5.6, 8.2, { group: 'west', kind: 'box', colour: 'cream', posts: 1.6, gallery: 'E' }), L('house_5', 'a low house, plum', -157, 146, 6.8, 4.8, 4.6, 8.1, { group: 'west', kind: 'low', colour: 'plum' }),
  L('house_6', 'a box with a porch, leaf green', -161, 159.4, 6.4, 5.8, 5.8, 12.4, { group: 'west', kind: 'porch', colour: 'leek' }), L('house_7', 'a low house, oxide red', -147, 160, 6.6, 5, 4.7, 12.4, { group: 'west', kind: 'low', colour: 'oxide' }),
  L('house_8', 'a box, mustard', -119.4, 154.4, 6, 5.6, 5.7, 8.2, { group: 'middle', kind: 'box', colour: 'mustard', posts: 1.6, gallery: 'W' }), L('house_9', 'a saltbox, sea green', -114.4, 160.4, 6.8, 6.8, 6.4, 8, { group: 'middle', kind: 'saltbox', colour: 'tarn' }),
  /* the middle shelf */
  L('house_10', 'a box, oxide red', -98.6, 168.2, 6.2, 5.6, 5.7, 8.2, { group: 'middle', kind: 'box', colour: 'oxide', posts: 1.6, gallery: 'W' }), L('house_11', 'a low house with a lean-to, cream', -96, 176.5, 7, 4.8, 4.8, 8.1, { group: 'middle', kind: 'leanto', colour: 'cream' }),
  L('house_12', 'a saltbox, leaf green', -83.6, 173.6, 6.4, 6.6, 6.4, 8.2, { group: 'middle', kind: 'saltbox', colour: 'leek', posts: 1.6, gallery: 'E' }), L('house_13', 'a box with a porch, plum', -80.6, 181, 6.4, 5.8, 5.8, 8.1, { group: 'middle', kind: 'porch', colour: 'plum' }),
  L('house_14', 'a box, sea green', -65.6, 180.4, 6, 5.6, 5.8, 8.2, { group: 'middle', kind: 'box', colour: 'tarn', posts: 1.6, gallery: 'E' }), L('house_15', 'a low house, mustard', -62.6, 187.4, 6.8, 5, 4.7, 8.1, { group: 'middle', kind: 'low', colour: 'mustard' }),
  L('house_16', 'a box with a porch, cream', -41.6, 190.8, 6.4, 5.8, 5.8, 8.1, { group: 'middle', kind: 'porch', colour: 'cream' }), L('house_17', 'a saltbox, oxide red', -25.6, 193.6, 6.6, 6.6, 6.4, 8.1, { group: 'middle', kind: 'saltbox', colour: 'oxide' }),
  /* the upper shelf */
  L('house_18', 'a low house, leaf green, the highest', -86, 193.6, 6.8, 4.8, 4.6, 12.3, { group: 'up', kind: 'low', colour: 'leek' })];
P.lots.forEach(l => { l.art = 'new'; });
/* where the door is drawn, metres east of the middle of the front. A house with a gallery has its own, below */
for (const [id, dx] of Object.entries({ keeper: 1.06, yard: .4, store_a: 1.1, store_b: 1.94, store_c: -1.88, store_d: -.34, shop: -1.1, freight: -3.9, school: 1.86, church: -.56, house_2: .8, house_5: .34, house_6: -1, house_7: .44, house_9: .53, house_11: .12, house_13: 2, house_15: -.5, house_17: -.94, house_18: .28 })) { const l = P.lots.find(q => q.id === 'lot.hol_' + id); l.door = [+(l.at[0] + dx).toFixed(2), +(l.at[1] - .8).toFixed(2)]; }
/* a house on posts has a gallery along its front, over the drop, and a way back along one side to the walk or the rock behind it */
P.GALLERY = { front: 1.5, side: 1.4 };
for (const l of P.lots) if (l.gallery) { const [x, y] = l.at, w = l.size[0] / 2, d = l.size[1] * P.DEPTH, g = P.GALLERY, s = l.gallery === 'E' ? 1 : -1, a = x + s * w, b = x + s * (w + g.side), id = l.id.slice(8), f = +(y - g.front * P.DEPTH).toFixed(3); P.decks.push(D('gallery_' + id, Math.min(x - s * w, b), Math.max(x - s * w, b), f, y, l.z, 'its gallery'), D('side_' + id, Math.min(a, b), Math.max(a, b), y, +(y + d + .3).toFixed(3), l.z, 'its side steps')); l.door = [+(x + s * .9).toFixed(2), +(y - .5).toFixed(2)]; }

/* ---- the wharf, its berth, the slip ---- */
P.quays = [{ id: 'wall.hol_wharf', a: [4, 168], b: [76, 168], top: 3.4, name: 'the wharf\'s face: round piles, three walings, tyres and hung timbers' }];
P.slip = { id: 'slip.hol', axis: 'east and west', y: 107, half: 1.9, foot: { x: -138, z: -2.4 }, head: { x: -166, z: 3.4 }, level: { from: -166, z: 3.4 }, cradle: -160, length: 28, slope: '1 in 4.8', takes: 'open boats to 10 m, up to 1.2 m draught, at the top of the tide', winch: [-180, 107] };
const B = (id, what, x0, x1, y, max, draught, o) => Object.assign({ id: 'berth.hol_' + id, what, x: [x0, x1], y, heading: 'E', abreast: 1, maxLength: max, maxDraught: draught }, o);
P.berths = [
  B('packet', 'the coastal packet, on her day', 7, 71, 168, 60, 5, { beam: 10.4, heading: 'W', use: 'one day in the week; the rest of the week it is anybody\'s' }),
  B('wharf_a', 'the wharf, west end', 6, 26, 168, 15, 1.45, { beam: 5, not_when: 'packet' }), B('own', 'your own berth: the middle of the wharf', 27, 47, 168, 15, 1.45, { beam: 5, own: true, not_when: 'packet', note: 'on the packet\'s day you lie outside her, once she is fast; a boat under 10 m may take the second visitors\' mooring, mooring.hol_6, instead' }), B('wharf_b', 'the wharf, east end', 48, 75, 168, 25, 2.9, { beam: 7, not_when: 'packet' }),
  B('lighter', 'the lighter, at the wharf\'s west end', -8.4, 3, 169.4, 9, .9, { beam: 3.6, use: 'lies along the rock on two rings' }),
  B('stage_1', 'the first stage\'s head', -143, -135, 113.8, 8.4, .8, { beam: 2.6 }), B('stage_2', 'the second stage\'s head', -115.4, -107.4, 131, 8.4, .8, { beam: 2.6 }), B('stage_3', 'the third stage\'s head', -94, -86, 149.2, 8.4, .8, { beam: 2.6 }), B('stage_4', 'the fourth stage\'s head', -73, -65, 155.8, 8.4, .8, { beam: 2.6 }), B('stage_5', 'the fifth stage\'s head', -50, -42, 163.4, 8.4, .8, { beam: 2.6 }), B('stage_6', 'the corner stage\'s head', -3.5, 4.5, 84.4, 8.4, .8, { beam: 2.6 })];
P.moorings = [{ id: 'mooring.hol_1', at: [-112, 112], for: 8.4, draught: .8 }, { id: 'mooring.hol_2', at: [-84, 130], for: 8.4, draught: .8 }, { id: 'mooring.hol_3', at: [-94, 114], for: 8.4, draught: .8 }, { id: 'mooring.hol_4', at: [-122, 108], for: 5, draught: .5 }, { id: 'mooring.hol_5', at: [44, 140], for: 10, draught: 1.4, what: 'a visitor' }, { id: 'mooring.hol_6', at: [10, 137], for: 10, draught: 1.4, what: 'a visitor' }];
P.marks = [
  { id: 'mark.hol_white', what: 'the second white mark: a square of whitewash on the Black Wall, renewed every spring. It shows where the way in turns', at: [60, 65.6], z: 6, seen: 'from the sea through the middle of the gap, and from nowhere else' },
  { id: 'mark.hol_mouth', what: 'the white mark at the mouth: a tall square of whitewash on the east tooth, over against the light. Steer between the two', at: [72.4, -32.4], z: 6.6, seen: 'from the south, 1 km' },
  { id: 'mark.hol_cairn', what: 'the cairn over the east head', at: [92, -14], z: 14, seen: 'from the south, 2 km' },
  { id: 'mooring.hol_outer', what: 'the big mooring buoy', at: [262, -160], z: 0, light: 'white, quick flash' }];
P.light = { id: 'light.hol', at: [50, -25.8], ground: 13.2, h: 8.6, shows: 'white all round; later red over the hidden rock', flash: 'two short, one long, every ten seconds' };

/* ---- land use ---- */
P.flakes = [ // fish drying on boughs. at: the middle of the front edge; size: true metres; the poles are cut to the rock, so the rock may be uneven
  { id: 'flake.hol_1', at: [-49.5, 174.4], size: [20, 3], what: 'the long flake behind the fifth stage' }, { id: 'flake.hol_2', at: [-33, 178.6], size: [6, 3], what: 'the short one beside the store' },
  { id: 'flake.hol_3', at: [-139.6, 127], size: [7, 3], what: 'the first stage\'s' }, { id: 'flake.hol_4', at: [-69, 168.6], size: [8, 2.8], what: 'behind the fourth stage' },
  { id: 'flake.hol_5', at: [-118, 80], size: [16, 4], what: 'the wind flakes, over the water on the open rock: the best drying in the place' }, { id: 'flake.hol_6', at: [-98, 77], size: [14, 4], what: 'the second of them' }, { id: 'flake.hol_7', at: [18.4, 102.6], size: [7, 2.8], what: 'the corner\'s own' }];
P.gardens = [{ id: 'garden.hol_1', poly: [[-194, 134], [-181, 135], [-181, 144], [-194, 145]] }, { id: 'garden.hol_2', poly: [[-172, 162.4], [-166, 162], [-166, 166], [-172, 166]] }, { id: 'garden.hol_3', poly: [[-76, 199], [-68, 201.6], [-68, 206], [-76, 204.4]] }, { id: 'garden.hol_4', poly: [[18, 212], [28, 212.4], [28, 217.6], [18, 217.4]] }];
P.graveyard = { id: 'graveyard.hol', poly: [[14, 227.6], [31, 228.4], [31, 241], [14, 240.6]], what: 'plain grey stones and three of wood; no name can be read' };
P.goats = { id: 'pasture.hol_goats', poly: [[-164, 206], [-144.6, 204.4], [-139.4, 220], [-144.6, 236], [-168, 234]], what: 'seven goats behind a fence of poles and old net' };
P.cellars = [{ id: 'cellar.hol_1', at: [-182, 153.6] }, { id: 'cellar.hol_2', at: [-98, 200] }, { id: 'cellar.hol_3', at: [24, 221] }];
P.barrens = [{ id: 'barrens.hol_west', poly: [[-400, 60], [-200, 60], [-200, 280], [-400, 280]] }, { id: 'barrens.hol_east', poly: [[112, 40], [400, 40], [400, 280], [112, 280]] }];
P.lookout = { id: 'lookout.hol', at: [178, -4], z: 3.4, what: 'a low shelf under the cliff, a bench of driftwood and a cairn; in spring the ice grinds along the edge of it' };

P.doors = [{ id: 'door.hol_gannet_head', kind: 'sea', edge: 'south, the whole wall', span: [[-400, -280], [400, -280]], to: 'region.gannet_head', bed: 'seams.json; deep enough everywhere for every boat there is, at any tide', note: 'the only way in' }];

/* ---- the cameras. 25 x 14 m each, 800 x 448 px ---- */
const S = (n, id, name, cx, cy, hour, o) => Object.assign({ n, id: 'keyscene.hol_' + id, name, box: [cx - 12.5, cx + 12.5, cy - 7, cy + 7], hour }, o);
P.scenes = [S(1, 'ice', 'the ice outside', 64.5, -92, 'day', { season: 'spring' }), S(2, 'gap', 'the gap', 60.6, -27, 'day'), S(3, 'opening', 'the bowl opening', 0, 96.4, 'day'), S(4, 'stages', 'stages at work', -72, 159.8, 'day'), S(5, 'flakes', 'fish on the flakes', -48, 178.2, 'day'),
  S(6, 'packet', 'the shop on the packet\'s day', 26, 176, 'day'), S(7, 'berries', 'berries on the barrens', -197, 209, 'day', { season: 'autumn' }), S(8, 'fog', 'the fog lifting', -111, 136, 'fog'), S(9, 'storm', 'a storm, the lines doubled', 40, 168, 'storm', { season: 'autumn' }), S(10, 'winter', 'a winter night', -100, 172, 'night', { season: 'winter' })];


/* ---- lamp posts: a plain pole with an iron arm and an oil lantern under a tin shade, where a walk turns or a stair begins. at: the foot. The lamps on doors and in windows belong to the buildings ---- */
P.lamps = [['stair_foot', -134.6, 124.3, 'foot of the first stair'], ['turn_1', -124.5, 137.4, 'where the lower walk turns'], ['stair_b', -111, 141.5, 'foot of the second stair'], ['loft', -98.2, 157.2, 'by the twine loft'], ['stair_c', -78.4, 167.1, 'foot of the stage stair'], ['fifth', -61, 171.2, 'by the long flake'], ['store', -34.6, 175.4, 'before the boat store'], ['stair_d', -14.4, 177.9, 'foot of the shop stair'],
  ['wharf_1', 6, 174.8, 'the wharf'], ['wharf_2', 17, 174.8, 'the wharf, by the shop'], ['wharf_3', 40, 174.8, 'the wharf, by the hoist'], ['wharf_4', 58, 174.8, 'the wharf, by its store'], ['wharf_5', 74.6, 174.8, 'the wharf\'s end'],
  ['west', -142.4, 144.3, 'foot of the west stair'], ['turn_2', -125.4, 155.5, 'where the middle walk climbs'], ['turn_3', -105.4, 171, 'the middle walk'], ['turn_4', -70.6, 183.4, 'the middle walk'], ['school', -49.6, 189.5, 'foot of the school stair'], ['hall', 11.6, 194.3, 'by the hall'],
  ['high', -52.4, 203.7, 'head of the school stair'], ['church_1', 14.4, 211.7, 'head of the church stair'], ['church_2', 5.5, 223.1, 'the church court'], ['high_w', -142.4, 158.8, 'head of the west stair'], ['corner', -.2, 109, 'the corner\'s upper walk']].map(([id, x, y, where]) => ({ id: 'lamp.hol_' + id, at: [x, y], where, height: 3.6, type: 'incandescent', lit: 'dusk to eleven; all night on the wharf and in a storm' }));

/* ---- where people stand and work through the day. at: their feet. hours: from, to (24 h). A family crew works its own stage. seasons: sp su au wi, or all ---- */
const N = (id, job, x, y, from, to, seasons, what) => ({ id: 'stand.hol_' + id, job, at: [x, y], hours: [from, to], seasons, what });
P.stands = [
  /* the stages: boats out before light; fish on the tables in the forenoon */
  ...Object.entries(STAGE).flatMap(([k, [x, y]], i) => [N(k + '_table', 'splitter', x + 1.4, y - .5, i === 5 ? 9.5 : 9, 12.5, 'sp su au', 'at the splitting table, by the head'), N(k + '_table_b', 'header', x + 2.6, y - .5, 9, 12.5, 'sp su au', 'across the corner of the same table'), N(k + '_head', 'crew', x - 1.6, y - 1.9, 3.4, 4.6, 'sp su au', 'handing down gear in the dark; again from 8.30, forking fish up')]),
  N('stage_4_salt', 'salter', -66, 162, 10, 14, 'su au', 'by the shed door, with the salt tub'), N('stage_2_child', 'child', -108.3, 138.7, 9.5, 11.5, 'su', 'cutting out tongues, for pocket money'),
  /* the flakes */
  N('flake_1a', 'fish maker', -57, 174.34, 7, 9, 'su au', 'close against the flake, spreading, skin down; turns at noon; takes up before the dew'), N('flake_1b', 'fish maker', -45.4, 174.34, 7, 9, 'su au', 'the same'), N('flake_1c', 'fish maker', -49, 173.9, 16, 18, 'su au', 'taking up and covering'), N('flake_5', 'fish maker', -116, 79, 8, 11, 'su au', 'on the wind flakes, with a hand-barrow and a second pair of hands'), N('flake_5b', 'fish maker', -112.6, 79.94, 11, 13.5, 'su au', 'at the wind flakes: turns the fish'),
  /* the wharf and the shop */
  N('shop', 'shopkeeper', 23.9, 178.9, 8, 18, 'all', 'behind the counter, and at the door when the packet blows'), N('shop_scales', 'culler', 30, 178.4, 13, 17, 'su au', 'sorts and weighs dry fish at the scales'), N('wharf_master', 'wharfinger', 44, 174, 8, 17, 'all', 'by the hoist; on the packet\'s day all day'), N('wharf_barrow', 'hand', 67.1, 171.6, 9, 16, 'all', 'barrels, on the packet\'s day'), N('wharf_barrow_b', 'hand', 32.9, 171.2, 9, 16, 'all', 'the same'), N('wharf_bench', 'old hand', 12, 178.8, 10, 12, 'all', 'on the shop\'s bench: knows where the ice is'), N('wharf_bench_b', 'old hand', 13.6, 178.8, 10, 12, 'all', 'on the same bench: does not agree'), N('wharf_wait', 'neighbour', 23, 172.1, 10, 14, 'all', 'waiting for a parcel; only on the packet\'s day'), N('wharf_wait_b', 'neighbour', 35.7, 171.5, 10, 14, 'all', 'waiting for a letter'), N('wharf_mail', 'mail carrier', 36.8, 172.2, 9.6, 11.4, 'all', 'the bag, on the packet\'s day; then round by the walks'), N('lighter', 'lighterman', 5.4, 170, 9, 16, 'sp su au', 'when a ship lies outside'),
  /* the yard */
  N('yard', 'boat builder', -164, 113.4, 7, 17, 'all', 'at a plank, before the shed'), N('yard_b', 'apprentice', -161.1, 105.6, 7, 17, 'all', 'caulking on the slip, before the boat'), N('yard_kettle', 'apprentice', -181.72, 112.42, 10, 12, 'sp', 'minding the tar kettle'),
  /* nets, the walks, the houses */
  N('store_a', 'net mender', -148, 125, 13, 17, 'all', 'in the lee of the store; inside in winter'), N('store_d', 'boat owner', -29, 179, 13, 16, 'sp', 'painting oars'), N('wash', 'neighbour', -162.8, 144.7, 9, 11, 'all', 'at the line, on a dry day'), N('house_13', 'neighbour', -77, 180, 15, 17, 'all', 'on the step, knitting'), N('hens', 'neighbour', -88.3, 173.2, 7, 7.5, 'all', 'feeding hens'), N('water_a', 'child', -61.4, 210, 7.5, 8, 'all', 'two pails and a hoop, from the well pond'), N('wood', 'neighbour', -152, 158.8, 15, 17, 'au wi', 'at the woodpile'), N('garden', 'gardener', -186, 135, 16, 19, 'sp su', 'among the potatoes'), N('garden_b', 'gardener', 23.2, 213.9, 16, 19, 'sp su', 'the same, behind the hall'),
  /* the hill */
  N('school', 'teacher', -29.1, 207.8, 8.5, 15.5, 'sp au wi', 'at the door with the bell; inside after'), N('school_a', 'child', -26, 206.6, 12, 13, 'sp au wi', 'at play'), N('school_b', 'child', -23.6, 207.2, 12, 13, 'sp au wi', 'at play'), N('school_c', 'child', -36.6, 206.4, 12, 13, 'sp au wi', 'at play'), N('church', 'sexton', -8.2, 225.4, 9, 10, 'all', 'sweeping the step; rings on Sunday and in fog'), N('goats', 'goat keeper', -150, 219.4, 6.5, 8, 'all', 'milking, and again at six'), N('berries_a', 'picker', -197.05, 208.15, 10, 16, 'au', 'with a pail'), N('berries_b', 'picker', -202, 209.6, 10, 16, 'au', 'with a pail and an opinion'), N('berries_c', 'child', -194.9, 209.3, 10, 16, 'au', 'eating more than it picks'), N('lookout', 'watcher', 178, -4.9, 6, 18, 'sp', 'somebody is always at the lookout when the ice is in'), N('light', 'light keeper', 47.2, -27.3, 17, 18, 'all', 'lighting up; also at dawn'), N('light_b', 'light keeper', 27, -5.8, 11, 12, 'all', 'at the house'),
  /* evening */
  N('fiddle', 'fiddler', -3, 194.2, 19, 23, 'sp su au', 'before the hall on a Saturday evening; in winter he plays inside'), N('hall', 'neighbour', 2, 194.2, 19, 23, 'all', 'out for air while there is a dance')];
