'use strict';
/* Re-bakes the appliance rig's (appliance-kit/applianceIsoRig.js) committed sheets in place, pictures only:
   Art/Resources/Appliances/Appliance_<piece>.png, rows = the piece's states, columns = the eight facings (cell k renders
   dir (8 - k) % 8, the rig being counter-clockwise), every cell cropped at the union of the opaque bounds of every row
   and facing plus 2 px, as ApplianceSheetBaker, ChestFreezerBaker and OuthouseBaker do. The rows and their options are
   the C# tables (ApplianceSheets.All + ApplianceSheetBaker.OptsFor, ChestFreezerSheet.OptsFor, OuthouseSheet.OptsFor),
   transcribed below. Sizes, pivots and every .meta stay as they are; a bake whose size or coverage (alpha) moves is
   refused (the flat ring keeps the keyline's coverage, so the union crop does not move either).

     node tools/flat-tones/bake-appliance-pictures.cjs     write the sheets whose pixels changed
     --check                                               write nothing; exit 1 if any sheet differs
     --no-flat                                             render {flat:false} (the pre-ruling picture)
     --preview=<dir>                                       write the changed sheets to <dir>, not in place
     --against=<dir>                                       compare with the sheets in <dir>, write nothing
     --only=<piece,piece>                                  only these pieces */
const fs = require('fs'), path = require('path'), vm = require('vm');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const RIG = 'docs/art/rigs/appliance-kit/applianceIsoRig.js', DIR = 'Assets/_Project/Art/Resources/Appliances';
const LOOP = 3;   // ApplianceLayout.LoopFrames

// ApplianceSheets.All: rows and the named state rows (-1 = none)
const L = (rig, rows, o) => Object.assign({ rig, rows, fillLow: -1, fillMid: -1, full: -1, pourLow: -1, pourMid: -1, frothFirst: -1,
  nearFull: -1, nearFrothFirst: -1, runFirst: -1, nearRunFirst: -1, flushFirst: -1, doorFirst: -1 }, o || {});
const LAYOUTS = [
  L('bath', 13, { fillLow: 1, fillMid: 2, full: 3, pourLow: 4, pourMid: 5, frothFirst: 6, nearFull: 9, nearFrothFirst: 10 }),
  L('toilet', 4, { flushFirst: 1 }),
  L('basin', 7, { fillMid: 1, full: 2, pourMid: 3, frothFirst: 4 }),
  L('shower', 7, { runFirst: 1, nearRunFirst: 4 }),
  L('wharfShower', 4, { runFirst: 1 }),
  L('cookStove', 1), L('prepCounter', 1), L('microwave', 1),
  L('fridge', 4, { doorFirst: 1 }),
  L('kitchenSink', 7, { fillMid: 1, full: 2, pourMid: 3, frothFirst: 4 }),
];
const inLoop = (row, first) => first >= 0 && row >= first && row < first + LOOP;
function optsFor(l, row) {   // ApplianceSheetBaker.OptsFor
  let fill = 0, pour = false, near = false, froth = 0, run = 0, flush = 0, door = 0;
  if (row === l.fillLow) fill = 0.33;
  if (row === l.fillMid) fill = l.fillLow >= 0 ? 0.66 : 0.5;
  if (row === l.full || row === l.nearFull) fill = 1;
  if (row === l.pourLow) { fill = 0.33; pour = true; }
  if (row === l.pourMid) { fill = l.pourLow >= 0 ? 0.66 : 0.5; pour = true; }
  if (inLoop(row, l.frothFirst)) { fill = 1; froth = row - l.frothFirst + 1; }
  if (inLoop(row, l.nearFrothFirst)) { fill = 1; froth = row - l.nearFrothFirst + 1; near = true; }
  if (row === l.nearFull) near = true;
  if (inLoop(row, l.runFirst)) run = row - l.runFirst + 1;
  if (inLoop(row, l.nearRunFirst)) { run = row - l.nearRunFirst + 1; near = true; }
  if (inLoop(row, l.flushFirst)) flush = row - l.flushFirst + 1;
  if (inLoop(row, l.doorFirst)) door = row - l.doorFirst + 1;
  const p = [];
  if (fill > 0) p.push('fill:' + fill); if (pour) p.push('pour:true'); if (froth > 0) p.push('froth:' + froth);
  if (run > 0) p.push('run:' + run); if (flush > 0) p.push('flush:' + flush); if (door > 0) p.push('door:' + door);
  if (near) p.push("split:'near'");
  return '{' + p.join(',') + '}';
}
const FREEZER = ['{}', '{lid:0.18}', '{lid:0.55}', '{lid:1}', '{lid:1,heap:1}', '{lid:1,heap:2}', "{lid:1,split:'near'}"];   // ChestFreezerSheet.OptsFor
const OUTHOUSE = ['{}', '{leaf:0.35}', '{leaf:1}'];                                                                          // OuthouseSheet.OptsFor
const SHEETS = LAYOUTS.map(l => ({ piece: l.rig, rows: Array.from({ length: l.rows }, (_, r) => optsFor(l, r)) }))
  .concat([{ piece: 'chestFreezer', rows: FREEZER }, { piece: 'chestFreezerLarge', rows: FREEZER }, { piece: 'outhouse', rows: OUTHOUSE }]);

