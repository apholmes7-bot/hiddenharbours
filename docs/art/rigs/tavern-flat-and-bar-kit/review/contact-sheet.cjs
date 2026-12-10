'use strict';
/* contact-sheet.cjs: the review pictures for the tavern furniture kit. Node 18+, built-ins only.
     node docs/art/rigs/tavern-flat-and-bar-kit/review/contact-sheet.cjs
   Writes, beside this script (each at 2x, nearest neighbour, so GitHub shows the pixels):
     tavern-contact-sheet.png    every piece at dir 4, numbered as in the README: by day on mid-green and mid-grey, and by night
                                 (the night render; the lamps are drawn unlit, the game lights them) on the same two grounds
     tavern-facings.png          every piece's whole sheet (its eight facings, frame 0 to 7) on mid-grey; under each lamp the same
                                 sheet with its light point marked in every frame (review only: a magenta cross)
     tavern-mock-rooms.png       the keeper's flat and the bar laid out from the baked sheets over a plain room drawn by the same
                                 light pass, by day, and at night as a darkened copy with the lamps' light points marked
     tavern-view-vs-street.png   the camera: a Nine Mile Creek street building (the restaurant) and street bench, rendered live by
                                 the pinned nmcSetPieces kit at dir 4, beside the tavern furniture at dir 4 on one ground line
   The furniture comes from the baked PNGs on disk (run bake.cjs first); the night renders, the rooms and the street are drawn here.
   Nothing here is baked into a sprite: the marks are for the reviewer, the game lights the lamps. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const H = require('../lib/host.cjs'), D = require('../lib/draw.cjs'), { flatten } = require('../lib/look.cjs'), B = require('../bake.cjs');
const OUT = __dirname, ROOT = H.ROOT, SCALE = 2;
const GREEN = [96, 128, 80], GREY = [128, 128, 128], INK = [236, 232, 220], BAND = [52, 54, 60], MARK = [255, 0, 255];
const NIGHT_TINT = [0.36, 0.4, 0.56];   // review only: the room at night, a darkened copy

const ctx = H.load(), TF = ctx.TavernFurniture, FONT = ctx.NmcStores.lib.FONT, KEYS = TF.list();
const sheet = (key) => H.unpng(fs.readFileSync(path.join(ROOT, B.SPR, `SetPiece_tavern_${key}.png`)));
const man = JSON.parse(fs.readFileSync(path.join(ROOT, B.SPR, 'Tavern.json'), 'utf8')), info = Object.fromEntries(man.pieces.map((p) => [p.key, p]));
const sidecar = (key) => JSON.parse(fs.readFileSync(path.join(ROOT, B.KIT_REL, 'gameplay', `tavern_${key}.gameplay.json`), 'utf8'));
const SH = Object.fromEntries(KEYS.map((k) => { const sc = sidecar(k); return [k, { day: sheet(k), cell: info[k].cell, pivots: info[k].pivots, crops: sc.sheet.frames.map((f) => f.crop),
  light: sc.light ? sc.light.points[0].pixels.map((p) => p.pixel) : null }]; }));

// ---- a canvas ---------------------------------------------------------------------------------------------------------------------
function canvas(w, h, bg) { const c = { w, h, px: new Uint8Array(w * h * 4) }; for (let i = 0; i < w * h; i++) c.px.set([bg[0], bg[1], bg[2], 255], i * 4); return c; }
function fill(c, x, y, w, h, col) { for (let j = Math.max(0, y); j < Math.min(c.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(c.w, x + w); i++) c.px.set([col[0], col[1], col[2], 255], (j * c.w + i) * 4); }
/* blit a source region (sx, sy, w, h) of an rgba picture at (dx, dy); tint multiplies */
function blit(c, src, sw, sx, sy, w, h, dx, dy, tint) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const s = ((sy + j) * sw + sx + i) * 4; if (!src[s + 3]) continue;
  const X = dx + i, Y = dy + j; if (X < 0 || Y < 0 || X >= c.w || Y >= c.h) continue; const t = (Y * c.w + X) * 4;
  c.px[t] = tint ? Math.round(src[s] * tint[0]) : src[s]; c.px[t + 1] = tint ? Math.round(src[s + 1] * tint[1]) : src[s + 1]; c.px[t + 2] = tint ? Math.round(src[s + 2] * tint[2]) : src[s + 2]; } }
