'use strict';
/* cargo.cjs: the cargo roads as data: the ships, how every port takes cargo, what it sends and what it wants, the anchorages, and four rounds of many calls that tie three big cities together.
   The arithmetic is in lib/roads.cjs, the proof in checks/cargo.cjs, the words in docs/design/world-chart.md section 10, the picture in review/12.
   Places are metres in the shared frame. A road is one line for one hull; where it meets less water than she needs at the lowest tide, GATES must say so. */
const { BOATS, OUTSIDE } = require('./world.cjs'), boat = id => BOATS.find(b => b.id === id);
const HBM = require('../harbour-mouth-1/ground/plan.json').channels.ships.line.map(([x, y]) => [x + 1330, y + 279]);      // Harbour Mouth's own fairway, from its own plan

/* ---------------------------------------------------------------- the ships. Sizes, draughts and the water a berth should have are cargo-fleet-1's; speeds are the game's own estimates,
   and so is the way on one tank: half a hold and a moderate sea (docs/design/fuel-and-refuelling.md, 9.6.2), shorter than the light ship's figure in world.cjs.
   rode: the anchor line the game gives her. No paper sets a speed, a tank or an anchor for the island coaster: she borrows the packet's speed and lies to a mooring laid for her. */
const SHIPS = {
  coaster: { id: 'coaster', name: 'island coaster', L: 36, B: 7.6, draught: 2.9, v: boat('packet').v, range: null, moored: 40, borrowed: true },
  packet: { id: 'packet', name: 'coastal packet', L: 60, B: 10.4, draught: 5.0, v: boat('packet').v, range: 17700, rode: 130 },
  tanker: { id: 'tanker', name: 'tanker', L: 110, B: 17.4, draught: 6.5, v: boat('tanker').v, range: 18400, rode: 180 },
};
const KEEL = .35, TANK = .9;                       // water kept under her, as in lib/reach.cjs; the part of a tank a skipper will use

/* ---------------------------------------------------------------- three kinds */
const KINDS = { deep: 'deep berth', tide: 'tide berth', lighters: 'anchorage with lighters' };

/* ---------------------------------------------------------------- the ports. berth: her middle, the way her length lies (degrees from east), the face she lies on; for: the largest hull it is made for.
   longest: metres of the longest hull that may use it. sends and wants: [what kind of goods, the words]. why: what a small port has that the three cities have not. fuel: true for a store any ship may use, or the hulls that may */
const P = {};
const port = (id, o) => { P[id] = Object.assign({ id }, o); };
port('NMC', { kind: 'lighters', at: [275, 110], turn: 0, for: 'coaster', longest: 36, where: 'at a mooring in the bay, 195 m east of the fleet quay', handled: 'lighters and skiffs carry it in to the crane quay; the wharf crane lifts a tonne at a time',
  why: 'lobster, and the fish plant\'s cans and frozen blocks: food that travels, for all three cities',
  sends: [['frozenfish', 'frozen and canned fish'], ['lobster', 'lobster']], wants: [['lumber', 'lumber'], ['groceries', 'groceries'], ['salt', 'salt'], ['machine', 'machine parts']] });
port('STP', { kind: 'tide', at: [999, -214], turn: 90, face: 6, for: 'coaster', longest: 36, where: 'across the end of the east wharf: in on the tide, down on the bottom at low water if she stays', handled: 'her own derrick, then hand carts and the island\'s quads',
  why: 'clams and dulse off its own flats, and firewood',
  sends: [['clams', 'clams'], ['firewood', 'firewood'], ['dulse', 'dulse']], wants: [['heatingoil', 'heating oil'], ['groceries', 'groceries'], ['barrelherring', 'herring for bait'], ['hardware', 'hardware']] });
port('RIC', { kind: 'deep', at: [-810.2, -211.5], turn: 62, face: 38, for: 'coaster', longest: 36, where: 'on the wharf\'s east face while the harbour\'s own trawler is at sea, from early morning to early afternoon; outside her at other times', handled: 'the derrick on the wharf head, and small trucks',
  why: 'the freshest fish: caught by day, on the city\'s stalls next morning; and the big ships\' stop for home lies off it',
  sends: [['icedfish', 'iced fish']], wants: [['salt', 'salt'], ['twine', 'twine'], ['lumber', 'lumber'], ['fuel', 'diesel for the wharf pump']] });
