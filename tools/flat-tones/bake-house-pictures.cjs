'use strict';
/* Re-bakes the house rig's committed ALBEDO sheets (the eight St Peters houses in Buildings/Village/Buildings.json and
   Ginny's cottage) in place, pictures only: the same rig chain the editor installs (interiorProp, coastalPass,
   buildingLifecycle, house), the same options, cell i = render((8 - i) % 8) cropped at the contract's crop into the
   contract's grid. Rects, pivots, sizes, anchors, the light channels and every .meta stay as they are; a bake whose
   coverage (alpha) moves is refused, because then the picture would no longer fit its contract.

     node tools/flat-tones/bake-house-pictures.cjs            write the sheets whose pixels changed (+ pngBytes)
     node tools/flat-tones/bake-house-pictures.cjs --check    write nothing; exit 1 if any sheet differs
     --no-flat                                                render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                          write the changed sheets to <dir>, not in place
     --light-off                                              the coastal light pass without its flat cleanup (FLAT_LIGHT.on false)
     --against=<dir>                                          compare with the sheets in <dir>, write nothing

   With --check --no-flat every committed pre-ruling sheet must come back byte for byte. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = (process.argv.find(a => a.startsWith('--preview=')) || '').slice(10) || null;   // write the changed sheets there instead
const AGAINST = (process.argv.find(a => a.startsWith('--against=')) || '').slice(10) || null, LIGHTOFF = process.argv.includes('--light-off');
const CHAIN = ['docs/art/rigs/interiorPropRig.js', 'docs/art/rigs/village-return/houses-kit/Art/coastalPass.js',
  'docs/art/rigs/building-lifecycle-kit/buildingLifecycleRig.js', 'docs/art/rigs/village-return/houses-kit/Art/houseIsoRig.js'];
const VILLAGE = 'Assets/_Project/Art/Sprites/Buildings/Village', GINNY = 'Assets/_Project/Art/Sprites/Buildings/Ginny';

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  if (LIGHTOFF) ctx.CoastalPass.light.FLAT_LIGHT.on = false;
  return ctx;
}
// Ginny's build as GinnyCottageShellBake.Build() makes it: the sage cottage's dials, resized, the old front, her artboard.
function ginnyOptions(sageJs) {
  return `Object.assign(${sageJs},{size:0.5,winDensity:0.4,upperWindows:false,body:'yellow',shutters:'green',weather:0.45,` +
    `doorPaint:'red',windowBoxes:true,wallBench:true,stovepipe:true,roofPatches:5,roofLadder:true})`;
}
function jobs() {
  const contract = JSON.parse(fs.readFileSync(path.join(ROOT, VILLAGE, 'Buildings.json'), 'utf8'));
  const out = contract.buildings.filter(b => b.rig === 'house').map(b => ({ key: b.key, dir: VILLAGE, sheet: b.sheet, optionsJs: b.optionsJs, g: b, entry: b }));
  const sage = contract.buildings.find(b => b.key === 'sageCottage');
  const gj = JSON.parse(fs.readFileSync(path.join(ROOT, GINNY, 'Village_ginnyCottage.json'), 'utf8'));
  out.push({ key: 'ginnyCottage', dir: GINNY, sheet: gj.sheet, optionsJs: ginnyOptions(sage.optionsJs), g: gj, entry: null });
  return { contract, list: out };
}
function bake(ctx, job) {
  const g = job.g, W = ctx.HouseIso.W, sw = g.cols * g.cellW, sh = g.rows * g.cellH, rgba = new Uint8ClampedArray(sw * sh * 4);
  const opts = NOFLAT ? `Object.assign(${job.optionsJs},{flat:false})` : job.optionsJs;
  for (let cell = 0; cell < g.facings; cell++) {
    const img = vm.runInContext(`HouseIso.render(${(8 - cell) % 8},${opts})`, ctx), col = cell % g.cols, row = (cell / g.cols) | 0;
    for (let y = 0; y < g.cellH; y++) {
      const s = ((g.cropY + y) * W + g.cropX) * 4, d = ((row * g.cellH + y) * sw + col * g.cellW) * 4;
      rgba.set(img.subarray(s, s + g.cellW * 4), d);
    }
  }
  return { w: sw, h: sh, rgba };
}
function main() {
  const ctx = host(), { contract, list } = jobs();
  let differ = 0, refused = 0, wrote = 0, contractDirty = false;
  for (const job of list) {
    const file = path.join(ROOT, job.dir, job.sheet), old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, job.sheet) : file)), now = bake(ctx, job);
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${job.sheet}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < old.w * old.h; i++) {
      const o = i * 4; if (old.rgba[o + 3] !== now.rgba[o + 3]) alpha++;
      if (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2] || old.rgba[o + 3] !== now.rgba[o + 3]) px++;
    }
    if (alpha) { console.log(`REFUSED ${job.sheet}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${job.sheet}: ${px} px`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, job.sheet), PNG.encode(now.w, now.h, now.rgba)); continue; }
    if (CHECK || AGAINST) continue;
    const bytes = PNG.encode(now.w, now.h, now.rgba); fs.writeFileSync(file, bytes); wrote++;
    if (job.entry) { job.entry.pngBytes = bytes.length; contractDirty = true; }
  }
  if (contractDirty) {
    // only the pngBytes numbers move; the rest of the file is rewritten exactly as it reads (4-space JSON, CRLF kept if present)
    const p = path.join(ROOT, VILLAGE, 'Buildings.json'), raw = fs.readFileSync(p, 'utf8');
    let i = 0; const next = raw.replace(/("pngBytes":\s*)\d+/g, (m, k) => { const b = contract.buildings[i++]; return k + b.pngBytes; });
    if (i !== contract.buildings.length) throw new Error('Buildings.json: pngBytes count does not match the buildings');
    fs.writeFileSync(p, next);
  }
  console.log(`${list.length} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}${LIGHTOFF ? ' (light flat off)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
