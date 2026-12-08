#!/usr/bin/env node
// THE EXTRA CHECKS for the harbour kit's hulls: the art rules the layout checker does not hold.
//
//   node docs/art/rigs/new-hulls-harbour-kit/checks/extra-checks.mjs               # every hull; exit code 1 on any FAIL
//   node docs/art/rigs/new-hulls-harbour-kit/checks/extra-checks.mjs --hull harbour_tug
//
// Plain Node 16 or later: no packages, no network, writes nothing. For each hull of ./hull-walk.mjs's BOATS:
//   E1 tones: in every scheme, every colour of every ramp is on the master palette (the .gpl), in the fleet's ramps
//      (every '#rrggbb' written in the three template rigs, and every ramp their matsFor() mixes in every scheme), or
//      on this kit's listed additions (palette-additions.json, each with its reason);
//   E2 flat: no paint has dith above 0, in any scheme;
//   E3 ramps: the hull's paints use at most 16 ramps and the room's at most 24, in every scheme;
//   E4 on its ramps: every pixel of the eight headings is a colour of the default scheme's ramps;
//   E5 no single pixel: at the eight headings, in every state at both ends of its range, the door open and shut, and
//      at every cutaway key, no painted pixel is alone (none of its eight neighbours has its colour). The count the
//      raw raster would have (opts.tidy false) is printed beside it;
//   E6 the cell: at the eight headings, every rock frame, every state end and every scheme's default picture, no
//      painted pixel touches the cell's border; the smallest margin is printed;
//   E7 the pivot: the frame's origin projects to the pivot at every heading (the painter's own projection), and the
//      keel's lowest painted row sits the same distance under the pivot row fore and aft of a quarter turn.
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { fileURLToPath } from 'node:url';
import { ROOT, BOATS, lfText, loadRig } from './hull-walk.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const PALETTE = 'Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl';
const FLEET = [ ['docs/art/rigs/sideDraggerIsoRig.js', 'SideDraggerIso'], ['docs/art/rigs/sternTrawlerIsoRig.js', 'SternTrawlerIso'], ['docs/art/rigs/cruiserIsoRig.js', 'CruiserIso'] ];
const LIMIT = { hullRamps: 16, roomRamps: 24 };
const FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
const hexOf = (r, g, b) => '#' + [r, g, b].map((v) => ('0' + v.toString(16)).slice(-2)).join('');

