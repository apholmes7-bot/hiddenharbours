'use strict';
/* Re-bakes the shipyard rig's (shipyard-iso-kit/shipyardIsoRig.js) committed sheets in place, pictures only: every key of
   Shipyard/Iso/shipyardIsoRig.contract.json (5 sites + 20 parts). The rig alone (it has no prerequisites), the options
   WharfIsoSheetBaker composes ({pxPerM} where the contract records one), cell i = render(key, (8 - i) % 8) inset at its
   pivot-aligned offset into the contract's cell and packed into the contract's grid. Cells, pivots, sizes, grids and
   every .meta stay as they are; a bake whose buffer union or coverage (alpha) moves is refused.

     node tools/flat-tones/bake-shipyard-pictures.cjs        write the sheets whose pixels changed
     --check                                                 write nothing; exit 1 if any sheet differs
     --no-flat                                               render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                         write the changed sheets to <dir>, not in place
     --against=<dir>                                         compare with the sheets in <dir>, write nothing
     --only=<key,key>                                        only these keys */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const RIG = 'docs/art/rigs/shipyard-iso-kit/shipyardIsoRig.js';
const DIR = 'Assets/_Project/Art/Sprites/Shipyard/Iso';

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  vm.runInContext(fs.readFileSync(path.join(ROOT, RIG), 'utf8'), ctx, { filename: RIG });
  return ctx;
}
function bake(ctx, c, facings) {
  const parts = []; if (c.pxPerM > 0) parts.push(`pxPerM:${c.pxPerM}`); if (NOFLAT) parts.push('flat:false');
  const opts = '{' + parts.join(',') + '}', rungs = Math.max(1, c.rungs | 0), cells = [];
  for (let cell = 0; cell < facings * rungs; cell++) {
    const o = rungs > 1 ? opts.replace(/^\{/, `{rung:${(cell / facings) | 0}${parts.length ? ',' : ''}`) : opts;
    cells.push(vm.runInContext(`ShipyardIso.render(${JSON.stringify(c.key)},${(8 - cell % facings) % 8},${o})`, ctx));
  }
  // the cell rule (WharfIsoSheetBaker.MeasureCell): pivot-aligned union of the returned buffers, floor/ceil
  let L = Infinity, R = -Infinity, T = Infinity, B = -Infinity;
  for (const f of cells) { L = Math.min(L, -f.px); R = Math.max(R, f.w - 1 - f.px); T = Math.min(T, -f.py); B = Math.max(B, f.h - 1 - f.py); }
  const cw = Math.ceil(R) - Math.floor(L) + 1, ch = Math.ceil(B) - Math.floor(T) + 1, pX = -Math.floor(L), pY = -Math.floor(T);
  if (cw !== c.cellW || ch !== c.cellH || pX !== c.pivotX || pY !== c.pivotY)
    return { refused: `cell ${cw}x${ch} pivot (${pX},${pY}) against the contract's ${c.cellW}x${c.cellH} (${c.pivotX},${c.pivotY})` };
  const cols = c.sheet.cols, sw = cols * cw, sh = c.sheet.rows * ch, rgba = new Uint8ClampedArray(sw * sh * 4);
  cells.forEach((f, cell) => {
    const offX = Math.round(pX - f.px), offY = Math.round(pY - f.py), col = cell % cols, row = (cell / cols) | 0;
    for (let y = 0; y < f.h; y++) {
      const s = y * f.w * 4, d = ((row * ch + offY + y) * sw + col * cw + offX) * 4;
      rgba.set(f.data.subarray(s, s + f.w * 4), d);
    }
  });
  return { w: sw, h: sh, rgba };
}
function main() {
  const ctx = host(), contract = JSON.parse(fs.readFileSync(path.join(ROOT, DIR, 'shipyardIsoRig.contract.json'), 'utf8'));
  let n = 0, differ = 0, refused = 0, wrote = 0;
  for (const c of contract.cells) {
    if (ONLY && !ONLY.includes(c.key)) continue; n++;
    const sheet = c.key + '.png', file = path.join(ROOT, DIR, sheet), now = bake(ctx, c, contract.facings);
    if (now.refused) { console.log(`REFUSED ${sheet}: ${now.refused}`); refused++; continue; }
    const old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, sheet) : file));
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${sheet}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < old.w * old.h; i++) {
      const o = i * 4; if (old.rgba[o + 3] !== now.rgba[o + 3]) alpha++;
      if (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2] || old.rgba[o + 3] !== now.rgba[o + 3]) px++;
    }
    if (alpha) { console.log(`REFUSED ${sheet}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${sheet}: ${px} px`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, sheet), PNG.encode(now.w, now.h, now.rgba)); continue; }
    if (CHECK || AGAINST) continue;
    fs.writeFileSync(file, PNG.encode(now.w, now.h, now.rgba)); wrote++;
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
