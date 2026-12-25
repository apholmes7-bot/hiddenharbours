'use strict';
/* PORT HARDING, the plan as data, set out by hand. Region metres: x east, y north, centre (0, 0). Heights in metres about mean sea level.
   build.cjs makes the ground files and plan.json from this; the scenes, the pictures, the lists and the checks read the same numbers.
   On the map a metre is 32 px both ways. A piece carries its own squash, so a thing W x D true metres covers W x D * 0.643 on the map.
   A wall's face hangs below its lip: height x 0.766. Low ground at a wall's foot is therefore set out where the EYE sees it, 5.8 m south of the long wharf's edge. */
const P = module.exports = {};
P.SIZE = [800, 560]; P.X0 = -400; P.Y1 = 280; P.PER = 2; P.RANGE = [-24, 24]; P.DEPTH = 0.643; P.UP = 0.766;
P.ORIGIN = [-3620, -1540];
P.frame = { rect: [-4020, -1820, -3220, -1260], cobbs_flats: [-3220, -1980, -2020, -980], home: 'Fraser\'s Passage and Cobb\'s Flats lie between this port and home' };

/* ---- the tide: ten metres from the lowest low to the highest high. One number, kept to everywhere ---- */
P.TIDE = 5.0; P.NEAP = 2.25;
P.WATERS = [ // the five waters every shore piece and wharf is drawn for
  { id: 'full', name: 'Full', z: 5.0, say: 'the top of a big tide: boats ride level with the wharf' },
  { id: 'falling', name: 'Falling', z: 3.0, say: 'the marsh has come out; the ladders begin to show' },
  { id: 'half', name: 'Half', z: 0, say: 'the high flats are bare; there is still water at the wharf' },
  { id: 'last', name: 'The last of it', z: -1.3, say: 'knee deep at the wharf; the boats have sat down' },
  { id: 'empty', name: 'Empty', z: -5.0, say: 'mud and the brook, and ships afloat in the Hole' }];

/* ---- the mud's edge: the foot of the banks, at about +2. The harbour lies inside this line and opens to the east ---- */
P.basin = [
  [440, 316], [400, 296], [378, 291], [358, 270], [332, 262], [314, 241], [296, 232], [287, 214], [264, 205], [250, 186], [226, 180], [216, 161], [197, 150], [186, 133], [168, 121], [157, 108], [140, 99], [122, 94], [104, 91],
  [60, 91], [-60, 91], [-86, 94], [-110, 92], [-136, 90], [-143, 97], [-145.5, 112], [-147, 130], [-150, 152], [-153, 168],
  [-161, 168], [-162, 152], [-162, 130], [-163, 112], [-167, 98], [-176, 88], [-194, 80], [-214, 74], [-230, 74], [-248, 56], [-264, 50], [-282, 30], [-287, 13], [-301, -4], [-303, -28], [-294, -50], [-272, -66],
  [-246, -90], [-216, -92], [-196, -107], [-168, -106], [-142, -121], [-112, -120], [-90, -137], [-62, -136], [-34, -153], [-8, -150], [20, -169], [50, -167], [84, -181], [112, -180], [137, -199], [168, -196], [190, -215], [222, -217], [246, -237], [276, -233], [306, -256], [336, -257], [362, -281], [400, -294], [440, -314]];
/* the bed at the east edge, own y and height: Cobb's Flats as the world chart has it. The neighbour is the authority */
P.seam = [[280, 1.468], [270, 1.291], [260, 1.149], [250, .954], [240, .729], [230, .490], [220, .247], [210, .001], [200, -.239], [190, -.466], [180, -.672], [170, -.847], [160, -.976], [150, -1.060], [140, -1.131], [130, -1.179], [120, -1.206], [110, -1.205], [100, -1.194], [90, -1.185], [80, -1.179], [70, -1.401], [60, -1.937], [50, -2.676], [40, -3.503], [30, -4.303], [20, -4.955], [10, -5.342], [0, -5.4],
  [-10, -5.4], [-20, -5.4], [-30, -5.4], [-40, -5.4], [-50, -5.365], [-60, -5.018], [-70, -4.398], [-80, -3.620], [-90, -2.780], [-100, -1.976], [-110, -1.311], [-120, -.916], [-130, -.777], [-140, -.640], [-150, -.502], [-160, -.343], [-170, -.190], [-180, -.010], [-190, .160], [-200, .312], [-210, .434], [-220, .513], [-230, .539], [-240, .690], [-250, .787], [-260, .930], [-270, 1.138], [-280, 1.286]];

/* ---- the channel and the threads of water left in it ---- */
P.channel = { id: 'way.phg_channel', name: 'the channel', what: 'dries west of x 214; only the brook\'s thread runs in it at low water', pts: [[-326, -22], [-262, -34], [-196, -34], [-128, -24], [-62, -34], [10, -40], [84, -36], [150, -34], [206, -26], [256, -22], [330, -20], [400, -20], [440, -20]],
  z: [2.0, -.2, -1.35, -2.0, -2.3, -2.6, -2.95, -3.4, -4.1, -5.2, -5.4, -5.4, -5.4], half: [1.6, 4, 7, 9, 11, 13, 15, 18, 22, 28, 36, 40, 40], side: 6.5 };
P.creek = { id: 'way.phg_creek', name: 'the creek', pts: [[-150, 282], [-156, 240], [-163, 208], [-158, 184], [-157, 168], [-155.5, 150], [-154.5, 130], [-154, 112], [-150, 96], [-141, 78], [-126, 62], [-104, 54], [-78, 51], [-46, 53], [-14, 48], [8, 34], [16, 12], [34, -8], [58, -31]],
  z: [12.4, 9.6, 7.4, 5.3, 3.3, 2.0, 1.1, .5, -.1, -.8, -1.45, -1.85, -2.0, -2.1, -2.2, -2.3, -2.45, -2.6, -2.8], half: [1.2, 1.3, 1.4, 1.8, 1.8, 2, 2.2, 2.4, 2.8, 3, 3.2, 3.2, 3, 3, 3, 3.2, 3.4, 3.8, 4], side: 2.2, tideTo: 'the riffle at y 184: the tide reaches it on big springs and no further' };
