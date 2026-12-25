'use strict';
/* The church on the stone point: grey field stone with squared corners, a steep tin roof that turns up at the eaves, a tower that stands half out of its front, an open belfry with two bells in it, and the one tall
   silver spire that a skipper steers for. An iron cross and a gilt cock at the tip, as on every river church. Forty-two metres from the step to the cock. */
const A = require('../lib/painter.cjs'), H = require('../lib/town.cjs'), { F, G, K, P, S, c, rng, PX, GY, UZ } = A, R0 = Math.round;
const nave = (Q, w, h) => { Q.rect(0, 0, w, h, 'mid'); Q.rect(0, 0, w, h * .3, 'lit'); for (let x = 5; x < w; x += 9) Q.rect(x, h * .55, 5, h * .45, 'wood'); Q.rect(w * .5 - 1, h * .3, 2, h * .5, 'lit'); };
function draw() { const L = H.sheet('church', 540, 1170, { py: 1125 }), d = L.day, TIN = { kind: 'canadienne', course: 10, sheet: 19, ramp: 'tinold', step: 3 };
  const g = H.bellNS(L, { half: 6.5, depth: 20, eave: 7.4, ridge: 14.6, over: .9, flare: .9, m: TIN, key: 'nave' });
  /* the stove's chimney far back, and the small roof lights that let the heat out in July */
  H.chimney(L, { x: 3.4, n: 16.5, w: 1.1, zr: 11.2, z1: 14, smoke: true });
  H.wallNS(L, g, (l, x, y, w, h) => H.rubble(l, x, y, w, h, { key: 'churchfront', step: 4 })); H.barge(L, g, 'white', 4, 5);
  const foot = L.at(0)[1], m0 = L.at(0)[0];
  /* the two wings: a tall window with a round head, a small side door under it on the east */
  for (const s of [-1, 1]) { const X = L.at(s * 4.4)[0]; H.arched(L, X - 17, foot - 160, 34, 92, { scene: nave, rows: 5 }); H.door(L, X - 15, foot, 30, 52, 'char', 4, { kind: 'panel', stone: ['stone', 6] }); H.steps(L, X - 21, foot + 7, 42, 1);
    L.front(-.12); { const a = s < 0 ? g.wl : m0 + 72, e = s < 0 ? m0 - 72 : g.wr; d.rect(a, foot - 178, e - a, 4, c('stone', 6)); d.rect(a, foot - 174, e - a, 1, c('stone', 3)); L.snow.rect(a, foot - 179, e - a, 2, c('snow', 5)); } L.front(0); }
  /* the tower */
  const tw = 2.35, tn = -.7, zt = 14.2; L.front(tn); const a = L.at(-tw, tn, zt), b = L.at(tw, tn, 0), X = a[0], W = b[0] - a[0], ty = a[1], tf = b[1]; d.shadeRect(X + W, L.at(0, 0, 11)[1], 4, foot - L.at(0, 0, 11)[1], -2);
  H.rubble(L, X, ty, W, tf - ty, { key: 'churchtower', step: 5 }); for (const z of [5.3, 9.7]) { const y = L.at(0, tn, z)[1]; d.rect(X - 3, y - 5, W + 6, 5, c('stone', 7)); d.rect(X - 3, y - 1, W + 6, 1, c('stone', 4)); d.shadeRect(X, y, W, 3, -1); L.snow.rect(X - 3, y - 7, W + 6, 3, c('snow', 5)); }
  /* the great door: two leaves under a round head */
  const m = L.at(0)[0], dw = 62, dh = 88; H.arched(L, m - dw / 2, tf - dh - 22, dw, dh + 22, { rows: 1, cols: 1, scene: (Q, w, h) => Q.rect(0, 0, w, h, 'lit'), band: 8, sill: false, flatten: .8 }); d.rect(m - dw / 2, tf - dh + 2, dw, 4, c('white', 5)); d.rect(m - dw / 2, tf - dh + 6, dw, dh - 6, c('oxide', 3));
  for (const s of [0, 1]) { const x = m - dw / 2 + s * 31; d.rect(x + (s ? 0 : 30), tf - dh + 6, 1, dh - 6, c('oxide', 0)); for (const [q, e] of [[12, 20], [36, 20], [60, 20]]) { d.frame(x + 5, tf - dh + q, 21, e, c('oxide', 2)); d.rect(x + 5, tf - dh + q + e - 1, 21, 1, c('oxide', 4)); } d.rect(x + (s ? 4 : 25), tf - 42, 2, 5, c('yell', 4)); } d.shadeRect(m - dw / 2, tf - dh + 6, dw, 3, -1); for (const s of [-1, 0, 1]) d.line(m, tf - dh + 2, m + s * 20, tf - dh - 20 + Math.abs(s) * 5, c('white', 5), 2); L.doors.push({ x: m - dw / 2, w: dw, foot: tf });
  /* a round window with six petals, and the louvres of the ringing room */
  const ry = L.at(0, tn, 7.5)[1]; d.ell(m, ry, 27, 27, c('stone', 7)); for (let k = 0; k < 12; k++) { const q = k * Math.PI / 6; d.line(m + Math.cos(q) * 20, ry + Math.sin(q) * 20, m + Math.cos(q) * 27, ry + Math.sin(q) * 27, c('stone', 4)); } L.clip(L.mask(t => t.ell(m, ry, 20, 20, 1))); G.pane(L, m - 20, ry - 20, 40, 40, { key: 'rose', scene: (Q, w, h) => { Q.rect(0, 0, w, h, 'mid'); for (let k = 0; k < 6; k++) { const q = k * Math.PI / 3 + .5; Q.ell(w / 2 + Math.cos(q) * 12, h / 2 + Math.sin(q) * 12, 6, 6, ['blue', 'lit', 'red'][k % 3]); } Q.ell(w / 2, h / 2, 5, 5, 'yell'); } }); for (let k = 0; k < 6; k++) { const q = k * Math.PI / 3; d.line(m, ry, m + Math.cos(q) * 20, ry + Math.sin(q) * 20, c('white', 5), 2); } L.clip(null);
  H.arched(L, m - 15, L.at(0, tn, 13)[1], 30, 56, { louvre: ['cedar', 5] });
  H.steps(L, m - 58, tf + 22, 116, 3); for (const s of [-1, 1]) H.lantern(L, m + s * 52, tf - 78, { east: s > 0, id: 'church_door_' + (s < 0 ? 'w' : 'e') });
  /* the skirt, the belfry, its little roof and the spire, all round one middle */
  const n = tn + tw; H.octa(L, { n, r0: tw + .55, z0: zt - .1, r1: tw - .15, z1: zt + .75, course: 8, tones: [7, 6, 5, 4, 3] }); L.front(tn - .5); { const p = L.at(-tw - .22, tn - .55, zt - .12), w = (tw + .22) * 64; d.rect(p[0] + w * .27, p[1], w * .46, 4, c('white', 4)); }
  H.octa(L, { n, r0: tw - .15, z0: zt + .75, r1: tw - .6, z1: zt + 1.35, course: 8, tones: [7, 6, 5, 4, 3] });
  const z0 = zt + 1.35, z1 = z0 + 3.9, r = 1.72, bf = H.octa(L, { n, r0: r, z0, r1: r, z1, ramp: 'white', tones: [5, 5, 5, 3, 2], snow: false });
  /* the openings: the south one shows the bells, the two beside it stand aslant */
  L.front(n - r); const oy0 = L.at(0, n - r, z1 - .55)[1], oy1 = L.at(0, n - r, z0 + .75)[1], ox = bf.b[2][0] + 5, ow = bf.b[3][0] - bf.b[2][0] - 10; const hole = (x, w, sh) => { d.ell(x + w / 2, oy0 + sh + w * .42, w / 2, w * .42, c('ink', 2)); d.rect(x, oy0 + sh + R0(w * .42), w, oy1 - oy0 - R0(w * .42), c('ink', 2)); };
  hole(ox, ow, 0); { const by = oy0 + 34; d.rect(ox, by - 14, ow, 3, c('wood', 3)); for (const [q, e] of [[ow * .3, 9], [ow * .72, 7]]) { const x = ox + q; d.poly([[x - e * .5, by - 9], [x + e * .5, by - 9], [x + e * .7, by + 6], [x + e, by + 11], [x - e, by + 11], [x - e * .7, by + 6]], c('copper', 3)); d.rect(x - e * .4, by - 8, 2, 14, c('copper', 4)); d.rect(x - 1, by + 11, 2, 3, c('ink', 1)); } }
  for (const s of [0, 1]) { const p = s ? bf.b[3] : bf.b[1], q = s ? bf.b[4] : bf.b[2], w = q[0] - p[0]; hole(p[0] + w * .28, w * .46, s ? -6 : -6); } for (const [y, t] of [[oy1 + 5, 0], [oy1 + 8, -2]]) d.rect(ox - 4, y, ow + 8, t ? 1 : 3, c('white', 5 + t));
  for (let i = ox + 2; i < ox + ow; i += 6) d.rect(i, oy1 - 13, 2, 13, c('white', 4)); d.rect(ox, oy1 - 15, ow, 2, c('white', 5));
  /* the upper leading lamp: a white lantern hung in the south opening, under the bells, seen from the bend over the board on the point */
  { const x = R0(ox + ow / 2) - 4, y = R0(oy1) - 27; d.rect(x + 3, y - 5, 2, 5, c('ink', 3)); d.rect(x - 1, y, 10, 2, c('white', 6)); d.rect(x, y + 2, 8, 10, c('glass', 6)); d.rect(x + 3, y + 3, 2, 8, c('white', 6)); d.rect(x - 1, y + 12, 10, 2, c('white', 3)); L.night.rect(x, y + 2, 8, 10, c('cream', 5)); L.night.rect(x + 2, y + 3, 4, 8, c('white', 6)); L.lamp('lead_high', [x + 4, y + 7], { type: 'lamp', heightM: z0 + 1.7, reach: 9, power: .9, colour: '#fff3d0', what: 'the upper leading lamp, over the board on the point' }); }
  H.octa(L, { n, r0: r + .55, z0: z1 - .05, r1: r - .35, z1: z1 + .8, course: 7, tones: [7, 6, 5, 4, 3] }); H.octa(L, { n, r0: r - .35, z0: z1 + .8, r1: 1.04, z1: z1 + 1.7, course: 7, tones: [7, 6, 5, 4, 3] });
  const zs = z1 + 1.7; H.octa(L, { n, r0: 1.04, z0: zs, r1: .07, z1: 40.4, course: 9, tones: [7, 7, 6, 4, 2] });
  /* the ball, the cross and the cock */
  L.front(n); const [tx, tyy] = L.at(0, n, 40.4); d.ell(tx, tyy - 1, 4, 4, c('yell', 4)); d.ell(tx - 1, tyy - 2, 2, 2, c('yell', 6 > 5 ? 5 : 6)); d.rect(tx - 1, tyy - 42, 3, 38, c('ink', 3)); d.rect(tx - 9, tyy - 27, 19, 3, c('ink', 3)); for (const [x, y] of [[-10, -28], [9, -28]]) d.rect(tx + x, tyy + y, 3, 5, c('ink', 3)); d.poly([[tx - 8, tyy - 50], [tx - 3, tyy - 46], [tx + 4, tyy - 47], [tx + 9, tyy - 53], [tx + 9, tyy - 44], [tx + 3, tyy - 41], [tx - 3, tyy - 41], [tx - 6, tyy - 46]], c('yell', 4)); d.rect(tx - 8, tyy - 53, 3, 4, c('yell', 3));
  return H.done(L, { bell: [m, R0((oy0 + oy1) / 2)] }); }
module.exports = { name: 'church', draw };
