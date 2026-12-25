'use strict';
/* PORT ST. AUBIN, the plan as data, every place set by hand. Region metres: x east, y north, centre (0, 0). Heights in metres about mean sea level.
   build.cjs makes the ground files and plan.json from this; the scenes, the pictures, the lists and the checks read the same numbers.
   On the map a metre is 32 px both ways. A piece carries its own squash, so a thing W x D true metres covers W x D * 0.643 on the map. */
const P = module.exports = {};
P.SIZE = [960, 560]; P.X0 = -480; P.Y1 = 280; P.PER = 2; P.RANGE = [-24, 24]; P.TIDE = 2.2; P.PICTURE_TIDE = 1.1; P.ORIGIN = [-3540, 120];
P.frame = { rect: [-4020, -160, -3060, 400], timber_bay: [-3060, -980, -2020, 260], chart: 'world chart of 25 December, box 25 in its table' };
P.DEPTH = 0.643; P.UP = 0.766;

/* ---- the seam with Timber Bay. The door, y -280 to 140, takes the mean of the two edge rows the world chart planned, one on either side of the line (ground/neighbours.json). Above it, where nobody is next door, the land goes on
   by this table: heights every ten metres along x = 480, from y -280 up ---- */
P.seam = { from: -280, step: 10, z: [.5, -.4, -.7, -1.55, -2.7, -3.65, -4.2, -4.8, -5.5, -6.05, -6.25, -6.4, -6.4, -6.5, -6.8, -7.1, -7.4, -7.7, -8, -8.2, -8.2, -8.2, -8.2, -8.2, -8.2, -8.2, -8.2, -8, -7.6, -7.25, -6.9, -6.5, -6.15, -5.4, -4.45, -3.25, -2, -.9, .2, 1, 2.4, 2.8, 2.9, 2.9, 2.9, 2.95, 3.3, 3.9, 4.3, 4.9, 5.7, 6, 6, 6, 6, 6, 6] };

/* ---- the shore at mean water. North bank from the west, then the south bank from the west. Walls are true steps, the rest is mud, reed, shingle and grey ledge ---- */
P.north = [
  [-520, 44], [-476, 45], [-440, 41], [-404, 44], [-366, 40], [-330, 42], [-300, 38], [-272, 41], [-252, 48], [-240, 60], [-229, 64], [-221, 52],
  [-218, 47], [-182, 47], [-172, 42], [-164, 34], [-161, 30], [-101, 30], [-101, 58], [100, 58], [100, 62], [122, 62], [122.6, 56], [132, 51], [156, 48], [196, 47], [226, 46], [243, 38], [252, 24], [262, 8], [276, -4], [292, -12], [311, -14], [328, -8], [342, 4],
  [356, 20], [374, 36], [396, 50], [424, 66], [452, 82], [480, 99], [520, 99]];
P.south = [[-520, -214], [-470, -216], [-424, -221], [-380, -219], [-334, -225], [-290, -231], [-246, -229], [-204, -236], [-160, -240], [-112, -238], [-70, -245], [-20, -252], [30, -254], [66, -250], [94, -246], [126, -249], [168, -257], [220, -262], [280, -266], [340, -267], [410, -270], [480, -279], [520, -290]];
/* walls: water on the south or west hand. top is the walking height */
P.quays = [
  { id: 'wall.psa_foundry', a: [-218, 47], b: [-182, 47], top: 3.4, name: 'the foundry\'s landing' },
  { id: 'wall.psa_point_west', a: [-161, 36], b: [-161, 30], top: 3.4 }, { id: 'wall.psa_point', a: [-161, 30], b: [-101, 30], top: 3.4, name: 'the church point' }, { id: 'wall.psa_point_east', a: [-101, 30], b: [-101, 58], top: 3.4, name: 'the church point, its east side' },
  { id: 'wall.psa_quay', a: [-101, 58], b: [100, 58], top: 3.4, name: 'the long quay' },
  { id: 'wall.psa_ramp_west', a: [100, 62], b: [104.6, 62], top: 3.4, name: 'beside the ramp, its west side' }, { id: 'wall.psa_ramp_east', a: [111.4, 62], b: [122, 62], top: 3.4, name: 'beside the ramp, its east side' }];
P.faces = { quay: 'cut grey stone in uneven courses, iron ladders and hung timbers, weed and a brown line between the tides', terrace: 'field stone laid dry, moss in the joints, an iron rail or a low coping on top' };
P.quaysteps = [ // stairs let into the walls, coming down to the water
  { id: 'steps.psa_church', wall: 'wall.psa_point', at: [-134, 30], w: 2.4, run: 7.2, along: 'x', to: -1.2, what: 'the small boats\' steps, let into the church point\'s river face; they come up to the east' },
  { id: 'steps.psa_quay', wall: 'wall.psa_quay', at: [-19, 58], w: 2.4, run: 7.2, along: 'x', to: -1.2, what: 'the river steps, let into the long quay between the first berth and the second; they come up to the east' }];
/* made ground: flat at 3.4, ending in a true step */
P.apron = [[[-161, 30], [-101, 30], [-101, 58], [100, 58], [100, 73.6], [-54, 73.6], [-54, 74], [-106, 74], [-161, 74]], [[-218, 47], [-182, 47], [-182, 62], [-218, 62]]];
P.steepTo = [[0, 0], [3, -.5], [8, -1.2], [16, -2.2], [28, -3.6], [46, -5], [70, -6], [110, -6.6]];

/* ---- the river: the deep way, and what was dug beside the quay. The channel swings in against the north bank here, which is why the town stands where it does: the water is deep to the foot of the walls ---- */
P.beds = { way: -8.2, first: -7.8, second: -7.6, small: -8.2, foundry: -4.6, yard: -4.6 };
P.way = { id: 'way.psa_channel', what: 'the channel, scoured by the river: from Timber Bay round the point, up past the quay and on to the west', half: 26, bed: -8.2, pts: [[500, -50], [440, -52], [380, -58], [320, -64], [272, -58], [226, -34], [176, -8], [120, 14], [60, 24], [-40, 24], [-90, 14], [-140, -8], [-200, -26], [-280, -38], [-380, -44], [-500, -48]] };
P.dredges = [
  { id: 'dredge.psa_first', name: 'the first berth\'s water', poly: [[-100.6, 58], [-14, 58], [-14, 30], [-100.6, 30]], bed: -7.8 }, { id: 'dredge.psa_second', name: 'the timber berths\' water', poly: [[-14, 58], [99.5, 58], [99.5, 32], [-14, 32]], bed: -7.6 },
  { id: 'dredge.psa_foundry', name: 'the foundry\'s landing', poly: [[-216, 47], [-184, 47], [-184, 32], [-216, 32]], bed: -4.6 },
  { id: 'dredge.psa_yard', name: 'where the yard\'s hulls go in', poly: [[176, 34], [224, 34], [224, 12], [176, 12]], bed: -4.6 },
  { id: 'hole.psa_anchorage', name: 'the hole where ships wait: the spring flood scours it, nobody dug it', poly: [62, 57, 52, 50, 51, 54, 59, 66, 72, 68, 60, 53, 50, 50, 52, 55, 60, 65].map((r, i) => [+(20 + Math.cos(i / 9 * Math.PI) * r).toFixed(1), +(-84 + Math.sin(i / 9 * Math.PI) * r).toFixed(1)]), bed: -7.2 }];