P.south_gut = { id: 'way.phg_south_gut', name: 'the south gut', pts: [[-30, -214], [-22, -186], [-4, -158], [22, -128], [30, -96], [58, -64], [84, -38]], z: [4.7, 3.4, 1.6, -.4, -1.5, -2.3, -2.95], half: [1, 1.4, 2, 2.4, 3, 3.4, 4], side: 2.4 };
/* the thread: water that is still there when the tide is out. half: the wet width's half; it lies .3 deep in its own small bed */
P.threads = [
  { id: 'thread.phg_brook', name: 'the brook', from: 'creek', half: 1.15, deep: .34, wander: 1.4 },
  { id: 'thread.phg_channel', name: 'the brook, down the channel', from: 'channel', half: 1.7, deep: .34, wander: 5.5, x: [10, 262] },
  { id: 'thread.phg_head', name: 'the head gut', from: 'channel', half: .7, deep: .22, wander: 3, x: [-300, 10] },
  { id: 'thread.phg_south', name: 'the south gut', from: 'south_gut', half: .6, deep: .22, wander: 1.2 }];
/* small drains in the mud; the last water runs down them. [points], half width, how deep */
P.guts = [
  [[-120, 34], [-96, 20], [-84, 2], [-60, -10], [-44, -32]], [[30, 56], [38, 40], [34, 22], [22, 10]], [[94, 48], [101, 34], [96, 14], [112, -8], [118, -32]], [[150, 74], [146, 48], [158, 22], [154, -4], [166, -28]],
  [[236, 130], [228, 100], [240, 72], [230, 44], [232, 8]], [[290, 190], [276, 160], [286, 128], [270, 100]], [[340, 214], [352, 180], [344, 150], [362, 110], [360, 66]],
  [[-226, 46], [-214, 22], [-218, 0], [-204, -28]], [[-256, -58], [-240, -48], [-232, -36]], [[-156, -88], [-140, -70], [-146, -52], [-126, -28]], [[-80, -116], [-58, -98], [-56, -76], [-30, -62], [-22, -42]], [[110, -150], [104, -120], [120, -94], [116, -66], [130, -46]], [[196, -182], [190, -146], [206, -116], [200, -84], [216, -50]], [[290, -218], [276, -180], [292, -146], [284, -112], [300, -78]], [[356, -240], [366, -200], [352, -164], [362, -132]]].map((pts, i) => ({ id: 'gut.phg_' + (i + 1), pts, half: 1.1 + (i % 3) * .35, deep: .5 + (i % 4) * .12 }));

/* ---- the Hole: where a ship lies afloat on every tide ---- */
P.hole = { id: 'hole.phg', name: 'the Hole', at: [306, -22], r: [68, 26], bed: -11.2, side: 3.0, why: 'the ebb is squeezed round Dulse Ledge and has scoured the bottom out' };
P.ledge = { id: 'ledge.phg_dulse', name: 'Dulse Ledge', poly: [[246, 32], [262, 26], [284, 23], [306, 22], [330, 24], [350, 28], [366, 38], [360, 50], [338, 58], [312, 60], [288, 57], [264, 52], [248, 44]], top: -1.0, foot: -5.6, what: 'grey rock in steps, facing south over the Hole; dulse on its low steps, rockweed above' };
P.rocks = [{ at: [226, 158], r: 9, top: 3.2 }, { at: [352, 246], r: 12, top: 4 }, { at: [128, -170], r: 7, top: 1.6 }];
/* bars: the backs of the flats, dry first */
P.bars = [{ at: [30, 26], r: [54, 13], up: .28 }, { at: [-120, 8], r: [34, 12], up: .45 }, { at: [150, -86], r: [70, 17], up: .75 }, { at: [20, -92], r: [44, 15], up: .55 }, { at: [250, -130], r: [60, 20], up: .6 }, { at: [300, 104], r: [52, 16], up: .4 }, { at: [170, 40], r: [36, 12], up: .3 }];

/* ---- salt marsh: the tide covers it only near the top of the springs. dyke: the line that holds the sea off the meadows ---- */
P.dyke = { id: 'dyke.phg_great', name: 'the dyke', crest: 6.7, half: 1.3, side: 1.7, pts: [[-167, 107], [-182, 103], [-204, 99], [-236, 94], [-270, 82], [-304, 61], [-334, 34], [-350, 2], [-350, -36], [-338, -70], [-310, -98], [-270, -118], [-226, -131], [-180, -143], [-130, -156], [-84, -168], [-40, -179], [10, -190], [60, -203], [92, -213]] };
P.marshes = [
  { id: 'marsh.phg_head', name: 'the head marsh', z: 4.15, edge: 1.5, poly: 'between the mud and the dyke' },
  { id: 'marsh.phg_creek', name: 'the marsh at the creek mouth', z: 3.6, edge: 1.3, poly: [[-168, 97], [-176, 90], [-196, 81], [-212, 74], [-206, 62], [-190, 56], [-174, 60], [-166, 72], [-163, 86]] },
  { id: 'marsh.phg_isle_w', name: 'the west hummock', z: 3.3, edge: 1.2, poly: [[-262, 20], [-246, 26], [-228, 20], [-222, 8], [-234, -4], [-252, -6], [-266, 4]] },
  { id: 'marsh.phg_isle_s', name: 'the south hummock', z: 3.2, edge: 1.2, poly: [[-126, -92], [-108, -86], [-88, -92], [-82, -106], [-98, -116], [-120, -112]] },
  { id: 'marsh.phg_south', name: 'the south marsh', z: 4.05, edge: 1.4, poly: [[60, -174], [84, -181], [130, -194], [176, -208], [220, -223], [262, -239], [306, -257], [350, -275], [362, -284], [310, -284], [262, -270], [214, -252], [168, -236], [120, -222], [92, -214], [62, -203]] },
  { id: 'marsh.phg_north', name: 'the north marsh', z: 4.0, edge: 1.4, poly: [[206, 150], [236, 176], [270, 204], [306, 234], [340, 262], [352, 284], [322, 284], [296, 256], [262, 226], [230, 198], [204, 170], [196, 156]] }];
