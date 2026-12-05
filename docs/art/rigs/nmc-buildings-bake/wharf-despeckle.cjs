'use strict';
/* wharf-despeckle.cjs: the Nine Mile Creek wharf buildings without speckle (owner ruling of 12-05). Node 18+, built-ins only.
     node docs/art/rigs/nmc-buildings-bake/wharf-despeckle.cjs           re-bake the eleven sheets in place
     node docs/art/rigs/nmc-buildings-bake/wharf-despeckle.cjs --check   report only, write nothing
   The eleven sheets of Buildings/NineMileCreek/Buildings.json (NmcWharfBuildingBakeMenu's) come from the wharf rig
   (wharf-building-kit-v2). Its face textures and weathering cells are drawn per pixel, so the lit faces carry specks and
   one-pixel teeth along thin edges. This writes each sheet again with the fish plant kit's pixel pass on every facing:
   NmcFishPlant.despeckle, the same pass the plant's own sprites carry, so the wharf and the plant read alike.

   It does not trust the committed pixels. For each facing it re-renders the rig exactly as the editor's BuildingRigBaker
   does (the rig catalog's load order: coastalPass, buildingLifecycle, the geometry, the rig; cell i at the measured
   counter-clockwise dir; the recorded crop) and refuses unless that render equals the committed cell, or equals it after
   the pass (a sheet already re-baked). Then it writes the pass's output into the cell. The pass only repaints the colour of
   pixels inside the silhouette, so the union crop, cell size, pivot, sprite rects and .meta files cannot change; it checks
   that alpha is untouched. Buildings.json's pngBytes is the one number that moves.

   The rig is not edited. The lasting fix belongs in the rig's render (an editor re-bake from the wharf menu brings the
   speckle back), but the rig's files are pinned by a manifest whose own hash a C# intake test holds, and this change
   carries no C#. Until that pin moves, re-run this after any editor re-bake of the wharf buildings. */
const fs = require('fs'), path = require('path'), vm = require('vm'), zlib = require('zlib');
const B = require('./bake.cjs');
const RIGS = path.resolve(__dirname, '..'), ROOT = path.resolve(RIGS, '../../..');
const DIR = path.join(ROOT, 'Assets/_Project/Art/Sprites/Buildings/NineMileCreek'), CONTRACT = path.join(DIR, 'Buildings.json');
const WHARF = ['village-return/houses-kit/Art/coastalPass.js', 'building-lifecycle-kit/buildingLifecycleRig.js',
  'wharf-building-kit-v2/wharfBuildingRig2.geo.js', 'wharf-building-kit-v2/wharfBuildingRig2.js'];

function wharfCtx() { const c = vm.createContext({ console }); for (const f of WHARF) vm.runInContext(fs.readFileSync(path.join(RIGS, f), 'utf8'), c, { filename: path.basename(f) }); return c; }
function readPng(file) { const b = fs.readFileSync(file); let p = 8, w = 0, h = 0, ct = 0; const idat = [];
  while (p < b.length) { const n = b.readUInt32BE(p), t = b.toString('latin1', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + n);
    if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); ct = d[9]; if (d[8] !== 8 || d[12]) throw new Error(file + ': 8-bit, non-interlaced only'); } if (t === 'IDAT') idat.push(d); p += 12 + n; }
  const bpp = ct === 6 ? 4 : ct === 2 ? 3 : 0; if (!bpp) throw new Error(file + ': RGB or RGBA only');
  const raw = zlib.inflateSync(Buffer.concat(idat)), st = w * bpp, out = new Uint8ClampedArray(w * h * 4), prev = Buffer.alloc(st), cur = Buffer.alloc(st);
  for (let y = 0; y < h; y++) { const f = raw[y * (st + 1)]; raw.copy(cur, 0, y * (st + 1) + 1, (y + 1) * (st + 1));
    for (let x = 0; x < st; x++) { const a = x >= bpp ? cur[x - bpp] : 0, u = prev[x], c = x >= bpp ? prev[x - bpp] : 0; let v = cur[x];
      if (f === 1) v += a; else if (f === 2) v += u; else if (f === 3) v += (a + u) >> 1;
      else if (f === 4) { const q = a + u - c, pa = Math.abs(q - a), pb = Math.abs(q - u), pc = Math.abs(q - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? u : c; }
      cur[x] = v & 255; }
    for (let x = 0; x < w; x++) { const o = (y * w + x) * 4; out[o] = cur[x * bpp]; out[o + 1] = cur[x * bpp + 1]; out[o + 2] = cur[x * bpp + 2]; out[o + 3] = bpp === 4 ? cur[x * bpp + 3] : 255; }
    cur.copy(prev); }
  return { w, h, d: out }; }
