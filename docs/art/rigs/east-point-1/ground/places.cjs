'use strict';
/* EAST POINT, the plan as data. Region metres: x east, y north, centre (0, 0). Heights in metres about mean sea level.
   build.cjs makes the ground files and plan.json from this; the scenes, the pictures, the lists and the checks read the same numbers.
   On the map a metre is 32 px both ways. A piece carries its own squash, so a thing W x D true metres covers W x D * 0.643 on the map. */
const P = module.exports = {};
P.SIZE = [960, 520]; P.X0 = -480; P.Y1 = 260; P.PER = 2; P.RANGE = [-24, 24]; P.TIDE = 2.2; P.PICTURE_TIDE = 1.1; P.ORIGIN = [2380, -200];
/* the neighbours' rectangles in the shared frame, [x0, y0, x1, y1]. East Point is [1900, -460, 2860, 60]. The strait lies as the world chart of 25 December and its own plan have it: its west half on its side over this region,
   its east half beyond the island. The ships' lane runs in it, round this island to the north and east; it never enters this region, and this region keeps its own northern water deep and empty for it */
P.frame = { rect: [1900, -460, 2860, 60], harbour_mouth: [380, 60, 2280, 498], east_water: [1140, -420, 1900, 100], strait_west: [2280, 60, 3520, 1100], strait_east: [3320, -1180, 4360, 60], bell_bank: [1900, -1480, 3320, -460],
  ship_lane: { id: 'lane of the great ships, Harbour Mouth to New Scotland', world: [[2280, 179], [2400, 179], [3380, 90], [3401.6, 60], [4180, -1022], [4360, -1022]], metres: 2654, half: 45, ways: 'out 26 m south of the middle, home 26 m north of it', uses: 'cargo ships, a gas tanker among them, and two ferries a day, one each way', rule: 'a ship in the lane keeps her course; whoever comes out of East Point waits south of it, own y 300 or less, until the way is clear' } };
P.DEPTH = 0.643; P.UP = 0.766;

/* ---- the shore at mean water; the land lies inside. Walls are true steps, the rest is low red cliff, ledge and beach ---- */
P.coast = [
  [-118, 30], [128, 30], [130, 22], [142, 17], [158, 12], [169, 2], [170, -10], [160, -19], [147, -24], [146, -28], [-84, -28], [-84, -44], [146, -44], [146, -102], [132, -110], [96, -117], [56, -119], [10, -124], [-34, -133], [-64, -142], [-80, -152],
  [-74, -163], [-40, -169], [-8, -171], [16, -166], [44, -160], [78, -162], [104, -172], [140, -186], [178, -196], [232, -201], [290, -194], [338, -204], [392, -198], [436, -207], [470, -204], [520, -206],
  [520, 206], [470, 204], [420, 212], [360, 206], [300, 211], [236, 201], [170, 204], [104, 194], [40, 199], [-30, 188], [-96, 192], [-150, 184], [-196, 178], [-226, 160], [-240, 132], [-242.5, 108], [-240, 84], [-224, 68],
  [-204, 62], [-176, 66], [-150, 60], [-132, 63], [-124, 56], [-118, 50]];
/* walls: water on the south or west hand. top is the walking height; bed is what lies at the foot */
P.quays = [
  { id: 'wall.epw_fuel_end', a: [-118, 50], b: [-118, 30], top: 3.4 },
  { id: 'wall.epw_landing', a: [-118, 30], b: [128, 30], top: 3.4, name: 'the landing quay' },
  { id: 'wall.epw_fleet_north', a: [146, -28], b: [-84, -28], top: 3.4, name: 'the fleet wharf, north side' }, { id: 'wall.epw_fleet_head', a: [-84, -28], b: [-84, -44], top: 3.4 },
  { id: 'wall.epw_fleet_south', a: [-84, -44], b: [146, -44], top: 3.4, name: 'the fleet wharf, south side' },
  { id: 'wall.epw_yard', a: [146, -44], b: [146, -87.3], top: 3.4 }, { id: 'wall.epw_yard_south', a: [146, -92.7], b: [146, -102], top: 3.4 }];
P.faces = { landing: 'steel sheet pile, rusted between the tides, under a concrete cope with timber rubbing strakes', fleet: 'a plank deck on round timber piles, braced, dark underneath, tyres and hung timbers for fenders', terrace: 'red sandstone blocks, a pipe rail on top', yard: 'steel sheet pile' };
/* made ground: flat at 3.4 and ending in a true step */
P.apron = [[[-118, 30], [128, 30], [136, 27], [168, 26], [176, 18], [178, 2], [178, -18], [170, -27], [146, -28], [-84, -28], [-84, -44], [146, -44], [146, -76], [218, -76], [218, 84], [-118, 84]]];
P.steepTo = [[0, 0], [2, -0.7], [5, -1.7], [10, -2.6], [18, -3.4], [34, -4.4], [70, -5.4], [130, -6]];

/* ---- the breakwater of great blocks, and the gap ---- */
P.breakwater = { id: 'breakwater.epw', crest: 4.6, half: 3.2, top: { surface: 'concrete slabs', width: 5.2, along: 'south and north, from the shore to the head', z: 4.6 }, side: 1.0, blocks: 'cast and cut blocks of 2 to 3 m, fitted on the harbour side, thrown on the sea side',
  south: [[-74, -152], [-110, -160], [-158, -160], [-200, -146], [-228, -116], [-240, -80], [-242, -36]], north: [[-206, 66], [-219, 50], [-226, 36]],
  heads: [{ id: 'light.epw_gap_red', at: [-242, -34], shows: 'red', side: 'to starboard coming in', flash: 'red, two seconds lit and two dark' }, { id: 'light.epw_gap_green', at: [-226, 34], shows: 'green', side: 'to port coming in', flash: 'green, two seconds lit and two dark' }],
  gap: { from: [-242, -34], to: [-226, 34], clear: 'about 40 m of water at full depth between the feet of the two heads' } };