/* ponds on the marsh, left by the tide: each in a bowl of its own, clear of the creeks, or it would run out into them */
P.pans = [[-294, 26, 5, 3], [-318, 8, 4, 3], [-328, -44, 6, 3.4], [-296, -76, 5, 3], [-258, -100, 6, 3], [-196, -122, 5, 2.6], [-110, -146, 6, 2.6], [-26, -170, 5, 2.4], [140, -210, 5, 2.6], [236, -244, 6, 3], [276, 224, 5, 3], [-228, 84, 4, 2.4], [-300.8, 38, 2.3, 1.3]].map(([x, y, a, b], i) => ({ id: 'pan.phg_' + (i + 1), c: [x, y], r: [a, b] }));
P.marsh_creeks = [[[-346, -8], [-330, -20], [-312, -14], [-300, -24]], [[-300, 48], [-292, 34], [-282, 30], [-274, 18]], [[-318, -84], [-304, -70], [-290, -64], [-276, -60]], [[-150, -140], [-146, -126], [-138, -112], [-142, -96]], [[-238, 86], [-230, 72], [-224, 62], [-214, 48]], [[190, -236], [186, -216], [196, -200], [194, -180]]].map((pts, i) => ({ id: 'marshcreek.phg_' + (i + 1), pts, half: .8 }));

/* ---- drained meadows behind the dyke, in strips; ditches between them. They lie a hand above the highest tide ---- */
P.MEADOW_Z = 5.5;
P.meadows = [
  { id: 'meadow.phg_west', name: 'the west meadows', poly: [[-167, 106], [-204, 101], [-236, 96], [-270, 84], [-304, 63], [-334, 36], [-351, 2], [-351, -36], [-338, -72], [-310, -100], [-330, -122], [-366, -146], [-420, -160], [-420, 118], [-352, 122], [-310, 122], [-270, 110], [-236, 106], [-200, 106]] },
  { id: 'meadow.phg_south', name: 'the south meadows', poly: [[-310, -100], [-270, -120], [-226, -133], [-180, -145], [-130, -158], [-84, -170], [-40, -181], [10, -192], [60, -205], [92, -215], [88, -232], [40, -238], [-20, -228], [-90, -216], [-160, -200], [-230, -186], [-290, -168], [-330, -140], [-330, -122]] }];
P.ditches = [[[-352, 86], [-372, 78], [-400, 82]], [[-356, 40], [-376, 38], [-400, 42]], [[-358, -6], [-378, -8], [-400, -4]], [[-356, -52], [-376, -54], [-400, -50]], [[-344, -88], [-360, -104], [-384, -112], [-400, -112]], [[-276, -126], [-284, -146], [-280, -166]], [[-216, -140], [-222, -160], [-218, -182]], [[-150, -156], [-156, -176], [-152, -198]], [[-62, -180], [-68, -198], [-64, -216]], [[28, -200], [24, -216], [28, -234]], [[-300, 74], [-306, 96], [-300, 116]], [[-250, 94], [-252, 108]], [[-128, 128], [-132, 122], [-132.4, 117]]].map((pts, i) => ({ id: 'ditch.phg_' + (i + 1), pts, half: .55, bed: 5.02, water: 5.14 }));

/* ---- walls: true steps, water or mud on the south. top is the walking height ---- */
P.DECK = 5.8; P.BED = -1.8; P.FOOT = +((5.8 + 1.8) * .766).toFixed(2); // 5.82 m of map: how far the long wharf's face hangs
P.quays = [
  { id: 'wall.phg_wharf_west', a: [-60, 88], b: [-60, 70], top: 5.8 }, { id: 'wall.phg_wharf', a: [-60, 70], b: [60, 70], top: 5.8, foot: -1.8, name: 'the long wharf' }, { id: 'wall.phg_wharf_east', a: [60, 70], b: [60, 76], top: 5.8 },
  { id: 'wall.phg_yard', a: [60, 76], b: [104, 76], top: 5.8, foot: -1.7, name: 'the yard\'s face' }, { id: 'wall.phg_yard_east', a: [104, 76], b: [104, 96], top: 5.8 },
  { id: 'wall.phg_creek_wharf_west', a: [-136, 100], b: [-136, 86], top: 5.6 }, { id: 'wall.phg_creek_wharf', a: [-136, 86], b: [-110, 86], top: 5.6, foot: -.9, name: 'the creek wharf' }, { id: 'wall.phg_creek_wharf_east', a: [-110, 86], b: [-110, 100], top: 5.6 },
  { id: 'wall.phg_bank', a: [-110, 100], b: [-60, 100], top: 5.8, foot: .6, name: 'the stone bank under the store' }];
P.faces = { wharf: 'round timber piles in rows under a plank deck: green weed low, black slime above it, silver wood at the top; dark behind', yard: 'close-set squared timbers', creek_wharf: 'log cribs filled with field stone, the oldest work here', bank: 'laid grey stone' };
P.made = { id: 'ground.phg_made', z: 5.8, poly: [[-136, 86], [-110, 86], [-110, 100], [-60, 100], [-60, 70], [60, 70], [60, 76], [104, 76], [104, 104], [100, 109], [-134, 109], [-136, 104]] };
P.wharf = { id: 'wharf.phg_long', deck: [[-60, 70], [60, 70], [60, 86], [-60, 86]], z: 5.8, on: 'piles', bays: 3.0, posts: 41, note: 'the bank stands behind the last row of piles at y 86; east of x 60 the ground is solid',
  under: { id: 'under.phg_wharf', poly: [[-60, 64.2], [60, 64.2], [60, 80.2], [-60, 80.2]], z: [-1.8, 1.4], what: 'the ground under the deck, set out where the eye sees it. The game keeps it as its own small place: when the player walks in, the deck and the sheds above go away', dry: 'when the water is below -1.8 at the front row, +0.2 at the back' } };
P.crib = { id: 'wharf.phg_creek', deck: [[-136, 86], [-110, 86], [-110, 96], [-136, 96]], z: 5.6 };

/* ---- floating stages, on poles; and the brow, a long stair on wheels, from the wharf down to them ---- */
P.stages = [
  { id: 'stage.phg_visitors', name: 'the visitors\' stage', at: [-83, 63.2], size: [18, 3.4], deck: .55, poles: [-91, -83, -75], poleTop: 7.4, rests: -1.8, what: 'for visitors who want no ladder: it goes up and down with the water and sits on the mud between' },
  { id: 'stage.phg_small', name: 'the small boats\' stage', at: [-104, 66.4], size: [12, 3], deck: .5, poles: [-109, -99], poleTop: 7.2, rests: -1.5, what: 'skiffs and punts' }];
P.brow = { id: 'brow.phg', hinge: [-60, 74.5, 5.8], length: 19.7, width: 1.3, lands: 'stage.phg_visitors', what: 'a stair on wheels: nearly level at the top of the tide, as steep as a roof at the bottom' };

