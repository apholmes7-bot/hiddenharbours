'use strict';
const list = [], B = (c, x, y, o) => list.push(Object.assign({ c, x, y }, o));
const DAY = { t: [[5, 21.4]], wx: '!storm' };
/* ---- the grain pier and the quay: gulls on the bollards and the water, pigeons on the gallery's ridge and the shed's */
B('b_ep_post_gull', 117.2, -79, Object.assign({ q: { lift: .7 } }, DAY)); B('b_ep_gull_walk', 112.4, -83.4, DAY); B('b_ep_gull_float', 131, -52, DAY); B('b_ep_gull_float_w', 134.4, -54.6, DAY); B('b_ep_flock_float', 151, -66, DAY); B('b_ep_gull_fly_e', 142, -58, Object.assign({ q: { lift: 9, shadow: false } }, DAY)); B('b_ep_gull_glide_w', 128, 8, Object.assign({ q: { lift: 14, shadow: false } }, DAY)); B('b_ep_gull_fly_nw', 158, 14, Object.assign({ q: { lift: 10, shadow: false } }, DAY)); B('b_ep_eider_pair', 127, 18, DAY); B('b_ep_corm_float', 150, 20, DAY);
B('pigeon_flock_b', 104, -44, Object.assign({ q: { lift: 5, shadow: false } }, DAY));
/* ---- where the fish comes ashore they know the hour better than the clock does */
const FISH = { t: [[12.6, 16]], wx: '!storm', day_of: 'work' }, up = (z, o = DAY) => Object.assign({ q: { lift: z, shadow: false } }, o); for (const [c, x, y] of [['b_ep_gull_peck', 128, -152.6], ['b_ep_gull_call', 131.4, -154], ['b_ep_gull_walk', 140, -152], ['b_ep_flock_ground', 160, -155], ['b_ep_flock_float', 142, -170]]) B(c, x, y, FISH); B('b_ep_flock_fly', 148, -168, up(8, FISH)); B('b_ep_gull_dive', 156, -172, up(6, FISH));
/* ---- the rest of the harbour, the pond and the park */
B('b_ep_gull_sleep', 262, -11, DAY); B('b_ep_gull_preen', 288.6, 51.2, DAY); B('b_ep_corm_dry_s', 300.4, 141, DAY); B('b_ep_corm_dry_se', 545.4, -68, DAY); B('b_ep_heron', 262.4, 188, Object.assign({}, DAY, { season: '!winter' })); B('b_ep_eider_pair', 384, -148, DAY); B('b_ep_gull_float', 318, -27, { t: [[5, 21.4]], wx: '!storm', part: 'rush' }); B('b_ep_gull_float_w', 308, -20.4, { t: [[5, 21.4]], wx: '!storm', part: 'rush' }); B('b_ep_gull_glide_e', 300, 24, up(12)); B('b_ep_gull_fly_sw', 330, 100, up(9)); B('b_ep_black_e', 498, -160.4, DAY); B('b_ep_flock_rest', 420, -120, DAY);
/* ---- crows walk the yard as if they were paid for it */
B('b_ep_crow', -150.6, 33.8, DAY); B('b_ep_crow_peck', -148.8, 33.6, DAY); B('b_ep_crow', -340, 26, DAY); B('b_ep_crow_peck', 12, 150, DAY); B('b_ep_crow', -262, -216, DAY);
module.exports = { list };
