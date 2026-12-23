/* COAST RIG 11: ONE LOOSE BLOCK, the way every part draws it (rubble, rockfall, talus).

     CoastRig11.BLOCK.boulder(put, cx, foot, w, h, seed, {flat})
     put(x, y, plane, k)      plane: 1 top (lit) · 2 front · 3 side (shaded) · 4 crack · 5 lit edge · 6 foot shade

   A corner-cut lump with three flat planes. Its outline goes up and down in stairs of two to four pixels, the ridge
   between top and front is a stair too, the side starts at a slanted arris. No outline, no grain. Lit from the upper
   left, never mirrored, so two blocks side by side are lit alike. */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {}, { hash2, clamp } = root.PxLang, FL = Math.floor, RD = Math.round;
  const TOP = 1, FRONT = 2, SIDE = 3, CRACK = 4, EDGE = 5, FOOT = 6;
  function boulder(put, cx, foot, w, h, seed, o) {
    o = o || {}; const r = (a) => hash2(a, 5, seed), x0 = cx - (w >> 1), st = w > 26 ? 3 : 2;
    /* a flat top that tips one way, two broken shoulders, never a peak */
    const p1 = .12 + r(1) * .2, p2 = .60 + r(2) * .28, a = .42 + r(3) * .34, b = .34 + r(4) * .32, tip = (r(5) - .4) * .22, fr = o.flat ? .34 + r(6) * .14 : .46 + r(6) * .2, sl = (r(7) - .5) * .3, ar = .52 + r(8) * .22, slant = (r(9) - .3) * w * .2;
    const topAt = (x) => { const u = clamp((FL(x / st) * st + st / 2) / w, 0, 1), v = u < p1 ? a + (1 - a) * u / p1 : u < p2 ? 1 - tip * (u - p1) / (p2 - p1) : (1 - tip) - ((1 - tip) - b) * (u - p2) / (1 - p2); return Math.max(2, RD(h * v)); };
    const under = (x) => { const e = Math.min(x, w - 1 - x); return e < 2 ? 2 : e < 4 && w > 14 ? 1 : 0; };
    for (let x = 0; x < w; x++) {
      const u = x / w, H = Math.min(h, topAt(x)), b0 = under(x), ridge = Math.min(H - 1, Math.max(2, RD(h * (fr + sl * (u - .5)) + (hash2(FL(x / 5), 11, seed) - .5) * 2)));
      for (let y = b0; y < H; y++) {
        const side = x > w * ar + slant * (y / h - .5) + (hash2(FL(y / 3), 12, seed) - .5) * 2;
        put(x0 + x, foot - 1 - y, side ? (y >= ridge ? FRONT : SIDE) : y >= ridge ? TOP : y < 1 && h > 12 ? FOOT : FRONT, side ? 1 : 0);
      }
    }
    if (w > 22 && r(10) < .5) {                                              /* one crack, from the ridge down, and it stops */
      let x = RD(w * (.2 + .25 * r(11))); const len = RD(h * (.22 + .2 * r(12))); let y = RD(h * fr);
      for (let q = 0; q < len; q++, y--) { put(x0 + x, foot - 1 - y, CRACK, 0); if (q % 3 === 2) x += r(13) < .5 ? 1 : -1; }
    }
  }
  /* a heap: blocks drawn back to front, big ones first in each row, so they sit in and on each other */
  function heap(put, cx, foot, w, deep, seed, o) {
    o = o || {}; const rows = Math.max(1, RD(deep / 11)), big = o.big || 24, min = o.min || 8, list = [];
    for (let r = 0; r < rows; r++) {
      const y = foot - deep + RD((r + 1) * deep / rows), wr = w * (o.fan ? .45 + .55 * (r + 1) / rows : 1); let x = cx - wr / 2, q = 0;
      while (x < cx + wr / 2 - 5) {
        const u = clamp(1 - Math.abs((x - cx) / (wr / 2)), 0, 1), z = hash2(q, r, seed), ww = RD(min + (big - min) * Math.pow(z, 1.4) * (.45 + .55 * Math.sqrt(u)));
        const hh = Math.max(5, RD(ww * (.55 + .3 * hash2(q, r + 9, seed)))); list.push([x + ww / 2, y + RD((hash2(q, r + 20, seed) - .5) * 5), ww, hh, seed + r * 57 + q * 7]);
        x += ww * (.62 + .5 * hash2(q, r + 30, seed)); q++;
      }
    }
    list.sort((p, q) => p[1] - q[1]);
    for (const [x, y, ww, hh, s] of list) boulder((X, Y, pl, k) => put(X, Y, pl, k, s), RD(x), Math.min(foot, y), ww, hh, s, o);
    return list;
  }
  C.BLOCK = { boulder, heap, TOP, FRONT, SIDE, CRACK, EDGE, FOOT };
})(typeof globalThis !== 'undefined' ? globalThis : window);
