'use strict';
/* check-kit.cjs: proves the tavern furniture kit's look rules and its bake mechanically. Node 18+, built-ins only.
     node docs/art/rigs/tavern-flat-and-bar-kit/checks/check-kit.cjs
   Prints one PASS/FAIL line per check and exits 1 on any FAIL. The checks:
     bake        a fresh build() equals the files on disk: pictures pixel for pixel, every text file byte for byte, and nothing
                 stray in the sprite folder or the gameplay folder
     metas       every sheet meta: 32 PPU, point filter, no mips, textureCompression 0 on every platform, 8 rects, alignment 9,
                 and each rect's pivot is the Def frame's pivot
     alpha       every pixel is alpha 0 or 255
     keylines    no opaque pixel in the retired outline colours #1a1c22 / #101d21, and no dark ring: on no frame are most
                 silhouette pixels much darker than the pixel inside them
     noise       no lone pixel (four opaque neighbours of one other colour), no dither (a 3 x 2 checkerboard of two tones)
     gradients   no run of four pixels stepping one way through four tones each a hair apart (a ramp, not a band)
     glow        each lamp's _glow sheet: same size and pivots as its day sheet, inside its silhouette, and the lit shade in
                 three warm steps (edge, middle, centre) at dir 4
     scale       at dir 4 a floor piece is its footprint width x 32 pixels across (within the overhang of a cornice or cap)
     ids         prop.tavern_<snake> ids, unique across Data, prefix allowed for SetPieceDef, fixture Guid/Id/Type match the Def
     words       the word is bucket: the other word for one is in no file of the kit and no file it writes */
const fs = require('fs'), path = require('path');
const B = require('../bake.cjs'), H = require('../lib/host.cjs'), D = require('../lib/draw.cjs'), { lonePixels } = require('../lib/look.cjs');
const ROOT = B.ROOT, results = [];
const report = (name, ok, detail) => { results.push(ok); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name.padEnd(10)} ${detail}`); };
const lum = (p, i) => 0.299 * p[i] + 0.587 * p[i + 1] + 0.114 * p[i + 2];

const t0 = Date.now(), { out, pictures, pieces } = B.build();

// ---- bake parity --------------------------------------------------------------------------------------------------------------
{ const bad = [];
  for (const [rel, buf] of out) { const file = path.join(ROOT, rel);
    if (!fs.existsSync(file)) { bad.push('missing ' + rel); continue; }
    const disk = fs.readFileSync(file);
    if (rel.endsWith('.png')) { const a = H.unpng(disk), b = pictures.get(rel); if (a.w !== b.w || a.h !== b.h || Buffer.compare(Buffer.from(a.rgba), Buffer.from(b.rgba)) !== 0) bad.push('pixels differ ' + rel); }
    else if (Buffer.compare(disk, buf) !== 0) bad.push('bytes differ ' + rel); }
  for (const dir of [B.SPR, B.KIT_REL + '/gameplay']) for (const f of fs.readdirSync(path.join(ROOT, dir))) { const rel = dir + '/' + f; if (!out.has(rel)) bad.push('stray ' + rel); }
  report('bake', !bad.length, bad.length ? bad.slice(0, 6).join('; ') : `${out.size} files re-bake identically (${pictures.size} pictures by pixel)`); }

// ---- metas ----------------------------------------------------------------------------------------------------------------------
{ const bad = []; let n = 0;
  for (const q of pieces) for (const sheet of [q.sheet, q.glow].filter(Boolean)) { n++;
    const t = fs.readFileSync(path.join(ROOT, B.SPR, sheet + '.meta'), 'utf8');
    const need = [/spritePixelsToUnits: 32\n/, /filterMode: 0\n/, /enableMipMap: 0\n/, /spriteMode: 2\n/];
    for (const r of need) if (!r.test(t)) bad.push(`${sheet} lacks ${r.source.replace('\\n', '')}`);
    const comp = [...t.matchAll(/textureCompression: (\d+)/g)].map((m) => m[1]); if (comp.length !== 3 || comp.some((c) => c !== '0')) bad.push(sheet + ' textureCompression ' + comp.join(','));
    const rects = [...t.matchAll(/      alignment: (\d+)\n      pivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}/g)];
    if (rects.length !== 8 || rects.some((m) => m[1] !== '9')) bad.push(sheet + ' rects ' + rects.length);
    rects.forEach((m, k) => { const px = +m[2] * q.cell[0], py = q.cell[1] - +m[3] * q.cell[1], want = q.pivots[k];
      if (Math.abs(px - want[0]) > 1e-3 || Math.abs(py - want[1]) > 1e-3) bad.push(`${sheet} rect ${k} pivot ${px},${py} != ${want}`); }); }
  for (const f of fs.readdirSync(path.join(ROOT, B.SPR))) if (f.endsWith('.png.meta') && !/spritePixelsToUnits: 32\n/.test(fs.readFileSync(path.join(ROOT, B.SPR, f), 'utf8'))) bad.push(f + ' not 32 PPU');
  report('metas', !bad.length, bad.length ? bad.slice(0, 6).join('; ') : `${n} sheet metas: 32 PPU, point, no mips, uncompressed, 8 rects whose pivots are the Defs' frame pivots`); }

