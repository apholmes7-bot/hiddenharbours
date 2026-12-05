'use strict';
/* contact-sheet.cjs: review sheets for the Cumberland marina (Group A), so the look can be judged without Unity.
     node docs/art/rigs/cmb-marina-kit/contact-sheet.cjs [outDir]          (default: review/ beside this script)
   Node 18+, built-ins only. It reads back the baked pictures (what ships, not a fresh draw), beside one Nine Mile Creek building
   (Shore/NmcShore_gardenCape, its day and night pictures), and writes four sheets, each in four bands: day on mid-grey, day on
   mid-green, night on mid-grey, night on mid-green:
     groupA_ashore_1x.png   every shore sprite (Marina/), labelled, 1x
     groupA_ashore_4x.png   every piece at 4x nearest-neighbour: the small pieces whole, each building by its signs (the sidecar's board
                            corners) and its door
     groupA_water_1x.png    every water part (MarinaWater/) at facing 4, the gangway at high, half and low water, labelled, 1x
     groupA_water_4x.png    every part at 4x nearest-neighbour: the fixtures whole, each module by a window at its deck edge, the
                            gangway's head at half and low water
   Night: the day picture darkened by the Nine Mile Creek contact sheets' night tint (nmc-shore-kit/contact-sheet.cjs), the night
   picture (_glow here, _night at Nine Mile Creek) drawn over it. The grounds are flat tones, not the game's terrain. */
const fs = require('fs'), path = require('path'), zlib = require('zlib'), H = require('../nmc-shore-kit/lib/host.cjs'), BK = require('./bake.cjs');
const KIT = __dirname, ROOT = path.resolve(KIT, '../../../..'), OUT = path.resolve(process.argv[2] || path.join(KIT, 'review'));
const SHORE = path.join(ROOT, 'Assets/_Project/Art/Sprites/Cumberland/Marina'), WATER = path.join(ROOT, 'Assets/_Project/Art/Sprites/Cumberland/MarinaWater');
const NMC = path.join(ROOT, 'Assets/_Project/Art/Sprites/NineMileCreek/Shore'), NMC_HOUSE = 'NmcShore_gardenCape';
const CE = Math.cos(40 * Math.PI / 180), GREY = [128, 128, 128], GREEN = [104, 128, 84], NIGHT = [0.3, 0.36, 0.5], INK = [24, 26, 30], PAPER = [236, 236, 228];
const BANDS = [['DAY ON MID-GREY', GREY, false], ['DAY ON MID-GREEN', GREEN, false], ['NIGHT ON MID-GREY', GREY, true], ['NIGHT ON MID-GREEN', GREEN, true]];

/* any 8-bit RGBA PNG, every row filter (the bakes write filter 0; other writers do not) */
function readPng(f) { const b = fs.readFileSync(f); if (b.subarray(0, 7).toString() === 'version') throw new Error(path.relative(ROOT, f) + ' is a Git LFS pointer: git lfs pull it first');
  const w = b.readUInt32BE(16), h = b.readUInt32BE(20); if (b[24] !== 8 || b[25] !== 6) throw new Error(f + ': not 8-bit RGBA'); const idat = []; let p = 8;
  while (p < b.length) { const len = b.readUInt32BE(p), type = b.toString('ascii', p + 4, p + 8); if (type === 'IDAT') idat.push(b.subarray(p + 8, p + 8 + len)); p += 12 + len; }
  const raw = zlib.inflateSync(Buffer.concat(idat)), out = new Uint8Array(w * h * 4), st = w * 4;
  for (let y = 0; y < h; y++) { const ft = raw[y * (st + 1)], o = y * st;
    for (let x = 0; x < st; x++) { const v = raw[y * (st + 1) + 1 + x], a = x >= 4 ? out[o + x - 4] : 0, u = y ? out[o - st + x] : 0, c = x >= 4 && y ? out[o - st + x - 4] : 0;
      let pr = 0; if (ft === 1) pr = a; else if (ft === 2) pr = u; else if (ft === 3) pr = (a + u) >> 1; else if (ft === 4) { const q = a + u - c, pa = Math.abs(q - a), pb = Math.abs(q - u), pc = Math.abs(q - c); pr = pa <= pb && pa <= pc ? a : pb <= pc ? u : c; }
      out[o + x] = (v + pr) & 255; } }
  return { w, h, rgba: out }; }
const item = (label, day, glow) => ({ label, w: day.w, h: day.h, day: day.rgba, glow: glow ? glow.rgba : null });
function crop(it, x0, y0, w, h, label) { x0 = Math.max(0, Math.round(x0)); y0 = Math.max(0, Math.round(y0)); w = Math.min(it.w - x0, Math.round(w)); h = Math.min(it.h - y0, Math.round(h));
  const cut = (src) => { if (!src) return null; const o = new Uint8Array(w * h * 4); for (let y = 0; y < h; y++) o.set(src.subarray(((y0 + y) * it.w + x0) * 4, ((y0 + y) * it.w + x0 + w) * 4), y * w * 4); return o; };
  return { label: label || it.label, w, h, day: cut(it.day), glow: cut(it.glow) }; }