/* ---- the yard: she sits on timbers and you work until the water is back ---- */
P.yard = { id: 'yard.phg', name: 'the yard', what: 'timbers bedded in the mud under the yard\'s face, and posts to lean on', bed: [[63, 65], [89, 65], [89, 70.2], [63, 70.2]], top: -1.4, longest: 20, draught: 2.9, work: 'from the time her keel is dry until the water is back on it' };
P.berth_bed = { id: 'bed.phg_tide_berth', name: 'the tide berth\'s bed', poly: [[1, 57], [59, 57], [59, 64.2], [1, 64.2]], z: -1.75, what: 'raked gravel over laid brush and timber, level to a hand; two men go over it with rakes before every ship' };
P.hard = { id: 'hard.phg', name: 'the hard', what: 'shingle packed firm, where carts go down to the flats', pts: [[139, 117], [143, 106], [147, 94], [153, 78], [160, 62]], z: [6.7, 5.3, 3.2, .4, -1.0], width: 6 };
P.cart_track = { id: 'track.phg_flats', name: 'the cart track out to where bait is dug; it goes on to the weir, if there is to be one', pts: [[160, 62], [172, 50], [184, 45], [192, 44]], width: 2.6 };

/* ---- the weir: stakes, brush and net. WAITING for a reader's answer on how it may be shown and who works it ---- */
P.weir = { id: 'weir.phg', name: 'the weir', at: [200, 34], r: 8, mouth: 'north, where the leader meets it', leader: [[200, 40], [203, 62], [208, 92], [213, 124], [216, 146], [218, 163]], bed: -1.9, height: 4.6, waiting: true };

/* ---- the covered bridge and the sluice ---- */
P.bridge = { id: 'bridge.phg', name: 'the covered bridge', from: [-165, 112], to: [-143, 112], floor: 6.9, wide: 5.2, span: 18, what: 'a boarded timber bridge, weathered grey, on two piers of laid timber and stone', clear: 'a cart of hay goes through with a hand to spare; boats go under it only below half tide, and only rowed' };
P.sluice = { id: 'sluice.phg', name: 'the sluice', at: [-132.4, 108.6], sill: 3.6, run: { poly: [[-144.9, 101.3], [-130, 101.3], [-130, 108.6], [-144.9, 108.6]], note: 'its ditch to the creek is a picture with the water in it; nobody walks there' }, what: 'a gate hung in the bank: the ditch runs out at low water, and the flood shuts it' };

/* ---- lots. at: the middle of the front wall's foot. Every front looks south, to the player ---- */
P.lots = []; const L = (id, what, x, y, w, d, h, z, o) => P.lots.push(Object.assign({ id: 'lot.phg_' + id, what, at: [x, y], size: [w, d], h, z }, o));
/* on the long wharf */
L('salt', 'the salt house', -47, 74.2, 8.5, 7, 3.6, 5.8, { group: 'wharf', sign: 'SALT' }); L('twine', 'the twine and gear shed', -31, 74.2, 15, 6.5, 3, 5.8, { group: 'wharf', sign: 'TWINE' });
L('fish', 'the fish house', -14, 74.2, 9.5, 7, 3.6, 5.8, { group: 'wharf', sign: 'FISH' }); L('freight', 'the freight shed', 32, 76.6, 20, 8, 3.6, 5.8, { group: 'wharf', sign: 'FREIGHT' }); L('tide_office', 'the tide office, with the tide board', 6, 76.4, 5, 4.5, 2.9, 5.8, { group: 'wharf', sign: 'TIDES' });
L('store', 'the store, on posts over the mud', -92, 97, 13, 9, 3.4, 6.2, { group: 'wharf', sign: 'STORE', posts: .6, art: 'a gallery along its front, a hoist at one end' });
/* the yard and the shore east of it */
L('yard_shed', 'the yard\'s shed', 90, 92, 13, 8, 3.4, 5.8, { group: 'yard', sign: 'BOAT YARD' }); L('tar', 'the tar and paint house', 70, 91, 6, 5, 2.6, 5.8, { group: 'yard' });
L('gear_store', 'the gear store', 120, 104.4, 9, 6, 2.8, 6, { group: 'shore' }); L('dulse', 'the dulse shed, with its drying racks', 160, 146, 11, 6, 2.8, 6.8, { group: 'shore', sign: 'DULSE' });
/* the street, on the dyke, north side */
L('bridge_house', 'the house by the bridge', -126, 119.8, 7, 6, 2.7, 7, { group: 'street', kind: 'house' }); L('forge', 'the forge', -43, 95, 9, 8, 3, 5.8, { group: 'yards', sign: 'FORGE' }); L('house_a', 'a shingled house with a long back roof', -101, 121, 8.4, 8, 4.6, 7, { group: 'street', kind: 'house' });
L('post', 'the post office', -79, 118.8, 7.4, 6.5, 2.9, 7, { group: 'street', sign: 'POST' }); L('rooms', 'the rooming house', -57, 119.6, 13, 9, 5.6, 7, { group: 'street', sign: 'ROOMS' }); L('meals', 'the eating house', -35, 118.6, 10, 8, 3.1, 7, { group: 'street', sign: 'MEALS' });
L('hall', 'the hall', -10, 121.6, 11, 16, 4.4, 7, { group: 'street', sign: 'HALL' }); L('feed', 'the feed and seed store', 10, 118.7, 10, 9, 5.4, 7, { group: 'street', sign: 'FEED' });
L('house_b', 'a house with a porch', 38, 122.4, 8, 7, 3, 7, { group: 'street', kind: 'house' }); L('sail_loft', 'the net and sail loft', 20, 94.4, 13, 7.5, 5.2, 5.8, { group: 'yards', sign: 'NETS' }); L('house_c', 'a small shingled house', 60, 120.4, 7, 6.5, 2.7, 7, { group: 'street', kind: 'house' }); L('house_d', 'a tall narrow house', 83, 119.2, 6.6, 8, 5.2, 7, { group: 'street', kind: 'house' }); L('house_e', 'a house and its shop', 109, 121, 9, 7, 3, 7, { group: 'street', kind: 'house' });
/* the lane above */
L('house_f', 'a house on the lane', -101, 147.4, 8, 7, 3, 9.8, { group: 'lane', kind: 'house' }); L('house_g', 'a long house', -79, 149, 11, 7, 3, 9.9, { group: 'lane', kind: 'house' }); L('house_h', 'a house with two dormers', -57, 147.2, 9, 7.5, 3.2, 9.9, { group: 'lane', kind: 'house' }); L('school', 'the school', -28, 148.5, 13, 9, 3.8, 10, { group: 'lane', sign: 'SCHOOL' }); L('house_i', 'the teacher\'s house', -4, 150, 7.4, 7, 2.8, 10, { group: 'lane', kind: 'house' });
L('house_j', 'a house on the lane', 46, 150.6, 8.4, 7, 4.6, 10.2, { group: 'lane', kind: 'house' }); L('house_k', 'the house below the church', 69, 150.4, 8, 7, 3, 10.6, { group: 'lane', kind: 'house' }); L('church', 'the church, on its knoll', 100, 160, 10, 17, 5, 14, { group: 'lane' });
/* west of the bridge: the farm that is also a works */
L('cooper', 'the barrel works', -184, 120, 14, 9, 3.4, 7, { group: 'farm', sign: 'BARRELS' }); L('cider', 'the cider press', -205, 121, 11, 8, 3.2, 7.1, { group: 'farm', sign: 'CIDER' }); L('farmhouse', 'the farmhouse', -226, 122, 9.5, 8, 4.8, 7.2, { group: 'farm', kind: 'house' }); L('barn', 'the great barn, weathered grey', -250, 126, 15, 20, 5.6, 7.5, { group: 'farm' }); L('apple_store', 'the apple store, half in the bank', -204, 150, 10, 7, 2.6, 10.6, { group: 'farm', sign: 'APPLES' });
L('hay_barn', 'the hay barn on the south side', -36, -236, 12, 8, 3.8, 6.9, { group: 'south', note: 'its front looks away from the water, so from the harbour only the roof is seen' });

