'use strict';
/* build-plan.cjs: writes plan/st-peters-village-1.plan.json. The plan's numbers are here, each with its reason; the JSON is the product.
     node docs/art/rigs/st-peters-village-1/tools/build-plan.cjs
   World units, as docs/design/st-peters-village-plan: x east, y screen-north, 32 px a unit both ways; 1 m of ground north = 0.6428. */
const fs = require('fs'), path = require('path'), KIT = path.resolve(__dirname, '..'), NS = 0.6428, r3 = (v) => +(+v).toFixed(3);
const P = { schema: 'hidden-harbours/st-peters-village-1-plan@1', note: 'Written by tools/build-plan.cjs; do not edit by hand.', units: 'world units: x east, y screen-north; 1 m of ground going north is 0.6428 units; widths in metres', facing: 'cell k looks 45 k degrees clockwise from north; cell 4 shows the front to the camera',
  fixed: { start: [5, 0], junction: [2.5, 7], tavernStrip: [-13.3, 11.5, -1.2, 14.1] }, widths: { street: 4, lane: 2.5, footpath: 1.5, trodden: 0.8 } };

// ---- the square and the green ---------------------------------------------------------------------------------------------------------
P.square = { name: 'the Hall Square', outline: [[0.2, 8.0], [6.2, 7.8], [16.7, 7.8], [16.7, 16.3], [2.6, 17.7], [0.2, 17.7]],
  heart: { surface: 'cobble', worn: [[[9.3, 17.0], [8.6, 13.2], [6.6, 10.9], [2.6, 9.6]], [[2.6, 11], [17.4, 11]]], wornWhy: 'feet have smoothed the way from the hall’s door to the tavern, and the lane straight across', poly: [[3.5, 10.0], [4.3, 8.7], [6.2, 8.2], [15.6, 8.2], [16.3, 9.2], [16.3, 14.6], [15.3, 16.0], [12.4, 16.5], [6.0, 16.5], [4.0, 15.9], [3.5, 14.6]] },
  edges: { north: 'the hall’s long front and its porch', east: 'the East Walk, Rose’s fence and her red house', south: 'the low wall, then the slip road', west: 'the tavern’s east gable, across the Green Walk' },
  why: 'The junction where both roads come in opens straight onto it, the hall closes it to the north with its door to the camera, and the way from the store to the tavern, the wharf and Rose’s crosses it.' };
P.green = { name: 'the School Green', outline: [[-16.4, 19.0], [-0.5, 19.0], [-0.5, 26.4], [-16.4, 26.4]], clearMiddle: [-10.5, 21.0, -3.3, 24.8], why: 'Open grass across the street from the school. South of it the tavern’s roof hides the ground up to y 18.8, so nothing is laid lower than that.' };

