'use strict';
/* colour.cjs: how far apart two garment colours are, the one number the "near" rule is written in.

   A garment colour in this game is never a single RGB: it is a RAMP, a key into one of the rig's colour axes (outfit, shirt,
   hatCol, apronCol), three to six flat steps from shadow to light. Two ramps of the same axis have the same number of steps,
   so the distance between two keys is the MEAN CIE76 delta E (CIE L*a*b*, D65, sRGB) over their aligned steps.

   NEAR_DELTA_E = 15. Measured on the rig's own ramps: slate-char 6.0, char-black 11.8 (hat char-black 9.8), ochre-yellow
   11.4 (aprons), moss-slate 12.6 (shirts), navy-denim 13.4, denim-sky 13.7 and slate-denim 14.1 fall inside it, which is
   right: at 32 px/m those pairs read as one colour. rust-orange 15.6, navy-plum 16.1 and khaki-cream 17.0 fall outside it,
   and they read as two. */
const NEAR_DELTA_E = 15;

const hexRgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
function lab(rgb) {
  const f = (c) => { c /= 255; return c <= 0.04045 ? c / 12.92 : Math.pow((c + 0.055) / 1.055, 2.4); };
  const R = f(rgb[0]), G = f(rgb[1]), B = f(rgb[2]);
  let X = (R * 0.4124 + G * 0.3576 + B * 0.1805) / 0.95047, Y = R * 0.2126 + G * 0.7152 + B * 0.0722, Z = (R * 0.0193 + G * 0.1192 + B * 0.9505) / 1.08883;
  const t = (v) => (v > 0.008856 ? Math.cbrt(v) : 7.787 * v + 16 / 116);
  X = t(X); Y = t(Y); Z = t(Z);
  return [116 * Y - 16, 500 * (X - Y), 200 * (Y - Z)];
}
function deltaE(hexA, hexB) { const a = lab(hexRgb(hexA)), b = lab(hexRgb(hexB)); return Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]); }

/* the rig's palette table per colour axis */
const AXIS_PALETTE = { outfit: 'OUTFITS', shirt: 'SHIRTS', hatCol: 'HATCOLS', apronCol: 'APRONS', hair: 'HAIRS', skin: 'SKINS' };
function ramp(C, axis, key) { const t = C.palettes[AXIS_PALETTE[axis]]; return t ? t[key] : null; }
function rampDistance(C, axis, a, b) {
  if (a === b) return 0;
  const A = ramp(C, axis, a), B = ramp(C, axis, b);
  if (!A || !B) throw new Error('colour.cjs: no ' + axis + ' ramp for "' + (A ? b : a) + '"');
  let s = 0; for (let i = 0; i < A.length; i++) s += deltaE(A[i], B[i]);
  return s / A.length;
}
/* Two ramps of any lengths (skin and shirt ramps have six steps, the others five): the mean CIE76 delta E over the shorter
   ramp's steps, at the alignment along the longer one that brings them closest. Used to hold a cast-only ramp clear of
   EVERY creator palette, not only those of its own axis. */
function rampDistanceAny(A, B) {
  const [S, L] = A.length <= B.length ? [A, B] : [B, A]; let best = Infinity;
  for (let o = 0; o + S.length <= L.length; o++) { let s = 0; for (let i = 0; i < S.length; i++) s += deltaE(S[i], L[i + o]); best = Math.min(best, s / S.length); }
  return best;
}
module.exports = { NEAR_DELTA_E, hexRgb, deltaE, ramp, rampDistance, rampDistanceAny, AXIS_PALETTE };
