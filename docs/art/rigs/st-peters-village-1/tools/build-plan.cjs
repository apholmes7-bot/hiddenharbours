'use strict';
/* build-plan.cjs: writes plan/st-peters-village-1.plan.json. The plan's numbers are here, each with its reason; the JSON is the product.
     node docs/art/rigs/st-peters-village-1/tools/build-plan.cjs
   World units, as docs/design/st-peters-village-plan: x east, y screen-north, 32 px a unit both ways; 1 m of ground north = 0.6428. */
const fs = require('fs'), path = require('path'), KIT = path.resolve(__dirname, '..'), NS = 0.6428, r3 = (v) => +(+v).toFixed(3);
const P = { schema: 'hidden-harbours/st-peters-village-1-plan@1', note: 'Written by tools/build-plan.cjs; do not edit by hand.', units: 'world units: x east, y screen-north; 1 m of ground going north is 0.6428 units; widths in metres', facing: 'cell k looks 45 k degrees clockwise from north; cell 4 shows the front to the camera',
  fixed: { start: [5, 0], junction: [2.5, 7], tavernStrip: [-13.3, 11.5, -1.2, 14.1] }, widths: { street: 4, lane: 2.5, footpath: 1.5, trodden: 0.8 } };

// ---- the square and the green ---------------------------------------------------------------------------------------------------------
P.square = { name: 'the Hall Square', outline: [[0.2, 8.0], [6.2, 7.8], [16.7, 7.8], [16.7, 16.3], [2.6, 17.7], [0.2, 17.7]],
  heart: { surface: 'cobble', poly: [[3.5, 10.0], [4.3, 8.7], [6.2, 8.2], [15.6, 8.2], [16.3, 9.2], [16.3, 14.6], [15.3, 16.0], [12.4, 16.5], [6.0, 16.5], [4.0, 15.9], [3.5, 14.6]] },
  edges: { north: 'the hall’s long front and its porch', east: 'the East Walk, Rose’s fence and her red house', south: 'the low wall, then the slip road', west: 'the tavern’s east gable, across the Green Walk' },
  why: 'The junction where both roads come in opens straight onto it, the hall closes it to the north with its door to the camera, and the way from the store to the tavern, the wharf and Rose’s crosses it.' };
P.green = { name: 'the School Green', outline: [[-16.4, 19.0], [-0.5, 19.0], [-0.5, 26.4], [-16.4, 26.4]], clearMiddle: [-12.2, 20.6, -3.4, 24.8], why: 'Open grass across the street from the school. South of it the tavern’s roof hides the ground up to y 18.8, so nothing is laid lower than that.' };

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
bld('net_loft', 'the red net loft', { game: V + 'stPetersNetLoft.png', cell: '_d4' }, [-30, 8], 4, [4.09, 5.55], front([-30, 8], 5.55), { stays: true, shut: true });
bld('post_office', 'the post office', { game: S + 'postOffice.png', cell: '_d4' }, [16.5, 35.766], 4, [7, 8.5], [18.18, 33.034], { movesFrom: [15, 43], why: 'The plan of 2025-11 gave it this lot and its path ends there today; the building never came. Its front joins the store’s.' });
bld('red_saltbox', 'the red saltbox', { game: V + 'redSaltbox.png', cell: '_d4' }, [22.6, 18.0], 4, [6.96, 8.68], front([22.6, 18.0], 8.68), { movesFrom: [25, 8], turnsFrom: 6, why: 'The east side of the square. Turned a quarter so its own front door meets the lane and the camera sees it.' });
bld('white_farmhouse', 'the white farmhouse', { game: V + 'whiteFarmhouse.png', cell: '_d4' }, [38.2, 16.9], 4, [7.68, 9.94], front([38.2, 16.9], 9.94), { movesFrom: [21, 26], turnsFrom: 5, why: 'The biggest lot, at the end of the lane, room round it for a kitchen garden. Off the street it stands on today.' });
bld('basil_house', 'Basil’s gambrel', { house: 'basilGambrel' }, [-24, 8.6], 4, [6.84, 8.47], front([-24, 8.6], 8.47), { isNew: true, replaces: 'the second white gable picture, in the same place on the same footprint with the same door', why: 'One man and his boats: low eaves, a loft to hang gear in.' });
bld('island_hall', 'the island hall', { piece: 'islandHall', o: { state: 'mended' } }, [9.3, 20.7], 4, [13.2, 9.0], front([9.3, 20.7], 9.0), { isNew: true, states: ['tired', 'mended'], why: 'The weekly evening and the winter suppers. The north side of the square; its roof stops short of Green Row, so it hides nobody on the street.' });
P.buildings = B;

