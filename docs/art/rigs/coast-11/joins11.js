/* COAST RIG 11, part 3: PIECES THAT HIDE THE JOINS. Standing sprites with a foot point, cut from the wall's own stone.

     b = CoastRig11.join('Buttress9', {variant: 0..3, tide: 'dry' | 'wet' | 'awash', mirror: false})
     -> {w, h, pivot: [x, y], albedo, unlit, mask, normal}      four RGBA maps, as the rock kit gives

   Laid out like the rock kit's sheets: 8 columns (variants A to D, then the same four mirrored), 3 rows (dry, wet,
   awash). A and B are two shapes in red-brown, C and D are the same two shapes in tan, so one sheet serves both. A mirrored piece is BUILT mirrored and lit from the same side as the rest; it is not a flipped picture.

   Every piece is made by the wall's own two steps: a plan of noses (planes that look left, out or right, bed by
   bed), and STONE.toneFace, which gives them the wall's tones, lit tops, undercuts and cracks. So a piece wears the
   beds of the face it stands before (rows counted from the brow of a 9 m wall, or down a 6 m wall for Gully6).
   A bed that stands further out is drawn lower on the screen by as much, and what shows between is its top, lit. */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {}, P = root.PxLang, T = C.STONE, B = C.BLOCK;
  if (!T || !B) throw new Error('joins11.js: load stone11.js and block11.js first');
  const { hash2, clamp } = P, FL = Math.floor, RD = Math.round, { FRONT, LEFT, RIGHT, SLOT } = T.PLANE, BEDS = T.BEDS, H0 = 288;
  const bedEnd = (k) => k + 1 < BEDS.length ? BEDS[k + 1].y : H0;

  /* ------------------------------------------------------------------------------------------- a blank */
  function blank(w, h, o) {
    const air = { air: 1, k: -9, nose: -1, kind: FRONT, depth: -9, main: 0, tier: 0, band: 2, mass: 0, tx: 0, ty: 0, s: 1, w: 0, xa: 0, y0: 0, y1: 1, f: 0 };
    const pl = { n: w, m: h, id: new Int16Array(w * h), blocks: [air], lines: BEDS.map(() => new Int16Array(w)), wx: (x) => ((x % w) + w) % w, wy: (y) => ((y % h) + h) % h,
      S: o.seed, sk: T.SKINS[o.skin], skin: o.skin, aspect: 'S', NS: {}, near: (x, y, u, b) => u.k !== b.k || u.level !== b.level };
    pl.at = (x, y) => pl.id[pl.wy(y) * w + pl.wx(x)];
    return pl;
  }
  /* one nose of one bed. planes: [[kind, width] ...] from the left; y0, y1 rows; depth as in stone11; step: rows of
     its own top that show where nothing stands over it */
  function nose(pl, q) {
    const { n, m, id, blocks } = pl, ni = pl.blocks.length, key = 'n' + ni, s = q.seed, list = [], h = q.y1 - q.y0; let x = q.x;
    for (let [kind, w] of q.planes) {
      if (pl.mirror) kind = kind === LEFT ? RIGHT : kind === RIGHT ? LEFT : kind;
      list.push({ k: q.k, level: q.tier || 0, nose: ni, kind, xa: x, w, y0: q.y0, y1: q.y1, main: q.main == null ? BEDS[q.k].main : q.main, f: q.f || 0, s: s + list.length * 37, lean: 0, run: 5 + FL(hash2(2, 3, s) * 8), depth: q.depth + (kind === FRONT ? .5 : 0), step: q.step || 0, tops: q.tops || 0 });
      x += w;
    }
    const total = x - q.x, lean = q.lean == null ? 6 : q.lean, amp = h > 20 ? 2 : 1;
    const E = (j, y) => { const v = (y - q.y0) / h - .5, u = j / list.length * 2 - 1; return (j < list.length ? list[j].xa : q.x + total) + RD(u * lean * v + (j && j < list.length ? (hash2(j, 4, s) - .5) * 14 * v : 0)) + T.jag(y, s + j * 37, 5 + j % 3 * 2, amp); };
    const st = 5 + FL(hash2(3, 3, s) * 7), first = blocks.length; for (const b of list) blocks.push(b);
    pl.NS[key] = list.map((_, i) => first + i);
    for (let y = q.y0 - 8; y < q.y1 + 6; y++) {
      const e = []; for (let j = 0; j <= list.length; j++) { e.push(E(j, y)); if (j && e[j] < e[j - 1] + 2) e[j] = e[j - 1] + 2; }
      for (let j = 0; j < list.length; j++) for (let X = e[j]; X < e[j + 1]; X++) {
        const side = list[j].kind, inL = X - e[0], inR = e[list.length] - 1 - X, cl = q.cut == null ? 1 : q.cut;
        let top = q.y0 + RD((hash2(FL(X / st), 6, s) - .5) * 5);
        /* the ends of a top fall away in stairs */
        if (cl) { const L = Math.min(list[0].w, 18) * .8, R = Math.min(list[list.length - 1].w, 18) * .8; if (inL < L) top += RD((1 - FL(inL / 3) * 3 / L) * 7 * cl * hash2(7, 7, s) + 1); if (inR < R) top += RD((1 - FL(inR / 3) * 3 / R) * 9 * cl * hash2(8, 7, s) + 1); }
        const bot = q.y1 + (q.last ? RD((hash2(FL(X / 7), 8, s) - .6) * 5) - (Math.min(inL, inR) < 5 ? 2 : 0) : 3);
        if (y < top || y >= bot || X < 2 || X >= n - 2 || y < 1 || y >= m - 1) continue;
        id[y * n + X] = first + j;
      }
    }
    return ni;
  }

  /* --------------------------------------------------------------------------------------------- the forms
     each: cell, foot row, variants, and build(pl, o) that lays noses, then optionally dress(im) for what lies in front */
  const PAD = 7;                                                            /* clear cell each side: builders lay out inside it */
  const mirrorX = (pl, x, w) => pl.mirror ? pl.n - PAD - x - w : x + PAD;
  const addNose = (pl, q) => { const w = q.planes.reduce((v, p) => v + p[1], 0); return nose(pl, Object.assign({}, q, { x: mirrorX(pl, q.x, w), planes: pl.mirror ? q.planes.slice().reverse() : q.planes })); };

  /* a nose of rock standing out from the wall: a CLUSTER of two or three columns of unlike height and width, the way
     the wall's own noses stack. The tallest comes furthest forward. Each column is cut at its own few bed lines, and
     each piece of it slides a little aside and comes a little forward toward the foot, so no line rings the whole nose */
  function buttress(H, shape) {
    return function (pl, o) {
      const s = o.seed, r = (a, b) => hash2(a, b, s), n = pl.n - 2 * PAD, r0 = H0 - H, prow = shape(o.variant), out = Math.min(38, RD(12 + H * .09)), lines = BEDS.filter(b => b.main && b.y > r0 + 26).map(b => b.y - r0);
      const midW = n * (prow ? .56 : .62), cx = n * (.5 + (r(1, 1) - .5) * .12), cols = [], tallSide = r(2, 2) < .5 ? 0 : 1;
      for (const sd of [0, 1]) { const w = n * (.30 + .12 * r(sd, 3)), hh = (sd === tallSide ? .60 + .2 * r(sd, 4) : .26 + .24 * r(sd, 4)); cols.push({ w, x: sd ? cx + midW * .5 - w * .42 : cx - midW * .5 - w * .58, top: lines.concat(0).reduce((v, y) => Math.abs(y - H * (1 - hh)) < Math.abs(v - H * (1 - hh)) ? y : v, H * .5), out: out - 6 - FL(r(sd, 5) * 6), sd, s: s + 300 + sd * 40 }); }
      cols.push({ w: midW, x: cx - midW / 2, top: 0, out, sd: 2, s });
      cols.forEach((c, ci) => {
        const R = (a, b) => hash2(a, b, c.s), cuts = [c.top]; for (const y of lines) if (y > c.top + 34 && y < H - 24 && (R(y, 1) < .56 || y - cuts[cuts.length - 1] > 98)) cuts.push(y); cuts.push(H);
        const T0 = cuts.length - 1; let prev = RD(c.out * (c.top / H) * .8);
        for (let i = 0; i < T0; i++) {
          const v = T0 > 1 ? (i + 1) / T0 : 1, last = i === T0 - 1, D = Math.max(prev + (i ? 4 : 0), RD(c.out * (.12 + .88 * v))), grow = c.sd === 2 ? .56 + .44 * v : .74 + .26 * v, w = RD(c.w * grow + (R(i, 6) - .5) * 12), x = clamp(RD(c.x + (c.w - w) * (.5 + (R(i, 7) - .5) * 1.1) + (R(i, 11) - .5) * 9), 4, n - 9 - w);
          const kk = Math.max(0, BEDS.findIndex(b => b.main && b.y - r0 >= cuts[i])), a = R(i, 8), e = R(i, 9);
          const planes = c.sd === 0 ? [[LEFT, RD(w * (.35 + .25 * a))], [FRONT, w - RD(w * (.35 + .25 * a))]] : c.sd === 1 ? [[FRONT, RD(w * (.4 + .2 * a))], [RIGHT, w - RD(w * (.4 + .2 * a))]]
            : prow ? [[LEFT, RD(w * (.40 + .2 * a))], [RIGHT, w - RD(w * (.40 + .2 * a))]] : [[LEFT, RD(w * (.16 + .2 * a))], [FRONT, w - RD(w * (.16 + .2 * a)) - RD(w * (.18 + .16 * e))], [RIGHT, RD(w * (.18 + .16 * e))]];
          addNose(pl, { k: kk, tier: ci * 10 + i, main: 1, x, y0: cuts[i] + prev, y1: cuts[i + 1] + D, planes, depth: (c.sd === 2 ? 5 : 1.5) + i * .4, step: i ? Math.max(4, D - prev) : 9, tops: 1, f: (c.sd === 2 ? .14 : -.10) + .5 * (R(i, 10) - .5), seed: c.s + i * 211, lean: 4, last, cut: i ? 1 : 1.8 });
          prev = D;
        }
      });
      return { foot: H + out };
    };
  }
  /* a cut in the wall: two flanks turned to each other, a dark throat, washed soil down it, rubble in its mouth */
  function gully(H) {
    return function (pl, o) {
      const s = o.seed, r = (a, b) => hash2(a, b, s), n = pl.n - 2 * PAD, cx = n / 2; let mid = cx + (r(1, 1) - .5) * 10; const mids = [];
      for (let k = 0; k < BEDS.length; k++) {
        const ya = BEDS[k].y, yb = Math.min(H, bedEnd(k)); if (yb - ya < 10) continue;
        const v = yb / H, thin = !BEDS[k].main; mid += (r(k, 2) - .5) * 9;
        const gap = 17 + 21 * v + (r(k, 3) - .5) * 9, last = yb === H, gl = RD(mid - gap / 2), gr = RD(mid + gap / 2);
        mids.push([ya, yb, gl, gr]);
        addNose(pl, { k, x: gl - 5, y0: ya, y1: yb, planes: [[SLOT, gr - gl + 10]], depth: -4, f: -.4, seed: s + k * 97 + 3, cut: 0, last });
        const wl = RD(gl - 9 - r(k, 4) * 13), wr = RD(n - 13 - gr - r(k, 5) * 11), D = thin ? -1 : 1.5 + r(k, 6) * 2;
        const pl1 = RD(wl * (.42 + .2 * r(k, 7))), pr1 = RD(wr * (.40 + .2 * r(k, 8)));
        addNose(pl, { k, x: gl - wl, y0: ya, y1: yb, planes: [[FRONT, wl - pl1], [RIGHT, pl1]], depth: D, step: 6, f: .1 * r(k, 9), seed: s + k * 97 + 11, cut: 0, last });
        addNose(pl, { k, x: gr, y0: ya, y1: yb, planes: [[LEFT, pr1], [FRONT, wr - pr1]], depth: D - .4, step: 6, f: .1 * r(k, 10), seed: s + k * 97 + 23, cut: 0, last });
      }
      const at = (y) => { const m = mids.find(q => y < q[1]) || mids[mids.length - 1]; return m; };
      return { foot: H + 22, dress(im) {
        /* washed soil: a tongue that leaves the throat's dark back open here and there, and spreads at the mouth */
        const f0 = H + 14, sy = RD(H * .16);
        for (let y = sy; y < f0; y++) { const [, , a, b] = at(Math.min(y, H - 1)), v = (y - sy) / (f0 - sy), wv = (b - a) * (.34 + .5 * v) + Math.max(0, v - .72) * n * 1.1, c = (a + b) / 2 + T.jag(y, s + 5, 13, 3), x0 = RD(c - wv / 2) + T.jag(y, s + 6, 6, 3), x1 = RD(c + wv / 2) + T.jag(y, s + 7, 7, 3);
          for (let x = x0; x < x1; x++) { const u = (x - x0) / (x1 - x0), w2 = P.fbmP(x / 64, y / 96, 3, 4, s + 8, 2); im.soil(mirrorX(pl, x, 1), y, u > .78 || (w2 < .36 && v < .7) ? 1 : u < .3 && w2 > .5 ? 3 : 2); } }
        im.heap(mirrorX(pl, RD((at(H - 1)[2] + at(H - 1)[3]) / 2), 0), H + 22, RD(n * .80), 30, { big: 34, min: 11, fan: 1, seed: s + 50 });
        for (let q = 0; q < 3; q++) { const y = RD(H * (.34 + .5 * r(q, 24))), m = at(y); im.boulder(mirrorX(pl, RD(m[2] + (m[3] - m[2]) * (.35 + .4 * r(q, 20))), 0), y, 8 + FL(r(q, 21) * 8), 6 + FL(r(q, 22) * 5), s + 60 + q); }
      } };
    };
  }
  /* where the cliff comes down to the beach: each bed runs a little further than the one over it, then the last blocks */
  function runEnd(pl, o) {
    const s = o.seed, r = (a, b) => hash2(a, b, s), n = pl.n - 2 * PAD, end = n - 8; let X = RD(26 + r(1, 1) * 14); const ends = []; let sum = 0; const inc = BEDS.map((b, k) => k ? (b.main ? .5 + r(k, 2) : .12) : 0); inc.forEach(v => sum += v);
    for (let k = 0; k < BEDS.length; k++) { X += inc[k] / sum * (end - 34 - 14); ends.push(RD(X)); }
    for (let k = 0; k < BEDS.length; k++) {
      const ya = BEDS[k].y, yb = bedEnd(k), last = k === BEDS.length - 1, thin = !BEDS[k].main; let x = 2 + FL(r(k, 3) * 12), q = 0;
      const wEnd = ends[k];
      while (x < wEnd - 6) {
        let w = 38 + FL(r(k * 7 + q, 4) * 34); if (wEnd - x - w < 26) w = wEnd - x; const tail = x + w >= wEnd - 1;
        const a = RD(w * (.18 + .2 * r(q, k + 20))), c = RD(w * (tail ? .34 + .12 * r(q, k + 30) : .16 + .16 * r(q, k + 30)));
        const D = (thin ? -1.5 : BEDS[k].depth * .8) + (r(q, k + 40) - .4) * 3 + (tail ? 1.5 : 0);
        addNose(pl, { k, x, y0: ya - (tail && k ? 3 + FL(r(q, k) * 4) : 0), y1: yb, planes: w < 24 ? [[FRONT, w - 8], [RIGHT, 8]] : [[LEFT, a], [FRONT, w - a - c], [RIGHT, c]], depth: D, step: 7 + FL(r(q, k + 50) * 3), f: (r(q, k + 60) - .45) * .5 + (tail ? .15 : 0), seed: s + k * 131 + q * 17, last, cut: tail ? 1.5 : .5, lean: 5 });
        x += w; q++;
      }
    }
    return { foot: H0 + 6, dress(im) { const e = ends[7]; im.heap(mirrorX(pl, e + 4, 0), H0 + 6, 64, 18, { big: 34, min: 12, seed: s + 70 }); for (let k = 2; k < 7; k += 2) im.boulder(mirrorX(pl, ends[k - 1] + 9, 0), BEDS[k].y + 5, 13 + FL(r(k, 80) * 8), 9 + FL(r(k, 81) * 5), s + 90 + k); } };
  }

  const two = (v) => v % 2 === 1;                                           /* A and C are the blunt nose, B and D the prow */
  const FORMS = {
    Buttress3: { cell: [116, 128], seed: 2203, build: buttress(99, two), role: 'buttress', height: 3 },
    Buttress6: { cell: [144, 220], seed: 2219, build: buttress(185, two), role: 'buttress', height: 6 },
    Buttress9: { cell: [168, 334], seed: 2237, build: buttress(288, two), role: 'buttress', height: 9 },
    Gully6: { cell: [124, 214], seed: 2309, build: gully(189), role: 'gully', height: 6 },
    Gully9: { cell: [136, 312], seed: 2333, build: gully(288), role: 'gully', height: 9 },
    RunEnd: { cell: [192, 296], end: 1, seed: 2411, build: runEnd, role: 'run end', height: 9 },
  };

  /* ------------------------------------------------------------------------------------------ the picture */
  const LUTS = () => C.LUT || (C.LUT = {});
  const K = (() => { const v = [-.55, -.66, .52], L = Math.hypot(...v); return v.map(q => q / L); })();
  function image(pl, o) {
    const N = pl.n * pl.m, sk = T.SKINS[o.skin], f = T.toneFace(pl, { crack: .4, half: .55, loose: 0, ledge: 1.15 });
    const a = new Uint8Array(N), base = new Uint8Array(N), acc = new Int8Array(N).fill(-1), rgb = new Int32Array(N).fill(-1);
    for (let i = 0; i < N; i++) { a[i] = pl.id[i] > 0 ? 1 : 0; base[i] = sk.rock === 'till' ? 6 : 0; }
    const inb = (x, y) => x >= 1 && y >= 1 && x < pl.n - 1 && y < pl.m - 1;
    const im = { n: pl.n, m: pl.m, f, a, base, acc, rgb, inb,
      set(x, y, bs, tr, bd, nx, ny, cv, ht) { if (!inb(x, y)) return; const i = y * pl.n + x; a[i] = 1; base[i] = bs; f.tr[i] = clamp(tr, -3, 2); f.bd[i] = bd; f.nx[i] = nx; f.ny[i] = ny; f.cv[i] = cv; if (ht != null) f.ht[i] = ht; rgb[i] = -1; },
      soil(x, y, v) { im.set(x, y, 6, v === 3 ? 1 : v === 2 ? 0 : -1, v === 1 ? 1 : 2, v === 3 ? -.2 : v === 1 ? .3 : 0, -.1, .5, 0); },
      stone(tier) { return (x, y, p) => { const t = sk.rock === 'till' ? 6 : 0; p === B.TOP ? im.set(x, y, t, tier + 1, sk.lit, -.05, -.62, .7, 5) : p === B.FRONT ? im.set(x, y, t, tier, 2, -.03, 0, .55, 4) : p === B.SIDE ? im.set(x, y, t, tier - 1, 2, .3, .05, .46, 3) : im.set(x, y, t, tier - 1, p === B.CRACK ? 0 : 1, .1, .2, .32, 3); }; },
      tier: (s) => clamp(RD(sk.tier + (hash2(s, 3, 77) - .5) * 1.6), sk.lo, sk.hi),
      foot(x0, w, y) { for (let x = 0; x < w; x++) for (let k = 0; k < 2; k++) { const X = x0 + x + 1 + k; if (inb(X, y + k) && a[(y + k) * pl.n + X]) im.set(X, y + k, base[(y + k) * pl.n + X], im.f.tr[(y + k) * pl.n + X] - 1, 1, .1, .2, .3); } },
      boulder(cx, foot, w, h, s) { im.foot(cx - (w >> 1) + 1, w - 1, foot); B.boulder(im.stone(im.tier(s)), cx, foot, w, h, s); },
      heap(cx, foot, w, deep, q) { B.heap((x, y, p, k, s) => im.stone(im.tier(s))(x, y, p), cx, foot, w, deep, q.seed, q); } };
    return im;
  }
  /* the shade a piece keeps against what it stands before: a few opaque pixels down its right edge, and its toe */
  function seat(im, s) {
    const { n, m, a, f } = im, b0 = new Uint8Array(a);
    for (let y = 0; y < m; y++) { let x = n - 1; while (x > 0 && !b0[y * n + x]) x--; if (x <= 0) continue; const w = 3 + T.jag(y, s, 8, 1.4), tr = f.tr[y * n + x], bs = im.base[y * n + x]; for (let q = 1; q <= w; q++) im.set(x + q, y, bs, Math.min(tr, 0) - 1, q < w ? 0 : 1, .42, .1, .3, -2); }
    for (let x = 0; x < n; x++) { let y = m - 1; while (y > 0 && !a[y * n + x]) y--; if (y <= 0) continue; for (let q = 0; q < 2; q++) { const i = (y - q) * n + x; if (!a[i]) break; f.bd[i] = Math.max(0, f.bd[i] - (q ? 1 : 2)); f.cv[i] = .3; } }
  }
  const mix = (a, b, t) => [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t];
  function maps(im, o, foot) {
    const { n, m, a, f, base, rgb } = im, N = n * m, lut = LUTS()[o.skin], g = () => new Uint8ClampedArray(N * 4), out = { albedo: g(), unlit: g(), mask: g(), normal: g() };
    if (!lut) throw new Error('coast-11: no colour table for ' + o.skin);
    const wet = o.tide === 'dry' ? -1 : foot - 46, cut = o.tide === 'awash' ? foot - 13 : m;
    let d0 = 1e9, d1 = -1e9; for (let i = 0; i < N; i++) if (a[i]) { d0 = Math.min(d0, f.ht[i]); d1 = Math.max(d1, f.ht[i]); }
    for (let i = 0; i < N; i++) {
      if (!a[i]) continue; const x = i % n, y = FL(i / n), p = i * 4, L = Math.hypot(f.nx[i], f.ny[i], 1), nx = f.nx[i] / L, ny = f.ny[i] / L, nz = 1 / L, nl = nx * K[0] + ny * K[1] + nz * K[2];
      const st = RD((hash2(FL(x / 9), 1, o.seed + 7) - .5) * 9), sea = cut + RD((hash2(FL(x / 11), 2, o.seed + 7) - .5) * 4);
      if (y >= sea) continue;
      let c; if (rgb[i] >= 0) c = [rgb[i] >> 16, rgb[i] >> 8 & 255, rgb[i] & 255]; else { const bd = clamp(f.bd[i] + (nl > .74 ? 1 : nl < .40 ? -1 : 0), 0, 4), q = ((base[i] + f.tr[i] + 3) * lut.w + bd) * 4; c = [lut.d[q], lut.d[q + 1], lut.d[q + 2]]; }
      if (wet > 0 && y > wet + st) c = mix(mix(c, [58, 74, 82], .24), [0, 0, 0], .16);
      if (y >= sea - 2) c = mix(c, [24, 34, 40], .6);
      const b3 = nl > .74 ? 1.24 : nl < .40 ? .76 : 1; for (let k = 0; k < 3; k++) { out.albedo[p + k] = c[k]; out.unlit[p + k] = c[k] / b3; }
      out.mask[p] = b3 > 1 ? 224 : b3 < 1 ? 56 : 144; out.mask[p + 1] = RD(clamp(-ny, 0, 1) * 160); out.mask[p + 2] = RD(40 + 200 * (f.ht[i] - d0) / Math.max(1, d1 - d0)); 
      out.normal[p] = RD(127.5 + nx * 127.5); out.normal[p + 1] = RD(127.5 - ny * 127.5); out.normal[p + 2] = RD(127.5 + nz * 127.5);
      out.albedo[p + 3] = out.unlit[p + 3] = out.mask[p + 3] = out.normal[p + 3] = 255;
    }
    return out;
  }
  let last = {};
  function join(form, o) {
    const F = FORMS[form]; if (!F) throw new Error('coast-11: no join piece ' + form);
    o = Object.assign({ variant: 0, tide: 'dry', mirror: false }, o || {}); o.skin = o.skin || (o.variant < 2 ? 'red' : 'tan'); o.seed = F.seed + o.variant % 2 * 389;
    const [w, h] = F.cell, key = [form, o.variant, o.skin, !!o.mirror].join();
    if (last.key !== key) {                                                /* the three tide rows share one drawing */
      const pl = blank(w, h, o); pl.mirror = !!o.mirror;
      const r = F.build(pl, o), im = image(pl, o); if (r.dress) r.dress(im); seat(im, o.seed + 3); last = { key, r, im };
    }
    const { r, im } = last;
    return Object.assign({ form, w, h, pivot: [w / 2, r.foot], skin: o.skin }, maps(im, o, r.foot));
  }
  C.JOINS = { FORMS, blank, nose, image, seat, maps }; C.join = join;
})(typeof globalThis !== 'undefined' ? globalThis : window);
