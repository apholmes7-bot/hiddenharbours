'use strict';
/* check-kit.cjs: the look rules and the bake of the stage and kitchen kit, PASS/FAIL a check. Node 18+, built-ins only.
     node docs/art/rigs/tavern-stage-and-kitchen-kit/checks/check-kit.cjs
   The measures are the furniture kit's own (its look.cjs counts dots and lone pixels; its draw.cjs frames a piece):
     files      every sheet, sidecar, the manifest and sources.json on disk is what bake.cjs makes now
     dots       no pixel, inside a picture or on its edge, shares its colour with none of its eight neighbours (letters aside)
     lone       no pixel sits alone inside four neighbours of one other colour (letters aside)
     keylines   no opaque pixel in the retired outline colours #1a1c22 / #101d21, and no dark ring round a silhouette
     alpha      every pixel is fully opaque or fully clear
     scale      at dir 4 a piece is its footprint's metres x 32 px wide, within 2 px (a top's overhang)
     view       at dir 4 a floor piece is (depth x sin 40 + height x cos 40) x 32 px tall, within 2 px: the street camera
     sizes      the stage is 5.3 x 2.0 x 0.30 m and the small one 3.6 x 2.0 x 0.30 m; the range 1.2 m, the shelf 1.5 m, the counter 1.2 m
     letters    the music board's dir-4 frame holds its chalk image pixel for pixel
     raised     the stage top's commonest tone is lighter than the barroom floor's own board tone, and its riser darker
     pale       by day and by night, the pot and the kettle are lighter than the mid tones of the hand props the brief names as too dark
     contract   every id is prop.tavern_<snake>, unique, and not one the furniture kit already has */
const fs = require('fs'), path = require('path');
const H = require('../lib/host.cjs'), B = require('../bake.cjs'), D = H.D, LOOK = H.LOOK;
let fails = 0; const report = (name, ok, msg) => { console.log((ok ? 'PASS ' : 'FAIL ') + name.padEnd(9) + ' ' + msg); if (!ok) fails++; };
const built = B.build(), { ctx, V, K, out, pictures, drawn } = built, KEYS = K.list();
const lum = (r, g, b) => 0.2126 * r + 0.7152 * g + 0.0722 * b, hex = (c) => [1, 3, 5].map((i) => parseInt(c.slice(i, i + 2), 16));
const FLOOR = '#7e593b';                                   // the barroom floor's commonest board tone (Interior_stPetersTavern.png, measured)
const DARK_PROPS = { cloth: '#c2bea9', jug: '#7a4e2e', mug_stoneware: '#977e5d' };   // tavernProps.js: the mid tone of tp_cloth, tp_jug, tp_stone

// files
{ const off = []; for (const [rel, buf] of out) { const at = path.join(H.ROOT, rel); if (!fs.existsSync(at) || !fs.readFileSync(at).equals(buf)) off.push(rel); }
  report('files', !off.length, off.length ? off.length + ' off: ' + off.slice(0, 4).join(', ') + ' (run bake.cjs)' : out.size + ' files are what the bake makes'); }