// ---- alpha, keylines, rings, noise, checkerboards, ramps -------------------------------------------------------------------------
{ const badA = [], badK = [], badR = [], badN = [], badG = []; let worstRing = 0, worstRingAt = '';
  for (const [rel, im] of pictures) { const { w, h, rgba } = im, name = path.basename(rel);
    let a = 0, key = 0; for (let i = 0; i < w * h; i++) { const al = rgba[i * 4 + 3]; if (al !== 0 && al !== 255) a++;
      if (al) { const c = (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2]; if (c === 0x1a1c22 || c === 0x101d21) key++; } }
    if (a) badA.push(`${name} ${a}`); if (key) badK.push(`${name} ${key} keyline pixels`);
    const lone = lonePixels(im); if (lone) badN.push(`${name} ${lone} lone`);
    // dither: a 3 x 2 (or 2 x 3) window alternating two tones both ways. A one-pixel diagonal line (1:1 or 2:1) never makes one.
    let chk = 0; const C = (x, y) => { const i = (y * w + x) * 4; return rgba[i + 3] ? (rgba[i] << 16) | (rgba[i + 1] << 8) | rgba[i + 2] : -1; };
    for (const [W3, H3] of [[3, 2], [2, 3]]) for (let y = 0; y + H3 <= h; y++) for (let x = 0; x + W3 <= w; x++) { const a = C(x, y), b = C(x + 1, y); if (a < 0 || b < 0 || a === b) continue;
      let ok = true; for (let v = 0; v < H3 && ok; v++) for (let u = 0; u < W3; u++) if (C(x + u, y + v) !== ((u + v) % 2 ? b : a)) { ok = false; break; } if (ok) chk++; }
    if (chk) badN.push(`${name} ${chk} dither windows`);
    let ramps = 0; for (const [dx, dy] of [[1, 0], [0, 1]]) for (let y = 0; y + 3 * dy < h; y++) for (let x = 0; x + 3 * dx < w; x++) {
      const idx = [0, 1, 2, 3].map((k) => ((y + k * dy) * w + x + k * dx) * 4); if (idx.some((i) => !rgba[i + 3])) continue;
      const L = idx.map((i) => lum(rgba, i)), st = [L[1] - L[0], L[2] - L[1], L[3] - L[2]];
      if ((st.every((s) => s > 0) || st.every((s) => s < 0)) && st.every((s) => Math.abs(s) < 6)) ramps++; }
    if (ramps) badG.push(`${name} ${ramps} ramps`);
    if (im.kind !== 'day') continue;
    const q = pieces.find((p) => p.key === im.key), cw = q.cell[0];
    for (let k = 0; k < 8; k++) { let sil = 0, dark = 0;
      for (let y = 0; y < h; y++) for (let x = k * cw; x < (k + 1) * cw; x++) { const i = (y * w + x) * 4; if (!rgba[i + 3]) continue;
        const nb = [[-1, 0], [1, 0], [0, -1], [0, 1]].filter(([u, v]) => { const X = x + u, Y = y + v; return X < k * cw || X >= (k + 1) * cw || Y < 0 || Y >= h || !rgba[(Y * w + X) * 4 + 3]; });
        if (!nb.length) continue; sil++;
        const ins = nb.map(([u, v]) => [x - u, y - v]).filter(([X, Y]) => X >= k * cw && X < (k + 1) * cw && Y >= 0 && Y < h && rgba[(Y * w + X) * 4 + 3]);
        if (ins.length && ins.every(([X, Y]) => lum(rgba, (Y * w + X) * 4) - lum(rgba, i) > 28)) dark++; }
      const f = sil ? dark / sil : 0; if (f > worstRing) { worstRing = f; worstRingAt = `${name} frame ${k}`; } if (f > 0.5) badR.push(`${name} frame ${k} ${(100 * f).toFixed(0)}%`); } }
  report('alpha', !badA.length, badA.length ? badA.join('; ') : `${pictures.size} pictures, alpha 0 or 255 only`);
  report('keylines', !badK.length && !badR.length, [...badK, ...badR].slice(0, 6).join('; ') || `no #1a1c22 / #101d21; no ring (worst: ${(100 * worstRing).toFixed(0)}% of a silhouette much darker than inside, ${worstRingAt}; a keyline would be ~100%)`);
  report('noise', !badN.length, badN.length ? badN.slice(0, 6).join('; ') : 'no lone pixel, no dither, in any picture');
  report('gradients', !badG.length, badG.length ? badG.slice(0, 6).join('; ') : 'no four-pixel ramp of near tones in any picture: tones step in bands'); }

