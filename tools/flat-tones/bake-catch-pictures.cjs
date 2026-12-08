'use strict';
/* Re-bakes the catch pass 2 crustacean and shellfish pictures in place, pictures only, as their bakes draw them:
     Fishing/Storage/Crust2_<kind>_<pose>.png, Crust2Held_<kind>.png   Crustacean2.render, 8 facings x the pose's frames
                                                                       (CatchPass2StorageBaker.BakeCrustaceans)
     Fishing/Storage/Shell2_<kind>.png, Shell2Hand_<kind>.png          Shellfish2.renderItem / renderHandful (BakeShellfish)
     Fishing/Storage/CatchItem2_<kind>.png                             CatchKit2.item through the canvas shim (BakeCatchItems)
     Fishing/Storage/Hod2_heap_<band>.png                              CatchKit2.heap placed in the hod's cell (BakeClamHod)
     Fishing/GreenCrabDeck.png, Icons/ShellIcon_{green_crab,northern_quahog,atlantic_surf_clam}.png
                                                                       the coast species kit (CoastSpeciesBaker), trimmed + 1 px
     Icons/ShellIcon_{lobster,rock_crab,soft_shell_clam,american_oyster,blue_mussel,sea_scallop}.png
                                                                       docs/art/rigs/owed-icons/bakeOwedIcons.js pictures()
   Sizes and every .meta stay as they are; a bake whose size changes is refused, and so is one whose coverage (alpha) moves,
   except on the sheets listed in COVERAGE_MAY_MOVE (the burrow's sand edge, which was itself a dither).

     node tools/flat-tones/bake-catch-pictures.cjs     write the pictures whose pixels changed
     --check                                           write nothing; exit 1 if any picture differs
     --no-flat                                         render with the crustacean and shellfish FLAT_TONES off (the pre-ruling picture)
     --preview=<dir>                                   write the changed pictures to <dir>, not in place
     --against=<dir>                                   compare with the pictures in <dir>, write nothing
     --only=<substring,substring>                      only pictures whose file name holds one of these */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const RIGS = 'docs/art/rigs';
const CHAIN = ['deck-loop-kit/Art/isoSolid.js', 'catch-pass-2-kit/Art/fishIsoRig2.js', 'catch-pass-2-kit/Art/shellfishRig2.js',
  'catch-pass-2-kit/Art/crustaceanRig2.js', '#shim', 'catch-pass-2-kit/Art/catchKit2.js', 'catch-pass-2-kit/Art/clamHodRig.js',
  'coast-species-kit/Art/coastSpeciesRig.js'];
const STORE = 'Assets/_Project/Art/Fishing/Storage', ICONS = 'Assets/_Project/Art/Fishing/Icons';
const COVERAGE_MAY_MOVE = new Set(['Crust2_crab_burrow.png']);
const ITEM_KINDS = ['lobster', 'crab', 'mussel', 'clam', 'scallop', 'oyster', 'periwinkle'];   // CatchPass2StorageBaker.BakedItemKinds
const COAST_SHELLS = [['northern_quahog', 'quahog'], ['atlantic_surf_clam', 'surfclam']];      // CoastSpeciesBaker.Shells

// CatchStorageBaker.CanvasShimJs, verbatim in effect: a canvas is a mailbox for the ImageData put into it
const SHIM = `(function (g) {
  if (typeof g.ImageData === 'undefined') g.ImageData = function ImageData(data, w, h) { this.data = data; this.width = w; this.height = h; };
  if (typeof g.document === 'undefined') g.document = { createElement: function (tag) {
    if (String(tag).toLowerCase() !== 'canvas') throw new Error('shim provides only <canvas>');
    var cv = { width: 0, height: 0, __img: null }; cv.getContext = function () { return { putImageData: function (img) { cv.__img = img; } }; }; return cv; } };
})(globalThis);`;

