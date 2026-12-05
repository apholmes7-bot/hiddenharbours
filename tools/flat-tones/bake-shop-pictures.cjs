'use strict';
/* Re-bakes the shopfront rig's (village-return/shop-building-kit) committed shell sheets in place, pictures only: every
   `rig: "shopfront"` shell of Buildings/Shops/shops.contract.json (Shopfront_*.png). The rig chain the editor installs
   for "shopfront" (buildingLifecycle, the shop interior rig that owns the 0.5 m cell snap, interiorProp, coastalPass,
   the shopfront), the contract's optionsJs, cell i = render((8 - i) % 8) cropped at the contract's crop into the
   contract's grid. Rects, pivots, sizes, anchors, the levels, the per-shell .json files and every .meta stay as they
   are; a bake whose coverage (alpha) moves is refused.

     node tools/flat-tones/bake-shop-pictures.cjs            write the sheets whose pixels changed (+ pngBytes)
     --check                                                 write nothing; exit 1 if any sheet differs
     --no-flat                                               render {flatTex:false} (the pre-ruling picture)
     --light-off                                             the coastal light pass without its flat cleanup
     --preview=<dir>                                         write the changed sheets to <dir>, not in place
     --against=<dir>                                         compare with the sheets in <dir>, write nothing
     --only=<key,key>                                        only these shells */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat'), LIGHTOFF = process.argv.includes('--light-off');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const CHAIN = ['docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js', 'docs/art/rigs/village-return/shop-building-kit/shopInteriorRig.js',
  'docs/art/rigs/interiorPropRig.js', 'docs/art/rigs/village-return/houses-kit/Art/coastalPass.js',
  'docs/art/rigs/village-return/shop-building-kit/shopfrontRig.js'];
const DIR = 'Assets/_Project/Art/Sprites/Buildings/Shops';

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  if (LIGHTOFF) ctx.CoastalPass.light.FLAT_LIGHT.on = false;
  return ctx;
}
function bake(ctx, g) {
  const W = ctx.Shopfront.W, sw = g.cols * g.cellW, sh = g.rows * g.cellH, rgba = new Uint8ClampedArray(sw * sh * 4);
  const opts = NOFLAT ? `Object.assign({},${g.optionsJs},{flatTex:false})` : g.optionsJs;
  for (let cell = 0; cell < g.facings; cell++) {
    const img = vm.runInContext(`Shopfront.render(${(8 - cell) % 8},${opts})`, ctx), col = cell % g.cols, row = (cell / g.cols) | 0;
    for (let y = 0; y < g.cellH; y++) {
      const s = ((g.cropY + y) * W + g.cropX) * 4, d = ((row * g.cellH + y) * sw + col * g.cellW) * 4;
      rgba.set(img.subarray(s, s + g.cellW * 4), d);
    }
  }
  return { w: sw, h: sh, rgba };
}
function main() {
  const ctx = host(), cp = path.join(ROOT, DIR, 'shops.contract.json'), contract = JSON.parse(fs.readFileSync(cp, 'utf8'));
  let n = 0, differ = 0, refused = 0, wrote = 0, dirty = false;
  for (const b of contract.shells) {
    if (b.rig !== 'shopfront' || (ONLY && !ONLY.includes(b.key))) continue; n++;
    const file = path.join(ROOT, DIR, b.sheet), old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, b.sheet) : file)), now = bake(ctx, b);
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${b.sheet}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < old.w * old.h; i++) {
      const o = i * 4; if (old.rgba[o + 3] !== now.rgba[o + 3]) alpha++;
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
    // only the shells' pngBytes numbers move (shells come first in the file, then the levels, untouched)
    const raw = fs.readFileSync(cp, 'utf8'), all = contract.shells.concat(contract.levels || []); let i = 0;
    const next = raw.replace(/("pngBytes":\s*)\d+/g, (m, k) => { const b = all[i++]; return k + b.pngBytes; });
    if (i !== all.length) throw new Error(`${cp}: pngBytes count does not match the shells and levels`);
    fs.writeFileSync(cp, next);
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flatTex:false)' : ''}${LIGHTOFF ? ' (light flat off)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