// RigBaker.DirForCell: counter-clockwise cell k depicts dir (8 - k) mod 8
const dirFor = (cell, facings, conv) => { const k = ((cell % facings) + facings) % facings; return (conv === 'CounterClockwise' ? (facings - k) % facings : k) * (8 / facings); };
const same = (a, b) => { for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) return false; return true; };

function run(check) {
  const NF = B.load().NmcFishPlant, W = wharfCtx(), J = JSON.parse(fs.readFileSync(CONTRACT, 'utf8'));
  let contract = fs.readFileSync(CONTRACT, 'utf8'), total = 0; const rows = [];
  for (const e of J.buildings) {
    if (e.rig !== 'wharfBuilding2') throw new Error(e.sheet + ': not a wharfBuilding2 sheet');
    const file = path.join(DIR, e.sheet), sheet = readPng(file); let changed = 0, teeth = 0, specks = 0, fresh = 0;
    if (sheet.w !== e.sheetW || sheet.h !== e.sheetH) throw new Error(e.sheet + ': ' + sheet.w + 'x' + sheet.h + ', the contract says ' + e.sheetW + 'x' + e.sheetH);
    for (let cell = 0; cell < e.facings; cell++) {
      const opts = vm.runInContext('(' + e.optionsJs + ')', W), px = W.WharfBuilding2.render(dirFor(cell, e.facings, e.convention), opts);
      if (px.length !== e.nativeCellW * e.nativeCellH * 4) throw new Error(e.sheet + ' cell ' + cell + ': the rig rendered ' + px.length + ' bytes');
      const cw = e.cellW, ch = e.cellH, ox = (cell % e.cols) * cw, oy = ((cell / e.cols) | 0) * ch, raw = new Uint8ClampedArray(cw * ch * 4), had = new Uint8ClampedArray(cw * ch * 4);
      for (let y = 0; y < ch; y++) { raw.set(px.subarray(((y + e.cropY) * e.nativeCellW + e.cropX) * 4, ((y + e.cropY) * e.nativeCellW + e.cropX + cw) * 4), y * cw * 4);
        had.set(sheet.d.subarray(((oy + y) * sheet.w + ox) * 4, ((oy + y) * sheet.w + ox + cw) * 4), y * cw * 4); }
      const d = NF.despeckle(raw, cw, ch);
      for (let i = 3; i < raw.length; i += 4) if (d.rgba[i] !== raw[i]) throw new Error(e.sheet + ' cell ' + cell + ': the pass moved alpha');
      if (same(raw, had)) fresh++; else if (!same(d.rgba, had)) throw new Error(e.sheet + ' cell ' + cell + ': the committed cell is neither the rig’s render nor its despeckled render; re-bake from the editor first');
      for (let y = 0; y < ch; y++) sheet.d.set(d.rgba.subarray(y * cw * 4, (y + 1) * cw * 4), ((oy + y) * sheet.w + ox) * 4);
      changed += d.changed; teeth += d.teeth; specks += d.specks; }
    total += changed; rows.push(e.sheet + ': ' + changed + ' px (' + teeth + ' teeth, ' + specks + ' specks), ' + fresh + '/' + e.facings + ' cells were the raw render');
    if (check) continue;
    const bytes = B.png(sheet.w, sheet.h, sheet.d); fs.writeFileSync(file, bytes);
    const at = contract.indexOf('"sheet": "' + e.sheet + '"'), k = contract.indexOf('"pngBytes":', at), m = /"pngBytes":\s*\d+/.exec(contract.slice(k));
    if (at < 0 || k < 0 || !m || m.index !== 0) throw new Error(e.sheet + ': no pngBytes in the contract');
    contract = contract.slice(0, k) + '"pngBytes": ' + bytes.length + contract.slice(k + m[0].length);
  }
  if (!check) fs.writeFileSync(CONTRACT, contract);
  for (const r of rows) console.log((check ? 'CHECK ' : 'WROTE ') + r);
  console.log('DONE: ' + J.buildings.length + ' sheets, ' + total + ' px repainted' + (check ? ' (nothing written)' : ''));
}
if (require.main === module) run(process.argv.includes('--check'));
module.exports = { run, readPng, dirFor };
