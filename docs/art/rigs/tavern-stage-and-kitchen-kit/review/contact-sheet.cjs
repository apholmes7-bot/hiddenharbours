'use strict';
/* contact-sheet.cjs: the review pictures for the stage and kitchen kit. Node 18+, built-ins only.
     node docs/art/rigs/tavern-stage-and-kitchen-kit/review/contact-sheet.cjs
   Writes, beside this script (no picture is over 4000 px on a side):
     stage-kitchen-contact-sheet.png      every piece at dir 4 AT THE GAME'S PIXEL SCALE (1 picture pixel = 1 game pixel), numbered as
                                          in the README: by day and by night (the night render, unlit), each on mid-grey and mid-green
     stage-kitchen-contact-sheet-3x.png   the same sheet at 3x, nearest neighbour, to read the pixels
     stage-kitchen-facings.png            every piece's whole sheet (its eight facings, frame 0 to 7) on mid-grey, 1x
     stage-kitchen-mock-rooms.png         the barroom's north wall with the stage, two chairs and the music board, the small stage,
                                          and the back room's north wall with the range (pot and kettle on it), the stores shelf and
                                          the prep counter: over a plain floor and wall in the barroom's own tones, by day, and as a
                                          darkened copy for the night. 2x.
   The pieces come from the baked sheets on disk (run bake.cjs first); the night renders and the room are drawn here. */
const fs = require('fs'), path = require('path');
const H = require('../lib/host.cjs'), B = require('../bake.cjs'), D = H.D;
const OUT = __dirname, ROOT = H.ROOT;
const GREEN = [96, 128, 80], GREY = [128, 128, 128], INK = [236, 232, 220], BAND = [52, 54, 60];
const NIGHT_TINT = [0.36, 0.4, 0.56];   // review only: the room at night, a darkened copy
const ctx = H.load(), V = H.view(ctx), K = ctx.TavernStageKitchen, FONT = ctx.NmcStores.lib.FONT, KEYS = K.list();
const man = JSON.parse(fs.readFileSync(path.join(ROOT, B.SHEETS, 'TavernStageKitchen.json'), 'utf8')), info = Object.fromEntries(man.pieces.map((p) => [p.key, p]));
const sidecar = (key) => JSON.parse(fs.readFileSync(path.join(ROOT, B.GAME, `tavern_${key}.gameplay.json`), 'utf8'));
const SH = Object.fromEntries(KEYS.map((k) => [k, { day: H.unpng(fs.readFileSync(path.join(ROOT, B.SHEETS, info[k].sheet))), cell: info[k].cell, pivots: info[k].pivots, crops: sidecar(k).sheet.frames.map((f) => f.crop) }]));

function canvas(w, h, bg) { const c = { w, h, px: new Uint8Array(w * h * 4) }; for (let i = 0; i < w * h; i++) c.px.set([bg[0], bg[1], bg[2], 255], i * 4); return c; }
function fill(c, x, y, w, h, col) { for (let j = Math.max(0, y); j < Math.min(c.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(c.w, x + w); i++) c.px.set([col[0], col[1], col[2], 255], (j * c.w + i) * 4); }
function blit(c, src, sw, sx, sy, w, h, dx, dy, tint) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const s = ((sy + j) * sw + sx + i) * 4; if (!src[s + 3]) continue;
  const X = dx + i, Y = dy + j; if (X < 0 || Y < 0 || X >= c.w || Y >= c.h) continue; const t = (Y * c.w + X) * 4;
  for (let q = 0; q < 3; q++) c.px[t + q] = tint ? Math.round(src[s + q] * tint[q]) : src[s + q]; } }
function text(c, s, x, y, col) { for (const ch of s.toUpperCase()) { const g = FONT[ch]; if (g) g.forEach((row, j) => { for (let i = 0; i < 5; i++) if (row & (16 >> i)) fill(c, x + i, y + j, 1, 1, col); }); x += 6; } }
const textW = (s) => s.length * 6 - 1;
function save(c, name, scale) { const s = scale || 1, W = c.w * s, Hh = c.h * s, big = new Uint8Array(W * Hh * 4);
  if (W > 4000 || Hh > 4000) throw new Error(name + ': ' + W + ' x ' + Hh + ' is over 4000 px on a side');
  for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const a = ((y / s | 0) * c.w + (x / s | 0)) * 4; big.set(c.px.subarray(a, a + 4), (y * W + x) * 4); }
  fs.writeFileSync(path.join(OUT, name), H.png(W, Hh, big)); console.log(path.relative(ROOT, path.join(OUT, name)), `${W}x${Hh}`); }
