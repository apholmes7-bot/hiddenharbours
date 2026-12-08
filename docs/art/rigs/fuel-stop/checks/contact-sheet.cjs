'use strict';
/* The fuel stop's review sheets, so the look can be judged without the editor. Node built-ins and git only.
     node docs/art/rigs/fuel-stop/checks/contact-sheet.cjs [before-ref]
   Draws every placed kind at the rows' facing, as the rig stood at before-ref (default main) and as it stands now,
   each on mid grey and on the forecourt's asphalt, a close sheet of the parts that changed, and a glow sheet: every lit
   sign's glow picture alone on a night tone, and over its day picture darkened (the game adds the bloom and the cast light). */
const fs = require('node:fs'), path = require('node:path'), vm = require('node:vm'), {execFileSync} = require('node:child_process');
const {ROOT, scripts} = require('./write-today.cjs');
const png = require('../../nmc-weather-face/checks/png.cjs');
const RIG = 'docs/art/rigs/fuel-stop/fuelStopRig.js', OUT = path.join(ROOT, 'docs/art/rigs/fuel-stop/review');
const SKY = {time: 14, cloud: 0.1, wind: 0.3}, FACING = 4, GAP = 8, LABEL_SCALE = 2, CLOSE_SCALE = 3;
const MID_GREY = [128, 128, 128], ASPHALT = [60, 64, 68], INK = [240, 240, 232];
const NIGHT = [14, 16, 26], DIM = 0.28, LIT_KINDS = ['store', 'canopy', 'truck', 'pylon', 'iceBox'];
const BIG = ['store', 'canopy', 'truck', 'pylon'];
const SMALL = ['iceBox', 'propane', 'air', 'vacuum', 'dumpster', 'bench', 'firewood', 'lampPole', 'stopSign', 'picnic', 'wheelStop', 'bin'];
// the parts the look pass touched: kind, then the crop in the facing's own pixels (x, y, width, height)
const CLOSE = [['store', 130, 250, 340, 120], ['pylon', 0, 90, 142, 133], ['truck', 80, 190, 170, 50], ['iceBox', 0, 0, 67, 66]];

function load(rigText) {
  const ctx = vm.createContext({console});
  for (const file of scripts) vm.runInContext(file === RIG ? rigText : fs.readFileSync(path.join(ROOT, file), 'utf8'), ctx, {filename: file});
  const sky = ctx.WeatherSky.at(SKY);
  return {font: ctx.FuelStop.FONT, render: kind => ctx.FuelStop.render(kind, FACING, {sky}), glow: kind => ctx.FuelStop.glow(kind, FACING, {})};
}
function canvas(w, h, fill) {
  const rgba = new Uint8Array(w * h * 4);
  for (let i = 0; i < w * h; i++) { rgba[i * 4] = fill[0]; rgba[i * 4 + 1] = fill[1]; rgba[i * 4 + 2] = fill[2]; rgba[i * 4 + 3] = 255; }
  return {w, h, rgba};
}
function rect(c, x0, y0, w, h, colour) {
  for (let y = Math.max(0, y0); y < Math.min(c.h, y0 + h); y++) for (let x = Math.max(0, x0); x < Math.min(c.w, x0 + w); x++) {
    const d = (y * c.w + x) * 4; c.rgba[d] = colour[0]; c.rgba[d + 1] = colour[1]; c.rgba[d + 2] = colour[2];
  }
}
function blit(c, r, x0, y0, scale, crop) {
  const [sx, sy, sw, sh] = crop || [0, 0, r.w, r.h];
  for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) {
    const s = ((sy + y) * r.w + sx + x) * 4;
    if (sx + x < r.w && sy + y < r.h && r.rgba[s + 3]) rect(c, x0 + x * scale, y0 + y * scale, scale, scale, [r.rgba[s], r.rgba[s + 1], r.rgba[s + 2]]);
  }
}
function label(c, font, text, x0, y0) {
  [...text].forEach((ch, k) => { const g = font[ch]; if (!g) return;
    for (let r = 0; r < 7; r++) for (let b = 0; b < 5; b++) if ((g[r] >> (4 - b)) & 1) rect(c, x0 + (k * 6 + b) * LABEL_SCALE, y0 + r * LABEL_SCALE, LABEL_SCALE, LABEL_SCALE, INK); });
}
const LABEL_H = 7 * LABEL_SCALE + GAP;

