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

  /* a nose of rock standing out from the wall, and BROKEN: never one post. The tall part is two masses side by side, one of which
     has lost its shoulder and starts a good way down; lower stumps lean on the sides. Each mass is cut at its own heights, each
     piece slides aside and comes forward toward the foot, and what came off lies in a heap on one side */
  function buttress(H, shape) {
    return function (pl, o) {
      const s = o.seed, r = (a, b) => hash2(a, b, s), n = pl.n - 2 * PAD, r0 = H0 - H, prow = shape(o.variant), out = Math.min(38, RD(12 + H * .09)), lines = BEDS.filter(b => b.main && b.y > r0 + 26).map(b => b.y - r0);
      const tall = H > 150, hi = o.variant % 2, midW = n * (prow ? .60 : .66), cx = n * (.5 + (hi ? -.03 : .03)), cols = [], near = (y) => lines.concat(0).reduce((v, q) => Math.abs(q - y) < Math.abs(v - y) ? q : v, 1e4);
      const stump = (sd, hh, w) => cols.push({ w, x: sd ? cx + midW * .5 - w * .46 : cx - midW * .5 - w * .54, top: near(H * (1 - hh)), out: out - 7 - FL(r(sd, 5) * 5), sd, s: s + 300 + sd * 40 });
      stump(hi, tall ? .52 + .14 * r(1, 4) : .55, n * (.30 + .08 * r(0, 3))); stump(1 - hi, tall ? .20 + .12 * r(2, 4) : .34, n * (.34 + .08 * r(1, 3)));
      const a0 = cx - midW / 2, wa = midW * (.62 + .08 * r(3, 3)), wb = midW * (.60 + .06 * r(4, 3));
      /* the broken half first, the whole half before it; which side is which goes by variant */
      cols.push({ w: wb, x: hi ? a0 : a0 + midW - wb, top: tall ? Math.max(34, near(H * (.12 + .16 * r(5, 3)))) : RD(H * .22), out: out - 3, sd: hi ? 0 : 1, big: 1, s: s + 17 });
      cols.push({ w: wa, x: hi ? a0 + midW - wa : a0, top: 0, out, sd: hi ? 3 : 2, big: 1, s });
      cols.forEach((c, ci) => {
        const R = (a, b) => hash2(a, b, c.s), cuts = [c.top], own = lines.map(y => y + RD((R(y, 14) - .5) * 26)); for (const y of own) if (y > c.top + 30 && y < H - 22 && (R(y, 1) < .62 || y - cuts[cuts.length - 1] > 84)) cuts.push(y); cuts.push(H);
        const T0 = cuts.length - 1; let prev = RD(c.out * (c.top / H) * .8), px = null, pw = 0;
        for (let i = 0; i < T0; i++) {
          const v = T0 > 1 ? (i + 1) / T0 : 1, last = i === T0 - 1, D = Math.max(prev + (i ? 5 : 0), RD(c.out * (.12 + .88 * v))), grow = c.big ? .80 + .20 * v : .74 + .26 * v, w = RD(c.w * grow * (.90 + .20 * R(i, 6))), way = (i % 2 ? 1 : -1) * (R(1, 13) < .5 ? 1 : -1);
          let x = clamp(RD(c.x + (c.w - w) * (.5 + (R(i, 7) - .5) * .8) + way * (2 + R(i, 11) * 6)), 4, n - 9 - w); if (px !== null) { x = clamp(x, px - 15, px + 15); } px = x; pw = w;
          const kk = Math.max(0, BEDS.findIndex(b => b.main && b.y - r0 >= cuts[i] - 13)), a = R(i, 8), e = R(i, 9), lw = RD(w * (.22 + .30 * a)), rw = RD(w * (.24 + .28 * e));
          const planes = c.sd === 0 ? [[LEFT, lw], [FRONT, w - lw]] : c.sd === 1 ? [[FRONT, w - rw], [RIGHT, rw]] : prow && R(i, 12) < .7 ? [[LEFT, RD(w * (.40 + .2 * a))], [RIGHT, w - RD(w * (.40 + .2 * a))]] : c.sd === 3 && R(i, 12) < .5 ? [[LEFT, lw], [FRONT, w - lw]] : [[LEFT, lw], [FRONT, w - lw - RD(rw * .8)], [RIGHT, RD(rw * .8)]];
          addNose(pl, { k: kk, tier: ci * 10 + i, main: 1, x, y0: cuts[i] + prev, y1: cuts[i + 1] + D, planes, depth: (c.big ? 5 : 1.5) + i * .4, step: i ? Math.max(4, D - prev) : 9, tops: 1, f: (c.big ? .14 : -.10) + .6 * (R(i, 10) - .5), seed: c.s + i * 211, lean: 3 + R(i, 15) * 7, last, cut: i ? 1 + R(i, 16) * 1.4 : 2.8 });
          prev = D;
        }
      });
      return { foot: H + out, dress(im) {                                   /* what fell: a low heap under the broken side, a block or two apart from it */
        const sd = hi ? 0 : 1, fx = RD(sd ? cx + midW * .5 + n * .02 : cx - midW * .5 - n * .02), big = RD(n * (tall ? .17 : .15));
        im.heap(mirrorX(pl, fx, 0), H + out + 3, RD(n * (tall ? .42 : .38)), RD(H * .06) + 9, { big, min: 13, seed: s + 70 });
        if (tall) im.boulder(mirrorX(pl, RD(sd ? cx - midW * .34 : cx + midW * .34), 0), H + out + 4, 15 + FL(r(1, 30) * 8), 10 + FL(r(1, 31) * 4), s + 81);
      } };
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

  /* an outside corner: two walls that meet, and the arris between them has broken again and again. Every bed-high piece sits a little
     out or back of the one above it, the arris steps left and right with it, one shoulder is gone near the top, and what fell lies at
     the foot. Each wall keeps its own cuts, so no line rings the corner */
  function cornerOut(pl, o) {
    const s = o.seed, r = (a, b) => hash2(a, b, s), n = pl.n - 2 * PAD, out = 20, ends = BEDS.filter(b => b.main && b.y).map(b => b.y), used = [], ar = (y) => n * .50 + (r(FL(y / 58), 9) - .5) * 15;
    for (const sd of [1, 0]) {                                              /* the wall that looks away from the light first, then the lit one over it */
      const R = (a, b) => hash2(a, b, s + 40 + sd * 90), cuts = [sd === o.variant % 2 ? RD(H0 * (.10 + .06 * R(1, 1))) : 0]; for (const y of ends) { const Y = RD(y + (R(y, 2) - .5) * 26); if (Y - cuts[cuts.length - 1] > 30 && Y < H0 - 24 && (R(y, 3) < .72 || Y - cuts[cuts.length - 1] > 70) && used.every(q => Math.abs(q - Y) > 9)) { cuts.push(Y); used.push(Y); } } cuts.push(H0);
      const T0 = cuts.length - 1; let prev = RD(out * cuts[0] / H0 * .8);
      for (let i = 0; i < T0; i++) {
        const ya = cuts[i], yb = cuts[i + 1], v = yb / H0, last = i === T0 - 1, D = last ? out : Math.max(prev + 2, RD(out * v * .9)), A = RD(ar((ya + yb) / 2)), w = RD(n * (.36 + .12 * R(i, 5) + .05 * v)), c = RD(w * (.34 + .26 * R(i, 6))), k = Math.max(0, BEDS.findIndex(q => q.main && q.y >= ya - 13));
        const planes = sd ? (R(i, 7) < .55 ? [[RIGHT, w - c], [FRONT, c]] : [[FRONT, RD(c * .6)], [RIGHT, w - RD(c * .6)]]) : (R(i, 7) < .5 ? [[LEFT, c], [FRONT, w - c]] : [[FRONT, w - c], [LEFT, c]]);
        addNose(pl, { k, x: clamp(sd ? A - 4 : A - w + 4, 3, n - 6 - w), y0: ya + prev, y1: yb + D, planes, tier: i + sd * 10, main: 1, depth: 4 + i * .3 - sd * .2, step: i ? Math.max(4, D - prev + 2) : 8, tops: 1, f: .7 * (R(i, 8) - .5), seed: s + 300 * sd + i * 131, lean: 3 + R(i, 9) * 6, last, cut: i ? .5 + R(i, 10) : 1.8 }); prev = D;
      }
    }
    return { foot: H0 + out, dress(im) { im.heap(mirrorX(pl, RD(n * .66), 0), H0 + out + 2, RD(n * .56), 18, { big: 27, min: 12, seed: s + 41 }); } };
  }
  /* an inside corner: two walls turned to each other over one narrow dark cleft that closes here and there */
  function cornerIn(pl, o) {
    const s = o.seed, r = (a, b) => hash2(a, b, s), n = pl.n - 2 * PAD; let mid = n / 2 + (r(1, 1) - .5) * 8;
    for (let k = 0; k < BEDS.length; k++) {
      const ya = BEDS[k].y, yb = bedEnd(k), last = k === BEDS.length - 1, thin = !BEDS[k].main; mid += (r(k, 2) - .5) * 8;
      const gap = 5 + FL(r(k, 3) * 8), gl = RD(mid - gap / 2), gr = gl + gap, wl = RD(gl - 6 - r(k, 4) * 14), wr = RD(n - 10 - gr - r(k, 5) * 12), pa = RD(wl * (.44 + .22 * r(k, 7))), pb = RD(wr * (.42 + .22 * r(k, 8))), D = thin ? -1 : 1.2 + r(k, 6) * 2;
      addNose(pl, { k, x: gl - 4, y0: ya, y1: yb, planes: [[SLOT, gap + 8]], depth: -4, f: -.4, seed: s + k * 97 + 3, cut: 0, last });
      addNose(pl, { k, x: gl - wl, y0: ya, y1: yb, planes: [[FRONT, wl - pa], [RIGHT, pa]], depth: D, step: 6, f: .1 * r(k, 9), seed: s + k * 97 + 11, cut: 0, last });
      addNose(pl, { k, x: gr, y0: ya, y1: yb, planes: [[LEFT, pb], [FRONT, wr - pb]], depth: D - .4, step: 6, f: .1 * r(k, 10), seed: s + k * 97 + 23, cut: 0, last });
    }
    return { foot: H0 + 14, dress(im) { im.heap(mirrorX(pl, RD(mid), 0), H0 + 14, RD(n * .52), 20, { big: 28, min: 10, fan: 1, seed: s + 50 }); } };
  }
  /* turf and soil that have let go at the brow and come down over the face: a bite of bare soil at the top, a narrow ragged
     chute, then a cone of earth against the wall with stones at its foot and torn rafts of turf riding on it */
  function slump(pl, o) {
    const s = o.seed, r = (a, b) => hash2(a, b, s), n = pl.n - 2 * PAD, foot = H0 + 24, c0 = n * (.47 + .08 * r(1, 2)), bite = 40 + 16 * r(1, 3), neck = H0 * (.40 + .10 * r(1, 4));
    const mid = (y) => c0 + (r(2, 1) - .5) * 30 * Math.sin(y / foot * 3.1) + T.jag(y, s + 1, 19, 5);
    const half = (y, sd) => { const g = T.jag(y, s + 3 + sd, 6, 4) + T.jag(y, s + 5 + sd, 17, 6), b = 13 + 5 * r(1, 5); if (y < neck) { const q = clamp(1 - y / (bite * 1.9), 0, 1); return b + n * .30 * q * q * (3 - 2 * q) + g * .8; } const v = (y - neck) / (foot - neck); return b + (n * (sd ? .50 : .46) - b - 8) * Math.pow(v, 1.12) + g * (1 - v * .5); };
    return { foot, dress(im) {
      /* a mirrored slump is lit from the same side as the rest, so its light and shade change places */
      const soil = (x, y, v) => { v = pl.mirror ? 4 - v : v; im.set(mirrorX(pl, x, 1), y, 6, v === 3 ? 1 : v === 2 ? 0 : -1, 2, v === 3 ? -.2 : v === 1 ? .1 : 0, -.1, .5, 0); };
      for (let y = 3; y < foot; y++) { const m = mid(y), x0 = Math.max(2, RD(m - half(y, 0))), x1 = Math.min(n - 7, RD(m + half(y, 1))), v = clamp((y - neck) / (foot - neck), 0, 1), ea = T.jag(y, s + 11, 5, 3), eb = T.jag(y, s + 12, 7, 3), w = x1 - x0;
        const a = x0 + w * (y < bite ? .22 : .16 + .12 * v + .10 * Math.sin(y / 31 + s)) + ea, z = x0 + w * (y < bite ? .74 : .72 - .06 * v + .09 * Math.sin(y / 27 + s * 3)) + eb;
        for (let x = x0; x < x1; x++) { const e = Math.min(x - x0, x1 - x); if (foot - y < 9 - e * .5 + T.jag(x, s + 13, 6, 2)) continue; soil(x, y, x < a ? 3 : x > z ? 1 : 2); } }
      /* the brow's own shade over the bite, and slip steps across the cone */
      const dark = (x, y, k) => { const X = mirrorX(pl, x, 1); if (im.inb(X, y) && im.a[y * pl.n + X]) im.set(X, y, 6, -1, k ? 1 : 0, .02, .3, .32, -1); };
      for (let x = 0; x < n; x++) { const t = 3 + RD(3 + T.jag(x, s + 14, 7, 3)); for (let y = 3; y < 3 + t; y++) dark(x, y, y > t * .6 + 3); }
      for (let q = 0; q < 4; q++) { const v = [.34, .52, .70, .84][q] + (r(q, 40) - .5) * .06, y = RD(foot * v), h2 = half(y, 0), w = RD(clamp(h2 * (.8 + .5 * r(q, 41)), 16, 58)), cx = RD(mid(y) + (r(q, 42) - .5) * h2 * .9), sag = 3 + r(q, 43) * 5; for (let d = 0; d < w; d++) { const u = (d + .5) / w * 2 - 1, Y = y + RD(sag * (1 - u * u) + (hash2(FL(d / 5), q, s + 15) - .5) * 3), t = RD(1.5 + 2.6 * (1 - Math.abs(u))); for (let k = 0; k < t; k++) dark(cx - (w >> 1) + d, Y + k, k > 1); if (Math.abs(u) < .75 && hash2(FL(d / 9), q, s + 16) < .75) for (let k = 1; k < 3; k++) { const X = mirrorX(pl, cx - (w >> 1) + d, 1); if (im.inb(X, Y - k) && im.a[(Y - k) * pl.n + X]) im.set(X, Y - k, 6, 1, 3, -.05, -.4, .6, 1); } } }
      /* rafts of turf: a flat green top seen from above, torn, its long grass hanging over the lower side */
      const G = C.LIP_SEASONS[o.season || 'summer'].grass, col = G.map(h => parseInt(h.slice(1), 16)), px = (X, Y, k) => { if (!im.inb(X, Y)) return; im.set(X, Y, 6, 0, 2, -.04, -.12, .6, 6); im.rgb[Y * pl.n + X] = col[k]; };
      const raft = (cx, y, w, top, h, q) => { const X0 = mirrorX(pl, RD(cx), 0) - (w >> 1), tip = (r(q, 50) - .5) * 9; for (let x = 0; x < w; x++) { const u = (x + .5) / w * 2 - 1, t = RD(top * Math.pow(1 - Math.pow(Math.abs(u), 3), .6) + T.jag(x, s + q, 5, 3)); for (let k = 0; k < t; k++) px(X0 + x, y - k + RD(tip * u), k > t - 3 ? 4 : 3); }
        const parts = Math.max(1, RD(w / 24)); for (let i = 0; i < parts; i++) { const pw = RD(w / parts) + 2, u = (i + .5) / parts * 2 - 1; for (let x = 2; x < pw + 1; x++) for (let k = 0; k < h * .8; k++) { const X = X0 + RD(i * w / parts) + x + 1, Y = y + k + RD(tip * u); if (im.inb(X, Y) && im.a[Y * pl.n + X] && im.rgb[Y * pl.n + X] < 0) im.set(X, Y, 6, -2, 1, .05, .3, .34, 0); }
          C.LIP.tuft((x, Y, k) => px(X0 + RD(i * w / parts) + x, Y + RD(tip * u), k), y, pw, RD(h * (.8 + .4 * r(q, i + 60))), s + q * 7 + i); } };
      const yA = RD(neck + (foot - neck) * (.30 + .1 * r(3, 1))), yB = RD(neck + (foot - neck) * (.66 + .1 * r(3, 2)));
      raft(mid(yA) - half(yA, 0) * .25, yA, 40, 11, 14, 31); raft(mid(yB) + half(yB, 1) * .42, yB, 48, 13, 15, 32); if (r(3, 3) < .6) raft(mid(foot - 26) - half(foot - 26, 0) * .62, foot - 22, 30, 9, 11, 33);
      for (let q = 0; q < 8; q++) { const y = foot - FL(r(q, 60) * 24), w = 9 + FL(Math.pow(r(q, 61), 1.5) * 21), x = clamp(mid(y) + (r(q, 62) * 2 - 1) * (half(y, 0) - 8), 16, n - 22); im.boulder(mirrorX(pl, RD(x), 0), Math.min(foot, y), w, RD(w * .66), s + 80 + q); }
    } };
  }
  /* blocks that came down and stayed: piled against the wall, big ones low and forward */
  function rockfall(pl, o) {
    const s = o.seed, n = pl.n - 2 * PAD, foot = pl.m - 6, hi = foot - 26;
    return { foot, dress(im) {
      const list = [], rows = Math.max(3, RD(hi / 11)); for (let q = 0; q < rows; q++) { const v = (q + 1) / rows, w = (n - 8) * (.34 + .66 * Math.pow(v, .8)), y = foot - hi * (1 - v) * .74; let x = n / 2 - 3 - w / 2 + (hash2(q, 1, s) - .5) * 14 * (1 - v), k = 0; const x1 = x + w;
        while (x < x1 - 8) { const z = Math.pow(hash2(k, q + 2, s), 2.1), ww = Math.min(RD(12 + z * (20 + 24 * v)), RD(x1 - x) + 2), hh = RD(ww * (.60 + .26 * hash2(k, q + 20, s))); list.push([x + ww / 2, RD(y + (v < 1 ? (hash2(k, q + 40, s) - .5) * 7 : -hash2(k, q + 40, s) * 3)), ww, hh, s + q * 53 + k * 7]); x += ww * (.66 + .4 * hash2(k, q + 60, s)); k++; } }
      list.sort((a, b) => a[1] - b[1]); for (const [x, y, w, h, z] of list) im.boulder(mirrorX(pl, RD(clamp(x, w / 2 + 1, n - 7 - w / 2)), 0), Math.min(foot, y), w, h, z);
    } };
  }

  const two = (v) => v % 2 === 1;                                           /* A and C are the blunt nose, B and D the prow */
  const FORMS = {
    Buttress3: { cell: [116, 128], seed: 2203, build: buttress(99, two), role: 'buttress', height: 3 },
    Buttress6: { cell: [144, 220], seed: 2219, build: buttress(185, two), role: 'buttress', height: 6 },
    Buttress9: { cell: [168, 334], seed: 2237, build: buttress(288, two), role: 'buttress', height: 9 },
    Gully6: { cell: [124, 214], seed: 2309, build: gully(189), role: 'gully', height: 6 },
    Gully9: { cell: [136, 312], seed: 2333, build: gully(288), role: 'gully', height: 9 },
    RunEnd: { cell: [192, 296], end: 1, seed: 2411, build: runEnd, role: 'run end', height: 9 },
    CornerOut: { cell: [116, 320], seed: 2503, build: cornerOut, role: 'outside corner', height: 9 },
    CornerIn: { cell: [116, 310], seed: 2539, build: cornerIn, role: 'inside corner', height: 9 },
    Slump: { cell: [164, 320], seed: 2609, build: slump, role: 'slump', height: 9, turf: 1 },
    Rockfall2: { cell: [84, 64], seed: 2707, build: rockfall, role: 'rockfall', height: 1 },
    Rockfall4: { cell: [148, 84], seed: 2729, build: rockfall, role: 'rockfall', height: 1 },
    Rockfall6: { cell: [212, 100], seed: 2741, build: rockfall, role: 'rockfall', height: 1 },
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
  const RIM = P.LIGHT.rim;
  function maps(im, o, foot) {
    const { n, m, a, f, base, rgb } = im, N = n * m, lut = LUTS()[o.skin], g = () => new Uint8ClampedArray(N * 4), out = { albedo: g(), unlit: g(), mask: g(), normal: g() }, bare = o.tide === 'dry' || !o.tide;
    /* for the game's own cliff shader: index says which row and band of the colour table a texel is (flag 255), or that its colour is
       given outright (flag 128: grass, wood, trodden earth); relight says how open it is and where snow lies (third channel 255) */
    const index = bare ? g() : null, relight = bare ? g() : null, cap = bare ? C.snowCaps(n, m, i => a[i] && f.ny[i] < -.25, i => a[i] > 0, o.seed + 5, false, 7) : null;
    if (!lut) throw new Error('coast-11: no colour table for ' + o.skin);
    const wet = o.tide === 'dry' ? -1 : foot - 46, cut = o.tide === 'awash' ? foot - 13 : m;
    for (let i = 0; i < N; i++) {
      if (!a[i]) continue; const x = i % n, y = FL(i / n), p = i * 4, L = Math.hypot(f.nx[i], f.ny[i], 1), nx = f.nx[i] / L, ny = f.ny[i] / L, nz = 1 / L, nl = nx * K[0] + ny * K[1] + nz * K[2];
      const st = RD((hash2(FL(x / 9), 1, o.seed + 7) - .5) * 9), sea = cut + RD((hash2(FL(x / 11), 2, o.seed + 7) - .5) * 4);
      if (y >= sea) continue;
      let c; if (rgb[i] >= 0) c = [rgb[i] >> 16, rgb[i] >> 8 & 255, rgb[i] & 255]; else { const bd = clamp(f.bd[i] + (nl > .74 ? 1 : nl < .40 ? -1 : 0), 0, 4), q = ((base[i] + f.tr[i] + 3) * lut.w + bd) * 4; c = [lut.d[q], lut.d[q + 1], lut.d[q + 2]]; }
      if (wet > 0 && y > wet + st) c = mix(mix(c, [58, 74, 82], .24), [0, 0, 0], .16);
      if (y >= sea - 2) c = mix(c, [24, 34, 40], .6);
      const b3 = nl > .74 ? 1.24 : nl < .40 ? .76 : 1; for (let k = 0; k < 3; k++) { out.albedo[p + k] = c[k]; out.unlit[p + k] = c[k] / b3; }
      out.mask[p] = b3 > 1 ? 224 : b3 < 1 ? 56 : 144; out.mask[p + 1] = RD(clamp(nx * RIM[0] + ny * RIM[1] + nz * RIM[2], 0, 1) * 255); out.mask[p + 2] = RD(clamp((f.ht[i] + 5) / 12, 0, 1) * 255);
      out.normal[p] = RD(127.5 + nx * 127.5); out.normal[p + 1] = RD(127.5 - ny * 127.5); out.normal[p + 2] = RD(127.5 + nz * 127.5);
      if (bare) { const own = rgb[i] >= 0; index[p] = own ? 0 : base[i] + f.tr[i] + 3; index[p + 1] = own ? 2 : f.bd[i]; index[p + 2] = own ? 128 : 255; relight[p] = 255; relight[p + 1] = out.mask[p + 1]; relight[p + 2] = cap[i] ? 255 : 0; index[p + 3] = relight[p + 3] = 255; }
      out.albedo[p + 3] = out.unlit[p + 3] = out.mask[p + 3] = out.normal[p + 3] = 255;
    }
    if (bare) Object.assign(out, { index, relight });
    return out;
  }
  let last = {};
  function join(form, o) {
    const F = FORMS[form]; if (!F) throw new Error('coast-11: no join piece ' + form);
    o = Object.assign({ variant: 0, tide: 'dry', mirror: false }, o || {}); o.skin = o.skin || (o.variant < 2 ? 'red' : 'tan'); o.seed = F.seed + o.variant % 2 * 389;
    const [w, h] = F.cell, key = [form, o.variant, o.skin, !!o.mirror, o.season].join();
    if (last.key !== key) {                                                /* the three tide rows share one drawing */
      const pl = blank(w, h, o); pl.mirror = !!o.mirror;
      const r = F.build(pl, o), im = image(pl, o); if (r.dress) r.dress(im); seat(im, o.seed + 3); last = { key, r, im };
    }
    const { r, im } = last;
    return Object.assign({ form, w, h, pivot: [w / 2, r.foot], skin: o.skin }, maps(im, o, r.foot));
  }
  C.JOINS = { FORMS, blank, nose, image, seat, maps }; C.join = join;
})(typeof globalThis !== 'undefined' ? globalThis : window);
