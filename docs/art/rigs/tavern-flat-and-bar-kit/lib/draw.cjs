'use strict';
/* draw.cjs: one piece to its eight facings, by day and lit, cropped onto one lattice of equal cells (the SetPiece sheet layout:
   frame k shows rig dir (8 - k) % 8), with each frame's own pivot. Shared by the bake, the checks and the review sheets. */
const crypto = require('crypto');
const { flatten, despeckle } = require('./look.cjs');
const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT = { time: 22.5, cloud: 0.05 };
const S = 32, CE = Math.cos(40 * Math.PI / 180), SE = Math.sin(40 * Math.PI / 180), FACINGS = 8;
const OPTS = { weather: 0 };   // pure ramps: no weathering grey on indoor furniture
const r3 = (v) => Math.round(v * 1000) / 1000;
const sha = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
const dirOfFrame = (k) => (FACINGS - k) % FACINGS;
const SHOW = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'];
const SEES = ['its back', 'its back, at a diagonal', 'its side (the show face to the west)', 'the show face, at a diagonal', 'the show face', 'the show face, at a diagonal', 'its side (the show face to the east)', 'its back, at a diagonal'];
/* the WARM stepped lit shade: edge, middle and centre of the shade's sides, and its open top (the lamp's warm-glass steps) */
const SHADE = { edge: [200, 116, 47], mid: [242, 169, 76], centre: [255, 220, 143], top: [255, 240, 196] };

function renderRaw(ctx, key, dir, mode) {
  const TF = ctx.TavernFurniture, sky = ctx.WeatherSky.at(mode === 'day' ? DAY : NIGHT);
  const o = Object.assign({ sky }, OPTS, mode === 'day' ? {} : { need: mode === 'on' ? 1 : 0 });
  const R = ctx.NmcStores.render(TF.kind(key), dir, o);
  return { w: R.w, h: R.h, px: R.px, py: R.py, rgba: new Uint8Array(R.rgba), fr: R.fr };
}
/* the lit shade: every pixel of the shade's sides takes edge, middle or centre by how far it is from the shade's outline
   (chessboard steps), and its open top the brightest step. Flat steps, no gradient. */
