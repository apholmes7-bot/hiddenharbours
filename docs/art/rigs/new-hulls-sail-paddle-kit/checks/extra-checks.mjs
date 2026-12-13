#!/usr/bin/env node
// THE EXTRA CHECKS for the hulls of this kit, beside the layout checker. Plain Node 16 or later, no packages, no
// network; it writes nothing.
//
//   node docs/art/rigs/new-hulls-sail-paddle-kit/checks/extra-checks.mjs               # every hull; exit code 1 on any FAIL
//   node docs/art/rigs/new-hulls-sail-paddle-kit/checks/extra-checks.mjs --hull canoe  # one hull
//
//   E1 tones      every tone of every paint table (every scheme, clean and at every wear step) and every tone a
//                 render paints is on the master palette (the .gpl), in the fleet's own rigs (a '#rrggbb' written in
//                 one of FLEET_RIGS), or on ADDITIONS below (empty: nothing was added)
//   E2 dither     no paint has dith above 0, in any scheme, clean or worn
//   E3 pixels     no render has a single isolated pixel (a painted pixel with no neighbour of its own tone among its
//                 eight), at the eight headings, in every scheme and every state; counted again with the picture's
//                 tidy off (despeckle: false), which is what the faces alone give: printed, not failed
//   E4 cell       no painted pixel on the cell's border at the eight headings, in every state and sail state, on
//                 every frame of the rock
//   E5 ramps      the hull's paints keep to 16 ramps and the room's to 24, in every scheme, clean and at the worst wear
//   E6 blocks     the shared hull-kit block is the same text in every rig of the kit, and the boat-wear block is
//                 doryIsoRig.js's own, byte for byte
//   E7 flotation  the loft under the rig's DWL carries the weight the rig says she floats at (within 5 %)
//   E8 wear       (where the hull has wear) clean wear draws what no wear draws but for near-ties; the worst wear
//                 changes pixels; no wear mark smaller than 3 x 3 px at the heading where it shows largest
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, BOATS, lfText, rigPath, loadRig } from './hull-walk.mjs';

const FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
const PALETTE = 'Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl';
const FLEET_RIGS = ['doryIsoRig.js', 'puntIsoRig.js', 'bowriderIsoRig.js', 'lobsterBoatIsoRig.js', 'sideDraggerIsoRig.js', 'capeIslanderIsoRig.js',
  'sail-rig-kit/sloop-30/sloopIsoRig.js', 'sail-rig-kit/sloop-88/sloop88IsoRig.js'];
const ADDITIONS = [];   // tones in neither the master palette nor a fleet rig: none
const HEAVY_PX = 600 * 600;   // a cell larger than this is checked on fewer combinations (see heavy below)

