/* NEW SCOTLAND: THE GRANITE FACE. Great rounded blocks, few joints, no beds.

     NscGranite.face(aspect, slope)      -> { b, ch }   ch: '' (lit), _index, _normal, _mask, as PxCliffFace.channels gives them
     PxCliffFace.DEF.basalt.paint = NscGranite.painter()    the game's own recipe: painter in, face(), channels(), painter back

   A painter of its own on the kit's frame: 384 x 288 px, 12 x 9 m, left meets right and top meets bottom. Colours are the kit's own greys, rows 12 to 17 of
   the shared table, so no row is added. How it is built, biggest first:
     1 MASSES  nine blocks four to eight metres across that lap over one another, each a rounded whaleback: a lit crown at its upper left, a wide plain front,
               a shaded flank at its lower right. A few loose ones lie between.
     2 LAPS    a mass that stands in front throws a seam and a little shade on the one behind, on the side away from the light only: nothing is outlined.
     3 SHEETS  granite sheds shells: on some blocks one curved step, a lit lip with shade under it.
     4 A FEW   short cracks, a pale lichen patch. Nothing under two pixels.
   Every edge is a stair of whole pixels on a 2 px grain. Same seed, same rock. */
(function (root) {
  'use strict';
  const P = root.PxLang, PF = root.PxCliffFace; if (!P || !PF) throw new Error('graniteFace.js: load pixelLanguage.js and pxCliffFaceRig.js first');
  const { hash2, clamp } = P, FL = Math.floor, RD = Math.round, ABS = Math.abs, ASP = ['W', 'SW', 'S', 'SE', 'E'], ROW0 = 12;
  const md = (a, n) => ((a % n) + n) % n, wrap = (d, n) => d - n * RD(d / n), ss = (a, b, v) => { v = clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); };
  /* smooth noise that repeats every n x m */
  const vn = (x, y, cx, cy, n, m, s) => { const u = x / n * cx, v = y / m * cy, X = FL(u), Y = FL(v), a = ss(0, 1, u - X), b = ss(0, 1, v - Y), h = (i, j) => hash2(md(i, cx), md(j, cy), s); return (h(X, Y) * (1 - a) + h(X + 1, Y) * a) * (1 - b) + (h(X, Y + 1) * (1 - a) + h(X + 1, Y + 1) * a) * b; };
  /* the masses, front to back by z: a dozen that lap over one another, then a few loose ones at the feet of the joints */
  function masses(n, m, S) { const out = [], rows = 3, rh = m / rows; for (let r = 0; r < rows; r++) { const k = 3, cw = n / k, off = hash2(r, 2, S) * cw * .5 + r * cw * .5; for (let c = 0; c < k; c++) { const q = (a) => hash2(r * 11 + c, a, S + 40), big = q(8) < .4;
      out.push({ x: off + (c + .5 + (q(1) - .5) * .42) * cw, y: (r + .5 + (q(2) - .5) * .4) * rh, rx: cw * (big ? .74 : .54) + q(3) * 14, ry: rh * (big ? .92 : .66) + q(4) * 14, t: q(5), e: 2.7 + q(6) * 1.5, tilt: (q(7) - .5) * .5, z: q(9), id: out.length }); } }
    const N0 = out.length; for (let i = 0; i < 6; i++) { const q = (a) => hash2(i, a, S + 90); out.push({ x: q(1) * n, y: q(2) * m, rx: 17 + q(3) * 20, ry: 12 + q(4) * 13, t: q(5), e: 2.6, tilt: (q(7) - .5) * .6, z: .6 + q(9) * .4, id: N0 + i, small: 1 }); } return out; }
  function draw(n, m, aspect, seed) {
    const S = seed + Math.max(0, ASP.indexOf(aspect)) * 131, B = masses(n, m, S), ORD = B.slice().sort((p, q) => q.z - p.z), N = n * m, tr = new Int8Array(N), bd = new Uint8Array(N), ac = new Uint8Array(N), ht = new Float32Array(N), nx = new Float32Array(N), ny = new Float32Array(N), id = new Int16Array(N);
    const LX = -.66, LY = -.75, G = 2;
    const dist = (b, x, y) => { const dx = wrap(x - b.x, n), dy = wrap(y - b.y, m), u = (dx + dy * b.tilt) / b.rx, v = (dy - dx * b.tilt * .4) / b.ry; return [Math.pow(Math.pow(ABS(u), b.e) + Math.pow(ABS(v), b.e), 1 / b.e), u, v]; };
    const bend = (x, y) => [x + (vn(x, y, 11, 8, n, m, S + 1) - .5) * 22 + (vn(x, y, 40, 30, n, m, S + 2) - .5) * 6, y + (vn(x, y, 11, 8, n, m, S + 3) - .5) * 17 + (vn(x, y, 40, 30, n, m, S + 4) - .5) * 6];
    const front = (x, y) => { for (const q of ORD) { const d = dist(q, x, y); if (d[0] < 1) return [q, d]; } return null; };
    const cell = (cx, cy) => { const [x, y] = bend(cx * G + 1, cy * G + 1), f = front(x, y); if (!f) return { tier: -3, band: 1, ai: -1, h: -5, Nx: 0, Ny: .2, k: 9 };
      const [q, [d, u, v]] = f, R = Math.min(q.rx, q.ry), gap = (1 - d) * R; let tier = q.t < .22 ? -1 : q.t > .62 ? 1 : 0, band = 2, k = 0;
      /* in the lap of a mass that stands in front: the seam, then its shade, on the side away from the light */
      let lap = 0; for (const o of ORD) { if (o.z <= q.z) break; for (const s of [3, 7, 12]) if (dist(o, x + LX * s, y + LY * s)[0] < 1) { lap = Math.max(lap, s === 3 ? 3 : s === 7 ? 2 : 1); } if (!lap && dist(o, x - LX * 2, y - LY * 2)[0] < 1) lap = -1; }
      /* the shoulder: a crown that looks up and left, a flank that looks down and right, and between them a wide plain front */
      const L = Math.hypot(u, v) || 1, w = q.small ? 6 : 24, edge = clamp(1 - gap / w, 0, 1), st = Math.pow(edge, 1.5) * .9 + ss(.4, 1, d) * .35, Nx = u / L * st, Ny = v / L * st, lit = Nx * LX + Ny * LY;
      if (lit > .7) { band = 4; tier = Math.min(tier, 0); } else if (lit > .36) { if (tier < 1) { tier += 1; band = 2; } else band = 3; } else if (lit > .2) band = tier < 0 ? 3 : 2; else if (lit < -.62) { tier -= 1; band = 1; } else if (lit < -.26) band = 1;
      else if (!q.small) { const g = vn(x + v * 26, y * .5 + u * 18, 7, 4, n, m, S + 6); if (g > .62) tier = Math.min(1, tier + 1); else if (g < .3) tier -= 1; }
      if (lap === 3) { tier = -3; band = 0 + (q.t > .5 ? 1 : 0); k = 2; } else if (lap === 2) { tier = Math.max(-3, tier - 1); band = 1; } else if (lap === 1 && band > 1) band = 1;
      /* one shed shell to some of the big ones: a lit lip, the step's shade under it */
      if (!q.small && !lap && hash2(q.id, 21, S) < .7) { const r = .46 + hash2(q.id, 22, S) * .26, t0 = hash2(q.id, 23, S) * 6.28, a = ABS(wrap(Math.atan2(v, u) - t0, 6.283)); if (a < 1.05) { const g = (d - r) * R, up = v * .75 + u * .66 < 0; if (g > 0 && g < 2.4) { if (up) { band = 3; tier = Math.min(1, tier + 1); } else { band = 1; tier = Math.max(-3, tier - 1); } } else if (g >= 2.4 && g < 7 && up && band === 2) band = 1; } }
      tier = clamp(tier, -3, 1); if (tier === 1 && band > 3) band = 3;
      return { tier, band, ai: q.id, h: 4 - st * 7 + q.z * 5, Nx, Ny, k }; };
    const W = n / G, H = m / G, C = []; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) C.push(cell(x, y)); const at = (x, y) => C[md(y, H) * W + md(x, W)];
    /* short cracks that run down from a crown, wandering, never across a whole block */
    for (let i = 0; i < 9; i++) { const q = B[(i * 4 + 1) % 9], r = (a) => hash2(i, a, S + 300); let x = q.x + (r(1) - .5) * q.rx, y = q.y - q.ry * (.55 - r(2) * .5); const len = 16 + r(3) * 34; { let a = x, b = y, ok = 0; for (; ok < 9; ok++) { const c = at(FL(a / G), FL(b / G)); if (c.ai !== q.id || c.k || c.band === 1) break; b += 2; } if (ok < 9) continue; } let dx = (r(4) - .5) * .8; for (let k = 0; k < len; k++) { const c = at(FL(x / G), FL(y / G)); if (c.ai !== q.id || c.k) break; c.k = 1; c.tier = Math.max(-3, c.tier - 2); c.band = 1; const e = at(FL(x / G) + 1, FL(y / G)); if (e.ai === q.id && !e.k && e.band < 4) e.band++; y += 2; x += dx * 2; if (k % 4 === 3) dx = clamp(dx + (hash2(i, k, S + 301) - .5) * 1.5, -1, 1); } }
    /* lichen: a few flat pale patches on the flats */
    for (let i = 0; i < 4; i++) { const x = hash2(i, 1, S + 400) * W, y = hash2(i, 2, S + 400) * H, r = 1.8 + hash2(i, 3, S + 400) * 2.4; for (let b = -7; b <= 7; b++) for (let a = -9; a <= 9; a++) { if (Math.hypot(a / 1.35, b) + (hash2(FL((x + a) / 2), FL((y + b) / 2), S + 401) - .5) * 2.6 > r) continue; const c = at(FL(x + a), FL(y + b)); if (!c.k && c.band >= 2 && c.tier > -2) c.ac = 1; } }
    /* no cell stands alone in its tone */
    const tone = (c) => (c.ac || 0) * 100 + c.tier * 6 + c.band; for (let pass = 0; pass < 3; pass++) { const fix = []; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const c = at(x, y), nb = [at(x - 1, y), at(x + 1, y), at(x, y - 1), at(x, y + 1)], same = nb.filter(q => tone(q) === tone(c)).length; if (same < 1 || (same === 1 && pass < 2)) { const cnt = new Map(); for (const q of nb) cnt.set(tone(q), (cnt.get(tone(q)) || 0) + 1); const best = nb.slice().sort((p, q) => cnt.get(tone(q)) - cnt.get(tone(p)))[0]; if (cnt.get(tone(best)) > 1 || same < 1) fix.push([y * W + x, best]); } } for (const [i, q] of fix) C[i] = Object.assign({}, C[i], { tier: q.tier, band: q.band, ac: q.ac, k: q.k }); }
    for (let y = 0; y < m; y++) for (let x = 0; x < n; x++) { const c = at(x >> 1, y >> 1), i = y * n + x; tr[i] = c.tier; bd[i] = c.band; ac[i] = c.ac || 0; ht[i] = c.h; nx[i] = c.Nx; ny[i] = c.Ny; id[i] = c.ai; }
    return { tr, bd, ac, ht, nx, ny, id }; }
  function painter(o) { o = Object.assign({ seed: 4111 }, o); return function (c) { const { t, n, m, pal } = c, aspect = Object.keys(PF.ASPECT).find(k => PF.ASPECT[k] === c.A) || 'S', f = draw(n, m, aspect, o.seed); for (let i = 0; i < n * m; i++) t.set(i % n, FL(i / n), f.ac[i] ? pal.silt : pal.rock, f.bd[i], f.ht[i], 1); t.nsc = { f, pal: new Uint8Array(t.pal), band: new Int8Array(t.band), h: new Float32Array(t.h) }; }; }
  /* the plan's own tiers and planes in place of the kit's mosaic, as coast-11 does for its stone; a face by anybody else passes through untouched */
  function finish(b) { const q = b.tile.nsc; if (!q) return b; const { f } = q, N = b.n * b.m; b.tile.pal.set(q.pal); b.tile.band.set(q.band); b.tile.h.set(q.h); b.edge.fill(0); for (let i = 0; i < N; i++) { b.shd[i] = 0; b.tierU[i] = f.ac[i] ? 0 : f.tr[i]; b.tierA[i] = f.ac[i] ? 0 : clamp(f.tr[i] + (b.A.shift > 0 ? 1 : b.A.shift < 0 ? -1 : 0), -3, 1); const k = .22, z = 1 / Math.hypot(f.nx[i] * k, f.ny[i] * k, 1); b.nx[i] = f.nx[i] * k * z; b.ny[i] = f.ny[i] * k * z; b.nz[i] = z; b.cav[i] = .5; b.mao[i] = .75; }
    let h0 = 1e9, h1 = -1e9; for (let i = 0; i < N; i++) { const h = b.tile.h[i] * .1 + b.mf[i] * 3; if (h < h0) h0 = h; if (h > h1) h1 = h; } b.hRange = [h0, h1]; return b; }
  if (!PF.channels.nsc) { const kit = PF.channels, w = function (b, o) { return kit.call(PF, finish(b), o); }; Object.assign(w, kit); w.nsc = true; PF.channels = w; }
  function face(aspect, slope, o) { const D = PF.DEF.basalt, keep = D.paint; D.paint = painter(o); try { const b = PF.face('basalt', aspect || 'S', 1, { slope: slope || 'wall', z: 1 }); return { b, ch: PF.channels(b, { index: true }) }; } finally { D.paint = keep; } }
  root.NscGranite = { painter, face, draw, finish, ROW0 };
})(typeof globalThis !== 'undefined' ? globalThis : window);
