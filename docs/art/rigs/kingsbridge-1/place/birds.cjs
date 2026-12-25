'use strict';
const list = [], B = (c, x, y, o) => list.push(Object.assign({ c, x, y }, o));
const DAY = { t: [[5, 21.4]], wx: '!storm' };
/* ---- the grain pier and the quay: gulls on the bollards and the water, pigeons on the gallery's ridge and the shed's */
B('b_ep_post_gull', 117.2, -79, Object.assign({ q: { lift: .7 } }, DAY)); B('b_ep_gull_walk', 112.4, -83.4, DAY); B('b_ep_gull_float', 131, -52, DAY); B('b_ep_gull_float_w', 134.4, -54.6, DAY); B('b_ep_flock_float', 151, -66, DAY); B('b_ep_gull_fly_e', 142, -58, Object.assign({ q: { lift: 9, shadow: false } }, DAY)); B('b_ep_gull_glide_w', 128, 8, Object.assign({ q: { lift: 14, shadow: false } }, DAY)); B('b_ep_gull_fly_nw', 158, 14, Object.assign({ q: { lift: 10, shadow: false } }, DAY)); B('b_ep_eider_pair', 127, 18, DAY); B('b_ep_corm_float', 150, 20, DAY);
B('pigeon_flock_b', 104, -44, Object.assign({ q: { lift: 5, shadow: false } }, DAY));
module.exports = { list };
