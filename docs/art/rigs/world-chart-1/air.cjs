'use strict';
/* air.cjs: a proposal for flying, as data: three airports, two strips, one winter strip on the ice; why each, what the land needs, and why nowhere else.
   The arithmetic is in lib/skies.cjs, the proof in checks/air.cjs, the picture in airmap.cjs, the words in docs/design/world-chart.md section 12.
   Places are metres in the shared frame. at: the middle of the runway; heading: degrees clockwise from north, along the runway; room: ground of its own that no region has today;
   more: a corner beyond a plan's edge, where the plan has only to go on as it is; tide: the highest water, in metres, where a place has a tide of its own. */

/* No paper in the project has a plane. Both numbers are our own guess, for the director to change: not quite twice the speed of the game's fastest road car (the sedan, 13.75 m/s),
   some ten times a boat's; and one minute more for every flight, to run, climb, turn in and stop.
   The strips' 450 by 18 m were asked for. The airports' 700 by 30 m are our own guess too: enough for a propeller plane of some fifty seats that is built for short runways.
   Kingsbridge's own artist has kept ground for 900 by 30 m (L): that is theirs, read from their plan. */
const PLANE = { v: 24, extra: 1 };
/* what each kind needs. ends, sides: metres of clear, dry ground beyond the ends and beside the edges */
const KINDS = {
  airport: { name: 'airport', L: 700, W: 30, ends: 60, sides: 40, floor: 'paved' },
  strip: { name: 'short strip', L: 450, W: 18, ends: 20, sides: 6, floor: 'grass or gravel' },
  ice: { name: 'winter strip', L: 450, W: 18, ends: 20, sides: 6, floor: 'ice' },
};
/* what the other artists have really drawn where this chart still shows the whole room: read from their plans, for the airport's ground lies in what they gave back */
const DRAWN = { KNG: [-4180, -800, -3060, -160], NSG: [4360, -652, 5320, -372] };