P.current = { id: 'current.psa', what: 'the river runs to the east. The tide holds it back on the flood and helps it on the ebb', speeds: { ebb: 1.1, slack: .5, flood: .1 }, unit: 'metres a second in the channel; half of that within 25 m of a bank and next to nothing under the church point, where the foundry\'s landing breaks it', freshet: 'EarlySpring 7 to 16, half as much again', soft: { factor: .5, visits: 2, what: 'the first two times the player comes, every speed is halved; from the third visit on they hold as they stand' } };

/* ---- the brook, its pond and its weir ---- */
P.brook = { id: 'brook.psa', name: 'the mill brook', half: 2.6, pts: [[-206, 300], [-214, 262], [-208, 226], [-220, 196], [-226, 178], [-229, 163], [-229.4, 160.7], [-229.4, 160.5], [-230, 150], [-233, 128], [-231, 112], [-235, 92], [-231, 76], [-229, 60]], z: [17.6, 16, 14.4, 12.4, 10.6, 10.4, 10.4, 7.2, 6.6, 5.6, 4.6, 3, 1.2, -.7], water: .4 };
P.pond = { id: 'pond.psa_mill', name: 'the mill pond', c: [-227, 171], r: [19, 10], surface: 11.4, bed: 9.8, weir: { a: [-239, 160.6], b: [-219, 160.6], top: 11.7, foot: 7.4, what: 'a stone weir with a spillway of planks; the flume leaves it on the east side' } };
P.ponds = [{ id: P.pond.id, name: P.pond.name, c: P.pond.c, r: P.pond.r, surface: P.pond.surface, bed: P.pond.bed, what: 'holds the brook back for the wool mill; skating in January' }];

/* ---- the ramp between the quay and the yard: down to the river, and in deep winter out on to the ice ---- */
P.ramp = { id: 'ramp.psa', x: 108, half: 3.4, head: { y: 66, z: 3.4 }, foot: { y: 41, z: -3.4 }, what: 'a stone ramp: the crossing scow lands here, and the ice road starts from it' };
P.ways = { id: 'ways.psa_yard', x: [184, 210], head: { y: 60, z: 2.9 }, foot: { y: 33, z: -3.4 }, slope: '1 in 6.7 of true ground', takes: 'hulls to 30 m, put over sideways at the top of a big tide, as river yards do', what: 'the launching ways: greased timbers from under the hull to the river' };
P.slip = { id: 'slip.psa_yard', x: 146, half: 3, head: { y: 68, z: 3.3 }, foot: { y: 36, z: -3.4 }, what: 'the mending slip, rails and a cradle, up to the shed\'s doors', takes: 'boats to 16 m and 1.9 m draught at the top of the tide', winch: [146, 78] };

/* ---- terraces, walls and banks ---- */
P.benches = [
  { id: 'terrace.psa_upper', poly: [[-158, 98], [100, 98], [100, 122], [-158, 122]], z: 10, foot: 4.4, wall: [[-158, 98], [96, 98]] },
  { id: 'ground.psa_lower', poly: [[-170, 74], [100, 74], [100, 97.9], [-170, 97.9]], z: 4, foot: 3.4, wall: null },
  { id: 'ground.psa_ramp', poly: [[100, 62], [122, 62], [124, 66], [124, 76], [100, 76]], z: 3.5, foot: 3, wall: null },
  { id: 'ground.psa_yard', poly: [[124, 62], [240, 62], [240, 92], [124, 92]], z: 3.6, foot: 3, wall: null },
  { id: 'ground.psa_mill', poly: [[-222, 114], [-190, 114], [-190, 142], [-222, 142]], z: 7.4, foot: 6.4, wall: null },
  { id: 'ground.psa_foundry', poly: [[-216, 62], [-176, 62], [-176, 92], [-216, 92]], z: 4, foot: 3.4, wall: null },
  { id: 'ground.psa_cabin', poly: [[-162, 200], [-136, 200], [-136, 218], [-162, 218]], z: 16.4, foot: 15, wall: null },
  { id: 'ground.psa_pilot', poly: [[286, 4], [318, 4], [318, 22], [286, 22]], z: 4.6, foot: 4, wall: null }];
P.terrace_ends = [ // from the wall's old end out to where wall and hill meet: x. out: how far the eased ground goes. y: its foot and its head
  { id: 'end.psa_terrace_east', x: [96, 108], out: 117, y: [80, 98], low: 4, top: 9.9, road: 'road.psa.cote' }, { id: 'end.psa_terrace_west', x: [-158, -170], out: -194, y: [90.9, 104], low: 4, top: null, road: 'road.psa.king_west' }];
P.bluffs = [ // grey rock standing inland or over the river, seen because it faces south
  { id: 'bluff.psa_point', line: [[246, 40], [262, 27], [282, 22], [304, 23], [326, 22], [344, 32], [358, 46]], foot: 4.4, top: 11.4 },
  { id: 'bluff.psa_yard', line: [[122, 94], [150, 99], [182, 97], [214, 98], [240, 92]], foot: 4.2, top: 9.6 },
  { id: 'bluff.psa_school', line: [[-156, 128], [-128, 131], [-100, 130]], foot: 10.4, top: 13.4 },
  { id: 'bluff.psa_hill', line: [[-96, 168], [-52, 172], [-10, 169], [34, 173], [78, 168]], foot: 14.6, top: 18 }];
