#!/usr/bin/env node
// THE EXTRA CHECKS of the shellfish and lease hulls: what the hull layout checker does not hold a rig to.
//
//   node docs/art/rigs/new-hulls-shellfish-kit/checks/extra-checks.mjs            # every hull; exit code 1 on any FAIL
//   node docs/art/rigs/new-hulls-shellfish-kit/checks/extra-checks.mjs --hull mussel_boat
//
// Plain Node 16 or later, no packages, no network; it writes nothing. For each hull:
//   X1 tones     every tone of every paint table (every scheme; every wear condition where the rig has wear) is on the
//                master palette, in a fleet ramp (any #rrggbb written in the FLEET rigs below), or in ADDITIONS
//   X2 flat      no paint has dith above 0, in any scheme
//   X3 pixels    no picture has a single isolated pixel: an opaque pixel none of whose eight neighbours has its colour.
//                X3b prints, without judging, the count with the rig's tidy pass off: what a bake that skips the pass would meet.
//                Counted on render at the eight headings in every state at both ends, and on renderCut at every key
//   X4 cell      at every heading, every rock frame and every state at both ends, no opaque pixel on the cell's border
//   X5 ramps     the hull's faces use at most 16 ramps and the room's at most 24, in every scheme
//   X6 keyline   KEYLINE_DEFAULT is false and render() equals render({ outline: false })
import fs from 'node:fs';
import path from 'node:path';
import { KIT, ROOT, RIGS, HULLS, FACINGS, loadHull } from './proofs.mjs';

const MASTER = path.join(ROOT, 'Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl');
// the fleet's ramps: the rigs the new hulls copy theirs from
const FLEET = ['doryIsoRig.js', 'lobsterBoatIsoRig.js', 'capeIslanderIsoRig.js', 'puntIsoRig.js', 'cruiserIsoRig.js', 'bowriderIsoRig.js', 'sideDraggerIsoRig.js',
  'doryMotorRig.js', 'skiffMotorRig.js', 'fishToteRig.js', 'bucketRig.js'];
const ADDITIONS = [];   // tones in neither: none. A tone added here must be listed in the README with its reason

const allowed = new Map();
for (const m of fs.readFileSync(MASTER, 'utf8').matchAll(/\b([0-9A-Fa-f]{6})\s*$/gm)) allowed.set('#' + m[1].toLowerCase(), 'master');
for (const f of FLEET) for (const m of fs.readFileSync(path.join(RIGS, f), 'utf8').matchAll(/'(#[0-9a-fA-F]{6})'/g)) if (!allowed.has(m[1].toLowerCase())) allowed.set(m[1].toLowerCase(), f);
for (const c of ADDITIONS) allowed.set(c.toLowerCase(), 'addition');

const statesOf = (g) => { const out = [{}];
  for (const [k, v] of Object.entries(g.states || {})) { if (k === 'doorOpen') { out.push({ doorOpen: 1 }); continue; } const s = String(v);
    if (s.startsWith('true|false')) out.push({ [k]: true }); else if (s.startsWith('0..1')) out.push({ [k]: 1 }); }
  if (out.length > 2) out.push(Object.assign({}, ...out));   // everything at its far end together
  return out; };
function isolated(im, W, H) { let n = 0; const at = [];
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = (y * W + x) * 4; if (!im[i + 3]) continue; let lone = true;
    for (let dy = -1; dy <= 1 && lone; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
      const j = (ny * W + nx) * 4; if (im[j + 3] && im[j] === im[i] && im[j + 1] === im[i + 1] && im[j + 2] === im[i + 2]) { lone = false; break; } }
    if (lone) { n++; at.push(x + ',' + y); } }
  return { n, at }; }
function border(im, W, H) { let n = 0; for (let x = 0; x < W; x++) { if (im[x * 4 + 3]) n++; if (im[((H - 1) * W + x) * 4 + 3]) n++; }
  for (let y = 0; y < H; y++) { if (im[y * W * 4 + 3]) n++; if (im[(y * W + W - 1) * 4 + 3]) n++; } return n; }