port('CUM', { kind: 'deep', at: [227, 396.5], turn: 0, face: 42, for: 'coaster', longest: 36, where: 'on the south side of the marina\'s outer float, at any tide', handled: 'her own derrick; sacks by hand cart, the pier is narrow',
  why: 'potatoes and wool; wheat it leaves to Kingsbridge',
  sends: [['potatoes', 'potatoes'], ['grain', 'oats and barley'], ['wool', 'wool']], wants: [['groceries', 'groceries'], ['hardware', 'hardware'], ['lumber', 'lumber']] });
port('WSR', { kind: 'lighters', at: [120, 1054], turn: 0, face: 14, for: null, longest: 14, where: 'no ship comes up the river; its own mussel boats run down to the city\'s Long Quay', handled: 'a hand crane on the landing',
  why: 'mussels and oysters, the only beds in the world',
  sends: [['shellfish', 'mussels and oysters']], wants: [['rope', 'rope'], ['hardware', 'hardware']] });
port('CTY', { city: true, kind: 'deep', at: [1276, 866], turn: 0, face: 222, for: 'tanker', longest: 110, second: { at: [1180, 870], for: 'packet' }, fuel: true, where: 'on the Long Quay: tanker and packet together, at any tide', handled: 'four tall cranes; loading arms and tanks for fuel',
  sends: [['flour', 'flour'], ['salt', 'salt'], ['coal', 'coal'], ['fuel', 'oil and gas (by ship)'], ['heatingoil', 'heating oil (in drums)'], ['sugar', 'sugar and tea'], ['groceries', 'groceries'], ['boots', 'boots'], ['hardware', 'hardware'], ['machine', 'machine parts'], ['twine', 'twine'], ['paint', 'paint'], ['barrels', 'barrels'], ['potatoes', 'home potatoes'], ['firewood', 'home firewood'], ['frozenfish', 'home fish']],
  wants: [['grain', 'wheat, oats and barley'], ['coal', 'coal'], ['iron', 'iron and steel'], ['fuel', 'oil for its tanks'], ['engines', 'ship\'s engines'], ['granite', 'granite'], ['lumber', 'sawn wood'], ['saltcod', 'salt cod'], ['smoked', 'smoked herring'], ['cheese', 'cheese'], ['maple', 'maple syrup and sugar'], ['cloth', 'wool cloth'], ['stoves', 'iron stoves'], ['apples', 'apples and cider'], ['berries', 'berries'], ['mitts', 'knitted mitts'], ['lamb', 'lamb'], ['hay', 'salt hay (it packs ice and stone)'], ['dulse', 'dulse'], ['shad', 'shad'], ['potatoes', 'potatoes'], ['wool', 'wool'], ['firewood', 'firewood'], ['frozenfish', 'frozen and canned fish'], ['icedfish', 'iced fish'], ['shellfish', 'mussels and oysters'], ['clams', 'clams'], ['lobster', 'lobster']] });
port('NSC', { city: true, fuel: true, kind: 'deep', at: [4987, -942], turn: 0, face: 225, for: 'tanker', longest: 110, second: { at: [5097, -938], for: 'packet' }, where: 'on the cargo quay of the harbour that is planned: two ships together, at any tide. The new city\'s artist may give it more', handled: 'two rail cranes, three sheds, a cold store',
  sends: [['granite', 'granite, cut and rough'], ['engines', 'ship\'s engines and machinery'], ['rope', 'rope and chain'], ['lumber', 'sawn spruce']], wants: [['coal', 'coal'], ['iron', 'iron and steel'], ['timber', 'squared timber for its slips'], ['flour', 'flour'], ['fuel', 'oil'], ['frozenfish', 'fish'], ['saltcod', 'salt cod'], ['potatoes', 'potatoes'], ['apples', 'apples'], ['hardware', 'hardware']] });