P.sea_cliffs = [];
/* spot heights of the country before anybody built on it, [x, y, height]; the ground between them is eased from one to the next */
P.spots = [
  [-476, 60, 3.6], [-470, 110, 8], [-470, 150, 9.4], [-470, 220, 13], [-470, 285, 17], [-420, 60, 3.6], [-420, 110, 7.8], [-420, 180, 11.4], [-420, 250, 15], [-370, 60, 3.6], [-370, 110, 8], [-370, 150, 9.6], [-370, 220, 13.4], [-370, 285, 18], [-320, 60, 3.6], [-320, 110, 7.8], [-320, 180, 11.4], [-320, 250, 16.4], [-280, 62, 3.8], [-280, 110, 7.4], [-280, 150, 9.2], [-280, 220, 14], [-280, 285, 19],
  [-232, 90, 4.6], [-232, 130, 7.6], [-214, 152, 9.4], [-248, 152, 10], [-228, 172, 11.8], [-228, 205, 14.2], [-228, 240, 16.6], [-200, 285, 18.2], [-190, 80, 4], [-190, 110, 8], [-190, 140, 11], [-172, 170, 14.2],
  [-150, 110, 10], [-150, 126, 10.6], [-150, 150, 14.6], [-150, 180, 15.8], [-150, 208, 16.4], [-150, 250, 17.4], [-150, 285, 18.4], [-90, 110, 10], [-90, 126, 11.4], [-90, 140, 13.8], [-90, 165, 14.8], [-90, 190, 18], [-90, 230, 20], [-90, 285, 21],
  [-20, 110, 10], [-20, 126, 11.6], [-20, 138, 13.6], [-20, 160, 14.6], [-20, 185, 18.4], [-20, 230, 20.6], [-20, 285, 21.6], [60, 110, 10], [60, 126, 11.8], [60, 138, 13.4], [60, 165, 14.8], [60, 190, 18.4], [60, 230, 20.4], [60, 285, 21],
  [112, 122, 10.6], [130, 110, 10.4], [180, 112, 10.6], [230, 110, 10.8], [130, 160, 15], [180, 150, 14.6], [180, 200, 18.6], [180, 260, 20.4], [250, 70, 8], [270, 60, 11], [300, 50, 12.6], [330, 54, 12.4], [250, 120, 12.6], [300, 90, 13.4], [300, 140, 15.6], [300, 200, 17], [300, 275, 17],
  [368, 66, 8.4], [380, 110, 9], [380, 160, 10.6], [380, 220, 12], [380, 285, 12.6], [430, 100, 4.6], [430, 140, 5.4], [440, 200, 6.6], [440, 275, 8], [470, 120, 2.6], [470, 150, 3], [470, 200, 3.6], [470, 250, 5.6], [470, 285, 6],
  [-470, -262, 3.6], [-300, -262, 3.7], [-150, -266, 3.7], [0, -274, 3.6], [150, -276, 3.6], [300, -278, 3.2], [440, -282, 1.4]];

/* ---- ways ---- */
P.roads = [
  { id: 'road.psa.king_west', name: 'the king\'s road, along the farms', cls: 'route', surface: 'gravel', width: 4.6, pts: [[-480, 112], [-430, 110], [-380, 113], [-330, 111], [-286, 113], [-252, 111], [-231, 111], [-206, 110], [-182, 106], [-158, 103]], z: [8, 7.8, 8, 7.8, 7.4, 7.2, 7.2, 7.5, 8.8, 10], note: 'crosses the brook on a stone bridge' },
  { id: 'road.psa.upper', name: 'the upper street', cls: 'street', surface: 'setts and earth', width: 5, pts: [[-158, 103], [-130, 102.8], [-60, 102.6], [20, 102.8], [96, 103]], z: 10 },
  { id: 'road.psa.cote', name: 'the hill street, from the lower street to the upper', cls: 'street', surface: 'setts', width: 4.6, pts: [[96, 103], [106, 102], [114, 97.4], [117, 90], [114, 83], [107, 78.4], [98, 77]], z: [10, 9.6, 8.4, 6.8, 5.2, 4.2, 4] },
  { id: 'road.psa.lower', name: 'the lower street', cls: 'street', surface: 'setts', width: 5, pts: [[98, 77], [40, 76.8], [-20, 77.2], [-54, 77], [-106, 77], [-140, 76.6], [-172, 76]], z: 4 },
  { id: 'road.psa.foundry', name: 'to the foundry', cls: 'service', surface: 'gravel', width: 4, pts: [[-172, 76], [-182, 69.6], [-200, 66]], z: 4 },
  { id: 'road.psa.yard', name: 'the way to the yard', cls: 'service', surface: 'gravel', width: 4, pts: [[107, 78.4], [122, 76], [138, 74], [170, 73], [214, 74], [232, 70]], z: [4.2, 3.8, 3.6, 3.6, 3.6, 3.6] }];
P.lanes = [
  { id: 'lane.psa_mill', name: 'the mill lane', surface: 'gravel', width: 3.2, pts: [[-206, 110], [-205, 116], [-206, 122]], z: [7.5, 7.4, 7.4] },
  { id: 'lane.psa_hill', name: 'the lane up behind the houses', surface: 'gravel', width: 3, pts: [[84, 103], [88, 114], [84, 124], [70, 131], [30, 133], [-20, 132], [-60, 133], [-94, 136], [-124, 141]], z: [10, 10.8, 12.4, 13.4, 13.6, 13.6, 13.6, 13.8, 13.6] },
  { id: 'lane.psa_wood', name: 'the wood road, up to the sugar bush and over the hill', surface: 'earth', width: 2.8, pts: [[30, 133], [36, 146], [28, 158], [4, 164], [-40, 163.5], [-84, 163], [-112, 176], [-124, 190], [-148, 197], [-172, 206], [-178, 232], [-170, 256], [-176, 284]], z: [13.6, 14, 14.4, 14.6, 14.6, 14.8, 15.4, 16, 16.4, 16.4, 17, 17.6, 18] },
  { id: 'lane.psa_pilot', name: 'the lane round the point', surface: 'earth', width: 2.6, pts: [[232, 70], [240, 58], [250, 40], [262, 21], [276, 15], [288, 12.2], [300, 10.6]], z: [3.6, 3.7, 4, 4.2, 4.5, 4.6, 4.6] },
  { id: 'lane.psa_south', name: 'the south shore road', surface: 'earth', width: 3, pts: [[-480, -262], [-400, -264], [-320, -262], [-230, -265], [-150, -268], [-60, -271], [20, -272], [96, -270], [160, -274], [230, -280]], z: 3.6 },
  { id: 'lane.psa_ramp', name: 'from the hill street down to the ramp', surface: 'gravel', width: 4, pts: [[107.4, 77.4], [108, 71], [108, 66]], z: [4.1, 3.7, 3.4] },
  { id: 'lane.psa_landing', name: 'to the south landing', surface: 'earth', width: 3, pts: [[96, -270], [95, -256], [94, -246], [94, -238]], z: [3.6, 2.6, .2, -1.8] }];
P.yards = [ // worn to earth where people work and hang and stack
  [[124, 62], [178, 62.4], [181, 58.4], [214, 58], [232, 60], [240, 63], [240, 92], [124, 94]], [[-216, 60], [-176, 60], [-176, 96], [-216, 94]], [[-56, 90], [58, 90], [58, 97.6], [-56, 97.6]], [[-222, 112], [-192, 112], [-192, 140], [-222, 140]], [[-164, 199], [-134, 199], [-134, 219], [-164, 219]], [[291, 6], [297, 4.4], [309, 5], [314, 9], [312, 15], [305, 18], [293, 17], [289, 11]]];