// ---- paths: every one ends at a door, a gate, a seat, the water or another path --------------------------------------------------------------
const L = []; const path_ = (id, name, cls, surface, pts, ends, x) => L.push(Object.assign({ id, name, class: cls, widthMetres: P.widths[cls], surface, pts, ends }, x || {}));
path_('green_row', 'Green Row', 'street', 'gravel', [[-19, 28.3], [57, 28.3]], ['path:bluff_walk', 'path:plot_path'], { route: 'route.stpeters.school_lane' });
path_('green_step', 'the Green Step', 'lane', 'gravel', [[2.5, 7], [2.5, 11]], ['junction', 'path:square_lane'], { route: 'route.stpeters.green_step' });
path_('green_walk', 'the Green Walk', 'footpath', 'flag', [[2.5, 11], [0.9, 13.6], [0.9, 25.4], [2.5, 28.3]], ['path:green_step', 'path:green_row'], { route: 'route.stpeters.green_walk', was: 'straight up x 2.5; now round the hall’s west end' });
path_('square_lane', 'Rose’s Lane', 'lane', 'gravel', [[2.5, 11], [38.2, 11]], ['path:green_step', 'gate:white_farmhouse'], { route: 'route.stpeters.cross_walk_east', was: 'y 12.5, stopping at the East Walk' });
path_('east_walk', 'the East Walk', 'footpath', 'gravel', [[17.4, 11], [17.4, 28.3]], ['path:square_lane', 'path:green_row'], { route: 'route.stpeters.east_walk', was: 'x 13.25' });
path_('farm_walk', 'the Farm Walk', 'footpath', 'dirt', [[30.2, 28.3], [30.2, 11]], ['path:green_row', 'path:square_lane'], { route: 'route.stpeters.farm_walk', was: 'x 34, stopping at y 17.9' });
path_('bluff_path', 'the Bluff Path', 'footpath', 'dirt', [[-6.25, 28.3], [-6.25, 41.5]], ['path:green_row', 'gate:harbour_gable'], { route: 'route.stpeters.bluff_path' });
path_('bluff_walk', 'the Bluff Walk', 'footpath', 'dirt', [[-17.5, 28.3], [-17.5, 34.5]], ['path:green_row', 'path:shore_walk'], { route: 'route.stpeters.bluff_walk' });
path_('shore_walk', 'the Shore Walk', 'footpath', 'dirt', [[-37.409, 34.5], [-17.5, 34.5]], ['shore', 'path:bluff_walk'], { route: 'route.stpeters.shore_walk' });
path_('garden_walk', 'the Garden Walk', 'footpath', 'dirt', [[-17.5, 28.3], [-17.5, 14.6]], ['path:green_row', 'gate:west_garden'], { route: 'route.stpeters.garden_walk', was: 'joined to the Garden Path at y 12.5, which ran through the ground kept for the tavern' });
path_('barren_gap', 'the Barren Gap', 'footpath', 'dirt', [[41, 28.3], [41, 43.5]], ['path:green_row', 'shore'], { route: 'route.stpeters.barren_gap', note: 'meets the barren path of terrain pass 9 at its north end' });
path_('plot_path', 'Ginny’s path', 'footpath', 'dirt', [[57, 28.3], [62, 27], [76.74, 26.13]], ['path:green_row', 'gate:ginny_plot'], { route: 'route.stpeters.plot_path' });
const walk = (id, pts, surface) => path_('walk_' + id, 'the walk to ' + B.find(b => b.id === id).name, 'footpath', surface || 'dirt', pts, ['path', 'door:' + id], { route: 'route.stpeters.' + id + '_walk' });
walk('school', [[-11.4, 28.3], [-11.4, 32.97]]); walk('general_store', [[2.5, 28.3], [2.5, 32.209]], 'flag'); walk('post_office', [[18.18, 28.3], [18.18, 33.034]], 'flag'); walk('cream_saltbox', [[28.5, 28.3], [28.5, 32.98]]); walk('white_gable', [[53, 28.3], [53, 32.48]]); walk('sage_cottage', [[-21.5, 34.5], [-21.5, 39.05]]); walk('harbour_gable', [[-6.25, 41.5], [-6.25, 43.97]]);
walk('red_saltbox', [[22.6, 11], [22.6, 15.21]], 'flag'); walk('white_farmhouse', [[38.2, 11], [38.2, 13.7]], 'flag'); walk('island_hall', [[9.3, 11], [9.3, 17.8]], 'flag');
path_('green_crossing', 'the trodden line over the green', 'trodden', 'trod', [[-17.5, 20.7], [-12, 20.4], [0.9, 20.6]], ['path:garden_walk', 'path:green_walk'], { note: 'worn by feet, south of the open middle' });
P.paths = L;
P.roadsUnchanged = ['bar_road', 'slip_road', 'landing'];