function text(c, s, x, y, col) { for (const ch of s.toUpperCase()) { const g = FONT[ch]; if (g) g.forEach((row, j) => { for (let i = 0; i < 5; i++) if (row & (16 >> i)) fill(c, x + i, y + j, 1, 1, col); }); x += 6; } }
const textW = (s) => s.length * 6 - 1;
/* the review mark for a light point: a five-pixel cross, its centre on the light's pixel */
function mark(c, x, y) { for (let d = -2; d <= 2; d++) { fill(c, x + d, y, 1, 1, MARK); fill(c, x, y + d, 1, 1, MARK); } }
function save(c, name) { const W = c.w * SCALE, Hh = c.h * SCALE, big = new Uint8Array(W * Hh * 4);
  for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const s = ((y / SCALE | 0) * c.w + (x / SCALE | 0)) * 4; big.set(c.px.subarray(s, s + 4), (y * W + x) * 4); }
  fs.writeFileSync(path.join(OUT, name), H.png(W, Hh, big)); console.log(path.relative(ROOT, path.join(OUT, name)), `${W}x${Hh}`); }
/* one frame of a piece's sheet: (rgba, sheetW, x0, cellW, cellH) */
const cellOf = (key, k) => { const s = SH[key], im = s.day; return { rgba: im.rgba, sw: im.w, x0: k * s.cell[0], w: s.cell[0], h: s.cell[1] }; };

// ---- a night frame (the night render, cropped onto the day lattice like the bake crops the day render) ----------------------------
function nightCell(key, k) { const s = SH[key], r = D.renderRaw(ctx, key, D.dirOfFrame(k), 'night'); flatten(r);
  const crop = s.crops[k], w = s.cell[0], h = s.cell[1], out = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x + crop[0], Y = y + crop[1]; if (X < 0 || Y < 0 || X >= r.w || Y >= r.h) continue; const a = (Y * r.w + X) * 4; if (!r.rgba[a + 3]) continue; out.set(r.rgba.subarray(a, a + 4), (y * w + x) * 4); }
  return { rgba: out, sw: w, x0: 0, w, h }; }

// ---- 1. the contact sheet -----------------------------------------------------------------------------------------------------
{ const groups = [['THE FLAT', KEYS.filter((k) => TF.PIECES[k].group === 'flat')], ['THE BAR', KEYS.filter((k) => TF.PIECES[k].group === 'bar')]];
  const GAP = 6, LBL = 10, PAD = 8, HEAD = 16;
  const rowW = (ks) => ks.reduce((a, k) => a + SH[k].cell[0] + GAP, -GAP), rowH = (ks) => Math.max(...ks.map((k) => SH[k].cell[1])) + LBL;
  const panelW = Math.max(...groups.map(([, ks]) => rowW(ks))) + 2 * PAD, panelH = HEAD + groups.reduce((a, [, ks]) => a + rowH(ks) + HEAD, 0) + PAD;
  const night = Object.fromEntries(KEYS.map((k) => [k, nightCell(k, 4)]));
  const c = canvas(panelW * 2 + 6, (panelH + 14) * 2 + 6, BAND);
  const panel = (px, py, bg, title, pick) => { fill(c, px, py, panelW, panelH + 14, bg); text(c, title, px + PAD, py + 4, INK); let y = py + 14 + HEAD;
    for (const [gname, ks] of groups) { text(c, gname, px + PAD, y - 10, INK); let x = px + PAD; const rh = rowH(ks);
      for (const k of ks) { const f = pick(k), cw = SH[k].cell[0], ch = SH[k].cell[1]; blit(c, f.rgba, f.sw, f.x0, 0, f.w, f.h, x, y + (rh - LBL - ch)); const n = String(KEYS.indexOf(k) + 1); text(c, n, x + Math.floor((cw - textW(n)) / 2), y + rh - 8, INK); x += cw + GAP; }
      y += rh + HEAD; } };
  panel(0, 0, GREEN, 'BY DAY, ON MID-GREEN', (k) => cellOf(k, 4)); panel(panelW + 6, 0, GREY, 'BY DAY, ON MID-GREY', (k) => cellOf(k, 4));
  panel(0, panelH + 20, GREEN, 'BY NIGHT, LAMPS UNLIT: THE GAME LIGHTS THEM. ON MID-GREEN', (k) => night[k]); panel(panelW + 6, panelH + 20, GREY, 'BY NIGHT, ON MID-GREY', (k) => night[k]);
  save(c, 'tavern-contact-sheet.png'); }

