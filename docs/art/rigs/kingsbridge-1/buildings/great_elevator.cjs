'use strict';
/* The great elevator: seven bays of round bins poured in pale concrete, thirty-three metres to their lid, a long iron house on top of them where the belts run, and at the east end the workhouse, forty-eight metres,
   where the grain is lifted, weighed and sent out to the pier. It is the first thing of Kingsbridge anybody sees from the sea, before there is any land. 80 x 18 m. */
const S = require('../lib/solid.cjs'), B = require('../lib/kb.cjs'), { A } = S, { F, G, T, P, c, PX, GY, UZ } = A, U = (n) => [n[0], n[1]];
const TOP = 33, R = 4.05, N0 = 5, BINS = 7, X0 = -40, W = 8.4, WX = 19, WE = 40;
/* how deep and how high a house is: its lot in ground/places.cjs */
const LOTS = require('../ground/places.cjs').lots, size = (id) => { const l = LOTS.find(q => q.id === 'lot.kbr_' + id); return [l.size[1], l.h]; };
const roof = (m, x0, x1, n0, n1, z, key) => m.quad([[x0, n0, z], [x1, n0, z], [x1, n1, z], [x0, n1, z]], ['asph', 4], { tone: 0, tex: B.tRoof(key) });
/* a round bin, tone by tone from the lit side to the far one */
function bin(m, x, n, z0, z1, key, back) { const K = 20, tex = B.tPour(key, { top: z1, foot: z0, run: 10, lift: 2.75 }); for (let i = 0; i < K; i++) { const a = i / K * Math.PI * 2, b = (i + 1) / K * Math.PI * 2, mid = (a + b) / 2, l = -Math.cos(mid) * .8 - Math.sin(mid) * .6, t = l > .86 ? 1 : l > .3 ? 0 : l > -.22 ? -1 : l > -.66 ? -2 : -3; m.face([[x + Math.cos(a) * R, n + Math.sin(a) * R, z0], [x + Math.cos(b) * R, n + Math.sin(b) * R, z0], [x + Math.cos(b) * R, n + Math.sin(b) * R, z1], [x + Math.cos(a) * R, n + Math.sin(a) * R, z1]], ['pale', 4], { tone: t - (back ? 1 : 0), tex }); } }
function draw() { const m = S.mesh(), pour = (k, o) => B.tPour('ge' + k, o), roofs = [];
  /* the work floor under the bins */
  m.box([X0 + 29.5, 9, 0], [59, 18, 5.4], ['pale', 4], { tex: pour('plinth', { top: 5.4, run: 2 }) });
  for (let i = 0; i < BINS; i++) { const x = X0 + W / 2 + i * W; bin(m, x, N0, 5.4, TOP, 'bin' + i); bin(m, x, 13.4, 24, TOP, 'binb' + i, 1); }
  /* what is behind between the bins: the walls that tie them, in the dark of the groove */
  m.quad([[X0 + 2, N0 + 1.2, 5.4], [WX, N0 + 1.2, 5.4], [WX, N0 + 1.2, TOP], [X0 + 2, N0 + 1.2, TOP]], ['pale', 1]);
  /* the lid and the belt house */
  m.box([X0 + 29.5, 9.1, TOP], [59.8, 17.6, .7], ['pale', 5], { open: true, tex: pour('lid', { mend: false, run: .3, top: TOP + .7 }) }); roof(m, X0 - .4, WX, .3, 17.9, TOP + .7, 'lid');
  const h0 = TOP + .7, bx0 = X0 + 1.6; m.prism([[0, h0], [9, h0], [9, h0 + 3.9], [4.5, h0 + 5.5], [0, h0 + 3.9]].map(p => p), 0, 1, ['iron', 4]); m.f.length -= 7;
  const nS = 4.4, nN = 13.6, nM = 9; m.quad([[bx0, nS, h0], [WX, nS, h0], [WX, nS, h0 + 3.9], [bx0, nS, h0 + 3.9]], ['iron', 4], { tex: B.tIron('belt', { course: 2, old: .08 }) });
  m.quad([[bx0 - .4, nS - .4, h0 + 3.75], [WX, nS - .4, h0 + 3.75], [WX, nM, h0 + 5.6], [bx0 - .4, nM, h0 + 5.6]], ['iron', 4], { tex: B.tIron('beltroof', { old: .06, course: 3 }) });
  m.quad([[bx0 - .4, nM, h0 + 5.6], [WX, nM, h0 + 5.6], [WX, nN + .4, h0 + 3.75], [bx0 - .4, nN + .4, h0 + 3.75]], ['iron', 3], { tex: B.tIron('beltroof2', { old: .06, course: 3 }) });
  for (let i = 0; i < 7; i++) { const x = X0 + W / 2 + i * W; m.cyl([x, nM - .4, h0 + 5], .32, 1.2, ['iron', 3], { n: 10 }); m.cyl([x, nM - .4, h0 + 6.2], .6, .4, ['iron', 4], { n: 10, r2: .12 }); }
  /* the workhouse: a tall block, its strips, a set-back house on top for the heads of the legs */
  const zw = 41.5, w = WE - WX, cx = (WX + WE) / 2; m.box([cx, 9, 0], [w, 18, zw], ['pale', 4], { open: true, tex: pour('work', { top: zw, run: 12, lift: 2.75 }) }); roof(m, WX, WE, 0, 18, zw, 'work');
  for (let i = 0; i <= 4; i++) { const x = WX + .55 + i * (w - 1.1) / 4; m.box([x, -.18, 0], [1.1, .5, zw + .55], ['pale', 5], { tex: pour('strip' + i, { top: zw, run: 6, lift: 2.75, mend: false }) }); }
  m.box([cx, -.05, zw], [w + .5, .5, 1.05], ['pale', 5], { top: ['pale', 5], tex: pour('par', { top: zw + 1, run: .4, mend: false }) }); m.box([WX + .1, 9, zw], [.4, 18, 1.05], ['pale', 5]); m.box([WE - .1, 9, zw], [.4, 18, 1.05], ['pale', 5]);
  m.box([cx + .4, 10, zw], [14.6, 11, 5.6], ['pale', 4], { open: true, tex: pour('head', { top: zw + 5.6, run: 4, lift: 1.9 }) }); m.box([cx + .4, 10, zw + 5.6], [15.2, 11.6, .55], ['pale', 5], { open: true }); roof(m, cx - 7.2, cx + 8, 4.2, 15.8, zw + 6.15, 'headlid'); m.box([cx + .4, 4.4, zw + 6.15], [15.2, .4, .35], ['pale', 5]);
  /* the ladder's cage on the west wall is behind; the stair's own little house, the lamp's mast */
  m.box([cx - 4.6, 9, zw + 6.15], [2.6, 3.4, 2.3], ['iron', 4], { tex: B.tIron('stair') }); m.rod([cx + 2.5, 8, zw + 6.1], [cx + 2.5, 8, zw + 11.2], .07, ['steel', 3]); m.box([cx + 2.5, 8, zw + 9.4], [.7, .7, .9], ['steel', 3]);
  const L = S.draw('great_elevator', m, { pad: 10, snow: true }), d = L.day, at = (x, n, z) => L.at(x, n, z);
  /* ---- by hand on the front */
  const lip = (x0, x1, n, z, t) => { L.front(n); const a = at(x0, n, z), b = at(x1, n, z); d.shadeRect(a[0], a[1], b[0] - a[0], t, -1); };
  /* under the lid the bins stand in its shade; a gutter-black line of old rain where it drips */
  for (let i = 0; i < BINS; i++) { const x = X0 + W / 2 + i * W; for (let u = -R; u < R; u += 1 / 32) { const n = N0 - Math.sqrt(Math.max(0, R * R - u * u)), p = at(x + u, n, TOP - .02), y0 = at(0, .3, TOP)[1]; L.day.on = L.add([0, -1, 0], [0, n, 0]); const len = Math.max(3, Math.round((p[1] - y0) * .5 + 5)); for (let k = 0; k < len; k++) { const y = p[1] - 1 + k; if (y > y0 && d.d[y * L.w + p[0]]) d.shadeAt(p[0], y, -1); } } }
  /* the belt house: a long row of windows, every third one open */
  L.front(nS); for (let i = 0; i < 18; i++) { const x = bx0 + 1.4 + i * 3.14, p = at(x, nS, h0 + 3.1); if (x > WX - 1.6) break; B.grid(L, p[0], p[1], 44, 34, 3, 3, { key: 'bw' + i, much: i % 3 ? .3 : .95 }); }
  /* plinth: doors for the sweepers, a row of low windows; most of it stands behind the track shed */
  L.front(0); const foot = at(0, 0, 0)[1]; for (let i = 0; i < 9; i++) { const x = X0 + 2 + i * 6.5, p = at(x, 0, 4.2); if (x > WX - 4) break; if (i === 0) { T.roller(L, p[0], foot - 88, 92, 88, 'steel', 4, { used: 1 }); L.doors.push({ x: p[0], w: 92, foot }); B.lamp(L, p[0] + 46, foot - 104, { id: 'elevator_west' }); } else B.grid(L, p[0] + 10, p[1], 78, 46, 5, 3, { key: 'pl' + i, much: .5 }); }
  /* a ladder up the first groove, in its hoops, and the pipe that brings water to the roof */
  { const x = X0 + W, n = N0 + .6; L.front(n); const a = at(x - .22, n, TOP), b = at(x + .22, n, 5.6); d.rect(a[0], a[1], 2, b[1] - a[1], c('steel', 2)); d.rect(b[0], a[1], 2, b[1] - a[1], c('steel', 1)); for (let y = a[1] + 5; y < b[1]; y += 8) d.rect(a[0], y, b[0] - a[0] + 2, 1, c('steel', 3)); for (let y = a[1] + 20; y < b[1] - 60; y += 44) { d.rect(a[0] - 5, y, b[0] - a[0] + 12, 2, c('steel', 4)); d.rect(a[0] - 5, y, 1, 14, c('steel', 3)); d.rect(b[0] + 6, y, 1, 14, c('steel', 2)); } }
  { const x = X0 + 5 * W, n = N0 + .5; L.front(n); const a = at(x, n, TOP), b = at(x, n, 5.5); d.rect(a[0] - 3, a[1], 4, b[1] - a[1], c('ironold', 4)); d.rect(a[0] + 1, a[1], 2, b[1] - a[1], c('ironold', 2)); for (let y = a[1] + 30; y < b[1]; y += 74) d.rect(a[0] - 5, y, 10, 4, c('steel', 3)); }
  /* the workhouse's windows: few and tall on the lifting floors, wide above where the weighing is done */
  const bay = (i) => WX + 1.1 + i * (w - 1.1) / 4, bw = (w - 1.1) / 4 - 1.1; for (let i = 0; i < 4; i++) for (const [z, h, lit] of [[37.6, 2.6, .9], [32.2, 1.7, .2], [26.8, 1.7, .55], [21.4, 1.7, .1], [16, 1.7, .5], [10.6, 1.7, .3]]) { if (i === 2 && z < 30 && z > 12) continue; const p = at(bay(i) + bw / 2, 0, z + h), ww = z > 36 ? 108 : 52; L.front(0); B.grid(L, p[0] - ww / 2, p[1], ww, R0(h * UZ), z > 36 ? 8 : 4, z > 36 ? 5 : 3, { key: 'wh' + i + z, much: lit }); }
  /* the third bay: the great clock-like dial of the scale? no: the iron leg casing that was put outside when the trade grew, with its hatches */
  { const x = bay(2) + .5, a = at(x, 0, 31), b = at(x + bw - 1, 0, 0); L.front(-.25); B.iron(L, a[0], a[1], b[0] - a[0], b[1] - a[1] - 128, { key: 'leg', course: 2.1, old: .3 }); d.rect(a[0] - 2, a[1] - 4, b[0] - a[0] + 4, 5, c('iron', 6)); d.rect(a[0] - 2, a[1], b[0] - a[0] + 4, 1, c('iron', 1)); for (const q of [120, 300, 480]) { d.rect(a[0] + 28, a[1] + q, 40, 30, c('steel', 3)); d.frame(a[0] + 28, a[1] + q, 40, 30, c('steel', 1)); d.rect(a[0] + 28, a[1] + q, 40, 1, c('steel', 5)); } d.rect(b[0], a[1], 3, b[1] - a[1] - 128, c('pale', 3)); }
  /* the foot of it: where farmers' wagons tip, a wide door each side, a canopy, wheat on the sill */
  L.front(0); for (const i of [0, 1, 3]) { const p = at(bay(i) + .35, 0, 0), ww = R0((bw - .7) * PX); if (i === 3) { T.door(L, p[0] + 40, foot - 58, 34, 58, 'duck', 2, { glass: true, frame: ['pale', 6] }); L.doors.push({ x: p[0] + 40, w: 34, foot }); B.sash(L, p[0] + 84, foot - 54, 26, 30, { frame: ['pale', 6], scene: B.curtain.plain }); B.lamp(L, p[0] + 57, foot - 74, { id: 'elevator_office' }); continue; } d.rect(p[0], foot - 112, ww, 112, c('ink', 1)); d.rect(p[0], foot - 112, ww, 36, c('ink', 2)); L.night.rect(p[0], foot - 112, ww, 112, c('warm', 1)); L.night.rect(p[0] + 14, foot - 92, ww - 28, 30, c('warm', 3)); T.roller(L, p[0], foot - 114, ww, 36, 'steel', 4, { used: 2 }); L.doors.push({ x: p[0], w: ww, foot }); d.rect(p[0] - 4, foot - 118, ww + 8, 5, c('pale', 6)); for (const s of [0, ww - 6]) d.rect(p[0] + s, foot - 78, 6, 78, c('pale', 2)); L.floor && 0; }
  B.word(L, at(bay(0), 0, 0)[0] - 6, foot - 150, 2 * R0(bw * PX) + 46, 26, 'GRAIN RECEIVED', { face: ['creamb', 5], ink: ['steel', 0], lw: 13, lh: 15, t: 3, gap: 5 });
  for (const i of [0, 1]) B.lamp(L, at(bay(i) + bw / 2, 0, 0)[0], foot - 160, { id: 'elevator_pit_' + i });
  /* the leading light on its mast */
  { const p = at(cx + 2.5, 8, zw + 9.85); L.night.rect(p[0] - 8, p[1] - 6, 16, 14, c('green', 6)); L.lamp('lead_high', p, { heightM: zw + 9.8, type: 'navigation', colour: 'green', reach: 3 }); }
  L.info = Object.assign({}, L.info, { metres: [L.info.metres[0], ...size('elevator')], group: 'grain', smokes: [] }); return L; }
const R0 = Math.round;
module.exports = { name: 'great_elevator', draw };
