'use strict';
/* falls.cjs: THE FALLS' WATER, as animation frames over the Falls' rock (structure.nmc_the_falls_water, the set pieces kit's cascade,
   baked rock only by the key scenes bake, #1672). Node 18+, built-ins only.
   The rock is rendered here exactly as that bake renders it (NmcSetPieces.render('cascade', the record's dir, the record's options),
   14:00, cloud 0.1, wind 0.3, unlit, ringless), only to know where its pixels are, how near each is, and its colours. The water is
   painted pixel by pixel through the same camera (32 px = 1 m, 40 deg, dir 0: local +x downstream to the right of the picture), on the
   kit's own water surface (NmcSetPieces.fallsZ and lipOff: the three lips, their curtains, the treads and the pool):
     the falling sheet over each lip   streaks along the fall, a lit run sliding down each streak frame by frame; the lip's pale edge
                                       and the glassy tongue just above it
     foam at each foot                 clumps of white water boiling off the foot and drifting downstream, thinning with distance
     foam rings                        arcs spreading from each foot, one ring-spacing per loop, broken across the channel
     the water surface                 every pixel of the channel the rock does not hide is water: lighter where it runs (the reach
                                       above the first lip and the treads), darker in the pool and darker again further out, with
                                       foam lanes drifting on it; the reach and the pool's far end stop at a ragged edge, where the
                                       scene's own water carries on. So the Falls read as water on any ground
     wet rock                          the rock the spray reaches (round each foot and beside each curtain) one tone darker
   Eight flat water tones (TONES: white water w0 to w3, the glassy tongue w4, the surface s0 to s2) and the rock's own colours darkened
   by one fixed map: no dither, no gradient, no lone pixel. FRAMES frames loop: every moving pattern repeats after exactly one cycle.
   Where the rock stands nearer the camera than the water, the frame is clear, so the rock shows; laid over the rock sprite at the same
   ground point (the cascade's origin) the frames meet it pixel for pixel. The frame is larger than the rock sprite: the reach, the
   third foot and the pool run past the rock's own box. frames() gives where the rock sprite's top left falls in the frame (rockAt). */
const path = require('path');
const REC = require('./lib/keySceneRecord.cjs'), LOOK = require('./lib/look.cjs');
const ROOT = path.resolve(__dirname, '../../../..');
const RECORD = 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_the_falls.asset', ID = 'structure.nmc_the_falls_water';
const SKY = { time: 14, cloud: 0.1, wind: 0.3 }, PPU = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const FRAMES = 8;
// white water w0..w3 (white, pale, pale blue-grey, blue-grey), the glassy tongue w4; the water surface: s0 where it runs (the reach and
// the treads), s1 the pool, s2 the pool further out
const TONES = { w0: [242, 246, 243], w1: [214, 226, 224], w2: [180, 198, 199], w3: [145, 169, 174], w4: [109, 139, 148], s0: [129, 158, 166], s1: [100, 131, 142], s2: [86, 116, 127] };
const ORDER = ['w0', 'w1', 'w2', 'w3', 'w4', 's0', 's1', 's2'];
// wet rock: the dry stone's colour times the set pieces kit's own redstoneWet / redstone ratio (the mean over its six steps, per channel)
const WET = (c) => [Math.round(c[0] * 0.69), Math.round(c[1] * 0.67), Math.round(c[2] * 0.70)];
const hsh = (a, b, s) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) + Math.imul(s | 0, 1274126177) | 0; h ^= h >>> 13; h = Math.imul(h, 1103515245) | 0; h ^= h >>> 16; return (h >>> 0) / 4294967296; };
const frac = (v) => v - Math.floor(v), mod = (a, m) => ((a % m) + m) % m;

