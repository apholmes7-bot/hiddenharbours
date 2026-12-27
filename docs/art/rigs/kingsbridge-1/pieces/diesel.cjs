'use strict';
/* diesel.cjs: what goes with the two diesels: the breath of their stacks, and the stand where they are filled.
   exhaust_puff_1 .. 3: thin and blue grey, one after the other from a mouth of the kind 'exhaust' (pieces/trains.cjs); much smaller than the coal smoke of small.cjs, and blown away before the third is old.
   fuel_stand: a cream tank on its cradle, a pump, a hose. Metres: 32 px across, 20.57 px north, 24.51 px up; (px, py) is the foot of the front, in the middle.
   The freight engine seen from in front, as she looks out of the roundhouse, is vehicle('engine_freight', 270) of trains.cjs. */
const S = require('../lib/solid.cjs'), B = require('../lib/kb.cjs'), { A, V } = S, { K, c, PX, GY, UZ } = A, { vn, hs } = B, R0 = Math.round, FL = Math.floor;
const list = [], add = (name, draw) => list.push({ name, draw: () => draw(name) });

/* ==== exhaust ==== one round cloud each, not a heap of billows: the whole of it in its dark tone, and the same outline twice more, moved up and to the left, in the middle tone and the light one. lobes: [x, y, r, how much wider than high] */
const puff = (name, w, h, lobes, tones) => add(name, () => { const L = A.stage(name, w, h, { px: R0(w / 2), py: h - 2 }), d = L.day, on = (x, y) => lobes.some(([a, b, r, q = 1.2]) => ((x - a) / (r * q)) ** 2 + ((y - b) / r) ** 2 <= 1); L.front(0); for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const x = i + .5, y = j + .5; if (on(x, y)) d.set(i, j, c('grey', tones[on(x + h * .24, y + h * .3) && on(x + 3, y + 4) ? 2 : on(x + 1.6, y + 2.6) ? 1 : 0])); } L.hold(0, 0, w, h); L.floor = new K.Canvas(w, h); L.info = { metres: [+(w / PX).toFixed(1), .1, +(h / UZ).toFixed(1)] }; return L; });
puff('exhaust_puff_1', 22, 19, [[10, 6.6, 5], [13.4, 10, 5.4], [8, 11.4, 5]], [2, 3, 4]);
puff('exhaust_puff_2', 36, 27, [[14, 9, 7.4], [22.6, 11.6, 8], [11, 16.6, 6.6], [21, 18, 6.6, 1.4]], [3, 4, 5]);
puff('exhaust_puff_3', 48, 31, [[19, 9.6, 7.8, 1.3], [31, 11.6, 7.4, 1.4], [15, 18.6, 7.4, 1.3], [28, 21, 7.6, 1.5]], [4, 5, 6]);