const cellOf = (key, k) => { const s = SH[key]; return { rgba: s.day.rgba, sw: s.day.w, x0: k * s.cell[0], w: s.cell[0], h: s.cell[1] }; };
function nightCell(key, k) { const s = SH[key], r = D.renderRaw(V, key, D.dirOfFrame(k), 'night'); H.LOOK.flatten(r);
  const crop = s.crops[k], w = s.cell[0], h = s.cell[1], out = new Uint8Array(w * h * 4);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const X = x + crop[0], Y = y + crop[1]; if (X < 0 || Y < 0 || X >= r.w || Y >= r.h) continue; const a = (Y * r.w + X) * 4; if (!r.rgba[a + 3]) continue; out.set(r.rgba.subarray(a, a + 4), (y * w + x) * 4); }
  return { rgba: out, sw: w, x0: 0, w, h }; }

// ---- 1. the contact sheet, at the game's pixel scale ----------------------------------------------------------------------------
{ const rows = [['THE STAGE', ['stage']], ['', ['stageSmall', 'stageStep', 'stageChair', 'musicBoard']], ['THE KITCHEN', KEYS.filter((k) => K.PIECES[k].group === 'kitchen')]];
  const GAP = 8, LBL = 10, PAD = 8, HEAD = 14;
  const rowW = (ks) => ks.reduce((a, k) => a + SH[k].cell[0] + GAP, -GAP), rowH = (ks) => Math.max(...ks.map((k) => SH[k].cell[1])) + LBL;
  const panelW = Math.max(...rows.map(([, ks]) => rowW(ks))) + 2 * PAD, panelH = 14 + rows.reduce((a, [, ks]) => a + rowH(ks) + HEAD, 0) + PAD;
  const night = Object.fromEntries(KEYS.map((k) => [k, nightCell(k, 4)]));
  const c = canvas(panelW * 2 + 6, panelH * 2 + 6, BAND);
  const panel = (px, py, bg, title, pick) => { fill(c, px, py, panelW, panelH, bg); text(c, title, px + PAD, py + 4, INK); let y = py + 14 + HEAD;
    for (const [gname, ks] of rows) { if (gname) text(c, gname, px + PAD, y - 10, INK); let x = px + PAD; const rh = rowH(ks);
      for (const k of ks) { const f = pick(k), cw = SH[k].cell[0], ch = SH[k].cell[1]; blit(c, f.rgba, f.sw, f.x0, 0, f.w, f.h, x, y + (rh - LBL - ch)); const n = String(KEYS.indexOf(k) + 1); text(c, n, x + Math.floor((cw - textW(n)) / 2), y + rh - 8, INK); x += cw + GAP; }
      y += rh + HEAD; } };
  panel(0, 0, GREY, 'BY DAY, ON MID-GREY', (k) => cellOf(k, 4)); panel(panelW + 6, 0, GREEN, 'BY DAY, ON MID-GREEN', (k) => cellOf(k, 4));
  panel(0, panelH + 6, GREY, 'BY NIGHT, UNLIT, ON MID-GREY', (k) => night[k]); panel(panelW + 6, panelH + 6, GREEN, 'BY NIGHT, ON MID-GREEN', (k) => night[k]);
  save(c, 'stage-kitchen-contact-sheet.png', 1); save(c, 'stage-kitchen-contact-sheet-3x.png', 3); }

// ---- 2. every facing --------------------------------------------------------------------------------------------------------------
{ const PAD = 6, GAP = 4; let W = 0, Hh = PAD; const at = [];
  for (const k of KEYS) { at.push([k, Hh]); Hh += SH[k].cell[1] + GAP; W = Math.max(W, SH[k].day.w + 2 * PAD + 18); }
  const c = canvas(W, Hh + PAD, GREY);
  for (const [k, y] of at) { const s = SH[k]; text(c, String(KEYS.indexOf(k) + 1), PAD, y + 2, INK); blit(c, s.day.rgba, s.day.w, 0, 0, s.day.w, s.day.h, PAD + 18, y); }
  save(c, 'stage-kitchen-facings.png', 1); }