/* ---- ways ---- */
P.roads = [
  { id: 'road.phg_street', name: 'the street along the dyke', cls: 'route', surface: 'gravel', width: 5, pts: [[-143, 112], [-120, 112], [60, 112], [112, 113], [139, 117]], z: [6.9, 6.7, 6.7, 6.7, 6.7] },
  { id: 'road.phg_west', name: 'the farm road, over the bridge and west', cls: 'route', surface: 'gravel', width: 4.4, pts: [[-165, 112], [-184, 113], [-226, 114.5], [-262, 117], [-306, 128], [-352, 130], [-400, 126]], z: [6.9, 6.8, 6.9, 7.1, 7.3, 7.1, 7], end: 'shut at the west edge' },
  { id: 'road.phg_shore', name: 'the shore road', cls: 'route', surface: 'gravel', width: 4.4, pts: [[139, 117], [152, 127], [172, 137], [196, 168], [226, 203], [258, 236], [280, 262], [288, 282]], z: [6.7, 6.7, 6.8, 7.2, 7.8, 8.8, 10, 11], end: 'shut at the north edge' },
  { id: 'road.phg_hill', name: 'the hill road', cls: 'route', surface: 'gravel', width: 4.4, pts: [[23, 112], [23, 126], [23, 142], [30, 164], [44, 190], [52, 224], [50, 282]], z: [6.7, 7.8, 9.7, 12, 14.2, 16.6, 18.6], end: 'shut at the north edge' }];
P.lanes = [
  { id: 'lane.phg_upper', name: 'the upper lane', surface: 'gravel', width: 3.2, pts: [[-114, 141], [-60, 142], [23, 142], [62, 143.6], [84, 148], [100, 154]], z: [9.4, 9.6, 9.7, 10.2, 12, 13.8] },
  { id: 'lane.phg_wharf_w', onMade: true, name: 'the way to the wharf', surface: 'gravel', width: 4.4, pts: [[-22, 112], [-22, 104], [-22, 87]], z: [6.7, 6, 5.8] }, { id: 'lane.phg_wharf_e', onMade: true, name: 'the carters\' way', surface: 'gravel', width: 4.4, pts: [[50, 112], [50, 104], [50, 87]], z: [6.7, 6, 5.8] },
  { id: 'lane.phg_creek_wharf', onMade: true, name: 'to the creek wharf', surface: 'gravel', width: 3.4, pts: [[-122, 112], [-122, 104], [-122, 90]], z: [6.7, 5.9, 5.6] }, { id: 'lane.phg_yard', onMade: true, name: 'to the yard', surface: 'gravel', width: 3.6, pts: [[79, 112], [79, 102], [79, 82]], z: [6.7, 5.9, 5.8] },
  { id: 'lane.phg_marsh', name: 'the hay road', surface: 'earth', width: 3, pts: [[-268, 117.4], [-272, 100], [-272, 84], [-276, 70], [-284, 54]], z: [7.1, 6, 6.6, 4.5, 4.25] },
  { id: 'lane.phg_orchard', name: 'the orchard lane', surface: 'earth', width: 2.8, pts: [[44, 190], [6, 192], [-40, 190], [-84, 184], [-104, 168], [-114, 141]], z: [14.2, 13.8, 13.4, 13, 11.8, 9.4] },
  { id: 'lane.phg_farm', name: 'the farm yard', surface: 'earth', width: 3.4, pts: [[-215.5, 114], [-215.5, 127], [-207.4, 142], [-204.4, 147.4]], z: [6.9, 7.8, 9.9, 10.6] },
  { id: 'lane.phg_south', name: 'the south track', surface: 'earth', width: 2.8, pts: [[-400, -170], [-330, -180], [-250, -198], [-160, -214], [-90, -230], [-36, -242], [30, -248], [90, -252], [150, -268], [170, -282]], z: [7.4, 7.2, 7, 6.8, 6.8, 6.8, 7, 7.4, 8.4, 9], end: 'shut at both edges' }];
P.paths = [
  { id: 'path.phg_dyke', name: 'the walk on the dyke', width: 1.2, pts: P.dyke.pts, z: 6.7 },
  { id: 'path.phg_walk', name: 'the plank walk before the shops', surface: 'plank', width: 2.2, pts: [[-130, 116.4], [118, 116.4]] },
  { id: 'path.phg_school', name: 'the short cut to the school', width: 1.4, pts: [[-22, 116], [-22, 128], [-22, 142]] },
  { id: 'path.phg_church', name: 'the church path', width: 1.6, pts: [[100, 154], [100, 160]], z: [13.8, 14] }, { id: 'path.phg_church_down', name: 'from the church down to the shore road', width: 1.4, pts: [[100.6, 156.8], [106, 155.4], [120, 146], [134, 128], [139, 119]] },
  { id: 'path.phg_dulse', name: 'over the flats to Dulse Ledge', width: 1.6, pts: [[160, 62], [186, 66], [222, 58], [252, 46], [280, 42]], tide: 'dry below -1.9; you must be back before the water is' },
  { id: 'path.phg_gear_store', name: 'from the gear store to the hard', width: 1.4, pts: [[120.3, 104.3], [129, 104.4], [141.4, 107.6]] },
  { id: 'path.phg_south_farm', name: 'to the hay barn', width: 1.6, pts: [[-36, -242], [-36, -237]] }];