/* ==== the fuel stand ==== */
const round = (n) => { const d = V.dot(n, S.SUN); return d > .84 ? 2 : d > .6 ? 1 : d > .2 ? 0 : d > -.1 ? -1 : -2; };
add('fuel_stand', (name) => { const m = S.mesh(), k = hs(name), T0 = -1.9, T1 = 1.0, y = 1.12, z = 1.24, r = .76, legs = [-1.35, .45];
  m.box([0, 1.02, 0], [4, 2.04, .1], ['pale', 3], { tex: (q) => q.n[2] < .5 ? (vn(q.x / .6, 2, k) > .6 ? -1 : 0) : Math.hypot((q.x - 1.45) / .75, (q.y - .3) / .42) + .5 * vn(q.x / .3, q.y / .3, k + 1) < 1.05 ? ['steel', 4, 1] : Math.abs(q.x - 1.02) < .034 ? -1 : vn(q.x / 1.1, q.y / .5, k + 2) > .7 ? -1 : 0 });
  for (const x of legs) { m.prism([[x - .16, .1], [x + .16, .1], [x + .1, .95], [x - .1, .95]], y - .62, y + .62, ['green', 3]); m.box([x, y, .1], [.5, 1.5, .1], ['green', 2]); }
  /* the tank: a word on her belly, straps over the cradles, a rust run under the hatch where it has spilled */
  const W = R0(.86 * PX), word = new K.Canvas(60, 20), ww = B.wide('OIL', 9, 3, 3); B.letters(word, 1, 2, 'OIL', 1, 9, 13, 3, 3); const mid = (T0 + T1) / 2 + .08, foot = -((y - r) * GY + z * UZ);
  const skin = (q) => { for (const x of legs) { const e = Math.abs(q.x - x); if (e < .055) return ['steel', 4]; if (e < .09 && q.x > x) return -1; } if (q.y < y) { const i = FL((q.x - mid) * PX + ww / 2) + 1, j = FL(-(q.y * GY + q.z * UZ) - foot + 18); if (i >= 0 && j >= 0 && i < 60 && j < 20 && word.get(i, j)) return ['navy', 1, 1]; const s = vn(q.x / .16, 1, k + 5); if (Math.abs(q.x + 1.02) < .2 && s > .4 && q.z > z + .75 - 1.4 * s) return ['buff', 3]; } return q.z < z - .42 ? -1 : 0; };
  const st = [[T0, .6], [T0 + .1, .9], [T0 + .22, 1], [T1 - .22, 1], [T1 - .1, .9], [T1, .6]], n = 32, p = ([x, w], i) => { const a = (i + .5) / n * 2 * Math.PI; return [x, y - Math.cos(a) * r * w, z + Math.sin(a) * r * w]; };
  for (let j = 0; j + 1 < st.length; j++) for (let i = 0; i < n; i++) { const v = [p(st[j], i), p(st[j + 1], i), p(st[j + 1], i + 1), p(st[j], i + 1)], nn = V.unit(V.cross(V.sub(v[1], v[0]), V.sub(v[2], v[0]))); m.face(v, ['cream', 3], { tone: Math.min(1, round(nn)), tex: skin, dome: 1 }); }
  m.cyl([-1.02, y, z + r - .04], .22, .14, ['steel', 4], { n: 14, top: ['steel', 5] }); m.rod([-1.14, y, z + r + .16], [-.9, y, z + r + .16], .04, ['galv', 5]); m.cyl([-1.62, y + .1, z + r - .1], .05, .5, ['steel', 4], { n: 8 }); m.cyl([-1.62, y + .1, z + r + .38], .13, .1, ['steel', 5], { n: 10, r2: .04 });
  /* the pump in its box: a dial, a crank, the hose on its hook, a rag, the tray that catches the last drops */
  m.tube([[.9, y, .72], [1.2, y, .72], [1.5, .75, .72]], .07, ['steel', 4]); m.box([1.5, .66, .1], [.62, .5, 1.2], ['green', 3], { tex: (q) => q.n[1] < -.5 && (q.z < .24 || Math.abs(Math.abs(q.x - 1.5) - .29) < .02) ? -1 : 0 }); m.box([1.5, .64, 1.3], [.74, .62, .1], ['green', 4], { bevel: .04 });
  m.cyl([1.5, .98, .1], .045, 2.36, ['steel', 4], { n: 8 }); m.tube([[1.5, .98, 2.4], [1.5, .8, 2.5], [1.5, .6, 2.44]], .035, ['steel', 4]); m.cyl([1.5, .56, 2.24], .19, .16, ['green', 2], { n: 14, r2: .06 }); m.cyl([1.5, .54, 1.96], .1, .26, ['white', 5], { n: 10, night: ['warm', 6], bare: true });
  m.box([1.45, .24, .1], [.92, .34, .1], ['steel', 3], { top: ['steel', 2], tex: (q) => q.n[2] > .5 ? (Math.abs(q.x - 1.45) > .41 || Math.abs(q.y - .24) > .12 ? 3 : ['ink', 0, 1]) : 0 });
  const L = S.draw(name, m, { pad: 10, snow: true }), d = L.day; for (let y2 = 0; y2 < L.h; y2++) for (let x = 0; x < L.w; x++) { const i = y2 * L.w + x; if (!L.snow.d[i]) continue; const q = L.where(x, y2); if (q && q.f.dome) L.snow.d[i] = c('snow', q.n[1] < -.62 ? 3 : q.n[1] < .1 ? 5 : 4); }
  L.front(.4); { const [a, b] = L.at(1.5, .4, 1.12); d.ell(a, b + 2, 6, 5.4, c('ink', 1)); d.ell(a, b + 2, 5, 4.4, c('cream', 5)); d.line(a, b + 2, a + 2, b - 1, c('red', 3), 2); }
  { const [a, b] = L.at(1.82, .4, 1.02), hose = [[a - 2, b + 13], [a + 1, b + 17], [a + 6, b + 16], [a + 8, b + 10], [a + 7, b + 1], [a + 4, b - 1], [a + 1, b + 1], [a + 1, b + 8], [a + 4, b + 12]]; d.rect(a - 1, b - 2, 6, 2, c('steel', 5)); for (let i = 0; i + 1 < hose.length; i++) d.line(...hose[i], ...hose[i + 1], c('ink', i < 3 ? 1 : 2), 3); d.rect(a + 3, b + 11, 3, 6, c('brass', 3)); d.poly([[a - 22, b + 9], [a - 16, b + 9], [a - 15, b + 15], [a - 18, b + 14], [a - 20, b + 18], [a - 23, b + 15]], c('red', 4)); d.rect(a - 21, b + 9, 4, 2, c('red', 5)); d.rect(a - 18, b + 11, 2, 4, c('red', 3)); }
  L.floor = new K.Canvas(L.w, L.h); L.front(.2); A.P.pail(L, L.at(-.42, .2, .1)[0], L.at(-.42, .2, .1)[1], 'galv', 4);
  const lamp = L.at(1.5, .5, 2.02); L.lamp(name, lamp, { heightM: 2.2, reach: 4.5, type: 'incandescent' }); L.floor = new K.Canvas(L.w, L.h); L.info = { metres: [4, 2.05, 2.6], group: 'yard', hose: L.at(1.9, .4, .5) }; return L; });

module.exports = { list };
