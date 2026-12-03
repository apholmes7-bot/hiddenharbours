'use strict';
/* contact-sheet.cjs: proof sheets of the three trades kits, read back from the PNGs the bake wrote into Assets/ (so the sheet
   shows what ships, not a fresh render), beside existing Nine Mile Creek buildings from the repo for scale and palette.
     node docs/art/rigs/nmc-trades-kit/contact-sheet.cjs [outDir]      default outDir: docs/art/proofs/nmc-trades
   Writes, per kit (dealer, industrial, gym):
     <kit>-1x.png   every sprite at 1x: the reference buildings, the kit's building (exterior, cutaway), every piece's whole sheet
     <kit>-4x.png   the same buildings and each piece's dir-3 cell (three-quarter; a one-cell piece its dir 4), 4x nearest-neighbour (one sprite pixel = 4 x 4 screen pixels)
   and night-1x.png: the three buildings and the dealer's lamps rendered with o.lit 1 and a warm point at every listed light, a
   preview of where the glow falls (the game's SceneLights and their shadows are NOT this; they need the editor).
   Node 18+, built-ins only. Labels in a 5 x 7 bitmap font. */
const fs = require('fs'), path = require('path'), zlib = require('zlib');
const B = require('./bake.cjs');
const ROOT = path.resolve(__dirname, '../../../..'), BLD = path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'), SPR = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek');
const BG = [116, 128, 106], BAR = [43, 47, 42], INK = [232, 230, 218], GAP = 12;

