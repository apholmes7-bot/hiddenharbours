/* COAST RIG 11, part 1b: THE SOIL FACE (till). A bank of red earth with a few stones, softer than the rock. It has its own drawing:
   no beds, no blocks, no upright line anywhere.

   THE BANK is one calm tone with wide, slow patches a step lighter. BREAKS cross it: long uneven lips where the crust hangs over and
   the earth under it has crumbled out, thick in the middle and gone at both ends, never level and never one over the other. Under
   some of them lies a SLUMP, the fan of earth that came down: narrow at the lip, wide and round at the foot, lit on its left. ROOTS hang out
   from under the lips near the top. Small STONES sit in ones and twos. */
(function (root) {
  'use strict';
  const C = root.CoastRig11, P = root.PxLang, T = C && C.STONE, B = C && C.BLOCK;
  if (!T || !B) throw new Error('soil11.js: load stone11.js and block11.js first');
  const { hash2, clamp, fbmP } = P, FL = Math.floor, RD = Math.round, KD = T.KIND;
  /* tone: [tier, band, looks x, looks y, open, height] */
  const DEEP = 0, SHADE = 1, LOW = 2, MID = 3, LIT = 4, LIP = 5, TONE = [[-1, 1, .06, .30, .32, 0], [-1, 2, .16, .06, .44, 1], [-1, 3, .04, 0, .5, 1.8], [0, 2, -.02, -.02, .54, 2.2], [0, 3, -.24, -.02, .58, 2.8], [0, 4, -.08, -.46, .68, 3.2]];

  function soilPlan(o) {
    const { n, m } = o, S = o.seed + T.SKINS.soil.seed * 17 + Math.max(0, T.ASP.indexOf(o.aspect)) * 131, wx = (x) => ((x % n) + n) % n, wy = (y) => ((y % m) + m) % m, breaks = [];
    const far = (a, b, q) => { const d = Math.abs(a - b) % q; return Math.min(d, q - d); };
    for (let j = 0; j < 200 && breaks.length < 9; j++) {
      const long = breaks.length < 4, w = long ? 104 + FL(hash2(j, 1, S) * 76) : 40 + FL(hash2(j, 1, S) * 44), cx = FL(hash2(j, 3, S) * n), y = FL(hash2(j, 4, S) * m), slump = breaks.length < 5 && breaks.length !== 2;
      if (breaks.some(q => { const dx = far(cx, q.cx, n), dy = far(y, q.y, m); return dy < 26 && dx < (w + q.w) * .5 + 8 || dy < 62 && dx < Math.max(w, q.w) * .36; })) continue;
      breaks.push({ w, cx, y, s: S + 500 + j * 17, slump, th: long ? 4.5 + 3.5 * hash2(j, 6, S) : 2.6 + 2 * hash2(j, 6, S), rise: (hash2(j, 5, S) - .5) * 26, h: 44 + FL(hash2(j, 7, S) * 40), sx: (hash2(j, 8, S) - .5) * .5 });
    }
    return { n, m, id: new Int16Array(n * m), blocks: [{ k: 0 }], S, sk: T.SKINS.soil, skin: 'soil', aspect: o.aspect, wx, wy, soil: 1, breaks };
  }
  function soilFace(pl) {
    const { n, m, wx, wy, S } = pl, N = n * m, v = new Int8Array(N), kind = new Uint8Array(N), ac = new Uint8Array(N), tr = new Int8Array(N), bd = new Int8Array(N), nx = new Float32Array(N), ny = new Float32Array(N), cv = new Float32Array(N), ht = new Float32Array(N);
    const at = (x, y) => wy(y) * n + wx(x), put = (x, y, t, k) => { const i = at(x, y); v[i] = t; if (k) kind[i] = k; }, run = (x, len, s, c) => hash2(FL(x / len), c, s);
    const field = new Float32Array(N); for (let y = 0; y < m; y++) for (let x = 0; x < n; x++) field[y * n + x] = fbmP(x / n, y / m, 3, 3, S + 5, 2);
    const by = Float32Array.from(field).sort(), hi = by[FL(N * .66)], lo = by[FL(N * .24)]; for (let i = 0; i < N; i++) v[i] = field[i] > hi ? LIT : field[i] < lo ? LOW : MID;   /* the same share of each in every direction */
    /* the lip's line: a slow bend, a rise, and stairs of its own */
    const line = (q, d) => { const u = d / q.w; return q.y + RD(q.rise * (u - .5) + (fbmP(u, .5, 3, 1, q.s, 2) - .5) * 26 + (run(d, 7, q.s, 1) - .5) * 5); };
    for (const q of pl.breaks) {                                             /* first what crumbled out, a soft recess under each lip */
      for (let d = 0; d < q.w; d++) { const u = d / q.w * 2 - 1, e = Math.sqrt(Math.max(0, 1 - u * u)), Y = line(q, d), deep = RD(e * (q.th * 2.2 + 16 * fbmP(d / q.w, .3, 4, 1, q.s + 3, 2)) + (run(d, 6, q.s, 2) - .5) * 4); for (let k = 0; k < deep; k++) put(q.cx - (q.w >> 1) + d, Y + k, LOW); }
    }
    for (const q of pl.breaks) if (q.slump) {                                /* then the earth that came down */
      const d0 = q.w * (.5 + q.sx * .6), x0 = q.cx - q.w / 2 + d0, y0 = line(q, RD(d0)) + 3, wide = q.w * .30 + 14;
      for (let Y = 0; Y < q.h; Y++) { const f = Y / q.h, half = (7 + wide * Math.pow(f, 1.25)) * (f > .80 ? Math.sqrt(Math.max(0, 1 - Math.pow((f - .80) / .20, 2) * .92)) : 1), mid = x0 + q.sx * 26 * f + (run(Y, 11, q.s, 4) - .5) * 4, a = RD(mid - half + (run(Y, 5, q.s, 5) - .5) * 4), b = RD(mid + half + (run(Y, 6, q.s, 6) - .5) * 4);
        const l = a + (b - a) * (.40 + (run(Y, 9, q.s, 7) - .5) * .12), r = b - (b - a) * (.24 + (run(Y, 7, q.s, 8) - .5) * .10); for (let X = a; X < b; X++) put(X, y0 + Y, X < l ? LIT : X >= r ? LOW : MID); }
      const f0 = y0 + q.h; for (let X = -RD(wide * .7); X < wide * .75; X++) if (run(X, 11, q.s, 9) < .72) { const e = RD(4 * Math.pow(Math.abs(X) / wide, 2) * 3), x = RD(x0 + q.sx * 26) + X; put(x, f0 - e, SHADE, KD.UNDER); put(x, f0 - e + 1, SHADE, KD.UNDER); }
      for (let g = 0; g < 1; g++) { const cw = 16 + FL(hash2(g, 11, q.s) * 18), X0 = RD(x0 + q.sx * 14 + (hash2(g, 12, q.s) - .6) * wide * .8), Y0 = y0 + RD(q.h * (.42 + .24 * g)); for (let d = 0; d < cw; d++) { const Y = Y0 + RD(2.5 * Math.sin(d / cw * 4) + d * .12); put(X0 + d, Y, LOW); put(X0 + d, Y + 1, SHADE); } }
    }
    for (const q of pl.breaks) for (let d = 0; d < q.w; d++) {               /* and the lip over both */
      const u = d / q.w * 2 - 1, e = Math.pow(Math.max(0, 1 - u * u), .7), Y = line(q, d), th = RD(e * q.th * (.55 + .9 * run(d, 9, q.s, 10))), X = q.cx - (q.w >> 1) + d;
      if (th < 2) continue; for (let k = 0; k < th; k++) put(X, Y + k, th > 4 && k < th * .5 ? DEEP : SHADE, KD.UNDER);
      if (run(d, 15, q.s, 11) < .7 && Math.abs(u) < .85) { put(X, Y - 1, LIP, KD.TOP); put(X, Y - 2, LIP, KD.TOP); }
    }
    /* roots: two or three together, out from under a lip in the upper part, bent, thicker where they leave the earth */
    pl.breaks.filter(q => q.y > 8 && q.y < 150).slice(0, 4).forEach((q, j) => { for (let g = 0; g < 1 + FL(hash2(j, 33, S) * 2.6); g++) { const d = RD(q.w * (.24 + .16 * j % .5) + g * (5 + 13 * hash2(g + j * 5, 35, S))); let x = q.cx - (q.w >> 1) + d; const y0 = line(q, d) + 1, len = 6 + FL(hash2(g, 34 + j, S) * 21), w = hash2(g, 44 + j, S) < .5 ? -1 : 1; for (let k = 0; k < len; k++) { put(x, y0 + k, LIP, KD.HALF); put(x + 1, y0 + k, k < len * .5 ? LIP : SHADE, KD.HALF); put(x + 2, y0 + k, SHADE, KD.HALF); if (k % 3 === 2 && hash2(k, 54 + j + g, S) < .7) x += k > len * .55 ? -w : w; } } });
    for (let i = 0; i < N; i++) { const t = TONE[v[i]]; tr[i] = t[0]; bd[i] = t[1]; nx[i] = t[2]; ny[i] = t[3]; cv[i] = t[4]; ht[i] = t[5]; }
    /* small stones, in ones and twos, more of them low down */
    for (let q = 0; q < 9; q++) { const cx = 16 + FL(hash2(q, 62, S) * (n - 32)), cy = 24 + FL(Math.sqrt(hash2(q, 61, S)) * (m - 40)); for (let g = 0; g < (hash2(q, 63, S) < .45 ? 2 : 1); g++) {
      const w = 6 + FL(Math.pow(hash2(q, 64 + g, S), 1.6) * 10), h = Math.max(5, RD(w * (.62 + .2 * hash2(q, 66 + g, S)))), X = cx + g * (w + 3), Y = cy + g * 5;
      for (let e = 1; e < w; e++) for (let k = 0; k < 2; k++) { const i = at(X - (w >> 1) + e + k, Y + k), t = TONE[k ? SHADE : DEEP]; tr[i] = t[0]; bd[i] = t[1]; nx[i] = t[2]; ny[i] = t[3]; cv[i] = t[4]; ac[i] = 0; }
      B.boulder((x, y, pn) => { const i = at(x, y); kind[i] = KD.LOOSE; ac[i] = 4; tr[i] = 0; bd[i] = pn === B.TOP ? 3 : pn === B.FRONT ? 2 : 1; nx[i] = pn === B.SIDE ? .28 : -.05; ny[i] = pn === B.TOP ? -.5 : 0; cv[i] = .6; ht[i] = 4; }, X, Y, w, h, S + q * 13 + g, { flat: 0 }); } }
    for (let q = 0; q < 2; q++) T.crumbs({ n, m, tr, bd, ac, nx, ny, cv, ht, kind, wx, wy });
    return { tr, bd, ac, nx, ny, cv, ht, kind };
  }
  C.SOIL = { soilPlan, soilFace };
})(typeof globalThis !== 'undefined' ? globalThis : window);
