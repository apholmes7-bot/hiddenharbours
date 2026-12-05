'use strict';
/* Re-bakes the shop building rig's (shop-building-kit/shopBuildingRig.js) committed level sheets in place, pictures only:
   every `rig: "shopBuilding"` level of Buildings/Shops/shops.contract.json (ShopLevel_*.png). The rig chain the editor
   installs for "shopBuilding" (the shop interior rig, then the shopfront's chain, then the building rig), the contract's
   optionsJs, cell i = render((8 - i) % 8).rgba cropped at the contract's crop into the contract's grid, as ShopLevelBaker
   does. Rects, pivots, sizes, door anchors, the shells and every .meta stay as they are; a bake whose coverage (alpha)
   moves anywhere but on the old near-black keyline ring is refused.

     node tools/flat-tones/bake-shop-level-pictures.cjs      write the sheets whose pixels changed (+ pngBytes)
     --check                                                 write nothing; exit 1 if any sheet differs
     --no-flat                                               render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                         write the changed sheets to <dir>, not in place
     --against=<dir>                                         compare with the sheets in <dir>, write nothing
     --only=<key,key>                                        only these levels */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const CHAIN = ['docs/art/rigs/village-return/shop-building-kit/shopInteriorRig.js', 'docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js',
  'docs/art/rigs/interiorPropRig.js', 'docs/art/rigs/village-return/houses-kit/Art/coastalPass.js',
  'docs/art/rigs/village-return/shop-building-kit/shopfrontRig.js', 'docs/art/rigs/shop-building-kit/shopBuildingRig.js'];
const DIR = 'Assets/_Project/Art/Sprites/Buildings/Shops';
const KEY = [0x1a, 0x1c, 0x22];   // shopInteriorRig's KEY, the old near-black ring

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  return ctx;
}
function bake(ctx, g) {
  const sw = g.cols * g.cellW, sh = g.rows * g.cellH, rgba = new Uint8ClampedArray(sw * sh * 4);
  const opts = NOFLAT ? `Object.assign({},${g.optionsJs},{flat:false})` : g.optionsJs;
  for (let cell = 0; cell < g.facings; cell++) {
    const r = vm.runInContext(`ShopBuilding.render(${(8 - cell) % 8},${opts})`, ctx), W = r.W, img = r.rgba;
    if (W !== g.nativeCellW || r.H !== g.nativeCellH) throw new Error(`${g.sheet}: native ${W}x${r.H} against the contract's ${g.nativeCellW}x${g.nativeCellH}`);
    const col = cell % g.cols, row = (cell / g.cols) | 0;
    for (let y = 0; y < g.cellH; y++) {
      const s = ((g.cropY + y) * W + g.cropX) * 4, d = ((row * g.cellH + y) * sw + col * g.cellW) * 4;
      rgba.set(img.subarray(s, s + g.cellW * 4), d);
    }
  }
  return { w: sw, h: sh, rgba };
}
function main() {
  const ctx = host(), cp = path.join(ROOT, DIR, 'shops.contract.json'), contract = JSON.parse(fs.readFileSync(cp, 'utf8'));
  const keyHex = '#' + KEY.map(v => v.toString(16).padStart(2, '0')).join('');
  if (vm.runInContext('ShopInterior._i.KEY||null', ctx) && vm.runInContext('ShopInterior._i.KEY', ctx).toLowerCase() !== keyHex)
    throw new Error('shopInteriorRig KEY moved; update KEY here');
  let n = 0, differ = 0, refused = 0, wrote = 0, dirty = false;
  for (const b of contract.levels || []) {
    if (b.rig !== 'shopBuilding' || (ONLY && !ONLY.includes(b.key))) continue; n++;
    const file = path.join(ROOT, DIR, b.sheet), old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, b.sheet) : file)), now = bake(ctx, b);
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${b.sheet}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0, ring = 0;
    for (let i = 0; i < old.w * old.h; i++) {
      const o = i * 4;
      if (old.rgba[o + 3] !== now.rgba[o + 3]) {
        // the only coverage allowed to move: an old keyline pixel the flat ring drops (none expected; the ring keeps it)
        if (now.rgba[o + 3] === 0 && old.rgba[o] === KEY[0] && old.rgba[o + 1] === KEY[1] && old.rgba[o + 2] === KEY[2]) ring++; else alpha++;
      }
      if (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2] || old.rgba[o + 3] !== now.rgba[o + 3]) px++;
    }
    if (alpha) { console.log(`REFUSED ${b.sheet}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${b.sheet}: ${px} px${ring ? `, ${ring} keyline px dropped` : ''}`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, b.sheet), PNG.encode(now.w, now.h, now.rgba)); continue; }
    if (CHECK || AGAINST) continue;
    const bytes = PNG.encode(now.w, now.h, now.rgba); fs.writeFileSync(file, bytes); wrote++;
    b.pngBytes = bytes.length; dirty = true;
  }
  if (dirty) {
    // only the levels' pngBytes numbers move (shells come first in the file, untouched, then the levels)
    const raw = fs.readFileSync(cp, 'utf8'), all = contract.shells.concat(contract.levels || []); let i = 0;
    const next = raw.replace(/("pngBytes":\s*)\d+/g, (m, k) => { const b = all[i++]; return k + b.pngBytes; });
    if (i !== all.length) throw new Error(`${cp}: pngBytes count does not match the shells and levels`);
    fs.writeFileSync(cp, next);
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
