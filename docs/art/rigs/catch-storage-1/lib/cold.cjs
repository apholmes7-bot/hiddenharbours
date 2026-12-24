'use strict';
/* cold.cjs: the bed of frost in the two chest freezers, and the six fillets.
   The game lays real fish on the bed, so the bed stays quiet: flat frost in broad patches, and frozen fish as pale shapes under the rime,
   each one the outline of a rig's lying fish, in two close tones.  Only the two lower open rows (some, full) change, only inside the well. */
const fs = require('fs'), path = require('path'), vm = require('vm'), I = require('./img.cjs'), { load } = require('./load.cjs'), RIGS = path.resolve(__dirname, '../..'), ART = path.resolve(RIGS, '../../../Assets/_Project/Art');
const SHEET = { Appliance_chestFreezer: { rig: 'chestFreezer', w: 64, h: 78, ox: 198, oy: 269 }, Appliance_chestFreezerLarge: { rig: 'chestFreezerLarge', w: 76, h: 85, ox: 192, oy: 265 } };
let AP = null; const rig = () => { if (AP) return AP; const g = { console }; g.globalThis = g; vm.createContext(g); vm.runInContext(fs.readFileSync(path.join(RIGS, 'appliance-kit/applianceIsoRig.js'), 'utf8'), g); return (AP = g.ApplianceIso); };
const today = (n) => I.read(path.join(ART, 'Resources/Appliances', n + '.png')), FROST = ['#cfdfe4', '#dce8eb', '#e6eff1'], FISH = ['#b4c8cf', '#c3d4da'];
const hash = (i, j) => { let n = (i * 73856093) ^ (j * 19349663); n = (n ^ (n >>> 13)) * 1274126177; return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
// species, size, heading in eighths, x and y as parts of the well's half size; the first ones are `some`, all of them `full`
const LAY = { chestFreezer: [[['cod', 0, 2, -0.45, 0.42], ['mackerel', 1, 6, 0.5, 0.3], ['haddock', 0, 6, 0.4, -0.45]], [['cod', 0, 6, -0.4, 0.5], ['haddock', 1, 2, 0.45, 0.5], ['mackerel', 1, 2, -0.5, -0.05], ['cod', 0, 6, 0.4, -0.02], ['haddock', 0, 6, -0.5, -0.6], ['mackerel', 1, 6, 0.42, -0.6]]],
  chestFreezerLarge: [[['cod', 1, 2, -0.5, 0.4], ['haddock', 0, 6, 0.55, 0.42], ['mackerel', 1, 6, -0.55, -0.5], ['cod', 0, 6, 0.35, -0.4]], [['cod', 1, 6, -0.5, 0.5], ['haddock', 1, 2, 0.55, 0.52], ['mackerel', 1, 2, 0.05, 0.05], ['cod', 0, 6, 0.6, -0.05], ['haddock', 0, 2, -0.62, -0.1], ['cod', 0, 2, -0.45, -0.62], ['haddock', 0, 6, 0.4, -0.62]]] };
/* the pixels of the bed in one cell: inside the bed's own four sides and frosted today (a wall, the gasket or the lid in front is not) */
function bed(name, k, heap) {
  const S = SHEET[name], R = rig(), w = R.freezerWell(S.rig, heap), d = (8 - k) % 8, sheet = today(name), cell = I.sub(sheet, k * S.w, (3 + heap) * S.h, S.w, S.h), P = [[w.x0, w.y0], [w.x1, w.y0], [w.x1, w.y1], [w.x0, w.y1]].map(([x, y]) => { const p = R.project(d, [x, y, w.bedZ]); return [p.x - S.ox, p.y - S.oy]; });
  const on = new Uint8Array(S.w * S.h), at = (x, y) => P.every((a, i) => { const b = P[(i + 1) % 4]; return ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) * sign >= 0; }), sign = Math.sign((P[1][0] - P[0][0]) * (P[2][1] - P[0][1]) - (P[1][1] - P[0][1]) * (P[2][0] - P[0][0]));
  for (let y = 0; y < S.h; y++) for (let x = 0; x < S.w; x++) { const i = (y * S.w + x) * 4, r = cell.rgba; if (r[i + 3] && at(x + 0.5, y + 0.5) && r[i + 2] > r[i] + 3 && r[i + 1] > 80) on[y * S.w + x] = 1; }
  // the bed is one piece (or two, behind the lid's edge): a blue glint on the front of the chest is not part of it
  const seen = new Uint8Array(on.length), parts = []; for (let s = 0; s < on.length; s++) { if (!on[s] || seen[s]) continue; const q = [s]; seen[s] = 1; for (let a = 0; a < q.length; a++) for (const j of [q[a] - 1, q[a] + 1, q[a] - S.w, q[a] + S.w]) if (on[j] && !seen[j]) { seen[j] = 1; q.push(j); } parts.push(q); }
  const most = Math.max(...parts.map((q) => q.length), 0); for (const q of parts) if (q.length < most * 0.3) for (const i of q) on[i] = 0;
  return { S, cell, on, w, d, R, P }; }
