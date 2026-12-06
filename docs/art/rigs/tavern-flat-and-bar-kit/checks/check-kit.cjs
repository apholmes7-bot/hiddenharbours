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
     noise       settled rule 1, no dots: no lone pixel (four opaque neighbours of one other colour), no pixel, inside or on
                 the edge, sharing its colour with none of its eight neighbours, no dither (a 3 x 2 checkerboard of two tones).
                 A sign's painted letters are measured by 'letters' instead (rule 6: a 3 x 5 A or B has a one-pixel hole)
     gradients   no run of four pixels stepping one way through four tones each a hair apart (a ramp, not a band)
     lamps       settled rule 5, lamps lit by the game: no _glow sheet and no lit-shade colour in any picture; each lamp's Def has
                 HasLight, the 'light' emitter and a 'light' anchor at its sidecar point, and the sidecar's pixel for every frame is
                 SetPieceDef.AnchorPixel recomputed from the Def (pivot + ScreenOffsetPx) and lands on the lamp's shade
     kinds       Round 6: every light, in every sidecar and in the manifest, has a kind from the owner's list (high-pressure
                 sodium, metal halide, LED, fluorescent, incandescent, neon, navigation or marker lights) and a hex colour.
                 Round 7: and an era (rustic, mid or contemporary) its kind fits: rustic is incandescent or sodium, mid adds
                 fluorescent and neon, only contemporary has LED or metal halide; navigation lights go with any era
     boxes       settled rule 4: every floor-standing or table piece but the rug shows a top and a side in all eight frames
                 (2 px or more of each); every wall piece shows its face and a sliver of top in frames 3 to 5 (the room's views)
     view        the street buildings' camera: nmcStores ELEV 40 and nmcSetPieces sin/cos 40, no elev override, every tavern Def
                 at ElevationDeg 40; each piece's dir-4 ink height is its model's projected height at 40 degrees (+-1.5 px), and
                 the elevation that fits all 23 is 40 +- 1
     letters     settled rule 6: the chalkboard's dir-4 frame holds TavernFurniture.chalkImage() one art pixel per screen pixel,
                 each of its four marks (frame, slate, chalk, yellow chalk) one colour
     scale       at dir 4 a floor piece is its footprint width x 32 pixels across (within the overhang of a cornice or cap)
     ids         prop.tavern_<snake> ids, unique across Data, prefix allowed for SetPieceDef, fixture Guid/Id/Type match the Def
     words       the word is bucket: the other word for one is in no file of the kit and no file it writes */
const fs = require('fs'), path = require('path');
const B = require('../bake.cjs'), H = require('../lib/host.cjs'), D = require('../lib/draw.cjs'), { lonePixels, dots } = require('../lib/look.cjs');
const ROOT = B.ROOT, results = [];
const report = (name, ok, detail) => { results.push(ok); console.log(`${ok ? 'PASS' : 'FAIL'}  ${name.padEnd(10)} ${detail}`); };
const lum = (p, i) => 0.299 * p[i] + 0.587 * p[i + 1] + 0.114 * p[i + 2];

const t0 = Date.now(), { out, pictures, pieces, ctx } = B.build(), TF = ctx.TavernFurniture;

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
  for (const q of pieces) for (const sheet of [q.sheet]) { n++;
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
{ const badA = [], badK = [], badR = [], badN = [], badG = []; let worstRing = 0, worstRingAt = '', letterDots = 0, letterChk = 0;
  for (const [rel, im] of pictures) { const { w, h, rgba } = im, name = path.basename(rel);
    let a = 0, key = 0; for (let i = 0; i < w * h; i++) { const al = rgba[i * 4 + 3]; if (al !== 0 && al !== 255) a++;
      if (al) { const c = (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2]; if (c === 0x1a1c22 || c === 0x101d21) key++; } }
    if (a) badA.push(`${name} ${a}`); if (key) badK.push(`${name} ${key} keyline pixels`);
    const lone = lonePixels(im, im.letters); if (lone) badN.push(`${name} ${lone} lone`);
    const dot = dots(im, im.letters); if (dot) badN.push(`${name} ${dot} dots`); letterDots += dots(im) - dot;
    // dither: a 3 x 2 (or 2 x 3) window alternating two tones both ways. A one-pixel diagonal line (1:1 or 2:1) never makes one.
    let chk = 0; const C = (x, y) => { const i = (y * w + x) * 4; return rgba[i + 3] ? (rgba[i] << 16) | (rgba[i + 1] << 8) | rgba[i + 2] : -1; };
    for (const [W3, H3] of [[3, 2], [2, 3]]) for (let y = 0; y + H3 <= h; y++) for (let x = 0; x + W3 <= w; x++) { const a = C(x, y), b = C(x + 1, y); if (a < 0 || b < 0 || a === b) continue;
      let ok = true; for (let v = 0; v < H3 && ok; v++) for (let u = 0; u < W3; u++) if (C(x + u, y + v) !== ((u + v) % 2 ? b : a)) { ok = false; break; }
      if (!ok) continue; let lettered = false; for (let v = 0; v < H3; v++) for (let u = 0; u < W3; u++) if (im.letters[(y + v) * w + x + u]) lettered = true;
      if (lettered) letterChk++; else chk++; }   // a 3 x 5 M, W or & alternates by design (rule 6), so lettering is measured by 'letters'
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
  report('noise', !badN.length, badN.length ? badN.slice(0, 6).join('; ') : `no lone pixel, no dot (a pixel, inside or on the edge, alone in its colour), no dither, in any picture (the chalkboard's letters aside, rule 6: ${letterDots} one-pixel counters and ${letterChk} alternating strokes kept)`);
  report('gradients', !badG.length, badG.length ? badG.slice(0, 6).join('; ') : 'no four-pixel ramp of near tones in any picture: tones step in bands'); }

// ---- lamps -----------------------------------------------------------------------------------------------------------------------
{ const bad = [], rows = [], LIT = ['c8742f', 'f2a94c', 'ffdc8f', 'fff0c4'].map((h) => parseInt(h, 16));
  for (const f of fs.readdirSync(path.join(ROOT, B.SPR))) if (/_glow/i.test(f)) bad.push('glow file ' + f);
  for (const [rel, im] of pictures) { let n = 0; for (let i = 0; i < im.w * im.h; i++) if (im.rgba[i * 4 + 3] && LIT.includes((im.rgba[i * 4] << 16) | (im.rgba[i * 4 + 1] << 8) | im.rgba[i * 4 + 2])) n++; if (n) bad.push(`${path.basename(rel)} ${n} lit-shade pixels`); }
  for (const q of pieces) { const P = TF.PIECES[q.key], def = fs.readFileSync(path.join(ROOT, q.def), 'utf8'), has = /^  HasLight: 1$/m.test(def);
    if (!P.lamp) { if (has || q.light) bad.push(q.key + ' is no lamp but carries a light'); continue; }
    if (!has || !/^    Emitters:\n    - light$/m.test(def)) bad.push(q.key + ' Def lacks HasLight / the light emitter');
    const side = JSON.parse(fs.readFileSync(path.join(ROOT, B.KIT_REL, 'gameplay', `tavern_${q.key}.gameplay.json`), 'utf8')), L = side.light && side.light.points && side.light.points[0];
    if (!L || side.light.by !== 'the game' || L.pixels.length !== 8) { bad.push(q.key + ' sidecar light point'); continue; }
    const an = /^  - Name: light\n    Position: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}$/m.exec(def);
    if (!an || [1, 2, 3].some((i) => Math.abs(+an[i] - L.at[i - 1]) > 1e-6) || L.height !== L.at[2]) bad.push(q.key + ' Def light anchor != sidecar point');
    const elev = +/^  ElevationDeg: ([\d.]+)$/m.exec(def)[1], ppm = +/^  PixelsPerMetre: ([\d.]+)$/m.exec(def)[1], e = elev * Math.PI / 180;
    const fr = [...def.slice(def.indexOf('\n  Frames:\n')).matchAll(/\n    RigDir: (\d+)\n(?:    .*\n)*?    Pivot: \{x: ([-\d.]+), y: ([-\d.]+)\}/g)];
    if (fr.length !== 8) { bad.push(q.key + ' Def frames ' + fr.length); continue; }
    const im = pictures.get(`${B.SPR}/${q.sheet}`), cw = q.cell[0], on = new Set();
    fr.forEach((m, k) => { const dir = +m[1], a = dir * Math.PI / 4, ct = Math.cos(a), st = Math.sin(a), [x, y, z] = L.at;
      const xr = x * ct - y * st, yr = x * st + y * ct, px = +m[2] + xr * ppm, py = +m[3] - (yr * Math.sin(e) + z * Math.cos(e)) * ppm, got = L.pixels[k];
      if (got.dir !== dir || Math.abs(got.px[0] - px) > 0.006 || Math.abs(got.px[1] - py) > 0.006 || got.pixel[0] !== Math.floor(got.px[0]) || got.pixel[1] !== Math.floor(got.px[1])) bad.push(`${q.key} frame ${k} light ${got.px} != AnchorPixel ${px.toFixed(2)},${py.toFixed(2)}`);
      const X = k * cw + got.pixel[0], Y = got.pixel[1]; if (!im.rgba[(Y * im.w + X) * 4 + 3]) bad.push(`${q.key} frame ${k} light pixel on no ink`);
      const tag = q.p.frames[k].light.on; on.add(tag.split('.').slice(0, 2).join('.')); if (!tag.startsWith('lamp.shade')) bad.push(`${q.key} frame ${k} light lands on '${tag}'`); });
    rows.push(`${q.key} at ${L.at.join(',')} (${L.at[2]} m) on ${[...on].join('/')}`); }
  report('lamps', !bad.length && rows.length === 3, bad.length ? bad.slice(0, 6).join('; ') : `no glow sheet, no lit-shade colour; ${rows.length} lamps lit by the game, light point = Def anchor = AnchorPixel in all 8 frames: ${rows.join('; ')}`); }

// ---- kinds ----------------------------------------------------------------------------------------------------------------------
{ const bad = [], rows = [], KINDS = ['high-pressure sodium', 'metal halide', 'LED', 'fluorescent', 'incandescent', 'neon', 'navigation or marker lights'];
  const NAV = 'navigation or marker lights', FITS = { rustic: ['incandescent', 'high-pressure sodium', NAV], mid: ['incandescent', 'high-pressure sodium', 'fluorescent', 'neon', NAV], contemporary: KINDS };
  const fits = (L) => (FITS[L.era] || []).includes(L.kind);
  const HEX = /^#[0-9a-f]{6}$/i, man = JSON.parse(fs.readFileSync(path.join(ROOT, B.SPR, 'Tavern.json'), 'utf8'));
  for (const f of fs.readdirSync(path.join(ROOT, B.KIT_REL, 'gameplay'))) { const side = JSON.parse(fs.readFileSync(path.join(ROOT, B.KIT_REL, 'gameplay', f), 'utf8'));
    if (TF.PIECES[side.key].lamp && !side.light) bad.push(side.key + ' is a lamp with no light');
    for (const L of (side.light ? side.light.points : [])) { if (!KINDS.includes(L.kind)) bad.push(`${side.key} light kind '${L.kind}'`); if (!HEX.test(L.colour || '')) bad.push(`${side.key} light colour '${L.colour}'`); if (!fits(L)) bad.push(`${side.key} ${L.kind} does not fit era '${L.era}'`); rows.push(`${side.key} ${L.kind} ${L.era} ${L.colour}`); } }
  for (const q of man.pieces) if (q.light && (!KINDS.includes(q.light.kind) || !HEX.test(q.light.colour || '') || !fits(q.light))) bad.push(`manifest ${q.key} light ${q.light.kind} ${q.light.era} ${q.light.colour}`);
  report('kinds', !bad.length && rows.length > 0, bad.length ? bad.slice(0, 6).join('; ') : `${rows.length} lights, each with a Round 6 kind, a hex and a Round 7 era the kind fits, in the sidecars and the manifest: ${rows.join(', ')}`); }

// ---- boxes ----------------------------------------------------------------------------------------------------------------------
{ const bad = []; let low = null, wall = null;
  for (const q of pieces) { const F = q.p.frames;
    if (q.mount === 'wall') { for (const k of [3, 4, 5]) { const f = F[k]; if (f.top < 1 || f.side <= f.top) bad.push(`${q.key} frame ${k} face ${f.side} top ${f.top}`); if (!wall || f.top < wall[1]) wall = [`${q.key} frame ${k}`, f.top]; } continue; }
    if (q.layer === 'floor') continue;
    F.forEach((f, k) => { if (f.top < 2 || f.side < 2) bad.push(`${q.key} frame ${k} top ${f.top} side ${f.side}`); const m = Math.min(f.top, f.side); if (!low || m < low[1]) low = [`${q.key} frame ${k} (top ${f.top}, side ${f.side})`, m]; }); }
  report('boxes', !bad.length, bad.length ? bad.slice(0, 6).join('; ') : `every standing and table piece shows a top and a side in all 8 frames (least: ${low[0]}); every wall piece shows its face and a top sliver in frames 3-5 (least top: ${wall[1]} px, ${wall[0]})`); }

// ---- view -----------------------------------------------------------------------------------------------------------------------
{ const bad = [], rows = [], RIGS = path.join(ROOT, 'docs/art/rigs');
  if (!/\bELEV = 40\b/.test(fs.readFileSync(path.join(RIGS, 'plaza-stores/nmcStores.js'), 'utf8'))) bad.push('nmcStores ELEV is not 40');
  if (!/SE = Math\.sin\(40 \* D2R\), CE = Math\.cos\(40 \* D2R\)/.test(fs.readFileSync(path.join(RIGS, 'nmc-set-pieces-kit/nmcSetPieces.js'), 'utf8'))) bad.push('nmcSetPieces is not at 40');
  if ('elev' in D.OPTS || D.ELEV !== 40) bad.push('the kit overrides the elevation');
  for (const q of pieces) if (!/^  ElevationDeg: 40$/m.test(fs.readFileSync(path.join(ROOT, q.def), 'utf8'))) bad.push(q.key + ' Def not at 40');
  const span = (V, deg) => { const s = Math.sin(deg * Math.PI / 180), c = Math.cos(deg * Math.PI / 180); let a = 1e9, b = -1e9; for (const v of V) { const l = -v[1] * s + v[2] * c; if (l < a) a = l; if (l > b) b = l; } return (b - a) * D.S; };
  const set = pieces.map((q) => { const im = pictures.get(`${B.SPR}/${q.sheet}`), cw = q.cell[0]; let y0 = 1e9, y1 = -1;
    for (let y = 0; y < im.h; y++) for (let x = 4 * cw; x < 5 * cw; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { if (y < y0) y0 = y; if (y > y1) y1 = y; }
    const V = []; for (const f of q.p.mdl.faces) for (const v of f.v) V.push(v); return { key: q.key, V, ink: y1 - y0 + 1 }; });
  let worst = 0; for (const r of set) { const d = r.ink - span(r.V, 40); if (Math.abs(d) > Math.abs(worst)) worst = d; if (Math.abs(d) > 1.5) bad.push(`${r.key} dir-4 ink ${r.ink} px, ${span(r.V, 40).toFixed(1)} at 40`); }
  let best = 0, be = 1e18; for (let e = 30; e <= 55; e += 0.05) { let E = 0; for (const r of set) E += (span(r.V, e) - r.ink) ** 2; if (E < be) { be = E; best = e; } }
  if (Math.abs(best - 40) > 1) bad.push(`the furniture fits ${best.toFixed(2)} degrees`);
  for (const k of ['wardrobe', 'bookshelf', 'backBar', 'booth', 'diningTable']) { const r = set.find((x) => x.key === k); rows.push(`${k} ${r.ink}/${span(r.V, 40).toFixed(1)}`); }
  report('view', !bad.length, bad.length ? bad.slice(0, 6).join('; ') : `the street buildings' camera (nmcStores ELEV 40, Defs at 40); dir-4 heights match 40 degrees within ${Math.abs(worst).toFixed(1)} px (${rows.join(', ')}), best fit over all ${set.length} pieces ${best.toFixed(2)} degrees`); }

// ---- letters --------------------------------------------------------------------------------------------------------------------
{ const bad = [], img = TF.chalkImage(), q = pieces.find((p) => p.key === 'chalkboard'), im = pictures.get(`${B.SPR}/${q.sheet}`), cw = q.cell[0];
  const ih = img.length, iw = img[0].length, C = (x, y) => { const i = (y * im.w + 4 * cw + x) * 4; return im.rgba[i + 3] ? (im.rgba[i] << 16) | (im.rgba[i + 1] << 8) | im.rgba[i + 2] : -1; };
  let hit = null;
  for (let dy = 0; dy + ih <= im.h && !hit; dy++) for (let dx = 0; dx + iw <= cw && !hit; dx++) { const map = new Map(); let ok = true;
    for (let y = 0; y < ih && ok; y++) for (let x = 0; x < iw; x++) { const c = C(dx + x, dy + y), ch = img[y][x]; if (c < 0) { ok = false; break; } if (!map.has(ch)) map.set(ch, c); else if (map.get(ch) !== c) { ok = false; break; } }
    if (ok && new Set(map.values()).size === map.size) hit = { dx, dy, map }; }
  const marks = (ch) => img.join('').split(ch).length - 1;
  if (!hit) bad.push('the chalk image is not in the dir-4 frame one pixel per pixel');
  if (!marks('k') || !marks('y')) bad.push('the chalk image has no letters');
  report('letters', !bad.length, bad.length ? bad.join('; ') : `chalkboard frame 4 holds the ${iw} x ${ih} chalk image at (${hit.dx}, ${hit.dy}) one art pixel per pixel: ${marks('k') + marks('y')} letter pixels, ${[...hit.map].map(([k, c]) => k + ' #' + c.toString(16).padStart(6, '0')).join(', ')}`); }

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