/* a trodden way from every door to its road. The door's place along the front is the picture's own, metres from the lot's middle */
P.DOOR_AT = { bridge_house: -2.28, house_a: 1.03, post: 0, rooms: -.16, meals: .72, hall: 0, feed: -3.98, house_b: -.5, house_c: 0, house_d: -2.63, house_e: .14, house_f: -2.55, house_g: -1.56, house_h: -.94, school: -3.06, house_i: 1.19, house_j: 0, house_k: 0, church: 1, forge: .2, salt: .63, twine: -.53, fish: 3.55, freight: 9.08, tide_office: 1.78, store: -1.59, tar: -1.72, gear_store: .34, apple_store: 0, yard_shed: 0, hay_barn: 0, sail_loft: 3.59, dulse: 0, cooper: -3.25, cider: -1.06, farmhouse: 1.41, barn: -1.08 };
/* no door leaf: the front stands open */ for (const l of P.lots) if (/yard_shed|hay_barn/.test(l.id)) l.open_front = true;
for (const l of P.lots) { const k = l.id.slice(8), dx = P.DOOR_AT[k]; if (dx == null) continue; l.door = [+(l.at[0] + dx).toFixed(2), l.at[1]]; const x = l.door[0], y1 = l.at[1] - .1; let to = null;
  if (l.group === 'street') to = [x, 114.2]; else if (l.group === 'lane') { if (k === 'church') continue; const r = P.lanes[0].pts; for (let i = 1; i < r.length; i++) if (x >= r[i - 1][0] && x <= r[i][0]) to = [x, r[i - 1][1] + (r[i][1] - r[i - 1][1]) * (x - r[i - 1][0]) / (r[i][0] - r[i - 1][0]) + 1]; } else if (l.group === 'farm') { if (k === 'apple_store') continue; const r = P.roads.find(q => q.id === 'road.phg_west').pts; for (let i = 1; i < r.length; i++) if (x <= r[i - 1][0] && x >= r[i][0]) to = [x, r[i - 1][1] + (r[i][1] - r[i - 1][1]) * (x - r[i - 1][0]) / (r[i][0] - r[i - 1][0]) + 2]; } else if (k === 'dulse') to = [x + 9, 134.6]; if (!to) continue;
  /* feet cut the corner a little, each house to its own side */ const s = (Math.round(l.at[0]) % 2 ? 1 : -1) * Math.min(1.1, (y1 - to[1]) * .22), m = (y1 + to[1]) / 2; P.paths.push({ id: 'path.phg_door_' + k, name: 'to the door of ' + l.what, width: k === 'barn' || k === 'cooper' ? 2.8 : k === 'school' || k === 'hall' || k === 'cider' ? 1.8 : 1.2, pts: [[x, y1], [+(x + s * .3).toFixed(2), +m.toFixed(2)], [+(to[0] + s).toFixed(2), +to[1].toFixed(2)]], door: l.id }); }
P.stairs = [{ id: 'stair.phg_bank', name: 'the stone stair by the store', at: [-64, 100], down: 'from the made ground to the mud', width: 2, z: [5.8, .6] }];

/* the grass between the ways on the made ground: boats are hauled up on it, nets dried */
P.greens = [
  { id: 'green.phg_boats', name: 'where the boats are hauled up', poly: [[-117.5, 100.5], [-101, 100.5], [-99.6, 104.8], [-84, 104.8], [-66, 105], [-59, 109.2], [-117.5, 109.2]] }, { id: 'green.phg_nets', name: 'the drying green', poly: [[-18.4, 98], [6.4, 97.4], [12, 103], [12, 109.2], [-18.4, 109.2]] },
  { id: 'green.phg_loft', name: 'behind the loft', poly: [[28, 99], [46.4, 98.4], [46.4, 109.2], [30, 109.2]] }, { id: 'green.phg_carters', name: 'by the carters\' way', poly: [[54, 95.4], [65, 95], [75.6, 99.6], [75.6, 109.2], [54, 109.2]] }, { id: 'green.phg_yard', name: 'behind the yard', poly: [[83, 101], [110, 101.6], [106, 110], [83, 109.4]] }];
/* ---- what grows ---- */
P.woods = [
  { id: 'wood.phg_north_west', trees: 'spruce, with birch at its edge', poly: [[-420, 168], [-352, 158], [-300, 168], [-262, 190], [-240, 214], [-206, 226], [-182, 216], [-176, 290], [-420, 290]] }, { id: 'wood.phg_north', trees: 'maple and birch', poly: [[-140, 214], [-110, 222], [-70, 232], [-20, 236], [30, 238], [36, 290], [-140, 290]] }, { id: 'wood.phg_east', trees: 'spruce', poly: [[70, 214], [110, 196], [150, 186], [180, 188], [206, 214], [234, 244], [258, 290], [66, 290]] },
  { id: 'wood.phg_south_west', trees: 'spruce', poly: [[-420, -184], [-330, -194], [-250, -210], [-160, -226], [-90, -242], [-60, -252], [-60, -290], [-420, -290]] }, { id: 'wood.phg_south', trees: 'spruce and birch', poly: [[-4, -254], [60, -258], [100, -244], [160, -248], [214, -264], [262, -282], [300, -292], [-4, -292]] }];
P.orchards = [ // the rows are set by hand: [x, y] of the first tree, how many, the step
  { id: 'orchard.phg_hill', name: 'the hill orchard', poly: [[-100, 196], [-60, 198], [0, 200], [36, 198], [40, 226], [0, 228], [-60, 226], [-104, 214]] }, { id: 'orchard.phg_low', name: 'the low orchard', poly: [[-92, 162], [-40, 166], [12, 166], [16, 184], [-40, 182], [-92, 176]] }, { id: 'orchard.phg_west', name: 'the west orchard', poly: [[-300, 150], [-262, 154], [-226, 158], [-220, 178], [-240, 196], [-266, 182], [-300, 162]] }];
