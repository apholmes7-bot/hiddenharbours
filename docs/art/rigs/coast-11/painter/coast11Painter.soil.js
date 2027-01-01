/* COAST RIG 11, part 1: THE STONE. Painters for PxCliffFace.DEF.sandstone and DEF.till.

     PxCliffFace.DEF.sandstone.paint = CoastRig11.painter({skin: 'red'});      // or 'tan'
     PxCliffFace.DEF.till.paint      = CoastRig11.painter({skin: 'soil'});
     b = PxCliffFace.face('sandstone', 'S', 1, {slope: 'wall', z: 1}); PxCliffFace.channels(b, {index: true});

   HOW A FACE IS BUILT, biggest thing first.
     1 BEDS    six thick beds and two thin bands down 288 rows (BEDS). The same rows in both skins, in every
               direction and at every slope, and level at the left and right edge, so a corner or a change of
               skin carries them through. Between the edges a bed line steps by whole pixels, block by block.
     2 BLOCKS  each thick bed is cut into large uneven blocks. A block stands proud or sits back (its depth);
               its corners are broken off; now and then one block fills two beds and stops the line.
     3 PLANES  a block's front is one flat tone with, at most, a lit break on its upper left and a shaded
               break on its lower right. Their edges are straight pixel stairs.
     4 A FEW   short cracks, short partings, chips. Nothing under two pixels but a crack.
   What a depth difference draws: a proud block shows a lit top under the block above it; a block that hangs
   over the next throws a dark undercut on it; a proud block's right side is in shade, its left edge lit.

   THE TONES. The kit has a six-row ladder per rock (tiers) with five bands in each. The shipped painters use one
   tier and make every mass out of bands, which on the tan table jump from 41 to 63 in one step. Here a block's
   TIER carries its mass and the band carries its detail, which is what the ladder is for. Both skins run the
   same ladder a step or two apart (SKINS.tier), so they are one stone in two colours. */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {}, P = root.PxLang, PF = root.PxCliffFace;
  if (!P || !PF) throw new Error('stone11.js: load pixelLanguage.js and pxCliffFaceRig.js first');
  const { hash2, clamp } = P, FL = Math.floor, RD = Math.round, ABS = Math.abs;

  /* the beds, rows from the brow. depth: how far the bed stands out as a whole; tone: its own tier step */
  const BEDS = [
    { y: 0, main: 1, depth: 1, tone: 0 },
    { y: 42, main: 1, depth: 2, tone: 1 },
    { y: 88, main: 0, depth: -2, tone: -1 },
    { y: 103, main: 1, depth: 2, tone: 0 },
    { y: 152, main: 1, depth: 0, tone: -1 },
    { y: 189, main: 1, depth: 3, tone: 1 },
    { y: 239, main: 0, depth: -1, tone: -1 },
    { y: 252, main: 1, depth: 2, tone: 0 },
  ];
  const H0 = 288;
  /* tier: where the skin's middle stone sits on the kit's ladder (-3 to 2); lo and hi: as far as a whole block goes. lit: the band of a lit top */
  const SKINS = {
    red: { rock: 'sandstone', tier: .25, seed: 31, lo: -1, hi: 1, crown: 1, lit: 4 },
    tan: { rock: 'sandstone', tier: -.9, seed: 69, lo: -2, hi: -1, crown: -1, lit: 3 },
    soil: { rock: 'till', tier: .1, seed: 97, lo: -1, hi: 1, crown: 1, lit: 4 },
  };
  const DEFAULTS = { skin: 'red', slab: .22, tall: 4, reach: .62, crack: .5, half: .62, loose: 3, mass: 5.4, layers: .86, seed: 1100 };
  const ASP = ['W', 'SW', 'S', 'SE', 'E'];

  /* ------------------------------------------------------------------------------------------ the shapes
     A plan is everything a face is made of, before any tone: which PLANE of rock each texel belongs to, how far
     that plane stands out, and which way it looks. A bed is a row of NOSES. A nose is a slab (one front plane), a
     buttress (a lit side, a front, a shaded side) or a wedge (lit side, shaded side); between them, now and then,
     a slot. joins11.js cuts its pieces with the same maker, so a buttress wears the wall's beds. */
  const SLOT = 0, FRONT = 1, LEFT = 2, RIGHT = 3;
  function bedLines(n, aspect, seed, flat) {
    const lines = [], a = Math.max(0, ASP.indexOf(aspect));
    for (let k = 0; k < BEDS.length; k++) {
      const L = new Int16Array(n), s = seed + a * 71 + k * 13, amp = BEDS[k].main ? 7 : 4;
      let x = 0, q = 0, last = 0;
      while (x < n) {
        const len = 9 + FL(hash2(q, 1, s) * hash2(q, 4, s) * 42) + FL(hash2(q, 2, s) * 9);
        let v = RD((hash2(q, 3, s) - .5) * 2 * amp);
        if (v === last) v += hash2(q, 5, s) < .5 ? -1 : 1;
        for (let i = 0; i < len && x < n; i++, x++) L[x] = v;
        last = v; q++;
      }
      for (let i = 0; i < n; i++) { const e = Math.min(i, n - 1 - i); if (e < 7) L[i] = 0; else if (e < 13) L[i] = clamp(L[i], -1, 1); }
      lines.push(L);
    }
    /* THE BIG STEPS: at three or four cracks the whole stack drops or lifts, each bed by its own amount and a little aside of the
       others, so no row runs level for long and a bed is thick here and thin there. Level again well before the tile's edges */
    const S = seed + a * 71 + 900, cuts = [], beds = BEDS.length, off = lines.map(() => new Int16Array(n)); lines.cuts = BEDS.map(() => []);
    if (!flat) {
      let x = 30 + FL(hash2(0, 1, S) * 26); for (let q = 1; x < n - 34 && q < 9; q++) { cuts.push(x); x += 48 + FL(hash2(q, 1, S) * 46); } if (n - cuts[cuts.length - 1] > 72) cuts.push(n - 34 - FL(hash2(9, 1, S) * 20));
      const lv = cuts.map((c, g) => g === cuts.length - 1 ? 0 : (g % 2 === (hash2(1, 2, S) < .5 ? 0 : 1) ? 1 : -1) * (5 + hash2(g, 3, S) * 9));
      for (let k = 1; k < beds; k++) {
        const own = BEDS[k].main && !BEDS[k - 1].main ? k - 1 : k, at = cuts.map((c, g) => clamp(c + RD((hash2(g, own + 10, S) - .5) * 26), 26, n - 26));
        lines.cuts[k] = at;
        for (let g = 0; g < cuts.length - 1; g++) { const d = RD((lv[g] + (hash2(g, own + 30, S) - .5) * 20) * (own > 4 ? .55 : 1)), pinch = !BEDS[k].main && hash2(g, k + 50, S) < .42 ? BEDS[k + 1].y - BEDS[k].y : 0; for (let i = at[g]; i < at[g + 1]; i++) off[k][i] = d + pinch; }
      }
      for (let i = 0; i < n; i++) for (let k = 1; k < beds; k++) { lines[k][i] += off[k][i]; const up = BEDS[k - 1].y + lines[k - 1][i]; if (BEDS[k].y + lines[k][i] < up + (BEDS[k - 1].main ? 24 : 0)) lines[k][i] = up + (BEDS[k - 1].main ? 24 : 0) - BEDS[k].y; }
    }
    return lines;
  }
  /* a stepped edge: runs of about `run` rows, each up to `amp` pixels aside */
  const jag = (y, s, run, amp) => RD((hash2(FL((y + s % 7) / run), s, 77) - .5) * 2 * amp);

  /* THE FORM LEADS. The kit's form field (ribs, re-entrants) is also the shape the game bends the wall by, so the
     planes of a bed are read off it: where it comes forward to the right a plane looks left, into the light;
     where it falls back a plane looks right, into shade; on a crown lies a front, in a hollow a slot or a front
     set back. That is what stacks the noses of several beds into one buttress. Each bed then breaks the rule in
     its own places: edges slide, a slab runs across a hollow, a long front is cut by a joint. */
  function planes(n, k, S, form, o) {
    const B = BEDS[k], y1 = k + 1 < BEDS.length ? BEDS[k + 1].y : H0, yc = (B.y + y1) >> 1, wx = (x) => ((x % n) + n) % n;
    const g = new Float32Array(n), R = (q, a) => hash2(q, a, S + k * 97);
    for (let x = 0; x < n; x++) { let q = 0, c = 0; for (let d = -9; d <= 9; d += 3) { q += form(wx(x + d), yc); c++; } g[x] = q / c; }
    const kd = new Uint8Array(n);
    for (let x = 0; x < n; x++) { const s = g[wx(x + 9)] - g[wx(x - 9)]; kd[x] = s > .095 ? LEFT : s < -.095 ? RIGHT : g[x] < -.16 ? SLOT : FRONT; }
    let x0 = 0; for (let x = 0; x < n; x++) if (kd[x] !== kd[wx(x - 1)]) { x0 = x; break; }
    let runs = [];
    for (let q = 0; q < n;) { const t = kd[wx(x0 + q)]; let w = 0; while (q + w < n && kd[wx(x0 + q + w)] === t) w++; runs.push({ t, x: x0 + q, w }); q += w; }
    /* this bed's own breaks */
    runs.forEach((r, i) => {
      if (R(i, 1) < o.slab) r.t = FRONT;
      if (r.t === SLOT && (r.w > 26 || !B.main && R(i, 2) < .5)) r.t = FRONT;
      if (r.t === FRONT && r.w > 34 && B.main) {                            /* a crown wide enough turns a side to the light */
        const cut = 10 + FL(R(i, 3) * 20); if (R(i, 4) < .45) { r.split = [LEFT, cut]; } else if (R(i, 4) > .62) r.split = [RIGHT, -cut];
      }
    });
    const cut = [];
    for (const r of runs) {
      if (r.split) { const [t, c] = r.split; if (c > 0) cut.push({ t, x: r.x, w: c }, { t: FRONT, x: r.x + c, w: r.w - c }); else cut.push({ t: FRONT, x: r.x, w: r.w + c }, { t, x: r.x + r.w + c, w: -c }); }
      else cut.push(r);
    }
    runs = [];
    for (const r of cut) { const p = runs[runs.length - 1]; if (p && (p.t === r.t && r.t !== FRONT || r.w < 7)) p.w += r.w; else runs.push({ t: r.t, x: r.x, w: r.w }); }
    if (runs.length > 1 && runs[0].t === runs[runs.length - 1].t && runs[0].t !== FRONT) { const l = runs.pop(); runs[0].x -= l.w; runs[0].w += l.w; }
    /* edges slide a little, each bed its own way; long fronts are cut by a joint and the halves differ */
    const out = [];
    runs.forEach((r, i) => { const nx = runs[(i + 1) % runs.length]; r.e = RD((R(i, 5) - .5) * 2 * Math.min(9, r.w * .3, nx.w * .3)); });
    runs.forEach((r, i) => {
      const pv = runs[(i + runs.length - 1) % runs.length], x = r.x + pv.e, w = r.w + r.e - pv.e;
      if (r.t === RIGHT && w > 34) {                                       /* a wide shaded side ends in a front set back, not in a dark square */
        const a = 16 + FL(R(i, 7) * 14); let g0 = 0; for (let d = 0; d < w; d++) g0 += g[wx(x + d)];
        out.push({ t: RIGHT, x, w: a, g: g0 / w + .05, cut: 0 }, { t: FRONT, x: x + a, w: w - a, g: g0 / w - .12, cut: 0 }); return;
      }
      const long = r.t === FRONT && w > (B.main ? 104 : 76);
      const parts = long ? [RD(w * (.34 + .32 * R(i, 6)))] : []; if (long) parts.push(w - parts[0]); else parts.push(w);
      let X = x; parts.forEach((pw, q) => { let sum = 0; for (let d = 0; d < pw; d++) sum += g[wx(X + d)]; out.push({ t: r.t, x: X, w: pw, g: sum / Math.max(1, pw), cut: q }); X += pw; });
    });
    /* a step in the bed line is a crack: the nearest edge moves there, or the plane is cut there */
    for (const c of (o.cuts && o.cuts[k]) || []) {
      let bi = -1, bd = 1e9; out.forEach((r, i) => { const d = wx(r.x - c + (n >> 1)) - (n >> 1); if (ABS(d) < ABS(bd)) { bd = d; bi = i; } });
      const r = out[bi], pv = out[(bi + out.length - 1) % out.length];
      if (ABS(bd) < 20 && r.w + bd > 7 && pv.w - bd > 7) { r.x -= bd; r.w += bd; pv.w -= bd; r.cut = 1; r.fault = 1; continue; }
      const i = out.findIndex(r => { const d = wx(c - r.x); return d > 8 && d < r.w - 8; }); if (i < 0) continue;
      const h = out[i], d = wx(c - h.x); out.splice(i + 1, 0, { t: h.t, x: h.x + d, w: h.w - d, g: h.g - .08, cut: 1, fault: 1 }); h.w = d;
    }
    /* no plane ends right on the tile's edge: it would draw a line up the wall every twelve metres */
    out.forEach((r, i) => { const e = wx(r.x); if (e > 12 && e < n - 12) return; const by = e <= 12 ? 19 - e : 19 + n - e, pv = out[(i + out.length - 1) % out.length]; if (r.w - by >= 8) { r.x += by; r.w -= by; pv.w += by; return; } const back = e <= 12 ? e + 19 : e - n + 19; if (pv.w - back >= 8) { r.x -= back; r.w += back; pv.w -= back; } });
    return out;
  }

  function makePlan(o) {
    const { n, m, aspect, skin, seed } = o, sk = SKINS[skin];
    const lines = o.lines || bedLines(n, aspect, seed), a = Math.max(0, ASP.indexOf(aspect)), S = seed + sk.seed * 17 + a * 131;
    const id = new Int16Array(n * m).fill(-1), blocks = [];
    const wx = (x) => ((x % n) + n) % n, wy = (y) => ((y % m) + m) % m;
    const top = (k, x) => k < BEDS.length ? BEDS[k].y + lines[k][x] : m + lines[0][x];
    const form = o.form || (() => 0);
    for (let k = 0; k < BEDS.length; k++) {
      const B = BEDS[k], y0 = B.y, y1 = k + 1 < BEDS.length ? BEDS[k + 1].y : H0, h = y1 - y0, first = blocks.length;
      const ps = planes(n, k, S, form, Object.assign({ cuts: lines.cuts }, o)); let ni = 0;
      ps.forEach((p, i) => {
        const j = blocks.length - first, s = S + k * 211 + j * 37;
        if (i && (p.t === SLOT || ps[i - 1].t === SLOT || ps[i - 1].t === RIGHT || (p.t === LEFT && ps[i - 1].t !== RIGHT) || p.cut)) ni++;
        const r = hash2(ni, k + 60, S);
        /* an edge leans out toward the foot on a nose's sides, so a nose is a broken wedge, never a post */
        const lean = !B.main ? 0 : p.t === LEFT ? -(2 + hash2(1, 3, s) * 11) : p.t === RIGHT ? 2 + hash2(1, 3, s) * 10 : (hash2(1, 3, s) - .5) * 12;
        blocks.push({ k, j, nose: k * 100 + ni, kind: p.t, xa: p.x, w: p.w, y0: y0 + lines[k][wx(p.x + (p.w >> 1))], y1: y1 + (k + 1 < BEDS.length ? lines[k + 1][wx(p.x + (p.w >> 1))] : 0), main: B.main, f: p.g, s, lean, run: 5 + FL(hash2(2, 3, s) * 9),
          fault: p.fault || 0, depth: (B.main ? B.depth * .8 : B.depth) + p.g * (B.main ? 9 : 5) + (r - .5) * (B.main ? 4 : 2) + (p.t === SLOT ? -3.5 : p.t === FRONT ? .6 : -.6), nr: r });
      });
      const cnt = blocks.length - first;
      const edge = (j, y) => { const b = blocks[first + j]; return b.xa + RD(b.lean * ((y - y0) / h - .5)) + jag(y, b.s, b.run, B.main ? 2 : 1); };
      const E = new Int16Array(cnt);
      for (let y = y0 - 34; y < y1 + 34; y++) {
        for (let j = 0; j < cnt; j++) E[j] = edge(j, y);
        for (let j = 1; j < cnt; j++) if (E[j] < E[j - 1] + 3) E[j] = E[j - 1] + 3;
        for (let j = 0; j < cnt; j++) { const e1 = j + 1 < cnt ? E[j + 1] : E[0] + n;
          for (let X = E[j]; X < e1; X++) { const xx = wx(X); if (y >= top(k, xx) && y < top(k + 1, xx)) id[wy(y) * n + xx] = first + j; } }
      }
    }
    const src = new Int16Array(id), at = (x, y) => id[wy(y) * n + wx(x)];
    /* a few noses fill two beds and stop the line between them */
    const NS = {}; blocks.forEach((b, i) => { (NS[b.nose] = NS[b.nose] || []).push(i); });
    let nt = 0; const done = [];
    for (let t = 0; t < 60 && nt < o.tall; t++) {
      const keys = Object.keys(NS), nn = NS[keys[FL(hash2(t, 5, S) * keys.length)]], b0 = blocks[nn[0]], bz = blocks[nn[nn.length - 1]];
      const xa = b0.xa, w = bz.xa + bz.w - xa, kk = b0.k + 1;
      if (!b0.main || b0.kind === SLOT || w < 34 || w > 96 || !BEDS[kk] || !BEDS[kk].main || xa < 22 || xa + w > n - 22) continue;
      if (done.some(q => ABS(q - xa) < 78)) continue;
      const h = BEDS[kk + 1].y - BEDS[kk].y;
      for (let y = BEDS[kk].y - 34; y < BEDS[kk + 1].y + 34; y++) for (let g = 0; g < nn.length; g++) {
        const b = blocks[nn[g]], nxt = g + 1 < nn.length ? blocks[nn[g + 1]] : null, v = (y - BEDS[kk].y) / h;
        const L = (q) => q.xa + RD(q.lean * .5 + (q.kind === RIGHT ? 6 : q.kind === LEFT ? -5 : 0) * v) + jag(y, q.s + 1, q.run, 2);
        const e0 = L(b), e1 = nxt ? L(nxt) : bz.xa + bz.w + RD(4 * v) + jag(y, bz.s + 9, 8, 2);
        for (let X = e0; X < e1; X++) { const xx = wx(X); if (y >= top(kk, xx) - 1 && y < top(kk + 1, xx)) id[wy(y) * n + xx] = nn[g]; }
      }
      for (const g of nn) { blocks[g].depth = Math.max(blocks[g].depth, 3.4); blocks[g].y1 = top(kk + 1, wx(xa + (w >> 1))); blocks[g].tall = 1; }
      done.push(xa); nt++;
    }
    /* a thin band is never one long line: here and there the bed above it comes down over it */
    for (const key of Object.keys(NS)) {
      const nn = NS[key], b0 = blocks[nn[0]], kk = b0.k + 1;
      if (!b0.main || b0.kind === SLOT || !BEDS[kk] || BEDS[kk].main || b0.tall || hash2(b0.nose, 7, S) > o.reach) continue;
      for (const g of nn) { const b = blocks[g]; if (b.xa < 14 || b.xa + b.w > n - 14) continue;
        for (let y = BEDS[kk].y - 34; y < BEDS[kk + 1].y + 34; y++) { const e0 = b.xa + RD(b.lean * .5) + jag(y, b.s + 1, b.run, 2), e1 = e0 + b.w;
          for (let X = e0; X < e1; X++) { const xx = wx(X); if (y >= top(kk, xx) - 1 && y < top(kk + 1, xx) && blocks[id[wy(y) * n + xx]].k === kk) id[wy(y) * n + xx] = g; } } }
    }
    /* broken shoulders: a stepped bite out of the top of a nose goes to the bed above, so a ledge ends in teeth */
    const s2 = new Int16Array(id);
    for (let i = 0; i < blocks.length; i++) {
      const b = blocks[i]; if (!b.main || b.kind === SLOT) continue;
      for (let c = 0; c < 2; c++) {
        if (hash2(c, 1, b.s) > .42) continue;
        const bw = 7 + FL(hash2(c, 2, b.s) * Math.min(26, b.w * .5)), bh = 4 + FL(hash2(c, 3, b.s) * 13), st = 3 + FL(hash2(c, 4, b.s) * 5);
        for (let dx = 0; dx < bw; dx++) {
          const xx = c ? b.xa + b.w - 1 - dx : b.xa + dx, reach = RD(bh * (1 - FL(dx / st) * st / bw));
          let y = b.y0 - 14; for (let g = 0; g < 32 && s2[wy(y) * n + wx(xx)] !== i; g++) y++;
          if (s2[wy(y) * n + wx(xx)] !== i || Math.min(wx(xx), n - 1 - wx(xx)) < 7) continue;   /* the tile's own edges keep their beds */
          const to = s2[wy(y - 1) * n + wx(xx)]; if (blocks[to].k === b.k) continue;
          for (let q = 0; q < reach; q++) { const p = wy(y + q) * n + wx(xx); if (s2[p] !== i) break; id[p] = to; }
        }
      }
    }
    return { n, m, id, blocks, lines, at, wx, wy, S, sk, skin, aspect, NS };
  }

  /* ------------------------------------------------------------------------------------------- the tones
     out: per texel a tier step (tr), a band (bd), an accessory row or 0 (ac), a plane (nx, ny; y down) and
     how open it is (cv). ledge says how deep a proud block's top reads: more on a batter than on a wall. */
  const TOP = 1, UNDER = 2, SIDE = 3, EDGE = 4, CRACK = 5, HALF = 6, LOOSE = 7;
  function toneFace(pl, o) {
    const { n, m, id, blocks, wx, wy, S, sk } = pl, N = n * m;
    const tr = new Int8Array(N), bd = new Int8Array(N).fill(2), ac = new Uint8Array(N), kind = new Uint8Array(N);
    const nx = new Float32Array(N), ny = new Float32Array(N), cv = new Float32Array(N).fill(.55), ht = new Float32Array(N);
    const ledge = o.ledge || 1; o = Object.assign({ mass: 0 }, o);
    /* one mass, one tone: a nose's planes share a tier and differ by which way they look */
    for (const key of Object.keys(pl.NS)) {
      const nn = pl.NS[key].map(i => blocks[i]), b0 = nn[0], w = nn.reduce((v, b) => v + b.w, 0), f = nn.reduce((v, b) => v + b.f * b.w, 0) / w;
      /* and the big masses first: a slow field, three metres wide, that neighbouring noses share */
      const broad = pl.near ? .5 : P.fbmP(((b0.xa + w / 2) % n + n) % n / n, (b0.y0 + b0.y1) / 2 / H0, 4, 3, S + 84, 1);
      const tone = BEDS[b0.k].tone * .4 + (broad - .5) * o.mass + f * 2.4 + (hash2(b0.nose * 7 + 3, 9, S) - .5) * 1.2, mass = clamp(RD(sk.tier + clamp(tone, -1.3, 1.3)), sk.lo, sk.hi);
      for (const b of nn) {
        const lit = b.kind === LEFT && mass === sk.hi && b.w < 34 && hash2(4, 9, b.s) < .45;   /* the palest stone only on a crown's narrow sunny side */
        b.mass = mass; b.tier = b.kind === SLOT || b.kind === RIGHT ? mass - 1 : lit ? sk.crown : mass;
        b.band = b.kind === SLOT ? 1 : b.kind === LEFT ? (lit && sk.crown > mass ? 2 : 3) : 2;
        b.tx = b.kind === LEFT ? -.34 : b.kind === RIGHT ? .22 : clamp(b.f * .06 + (hash2(2, 9, b.s) - .5) * .10, -.1, .1);
        b.ty = (hash2(3, 9, b.s) - .5) * .10;
      }
    }
    for (let i = 0; i < N; i++) { const b = blocks[id[i]]; tr[i] = clamp(b.tier, -3, 2); bd[i] = b.band; nx[i] = b.tx; ny[i] = b.ty; ht[i] = b.depth; if (b.kind === SLOT) cv[i] = .36; }
    const put = (i, k, t, b, x, y, c, h) => { kind[i] = k; tr[i] = clamp(t, -3, 2); bd[i] = b; nx[i] = x; ny[i] = y; cv[i] = c; if (h != null) ht[i] = h; };

    /* where two planes of one bed meet: a proud side's shade on a slot, a lit edge, or a short crack in the angle */
    for (let y = 0; y < m; y++) for (let x = 0; x < n; x++) {
      const p = y * n + x, l = id[y * n + wx(x - 1)]; if (l === id[p]) continue;
      const a = blocks[l], b = blocks[id[p]]; if (a.k !== b.k && !a.tall && !b.tall) continue;
      const d = a.depth - b.depth, v = (y - b.y0) / (b.y1 - b.y0);
      if (b.kind === SLOT || d >= 3.5) {
        const w = clamp(RD(d * .8) + jag(y, a.s, 7, 1), 2, 6);
        for (let q = 0; q < w; q++) { const i = y * n + wx(x + q); if (id[i] !== id[p]) break; put(i, SIDE, b.mass - 1, q < 2 && d > 5 ? 0 : 1, .42, .1, .32, b.depth); }
      }
    }
    /* the angle where shade meets the next lit side: a short crack that follows the edge and stops */
    for (let i = 0; i < blocks.length; i++) {
      const b = blocks[i]; if (!b.main || b.kind === SLOT || !b.fault && hash2(5, 8, b.s) > .75) continue;
      const v0 = b.y0 + (b.fault ? 2 : RD((b.y1 - b.y0) * hash2(6, 8, b.s) * .5)), len = b.fault ? RD((b.y1 - b.y0) * (.35 + .4 * hash2(7, 8, b.s))) : 10 + FL(hash2(7, 8, b.s) * 20); let last = null;
      for (let y = v0; y < v0 + len; y++) {
        let x = null; for (let d = -16; d <= 16; d++) if (id[wy(y) * n + wx(b.xa + d)] === i && id[wy(y) * n + wx(b.xa + d - 1)] !== i) { x = b.xa + d; break; }
        if (x === null || !b.fault && blocks[id[wy(y) * n + wx(x - 1)]].kind !== RIGHT) break;
        const lo = last === null ? x : Math.min(x, last), hi = last === null ? x : Math.max(x, last);
        for (let X = lo; X <= hi; X++) put(wy(y) * n + wx(X), CRACK, b.mass - 1, 0, .3, .1, .3, b.depth - 1);
        last = x;
      }
    }
    /* a crack or two down a big front: it starts at the bed line, steps aside as it goes, and stops */
    for (let i = 0; i < blocks.length; i++) {
      const b = blocks[i]; if (!b.main || b.kind !== FRONT || b.w < 34 || hash2(11, 1, b.s) > o.crack) continue;
      let x = b.xa + RD(b.w * (.25 + .5 * hash2(12, 1, b.s))), dir = hash2(13, 1, b.s) < .5 ? -1 : 1, y = b.y0 - 14;
      while (y < b.y1 && id[wy(y) * n + wx(x)] !== i) y++;
      const len = 10 + FL(hash2(14, 1, b.s) * 22);
      for (let q = 0; q < len; q++, y++) {
        if (id[wy(y) * n + wx(x)] !== i) break;
        put(wy(y) * n + wx(x), CRACK, b.mass - 1, q < len * .4 ? 0 : 1, .3, .05, .3, b.depth - .9);
        if (q < len * .55) put(wy(y) * n + wx(x + 1), CRACK, b.mass, 1, .2, .05, .36, b.depth - .7);
        if (hash2(FL(q / 3), 15, b.s) < .4 && q % 3 === 0) x += dir;
      }
    }
    /* half ledges: a big front is seldom one block. From one side a lower block stands out of it (a short lit top)
       or sits back under it (a short shade), and ends in a stair before it reaches the other side */
    for (let i = 0; i < blocks.length; i++) {
      const b = blocks[i]; if (!b.main || b.kind !== FRONT || b.w < 30) continue;
      for (let g = 0; g < (b.tall ? 2 : 1); g++) {
        if (hash2(g, 21, b.s) > o.half) continue;
        const h = b.tall ? (b.y1 - b.y0) / 2 : b.y1 - b.y0, y0 = b.y0 + g * h + h * (.36 + .28 * hash2(g, 22, b.s)), out = hash2(g, 23, b.s) < .6, rt = hash2(g, 24, b.s) < .5;
        const len = RD(b.w * (.38 + .34 * hash2(g, 25, b.s))), st = 5 + FL(hash2(g, 26, b.s) * 9), xe = rt ? b.xa + b.w + 14 : b.xa - 14, end = b.y0 + (g + 1) * h + 12;
        for (let q = 0; q < len + 15; q++) {
          const X = rt ? xe - q : xe + q, yt = RD(y0 + (hash2(FL(q / st), 27 + g, b.s) - .5) * 5 + (q > len ? (FL((q - len) / 8) + 1) * 6 : 0));
          for (let y = yt; y < end; y++) {
            const p = wy(y) * n + wx(X); if (id[p] !== i) continue; if (kind[p]) continue;
            const v = y - yt;
            if (out) { if (v < 2) put(p, TOP, b.mass, b.mass < 0 ? 4 : 3, -.05, -.5, .66, b.depth + 1); else put(p, HALF, b.tier, b.band, -.1, b.ty, .56, b.depth + .8); }
            else { if (v < 3) put(p, UNDER, b.mass - 1, 1, .02, .3, .36, b.depth - 1); else put(p, HALF, b.mass - 1, 2, .06, b.ty, .5, b.depth - .8); }
          }
        }
      }
    }
    const nearBed = pl.near || ((x, y) => { for (let k = 0; k <= BEDS.length; k++) { const q = (k < BEDS.length ? BEDS[k].y + pl.lines[k][x] : m + pl.lines[0][x]); if (y - q > -3 && y - q < 17) return true; } return y < 9; });
    /* tops and undercuts: what a depth step between one bed and the next draws, column by column */
    for (let x = 0; x < n; x++) for (let y = 0; y < m; y++) {
      const p = y * n + x, ui = id[wy(y - 1) * n + x]; if (ui === id[p]) continue;
      const u = blocks[ui], b = blocks[id[p]]; if (u.nose === b.nose || !nearBed(x, y, u, b)) continue;
      const d = b.depth - u.depth, j = jag(x, b.s + 3, 9, 1.2), j2 = jag(x, u.s + 5, 11, 1.6);
      if (d >= .8 || b.tops) {
        const h = (u.air || b.tops) && b.step ? Math.max(2, b.step + j) : clamp(RD((1.4 + d * .8) * ledge) + j, 2, RD(8 * ledge));
        for (let q = 0; q < h; q++) { const i = wy(y + q) * n + x; if (id[i] !== id[p]) break; put(i, TOP, b.kind === RIGHT ? b.mass : clamp(b.mass + 1, sk.lo, sk.hi + 1), b.kind === RIGHT ? 2 : sk.lit, -.05, b.kind === RIGHT ? -.3 : -.62, .7, b.depth + .4); }
      } else if (d <= -.8) {
        if ((x + FL(hash2(b.k, 31, S) * 50)) % 47 < 5 && !pl.near) { for (let q = 0; q < 6; q++) { const i = wy(y + q) * n + x; if (id[i] !== id[p]) break; put(i, HALF, b.mass, 2, 0, 0, .5, b.depth); } continue; }   /* no undercut runs on for ever: here a stub of rock comes through it */
        const h = clamp(RD(1.8 - d * 1.05) + j2, 2, 11), deep = d < -3 ? RD(h * .4) : 0;
        for (let q = 0; q < h; q++) { const i = wy(y + q) * n + x; if (id[i] !== id[p]) break; put(i, UNDER, b.mass - 1, q < deep ? 0 : 1, .02, .3, q < deep ? .28 : .36, b.depth - .8); }
      } else if (FL(x / 23) % 3 !== b.k % 3 && hash2(FL(x / 23), b.k, S + 9) < .6) put(p, CRACK, b.mass - 1, 1, 0, .3, .3, b.depth - .6);
    }
    /* loose blocks: a piece that came down and stayed on the ledge under it. It cuts the bed line it stands on */
    for (let q = 0, got = 0; q < 24 && got < o.loose; q++) {
      const k = 1 + FL(hash2(q, 41, S) * (BEDS.length - 1)), x0 = 16 + FL(hash2(q, 42, S) * (n - 56)); if (!BEDS[k].main) continue;
      const w = 17 + FL(hash2(q, 43, S) * 17), h = 9 + FL(hash2(q, 44, S) * 7), foot = BEDS[k].y + pl.lines[k][wx(x0 + (w >> 1))] + 3;
      const under = blocks[id[wy(foot) * n + wx(x0 + (w >> 1))]]; if (under.kind === SLOT || under.kind === RIGHT) continue;
      /* a corner-cut lump: a sloped lit top, a front, a shaded end. Its top falls away to one side in stairs */
      const tier = under.mass, st = 4 + FL(hash2(q, 45, S) * 4), fall = hash2(q, 46, S) < .5, side = 4 + FL(w * .24), tp = 3 + FL(hash2(q, 47, S) * 2);
      for (let x = 0; x < w; x++) {
        const y0 = FL((fall ? x : w - 1 - x) / st) * (h > 11 ? 2 : 1) + (x < 2 || x > w - 3 ? 2 : 0);
        for (let y = y0; y < h; y++) {
          const p = wy(foot - h + y) * n + wx(x0 + x);
          if (w - 1 - x < side) put(p, LOOSE, tier - 1, y - y0 < 2 ? 3 : 2, .26, .1, .46, under.depth + 1.5);
          else if (y - y0 < tp) put(p, LOOSE, clamp(tier + 1, sk.lo, sk.hi), 3, -.1, -.5, .68, under.depth + 3);
          else put(p, LOOSE, tier, 2, -.05, 0, .56, under.depth + 2.5);
        }
      }
      for (let x = 5; x < w + 4; x++) put(wy(foot) * n + wx(x0 + x), UNDER, tier - 1, 1, .05, .3, .34, under.depth);
      got++;
    }
    laminae(pl, { tr, bd, ac, kind }, o);
    crumbs({ n, m, tr, bd, ac, nx, ny, cv, ht, kind, wx, wy });
    return { tr, bd, ac, nx, ny, cv, ht, kind };
  }

  /* THE LAYERS. Thin crisp lines inside the thick beds, as the old faces had, drawn INTO the blocks. A lamina keeps its
     place in its bed, between the bed's own top and foot line, so it steps wherever they step. Every block carries it a
     pixel or two higher or lower than the next, stops it short of an edge, or goes without: the block is still the
     first thing seen. Most are one row of shade, some have one lit row under them, and one bed in three has a grey-green
     seam two rows thick. Nothing is drawn over a ledge top, an undercut or a crack, and no run is shorter than ten pixels. */
  function laminae(pl, r, o) {
    if (!o.layers) return;
    const { n, m, id, blocks, lines, wx, wy, S, sk } = pl, { tr, bd, ac, kind } = r;
    /* a cut piece has no bed lines of its own: there a lamina is measured down its block */
    const near = !!pl.near, row = (k, x) => k < BEDS.length ? BEDS[k].y + lines[k][x] : m + lines[0][x], most = near ? Math.max(0, ...blocks.map(b => b.k + 1)) : BEDS.length;
    for (let k = 0; k < most; k++) {
      if (!near && !BEDS[k].main) continue;
      let h = 0; if (near) { for (const b of blocks) if (b.k === k) h = Math.max(h, b.y1 - b.y0); if (h < 22) continue; } else h = (k + 1 < BEDS.length ? BEDS[k + 1].y : H0) - BEDS[k].y;
      const T = S + 1300 + k * 53, at = [];
      for (let y = 7 + FL(hash2(0, 1, T) * 5), q = 0; y < h - 5; q++) { at.push(y / h); y += hash2(q, 2, T) < .38 ? 3 + FL(hash2(q, 3, T) * 2) : 8 + FL(hash2(q, 3, T) * 9); }
      const seam = k % 3 === 0 ? 1 + FL(hash2(1, 4, T) * Math.max(1, at.length - 2)) : -1;
      for (let i = 0; i < blocks.length; i++) {
        const b = blocks[i]; if (b.k !== k || b.kind === SLOT || b.w < 12) continue;
        const bare = hash2(1, 51, b.s) > o.layers; let slip = RD((hash2(2, 51, b.s) - .5) * 4);
        at.forEach((v, q) => {
          const silt = q === seam; if (bare && !silt || hash2(q, 52, b.s) > (b.kind === RIGHT ? .5 : silt ? .78 : .8)) return;
          const full = hash2(q, 53, b.s) < .5, len = full ? b.w + 26 : Math.max(12, RD(b.w * (.4 + .4 * hash2(q, 54, b.s)))), x0 = full ? b.xa - 13 : hash2(q, 55, b.s) < .5 ? b.xa - 13 : b.xa + b.w + 13 - len - 13;
          const jogAt = 11 + FL(hash2(q, 56, b.s) * 20), jog = hash2(q, 57, b.s) < .5 ? 1 : -1, lit = !silt && b.kind !== RIGHT && hash2(q, 58, b.s) < .42;
          const cells = [];
          for (let d = 0; d < len; d++) { const X = wx(x0 + d), y = (near ? RD(b.y0 + v * (b.y1 - b.y0)) : RD(row(k, X) + v * (row(k + 1, X) - row(k, X)))) + slip + (d > jogAt ? jog : 0), p = wy(y) * n + X; const good = id[p] === i && (near || y > 3 && y < m - 5) && (kind[p] === 0 || kind[p] === HALF); cells.push(good ? [X, y] : null); }
          for (let d = 0; d < cells.length;) { if (!cells[d]) { d++; continue; } let e = d; while (e < cells.length && cells[e]) e++;
            if (e - d >= 10) for (let g = d; g < e; g++) { const [X, y] = cells[g];
              const mark = (yy, t, c, a) => { const p = wy(yy) * n + X; if (id[p] !== i || kind[p] !== 0 && kind[p] !== HALF) return; tr[p] = clamp(t, -3, 2); bd[p] = c; ac[p] = a; };
              if (silt) { mark(y, b.tier, b.kind === RIGHT ? 1 : 3, 1); mark(y + 1, b.tier, b.kind === RIGHT ? 0 : 2, 1); mark(y + 2, b.tier, b.kind === RIGHT ? 0 : 1, 0); }
              else { mark(y, b.tier, Math.max(0, b.band - 1), 0); if (lit) mark(y + 1, b.tier, Math.min(4, b.band + 1), 0); } }
            d = e; }
        });
      }
    }
  }

  /* no crumbs: a patch of tone smaller than nine pixels takes the look of the largest thing it touches */
  function crumbs({ n, m, tr, bd, ac, nx, ny, cv, ht, kind, wx, wy }) {
    const N = n * m, key = (i) => ac[i] * 64 + (tr[i] + 4) * 8 + bd[i], seen = new Uint8Array(N), all = [];
    for (let i0 = 0; i0 < N; i0++) {
      if (seen[i0]) continue; const c = [i0], k0 = key(i0), nb = new Map(); seen[i0] = 1;
      for (let q = 0; q < c.length; q++) { const i = c[q], x = i % n, y = FL(i / n); for (const j of [y * n + wx(x + 1), y * n + wx(x - 1), wy(y + 1) * n + x, wy(y - 1) * n + x]) { if (key(j) === k0) { if (!seen[j]) { seen[j] = 1; c.push(j); } } else { const e = nb.get(key(j)); if (e) e[0]++; else nb.set(key(j), [1, j]); } } }
      if (c.length < 9) all.push([c, nb]);
    }
    for (const [c, nb] of all) { let best = null; for (const e of nb.values()) if (!best || e[0] > best[0]) best = e; if (!best) continue; const j = best[1]; for (const i of c) { tr[i] = tr[j]; bd[i] = bd[j]; nx[i] = nx[j]; ny[i] = ny[j]; cv[i] = cv[j]; ht[i] = ht[j]; kind[i] = kind[j]; ac[i] = ac[j]; } }
  }

  /* WHERE SNOW LIES. Snow is short solid caps on real shelves: a shelf is a run of texels that look up, at least `least`
     wide. A cap is two to four rows deep, rounded off at both ends, 7 to 26 pixels long, and stops before the shelf does.
     The mask's third channel says it: 255 a cap, anything lower no cap. */
  function snowCaps(n, m, up, solid, seed, wrap, least) {
    const cap = new Uint8Array(n * m), w = (x) => wrap ? ((x % n) + n) % n : x, at = (x, y) => (wrap || x >= 0 && x < n) && y >= 0 && y < m && up(y * n + w(x)), used = new Uint8Array(n * m); least = least || 7;
    for (let y = 0; y < m; y++) for (let x = 0; x < n; x++) {
      if (used[y * n + x] || !at(x, y) || at(x, y - 1) || wrap && x === 0 && at(-1, y)) continue;
      /* the top edge of the shelf, followed sideways while it steps by no more than two rows */
      const run = [[x, y]]; let cy = y;
      for (let X = x + 1; X < x + n; X++) { if (!wrap && X >= n) break; let f = null; for (const d of [0, -1, 1, -2, 2]) if (at(X, cy + d) && !at(X, cy + d - 1)) { f = cy + d; break; } if (f === null || used[f * n + w(X)]) break; run.push([X, f]); cy = f; }
      for (const [X, Y] of run) used[Y * n + w(X)] = 1;
      if (run.length < least) continue;
      for (let i = 1 + FL(hash2(x, y, seed) * 4), q = 0; i < run.length - 5; q++) {
        const len = Math.min(run.length - 1 - i, 7 + FL(hash2(x + q, y, seed + 1) * 20)); if (len < 6) break;
        const deep = 2 + FL(hash2(x + q, y, seed + 2) * 2.4);
        for (let d = 0; d < len; d++) { const [X, Y] = run[i + d], e = Math.min(d, len - 1 - d), h = e < 1 ? 1 : e < 3 ? Math.min(2, deep) : deep; for (let k = 0; k < h; k++) { const p = (Y + k) * n + w(X); if (Y + k < m && solid(p)) cap[p] = 1; } }
        i += len + 4 + FL(hash2(x + q, y, seed + 3) * 11);
      }
    }
    return cap;
  }
  C.snowCaps = snowCaps;

  C.STONE = { BEDS, SKINS, DEFAULTS, ASP, bedLines, planes, makePlan, toneFace, crumbs, jag, KIND: { TOP, UNDER, SIDE, EDGE, CRACK, HALF, LOOSE }, PLANE: { SLOT, FRONT, LEFT, RIGHT } };

  /* ----------------------------------------------------------------------------------------- the painter */
  function painter(opts) {
    const o = Object.assign({}, DEFAULTS, opts || {});
    if (!SKINS[o.skin]) throw new Error('coast-11: no skin ' + o.skin);
    return function paintCoast11(c) {
      const { t, n, m, R, pal } = c, aspect = Object.keys(PF.ASPECT).find(k => PF.ASPECT[k] === c.A) || 'S';
      const mf = PF.formField(R, n, m).mb;
      const soil = SKINS[o.skin].rock === 'till';
      const pl = soil ? C.SOIL.soilPlan({ n, m, aspect, seed: o.seed }) : makePlan({ n, m, aspect, skin: o.skin, seed: o.seed, slab: o.slab, tall: o.tall, reach: o.reach, form: (x, y) => mf[y * n + x] });
      const f = soil ? C.SOIL.soilFace(pl) : toneFace(pl, { crack: o.crack, half: o.half, loose: o.loose, mass: o.mass, layers: o.layers, ledge: 1 + PF.SL.tf * .9 });
      const ACC = [pal.rock, pal.silt, pal.moss, pal.dust, pal.peb, pal.turf, pal.grit];
      for (let i = 0; i < n * m; i++) t.set(i % n, FL(i / n), ACC[f.ac[i]], f.bd[i], f.ht[i], 1);
      t.coast11 = { f, pl, pal: new Uint8Array(t.pal), band: new Int8Array(t.band), h: new Float32Array(t.h) };
      return pl.id;
    };
  }

  /* ------------------------------------------------------------------------------------------- the finish
     face() has laid the kit's own tier mosaic, form normal and cast shadow over the paint. A plan replaces the
     mosaic with its blocks' tiers and looks along the blocks' planes, so live light turns a block as one flat
     plane and never draws a contour map across it. The form still leads: a block's plane is tipped by the form
     at its middle, and the form's cast shadow is taken block by block. */
  function finish(b) {
    const pl = b.tile.coast11; if (!pl) return b;
    const { f } = pl, N = b.n * b.m, n = b.n;
    b.tile.pal.set(pl.pal); b.tile.band.set(pl.band); b.tile.h.set(pl.h); b.edge.fill(0);
    const id = pl.pl.id, nb = pl.pl.blocks.length, sum = new Float32Array(nb), cnt = new Float32Array(nb);
    for (let i = 0; i < N; i++) { sum[id[i]] += b.shd[i] > .45 ? 1 : 0; cnt[id[i]]++; }
    for (let i = 0; i < N; i++) {
      b.tierU[i] = f.ac[i] ? 0 : f.tr[i];
      const sh = !pl.pl.soil && cnt[id[i]] && sum[id[i]] / cnt[id[i]] > .5 ? .6 : 0; b.shd[i] = sh;
      b.tierA[i] = clamp(f.tr[i] + b.A.shift - (sh ? 1 : 0), -3, 2);
      const L = Math.hypot(f.nx[i], f.ny[i], 1), q = 1 / L;
      b.nx[i] = f.nx[i] * q; b.ny[i] = f.ny[i] * q; b.nz[i] = q;
      b.cav[i] = clamp(f.cv[i], .24, .78); b.mao[i] = .75;
    }
    let h0 = 1e9, h1 = -1e9;
    for (let i = 0; i < N; i++) { const h = b.tile.h[i] * .1 + b.mf[i] * 3; if (h < h0) h0 = h; if (h > h1) h1 = h; }
    b.hRange = [h0, h1];
    return b;
  }
  if (!PF.channels.coast11) {
    const kit = PF.channels, wrapped = function (b, opt) {
      const ch = kit.call(PF, finish(b), opt), pl = b.tile.coast11; if (!pl) return ch;
      const N = b.n * b.m, cap = snowCaps(b.n, b.m, i => pl.f.ny[i] < -.25, i => pl.f.kind[i] !== UNDER, pl.pl.S || 0, true, 9);
      for (let i = 0; i < N; i++) ch._mask[i * 4 + 2] = cap[i] ? 255 : Math.min(ch._mask[i * 4 + 2], 240);
      return ch;
    };
    wrapped.coast11 = true; wrapped.kit = kit; PF.channels = wrapped;
  }

  /* one face by the brief's own recipe: the painter in, face(), channels(), the old painter back */
  function face(skin, aspect, slope, opts) {
    const sk = SKINS[skin], D = PF.DEF[sk.rock], keep = D.paint;
    D.paint = painter(Object.assign({ skin }, opts || {}));
    try { const b = PF.face(sk.rock, aspect, 1, { slope, z: 1 }); return { b, ch: PF.channels(b, { index: true }) }; }
    finally { D.paint = keep; }
  }
  C.painter = painter; C.finish = finish; C.face = face;
})(typeof globalThis !== 'undefined' ? globalThis : window);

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

globalThis.PxCliffCoursed = { painter: function () { return CoastRig11.painter({ skin: 'soil' }); } };
