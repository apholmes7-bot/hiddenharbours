'use strict';
/* The pictures themselves. sheetsOf(animal) returns every sheet in memory; bake.cjs writes them, check.cjs re-makes
   them and compares. Nothing here reads a clock or draws a random number. */
const L = require('./lib.cjs'), crypto = require('crypto'), { ANIMALS, MAX_SIDE } = require('./plan.cjs'), C = globalThis.MammalCore;
require(L.ROOT + '/rig/cetaceanKit.js'); require(L.ROOT + '/rig/seaMarksRig.js');
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
// line ends never change the stamp: git may hand these files out either way
const fileSha = (f) => sha(L.fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'));
const rigOf = (key) => { const a = ANIMALS[key]; if (!globalThis[a.global]) require(L.ROOT + '/rig/' + a.rig); return globalThis[a.global]; };
const maxSize = (w, h) => { let m = 32; while (m < Math.max(w, h)) m *= 2; return m; };
const boxOf = (r, keep) => { let x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; for (let p = 0; p < r.w * r.h; p++) if (keep(p)) { const x = p % r.w - r.px, y = ((p / r.w) | 0) - r.py; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } return [x0, y0, x1, y1]; };
const join = (a, b) => [Math.min(a[0], b[0]), Math.min(a[1], b[1]), Math.max(a[2], b[2]), Math.max(a[3], b[3])];
const cellOf = (b) => ({ w: b[2] - b[0] + 3, h: b[3] - b[1] + 3, px: 1 - b[0], py: 1 - b[1] });
function putCell(im, r, rgba, cell, col, row, keep) { for (let p = 0; p < r.w * r.h; p++) { if (!keep(p) || !rgba[p * 4 + 3]) continue; const x = p % r.w - r.px + cell.px, y = ((p / r.w) | 0) - r.py + cell.py; if (x < 0 || y < 0 || x >= cell.w || y >= cell.h) throw new Error('clipped cell'); const d = ((row * cell.h + y) * im.w + col * cell.w + x) * 4; for (let k = 0; k < 4; k++) im.rgba[d + k] = rgba[p * 4 + k]; } }

function sheetsOf(key, only) {
  const A = ANIMALS[key], R = rigOf(key), out = [], cells = {};
  const cellFor = (sh, looks, frames, drop) => { const id = sh.name + '/' + looks; if (cells[id]) return cells[id]; let b = [1e9, 1e9, -1e9, -1e9]; for (const f of frames) b = join(b, boxOf(f.r, (p) => f.r.solid[p] >= 0 && (drop == null || f.r.z[p] >= drop))); return (cells[id] = cellOf(b)); };
  for (const sh of A.sheets) { if (only && sh.name !== only) continue; const coats = sh.coats || { '': undefined }, twin = sh.sameCellAs && A.sheets.find((q) => q.name === sh.sameCellAs);
    let first = true; for (const cn in coats) { const order = []; for (const a of sh.anims) for (let f = 0; f < R.ANIMS[a].frames.length; f++) order.push({ anim: a, frame: f });
      const frames = []; for (let d = 0; d < 8; d++) order.forEach((o, i) => frames.push({ d, i, o, r: R.render(d, { anim: o.anim, frame: o.frame, coat: coats[cn] }) }));
      const drop = A.drop, listed = []; frames.forEach((f) => f.r.listed.forEach((q) => listed.push([f.d, f.i, q[0] - f.r.px, q[1] - f.r.py])));
      const make = (look) => { const above = look === 'above' || look === 'height', dr = above ? drop : look === 'under' && sh.looks.includes('above') && A.underDrop != null ? A.underDrop : null, cell = cellFor(twin || sh, above ? 'above' : 'whole', frames, dr), im = L.canvas(cell.w * order.length, cell.h * 8);
        for (const f of frames) { let rgba; if (look === 'above') rgba = f.r.rgba; else if (look === 'height') { rgba = new Uint8ClampedArray(f.r.w * f.r.h * 4); for (let p = 0; p < f.r.w * f.r.h; p++) if (f.r.solid[p] >= 0) { const v = C.clamp(Math.round((f.r.z[p] - A.height.zero) / A.height.range * 255), 0, 255); rgba.set([v, v, v, 255], p * 4); } } else rgba = f.r.paintLook(look);
          const solid = (p) => f.r.solid[p] >= 0 && (dr == null || f.r.z[p] >= dr); putCell(im, f.r, rgba, cell, f.i, f.d, solid); }
        if (dr != null && look !== 'height') crumbs(im);
        return { im, cell, dropped: dr == null ? undefined : dr }; };
      let mask = null; for (const look of sh.looks) { if (!first && look !== 'above') continue; const m = make(look); if (look === 'above') mask = m.im; if (look === 'height' && mask) for (let p = 0; p < m.im.w * m.im.h; p++) if (!mask.rgba[p * 4 + 3]) m.im.rgba.fill(0, p * 4, p * 4 + 4);
        const name = A.stem + '_' + sh.name.replace('coats_water', 'water').replace('coats', 'rock') + (cn && look === 'above' ? '_' + cn : '') + (look === 'above' ? '' : '_' + look);
        // over 4096 wide: the columns go on in a second file, _b
        const per = Math.floor(MAX_SIDE / m.cell.w), parts = Math.ceil(order.length / per), each = Math.ceil(order.length / parts), eyes = listed.map((q) => [q[1] * m.cell.w + q[2] + m.cell.px, q[0] * m.cell.h + q[3] + m.cell.py]);
        for (let z = 0; z < parts; z++) { const cut = order.slice(z * each, (z + 1) * each), x0 = z * each * m.cell.w, im = parts === 1 ? m.im : L.canvas(cut.length * m.cell.w, m.im.h); if (parts > 1) L.blit(im, m.im, 0, 0, { x: x0, y: 0, w: im.w, h: im.h }); const nm = name + (parts > 1 ? '_' + 'ab'[z] : '');
          const mine = eyes.filter((q) => q[0] >= x0 && q[0] < x0 + im.w && m.im.rgba[(q[1] * m.im.w + q[0]) * 4 + 3]).map((q) => [q[0] - x0, q[1]]), runs = []; cut.forEach((o, i) => { const l = runs[runs.length - 1]; if (l && l.anim === o.anim) l.frames++; else runs.push({ anim: o.anim, from: i, firstFrame: o.frame, frames: 1, ms: R.ANIMS[o.anim].ms, loop: !!R.ANIMS[o.anim].loop }); });
          out.push({ name: nm, im, listed: look === 'above' || look === 'under' ? mine : [], contract: { sheet: nm + '.png', look, coat: cn || 'wet', cell: { w: m.cell.w, h: m.cell.h }, pivotTopLeft: { x: m.cell.px, y: m.cell.py }, pivotNormalisedBottomLeft: { x: +(m.cell.px / m.cell.w).toFixed(6), y: +(1 - m.cell.py / m.cell.h).toFixed(6) }, rows: 8, columns: cut.length, width: im.w, height: im.h, requiredMaxTextureSize: maxSize(im.w, im.h), columnOrder: runs, heightScale: look === 'height' ? { channel: 'red', zeroMetres: A.height.zero, rangeMetres: A.height.range, reads: 'metres above the pivot = zero + range x red / 255' } : undefined, dropsBelowMetres: (look === 'above' || look === 'height') && drop != null ? drop : m.dropped, eyePixels: look === 'under' || look === 'above' ? mine.length : undefined, rgbaSha256: sha(im.rgba) } }); } }
      first = false; } }
  return out;
}
/* after the deep part of a whale is left off, a bit of flipper can hang alone: drop bits under 12 pixels, then the odd pixel */
function crumbs(im) { const { w, h, rgba } = im, seen = new Uint8Array(w * h); for (let i = 0; i < w * h; i++) { if (seen[i] || !rgba[i * 4 + 3]) continue; const l = [i]; seen[i] = 1; for (let k = 0; k < l.length; k++) { const x = l[k] % w; for (const d of [x ? -1 : 0, x < w - 1 ? 1 : 0, -w, w]) { const q = l[k] + d; if (d && q >= 0 && q < w * h && !seen[q] && rgba[q * 4 + 3]) { seen[q] = 1; l.push(q); } } } if (l.length < 12) for (const p of l) rgba.fill(0, p * 4, p * 4 + 4); }
  const ix = new Int32Array(w * h).fill(-1), cols = {}, list = []; for (let i = 0; i < w * h; i++) if (rgba[i * 4 + 3]) { const k = rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]; if (cols[k] == null) { cols[k] = list.length; list.push(k); } ix[i] = cols[k]; }
  C.tidy(ix, w, h, null); for (let i = 0; i < w * h; i++) { if (ix[i] < 0) { rgba.fill(0, i * 4, i * 4 + 4); continue; } const k = list[ix[i]]; rgba[i * 4] = k >> 16; rgba[i * 4 + 1] = k >> 8 & 255; rgba[i * 4 + 2] = k & 255; } }