// ---- fences: a run between two points, walked in panels; gates are the only holes ---------------------------------------------------------------
P.fences = []; const yard = (id, of, kind, x0, y0, x1, y1, gx, gw) => { const g = (gw || 1.8) / 2; P.fences.push({ id, of, kind, runs: [[[x0, y0], [gx - g, y0]], [[gx + g, y0], [x1, y0]], [[x1, y0], [x1, y1]], [[x1, y1], [x0, y1]], [[x0, y1], [x0, y0]]], gates: [{ at: [gx, y0], widthMetres: gw || 1.8, leaf: kind, open: true }] }); };
yard('fence_red_saltbox', 'red_saltbox', 'postRail', 18.7, 12.3, 29.2, 22.4, 22.6); yard('fence_white_farmhouse', 'white_farmhouse', 'picket', 31.6, 12.2, 46.4, 21.8, 38.2);
P.fences.push({ id: 'fence_green', of: 'green', kind: 'postRail', runs: [[[-16.3, 26.45], [-12.7, 26.45]], [[-10.1, 26.45], [-0.7, 26.45]]], gates: [{ at: [-11.4, 26.45], widthMetres: 2.6, leaf: null, open: true, note: 'open, across from the school gate' }] });
P.fencesUnchanged = ['School', 'SageCottage', 'HarbourGable', 'WhiteGable', 'GinnyPlot'];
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
put('square', 'hall_border_w', gm(YD + 'borderBed', '_d4'), [4.9, 17.35]); put('square', 'hall_border_e', gm(YD + 'borderBed', '_d4'), [13.7, 17.35]);
put('square', 'fiddler', pc('fiddlerStand'), [14.0, 11.95].map((v, i) => i ? 12.75 : 11.6)); P.moves = [{ id: 'StPetersVillageCommons/roadside/prop.stp_vl_road_harbour_sign_01', from: [9.5, 7.372], to: [18.0, 6.6], why: 'it stood before the long table; east of the wall it is the first thing seen coming up from the wharf' }];
put('square', 'square_bench', gm(WD + 'bench', '_4'), [13.6, 15.7], { faces: 's' });
P.lights = []; const lamp = (id, at, by) => { P.lights.push({ id, kind: 'lanternPost', at, lit: 'dusk', by }); put('light', id, gm(WD + 'lanternPost', '_4'), at); };
lamp('post_green', [3.7, 8.6], 'whoever is last up from the slip'); lamp('post_square_e', [16.0, 10.0], 'Rose'); lamp('post_green_walk', [2.5, 26.4], 'Marguerite, closing up'); lamp('post_farm_walk', [31.2, 26.5], 'Eileen, home from the school'); lamp('post_barren_gap', [42.42, 30.085], 'the cannery hands'); lamp('post_bluff_walk', [-16.3, 27.0], 'Junior');
for (const b of B) if (!['net_loft', 'tavern'].includes(b.id)) P.lights.push({ id: 'door_' + b.id, kind: 'doorLantern', at: [r3(b.door.at[0] + 0.9), r3(b.door.at[1] + 0.3)], lit: 'dusk to bedtime', by: 'the household' });
P.lights.push({ id: 'hearth_fire', kind: 'fire', at: [5.6, 13.6], lit: 'a hall night or a warm evening' });
// the chopping corner: behind the hall’s east end, where the wood for its stove comes in
P.clusters = []; const cluster = (id, name, at, parts, why) => { P.clusters.push({ id, name, at, parts, why }); parts.forEach((q, i) => put('cluster:' + id, id + '_' + (i + 1), q[0], [r3(at[0] + q[1]), r3(at[1] + q[2])])); };
cluster('chopping_basil', 'a chopping corner', [-28.0, 6.6], [[pc('woodRow'), 0.2, 0.5], [pc('choppingBlock'), -0.6, -0.4], [pc('splitHeap'), 0.5, -0.55]], 'Basil’s stove burns wood; it is the only fire he has');
cluster('chopping_rose', 'a chopping corner', [27.3, 13.6], [[pc('woodRow'), 0.3, 0.7], [pc('sawbuck'), -1.0, -0.2], [pc('choppingBlock'), 0.5, -0.35], [pc('splitHeap'), 1.0, 0.05]], 'by the east fence, seen from the lane');