// dots, lone, keylines, alpha
{ let dots = 0, lone = 0, key = 0, alpha = 0, ring = 0, ringAt = ''; const bad = [];
  for (const [rel, im] of pictures) { const d = LOOK.dots(im, im.letters), l = LOOK.lonePixels(im, im.letters); dots += d; lone += l; if (d || l) bad.push(im.key + ' ' + d + '/' + l);
    for (let i = 0; i < im.w * im.h; i++) { const a = im.rgba[i * 4 + 3]; if (a !== 0 && a !== 255) alpha++; if (!a) continue;
      const c = (im.rgba[i * 4] << 16) | (im.rgba[i * 4 + 1] << 8) | im.rgba[i * 4 + 2]; if (c === 0x1a1c22 || c === 0x101d21) key++; }
    // a ring: the share of a frame's silhouette pixels much darker than the pixel one step inside
    const p = drawn[im.key]; for (let k = 0; k < 8; k++) { let edge = 0, dark = 0; const x0 = k * p.cellW;
      for (let y = 0; y < p.cellH; y++) for (let x = 0; x < p.cellW; x++) { const i = (y * im.w + x0 + x) * 4; if (!im.rgba[i + 3]) continue;
        const nb = [[1, 0], [-1, 0], [0, 1], [0, -1]]; let out2 = null; for (const [dx, dy] of nb) { const X = x + dx, Y = y + dy; if (X < 0 || Y < 0 || X >= p.cellW || Y >= p.cellH || !im.rgba[(Y * im.w + x0 + X) * 4 + 3]) out2 = [dx, dy]; }
        if (!out2) continue; const X = x - out2[0], Y = y - out2[1]; if (X < 0 || Y < 0 || X >= p.cellW || Y >= p.cellH) continue; const j = (Y * im.w + x0 + X) * 4; if (!im.rgba[j + 3]) continue;
        edge++; if (lum(im.rgba[i], im.rgba[i + 1], im.rgba[i + 2]) < 0.6 * lum(im.rgba[j], im.rgba[j + 1], im.rgba[j + 2])) dark++; }
      if (edge > 20 && dark / edge > ring) { ring = dark / edge; ringAt = im.key + ' frame ' + k; } } }
  report('dots', dots === 0, dots ? bad.join('; ') : 'none in ' + pictures.size + ' sheets (letters aside)');
  report('lone', lone === 0, lone ? bad.join('; ') : 'none in ' + pictures.size + ' sheets (letters aside)');
  report('keylines', key === 0 && ring < 0.5, `${key} pixels in #1a1c22 / #101d21; worst share of a silhouette much darker than the pixel inside it: ${(100 * ring).toFixed(0)}% (${ringAt}; a keyline would be ~100%)`);
  report('alpha', alpha === 0, alpha + ' half-clear pixels'); }
// scale and view
{ const offS = [], offV = []; let worstS = 0, worstV = 0;
  for (const key of KEYS) { const p = drawn[key], P = p.P, f = p.frames[4]; let a = p.cellW, b = -1, c = p.cellH, d = -1;
    for (let y = 0; y < p.cellH; y++) for (let x = 0; x < p.cellW; x++) if (p.day[(y * p.W + 4 * p.cellW + x) * 4 + 3]) { if (x < a) a = x; if (x > b) b = x; if (y < c) c = y; if (y > d) d = y; }
    const w = b - a + 1, h = d - c + 1, wantW = (P.foot[1] - P.foot[0]) * 32, dS = Math.abs(w - wantW); if (dS > worstS) worstS = dS; if (dS > 2) offS.push(`${key} ${w} px for ${wantW.toFixed(1)}`);
    if (P.mount === 'ground' && key !== 'kitchenRange') { const wantH = ((P.foot[3] - P.foot[2]) * D.SE + P.h * D.CE) * 32, dV = Math.abs(h - wantH); if (dV > worstV) worstV = dV; if (dV > 2) offV.push(`${key} ${h} px for ${wantH.toFixed(1)}`); } }
  report('scale', !offS.length, offS.join('; ') || `every piece is its metres x 32 px wide at dir 4 (worst ${worstS.toFixed(1)} px off)`);
  report('view', !offV.length, offV.join('; ') || `every floor piece is its depth x sin 40 + height x cos 40 tall at dir 4 (worst ${worstV.toFixed(1)} px off; the range aside, whose pipe stands back from its front)`); }
// sizes
{ const sz = (k) => { const P = K.PIECES[k]; return [+(P.foot[1] - P.foot[0]).toFixed(3), +(P.foot[3] - P.foot[2]).toFixed(3), P.h]; }, eq = (a, b) => JSON.stringify(a) === JSON.stringify(b);
  const ok = eq(sz('stage'), [5.3, 2, 0.3]) && eq(sz('stageSmall'), [3.6, 2, 0.3]) && sz('kitchenRange')[0] === 1.2 && sz('storesShelf')[0] === 1.5 && sz('prepCounter')[0] === 1.2;
  report('sizes', ok, `stage ${sz('stage').join(' x ')}, small ${sz('stageSmall').join(' x ')}, range ${sz('kitchenRange')[0]}, shelf ${sz('storesShelf')[0]}, counter ${sz('prepCounter')[0]} m`); }