P.squares = [ // paved whole, not as a way
  { id: 'paving.psa_cross', surface: 'flags', poly: [[-73.6, 73.6], [-70.4, 73.6], [-70.4, 91.8], [-73.6, 91.8]], what: 'a flagged way over the setts, from the great stair to the quay' }, { id: 'paving.psa_lower', surface: 'setts', poly: [[-56, 73.6], [98.6, 73.6], [98.6, 79.5], [-56, 79.5]], what: 'the lower street, from the square to the ramp' }, { id: 'paving.psa_front', surface: 'flags', poly: [[-55.9, 79.5], [97, 79.5], [97, 81.3], [-55.9, 81.3]], what: 'the footway before the shops of the lower street' }, { id: 'paving.psa_front_west', surface: 'flags', poly: [[-157, 79.3], [-104, 79.3], [-104, 81.1], [-157, 81.1]], what: 'the same before the inn' }, { id: 'paving.psa_upper', surface: 'flags', poly: [[-155, 104.9], [84, 104.9], [84, 106.5], [-155, 106.5]], what: 'the footway of the upper street' },
  { id: 'paving.psa_quay', surface: 'flags', poly: [[-101, 58], [100, 58], [100, 73.6], [-101, 73.6]], what: 'the long quay' }, { id: 'paving.psa_point', surface: 'flags', poly: [[-126, 30], [-101, 30], [-101, 73.6], [-103.4, 73.6], [-103.6, 41], [-126, 40]], what: 'before the church and down its east side' },
  { id: 'paving.psa_market', surface: 'setts', poly: [[-104, 73.6], [-56, 73.6], [-56, 97.6], [-104, 97.6]], what: 'the market square' },
  /* from the footway to the doors that stand further back */ ...[['smith', -117.9, 81.1, 83.6, 3], ['low_b', 16.8, 81.3, 83.9, 1.4], ['up_c', -107.2, 106.5, 108.6, 1.4], ['town_hall', -72, 106.5, 109.4, 2.4], ['doctor', -54.3, 106.5, 108.6, 1.6], ['up_f', -12.6, 106.5, 108.7, 1.4], ['up_h', 23, 106.5, 109.9, 1.4], ['up_j', 49.5, 106.5, 109.1, 1.4]].map(([id, x, y0, y1, w]) => ({ id: 'paving.psa_door_' + id, surface: 'flags', poly: [[x - w / 2, y0 - .1], [x + w / 2, y0 - .1], [x + w / 2, y1], [x - w / 2, y1]], what: 'from the footway to a door' }))];
P.paths = [
  { id: 'path.psa_stair_great', name: 'the great stair, from the market square to the upper street', surface: 'stair', width: 5, pts: [[-72, 99], [-72, 91.6]] }, { id: 'path.psa_stair_mid', name: 'the bakers\' stair', surface: 'stair', width: 2.4, pts: [[-3, 99], [-3, 91.6]] }, { id: 'path.psa_stair_east', name: 'the east stair', surface: 'stair', width: 2.2, pts: [[51, 99], [51, 91.6]] },
  { id: 'path.psa_mid', name: 'the passage below the bakers\' stair', surface: 'setts', width: 2.6, pts: [[-3, 91.6], [-3, 77]] }, { id: 'path.psa_east', name: 'the passage below the east stair', surface: 'setts', width: 2.4, pts: [[51, 91.6], [51, 77]] },
  { id: 'path.psa_church', name: 'round the church to the street', surface: 'gravel', width: 1.8, pts: [[-111, 38], [-121, 38.6], [-124, 48], [-123.4, 64], [-122, 76]] }, { id: 'path.psa_priest', name: 'to the priest\'s house', surface: 'gravel', width: 1.4, pts: [[-123, 43], [-136, 41.8], [-147, 42.6]] },
  { id: 'path.psa_school', name: 'to the school', surface: 'gravel', width: 1.6, pts: [[-124, 141], [-127, 135], [-138, 133.4]] },
  { id: 'path.psa_hill_a', name: 'garden path', width: 1.2, pts: [[-94, 136], [-92, 139.4]] }, { id: 'path.psa_hill_b', name: 'garden path', width: 1.2, pts: [[-52, 133], [-48.3, 138]] }, { id: 'path.psa_hill_c', name: 'garden path', width: 1.2, pts: [[-12, 132], [-12, 137]] }, { id: 'path.psa_hill_d', name: 'garden path', width: 1.2, pts: [[56, 132], [57, 137]] },
  { id: 'path.psa_farm_1', name: 'farm track', width: 1.8, pts: [[-452, 111], [-452, 116.6], [-440, 126], [-438, 137]] }, { id: 'path.psa_farm_2', name: 'farm track', width: 1.8, pts: [[-409, 111.4], [-410, 117.6], [-398, 128], [-393, 139]] }, { id: 'path.psa_farm_3', name: 'farm track', width: 1.8, pts: [[-364, 112.4], [-364, 118], [-350, 128], [-347, 137]] },
  { id: 'path.psa_farm_4', name: 'farm track', width: 1.8, pts: [[-320, 111.4], [-320, 117.4], [-306, 130], [-302, 141]] }, { id: 'path.psa_farm_5', name: 'farm track', width: 1.8, pts: [[-276, 112.4], [-277, 118], [-266, 128], [-262, 137]] },
  { id: 'path.psa_shore', name: 'the shore path: from the king\'s road down the west side of the brook, then below the fields', width: 1.2, pts: [[-246.6, 110.6], [-245, 97], [-241.4, 84], [-244, 72], [-262, 58], [-300, 50], [-350, 52], [-400, 56], [-470, 57]] },
  { id: 'path.psa_seat', name: 'to the seat on the hill', width: 1.2, pts: [[36, 146], [56, 154], [80, 163], [86, 172], [74, 181], [58, 185], [44, 184]] }, { id: 'path.psa_point_top', name: 'up the point', width: 1.2, pts: [[240, 58], [256, 62], [276, 52], [296, 38], [302, 31]] },
  { id: 'path.psa_pattern', name: 'to the pattern store', width: 1.6, pts: [[-179.2, 72], [-178.4, 79], [-177, 85]] }, { id: 'path.psa_pilot_boat', name: 'to the pilots\' boat house', width: 1.4, pts: [[288, 12.2], [283.4, 10], [283.2, 4], [288, 3]] }, { id: 'path.psa_pilot_float', name: 'from the station down the rock to the float', width: 1.2, pts: [[300, 10.6], [297, 6], [297.6, -2], [297.4, -8.4]] },
  { id: 'path.psa_boom', name: 'to the boom master\'s hut', width: 1.2, pts: [[94, -262.6], [87, -263]] }, { id: 'path.psa_saw', name: 'to the sawpit', width: 1.6, pts: [[214, 74], [226, 78]] },
  { id: 'path.psa_south_a', name: 'farm track', width: 1.8, pts: [[-330, -262], [-330, -256]] }, { id: 'path.psa_south_b', name: 'farm track', width: 1.8, pts: [[-158, -267.6], [-158, -260.4]] }];