// ---- buildings --------------------------------------------------------------------------------------------------------------------------
const V = 'Assets/_Project/Art/Sprites/Buildings/Village/Village_', S = 'Assets/_Project/Art/Sprites/Buildings/Shops/Shopfront_', B = [];
/* foot = the footprint in metres (east-west, north-south) as it stands at that cell */
const bld = (id, name, art, at, cell, foot, door, x) => { const f = [at[0] - foot[0] / 2, at[1] - foot[1] / 2 * NS, at[0] + foot[0] / 2, at[1] + foot[1] / 2 * NS].map(r3); B.push(Object.assign({ id, name, art, at, cell, footMetres: foot, footprint: f, door: { at: door.map(r3), wall: 's' }, sortY: f[1] }, x)); };
const front = (at, d) => [at[0], at[1] - d / 2 * NS];
bld('school', 'the school', { game: V + 'school.png', cell: '_d4' }, [-11.4, 35.423], 4, [6.36, 7.63], front([-11.4, 35.423], 7.63), { stays: true });
bld('general_store', 'the general store', { game: S + 'generalStore.png', cell: '_d4' }, [2.5, 35.422], 4, [8, 10], [2.5, 32.209], { stays: true });
bld('harbour_gable', 'the harbour gable', { game: V + 'harbourGable.png', cell: '_d2' }, [-6.25, 46.125], 2, [8.26, 6.72], front([-6.25, 46.125], 6.72), { stays: true });
bld('sage_cottage', 'the sage cottage', { game: V + 'sageCottage.png', cell: '_d4' }, [-21.5, 41.643], 4, [6.6, 8.05], front([-21.5, 41.643], 8.05), { stays: true });
bld('cream_saltbox', 'the cream saltbox', { game: V + 'creamSaltbox.png', cell: '_d4' }, [28.5, 35.704], 4, [6.84, 8.47], front([28.5, 35.704], 8.47), { stays: true });
bld('white_gable', 'the white gable', { game: V + 'whiteGable.png', cell: '_d4' }, [53, 35.204], 4, [6.84, 8.47], front([53, 35.204], 8.47), { stays: true });
bld('tavern', 'the tavern', { game: 'Assets/_Project/Art/Sprites/Buildings/Tavern/Village_stPetersTavern.png', cell: '_d2' }, [-7.25, 8.6875], 2, [12.04, 8.88], [-7.25, 5.83], { stays: true });
bld('tavern_woodshed', 'the tavern’s woodshed', { game: V + 'ginnyWoodshed.png', cell: { rect: [633, 310, 243, 310], pivot: [0.39917696, 0.29032257] } }, [-17.3, 7.6], 2, [5.55, 4.09], [-14.5, 7.6], { stays: true, shut: true });
bld('net_loft', 'the red net loft', { game: V + 'stPetersNetLoft.png', cell: '_d4' }, [-30, 8], 4, [4.09, 5.55], front([-30, 8], 5.55), { stays: true, shut: true });
bld('post_office', 'the post office', { game: S + 'postOffice.png', cell: '_d4' }, [16.5, 35.766], 4, [7, 8.5], [18.18, 33.034], { movesFrom: [15, 43], why: 'The plan of 2025-11 gave it this lot and its path ends there today; the building never came. Its front joins the store’s.' });
bld('red_saltbox', 'the red saltbox', { game: V + 'redSaltbox.png', cell: '_d4' }, [23.4, 18.0], 4, [6.96, 8.68], front([23.4, 18.0], 8.68), { movesFrom: [25, 8], turnsFrom: 6, why: 'The east side of the square. Turned a quarter so its own front door meets the lane and the camera sees it.' });
bld('white_farmhouse', 'the white farmhouse', { game: V + 'whiteFarmhouse.png', cell: '_d4' }, [39.2, 16.9], 4, [7.68, 9.94], front([39.2, 16.9], 9.94), { movesFrom: [21, 26], turnsFrom: 5, why: 'The biggest lot, at the end of the lane, room round it for a kitchen garden. Off the street it stands on today.' });
bld('basil_house', 'Basil’s gambrel', { house: 'basilGambrel' }, [-24, 8.6], 4, [6.84, 8.47], front([-24, 8.6], 8.47), { isNew: true, replaces: 'the second white gable picture, in the same place on the same footprint with the same door', why: 'One man and his boats: low eaves, a loft to hang gear in.' });
bld('island_hall', 'the island hall', { piece: 'islandHall', o: { state: 'mended' } }, [9.3, 20.7], 4, [13.2, 9.0], front([9.3, 20.7], 9.0), { isNew: true, states: ['tired', 'mended'], why: 'The weekly evening and the winter suppers. The north side of the square; its roof stops short of Green Row, so it hides nobody on the street.' });
bld('teachers_cape', 'the teacher’s cape', { house: 'teachersCape' }, [36.3, 43.0], 2, [7.0, 6.0], [36.3, 43.0 - 3.06 * NS], { isNew: true, why: 'Eileen boards at the farmhouse; the school’s teacher gets a door of her own. Behind the flakes, off the Barren Gap. The ground this far north was not checked in the scene.', proposed: true });
bld('nurses_ell', 'the nurse’s ell', { house: 'nursesEll' }, [64.4, 34.2], 4, [6.0, 7.0], [65.29, 34.2 - 6.44 * NS], { isNew: true, wing: { offMetres: [0.89, -4.97], sizeMetres: [3.72, 2.94] }, why: 'The empty twenty metres between the village and Aunt Ginny: the front wing is a surgery with its own door, so a patient never walks through the house.' });
{ const n = B[B.length - 1]; n.footprint = [61.4, r3(34.2 - 6.44 * NS), 67.4, r3(34.2 + 3.5 * NS)]; n.sortY = n.footprint[1]; }
bld('boathouse', 'the boathouse', { piece: 'boathouse', o: {} }, [172, -10.4], 4, [4.8, 6.6], front([172, -10.4], 6.6), { isNew: true, open: 's', why: 'On level ground across the shore trail from the bait shed. Boats go by cart to the slip.' });
bld('root_cellar', 'the root cellar', { piece: 'rootCellar', o: {} }, [50.4, 14.2], 4, [4.8, 3.6], [50.4, 14.2 - 1.46 * NS], { isNew: true, why: 'The island’s winter potatoes. It carries its own bank, so it can stand on the flat shelf, and it ends the lane.' });
bld('fuel_shed', 'the fuel shed', { piece: 'fuelShedShut', o: { state: 'painted' } }, [180.5, 4.2], 4, [3.2, 2.2], [179.65, 4.2 - 1.1 * NS], { isNew: true, far: true, states: ['worn', 'painted'], replaces: 'the open lean-to with a drum pump that stands on the same spot today', why: 'What today’s lean-to becomes when it is put right.' });
bld('ice_house', 'the ice house', { game: V + 'stPetersIceHouse.png', cell: '_d4' }, [157.5, 9.5], 4, [6.3, 8.75], front([157.5, 9.5], 8.75), { far: true, proposed: true, shut: true, why: 'On the slip road, one building west of the cannery it was built to feed.' });
bld('fog_bell', 'the fog bell', { piece: 'fogBell', o: { state: 'worn' } }, [205.6, 57.2], 4, [2.0, 1.5], [205.6, 57.2 - 0.75 * NS], { isNew: true, far: true, proposed: true, shut: true, states: ['worn', 'painted'], why: 'At the light, by the east end of the plank walk, where Alban can reach the rope.' });
P.buildings = B;