P.marks = [ // coming in from the sea: red to starboard, green to port
  { id: 'mark.epw_bell', what: 'bell buoy', piece: 'bell_buoy', at: [-330, 40], keep: 'to port', colour: 'green', light: 'one green flash every four seconds', of: 'the foul ground off the point' },
  { id: 'mark.epw_nun_outer', what: 'nun', piece: 'nun_red', at: [-272, -24], keep: 'to starboard', colour: 'red' }, { id: 'mark.epw_can_outer', what: 'can', piece: 'can_green', at: [-270, 22], keep: 'to port', colour: 'green' },
  { id: 'mark.epw_nun_gap', what: 'nun', piece: 'nun_red', at: [-228.5, -34.5], keep: 'to starboard', colour: 'red', of: 'the foot of the south head' }, { id: 'mark.epw_can_gap', what: 'can', piece: 'can_green', at: [-212.5, 31], keep: 'to port', colour: 'green', of: 'the foot of the north head' }];
P.ledges = { id: 'shoal.epw_point', at: [-306, 62], across: 34, top: -0.7, what: 'the foul ground off the point: its tops are awash at half tide, and seals lie on them at low water', buoy: [-330, 40] };

/* ---- water made deep, and the way out for the deep boats ---- */
P.beds = { way: -7.5, outer: -7.5, fleet: -7.2, landing: -7.2, fleetNorth: -5.8, small: -4.2, slipFoot: -4.6 };
P.way = { id: 'way.epw_deep', what: 'the dug way: from the strait, round the point and in through the gap', half: 20, bed: -7.5, pts: [[40, 262], [-30, 246], [-120, 232], [-206, 222], [-262, 194], [-292, 150], [-300, 118], [-352, 84], [-364, 48], [-344, 16], [-300, 1], [-234, 0], [-176, -6], [-120, -10]] };
P.dredges = [ // polygons, dredged to bed with a side of 1 in 2.2 outside
  { id: 'dredge.epw_outer', name: 'the outer basin', poly: [[-196, 36], [-124, 24], [-88, 24], [-88, -84], [-120, -124], [-176, -124], [-206, -96], [-214, -52], [-214, 20]], bed: -7.5 },
  { id: 'dredge.epw_landing', name: 'the landing quay\'s water', poly: [[-140, 30], [60, 30], [60, 6], [-140, 4]], bed: -7.2 },
  { id: 'dredge.epw_north', name: 'the inner basin, north side', poly: [[-100, 30], [84, 30], [84, -28], [-100, -28]], bed: -5.8 },
  { id: 'dredge.epw_small', name: 'the small boats\' corner', poly: [[60, 30], [122, 30], [142, 4], [142, -28], [60, -28]], bed: -4.2 },
  { id: 'dredge.epw_fleet', name: 'the fleet\'s water', poly: [[-100, -44], [145.5, -44], [145.5, -64], [130, -80], [-100, -92]], bed: -7.2 },
  { id: 'dredge.epw_slip', name: 'the water off the slip', poly: [[60, -78], [112, -80], [112, -100], [60, -98]], bed: -5.8 },
  { id: 'dredge.epw_pier', name: 'the strip along the cargo pier', poly: [[254, 242], [370, 242], [370, 248], [254, 248]], bed: -9.9 }];

/* ---- the yard's slip: rails running east and west, so a hull on the cradle lies broadside to the player ---- */
P.slip = { id: 'slip.epw', axis: 'east and west', y: -90, half: 2.7, foot: { x: 108, z: -4.6 }, head: { x: 206, z: 3.5 }, level: { from: 172, z: 3.5 }, cradle: 184, length: 98, slope: '1 in 7.9 from the foot to x 172, then level', takes: 'boats to 28 m and 3.1 m draught at the top of the tide', winch: [212, -90] };

/* ---- benches, walls and bluffs ---- */
P.street = { z: 7.0, y: 97, x: [-100, 206] };
P.benches = [
  { id: 'terrace.epw_street', poly: [[-104, 90], [200, 90], [200, 122], [-104, 122]], z: 7, foot: 3.6, wall: [[-104, 90], [192, 90]] },
  { id: 'bench.epw_row', poly: [[10, 131], [134, 131], [134, 150], [10, 150]], z: 11.2, foot: 7.4, wall: null },
  { id: 'yard.epw_ground', poly: [[146, -102], [224, -104], [224, -76], [146, -76]], z: 3.5, foot: 3, wall: null },
  { id: 'court.epw_church', poly: [[-70, 142], [-6, 142], [-6, 172], [-70, 172]], z: 13.6, foot: 9, wall: null },
  { id: 'court.epw_light', poly: [[-237, 90.6], [-176, 90.6], [-176, 132], [-237, 132]], z: 8.6, foot: 6, wall: null }];
P.bluffs = [ // low red cliffs and banks standing inland, seen because they face south
  { id: 'bluff.epw_hill', line: [[-92, 136], [-60, 139], [-20, 137], [-6, 134]], foot: 8.2, top: 12.6 },
  { id: 'bluff.epw_row', line: [[14, 129], [60, 130], [104, 128], [132, 130]], foot: 7.6, top: 11.0 },
  { id: 'bluff.epw_east', line: [[236, 74], [280, 78], [330, 73], [372, 79]], foot: 4.6, top: 7.4 }];
P.sea_cliffs = [ // where the shore itself is a face; top is the lip's height
  { id: 'cliff.epw_point', line: [[-242.5, 108], [-240, 84], [-224, 68], [-204, 62], [-176, 66], [-150, 60], [-132, 63]], top: 7.2 },
  { id: 'cliff.epw_south', line: [[104, -172], [140, -186], [178, -196], [232, -201], [290, -194], [338, -204], [392, -198], [436, -207], [480, -204]], top: 6.0 }];

