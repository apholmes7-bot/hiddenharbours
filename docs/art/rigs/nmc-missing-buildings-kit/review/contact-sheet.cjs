'use strict';
/* contact-sheet.cjs: every piece of this folder at scale 1 (never resampled), one row a piece, four columns: by day on a mid-green
   ground, by night on it (the night render with the lights off, the _glow picture over it and each lit sign's _sign picture over
   that), by day on a mid-grey ground, by night on it.
   Each day picture is the baked sprite read back from Assets; the night one is rendered again and must sit on the same canvas.
     node docs/art/rigs/nmc-missing-buildings-kit/review/contact-sheet.cjs     writes review/contact-sheet.png (about 30 s) */
const fs = require('fs'), path = require('path');
const H = require('../lib/host.cjs'), { renderPiece, ctx } = require('../lib/render.cjs'), { P, SPRITES } = require('../pieces.cjs');
const folder = path.join(H.ROOT, SPRITES), man = JSON.parse(fs.readFileSync(path.join(folder, 'NmcMissingBuildings.sprites.json'), 'utf8'));
const GREEN = [109, 127, 90], GREY = [128, 128, 126], INK = [236, 236, 228], BG = [44, 46, 50], GAP = 16, LAB = 22;
const FONT = ctx().NmcStores.FONT;
const cells = P.map(p => { const s = man.sprites.find(q => q.key === p.key), day = H.unpng(fs.readFileSync(path.join(folder, s.file)));
  const glow = s.glow ? H.unpng(fs.readFileSync(path.join(folder, s.glow))) : null, R = renderPiece(p);
  if (R.off.w !== day.w || R.off.h !== day.h || Buffer.compare(Buffer.from(R.day.rgba), Buffer.from(day.rgba)) !== 0) throw new Error(p.key + ': the baked picture is stale; run bake.cjs');
  const night = { w: day.w, h: day.h, rgba: Uint8Array.from(R.off.rgba) }; if (glow) for (let i = 0; i < glow.w * glow.h; i++) if (glow.rgba[i * 4 + 3]) for (let k = 0; k < 4; k++) night.rgba[i * 4 + k] = glow.rgba[i * 4 + k];
  for (const sg of s.signs || []) { const im = H.unpng(fs.readFileSync(path.join(folder, sg.file))); if (im.w !== day.w || im.h !== day.h) throw new Error(p.key + ': ' + sg.file + ' is not the day picture’s size');
    for (let i = 0; i < im.w * im.h; i++) if (im.rgba[i * 4 + 3]) for (let k = 0; k < 4; k++) night.rgba[i * 4 + k] = im.rgba[i * 4 + k]; }
  return { p, s, day, night, label: p.key + '  ' + p.id + '  ' + s.w + ' x ' + s.h + ' px = ' + (s.w / 32).toFixed(2) + ' x ' + (s.h / 32).toFixed(2) + ' m  pivot ' + s.pivotPx.join(',') + (p.replaces ? '  replaces ' + p.replaces.file : '') }; });
const colW = Math.max(...cells.map(c => c.s.w)) + 2 * GAP, W = colW * 4 + GAP, Hh = cells.reduce((a, c) => a + c.s.h + 2 * GAP + LAB, GAP);
const o = new Uint8Array(W * Hh * 4); const fill = (x0, y0, w, h, c) => { for (let y = y0; y < y0 + h; y++) for (let x = x0; x < x0 + w; x++) { const i = (y * W + x) * 4; o[i] = c[0]; o[i + 1] = c[1]; o[i + 2] = c[2]; o[i + 3] = 255; } };
fill(0, 0, W, Hh, BG);
const text = (str, x0, y0, sc) => { let x = x0; for (const ch of str.toUpperCase()) { const g = FONT[ch]; if (g) for (let r = 0; r < 7; r++) for (let c = 0; c < 5; c++) if ((g[r] >> (4 - c)) & 1) fill(x + c * sc, y0 + r * sc, sc, sc, INK); x += 6 * sc; } };
const blit = (im, x0, y0) => { for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const a = (y * im.w + x) * 4; if (!im.rgba[a + 3]) continue; const b = ((y0 + y) * W + x0 + x) * 4; o[b] = im.rgba[a]; o[b + 1] = im.rgba[a + 1]; o[b + 2] = im.rgba[a + 2]; } };
let y = GAP; for (const c of cells) { text(c.label, GAP, y, 2); y += LAB;
  [[GREEN, c.day], [GREEN, c.night], [GREY, c.day], [GREY, c.night]].forEach(([g, im], k) => { const x0 = GAP + k * colW; fill(x0, y, colW - GAP, c.s.h + 2 * GAP, g); blit(im, x0 + Math.floor((colW - GAP - c.s.w) / 2), y + GAP); });
  y += c.s.h + 2 * GAP; }
const outF = path.join(__dirname, 'contact-sheet.png'); fs.writeFileSync(outF, H.png(W, Hh, o)); console.log(path.relative(H.ROOT, outF), W + ' x ' + Hh);
