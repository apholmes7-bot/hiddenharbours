'use strict';
/* Re-bakes the yard props' committed sheets (Sprites/Yard/Yard_*.png) in place, pictures only, from their own recipe
   files the way YardSheetBaker does: the recipe's prerequisites then its rig, render(name, dir, opts) with the recipe's
   opts, each facing of the grid cropped at the recipe's pack crop into its cell. Rects, pivots, sizes and every .meta
   stay as they are; a bake whose native size or coverage (alpha) moves is refused. When a sheet is written, the
   recipe's sheetSha256 follows it; when the rig source changes, every recipe's rig sha256 follows it (LF hash).

     node tools/flat-tones/bake-yard-pictures.cjs            write the sheets whose pixels changed (+ recipe stamps)
     --check                                                 write nothing; exit 1 if any sheet differs
     --no-flat                                               render {flat:false} (the pre-ruling picture)
     --light-off                                             the coastal light pass without its flat cleanup
     --preview=<dir>                                         write the changed sheets to <dir>, not in place
     --against=<dir>                                         compare with the sheets in <dir>, write nothing
     --only=<name,name>                                      only these sheets (Yard_<name>) */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const PNG = require('./png.cjs');
const ROOT = path.resolve(__dirname, '..', '..');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const CHECK = process.argv.includes('--check'), NOFLAT = process.argv.includes('--no-flat'), LIGHTOFF = process.argv.includes('--light-off');
const PREVIEW = arg('--preview'), AGAINST = arg('--against'), ONLY = arg('--only') ? arg('--only').split(',') : null;
const DIR = 'Assets/_Project/Art/Sprites/Yard';
const lfSha = (f) => crypto.createHash('sha256').update(Buffer.from(fs.readFileSync(path.join(ROOT, f), 'latin1').replace(/\r\n/g, '\n'), 'latin1')).digest('hex');

const hosts = new Map();
function host(rig) {
  const key = [...rig.prerequisites.map(p => p.source), rig.source].join('|');
  if (hosts.has(key)) return hosts.get(key);
  const ctx = { console }; ctx.globalThis = ctx; vm.createContext(ctx);
  for (const f of [...rig.prerequisites.map(p => p.source), rig.source]) vm.runInContext(fs.readFileSync(path.join(ROOT, f), 'utf8'), ctx, { filename: f });
  if (LIGHTOFF) ctx.CoastalPass.light.FLAT_LIGHT.on = false;
  hosts.set(key, ctx); return ctx;
}
function bake(r) {
  const ctx = host(r.rig), P = r.pack, g = r.grid, sw = P.sheetW, sh = P.sheetH, rgba = new Uint8ClampedArray(sw * sh * 4);
  const opts = Object.assign({}, r.call.opts); if (NOFLAT) opts.flat = false;
  ctx.__o = opts;
  const dirs = g.axes.find(a => a.bind === 'dir').values;
  for (let cell = 0; cell < dirs.length; cell++) {
    const args = r.call.args.map(a => a === '$dir' ? String(dirs[cell]) : a === '$opts' ? '__o' : JSON.stringify(a)).join(',');
    const img = vm.runInContext(`${r.rig.global}.${r.call.fn}(${args})`, ctx);
    if (img.length !== P.nativeW * P.nativeH * 4) return { bad: `cell ${cell}: native ${img.length / 4} px against ${P.nativeW}x${P.nativeH}` };
    const col = cell % g.columns, row = (cell / g.columns) | 0;
    for (let y = 0; y < P.cellH; y++) for (let x = 0; x < P.cellW; x++) {
      const sx = P.cropX + x, sy = P.cropY + y; if (sx < 0 || sy < 0 || sx >= P.nativeW || sy >= P.nativeH) continue;
      const s = (sy * P.nativeW + sx) * 4, d = ((row * P.cellH + y) * sw + col * P.cellW + x) * 4;
      rgba[d] = img[s]; rgba[d + 1] = img[s + 1]; rgba[d + 2] = img[s + 2]; rgba[d + 3] = img[s + 3];
    }
  }
  return { w: sw, h: sh, rgba };
}
function main() {
  const recipes = fs.readdirSync(path.join(ROOT, DIR)).filter(f => /^Yard_.*\.recipe\.json$/.test(f)).sort();
  let n = 0, differ = 0, refused = 0, wrote = 0, restamped = 0;
  for (const rf of recipes) {
    const rp = path.join(ROOT, DIR, rf), raw = fs.readFileSync(rp, 'utf8'), r = JSON.parse(raw), name = r.sheet.replace(/^Yard_|\.png$/g, '');
    if (ONLY && !ONLY.includes(name)) continue; n++;
    const file = path.join(ROOT, DIR, r.sheet), old = PNG.decode(fs.readFileSync(AGAINST ? path.join(AGAINST, r.sheet) : file)), now = bake(r);
    let next = raw;
    if (now.bad) { console.log(`REFUSED ${r.sheet}: ${now.bad}`); refused++; continue; }
    if (old.w !== now.w || old.h !== now.h) { console.log(`REFUSED ${r.sheet}: ${now.w}x${now.h} against the committed ${old.w}x${old.h}`); refused++; continue; }
    let px = 0, alpha = 0;
    for (let i = 0; i < old.w * old.h; i++) { const o = i * 4; if (old.rgba[o + 3] !== now.rgba[o + 3]) alpha++;
      if (old.rgba[o] !== now.rgba[o] || old.rgba[o + 1] !== now.rgba[o + 1] || old.rgba[o + 2] !== now.rgba[o + 2] || old.rgba[o + 3] !== now.rgba[o + 3]) px++; }
    if (alpha) { console.log(`REFUSED ${r.sheet}: ${alpha} px of coverage moved`); refused++; continue; }
    console.log(`${px ? 'DIFFERS' : 'same   '} ${r.sheet}: ${px} px`);
    if (px) differ++;
    if (PREVIEW) { if (px) fs.writeFileSync(path.join(PREVIEW, r.sheet), PNG.encode(now.w, now.h, now.rgba)); continue; }
    if (CHECK || AGAINST) continue;
    if (px) { const bytes = PNG.encode(now.w, now.h, now.rgba); fs.writeFileSync(file, bytes); wrote++;
      next = next.replace(r.sheetSha256, crypto.createHash('sha256').update(bytes).digest('hex')); }
    // the rig stamps follow the sources (only the hash strings change; the rest of the file is kept as it reads)
    for (const s of [r.rig, ...r.rig.prerequisites]) { const h = lfSha(s.source); if (h !== s.sha256) next = next.split(s.sha256).join(h); }
    if (next !== raw) { fs.writeFileSync(rp, next); restamped++; }
  }
  console.log(`${n} sheets: ${differ} differ, ${refused} refused${CHECK ? '' : `, ${wrote} written, ${restamped} recipes restamped`}${NOFLAT ? ' (flat:false)' : ''}${LIGHTOFF ? ' (light flat off)' : ''}`);
  if (refused || ((CHECK || AGAINST) && differ)) process.exit(1);
}
main();