// ---- glow -----------------------------------------------------------------------------------------------------------------------
{ const bad = []; const hex = (c) => '#' + c.map((v) => v.toString(16).padStart(2, '0')).join('');
  for (const q of pieces.filter((p) => p.glow)) { const day = pictures.get(`${B.SPR}/${q.sheet}`), g = pictures.get(`${B.SPR}/${q.glow}`);
    if (day.w !== g.w || day.h !== g.h) bad.push(q.key + ' size');
    let out = 0; for (let i = 0; i < g.w * g.h; i++) if (g.rgba[i * 4 + 3] && !day.rgba[i * 4 + 3]) out++; if (out) bad.push(`${q.key} ${out} glow pixels outside the silhouette`);
    const gm = fs.readFileSync(path.join(ROOT, B.SPR, q.glow + '.meta'), 'utf8').replace(/_glow_/g, '_').replace(/^guid: .*$/m, '').replace(/internalID: .*$/gm, '').replace(/spriteID: .*$/gm, '').replace(/^      SetPiece.*$/gm, '');
    const dm = fs.readFileSync(path.join(ROOT, B.SPR, q.sheet + '.meta'), 'utf8').replace(/^guid: .*$/m, '').replace(/internalID: .*$/gm, '').replace(/spriteID: .*$/gm, '').replace(/^      SetPiece.*$/gm, '');
    if (gm !== dm) bad.push(q.key + ' glow meta rects/pivots differ from the day meta');
    const cw = q.cell[0], seen = new Set(); for (let y = 0; y < g.h; y++) for (let x = 4 * cw; x < 5 * cw; x++) { const i = (y * g.w + x) * 4; if (g.rgba[i + 3]) seen.add(hex([g.rgba[i], g.rgba[i + 1], g.rgba[i + 2]])); }
    const steps = ['edge', 'mid', 'centre'].filter((s) => seen.has(hex(D.SHADE[s])));
    const warm = ['edge', 'mid', 'centre'].every((s) => D.SHADE[s][0] > D.SHADE[s][1] && D.SHADE[s][1] > D.SHADE[s][2]);
    if (steps.length !== 3 || !warm) bad.push(`${q.key} shade steps at dir 4: ${steps.join(',')}`); }
  report('glow', !bad.length, bad.length ? bad.join('; ') : `${pieces.filter((p) => p.glow).length} lamps: glow same size/pivots as day, inside the silhouette, shade in 3 warm steps ${['edge', 'mid', 'centre'].map((s) => hex(D.SHADE[s])).join(' > ')}`); }

