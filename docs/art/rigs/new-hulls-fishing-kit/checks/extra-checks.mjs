#!/usr/bin/env node
// extra-checks.mjs: the art rules a layout checker does not look at, for the two hulls of this kit. Plain Node.
//
//   node docs/art/rigs/new-hulls-fishing-kit/checks/extra-checks.mjs            # both hulls
//   node docs/art/rigs/new-hulls-fishing-kit/checks/extra-checks.mjs --hull purse_seiner
//
// E1  every tone a scheme can paint is on the master palette, on a ramp an existing fleet rig already paints with,
//     or on the ADDITIONS list below (each with its reason; the same list is in the README)
// E2  no paint has dith > 0, hull or room, in any scheme; KEYLINE_DEFAULT is false; BAYER is still exported
// E3  every colour that reaches a picture (every scheme x 8 headings, every cutaway key) is a tone of E1
// E4  no isolated pixel: an opaque pixel with no neighbour of its own colour among the 8 round it, and no
//     one-pixel hole (a transparent pixel with 8 opaque neighbours); every heading, every gear state, every cut key
// E5  the cell: every heading x every rock frame x the tallest gear state fits with no opaque pixel on the border
// E6  ramp counts: the hull paints with at most 16 ramps, the room with at most 24
import fs from 'node:fs';
import path from 'node:path';
import { ROOT, DIRS, HULLS, loadRig, rigFile } from './proofs.mjs';

// tones that are neither on the master palette nor on a fleet ramp: [hex, reason]. Empty: the hulls reuse fleet ramps.
export const ADDITIONS = [];

const FLEET = [['docs/art/rigs/sideDraggerIsoRig.js', 'SideDraggerIso'], ['docs/art/rigs/sternTrawlerIsoRig.js', 'SternTrawlerIso'],
  ['docs/art/rigs/capeIslanderIsoRig.js', 'CapeIslanderIso'], ['docs/art/rigs/lobsterBoatIsoRig.js', 'LobsterBoatIso'], ['docs/art/rigs/doryIsoRig.js', 'DoryIso']];
const HEX = /^#[0-9a-f]{6}$/i;
function tonesOf(o, out, depth) { out = out || new Set(); depth = depth || 0; if (depth > 7 || o == null) return out;
  if (typeof o === 'string') { if (HEX.test(o)) out.add(o.toLowerCase()); return out; }
  if (typeof o !== 'object' || ArrayBuffer.isView(o)) return out;
  if (Array.isArray(o)) { if (o.length > 4096) return out; for (const v of o) tonesOf(v, out, depth + 1); return out; }
  for (const k of Object.keys(o)) { let v; try { v = o[k]; } catch (e) { continue; } if (typeof v !== 'function') tonesOf(v, out, depth + 1); }
  return out; }
function master() { const s = new Set(); const t = fs.readFileSync(path.join(ROOT, 'Assets/_Project/Art/Palette/HiddenHarbours-Master.gpl'), 'utf8');
  for (const l of t.split(/\r?\n/)) { const m = l.match(/^\s*(\d+)\s+(\d+)\s+(\d+)\b/); if (m) s.add('#' + [1, 2, 3].map((i) => (+m[i]).toString(16).padStart(2, '0')).join('')); } return s; }
function fleet() { const s = new Set();
  for (const [f, sym] of FLEET) { const G = loadRig(path.join(ROOT, f), sym); tonesOf(G, s);
    const ids = G.hullIds || (G.HULLS ? G.HULLS.map((h) => h.id || h) : [G.defaultHull || G.id]);
    for (const id of ids) for (const sc of [undefined].concat(G.schemeIds || [])) { try { tonesOf(G.matsFor(id, sc), s); } catch (e) { /* a rig with another signature */ }
      try { const b = G.byId(id); tonesOf(b.matsFor(sc), s); } catch (e) { /* same */ } } }
  return s; }
const hexAt = (d, i) => '#' + [d[i], d[i + 1], d[i + 2]].map((v) => v.toString(16).padStart(2, '0')).join('');
function isolated(d, W, H) { let lone = 0, holes = 0, first = null;
  for (let y = 1; y < H - 1; y++) for (let x = 1; x < W - 1; x++) { const i = (y * W + x) * 4;
    if (d[i + 3]) { let same = false;
      for (let dy = -1; dy <= 1 && !same; dy++) for (let dx = -1; dx <= 1; dx++) { if (!dx && !dy) continue; const j = i + (dy * W + dx) * 4;
        if (d[j + 3] && d[j] === d[i] && d[j + 1] === d[i + 1] && d[j + 2] === d[i + 2]) { same = true; break; } }
      if (!same) { lone++; if (!first) first = [x, y, hexAt(d, i)]; } }
    else { let n = 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if ((dx || dy) && d[i + (dy * W + dx) * 4 + 3]) n++; if (n === 8) { holes++; if (!first) first = [x, y, 'hole']; } } }
  return { lone, holes, first }; }