// ---- paths: every one ends at a door, a gate, a seat, the water or another path --------------------------------------------------------------
const L = []; const path_ = (id, name, cls, surface, pts, ends, x) => L.push(Object.assign({ id, name, class: cls, widthMetres: P.widths[cls], surface, pts, ends }, x || {}));
path_('green_row', 'Green Row', 'street', 'gravel', [[-17.5, 28.3], [57, 28.3]], ['path:bluff_walk', 'path:plot_path'], { route: 'route.stpeters.school_lane' });
path_('green_step', 'the Green Step', 'lane', 'gravel', [[2.5, 7], [2.5, 11]], ['junction', 'path:square_lane'], { route: 'route.stpeters.green_step' });
path_('green_walk', 'the Green Walk', 'footpath', 'flag', [[2.5, 11], [0.9, 13.6], [0.9, 25.4], [2.5, 28.3]], ['path:green_step', 'path:green_row'], { route: 'route.stpeters.green_walk', was: 'straight up x 2.5; now round the hall’s west end' });
path_('square_lane', 'Rose’s Lane', 'lane', 'gravel', [[2.5, 11], [50.4, 11]], ['path:green_step', 'path:walk_root_cellar'], { route: 'route.stpeters.cross_walk_east', was: 'y 12.5, stopping at the East Walk' });
path_('east_walk', 'the East Walk', 'footpath', 'gravel', [[17.4, 11], [17.4, 28.3]], ['path:square_lane', 'path:green_row'], { route: 'route.stpeters.east_walk', was: 'x 13.25' });
path_('farm_walk', 'the Farm Walk', 'footpath', 'dirt', [[31.2, 28.3], [31.2, 11]], ['path:green_row', 'path:square_lane'], { route: 'route.stpeters.farm_walk', was: 'x 34, stopping at y 17.9' });
path_('bluff_path', 'the Bluff Path', 'footpath', 'dirt', [[-6.25, 28.3], [-6.25, 41.5]], ['path:green_row', 'gate:harbour_gable'], { route: 'route.stpeters.bluff_path' });
path_('bluff_walk', 'the Bluff Walk', 'footpath', 'dirt', [[-17.5, 28.3], [-17.5, 34.5]], ['path:green_row', 'path:shore_walk'], { route: 'route.stpeters.bluff_walk' });
path_('shore_walk', 'the Shore Walk', 'footpath', 'dirt', [[-37.409, 34.5], [-17.5, 34.5]], ['shore', 'path:bluff_walk'], { route: 'route.stpeters.shore_walk' });
path_('garden_walk', 'the Garden Walk', 'footpath', 'dirt', [[-17.5, 28.3], [-17.5, 15.9]], ['path:green_row', 'seat:garden_bench'], { route: 'route.stpeters.garden_walk', was: 'joined to the Garden Path at y 12.5, which ran through the ground kept for the tavern' });
path_('barren_gap', 'the Barren Gap', 'footpath', 'dirt', [[41, 28.3], [41, 43.5]], ['path:green_row', 'shore'], { route: 'route.stpeters.barren_gap', note: 'meets the barren path of terrain pass 9 at its north end' });
path_('plot_path', 'Ginny’s path', 'footpath', 'dirt', [[57, 28.3], [62, 27], [76.74, 26.13]], ['path:green_row', 'gate:ginny_plot'], { route: 'route.stpeters.plot_path' });
const walk = (id, pts, surface) => path_('walk_' + id, 'the walk to ' + B.find(b => b.id === id).name, 'footpath', surface || 'dirt', pts, ['path', 'door:' + id], { route: 'route.stpeters.' + id + '_walk' });
walk('school', [[-11.4, 28.3], [-11.4, 32.97]]); walk('general_store', [[2.5, 28.3], [2.5, 32.209]], 'flag'); walk('post_office', [[18.18, 28.3], [18.18, 33.034]], 'flag'); walk('cream_saltbox', [[28.5, 28.3], [28.5, 32.98]]); walk('white_gable', [[53, 28.3], [53, 32.48]]); walk('sage_cottage', [[-21.5, 34.5], [-21.5, 39.05]]); walk('harbour_gable', [[-6.25, 41.5], [-6.25, 43.97]]);
walk('red_saltbox', [[23.4, 11], [23.4, 15.21]], 'flag'); walk('white_farmhouse', [[39.2, 11], [39.2, 13.7]], 'flag'); walk('island_hall', [[9.3, 11], [9.3, 17.8]], 'flag');
walk('root_cellar', [[50.4, 11], [50.4, 13.26]]); walk('teachers_cape', [[41, 39.9], [36.3, 39.9], [36.3, 41.03]]); walk('nurses_ell', [[65.29, 26.8], [65.29, 30.06]], 'flag'); walk('boathouse', [[177.9, -14.1], [175, -14.45], [172, -14], [172, -12.521]]);
walk('basil_house', [[-24, 2.0], [-24, 5.88]]); path_('walk_tavern', 'the tavern’s landing', 'footpath', 'flag', [[-7.25, 3.6], [-7.25, 5.83]], ['road', 'door:tavern']);
path_('green_crossing', 'the trodden line over the green', 'trodden', 'trod', [[-17.5, 20.7], [-12, 20.4], [0.9, 20.6]], ['path:garden_walk', 'path:green_walk'], { note: 'worn by feet, south of the open middle' });
P.paths = L;
P.roadsUnchanged = ['bar_road', 'slip_road', 'landing'];