const PLACES = {
  FIN: { n: 1, region: 'CTY', kind: 'airport', name: 'Finnigan\'s Landing', at: [1010, 1310], heading: 90, room: [510, 1218, 1510, 1418], floor: 'paved', where: 'the farm country just north of the city\'s plan, between the North River and the East River',
    why: 'the middle of the world: every place in the table is within five minutes of it. The planes come in low over one river and leave over the other', short: 'Farm country north of the streets, a river at each end.',
    land: 'nothing that is drawn. The country there comes new: level hay land without hedges, both rivers kept on the lines this chart gives them, and the wood by the East River ends at the plan\'s edge', landShort: 'not drawn yet. Draw it level, without hedges.', who: 'the city\'s artist: three farm lanes, 3.5 m wide, leave the plan northward and would run into the runway. One is widened and leads to the airport; two end at its fence' },
  NSN: { n: 2, region: 'NSC', kind: 'airport', name: 'New Scotland', at: [5450, -1330], heading: 90, room: [4900, -1412, 5900, -1212], floor: 'paved', where: 'the low woods south-east of the harbour, just south of its plan',
    why: 'the city on the far side of the strait. The city itself is too steep, up to 50 m, but the shore across the harbour is low. Planes come in from the sea, just south of the harbour', short: 'Low woods across the harbour. The city itself is too steep.',
    land: 'trees felled, and the new country kept low, about 5 m, as the drawn corner beside it is. A road round the head of the harbour', landShort: 'trees felled, a new road round the harbour head.', who: 'New Scotland\'s artist: some 350 m of new road down the east side of the harbour. For 80 m of it the small beach reaches the plan\'s edge, so there it needs a low bank, or runs just outside the plan' },
  KNG: { n: 3, region: 'KNG', kind: 'airport', name: 'Kingsbridge', at: [-3570, -780], heading: 90, L: 900, floor: 'paved', where: 'along the south edge of the city\'s own plan: its artist keeps the ground free for an airfield',
    why: 'the city farthest away by sea. One airport serves the west: Port St. Aubin lies over the river from it, and Port Harding is the next bay', short: 'Ground its artist keeps free. It serves the whole west.',
    land: 'nothing: the ground is level already, and falls 4 m from west to east. South of it, where nobody has drawn, the forest stays low for 40 m', landShort: 'nothing. The ground is level already.', who: 'none, the ground is Kingsbridge\'s own. Its artist warns: 36 m behind the last houses, one end only, over the bay, so small planes, by day. Bigger planes would need the empty forest 120 m farther south' },
  OUT: { n: 4, region: 'OUT', kind: 'strip', name: 'Hollett\'s Harbour', at: [4040, 2830], heading: 90, room: [3760, 2760, 4320, 2900], floor: 'gravel', where: 'the bare rock behind the village, just north of its plan',
    why: 'the place farthest north. In Hard Winter and until day 14 of Early Spring no cargo ship calls, for ice. The plane can bring the mail, the doctor and what the shop has run out of', short: 'Bare rock behind the village. Ice stops the cargo ships.',
    land: 'the most work of all: a level shelf cut and filled in the rock, with gravel on it. The drawn rock at the plan\'s edge, 60 m away, goes up and down between 10 and 15 m. No drawn ground changes', landShort: 'a level shelf in the rock, with gravel.', who: 'the harbour\'s artist: a path of some 50 m from the graveyard to the north edge' },
  GTD: { n: 5, region: 'GTD', kind: 'strip', name: 'Port Harding', at: [-3893, -1677], heading: 107, more: [-4140, -1670, -4020, -1580], tide: 5, floor: 'grass', where: 'the south meadows behind the dyke, across the harbour from the town',
    why: 'the only far place with level ground that is ready: the meadow is flat within ten centimetres. The harbour is dry twice a day and a ship waits for the tide; a plane does not. A good place for a player\'s own first plane', short: 'Level hay meadow behind the dyke, for private planes.',
    land: 'five field ditches, half a metre deep, led through pipes under the grass. The first 90 m of the strip lie west of the plan, where nobody has drawn: the meadow goes on there, level, and the plan\'s west edge, shut today, opens for those 90 m. The haystacks, the barn and the track stay', landShort: 'five field ditches put into pipes.', who: 'the port\'s artist, before all others: they keep this side of the harbour empty, "there to be quiet". The town is a walk of some 400 m along the dyke, and there is no road for freight' },
  SAN: { n: 6, region: 'SAN', kind: 'ice', name: 'Martin Islands', at: [2815, 1660], heading: 90, floor: 'ice', winter: true, where: 'the frozen lagoon, marked with spruce boughs, in Hard Winter only',
    why: 'an extra, for later. The islands\' own plan keeps the ice for a second version. Then no boat gets in for a while, and that is when a plane on skis can land', short: 'For later: Hard Winter only, on the frozen lagoon, on skis.',
    land: 'nothing', landShort: 'no change.', who: 'the islands\' artist, when the winter ice is drawn' },
};
/** the flights the map draws, and where along the line its label stands (0 to 1) */
const FLIGHTS = [['FIN', 'NSN', .5], ['FIN', 'KNG', .56], ['KNG', 'NSN', .52], ['FIN', 'OUT', .42], ['NSN', 'OUT', .46], ['FIN', 'GTD', .62], ['KNG', 'GTD', .5], ['FIN', 'SAN', .55]];
const NOWHERE = [
  ['St Peters', 'the director\'s word: none here'],
  ['Martin Islands, on dry ground', 'the ground does not allow it. The longest straight sand, on the outer beach, is some 300 m, and it is dry only at half tide. The one longer level place, 350 m, is the village itself'],
  ['Port St. Aubin', 'its level fields are 230 m long, and the hill behind the town is maple wood. Kingsbridge\'s runway is near: over the river by the small ferry, then about a kilometre by a road both artists have drawn'],
  ['Burnt Point Shore', 'one keeper lives there, and the place is meant to be empty; forest and bog'],
  ['East Point', 'a strip would fit, but it is not far: 17 minutes from the city by ship'],
  ['Gannet Head, Cobb\'s Flats', 'rock with ten thousand birds, and sand that the tide covers'],
  ['The rest of home', 'near enough to the city by boat, and home is meant to stay small'],
];
module.exports = { PLANE, KINDS, DRAWN, PLACES, FLIGHTS, NOWHERE };