/* the record's piece and options, the rock's render and its crop (the bbox of its pixels, as the key scenes bake crops) */
function rock(ctx) {
  const rec = REC.read(path.join(ROOT, RECORD)), piece = rec.pieces.find(p => p.id === ID); if (!piece) throw new Error('falls: no ' + ID + ' in ' + RECORD);
  const opts = {}; for (const [k, v] of Object.entries(piece.options)) if (!k.startsWith('nmc.')) opts[k] = v;
  const SP = ctx.NmcSetPieces, sky = ctx.WeatherSky.at(SKY), r = SP.render(piece.piece, piece.dir, Object.assign({ sky, lit: 0, outline: false }, opts));
  const flat = { w: r.w, h: r.h, rgba: new Uint8ClampedArray(r.rgba), fr: r.frame }; LOOK.flatten(flat);
  let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1; for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { piece, opts, dir: piece.dir, spec: SP.spec(piece.piece, opts), r, flat, crop: { x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1, px: r.px - x0, py: r.py - y0 } };
}
function edgeAt(o, lx) { const E = o.edges; if (lx <= E[0][0]) return [E[0][1], E[0][2]];
  for (let k = 0; k + 1 < E.length; k++) { const a = E[k], b = E[k + 1]; if (lx <= b[0]) { const t = (lx - a[0]) / ((b[0] - a[0]) || 1); return [a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t]; } }
  const l = E[E.length - 1]; return [l[1], l[2]]; }

/* the frame canvas: covers the water's reach and the rock's crop; its pivot is the cascade's origin */
function canvas(R) { const o = R.spec, c = R.crop; let yLo = 1e9, yHi = -1e9; for (const e of o.edges) { yLo = Math.min(yLo, e[1]); yHi = Math.max(yHi, e[2]); }
  const zMin = Math.min(...o.levels), zMax = Math.max(...o.levels);
  const left = Math.min(-c.px, Math.floor(o.x0 * PPU)), right = Math.max(c.w - c.px, Math.ceil(o.x1 * PPU));
  const top = Math.min(-c.py, Math.floor(-(yHi * SE + zMax * CE) * PPU) - 4), bottom = Math.max(c.h - c.py, Math.ceil(-(yLo * SE + zMin * CE) * PPU) + 4);
  return { w: right - left, h: bottom - top, px: -left, py: -top, rockAt: [-left - c.px, -top - c.py] }; }