// ---- 2. every facing ------------------------------------------------------------------------------------------------------------
{ const PAD = 6, GAP = 4; let W = 0, Hh = PAD; const rows = [];
  for (const k of KEYS) { const s = SH[k]; rows.push([k, Hh, false]); Hh += s.cell[1] + GAP; if (s.light) { rows.push([k, Hh, true]); Hh += s.cell[1] + GAP; } W = Math.max(W, s.day.w + 2 * PAD + 18); }
  const c = canvas(W, Hh + PAD, GREY);
  for (const [k, y, marked] of rows) { const s = SH[k], n = String(KEYS.indexOf(k) + 1); if (!marked) text(c, n, PAD, y + 2, INK);
    if (marked) fill(c, PAD + 18, y, s.day.w, s.day.h, BAND);
    blit(c, s.day.rgba, s.day.w, 0, 0, s.day.w, s.day.h, PAD + 18, y);
    if (marked) s.light.forEach((p, f) => mark(c, PAD + 18 + f * s.cell[0] + p[0], y + p[1])); }
  save(c, 'tavern-facings.png'); }

// ---- 3. the mock rooms ----------------------------------------------------------------------------------------------------------
vm.runInContext(`(function () { const NS = NmcStores, L = NS.lib;
  function room(W, Dp, Hh, wall, floor) { return function (C) {
    L.box(C, 0, W, 0, Dp, -0.08, 0, floor, { tag: 'room.floor', b: -1 });
    L.box(C, -0.14, W + 0.14, Dp, Dp + 0.14, -0.08, Hh, wall, { tag: 'room.wall' });
    L.box(C, 0, W, Dp - 0.02, Dp, 0, 0.12, 'tvWalnut', { tag: 'room.skirting', b: -1 });
    for (const e of [-0.14, W]) L.box(C, e, e + 0.14, 0, Dp, -0.08, Hh, wall, { tag: 'room.side', b: 1 });
    C.dims = { w: W, d: Dp, h: Hh, floor: 0 }; }; }
  NS.B.tvMockFlat = room(5.5, 4.0, 2.5, 'tvBlue', 'tvPine'); NS.KINDS.tvMockFlat = { label: 'mock flat', foot: [0, 5.5, 0, 4.0] };
  NS.B.tvMockBar = room(9.5, 5.0, 2.8, 'tvSage', 'tvOak'); NS.KINDS.tvMockBar = { label: 'mock bar', foot: [0, 9.5, 0, 5.0] };
})();`, ctx);
/* placements: [key, e, n, dir, zOn (a table lamp's tabletop height), sortN (an override for things standing on furniture)] */
const FLAT = { kind: 'tvMockFlat', D: 4.0, items: [
  ['braidedRug', 2.6, 1.9, 4], ['pictureSchooner', 3.0, 4.0, 4], ['pictureLighthouse', 2.58, 4.0, 4], ['pictureHarbour', 4.3, 4.0, 4],
  ['wardrobe', 0.75, 3.7, 4], ['bookshelf', 1.95, 3.84, 4], ['writingDesk', 3.3, 3.725, 4], ['tableLampBrass', 3.68, 3.82, 4, 0.82, 3.45], ['coatStand', 5.0, 3.6, 4],
  ['diningChair', 1.76, 1.9, 6], ['diningChair', 3.44, 1.9, 2], ['diningTable', 2.6, 1.9, 4], ['tableLampJar', 2.6, 2.02, 4, 0.76, 1.49],
  ['floorLamp', 0.55, 1.3, 4], ['woodBox', 4.95, 1.25, 4]] };
const BAR = { kind: 'tvMockBar', D: 5.0, items: [
  ['backBar', 1.6, 4.75, 4], ['wallClock', 3.3, 5.0, 4], ['chalkboard', 4.75, 5.0, 4], ['dartboard', 6.5, 5.0, 4], ['booth', 8.5, 4.35, 4],
  ['pubStool', 2.0, 2.55, 4], ['pubStool', 1.45, 2.0, 4], ['pubStool', 2.55, 2.0, 4], ['pubTable', 2.0, 2.0, 4], ['pubStool', 2.0, 1.45, 4],
  ['highStool', 4.45, 1.8, 4], ['highStool', 5.55, 1.8, 4], ['highTop', 5.0, 1.8, 4]] };