/* ---- ways ---- */
P.roads = [
  { id: 'road.epw.island', name: 'the road from the island', cls: 'route', surface: 'asphalt', width: 5.8, pts: [[480, 88], [430, 86], [384, 92], [330, 98], [268, 98], [206, 97], [-92, 97]], z: [7.4, 7.6, 7.8, 7.6, 7.2, 7, 7], note: 'its last 300 m are the street' },
  { id: 'road.epw.hill', name: 'the hill down to the harbour', cls: 'route', surface: 'asphalt', width: 5.8, pts: [[268, 98], [244, 97.6], [230, 95], [226.2, 92.2], [219, 87], [214, 75], [214, 69.4], [214, 60]], z: [7.2, 7.15, 7.06, 6.98, 6.02, 4.7, 4.1, 3.9], note: 'leaves the island road before the street begins, so nothing heavy drives past the shops' },
  { id: 'road.epw.back', name: 'the lorry road behind the hall', cls: 'service', surface: 'asphalt', width: 5.8, pts: [[214, 66], [210, 56], [201, 50], [190, 51], [180, 58], [170, 68], [160, 77], [-86, 77], [-98, 72], [-103, 60], [-103, 48], [-97, 40], [-86, 36.5]], z: [4.1, 3.78, 3.5, 3.45, 3.45, 3.45, 3.45, 3.45, 3.45, 3.45, 3.45, 3.45, 3.45] },
  { id: 'road.epw.quay', name: 'along the quay, one way, eastward', cls: 'service', surface: 'concrete', width: 5.2, pts: [[-86, 36.5], [104, 36.5], [114, 38.6], [120.5, 45], [122.5, 54], [124, 64], [129.5, 72.5], [140, 77]], z: 3.4, oneWay: 'east' },
  { id: 'road.epw.shore', name: 'the gear road', cls: 'service', surface: 'gravel', width: 5.2, pts: [[214, 60], [214, 48], [214, -10], [216, -40], [226, -62], [230, -92], [224, -116], [204, -130], [168, -136], [116, -136], [60, -140]], z: [3.9, 3.5, 3.5, 3.5, 3.6, 3.8, 4.2, 4.6, 4.6, 4.4, 4.2] },
  { id: 'road.epw.wharf', name: 'the way on to the fleet wharf', cls: 'service', surface: 'plank and concrete', width: 5.2, pts: [[214, -20], [205, -30], [190, -35.4], [172, -36.4], [-68, -36.4]], z: 3.4 }];
P.lanes = [
  { id: 'lane.epw_light', name: 'the lane to the light', surface: 'gravel', width: 3.2, pts: [[-92, 97], [-128, 102], [-164, 102], [-190, 100], [-206, 101]], z: [7, 7.6, 8, 8.5, 8.6] },
  { id: 'lane.epw_church', name: 'the hill lane', surface: 'gravel', width: 3.6, pts: [[0, 97], [0, 112], [0, 127], [-1, 131], [-1, 136], [-3, 152]], z: [7, 8.2, 10.9, 11.3, 11.3, 13.6] },
  { id: 'lane.epw_row', name: 'the row', surface: 'gravel', width: 3.4, pts: [[-1, 133], [14, 134.5], [130, 134.5], [150, 130], [160, 116], [160, 97]], z: [11.3, 11.2, 11.2, 10, 8, 7] },
  { id: 'lane.epw_back_east', name: 'the lane behind the shops, east of the hill lane', surface: 'gravel', width: 2.8, pts: [[3.1, 122.4], [10, 122.8], [28, 123.4], [84, 123.6], [126, 122.8], [142, 121.4], [154, 120.5]], z: [10, 9.2, 7.9, 7.8, 7.7, 7.9, 8.8] },
  { id: 'lane.epw_back_west', name: 'and west of it, to the yard of the rooming house', surface: 'gravel', width: 2.8, pts: [[-3.1, 122.4], [-10, 122.8], [-30, 123.2], [-64, 122.4], [-91, 121]], z: [10, 9.1, 7.4, 7.1, 7.1] },
  { id: 'lane.epw_gear', name: 'before the net loft and the gear stores', surface: 'gravel', width: 3.6, pts: [[214, 22], [252, 22.4], [366, 23]], z: [3.5, 3.7, 4.3] },
  { id: 'lane.epw_east', name: 'to the hay barn', surface: 'gravel', width: 3, pts: [[424, 86.6], [430, 104], [436, 125]], z: [7.6, 8, 8.4] },
  { id: 'lane.epw_farm', name: 'the farm lane', surface: 'gravel', width: 3, pts: [[330, 98], [334, 118], [336, 140]], z: [7.6, 8.4, 9.2] },
  { id: 'lane.epw_pier', name: 'over the hill to the cargo pier', surface: 'gravel', width: 4.2, pts: [[303, 98], [302.7, 101.6], [302.2, 105], [301.4, 112], [300, 128], [299.6, 146], [300, 164], [301.4, 182], [302, 200]], z: [7.43, 7.46, 7.75, 8.45, 8.3, 8.2, 6.9, 5.1, 3.4], note: 'one lorry wide; whoever comes up waits at the passing place' },
  { id: 'lane.epw_pier_pass', name: 'its passing place', surface: 'gravel', width: 4, pts: [[299, 113], [297.6, 117], [297.4, 127], [298.6, 131]], z: [8.44, 8.4, 8.31, 8.28] },
  { id: 'lane.epw_tanks', name: 'to the fuel tanks', surface: 'gravel', width: 3.4, pts: [[214, 54], [224, 51.6], [240, 50.6], [284, 50.6]], z: [3.7, 3.85, 4.1, 5.1], note: 'the oil lorry drives in and backs out' }];