/* ---- buildings. at: the middle of the front wall's foot. size: true metres, width and depth. h: top of the roof. Every front looks south, to the player ---- */
const L = (id, what, x, y, w, d, h, z, group, o) => Object.assign({ id: 'lot.psa_' + id, what, at: [x, y], size: [w, d], h, z, group, faces: 'S', art: 'new' }, o);
P.lots = [
  /* the church point */
  L('church', 'the church and its silver spire', -110.5, 41, 13, 20, 42, 3.4, 'point'), L('priest', 'the priest\'s house', -147, 44, 11, 9, 8.6, 3.4, 'point'),
  /* the long quay */
  L('port_office', 'the harbour office and the weigh house', -47, 66, 8, 5, 6.2, 3.4, 'quay'), L('salt', 'the salt and timber warehouse, stone', 68, 82, 19, 10, 12, 4, 'quay'), L('cask', 'the cask store: syrup, herring, cheese', 87.4, 83, 15, 9, 9.6, 4, 'quay'),
  /* the lower street and the market square, west to east */
  L('foundry', 'the foundry: stoves', -196, 74, 25, 11, 9, 4, 'brook'), L('pattern', 'the pattern store and the coal', -176, 86, 11, 7, 6, 4, 'brook'),
  L('inn', 'the inn', -147, 82.6, 17, 9, 11.4, 4, 'lower'), L('sailloft', 'the sail and rope loft', -129.6, 81.2, 14, 9, 9.6, 4, 'lower'), L('smith', 'the smith', -115.4, 83.4, 9, 7.5, 6.6, 4, 'lower'),
  L('hall', 'the market hall, open on posts of stone', -91, 84, 14, 6, 7.4, 4, 'lower'),
  L('bakery', 'the bakery', -47, 81.2, 12, 9, 9, 4, 'lower'), L('low_a', 'a stone house with green shutters', -34, 82.8, 9.6, 8.5, 8.6, 4, 'lower'), L('store', 'the general store', -18, 81.6, 15, 9.5, 10, 4, 'lower'),
  L('post', 'the post office', 6, 82.6, 9, 8, 8, 4, 'lower'), L('low_b', 'a board house with a gallery', 18, 84, 10, 8.5, 8.8, 4, 'lower'), L('shoes', 'the shoemaker', 29, 81.4, 8, 8, 7.8, 4, 'lower'), L('low_c', 'a tall stone house, two families', 41, 82.6, 10.4, 9, 11, 4, 'lower'),
  /* the upper street */
  L('school', 'the school', -138, 135, 15, 9, 10, 13.6, 'hill'), L('up_a', 'a white house with red shutters', -149, 106.6, 11, 8.5, 8.6, 10, 'upper'), L('up_b', 'a stone house, long and low', -134, 108, 12.6, 8.5, 8.4, 10, 'upper'), L('cheese', 'the cheese maker', -119.6, 106.4, 10, 8, 7.8, 10, 'upper'), L('up_c', 'a yellow house with a gallery', -106.6, 108.8, 10, 8.5, 9, 10, 'upper'), L('notary', 'the notary\'s house', -91, 107.4, 11.4, 9, 9.6, 10, 'upper'),
  L('town_hall', 'the town hall', -72, 110, 13, 10, 12.6, 10, 'upper'), L('doctor', 'the doctor\'s house', -56, 109.2, 11.6, 9, 9.4, 10, 'upper'), L('up_d', 'a board house, silver grey', -43.6, 106.2, 9, 8, 8.2, 10, 'upper'), L('up_e', 'a blue house with a side door', -32.8, 107.6, 9.4, 8.5, 8.8, 10, 'upper'), L('wool', 'the wool shop', -21, 106.4, 10, 8.5, 8.6, 10, 'upper'),
  L('up_f', 'a stone house with a big chimney', -9, 108.6, 10, 8.5, 9, 10, 'upper'), L('up_g', 'a double house under one roof', 9, 106.6, 15, 8.5, 9, 10, 'upper'), L('up_h', 'a small white house', 23, 109.8, 8, 7.5, 7.6, 10, 'upper'), L('up_i', 'a red house with a gallery', 35, 107.6, 10, 8.5, 9, 10, 'upper'), L('up_j', 'a stone house, half in ivy', 48, 109, 10, 8.5, 8.8, 10, 'upper'), L('cooper', 'the cooper', 63, 106.6, 12, 8, 7.4, 10, 'upper'), L('up_k', 'a house at the top of the hill street', 78, 108.4, 9, 8, 8.4, 10, 'upper'),
  /* behind, on the hill lane */
  L('hill_a', 'a house on the hill lane', -92, 141, 9, 8, 8.2, 13.8, 'hill', { twin: 'low_a' }), L('hill_b', 'a house on the hill lane', -52, 139, 9.4, 8, 8.4, 13.6, 'hill', { twin: 'up_e' }), L('hill_c', 'a house on the hill lane', -12, 138, 10, 8.5, 8.6, 13.6, 'hill', { twin: 'up_i' }), L('hill_d', 'a house on the hill lane', 57, 138, 9, 8, 8.2, 13.4, 'hill', { twin: 'up_d' }),
  /* the brook */
  L('mill', 'the wool mill on the brook', -206, 124, 20, 11, 13, 7.4, 'brook'),
  /* the yard */
  L('yard_shed', 'the yard\'s big shed', 147, 82, 24, 13, 12.6, 3.6, 'yard'), L('yard_loft', 'the mould loft and the yard office', 172, 84, 14, 8, 9, 3.6, 'yard'), L('yard_forge', 'the yard\'s forge', 190, 85, 9, 6.5, 6, 3.6, 'yard'), L('sawpit', 'the sawpit under its roof', 228, 80, 13, 5, 5, 3.6, 'yard'),
  /* the point of the bend */
  L('pilot', 'the pilots\' station', 302, 13, 10, 7, 10.4, 4.6, 'pilot'), L('pilot_boat', 'the pilots\' boat house', 288, 5.4, 6, 6, 4.8, 4.6, 'pilot'),
  /* the farms, west to east: a house and a barn to a strip */
  L('farm_1', 'a farmhouse', -454, 119, 10, 8.5, 8.6, 8.2, 'farms', { twin: 'up_a' }), L('barn_1', 'its barn', -434, 139, 18, 9, 9.4, 9.4, 'farms'), L('farm_2', 'a farmhouse', -410, 120, 11, 8.5, 8.8, 8.2, 'farms', { twin: 'up_b' }), L('barn_2', 'its barn, eight sided', -390, 141, 14, 14, 13, 9.6, 'farms'), L('farm_3', 'a farmhouse', -364, 120.6, 10, 8.5, 8.8, 8.2, 'farms'), L('barn_3', 'its barn', -344, 139, 16, 9, 9, 9.4, 'farms', { twin: 'barn_1' }),
  L('farm_4', 'a farmhouse', -320, 120, 10, 8, 8.4, 8.2, 'farms', { twin: 'up_f' }), L('barn_4', 'its barn', -299, 143, 18, 9, 9.4, 9.6, 'farms', { twin: 'barn_1' }), L('farm_5', 'a farmhouse, with a summer kitchen', -277, 120.4, 14, 8.5, 8.6, 7.8, 'farms'), L('barn_5', 'its barn, the oldest', -260, 139, 15, 9, 8.6, 8.8, 'farms'),
  L('oven', 'the outdoor bread oven', -350.4, 119, 3.4, 3, 2.6, 8.1, 'farms'),
  /* the sugar bush */
  L('cabin', 'the sugar cabin', -149, 206, 10, 6.5, 6.6, 16.4, 'sugar'),
  /* the south shore */
  L('south_house', 'a farmhouse on the south shore', -330, -255, 10, 8.5, 8.6, 3.7, 'south', { twin: 'up_h' }), L('south_barn', 'its barn', -302, -256, 16, 9, 9, 3.7, 'south', { twin: 'barn_1' }), L('south_house_2', 'a farmhouse on the south shore', -158, -259.6, 10, 8.5, 8.6, 3.7, 'south', { twin: 'up_d' }), L('boom', 'the boom master\'s hut', 87, -262, 5, 4, 4.4, 3.4, 'south')];