// ---- what was built on over the years: [metres east, metres north] from the house's own centre ----------------------------------------------
P.addons = []; const addon = (of, piece, o, off, cell, why) => { const h = B.find(b => b.id === of); P.addons.push({ id: of + '_' + piece, of, art: pc(piece, o, cell), offMetres: off, at: [r3(h.at[0] + off[0]), r3(h.at[1] + off[1] * NS)], why }); };
addon('sage_cottage', 'stormPorch', { body: 'spSage', siding: 'clapboard', door: 'spCream' }, [0, -4.8], 4, 'The Shore Walk takes the north-west wind.'); addon('harbour_gable', 'leanTo', { body: 'spTeal', siding: 'shingle', roof: 'spRust', roofTex: 'tin', door: 'spDrift' }, [5.05, 0.6], 2, 'Two cannery hands: boots, oilskins and a place to gut a fish.');
addon('cream_saltbox', 'outsideStair', { h: 2.6, paint: 'spGreen' }, [3.97, 0.2], 2, 'One hand sleeps up, one down, on different shifts.'); addon('red_saltbox', 'backKitchen', { body: 'spRed', siding: 'clapboard', roof: 'spTin', door: 'spBlue' }, [4.78, 1.9], 2, 'Rose bakes for the store; the oven came out of the house.');
addon('white_farmhouse', 'wallWoodshed', {}, [4.54, 2.2], 2, 'Eileen’s wood, dry and a step from the door.'); addon('white_gable', 'cellarHatch', { paint: 'spGreen' }, [-4.17, 0.8], 6, 'Potatoes for four go under the house.'); addon('school', 'wallWoodshed', {}, [-3.88, 1.6], 6, 'The children bring a stick each, and it goes here.');