/* back yards, worn to earth where people work and hang and stack */
P.yards = [[[-90, 113], [-66, 111], [-38, 112], [-8, 112], [-6, 121], [-40, 122.6], [-90, 121]], [[8, 115], [34, 112], [64, 112], [104, 111], [138, 113], [140, 121.6], [84, 122.6], [8, 122.6]], [[18, 140], [124, 140], [125, 151], [100, 157], [60, 155], [18, 156]]];
P.paths = [
  { id: 'path.epw_walk_north', name: 'the boardwalk before the shops', surface: 'plank', width: 3, pts: [[-92, 102], [150, 102]] },
  { id: 'path.epw_walk_south', name: 'the walk along the rail, over the harbour', surface: 'gravel', width: 2.6, pts: [[-100, 92.2], [190, 92.2]] },
  { id: 'path.epw_stair_west', name: 'the west stair', surface: 'stair', width: 2.4, pts: [[-52, 91], [-52, 82]] }, { id: 'path.epw_stair_east', name: 'the east stair', surface: 'stair', width: 2.4, pts: [[53, 91], [53, 82]] },
  { id: 'path.epw_hall_west', name: 'from the west stair to the quay', width: 2, pts: [[-52, 82], [-52, 36]] }, { id: 'path.epw_hall_east', name: 'from the east stair to the quay', width: 2, pts: [[53, 82], [53, 62], [49, 56], [49, 36]] },
  { id: 'path.epw_memorial', name: 'to the memorial', width: 1.6, pts: [[-142, 102], [-147, 92], [-150, 80]] }, { id: 'path.epw_fog', name: 'to the fog signal', width: 1.4, pts: [[-206, 101], [-222, 94.6], [-232.4, 92]] },
  { id: 'path.epw_breakwater_n', name: 'the way on to the north head', width: 1.6, pts: [[-200, 100], [-202, 86], [-206, 70], [-209, 62], [-219, 50], [-225, 38]], z: [8.5, 7.4, 5.2, 4.6, 4.6, 4.6] },
  { id: 'path.epw_breakwater_s', name: 'the walk on the long arm', width: 1.6, pts: [[60, -140], [0, -138], [-44, -146], [-74, -152], [-110, -160], [-158, -160], [-200, -146], [-228, -116], [-240, -80], [-242, -38]], z: [4.2, 4.3, 4.5, 4.6, 4.6, 4.6, 4.6, 4.6, 4.6, 4.6] },
  { id: 'path.epw_beach', name: 'down to the old hulls', width: 1.6, pts: [[60, -140], [64, -150], [70, -158], [71, -166]], z: [4.2, 3.1, 1.2, -.7], note: 'its foot is under water from half tide up' },
  { id: 'path.epw_field', name: 'through the drying field', width: 1.6, pts: [[214, 14], [250, 6], [300, -4], [318, -22]] },
  { id: 'path.epw_cliff', name: 'the cliff walk', width: 1.4, pts: [[-2.4, 154.4], [4, 163], [16, 172], [34, 181], [80, 184], [150, 192], [240, 190], [301.7, 192.7], [330, 194], [336, 140]], z: [13.6, 11.4, 8.2, 4.8, 3.6, 3.2, 3.5, 4.09, 3.8, 9.2] },
  { id: 'path.epw_church', name: 'to the church and the school', width: 1.6, pts: [[-3, 152], [-18, 147], [-34, 148.6], [-62.5, 144.6]] }, { id: 'path.epw_light_door', name: 'to the light and the keeper\'s house', width: 1.4, pts: [[-232, 103.8], [-222, 101.6], [-206, 101], [-192, 106]] },
  { id: 'path.epw_farm', name: 'the farmyard', width: 1.6, pts: [[322, 144.6], [336, 140], [350, 146.6]] }, { id: 'path.epw_east_house', name: 'to the house by the road', width: 1.4, pts: [[404, 90], [404, 102.6]] },
  { id: 'path.epw_engine', name: 'to the engine shop', width: 2, pts: [[180, -134], [180, -123.4]] }, { id: 'path.epw_paint', name: 'to the paint store', width: 1.6, pts: [[156, -135], [156, -123.4]] },
  { id: 'path.epw_hall_door', name: 'to the fishermen\'s hall', width: 2, pts: [[20, 102], [20, 105]] }];

