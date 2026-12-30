#!/usr/bin/env node
// THE EXTRA CHECKS of the cargo kit: what the hull layout checker does not look at. Plain Node, no packages.
//
//   node docs/art/rigs/new-hulls-cargo-kit/checks/extra-checks.mjs            # every hull of the kit
//   node docs/art/rigs/new-hulls-cargo-kit/checks/extra-checks.mjs --baseline # also count lone pixels on the fleet's side dragger
//
//   T1  every base tone a rig names is on the master palette, or is a tone an existing fleet rig already names,
//       or is one of the ADDITIONS below (each listed in the kit README with its reason)
//   T2  every paint and every room paint has dith 0, in every scheme (the BAYER matrix is still exported)
//   T3  every pixel of every heading, scheme and state is a step of one of the scheme's ramps (no blended tone)
//   T4  no lone pixel: no opaque pixel whose colour none of its eight neighbours shares, at any heading
//   T5  the hull fits its cell at every heading, every rock frame and both ends of every moving part, with no
//       opaque pixel on the cell's border
//   T6  ramp counts: at most 16 for the hull, at most 24 for the rooms, in every scheme
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { ROOT, BOATS, lfText, rigPath } from './hull-walk.mjs';

const ADDITIONS = [];   // '#rrggbb' tones on neither the master palette nor a fleet rig; the README says why for each
const FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
const load = (file, sym) => { const c = {}; c.globalThis = c; vm.createContext(c); vm.runInContext(lfText(file), c, { filename: path.basename(file) }); return c[sym]; };
let fails = 0;
const say = (ok, id, msg) => { if (!ok) fails++; console.log((ok ? 'PASS  ' : 'FAIL  ') + id + '  ' + msg); };

const master = new Set((lfText(path.join(ROOT, 'Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl')).match(/\b[0-9A-Fa-f]{6}\b/g) || []).map((h) => '#' + h.toLowerCase()));
const fleetDir = path.join(ROOT, 'docs/art/rigs'), fleet = new Set();
for (const f of fs.readdirSync(fleetDir)) if (f.endsWith('.js')) for (const h of lfText(path.join(fleetDir, f)).match(/#[0-9a-fA-F]{6}\b/g) || []) fleet.add(h.toLowerCase());

const hexOf = (im, i) => '#' + [im[i], im[i + 1], im[i + 2]].map((v) => v.toString(16).padStart(2, '0')).join('');
function lone(im, W, H) { let n = 0, first = null;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = (y * W + x) * 4; if (!im[i + 3]) continue; let same = false;
    for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
      const j = (yy * W + xx) * 4; if (im[j + 3] && im[j] === im[i] && im[j + 1] === im[i + 1] && im[j + 2] === im[i + 2]) { same = true; break; } }
    if (!same) { n++; if (!first) first = [x, y, hexOf(im, i)]; } }
  return { n, first }; }
function border(im, W, H) { for (let x = 0; x < W; x++) if (im[x * 4 + 3] || im[((H - 1) * W + x) * 4 + 3]) return true;
  for (let y = 0; y < H; y++) if (im[y * W * 4 + 3] || im[(y * W + W - 1) * 4 + 3]) return true; return false; }
// both ends of every moving part: all at 0, each alone at 1, all at 1
function statesOf(H) { const keys = Object.keys(H.geometry().states || {}), all = {}, out = [['rest', {}]];
  for (const k of keys) { all[k] = 1; out.push([k, { [k]: 1 }]); } out.push(['all', all]); return out; }

