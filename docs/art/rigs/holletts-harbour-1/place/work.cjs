'use strict';
/* The village at its work, laid out: the flakes in the state the season, the hour and the weather put them in, the lamp posts, and what each household and each store keeps outside its door.
   x, y: map metres of the pivot, the middle of a thing's front on the ground. d true metres of depth are d x .643 on the map. Kept clear: the walks and a foot either side, the paths, the ground before a door,
   every place of P.stands, and the stretches of bare rock that nobody uses. Each household has its own trade, so no two yards are alike. */
const P = require('../ground/places.cjs'), list = [], put = (c, x, y, o) => list.push(Object.assign({ c, x, y }, o));
const OPEN = { season: '!winter' }, WINTER = { season: 'winter' }, WARM = { season: 'summer|autumn' }, FALL = { season: 'autumn|winter' }, FLAT = { q: { flat: true } };

/* ---- the flakes. Bare till the caplin are over. Then the fish is spread at eight, taken up in round piles at four before the dew, and lies under canvas and stones while it blows or the fog is in */
P.flakes.forEach((f, i) => { const n = 'flake_' + (i + 1) + '_', [x, y] = f.at, w = f.size[0] / 2 + 2, SEASON = 'summer|autumn', at = (s, o) => put(n + s, x, y, Object.assign({ id: f.id, w }, o));
  at('bare', { season: 'winter|spring' }); at('fish', { season: SEASON, wx: '!storm|fog', t: [[8, 16]] }); at('piled', { season: SEASON, wx: '!storm|fog', t: [[16, 8]] }); at('covered', { season: SEASON, wx: 'storm|fog' }); });

/* ---- the lamps. The arm goes over the walk; on the wharf the post is spiked to the deck instead of wedged in stones */
const WEST = new Set(['turn_1', 'store', 'high', 'turn_2', 'turn_3', 'wharf_5', 'church_1', 'church_2', 'loft', 'corner', 'fifth']);
for (const l of P.lamps) { const n = l.id.slice(9), deck = /^wharf/.test(n); put('lamp_post' + (deck ? '_deck' : '') + (WEST.has(n) ? '_b' : ''), l.at[0], l.at[1], Object.assign({ id: l.id }, deck ? { z: 3.4 } : {})); }

/* a line of washing: out from nine to six on a dry day, only the pegs otherwise; in winter it freezes and is left till it is wanted. A small line has no frozen wash of its own */
function wash(k, x, y) { const DRY = '!storm|fog'; put('gear_wash_' + k, x, y, { season: '!winter', wx: DRY, t: [[9, 18]] }); put('gear_wash_bare', x, y, { season: '!winter', wx: DRY, t: [[18, 9]] }); put('gear_wash_bare', x, y, { season: '!winter', wx: 'storm|fog' });
  if (k === 'c') put('gear_wash_bare', x, y, WINTER); else { put('gear_wash_frozen', x, y, { season: 'winter', wx: '!storm' }); put('gear_wash_bare', x, y, { season: 'winter', wx: 'storm' }); } }
/* a rail with a net on it while the boats fish; in winter the bare pole */
const rail = (c, x, y) => { put(c, x, y, OPEN); put('gear_rail_bare', x, y, WINTER); };

/* ---- the net store and the first crew: twine everywhere, one trap in a heap, the other spread to dry on the bare rock between the two stairs */
put('gear_trap_spread', -134, 147.7, Object.assign({}, OPEN, FLAT)); put('gear_net_big', -151.8, 127.8); rail('gear_net_rail_barked', -152.2, 129.5);
put('gear_killick_b', -142.4, 125.9); put('gear_floats_cork', -140.6, 125.6, OPEN); put('gear_handbarrow', -137.8, 125.7, OPEN);
put('gear_punt_over', -156.6, 118.8); put('gear_oars_sail', -151.4, 120.4, OPEN);
/* ---- the second crew: the biggest, and it shows */
rail('gear_net_rail', -119.2, 138.5); put('gear_net_tarred', -120.4, 137, OPEN); put('gear_pots', -118, 136.8); put('gear_grapnel', -121, 136); put('gear_trawl_tubs', -125.4, 135, OPEN);
/* ---- the salt store: barrels, full, empty and on the move */
put('gear_barrels', -112.1, 143.9); put('gear_barrel_lying', -112.8, 142.3); put('gear_puncheon', -120.9, 144.2); put('gear_barrow', -120.9, 142.2, OPEN); put('gear_sledge_barrels', -121, 142.2, WINTER);
/* ---- the third crew: tidy. Three killicks in a row, everything else indoors */
put('gear_killick_a', -97.6, 155.2); put('gear_killick_c', -96.7, 155.2); put('gear_killick_b', -95.8, 155.2); put('gear_oars_lying', -96.3, 153.5, OPEN);
/* ---- the twine loft: rails, corks, buoys with this week's paint */
rail('gear_net_rail_barked', -98.6, 163.2); put('gear_buoys_line', -98.4, 161.6); put('gear_floats_ball', -96.8, 160.4); put('gear_net_barked', -86.9, 162.2, OPEN);
/* ---- between the fourth stage and the long flake */
put('gear_longers', -58.2, 168.7); put('gear_handbarrow_fish', -61.4, 174.2, { season: 'summer|autumn', wx: '!storm', t: [[7, 9], [16, 18]] }); put('gear_handbarrow', -74.2, 167.6);
put('gear_punt_logs', -66.6, 173.3); put('gear_tar', -69.8, 172.8, OPEN);
/* ---- the boat store: what a boat needs, and an old punt that has found another use */
put('gear_punt_over', -27.6, 173.9); put('gear_oars_lying', -23, 174.1, OPEN); put('gear_grapnel', -31, 174.3); put('gear_killick_c', -20.4, 174.2);
put('gear_net_green', -18.8, 178.6, OPEN); rail('gear_net_rail', -17.6, 182.2);

