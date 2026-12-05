'use strict';
/* Re-bakes the pass-2 fish rig's (catch-pass-2-kit/Art/fishIsoRig2.js, plus the coast species kit) committed Fish_*.png
   sheets in place, pictures only: every species x rung x state that Fishing/Iso/FishIsoAnchors.json records, rows = the
   eight facings (row d = dir d, the rig is clockwise), columns = frames, each cell render(d, {species, anim|rest, frame,
   scale}) at the rung's recorded scale, as CatchPass2Baker.BakeFish does. Sizes and every .meta stay as they are; a bake
   whose coverage (alpha) moves is refused.

     node tools/flat-tones/bake-fish-pictures.cjs            write the sheets whose pixels changed
     --check                                                 write nothing; exit 1 if any sheet differs
     --no-flat                                               render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                         write the changed sheets to <dir>, not in place
     --against=<dir>                                         compare with the sheets in <dir>, write nothing
     --only=<species,species>                                only these species */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const CHAIN = ['docs/art/rigs/catch-pass-2-kit/Art/fishIsoRig2.js', 'docs/art/rigs/coast-species-kit/Art/coastSpeciesRig.js'];
const DIR = 'Assets/_Project/Art/Fishing/Iso';

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  return ctx;
}
function main() {
  const ctx = host(), A = JSON.parse(fs.readFileSync(path.join(ROOT, DIR, 'FishIsoAnchors.json'), 'utf8'));
  const W = vm.runInContext('FishIso2.W', ctx), H = vm.runInContext('FishIso2.H', ctx), dirs = A.dirs;
  const rests = new Set(vm.runInContext('FishIso2.RESTS.slice()', ctx));
  const order = vm.runInContext('FishIso2.AORDER.concat(FishIso2.RESTS)', ctx);
  // the rung's scale at full precision, as CatchPass2Baker.LadderFor derives it (the json keeps six decimals only):
  // a def's band lo..hi kg -> (kg / mass at unit scale)^(1/3), the middle rung their mean; otherwise SPECIES.range min/1/max
  function exactScale(sp, rung) {
    const m = /\s([0-9.]+)\.\.([0-9.]+) kg$/.exec(rung.bandSource || ''), S = `FishIso2.SPECIES[${JSON.stringify(sp)}]`;
    let lo, hi;
    if (m) { const k = vm.runInContext(`${S}.len*${S}.girth*${S}.girth*390*(${S}.massK||1)`, ctx);
      lo = Math.pow(Math.max(0, +m[1]) / k, 1 / 3); hi = Math.pow(Math.max(0, +m[2]) / k, 1 / 3); if (hi < lo) [lo, hi] = [hi, lo]; }
    else { lo = vm.runInContext(`${S}.range[0]`, ctx); hi = vm.runInContext(`${S}.range[1]`, ctx); }
    const s = [lo, m ? (lo + hi) * 0.5 : 1, hi][rung.index];
    if (Math.abs(s - rung.scale) > 5e-7) throw new Error(`${sp} rung ${rung.index}: derived ${s} against the recorded ${rung.scale}`);
    return s;
  }
  let n = 0, differ = 0, refused = 0, wrote = 0, missing = 0;
  for (const sp of Object.keys(A.species)) {
    if (ONLY && !ONLY.includes(sp)) continue;
    for (const r0 of A.species[sp].rungs) for (const st of order) {
      const rung = Object.assign({}, r0, { scale: exactScale(sp, r0) });
      const frames = vm.runInContext(`(FishIso2.ANIMS[${JSON.stringify(st)}]||{n:0}).n || (FishIso2.RPOSE[${JSON.stringify(st)}]||[]).length`, ctx);
      const sheet = `Fish_${sp}${rung.suffix}_${st}.png`, file = path.join(ROOT, DIR, sheet), src = AGAINST ? path.join(AGAINST, sheet) : file;
      if (!fs.existsSync(src)) { console.log(`MISSING ${sheet}`); missing++; continue; } n++;
      const sw = frames * W, sh = dirs * H, rgba = new Uint8ClampedArray(sw * sh * 4), key = rests.has(st) ? 'rest' : 'anim';
      for (let d = 0; d < dirs; d++) for (let f = 0; f < frames; f++) {
        const img = vm.runInContext(`FishIso2.render(${d},{species:${JSON.stringify(sp)},${key}:${JSON.stringify(st)},frame:${f},scale:${rung.scale}${NOFLAT ? ',flat:false' : ''}})`, ctx);
        for (let y = 0; y < H; y++) rgba.set(img.subarray(y * W * 4, (y + 1) * W * 4), ((d * H + y) * sw + f * W) * 4);
      }
      const old = PNG.decode(fs.readFileSync(src));
      if (old.w !== sw || old.h !== sh) { console.log(`REFUSED ${sheet}: ${sw}x${sh} against the committed ${old.w}x${old.h}`); refused++; continue; }
      let px = 0, alpha = 0;
      for (let i = 0; i < sw * sh; i++) {
        const o = i * 4; if (old.rgba[o + 3] !== rgba[o + 3]) alpha++;
        if (old.rgba[o] !== rgba[o] || old.rgba[o + 1] !== rgba[o + 1] || old.rgba[o + 2] !== rgba[o + 2] || old.rgba[o + 3] !== rgba[o + 3]) px++;
      }
      if (alpha) { console.log(`REFUSED ${sheet}: ${alpha} px of coverage moved`); refused++; continue; }
      if (px) console.log(`DIFFERS ${sheet}: ${px} px`);
      if (!px) continue; differ++;
      if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, sheet), PNG.encode(sw, sh, rgba)); continue; }
      if (CHECK || AGAINST) continue;
      fs.writeFileSync(file, PNG.encode(sw, sh, rgba)); wrote++;
    }
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused, ${missing} missing${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}`);
  if (refused || missing || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
