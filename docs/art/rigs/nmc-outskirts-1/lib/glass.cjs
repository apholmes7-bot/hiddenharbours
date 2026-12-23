'use strict';
/* glass.cjs: a window with something behind it, painted twice from one description: by day dim behind the pane, by night warm (or
   tube-cool) with the same shapes standing dark against the light. A scene is fn(P, w, h, R): it draws in pane pixels from (0, 0).
   P.rect / P.ell / P.poly take a key: 'far' the back wall, 'mid' a shelf or a table, 'dark' a thing against the light,
   'lit' the brightest place, or a day colour name such as 'red' (by night it falls to 'mid' or 'dark' by its own depth). */
const K = require('./core.cjs'), { c, rng } = K;
const DAY = { far: ['glass', 2], wall: ['glass', 3], mid: ['glass', 1], dark: ['glass', 0], lit: ['glass', 4], wood: ['wood', 1], paper: ['grey', 4], cream: ['cream', 0], red: ['red', 1], blue: ['blue', 2], yell: ['yell', 1], green: ['green', 2], oran: ['oran', 1], teal: ['teal', 1], galv: ['galv', 1], white: ['white', 1], leaf: ['leaf', 1] };
const NIGHT = { far: 4, wall: 3, mid: 2, dark: 0, lit: 5, wood: 1, paper: 5, cream: 4, red: 1, blue: 1, yell: 3, green: 1, oran: 2, teal: 1, galv: 2, white: 5, leaf: 1 };
function pane(L, x, y, w, h, o = {}) { const key = o.key || 'p' + x + ',' + y, R = rng(key), light = o.light || 'warm', max = K.RAMPS[light].length - 1, lit = o.lit !== false, D = L.day, N = L.night, dim = o.dim || 0;
  const day = (k) => { const q = DAY[k]; if (!q) throw new Error('no key ' + k); return c(q[0], q[1]); }, night = (k) => c(light, Math.max(0, Math.min(max, NIGHT[k] - dim)));
  const inside = (X, Y) => X >= 0 && Y >= 0 && X < w && Y < h;
  const cells = new Array(w * h).fill('far'), put = (X, Y, k) => { X |= 0; Y |= 0; if (inside(X, Y)) cells[Y * w + X] = k; };
  const P = { rect: (X, Y, W, H, k) => { for (let j = Math.round(Y); j < Math.round(Y + H); j++) for (let i = Math.round(X); i < Math.round(X + W); i++) if (inside(i, j)) cells[j * w + i] = k; },
    poly: (pts, k) => { new K.Canvas(w, h).each(pts, (i, j) => put(i, j, k)); }, ell: (cx, cy, rx, ry, k) => { for (let j = Math.floor(cy - ry); j <= cy + ry; j++) for (let i = Math.floor(cx - rx); i <= cx + rx; i++) if (((i + .5 - cx) / rx) ** 2 + ((j + .5 - cy) / ry) ** 2 <= 1) put(i, j, k); } };
  if (o.scene) o.scene(P, w, h, R);
  for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) D.set(x + i, y + j, day(cells[j * w + i]));
  // the sky in the pane: one leaning band, a step lighter, upper left, and the shade of the frame along the top
  if (o.sky !== false && w > 9) { const a = Math.round(w * (o.at == null ? R.r(0.12, 0.4) : o.at)), b = Math.max(4, Math.round(Math.min(w, h) * 0.24)); D.shade([[x + a + h * 0.5, y], [x + a + h * 0.5 + b, y], [x + a + b, y + h], [x + a, y + h]].map(p => [Math.max(x, Math.min(x + w, p[0])), p[1]]), 1); }
  D.shadeRect(x, y, w, 2, -1);
  if (lit) for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) N.set(x + i, y + j, night(cells[j * w + i]));
}
/* a framed window: outer box x, y, w, h; t frame thickness; cols, rows of panes; one scene runs behind all of them */
function window(L, x, y, w, h, o = {}) { const t = o.t || 3, d = L.day, fr = o.frame || ['white', 4]; const f = c(fr[0], fr[1]), lo = c(fr[0], fr[1] - 2), hi = c(fr[0], fr[1] + 1);
  pane(L, x + t, y + t, w - 2 * t, h - 2 * t, o); d.frame(x, y, w, h, f, t); d.rect(x, y, w, 1, hi); d.rect(x, y + h - 1, w, 1, lo); d.rect(x + w - 1, y, 1, h, lo); const m = o.bar || 2;
  for (let k = 1; k < (o.cols || 1); k++) d.rect(Math.round(x + t + (w - 2 * t) * k / o.cols - m / 2), y + t, m, h - 2 * t, f); for (let k = 1; k < (o.rows || 1); k++) d.rect(x + t, Math.round(y + t + (h - 2 * t) * k / o.rows - m / 2), w - 2 * t, m, f);
  if (o.sill !== false) { d.rect(x - 2, y + h, w + 4, 3, c(fr[0], fr[1])); d.rect(x - 2, y + h + 2, w + 4, 1, lo); d.shadeRect(x - 1, y + h + 3, w + 3, 2, -1); require('./finish.cjs').sill(L, x - 2, y + h - 1, w + 4); } }