port('KNG', { city: true, offered: true, fuel: ['tanker'], kind: 'deep', at: [-3160, -640], turn: 90, face: 260, for: 'tanker', longest: 110, second: { at: [-3163.5, -530], for: 'packet' }, where: 'on a quay that runs north and south: tanker and packet together, at any tide, with a pool to turn in before it', handled: 'grain spouts from the towers, railway cranes, a pipe for oil',
  sends: [['grain', 'wheat, by the trainload'], ['flour', 'flour'], ['coal', 'coal'], ['iron', 'iron and steel'], ['fuel', 'oil from inland']], wants: [['granite', 'granite for its bridges'], ['engines', 'ship\'s engines and machinery'], ['frozenfish', 'fish for the inland trains'], ['saltcod', 'salt cod'], ['shad', 'shad in barrels'], ['lobster', 'lobster'], ['apples', 'apples'], ['sugar', 'sugar and tea'], ['salt', 'salt'], ['rope', 'rope and chain']] });
port('EPT', { fuel: true, kind: 'deep', at: [2711, 72], turn: 0, face: 124, for: 'tanker', longest: 110, offered: true, where: 'on a new cargo pier on the strait side, at any tide; the fishing harbour itself takes 39 m', handled: 'one crane and a fuel pipe on the pier; lorries over the hill',
  why: 'frozen fish by the shipload, more than any other port can land',
  sends: [['frozenfish', 'frozen fish'], ['icedfish', 'iced fish']], wants: [['salt', 'salt'], ['twine', 'twine'], ['rope', 'rope'], ['fuel', 'fuel'], ['barrelherring', 'herring for bait'], ['lumber', 'wood for boxes']] });
port('SAN', { kind: 'tide', at: [2776, 1931], turn: 90, face: 66, for: 'packet', longest: 60, gate: 'sand', where: 'on a long wharf below the town, in a hole dug for her; the packet comes in on one tide and leaves on another, the small coaster at any tide', handled: 'the ship\'s own crane; tractors and hay wagons along the sand',
  big: 'The tanker lies off the bar, and boats go out to her.',
  why: 'smoked herring and lamb',
  sends: [['smoked', 'smoked herring'], ['lamb', 'lamb']], wants: [['lumber', 'lumber'], ['firewood', 'firewood'], ['potatoes', 'potatoes'], ['salt', 'salt'], ['paint', 'paint'], ['fuel', 'stove oil']] });
port('OUT', { kind: 'deep', at: [4066.5, 2495], turn: 90, face: 66, for: 'packet', longest: 60, where: 'on a wharf inside the gap, at any tide; she swings round on a line, with five metres to spare', handled: 'the ship\'s own crane; barrows along the plank road',
  big: 'The tanker lies below the gap, and boats go out to her.',
  why: 'dry salt cod: it needs no ice, so it goes anywhere, inland by train too; and herring to bait the fleets',
  sends: [['saltcod', 'dry salt cod'], ['barrelherring', 'barrel herring'], ['berries', 'berries'], ['mitts', 'knitted mitts']], wants: [['flour', 'flour'], ['salt', 'salt'], ['lumber', 'lumber'], ['coal', 'coal'], ['apples', 'apples'], ['boots', 'boots'], ['fuel', 'stove oil']] });
port('GTD', { kind: 'tide', at: [-3576, -1413], turn: 0, face: 34, for: 'coaster', longest: 36, where: 'at the wharf: in on the flood, down on the mud, away on the next', handled: 'at deck height at high water, by hand and cart; barrels are rolled',
  big: 'Bigger ships lie in Timber Bay, and lighters take two tides to come in.',
  why: 'shad, apples, cider and salt hay',
  sends: [['shad', 'weir herring and shad'], ['dulse', 'dulse'], ['apples', 'apples and cider'], ['hay', 'salt hay']], wants: [['barrels', 'barrels'], ['salt', 'salt'], ['twine', 'twine'], ['machine', 'machine parts'], ['coal', 'coal'], ['fuel', 'stove oil']] });