function checkHull(h) {
  const G = loadHull(h), g = G.geometry(), W = G.W, H = G.H, lines = [], fails = [];
  const check = (name, ok, detail) => { const line = (ok ? 'PASS ' : 'FAIL ') + name + ' — ' + detail; lines.push(line); if (!ok) fails.push(line); };
  lines.push('', '# ' + h.rig + ' · ' + h.sym + ".byId('" + h.hull + "')");
  const states = statesOf(g), keys = Object.keys(g.cutaway.gate);
  // X1
  { const off = new Set(), from = {}; let tones = 0, tables = 0;
    const take = (T) => { tables++; for (const k of Object.keys(T.MATS)) for (const c of T.MATS[k].ramp) { tones++; const src = allowed.get(c.toLowerCase()); if (!src) off.add(c); else from[src === 'master' || src === 'addition' ? src : 'fleet'] = 1; } };
    for (const s of G.schemeIds) { take(G.matsFor(s));
      if (G.WEAR) { const M = G.WEAR; let conds = [{}]; for (const t of M.order) { const nx = []; for (const c of conds) for (let i = 0; i < M.tracks[t].steps.length; i++) nx.push(Object.assign({}, c, { [t]: i })); conds = nx; }
        for (const c of conds) take(G.matsFor({ scheme: s, wear: c })); } }
    check('X1 tones: master palette, fleet ramps, or the listed additions', off.size === 0, tables + ' paint tables (' + G.schemeIds.length + ' schemes' + (G.WEAR ? ' x every wear condition' : '') + '), ' + tones +
      ' tones read; off the list: ' + (off.size ? Array.from(off).join(' ') : 'none') + '; additions listed: ' + ADDITIONS.length); }
  // X2
  { const bad = []; for (const s of G.schemeIds) { const M = G.matsFor(s).MATS; for (const k of Object.keys(M)) if (M[k].dith > 0) bad.push(s + '.' + k); }
    check('X2 flat tones: no paint dithers', !bad.length, bad.length ? bad.join(', ') : 'dith 0 on every paint of ' + G.schemeIds.length + ' schemes'); }
  // X3
  { const rows = []; let total = 0; const where = [];
    for (const st of states) { const per = FACINGS.map((_, d) => { const r = isolated(G.render(d, st), W, H); if (r.n) where.push(JSON.stringify(st) + ' ' + FACINGS[d] + ' @ ' + r.at.slice(0, 4).join(' ')); return r.n; });
      total += per.reduce((a, b) => a + b, 0); rows.push(JSON.stringify(st) + ' ' + per.join(' ')); }
    for (const k of keys) { const per = FACINGS.map((_, d) => { const r = isolated(G.renderCut(d, k, {}), W, H); if (r.n) where.push('cut ' + k + ' ' + FACINGS[d] + ' @ ' + r.at.slice(0, 4).join(' ')); return r.n; });
      total += per.reduce((a, b) => a + b, 0); rows.push('cut ' + k + ' ' + per.join(' ')); }
    check('X3 no single isolated pixel, N..NW', total === 0, rows.join('; ') + (where.length ? ' | ' + where.slice(0, 12).join(' | ') : '')); }
  // X3b, a count and not a pass: the same test with the rig's lone-pixel pass off ({ tidy: false }). The pass runs in the rig's own
  // painter, so it cleans the pictures and the proofs; a bake that rasterises the faces itself never runs it. This is what is left for it.
  { const per = FACINGS.map((_, d) => isolated(G.render(d, { tidy: false }), W, H).n);
    console.log('INFO X3b lone pixels with the tidy pass off, N..NW: ' + per.join(' ') + ' (the pass does not reach a baked mesh)'); }
  // X4
  { let n = 0, pics = 0, margin = Infinity;
    for (const st of states) for (let d = 0; d < 8; d++) for (let i = 0; i < G.ROCK.frames; i++) { const im = G.render(d, Object.assign({}, st, G.rock(i))); pics++; n += border(im, W, H);
      let x0 = W, y0 = H, x1 = -1, y1 = -1; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (im[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
      margin = Math.min(margin, x0, y0, W - 1 - x1, H - 1 - y1); }
    check('X4 the cell holds her: no opaque pixel on its border', n === 0, pics + ' pictures (' + states.length + ' states x 8 headings x ' + G.ROCK.frames + ' rock frames), ' + n + ' border px; the least clear margin ' + margin + ' px in ' + W + ' x ' + H); }
  // X5
  { const rows = [], bad = [];
    for (const s of G.schemeIds) { const T = G.matsFor(s); let hull = []; for (const st of states) hull = hull.concat(G.faceList(st)); hull = hull.concat(G.doorFaces(0), G.doorFaces(1));
      const hr = new Set(hull.map((f) => T.M[f.mat].ramp)).size, rr = new Set(G.interiorFaces().map((f) => T.M[f.mat].ramp)).size;
      if (hr > 16 || rr > 24) bad.push(s); rows.push(s + ' ' + hr + '+' + rr); }
    check('X5 ramps: hull <= 16, room <= 24', !bad.length, 'hull+room: ' + rows.join(', ')); }
  // X6
  { let diff = 0; for (let d = 0; d < 8; d++) { const a = G.render(d, {}), b = G.render(d, { outline: false }); for (let i = 0; i < a.length; i++) if (a[i] !== b[i]) diff++; }
    check('X6 no keyline: KEYLINE_DEFAULT false, render() is render({ outline: false })', G.KEYLINE_DEFAULT === false && diff === 0, 'KEYLINE_DEFAULT ' + G.KEYLINE_DEFAULT + ', ' + diff + ' bytes differ over 8 headings'); }
  lines.push(fails.length ? 'RESULT: ' + fails.length + ' of 6 checks FAIL (' + h.hull + ')' : 'RESULT: all 6 checks pass (' + h.hull + ')');
  return { lines, fails };
}

const argv = process.argv.slice(2), hi = argv.indexOf('--hull'), only = hi >= 0 ? argv[hi + 1] : null;
const out = ['# extra-checks.mjs on plain Node ' + process.version + ', no network; ' + allowed.size + ' tones allowed (master palette + ' + FLEET.length + ' fleet rigs + ' + ADDITIONS.length + ' additions)'];
let fails = 0, n = 0;
for (const h of HULLS) { if (only && h.hull !== only) continue; if (!fs.existsSync(path.join(KIT, 'hull-rigs', h.rig))) { out.push('', '# ' + h.rig + ': no rig'); continue; }
  const r = checkHull(h); out.push(...r.lines); fails += r.fails.length; n += 6; }
out.push('', fails ? 'RESULT: ' + fails + ' of ' + n + ' checks FAIL' : 'RESULT: all ' + n + ' checks pass');
console.log(out.join('\n')); if (fails) process.exitCode = 1;
