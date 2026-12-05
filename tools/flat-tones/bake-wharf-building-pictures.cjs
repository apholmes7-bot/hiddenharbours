'use strict';
/* Re-bakes the wharf building rig's (wharf-building-kit-v2) committed ALBEDO sheets in place, pictures only: every
   `rig: "wharfBuilding2"` entry of Buildings/Village/Buildings.json (the St Peters wharf buildings and Ginny's
   outbuildings) and Buildings/NineMileCreek/Buildings.json (the Nine Mile Creek wharf sheds). Same rig chain the
   editor installs (interiorProp, coastalPass, buildingLifecycle, the geometry, the rig), the same options, cell
   i = render((8 - i) % 8) cropped at the contract's crop into the contract's grid. Rects, pivots, sizes, anchors, the
   light channels and every .meta stay as they are; a bake whose coverage (alpha) moves is refused.

     node tools/flat-tones/bake-wharf-building-pictures.cjs            write the sheets whose pixels changed (+ pngBytes)
     --check                                                           write nothing; exit 1 if any sheet differs
     --no-flat                                                         render {flat:false} (the pre-ruling picture)
     --light-off                                                       the coastal light pass without its flat cleanup
     --preview=<dir>                                                   write the changed sheets to <dir>, not in place
     --against=<dir>                                                   compare with the sheets in <dir>, write nothing
     --only=<key,key>                                                  only these contract keys */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat'), LIGHTOFF = process.argv.includes('--light-off');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const CHAIN = ['docs/art/rigs/interiorPropRig.js', 'docs/art/rigs/village-return/houses-kit/Art/coastalPass.js',
  'docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js', 'docs/art/rigs/wharf-building-kit-v2/wharfBuildingRig2.geo.js',
  'docs/art/rigs/wharf-building-kit-v2/wharfBuildingRig2.js'];
const CONTRACTS = ['Assets/_Project/Art/Sprites/Buildings/Village', 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'];

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  if (LIGHTOFF) ctx.CoastalPass.light.FLAT_LIGHT.on = false;
  return ctx;
}
function bake(ctx, g) {
  const W = ctx.WharfBuilding2.W, sw = g.cols * g.cellW, sh = g.rows * g.cellH, rgba = new Uint8ClampedArray(sw * sh * 4);
  const opts = NOFLAT ? `Object.assign({},${g.optionsJs},{flat:false})` : g.optionsJs;
  for (let cell = 0; cell < g.facings; cell++) {
    const img = vm.runInContext(`WharfBuilding2.render(${(8 - cell) % 8},${opts})`, ctx), col = cell % g.cols, row = (cell / g.cols) | 0;
    for (let y = 0; y < g.cellH; y++) {
      const s = ((g.cropY + y) * W + g.cropX) * 4, d = ((row * g.cellH + y) * sw + col * g.cellW) * 4;
      rgba.set(img.subarray(s, s + g.cellW * 4), d);
    }
  }
  return { w: sw, h: sh, rgba };
}
function main() {
  const ctx = host();
  let n = 0, differ = 0, refused = 0, wrote = 0;
  for (const dir of CONTRACTS) {
    const cp = path.join(ROOT, dir, 'Buildings.json'), contract = JSON.parse(fs.readFileSync(cp, 'utf8'));
    let dirty = false;
    for (const b of contract.buildings) {
      if (b.rig !== 'wharfBuilding2' || (ONLY && !ONLY.includes(b.key))) continue; n++;
      const file = path.join(ROOT, dir, b.sheet), old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, b.sheet) : file)), now = bake(ctx, b);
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
      // only the pngBytes numbers move; the rest of the file is rewritten exactly as it reads
      const raw = fs.readFileSync(cp, 'utf8'); let i = 0;
      const next = raw.replace(/("pngBytes":\s*)\d+/g, (m, k) => { const b = contract.buildings[i++]; return k + b.pngBytes; });
      if (i !== contract.buildings.length) throw new Error(`${cp}: pngBytes count does not match the buildings`);
      fs.writeFileSync(cp, next);
    }
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}${LIGHTOFF ? ' (light flat off)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