port('RIV', { fuel: true, kind: 'deep', at: [-3550, 106], turn: 0, face: 82, for: 'packet', longest: 74, where: 'at the end of a long plank wharf that reaches the deep of the river, at any tide', handled: 'the ship\'s own crane, and rafts of timber alongside',
  big: 'The tanker lies in Timber Bay, and lighters come down the river.',
  why: 'the big timber: New Scotland\'s slips cannot build without it; and cheese, maple and cloth',
  sends: [['timber', 'squared timber'], ['lumber', 'planks'], ['maple', 'maple syrup and sugar'], ['cheese', 'cheese'], ['stoves', 'iron stoves'], ['cloth', 'wool cloth']], wants: [['saltcod', 'salt cod'], ['barrelherring', 'barrel herring'], ['salt', 'salt'], ['iron', 'iron for its stoves'], ['coal', 'coal'], ['rope', 'rope'], ['sugar', 'sugar and tea'], ['wool', 'wool'], ['fuel', 'fuel oil']] });

/* ---------------------------------------------------------------- where a big ship lies at anchor: to work with lighters, or to wait. One ship to a circle. */
const ROOM = {
  strait: { name: 'the strait roads', at: [2850, 575], for: 'tanker', region: 'STW', use: 'waiting for the city, for East Point, or for fog to lift' },
  granite: { name: 'under New Scotland\'s light', at: [4124, -478], for: 'tanker', region: 'STE', use: 'waiting for a quay at New Scotland' },
  bar: { name: 'off the bar', at: [3225, 1120], for: 'tanker', region: 'SAN', use: 'the tanker works Martin Islands from here; the packet waits here for water', serves: ['SAN'] },
  gannet: { name: 'below the gap', at: [4310, 1800], for: 'tanker', region: 'IRB', use: 'the tanker works Hollett\'s Harbour from here; one waits while another is in the gap', serves: ['OUT'] },
  rice: { name: 'off Rice Point', at: [-900, -620], for: 'tanker', region: 'SOW', use: 'the big ships\' stop for home: the coaster and lighters come out from Rice Point and Nine Mile Creek', serves: ['RIC', 'NMC'] },
  timber: { name: 'Timber Bay, the outer', at: [-2260, -690], for: 'tanker', region: 'FRE', use: 'the tanker works Port St. Aubin and Port Harding from here', serves: ['GTD', 'RIV'] },
  pilot: { name: 'Timber Bay, the inner', at: [-2654, -770], for: 'packet', region: 'FRE', use: 'the packet works Port Harding from here; a ship waits here for a quay at Kingsbridge', serves: ['GTD'] },
};

/* ---------------------------------------------------------------- the pieces of road */
const DOOR = [2280, 179], DUG = [[1044.7, 498], [1052, 554], [1070, 618], [1084, 710], [1140, 798]];                       // the city's dug way, from the city's plan
const UP = HBM.concat(DUG.slice(1)), IN = { packet: UP.concat([[1180, 862]]), tanker: UP.concat([[1220, 852], [1276, 862]]), coaster: UP.concat([[1180, 862]]) };
const back = L => L.slice().reverse(), far = OUTSIDE.slice(1);                                                                // round East Point's island and along the south
const STRAIT = [[2400, 179], [3380, 90], [3452, -10.08], [4180, -1022], [4360, -1022], [4880, -1022]], WESTWARD = [[-1000, -980], [-1900, -450], [-2020, -400], [-2300, -300]];
const BAR = [[2900, 1200], [2800, 1302], [2850, 1402], [2882, 1502], [2876, 1622], [2830, 1742], [2796, 1880], [2784, 1931]], GAP = [[4022, 1552], [4046, 2230], [4050, 2300], [4050, 2400], [4056, 2450], [4060, 2495]];
/* Kingsbridge: along the dredged way, through the pool where she turns, to the quay; TURNOFF is where its road leaves the river's */
const FORK = [-2380, -252], PILOT = [-2654, -770], TURNOFF = [-2300, -405], KINGS = [[-2420, -432], [-2860, -560], [-2960, -570]], KQ = { packet: [[-3080, -545], [-3163.5, -530]], tanker: [[-3080, -610], [-3160, -640]] }, TO_K = WESTWARD.slice(0, 3).concat([TURNOFF], KINGS), OUT_K = s => back(TO_K.concat(KQ[s])), RIVER = [[-2700, -60], [-2940, 60], [-3060, 72], [-3300, 80], [-3480, 90], [-3550, 96]], N_ROAD = [[4000, 1100], [3520, 420], [2400, 179]];
const quay = { packet: [5097, -946], tanker: [4987, -951] };
const SOUTH_ABOUT = [[380, -1400], [1500, -1420], [2300, -1330], [2700, -1200], [3300, -1060], [4180, -1022], [4360, -1022]];           // from Kingsbridge straight to New Scotland, south of East Point

