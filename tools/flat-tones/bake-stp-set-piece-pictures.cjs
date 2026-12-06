'use strict';
/* Re-bakes the St Peters set piece sheets (Sprites/StPeters/SetPieces/SetPiece_*.png) in place, pictures only: the kit's
   own load order (lib/weatherSky.js, lib/coastalPass.js, stPetersSetPieces.js), the today file's bake sky, lamp and
   options, and the contract's frames (rig dir, heading, variant, crop) into the contract's grid, exactly as
   StPetersSetPieceBaker does. Rects, pivots, sizes, the contract and every .meta stay as they are; a bake whose
   coverage (alpha) or native cell moves is refused.

     node tools/flat-tones/bake-stp-set-piece-pictures.cjs           write the sheets whose pixels changed
     --check                                                         write nothing; exit 1 if any sheet differs
     --no-flat                                                       render {flat:false} (the pre-ruling picture)
     --light-off                                                     the coastal light pass without its flat cleanup
     --preview=<dir>                                                 write the changed sheets to <dir>, not in place
     --against=<dir>                                                 compare with the sheets in <dir>, write nothing */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat'), LIGHTOFF = process.argv.includes('--light-off');
const PREVIEW = arg('--preview'), AGAINST = arg('--against');
const KIT = 'docs/art/rigs/st-peters-set-pieces-kit', DIR = 'Assets/_Project/Art/Sprites/StPeters/SetPieces';

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of ['lib/weatherSky.js', 'lib/coastalPass.js', 'stPetersSetPieces.js'])
    vm.runInContext(fs.readFileSync(path.join(ROOT, KIT, f), 'utf8'), ctx, { filename: f });
  if (LIGHTOFF) ctx.CoastalPass.light.FLAT_LIGHT.on = false;
  vm.runInContext('globalThis.__t = ' + fs.readFileSync(path.join(ROOT, DIR, 'stPetersSetPieces.today.json'), 'utf8') + ';' +
    'globalThis.__sky = WeatherSky.at(__t.bake.sky);', ctx);
  return ctx;
}
function main() {
  const ctx = host(), contract = JSON.parse(fs.readFileSync(path.join(ROOT, DIR, 'stPetersSetPieces.contract.json'), 'utf8'));
  ctx.__noflat = NOFLAT;
  vm.runInContext(`globalThis.__r = function (key, dir, step, variant) {
    var P = __t.pieces.find(function (p) { return p.key === key; }), V = variant >= 0 ? P.variants[variant] : P, e = {};
    if (step >= 0) e[P.gameplay.animated.input] = step * 360 / P.gameplay.animated.steps;
    var o = Object.assign({ sky: __sky, lit: __t.bake.lit, outline: __t.bake.outline }, V.options, e);
    if (__noflat) o.flat = false;
    return StPetersSetPieces.render(P.key, dir, o); };`, ctx);
  let differ = 0, refused = 0, wrote = 0;
  for (const p of contract.pieces) {
    const file = path.join(ROOT, DIR, p.sheet + '.png'), old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, p.sheet + '.png') : file));
    const rgba = new Uint8ClampedArray(p.sheetW * p.sheetH * 4); let bad = null;
    for (const f of p.frames) {
      const variant = f.heading >= 0 ? -1 : ((f.cell / contract.facings) | 0) - 1;
      const r = ctx.__r(p.key, f.rigDir, f.heading, variant);
      if (r.w !== f.nativeW || r.h !== f.nativeH || r.px !== f.nativePivotX || r.py !== f.nativePivotY) { bad = `cell ${f.cell}: native ${r.w}x${r.h}`; break; }
      const col = f.cell % p.cols, row = (f.cell / p.cols) | 0;
      for (let y = 0; y < p.cellH; y++) for (let x = 0; x < p.cellW; x++) {
        const sx = f.cropX + x, sy = f.cropY + y; if (sx < 0 || sy < 0 || sx >= r.w || sy >= r.h) continue;
        const s = (sy * r.w + sx) * 4, d = ((row * p.cellH + y) * p.sheetW + col * p.cellW + x) * 4;
        rgba[d] = r.rgba[s]; rgba[d + 1] = r.rgba[s + 1]; rgba[d + 2] = r.rgba[s + 2]; rgba[d + 3] = r.rgba[s + 3];
      }
    }
    if (bad) { console.log(`REFUSED ${p.sheet}: ${bad}`); refused++; continue; }
    if (old.w !== p.sheetW || old.h !== p.sheetH) { console.log(`REFUSED ${p.sheet}: the committed sheet is ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < old.w * old.h; i++) { const o = i * 4; if (old.rgba[o + 3] !== rgba[o + 3]) alpha++;
      if (old.rgba[o] !== rgba[o] || old.rgba[o + 1] !== rgba[o + 1] || old.rgba[o + 2] !== rgba[o + 2] || old.rgba[o + 3] !== rgba[o + 3]) px++; }
    if (alpha) { console.log(`REFUSED ${p.sheet}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${p.sheet}: ${px} px`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, p.sheet + '.png'), PNG.encode(p.sheetW, p.sheetH, rgba)); continue; }
    if (CHECK || AGAINST) continue;
    fs.writeFileSync(file, PNG.encode(p.sheetW, p.sheetH, rgba)); wrote++;
  }
  console.log(`${contract.pieces.length} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}${LIGHTOFF ? ' (light flat off)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