P.gardens = [{ id: 'garden.phg_rooms', poly: [[-67, 130], [-46, 130.6], [-45, 136], [-66, 135.4]] }, { id: 'garden.phg_farm', poly: [[-240, 137], [-220, 137], [-220, 148], [-240, 148]] }, { id: 'garden.phg_lane', poly: [[36, 161], [52, 161.6], [51, 169], [37, 168]] }, { id: 'garden.phg_street', poly: [[62, 130], [79, 129.6], [80, 135], [63, 136]] }];
P.kept = [[[84, 150], [118, 150], [120, 176], [82, 176]], [[-18, 116], [-2, 116], [-2, 133], [-18, 133]], [[-232, 116.5], [-220, 116.5], [-220, 124], [-232, 124]], [[-62, 144], [-52, 144], [-52, 150], [-62, 150]], [[33, 117.6], [44, 117.6], [43, 124], [33, 124]]];
P.pastures = [{ id: 'field.phg_church', what: 'pasture', poly: [[124, 150], [150, 140], [170, 158], [166, 180], [120, 190], [84, 196], [74, 180], [122, 176]] }, { id: 'field.phg_west', what: 'pasture', poly: [[-400, 132], [-352, 134], [-306, 133], [-262, 122], [-262, 146], [-300, 146], [-352, 154], [-400, 160]] }, { id: 'field.phg_south', what: 'rough pasture', poly: [[-20, -240], [40, -240], [90, -236], [92, -246], [30, -252], [-20, -250]] }, { id: 'field.phg_shore', what: 'pasture', poly: [[204, 178], [230, 206], [262, 240], [270, 262], [244, 246], [214, 212], [196, 190]] }];
P.staddles = [[-292, 58], [-307.4, 36.2], [-289.4, 40.4], [-322, 14], [-334, -14], [-318, -44], [-326, -68], [-300, -84], [-262, -104], [-230, -116], [-196, -132], [-140, -146], [-60, -168], [-26, -176]].map((at, i) => ({ id: 'staddle.phg_' + (i + 1), at, across: i % 3 === 1 ? 3.4 : 4, state: ['full', 'full', 'half', 'full', 'full', 'bare', 'full', 'half', 'full', 'full', 'full', 'bare', 'full', 'full'][i] }));
P.finds = [
  { id: 'find.phg_ribs', what: 'the ribs of an old boat in the mud', at: [-34, -68], when: 'below -1.9' }, { id: 'find.phg_old_wharf', what: 'the stumps of the first wharf', at: [-96, -58], when: 'below -1.2' }, { id: 'find.phg_drowned_wood', what: 'stumps of a wood the sea took, far older than the port', at: [128, -118], when: 'below -1' },
  { id: 'find.phg_mark', what: 'the highest tide, cut in the bridge\'s stone', at: [-143.6, 107.4], when: 'always; best at a spring high water' }, { id: 'find.phg_anchor', what: 'an anchor nobody came back for', at: [232, -58], when: 'one arm of it at any low water; you can walk to it when the water is below -3.7' }, { id: 'find.phg_eagle', what: 'an eagle\'s tree over the south marsh', at: [204, -262], when: 'spring and summer' }];

/* ---- marks up the channel: withies, poles with brush left on; coming in, red boards to starboard, green to port ---- */
P.marks = [[384, 26], [384, -66], [222, 9], [226, -60], [176, 0], [168, -66], [116, -2], [110, -66], [60, -8], [36, -38], [32, 20], [4, 14]].map(([x, y], i) => ({ id: 'mark.phg_withy_' + (i + 1), what: 'withy', at: [x, y], colour: i % 2 ? 'green' : 'red', keep: i % 2 ? 'to port' : 'to starboard' }));

/* ---- berths. bed: what she sits on, or what lies under her. dries: she takes the ground there ---- */
P.berths = []; const B = (id, name, x, y, len, draught, o) => P.berths.push(Object.assign({ id: 'berth.phg_' + id, name, x, y, maxLength: len, maxDraught: draught }, o));
B('stage', 'the visitors\' stage', [-92, -74], 61.3, 14, 1.45, { dries: true, bed: -1.8, at: 'stage.phg_visitors' });
B('wharf_1', 'your berth: the long wharf, west end', [-58, -34], 70, 21, 2.9, { dries: true, bed: -1.8, side: 'S', yours: true, gear: 'ladder, pole fenders, a hand hoist on the fish house' }); B('wharf_2', 'the fishermen\'s berth, middle', [-32, -3], 70, 26, 2.9, { dries: true, bed: -1.8, side: 'S', gear: 'ladder, pole fenders, the wharf hoist' });
B('tide', 'the tide berth, for cargo boats', [2, 58], 70, 46, 3.4, { dries: true, bed: -1.75, side: 'S', cargo: true, gear: 'a five-tonne derrick on the wharf\'s edge, a hand truck, the freight shed behind; she uses her own gear as well', ships: 'the island coaster (36 m, 2.9) on every tide; the fuel coaster (42 m, 3.2) on every tide' });
B('grid', 'the yard\'s timbers', [64, 88], 76, 20, 2.9, { dries: true, bed: -1.4, side: 'S', gear: 'posts to lean on, staging, the tar house' }); B('creek', 'the creek wharf: scows and hay boats', [-134, -112], 86, 12, .8, { dries: true, bed: -.9, side: 'S', gear: 'a gin pole' });
B('small', 'the small boats\' stage', [-110, -98], 64.7, 7, .55, { dries: true, bed: -1.5, at: 'stage.phg_small' });
B('hole', 'the Hole: the ships\' anchorage', [262, 350], -22, 75, 5.0, { dries: false, bed: -11.2, swing: 'moored fore and aft between two buoys', cargo: true, gear: 'her own derricks into the port\'s scow, which goes up to the tide berth on the flood', ships: 'the coastal packet (60 m, 5.0) and the refrigerated ship (74 m, 4.9)' });
P.moorings = [[-52, 34], [-30, 26], [-4, 32], [20, 24], [-74, 36], [96, 40], [118, 34]].map((at, i) => ({ id: 'mooring.phg_' + (i + 1), at, takes: i < 5 ? 'boats to 15 m' : 'the weir boats', waiting: i > 4 || undefined, dries: true }));
P.hole_buoys = [[262, -22], [350, -22]];
P.WATER_RULE = { afloat: 'only the Hole keeps a ship afloat on every tide. Everywhere else a boat floats in, sits down upright on the ebb and floats off on the flood', under_keel: .45 };