/* the rounds. For each hull a list of stops: [port, how: berth, or the room she lies in]; and between stop and stop the line she sails. A tide gate or a narrow is not written here: the check finds it.
   cargo: [kind of goods, from, to]; the words come from the ports. ring: the last call is the first of the next time round, and what is aboard stays aboard */
const ROUNDS = [
  { id: 'home', name: 'The home round', ships: ['coaster'], calls: ['CTY', 'CUM', 'NMC', 'RIC', 'STP', 'CTY'], season: 'Open all year. If the home bay ever freezes, she waits for the thaw.', shut: 'none',
    stops: { coaster: [['CTY', 'berth'], ['CUM', 'berth'], ['NMC', 'berth'], ['RIC', 'berth'], ['STP', 'berth'], ['CTY', 'berth']] },
    lines: { coaster: [
      back(IN.coaster).slice(0, -1).filter(([x, y]) => x < 1045 || y > 498).concat([[785, 375], [740, 330], [705, 315], [245, 300], [188, 325], [188, 384], [203, 396.5], [227, 396.5]]).filter((p, i, a) => !(i && p[0] > 1029 && p[1] < 372)),
      [[227, 396.5], [203, 396.5], [188, 384], [188, 250], [245, 185], [275, 110]],
      [[275, 110], [262, -25], [380, -155], [378, -245], [350, -255], [260, -340], [-730, -340], [-801, -278], [-806, -250], [-806, -212]],
      [[-806, -212], [-806, -250], [-801, -278], [-700, -345], [-540, -345], [-380, -500], [600, -500], [650, -515], [795, -520], [795, -430], [815, -410], [880, -410], [985, -300], [999, -250], [999, -214]],
      [[999, -214], [1020, -222], [1070, -214], [1160, -120], [1180, 90], [1230, 130], [1300, 220]].concat(IN.coaster.filter(([x, y]) => x < 1290)),
    ] },
    cargo: [['groceries', 'CTY', 'CUM'], ['hardware', 'CTY', 'CUM'], ['salt', 'CTY', 'NMC'], ['machine', 'CTY', 'NMC'], ['twine', 'CTY', 'RIC'], ['heatingoil', 'CTY', 'STP'], ['potatoes', 'CUM', 'CTY'], ['grain', 'CUM', 'CTY'], ['frozenfish', 'NMC', 'CTY'], ['icedfish', 'RIC', 'CTY'], ['clams', 'STP', 'CTY'], ['firewood', 'STP', 'CTY']] },
  { id: 'north', name: 'The northern round', ships: ['packet', 'tanker'], calls: ['CTY', 'NSC', 'SAN', 'OUT', 'CTY'], season: 'Shut in Hard Winter and the first half of Early Spring, for ice.', shut: 'winter, and spring until the ice goes',
    stops: { packet: [['CTY', 'berth'], ['NSC', 'berth'], ['SAN', 'berth'], ['OUT', 'berth'], ['CTY', 'berth']], tanker: [['CTY', 'berth'], ['NSC', 'berth'], ['SAN', 'bar'], ['OUT', 'gannet'], ['CTY', 'berth']] },
    lines: {
      packet: [back(IN.packet).concat(STRAIT, [quay.packet]), [quay.packet, ...back(STRAIT).slice(0, 4), [3470, 220], [3040, 850], ...BAR], [...back(BAR), [2990, 960], [3080, 830], [3500, 850], [3990, 1300], ...GAP], [...back(GAP), ...N_ROAD, ...IN.packet]],
      tanker: [back(IN.tanker).concat(STRAIT.slice(0, 5), [[4800, -1022], quay.tanker]), [quay.tanker, [4800, -1022], ...back(STRAIT).slice(1, 4), [3470, 220], [3280, 860], [3225, 1120]], [[3225, 1120], [3400, 1190], [3990, 1300], [4022, 1552], [4310, 1800]], [[4310, 1800], [4022, 1552], ...N_ROAD, ...IN.tanker]] },
    cargo: [['potatoes', 'CTY', 'NSC'], ['hardware', 'CTY', 'NSC'], ['frozenfish', 'CTY', 'NSC'], ['paint', 'CTY', 'SAN'], ['firewood', 'CTY', 'SAN'], ['flour', 'CTY', 'OUT'], ['boots', 'CTY', 'OUT'], ['coal', 'CTY', 'OUT'], ['lumber', 'NSC', 'SAN'], ['lumber', 'NSC', 'OUT'], ['granite', 'NSC', 'CTY'], ['engines', 'NSC', 'CTY'], ['smoked', 'SAN', 'CTY'], ['lamb', 'SAN', 'CTY'], ['saltcod', 'OUT', 'CTY'], ['mitts', 'OUT', 'CTY'], ['fuel', 'CTY', 'NSC'], ['fuel', 'CTY', 'SAN'], ['fuel', 'CTY', 'OUT']] },
  { id: 'west', name: 'The western round', ships: ['packet', 'tanker'], calls: ['CTY', 'RIV', 'GTD', 'KNG', 'CTY'], season: 'In Hard Winter the river is frozen. Then she runs straight to Kingsbridge and back.', shut: 'winter, but for Kingsbridge',
    stops: { packet: [['CTY', 'berth'], ['RIV', 'berth'], ['GTD', 'pilot'], ['KNG', 'berth'], ['CTY', 'berth']], tanker: [['CTY', 'berth'], ['RIV', 'timber'], ['GTD', 'timber'], ['KNG', 'berth'], ['CTY', 'berth']] },
    lines: {
      packet: [back(IN.packet).concat(far, WESTWARD, [FORK], RIVER), [...back(RIVER), FORK, [-2440, -400], [-2570, -580], PILOT], [PILOT, [-2720, -590], [-2860, -560], [-2960, -570], ...KQ.packet], [...OUT_K('packet'), ...back(far), ...IN.packet]],
      tanker: [back(IN.tanker).concat(far, WESTWARD.slice(0, 3), [[-2260, -690]]), null, [[-2260, -690], [-2420, -432], [-2860, -560], [-2960, -570], ...KQ.tanker], [...OUT_K('tanker'), ...back(far), ...IN.tanker]] },
    cargo: [['coal', 'CTY', 'RIV'], ['sugar', 'CTY', 'RIV'], ['barrels', 'CTY', 'GTD'], ['machine', 'CTY', 'GTD'], ['salt', 'CTY', 'GTD'], ['sugar', 'CTY', 'KNG'], ['salt', 'CTY', 'KNG'], ['frozenfish', 'CTY', 'KNG'], ['lumber', 'RIV', 'CTY'], ['cheese', 'RIV', 'CTY'], ['stoves', 'RIV', 'CTY'], ['cloth', 'RIV', 'CTY'], ['shad', 'GTD', 'KNG'], ['apples', 'GTD', 'KNG'], ['dulse', 'GTD', 'CTY'], ['hay', 'GTD', 'CTY'], ['grain', 'KNG', 'CTY'], ['coal', 'KNG', 'CTY'], ['iron', 'KNG', 'CTY'], ['fuel', 'CTY', 'RIV'], ['fuel', 'CTY', 'GTD'], ['fuel', 'KNG', 'CTY']] },
  { id: 'grand', ring: true, name: 'The grand tour', ships: ['packet', 'tanker'], calls: ['CTY', 'EPT', 'RIC', 'RIV', 'GTD', 'KNG', 'NSC', 'SAN', 'OUT', 'CTY'], season: 'Open from the middle of Early Spring to the end of the Turn.', shut: 'winter, and spring until the ice goes',
    stops: { packet: [['CTY', 'berth'], ['EPT', 'berth'], ['RIC', 'rice'], ['RIV', 'berth'], ['GTD', 'pilot'], ['KNG', 'berth'], ['NSC', 'berth'], ['SAN', 'berth'], ['OUT', 'berth'], ['CTY', 'berth']], tanker: [['CTY', 'berth'], ['EPT', 'berth'], ['RIC', 'rice'], ['RIV', 'timber'], ['GTD', 'timber'], ['KNG', 'berth'], ['NSC', 'berth'], ['SAN', 'bar'], ['OUT', 'gannet'], ['CTY', 'berth']] },
    lines: {
      packet: [back(IN.packet).concat([[2400, 179], [2560, 160], [2660, 92], [2711, 82]]), [[2711, 82], [2780, 100], [2900, 134], ...far.slice(1), [-300, -960], [-900, -620]], [[-900, -620], [-1500, -560], [-1900, -450], ...WESTWARD.slice(2), FORK, ...RIVER], 'west 1', 'west 2', [...OUT_K('packet'), ...SOUTH_ABOUT, [4880, -1022], quay.packet], 'north 1', 'north 2', 'north 3'],
      tanker: [back(IN.tanker).concat([[2400, 179], [2560, 160], [2640, 96], [2711, 85]]), [[2711, 85], [2790, 100], [2900, 134], ...far.slice(1), [-300, -960], [-900, -620]], [[-900, -620], [-1500, -560], [-1900, -450], [-2020, -400], [-2260, -690]], null, 'west 2', [...OUT_K('tanker'), ...SOUTH_ABOUT, [4800, -1022], quay.tanker], 'north 1', 'north 2', 'north 3'] },
    cargo: [['salt', 'CTY', 'EPT'], ['twine', 'CTY', 'EPT'], ['salt', 'CTY', 'RIC'], ['sugar', 'CTY', 'RIV'], ['barrels', 'CTY', 'GTD'], ['machine', 'CTY', 'GTD'], ['sugar', 'CTY', 'KNG'], ['frozenfish', 'EPT', 'KNG'], ['frozenfish', 'EPT', 'NSC'], ['timber', 'RIV', 'NSC'], ['maple', 'RIV', 'CTY'], ['cheese', 'RIV', 'CTY'], ['shad', 'GTD', 'KNG'], ['apples', 'GTD', 'NSC'], ['apples', 'GTD', 'OUT'], ['coal', 'KNG', 'NSC'], ['iron', 'KNG', 'NSC'], ['flour', 'KNG', 'NSC'], ['flour', 'KNG', 'OUT'], ['coal', 'KNG', 'OUT'], ['lumber', 'NSC', 'SAN'], ['lumber', 'NSC', 'OUT'], ['granite', 'NSC', 'CTY'], ['engines', 'NSC', 'CTY'], ['rope', 'NSC', 'EPT'], ['lumber', 'NSC', 'RIC'], ['granite', 'NSC', 'KNG'], ['engines', 'NSC', 'KNG'], ['smoked', 'SAN', 'CTY'], ['lamb', 'SAN', 'CTY'], ['saltcod', 'OUT', 'CTY'], ['barrelherring', 'OUT', 'EPT'], ['barrelherring', 'OUT', 'RIV'], ['saltcod', 'OUT', 'KNG'], ['fuel', 'CTY', 'EPT'], ['fuel', 'CTY', 'RIC'], ['fuel', 'CTY', 'RIV'], ['fuel', 'CTY', 'GTD'], ['fuel', 'KNG', 'NSC'], ['fuel', 'KNG', 'SAN'], ['fuel', 'KNG', 'OUT'], ['fuel', 'KNG', 'CTY']] },
];
for (const r of ROUNDS) for (const s of r.ships) r.lines[s] = r.lines[s].map(q => typeof q === 'string' ? ROUNDS.find(o => o.id === q.split(' ')[0]).lines[s][+q.split(' ')[1]] : q);