/* how far the front door stands from the middle of the front, metres east: the ones that are drawn (checks/art.cjs reads them back) */
const DOORX = { salt: -2.2, cask: -4, foundry: -1.7, pattern: -1, inn: 1.3, sailloft: -.7, smith: -2.5, bakery: .3, store: -1.3, low_b: -1.2, shoes: 1.2, low_c: 1.2, school: 4.4, up_a: -1.3, up_b: -2.1, cheese: .3, up_c: -.6, doctor: 1.7, up_d: -.6, up_e: 3.7, wool: 2, up_f: -3.6, up_g: -.9, up_i: -.4, up_j: 1.5, cooper: -1.5, hill_b: 3.7, hill_c: -.4, hill_d: -.6, mill: -2.9, yard_shed: 7.4, yard_loft: -1.6, yard_forge: .9, pilot: .8, farm_1: -1.3, barn_1: -2.6, farm_2: -2.1, farm_3: .6, barn_3: -2.6, farm_4: -3.6, barn_4: -2.6, farm_5: 4.4, barn_5: .6, cabin: -.4, boom: .4 };
for (const l of P.lots) l.door = [+(l.at[0] + (DOORX[l.id.slice(8)] || DOORX[l.twin] || 0)).toFixed(2), +(l.at[1] - .8).toFixed(2)];

/* ---- what grows, and what is worked ---- */
P.woods = [
  { id: 'wood.psa_hill', kind: 'sugar maple and red maple, white birch, fir in the wet places', poly: [[-96, 172], [-40, 174.5], [20, 171.6], [58, 171.4], [76, 171], [79, 165], [87, 157], [104, 149], [118, 130], [150, 112], [214, 108], [250, 88], [292, 70], [340, 78], [392, 128], [424, 180], [436, 280], [-60, 280], [-96, 240]] },
  { id: 'wood.psa_point', kind: 'red maple and birch over fir, down to the edge of the rock', poly: [[252, 48], [276, 32], [304, 28], [330, 30], [350, 44], [372, 74], [388, 112], [330, 74], [288, 66], [254, 82]] },
  { id: 'wood.psa_brook', kind: 'alder and birch', poly: [[-262, 160], [-246, 172], [-240, 196], [-228, 224], [-232, 280], [-300, 280], [-296, 200]] },
  { id: 'wood.psa_west', kind: 'the farms\' wood lots: maple, birch and fir', poly: [[-480, 226], [-420, 220], [-360, 228], [-300, 222], [-296, 280], [-480, 280]] },
  { id: 'wood.psa_south_a', kind: 'fir and birch', poly: [[-120, -262], [-40, -266], [40, -268], [70, -272], [60, -280], [-130, -280]] }, { id: 'wood.psa_south_b', kind: 'fir and birch', poly: [[120, -262], [190, -266], [300, -272], [440, -276], [470, -280], [130, -280]] }];
P.sugar = { id: 'bush.psa_sugar', name: 'the sugar bush', poly: [[-218, 186], [-190, 172], [-110, 186], [-98, 214], [-104, 268], [-166, 278], [-206, 262], [-198, 222]], kind: 'old sugar maples, well apart, nothing under them but leaves', cabin: 'lot.psa_cabin' };
P.heaths = [];
const strip = (x0, x1, y0, y1, kind, id) => ({ id: 'field.psa_' + id, kind, poly: [[x0, y0], [x1, y0], [x1, y1], [x0, y1]] });
P.fields = [ // long and narrow, from the road down to the river and up behind the barns to the wood. A rail fence between two farms, never between two fields of one
  strip(-478, -457, 60, 107, 'hay', '1a'), strip(-455, -434, 60, 106, 'potato', '1b'), strip(-478, -434, 156, 222, 'pasture', '1c'),
  strip(-430, -409, 62, 106, 'oats', '2a'), strip(-407, -389, 62, 107, 'hay', '2b'), strip(-430, -372, 164, 220, 'hay', '2c'),
  strip(-385, -366, 60, 108, 'pasture', '3a'), strip(-364, -344, 60, 108, 'oats', '3b'), strip(-368, -328, 156, 222, 'stubble', '3c'),
  strip(-340, -321, 58, 107, 'potato', '4a'), strip(-319, -298, 58, 107, 'hay', '4b'), strip(-324, -284, 160, 218, 'pasture', '4c'),
  strip(-294, -274, 58, 107, 'oats', '5a'), strip(-272, -252, 66, 107, 'pasture', '5b'),
  /* on the south shore the ploughed strips lie behind the road: the river side is a beach, and only grass goes down to it */ strip(-380, -346, -256, -246, 'hay', '6a'), strip(-286, -250, -279, -267.4, 'oats', '6b'), strip(-250, -206, -262.4, -256, 'pasture', '6c'), strip(-206, -170, -279.4, -270, 'potato', '7a'), strip(-470, -400, -256, -244, 'hay', '8a')];
P.fences = [[-432, 55.2], [-387, 58], [-342, 58], [-296, 58]].map(([x, y], i) => ({ id: 'fence.psa_' + (i + 1), what: 'split cedar rails, laid zigzag', pts: [[x, y], [x, y + 50]] })).concat([-432, -370, -326].map((x, i) => ({ id: 'fence.psa_up_' + (i + 1), what: 'split cedar rails, laid zigzag', pts: [[x, 156], [x, 220]] })));
P.gardens = [ // small, dug, by the houses
  { id: 'garden.psa_priest', poly: [[-158, 41], [-154, 41], [-154, 55], [-158, 55]] }, { id: 'garden.psa_a', poly: [[-126, 115.6], [-112, 115.6], [-112, 124], [-126, 124]] }, { id: 'garden.psa_b', poly: [[-68, 117], [-54, 117], [-54, 126], [-68, 126]] }, { id: 'garden.psa_c', poly: [[-16, 116.6], [0, 116.6], [0, 125], [-16, 125]] }, { id: 'garden.psa_d', poly: [[28, 116.6], [44, 116.6], [44, 126], [28, 126]] },
  { id: 'garden.psa_farm3', poly: [[-378, 118], [-371, 118], [-371, 128], [-378, 128]] }, { id: 'garden.psa_farm5', poly: [[-292, 118], [-286, 118], [-286, 128], [-292, 128]] }];