/* ---- lamp posts ---- */
P.lamps = []; { const l = (c, x, y, n) => P.lamps.push({ id: 'lamp.phg_' + n, c, at: [x, y] });
  [-57, -38.6, -26.6, -3, 14, 45, 57].forEach((x, i) => l('wharf', x, 71.2, 'wharf_' + (i + 1))); [63, 103].forEach((x, i) => l('wharf', x, 77.2, 'yard_' + (i + 1))); l('wharf', -134, 87.4, 'creek_1'); l('wharf', -111.4, 87.4, 'creek_2');
  [[-138], [-114], [-98], [-80], [-62], [-42], [-24.6], [0], [19.8], [45], [64], [82, 115.3], [100, 115.6], [124, 118]].forEach(([x, y = 115], i) => l('street', x, y, 'street_' + (i + 1))); l('street', -168, 109.6, 'bridge_w'); l('street', -196, 110.5, 'farm_1'); l('street', -237, 112, 'farm_2');
  l('street', 26.4, 130, 'hill_1'); l('street', 26.6, 145, 'hill_2'); l('street', -40, 144.6, 'lane_1'); l('street', -88, 144.4, 'lane_2'); l('street', 92, 153.4, 'church'); l('street', 137, 113.6, 'hard'); l('street', 162, 135.6, 'dulse'); l('wharf', -66, 101.6, 'stair'); }

/* ---- where people stand and work. The tide decides, not the clock: when gives the water, not the hour ---- */
P.stations = []; const S = (place, x, y, who, when, what) => P.stations.push({ id: 'station.phg_' + (P.stations.length + 1), place, at: [x, y], who, when, what });
S('flats', 40, 38, 3, 'low', 'digging clams, a bucket each'); S('flats', -18, 46, 2, 'low', 'raking the drain clear, turning a mooring chain'); S('flats', 200, 40, 4, 'low', 'the weir: two inside with a dip net, two at the cart'); S('flats', 181, 48, 3, 'low', 'digging bait at the end of the cart track'); S('flats', 306, 40, 3, 'low', 'picking dulse on the ledge'); S('flats', 76, 63, 3, 'low', 'scraping and tarring a hull on the timbers'); S('flats', 30, 61, 2, 'low', 'raking the tide berth\'s bed level'); S('flats', -44, 62.6, 2, 'low', 'under a boat with a lamp and a brush'); S('flats', -120, 82, 1, 'low', 'clearing the sluice'); S('flats', 120, 60, 1, 'low', 'pulling a mud sled in to the hard');
S('wharf', -22, 72.4, 2, 'high', 'at the hoist, fish coming up in baskets'); S('wharf', 28, 73, 4, 'high', 'unloading the cargo boat'); S('wharf', -46, 72.2, 2, 'high', 'taking lines, and handing down a coil'); S('wharf', 6, 74.4, 1, 'high', 'chalking the next tide on the board'); S('wharf', -83, 63.2, 2, 'high', 'loading traps and bait from the stage'); S('wharf', -122, 90, 2, 'high', 'pitching hay on to a scow'); S('wharf', 80, 84, 2, 'high', 'floating a finished boat off, planing a plank'); S('wharf', 34, 75.6, 2, 'high', 'rolling barrels');
S('street', -92, 98.6, 2, 'day', 'on the store\'s gallery'); S('street', -43, 93.2, 1, 'day', 'at the forge'); S('street', -30, 116.4, 2, 'day', 'in and out of the eating house'); S('street', -28, 144.6, 4, 'day', 'children, before school and after'); S('farm', -184, 118, 2, 'day', 'raising a barrel round a fire'); S('farm', -205, 118.6, 2, 'autumn', 'at the press'); S('farm', -20, 176, 4, 'autumn', 'picking apples'); S('farm', -300, 44, 4, 'autumn, neap tides', 'cutting and stacking salt hay'); S('farm', -154, 116, 1, 'day', 'leading a wagon over the bridge'); S('farm', -44, 210, 1, 'winter', 'pruning'); S('street', 160, 143, 2, 'summer', 'turning dulse on the racks');

/* ---- doors out ---- */
P.doors = [{ id: 'door.phg_cobbs_flats', to: 'Cobb\'s Flats', by: 'water', edge: 'east', at: [400, -20], stretch: [-280, 280], open: 'all of it when the flats are covered; at low water only the channel, .4 m deep at the very lowest', world: [-3220, -1560] },
  { id: 'edge.phg_west', to: 'nobody', edge: 'west', shut: 'the farm road and the south track go on; the player does not' }, { id: 'edge.phg_north', to: 'nobody', edge: 'north', shut: 'the hill road and the shore road go on; the last 79 m by the north-east corner are tidal flat, and there the player is turned' }, { id: 'edge.phg_south', to: 'nobody', edge: 'south', shut: 'woods; the last 104 m by the south-east corner are tidal flat, and there the player is turned' }];
P.arrive = { at: [372, -20], heading: 'west', then: 'up the channel between the withies, 380 m, and round to the wharf with the brook\'s bed' };

/* ---- the ten scenes: 25 x 14 m each. at: the middle ---- */
P.scenes = []; const C = (n, id, name, x, y, tide, hour, season) => P.scenes.push({ n, id: 'scene.phg_' + id, name, at: [x, y], box: [x - 12.5, x + 12.5, y - 7, y + 7], tide, hour, season });
C('1a', 'wharf_high', 'The wharf, high water', -22, 67, 5, 'day', 'summer'); C('1b', 'wharf_low', 'The same wharf, low water', -22, 67, -5, 'day', 'summer'); C('2', 'weir', 'The weir at dusk', 198.4, 35.6, -5, 'dusk', 'summer'); P.scenes[P.scenes.length - 1].waiting = true; C('3', 'under', 'Under the wharf, among the piles', -36, 71, -5, 'day', 'summer'); C('4', 'fog', 'Fog coming up the channel', 177.5, 0, -2, 'fog', 'summer'); C('5', 'orchard', 'The low orchard in October', -22, 176, -1.3, 'day', 'autumn');
C('6', 'hay', 'Hay on the marsh', -298, 42, 3, 'day', 'autumn'); C('7', 'bridge', 'The covered bridge', -150, 110.5, -1.3, 'day', 'summer'); C('8', 'yard', 'A hull scraped before the tide is back', 77, 70, -5, 'day', 'summer'); C('9', 'ice', 'Ice cakes on the mud', -84, 63.5, -5, 'winter', 'winter'); C('10', 'night', 'A night flood, lamps on black water', -91, 95.5, 3, 'night', 'summer');