// ---- scale ----------------------------------------------------------------------------------------------------------------------
{ const bad = [], rows = [];
  for (const q of pieces) { const im = pictures.get(`${B.SPR}/${q.sheet}`), cw = q.cell[0]; let x0 = 1e9, x1 = -1;
    for (let y = 0; y < im.h; y++) for (let x = 4 * cw; x < 5 * cw; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { x0 = Math.min(x0, x - 4 * cw); x1 = Math.max(x1, x - 4 * cw); }
    const ink = x1 - x0 + 1, want = q.w * 32, diff = ink - want; rows.push(`${q.key} ${ink}/${want.toFixed(0)}`);
    if (diff < -2 || diff > 4) bad.push(`${q.key} ${ink} px at dir 4 for ${q.w} m (${want.toFixed(1)} px)`); }
  report('scale', !bad.length, bad.length ? bad.join('; ') : 'dir-4 width = footprint x 32 px (-2..+4 for caps): ' + rows.join(', ')); }

// ---- ids ------------------------------------------------------------------------------------------------------------------------
{ const bad = [], seen = new Set(), dataIds = new Map();
  const walk = (d) => { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, e.name); if (e.isDirectory()) walk(p); else if (e.name.endsWith('.asset')) { const m = /^  Id: (.+)$/m.exec(fs.readFileSync(p, 'utf8')); if (m) { const id = m[1].replace(/^'|'$/g, ''); if (!dataIds.has(id)) dataIds.set(id, []); dataIds.get(id).push(path.relative(ROOT, p)); } } } };
  walk(path.join(ROOT, 'Assets/_Project/Data'));
  const policy = fs.readFileSync(path.join(ROOT, 'Assets/Tests/EditMode/ContentIdentityPolicy.cs'), 'utf8');
  if (!/"HiddenHarbours\.Art\.SetPieceDef", new\[\] \{[^}]*"prop"/.test(policy)) bad.push('prop is not an allowed SetPieceDef prefix');
  for (const q of pieces) { const want = 'prop.tavern_' + q.key.replace(/[A-Z]/g, (m) => '_' + m.toLowerCase());
    if (q.id !== want || !/^prop\.[a-z0-9]+(_[a-z0-9]+)*$/.test(q.id)) bad.push('bad id ' + q.id);
    if (seen.has(q.id)) bad.push('dup ' + q.id); seen.add(q.id);
    if ((dataIds.get(q.id) || []).length !== 1) bad.push(`${q.id} in ${(dataIds.get(q.id) || []).length} Data assets`);
    const g = /^guid: ([0-9a-f]{32})$/m.exec(fs.readFileSync(path.join(ROOT, q.def + '.meta'), 'utf8'))[1];
    const fx = path.join(ROOT, B.FIX, g + '.json'); if (!fs.existsSync(fx)) { bad.push('no fixture ' + q.id); continue; }
    const j = JSON.parse(fs.readFileSync(fx, 'utf8')); if (j.Type !== 'HiddenHarbours.Art.SetPieceDef' || j.Guid !== g || j.Id !== q.id) bad.push('fixture mismatch ' + q.id); }
  report('ids', !bad.length, bad.length ? bad.join('; ') : `${pieces.length} SetPieceDefs, prop.tavern_* ids unique across Data, each with its identity fixture`); }

// ---- words ----------------------------------------------------------------------------------------------------------------------
{ const bad = [], files = [];
  const walk = (d) => { for (const e of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, e.name); if (e.isDirectory()) walk(p); else if (!e.name.endsWith('.png')) files.push(p); } };
  walk(path.join(ROOT, B.KIT_REL)); for (const rel of out.keys()) if (!rel.endsWith('.png')) files.push(path.join(ROOT, rel));
  const word = ['p', 'ail'].join('');
  for (const f of new Set(files)) if (new RegExp('\\b' + word + 's?\\b', 'i').test(fs.readFileSync(f, 'utf8'))) bad.push(path.relative(ROOT, f));
  report('words', !bad.length, bad.length ? bad.join('; ') : `${new Set(files).size} files: the word is bucket throughout`); }

console.log(`${results.filter(Boolean).length}/${results.length} checks passed in ${Date.now() - t0} ms`);
process.exitCode = results.every(Boolean) ? 0 : 1;
