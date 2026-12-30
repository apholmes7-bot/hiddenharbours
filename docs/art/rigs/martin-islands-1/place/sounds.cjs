'use strict';
/* What the ear should know the place by. No file exists for any of them: these are the sounds the region expects.
   Where: at, a point; points, several places that each sound by themselves; line, a run of points the sound is spread along; on, the mark it belongs to and moves with; everywhere. reach: metres at which it is gone.
   from: what makes it. A word for what is not a thing on the lists (sea, wind, ice, stone, bird, hand: somebody not drawn), or the id or piece it comes from; that must then be there, within reach, at the same hours and in the same season, and the check asks.
   When: t (hours as pairs), season, wx, tide and with, the same words as in the other lists. every: how often; loop: goes on; louder, how: what the hand that makes it should know. */
const list = [], S = (id, what, where, reach, from, o) => list.push(Object.assign({ id: 'sound.mis_' + id, what }, where, { reach, from: [].concat(from) }, o)), at = (x, y) => ({ at: [x, y] }), line = (...points) => ({ line: points }), points = (...l) => ({ points: l }), on = (id) => ({ on: id }), EVERYWHERE = { everywhere: true };
const FAIR = { wx: '!storm' }, OPEN = { season: '!winter', wx: '!storm' }, RUN = { season: 'spring|early summer', wx: '!storm' }, HAY = { season: 'late summer', wx: '!storm' }, WIN = { season: 'winter', wx: '!storm' }, PACKET = { with: 'packet' }, LOOP = { loop: true };
/* coming in: heard long before it is seen */
S('bar_surf', 'the surf on the bar: long, low, never quite the same; from outside one hears it before one sees it', line([-260, -300], [-120, -306], [16, -304], [80, -300], [200, -292]), 320, 'sea', { ...LOOP, louder: 'with the sea, and at low water; in a gale it is a roar with a note in it' });
S('bar_bell', 'the bell on the outer buoy: never the same gap twice', on('buoy.mis_bell'), 240, 'buoy.mis_bell', { every: 'by the sea: 4 to 14 s' });
S('stakes', 'water parting round a brush stake, twigs clicking', on('stake.mis_*'), 12, 'sea', LOOP);
S('channel_hush', 'the surf drops behind and the water goes quiet', line([40, -250], [34, -100]), 60, 'sea', { ...LOOP, how: 'no sound of its own: the surf falls by half over sixty metres' });
S('seals', 'seals talking on the west spit, a long moan and an answer', at(-103.6, -187.4), 130, 'piece.em_seal_*', { ...LOOP, tide: 'half' });
S('terns', 'a cloud of terns goes up, scolding, when one walks too near', at(-180, 13), 70, 'piece.b_ep_tern_*', { season: 'spring|summer', t: [[4, 21]] });
S('foghorn', 'a hand-pumped horn from the wharf\'s end, answered by whoever is feeling the way in', at(-112, 249), 380, 'hand', { wx: 'fog', every: '60 s, two short pulls' });
/* the wharf */
S('wharf_under', 'water under the deck, slapping at the log cribs', line([-114, 248], [66, 248]), 24, 'sea', LOOP);
S('herring_boats', 'small one-lung engines, a thump with gaps in it', line([34, -20], [-6, 247]), 160, ['boat.mis_boat_a', 'boat.mis_boat_b', 'boat.mis_boat_c'], { ...RUN, t: [[4.6, 6], [20.4, 21.6]], how: 'from a little before each boat is in; and again as she goes' });
S('herring_boats_noon', 'the same engines, one after another, home from the cod', line([34, -20], [-6, 247]), 160, ['boat.mis_boat_a', 'boat.mis_boat_b', 'boat.mis_boat_c'], { season: 'late summer|autumn', ...FAIR, t: [[4.7, 5.2], [12.2, 13.6]] });
S('hoist', 'a hand winch: pawl over teeth, then the brake let go', at(-4.6, 249.4), 46, 'piece.landing_boom', { ...RUN, t: [[5.2, 9]] });
S('herring_pour', 'a tub of herring tipped into boxes: a wet slither', at(2, 251), 26, 'piece.tub_wharf_full', { ...RUN, t: [[5.2, 9.4]], every: 'with each tub' });
S('packet', 'the packet\'s whistle, one long; then her engine astern', at(-60, 244), 420, 'boat.mis_packet', { t: [[9, 9.2], [12.8, 13]], ...PACKET, every: 'once each way' });
S('packet_hoist', 'the big hoist: a drum turning, wire on the sheave, a shout from the hatch', at(-83, 249.6), 60, ['worker.mis_hoist', 'worker.mis_packet_hand'], { t: [[9.2, 12.6]], ...PACKET, every: 'with each sling' });
S('packet_cargo', 'boxes on planks, a hand truck\'s iron wheels over the deck', line([-88, 251.6], [-66, 252.4]), 50, ['worker.mis_truck', 'worker.mis_packer_b'], { t: [[9.2, 12.6]], ...PACKET });
S('lines', 'mooring lines taking up and easing', line([-110, 247], [62, 247]), 16, 'sea', { ...LOOP, louder: 'with the wind; in a gale every line is doubled, and all of them speak' });
S('net_shed', 'a wooden needle against a wooden mesh board', at(83, 284.2), 9, 'worker.mis_mender', { ...OPEN, t: [[9, 12], [14, 18]] });
/* the smokehouse row. A fire is heard only where one burns */
S('fires', 'slow fire behind boards: a tick, a settling', points([-120, 289], [-108.6, 289.4]), 8, ['building.mis_smoke_1', 'building.mis_smoke_2'], { ...LOOP, season: 'spring|early summer' });
S('fire_kept', 'the one fire that is kept in all the year', at(-96.4, 288.8), 8, 'building.mis_smoke_3', LOOP); S('fire_autumn', 'the same, in the house that is lit again in autumn', at(-76.4, 288.8), 8, 'building.mis_smoke_5', { ...LOOP, season: 'spring|early summer|autumn' });
S('rods', 'rods of herring set on their rails: wood on wood, all the way up into the dark', line([-120, 289], [-76, 289]), 20, 'worker.mis_rods', { ...RUN, t: [[7, 12], [13, 16.5]] });
S('split', 'an axe on drift wood, two strokes and a rest', at(-70.6, 286.6), 90, 'worker.mis_smoker', { ...FAIR, t: [[9, 11]] });
S('row_talk', 'women and men at the stringing table, talk and a laugh, no words made out', at(-86, 288.8), 24, ['worker.mis_stringer_a', 'worker.mis_stringer_b'], { ...RUN, t: [[6, 12], [13, 17]] });
S('vents', 'a roof flap propped open with a pole', at(-76.4, 290), 28, 'worker.mis_smoker', { ...FAIR, t: [[15, 16]], every: 'once a house' });
/* the beach yard */
S('capstan', 'the capstan: pawls falling one by one, a boat\'s keel over greased rollers', at(131, 282), 90, ['worker.mis_capstan_a', 'worker.mis_capstan_b'], { ...OPEN, t: [[10, 11], [16, 17]], every: 'when a boat is hauled' });
S('caulking', 'a mallet on a caulking iron: two notes, an even beat', at(113.6, 268.6), 110, 'worker.mis_builder_b', { ...OPEN, t: [[8, 12], [13, 17]] });
/* the hills */
S('wind_pump', 'the wind pump: a turn, a creak at the same place each time, water falling into a trough', at(-384, 94), 80, 'building.mis_pump', { ...LOOP, louder: 'with the wind; it stands still in a calm' });
S('grass_wind', 'wind over grass with no tree to stop it', points([-430, 60], [-330, 60], [-60, 400], [60, 390], [300, 160], [380, 180]), 90, 'wind', { ...LOOP, louder: 'with the wind' });
S('larks', 'one small bird going straight up, singing', points([-160, 380], [340, 170]), 80, 'bird', { season: 'spring|summer', ...FAIR, t: [[4.5, 11]] });
S('fence', 'a maul on a fence stake, and the same knock back from the hill', at(262.6, 243.4), 130, 'worker.mis_hay_b', { season: 'early summer', ...FAIR, t: [[9, 12], [14, 17]] });
S('scythe', 'a scythe through grass, then the stone along its edge', at(357, 190), 40, 'worker.mis_hay_b', { ...HAY, t: [[9, 12]] });
S('barrack_roof', 'a barrack\'s roof let down one pin at a time: a wooden knock at each corner', at(337, 196), 60, 'barrack.mis_10', { season: 'late summer|autumn', ...FAIR, t: [[9, 18]], every: 'when hay goes in or out' });
S('sheep', 'sheep on the salt grass, and a bell on one of them', points([-282, 194], [-240, 244], [-298, -30], [-352, 120], [-130, 312], [120, 372], [234, 262], [300, 160]), 90, ['piece.sheep_*', 'piece.ewe_*'], { season: '!winter', t: [[5, 21]], how: 'the middle of each flock as it is placed; where the game\'s own flock walks, it goes with them' });
S('hens', 'hens behind a house', points([-110.4, 284.6], [-164.6, 374.6], [14.4, 312.6], [402.4, 157.4], [-379.8, 55.6]), 18, 'piece.hens_group', { season: '!winter', t: [[6, 19]] });
S('washing', 'sheets on a line in a good wind', at(-387.9, 52.5), 16, 'piece.wash_line_a', { ...OPEN, t: [[9.4, 19]] });
S('church_bell', 'one bell, a little cracked', at(-20, 408), 480, 'building.mis_church', { t: [[9.8, 10], [12, 12.1]], every: 'noon each day; before ten on Sundays only' }); S('church_fog', 'the same bell in fog, for boats outside', at(-20, 408), 480, 'building.mis_church', { wx: 'fog', every: 'a stroke a minute' });
S('school_bell', 'a hand bell, then children let out all at once', at(60, 367.4), 120, 'worker.mis_teacher', { season: '!summer', ...FAIR, t: [[8.9, 9], [12, 12.1], [15, 15.1]], every: 'five to nine, noon and three; not on Saturdays and Sundays' });
S('hall_evening', 'a fiddle and boots through an open door', at(-60, 368), 70, 'building.mis_hall', { t: [[19.5, 22.5]], every: 'Saturdays' });
S('store_door', 'a door on a spring, a small bell over it', at(32, 293), 14, 'building.mis_store', { t: [[8, 18]], every: 'with each who goes in' });
/* the shores */
S('beach_long', 'waves along the long beach, drawing back through shell', line([395, 250], [420, 330], [440, 420]), 110, 'sea', { ...LOOP, louder: 'with the sea' });
S('marram', 'marram hissing, sand running over sand', line([390, 300], [420, 400]), 26, 'wind', { ...LOOP, louder: 'with the wind; the loudest thing on the beach in a dry gale' });
S('station_drill', 'a whistle, a gun carriage\'s wheels in sand, a boat run down on her rollers', at(378, 286), 120, 'worker.mis_watch', { ...OPEN, t: [[10, 11]], every: 'Thursdays' });
S('swallows', 'swallows at their holes in the red cliff', points([-390, -54], [340, 48]), 45, 'piece.swallows_fly_*', { season: 'summer', ...FAIR, t: [[5, 21]] });
S('arch_gulp', 'the sea going through an arch: a gulp and a long breath', points([-398, -60], [352, 45]), 60, ['arch.mis_west', 'arch.mis_east'], { ...LOOP, tide: 'high' });
S('pools', 'drips and clicks in the weed at low water', line([430, 128], [434, 154], [434, 182]), 12, 'piece.pool_life_*', { ...LOOP, tide: 'low' });
S('soft_cliff', 'a handful of red stone lets go and rattles down', points([-420, -48], [-350, -52], [320, 52], [380, 52]), 50, 'stone', { every: 'a few times a day; often after rain or frost' });
S('wreck_ribs', 'wind across the wreck\'s ribs: one low note', at(430, 412), 45, 'piece.wreck_bare', { ...LOOP, season: 'autumn|winter', louder: 'with the wind; nothing in a calm' });
/* hard weather and winter */
S('storm', 'the whole string of islands in a gale: the bar on every side at once, sand on window glass', EVERYWHERE, null, ['sea', 'wind'], { ...LOOP, wx: 'storm' });
S('ice_talk', 'the ice working with the tide: a groan far out, a crack that runs', line([-200, 60], [100, 100], [180, 200]), 260, 'ice', { season: 'winter', every: 'most at the turn of the tide' });
S('ice_mail', 'boots, a sledge\'s runners, an iron bar tried on the ice ahead', at(123, 258), 60, ['worker.mis_mail_a', 'worker.mis_mail_b'], { ...WIN, t: [[8, 10]] });
S('snow_quiet', 'nothing at all; a door, a long way off', EVERYWHERE, null, 'hand', { season: 'winter', wx: 'snow' });
module.exports = { list };