/* SHEET A: today's code, frame for frame */
const A_CELL = { w: 80, h: 40, px: 40, py: 32 }, A_FOAM = '#d3e0e3', A_FAINT = '#8fa9b3';
function sheetA() {
  const R = rigOf('greySeal'), im = L.canvas(480, 200), listed = [], f = L.hex(A_FOAM), g = L.hex(A_FAINT);
  const put = (anim, fr, row, col, o) => { o = o || {}; const r = R.render(6, { anim, frame: fr, coat: o.coat || 'pale_dry', light: 'top', cell: A_CELL }), X = col * 80, Y = row * 40, on = (p) => r.solid[p] >= 0 && (!o.wet || r.z[p] > (o.level || 0));
    const ix = new Int32Array(3200).fill(-1), keep = new Uint8Array(3200); for (let p = 0; p < 3200; p++) if (on(p)) ix[p] = r.rgba[p * 4] << 16 | r.rgba[p * 4 + 1] << 8 | r.rgba[p * 4 + 2]; r.listed.forEach((q) => { keep[q[1] * 80 + q[0]] = 1; }); C.tidy(ix, 80, 40, keep);
    if (o.wet) { const line = []; let lo = 80, hi = -1; for (let x = 0; x < 80; x++) { let y = -1; for (let j = 0; j < 40; j++) if (ix[j * 80 + x] >= 0) y = j; if (y >= 0) { line[x] = y; lo = Math.min(lo, x); hi = Math.max(hi, x); } }
      if (hi >= 0) { const fc = f[0] << 16 | f[1] << 8 | f[2], ends = [line[lo], line[hi]]; for (let x = lo - 5; x <= hi + 6; x++) { if (x < 2 || x > 77) continue; if (false) continue; const y = Math.min(38, (x < lo ? ends[0] : x > hi ? ends[1] : line[x] == null ? ends[0] : line[x]) + 1); if (x > lo + 1 && x < hi - 1 && (x + fr * 3) % 19 < 3) continue; if (ix[y * 80 + x] < 0) ix[y * 80 + x] = fc; }
        C.tidy(ix, 80, 40, keep); } }
    for (let p = 0; p < 3200; p++) if (ix[p] >= 0) { const d = ((Y + (p / 80 | 0)) * 480 + X + p % 80) * 4; im.rgba[d] = ix[p] >> 16; im.rgba[d + 1] = ix[p] >> 8 & 255; im.rgba[d + 2] = ix[p] & 255; im.rgba[d + 3] = 255; }
    r.listed.forEach((q) => { if (on(q[1] * 80 + q[0])) listed.push([X + q[0], Y + q[1]]); }); };
  // an ellipse of 1 to 2 pixel arcs, solid: [half width, half height, how broken, colour]
  const arc = (row, col, rx, ry, gap, c) => { for (let y = 0; y < 40; y++) for (let x = 0; x < 80; x++) { const dx = x - 40, dy = (y - 32) , a = Math.atan2(dy / ry, dx / rx), r = Math.hypot(dx / rx, dy / ry); if (Math.abs(r - 1) * ry > 0.62 && !(Math.abs(r - 1) * rx < 0.7)) continue; if (Math.sin(a * 2 + 0.7) * 0.6 + Math.sin(a * 3 + 2) * 0.4 < gap) continue; const d = ((row * 40 + y) * 480 + col * 80 + x) * 4; im.rgba[d] = c[0]; im.rgba[d + 1] = c[1]; im.rgba[d + 2] = c[2]; im.rgba[d + 3] = 255; } };
  for (let i = 0; i < 6; i++) put('rest', i, 0, i);
  for (let i = 0; i < 4; i++) put('alert', i, 1, i);
  put('slide', 0, 2, 0); put('slide', 1, 2, 1); for (let i = 2; i < 6; i++) put('slide', i, 2, i, { wet: true, coat: 'pale_wet' });
  [[1, 4], [1, 5], [3, 4], [3, 5]].forEach((c, k) => put('slide_dry', k + 2, c[0], c[1]));
  for (let i = 0; i < 4; i++) put('swim', i, 3, i, { wet: true, coat: 'pale_wet', level: i === 3 ? 0.10 : 0 });
  put('dive', 0, 4, 0, { wet: true, coat: 'pale_wet' }); put('dive', 1, 4, 1, { wet: true, coat: 'pale_wet' }); arc(4, 1, 13, 4, -0.35, f);
  arc(4, 2, 13, 4, -0.5, f); arc(4, 2, 6, 2, -0.2, f); arc(4, 3, 18, 6, 0.1, f); arc(4, 4, 23, 7, 0.55, g);
  { const ix = new Int32Array(96000).fill(-1), keep = new Uint8Array(96000); for (let i = 0; i < 96000; i++) if (im.rgba[i * 4 + 3]) ix[i] = im.rgba[i * 4] << 16 | im.rgba[i * 4 + 1] << 8 | im.rgba[i * 4 + 2]; listed.forEach((q) => { keep[q[1] * 480 + q[0]] = 1; }); C.tidy(ix, 480, 200, keep); for (let i = 0; i < 96000; i++) im.rgba.set(ix[i] < 0 ? [0, 0, 0, 0] : [ix[i] >> 16, ix[i] >> 8 & 255, ix[i] & 255, 255], i * 4); }
  return { name: 'Seal', im, listed, contract: { sheet: 'Seal.png', look: 'above', coat: 'pale grey, multiplied by the game', cell: { w: 80, h: 40 }, pivotTopLeft: { x: 40, y: 32 }, rows: 5, columns: 6, width: 480, height: 200, requiredMaxTextureSize: 512, facing: 'west, mirrored by the game', light: 'straight above', layout: { rest: [[0, 0], [0, 1], [0, 2], [0, 3], [0, 4], [0, 5]], alert: [[1, 0], [1, 1], [1, 2], [1, 3]], slide: [[2, 0], [2, 1], [2, 2], [2, 3], [2, 4], [2, 5]], slide_dry: [[2, 0], [2, 1], [1, 4], [1, 5], [3, 4], [3, 5]], swim: [[3, 0], [3, 1], [3, 2], [3, 3]], dive: [[4, 0], [4, 1], [4, 2], [4, 3], [4, 4]], empty: [[4, 5]] }, eyePixels: listed.length, rgbaSha256: sha(im.rgba) } };
}
function marksOf() { const M = globalThis.SeaMarks; return Object.keys(M.MARKS).map((n) => { const m = M.MARKS[n], rows = m.turns ? 8 : 1, fr = []; for (let d = 0; d < rows; d++) for (let i = 0; i < m.frames; i++) fr.push({ d, i, r: M.render(n, i, d) }); let b = [1e9, 1e9, -1e9, -1e9]; for (const f of fr) b = join(b, boxOf(f.r, (p) => f.r.rgba[p * 4 + 3] > 0)); const cell = cellOf(b), im = L.canvas(cell.w * m.frames, cell.h * rows); for (const f of fr) putCell(im, f.r, f.r.rgba, cell, f.i, f.d, () => true);
  const name = 'SeaMark_' + n; return { name, im, listed: [], contract: { sheet: name + '.png', look: 'mark', cell: { w: cell.w, h: cell.h }, pivotTopLeft: { x: cell.px, y: cell.py }, rows, columns: m.frames, width: im.w, height: im.h, requiredMaxTextureSize: maxSize(im.w, im.h), msPerFrame: m.ms, seconds: +(m.ms * m.frames / 1000).toFixed(2), loop: !!m.turns, metres: { wide: +(cell.w / 32).toFixed(2), high: m.height || undefined }, placeAt: m.at, usedBy: m.who, rgbaSha256: sha(im.rgba) } }; }); }
module.exports = { L, ANIMALS, MAX_SIDE, sheetsOf, sheetA, marksOf, rigOf, sha, fileSha, maxSize };