for (const boat of BOATS) {
  const file = rigPath(boat), G = load(file, boat.sym), H = G.byId(boat.hull), src = lfText(file);
  console.log('\n' + boat.hull + '  (' + path.basename(file) + ', cell ' + H.W + ' x ' + H.H + ', pivot ' + H.pivot.x + ',' + H.pivot.y + ')');
  // T1
  const named = Array.from(new Set((src.match(/#[0-9a-fA-F]{6}\b/g) || []).map((h) => h.toLowerCase()))), off = named.filter((h) => !master.has(h) && !fleet.has(h) && !ADDITIONS.includes(h));
  say(!off.length, 'T1', named.length + ' base tones named: ' + named.filter((h) => master.has(h)).length + ' on the master palette, ' + named.filter((h) => !master.has(h) && fleet.has(h)).length + ' fleet tones, ' +
    named.filter((h) => ADDITIONS.includes(h)).length + ' listed additions' + (off.length ? '; NOT LISTED: ' + off.join(' ') : ''));
  // T2, T6
  let dith = [], rampMsg = [], rampOk = true;
  for (const s of H.schemeIds) { const t = H.matsFor(s), room = new Set(t.roomMats), hull = new Set(), rm = new Set();
    for (const k of Object.keys(t.MATS)) { if (t.MATS[k].dith) dith.push(s + '/' + k); (room.has(k) ? rm : hull).add(t.MATS[k].ramp.join(',')); }
    rampMsg.push(s + ' ' + hull.size + '+' + rm.size); if (hull.size > 16 || rm.size > 24) rampOk = false; }
  say(!dith.length, 'T2', 'dith 0 on every paint in ' + H.schemeIds.length + ' schemes; BAYER exported: ' + (Array.isArray(G.BAYER) || Array.isArray(H.BAYER)) + (dith.length ? '; dith > 0: ' + dith.join(' ') : ''));
  say(rampOk, 'T6', 'ramps hull+room per scheme: ' + rampMsg.join(', ') + ' (limits 16 + 24)');
  // T3, T4
  const states = statesOf(H); let stray = 0, strayAt = null, lonely = 0, loneAt = null, shots = 0;
  const cuts = Object.keys(H.geometry().cutaway.gate);
  for (const s of H.schemeIds) { const t = H.matsFor(s), ok = new Set(); for (const k of Object.keys(t.MATS)) for (const h of t.MATS[k].ramp) ok.add(String(h).toLowerCase());
    for (let d = 0; d < 8; d++) for (const [sn, st] of (s === H.defaultScheme ? states : [states[0]])) {
      const ims = [[sn, H.render(d, Object.assign({ scheme: s }, st))]];
      if (s === H.defaultScheme && sn === 'rest') for (const c of cuts) ims.push(['cut ' + c, H.renderCut(d, c, { scheme: s })]);
      for (const [nm, im] of ims) { shots++;
        for (let i = 0; i < im.length; i += 4) if (im[i + 3] && !ok.has(hexOf(im, i))) { stray++; if (!strayAt) strayAt = s + ' ' + FACINGS[d] + ' ' + nm + ' ' + hexOf(im, i); }
        const l = lone(im, H.W, H.H); lonely += l.n; if (l.n && !loneAt) loneAt = s + ' ' + FACINGS[d] + ' ' + nm + ' at ' + l.first.join(','); } } }
  if (G.WEAR) { const M = G.WEAR, worst = {}; for (const t of M.order) worst[t] = M.tracks[t].steps.length - 1;   // the wear axis at its worst, every heading
    for (let d = 0; d < 8; d++) { const im = H.render(d, { wear: worst }); shots++; const l = lone(im, H.W, H.H); lonely += l.n; if (l.n && !loneAt) loneAt = 'worst wear ' + FACINGS[d] + ' at ' + l.first.join(','); } }
  say(!stray, 'T3', shots + ' pictures (schemes x headings; states, cutaways and worst wear on the default): ' + stray + ' pixels off the ramps' + (strayAt ? ' (first: ' + strayAt + ')' : ''));
  say(!lonely, 'T4', lonely + ' lone pixels in those ' + shots + ' pictures' + (loneAt ? ' (first: ' + loneAt + ')' : ''));
  // T5
  const R = H.ROCK || G.ROCK, rock = H.rock || G.rock; let touch = [], n = 0, x0 = H.W, y0 = H.H, x1 = -1, y1 = -1;
  for (let d = 0; d < 8; d++) for (let fr = 0; fr < R.frames; fr++) for (const [sn, st] of states) { const m = rock(fr, R.frames), im = H.render(d, Object.assign({}, st, { roll: m.roll, pitch: m.pitch, heave: m.heave })); n++;
    if (border(im, H.W, H.H)) touch.push(FACINGS[d] + ' f' + fr + ' ' + sn);
    for (let y = 0; y < H.H; y++) for (let x = 0; x < H.W; x++) if (im[(y * H.W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } }
  say(!touch.length, 'T5', n + ' frames (8 headings x ' + R.frames + ' rock frames x ' + states.length + ' states): ink spans x ' + x0 + '..' + x1 + ', y ' + y0 + '..' + y1 + ' of ' + H.W + ' x ' + H.H +
    (touch.length ? '; TOUCHES THE BORDER in ' + touch.length + ' (first: ' + touch[0] + ')' : '; margin ' + Math.min(x0, y0, H.W - 1 - x1, H.H - 1 - y1) + ' px'));
}
if (process.argv.includes('--baseline')) { const G = load(path.join(ROOT, 'docs/art/rigs/sideDraggerIsoRig.js'), 'SideDraggerIso'); let n = 0;
  for (let d = 0; d < 8; d++) n += lone(G.render(d, {}), G.W, G.H).n; console.log('\nbaseline  the fleet side dragger, eight headings at rest: ' + n + ' lone pixels by the same count'); }
console.log('\nRESULT: ' + (fails ? fails + ' check(s) FAIL' : 'all extra checks pass') + ' (' + BOATS.length + ' hulls)');
process.exit(fails ? 1 : 0);