/* one frame: { w, h, px, py, rgba, wet } */
function frame(ctx, R, f) {
  const SP = ctx.NmcSetPieces, o = R.spec, K = canvas(R), W = K.w, H = K.h, ph = f / FRAMES, rgba = new Uint8Array(W * H * 4);
  const gb = R.r.frame.gb, RW = R.r.w, RH = R.r.h, rx0 = R.r.px - K.px, ry0 = R.r.py - K.py;   // canvas pixel (x, y) is render pixel (x + rx0, y + ry0)
  const L = o.lips, Z = o.levels, sd = o.seed | 0, NL = L.length;
  const put = (i, c) => { rgba[i * 4] = c[0]; rgba[i * 4 + 1] = c[1]; rgba[i * 4 + 2] = c[2]; rgba[i * 4 + 3] = 255; };
  const tone = (k) => TONES[ORDER[Math.max(0, Math.min(ORDER.length - 1, k))]];
  const wetMask = new Uint8Array(W * H), dryMi = R.r.frame.mdl.MI.redstone;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
    const i = y * W + x, lx = (x + 0.5 - K.px) / PPU, u = (K.py - y - 0.5) / PPU, rxp = x + rx0, ryp = y + ry0, inR = rxp >= 0 && ryp >= 0 && rxp < RW && ryp < RH, ri = inR ? ryp * RW + rxp : -1;
    // the water surface under this pixel
    let tk = -1;
    if (lx >= o.x0 && lx <= o.x1) { const [yS, yN] = edgeAt(o, lx), Wd = Math.max(0.5, yN - yS);
      let g = SP.fallsZ(o, lx, 0.5), ly = (u - g.z * CE) / SE, fq = (ly - yS) / Wd;
      for (let it = 0; it < 3; it++) { g = SP.fallsZ(o, lx, Math.max(0, Math.min(1, fq))); ly = (u - g.z * CE) / SE; fq = (ly - yS) / Wd; }
      const dW = ly * CE - g.z * SE, hidden = ri >= 0 && gb.a[ri] && gb.d[ri] < dW - 0.02;
      let hole = false; for (let k = 0; k < NL && !hole; k++) { const xl = L[k][0] + SP.lipOff(o, k, fq), d = L[k][1]; if (lx < xl - 0.75 || lx > xl + d * 0.8) continue; const ext = 0.12 * CE / SE / Wd;   // the blocks the water parts round (the kit's own test)
        for (const [fa, fb] of o.islands[k]) if (fq >= fa - 0.004 && fq <= fb + ext) { hole = true; break; } }
      if (fq >= 0 && fq <= 1 && !hidden) {
        if (!hole && g.seg === 'curtain') {   // the falling sheet: the lip's white edge, then streaks down the fall, a lit run sliding down each
          const band = Math.floor((ly + 20) / 0.13), b0 = hsh(band, g.k, sd + 1), base = b0 < 0.45 ? 1 : b0 < 0.85 ? 2 : 3;
          if (g.t < 0.14) tk = 0; else { const q = frac(g.t * 1.1 - ph + hsh(band, g.k, sd + 2)); tk = q < 0.3 ? base - 1 : base; }
        } else if (!hole) { const s = g.s, pool = g.seg === 'pool', taper = Math.max(0, Math.min(1, (o.x1 - lx) / 3)), poolEnd = 3.4 + 0.7 * hsh(Math.floor(ly / 0.35), 1, sd + 13);
          if (g.toLip < 0.18 && g.toLip >= 0) tk = 4;                       // the glassy tongue over the lip
          else if (s < 1e8) {                                             // below a foot: the boil, the foam breaking up, its rings, then lanes
            const Lb = (pool ? 1.2 : 0.75) + 0.45 * hsh(Math.floor(ly / 0.4), g.k, sd + 3);
            if (s < 0.22) tk = 0;
            else if (s < Lb) { const CX = 0.3, CY = 0.24, M = 4, xs = s - ph * CX * M, ci = Math.floor(xs / CX), cj = Math.floor(ly / CY), dens = 1 - (s - 0.22) / (Lb - 0.22); let best = 9;
              for (let dj = -1; dj <= 1; dj++) for (let di = -1; di <= 1; di++) { const a = mod(ci + di, M), bq = cj + dj, cx = (ci + di + 0.2 + 0.6 * hsh(a, bq, sd + 4)) * CX, cy = (bq + 0.2 + 0.6 * hsh(a, bq, sd + 5)) * CY,
                rr = (0.07 + 0.07 * hsh(a, bq, sd + 6)) * (0.6 + 0.8 * dens), dd = Math.hypot(xs - cx, (ly - cy) * 1.25) / rr; if (dd < best) best = dd; }
              tk = best < 1 ? (dens > 0.5 ? 0 : 1) : best < 1.5 ? (dens > 0.35 ? 1 : 2) : dens > 0.6 ? 2 : -1; }
            // the foam rings: arcs spreading from the foot, one ring-spacing per loop, broken across the channel
            const RZ = 0.4;   // the rings' reach past the foam; the lanes start beyond it
            if (tk < 0 && s >= 0.22 && s < Lb + RZ && frac(s / 0.42 - ph) < 0.2 && hsh(Math.floor(ly / 0.28), g.k, sd + 12) < 0.62) tk = s < Lb ? 1 : 2;
            if (tk < 0 && s >= Lb + RZ && taper > 0) { const P = pool ? 1.6 : 1.0, lane = Math.floor(ly / 0.19), inLane = frac(ly / 0.19) < 0.5, xs = s - ph * P, h1 = hsh(lane, g.k, sd + 7);
              const reach = (pool ? 3.2 : 1.2) * hsh(lane, g.k, sd + 9) * taper, len = 0.16 + 0.2 * hsh(lane, g.k, sd + 10);
              if (inLane && s - Lb - RZ < reach && (!pool || s < poolEnd - 0.12) && frac(xs / P + h1) < len) tk = hsh(lane, g.k, sd + 11) < 0.35 ? 1 : 2; } } }
        // the water surface under the white water: lighter where it runs, darker in the pool and darker again further out; the reach
        // above the first lip and the pool's far end stop at a ragged edge (the scene's own water carries on from there)
        if (tk < 0) { const rag = (k) => hsh(Math.floor(ly / 0.35), k, sd + 13);
          if (g.seg === 'curtain') tk = 3;
          else if (g.seg === 'pool') tk = g.s < 3.4 + 0.7 * rag(1) ? (g.s < 1.9 + 0.5 * rag(2) ? 6 : 7) : -1;
          else if (g.seg === 'reach') tk = g.toLip < 1.5 + 0.6 * rag(3) ? 5 : -1;
          else tk = 5; } }
      }
    if (tk >= 0) { put(i, tone(tk)); continue; }
    // the rock where the spray lands, one tone darker (only where the rock is what the camera sees)
    if (ri >= 0 && gb.a[ri] && gb.mi[ri] === dryMi) { const X = gb.X[ri], Yr = gb.Y[ri], Zr = gb.Z[ri]; let wet = false;   // only the dry stone: the kit's blocks in the water are already its wet stone
      for (let k = 0; k < NL && !wet; k++) { const xl = L[k][0], foot = xl + L[k][1], [yS, yN] = edgeAt(o, foot);
        if (Yr < yS - 1.3 || Yr > yN + 1.3) continue;
        if (Math.abs(X - foot) < 0.85 && Zr < Z[k + 1] + 0.42) wet = true; else if (X > xl - 0.4 && X < foot + 0.1 && Zr < Z[k] + 0.08) wet = true; }
      if (wet) { const c = [R.flat.rgba[ri * 4], R.flat.rgba[ri * 4 + 1], R.flat.rgba[ri * 4 + 2]]; put(i, WET(c)); wetMask[i] = 1; } }
  }
  tidy(rgba, W, H);
  return { w: W, h: H, px: K.px, py: K.py, rgba, rockAt: K.rockAt, wetMask };
}
/* no lone pixel, no 2 x 2 checker, no one-pixel stepped band, until none is left:
     a pixel whose four neighbours are one other value (a colour, or clear) takes it;
     a 2 x 2 checker takes its top-left value on its top right;
     a run of four pixels in a line, each a different value from the last, takes the first's colour on its second (else the third's on
     its second, else the fourth's on its third): only water pixels change here, never wet rock or clear */