// ---- 3. the mock rooms: a plain floor and north wall in the barroom's own tones (Interior_stPetersTavern.png, measured) -----------
{ const S = 32, FLOORC = [[126, 89, 59], [149, 112, 75], [102, 71, 47]], SEAM = [95, 73, 49], WALLC = [[136, 110, 77], [157, 131, 96], [114, 89, 61]], RAIL = [220, 210, 188];
  const hsh = ctx.NmcStores.lib.hsh;
  /* a room panel: w metres of north wall 2.5 m high over d metres of floor; pieces = [key, e (metres from the west wall), n (metres out
     from the wall's foot, the piece's own origin), z] drawn back to front */
  function room(w, d, pieces) { const W = Math.round(w * S), wallH = Math.round(2.5 * D.CE * S), floorH = Math.round(d * D.SE * S), c = canvas(W, wallH + floorH, [0, 0, 0]);
    for (let x = 0; x < W; x++) { const b = Math.floor(x / 5), q = hsh(b, 2, 3), col = WALLC[q < 0.6 ? 0 : q < 0.85 ? 1 : 2]; fill(c, x, 0, 1, wallH, x % 5 === 4 ? WALLC[2] : col); }
    fill(c, 0, 0, W, 2, RAIL); fill(c, 0, wallH - 1, W, 1, RAIL);
    for (let r = 0, y = wallH; y < wallH + floorH; r++, y += 11) { let x = 0, i = 0; while (x < W) { const len = 40 + Math.floor(60 * hsh(r, i, 5)), q = hsh(r * 3 + i, 7, 9); fill(c, x, y, len - 1, 10, FLOORC[q < 0.6 ? 0 : q < 0.82 ? 1 : 2]); fill(c, x + len - 1, y, 1, 10, SEAM); x += len; i++; } fill(c, 0, y + 10, W, 1, SEAM); }
    for (const [key, e, n, z] of pieces) { const s = SH[key], o = D.screenOffset([0, n, z || 0], 4), pv = s.pivots[4]; blit(c, s.day.rgba, s.day.w, 4 * s.cell[0], 0, s.cell[0], s.cell[1], Math.round(e * S) - pv[0], wallH - Math.round(o[1]) - pv[1]); }
    return c; }
  const RG = K.RANGE, T = RG.topZ;
  const bar = room(7.3, 3.4, [['musicBoard', 6.55, 0, 0], ['stage', 2.95, 1.0, 0], ['stageChair', 1.5, 0.75, 0.3], ['stageChair', 3.7, 0.75, 0.3]]);
  const small = room(4.4, 3.4, [['stageSmall', 2.2, 1.0, 0], ['stageChair', 1.6, 0.75, 0.3], ['stageStep', 2.2, 2.15, 0]]);
  const back = room(5.0, 2.2, [['storesShelf', 0.95, 0.2, 0], ['kitchenRange', 2.55, 0.3, 0], ['kettle', 2.55 + RG.kettleAt[0], 0.3 - RG.kettleAt[1], T], ['cookPot', 2.55 + RG.potAt[0], 0.3 - RG.potAt[1], T], ['prepCounter', 4.1, 0.3, 0]]);
  const PAD = 8, rowsOf = [[bar, 'STAGE 5.3 M, CHAIRS, MUSIC BOARD'], [small, 'STAGE 3.6 M, THE STEP'], [back, 'THE BACK ROOM']];
  const colW = Math.max(...rowsOf.map(([r]) => r.w)), Hh = rowsOf.reduce((a, [r]) => a + r.h + 12 + PAD, PAD), c = canvas(colW * 2 + 3 * PAD, Hh, BAND);
  let y = PAD; for (const [r, title] of rowsOf) { text(c, title, PAD, y, INK); text(c, 'DARKENED COPY (NIGHT)', colW + 2 * PAD, y, INK);
    blit(c, r.px, r.w, 0, 0, r.w, r.h, PAD, y + 10); blit(c, r.px, r.w, 0, 0, r.w, r.h, colW + 2 * PAD, y + 10, NIGHT_TINT); y += r.h + 12 + PAD; }
  save(c, 'stage-kitchen-mock-rooms.png', 2); }