/* ---- buildings. at: the middle of the front wall's foot. size: true metres, width and depth. h: top of the roof. Every front looks south, to the player ---- */
const L = (id, what, x, y, w, d, h, z, o) => Object.assign({ id: 'lot.epw_' + id, what, at: [x, y], size: [w, d], h, z, faces: 'S' }, o);
P.lots = [
  /* the landing quay, west to east */
  L('fuel', 'the fuel and ice-ticket hut', -111.5, 48, 7, 5.5, 4.6, 3.4, { group: 'quay', art: 'new' }), L('harbour_office', 'the harbour office: berths, dues, the weather board, the harbour radio', -76, 50, 11, 8, 8.6, 3.4, { group: 'quay', art: 'new' }),
  L('auction', 'the auction hall', -20, 48, 56, 17, 13.4, 3.4, { group: 'quay', art: 'new', doors: 9 }), L('ice', 'the ice house, its tower and its chute', 32, 40, 15, 13, 19, 3.4, { group: 'quay', art: 'new' }),
  L('plant', 'the fish plant', 88, 57, 58, 18, 10.4, 3.4, { group: 'quay', art: 'new' }), L('bait', 'the bait shed', 134, 34, 11, 8, 5.6, 3.4, { group: 'quay', art: 'new' }), L('boxes', 'the box store', 160, 50, 18, 10, 6.6, 3.4, { group: 'quay', art: 'new' }),
  /* the fleet wharf */
  L('lockers', 'the crews\' gear lockers, a row of twelve doors', 62, -31.6, 26, 3.4, 3.4, 3.4, { group: 'wharf', art: 'new' }), L('hoist_house', 'the hoist man\'s hut', -71, -31.8, 4, 3.6, 3.6, 3.4, { group: 'wharf', art: 'new' }),
  /* gear */
  L('loft', 'the net loft', 252, 26, 52, 11, 9.6, 3.7, { group: 'gear', art: 'new' }), L('gear_a', 'a gear store', 302, 27, 34, 9, 5.8, 4, { group: 'gear', art: 'new' }), L('gear_b', 'a gear store', 344, 27, 30, 9, 5.6, 4.2, { group: 'gear', art: 'new' }),
  L('gear_c', 'the twine and tar shed', 190, 12, 12, 7, 5, 3.4, { group: 'gear', art: 'new' }), L('gear_d', 'a crab and lobster store', 192, -10, 16, 7, 5, 3.4, { group: 'gear', art: 'new' }),
  /* the yard */
  L('yard', 'the yard\'s big shed, its doors open on a boat', 182, -73, 36, 17, 13, 3.5, { group: 'yard', art: 'new' }), L('winch', 'the winch house', 215, -93, 7, 6, 5, 3.5, { group: 'yard', art: 'new' }), L('engine', 'the engine shop', 180, -122, 20, 10, 6.6, 3.7, { group: 'yard', art: 'new' }), L('paint', 'the paint store', 156, -122, 8, 6, 4.6, 3.7, { group: 'yard', art: 'new' }),
  /* the street, west to east */
  L('rooming', 'the rooming house', -78, 104, 17, 10, 12.6, 7, { group: 'street', art: 'new' }), L('cafe', 'the early cafe', -60, 104, 10, 9, 7.4, 7, { group: 'street', art: 'new' }), L('outfitter', 'the outfitter: oilskins, boots, gloves', -44, 104, 11, 9.5, 9, 7, { group: 'street', art: 'new' }),
  L('bank', 'the bank', -28, 104, 10, 10, 9.4, 7, { group: 'street', art: 'new' }), L('post', 'the post and telegraph', -14, 104, 8.6, 9, 7.6, 7, { group: 'street', art: 'new' }),
  L('hall', 'the fishermen\'s hall', 20, 105, 21, 13, 11.6, 7, { group: 'street', art: 'new' }), L('electrics', 'sounders, radios and marine electrics', 42, 104, 10, 9, 7.8, 7, { group: 'street', art: 'new' }), L('grocer', 'the grocer', 57, 104, 11, 9.5, 8.4, 7, { group: 'street', art: 'new' }),
  L('barber', 'the barber', 71, 104, 7.6, 8, 7.2, 7, { group: 'street', art: 'new' }), L('street_a', 'a house', 85, 104.5, 8.4, 8.5, 8, 7, { group: 'street', art: 'new' }), L('street_b', 'a house', 99, 104.5, 8, 8.5, 8, 7, { group: 'street', art: 'new' }), L('garage', 'the lorry garage', 124, 104, 20, 11, 6.8, 7, { group: 'street', art: 'new' }),
  /* the hill */
  L('church', 'the church', -34, 150, 10, 19, 24, 13.6, { group: 'hill', art: 'new' }), L('school', 'the small school', -60, 146, 13, 9, 9.6, 13.6, { group: 'hill', art: 'new' }),
  L('row_1', 'a company house', 24, 139, 7.4, 8, 8, 11.2, { group: 'row', art: 'new' }), L('row_2', 'a company house, a porch added', 39, 139, 7.4, 8, 8, 11.2, { group: 'row', art: 'new' }), L('row_3', 'a company house, a wing added', 55, 139, 11, 8, 8, 11.2, { group: 'row', art: 'new' }), L('row_4', 'a company house, a dormer added', 71, 139, 7.4, 8, 8.6, 11.2, { group: 'row', art: 'new' }),
  L('row_5', 'a company house, a shop front in its parlour', 86, 139, 7.4, 8, 8, 11.2, { group: 'row', art: 'new' }), L('row_6', 'a company house, a glass porch added', 102, 139, 9, 8, 8, 11.2, { group: 'row', art: 'new' }), L('row_7', 'a company house, as it was built', 118, 139, 7.4, 8, 8, 11.2, { group: 'row', art: 'new' }),
  /* the point */
  L('light', 'the lighthouse', -232, 105, 7, 7, 19, 8.6, { group: 'point', art: 'new' }), L('keeper', 'the keeper\'s house', -192, 108, 9, 7.5, 7.6, 8.6, { group: 'point', art: 'new' }), L('fog', 'the fog signal house', -233, 93.4, 5.4, 4.4, 5, 8.4, { group: 'point', art: 'new' }),
  /* the fields */
  L('farm_house', 'a farmhouse', 322, 146, 9, 8, 8, 9.2, { group: 'fields', art: 'new' }), L('farm_barn', 'its barn', 350, 148, 14, 10, 9, 9.4, { group: 'fields', art: 'new' }), L('east_house', 'a house by the road', 404, 104, 8.6, 8, 8, 7.8, { group: 'fields', art: 'new' }), L('east_barn', 'a hay barn', 436, 128, 13, 9, 8.4, 8.4, { group: 'fields', art: 'new' })];
/* you go in where the door is painted. Metres from the middle of the front, where that is not the door; the one the player uses, where a front has several */
const DOOR = { fuel: -2.6, bait: -1.45, lockers: .65, cafe: .75, garage: .7, fog: .65, harbour_office: -2.8, ice: 5.1, hoist_house: 1.25, loft: -9.05, yard: -5.5, paint: -.9, barber: 1.3, street_a: 2, street_b: 2.2, school: -2.5, row_1: -1.95, row_2: -1.95, row_3: -3.75, row_4: -1.95, row_5: -1.95, row_6: -2.75, row_7: -1.95, farm_house: -1.5, farm_barn: 2.35, east_house: 1.2 };
for (const l of P.lots) l.door = [l.at[0] + (DOOR[l.id.slice(8)] || 0), l.at[1] - .8].map(v => Math.round(v * 1000) / 1000);

