'use strict';
/* a picture at dusk, for judging only: the game does its own light. A flat evening grade, then each lamp's pool in four flat steps.
   lamps: [{x, y (map metres, the ground under it), z (height), reach, colour}] */
const CE = Math.cos(40 * Math.PI / 180), COL = { warm: [255, 214, 150], red: [255, 96, 78], green: [96, 236, 150], white: [236, 240, 255], amber: [255, 180, 80] };
/* strict: only the lit-window paint itself shines, not an ochre that comes near it */
const LIT = new Set([0xb98a45, 0xd9a552, 0xeec273, 0xf6d68c, 0xfae4a8, 0xe8bd6c, 0xf4d489]);
module.exports = (im, x0, y1, lamps, o = {}) => { const { w, h, d } = im, S = 32, G = o.grade || [.46, .53, .70], light = new Float32Array(w * h * 3);
  for (const l of lamps) { const c = COL[l.colour] || COL.warm, R = l.reach * S, cx = (l.x - x0) * S, cy = (y1 - l.y) * S, y0 = Math.max(0, Math.floor(cy - R * .8)), y2 = Math.min(h - 1, Math.ceil(cy + R * .8)); for (let y = y0; y <= y2; y++) for (let x = Math.max(0, Math.floor(cx - R)); x <= Math.min(w - 1, Math.ceil(cx + R)); x++) { const q = Math.hypot((x - cx) / R, (y - cy) / (R * .8)); if (q >= 1) continue; const s = [.56, .42, .27, .12][Math.floor(q * 4)] * (l.k || 1), i = (y * w + x) * 3; for (let n = 0; n < 3; n++) light[i + n] = Math.max(light[i + n], s * c[n] / 255); }
  }
  for (let i = 0; i < w * h; i++) { const a = [d[i * 4], d[i * 4 + 1], d[i * 4 + 2]], glow = o.strict ? LIT.has(a[0] << 16 | a[1] << 8 | a[2]) : a[0] > 205 && a[1] > 158 && a[1] < 232 && a[2] < 172 && a[0] - a[2] > 74; for (let n = 0; n < 3; n++) d[i * 4 + n] = glow ? Math.min(255, a[n] * 1.05) : Math.min(255, a[n] * (G[n] + light[i * 3 + n])); }
  /* the lamp itself: a small flat body of light with one step round it */
  for (const l of lamps) if (l.z) { const cx = Math.round((l.x - x0) * S), cy = Math.round((y1 - l.y - l.z * CE) * S), c = COL[l.colour] || COL.warm; for (let y = -7; y <= 7; y++) for (let x = -7; x <= 7; x++) { const r = Math.hypot(x, y), X = cx + x, Y = cy + y; if (r > 7 || X < 0 || Y < 0 || X >= w || Y >= h) continue; const i = (Y * w + X) * 4, k = r < 2.3 ? 1 : r < 4.5 ? .5 : .2; for (let n = 0; n < 3; n++) d[i + n] = d[i + n] * (1 - k) + (r < 2.3 ? Math.min(255, c[n] + 30) : c[n]) * k; } }
  return im; };
