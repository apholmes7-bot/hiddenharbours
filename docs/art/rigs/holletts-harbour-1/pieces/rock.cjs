'use strict';
/* rock.cjs: the black rock as pieces, for whoever builds the walls out of parts. The pictures here hang the same faces from the lips of ground/cliffs.json in one length; these are cut from the same stone, so
   either way gives the same wall.

   Strips are 8 m long and repeat with themselves and with each other along a lip. The pivot is the middle of the FOOT; the lip stands `metres` high over it.
     rock_s_N      faces the player, N metres high, a thin turf at the lip                       rock_se_N, rock_sw_N   the same where the lip runs aslant: the light changes with it
     rock_sea_N    stands in the sea: N metres over the lowest water, wet and weeded to the high-water line       rock_shelf_N   a low step in bare rock, no turf
     rock_corner_w, _e   where a wall stops at full height against the water; its edge is broken in blocks          rock_out_w, _e   where a drop runs out into level ground
   and what breaks a long wall: buttresses, a gully, falls of rock.
   normal: the wall's own direction, each block tilted by the light it has. height: metres over the foot. */
const F = require('../lib/faces.cjs'), PX = 32, GY = 20.57, UZ = 24.51, clamp = (v, a, b) => v < a ? a : v > b ? b : v, SN = new Set(['176,192,206', '205,216,225', '226,233,238', '239,243,245']);
const DIR = { S: [0, -1], SE: [.54, -.84], SW: [-.54, -.84] };
/* tones, dark to light, turned into how far a block leans up and to the left */
const lean = (r, g, b) => clamp((.3 * r + .59 * g + .11 * b - 58) / 34, -1.6, 1.6);
function ready(name, c, px, py, dir, facts) { const { w, h } = c, day = Buffer.from(c.day), normal = Buffer.alloc(w * h * 4), height = Buffer.alloc(w * h * 4), snow = Buffer.alloc(w * h * 4); let any = false; const [de, dn] = DIR[dir] || DIR.S;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4; if (!day[i + 3]) { normal[i] = normal[i + 1] = 128; normal[i + 2] = 255; continue; } day[i + 3] = 255;
    const t = lean(day[i], day[i + 1], day[i + 2]), v = [de - .2 * t, dn, .24 * t], l = Math.hypot(...v), [e, n, u] = v.map(q => q / l), s = GY / PX, k = UZ / PX; normal[i] = Math.round((e * .5 + .5) * 255); normal[i + 1] = Math.round(((n * s + u * k) * .5 + .5) * 255); normal[i + 2] = Math.round(((-n * k + u * s) * .5 + .5) * 255); normal[i + 3] = 255;
    const z = Math.round((Math.max(0, (py - y - .5) / UZ) + 10) * 1000); height[i] = z >> 8; height[i + 1] = z & 255; height[i + 3] = 255;
    if (c.winter && SN.has([c.winter[i], c.winter[i + 1], c.winter[i + 2]].join())) { snow[i] = c.winter[i]; snow[i + 1] = c.winter[i + 1]; snow[i + 2] = c.winter[i + 2]; snow[i + 3] = 255; any = true; } }
  return { ready: Object.assign({ name, w, h, px, py, day, snow: any ? snow : null, night: null, sign: null, fest: null, festNight: null, normal, height, floor: null, lamps: [], strings: [], doors: [] }, facts) }; }
const list = [], add = (name, what, make) => list.push({ name, draw: () => make(name, what) });
const strip = (name, what, dir, L, H, o = {}) => add(name, what, (n) => { const c = F.face('dark', dir, L, H, Object.assign({ lip: 'TurfLip_Edge', seed: 7 + n.length * 13 + Math.round(H * 3) }, o)), mid = c.w >> 1, foot = c.py + c.lipY[mid] + c.wallH[mid]; return ready(n, c, mid, Math.min(c.h - 1, foot), dir, { what, metres: [L, 0, H], pivot: 'the middle of the foot', repeats: o.ends ? undefined : L }); });
for (const h of [2, 3, 4.5, 6, 9, 12]) strip('rock_s_' + String(h).replace('.', '_'), `a face to the south, ${h} m, thin turf along the lip`, 'S', 8, h);
for (const d of ['SE', 'SW']) for (const h of [3, 6, 12]) strip(`rock_${d.toLowerCase()}_${h}`, `the same where the lip runs aslant and the wall looks ${d === 'SE' ? 'south-east' : 'south-west'}, ${h} m`, d, 8, h);
for (const h of [5, 9, 14]) strip('rock_sea_' + h, `a face that stands in the sea: ${h} m over the lowest water, weed between the tides`, 'S', 8, h, { tide: 4.4, weed: true, lip: h > 5 ? 'TurfLip_Edge' : false });
for (const h of [1.4, 2.3]) strip('rock_shelf_' + (h < 2 ? 'low' : 'high'), `a step in the bare rock, ${h} m, no turf`, 'S', 8, h, { lip: false });
strip('rock_corner_w', 'the west end of a wall that stops at the water: full height, its edge broken in blocks', 'S', 4, 9, { ends: [2, 0] }); strip('rock_corner_e', 'the same at the east end', 'S', 4, 9, { ends: [0, 2], X0: 150 });
strip('rock_out_w', 'the west end of a drop that runs out into level ground', 'S', 6, 3, { ends: [1, 0], run: .95 }); strip('rock_out_e', 'the same at the east end', 'S', 6, 3, { ends: [0, 1], run: .95, X0: 150 });
const part = (name, what, form, m, o) => add(name, what, (n) => { const c = F.piece(form, Object.assign({ skin: 'dark' }, o)); return ready(n, c, c.px, c.py, 'S', { what, metres: m, pivot: 'on the ground before the wall', lies: undefined }); });
part('rock_buttress_3', 'a buttress for a wall of 3 m', 'Buttress3', [2.4, 1, 3]); part('rock_buttress_6', 'a buttress for a wall of 6 m', 'Buttress6', [3, 1.2, 6]); part('rock_buttress_9', 'a buttress for a wall of 9 m', 'Buttress9', [3.6, 1.6, 9]);
part('rock_gully_6', 'a gully in a wall of 6 m', 'Gully6', [2.6, 1, 6]); part('rock_fall_2', 'a small fall of rock', 'Rockfall2', [2, 1, .8]); part('rock_fall_4', 'a fall of rock', 'Rockfall4', [4, 1.4, 1.2]); part('rock_fall_6', 'a long fall of rock', 'Rockfall6', [6, 1.6, 1.4]);
module.exports = { list };