function setFlat(g, on) { for (const k of ['Crustacean2', 'Shellfish2']) if (g[k] && g[k].FLAT_TONES) g[k].FLAT_TONES.on = on; }
function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of CHAIN) {
    if (f === '#shim') { vm.runInContext(SHIM, ctx); continue; }
    vm.runInContext(fs.readFileSync(path.join(ROOT, RIGS, f), 'utf8'), ctx, { filename: f });
  }
  if (NOFLAT) setFlat(ctx, false);
  return ctx;
}
function trim1(im) {   // CoastSpeciesBaker.WriteRgba: the opaque bounds plus 1 px, clamped to the cell
  let x0 = im.w, y0 = im.h, x1 = -1, y1 = -1;
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  x0 = Math.max(0, x0 - 1); y0 = Math.max(0, y0 - 1); x1 = Math.min(im.w - 1, x1 + 1); y1 = Math.min(im.h - 1, y1 + 1);
  const w = x1 - x0 + 1, h = y1 - y0 + 1, out = new Uint8ClampedArray(w * h * 4);
  for (let y = 0; y < h; y++) out.set(im.rgba.subarray(((y0 + y) * im.w + x0) * 4, ((y0 + y) * im.w + x0 + w) * 4), y * w * 4);
  return { w, h, rgba: out };
}
function sheet(rows, frames, W, H, cell) {
  const sw = frames * W, sh = rows * H, rgba = new Uint8ClampedArray(sw * sh * 4);
  for (let d = 0; d < rows; d++) for (let f = 0; f < frames; f++) {
    const img = cell(d, f); if (img.length !== W * H * 4) throw new Error(`cell ${d},${f}: ${img.length} bytes for ${W}x${H}`);
    for (let y = 0; y < H; y++) rgba.set(img.subarray(y * W * 4, (y + 1) * W * 4), ((d * H + y) * sw + f * W) * 4);
  }
  return { w: sw, h: sh, rgba };
}
const same = (a, b) => a.length === b.length && a.every((v, i) => v === b[i]);