// ---- fences: a run between two points, walked in panels; gates are the only holes ---------------------------------------------------------------
P.fences = [];
// Walk the lot counterclockwise from the front opening.
const yard = (id, of, kind, outline, gx, widthMetres = 1.8) => {
  const y = outline[0][1], half = widthMetres / 2;
  const points = [[gx + half, y], ...outline.slice(1), outline[0], [gx - half, y]];
  const runs = points.slice(1).map((p, i) => [points[i], p]);
  runs.unshift(runs.pop());
  P.fences.push({ id, of, kind, runs, gates: [{ at: [gx, y], widthMetres, leaf: kind, open: true }] });
};
yard('fence_red_saltbox', 'red_saltbox', 'postRail', [[19.2, 12.3], [30.1, 12.3], [30.1, 22.4], [19.2, 22.4]], 23.4);
yard('fence_white_farmhouse', 'white_farmhouse', 'picket', [[32.7, 12.2], [47.4, 12.2], [47.4, 21.8], [32.7, 21.8]], 39.2);
yard('fence_white_gable', 'white_gable', 'picket', [[47.4, 29.985], [58.5, 29.985], [58.5, 40.1], [47.4, 40.1]], 53);
P.fences.push({ id: 'fence_green', of: 'green', kind: 'postRail', runs: [[[-16.3, 26.45], [-12.7, 26.45]], [[-10.1, 26.45], [-0.7, 26.45]]], gates: [{ at: [-11.4, 26.45], widthMetres: 2.6, leaf: null, open: true, note: 'open, across from the school gate' }] });
P.fencesUnchanged = ['School', 'SageCottage', 'HarbourGable'];
P.ropes = [{ id: 'square_rope', pts: [[3.0, 12.1], [3.0, 15.9]], posts: 'old mooring posts' }];
P.walls = [{ id: 'square_wall', pts: [[6.6, 8.0], [16.4, 8.0], [16.4, 9.5]], note: 'low enough to sit on and to see over' }];