/* ---------------------------------------------------------------- the only places on these roads with less water than the hull needs at the lowest tide: she waits for the tide before each. [box, for whom, the words, where she waits] */
const GATES = {
  bar: { name: 'the bar off the home bay', box: [150, -440, 470, 20], ships: ['coaster'], wait: 'at her mooring off Nine Mile Creek' },
  island: { name: 'the shoal water round St Peters', box: [560, -560, 1420, 260], ships: ['coaster'], wait: 'on the wharf at Rice Point, or in the fairway' },
  sand: { name: 'the channel into Martin Islands', box: [2700, 1290, 2960, 1990], ships: ['packet'], wait: 'off the bar' },
};
/* where two ships cannot pass, and where the one that gives way waits */
const NARROW = {
  marina: { name: 'Cumberland\'s marina', box: [140, 240, 330, 420], wait: 'in the bay outside', ships: ['coaster'] },
  bar: { name: 'the bar off the home bay', box: [150, -440, 470, 20], wait: 'off Nine Mile Creek, or in South Water', ships: ['coaster'] },
  ricewharf: { name: 'the way in to Rice Point', box: [-900, -300, -700, -150], wait: 'off Rice Point', ships: ['coaster'] },
  island: { name: 'St Peters\' dock channel', box: [560, -560, 1420, 260], wait: 'in the fairway', ships: ['coaster'] },
  sand: { name: 'the channel into Martin Islands', box: [2700, 1290, 2960, 1990], wait: 'off the bar', ships: ['packet'] },
  gap: { name: 'the gap at Hollett\'s Harbour, and the harbour', box: [3960, 2250, 4120, 2620], wait: 'below the gap', ships: ['packet'] },
};
/* ---------------------------------------------------------------- the lighters' own short roads, from the ship at anchor to the wharf. The game's lobster carrier, 14 m, with an engine of her own, is the lighter (its deck barge must be towed,
   and the harbour tug draws too much for Port Harding). No paper gives her a cruise: she borrows the packet's. rest: where a loaded lighter waits afloat between two tides */