function* jobs(ctx) {
  const ev = (s) => vm.runInContext(s, ctx), J = JSON.stringify;
  // crustaceans: a pose is baked when it differs from walk somewhere (CatchPass2StorageBaker.PosesOwnedBy)
  const CW = ev('Crustacean2.W'), CH = ev('Crustacean2.H');
  for (const kind of ev('Crustacean2.KINDS.slice()')) for (const pose of ev('Object.keys(Crustacean2.POSES)')) {
    const n = ev(`Crustacean2.POSES[${J(pose)}].n`), r = (d, f, p) => ev(`Crustacean2.render(${J(kind)},{dir:${d},pose:${J(p)},frame:${f}})`);
    if (pose !== 'walk') { let differs = false; for (let d = 0; d < 8 && !differs; d++) for (let f = 0; f < n && !differs; f++) differs = !same(r(d, f, pose), r(d, f, 'walk')); if (!differs) continue; }
    yield [`${STORE}/${pose === 'held' ? `Crust2Held_${kind}` : `Crust2_${kind}_${pose}`}.png`, () => sheet(8, n, CW, CH, (d, f) => r(d, f, pose))];
  }
  const IW = ev('Shellfish2.IW'), IH = ev('Shellfish2.IH'), V = ev('Shellfish2.VARIANTS');
  for (const kind of ev('Shellfish2.KINDS.slice()')) {
    yield [`${STORE}/Shell2_${kind}.png`, () => sheet(1, V, IW, IH, (d, f) => ev(`Shellfish2.renderItem(${J(kind)},${f})`))];
    yield [`${STORE}/Shell2Hand_${kind}.png`, () => {   // the distinct handfuls of the first kind, as CountDistinctHandfuls counts them
      const k0 = ev('Shellfish2.KINDS[0]'), seen = [];
      for (let v = 0; v < 8; v++) { const px = ev(`Shellfish2.renderHandful(${J(k0)},${v})`); if (seen.some(s => same(s, px))) break; seen.push(px); }
      return sheet(1, seen.length, IW, IH, (d, f) => ev(`Shellfish2.renderHandful(${J(kind)},${f})`));
    }];
  }
  for (const kind of ITEM_KINDS) yield [`${STORE}/CatchItem2_${kind}.png`, () => {
    const it = `CatchKit2.item(${J(kind)},{variant:0})`;
    return sheet(1, 4, ev(`${it}.w`), ev(`${it}.h`), (d, f) => ev(`CatchKit2.item(${J(kind)},{variant:${f}}).canvas.__img.data`));
  }];
  const HW = ev('ClamHod.W'), HH = ev('ClamHod.H'), px = ev('ClamHod.pivot.x') | 0, py = ev('ClamHod.pivot.y') | 0;
  for (const band of ev('ClamHod.FILLS.slice()').filter(b => ev(`CatchKit2.FRAC[${J(b)}]||0`) > 0))
    yield [`${STORE}/Hod2_heap_${band}.png`, () => sheet(8, 1, HW, HH, (d) => {
      ev(`globalThis.__hodHeap = CatchKit2.heap('clam', ClamHod.opening(${d}), ClamHod.depthPx(), ${J(band)});`);
      const hx = ev('__hodHeap.x') | 0, hy = ev('__hodHeap.y') | 0, hw = ev('__hodHeap.w') | 0, hh = ev('__hodHeap.h') | 0, src = ev('__hodHeap.canvas.__img.data');
      const cell = new Uint8ClampedArray(HW * HH * 4), x0 = px + hx, y0 = py + hy;
      for (let y = 0; y < hh; y++) for (let x = 0; x < hw; x++) for (let k = 0; k < 4; k++) cell[((y0 + y) * HW + x0 + x) * 4 + k] = src[(y * hw + x) * 4 + k];
      return cell;
    })];
  const obj = (e) => { const o = ev(e); return { w: o.W, h: o.H, rgba: o.rgba }; };
  yield ['Assets/_Project/Art/Fishing/GreenCrabDeck.png', () => obj('CoastSpecies.crabDeckSheet()')];
  yield [`${ICONS}/ShellIcon_green_crab.png`, () => trim1(obj('CoastSpecies.greenCrabIcon()'))];
  for (const [leaf, key] of COAST_SHELLS) yield [`${ICONS}/ShellIcon_${leaf}.png`, () => trim1(obj(`CoastSpecies.shellIcon(${J(key)})`))];
  // the owed icons: bakeOwedIcons.js draws them in its own global (it evaluates the rigs there)
  const owed = require(path.join(ROOT, RIGS, 'owed-icons/bakeOwedIcons.js'));
  if (NOFLAT) setFlat(globalThis, false);
  for (const p of owed.pictures()) if (/ShellIcon_/.test(p.file)) yield [p.file, () => p];
}

function main() {
  const ctx = host();
  let n = 0, differ = 0, refused = 0, wrote = 0, missing = 0;
  for (const [rel, make] of jobs(ctx)) {
    const name = path.basename(rel);
    if (ONLY && !ONLY.some(s => name.includes(s))) continue;
    const file = path.join(ROOT, rel), src = AGAINST ? path.join(AGAINST, name) : file;
    if (!fs.existsSync(src)) { console.log(`MISSING ${name}`); missing++; continue; }
    n++; const now = make(), old = PNG.decode(fs.readFileSync(src));
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${name}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < now.w * now.h; i++) {
      const o = i * 4; if (old.rgba[o + 3] !== now.rgba[o + 3]) alpha++;
      if (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2] || old.rgba[o + 3] !== now.rgba[o + 3]) px++;
    }
    if (alpha && !COVERAGE_MAY_MOVE.has(name)) { console.log(`REFUSED ${name}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${name}: ${px} px${alpha ? ` (${alpha} px of coverage)` : ''}`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, name), PNG.encode(now.w, now.h, now.rgba)); continue; }
    if (CHECK || AGAINST) continue;
    fs.writeFileSync(file, PNG.encode(now.w, now.h, now.rgba)); wrote++;
  }
  console.log(`${n} pictures: ${differ} differ, ${refused} refused, ${missing} missing${CHECK || AGAINST ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat off)' : ''}`);
  if (refused || missing || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