// ---- green, garden, yards -------------------------------------------------------------------------------------------------------------------
const YR = (n, o, cell) => ({ yard: n, o: o || {}, cell: cell == null ? 4 : cell }), IY = (o) => ({ piece: 'kitchenGarden', o });
put('green', 'green_bench', gm(WD + 'bench', '_4'), [-6.6, 25.6], { faces: 's' }); put('green', 'green_bench_2', gm(WD + 'bench', '_4'), [-3.4, 25.6], { faces: 's' }); put('green', 'green_swing', gm(YD + 'swingSet', '_d4'), [-14.2, 24.2]); put('green', 'green_seesaw', pc('seesaw', { tip: -1 }), [-14.0, 22.2]);
put('green', 'horseshoe_w', pc('horseshoePit', { shoes: 1 }), [-10.2, 19.35]); put('green', 'horseshoe_e', pc('horseshoePit'), [-2.2, 19.35]);
[-15.2, -12.9, 0].slice(0, 2).forEach((e, i) => put('green', 'green_hedge_' + i, gm(YD + 'hedgeRun', '_d4'), [e, 19.0]));
put('green', 'green_border_w', YR('borderBed'), [-14.4, 26.0]); put('green', 'green_border_e', YR('borderBed'), [-0.9 - 9.2, 25.95]);
[22.0, 23.6, 25.2].forEach((y, i) => put('green', 'green_hedge_e' + i, gm(YD + 'hedgeRun', '_d6'), [-0.7, y]));
[14.6, 16.12, 17.64, 19.16, 20.68, 22.2].forEach((y, i) => put('garden', 'garden_hedge_' + i, gm(YD + 'hedgeRun', '_d6'), [-24.0, y]));
put('garden', 'garden_bench', gm(WD + 'bench', '_4'), [-20.6, 24.9], { faces: 's' }); put('garden', 'garden_raspberry', YR('raspberryRow'), [-21.2, 23.4]); put('garden', 'garden_barrel', YR('rainBarrel'), [-18.7, 23.6]); put('garden', 'garden_compost', YR('compostBin'), [-15.4, 16.6]); put('garden', 'garden_beans', YR('vegRows'), [-15.0, 18.0]);
put('garden', 'bed_potato', IY({ crop: 'potato', stage: 'grown' }), [-21.2, 15.6]); put('garden', 'bed_cabbage', IY({ crop: 'cabbage', stage: 'ready' }), [-21.2, 18.4]); put('garden', 'bed_carrot', IY({ crop: 'carrot', stage: 'grown' }), [-21.2, 21.2]);
put('yard:red_saltbox', 'rose_wash', gm(YD + 'clothesline', '_d4'), [27.0, 19.2]); put('yard:red_saltbox', 'rose_bush_door', YR('roseBush'), [20.4, 13.6]); put('yard:red_saltbox', 'rose_rhubarb', YR('rhubarb'), [25.0, 13.4]);
put('yard:white_farmhouse', 'farm_potato', IY({ crop: 'potato', stage: 'grown' }), [44.0, 14.6]); put('yard:white_farmhouse', 'farm_wash', gm(YD + 'clothesline', '_d4'), [44.2, 19.4]); put('yard:white_farmhouse', 'farm_lilac', YR('lilac'), [33.0, 13.2]);
// trees: only where the crown falls on a roof, a yard or a hedge, never on a lane
P.trees = []; const tree = (species, stage, at, why, variant) => P.trees.push({ id: 'tree_' + (P.trees.length + 1), species, stage, variant: variant || 0, at, why });
tree('RedMaple', 'young', [16.0, 14.9], 'the square’s own tree: small enough to see the hall past', 1); tree('RedMaple', 'pole', [-12.0, 14.7], 'its crown stands over the tavern’s roof and closes the green to the south'); tree('RedMaple', 'mature', [-24.6, 21.6], 'the west end of the garden', 1); tree('WhiteBirch', 'pole', [-2.6, 21.2], 'the green’s east corner', 1); tree('RedMaple', 'pole', [-14.9, 19.7], 'the green’s west corner', 2); tree('WhiteCedar', 'mature', [-4.0, 14.5], 'behind the tavern, north of the ground kept for it: its top stands over the roof', 2);
tree('AppleTree', 'pole', [28.0, 16.3], 'Rose’s apple'); tree('RedOak', 'pole', [45.0, 16.9], 'the farmhouse’s shade'); tree('WhiteBirch', 'pole', [9.2, 40.6], 'between the store and the post office'); tree('RedSpruce', 'mature', [22.4, 41.8], 'behind the post office'); tree('WhiteCedar', 'mature', [33.2, 40.2], 'behind the cream saltbox'); tree('RedMaple', 'pole', [-15.6, 38.4], 'behind the school'); tree('TremblingAspen', 'mature', [48.6, 40.6], 'behind the white gable');

// ---- what goes ---------------------------------------------------------------------------------------------------------------------------
P.removedToday = ['IslandVillage/redSaltbox', 'IslandVillage/whiteFarmhouse', 'IslandShops/postOffice', 'StPetersTavernStreet/basil_house', 'Yards/RedSaltbox', 'Yards/WhiteFarmhouse', 'commons.st_peters.square', 'commons.st_peters.west_garden/prop.stp_vl_common_(garden|tool|bench_03|bench_04)', 'StPetersVillageLights/light.st_peters.lantern', 'IslandVillage/', 'IslandShops/', 'StPetersTavernStreet/net_loft'];
fs.mkdirSync(path.join(KIT, 'plan'), { recursive: true }); fs.writeFileSync(path.join(KIT, 'plan/st-peters-village-1.plan.json'), JSON.stringify(P, null, 1) + '\n'); console.log(B.length + ' buildings, ' + L.length + ' paths, ' + P.things.length + ' things, ' + P.trees.length + ' trees');