const LIGHTER = { id: 'lighter', name: 'lobster carrier', L: 14, B: 5, draught: 2.1, v: boat('packet').v };
const LIGHTERS = [
  { to: 'NMC', from: 'NMC', line: [[275, 110], [258, -5], [215, -22], [140, -22], [136, 10], [120, 40]] },
  { to: 'RIC', from: 'rice', line: [[-900, -620], [-900, -380], [-804, -285], [-804, -225]] },
  { to: 'SAN', from: 'bar', line: [[3225, 1120], [3050, 1255], [2905, 1400], [2882, 1502], [2875, 1700], [2825, 1885], [2784, 1931]] },
  { to: 'OUT', from: 'gannet', line: [[4310, 1800], [4310, 1965], [4060, 2215], [4050, 2400], [4060, 2495]] },
  { to: 'GTD', from: 'timber', rest: [-2600, -1640], line: [[-2260, -690], [-2280, -1520], [-2300, -1540], [-2425, -1640], [-2600, -1640], [-2870, -1640], [-3070, -1610], [-3410, -1575], [-3420, -1545], [-3490, -1536], [-3534, -1512], [-3558, -1470], [-3567, -1430], [-3576, -1413]] },
  { to: 'GTD', from: 'pilot', rest: [-2600, -1640], line: [[-2654, -770], [-2480, -980], [-2300, -1080], [-2280, -1520], [-2300, -1540], [-2425, -1640], [-2600, -1640], [-2870, -1640], [-3070, -1610], [-3410, -1575], [-3420, -1545], [-3490, -1536], [-3534, -1512], [-3558, -1470], [-3567, -1430], [-3576, -1413]] },
  { to: 'RIV', from: 'timber', line: [[-2260, -690], [-2440, -260], [-2700, -60], [-2940, 60], [-3060, 72], [-3300, 80], [-3480, 90], [-3550, 96]] },
];
/* a shorter western round: the goods come to the ship off Rice Point in the coaster, and she never goes round East Point */
const SHORT = { packet: [ROUNDS[3].lines.packet[2], ROUNDS[2].lines.packet[1], ROUNDS[2].lines.packet[2], [...OUT_K('packet').slice(0, -1), [-1500, -560], [-900, -620]]] };
/* and the winter one: the city, Kingsbridge, and home again */
const WINTER = Object.fromEntries(['packet', 'tanker'].map(s => [s, [back(ROUNDS[2].lines[s][3]), ROUNDS[2].lines[s][3]]]));
/* what already stands or lies where a ship might be put: St Peters' landing with its longer end, and the wall of Nine Mile Creek's harbour. [west, south, east, north] */
const DECKS = [{ port: 'STP', box: [955, -203, 994.9, -197] }];
const CITIES = Object.keys(P).filter(id => P[id].city);
module.exports = { CITIES, WINTER, FORK, DECKS, LIGHTER, LIGHTERS, SHORT, SHIPS, KEEL, TANK, KINDS, PORTS: P, ROOM, ROUNDS, GATES, NARROW };