// letters: the board's dir-4 frame against its chalk image
{ const p = drawn.musicBoard, img = K.musicImage(), r = D.renderRaw(V, 'musicBoard', 4, 'day'); LOOK.flatten(r); const mask = LOOK.letterMask(r);
  let x0 = r.w, y0 = r.h; for (let i = 0; i < r.w * r.h; i++) if (mask[i]) { x0 = Math.min(x0, i % r.w); y0 = Math.min(y0, (i / r.w) | 0); }
  const col = new Map(); let off = 0;
  img.forEach((row, j) => [...row].forEach((ch, i) => { const a = ((y0 + j) * r.w + x0 + i) * 4, c = (r.rgba[a] << 16) | (r.rgba[a + 1] << 8) | r.rgba[a + 2]; if (!mask[(y0 + j) * r.w + x0 + i]) { off++; return; } if (!col.has(ch)) col.set(ch, c); else if (col.get(ch) !== c) off++; }));
  const distinct = new Set(col.values()).size === col.size;
  report('letters', off === 0 && distinct, `the ${K.MUSIC.wPx} x ${K.MUSIC.hPx} px chalk image is on the board pixel for pixel at dir 4 (${off} off; ${col.size} colours${distinct ? '' : ', two of them the same'})`); }
// raised: the stage top against the room's floor
{ const tone = (key, tagPart) => { const r = D.renderRaw(V, key, 4, 'day'); LOOK.flatten(r); const m = new Map(), gb = r.fr.gb, mdl = r.fr.mdl;
    for (let i = 0; i < r.w * r.h; i++) { const f = gb.fid[i]; if (f < 0 || !r.rgba[i * 4 + 3]) continue; if ((mdl.TAGS[mdl.faces[f].ti] || '').indexOf(tagPart) < 0) continue; const c = '#' + [0, 1, 2].map((j) => r.rgba[i * 4 + j].toString(16).padStart(2, '0')).join(''); m.set(c, (m.get(c) || 0) + 1); }
    return [...m].sort((a, b) => b[1] - a[1])[0][0]; };
  const top = tone('stage', '.board'), riser = tone('stage', '.riser'), L = (c) => lum(...hex(c));
  report('raised', L(top) > L(FLOOR) && L(riser) < L(FLOOR), `stage boards ${top} (luminance ${L(top).toFixed(0)}), the barroom floor ${FLOOR} (${L(FLOOR).toFixed(0)}), the riser ${riser} (${L(riser).toFixed(0)})`); }
// pale: the kitchen's loose pieces against the hand props named as too dark
{ const mean = (key, mode) => { const r = D.renderRaw(V, key, 4, mode); LOOK.flatten(r); let s = 0, n = 0; for (let i = 0; i < r.w * r.h; i++) if (r.rgba[i * 4 + 3]) { s += lum(r.rgba[i * 4], r.rgba[i * 4 + 1], r.rgba[i * 4 + 2]); n++; } return s / n; };
  const ref = Object.fromEntries(Object.entries(DARK_PROPS).map(([k, c]) => [k, lum(...hex(c))])), rows = ['cookPot', 'kettle'].map((k) => [k, mean(k, 'day'), mean(k, 'night')]);
  const ok = rows.every(([, d]) => d > ref.jug && d > ref.mug_stoneware);
  report('pale', ok, rows.map(([k, d, n]) => `${k} day ${d.toFixed(0)} night ${n.toFixed(0)}`).join(', ') + '; hand props\' mid tones: ' + Object.entries(ref).map(([k, v]) => `${k} ${v.toFixed(0)}`).join(', ') + ' (luminance 0 to 255)'); }
// contract
{ const ids = KEYS.map((k) => K.PIECES[k].id), bad = ids.filter((id) => !/^prop\.tavern_[a-z]+(_[a-z]+)*$/.test(id)), dup = ids.filter((id, i) => ids.indexOf(id) !== i);
  const theirs = new Set(ctx.TavernFurniture.list().map((k) => ctx.TavernFurniture.PIECES[k].id)), clash = ids.filter((id) => theirs.has(id));
  report('contract', !bad.length && !dup.length && !clash.length, `${ids.length} ids, prop.tavern_<snake>; malformed ${bad.length}, repeated ${dup.length}, already the furniture kit's ${clash.length}`); }
console.log(fails ? fails + ' check(s) FAILED' : 'all checks pass'); process.exit(fails ? 1 : 0);
