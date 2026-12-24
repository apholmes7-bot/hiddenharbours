#!/usr/bin/env node
/* Shore plant kit 6: the bake. Node 18+, built-in modules only.
     node bake.cjs                 rewrites this folder's own lists: catalog.json, and loose/ (the four floating sheets and
                                   DriftWeed.json with their float point, snag tips and trailing tip)
     node bake.cjs <folder>        writes every page into <folder>: <key>_0_<unlit|normal|light|detail>.png for the 17 plants
                                   and the pieces, LooseWeed_0_*.png, and bake-hashes.json. Names as in ../plants/bake.cjs
     node bake.cjs <folder> KnottedWrack SugarKelp      only those plants and their pieces */
'use strict';
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto'), { png } = require('./checks/lib.cjs');
for (const f of ['shorePlantRig6.js', 'bakeShore.js']) vm.runInThisContext(fs.readFileSync(path.join(__dirname, f), 'utf8'), { filename: f });
const R = globalThis.ShorePlantRig6, B = globalThis.ShoreBake6, sha = (b) => crypto.createHash('sha256').update(b).digest('hex'), rigSha256 = sha(fs.readFileSync(path.join(__dirname, 'shorePlantRig6.js')));

/* one line a cell, so a change can be read */
function catalogText(cat) {
  const cat2 = Object.assign({ schema: cat.schema, ppu: cat.ppu, rig: cat.rig, rigSha256 }, cat), list = (a) => '[\n' + a.map(x => '   ' + JSON.stringify(x)).join(',\n') + '\n  ]';
  const entry = (e) => ' {' + Object.keys(e).map(k => (k === 'cells' ? '\n  ' : '') + JSON.stringify(k) + ': ' + (k === 'cells' ? list(e[k]) + '\n ' : JSON.stringify(e[k]))).join(', ') + '}';
  return '{\n' + Object.keys(cat2).map(k => JSON.stringify(k) + ': ' + (k === 'species' || k === 'pieces' ? '[\n' + cat2[k].map(entry).join(',\n') + '\n]' : k === 'loose' ? entry(cat2[k]).trim() : JSON.stringify(cat2[k]))).join(',\n') + '\n}\n';
}
/* the owner's four rulings on the floating weed, word for word from the file this one replaces. The game's tests look for them */
const RULED = {
  "TornMat.dragTail": "was _confirm: a mat has no clear trailing end; the longest protruding scrap tip was baked — confirm, or rule that runtime picks the down-drift snag instead. RULED: KEEP THE BAKED TIP (owner, 2026-07-23) — the longest-scrap tip stands as dragTail; no runtime down-drift picking.",
  "golden_rows": "was _confirm: brief reads sun-golden as the kelp signature set; the golden row is baked for all four species anyway (same structure, zero extra art) — rule which rows ship. RULED: ALL FOUR SPECIES SHIP THEIR GOLDEN ROWS (owner, 2026-07-23) — every species keeps the row; runtime may weight kelp toward golden.",
  "snag_radius": "was _confirm: snag points are exact frond-tip px; no catch radius is defined anywhere in the kit contracts — 0.1 m proposed as the engine default, confirm. RULED: 0.1 m IS THE ENGINE DEFAULT (owner, 2026-07-23) — recorded as the ruled default catch radius; it becomes tunable data in the runtime drift feature.",
  "stranded_set": "was _confirm: beach/stranded recolour deliberately excluded (existing Shore/Seaweed* rockweed tiers already dress the wrack line) — confirm. RULED: EXCLUSION CONFIRMED (owner, 2026-07-23) — the existing Shore/Seaweed* rockweed tiers own the wrack line; no stranded recolour set ships."
};
/* DriftWeed.json in the old kit's own form; what its reader takes is unchanged: sheet, cell sizes, sizeM, and the points */
function driftWeed() {
  const NOTE = { Bladderwrack: 'Forking straps with air bladders thrown out round a knot, the longer ones trailing', SugarKelp: 'One or two torn ruffled ribbons with a pale middle and a stub of stalk', Eelgrass: 'A few loose blades, combed one way', TornMat: 'Knotted wrack, bladderwrack, a kelp scrap and eelgrass torn up together' }, LATIN = { TornMat: 'mixed' };
  const ramp = (a) => ({ tones: a }), species = {}, sheets = {};
  for (const k of Object.keys(R.LOOSE.float)) {
    const S = B.floatSheet(k), own = R.WEED[R.LOOSE.float[k].ramp]; sheets[k] = png(S.w, S.h, S.rgba);
    species[k] = { name: k === 'TornMat' ? 'Torn Mat' : R.byKey[k].name, latin: LATIN[k] || R.byKey[k].latin, note: NOTE[k], sheet: k + '.png', cellW: S.cellW, cellH: S.cellH, cols: S.cols, rows: S.rows, ramps: { living: ramp(own), golden: ramp(R.GOLDEN), bleached: ramp(R.BLEACHED) },
      variants: S.variants.map(v => ({ cell: v.cell, params: { sizeM: v.sizeM }, buoy: v.buoy, snags: v.snags, dragTail: v.dragTail, provenance: 'measured from the drawn pixels: buoy = the ink pixel nearest the middle of the ink; snags = outer tips at least 60 degrees apart about it; dragTail = ' + (k === 'SugarKelp' ? 'the blade tip' : 'the farthest tip') })) };
  }
  const J = { kit: 'drift-weed', generated: 'shore plant rig 6', scale_px_per_m: R.PPU, y_foreshorten: Math.round(R.SE * 1000) / 1000, conventions: 'No outline, no dither, binary alpha, light from the upper left. Flat on the water, seen from the south at 40 degrees. The same straps, blades and tones as the growing plants of shorePlantRig6.js.', derivedFromRigSha256: rigSha256,
    frame: { px: 'cell-local, origin top-left, +x right, +y down-screen', m: 'metres on the water from the buoy: mx=(x-buoy.x)/32, my=(y-buoy.y)/(32*0.643) (+y toward the south)', pivot: 'buoy: the pixel to set on the water' }, ramp_rows: R.FLOAT_ROWS, ramp_row_note: 'The same drawing in three colours. Six tones a row, dark to light.', species };
  J._ruled = RULED;
  return { text: JSON.stringify(J, null, 1) + '\n', sheets };
}
module.exports = { catalogText, driftWeed };
if (require.main !== module) return;

const [out, ...only] = process.argv.slice(2), put = (f, b) => { fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, b); };
if (!out) {
  put(path.join(__dirname, 'catalog.json'), catalogText(B.catalog())); const D = driftWeed(); put(path.join(__dirname, 'loose/DriftWeed.json'), D.text); for (const k in D.sheets) put(path.join(__dirname, 'loose', k + '.png'), D.sheets[k]); console.log('catalog.json, loose/DriftWeed.json and four sheets');
} else {
  const cat = B.catalog(only.length ? only : null), sums = []; for (const e of cat.species.concat(cat.pieces, cat.loose ? [Object.assign({ key: 'LooseWeed' }, cat.loose)] : [])) { for (const ch of B.channels) { const px = B.page(e, ch), name = e.key + '_0_' + ch + '.png'; put(path.join(out, name), png(e.pages[0].w, e.pages[0].h, px)); sums.push({ file: name, rgbaSha256: sha(px) }); } R.clearCache(); }
  put(path.join(out, 'bake-hashes.json'), JSON.stringify(sums, null, 2) + '\n'); console.log(sums.length + ' pages');
}