// ---- what stands behind the glass
const GOODS = ['red', 'cream', 'blue', 'yell', 'green', 'oran', 'teal', 'white'];
const S = {
  shelves: (P, w, h, R) => { P.rect(0, 0, w, h * 0.2, 'wall'); for (let y = Math.round(h * 0.42); y < h + 8; y += 12) { for (let x = 2; x < w - 3;) { const q = R.i(3, 8), t = R.i(5, 8); if (R.ok(0.86)) P.rect(x, y - t, q, t, R.pick(GOODS)); x += q + 1; } P.rect(0, y, w, 2, 'mid'); } },
  cooler: (P, w, h, R) => { P.rect(0, 0, w, h, 'mid'); const n = Math.max(1, Math.round(w / 17)); for (let k = 0; k < n; k++) { const x = Math.round(k * w / n) + 1, q = Math.round(w / n) - 2; P.rect(x, 4, q, h - 7, 'lit'); for (let y = 13; y < h - 4; y += 9) { for (let i = x + 1; i < x + q - 2; i += 4) if (R.ok(0.85)) P.rect(i, y - 6, 3, 6, R.pick(GOODS)); P.rect(x, y, q, 1, 'mid'); } } },
  counter: (P, w, h) => { P.rect(0, 0, w, h * 0.16, 'wall'); P.rect(w * 0.08, h * 0.24, w * 0.4, 2, 'mid'); for (let i = 0; i < 4; i++) P.rect(w * 0.1 + i * 6, h * 0.24 - 6, 4, 6, ['cream', 'red', 'cream', 'blue'][i]); const y = Math.round(h * 0.62); P.rect(0, y, w, h, 'wood'); P.rect(0, y, w, 2, 'mid');
    const u = Math.round(w * 0.62); P.rect(u, y - 17, 10, 17, 'galv'); P.rect(u + 1, y - 20, 8, 3, 'dark'); P.rect(u + 3, y - 5, 4, 3, 'dark'); P.rect(u + 13, y - 6, 4, 6, 'white'); P.rect(u + 18, y - 6, 4, 6, 'white'); P.rect(w * 0.16, y - 11, 13, 11, 'dark'); P.rect(w * 0.16 + 2, y - 9, 6, 3, 'lit'); },
  maps: (P, w, h, R) => { P.rect(0, 0, w, h * 0.2, 'wall'); const x = Math.round(w * 0.5) - 8; P.rect(x + 7, 5, 2, h, 'dark'); for (let y = 8; y < h - 8; y += 10) { P.rect(x, y, 7, 8, R.pick(['cream', 'yell', 'blue'])); P.rect(x + 9, y, 7, 8, R.pick(['cream', 'green', 'red'])); } P.rect(0, h - 9, w * 0.26, 9, 'oran'); P.rect(w * 0.78, h - 16, w * 0.22, 16, 'mid'); },
  person: (P, w, h) => { const x = Math.round(w * 0.5); P.rect(x - 4, h * 0.3, 8, 8, 'dark'); P.rect(x - 7, h * 0.3 + 9, 14, h, 'dark'); },
  office: (P, w, h, R) => { P.rect(0, 0, w, h * 0.22, 'wall'); const y = Math.round(h * 0.66); P.rect(w * 0.1, y, w * 0.8, h, 'wood'); P.rect(w * 0.1, y, w * 0.8, 2, 'mid'); const l = w * R.r(0.2, 0.7); P.rect(l, y - 11, 2, 11, 'dark'); P.poly([[l - 5, y - 9], [l - 2, y - 14], [l + 4, y - 14], [l + 7, y - 9]], 'green'); P.rect(l - 4, y - 9, 10, 1, 'lit'); P.rect(w * 0.5 > l ? w * 0.62 : w * 0.16, y - 8, 12, 8, 'dark'); P.rect(w * 0.42, 4, 10, 8, 'paper'); },
  files: (P, w, h) => { P.rect(0, 0, w, h * 0.2, 'wall'); for (let i = 0; i < 3; i++) { const x = 3 + i * 13; if (x > w - 12) break; P.rect(x, h * 0.34, 11, h, 'galv'); for (let y = Math.round(h * 0.34) + 6; y < h; y += 8) P.rect(x + 3, y, 5, 1, 'dark'); } P.rect(w - 14, h * 0.48, 9, h, 'mid'); P.poly([[w - 17, h * 0.5], [w - 12, h * 0.24], [w - 9, h * 0.42], [w - 4, h * 0.2], [w - 5, h * 0.5]], 'leaf'); },
  oilskins: (P, w, h) => { P.rect(0, 0, w, h * 0.2, 'wall'); P.rect(0, h * 0.22, w, 2, 'mid'); for (let x = 4, k = 0; x < w - 9; x += 13, k++) P.poly([[x + 3, h * 0.22 + 2], [x + 7, h * 0.22 + 2], [x + 11, h * 0.86], [x, h * 0.86]], ['yell', 'oran', 'yell', 'green'][k % 4]); },
  line: (P, w, h) => { P.rect(0, 0, w, 3, 'wall'); P.rect(0, h * 0.2, w, 2, 'lit'); P.rect(0, h * 0.62, w, 3, 'galv'); P.rect(0, h * 0.62 + 3, w, h, 'mid'); for (let x = 5; x < w - 8; x += 19) { P.rect(x, h * 0.62 - 7, 10, 7, 'white'); } },
  blind: (P, w, h) => { P.rect(0, 0, w, h * 0.72, 'cream'); for (let y = 3; y < h * 0.72; y += 4) P.rect(0, y, w, 1, 'mid'); },
  curtain: (P, w, h) => { P.rect(0, 0, w, h, 'red'); for (let x = 3; x < w; x += 7) P.rect(x, 0, 2, h, 'mid'); P.rect(0, h * 0.78, w, h, 'wood'); P.rect(0, h * 0.78, w, 2, 'lit'); },
  hall: (P, w, h, R) => { P.rect(0, 0, w, h * 0.16, 'wall'); for (let x = 2; x < w - 8; x += 11) { P.rect(x, h * 0.6, 8, 8, 'wood'); P.rect(x, h * 0.6 + 8, 2, h, 'dark'); P.rect(x + 6, h * 0.6 + 8, 2, h, 'dark'); } P.rect(w * 0.6, h * 0.2, 10, 12, 'paper'); },
  ropes: (P, w, h) => { P.rect(0, 0, w, h * 0.14, 'wall'); for (let x = 9, k = 0; x < w - 5; x += 19, k++) { const m = ['yell', 'oran', 'blue', 'green', 'white'][k % 5]; P.rect(x - 1, 0, 2, h * 0.3, 'dark'); P.ell(x, h * 0.42, 7, 9, m); P.ell(x, h * 0.42, 3, 5, 'mid'); } P.rect(0, h * 0.74, w, h, 'wood'); for (let x = 4, k = 0; x < w - 9; x += 14, k++) P.rect(x, h * 0.74 - 6, 9, 6, ['red', 'cream', 'teal'][k % 3]); },
  buoys: (P, w, h) => { P.rect(0, 0, w, h * 0.14, 'wall'); P.rect(0, h * 0.18, w, 1, 'dark'); for (let x = 7, k = 0; x < w - 4; x += 15, k++) { const y = h * 0.18 + 4 + (k % 2) * 5; P.rect(x, h * 0.18, 1, 6, 'dark'); P.ell(x, y + 7, 5, 8, ['red', 'yell', 'white', 'oran'][k % 4]); P.rect(x - 5, y + 6, 10, 3, ['white', 'blue', 'red', 'white'][k % 4]); } P.rect(0, h * 0.8, w, h, 'wood'); P.rect(w * 0.3, h * 0.8 - 9, 24, 9, 'galv'); P.rect(w * 0.7, h * 0.8 - 12, 12, 12, 'dark'); },
  motor: (P, w, h) => { P.rect(0, 0, w, h * 0.14, 'wall'); P.rect(0, h * 0.86, w, h, 'wood'); for (let x = w * 0.12, k = 0; x < w - 16; x += 30, k++) { P.rect(x, h * 0.26, 15, 13, ['white', 'blue', 'red'][k % 3]); P.rect(x + 1, h * 0.26 + 9, 13, 3, 'dark'); P.rect(x + 5, h * 0.26 + 13, 5, h * 0.36, 'galv'); P.rect(x + 1, h * 0.72, 14, 2, 'dark'); P.rect(x + 3, h * 0.72 + 2, 2, h * 0.16, 'dark'); P.rect(x + 11, h * 0.72 + 2, 2, h * 0.16, 'dark'); } },
  /* the nose of a truck turned to the street */
  truck: (col) => (P, w, h) => { P.rect(0, 0, w, h * 0.18, 'wall'); P.rect(0, h * 0.88, w, h, 'mid'); const x = Math.round(w / 2 - 24), y = Math.round(h * 0.88); P.poly([[x + 8, y - 22], [x + 13, y - 38], [x + 35, y - 38], [x + 40, y - 22]], 'dark'); P.poly([[x + 12, y - 24], [x + 16, y - 35], [x + 32, y - 35], [x + 36, y - 24]], 'lit'); P.rect(x, y - 23, 48, 18, col); P.rect(x + 11, y - 19, 26, 9, 'galv'); P.rect(x + 11, y - 15, 26, 2, 'dark'); P.rect(x + 2, y - 19, 7, 6, 'white'); P.rect(x + 39, y - 19, 7, 6, 'white'); P.rect(x - 1, y - 8, 50, 4, 'galv'); P.rect(x + 2, y - 4, 9, 6, 'dark'); P.rect(x + 37, y - 4, 9, 6, 'dark'); },
  racks: (P, w, h, R) => { P.rect(0, 0, w, h * 0.12, 'wall'); for (let x = 4; x < w - 8; x += 24) { P.rect(x, h * 0.3, 2, h, 'dark'); P.rect(x + 16, h * 0.3, 2, h, 'dark'); for (let y = h * 0.4; y < h; y += 9) { P.rect(x - 3, y, 24, 3, 'dark'); P.rect(x - 3, y, 3, 3, 'mid'); } } },
};
module.exports = { pane, window, S, GOODS };