function run(h, allowed) { const G = loadRig(rigFile(h), h.sym), B = G.byId(h.hull), W = B.W, H = B.H; let fail = 0;
  const out = (ok, id, msg) => { if (!ok) fail++; console.log((ok ? 'PASS ' : 'FAIL ') + id + ' ' + msg); };
  const schemes = B.schemeIds, keys = h.keys || ['deck', 'house', 'bridge', 'below'];
  // E1, E2, E6
  const bad = new Map(); let dith = 0, hullRamps = 0, roomRamps = 0;
  for (const sc of schemes) { const m = B.matsFor ? G.matsFor(h.hull, sc) : null; const hr = new Set(), rr = new Set();
    const room = new Set(m.roomMats || []);
    for (const k of Object.keys(m.MATS)) { const p = m.MATS[k]; if (p.dith > 0) dith++; if (p.ramp) (room.has(k) ? rr : hr).add(p.ramp.join(',')); }
    for (const t of tonesOf(m)) if (!allowed.has(t)) bad.set(t, sc);
    hullRamps = Math.max(hullRamps, hr.size); roomRamps = Math.max(roomRamps, rr.size); }
  out(bad.size === 0, 'E1', 'tones of ' + schemes.length + ' schemes on the master palette, a fleet ramp or the additions list' + (bad.size ? ': off ' + [...bad].slice(0, 12).map((b) => b.join(' in ')).join(', ') : ' (' + ADDITIONS.length + ' additions)'));
  out(dith === 0 && G.KEYLINE_DEFAULT === false && !!G.BAYER, 'E2', 'paints with dith > 0: ' + dith + '; KEYLINE_DEFAULT ' + G.KEYLINE_DEFAULT + '; BAYER ' + (G.BAYER ? 'exported' : 'missing'));
  // E3
  const offPic = new Map(); const seen = (d, where) => { for (let i = 0; i < d.length; i += 4) if (d[i + 3]) { const t = hexAt(d, i); if (!allowed.has(t) && !offPic.has(t)) offPic.set(t, where); } };
  for (const sc of schemes) for (let dir = 0; dir < 8; dir++) seen(B.render(dir, { scheme: sc }), sc + ' ' + DIRS[dir]);
  for (const k of keys) for (let dir = 0; dir < 8; dir++) seen(B.renderCut(dir, k, {}), 'cut ' + k + ' ' + DIRS[dir]);
  out(offPic.size === 0, 'E3', 'colours in the pictures (' + schemes.length + ' schemes x 8 headings, ' + keys.length + ' cut keys x 8): ' + (offPic.size ? 'off ' + [...offPic].slice(0, 12).map((b) => b.join(' at ')).join(', ') : 'all on the list'));
  // E4
  const rows = []; let tot = 0; const one = (label, f) => { const per = []; for (let dir = 0; dir < 8; dir++) { const r = isolated(f(dir), W, H); per.push(r.lone + r.holes); tot += r.lone + r.holes;
    if ((r.lone || r.holes) && rows.length < 6) rows.push(label + ' ' + DIRS[dir] + ' first at ' + r.first.join(',')); } return label + ' ' + per.join(' '); };
  const lines = [one('default', (dir) => B.render(dir, {}))];
  for (const [label, st] of h.gear) lines.push(one(label.toLowerCase(), (dir) => B.render(dir, st)));
  for (const k of keys) lines.push(one('cut ' + k, (dir) => B.renderCut(dir, k, {})));
  out(tot === 0, 'E4', 'isolated pixels and one-pixel holes, N..NW: ' + lines.join('; ') + (rows.length ? ' | ' + rows.join(' | ') : ''));
  // E5
  let edge = 0, bb = [1e9, 1e9, -1, -1]; const frames = G.ROCK.frames;
  for (let dir = 0; dir < 8; dir++) for (let r = 0; r < frames; r++) for (const st of h.tall) { const m = G.rock(r), d = B.render(dir, Object.assign({ roll: m.roll, pitch: m.pitch, heave: m.heave }, st));
    for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (d[(y * W + x) * 4 + 3]) { if (x < bb[0]) bb[0] = x; if (y < bb[1]) bb[1] = y; if (x > bb[2]) bb[2] = x; if (y > bb[3]) bb[3] = y;
      if (!x || !y || x === W - 1 || y === H - 1) edge++; } }
  out(edge === 0, 'E5', 'cell ' + W + ' x ' + H + ': 8 headings x ' + frames + ' rock frames x ' + h.tall.length + ' gear states, opaque border pixels ' + edge + '; bounds x ' + bb[0] + '..' + bb[2] + ', y ' + bb[1] + '..' + bb[3] +
    ' (margins L ' + bb[0] + ' T ' + bb[1] + ' R ' + (W - 1 - bb[2]) + ' B ' + (H - 1 - bb[3]) + ')');
  out(hullRamps <= 16 && roomRamps <= 24, 'E6', 'ramps: hull ' + hullRamps + ' (limit 16), room ' + roomRamps + ' (limit 24)');
  console.log('RESULT: ' + (fail ? fail + ' of 6 extra checks FAIL' : 'all 6 extra checks pass') + ' (' + h.hull + ')\n');
  return fail; }

const argv = process.argv.slice(2), hi = argv.indexOf('--hull'), only = hi >= 0 ? argv[hi + 1] : null;
const allowed = new Set([...master(), ...fleet(), ...ADDITIONS.map((a) => a[0].toLowerCase())]);
console.log('# extra-checks.mjs on plain Node ' + process.version + ': ' + master().size + ' master tones, ' + allowed.size + ' with the fleet ramps and ' + ADDITIONS.length + ' additions');
let fails = 0;
for (const h of HULLS.filter((x) => !only || x.hull === only)) { if (!fs.existsSync(rigFile(h))) { console.log('no rig yet for ' + h.hull); continue; } console.log('## ' + h.hull); fails += run(h, allowed); }
process.exitCode = fails ? 1 : 0;