function mock(room, night) {
  const R0 = ctx.NmcStores.render(room.kind, 4, Object.assign({ sky: ctx.WeatherSky.at(D.DAY) }, D.OPTS)), R = { w: R0.w, h: R0.h, px: R0.px, py: R0.py, rgba: new Uint8Array(R0.rgba), fr: R0.fr }; flatten(R);
  const c = canvas(R.w, R.h, BAND); blit(c, R.rgba, R.w, 0, 0, R.w, R.h, 0, 0, night ? NIGHT_TINT : null);
  const placed = room.items.map(([key, e, n, dir, zOn, sortN]) => { const P = TF.PIECES[key], frame = (8 - dir) % 8;
    const front = sortN != null ? sortN : P.layer === 'floor' ? 99 : P.mount === 'wall' ? 50 : n + (dir === 2 || dir === 6 ? P.foot[0] : P.foot[2]);
    return { key, e, n, frame, zOn: zOn || 0, P, front }; });
  placed.sort((a, b) => b.front - a.front);
  const marks = [];
  for (const q of placed) { const s = SH[q.key], [cw, ch] = s.cell, pv = s.pivots[q.frame];
    const fy = Math.round(R.py - q.n * D.SE * D.S) - Math.round(q.zOn * D.CE * D.S) - (q.P.mount === 'wall' ? D.hangPx(q.P) : 0), fx = Math.round(R.px + q.e * D.S);
    blit(c, s.day.rgba, s.day.w, q.frame * cw, 0, cw, ch, fx - pv[0], fy - pv[1], night ? NIGHT_TINT : null);
    if (night && s.light) marks.push([fx - pv[0] + s.light[q.frame][0], fy - pv[1] + s.light[q.frame][1]]); }
  for (const [x, y] of marks) mark(c, x, y);
  return c; }
{ const f1 = mock(FLAT, false), f2 = mock(FLAT, true), b1 = mock(BAR, false), b2 = mock(BAR, true), G = 6, T = 12;
  const W = Math.max(f1.w * 2 + G, b1.w * 2 + G) + 2 * G, Hh = T + f1.h + T + b1.h + 2 * G + 6;
  const c = canvas(W, Hh, BAND), put = (src, x, y) => blit(c, src.px, src.w, 0, 0, src.w, src.h, x, y);
  text(c, "THE KEEPER'S FLAT, BY DAY", G, G, INK); text(c, 'AT NIGHT, LIGHT POINTS MARKED', G + f1.w + G, G, INK); put(f1, G, G + T); put(f2, G + f1.w + G, G + T);
  const y2 = G + T + f1.h + 6; text(c, 'THE BAR, BY DAY', G, y2, INK); text(c, 'AND AT NIGHT', G + b1.w + G, y2, INK); put(b1, G, y2 + T); put(b2, G + b1.w + G, y2 + T);
  save(c, 'tavern-mock-rooms.png'); }

// ---- 4. the camera beside the street ------------------------------------------------------------------------------------------
{ const sky = ctx.WeatherSky.at(D.DAY), N = ctx.NmcSetPieces, G = 8, T = 14, LBL = 10;
  const street = ['restaurant', 'bench'].map((k) => { const r = N.render(k, 4, { sky }); return { label: k === 'restaurant' ? 'NMC RESTAURANT' : 'NMC BENCH', rgba: r.rgba, sw: r.w, x0: 0, w: r.w, h: r.h }; });
  const ours = ['backBar', 'wardrobe', 'bookshelf', 'booth', 'writingDesk', 'diningTable', 'highTop', 'woodBox'].map((k) => { const f = cellOf(k, 4); return Object.assign(f, { label: String(KEYS.indexOf(k) + 1) }); });
  const all = street.concat(ours);
  // each picture stands on one ground line: its lowest ink row
  for (const f of all) { f.foot = 0; for (let y = 0; y < f.h; y++) for (let x = 0; x < f.w; x++) if (f.rgba[(y * f.sw + f.x0 + x) * 4 + 3]) f.foot = y + 1; }
  const up = Math.max(...all.map((f) => f.foot)), down = 0;
  const W = all.reduce((a, f) => a + f.w + G, G), Hh = T + up + down + LBL + G, c = canvas(W, Hh, GREY);
  text(c, 'ONE CAMERA AT 40 DEGREES, AT DIR 4, ON ONE GROUND LINE. LEFT: A NINE MILE CREEK STREET BUILDING AND BENCH. RIGHT: THE TAVERN FURNITURE, NUMBERED AS IN THE README', G, 4, INK);
  let x = G; const base = T + up;
  for (const f of all) { blit(c, f.rgba, f.sw, f.x0, 0, f.w, f.h, x, base - f.foot); text(c, f.label, x + Math.max(0, Math.floor((f.w - textW(f.label)) / 2)), base + down + 2, INK); x += f.w + G; }
  save(c, 'tavern-view-vs-street.png'); }
