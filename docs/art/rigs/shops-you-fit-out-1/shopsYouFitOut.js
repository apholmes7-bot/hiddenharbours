/* SHOPS YOU FIT OUT, PASS 1 (globalThis.ShopsYouFitOut): the shared tools. Load after the shop fittings kit, st-peters-village-1/parts/common.js
   and nine-mile-creek-1/nineMileCreek1.js (lib/host.cjs does it). Plan metres: e east, n north, z up; the front looks south; the ground point is
   the middle of the footprint. Fronts are laid out in the picture's own pixels, so every edge falls on a whole pixel: pe(px) and pz(px) turn
   pixels across and up into metres. */
(function (root) {
  'use strict';
  const SF = root.ShopFittings, V = root.SPV, N = root.NineMileCreek1, NS = root.NmcStores; if (!SF || !V || !N) throw new Error('shopsYouFitOut.js: load the fittings, the village paints and the glass painter first');
  const L = NS.lib, ZP = N.ZP, pe = (x) => x / 32, pz = (y) => y / ZP;
  Object.assign(NS.RAMP, {
    syButter: ['#9c7a3c', '#b8944e', '#cfae68', '#e0c485', '#ecd6a2', '#f6e8c4'], sySage: ['#435243', '#53654f', '#66795f', '#7c8f73', '#94a58a', '#aebca3'], syCream: ['#9c8d6c', '#b9aa86', '#d3c5a1', '#e6dabb', '#f1e8d0', '#faf4e4'],
    syBrick: ['#4f261b', '#672f22', '#80402e', '#97533e', '#ab6951', '#bf8269'], syBarn: ['#45150f', '#5f1f17', '#7c2c20', '#97402f', '#ae5742', '#c4745c'], syPine: ['#1c3329', '#274537', '#345947', '#436d58', '#56836c', '#6d9a83'],
    syShing: ['#574a3a', '#6b5b47', '#806e56', '#958267', '#aa977b', '#beac91'], syBoard: ['#17241f', '#1f3029', '#283d34', '#334b41', '#40594e', '#50695d'],
  });
  /* a face that shows a canvas, one art pixel to one canvas pixel: x0 its left edge and y0 its foot, in pixels; n its plane */
  function glass(C, x0, y0, n, cv) { const a = pe(x0), b = pe(x0 + cv.w), c = pz(y0), d = pz(y0 + cv.h), f = L.F(C, [[a, n, c], [b, n, c], [b, n, d], [a, n, d]], 'glass', { uv: [[0, 0], [cv.w, 0], [cv.w, cv.h], [0, cv.h]] }); f.cv = cv; return f; }
  /* a box in pixels across and up: x0..x1, y0..y1, standing out d0..d1 metres from the plane n toward the south */
  const pbox = (C, x0, x1, y0, y1, n, d0, d1, mat, o) => L.box(C, pe(x0), pe(x1), n - d1, n - d0, pz(y0), pz(y1), mat, o);
  const fronts = {}; const def = (key, meta, build) => { fronts[key] = Object.assign({ key }, meta, { build }); };
  function make(key, o) { const P = fronts[key]; if (!P) throw new Error('no front ' + key); const C = SF.bag((o && o.seed) || 1); C.o = Object.assign({}, P.defaults, o); C.at = {}; P.build(C, C.o); return C; }
  root.ShopsYouFitOut = { VERSION: '1.0.0', L, V, SF, ZP, pe, pz, glass, pbox, canvas: N.canvas, fronts, def, make, hsh: L.hsh, md: L.md };
})(typeof globalThis !== 'undefined' ? globalThis : this);