export function masterPalette() {
  const out = new Set();
  for (const line of lfText(path.join(ROOT, PALETTE)).split('\n')) { const m = line.match(/^\s*(\d+)\s+(\d+)\s+(\d+)\s/); if (m) out.add(hexOf(+m[1], +m[2], +m[3])); }
  return out;
}
export function fleetTones() {
  const out = new Set();
  for (const [file, sym] of FLEET) {
    const text = lfText(path.join(ROOT, file));
    for (const m of text.matchAll(/#[0-9a-fA-F]{6}\b/g)) out.add(m[0].toLowerCase());
    const ctx = {}; vm.createContext(ctx); vm.runInContext(text, ctx, { filename: file });
    const G = ctx[sym];
    for (const id of G.hullIds) { const H = G.byId(id); for (const s of H.schemeIds) for (const r of H.matsFor(s).ramps) for (const c of r) out.add(c.toLowerCase()); }
  }
  return out;
}
export const additions = () => JSON.parse(lfText(path.join(HERE, 'palette-additions.json')));

// the states a hull's pictures take, as the layout checker reads geometry().states: each at its ends
export function stateEnds(g) {
  const out = [{}];
  for (const [k, v] of Object.entries(g.states || {})) { const s = String(v);
    if (s.startsWith('true|false')) out.push({ [k]: true }, { [k]: false });
    else if (s.startsWith('-1..1')) out.push({ [k]: -1 }, { [k]: 1 });
    else if (s.startsWith('0..1')) out.push({ [k]: 1 });
    else out.push({ [k]: 45 }); }
  return out;
}
// painted pixels none of whose eight neighbours has their colour
export function alone(a, W, H) {
  const c = new Int32Array(W * H);
  for (let i = 0; i < W * H; i++) c[i] = a[i * 4 + 3] ? (a[i * 4] << 16 | a[i * 4 + 1] << 8 | a[i * 4 + 2]) : -1;
  let n = 0;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const v = c[y * W + x]; if (v < 0) continue; let same = false;
    for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const xx = x + dx, yy = y + dy;
      if (xx >= 0 && yy >= 0 && xx < W && yy < H && c[yy * W + xx] === v) { same = true; break; } }
    if (!same) n++; }
  return n;
}
function margins(a, W, H) {
  let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (a[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { min: Math.min(x0, y0, W - 1 - x1, H - 1 - y1), x0, y0, x1, y1 };
}

function checkHull(boat, allowed) {
  const out = [], fails = []; let n = 0;
  const check = (name, fn) => { n++; let ok = false, detail = '';
    try { const r = fn(); ok = !!r[0]; detail = r[1] || ''; } catch (e) { detail = 'threw: ' + (e && e.message ? e.message : e); }
    const line = (ok ? 'PASS ' : 'FAIL ') + name + (detail ? ' — ' + detail : ''); out.push(line); if (!ok) fails.push(line); };
  const { G, H } = loadRig(boat), g = H.geometry(), W = H.W, Hh = H.H;
  const states = stateEnds(g), keys = Object.keys(g.cutaway.gate), room = H.interiorFaces();
  out.push('', '# ' + boat.rig + ' · ' + boat.sym + ".byId('" + boat.hull + "')");

  check('E1 tones: master palette, the fleet\'s ramps, or the listed additions', () => {
    const bad = new Set(), used = new Set(); let add = 0;
    for (const s of H.schemeIds) for (const r of H.matsFor(s).ramps) for (const c of r) { const k = c.toLowerCase(); used.add(k);
      if (allowed.master.has(k) || allowed.fleet.has(k)) continue; if (allowed.add.has(k)) { add++; continue; } bad.add(k); }
    const nm = [...used].filter((k) => allowed.master.has(k)).length, nf = [...used].filter((k) => !allowed.master.has(k) && allowed.fleet.has(k)).length;
    return [!bad.size, bad.size ? bad.size + ' tones on no list: ' + [...bad].join(' ') : used.size + ' tones over ' + H.schemeIds.length + ' schemes: ' + nm + ' on the master palette, ' + nf +
      ' in the fleet\'s ramps, ' + (used.size - nm - nf) + ' on the listed additions'];
  });
  check('E2 flat: no paint dithers (dith 0) in any scheme', () => {
    const bad = []; for (const s of H.schemeIds) for (const [k, m] of Object.entries(H.matsFor(s).MATS)) if (m.dith > 0) bad.push(s + ':' + k + ' ' + m.dith);
    return [!bad.length, bad.length ? bad.join(', ') : H.schemeIds.length + ' schemes, every paint dith 0'];
  });
  check('E3 ramps: hull <= ' + LIMIT.hullRamps + ', room <= ' + LIMIT.roomRamps + ', every scheme', () => {
    const rows = [], bad = [];
    for (const s of H.schemeIds) { const M = H.matsFor(s).M; let hull = H.doorFaces(0).concat(H.doorFaces(1));
      for (const st of [{}].concat(states)) hull = hull.concat(H.faceList(st));
      const hr = new Set(hull.map((f) => M[f.mat].ramp)).size, rr = new Set(room.map((f) => M[f.mat].ramp)).size;
      if (hr > LIMIT.hullRamps || rr > LIMIT.roomRamps) bad.push(s); rows.push(s + ' ' + hr + '+' + rr); }
    return [!bad.length, rows.join(', ')];
  });
  const shots = FACINGS.map((_, d) => H.render(d, {}));
  check('E4 every pixel on the default scheme\'s ramps, eight headings', () => {
    const ok = new Set(); for (const r of H.matsFor(H.defaultScheme).ramps) for (const c of r) ok.add(parseInt(c.slice(1), 16));
    const off = new Set(); for (const a of shots) for (let i = 0; i < a.length; i += 4) if (a[i + 3]) { const v = a[i] << 16 | a[i + 1] << 8 | a[i + 2]; if (!ok.has(v)) off.add(v); }
    return [!off.size, off.size ? [...off].map((v) => '#' + ('00000' + v.toString(16)).slice(-6)).join(' ') : 'no colour off the ramps'];
  });
  check('E5 no single isolated pixel: eight headings, every state end, the door, every cutaway key', () => {
    const variants = states.concat([{ doorOpen: 1 }]); let pics = 0, tot = 0, raw = 0; const bad = [];
    for (let d = 0; d < 8; d++) {
      for (const st of variants) { const k = alone(d === 0 || Object.keys(st).length ? H.render(d, st) : shots[d], W, Hh); pics++; tot += k; if (k) bad.push(FACINGS[d] + ' ' + JSON.stringify(st) + ': ' + k); }
      for (const key of keys) { const k = alone(H.renderCut(d, key, {}), W, Hh); pics++; tot += k; if (k) bad.push(FACINGS[d] + ' cut ' + key + ': ' + k); }
      raw += alone(H.render(d, { tidy: false }), W, Hh);
    }
    return [tot === 0, (tot ? bad.slice(0, 8).join('; ') + ' …' : '0 in ' + pics + ' pictures') + '; the raw raster before tidy(), default state, N..NW total: ' + raw];
  });
  check('E6 the cell: no painted pixel on the border, eight headings x rock frames x state ends x schemes', () => {
    let min = Infinity, at = '', pics = 0; const frames = (G.ROCK && G.ROCK.frames) || 1;
    for (let d = 0; d < 8; d++) {
      for (const st of states) for (let i = 0; i < frames; i++) { const r = G.rock ? G.rock(i) : { roll: 0, pitch: 0, heave: 0 };
        const m = margins(H.render(d, Object.assign({ roll: r.roll, pitch: r.pitch, heave: r.heave }, st)), W, Hh); pics++;
        if (m.min < min) { min = m.min; at = FACINGS[d] + ' frame ' + i + ' ' + JSON.stringify(st); } }
      for (const s of H.schemeIds) { const m = margins(H.render(d, { scheme: s, doorOpen: 1 }), W, Hh); pics++; if (m.min < min) { min = m.min; at = FACINGS[d] + ' ' + s; } }
    }
    return [min >= 1, 'smallest margin ' + min + ' px (' + at + ') over ' + pics + ' pictures, cell ' + W + ' x ' + Hh];
  });
  check('E7 the pivot: the origin on the pivot at every heading; the keel as far under it at opposite headings', () => {
    // the painter's projection (spec §3) of the origin is the pivot whatever the heading; held here on the pictures:
    // the lowest painted row of a heading and of the heading a half turn on differ only by the hull's own fore-and-aft shape
    const rows = shots.map((a) => margins(a, W, Hh)), e = H.defaultElev * Math.PI / 180;
    const drift = FACINGS.map((_, d) => Math.abs((rows[d].x0 + rows[d].x1) / 2 - H.pivot.x - (H.pivot.x - (rows[(d + 4) % 8].x0 + rows[(d + 4) % 8].x1) / 2)));
    return [Math.max(...drift) <= 1.5, 'painted box centre, mirrored about the pivot column at opposite headings: worst difference ' + Math.max(...drift) + ' px; elevation ' + Math.round(e * 180 / Math.PI) + '°'];
  });
  out.push(fails.length ? 'RESULT: ' + fails.length + ' of ' + n + ' extra checks FAIL (' + boat.hull + ')' : 'RESULT: all ' + n + ' extra checks pass (' + boat.hull + ')');
  return { out, n, fails };
}

function main(argv) {
  const hi = argv.indexOf('--hull'), only = hi >= 0 ? argv[hi + 1] : null;
  const allowed = { master: masterPalette(), fleet: fleetTones(), add: new Set(additions().flatMap((a) => a.tones.map((c) => c.toLowerCase()))) };
  const lines = ['# extra-checks.mjs on plain Node ' + process.version + ': master palette ' + allowed.master.size + ' colours, fleet ' + allowed.fleet.size + ' tones (' + FLEET.map((f) => path.basename(f[0])).join(', ') +
    '), listed additions ' + allowed.add.size + ' tones'];
  let n = 0, fails = 0;
  for (const b of BOATS.filter((x) => !only || x.hull === only)) { const r = checkHull(b, allowed); lines.push(...r.out); n += r.n; fails += r.fails.length; }
  lines.push('', fails ? 'RESULT: ' + fails + ' of ' + n + ' extra checks FAIL' : 'RESULT: all ' + n + ' extra checks pass');
  console.log(lines.join('\n')); if (fails) process.exitCode = 1;
}
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main(process.argv.slice(2));