function host() {
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  vm.runInContext(fs.readFileSync(path.join(ROOT, RIG), 'utf8'), ctx, { filename: RIG });
  return ctx;
}
function bake(ctx, s) {
  const W = vm.runInContext('ApplianceIso.W', ctx), H = vm.runInContext('ApplianceIso.H', ctx), cells = [];
  for (const o of s.rows) {
    const opts = NOFLAT ? `Object.assign(${o},{flat:false})` : o;
    for (let k = 0; k < 8; k++) cells.push(vm.runInContext(`ApplianceIso.render('${s.piece}',${(8 - k) % 8},${opts})`, ctx));
  }
  let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (const c of cells) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (c[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  x0 = Math.max(0, x0 - 2); y0 = Math.max(0, y0 - 2); x1 = Math.min(W - 1, x1 + 2); y1 = Math.min(H - 1, y1 + 2);
  const cw = x1 - x0 + 1, ch = y1 - y0 + 1, sw = 8 * cw, sh = s.rows.length * ch, rgba = new Uint8ClampedArray(sw * sh * 4);
  cells.forEach((c, n) => { const r = (n / 8) | 0, k = n % 8;
    for (let y = 0; y < ch; y++) rgba.set(c.subarray(((y0 + y) * W + x0) * 4, ((y0 + y) * W + x0 + cw) * 4), ((r * ch + y) * sw + k * cw) * 4); });
  return { w: sw, h: sh, rgba };
}
function main() {
  const ctx = host();
  let n = 0, differ = 0, refused = 0, wrote = 0;
  for (const s of SHEETS) {
    if (ONLY && !ONLY.includes(s.piece)) continue; n++;
    const name = `Appliance_${s.piece}.png`, file = path.join(ROOT, DIR, name);
    const old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, name) : file)), now = bake(ctx, s);
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${name}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < old.w * old.h; i++) {
      const o = i * 4; if (old.rgba[o + 3] !== now.rgba[o + 3]) alpha++;
      if (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2] || old.rgba[o + 3] !== now.rgba[o + 3]) px++;
    }
    if (alpha) { console.log(`REFUSED ${name}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${name}: ${px} px`);
    if (!px) continue; differ++;
    if (PREVIEW) { fs.writeFileSync(path.join(PREVIEW, name), PNG.encode(now.w, now.h, now.rgba)); continue; }
    if (CHECK || AGAINST) continue;
    fs.writeFileSync(file, PNG.encode(now.w, now.h, now.rgba)); wrote++;
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused${CHECK || AGAINST ? '' : `, ${wrote} written`}${NOFLAT ? ' (flat:false)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
