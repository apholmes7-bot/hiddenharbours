'use strict';
/* hull.cjs: a boat seen side on, built from a few numbers: planking in flat bands, bulwark, deck, stem and stern. For the boats these far places have
   of their own; what the fleet kits already draw is taken from them.
   hull(s, { L, B, F, bow, aft, D, dir, bands: [[to, mat], ..], deck, inner, bul, full, rake, stern: 'transom'|'sharp'|'round', cap }) -> { at(t) , deckZ(t) }
   t runs from 0 at the stern to 1 at the bow; x is measured from the middle, z from the water. dir 1: bow to the east, -1: to the west */
const { TEX } = require('./stage.cjs');
function hull(s, o) { o = Object.assign({ L: 8, B: 2.4, F: .8, bow: .6, aft: .2, D: .7, dir: 1, bul: .4, full: 2.4, rake: .06, stern: 'transom', deck: 'plank', inner: 'wood', cap: 'wood', n: 14, bands: [[1, 'whitew']] }, o); const n = o.n, X = (t, k) => o.dir * (t - .5) * (o.L * (1 + (k || 0) * (t > .5 ? o.rake * (2 * t - 1) : o.rake * .35 * (2 * t - 1))));
  const pw = (a, b) => Math.pow(Math.max(0, a), b), half = t => { const b = pw(1 - Math.pow(Math.max(0, 2 * t - .86) / 1.14, o.full), .8), a = o.stern === 'sharp' ? pw(1 - Math.pow(Math.max(0, .86 - 2 * t) / .86, o.full), .8) : o.stern === 'round' ? 1 - Math.pow(Math.max(0, .5 - 2 * t) / .5, 3) * .55 : 1 - .22 * Math.pow(Math.max(0, .8 - 2 * t) / .8, 2); return Math.max(.02, o.B / 2 * Math.min(a, b)); }, sheer = t => o.F + o.bow * Math.pow(Math.max(0, 2 * t - 1), 2) + o.aft * Math.pow(Math.max(0, 1 - 2 * t), 2), wl = t => half(t) * (o.flare == null ? .86 : o.flare) * (t > .93 ? .5 : 1), deckZ = t => sheer(t) - o.bul;
  const T = i => i / n;
  for (let i = 0; i < n; i++) { const a = T(i), b = T(i + 1), za = sheer(a), zb = sheer(b);
    for (const sg of [1, -1]) { const p = (t, f) => [X(t, f), sg * (wl(t) + (half(t) - wl(t)) * f), sheer(t) * f], u = t => [X(t, -.6), sg * wl(t) * .72, -o.D]; s.quad(u(a), u(b), p(b, 0), p(a, 0), o.under || 'tar'); let f0 = 0; for (const [f1, m, x] of o.bands) { s.quad(p(a, f0), p(b, f0), p(b, f1), p(a, f1), m, x || {}); f0 = f1; } }
    const I = .96; s.quad([X(a, 1), half(a) * I, deckZ(a)], [X(b, 1), half(b) * I, deckZ(b)], [X(b, 1), half(b) * I, zb], [X(a, 1), half(a) * I, za], o.inner, { b: -1 });
    s.quad([X(a, 1), -half(a) * I, deckZ(a)], [X(b, 1), -half(b) * I, deckZ(b)], [X(b, 1), half(b) * I, deckZ(b)], [X(a, 1), half(a) * I, deckZ(a)], o.deck, { flatTone: 1, tex: TEX.planksY(5) });
    for (const sg of [1, -1]) s.beam([X(a, 1), sg * half(a), za], [X(b, 1), sg * half(b), zb], o.capW || .11, o.cap, { flatTone: sg < 0 ? 2 : 1 }); }
  if (o.stern !== 'sharp') { const h = half(0), w = wl(0), z = sheer(0); s.quad([X(0, 0), -w, 0], [X(0, 0), w, 0], [X(0, 1), h, z], [X(0, 1), -h, z], o.bands[o.bands.length - 1][1]); s.beam([X(0, 1), -h, z], [X(0, 1), h, z], o.capW || .11, o.cap, { flatTone: 2 }); }
  s.beam([X(1, -.6), 0, -o.D], [X(1, 1), 0, sheer(1) + .12], .16, o.stem || o.cap); return { half, sheer, deckZ, x: t => X(t, 1) }; }
module.exports = hull;