function scale(it, k) { const sc = (src) => { if (!src) return null; const W = it.w * k, o = new Uint8Array(W * it.h * k * 4);
    for (let y = 0; y < it.h * k; y++) for (let x = 0; x < W; x++) { const a = (((y / k) | 0) * it.w + ((x / k) | 0)) * 4, b = (y * W + x) * 4; o[b] = src[a]; o[b + 1] = src[a + 1]; o[b + 2] = src[a + 2]; o[b + 3] = src[a + 3]; } return o; };
  return { label: it.label, w: it.w * k, h: it.h * k, day: sc(it.day), glow: sc(it.glow) }; }

function canvas(w, h, c) { const px = new Uint8Array(w * h * 4); for (let i = 0; i < w * h; i++) { px[i * 4] = c[0]; px[i * 4 + 1] = c[1]; px[i * 4 + 2] = c[2]; px[i * 4 + 3] = 255; } return { w, h, px }; }
function rect(cv, x0, y0, x1, y1, c) { for (let y = Math.max(0, y0); y < Math.min(cv.h, y1); y++) for (let x = Math.max(0, x0); x < Math.min(cv.w, x1); x++) { const i = (y * cv.w + x) * 4; cv.px[i] = c[0]; cv.px[i + 1] = c[1]; cv.px[i + 2] = c[2]; } }
function blit(cv, w, h, src, x0, y0, mul) { for (let y = 0; y < h; y++) { const Y = y0 + y; if (Y < 0 || Y >= cv.h) continue; for (let x = 0; x < w; x++) { const X = x0 + x; if (X < 0 || X >= cv.w) continue; const a = (y * w + x) * 4; if (src[a + 3] < 128) continue;
  const b = (Y * cv.w + X) * 4; for (let c = 0; c < 3; c++) cv.px[b + c] = mul ? Math.round(src[a + c] * mul[c]) : src[a + c]; } } }
function text(cv, FONT, str, x, y, c, bg, k) { k = k || 1; str = String(str).toUpperCase(); if (bg) rect(cv, x - k, y - k, x + str.length * 6 * k, y + 8 * k, bg);
  for (let n = 0; n < str.length; n++) { const g = FONT[str[n]]; if (!g) continue; for (let r = 0; r < 7; r++) for (let q = 0; q < 5; q++) if ((g[r] >> (4 - q)) & 1) rect(cv, x + (n * 6 + q) * k, y + r * k, x + (n * 6 + q + 1) * k, y + (r + 1) * k, c); } }

/* items in rows no wider than maxW, each row's pictures standing on one line, a label under each; four bands stacked */
function sheet(FONT, items, maxW, k) { const pad = 10 * k, lab = 10 * k, rows = []; let row = [], x = pad;
  for (const it of items) { const cw = Math.max(it.w, it.label.length * 6 * k); if (x + cw + pad > maxW && row.length) { rows.push(row); row = []; x = pad; } row.push({ it, x }); x += cw + pad; }
  if (row.length) rows.push(row);
  const W = Math.max(...rows.map(r => r[r.length - 1].x + Math.max(r[r.length - 1].it.w, r[r.length - 1].it.label.length * 6 * k) + pad)), title = 14 * k;
  const rowH = rows.map(r => Math.max(...r.map(c => c.it.h)) + lab + pad), bandH = title + rowH.reduce((a, b) => a + b, 0) + pad, cv = canvas(W, bandH * BANDS.length, GREY);
  BANDS.forEach(([name, ground, night], bi) => { const top = bi * bandH; rect(cv, 0, top, W, top + bandH, night ? ground.map((v, i) => v * NIGHT[i]) : ground); text(cv, FONT, name, pad, top + 3 * k, INK, PAPER, k);
    let y = top + title + pad; rows.forEach((r, ri) => { const base = y + rowH[ri] - lab - pad;
      for (const c of r) { const y0 = base - c.it.h; if (night) { blit(cv, c.it.w, c.it.h, c.it.day, c.x, y0, NIGHT); if (c.it.glow) blit(cv, c.it.w, c.it.h, c.it.glow, c.x, y0); } else blit(cv, c.it.w, c.it.h, c.it.day, c.x, y0);
        text(cv, FONT, c.it.label, c.x, base + 2 * k, INK, PAPER, k); }
      y += rowH[ri]; }); });
  return cv; }
const save = (name, cv) => { const f = path.join(OUT, name); fs.writeFileSync(f, H.png(cv.w, cv.h, cv.px)); console.log('WROTE ' + path.relative(ROOT, f) + ' ' + cv.w + 'x' + cv.h); };

