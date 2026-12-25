'use strict';
/* What stands on the wharf and before the shop. The back row (y 174) is an ordinary day's: it changes with the season, salt and empty barrels in, fish and herring out, coal before the ice.
   The front row (y 173) is the packet's day: it is there for a day, and by the evening of the next one half the houses have been to fetch it.
   Kept clear: the way along the middle of the wharf, the line from the hoist to the shop's step (x 22.4 to 25.6), the lamps, and whoever has a place in P.stands. */
const Z = 3.4, list = [], put = (c, x, y, o) => list.push(Object.assign({ c, x, y, z: Z }, o));

/* ---- the old hands' bench, against the rock west of the shop */
put('shop_bench', 12.8, 178.92);

/* ---- the back row, before the shop */
put('goods_empties', 13, 174, { season: 'spring|summer' }); put('goods_herring_barrels', 13, 174, { season: 'autumn' });
put('goods_coal_bin', 20.3, 174, { season: 'autumn|winter' }); put('goods_salt_sacks', 20.4, 174, { season: 'spring|summer' });
put('goods_mitts', 15.4, 174.1, { season: 'winter|spring' }); put('goods_berries', 15.4, 174, { season: 'autumn' }); put('goods_boot_boxes', 15.4, 174, { season: 'summer' });
put('goods_fish_bundles', 27.6, 174, { season: 'summer|autumn' }); put('goods_empties', 27.6, 174, { season: 'winter' });
put('goods_crates', 31.4, 174, { when: '!packet' }); put('goods_rope', 34.6, 174);

/* ---- the back row, before the store */
put('goods_lumber', 50.2, 174, { season: '!winter' }); put('goods_coal_sacks', 49.6, 174, { season: 'winter' });
put('goods_flour_barrels', 55, 174); put('goods_herring_barrels', 60.8, 174, { season: 'autumn' }); put('goods_empties', 60.8, 174, { season: '!autumn' });
put('goods_salt_sacks', 63.3, 174, { season: 'spring' }); put('goods_empty_barrel', 63.2, 174, { season: 'summer|autumn' }); put('goods_fish_loose', 68, 174, { season: 'summer|autumn' }); put('goods_kerosene', 68, 174, { season: 'winter' });

/* ---- the packet's day: what the hoist has put down */
const day = { when: 'packet' }, pk = (c, x, y, o) => put(c, x, y, Object.assign({}, day, o));
pk('goods_glass', 11.9, 172.95); pk('goods_stove', 16.3, 172.95); pk('goods_parcels', 20.6, 172.85); pk('goods_packet_heap', 30.7, 172.95); pk('goods_mail', 35.8, 173.05);
pk('goods_apple_barrels', 48.9, 172.95, { season: 'autumn' }); pk('goods_flour_pair', 49, 172.95, { season: '!autumn' }); pk('goods_flour_sacks', 54.6, 172.9); pk('goods_flour_barrels', 57, 172.95); pk('goods_kerosene', 59.6, 172.9); pk('goods_lumber', 63, 172.85); pk('goods_coal_sacks', 67.4, 172.9);
module.exports = { list };
