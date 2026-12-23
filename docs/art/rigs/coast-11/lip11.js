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
  const STONE = ['#4a4640', '#6e685d', '#8a8478'], SHADE = '#160d0a';
  /* slots: 1-5 grass · 6-10 soil · 11-13 stone · 14-18 rock · 19 straw · 20 near shade (190) · 21 far shade (110) */
  const G = (k) => 1 + k, S = (k) => 6 + k, ST = (k) => 11 + k, K = (k) => 14 + k, STRAW = 19, SH1 = 20, SH2 = 21;
  const STRIPS = {
    TurfLip: { w: 2048, h: 96, line: 10, seed: 9127, gap: [5, 34], wide: [15, 78], hang: [15, 38], rise: [2, 7], sod: [3, 8], apron: [30, 55], stones: 30, roots: 26, slumps: 7 },
    TurfLip_Bank: { w: 2048, h: 128, line: 10, seed: 9137, gap: [5, 34], wide: [15, 78], hang: [14, 34], rise: [2, 7], sod: [3, 8], apron: [22, 38], stones: 22, roots: 22, slumps: 5, riser: [40, 50] },
    TurfLip_Edge: { w: 2048, h: 32, line: 8, seed: 9131, gap: [8, 36], wide: [13, 58], hang: [7, 15], rise: [2, 5], sod: [3, 5], apron: [0, 0], stones: 0, roots: 0, slumps: 0 },
    TurfLip_Ledge: { w: 2048, h: 96, line: 10, seed: 9151, gap: [12, 52], wide: [14, 44], hang: [8, 18], rise: [1, 4], sod: [3, 5], apron: [0, 0], stones: 0, roots: 0, slumps: 0, tread: [38, 52] },
  };

  function draw(name) {
    const o = STRIPS[name]; if (!o) throw new Error('coast-11: no strip ' + name);
    const { w: W, h: H, line, seed: R } = o, px = new Uint8Array(W * H), top = new Uint8Array(W * H);
    const wx = (x) => ((x % W) + W) % W, rng = (a, b, s) => hash2(a, b, R + s), pick = (r, q) => r[0] + FL(q * (r[1] - r[0] + 1));
    const put = (x, y, v, z) => { if (y < 0 || y >= H) return; const i = y * W + wx(x); if ((z || 0) < top[i]) return; px[i] = v; top[i] = z || 0; };
    const get = (x, y) => y < 0 || y >= H ? 0 : px[y * W + wx(x)];
    const noise = (x, size, s) => fbmP(wx(x) / W, .5, Math.max(1, RD(W / size)), 1, R + s, 2);
    const patch = (x, y, sx, sy, s) => fbmP(wx(x) / W, y / H, RD(W / sx), Math.max(1, RD(H / sy)), R + s, 2);
    /* a stepped run along the strip: runs of lo to hi pixels, each its own level 0 to 1 */
    const steps = (lo, hi, s) => { const a = new Float32Array(W); let x = 0, q = 0; while (x < W) { let len = pick([lo, hi], rng(q, 1, s)); if (W - x - len < lo) len = W - x; const v = rng(q, 2, s); for (let i = 0; i < len && x < W; i++) a[x++] = v; q++; } return a; };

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
        const cuts = []; let x = 0, q = 0; while (x < W) { let w = lo + FL(rng(q, 1, s) * (hi2 - lo)); if (W - x - w < lo) w = W - x; cuts.push([x, w, q]); x += w; q++; }
        for (const [x0, w, n] of cuts) {
          const r = (k) => rng(n, k, s), l = RD(w * (.16 + .22 * r(2))), rt = RD(w * (.14 + .20 * r(3))), out = r(4) < .55, tone = r(5) < .66 ? 3 : 2, lean = 2 + r(6) * 4, st = 4 + FL(r(7) * 5), under = r(8) < .5;
          for (let y = 0; y < H; y++) { const jg = RD((rng(FL((y + n) / 6), n, s + 1) - .5) * 3);
            for (let d = -5; d < w + 5; d++) { const X = wx(x0 + d), t = top(X), bt = bot(X); if (y < t || y >= bt) continue; const v = (y - t) / Math.max(1, bt - t), a = d + jg * (d < w / 2 ? 1 : -1) + RD(lean * (v - .5) * (d < w / 2 ? 1 : -1)); if (a < 0 || a >= w) continue;
              const k = y - t - RD((rng(FL(d / st), n, s + 2) - .5) * 2.4); let c = a < l ? Math.min(3, tone + 1) : a >= w - rt ? 1 : tone; if (a >= w - 2) c = 0;
              if (out && k < 2 && a < w - 2) c = a >= w - rt ? 2 : 4; else if (!out && under && k < 3) c = k < 2 ? 0 : 1;
              const u = get(X, y); if (!u || u >= SH1 || u >= K(0) && u <= K(4)) put(X, y, K(c), 1); } } }
      };
      const mid = steps(12, 40, 34), split = (x) => base[wx(x)] + RD(deep[wx(x)] * (.40 + .22 * mid[wx(x)]));
      for (let x = 0; x < W; x++) for (let k = 0; k < deep[x]; k++) { const u = get(x, base[x] + k); if (!u || u >= SH1) put(x, base[x] + k, K(1), 1); }
      course((x) => base[x], (x) => split(x), 35, 26, 74); course((x) => split(x), (x) => base[x] + deep[x], 37, 30, 88);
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
      const big = rng(q, 8, 60) < .34, w = big ? pick([o.wide[0] + (o.wide[1] - o.wide[0]) * .5 | 0, o.wide[1]], rng(q, 2, 60)) : pick([o.wide[0], o.wide[0] + (o.wide[1] - o.wide[0]) * .38 | 0], rng(q, 2, 60));
      if (x + w > W + 6) break;
      clumps.push({ x, w, h: pick(o.hang, clamp(rng(q, 3, 60) * .7 + (big ? .3 : 0), 0, .999)), r: pick(o.rise, rng(q, 4, 60)), q });
      const g = rng(q, 5, 60); x += w + (g < .30 ? -FL(w * .22) : pick(o.gap, (g - .30) / .7));
    }
    const sod = steps(7, 22, 61), sodUp = steps(6, 17, 62);
    for (let x = 0; x < W; x++) {
      const d = pick(o.sod, sod[x]), up = RD(sodUp[x] * 2.4);
      for (let k = -up; k < d; k++) put(x, line + k, k === -up ? G(3) : k > d - 3 ? G(1) : G(2), 3);
      const sh = 3 + RD(sod[x] * 3 + (H > 40 ? 2 : 0));
      for (let k = 0; k < sh; k++) { const y = line + d + k, under = get(x, y); put(x, y, under && under < SH1 ? (k < sh * .55 ? S(0) : S(1)) : k < sh * .55 ? SH1 : SH2, 1); }
    }
    /* a clump: one heavy mass with a rolled, lit crown and a ragged hem of three to nine pointed locks. The locks
       touch; only the lower part of the hem opens between them, so it reads as a mat of long grass, not as fingers */
    const mass = (x0, y0, w, h, rise, q, z, full) => {
      const n = clamp(RD(w / 7.5), 2, 12), edge = [0]; for (let j = 0; j < n; j++) edge.push(edge[j] + 1 + rng(q, j, 64) * .9); const E = edge.map(v => v / edge[n] * w);
      const hem = [], crown = [], own = [];
      for (let x = 0; x < w; x++) {
        let j = 0; while (j < n - 1 && x + .5 >= E[j + 1]) j++;
        const mid = (j + .5) / n * 2 - 1, wl = E[j + 1] - E[j], u = clamp(((x + .5 - E[j]) / wl - (.5 + mid * .28)) / .62, -1, 1), len = h * (1 - .52 * Math.pow(Math.abs(mid), 2.4)) * (.62 + .46 * rng(q, j, 65));
        hem.push(Math.max(4, RD(len * (1 - .50 * Math.pow(Math.abs(u), 1.25))))); own.push(j);
        const e = 1 - Math.pow((x + .5 - w / 2) / (w / 2), 2); crown.push(RD(rise * Math.pow(e, .55) * (.45 + .8 * rng(own[x], q, 63))));
      }
      for (let x = 2; x < w + 3; x++) { const d = (hem[Math.min(w - 1, x - 2)] || 0) + 3; for (let k = full ? 0 : 3; k < d; k++) { const v = get(x0 + x, y0 + k); if (v >= S(1) && v <= S(4)) put(x0 + x, y0 + k, S(0), 1); } }
      /* rows are read through a small lean, so the hem sways and the outer locks turn away; whole pixels only */
      const sway = (rng(q, 1, 71) - .5) * 5, up = Math.max(...crown);
      for (let k = -up; k < h * 1.1; k++) for (let X = -7; X < w + 7; X++) {
        const c = X / w * 2 - 1, t0 = clamp(k / h, 0, 1), x = X - RD((c * 3.2 + sway) * t0 * t0);
        if (x < 0 || x >= w || k < -crown[x] || k >= hem[x]) continue;
        const j = own[x], in0 = x - FL(E[j]), wl = FL(E[j + 1]) - FL(E[j]), t = k / hem[x], tone = rng(q, j, 68), roll = 2 + FL(rng(q, j, 72) * 5), streak = FL(rng(q, j, 73) * Math.max(1, wl - 3)), lit = tone < .62 && c < .75;
        let v = k < roll ? G(3) : t < .74 ? G(2) : G(1);
        if (lit && in0 >= streak && in0 < streak + 2 && t < .30 + tone * .55) v = k < roll + 3 ? G(4) : G(3);
        else if (k < -crown[x] + 1 && lit) v = G(4);
        if (in0 >= wl - 1 && j < n - 1 && k > roll) v = t > .38 ? G(0) : G(1);
        else if (in0 >= wl - 2 && j < n - 1 && t > .45) v = G(1);
        if (x > w * .88 && k >= 0) v = Math.min(v, G(1));
        if (t > .70 && in0 < 2 && rng(q, j, 69) < .12) v = STRAW;
        put(x0 + X, y0 + k, v, z);
      }
    };
    clumps.sort((a, b) => a.h - b.h || a.x - b.x);
    clumps.forEach((c, ci) => mass(c.x, line, c.w, c.h, c.r, c.q, 10 + FL(ci * 200 / clumps.length)));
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
  const cache = {};
  const seasonsOf = () => C.LIP_SEASONS || { summer: { grass: SUMMER, straw: '#9a8d58' } };
  function lip(name, season) {
    const d = cache[name] || (cache[name] = draw(name)), se = seasonsOf()[season || 'summer'];
    if (!se) throw new Error('coast-11: no season ' + season);
    const pal = [null, ...se.grass, ...SOIL, ...STONE, ...ROCK, se.straw, SHADE, SHADE].map(h => h && P.h2r(h)), rgba = new Uint8ClampedArray(d.W * d.H * 4);
    for (let i = 0; i < d.idx.length; i++) { const v = d.idx[i]; if (!v) continue; const c = pal[v]; rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = v === SH1 ? 190 : v === SH2 ? 110 : 255; }
    return { W: d.W, H: d.H, line: d.line, rgba, idx: d.idx };
  }
  /* one tuft on its own, for the pieces: the same heavy mass. put(x, y, k) with k the grass colour, 0 darkest to 4 */
  function tuft(put, y0, w, h, seed) {
    const n = Math.max(3, Math.round(w / 7)), r = (a, b) => hash2(a, b, seed); let x = 0;
    for (let j = 0; j < n; j++) { const wl = j === n - 1 ? w - x : Math.max(4, Math.round(w / n + (r(j, 1) - .5) * 4)), mid = (j + .5) / n * 2 - 1, len = h * (1 - .5 * mid * mid) * (.66 + .4 * r(j, 2)), up = Math.round((1 - mid * mid) * 5 * (.5 + .7 * r(j, 3))), lit = r(j, 4) < .55 && mid < .6;
      for (let q = 0; q < wl && x + q < w; q++) { const u = Math.abs((q + .5) / wl * 2 - 1), d = Math.max(3, Math.round(len * (1 - .5 * Math.pow(u, 1.3)))); for (let k = -up; k < d; k++) { const t = k / d; let v = k < 3 ? 3 : t < .7 ? 2 : 1; if (lit && q > 0 && q < 3 && t < .45) v = k < 4 ? 4 : 3; if (q >= wl - 1 && j < n - 1 && k > 2) v = t > .4 ? 0 : 1; if (mid > .7) v = Math.min(v, 1); put(x + q, y0 + k, v); } } x += wl; }
  }
  C.LIP = { STRIPS, SUMMER, SOIL, ROCK, STONE, tuft }; C.lip = lip;
})(typeof globalThis !== 'undefined' ? globalThis : window);