// ---- things ----------------------------------------------------------------------------------------------------------------------------------
P.things = []; const G = 'Assets/_Project/Art/Sprites/', WD = G + 'Wharf/Decor/', YD = G + 'Yard/Yard_';
const put = (group, id, art, at, x) => P.things.push(Object.assign({ id, group, art, at }, x || {})), pc = (k, o, cell) => Object.assign({ piece: k }, o ? { o } : {}, cell != null ? { cell } : {}), gm = (f, cell) => ({ game: f + '.png', cell });
put('square', 'long_table', pc('longTable', { set: 1 }), [10.9, 9.15], { why: 'twelve a side: the whole island at one table. Off the lane, in the lee of the wall.' });
put('square', 'well', pc('cappedWell'), [14.4, 14.0]); put('square', 'hearth', pc('hearthRing'), [5.6, 13.6], { replaces: 'the hearth at (0, 14)' });
put('square', 'log_bench_n', pc('logBench'), [5.6, 14.75]); put('square', 'log_bench_w', pc('logBench', null, 2), [4.25, 13.6]); put('square', 'log_bench_e', pc('logBench', null, 2), [6.95, 13.6]);
put('square', 'notice_board', pc('noticeBoardRoofed'), [4.7, 9.5], { replaces: 'the notice board at (4.4, 18.5)' });
put('square', 'planter_w', gm(YD + 'barrelPlanter', '_d4'), [7.2, 16.1]); put('square', 'planter_e', gm(YD + 'barrelPlanter', '_d4'), [11.4, 16.1]);
put('square', 'hall_border_w', pc('flowerBorder'), [4.7, 17.3]); put('square', 'hall_border_e', pc('flowerBorder'), [13.9, 17.3]);
put('square', 'fiddler', pc('fiddlerStand'), [14.0, 11.95].map((v, i) => i ? 12.75 : 11.6)); P.moves = [{ id: 'StPetersVillageCommons/roadside/prop.stp_vl_road_harbour_sign_01', from: [9.5, 7.372], to: [18.0, 6.6], why: 'it stood before the long table; east of the wall it is the first thing seen coming up from the wharf' }];
put('square', 'square_bench', gm(WD + 'bench', '_4'), [12.6, 15.9], { faces: 's' });
P.lights = []; const lamp = (id, at, by) => { P.lights.push({ id, kind: 'lanternPost', at, lit: 'dusk', by }); put('light', id, gm(WD + 'lanternPost', '_4'), at); };
lamp('post_green', [4.4, 8.15], 'whoever is last up from the slip'); lamp('post_square_e', [16.0, 10.0], 'Rose'); lamp('post_green_walk', [-0.3, 20.5], 'Marguerite, closing up'); lamp('post_farm_walk', [32.6, 26.5], 'Eileen, home from the school'); lamp('post_barren_gap', [42.42, 30.085], 'the cannery hands'); lamp('post_bluff_walk', [-16.2, 26.6], 'Junior');
for (const b of B) if (!['net_loft', 'tavern', 'tavern_woodshed'].includes(b.id)) P.lights.push({ id: 'door_' + b.id, kind: 'doorLantern', at: [r3(b.door.at[0] + 0.9), r3(b.door.at[1] + 0.3)], lit: 'dusk to bedtime', by: 'the household' });
P.lights.push({ id: 'hearth_fire', kind: 'fire', at: [5.6, 13.6], lit: 'a hall night or a warm evening' });
// the chopping corner: behind the hall’s east end, where the wood for its stove comes in
P.clusters = []; const cluster = (id, name, at, parts, why) => { P.clusters.push({ id, name, at, parts, why }); parts.forEach((q, i) => put('cluster:' + id, id + '_' + (i + 1), q[0], [r3(at[0] + q[1]), r3(at[1] + q[2])], q[3] ? { sortY: r3(at[1] + q[2] + q[3]) } : {})); };
const YR = (n, o, cell) => ({ yard: n, o: o || {}, cell: cell == null ? 4 : cell }), IY = (o) => ({ piece: 'kitchenGarden', o });
const GP = 'Assets/_Project/Art/Sprites/StPeters/Yards/IslandYard_';
cluster('chopping_basil', 'a chopping corner', [-32.2, 4.05], [[pc('woodRow'), 0, 0]], 'Basil’s stove burns wood; it is the only fire he has');
cluster('flowers_rose', 'a flower corner', [28.0, 13.5], [[pc('flowerBorder'), 0.0, 0.7], [YR('hydrangea'), 1.0, -0.2], [YR('trellisVine'), -0.9, 1.0], [gm(WD + 'wheelbarrow', '_5'), -0.7, -0.35]], 'Rose keeps the island’s best garden, and everybody passes it');
cluster('wash_farm', 'a wash corner', [45.4, 18.6], [[pc('washPulley'), -1.6, 2.3], [pc('washTub'), -1.2, -0.2], [pc('buckets'), 0.2, -0.5], [pc('basket', { crop: 'linen' }), 0.5, 1.0]], 'the farmhouse washes for four, in sight of the lane');
cluster('wash_harbour', 'a wash corner', [-10.6, 44.2], [[pc('washTub'), 0.2, 0.5], [pc('buckets'), -0.8, 0.1], [pc('stool'), 1.2, 0.0]], 'two men and one tub, in the lee of the house');
cluster('mending_flakes', 'a mending corner', [37.6, 32.6], [[pc('meshHorse'), 0, 0.3], [pc('stool'), 0.3, -0.5], [gm(WD + 'buoyRack', '_4'), 2.0, 0.6], [gm(WD + 'netPile', '_4'), -1.3, -0.5], [pc('buckets'), 1.0, -0.8]], 'the cannery hands, between the flakes');
cluster('mending_boathouse', 'a boat corner', [168.9, -13.8], [[gm(YD + 'sawhorses', '_d4'), 0, 0.3], [gm(WD + 'crateStack', '_4'), -1.0, 1.1], [pc('buckets'), 0.7, -0.5]], 'planks and paint for whatever lies in the boathouse');
cluster('gear_junior', 'a gear corner', [-19.0, 38.6], [[gm(WD + 'buoyRack', '_4'), 0.0, 0.8], [gm(WD + 'trapStack', '_4'), -0.3, -0.3], [gm(WD + 'floatBags', '_4'), 0.7, -0.5]], 'Junior’s traps and buoys, stacked for the season');
cluster('nets_basil', 'a net corner', [-33.6, 6.6], [[gm(WD + 'netFrame', '_4'), 0, 0.5], [gm(WD + 'netReel', '_4'), 1.0, -0.4], [gm(WD + 'netPile', '_4'), -0.9, -0.6]], 'Basil’s nets, against the loft');
cluster('casks_harbour', 'a fish corner', [-1.3, 43.2], [[gm(WD + 'saltBin', '_4'), 0, 0.5], [gm(WD + 'baitBarrel', '_4'), -1.0, 0.0], [gm(WD + 'guttingTable', '_4'), 0.2, -0.6]], 'two hands who bring their work home');
cluster('potting', 'a potting corner', [-15.1, 17.6], [[pc('pottingBench'), 0, 0.4], [YR('compostBin'), -0.3, -0.9], [pc('basket', { crop: 'cabbage' }), 0.95, 0.0], [pc('buckets'), 0.4, -0.7]], 'the low bench the west garden was promised, off the Garden Walk');
cluster('children_gable', 'a children’s corner', [50.4, 31.2], [[YR('sandbox'), 0, 0], [YR('doghouse'), -1.2, 1.6], [pc('stool'), 1.0, 0.4]], 'Lucie and Sam Landry, in sight of the kitchen window');
cluster('hens_flakes', 'a hen corner', [45.1, 38.6], [[{ game: GP + 'henHouse.png', cell: null }, -0.95, 0.48], [{ game: GP + 'henRunBack.png', cell: null }, 0, 0, 0.75], [{ game: GP + 'henRunFront.png', cell: null }, 0, 0, -0.77], [pc('basket'), 1.0, -1.2]], 'the Gillises keep the hens and sell the eggs to the store');
cluster('gate_nurse', 'a gate corner', [63.0, 28.5], [[YR('mailbox'), 0.9, -0.4], [YR('roseBush'), -0.1, 0.3], [gm(WD + 'bench', '_4'), -1.6, 0.5]], 'somewhere to wait for the nurse');
cluster('drums', 'a drum corner', [184.95, 4.5], [[pc('drumRack'), 0, 0], [gm(WD + 'jerryCans', '_4'), 1.55, -0.2], [gm(WD + 'handTruck', '_4'), -1.4, -0.1]], 'beside the fuel shed, a roll from the wharf');
cluster('porch_teacher', 'a dooryard corner', [38.9, 40.8], [[YR('adirondack'), -0.7, 0.0], [gm(WD + 'bicycle', '_4'), 0.6, 0.75], [YR('birdbath'), -4.7, -0.7]], 'the teacher’s bicycle, and a chair to read in')
;