P.orchards = [{ id: 'orchard.psa', kind: 'old apple trees', poly: [[-468, 130], [-446, 130], [-446, 150], [-468, 150]] }];
P.kept = [{ id: 'grass.psa_church', poly: [[-160, 41], [-155, 38], [-141, 38.6], [-127, 41], [-126, 56], [-126, 72], [-159, 72.6]] }, { id: 'grass.psa_nave', poly: [[-121.4, 41], [-117.6, 41.4], [-117.4, 72], [-120.6, 72.6]] }];
P.churchyard = { id: 'yard.psa_church', poly: [[-160, 57], [-128, 57], [-128, 72], [-160, 72]], what: 'a low stone wall and grass; plain old stones with nothing written on them' };
P.cross = { id: 'cross.psa', at: [-338, 116.4], what: 'a wayside cross of grey wood where two farms meet, a bunch of flowers on it in summer' };
P.beach = { id: 'beach.psa', name: 'the shingle below the fields', poly: [[-478, 34], [-300, 32], [-262, 34], [-262, 52], [-300, 46], [-366, 47], [-478, 51]] };
P.reeds = [{ id: 'reeds.psa_south', poly: [[-460, -236], [-380, -232], [-300, -240], [-210, -246], [-140, -250], [-60, -256], [20, -262], [20, -244], [-60, -236], [-140, -230], [-210, -226], [-300, -221], [-380, -210], [-460, -208]] }, { id: 'reeds.psa_east', poly: [[372, 44], [420, 70], [478, 104], [478, 90], [430, 56], [388, 34]] }, { id: 'reeds.psa_south_east', poly: [[140, -262], [240, -268], [360, -272], [470, -282], [470, -262], [360, -256], [240, -250], [140, -244]] }];
P.pools = null;

/* ---- on the river ---- */
P.booms = [ // long pines chained end to end, moored to cribs of logs filled with stone
  { id: 'boom.psa_upper', name: 'the upper boom', closed: true, pts: [[-268, -120], [-206, -112], [-130, -114], [-62, -124], [-22, -142], [-12, -170], [-30, -186], [-76, -190], [-150, -187], [-222, -183], [-270, -174], [-290, -156]], holds: 'saw logs, brought down by the river in spring and let out to the sawyers through the summer', gate: { at: [-12, -170], half: 7, faces: 'east', opens: 'the first week the river is clear of ice' } },
  { id: 'boom.psa_lower', name: 'the lower boom', closed: false, pts: [[156, -160], [214, -150], [270, -154], [318, -168]], holds: 'nothing: it turns drifting logs away from the channel', gate: null }];
P.cribs = [[-268, -120], [-130, -114], [-22, -142], [-30, -186], [-150, -187], [-290, -156], [156, -160], [236, -151], [318, -168]].map((at, i) => ({ id: 'crib.psa_' + (i + 1), at, half: 2.6, top: 3.2, what: 'a pier of squared logs filled with stone; ice breaks on its upstream edge' }));
P.ledges = { id: 'shoal.psa_point', at: [306, -30], across: 24, top: -1.4, what: 'the foot of the point runs out under water; the outer mark stands on its edge' };
P.marks = [ // coming up from the bay: red to starboard, green to port
  { id: 'mark.psa_nun_point', what: 'nun', piece: 'nun_red', at: [306, -44], keep: 'to starboard', colour: 'red', of: 'the foot of the point' }, { id: 'mark.psa_can_bend', what: 'can', piece: 'can_green', at: [256, -92], keep: 'to port', colour: 'green', of: 'the lower boom' },
  { id: 'mark.psa_can_reach', what: 'can', piece: 'can_green', at: [96, -26], keep: 'to port', colour: 'green', of: 'the slack water on the south side' }, { id: 'mark.psa_lead_low', what: 'a leading board and lamp, the lower', piece: 'lead_low', at: [-102.4, 39.2], keep: 'in line with the upper', colour: 'white', light: 'a steady white lamp (proposed)', of: 'the way in from the bend' },
  { id: 'mark.psa_lead_high', what: 'the leading lamp in the church\'s belfry, the upper', piece: 'lead_lamp', hung: true, at: [-110.5, 41], keep: 'over the lower', colour: 'white', light: 'a steady white lamp (proposed)', of: 'the way in from the bend' }];
P.light = { id: 'light.psa_pilot', at: [302, 13], h: 15, flash: 'a steady white lamp in the pilots\' lookout; a red one beneath it when no pilot is to be had (proposed)', seen: 'from Timber Bay\'s door and from the quay\'s east end' };
P.anchorage = { id: 'anchorage.psa', at: [20, -84], r: 46, bed: -7, what: 'a place to lie and wait, clear of the channel: silt and good holding', maxLength: 60, maxDraught: 4.3 };
P.crossing = { id: 'crossing.psa', what: 'the crossing: a flat scow worked over by hand along a rope, four times a day while the river is open', from: [108, 44], to: [94, -240], pts: [[108, 44], [106, -40], [100, -150], [94, -238]] };
P.ice = { id: 'ice.psa', season: 'deep winter, from the point up; below it the tide keeps the water open', days: ['HardWinter', 10, 24], rotten: ['HardWinter 25 to EarlySpring 6: grey, wet on top, closed to feet; boats only to the pilots\' float'], out: ['EarlySpring', 7], thickness: '0.4 m and more on the road', road: { id: 'road.psa.ice', name: 'the ice road', width: 5, marked: 'cut spruce tops, ten metres apart, both sides', pts: [[108, 64], [108, 48], [106, 24], [100, -20], [101, -70], [97, -130], [92, -186], [94, -238], [95, -256]] }, holes: [[60, 14], [66, 10], [20, -6]], cut: { poly: [[24, 26], [44, 26], [44, 16], [24, 16]], what: 'where ice is sawn for the ice houses' }, fishing: [[74, -58], [82, -64], [70, -70], [62, -60]], shut: 'no boat gets up to the town; the quay is quiet and the sleighs come to it over the river', edge: [[330, 300], [330, 0], [324, -30], [316, -90], [322, -150], [334, -200], [330, -300]], lead: { poly: [[286, -9], [334, -9], [334, -25], [286, -25]], what: 'kept sawn open by the pilots, from the ice\'s edge to their float: the one way in by boat in deep winter' } };

