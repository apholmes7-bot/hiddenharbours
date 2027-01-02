/* COAST RIG 11, part 2: THE GRASS EDGE. The four strips the game hangs on a clifftop, redrawn:

     CoastRig11.lip('TurfLip', 'summer')  -> {W, H, line, rgba, idx}

   TurfLip 2048 x 96 (a wall's edge) · TurfLip_Bank 2048 x 128 (a bank's edge with a rock riser under it) ·
   TurfLip_Edge 2048 x 32 (the turf's edge alone) · TurfLip_Ledge 2048 x 96 (a step between tiers).
   Sizes, the row the edge sits on (10, or 8 on Edge) and the four alpha levels (255, 190, 110, 0) are main's.

   Long grass in HEAVY CLUMPS. A clump is a mound on the edge and three to seven LOCKS that fall from it; a lock is
   a ribbon three to seven pixels wide that bends by whole pixels and ends two wide, with one lit side and one
   shaded side. Between clumps there is a real gap: a thin roll of sod, the shade under it, and the cut soil with a
   few stones and roots. Soil is flat patches of three tones, never grain.

   Drawn as slot numbers first and coloured last, so a season is a swap of five colours (LipSeasons.json) and never
   a new drawing. Everything wraps along the strip. */
(function (root) {
  'use strict';
  const C = root.CoastRig11 = root.CoastRig11 || {}, P = root.PxLang;
  if (!P) throw new Error('lip11.js: load pixelLanguage.js first');
  const { hash2, fbmP, clamp } = P, FL = Math.floor, RD = Math.round;
  const SUMMER = ['#253832', '#334333', '#445338', '#565f40', '#707959'];
  const SOIL = ['#2a1c16', '#3d2a20', '#573b30', '#6c4c38', '#8b6a50'], ROCK = ['#2d2828', '#59382d', '#7c513a', '#955a3d', '#ad7856'];
  const STONE = ['#4a4640', '#6e685d', '#8a8478'], SHADE = '#160d0a', FARTONE = '#22201a', RED = ['#2f2421', '#6e4232', '#96502f', '#a6583b', '#b36b4b', '#c08058'], PALE = ['#8f8878', '#a59d8b'];
  /* slots: 1-5 grass · 6-10 soil · 11-13 stone · 14-18 rock · 19 straw · 20 near shade (190) · 21 far shade (110) · 22-27 red rock · 28-29 the lit edge of bare rock · 30-32 the shadow under a drop that faces away (118, 78, 40) */
  const G = (k) => 1 + k, S = (k) => 6 + k, ST = (k) => 11 + k, K = (k) => 14 + k, STRAW = 19, SH1 = 20, SH2 = 21, RE = (k) => 22 + k, PA = (k) => 28 + k;
  const STRIPS = {
    TurfLip: { w: 2048, h: 96, line: 10, seed: 9127, gap: [8, 52], wide: [15, 66], hang: [10, 42], rise: [2, 7], mat: [44, 110], sod: [1, 5], apron: [30, 55], stones: 30, roots: 26, slumps: 7 },
    TurfLip_Bank: { w: 2048, h: 128, line: 10, seed: 9137, gap: [8, 52], wide: [15, 66], hang: [10, 38], rise: [2, 7], mat: [44, 110], sod: [1, 5], apron: [22, 38], stones: 22, roots: 22, slumps: 5, riser: [40, 50] },
    TurfLip_Edge: { w: 2048, h: 32, line: 8, seed: 9131, gap: [8, 44], wide: [13, 50], hang: [6, 17], rise: [2, 5], mat: [30, 76], sod: [1, 4], apron: [0, 0], stones: 0, roots: 0, slumps: 0 },
    TurfLip_Ledge: { w: 2048, h: 96, line: 10, seed: 9151, gap: [12, 52], wide: [14, 44], hang: [8, 18], rise: [1, 4], mat: [30, 70], sod: [1, 4], apron: [0, 0], stones: 0, roots: 0, slumps: 0, tread: [38, 52] },
  };

  /* A TUSSOCK: locks of long grass that spring from the edge, bend over and fall, each its own length, width and way. The outer
     locks lean outward, all of them lean a little with the wind. A lock is lit on its TOP BEND, where it turns over; it darkens as it
     falls. Short locks lie in front of long ones. Every row of a lock is a whole run of pixels, so nothing is slanted or thin */
  function tussock(put, x0, y0, w, h, rise, r) {
    const wind = (r(0, 1) - .40) * .55, locks = [], lay = (n, back) => { for (let j = 0; j < n; j++) {
      const id = j + back * 40, c = n > 1 ? j / (n - 1) * 2 - 1 : 0, lean = clamp(c * .85 + wind + (r(id, 2) - .5) * .7, -1.2, 1.2), dome = 1 - .50 * c * c;
      const len = Math.max(5, h * dome * (back ? .62 + .44 * r(id, 3) : .26 + .46 * r(id, 3))), wd = back ? 4 + r(id, 4) * 3 : 4.5 + r(id, 4) * 4;
      locks.push({ x: x0 + w * .5 + c * (w * .5 - 7) + (r(id, 5) - .5) * 5, len, wd, reach: lean * (5 + len * .42), up: rise * (.5 + .8 * r(id, 6)) * dome, dim: back || r(id, 8) < .25 ? 1 : 0, back }); } };
    lay(clamp(RD(w / 6), 3, 14), 1); lay(clamp(RD(w / 7.5), 2, 11), 0);
    locks.sort((a, b) => b.back - a.back || b.len - a.len);
    for (const L of locks) {                                           /* out over the edge first, then down */
      const d = L.reach < 0 ? -1 : 1, rows = new Map(), N = RD(L.len * 3) + 16;
      for (let i = 0; i <= N; i++) {
        const u = i / N, x = L.x + L.reach * (1 - Math.pow(1 - u, 1.9)), y = y0 - L.up * (1 - u) * (1 - u) - L.up * 1.2 * u * (1 - u) + L.len * Math.pow(u, 1.8), wd = Math.max(2, L.wd * (.70 + .42 * Math.sin(Math.PI * clamp(u * 1.35 + .08, 0, 1))) * (1 - .5 * Math.pow(u, 3)));
        const a = RD(x - wd / 2), Y = RD(y), e = rows.get(Y); if (e) { e[0] = Math.min(e[0], a); e[1] = Math.max(e[1], a + RD(wd)); } else rows.set(Y, [a, a + RD(wd)]);
      }
      const ys = [...rows.keys()], y1 = Math.max(...ys), yt = Math.min(...ys), bend = 2 + RD(L.len * .10 + rise * .2);
      for (const [Y, [a, b]] of rows) for (let X = a; X < b; X++) {
        const k = Y - yt, t = k / Math.max(1, y1 - yt), sh = d > 0 && t < .5 ? X < a + 1 : X >= b - 1 - (b - a > 5 && t > .3 ? 1 : 0);     /* the side that turns under */
        let v = L.back ? (k < bend ? 2 : t < .6 ? 2 : 1) : k < 1 ? 3 : k <= bend ? (L.dim ? 3 : 4) : t < .66 ? 3 : 2;
        if (L.dim && !L.back) v = Math.min(v, k <= bend ? 3 : 2);
        if (sh && k > 1) v = L.back ? (t > .45 ? 0 : 1) : Math.max(1, v - 2);
        put(X, Y, v);
      }
    }
  }

  function draw(name) {
    const o = STRIPS[name]; if (!o) throw new Error('coast-11: no strip ' + name);
    const { w: W, h: H, line, seed: R } = o, px = new Uint8Array(W * H), top = new Uint8Array(W * H);
    const wx = (x) => ((x % W) + W) % W, rng = (a, b, s) => hash2(a, b, R + s), pick = (r, q) => r[0] + FL(q * (r[1] - r[0] + 1));
    const put = (x, y, v, z) => { if (y < 0 || y >= H) return; const i = y * W + wx(x); if ((z || 0) < top[i]) return; px[i] = v; top[i] = z || 0; };
    const get = (x, y) => y < 0 || y >= H ? 0 : px[y * W + wx(x)];
    const noise = (x, size, s) => fbmP(wx(x) / W, .5, Math.max(1, RD(W / size)), 1, R + s, 2);
    const patch = (x, y, sx, sy, s) => fbmP(wx(x) / W, y / H, RD(W / sx), Math.max(1, RD(H / sy)), R + s, 2);
    /* a stepped run along the strip: runs of lo to hi pixels, each its own level 0 to 1 */
    const steps = (lo, hi, s) => { const a = new Float32Array(W); let x = 0, q = 0; while (x < W) { let len = pick([lo, hi], rng(q, 1, s)); if (W - x - len < lo) len = W - x; const v = rng(q, 2, s); for (let i = 0; i < len && x < W; i++) a[wx(x++ - (o.riser ? FL(lo / 2) : 0))] = v; q++; } return a; };

    /* 1 the soil: a cut bank with a broken foot */
    const apron = new Int16Array(W), foot = steps(4, 15, 11), chew = steps(3, 7, 12);
    if (o.apron[1]) for (let x = 0; x < W; x++) apron[x] = clamp(RD(o.apron[0] + (o.apron[1] - o.apron[0]) * clamp(noise(x, 120, 13) * 1.7 - .35, 0, 1) + (foot[x] - .5) * 13 + (chew[x] - .5) * 5), 12, H - line - 3);
    for (let x = 0; x < W; x++) for (let k = 0; k < apron[x]; k++) {
      const v = patch(x, line + k, 40, 16, 14), f = k / apron[x];
      put(x, line + k, k > apron[x] - 2 ? S(1) : f > .24 && v > .56 ? S(3) : f < .3 && v < .42 ? S(1) : S(2), 1);
    }
    if (o.apron[1]) for (let x = 0; x < W; x++) for (let k = 0; k < 3; k++) if (!get(x, line + apron[x] + k)) put(x, line + apron[x] + k, k < 2 ? SH1 : SH2, 0);

    /* 2 the riser under a bank: the wall's own way of building, in two broken courses. Noses with a lit side, a front
       and a shaded side, lit tops where one stands out, short undercuts where one hangs over */
    if (o.riser) {
      const hi = steps(9, 34, 32), hs = steps(5, 12, 33), base = new Int16Array(W), deep = new Int16Array(W);
      for (let x = 0; x < W; x++) { base[x] = line + Math.max(8, apron[x] - 4); deep[x] = clamp(RD(o.riser[0] + (o.riser[1] - o.riser[0]) * hi[x] + (hs[x] - .5) * 4), 20, H - base[x] - 4); }
      const course = (top, bot, s, lo, hi2) => {
        const cuts = []; let x = 0, q = 0; while (x < W) { let w = lo + FL(rng(q, 1, s) * (hi2 - lo)); if (W - x - w < lo) w = W - x; cuts.push([x - FL(lo / 2), w, q]); x += w; q++; }
        for (const [x0, w, n] of cuts) {
          const r = (k) => rng(n, k, s), l = RD(w * (.16 + .22 * r(2))), rt = RD(w * (.14 + .20 * r(3))), out = r(4) < .55, tone = r(5) < .66 ? 3 : 2, lean = 2 + r(6) * 4, st = 4 + FL(r(7) * 5), under = r(8) < .5;
          for (let y = 0; y < H; y++) { const jg = RD((rng(FL((y + n) / 6), n, s + 1) - .5) * 3);
            for (let d = -5; d < w + 5; d++) { const X = wx(x0 + d), t = top(X), bt = bot(X); if (y < t || y >= bt) continue; const v = (y - t) / Math.max(1, bt - t), a = d + jg * (d < w / 2 ? 1 : -1) + RD(lean * (v - .5) * (d < w / 2 ? 1 : -1)); if (a < 0 || a >= w) continue;
              const k = y - t - RD((rng(FL(d / st), n, s + 2) - .5) * 2.4); let c = a < l ? Math.min(3, tone + 1) : a >= w - rt ? 1 : tone; if (a >= w - 2 && k < 3) c = 0;
              if (out && k < 2 && a < w - 2) c = a >= w - rt ? 2 : 4; else if (!out && under && k < 3) c = k < 2 ? 0 : 1;
              const u = get(X, y); if (!u || u >= SH1 || u >= K(0) && u <= K(4)) put(X, y, K(c), 1); } } }
      };
      const mid = steps(12, 40, 34), split = (x) => base[wx(x)] + RD(deep[wx(x)] * (.40 + .22 * mid[wx(x)]));
      for (let x = 0; x < W; x++) for (let k = 0; k < deep[x]; k++) { const u = get(x, base[x] + k); if (!u || u >= SH1) put(x, base[x] + k, K(1), 1); }
      course((x) => base[x], (x) => split(x), 35, 26, 74); course((x) => split(x), (x) => base[x] + deep[x], 37, 30, 88);
      // The soil hides the first nose. Catch light on the exposed upper course and
      // deepen the base of the lower blocks, following their own broken edges.
      const lip = steps(10, 28, 38);
      for (let x = 0; x < W; x++) {
        const toe = base[x] + deep[x];
        for (let y = base[x]; y < toe; y++) {
          const u = get(x, y);
          if (u < K(0) || u > K(4)) continue;
          if (y < Math.min(split(x), base[x] + 9) && u >= K(1)) put(x, y, Math.min(K(4), u + 1), 1);
          if (y >= toe - 12 - RD(5 * lip[x])) put(x, y, Math.max(K(1), u - 2), 1);
        }
      }
      for (let x = 0; x < W; x++) { const y1 = base[x] + deep[x]; for (let k = 1; k <= 2; k++) put(x, y1 - k, K(k > 1 ? 1 : 0), 1); for (let k = 0; k < 3; k++) if (!get(x, y1 + k)) put(x, y1 + k, k < 2 ? SH1 : SH2, 0); }
    }
    /* 3 the tread of a step between tiers: worn soil and trodden stone under the turf, a broken lit edge, the shade it
       throws. It is a ledge you could stand on. It is not a shelf of grass */
    if (o.tread) {
      const e = steps(7, 30, 41), e2 = steps(4, 9, 42);
      for (let x = 0; x < W; x++) {
        const d = clamp(RD(o.tread[0] + (o.tread[1] - o.tread[0]) * e[x] + (e2[x] - .5) * 5), 20, H - line - 8);
        for (let k = 0; k < d; k++) {
          const v = patch(x, line + k, 110, 14, 43);
          put(x, line + k, k > d - 3 ? S(4) : k < 14 && v < .5 ? S(2) : v > .62 ? S(4) : S(3), 1);
        }
        for (let k = 0; k < 5; k++) put(x, line + d + k, k < 2 ? S(1) : k < 4 ? SH1 : SH2, 0);
      }
    }

    const lump = (x0, y0, w, h, ramp, s) => {          /* a stone: corners off, a lit top, a dark foot */
      for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
        const c = Math.min(x, w - 1 - x) + Math.min(y, h - 1 - y); if (c < (w > 7 ? 2 : 1)) continue;
        put(x0 + x, y0 + y, y < h * .38 && x < w * .8 ? ramp(2) : y > h - 3 || x > w * .8 ? ramp(0) : ramp(1), 2);
      }
      for (let x = 1; x < w; x++) if (get(x0 + x, y0 + h) >= S(0) && get(x0 + x, y0 + h) <= S(4)) put(x0 + x, y0 + h, S(0), 2);
    };
    const place = (count, s, fn) => { for (let q = 0; q < count; q++) fn(FL((q + rng(q, 1, s) * .86) * W / count), q, s); };
    if (o.stones) place(o.stones, 50, (x, q, s) => { const w = 5 + FL(rng(q, 2, s) * 8), h = 4 + FL(rng(q, 3, s) * 4), y = line + 12 + FL(rng(q, 4, s) * Math.max(4, apron[wx(x)] - 24)); lump(x, y, w, h, ST, s); });
    if (o.tread) place(34, 52, (x, q, s) => { const w = 6 + FL(rng(q, 2, s) * 10), h = 4 + FL(rng(q, 3, s) * 4); lump(x, line + 12 + FL(rng(q, 4, s) * 20), w, h, (v) => v === 0 ? S(1) : ST(v), s); });
    /* roots: a pair or three that leave the soil together, each two pixels where it starts */
    if (o.roots) place(o.roots, 54, (x, q, s) => { for (let r = 0; r < 1 + FL(rng(q, 5, s) * 2.4); r++) { let X = x + r * 5; const len = 9 + FL(rng(q, 10 + r, s) * 16), y0 = line + 6 + FL(rng(q, 20 + r, s) * 5), d = rng(q, 30 + r, s) < .5 ? -1 : 1;
      for (let k = 0; k < len; k++) { put(X, y0 + k, S(4), 2); if (k < len * .6) put(X + 1, y0 + k, S(1), 2); if (k % 4 === 3 && rng(q, k + r * 40, s + 1) < .55) { X += d; } } } });

    /* 4 the turf. First where the clumps stand; the sod between them; then the clumps, back to front */
    const clumps = []; for (let x = FL(rng(0, 1, 60) * 20), q = 0; x < W - 14; q++) {
      const kd = rng(q, 8, 60), big = kd < .30, fold = kd > .80, w = fold ? pick(o.mat, rng(q, 2, 60)) : big ? pick([(o.wide[0] + o.wide[1]) >> 1, o.wide[1]], rng(q, 2, 60)) : pick([o.wide[0], o.wide[0] + (o.wide[1] - o.wide[0]) * .4 | 0], rng(q, 2, 60));
      if (x + w > W + 6) break;
      clumps.push({ x, w, h: fold ? pick([o.hang[0], (o.hang[0] + o.hang[1]) >> 1], rng(q, 3, 60)) : pick(o.hang, clamp(Math.pow(rng(q, 3, 60), 1.3) * .75 + (big ? .25 : 0), 0, .999)), r: pick(o.rise, rng(q, 4, 60)), q, mat: fold });
      if (fold && rng(q, 6, 60) < .8) clumps.push({ x: x + FL(w * (.15 + .5 * rng(q, 7, 60))), w: pick(o.wide, .2), h: pick(o.hang, .3 + .5 * rng(q, 9, 60)), r: o.rise[1], q: q + 400 });
      const g = rng(q, 5, 60); x += w + (g < .22 ? -FL(w * .2) : pick(o.gap, Math.pow((g - .22) / .78, 1.2)));
    }
    const sod = steps(7, 22, 61), sodUp = steps(6, 17, 62);
    for (let x = 0; x < W; x++) {
      const d = pick(o.sod, sod[x]), up = RD(sodUp[x] * 2.4);
      for (let k = -up; k < d; k++) put(x, line + k, k === -up ? G(3) : k > d - 3 ? G(1) : G(2), 3);
      const sh = 3 + RD(sod[x] * 3 + (H > 40 ? 2 : 0));
      for (let k = 0; k < sh; k++) { const y = line + d + k, under = get(x, y); put(x, y, under && under < SH1 ? (k < sh * .55 ? S(0) : S(1)) : k < sh * .55 ? SH1 : SH2, 1); }
    }
    const mass = (x0, y0, w, h, rise, q, z, full) => {
      const sh = new Map(), gp = new Map(); tussock((x, y, v) => { if (y < y0 + h + 14) gp.set(y * 8192 + x + 4096, v); }, x0, y0, w, h, rise, (k, s) => rng(q * 31 + k, s, 64));
      for (const c of gp.keys()) { const x = c % 8192 - 4096, y = FL(c / 8192); sh.set(x, Math.max(sh.has(x) ? sh.get(x) : -99, y)); }
      for (const [x, y] of sh) for (let k = full ? y0 : y0 + 2; k < y + 3; k++) { const v = get(x + 2, k); if (v >= S(1) && v <= S(4)) put(x + 2, k, S(0), 1); }
      for (const [c, v] of gp) put(c % 8192 - 4096, FL(c / 8192), G(v), z);
    };
    /* turf that folds over the lip in one soft mat: a rolled top, a calm front, a low uneven hem */
    const mat = (x0, w, h, q, z) => {
      const lobes = []; for (let x = 0, j = 0; x < w; j++) { let l = 12 + FL(rng(q, j, 91) * 22); if (w - x - l < 12) l = w - x; lobes.push([x, l, .55 + .45 * rng(q, j, 92)]); x += l; }
      for (const [lx, l, f] of lobes) for (let x = 0; x < l; x++) {
        const u = (x + .5) / l * 2 - 1, e = clamp(Math.min(lx + x, w - 1 - lx - x) / 9, 0, 1), d = RD(h * f * (.35 + .65 * Math.sqrt(1 - u * u * .94)) * (.35 + .65 * Math.sqrt(e)) + (rng(FL((lx + x) / 3), q, 93) - .5) * 3), up = RD(3 * e * (1 - u * u * .5)), X = x0 + lx + x;
        for (let k = 0; k < 4; k++) { const v = get(X + 2, line + d + k); if (v >= S(1) && v <= S(4)) put(X + 2, line + d + k, S(0), 1); }
        for (let k = -up; k < d; k++) { const t = (k + up) / (d + up); put(X, line + k, G(t < .30 ? (u < .1 && f > .7 && t > .06 ? 4 : 3) : t < .72 - .2 * Math.max(0, u) ? 2 : k > d - 3 ? 0 : 1), z); }
      }
    };
    clumps.sort((a, b) => a.h - b.h || a.x - b.x);
    clumps.forEach((c, ci) => c.mat ? mat(c.x, c.w, c.h, c.q, 8) : mass(c.x, line, c.w, c.h, c.r, c.q, 10 + FL(ci * 200 / clumps.length)));
    /* 5 slumps: a clod of turf that slid and caught lower down */
    if (o.slumps) place(o.slumps, 80, (x0, q, s) => {
      const w = 14 + FL(rng(q, 2, s) * 13), y0 = line + 22 + FL(rng(q, 3, s) * 16);
      mass(x0, y0, w, 10 + FL(rng(q, 4, s) * 7), 4, 900 + q, 215, true);
    });
    /* 6 no pixel stands alone: a lone one takes its left neighbour's slot (two passes) */
    for (let p = 0; p < 2; p++) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
      const v = get(x, y), l = get(x - 1, y), r = get(x + 1, y), u = y ? get(x, y - 1) : -1, d = y < H - 1 ? get(x, y + 1) : -1;
      if (v !== l && v !== r && v !== u && v !== d) px[y * W + x] = l === r || l === u || l === d ? l : r === u || r === d ? r : u >= 0 && u === d ? u : l;
    }
    return { W, H, line, idx: px };
  }
  /* ------------------------------------------------------------------------------------------ THE LIP OF A DROP WHOSE FACE IS HIDDEN
     TurfLip_Away   a brow that faces up the screen
     TurfLip_Side   a brow that runs up the screen, the drop on its right (mirrored, on its left)
     ...Low         a step of a metre or two in a field.   ...High   a cliff of seven metres and more.   RockLip_...   an edge of bare rock, no turf on it

     Nothing of the face can be seen, so the brow has to say it all, in one line that never breaks. Three rules, each learned from people who read the
     picture the wrong way round:
       the turf is palest where it bends over the edge, and nothing marks its near side: a shade there sets the foot of a bank on the lawn;
       past it the low ground goes straight on, under a narrow shadow in three flat, thin steps. It is never near black: a dark band there is a trench, or a crack in the lawn;
       the long grass stands up in front of the low ground, and that is what puts the ground behind it.
     No bushes: heads that stand up out of a hollow make a hedge of it.

     The steps of shade are the only soft pixels here: one alpha each, 118, 78 and 40. All else is 0 or 255.

     Kept the way the game lays them (ShoreBrowLipMath): u runs along the brow, the rows run OUT over the drop, and `line` is the row of the brow.
     It turns the first over (Facing.Up) and the second a quarter round (Facing.Right), so what stands up here, the grass, is drawn through
     `up`, which knows which way up will be. Nothing is lying on its side on the screen */
  /* dark: pixels of the first shade, of the second, of the third. deep: metres, how far out it is drawn; nobody walks there */
  const FAR = {}; for (const [n, h, line, dark, deep, seed, more] of [
    ['TurfLip_%Low', 64, 24, [4, 4, 4], .8, 9341], ['TurfLip_%', 96, 26, [6, 5, 5], 1.5, 9203], ['TurfLip_%High', 128, 30, [8, 7, 7], 2.4, 9281],
    ['RockLip_%Low', 64, 24, [4, 4, 4], .7, 9437, { bare: true }], ['RockLip_%', 96, 26, [6, 5, 5], 1.4, 9397, { bare: true }]]) {
    FAR[n.replace('%', 'Away')] = Object.assign({ w: 2048, h, line, seed, dark, deep }, more); FAR[n.replace('%', 'Side')] = Object.assign({ w: 2048, h, line, seed: seed + 31, side: true, dark: dark.map(v => Math.max(3, RD(v * .85))), deep: +(deep * .87).toFixed(1) }, more); }
  const FA = 30, FB = 31, FC = 32, FARSHADE = { 30: 118, 31: 78, 32: 40 };
  function far(name) {
    const o = FAR[name], { w: W, h: H, line, seed: R, side } = o, px = new Uint8Array(W * H), wx = (x) => ((x % W) + W) % W, rng = (a, b, s) => hash2(a, b, R + s);
    const put = (u, k, v) => { const y = line + k; if (y >= 0 && y < H) px[y * W + wx(u)] = v; }, get = (x, y) => y < 0 || y >= H ? 0 : px[y * W + wx(x)];      /* k: pixels out over the drop */
    const up = (u, k, dx, h, v) => side ? put(u + h, k + dx, v) : put(u + dx, k + h, v);                                                  /* a pixel dx right of, h above, a point of the brow */
    const steps = (lo, hi, s) => { const a = new Float32Array(W); let x = 0, q = 0; while (x < W) { let len = lo + FL(rng(q, 1, s) * (hi - lo + 1)); if (W - x - len < lo) len = W - x; const v = rng(x + len >= W ? 0 : q, 2, s); for (let i = 0; i < len && x < W; i++) a[x++] = v; q++; } return a; };
    /* no line jumps more than `m` pixels from one column to the next: a break is a short slope of whole pixels, not a square notch */
    const ease = (a, m) => { for (let p = 0; p < 2; p++) { for (let x = 0; x < W; x++) a[x] = Math.min(a[x], a[wx(x - 1)] + m); for (let x = W - 1; x >= 0; x--) a[x] = Math.min(a[x], a[wx(x + 1)] + m); } return a; };
    const run = (f, m) => ease(Int16Array.from({ length: W }, (_, x) => RD(f(x))), m);
    const b1 = steps(9, 26, 1), b2 = steps(4, 9, 2), brow = run((x) => (b1[x] - .5) * 5 + (b2[x] - .5) * 2, 2);

    /* 1 past the brow the low ground lies in a narrow shadow, three flat steps of it, so it is seen to run in under the brow */
    const edge = (at, w, s) => { const a = steps(16, 52, s), b = steps(6, 17, s + 1), c = steps(3, 7, s + 2); return (x) => at + (a[x] - .5) * w + (b[x] - .5) * w * .6 + (c[x] - .5) * 3; }, [D, S1, S2] = o.dark, e0 = edge(D, D * .5, 11), e1 = edge(S1, S1 * .7, 14), e2 = edge(S2, S2 * .7, 17), q0 = run((x) => Math.max(3, e0(x)), 2), q1 = run((x) => q0[x] + Math.max(2, e1(x)), 2), q2 = run((x) => q1[x] + Math.max(2, e2(x)), 2);
    for (let x = 0; x < W; x++) for (let k = -3; k <= q2[x]; k++) put(x, brow[x] + k, k <= q0[x] ? FA : k <= q1[x] ? FB : FC);

    /* 2 bare rock has no turf: a pale broken rim in blocks, each a pixel or two in or out of its neighbour, a lit edge where it catches the light and a joint here and there that runs back into the floor */
    if (o.bare) { const e1 = steps(11, 38, 31), e2 = steps(4, 10, 32), t1 = steps(16, 52, 33), back = steps(9, 26, 34); for (let x = 0; x < W; x++) { const y0 = brow[x] + RD((e1[x] - .5) * 7 + (e2[x] - .5) * 3), d = 4 + RD(back[x] * 5), lit = e1[x] > .3; for (let k = 6; k > -d; k--) put(x, y0 + k, k > 3 ? FA : k > 1 ? ST(0) : k > 0 ? ST(lit ? 2 : 1) : k > -3 ? (lit ? PA(1) : ST(2)) : t1[x] > .62 ? PA(0) : ST(2)); if (e1[x] !== e1[wx(x + 1)] && t1[x] > .4) for (let k = 3, X = x; k > -d - 5; k--) { if (k % 4 === 0 && rng(x, k + 20, 35) < .5) X += rng(x, k + 40, 35) < .5 ? -1 : 1; put(X, y0 + k, ST(0)); } } }
    /* 3 the turf: palest on the bend */
    const u1 = steps(7, 19, 31), dn = steps(9, 28, 32), dn2 = steps(3, 7, 33), torn = steps(14, 46, 34), over = run((x) => 2 + u1[x] * 3, 1), deep = run((x) => 5 + dn[x] * 6 + dn2[x] * 3, 2);
    if (!o.bare) for (let x = 0; x < W; x++) { const y0 = brow[x], a = over[x], d = deep[x], bare = torn[x] < .14; for (let k = -a; k < d; k++) { const c = k + a; if (bare && c < 6) put(x, y0 - k, c < 2 ? S(4) : S(3)); else put(x, y0 - k, c < 2 || (c < 4 && u1[x] > .4) ? G(4) : G(3)); } }
    /* 4 long grass standing on it: fans of blades, tall ones in clumps, short ones between. Along a side they lean out over the drop */
    if (!o.bare) for (let x = 4, i = 0; x < W - 12; i++) {
      const big = rng(i, 1, 40) < .42, n = big ? 6 + FL(rng(i, 2, 40) * 6) : 3 + FL(rng(i, 2, 40) * 4), tall = big ? 13 + rng(i, 3, 40) * 9 : 6 + rng(i, 3, 40) * 5, wind = (side ? .3 : .10) + (rng(i, 4, 40) - .5) * .24, Y = brow[wx(x + n)] + (side ? -n - 1 : 0);
      for (const back of [1, 0]) for (let k = back; k < n; k += 2) {
        const c = n > 1 ? k / (n - 1) * 2 - 1 : 0, h = RD(tall * (1 - .42 * c * c) * (.72 + .5 * rng(i * 13 + k, 5, 40))), lean = c * .34 + wind;
        for (let q = -4; q < h; q++) { const X = RD(k * 2 + lean * q + (q > h * .6 ? lean * (q - h * .6) * .8 : 0)), v = back ? (q > h * .5 ? 2 : 1) : q > h - 5 ? 4 : q > h * .35 ? 3 : 2; up(x, Y, X, q + 2, G(v)); if (q < h * .72) up(x, Y, X + 1, q + 2, G(back ? 1 : q > h * .35 ? 2 : 1)); }
      }
      x += (side ? 13 + n : n * 2) + (big ? 2 + FL(rng(i, 6, 40) * 11) : 1 + FL(rng(i, 6, 40) * 7));
    }
    for (let p = 0; p < 2; p++) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const v = get(x, y), l = get(x - 1, y), r = get(x + 1, y), u = y ? get(x, y - 1) : -1, d = y < H - 1 ? get(x, y + 1) : -1; if (v !== l && v !== r && v !== u && v !== d) px[y * W + x] = l === r || l === u || l === d ? l : r === u || r === d ? r : u >= 0 && u === d ? u : l; }
    return { W, H, line, idx: px };
  }

  const cache = {};
  const seasonsOf = () => C.LIP_SEASONS || { summer: { grass: SUMMER, straw: '#9a8d58' } };
  function lip(name, season) {
    const d = cache[name] || (cache[name] = FAR[name] ? far(name) : draw(name)), se = seasonsOf()[season || 'summer'];
    if (!se) throw new Error('coast-11: no season ' + season);
    const pal = [null, ...se.grass, ...SOIL, ...STONE, ...ROCK, se.straw, SHADE, SHADE, ...RED, ...PALE, FARTONE, FARTONE, FARTONE].map(h => h && P.h2r(h)), rgba = new Uint8ClampedArray(d.W * d.H * 4);
    for (let i = 0; i < d.idx.length; i++) { const v = d.idx[i]; if (!v) continue; const c = pal[v]; rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = v === SH1 ? 190 : v === SH2 ? 110 : FARSHADE[v] || 255; }
    return { W: d.W, H: d.H, line: d.line, rgba, idx: d.idx };
  }
  /* one tuft on its own, for the pieces. put(x, y, k) with k the grass colour, 0 darkest to 4 */
  function tuft(put, y0, w, h, seed) { tussock((x, y, k) => put(x, y, k), 0, y0, w, h, 5, (a, b) => hash2(a, b, seed)); }
  C.LIP = { STRIPS, FAR, SUMMER, SOIL, ROCK, STONE, tuft, tussock }; C.lip = lip;
})(typeof globalThis !== 'undefined' ? globalThis : window);