function run() { fs.mkdirSync(OUT, { recursive: true }); const FONT = BK.load().NmcStores.FONT, opt = (f) => fs.existsSync(f) ? readPng(f) : null;
  const nmc = item('NMC ' + NMC_HOUSE.replace('NmcShore_', ''), readPng(path.join(NMC, NMC_HOUSE + '.png')), opt(path.join(NMC, NMC_HOUSE + '_night.png')));
  // ---- ashore -------------------------------------------------------------------------------------------------------------------------------
  const names = fs.readdirSync(SHORE).filter(f => /^CmbMarina_.*\.png$/.test(f) && !/_glow\.png$/.test(f)).map(f => f.slice(0, -4));
  const shore = names.map(n => item(n.replace('CmbMarina_', ''), readPng(path.join(SHORE, n + '.png')), opt(path.join(SHORE, n + '_glow.png')))).sort((a, b) => b.h - a.h);
  save('groupA_ashore_1x.png', sheet(FONT, [nmc, ...shore], 2400, 1));
  const signs = []; for (const n of names) { const g = JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', n + '.gameplay.json'), 'utf8')), it = shore.find(s => s.label === n.replace('CmbMarina_', ''));
    for (const b of g.boards || []) { if (!b.cornersPx) continue; const xs = b.cornersPx.map(p => p[0]), ys = b.cornersPx.map(p => p[1]), x0 = Math.min(...xs) - 8, y0 = Math.min(...ys) - 24;
      signs.push(crop(it, x0, y0, Math.max(...xs) + 8 - x0, Math.max(...ys) + 8 - y0, it.label + ' ' + (b.words || ('blank: ' + b.waitingFor)))); } }
  // every piece at 4x: a small piece whole; a building (whole it would make the sheet ~20,000 px tall) by its signs above and its door here
  const doors = names.map(n => ({ n, g: JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', n + '.gameplay.json'), 'utf8')) })).filter(q => q.g.building && q.g.building.door && q.g.building.door.px)
    .map(({ n, g }) => { const it = shore.find(s => s.label === n.replace('CmbMarina_', '')), [dx, dy] = g.building.door.px; return crop(it, dx - 70, dy - 84, 140, 96, it.label + ' door'); });
  const small = shore.filter(s => s.w <= 120 && s.h <= 170), nmcFront = crop(nmc, nmc.w / 2 - 70, nmc.h - 110, 140, 104, nmc.label + ' front');
  save('groupA_ashore_4x.png', sheet(FONT, [nmcFront, ...signs, ...doors, ...small].map(s => scale(s, 4)), 2800, 2));
  // ---- the water side, facing 4 ----------------------------------------------------------------------------------------------------------------
  const man = JSON.parse(fs.readFileSync(path.join(WATER, 'cmbMarinaWater.today.json'), 'utf8')), sheets = new Map(), page = (f) => sheets.get(f) || sheets.set(f, item(f, readPng(path.join(WATER, f)), opt(path.join(WATER, f.replace(/\.png$/, '_glow.png'))))).get(f);
  const cell = (part) => { const fr = part.frames.find(q => q.dir === 4), pg = page(fr.file), [l, uy, w, h] = fr.rect; return Object.assign(crop(pg, l, pg.h - uy - h, w, h, part.key), { pivot: fr.pivot }); };
  const parts = man.parts.filter(p => !/^gangway_16_s/.test(p.key) || /_s[048]$/.test(p.key)), water = parts.map(cell);
  save('groupA_water_1x.png', sheet(FONT, [nmc, ...water.slice().sort((a, b) => b.h - a.h)], 2400, 1));
  const fix = water.filter(c => c.w <= 160 && c.h <= 140), fl = water.find(c => c.label === 'float_walk'), gw = water.find(c => c.label === 'gangway_16_s4');
  // the float is 10.02 m long: its ends stand 160 px each side of its pivot
  const joint = crop(fl, fl.pivot[0] + 160 - 110, fl.pivot[1] - 70, 140, 100, 'float_walk deck, its east end'), head = crop(gw, gw.pivot[0] - 70, gw.pivot[1] - 70, 140, 110, 'gangway_16_s4 head');
  // every other module at 4x by a window at its deck's edge (the deck stands its elevation, or its freeboard, above the pivot); whole they
  // would make the sheet ~25,000 px tall
  const deckZ = (key) => { const p = man.parts.find(q => q.key === key); return (p.elevation || 0) + (p.floating ? p.freeboard || 0 : 0); };
  const edges = water.filter(c => c.w > 160 || c.h > 140).filter(c => !/^gangway_16_s/.test(c.label) && c.label !== 'float_walk')
    .map(c => { const cy = c.pivot[1] - deckZ(c.label) * CE * 32; return crop(c, c.pivot[0] - 70, cy - 40, 140, 100, c.label + ' deck edge'); });
  const lowHead = crop(water.find(c => c.label === 'gangway_16_s8'), gw.pivot[0] - 70, gw.pivot[1] - 70, 140, 110, 'gangway_16_s8 head');
  save('groupA_water_4x.png', sheet(FONT, [nmcFront, joint, head, lowHead, ...edges, ...fix].map(s => scale(s, 4)), 2800, 2)); }

if (require.main === module) run();
module.exports = { readPng, run, item, crop, scale, sheet, BANDS, NIGHT };
