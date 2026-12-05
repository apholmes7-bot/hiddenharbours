'use strict';
/* draw.cjs: one piece to its eight facings, cropped onto one lattice of equal cells (the SetPiece sheet layout: frame k shows
   rig dir (8 - k) % 8), with each frame's own pivot. Shared by the bake, the checks and the review sheets.
   Lamps are drawn unlit and lit by the game: for a lamp, each frame also carries its light point's pixel in the cell. */
const crypto = require('crypto');
const { flatten, letterMask } = require('./look.cjs');
const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT = { time: 22.5, cloud: 0.05 };
const S = 32, ELEV = 40, CE = Math.cos(ELEV * Math.PI / 180), SE = Math.sin(ELEV * Math.PI / 180), FACINGS = 8;
const OPTS = { weather: 0 };   // pure ramps: no weathering grey on indoor furniture
const r3 = (v) => { const x = Math.round(v * 1000) / 1000; return x === 0 ? 0 : x; };
const sha = (a) => crypto.createHash('sha256').update(Buffer.from(a.buffer, a.byteOffset, a.byteLength)).digest('hex');
const dirOfFrame = (k) => (FACINGS - k) % FACINGS;
const SHOW = ['N', 'NW', 'W', 'SW', 'S', 'SE', 'E', 'NE'];
const SEES = ['its back', 'its back, at a diagonal', 'its side (the show face to the west)', 'the show face, at a diagonal', 'the show face', 'the show face, at a diagonal', 'its side (the show face to the east)', 'its back, at a diagonal'];

/* mode 'day', or 'night' (the night sky, lamps off: the game lights them) */
function renderRaw(ctx, key, dir, mode) {
  const TF = ctx.TavernFurniture, sky = ctx.WeatherSky.at(mode === 'night' ? NIGHT : DAY);
  const o = Object.assign({ sky }, OPTS, mode === 'night' ? { need: 0 } : {});
  const R = ctx.NmcStores.render(TF.kind(key), dir, o);
  return { w: R.w, h: R.h, px: R.px, py: R.py, rgba: new Uint8Array(R.rgba), fr: R.fr };
}
/* a face's unit normal z (Newell): |nz| near 1 is a top, near 0 a side */
function normalZ(v) { let x = 0, y = 0, z = 0; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length];
  x += (a[1] - b[1]) * (a[2] + b[2]); y += (a[2] - b[2]) * (a[0] + b[0]); z += (a[0] - b[0]) * (a[1] + b[1]); }
  const l = Math.hypot(x, y, z) || 1; return z / l; }
/* how much of the picture is top (|nz| > 0.7) and how much is side (|nz| < 0.3), in pixels: the box rule's measure */
function faceStats(r) { const faces = r.fr.mdl.faces, gb = r.fr.gb, nz = new Map(); let top = 0, side = 0;
  for (let i = 0; i < r.w * r.h; i++) { if (!r.rgba[i * 4 + 3]) continue; const f = gb.fid[i]; if (f < 0) continue;
    let z = nz.get(f); if (z == null) nz.set(f, z = Math.abs(normalZ(faces[f].v))); if (z > 0.7) top++; else if (z < 0.3) side++; }
  return { top, side }; }
/* a model point (piece frame) on screen at a rig dir, from the pivot, +y up: SetPieceDef.ScreenOffsetPx */
function screenOffset(p, dir) { const a = (dir % 8) * Math.PI / 4, ct = Math.cos(a), st = Math.sin(a), xr = p[0] * ct - p[1] * st, yr = p[0] * st + p[1] * ct;
  return [xr * S, (yr * SE + p[2] * CE) * S]; }
/* one facing: the day picture, flattened */
function facing(ctx, key, dir) { const day = renderRaw(ctx, key, dir, 'day'); flatten(day); return { day, stats: faceStats(day), letters: letterMask(day) }; }
/* the pivot of a facing, in the render's own pixels: the floor point for floor and table pieces, the hanging point for wall ones */
function hangPx(P) { return P.mount === 'wall' ? Math.round(P.hang * CE * S) : 0; }
function hangZ(P) { return P.mount === 'wall' ? r3(hangPx(P) / (CE * S)) : 0; }
function ink(im) { let a = im.w, b = -1, c = im.h, d = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { if (x < a) a = x; if (x > b) b = x; if (y < c) c = y; if (y > d) d = y; } return b < 0 ? null : [a, b, c, d]; }
/* the whole piece: eight facings on one lattice. Returns { cellW, cellH, frames[k] = {dir, native, nativePivot, crop, pivot, top,
   side, light?}, day, letters (1 on a sign's lettering, which the look pass and the noise check leave be), lights, mdl } */