// ---- what was built on over the years: [metres east, metres north] from the house's own centre ----------------------------------------------
P.addons = []; const addon = (of, piece, o, off, cell, why) => { const h = B.find(b => b.id === of); P.addons.push({ id: of + '_' + piece, of, art: pc(piece, o, cell), offMetres: off, at: [r3(h.at[0] + off[0]), r3(h.at[1] + off[1] * NS)], why }); };
addon('sage_cottage', 'stormPorch', { body: 'spSage', siding: 'clapboard', door: 'spCream' }, [0, -4.8], 4, 'The Shore Walk takes the north-west wind.'); addon('harbour_gable', 'leanTo', { body: 'spTeal', siding: 'shingle', roof: 'spRust', roofTex: 'tin', door: 'spDrift' }, [5.05, 0.6], 2, 'Two cannery hands: boots, oilskins and a place to gut a fish.');
addon('cream_saltbox', 'leanTo', { body: 'spCream', siding: 'clapboard' }, [-4.37, 1.2], 6, 'A cold porch for the boots, on the side away from the sea.'); addon('cream_saltbox', 'outsideStair', { h: 2.6, paint: 'spGreen' }, [3.97, 0.2], 2, 'One hand sleeps up, one down, on different shifts.'); addon('red_saltbox', 'backKitchen', { body: 'spRed', siding: 'clapboard', roof: 'spTin', door: 'spBlue' }, [4.78, 1.9], 2, 'Rose bakes for the store; the oven came out of the house.');
addon('white_farmhouse', 'wallWoodshed', {}, [4.54, 2.2], 2, 'Eileen’s wood, dry and a step from the door.'); addon('white_gable', 'cellarHatch', { paint: 'spGreen' }, [-4.17, 0.8], 6, 'Potatoes for four go under the house.'); addon('school', 'wallWoodshed', {}, [-3.88, 1.6], 6, 'The children bring a stick each, and it goes here.');

