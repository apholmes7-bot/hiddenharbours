/* COAST RIG 11, part 1b: THE SOIL FACE (till). A bank of red earth with a few stones, softer than the rock.

   It is laid out like the rock, so its masses are staggered and its beds meet round a corner, and then it is WORN: no cracks, no
   undercuts, no loose blocks, fewer tones, and every corner rounded off by giving each spot the tone most of its neighbours have.
   What is left is big soft lumps. Short SLIP STEPS break them where the skin has cracked and dropped: a thin lit lip that sags in
   the middle, broken shade under it, gone after two or three metres. A few stones stick out, more of them low down. */
(function (root) {
  'use strict';
  const C = root.CoastRig11, P = root.PxLang, T = C && C.STONE, B = C && C.BLOCK;
  if (!T || !B) throw new Error('soil11.js: load stone11.js and block11.js first');
  const { hash2, clamp } = P, FL = Math.floor, RD = Math.round, KD = T.KIND, EDGE = 12;

  function soilPlan(o) {
    const pl = T.makePlan(Object.assign({}, o, { skin: 'soil' })), { n, wy } = pl, S = pl.S = o.seed + T.SKINS.soil.seed * 17 + Math.max(0, T.ASP.indexOf(o.aspect)) * 131; pl.soil = 1; pl.steps = [];
    for (let j = 0; j < 90 && pl.steps.length < 8; j++) { const w = 34 + FL(Math.pow(hash2(j, 21, S), 1.4) * 80), cx = EDGE + (w >> 1) + FL(hash2(j, 22, S) * (n - 2 * EDGE - w)), y = FL(hash2(j, 23, S) * pl.m);
      if (pl.steps.some(t => { const dy = Math.min(wy(t.y - y), wy(y - t.y)); return dy < 22 || Math.abs(t.cx - cx) < (t.w + w) * .4 && dy < 62; })) continue; pl.steps.push({ w, cx, y, s: S + 700 + j * 13, tilt: (hash2(j, 24, S) - .5) * .34, sag: 3 + hash2(j, 25, S) * 8 }); }
    return pl;
  }
  function soilFace(pl, o) {
    const { n, m, wx, wy, S, sk } = pl, N = n * m, f = T.toneFace(pl, { crack: 0, half: 0, loose: 0, mass: o.mass * .62, ledge: 0, form: o.form }), { tr, bd, ac, nx, ny, cv, ht, kind } = f, ms = new Int8Array(N);
    const put = (i, k, t, b, x, y, c, h) => { kind[i] = k; tr[i] = clamp(t, -3, 2); bd[i] = b; nx[i] = x; ny[i] = y; cv[i] = c; ht[i] = h; ac[i] = 0; };
    /* what each spot is, without its dark lines and lit rims: side to the light, front, side away */
    let q = new Int8Array(N); for (let i = 0; i < N; i++) { ms[i] = clamp(tr[i], sk.lo, sk.hi); const pn = nx[i] < -.12 ? 0 : nx[i] > .12 ? 2 : 1; q[i] = kind[i] === KD.UNDER || kind[i] === KD.CRACK || kind[i] === KD.TOP ? -1 : (ms[i] + 3) * 3 + pn; }
    /* worn round: twice, each spot takes the look most of the spots around it have */
    for (const R of [8, 6, 5, 3]) { const out = new Int8Array(N), cnt = new Int32Array(24); for (let y = 0; y < m; y++) { cnt.fill(0); const add = (x, d) => { for (let e = -R; e <= R; e++) { const v = q[wy(y + e) * n + wx(x)]; if (v >= 0) cnt[v] += d; } }; for (let x = -R; x <= R; x++) add(x, 1); for (let x = 0; x < n; x++) { let b = 4, t = -1; for (let v = 0; v < 24; v++) if (cnt[v] > t) { t = cnt[v]; b = v; } out[y * n + x] = b; add(x - R, -1); add(x + R + 1, 1); } } q = out; }
    for (let i = 0; i < N; i++) { const t = ms[i] = FL(q[i] / 3) - 3, pn = q[i] % 3; if (pn === 0) put(i, 0, t, 3, -.30, -.04, .56, 2.6); else if (pn === 2) put(i, 0, t - 1, 2, .10, .02, .48, 1.8); else put(i, 0, t, 2, -.02, -.03, .54, 2.4); }
    for (const t of pl.steps) for (let d = 0; d < t.w; d++) {
      const u = (d + .5) / t.w * 2 - 1, X = wx(t.cx - (t.w >> 1) + d), Y = t.y + RD(t.sag * (1 - u * u) + t.tilt * u * t.w * .5 + (hash2(FL(d / 6), 3, t.s) - .5) * 5), open = clamp((1 - Math.abs(u)) * 3, 0, 1), un = RD((1.8 + 3.8 * open) * (.6 + .7 * hash2(FL(d / 8), 5, t.s)));
      if (hash2(FL(d / 11), 4, t.s) < .84) for (let k = 0; k < un; k++) { const i = wy(Y + k) * n + X; put(i, KD.UNDER, ms[i] - 1, k < un * .5 && open > .5 ? 0 : 1, .02, .3, .34, 1); }
      if (open > .4 && hash2(FL(d / 13), 6, t.s) < .8) for (let k = 1; k < 3; k++) { const i = wy(Y - k) * n + X; put(i, KD.TOP, ms[i], 4, -.05, -.4, .66, 3); }
    }
    /* stones: a few, in ones and twos, more of them low down */
    for (let q = 0; q < 11; q++) {
      const v = Math.sqrt(hash2(q, 51, S)), cx = 14 + FL(hash2(q, 52, S) * (n - 28)), cy = 20 + FL(v * (m - 34)), w = 9 + FL(Math.pow(hash2(q, 53, S), 1.7) * 14), h = RD(w * (.58 + .2 * hash2(q, 54, S)));
      for (let e = 2; e < w; e++) for (let g = 0; g < 2; g++) { const i = wy(cy + g) * n + wx(cx - (w >> 1) + e + g); put(i, KD.UNDER, ms[i] - 1, g ? 1 : 0, .05, .3, .34, 1); }
      B.boulder((x, y, pn) => { const i = wy(y) * n + wx(x); put(i, KD.LOOSE, 0, pn === B.TOP ? 3 : pn === B.FRONT ? 2 : 1, pn === B.SIDE ? .28 : -.05, pn === B.TOP ? -.5 : 0, .6, 4); ac[i] = 4; }, cx, cy, w, h, S + q * 13, { flat: 0 });
    }
    T.crumbs({ n, m, tr, bd, ac, nx, ny, cv, ht, kind, wx, wy });
    T.crumbs({ n, m, tr, bd, ac, nx, ny, cv, ht, kind, wx, wy });
    return { tr, bd, ac, nx, ny, cv, ht, kind };
  }
  C.SOIL = { EDGE, soilPlan, soilFace };
})(typeof globalThis !== 'undefined' ? globalThis : window);