P.memorial = { id: 'memorial.epw', at: [-150, 76], z: 7.2, faces: 'the water', what: 'a plain red stone with a flat place for flowers, a low chain, a bench behind it. No names' };
P.light = { id: 'light.epw', at: [-232, 105], h: 19, flash: 'one long white flash every eight seconds: her own', fog: { id: 'fog.epw', at: [-233, 93.4], sound: 'one blast of three seconds every half minute', heard: 460 }, seen: 'from both sea doors and from the ships\' lane in the strait, 270 m and more to the north; nothing on the point stands before it' };
P.woods = [{ id: 'wood.epw_row', kind: 'spruce, bent by the wind', poly: [[138, 140], [168, 136], [184, 150], [170, 164], [142, 160]] }, { id: 'wood.epw_farm', kind: 'spruce, bent by the wind', poly: [[364, 150], [392, 146], [398, 172], [370, 176]] }];
P.heaths = [{ id: 'heath.epw_point', poly: [[-240, 134], [-176, 134], [-120, 120], [-104, 130], [-88, 186], [-150, 180], [-196, 174], [-226, 156]] }, { id: 'heath.epw_cliffs', poly: [[-88, 176], [0, 176], [40, 188], [104, 184], [170, 194], [236, 190], [300, 200], [360, 196], [420, 202], [480, 196], [480, 180], [300, 178], [180, 172], [60, 164], [0, 160], [-88, 164]] }, { id: 'heath.epw_south', poly: [[104, -166], [180, -188], [290, -186], [392, -190], [480, -196], [480, -160], [380, -150], [260, -152], [170, -156]] }];
P.fields = [ // windswept: hay and pasture, no hedge; wire and a few posts
  { id: 'field.epw_nets', kind: 'the drying field', use: 'grass kept short, trodden between the racks', poly: [[222, -36], [312, -30], [330, 18], [222, 20]] }, { id: 'field.epw_hay_a', kind: 'hay', poly: [[244, 106], [297, 106], [293, 114], [293, 130], [295.6, 146], [297, 171], [240, 168]] }, { id: 'field.epw_hay_b', kind: 'hay', poly: [[400, 118], [476, 114], [476, 172], [404, 174]] },
  { id: 'field.epw_potato', kind: 'tilled', poly: [[366, 104], [394, 108], [392, 138], [366, 140]] }, { id: 'field.epw_past_a', kind: 'pasture', poly: [[388, 20], [476, 14], [476, 78], [400, 78]] }, { id: 'field.epw_past_b', kind: 'pasture', poly: [[262, -120], [356, -126], [366, -60], [268, -56]] }, { id: 'field.epw_past_c', kind: 'pasture', poly: [[388, -140], [476, -140], [476, -20], [394, -26]] }];
P.kept = [{ id: 'grass.epw_church', poly: [[-70, 145], [-64, 142.6], [-40, 143.2], [-16, 143.6], [-10, 146], [-9.6, 166], [-14, 171], [-44, 172], [-66, 171], [-71, 166]] }, { id: 'grass.epw_keeper', poly: [[-203, 101.6], [-199, 100], [-184, 99.6], [-179.4, 102], [-179, 120], [-182, 124], [-198, 124.6], [-202.6, 121]] }, { id: 'grass.epw_memorial', poly: Array.from({ length: 20 }, (_, i) => [+(-150 + 12.4 * Math.cos(i * Math.PI / 10)).toFixed(2), +(80.6 + 7.2 * Math.sin(i * Math.PI / 10)).toFixed(2)]) }];
P.ponds = [{ id: 'pond.epw_ice', name: 'the old ice pond', c: [338, -34], r: [26, 15], surface: 4.4, bed: 2.6, what: 'ice was cut here before the ice house; skating in January' }];
P.beach = { id: 'beach.epw_ribs', name: 'the beach of the old hulls', poly: [[2, -172], [18, -164], [46, -157], [80, -159], [102, -168], [112, -190], [60, -204], [0, -196]], ribs: [[34, -170], [70, -173]], what: 'two old hulls gone to ribs in the sand; dry at low water' };
/* the rocks that stand up out of the ledge, off the point and at the tide pools: piece, where its foot is, the height of its foot. The ground rises with them (field.cjs), so that what is seen is what a boat strikes. Their tops are at half tide, near enough */
P.rocks = [['ledge_rocks_b', -308, 60, -.72], ['ledge_rocks_a', -299, 64, -.8], ['ledge_rocks_a', -310.6, 64.4, -.9], ['ledge_rocks_b', -301, 57, -.86], ['ledge_rocks_a', -36, -181, -.9], ['ledge_rocks_b', -12, -186, -.95]].map(([c, x, y, z]) => ({ c, at: [x, y], z, half: c === 'ledge_rocks_a' ? [3, .84] : [4.5, .96], rise: .56 }));
P.pools = { id: 'pools.epw', name: 'the tide pools', poly: [[-64, -163], [-10, -168], [0, -184], [-34, -192], [-70, -182]], what: 'a shelf of red ledge, bare at low water' };

/* ---- berths. Every one is checked: afloat at the lowest tide with 0.45 m under the keel ---- */
const B = (id, what, x0, x1, y, abreast, max, draught, o) => Object.assign({ id: 'berth.epw_' + id, what, x: [x0, x1], y, heading: 'E', abreast, maxLength: max, maxDraught: draught }, o);
P.berths = [
  B('landing_1', 'landing at the hall, west', -66, -26, 30, 1, 39, 4.3, { use: 'come in, land, leave' }), B('landing_2', 'landing at the hall, east', -22, 18, 30, 1, 39, 4.3, { use: 'come in, land, leave' }), B('ice', 'under the ice chute', 22, 51.5, 30, 1, 28, 3.05, { use: 'take ice, leave' }),
  B('fuel', 'the fuel berth', -114, -72, 30, 1, 39, 4.3, { use: 'take fuel, leave' }), B('plant', 'the plant\'s own berth', 54, 82, 30, 1, 25, 2.9, { bedNote: 'inner basin' }),
  B('fleet_1', 'the fleet wharf, first rank', -83, -42.5, -44, 3, 39, 4.3), B('fleet_2', 'the fleet wharf, second rank', -41, -12, -44, 3, 28, 3.05), B('fleet_3', 'the fleet wharf, third rank', -11, 18, -44, 3, 28, 3.05), B('fleet_4', 'the fleet wharf, fourth rank', 19, 48, -44, 3, 28, 3.05), B('fleet_5', 'the fleet wharf, fifth rank', 49, 78, -44, 2, 28, 3.05), B('fleet_6', 'the fleet wharf, by the yard', 79, 106, -44, 2, 25, 2.9),
  B('long_1', 'the longliners', -80, -60, -28, 2, 15, 1.45, { side: 'N', heading: 'W' }), B('long_2', 'the longliners', -58, -38, -28, 2, 15, 1.45, { side: 'N', heading: 'W' }), B('long_3', 'the big lobster boats', -36, -18, -28, 2, 15, 1.45, { side: 'N', heading: 'W' }), B('long_4', 'the big lobster boats', -16, 2, -28, 2, 15, 1.45, { side: 'N', heading: 'W' }), B('drag_n', 'a dragger\'s winter berth', 6, 36, -28, 1, 28, 3.05, { side: 'N', heading: 'W' }), B('long_5', 'the big lobster boats', 40, 57, -28, 1, 15, 1.45, { side: 'N', heading: 'W' }),
  B('fit_out', 'the yard\'s fitting-out berth', 107, 136, -44, 1, 28, 3.05, { bedNote: 'dug beside the wharf' })];