// ---- PNG reader: 8-bit RGBA, RGB, grey, grey+alpha or palette, non-interlaced (what the repo's bakes write)
function readPng(file) {
  const b = fs.readFileSync(file); let p = 8, w, h, bd, ct, il, plte = null, trns = null; const idat = [];
  while (p < b.length) { const len = b.readUInt32BE(p), type = b.toString('latin1', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + len); p += 12 + len;
    if (type === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); bd = d[8]; ct = d[9]; il = d[12]; } else if (type === 'PLTE') plte = d; else if (type === 'tRNS') trns = d; else if (type === 'IDAT') idat.push(d); else if (type === 'IEND') break; }
  if (bd !== 8 || il) throw new Error(file + ': only 8-bit non-interlaced PNGs');
  const ch = { 0: 1, 2: 3, 3: 1, 4: 2, 6: 4 }[ct], raw = zlib.inflateSync(Buffer.concat(idat)), st = w * ch, px = Buffer.alloc(st * h);
  for (let y = 0; y < h; y++) { const f = raw[y * (st + 1)], s = y * (st + 1) + 1, o = y * st;
    for (let x = 0; x < st; x++) { const a = x >= ch ? px[o + x - ch] : 0, up = y ? px[o - st + x] : 0, ul = y && x >= ch ? px[o - st + x - ch] : 0; let v = raw[s + x];
      if (f === 1) v += a; else if (f === 2) v += up; else if (f === 3) v += (a + up) >> 1; else if (f === 4) { const q = a + up - ul, pa = Math.abs(q - a), pb = Math.abs(q - up), pc = Math.abs(q - ul); v += pa <= pb && pa <= pc ? a : pb <= pc ? up : ul; }
      px[o + x] = v & 255; } }
  const rgba = new Uint8ClampedArray(w * h * 4);
  for (let i = 0; i < w * h; i++) { const q = i * ch, o = i * 4;
    if (ct === 6) { rgba[o] = px[q]; rgba[o + 1] = px[q + 1]; rgba[o + 2] = px[q + 2]; rgba[o + 3] = px[q + 3]; }
    else if (ct === 2) { rgba[o] = px[q]; rgba[o + 1] = px[q + 1]; rgba[o + 2] = px[q + 2]; rgba[o + 3] = 255; }
    else if (ct === 0 || ct === 4) { rgba[o] = rgba[o + 1] = rgba[o + 2] = px[q]; rgba[o + 3] = ct === 4 ? px[q + 1] : 255; }
    else { const k = px[q]; rgba[o] = plte[k * 3]; rgba[o + 1] = plte[k * 3 + 1]; rgba[o + 2] = plte[k * 3 + 2]; rgba[o + 3] = trns && k < trns.length ? trns[k] : 255; } }
  return { w, h, rgba };
}
function sub(img, x, y, w, h) { const o = new Uint8ClampedArray(w * h * 4); for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) { const s = ((y + j) * img.w + x + i) * 4, d = (j * w + i) * 4; for (let k = 0; k < 4; k++) o[d + k] = img.rgba[s + k]; } return { w, h, rgba: o }; }
function trim(img) { let x0 = img.w, y0 = img.h, x1 = -1, y1 = -1; for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) if (img.rgba[(y * img.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return x1 < 0 ? img : sub(img, x0, y0, x1 - x0 + 1, y1 - y0 + 1); }

// ---- 5 x 7 font (rows as 5-bit numbers), upper case, digits, a little punctuation
const G = { A: '0e11111f111111', B: '1e11111e11111e', C: '0e11101010110e', D: '1e11111111111e', E: '1f10101e10101f', F: '1f10101e101010', G: '0e1110171111 0f', H: '1111111f111111',
  I: '0e04040404040e', J: '07020202 02120c', K: '11121418141211', L: '1010101010101f', M: '111b1515111111', N: '11111915131111', O: '0e11111111110e', P: '1e11111e101010',
  Q: '0e11111115120d', R: '1e11111e141211', S: '0f10100e01011e', T: '1f040404040404', U: '1111111111110e', V: '11111111110a04', W: '1111111515150a', X: '11110a040a1111',
  Y: '1111110a040404', Z: '1f01020408101f', 0: '0e111315191 10e', 1: '040c040404040e', 2: '0e11010204081f', 3: '1f020402011 10e', 4: '02060a121f0202', 5: '1f101e0101110e',
  6: '0608101e11110e', 7: '1f010204080808', 8: '0e11110e11110e', 9: '0e11110f01020c', ' ': '00000000000000', '.': '00000000000c0c', '-': '0000001f000000', _: '0000000000001f',
  ':': '000c0c000c0c00', '/': '01010204081010', '(': '02040808080402', ')': '08040202020408', ',': '000000000c0408', '+': '0004041f040400', '=': '00001f001f0000', x: '0000110a040a11' };
const glyph = (c) => { const s = (G[c] || G[c.toUpperCase()] || G[' ']).replace(/ /g, ''); const r = []; for (let i = 0; i < 7; i++) r.push(parseInt(s.substr(i * 2, 2), 16)); return r; };
function text(c, x, y, str, sc, col) { for (let n = 0; n < str.length; n++) { const g = glyph(str[n] === 'x' ? 'x' : str[n].toUpperCase()); for (let r = 0; r < 7; r++) for (let k = 0; k < 5; k++) if (g[r] >> (4 - k) & 1) rect(c, x + (n * 6 + k) * sc, y + r * sc, sc, sc, col); } }
const textW = (str, sc) => str.length * 6 * sc;

// ---- canvas
function canvas(w, h) { const c = { w, h, rgba: new Uint8ClampedArray(w * h * 4) }; rect(c, 0, 0, w, h, BG); return c; }
function rect(c, x, y, w, h, col) { for (let j = Math.max(0, y); j < Math.min(c.h, y + h); j++) for (let i = Math.max(0, x); i < Math.min(c.w, x + w); i++) { const d = (j * c.w + i) * 4; c.rgba[d] = col[0]; c.rgba[d + 1] = col[1]; c.rgba[d + 2] = col[2]; c.rgba[d + 3] = 255; } }
function draw(c, img, x, y, sc) { for (let j = 0; j < img.h * sc; j++) for (let i = 0; i < img.w * sc; i++) { const s = ((j / sc | 0) * img.w + (i / sc | 0)) * 4, a = img.rgba[s + 3]; if (!a) continue;
  const X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= c.w || Y >= c.h) continue; const d = (Y * c.w + X) * 4, t = a / 255; for (let k = 0; k < 3; k++) c.rgba[d + k] = Math.round(img.rgba[s + k] * t + c.rgba[d + k] * (1 - t)); c.rgba[d + 3] = 255; } }

// ---- a shelf layout: tiles { img, label } placed left to right, wrapping at maxW, each with a label bar over it
function layout(tiles, sc, maxW, title) {
  const ls = sc >= 4 ? 2 : 1, lh = 7 * ls + 6, th = 7 * ls * 2 + 12; let x = GAP, y = th + GAP, rowH = 0, W = 0; const at = [];
  for (const t of tiles) { const w = Math.max(t.img.w * sc, textW(t.label, ls) + 6), h = t.img.h * sc + lh;
    if (x > GAP && x + w > maxW) { x = GAP; y += rowH + GAP; rowH = 0; } at.push({ t, x, y, w }); x += w + GAP; rowH = Math.max(rowH, h); W = Math.max(W, x); }
  const c = canvas(W, y + rowH + GAP); rect(c, 0, 0, W, th, BAR); text(c, GAP, 6, title, ls * 2, INK);
  for (const a of at) { rect(c, a.x, a.y, a.w, lh, BAR); text(c, a.x + 3, a.y + 3, a.t.label, ls, INK); draw(c, a.t.img, a.x, a.y + lh, sc); }
  return c;
}

function refs() {
  const hall = readPng(path.join(BLD, 'NmcCommunityHall_exterior.png')), cold = readPng(path.join(BLD, 'NmcWharf_cold_store.png'));
  const meta = JSON.parse(fs.readFileSync(path.join(BLD, 'Buildings.json'), 'utf8')).buildings.find(b => b.sheet === 'NmcWharf_cold_store.png');
  const cw = meta && meta.cellW || 714, chh = meta && meta.cellH || 629;
  return [{ img: trim(hall), label: 'REPO: NMC COMMUNITY HALL' }, { img: trim(sub(cold, 0, 0, cw, chh)), label: 'REPO: NMC COLD STORE CELL 0' }];
}

function kitTiles(kit, four) {
  const bt = [];
  for (const b of kit.buildings) for (const kind of ['exterior', 'cutaway']) bt.push({ img: readPng(path.join(BLD, b.name + '_' + kind + '.png')), label: b.name + ' ' + kind });
  const contract = JSON.parse(fs.readFileSync(path.join(SPR, kit.folder, kit.contract), 'utf8')), pt = [];
  for (const p of contract.pieces) { const sheet = readPng(path.join(SPR, kit.folder, p.sheet + '.png')), label = p.id.replace(/^(prop|structure)\.nmc_/, '') + (p.variant ? ' ' + p.variant : '');
    if (!four) pt.push({ img: sheet, label: label + ' (' + p.cells + ' CELLS)' });
    else { const f = p.frames.find(q => q.rigDir === 3) || p.frames[0], i = f.cell, col = i % p.cols, row = Math.floor(i / p.cols); pt.push({ img: trim(sub(sheet, col * p.cellW, row * p.cellH, p.cellW, p.cellH)), label: label + (p.cells > 1 ? ' DIR 3' : ' DIR 4') }); } }
  return { bt, pt };
}

function night(outDir) {
  const ctx = B.load(), NF = ctx.NmcFishPlant, sky = ctx.WeatherSky.at({ time: 22, cloud: 0.1, wind: 0.3 }), tiles = [];
  for (const [key, label] of [['vehicleDealer', 'NmcVehicleDealer'], ['industrialShed', 'NmcIndustrialShed'], ['gymHall', 'NmcGymHall'], ['dealerPoleSign', 'dealer_pole_sign'], ['dealerLotLight', 'dealer_lot_light']]) {
    const a = NF.anchors(key, 4, {}), lights = (a.lights || []).map(l => ({ p: l.at, c: '#ffc774', I: 0.7, r: 4 })), r = NF.render(key, 4, { sky, lit: 1, lights });
    tiles.push({ img: trim({ w: r.w, h: r.h, rgba: r.rgba }), label: label + ' NIGHT (' + lights.length + ' LAMPS)' }); }
  const c = layout(tiles, 1, 2000, 'NIGHT PREVIEW, NOT THE GAME LIGHTS: LAMP GLOW ONLY, NO LAMP SHADOWS'); fs.writeFileSync(path.join(outDir, 'night-1x.png'), B.png(c.w, c.h, c.rgba));
  console.log('WROTE ' + path.relative(ROOT, path.join(outDir, 'night-1x.png')) + ' ' + c.w + 'x' + c.h);
}

if (require.main === module) {
  const outDir = path.resolve(process.argv[2] || path.join(ROOT, 'docs/art/proofs/nmc-trades')); fs.mkdirSync(outDir, { recursive: true });
  const R = refs(), names = { NmcVehicleDealer: 'dealer', NmcIndustrialYard: 'industrial', NmcGym: 'gym' };
  for (const kit of B.KITS) for (const sc of [1, 4]) {
    const { bt, pt } = kitTiles(kit, sc === 4), c = layout(R.concat(bt, pt), sc, sc === 1 ? 2600 : 7200, kit.global + ' ' + sc + 'X NEAREST, BESIDE NMC BUILDINGS FROM THE REPO');
    const f = path.join(outDir, names[kit.global] + '-' + sc + 'x.png'); fs.writeFileSync(f, B.png(c.w, c.h, c.rgba)); console.log('WROTE ' + path.relative(ROOT, f) + ' ' + c.w + 'x' + c.h); }
  night(outDir);
}
module.exports = { readPng, trim, sub, layout };