function warmShade(r) {
  const W = r.w, H = r.h, gb = r.fr.gb, EM = r.fr.mdl.EM, px = r.rgba, N = W * H, kind = new Uint8Array(N);
  for (let i = 0; i < N; i++) { if (!gb.a[i] || !px[i * 4 + 3]) continue; const nm = EM[gb.em[i]] || ''; if (nm === 'glow:amber') kind[i] = 1; else if (nm === 'glow:cream') kind[i] = 2; }
  const dist = new Int32Array(N).fill(-1), q = [];
  for (let i = 0; i < N; i++) { if (kind[i] !== 1) continue; const x = i % W, y = (i / W) | 0;
    let edge = false; for (let dy = -1; dy <= 1 && !edge; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H || !kind[Y * W + X]) { edge = true; break; } }
    if (edge) { dist[i] = 0; q.push(i); } }
  for (let h = 0; h < q.length; h++) { const i = q[h], x = i % W, y = (i / W) | 0;
    for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const j = Y * W + X; if (kind[j] === 1 && dist[j] < 0) { dist[j] = dist[i] + 1; q.push(j); } } }
  let n = 0;
  for (let i = 0; i < N; i++) { if (!kind[i]) continue; const c = kind[i] === 2 ? SHADE.top : dist[i] <= 0 ? SHADE.edge : dist[i] === 1 ? SHADE.mid : SHADE.centre;
    px[i * 4] = c[0]; px[i * 4 + 1] = c[1]; px[i * 4 + 2] = c[2]; n++; }
  return n;
}
/* one facing: the day picture, and for a lamp the night pictures (lamps off, lamps on) and the glow (what the lamp changes) */
function facing(ctx, key, dir) {
  const P = ctx.TavernFurniture.PIECES[key], day = renderRaw(ctx, key, dir, 'day'); flatten(day);
  if (!P.lit) return { day };
  const off = renderRaw(ctx, key, dir, 'off'), on = renderRaw(ctx, key, dir, 'on'); flatten(off); flatten(on); warmShade(on); despeckle(on);
  const glow = { w: on.w, h: on.h, rgba: new Uint8Array(on.w * on.h * 4) }; let lit = 0;
  for (let i = 0; i < on.w * on.h; i++) { const k = i * 4; if (!on.rgba[k + 3]) continue;
    if (on.rgba[k] !== off.rgba[k] || on.rgba[k + 1] !== off.rgba[k + 1] || on.rgba[k + 2] !== off.rgba[k + 2]) { glow.rgba.set(on.rgba.subarray(k, k + 4), k); lit++; } }
  despeckle(glow);
  return { day, off, on, glow, lit };
}
/* the pivot of a facing, in the render's own pixels: the floor point for floor and table pieces, the hanging point for wall ones */
function hangPx(P) { return P.mount === 'wall' ? Math.round(P.hang * CE * S) : 0; }
function hangZ(P) { return P.mount === 'wall' ? r3(hangPx(P) / (CE * S)) : 0; }
function ink(im, x0, y0) { let a = im.w, b = -1, c = im.h, d = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { if (x < a) a = x; if (x > b) b = x; if (y < c) c = y; if (y > d) d = y; } return b < 0 ? null : [a, b, c, d]; }
/* the whole piece: eight facings on one lattice. Returns { cellW, cellH, frames[k] = {dir, native, nativePivot, crop, pivot, ...}, day, glow, night } */
function piece(ctx, key) {
  const P = ctx.TavernFurniture.PIECES[key], hp = hangPx(P), F = [];
  for (let k = 0; k < FACINGS; k++) { const dir = dirOfFrame(k), f = facing(ctx, key, dir), d = f.day, pv = [d.px, d.py - hp];
    let bb = ink(d); if (f.glow) { const g = ink(f.glow); if (g) bb = [Math.min(bb[0], g[0]), Math.max(bb[1], g[1]), Math.min(bb[2], g[2]), Math.max(bb[3], g[3])]; }
    bb = [Math.min(bb[0], pv[0] - 1), Math.max(bb[1], pv[0]), Math.min(bb[2], pv[1] - 1), Math.max(bb[3], pv[1])];
    const x0 = Math.max(0, bb[0] - 1), y0 = Math.max(0, bb[2] - 1), x1 = Math.min(d.w - 1, bb[1] + 1), y1 = Math.min(d.h - 1, bb[3] + 1);
    F.push({ k, dir, f, pv, box: [x0, y0, x1 - x0 + 1, y1 - y0 + 1] }); }
  const cellW = Math.max(...F.map(q => q.box[2])), cellH = Math.max(...F.map(q => q.box[3]));
  const W = cellW * FACINGS, H = cellH, day = new Uint8Array(W * H * 4), glow = P.lit ? new Uint8Array(W * H * 4) : null, night = P.lit ? new Uint8Array(W * H * 4) : null;
  const blit = (dst, src, sw, bx, by, bw, bh, ox, oy) => { for (let y = 0; y < bh; y++) for (let x = 0; x < bw; x++) { const s = ((by + y) * sw + bx + x) * 4, t = ((oy + y) * W + ox + x) * 4; if (!src[s + 3]) continue; dst[t] = src[s]; dst[t + 1] = src[s + 1]; dst[t + 2] = src[s + 2]; dst[t + 3] = 255; } };
  const frames = F.map(q => { const [bx, by, bw, bh] = q.box, offX = Math.floor((cellW - bw) / 2), offY = Math.floor((cellH - bh) / 2), ox = q.k * cellW + offX, oy = offY;
    blit(day, q.f.day.rgba, q.f.day.w, bx, by, bw, bh, ox, oy);
    if (glow) { blit(glow, q.f.glow.rgba, q.f.glow.w, bx, by, bw, bh, ox, oy); blit(night, q.f.off.rgba, q.f.off.w, bx, by, bw, bh, ox, oy); }
    const pivot = [q.pv[0] - bx + offX, q.pv[1] - by + offY];
    return { frame: q.k, dir: q.dir, showFaces: SHOW[q.dir], bearingDeg: (360 - q.dir * 45) % 360, cameraSees: SEES[q.dir], native: [q.f.day.w, q.f.day.h], nativePivot: q.pv.slice(),
      crop: [q.pv[0] - pivot[0], q.pv[1] - pivot[1]], pivot, glowPixels: q.f.lit || 0 }; });
  const mdl = F[4].f.day.fr.mdl;   // the model (faces, lamps) in the piece frame: the stores builders keep (e, n, z) as (-e, -n, z)
  return { key, P, cellW, cellH, W, H, frames, day, glow, night, hangZ: hangZ(P), mdl };
}
module.exports = { DAY, NIGHT, S, CE, SE, FACINGS, OPTS, SHADE, r3, sha, dirOfFrame, renderRaw, facing, piece, hangZ, hangPx, warmShade };
