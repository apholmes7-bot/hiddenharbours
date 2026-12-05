'use strict';
/* Re-bakes the icon-scale fish cells in docs/art/rigs/coast-species-kit/icon-cells (FishIconCell_*.png) and re-cuts the
   fish icons made from them (Fishing/Icons/FishIcon_*.png) in place, pictures only:
     smelt, tomcod, cunner         CoastSpecies.iconCell(key), as CoastSpeciesBaker does (fishIsoRig2.js + coastSpeciesRig.js)
     herring, mackerel, flounder   FishIso2.render(2, {species, rest:'deck', frame:0, scale}) at the ICON_SCALE that
                                   docs/art/rigs/owed-icons/bakeOwedIcons.js records, as that bake does
   The icon is the cell trimmed to its opaque bounds, as FishIconBuilder.TrimmedIcon cuts it. Cell sizes, icon sizes and
   every .meta stay as they are; a bake whose coverage (alpha) moves is refused.

     node tools/flat-tones/bake-coast-icon-pictures.cjs     write the cells and icons whose pixels changed
     --check                                                write nothing; exit 1 if any picture differs
     --no-flat                                              render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                        write the changed pictures to <dir>, not in place
     --against=<dir>                                        compare with the pictures in <dir>, write nothing
     --only=<species,species>                               only these species */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const CHAIN = ['docs/art/rigs/catch-pass-2-kit/Art/fishIsoRig2.js', 'docs/art/rigs/coast-species-kit/Art/coastSpeciesRig.js'];
const CELLS = 'docs/art/rigs/coast-species-kit/icon-cells', ICONS = 'Assets/_Project/Art/Fishing/Icons';
const OWED = 'docs/art/rigs/owed-icons/bakeOwedIcons.js';

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  return ctx;
}
function owedScales() {
  const m = /const ICON_SCALE = (\{[^}]*\});/.exec(fs.readFileSync(path.join(ROOT, OWED), 'utf8'));
  if (!m) throw new Error(`${OWED}: ICON_SCALE not found`);
  return vm.runInNewContext(`(${m[1]})`);
}
function trim(im) {
  let x0 = im.w, y0 = im.h, x1 = -1, y1 = -1;
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  const w = x1 - x0 + 1, h = y1 - y0 + 1, out = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) out.set(im.rgba.subarray(((y0 + y) * im.w + x0) * 4, ((y0 + y) * im.w + x0 + w) * 4), y * w * 4);
  return { w, h, rgba: out };
}
// compare as the icon test does: alpha everywhere, colour where opaque (a transparent pixel's colour is not the picture)
function diff(old, now) {
  let px = 0, alpha = 0;
  for (let i = 0; i < old.w * old.h; i++) {
    const o = i * 4; if (old.rgba[o + 3] !== now.rgba[o + 3]) { alpha++; px++; continue; }
    if (now.rgba[o + 3] && (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2])) px++;
  }
  return { px, alpha };
}
function main() {
  const ctx = host(), owed = owedScales(), coast = vm.runInContext('CoastSpecies.ORDER.slice()', ctx);
  const W = vm.runInContext('FishIso2.W', ctx), H = vm.runInContext('FishIso2.H', ctx), fl = NOFLAT ? ',flat:false' : '';
  const jobs = coast.map(sp => [sp, `CoastSpecies.iconCell(${JSON.stringify(sp)}${NOFLAT ? ',{flat:false}' : ''})`])
    .concat(Object.keys(owed).map(sp => [sp, `FishIso2.render(2,{species:${JSON.stringify(sp)},rest:'deck',frame:0,scale:${owed[sp]}${fl}})`]));
  let n = 0, differ = 0, refused = 0, wrote = 0;
  for (const [sp, expr] of jobs) {
    if (ONLY && !ONLY.includes(sp)) continue;
    const cell = { w: W, h: H, rgba: vm.runInContext(expr, ctx) };
    for (const [rel, now] of [[`${CELLS}/FishIconCell_${sp}.png`, cell], [`${ICONS}/FishIcon_${sp}.png`, trim(cell)]]) {
      n++; const file = path.join(ROOT, rel), name = path.basename(rel);
      const old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, name) : file));
      if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${name}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
      const d = diff(old, now);
      if (d.alpha) { console.log(`REFUSED ${name}: ${d.alpha} px of coverage moved`); refused++; continue; }
      console.log(`${d.px ? 'DIFFERS' : 'same   '} ${name}: ${d.px} px`);
      if (!d.px) continue; differ++;
      if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, name), PNG.encode(now.w, now.h, now.rgba)); continue; }
      if (CHECK || AGAINST) continue;
      fs.writeFileSync(file, PNG.encode(now.w, now.h, now.rgba)); wrote++;
    }
  }
  console.log(`${n} pictures: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