const TONE_KEYS = new Set(Object.values(TONES).map(c => c[0] << 16 | c[1] << 8 | c[2]));
function tidy(rgba, W, H) { const key = (i) => rgba[i * 4 + 3] ? (rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]) : -1;
  const set = (i, j) => { for (let k = 0; k < 4; k++) rgba[i * 4 + k] = rgba[j * 4 + k]; }, water = (i) => TONE_KEYS.has(key(i));
  for (let pass = 0; pass < 40; pass++) { let n = 0;
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, c = key(i), nb = [];
      if (x > 0) nb.push(i - 1); if (x < W - 1) nb.push(i + 1); if (y > 0) nb.push(i - W); if (y < H - 1) nb.push(i + W);
      const k0 = key(nb[0]); if (k0 !== c && nb.every(j => key(j) === k0)) { set(i, nb[0]); n++; } }
    for (let y = 0; y + 1 < H; y++) for (let x = 0; x + 1 < W; x++) { const a = y * W + x, b = a + 1, c = a + W, d = c + 1;
      if (key(a) === key(d) && key(b) === key(c) && key(a) !== key(b)) { set(b, a); n++; } }
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) for (const st of [1, W]) { if ((st === 1 && x + 3 >= W) || (st === W && y + 3 >= H)) continue;
      const i = y * W + x, q = [i, i + st, i + 2 * st, i + 3 * st], cs = q.map(key);
      if (cs[0] === cs[1] || cs[1] === cs[2] || cs[2] === cs[3] || new Set(cs).size !== 4) continue;
      if (water(q[1]) && water(q[0])) { set(q[1], q[0]); n++; } else if (water(q[1]) && water(q[2])) { set(q[1], q[2]); n++; } else if (water(q[2]) && cs[3] >= 0) { set(q[2], q[3]); n++; } }
    if (!n) break; } }
/* every frame, on one canvas cropped to what any frame paints and the rock sprite's box: { w, h, px, py, rockAt, rock, frames[] } */
function frames(ctx) { const R = rock(ctx), F = []; for (let f = 0; f < FRAMES; f++) F.push(frame(ctx, R, f));
  const W0 = F[0].w, H0 = F[0].h; let x0 = F[0].rockAt[0], y0 = F[0].rockAt[1], x1 = x0 + R.crop.w - 1, y1 = y0 + R.crop.h - 1;
  for (const fr of F) for (let y = 0; y < H0; y++) for (let x = 0; x < W0; x++) if (fr.rgba[(y * W0 + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  const w = x1 - x0 + 1, h = y1 - y0 + 1, out = F.map(fr => { const o = new Uint8Array(w * h * 4); for (let y = 0; y < h; y++) o.set(fr.rgba.subarray(((y + y0) * W0 + x0) * 4, ((y + y0) * W0 + x0 + w) * 4), y * w * 4); return o; });
  return { w, h, px: F[0].px - x0, py: F[0].py - y0, rockAt: [F[0].rockAt[0] - x0, F[0].rockAt[1] - y0], rock: R, frames: out }; }
module.exports = { RECORD, ID, SKY, FRAMES, TONES, WET, rock, canvas, frame, frames, tidy };