/* the small boats lie at finger floats under the east end of the landing quay: a gangway goes down to them from the quay's lip. Everything here but the gangway's top rides the tide.
   A main float lies along the quay, 6 to 7 map metres off it, and three fingers stand out from it to the south; a boat lies bow in on each side of a finger. Every float is 3 m wide */
P.floats = [{ id: 'float.epw_main', at: [106, 23.9], along: 'x', length: 36, width: 3, what: 'three floats of 12 m, end to end; the gangway lands on the middle one' }].concat([91, 106, 121].map((x, i) => ({ id: 'float.epw_finger_' + (i + 1), at: [x, 19.1], along: 'y', length: 12, width: 3, what: 'a finger, a berth on each side' })));
P.gangway = { id: 'gangway.epw_floats', hinge: [106, 30], top: 3.4, length: 10.2, width: 1.3, lands: [106, 23.9], what: 'from the quay\'s lip down to the main float; steep at low water, nearly level at high' };
const FL = (id, what, f, side, w, max, draught, o) => { const x = [91, 106, 121][f - 1], a = x + side * 1.5; return Object.assign(B(id, what, Math.min(a, a + side * w), Math.max(a, a + side * w), 22.6, 1, max, draught, { heading: 'N', side: side < 0 ? 'W' : 'E', float: 'float.epw_finger_' + f }), o); };
P.berths.push(FL('own', 'the player\'s own berth, at the gangway\'s foot', 2, 1, 5.4, 14.6, 1.45, { own: true }), FL('float_a', 'a visitor', 2, -1, 5.4, 13, 1.4), FL('float_b', 'a local lobster boat', 1, 1, 5.4, 13, 1.4), FL('float_c', 'a local lobster boat', 1, -1, 5.4, 13, 1.4), FL('float_d', 'a local lobster boat', 3, -1, 5.4, 13, 1.4), FL('float_e', 'skiffs and dories', 3, 1, 4.4, 9, .9));

/* ---- the cargo pier on the strait side. It is built last: the ground, the harbour and every list work without it. A short wooden head on piles, a trestle one lorry wide, four posts in the water for the ships' lines.
   Its deck is a floor laid over the water, not ground: the height picture has the sea bed under it. Boxes [x0, x1, y0, y1] */
P.pier = { id: 'pier.epw_cargo', name: 'the cargo pier', part: 'cargo_pier', what: 'for the ship that brings the fleet its oil and the smaller one that brings salt, rope and boxes and takes frozen fish', deck: 3.4, face: 242, root: [302, 200],
  head: [284, 322, 233, 242], trestle: { box: [299, 305, 199.4, 233], carriage: 3.6, walk: 1.2, bents: 8 }, bridges: [{ from: 275.4, to: 284, y: 240.2 }, { from: 322, to: 342.6, y: 240.2 }],
  posts: [{ id: 'post.epw_pier_1', at: [250, 236.6] }, { id: 'post.epw_pier_2', at: [274, 241.1], face: true }, { id: 'post.epw_pier_3', at: [344, 241.1], face: true }, { id: 'post.epw_pier_4', at: [374, 236.6] }], postTop: 4.35,
  derrick: { at: [291.2, 238.4], mast: 11, boom: 19, slew: 16, lift: 52, rest: { slew: -84, lift: 33 }, lifts_t: 5 }, valves: [295.2, 240.4], hut: { at: [318.4, 236.8], size: [4, 3.6] },
  pipe: { pts: [[295.2, 240.4], [300.1, 233], [300.1, 200], [298.4, 164], [295, 131], [295, 113], [299.2, 102.8], [282, 102.8], [282, 66], [274, 60]], what: 'two pipes: from the valves under the planks of the head, along the west side of the trestle, then in the ground: beside the lane, under the island road once, and down the low bank to the two tanks' },
  tanks: [{ id: 'tank.epw_1', at: [262, 60], across: 9, high: 4.6 }, { id: 'tank.epw_2', at: [274, 60], across: 9, high: 4.6 }] };
P.berths.push(B('pier', 'the cargo pier', 256.5, 367.5, 242, 1, 110, 6.5, { side: 'N', beam: 17.4, use: 'one ship at a time, now and then', bedNote: 'a strip along the face taken down by less than half a metre' }));
/* who lies there, one at a time. middle: x of her middle; bow east, so her starboard side is to the pier. Her side is .4 m of map off the face */
P.ships = { tanker: { id: 'boat.epw_ship_tanker', hull: 'tanker', scheme: 'moss-green', middle: 312, gate: 7.2, what: 'brings the oil: two hoses go over the derrick\'s hook to her pipes' }, packet: { id: 'boat.epw_ship_packet', hull: 'coastal_packet', scheme: 'slate-ochre', middle: 304.2, rig: { hold_1: 1 }, what: 'brings salt, rope, twine and box wood; takes frozen fish' } };
/* decks laid over the water on piles: [x0, x1, y0, y1]. Whoever stands on one stands 3.4 m over mean water, whatever the height picture has under it */
P.decks = [[-84, 146, -44, -28], P.pier.head, P.pier.trestle.box]; P.onDeck = (x, y) => P.decks.some(([a, b, c, d]) => x > a && x < b && y >= c && y <= d);
/* the ships' lane in the strait, from that region's own plan, in world metres: its middle, and half its width */
P.shipLane = { region: 'region.strait_west', middle: [[2400, 179], [3380, 90]], half: 45 };