/* ---- berths. Every one is checked: afloat at the lowest tide with 0.45 m under the keel ---- */
const B = (id, what, x0, x1, y, abreast, beam, max, draught, o) => Object.assign({ id: 'berth.psa_' + id, what, x: [x0, x1], y, heading: 'W', abreast, beam, maxLength: max, maxDraught: draught }, o);
P.berths = [
  B('first', 'the first berth: cargo boats on their rounds', -98, -29, 58, 1, 11.8, 68, 5, { gear: 'the stone crane, 5 tonnes at 9 m, over a ship\'s fore deck: deck cargo and her fore store; her holds with her own boom; bollards every 8 m; hand trucks', regular: 'the coastal packet, 60 m, from six to noon on working days' }), B('second', 'the second berth: island coasters, and fuel for whoever needs it', 0, 44, 58, 1, 8.2, 42, 3.2, { gear: 'a pole derrick, 1.5 tonnes; a fuel tank with a hand pump; bollards; planks and rollers' }),
  B('timber', 'the timber berth: wooden coasters loading deals', 47, 98, 58, 2, 7.6, 36, 2.9, { gear: 'skids from the stacks to the lip, rollers, tongs; loaded by hand', regular: 'the yard\'s own wooden coasters' }),
  B('small', 'under the church: the player\'s own boat', -124, -108, 30, 1, 5.2, 14.6, 1.45, { own: true, gear: 'iron rings and a ladder; the steps are 6 m ahead of the bow' }), B('foundry', 'the foundry\'s landing: sand, coal and pig iron in, stoves out', -216, -190, 47, 1, 6, 24, 1.8, { gear: 'a hand crane on a post, 1 tonne' })];
P.floats = [{ id: 'float.psa_small', at: [-148, 26.6], along: 'x', length: 12, width: 3, what: 'a float under the church point\'s wall, held by two posts; a ladder up' }, { id: 'float.psa_pilot', at: [297.5, -14.2], along: 'x', length: 10, width: 3, what: 'the pilots\' float, inside the point' }];
P.berths.push({ id: 'berth.psa_float', what: 'visitors, dories and skiffs, at the float', x: [-154, -142], y: 25, heading: 'W', abreast: 1, beam: 3, maxLength: 10, maxDraught: .9, float: 'float.psa_small', gear: 'cleats' }, { id: 'berth.psa_pilot', what: 'the pilots\' boat', x: [290.5, 304.5], y: -16.2, heading: 'W', abreast: 1, beam: 4, maxLength: 11, maxDraught: 1.3, float: 'float.psa_pilot', gear: 'cleats' });
P.doors = [
  { id: 'door.psa_timber_bay', kind: 'sea', edge: 'east, y -280 to 140', span: [[480, -280], [480, 140]], to: 'region.timber_bay', bed: 'the chart\'s own soundings, see seams.json', winter: 'open to the point; from there the river is frozen. Tie up at the pilots\' float, in the sawn lead, and walk up' },
  { id: 'door.psa_king_road', kind: 'road', edge: 'west', at: [-480, 112], width: 4.6, z: 8, to: null, shut: true, barrier: 'a rail fence across it, and a signpost with trade words only', note: 'the road on up the river' }, { id: 'door.psa_wood_road', kind: 'road', edge: 'north', at: [-176, 280], width: 2.8, z: 18, to: null, shut: true, barrier: 'a felled log and a stack of cordwood', note: 'over the hill to the wood camps' },
  { id: 'door.psa_south_road', kind: 'road', edge: 'west', at: [-480, -262], width: 3, z: 3.6, to: null, shut: true, barrier: 'a rail fence across it', note: 'the south shore\'s own road, up the river' },
  { id: 'door.psa_south_road_east', kind: 'road', edge: 'south', at: [230, -280], width: 3, z: 3.6, to: null, proposed_to: 'Kingsbridge, the city planned south of this line', shut: true, barrier: 'a rail fence across it, at x 206; it goes when the city stands', note: 'the other end of the same road: an earth road for carts and people on foot. No railway crosses this line' }];

/* ---- street lamps, set one by one: where a street turns, at the head and foot of a stair, by a berth ---- */
P.lamps = [
  ...[[-102, 61], [-70, 60.6], [-38, 60.6], [-2, 60.6], [30, 60.6], [62, 60.6], [96, 60.6]].map((at, i) => ({ id: 'lamp.psa_quay_' + (i + 1), piece: 'lamp_quay', at })),
  ...[[-102.6, 45.4], [-120, 37.4], [-103, 72.4]].map((at, i) => ({ id: 'lamp.psa_point_' + (i + 1), piece: 'lamp_post', at })),
  ...[[-137.4, 79.8], [-101, 90], [-58.6, 90.6], [-54.6, 73.7], [-10.4, 80], [12.2, 80.4], [54, 80], [101.4, 80.6], [-171, 79.6]].map((at, i) => ({ id: 'lamp.psa_lower_' + (i + 1), piece: 'lamp_post', at })),
  ...[[-125, 99.4], [-76.4, 99.4], [-67.6, 99.4], [-98, 99.4], [-30, 99.4], [-6, 99.4], [28, 99.4], [54, 99.4], [81.8, 105.8], [119.6, 94]].map((at, i) => ({ id: 'lamp.psa_upper_' + (i + 1), piece: 'lamp_post', at })),
  ...[[122.4, 78.6], [162, 79.6], [216, 76.8]].map((at, i) => ({ id: 'lamp.psa_yard_' + (i + 1), piece: 'lamp_yard', at })), { id: 'lamp.psa_bridge', piece: 'lamp_post', at: [-224.6, 114.4] }];

/* ---- the cameras. 25 x 14 m each, 800 x 448 px ---- */
const S = (n, id, name, cx, cy, hour, o) => Object.assign({ n, id: 'keyscene.psa_' + id, name, box: [cx - 12.5, cx + 12.5, cy - 7, cy + 7], hour }, o);
P.scenes = [S(1, 'bend', 'the bend', 286.6, -12.7, 'day', { season: 'autumn' }), S(2, 'quay', 'the quay by day', -100.5, 58.9, 'day'), S(3, 'yard', 'the yard, a hull in frame', 197.4, 63.8, 'day'), S(4, 'lower_street', 'the lower street', -40, 84, 'dawn'), S(5, 'market', 'market day', -81.5, 85.4, 'day'),
  S(6, 'red_hill', 'the hill in red autumn', 85.5, 162.4, 'day', { season: 'autumn' }), S(7, 'sugar', 'the sugar cabin in March', -147, 210, 'day', { season: 'winter' }), S(8, 'rain', 'rain on tin roofs', -56, 110.2, 'storm'), S(9, 'ice_road', 'the ice road', 105.8, 40.4, 'winter', { season: 'winter' }), S(10, 'winter_night', 'a winter night, lamps on snow', -146.4, 84.2, 'night', { season: 'winter' })];