// ---- green, garden, yards -------------------------------------------------------------------------------------------------------------------
put('green', 'green_bench', gm(WD + 'bench', '_4'), [-6.6, 25.6], { faces: 's' }); put('green', 'green_bench_2', gm(WD + 'bench', '_4'), [-3.4, 25.6], { faces: 's' }); put('green', 'green_swing', gm(YD + 'swingSet', '_d4'), [-14.2, 23.5]); put('green', 'green_seesaw', pc('seesaw', { tip: -1 }), [-12.2, 22.0]);
put('green', 'horseshoe_w', pc('horseshoePit', { shoes: 1 }), [-10.2, 19.35]); put('green', 'horseshoe_e', pc('horseshoePit'), [-2.2, 19.35]);
[-15.2, -12.9, 0].slice(0, 2).forEach((e, i) => put('green', 'green_hedge_' + i, gm(YD + 'hedgeRun', '_d4'), [e, 19.0]));
put('green', 'green_border_w', pc('flowerBorder'), [-14.6, 25.85]); put('green', 'green_border_e', pc('flowerBorder'), [-9.0, 25.85]);
[22.0, 23.6, 25.2].forEach((y, i) => put('green', 'green_hedge_e' + i, gm(YD + 'hedgeRun', '_d6'), [-0.7, y]));
[19.6, 21.12, 22.64].forEach((y, i) => put('garden', 'garden_hedge_' + i, gm(YD + 'hedgeRun', '_d6'), [-24.0, y]));
put('garden', 'garden_bench', gm(WD + 'bench', '_0'), [-17.5, 15.3], { faces: 'n' }); put('garden', 'garden_raspberry', YR('raspberryRow'), [-24.6, 24.0]); put('garden', 'garden_beans', pc('beanPoles'), [-14.95, 15.3]);
put('garden', 'bed_potato', IY({ crop: 'potato', stage: 'grown' }), [-21.2, 19.9]); put('garden', 'bed_cabbage', IY({ crop: 'cabbage', stage: 'ready' }), [-21.2, 22.6]); put('garden', 'bed_carrot', IY({ crop: 'carrot', stage: 'grown' }), [-21.2, 25.2]);
put('yard:red_saltbox', 'rose_wash', pc('washPulley'), [24.9, 21.6]); put('yard:red_saltbox', 'rose_bush_door', YR('roseBush'), [21.0, 13.6]); put('yard:red_saltbox', 'rose_rhubarb', YR('rhubarb'), [25.7, 13.4]);
put('yard:white_farmhouse', 'farm_potato', IY({ crop: 'potato', stage: 'grown' }), [45.0, 14.6]); put('yard:white_farmhouse', 'farm_lilac', YR('lilac'), [34.0, 13.2]);
// the reason to walk west of the store: its stove wood, stacked for sale where the Bluff Path meets the street, the cart that takes it round,
// and a bench before it that looks over the green
cluster('wood_store', 'a wood corner', [-3.3, 32.5], [[pc('woodRow'), 0.35, 0.75], [gm(WD + 'dockCart', '_3'), -0.95, -0.2], [pc('splitHeap'), 0.75, -0.35], [pc('choppingBlock'), -0.15, -0.55]], 'Fernand sells stove wood by the cartload; every house on the row sends somebody for it, and they stop to talk');
// street frontage: small things on forecourts and verges, never on a lane
for (const [id, a, at] of [['store_border', pc('flowerBorder'), [6.6, 31.6]], ['store_crates', gm(WD + 'crateStack', '_4'), [-0.6, 31.3]], ['post_border', pc('flowerBorder'), [14.4, 32.4]], ['post_bench', gm(WD + 'bench', '_4'), [14.4, 31.2]], ['post_bicycle', gm(WD + 'bicycle', '_4'), [21.3, 32.4]], ['post_mailbox', YR('mailbox'), [19.7, 30.4]], ['bluff_bench', gm(WD + 'bench', '_4'), [-3.8, 30.7]], ['bluff_rose', YR('roseBush'), [-3.4, 35.2]], ['cream_rhubarb', YR('rhubarb'), [25.0, 31.4]], ['gable_border', pc('flowerBorder'), [55.6, 31.6]], ['cape_lilac', YR('lilac'), [33.8, 40.2]], ['ell_border', pc('flowerBorder'), [61.9, 29.7]], ['ell_lilac', YR('lilac'), [68.6, 31.6]], ['farm_beans', pc('beanPoles'), [44.6, 16.7]], ['farm_cabbage', IY({ crop: 'cabbage', stage: 'ready' }), [35.0, 24.4]], ['hedge_farm_a', gm(YD + 'hedgeRun', '_d4'), [38.0, 24.9]], ['hedge_farm_b', gm(YD + 'hedgeRun', '_d4'), [40.3, 24.9]], ['cellar_barrow', gm(WD + 'wheelbarrow', '_5'), [48.2, 12.6]]]) put('street', id, a, at);
for (const y of [13.0, 14.52, 16.04, 17.56]) put('yard:red_saltbox', 'rose_hedge_' + y, gm(YD + 'hedgeRun', '_d6'), [29.8, y]);
// gate leaves, standing open into the yard: a gate the villagers walk through is never drawn shut
for (const [id, kind, at] of [['gate_rose', 'postRail', [23.4, 12.35]], ['gate_school', 'postRail', [-11.4, 30.0]], ['gate_harbour', 'stone', [-6.25, 41.55]]]) put('gate', id, pc('gateLeaf', { kind, open: 1 }), at);
// where each household does its day's work, and where they sit
P.households = [
  { home: 'red_saltbox', who: 'Rose', wash: 'the line behind the house', wood: 'its own woodpile', grows: 'flowers, rhubarb, an apple tree', mends: null, sits: 'the porch chair, the cat willing' },
  { home: 'white_farmhouse', who: 'Raymond and Gisèle Poirier', wash: 'the wash corner in the east yard', wood: 'the woodshed on the wall', grows: 'potatoes, cabbages and beans', mends: null, sits: 'the wrap porch' },
  { home: 'teachers_cape', who: 'Eileen Doiron', wash: 'the farmhouse line, as now', wood: 'its own woodpile', grows: 'flowers', mends: null, sits: 'the School Green’s bench, marking' },
  { home: 'cream_saltbox', who: 'Angus and Theresa Gillis', wash: 'the farmhouse’s wash corner', wood: 'its own woodpile', grows: 'rhubarb, and hens', mends: 'the mending corner at the flakes', sits: 'the blue chair' },
  { home: 'white_gable', who: 'Paul and Monique Landry, Lucie and Sam', wash: 'the swing yard', wood: 'its own woodpile', grows: 'a bed in the west garden', mends: null, sits: 'the porch bench, over the sandbox' },
  { home: 'harbour_gable', who: 'Dougie MacNeil and René Chiasson', wash: 'the tub in the west yard', wood: 'the yard’s woodpile', grows: null, mends: 'the trap bench', sits: 'the stool by the tub' },
  { home: 'sage_cottage', who: 'Junior', wash: 'the oilskin line', wood: 'its own woodpile', grows: 'the dory planter', mends: 'the boat corner by the boathouse', sits: 'the bench on the Shore Walk' },
  { home: 'basil_house', who: 'Basil Samson', wash: 'the tavern’s, by arrangement', wood: 'the chopping corner', grows: null, mends: 'the sawhorses and the anchor by the road, as now', sits: 'the wayside bench' },
  { home: 'general_store', who: 'Marguerite LeBlanc and Fernand Comeau', wash: 'behind the store', wood: null, grows: 'a bed in the west garden', mends: null, sits: 'the store’s bench' },
  { home: 'nurses_ell', who: 'the nurse', wash: 'behind the ell', wood: 'its own woodpile', grows: 'roses', mends: 'people', sits: 'the waiting bench' } ];