const before = load(execFileSync('git', ['show', (process.argv[2] || 'main') + ':' + RIG], {cwd: ROOT, encoding: 'utf8', maxBuffer: 1 << 26}));
const after = load(fs.readFileSync(path.join(ROOT, RIG), 'utf8'));
const sets = [['BEFORE', before], ['AFTER', after]].map(([name, rig]) => ({name, big: BIG.map(rig.render), small: SMALL.map(rig.render), close: CLOSE.map(q => rig.render(q[0]))}));
const rowW = list => list.reduce((n, r) => n + r.w + GAP, GAP), rowH = list => Math.max(...list.map(r => r.h));
const bandH = s => LABEL_H + rowH(s.big) + GAP + rowH(s.small) + 2 * GAP;
const W = Math.max(...sets.map(s => Math.max(rowW(s.big), rowW(s.small))));
const sheet = canvas(W, sets.reduce((n, s) => n + 2 * bandH(s), 0), MID_GREY);
let y = 0;
for (const s of sets) for (const [ground, tone] of [['MID GREY', MID_GREY], ['ASPHALT', ASPHALT]]) {
  rect(sheet, 0, y, W, bandH(s), tone);
  label(sheet, after.font, s.name + ' - ' + ground, GAP, y + GAP);
  let x = GAP; const baseA = y + LABEL_H + GAP + rowH(s.big), baseB = baseA + GAP + rowH(s.small);
  for (const r of s.big) { blit(sheet, r, x, baseA - r.h, 1); x += r.w + GAP; }
  x = GAP;
  for (const r of s.small) { blit(sheet, r, x, baseB - r.h, 1); x += r.w + GAP; }
  y += bandH(s);
}
fs.mkdirSync(OUT, {recursive: true});
fs.writeFileSync(path.join(OUT, 'fuel-stop.contact.png'), png.encode(sheet.w, sheet.h, sheet.rgba));

const colW = Math.max(...CLOSE.map(q => q[3])) * CLOSE_SCALE + 2 * GAP, closeH = CLOSE.reduce((n, q) => n + q[4] * CLOSE_SCALE + GAP, LABEL_H + GAP);
const close = canvas(colW * 4, closeH, MID_GREY);
[[0, MID_GREY], [1, ASPHALT]].forEach(([g, tone]) => sets.forEach((s, k) => {
  const x0 = (g * 2 + k) * colW; rect(close, x0, 0, colW, closeH, tone);
  label(close, after.font, s.name, x0 + GAP, GAP);
  let cy = LABEL_H + GAP;
  CLOSE.forEach((q, i) => { blit(close, s.close[i], x0 + GAP, cy, CLOSE_SCALE, q.slice(1)); cy += q[4] * CLOSE_SCALE + GAP; });
}));
fs.writeFileSync(path.join(OUT, 'fuel-stop.close.png'), png.encode(close.w, close.h, close.rgba));
const lit = LIT_KINDS.map(k => ({day: after.render(k), glow: after.glow(k)})), litW = rowW(lit.map(q => q.day)), litH = rowH(lit.map(q => q.day)) + LABEL_H + 2 * GAP;
const glowSheet = canvas(litW, litH * 2, NIGHT);
[['GLOW PICTURES ALONE', false], ['OVER THE DAY PICTURE DARKENED', true]].forEach(([name, over], band) => {
  label(glowSheet, after.font, name, GAP, band * litH + GAP);
  let x = GAP; const base = band * litH + LABEL_H + GAP + rowH(lit.map(q => q.day));
  for (const q of lit) { const r = q.day, top = base - r.h;
    if (over) blit(glowSheet, {w: r.w, h: r.h, rgba: r.rgba.map((v, i) => i % 4 === 3 ? v : NIGHT[i % 4] + (v - NIGHT[i % 4]) * DIM)}, x, top, 1);
    for (const id in q.glow.signs) blit(glowSheet, {w: r.w, h: r.h, rgba: q.glow.signs[id]}, x, top, 1);
    x += r.w + GAP; } });
fs.writeFileSync(path.join(OUT, 'fuel-stop.glow.png'), png.encode(glowSheet.w, glowSheet.h, glowSheet.rgba));
console.log('WROTE fuel-stop.glow.png ' + glowSheet.w + 'x' + glowSheet.h);
console.log('WROTE fuel-stop.contact.png ' + sheet.w + 'x' + sheet.h + ' and fuel-stop.close.png ' + close.w + 'x' + close.h);