function cellOf(name, k, heap) {
  const { S, cell, on, w, d, R, P } = bed(name, k, heap), { A } = load(), o = { w: S.w, h: S.h, rgba: new Uint8ClampedArray(cell.rgba), on, shapes: [] }, col = new Array(S.w * S.h).fill(-1), O = P[0], U = [P[1][0] - O[0], P[1][1] - O[1]], V = [P[3][0] - O[0], P[3][1] - O[1]], det = U[0] * V[1] - U[1] * V[0];
  for (let y = 0; y < S.h; y++) for (let x = 0; x < S.w; x++) if (on[y * S.w + x]) { const px = x + 0.5 - O[0], py = y + 0.5 - O[1], u = (px * V[1] - py * V[0]) / det * (w.x1 - w.x0), v = (U[0] * py - U[1] * px) / det * (w.y1 - w.y0), j = Math.floor(v / 0.24), h = hash(Math.floor((u + (j % 2) * 0.13) / 0.3) + 5, j + heap * 7); col[y * S.w + x] = h < 0.25 ? 0 : h < 0.65 ? 1 : 2; }
  for (const [sp, z, h, fx, fy] of LAY[S.rig][heap - 1]) { const pic = A.fish(sp, z, 'deck', (((h - d) % 8) + 8) % 8), p = R.project(d, [fx * (w.x1 - w.x0) / 2, fy * (w.y1 - w.y0) / 2, w.bedZ]), X = Math.round(p.x - S.ox - pic.w / 2), Y = Math.round(p.y - S.oy - pic.h / 2); o.shapes.push({ pic, X, Y });
    for (let y = 0; y < pic.h; y++) for (let x = 0; x < pic.w; x++) { if (!pic.rgba[(y * pic.w + x) * 4 + 3]) continue; const i = (Y + y) * S.w + X + x; if (Y + y < 0 || X + x < 0 || X + x >= S.w || !on[i]) continue; const up = y === 0 || !pic.rgba[((y - 1) * pic.w + x) * 4 + 3]; col[i] = up || y < pic.h * 0.45 ? 4 : 3; } }
  // no crumb: a patch under four pixels takes the tone it touches most
  for (let pass = 0; pass < 4; pass++) { const seen = new Uint8Array(col.length); let ch = 0; for (let s = 0; s < col.length; s++) { if (seen[s] || col[s] < 0) continue; const q = [s], n = new Map(); seen[s] = 1; for (let a = 0; a < q.length; a++) for (const j of [q[a] - 1, q[a] + 1, q[a] - S.w, q[a] + S.w]) { if (j < 0 || j >= col.length || col[j] < 0) continue; if (col[j] === col[s]) { if (!seen[j]) { seen[j] = 1; q.push(j); } } else n.set(col[j], (n.get(col[j]) || 0) + 1); } if (q.length < 4 && n.size) { const t = [...n].sort((a, b) => b[1] - a[1] || a[0] - b[0])[0][0]; for (const i of q) col[i] = t; ch++; } } if (!ch) break; }
  o.tone = col; const pal = FROST.concat(FISH).map(I.hex); for (let i = 0; i < col.length; i++) if (col[i] >= 0) o.rgba.set([...pal[col[i]], 255], i * 4); return o; }
function sheet(name) { const S = SHEET[name], o = today(name), out = { w: o.w, h: o.h, rgba: new Uint8ClampedArray(o.rgba) }; for (const heap of [1, 2]) for (let k = 0; k < 8; k++) { const c = cellOf(name, k, heap); for (let y = 0; y < S.h; y++) out.rgba.set(c.rgba.subarray(y * S.w * 4, (y + 1) * S.w * 4), (((3 + heap) * S.h + y) * out.w + k * S.w) * 4); } return out; }

/* fillets: thick at the head end, thin at the tail; a lit side, the flesh, and the thicker flakes.  Length: 0.6 of the middle fish */
const CUT = {
  cod: ['....2222222.......', '..22222211122222..', '.22211111112222222', '222111122211111122', '111111112222111...', '.1100111110011....', '...000000000......'],
  whitefish: ['...22222.....', '.2222111222..', '2221111112222', '1111222111...', '.0000000.....'],
  mackerel: ['.222222..', '222111222', '1111111..', '.00000...'],
};
const FLESH = { cod: { raw: ['#cdb3a6', '#e3cfc3', '#f1e4da'], cooked: ['#a8713a', '#cf9c55', '#ecca86'] }, whitefish: { raw: ['#c3b9b1', '#dcd5cd', '#eeeae3'], cooked: ['#b07f45', '#d6aa66', '#efd49a'] }, mackerel: { raw: ['#3f6470', '#b98f86', '#d6b3a7'], cooked: ['#4d3a2a', '#a06a3e', '#c9935c'] } };
function fillet(k, how) { const r = CUT[k], o = I.make(r[0].length, r.length), p = FLESH[k][how].map(I.hex); r.forEach((s, y) => [...s].forEach((c, x) => { if (c !== '.') o.rgba.set([...p[+c], 255], (y * o.w + x) * 4); })); return o; }
function plan() { return Object.keys(SHEET).map((n) => ({ group: 'freezer', file: n + '.png', replaces: true, target: 'Assets/_Project/Art/Resources/Appliances/' + n + '.png', cell: [SHEET[n].w, SHEET[n].h], pivot: [230 - SHEET[n].ox, 330 - SHEET[n].oy], layout: '8 facings across, 7 states down, as today; only states 5 (some) and 6 (full) differ', look: n, step: 'some, full', make: () => sheet(n) }))
  .concat(Object.keys(CUT).flatMap((k) => ['raw', 'cooked'].map((h) => ({ group: 'fillet', file: `Fillet_${k}_${h}.png`, replaces: false, cell: [CUT[k][0].length, CUT[k].length], pivot: [Math.floor(CUT[k][0].length / 2), Math.floor(CUT[k].length / 2)], layout: 'one picture, the pivot in its middle', look: k, step: h, make: () => fillet(k, h) })))); }
module.exports = { SHEET, today, bed, cellOf, sheet, fillet, CUT, plan };