P.supper = { table: 'long_table', seats: 24, at: 'the south side of the Hall Square', bare: 'the table stands bare between suppers; the set picture is for the night', lane: 'Rose’s Lane stays open north of it' };
P.lanes = { note: 'the villagers’ lane tree: node, parent, at, via. Node names are kept; only positions and parents change', change: [
  { node: 'cross_walk', parent: 'green', from: [2.5, 12.5], to: [2.5, 11] }, { node: 'green_walk_foot', parent: 'cross_walk', from: [2.5, 15.658], to: [0.9, 13.6] }, { node: 'lane_store', parent: 'green_walk_foot', at: [2.5, 28.3], via: [[0.9, 25.4]] },
  { node: 'yard_saltbox', parent: 'cross_walk', wasParent: 'east_walk_head', from: [13.25, 20.3], to: [23.4, 11] }, { node: 'lane_farmhouse', parent: 'yard_saltbox', wasParent: 'farm_walk_head', from: [34, 18.9], to: [39.2, 11] }, { node: 'east_walk_head', parent: 'lane_store', from: [13.25, 28.3], to: [17.4, 28.3] }, { node: 'farm_walk_head', parent: 'lane_cream_saltbox', from: [34, 28.3], to: [31.2, 28.3] },
  { node: 'garden_gate', parent: 'bluff_walk_foot', wasParent: 'cross_walk', from: [-17.5, 12.5], to: [-17.5, 16.4] } ],
  add: [ { node: 'lane_hall', parent: 'cross_walk', at: [9.3, 11] }, { node: 'hall_door', parent: 'lane_hall', at: [9.3, 15.6] }, { node: 'lane_barren', parent: 'farm_walk_head', at: [41, 28.3] }, { node: 'yard_teachers_cape', parent: 'lane_barren', at: [36.3, 39.9], via: [[41, 39.9]] }, { node: 'yard_nurses_ell', parent: 'green_row_east', at: [65.29, 26.8], via: [[62, 27]] }, { node: 'yard_root_cellar', parent: 'lane_farmhouse', at: [50.4, 11] }, { node: 'yard_farmhouse_wash', parent: 'lane_farmhouse', at: [46.75, 12.85], via: [[39.2, 12.85]] } ],
  note2: 'Rose, the Poiriers and everyone on the lane now reach the store through the Hall Square: that is the reason to cross it.' };
// trees: only where the crown falls on a roof, a yard or a hedge, never on a lane
P.trees = []; const yardTree = (species, at, why, variant) => P.trees.push({ id: 'tree_' + (P.trees.length + 1), species, habit: 'yard', variant: variant || 0, at, why }), tree = (species, stage, at, why, variant) => P.trees.push({ id: 'tree_' + (P.trees.length + 1), species, stage, variant: variant || 0, at, why });
yardTree('MountainAsh', [15.3, 15.2], 'the square’s own tree: compact, upright, red with berries in the fall', 0); tree('RedMaple', 'pole', [-12.0, 14.7], 'its crown stands over the tavern’s roof and closes the green to the south'); tree('RedMaple', 'mature', [-26.8, 20.6], 'the west end of the garden', 1); yardTree('MountainAsh', [-2.9, 21.5], 'the green’s east corner', 1); tree('RedMaple', 'pole', [-7.4, 14.6], 'behind the tavern: the green’s south side, clear of the seesaw', 2); tree('WhiteCedar', 'mature', [-4.0, 14.5], 'behind the tavern, north of the ground kept for it: its top stands over the roof', 2);
yardTree('AppleTree', [28.2, 16.4], 'Rose’s apple', 1); tree('RedOak', 'pole', [46.2, 16.9], 'the farmhouse’s shade'); tree('WhiteBirch', 'pole', [9.2, 40.6], 'between the store and the post office'); tree('WhiteBirch', 'pole', [-3.7, 35.2], 'between the Bluff Path and the store', 2); tree('RedSpruce', 'mature', [22.4, 41.8], 'behind the post office'); tree('WhiteCedar', 'mature', [31.0, 41.8], 'behind the cream saltbox'); tree('RedMaple', 'pole', [-15.6, 38.4], 'behind the school'); tree('TremblingAspen', 'mature', [48.6, 40.6], 'behind the white gable');

// ---- what goes ---------------------------------------------------------------------------------------------------------------------------
P.removedToday = ['IslandVillage/redSaltbox', 'IslandVillage/whiteFarmhouse', 'IslandShops/postOffice', 'StPetersTavernStreet/basil_house', 'Yards/RedSaltbox', 'Yards/WhiteFarmhouse', 'commons.st_peters.square', 'commons.st_peters.west_garden/prop.stp_vl_common_(garden|tool|bench_03|bench_04)', 'StPetersVillageLights/light.st_peters.lantern', 'IslandVillage/', 'IslandShops/', 'StPetersTavernStreet/net_loft', 'StPetersTavernStreet/woodshed'];
fs.mkdirSync(path.join(KIT, 'plan'), { recursive: true }); fs.writeFileSync(path.join(KIT, 'plan/st-peters-village-1.plan.json'), JSON.stringify(P, null, 1) + '\n'); console.log(B.length + ' buildings, ' + L.length + ' paths, ' + P.things.length + ' things, ' + P.trees.length + ' trees');
