'use strict';
/* What the ear should know the place by. at: a point, a line of points, or 'the boat'; reach: metres at which it is gone; hours as pairs; when: weather or tide; season. No file exists for any of them: these are the sounds the region expects. */
const list = [], S = (id, what, at, reach, o) => list.push(Object.assign({ id: 'sound.mis_' + id, what, at, reach }, o)), FAIR = { when: '!storm' };
/* coming in: heard long before it is seen */
S('bar_surf', 'the surf on the bar: long, low, never quite the same; from outside one hears it before one sees it', [[-260, -300], [-120, -306], [16, -304], [80, -300], [200, -292]], 320, { loop: true, louder: 'with the sea, and at low water', louderBy: 'a roar with a note in it in a gale' });
S('bar_bell', 'the bell on the outer buoy: never the same gap twice', 'buoy.mis_bell', 240, { every: 'by the sea: 4 to 14 s' });
S('stakes', 'water parting round a brush stake, twigs clicking', 'each stake of the channel', 12, { loop: true });
S('channel_hush', 'the surf drops behind and the water goes quiet', [[40, -250], [34, -100]], 60, { loop: true, how: 'no sound of its own: the surf falls by half over sixty metres' });
S('seals', 'seals talking on the west spit, a long moan and an answer', [-106, -189], 130, { when: 'below half tide', loop: true });
S('terns', 'a cloud of terns goes up, scolding, when one walks too near', [-180, 13], 70, { season: 'early summer|summer', hours: [[4, 21]] });
S('foghorn', 'a hand-pumped horn from the wharf\'s end, answered by whoever is feeling the way in', [-112, 249], 380, { when: 'fog', every: '60 s, two short pulls' });
/* the wharf */
S('wharf_under', 'water under the deck, slapping at the log cribs', [[-114, 248], [66, 248]], 24, { loop: true });
S('herring_boats', 'small one-lung engines, a thump with gaps in it', [[34, -20], [-6, 247]], 160, { hours: [[4.6, 6.4], [20.4, 21.6]], season: 'spring|early summer', ...FAIR });
S('hoist', 'a hand winch: pawl over teeth, then the brake let go', [-4.6, 249.4], 46, { hours: [[5.2, 9.4]], season: 'spring|early summer', ...FAIR });
S('herring_pour', 'a tub of herring tipped into boxes: a wet slither', [2, 251], 26, { hours: [[5.2, 9.4]], season: 'spring|early summer', every: 'with each tub' });
S('packet', 'the packet\'s whistle, one long; then her engine astern', [-60, 244], 420, { hours: [[8.9, 9.2], [12.7, 13]], season: '!winter', when: 'on her days, high water', every: 'once each way' });
S('packet_cargo', 'boxes on planks, a hand cart\'s iron wheels over the deck', [[-80, 252], [-60, 252]], 50, { hours: [[9.2, 12.6]], season: '!winter', when: 'on her days' });
S('lines', 'mooring lines taking up and easing', [[-110, 247], [62, 247]], 16, { loop: true, louder: 'with the wind' });
S('net_shed', 'a wooden needle against a wooden mesh board', [83, 284.2], 9, { hours: [[9, 12], [14, 18]], season: '!winter', ...FAIR });
/* the smokehouse row */
S('fires', 'slow fire behind boards: a tick, a settling', [[-120, 289], [-63, 289]], 8, { loop: true, season: 'spring|early summer|autumn' });
S('rods', 'rods of herring set on their rails: wood on wood, all the way up into the dark', [[-120, 289], [-76, 289]], 20, { hours: [[6, 12], [13, 17]], season: 'spring|early summer', ...FAIR });
S('split', 'an axe on drift wood, two strokes and a rest', [-70.4, 287], 90, { hours: [[9, 11]], ...FAIR });
S('row_talk', 'women and men at the stringing table, talk and a laugh, no words made out', [-86, 288.8], 24, { hours: [[6, 12], [13, 17]], season: 'spring|early summer', ...FAIR });
S('vents', 'a roof flap propped open with a pole', [-76.4, 290], 28, { hours: [[15, 16]], every: 'once a house' });
/* the beach yard */
S('capstan', 'the capstan: pawls falling one by one, a boat\'s keel over greased rollers', [128, 276], 90, { hours: [[10, 11], [16, 17]], every: 'when a boat is hauled', season: '!winter', ...FAIR });
S('caulking', 'a mallet on a caulking iron: two notes, an even beat', [112, 268.6], 110, { hours: [[8, 12], [13, 17]], season: '!winter', ...FAIR });
/* the hills */
S('wind_pump', 'the wind pump: a turn, a creak at the same place each time, water falling into a trough', [-384, 94], 80, { loop: true, louder: 'with the wind; it stands still in a calm' });
S('grass_wind', 'wind over grass with no tree to stop it', [[-430, 60], [-330, 60], [-60, 400], [60, 390], [300, 160], [380, 180]], 90, { loop: true, louder: 'with the wind' });
S('larks', 'one small bird going straight up, singing', [[-160, 380], [340, 170]], 80, { season: 'spring|summer', hours: [[4.5, 11]], ...FAIR });
S('scythe', 'a scythe through grass, then the stone along its edge', [[357, 190]], 40, { season: 'summer', hours: [[9, 12]], ...FAIR });
S('barrack_roof', 'a barrack\'s roof let down one pin at a time: a wooden knock at each corner', [337, 196], 60, { season: 'summer|autumn', every: 'when hay goes in or out' });
S('sheep', 'sheep on the salt grass, and a bell on one of them', 'wherever the flock is', 90, { season: '!winter', hours: [[5, 21]] });
S('hens', 'hens behind a house', [[-104, 322], [28, 344]], 18, { hours: [[6, 19]], season: '!winter' });
S('washing', 'sheets on a line in a good wind', [-387.9, 52.5], 16, { hours: [[9, 19]], season: '!winter', ...FAIR });
S('church_bell', 'one bell, a little cracked', [-20, 408], 480, { every: 'noon; Sundays before ten; and in fog, a stroke a minute, for boats outside' });
S('school_bell', 'a hand bell, then children let out all at once', [55.6, 367.4], 120, { every: 'five to nine, noon, three; not in summer nor on Saturdays' });
S('hall_evening', 'a fiddle and boots through an open door', [-60, 368], 70, { hours: [[19.5, 22.5]], every: 'Saturdays' });
S('store_door', 'a door on a spring, a small bell over it', [32, 293], 14, { hours: [[8, 18]], every: 'with each who goes in' });
/* the shores */
S('beach_long', 'waves along the long beach, drawing back through shell', [[395, 250], [420, 330], [440, 420]], 110, { loop: true, louder: 'with the sea' });
S('marram', 'marram hissing, sand running over sand', [[390, 300], [420, 400]], 26, { loop: true, louder: 'with the wind; the loudest thing on the beach in a dry gale' });
S('station_drill', 'a whistle, a gun carriage\'s wheels in sand, a boat run down on her rollers', [378, 286], 120, { every: 'Thursdays at ten', season: '!winter', ...FAIR });
S('swallows', 'swallows at their holes in the red cliff', [[-420, -48], [-350, -52], [320, 52], [380, 52]], 45, { season: 'spring|summer', hours: [[4.5, 21]], when: '!storm' });
S('arch_gulp', 'the sea going through an arch: a gulp and a long breath', [[-398, -60], [352, 45]], 60, { loop: true, when: 'half tide and up' });
S('pools', 'drips and clicks in the weed at low water', [430, 150], 12, { loop: true, when: 'low tide' });
S('soft_cliff', 'a handful of red stone lets go and rattles down', [[-420, -48], [-350, -52], [320, 52], [380, 52]], 50, { every: 'a few times a day; often after rain or frost' });
S('wreck_ribs', 'wind across the wreck\'s ribs: one low note', [430, 412], 45, { when: 'wind', season: 'autumn|winter', loop: true });
/* hard weather and winter */
S('storm', 'the whole string of islands in a gale: the bar on every side at once, sand on window glass', 'everywhere', 0, { when: 'storm', loop: true });
S('ice_talk', 'the ice working with the tide: a groan far out, a crack that runs', [[-200, 60], [100, 100], [180, 200]], 260, { season: 'winter', every: 'most at the turn of the tide' });
S('ice_mail', 'boots, a sledge\'s runners, an iron bar tried on the ice ahead', [122, 263], 60, { season: 'winter', hours: [[8, 10]], when: '!storm' });
S('snow_quiet', 'nothing at all; a door, a long way off', 'everywhere', 0, { season: 'winter', when: 'snow falling' });
module.exports = { list };