function piece(ctx, key) {
  const P = ctx.TavernFurniture.PIECES[key], hp = hangPx(P), F = [];
  for (let k = 0; k < FACINGS; k++) { const dir = dirOfFrame(k), f = facing(ctx, key, dir), d = f.day, pv = [d.px, d.py - hp];
    let bb = ink(d); bb = [Math.min(bb[0], pv[0] - 1), Math.max(bb[1], pv[0]), Math.min(bb[2], pv[1] - 1), Math.max(bb[3], pv[1])];
    const x0 = Math.max(0, bb[0] - 1), y0 = Math.max(0, bb[2] - 1), x1 = Math.min(d.w - 1, bb[1] + 1), y1 = Math.min(d.h - 1, bb[3] + 1);
    F.push({ k, dir, f, pv, box: [x0, y0, x1 - x0 + 1, y1 - y0 + 1] }); }
  const cellW = Math.max(...F.map(q => q.box[2])), cellH = Math.max(...F.map(q => q.box[3]));
  const W = cellW * FACINGS, H = cellH, day = new Uint8Array(W * H * 4), letters = new Uint8Array(W * H);
  const mdl = F[4].f.day.fr.mdl;   // the model (faces, lamps) in the piece frame: the stores builders keep (e, n, z) as (-e, -n, z)
  const lights = (mdl.lamps || []).map((l) => ({ at: l.p.map(r3), colour: l.c, intensity: l.I, radius: l.r }));
  const frames = F.map(q => { const [bx, by, bw, bh] = q.box, offX = Math.floor((cellW - bw) / 2), offY = Math.floor((cellH - bh) / 2), ox = q.k * cellW + offX, oy = offY;
    const src = q.f.day; for (let y = 0; y < bh; y++) for (let x = 0; x < bw; x++) { const s = ((by + y) * src.w + bx + x) * 4, t = ((oy + y) * W + ox + x) * 4; if (!src.rgba[s + 3]) continue; letters[t / 4] = q.f.letters[s / 4]; day[t] = src.rgba[s]; day[t + 1] = src.rgba[s + 1]; day[t + 2] = src.rgba[s + 2]; day[t + 3] = 255; }
    const pivot = [q.pv[0] - bx + offX, q.pv[1] - by + offY];
    const fr = { frame: q.k, dir: q.dir, showFaces: SHOW[q.dir], bearingDeg: (360 - q.dir * 45) % 360, cameraSees: SEES[q.dir], native: [src.w, src.h], nativePivot: q.pv.slice(),
      crop: [q.pv[0] - pivot[0], q.pv[1] - pivot[1]], pivot, top: q.f.stats.top, side: q.f.stats.side };
    if (lights.length) { const o = screenOffset(lights[0].at, q.dir), lx = pivot[0] + o[0], ly = pivot[1] - o[1];
      // what the light point lands on in this frame's own render: the shade (its side or top) hides the bulb
      const nx = Math.floor(lx + bx - offX), ny = Math.floor(ly + by - offY), i = ny * src.w + nx, fid = src.fr.gb.fid[i];
      fr.light = { px: [Math.round(lx * 100) / 100, Math.round(ly * 100) / 100], pixel: [Math.floor(lx), Math.floor(ly)], on: src.rgba[i * 4 + 3] && fid >= 0 ? (src.fr.mdl.TAGS[src.fr.mdl.faces[fid].ti] || '') : '' }; }
    return fr; });
  return { key, P, cellW, cellH, W, H, frames, day, letters, lights, hangZ: hangZ(P), mdl };
}
module.exports = { DAY, NIGHT, S, ELEV, CE, SE, FACINGS, OPTS, r3, sha, dirOfFrame, renderRaw, facing, faceStats, normalZ, screenOffset, piece, hangZ, hangPx };