/* ---- the west end. The saltbox: many children, a potato boat, a line that is never empty */
put('gear_boat_potatoes', -166.4, 139.6); wash('b', -163.6, 145.2); put('gear_berries', -163.4, 137.9, { season: 'autumn' });
/* the cream one with the green trim: flowers, and somewhere to sit and look at them */
put('gear_boat_flowers', -139, 140.4); put('gear_bench', -139.2, 138.9, OPEN); put('gear_bucket', -141.4, 140.2, OPEN);
/* the low plum one: wood in, mitts out */
put('gear_woodpile_m', -151.2, 147.6); put('gear_mitts_rail', -151.4, 145.6, FALL); put('gear_block', -149.3, 146.6);
/* the porch: sledges are made here, all year */
put('gear_sledge_long', -167.6, 159.7); put('gear_sledge', -167, 161, OPEN); put('gear_sledge_long_wood', -154.6, 163.2, WINTER); put('gear_longers', -154, 164.2);
/* the low red one: everybody's wood */
put('gear_woodpile_l', -152.6, 160); put('gear_sawhorse', -155.6, 160.4); put('gear_kindling', -156, 159.6);

/* ---- the middle. The mustard one: coal, and what is left of the wood */
put('gear_woodpile_s', -114.8, 155.9); put('gear_coal', -112.9, 155.6);
/* the twine shop: a new net, floats of glass */
put('gear_net_green', -109.4, 161.2, OPEN); put('gear_floats_ball', -109.4, 163);
/* the lean-to: hens */
put('gear_hen_house', -90.8, 175.6); put('gear_hen_run', -90.6, 173.7); put('gear_hens', -90.4, 174, { season: '!winter', wx: '!storm', t: [[6, 19]] }); 
/* the cooper's: his barrels stand on the rock below his own gallery */
put('gear_barrels', -84.4, 167.6); put('gear_tub', -81.6, 168); put('gear_barrel', -82.9, 167.2); put('gear_barrel_lying', -80.6, 167.1);
/* the plum porch: knitting and sheets */
wash('a', -87.6, 182.2); put('gear_mitts_rail', -90, 180.6, FALL);
/* the low mustard one: careful people. Coal in its box, sods cut in good time */
put('gear_coal', -57.4, 188.6); put('gear_sods', -67.6, 188.2, { season: 'autumn' }); put('gear_water_hoop', -57.4, 190.4);
/* the cream porch: a new baby */
wash('c', -34.6, 195.2); put('gear_woodpile_s', -46.6, 192.6); put('gear_sledge_wood', -47.2, 190.4, WINTER); put('gear_handbarrow', -47.2, 190.4, OPEN);
/* the red saltbox: always building something */
put('gear_woodpile_m', -19.6, 195.4); put('gear_sawhorse', -16.4, 195.6); put('gear_block', -17.6, 193.6); put('gear_boots', -21.2, 193); put('gear_ladder_lying', -19.8, 197.4);
/* the highest: berries, sods, and the longest haul for wood */
put('gear_woodpile_l', -93, 195); put('gear_berries', -91.2, 193.2, { season: 'autumn' }); put('gear_sledge_long', -92.6, 193, WINTER); put('gear_sods', -80, 196.8, { season: 'autumn' });

/* ---- the hall, the school, the church */
put('gear_ladder', -7.6, 194.28); put('gear_bench', 9.4, 195.6, OPEN); put('gear_coal', 9.4, 197.6); put('gear_woodpile_l', -11.6, 196.4, FALL);
put('gear_woodpile_m', -24.2, 210.2); put('gear_sledge', -22.4, 208.8, WINTER); put('gear_sledge_long', -20.6, 210.2, WINTER);
put('gear_ladder_lying', -14.8, 228.4); put('gear_sods', 12.4, 229.4, OPEN);
/* the well pond, morning and evening */
put('gear_water_hoop', -63.6, 226.4); put('gear_water_hoop', 15.2, 213.6, OPEN);

/* ---- the corner: two houses and a stage on their own. Behind the mustard house a small line and hens, before it nets on the rock */
put('gear_punt_logs', 8.6, 90.2); put('gear_net_big', 21, 99.6); rail('gear_net_rail', 17.2, 95.6); put('gear_killick_a', 6.4, 92.9); put('gear_floats_cork', 12.6, 89.6, OPEN); put('gear_handbarrow', 23.6, 102.7, OPEN);
wash('c', 7.6, 110); put('gear_hen_house', 22, 112); put('gear_hen_run', 24.4, 111.2); put('gear_longers', 14.2, 110.4);
/* the lean-to by the water: a small house, and wood enough */
put('gear_woodpile_m', .9, 96.3); put('gear_barrel_lying', 1, 95);

/* ---- the wind flakes, far out on the north side */
put('gear_handbarrow_fish', -107.4, 80, { season: 'summer|autumn', wx: '!storm', t: [[8, 16]] }); put('gear_handbarrow', -107.4, 80, { season: 'summer|autumn', wx: '!storm', t: [[16, 8]] }); put('gear_longers', -107.2, 82.8);
/* ---- the wharf's west end and the rock behind it */
put('gear_fish_boxes', 5.6, 174.2, { z: 3.4 }); put('gear_barrel', 4.7, 172.9, { z: 3.4 }); rail('gear_net_rail_barked', 6.4, 179.6); put('gear_puncheon', 9.4, 178.4); put('gear_grapnel', 4, 178);
module.exports = { list };