const master = new Set(); for (const m of lfText(path.join(ROOT, PALETTE)).matchAll(/^\s*(\d+)\s+(\d+)\s+(\d+)\s/gm)) master.add('#' + [m[1], m[2], m[3]].map((v) => (+v).toString(16).padStart(2, '0')).join(''));
const fleet = new Set(); for (const f of FLEET_RIGS) for (const m of lfText(path.join(ROOT, 'docs/art/rigs', f)).matchAll(/#[0-9a-fA-F]{6}\b/g)) fleet.add(m[0].toLowerCase());
const known = (c) => master.has(c) || fleet.has(c) || ADDITIONS.includes(c);

const hex = (a, i) => '#' + [a[i], a[i + 1], a[i + 2]].map((v) => v.toString(16).padStart(2, '0')).join('');
function isolated(a, W, H) { let n = 0;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = (y * W + x) * 4; if (!a[i + 3]) continue; let own = false;
    for (let dy = -1; dy <= 1 && !own; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
      const j = (ny * W + nx) * 4; if (a[j + 3] && a[j] === a[i] && a[j + 1] === a[i + 1] && a[j + 2] === a[i + 2]) { own = true; break; } }
    if (!own) n++; }
  return n; }
function border(a, W, H) { let n = 0; for (let x = 0; x < W; x++) { if (a[x * 4 + 3]) n++; if (a[((H - 1) * W + x) * 4 + 3]) n++; }
  for (let y = 0; y < H; y++) { if (a[(y * W) * 4 + 3]) n++; if (a[(y * W + W - 1) * 4 + 3]) n++; } return n; }
// the states a hull takes, from geometry().states, as the layout checker reads them
function stateVariants(g) { const out = [{}];
  for (const [k, v] of Object.entries(g.states || {})) { if (k === 'doorOpen') continue; const s = String(v);
    if (s.startsWith('true|false')) out.push({ [k]: true }, { [k]: false }); else if (s.startsWith('-1..1')) out.push({ [k]: -1 }, { [k]: 1 });
    else if (s.startsWith('0..1')) out.push({ [k]: 0 }, { [k]: 1 }); else out.push({ [k]: 0 }, { [k]: 45 }); }
  return out; }
const block = (text, a, b) => { const i = text.indexOf(a), j = text.indexOf(b, i); return i < 0 || j < 0 ? null : text.slice(i, j + b.length); };

function checkHull(boat) {
  const out = ['', '# ' + boat.rig + ' · ' + boat.sym + ".byId('" + boat.hull + "')"], fails = [];
  const check = (name, fn) => { let ok = false, detail = ''; try { const r = fn(); ok = !!r[0]; detail = r[1] || ''; } catch (e) { detail = 'threw: ' + (e && e.message ? e.message : e); }
    const line = (ok ? 'PASS ' : 'FAIL ') + name + (detail ? ' — ' + detail : ''); out.push(line); if (!ok) fails.push(line); };
  const { G, H } = loadRig(boat), g = H.geometry(), W = H.W, Hh = H.H, heavy = W * Hh > HEAVY_PX;
  const hasWear = !!H.WEAR, worst = hasWear ? H.WEAR.worst : null;
  const wears = hasWear ? [null, { grime: 1, finish: 1, paint: 1 }, { grime: 2, finish: 2, paint: 2 }, worst] : [null];
  const variants = stateVariants(g), sails = typeof H.sailStates === 'function' ? H.sailStates() : [];
  const shots = [];   // [label, opts]
  for (const s of H.schemeIds) shots.push([s, { scheme: s }]);
  for (const v of variants.slice(1)) shots.push([JSON.stringify(v), v]);
  for (const s of sails) shots.push(['sail ' + s.id, s.opts]);
  if (hasWear) shots.push(['worst wear', { wear: worst }], ['clean wear', { wear: {} }]);

  check('E1 tones: every paint and every painted pixel on the master palette, in the fleet’s rigs, or listed', () => {
    const bad = new Set(), used = new Set(); let tables = 0;
    for (const s of H.schemeIds) for (const w of wears) { const T = H.matsFor(w ? { scheme: s, wear: w } : s); tables++;
      for (const r of T.ramps) for (const c of r) { used.add(c.toLowerCase()); if (!known(c.toLowerCase())) bad.add(c + ' (' + s + ')'); } }
    let px = 0; for (const [label, o] of shots) for (const d of heavy ? [3] : [0, 3, 6]) { const a = H.render(d, o), T = new Set();
      for (const r of H.matsFor(o).ramps) for (const c of r) T.add(c.toLowerCase());
      for (let i = 0; i < a.length; i += 4) if (a[i + 3]) { px++; const c = hex(a, i); if (!T.has(c)) bad.add(c + ' painted, not in the table (' + label + ')'); } }
    const m = Array.from(used).filter((c) => master.has(c)).length;
    return [!bad.size, bad.size ? Array.from(bad).slice(0, 8).join(', ') : used.size + ' tones over ' + tables + ' tables (' + m + ' on the master palette, the rest in the fleet’s rigs, ' +
      ADDITIONS.length + ' added); ' + px + ' painted px read back']; });

  check('E2 dither: no paint has dith above 0', () => { const bad = [];
    for (const s of H.schemeIds) for (const w of wears) { const M = H.matsFor(w ? { scheme: s, wear: w } : s).M; for (const k in M) if (M[k].dith > 0) bad.push(s + '.' + k + ' ' + M[k].dith); }
    return [!bad.length, bad.length ? bad.slice(0, 6).join(', ') : 'every dith 0 in ' + H.schemeIds.length + ' schemes' + (hasWear ? ', clean and worn' : '') + '; BAYER still exported (' + (Array.isArray(H.BAYER) ? '4 x 4' : 'MISSING') + ')']; });

  check('E3 pixels: no single isolated pixel, eight headings, every scheme and state', () => { let n = 0, raw = 0, k = 0; const where = [];
    for (const [label, o] of shots) for (let d = 0; d < 8; d++) { if (heavy && d % 2 === 0 && label !== H.defaultScheme) continue;
      const a = isolated(H.render(d, o), W, Hh); k++; n += a; if (a) where.push(label + ' ' + FACINGS[d] + ' ' + a);
      if (!heavy || label === H.defaultScheme) raw += isolated(H.render(d, Object.assign({}, o, { despeckle: false })), W, Hh); }
    return [n === 0, n + ' isolated px over ' + k + ' renders' + (where.length ? ': ' + where.slice(0, 6).join('; ') : '') + '; with the picture’s tidy off (the faces alone): ' + raw]; });

  check('E4 cell: no painted pixel on the border, every state, sail state and rock frame', () => { let n = 0, k = 0; const where = [];
    const list = [['default', {}]].concat(variants.slice(1).map((v) => [JSON.stringify(v), v]), sails.map((s) => ['sail ' + s.id, s.opts]));
    for (const [label, o] of list) for (let d = 0; d < 8; d++) for (let fr = 0; fr < H.ROCK.frames; fr++) { if (heavy && (fr % 2 || (label !== 'default' && d % 2))) continue;
      const b = border(H.render(d, Object.assign({}, o, { rock: true, frame: fr })), W, Hh); k++; if (b) { n += b; where.push(label + ' ' + FACINGS[d] + ' frame ' + fr); } }
    return [n === 0, n + ' border px over ' + k + ' renders (' + W + ' x ' + Hh + ')' + (where.length ? ': ' + where.slice(0, 6).join('; ') : '')]; });

  check('E5 ramps: hull <= 16, room <= 24, every scheme, clean and worst wear', () => { const bad = [], rows = []; const room = H.interiorFaces();
    for (const s of H.schemeIds) for (const w of hasWear ? [null, worst] : [null]) { const o = w ? { scheme: s, wear: w } : { scheme: s }, T = H.matsFor(o);
      let faces = []; for (const v of variants) faces = faces.concat(H.faceList(Object.assign({}, o, v))); faces = faces.concat(H.doorFaces(0), H.doorFaces(1));
      const hr = new Set(faces.map((f) => T.M[f.mat].ramp)).size, rr = new Set(room.map((f) => T.M[f.mat].ramp)).size;
      if (hr > 16) bad.push(s + ' hull ' + hr); if (rr > 24) bad.push(s + ' room ' + rr); rows.push(s + (w ? ' worn ' : ' ') + hr + (room.length ? '+' + rr : '')); }
    return [!bad.length, bad.length ? bad.join(', ') : rows.join(', ')]; });

  check('E6 blocks: the shared hull-kit block and the boat-wear block', () => { const text = lfText(rigPath(boat)), bad = [];
    const kit = block(text, '// ==== HULL KIT — shared block', '// ==== END HULL KIT'); if (!kit) bad.push('no hull-kit block');
    for (const b of BOATS) { if (!fs.existsSync(rigPath(b))) continue; if (block(lfText(rigPath(b)), '// ==== HULL KIT — shared block', '// ==== END HULL KIT') !== kit) bad.push('differs from ' + b.rig); }
    const A = '// ==== BOAT WEAR — shared block', B = '// ==== END BOAT WEAR', mine = block(text, A, B), dory = block(lfText(path.join(ROOT, 'docs/art/rigs/doryIsoRig.js')), A, B);
    if (mine == null) bad.push('no boat-wear block'); else if (mine !== dory) bad.push('the boat-wear block is not doryIsoRig.js’s');
    return [!bad.length, bad.length ? bad.join('; ') : 'hull-kit block ' + kit.length + ' B, the same in every rig of the kit; boat-wear block ' + mine.length + ' B = doryIsoRig.js’s']; });

  check('E7 flotation: the loft under DWL carries the design weight', () => { const w = H.walk(), f = w.qa && w.qa.flotation;
    if (!f) return [false, 'the walk has no qa.flotation']; const d = H.hydro(H.DWL), off = Math.abs(d.displacement_kg - f.designKg) / f.designKg;
    return [off <= 0.05 && d.displacement_kg === f.displacement_kg, 'DWL ' + H.DWL + ' m: ' + d.displacement_kg + ' kg under it, design ' + f.designKg + ' kg (' + f.note + '), LWL ' + d.lwl_m + ', BWL ' + d.bwl_m]; });

  if (hasWear) check('E8 wear: clean wear = no wear; worst wear draws; no mark under 3 x 3 px', () => { let near = 0, changed = 0; const small = [];
    for (let d = 0; d < 8; d++) { const a = H.render(d, {}), b = H.render(d, { wear: {} }), c = H.render(d, { wear: worst });
      for (let i = 0; i < a.length; i += 4) { if (a[i] !== b[i] || a[i + 1] !== b[i + 1] || a[i + 2] !== b[i + 2] || a[i + 3] !== b[i + 3]) near++; if (a[i] !== c[i] || a[i + 1] !== c[i + 1] || a[i + 2] !== c[i + 2]) changed++; } }
    // each mark's paint, by the picture with and without its faces (render's dropMat): its largest bounding box over the eight headings
    const marks = H.wearFaces();
    for (const name of new Set(marks.map((f) => f.mat))) { let best = [0, 0];
      for (let d = 0; d < 8; d++) { const a = H.render(d, { wear: worst }), b = H.render(d, { wear: worst, dropMat: name });
        let x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1; for (let i = 0; i < a.length; i += 4) if (a[i] !== b[i] || a[i + 1] !== b[i + 1] || a[i + 2] !== b[i + 2]) { const p = i / 4, x = p % W, y = (p / W) | 0; x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
        if (x1 >= 0) { const w = x1 - x0 + 1, h = y1 - y0 + 1; if (Math.min(w, h) > Math.min(best[0], best[1])) best = [w, h]; } }
      if (best[0] < 3 || best[1] < 3) small.push(name + ' ' + best.join(' x ')); }
    return [near <= 8 && changed > 0 && !small.length, 'clean wear differs from no wear on ' + near + ' px (near-ties); the worst wear changes ' + changed + ' px over the eight headings; ' +
      new Set(marks.map((f) => f.mat)).size + ' marks in ' + marks.length + ' faces' + (small.length ? '; SMALL: ' + small.join(', ') : ', each 3 x 3 px or more where it shows')]; });

  out.push(fails.length ? 'RESULT: ' + fails.length + ' checks FAIL (' + boat.hull + ')' : 'RESULT: every extra check passes (' + boat.hull + ')');
  return { out, fails };
}

const argv = process.argv.slice(2), hi = argv.indexOf('--hull'), only = hi >= 0 ? argv[hi + 1] : null;
const boats = BOATS.filter((b) => !only || b.hull === only);
const lines = ['# extra-checks.mjs on plain Node ' + process.version + ', no network. Master palette: ' + master.size + ' tones (' + PALETTE + '); fleet rigs read for tones: ' + FLEET_RIGS.length + ' (' + fleet.size + ' tones); additions: ' + ADDITIONS.length];
let fails = 0; for (const b of boats) { const r = checkHull(b); lines.push(...r.out); fails += r.fails.length; }
lines.push('', fails ? 'RESULT: ' + fails + ' extra checks FAIL (' + boats.length + ' hulls)' : 'RESULT: every extra check passes (' + boats.length + ' hulls)');
console.log(lines.join('\n')); if (fails) process.exitCode = 1;
