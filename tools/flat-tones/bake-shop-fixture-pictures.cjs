'use strict';
/* Re-bakes the shop interior rig's (village-return shop-building-kit/shopInteriorRig.js) committed fixture sheets in place,
   pictures only: every fixture of Buildings/Shops/Fixtures/shopFixtures.contract.json (ShopFixture_*.png). Only the
   interior rig is installed (as ShopFixtureSheetBaker does), cell i = renderItem(fixture, (8 - i) % 8, optionsJs).rgba
   cropped at the contract's crop into one row of facings. Rects, pivots, sizes, service-face points, footprints and every
   .meta stay as they are; a bake whose coverage (alpha) moves anywhere is refused (the flat ring keeps the keyline's
   coverage, so the union crop the editor baker would take does not move either).

     node tools/flat-tones/bake-shop-fixture-pictures.cjs   write the sheets whose pixels changed (+ pngBytes)
     --check                                                write nothing; exit 1 if any sheet differs
     --no-flat                                              render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                        write the changed sheets to <dir>, not in place
     --against=<dir>                                        compare with the sheets in <dir>, write nothing
     --only=<key,key>                                       only these fixtures */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const RIG = 'docs/art/rigs/village-return/shop-building-kit/shopInteriorRig.js';
const DIR = 'Assets/_Project/Art/Sprites/Buildings/Shops/Fixtures';

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  vm.runInContext(fs.readFileSync(path.join(ROOT, RIG), 'utf8'), ctx, { filename: RIG });
  return ctx;
}
function bake(ctx, g) {
  const sw = g.sheetW, sh = g.sheetH, rgba = new Uint8ClampedArray(sw * sh * 4);
  const opts = NOFLAT ? `Object.assign({},${g.optionsJs},{flat:false})` : g.optionsJs;
  const W = vm.runInContext('ShopInterior.W', ctx), H = vm.runInContext('ShopInterior.H', ctx);
  for (let cell = 0; cell < g.facings; cell++) {
    const img = vm.runInContext(`ShopInterior.renderItem('${g.fixture}',${(g.facings - cell) % g.facings * (8 / g.facings)},${opts})`, ctx);
    if (img.length !== W * H * 4) throw new Error(`${g.sheet}: renderItem returned ${img.length} bytes against ${W}x${H}`);
    const col = cell % g.columns, row = (cell / g.columns) | 0;
    for (let y = 0; y < g.cellH; y++) {
      const s = ((g.cropY + y) * W + g.cropX) * 4, d = ((row * g.cellH + y) * sw + col * g.cellW) * 4;
      rgba.set(img.subarray(s, s + g.cellW * 4), d);
    }
  }
  return { w: sw, h: sh, rgba };
}
function main() {
  const ctx = host(), cp = path.join(ROOT, DIR, 'shopFixtures.contract.json'), contract = JSON.parse(fs.readFileSync(cp, 'utf8'));
  if (vm.runInContext('ShopInterior.W', ctx) !== contract.nativeCellW || vm.runInContext('ShopInterior.H', ctx) !== contract.nativeCellH)
    throw new Error('the rig native buffer moved against the contract');
  let n = 0, differ = 0, refused = 0, wrote = 0, dirty = false;
  for (const b of contract.fixtures) {
    if (ONLY && !ONLY.includes(b.key)) continue; n++;
    const file = path.join(ROOT, DIR, b.sheet), old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, b.sheet) : file)), now = bake(ctx, b);
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${b.sheet}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < old.w * old.h; i++) {
      const o = i * 4;
      if (old.rgba[o + 3] !== now.rgba[o + 3]) alpha++;
      if (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2] || old.rgba[o + 3] !== now.rgba[o + 3]) px++;
    }
    if (alpha) { console.log(`REFUSED ${b.sheet}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${b.sheet}: ${px} px`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, b.sheet), PNG.encode(now.w, now.h, now.rgba)); continue; }
    if (CHECK || AGAINST) continue;
    const bytes = PNG.encode(now.w, now.h, now.rgba); fs.writeFileSync(file, bytes); wrote++;
    b.pngBytes = bytes.length; dirty = true;
  }
  if (dirty) {
    // only the fixtures' pngBytes numbers move
    const raw = fs.readFileSync(cp, 'utf8'); let i = 0;
    const next = raw.replace(/("pngBytes":\s*)\d+/g, (m, k) => k + contract.fixtures[i++].pngBytes);
    if (i !== contract.fixtures.length) throw new Error(`${cp}: pngBytes count does not match the fixtures`);
    fs.writeFileSync(cp, next);
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