P.doors = [
  { id: 'door.epw_east_water', kind: 'sea', edge: 'west, the whole wall', span: [[-480, -220], [-480, 260]], to: 'region.east_water', bed: -4, note: 'shared from y -220 to 260 as East Water stands now (origin (1520, -160), 760 x 520); the last 40 m at the south meet nobody' },
  { id: 'door.epw_harbour_mouth', kind: 'sea', edge: 'north, x -480 to -100', span: [[-480, 260], [-100, 260]], to: 'region.harbour_mouth', bed: -4, note: 'open as soon as Harbour Mouth is a scene in the game; until then the edge holds the mover' },
  { id: 'door.epw_strait', kind: 'sea', edge: 'north, x -100 to 480', span: [[-100, 260], [480, 260]], to: 'region.strait_west', bed: -10, shut: true, note: 'the strait: the fleet goes out here, and past it run the great ships. It has a plan but no scene yet: until region.strait_west is a scene in the game the edge holds the mover, and the boats that go fishing leave and come back by it. The dug way ends 2 m past the edge, at own (40, 262), world (2420, 62); from there to the lane it is 6.6 m deep or more at the lowest tide' },
  { id: 'door.epw_island_road', kind: 'road', edge: 'east', at: [480, 88], width: 5.8, z: 7.4, to: null, shut: true, barrier: 'a red and white bar, a road-works lamp and a board with trade words only', note: 'to the rest of the island. The sea beside it, 54 m at the north end of the edge and 54 m at the south, is shut too: the edge holds the mover' }];

/* ---- the cameras. 25 x 14 m each, 800 x 448 px ---- */
const S = (n, id, name, cx, cy, hour, o) => Object.assign({ n, id: 'keyscene.epw_' + id, name, box: [cx - 12.5, cx + 12.5, cy - 7, cy + 7], hour }, o);
/* in winter: the tracks people wear across the quay and the fleet wharf, from door to hoist to boat. 1.2 m wide. The first row crosses the ice house's yard */
P.tracks = [[[32.6, 40], [31, 36.4], [28.6, 33], [28, 30]], [[49, 36.5], [44, 34.4], [36, 33.5], [29.4, 33.2]], [[37.1, 39.2], [36.6, 32.8]], [[-20, 48], [-20, 36.5], [-14.8, 31]], [[-36, 48], [-36, 31]], [[4, 48], [9, 31]], [[-78.8, 50], [-78, 36.5]], [[-52, 36.5], [-60, 31.4]], [[88, 57], [86, 44], [85, 31]], [[106, 38], [106, 30]], [[-60, -28.6], [-62, -36], [-66, -39.5], [-66, -43.4]], [[-30, -43.4], [-30, -39], [-27, -36], [-27, -28.6]], [[2, -43.4], [3, -36]], [[33, -43.4], [35, -36], [40.5, -28.6]], [[62, -32.4], [62, -43.4]], [[92, -43.4], [94, -36]]];
/* and from the doors that stand off the ways to the nearest one: box store, bait shed, the two shore sheds, fuel, the hoist hut, the yard shed and the winch house, and the seven houses of the row */
P.tracks.push([[160, 49], [168, 50.5], [180, 58]], [[132.55, 33], [126, 34.6], [117, 41]], [[192, -10.6], [201, -14.4], [214, -14]], [[190, 11], [201, 7.6], [214, 8]], [[-114.1, 47], [-103, 44.6]], [[-69.75, -32.4], [-67, -36.4]], [[176.5, -74], [180, -79.6], [187, -82.6], [201, -84.6], [213, -88], [229.4, -89]], [[215, -94.2], [213, -88]], ...P.lots.filter(l => /_row_\d$/.test(l.id)).map(l => [[l.door[0], l.at[1] - .4], [l.door[0], 134.8]]));
/* the lorries' two ruts, from where each loads to its road: before the plant, and behind the hall */
for (const [x, a, b] of [[88, 51, 37.4], [100, 51, 37.4], [106, 49, 37.4], [-36, 66, 75.4], [-28, 66, 75.4], [-16, 66, 75.4], [-4, 66, 75.4]]) for (const u of [-.95, .95]) P.tracks.push([[x + u, a], [x + u, b]]);
/* the cargo pier: two ruts of the lorry, and the way on foot beside them; on the head to the derrick, the valves and the hut */
P.tracks.push([[300.95, 200], [300.95, 236.4], [301.9, 237.8], [302.85, 236.4], [302.85, 200]], [[304.4, 200], [304.4, 234.4], [308, 238], [317.6, 236]], [[301.6, 237.8], [297.6, 236.6], [292.4, 234.2], [289, 234.9]], [[304.4, 234.4], [309, 240.6]]);
P.scenes = [S(1, 'landfall', 'landfall in fog', -242, 114.2, 'fog'), S(2, 'gap', 'the gap in the breakwater', -233, -31.5, 'day'), S(3, 'dawn_sale', 'the dawn sale', -22, 45.4, 'dawn'), S(4, 'fleet_wharf', 'the fleet wharf by day', -26, -45.5, 'day'), S(5, 'yard', 'the yard', 181.5, -87.4, 'day'),
  S(6, 'street', 'the street in summer', -68, 102, 'day'), S(7, 'net_field', 'nets in the field', 250, 20, 'day'), S(8, 'storm', 'a storm day, the whole fleet in', 46, -51, 'storm'), S(9, 'night', 'night, lamps on wet planks', 43, -36.6, 'night'), S(10, 'winter', 'a winter morning', 34, 35, 'winter')];
/* the clock, the weather and the season of each, as the lists have them; the tide is that of all the pictures */
[[5.8, 'fog', 'summer'], [10, 'day', 'summer'], [5, 'dawn', 'summer'], [15.5, 'day', 'summer'], [13.5, 'day', 'summer'], [14.5, 'day', 'summer'], [15, 'day', 'summer'], [13, 'storm', 'autumn'], [21.5, 'night', 'summer'], [8.5, 'day', 'winter']].forEach(([clock, weather, season], i) => Object.assign(P.scenes[i], { clock, weather, season, tide: P.PICTURE_TIDE }));
