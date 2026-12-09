#!/usr/bin/env node
// Boat wear: grime, finish and paint drawn over a hull rig's own faces (docs/art/boat-wear-and-upkeep.md).
//
//   node tools/rig-recipes/boat-wear.mjs                       # every check, both boats; exits non-zero on a refusal
//   node tools/rig-recipes/boat-wear.mjs --base main           # also: without opts.wear, every render is byte-identical to <rev>
//   node tools/rig-recipes/boat-wear.mjs --boat dory           # one boat
//   node tools/rig-recipes/boat-wear.mjs --sheets <dir>        # also write the proof sheets (1x and 4x nearest-neighbour)
//   node tools/rig-recipes/boat-wear.mjs --json                # the measurements, machine-readable
//
// WHAT IT HOLDS THE RIGS TO
//   block      the shared wear block is the same text in every rig that carries it
//   base       (with --base) render, face list and paint table without opts.wear are byte-identical to <rev>
//   clean      wear at every clean step draws what no wear draws. The only pixels allowed to move are NEAR-TIES:
//              where the plain render's winning face sits within the mark's lift in front of the mark's parent, so the
//              plain render resolves the pixel by less than that (read off opts.zbuf). A mark stands WEAR.lift (0.3 mm)
//              off its parent along the parent's normal, which is lift / cos(a) along a view ray meeting the face at a;
//              the bound is taken at a = 60 deg (2 x lift), past which a face is a grazing sliver
//   tables     every scheme x every condition: slots in the published order, the old slots first and unmoved, 16 at
//              most; every ramp keeps its length, runs dark to light, and every tone is on the palette pool (a tone
//              of some scheme's own table, or the master palette)
//   shapes     every mark at the worst condition, all 8 headings, every build: each connected piece holds a 3x3
//              block of its own pixels (no dot, no 1-2 px sliver). The block may follow the slope of the surface it
//              lies on: three adjacent columns, each holding three of the piece's pixels, the run stepping at most one
//              pixel from column to column and always the same way (or the same with rows and columns swapped). A
//              hull side seen from a three-quarter heading is a strip sloping ~35 degrees and 6-10 px tall, and a mark
//              3 px tall along it is a shape, not a sliver; an upright 3x3 cannot sit in it. Marks that share a group (one film laid over two
//              slots, such as weed over the hull and over a stripe) are measured as one, and must carry one identical
//              flat tone wherever they show
//   outline    the alpha mask at the worst condition equals the clean one: wear never changes the silhouette
//   steps      neighbouring steps of a track differ on screen at the three-quarter heading (SE) in every scheme
//
// None of this runs Unity. The rigs run in node's own V8, read verbatim (README.md).
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { encodePng } from './lib/png.mjs';

const REPO = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const RIGS = 'docs/art/rigs';
const BOATS = [
  { key: 'lobster', rig: 'lobsterBoatIsoRig.js', global: 'LobsterBoatIso', schemeKey: 'paint', builds: [{}],
    gridSchemes: ['gelcoat', 'harbour'] },
  { key: 'dory', rig: 'doryIsoRig.js', global: 'DoryIso', schemeKey: 'scheme', builds: [{}, { build: 'motor' }],
    gridSchemes: ['pine-tar', 'dory-buff'] },
  { key: 'mussel_boat', rig: 'musselBoatIsoRig.js', global: 'MusselBoatIso', schemeKey: 'scheme', builds: [{}],
    gridSchemes: ['island-white', 'strait-blue'] },
  { key: 'oyster_skiff', rig: 'oysterSkiffIsoRig.js', global: 'OysterSkiffIso', schemeKey: 'scheme', builds: [{}],
    gridSchemes: ['shore-white', 'bay-green'] },
  { key: 'lease_scow', rig: 'leaseScowIsoRig.js', global: 'LeaseScowIso', schemeKey: 'scheme', builds: [{}],
    gridSchemes: ['lease-grey', 'oxide-red'] },
  { key: 'landing', rig: 'landingCraftIsoRig.js', global: 'LandingCraftIso', schemeKey: 'scheme', builds: [{}],
    gridSchemes: ['gulf-blue', 'rust-red'] },
  { key: 'purse_seiner', rig: 'purseSeinerIsoRig.js', global: 'PurseSeinerIso', schemeKey: 'scheme', builds: [{}],
    gridSchemes: ['spruce-green', 'tar-black'] },
  { key: 'scallop_dragger', rig: 'scallopDraggerIsoRig.js', global: 'ScallopDraggerIso', schemeKey: 'scheme', builds: [{}],
    gridSchemes: ['fundy-blue', 'tar-black'] },
];
const BLOCK_START = '  // ==== BOAT WEAR — shared block', BLOCK_END = '  // ==== END BOAT WEAR';
const SE = 3;                                   // order N NE E SE S SW W NW: SE is the three-quarter bow view
const STEP_MIN_PX = 24, STEP_MIN_DE = 0.02;     // a step "reads" at SE: this many pixels move, by this mean OKLab distance
const SHEARS = [[0, 0, 0], [0, 0, 1], [0, 1, 1], [0, 1, 2], [0, 0, -1], [0, -1, -1], [0, -1, -2]];   // a 3x3 block, upright or following a slope

const args = process.argv.slice(2);
const opt = (k) => { const i = args.indexOf(k); return i < 0 ? null : (args[i + 1] ?? ''); };
const JSON_OUT = args.includes('--json'), BASE = opt('--base'), SHEETS = opt('--sheets'), ONLY = opt('--boat');
const read = (rel) => fs.readFileSync(path.join(REPO, rel), 'utf8');
const log = (...a) => { if (!JSON_OUT) console.log(...a); };

function load(src) { const c = {}; c.globalThis = c; vm.createContext(c); vm.runInContext(src, c); return c; }
const fresh = (boat) => load(read(`${RIGS}/${boat.rig}`))[boat.global];
const schemesOf = (G) => G.PAINTS.map((p) => p.id);
const optsOf = (boat, scheme, build, more) => Object.assign({ [boat.schemeKey]: scheme }, build, more || {});

// ---- colour ----
function lab(h) { const c = [1, 3, 5].map((i) => { const u = parseInt(h.slice(i, i + 2), 16) / 255; return u <= 0.04045 ? u / 12.92 : Math.pow((u + 0.055) / 1.055, 2.4); });
  const l = Math.cbrt(0.4122214708 * c[0] + 0.5363325363 * c[1] + 0.0514459929 * c[2]), m = Math.cbrt(0.2119034982 * c[0] + 0.6806995451 * c[1] + 0.1073969566 * c[2]),
    s = Math.cbrt(0.0883024619 * c[0] + 0.2817188376 * c[1] + 0.6299787005 * c[2]);
  return [0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s, 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s, 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s]; }
const hexAt = (im, i) => '#' + [im[i], im[i + 1], im[i + 2]].map((v) => v.toString(16).padStart(2, '0')).join('');
const same = (a, b, i) => a[i] === b[i] && a[i + 1] === b[i + 1] && a[i + 2] === b[i + 2] && a[i + 3] === b[i + 3];

// every condition a boat can be in: the cross product of the track steps
function conditions(model) { let out = [{}];
  for (const t of model.order) { const n = model.tracks[t].steps.length, next = [];
    for (const c of out) for (let s = 0; s < n; s++) next.push(Object.assign({}, c, { [t]: s })); out = next; }
  return out; }
const worstOf = (model) => Object.fromEntries(model.order.map((t) => [t, model.tracks[t].steps.length - 1]));
const groupsOf = (model) => { const g = {}; for (const m of model.marks) if (m.group) (g[m.group] ||= []).push(m); return Object.values(g); };
const tracksWithSlots = (model) => model.order.filter((t) => Object.values(model.own).includes(t) || model.marks.some((m) => m.track === t));

const report = { boats: {}, failures: [] };
const fail = (boat, what, msg) => { report.failures.push({ boat, what, msg }); log(`  ✗ ${what}: ${msg}`); };

// ---- block ----
function blockOf(rel) { const s = read(rel).replace(/\r\n/g, '\n'), a = s.indexOf(BLOCK_START), b = s.indexOf(BLOCK_END);
  if (a < 0 || b < 0) throw new Error(`${rel}: no shared wear block`); return s.slice(a, s.indexOf('\n', b) + 1); }
{ const blocks = BOATS.map((b) => blockOf(`${RIGS}/${b.rig}`)), ok = blocks.every((x) => x === blocks[0]);
  report.block = { identical: ok, lines: blocks[0].split('\n').length - 1 };
  log(`block   ${ok ? 'identical' : 'DIFFERS'} across ${BOATS.map((b) => b.rig).join(', ')} (${report.block.lines} lines)`);
  if (!ok) report.failures.push({ boat: '*', what: 'block', msg: 'the shared wear block differs between rigs' }); }

for (const boat of BOATS) {
  if (ONLY && boat.key !== ONLY) continue;
  log(`\n== ${boat.key} (${boat.rig})`);
  const G = fresh(boat), M = G.WEAR, schemes = schemesOf(G), R = (report.boats[boat.key] = {});
  const N = G.W * G.H, worst = worstOf(M), active = tracksWithSlots(M);
  R.slots = { before: M.slotsBefore, after: M.slotsAfter, order: M.slots, limit: 16 };
  log(`slots   ${M.slotsBefore} -> ${M.slotsAfter} of 16: ${M.slots.join(' ')}`);
  if (M.slotsAfter > 16) fail(boat.key, 'slots', `${M.slotsAfter} slots, over the shader's 16`);

  // ---- base ----
  if (BASE != null) {
    const H = load(execFileSync('git', ['show', `${BASE}:${RIGS}/${boat.rig}`], { cwd: REPO, maxBuffer: 1 << 26 }).toString())[boat.global];
    let n = 0, px = 0;
    for (const sc of schemes) for (const b of boat.builds) for (let d = 0; d < 8; d++) {
      const A = G.render(d, optsOf(boat, sc, b)), B = H.render(d, optsOf(boat, sc, b)); n++;
      for (let i = 0; i < A.length; i += 4) if (!same(A, B, i)) px++; }
    const lists = [];
    if (G.faceList) for (const b of boat.builds) lists.push(JSON.stringify(G.faceList(b)) === JSON.stringify(H.faceList(b)));
    if (G.faces) lists.push(JSON.stringify(G.faces()) === JSON.stringify(H.faces()));
    if (G.matsFor && H.matsFor) for (const sc of schemes) lists.push(JSON.stringify(G.matsFor(sc)) === JSON.stringify(H.matsFor(sc)));
    if (G.geometry) lists.push(JSON.stringify(G.geometry()) === JSON.stringify(H.geometry()));
    R.base = { rev: BASE, renders: n, differingPx: px, listsIdentical: lists.every(Boolean) };
    log(`base    vs ${BASE}: ${n} renders, ${px} px differ; face list / table / geometry ${R.base.listsIdentical ? 'identical' : 'DIFFER'}`);
    if (px || !R.base.listsIdentical) fail(boat.key, 'base', `without opts.wear the rig no longer matches ${BASE}`);
  }

  // ---- clean ----
  { let n = 0, moved = 0, ties = 0, worstDz = 0;
    for (const sc of schemes) for (const b of boat.builds) for (let d = 0; d < 8; d++) {
      const za = new Float32Array(N), zb = new Float32Array(N);
      const A = G.render(d, optsOf(boat, sc, b, { zbuf: za })), B = G.render(d, optsOf(boat, sc, b, { wear: {}, zbuf: zb })); n++;
      for (let i = 0; i < A.length; i += 4) if (!same(A, B, i)) { moved++; const dz = za[i / 4] - zb[i / 4];
        if (dz > 0 && dz <= 2 * M.lift + 1e-6) { ties++; worstDz = Math.max(worstDz, dz); } } }
    R.clean = { renders: n, movedPx: moved, nearTies: ties, worstTieMetres: worstDz };
    log(`clean   ${n} renders: ${moved} px move${moved ? `, ${ties} of them near-ties (the plain render's winner within ${(worstDz * 1000).toFixed(2)} mm of the mark along the ray; the lift is ${(M.lift * 1000).toFixed(1)} mm along the normal)` : ''}`);
    if (moved !== ties) fail(boat.key, 'clean', `${moved - ties} px move at a clean condition that are not near-ties`); }

  // ---- tables ----
  { const pool = new Set(M.palette.map((h) => h.toLowerCase()));
    const clean = {}; for (const sc of schemes) { const T = G.wearMats(sc, {}).MATS; clean[sc] = T; for (const k in T) for (const c of T[k].ramp) pool.add(c.toLowerCase()); }
    const conds = conditions(M); let tables = 0, bad = [];
    for (const sc of schemes) for (const cond of conds) { const T = G.wearMats(sc, cond).MATS, keys = Object.keys(T); tables++;
      if (keys.join() !== M.slots.join()) bad.push(`${sc} ${JSON.stringify(cond)}: slots ${keys.join(' ')}`);
      for (const k of keys) { const r = T[k].ramp;
        if (r.length !== clean[sc][k].ramp.length) bad.push(`${sc} ${k}: ramp length ${r.length}, clean ${clean[sc][k].ramp.length}`);
        for (let i = 0; i < r.length; i++) { if (!pool.has(r[i].toLowerCase())) bad.push(`${sc} ${k}: ${r[i]} off the pool`);
          if (i && lab(r[i])[0] < lab(r[i - 1])[0] - 1e-9) bad.push(`${sc} ${k}: step ${i} darker than step ${i - 1}`); } }
      for (const g of groupsOf(M)) { const on = g.filter((m) => (cond[m.track] ?? 0) >= M.tracks[m.track].steps.indexOf(m.from));
        const tones = new Set(on.flatMap((m) => T[m.mat].ramp.map((c) => c.toLowerCase())));
        if (on.length && tones.size !== 1) bad.push(`${sc} ${JSON.stringify(cond)}: group ${on[0].group} is not one flat tone (${[...tones].join(' ')})`); } }
    bad = [...new Set(bad)];
    R.tables = { schemes: schemes.length, conditions: conds.length, tables, pool: pool.size, problems: bad.slice(0, 20) };
    log(`tables  ${tables} tables (${schemes.length} schemes x ${conds.length} conditions): ${bad.length ? bad.length + ' problems' : 'slots in order, lengths kept, dark->light, every tone on the ' + pool.size + '-tone pool'}`);
    if (bad.length) fail(boat.key, 'tables', bad.slice(0, 5).join('; ')); }

  // ---- shapes ---- (a fresh rig: the probe repaints the marks in the rig's own table cache)
  { const P = fresh(boat), PAL = ['#ff00ff', '#00ff00', '#ff8000', '#00ffff', '#ffff00', '#8000ff'];
    const T = P.wearMats(P.defaultScheme || P.defaultPaint, worst), keyOf = (m) => m.group || m.mat;
    const marks = [...new Set(M.marks.map(keyOf))];   // a group is measured as one
    M.marks.forEach((m) => { const i = marks.indexOf(keyOf(m)); T.MATS[m.mat] = Object.assign({}, T.MATS[m.mat], { ramp: T.MATS[m.mat].ramp.map(() => PAL[i]), dith: 0 }); });
    const out = {};
    for (const b of boat.builds) for (let d = 0; d < 8; d++) {
      const im = P.render(d, optsOf(boat, P.defaultScheme || P.defaultPaint, b, { wear: worst, flat: true, outline: false }));
      marks.forEach((m, mi) => { const want = PAL[mi], mask = new Uint8Array(N);
        for (let p = 0; p < N; p++) if (im[p * 4 + 3] && hexAt(im, p * 4) === want) mask[p] = 1;
        const core = new Uint8Array(N), at = (x, y) => x >= 0 && y >= 0 && x < G.W && y < G.H && mask[y * G.W + x];
        for (let y = 0; y < G.H; y++) for (let x = 0; x < G.W; x++) if (mask[y * G.W + x]) for (const o of SHEARS) for (const tr of [0, 1]) {
          let ok = 1; for (let c = 0; c < 3 && ok; c++) for (let r = 0; r < 3; r++) { const u = c, v = o[c] + r;
            if (!(tr ? at(x + v, y + u) : at(x + u, y + v))) { ok = 0; break; } }
          if (ok) for (let c = 0; c < 3; c++) for (let r = 0; r < 3; r++) { const u = c, v = o[c] + r; core[tr ? (y + u) * G.W + x + v : (y + v) * G.W + x + u] = 1; } }
        const seen = new Uint8Array(N); let pieces = 0, badPieces = 0, px = 0; const boxes = [];
        for (let p = 0; p < N; p++) if (mask[p] && !seen[p]) { pieces++; let hasCore = 0; const st = [p]; seen[p] = 1; const bb = [G.W, G.H, -1, -1];
          while (st.length) { const q = st.pop(); px++; if (core[q]) hasCore = 1; const qx = q % G.W, qy = (q / G.W) | 0;
            bb[0] = Math.min(bb[0], qx); bb[1] = Math.min(bb[1], qy); bb[2] = Math.max(bb[2], qx); bb[3] = Math.max(bb[3], qy);
            for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const nx = qx + dx, ny = qy + dy;
              if (nx < 0 || ny < 0 || nx >= G.W || ny >= G.H) continue; const r = ny * G.W + nx; if (mask[r] && !seen[r]) { seen[r] = 1; st.push(r); } } }
          if (!hasCore) { badPieces++; boxes.push(`${bb[0]},${bb[1]} ${bb[2] - bb[0] + 1}x${bb[3] - bb[1] + 1}`); } }
        const o = (out[m] ||= { pieces: 0, bad: 0, px: [], where: [] }); o.pieces += pieces; o.bad += badPieces; o.px.push(px);
        if (badPieces) o.where.push(`${b.build || 'base'}/${G.order[d]}:${badPieces} [${boxes.join('; ')}]`); }); }
    R.shapes = out;
    for (const m of marks) { const o = out[m];
      log(`shapes  ${m.padEnd(6)} px per heading ${o.px.join(' ')}; pieces without a 3x3 core: ${o.bad}${o.bad ? ' (' + o.where.join(' ') + ')' : ''}`);
      if (o.bad) fail(boat.key, 'shapes', `${m}: ${o.bad} pieces under 3x3 (${o.where.join(' ')})`); } }

  // ---- outline ----
  { let n = 0, px = 0;
    for (const sc of schemes) for (const b of boat.builds) for (let d = 0; d < 8; d++) {
      const A = G.render(d, optsOf(boat, sc, b, { wear: {}, flat: true, outline: false })), B = G.render(d, optsOf(boat, sc, b, { wear: worst, flat: true, outline: false })); n++;
      for (let i = 3; i < A.length; i += 4) if ((A[i] > 0) !== (B[i] > 0)) px++; }
    R.outline = { renders: n, differingPx: px };
    log(`outline ${n} renders, clean vs worst alpha: ${px} px differ`);
    if (px) fail(boat.key, 'outline', `${px} px of silhouette change between clean and worst`); }

  // ---- steps ----
  { const S = {};
    for (const t of M.order) { const steps = M.tracks[t].steps; S[t] = { slots: active.includes(t), pairs: [] };
      if (!S[t].slots) { log(`steps   ${t.padEnd(6)} no slot on this boat: the track is carried in data, nothing is drawn`); continue; }
      for (let s = 1; s < steps.length; s++) { const weak = []; let minPx = Infinity, minDe = Infinity;
        for (const sc of schemes) {
          const A = G.render(SE, optsOf(boat, sc, {}, { wear: { [t]: s - 1 }, flat: true, outline: false })), B = G.render(SE, optsOf(boat, sc, {}, { wear: { [t]: s }, flat: true, outline: false }));
          let px = 0, de = 0; for (let i = 0; i < A.length; i += 4) if (!same(A, B, i) && A[i + 3] && B[i + 3]) { px++; const a = lab(hexAt(A, i)), b = lab(hexAt(B, i)); de += Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2]); }
          de = px ? de / px : 0; minPx = Math.min(minPx, px); minDe = Math.min(minDe, de);
          if (px < STEP_MIN_PX || de < STEP_MIN_DE) weak.push(`${sc}(${px}px,${de.toFixed(3)})`); }
        S[t].pairs.push({ from: steps[s - 1], to: steps[s], minPx, minDe, weakIn: weak });
        log(`steps   ${t.padEnd(6)} ${steps[s - 1]} -> ${steps[s]}: at SE at least ${minPx} px move, mean dE >= ${minDe.toFixed(3)}${weak.length ? `; weak in ${weak.length}/${schemes.length}: ${weak.join(' ')}` : ''}`);
        if (weak.length === schemes.length) fail(boat.key, 'steps', `${t} ${steps[s - 1]} -> ${steps[s]} does not read in any scheme`); } }
    R.steps = S; }
}

// ---- proof sheets ----
if (SHEETS != null) {
  const dir = path.resolve(REPO, SHEETS); fs.mkdirSync(dir, { recursive: true });
  const SEA = '#1e3a4c', INK = '#e8eef0', DIM = '#6e7a80';   // master palette: deep water, paper white, slate
  const rgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
  // a 3x5 pixel font: enough for the labels (A-Z 0-9 and a few marks)
  const F = { A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100',
    G: '011100101101011', H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111',
    M: '101111111101101', N: '110101101101101', O: '010101101101010', P: '110101110100100', Q: '010101101111011', R: '110101110101101',
    S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101', X: '101101010101101',
    Y: '101101010010010', Z: '111001010100111', 0: '111101101101111', 1: '010110010010111', 2: '110001010100111', 3: '110001010001110',
    4: '101101111001001', 5: '111100110001110', 6: '011100111101111', 7: '111001010010010', 8: '111101111101111', 9: '111101111001110',
    '-': '000000111000000', '/': '001001010100100', '.': '000000000000010', ':': '000010000010000', ' ': '000000000000000', '>': '100010001010100' };
  class Sheet { constructor(w, h) { this.w = w; this.h = h; this.px = new Uint8ClampedArray(w * h * 4); const c = rgb(SEA);
      for (let i = 0; i < w * h; i++) { this.px[i * 4] = c[0]; this.px[i * 4 + 1] = c[1]; this.px[i * 4 + 2] = c[2]; this.px[i * 4 + 3] = 255; } }
    blit(im, W, box, x0, y0) { for (let y = box.y0; y <= box.y1; y++) for (let x = box.x0; x <= box.x1; x++) { const si = (y * W + x) * 4; if (!im[si + 3]) continue;
        const dx = x0 + x - box.x0, dy = y0 + y - box.y0; if (dx < 0 || dy < 0 || dx >= this.w || dy >= this.h) continue; const di = (dy * this.w + dx) * 4;
        this.px[di] = im[si]; this.px[di + 1] = im[si + 1]; this.px[di + 2] = im[si + 2]; } }
    text(s, x, y, hex) { const c = rgb(hex || INK); let cx = x;
      for (const ch of String(s).toUpperCase()) { const g = F[ch] || F[' '];
        for (let r = 0; r < 5; r++) for (let q = 0; q < 3; q++) if (g[r * 3 + q] === '1') { const px = cx + q, py = y + r; if (px < this.w && py < this.h) { const i = (py * this.w + px) * 4; this.px[i] = c[0]; this.px[i + 1] = c[1]; this.px[i + 2] = c[2]; } }
        cx += 4; } }
    write(stem) { fs.writeFileSync(path.join(dir, `${stem}.png`), encodePng(this.px, this.w, this.h));
      const K = 4, big = new Uint8ClampedArray(this.w * K * this.h * K * 4);
      for (let y = 0; y < this.h * K; y++) for (let x = 0; x < this.w * K; x++) { const s = ((y / K | 0) * this.w + (x / K | 0)) * 4, d = (y * this.w * K + x) * 4;
        big[d] = this.px[s]; big[d + 1] = this.px[s + 1]; big[d + 2] = this.px[s + 2]; big[d + 3] = 255; }
      fs.writeFileSync(path.join(dir, `${stem}-4x.png`), encodePng(big, this.w * K, this.h * K)); log(`sheet   ${path.relative(REPO, path.join(dir, stem))}.png (+ -4x) ${this.w}x${this.h}`); } }
  const boxOf = (ims, W, H) => { let x0 = W, y0 = H, x1 = -1, y1 = -1;
    for (const im of ims) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (im[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
    return { x0, y0, x1, y1, w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
  const PAD = 6, LAB = 34, TOP = 18;
  for (const boat of BOATS) { if (ONLY && boat.key !== ONLY) continue;
    const G = fresh(boat), M = G.WEAR, active = tracksWithSlots(M), worst = worstOf(M), clean = {};
    const proof = (sc, d, cond, b) => G.render(d, optsOf(boat, sc, b || {}, { wear: cond, flat: true, outline: false }));
    // 1. the track x step grid, one per grid scheme, at SE: each row moves one track, the rest stay clean
    for (const sc of boat.gridSchemes) { const cells = [];
      for (const t of active) M.tracks[t].steps.forEach((_, s) => cells.push({ t, s, im: proof(sc, SE, { [t]: s }) }));
      const box = boxOf(cells.map((c) => c.im), G.W, G.H), cols = Math.max(...active.map((t) => M.tracks[t].steps.length));
      const sh = new Sheet(LAB + cols * (box.w + PAD) + PAD, TOP + active.length * (box.h + PAD + 8) + PAD);
      sh.text(`${boat.key} ${sc} - SE - one track per row, the others clean`, PAD, 4);
      active.forEach((t, r) => { const y = TOP + r * (box.h + PAD + 8); sh.text(t, PAD, y + 8 + box.h / 2 - 2 | 0);
        M.tracks[t].steps.forEach((name, s) => { const x = LAB + s * (box.w + PAD); sh.text(name, x, y, DIM);
          sh.blit(cells.find((c) => c.t === t && c.s === s).im, G.W, box, x, y + 8); }); });
      sh.write(`${boat.key}-grid-${sc}`); }
    // 2. cleanest and worst at all 8 headings, default scheme
    { const sc = G.defaultScheme || G.defaultPaint, rows = [['clean', clean], ['worst', worst]], ims = [];
      for (const [, cond] of rows) for (let d = 0; d < 8; d++) ims.push(proof(sc, d, cond));
      const box = boxOf(ims, G.W, G.H), sh = new Sheet(LAB + 8 * (box.w + PAD) + PAD, TOP + 2 * (box.h + PAD + 8) + PAD);
      sh.text(`${boat.key} ${sc} - cleanest and worst - 8 headings`, PAD, 4);
      rows.forEach(([name], r) => { const y = TOP + r * (box.h + PAD + 8); sh.text(name, PAD, y + 8 + box.h / 2 - 2 | 0);
        for (let d = 0; d < 8; d++) { const x = LAB + d * (box.w + PAD); sh.text(G.order[d], x, y, DIM); sh.blit(ims[r * 8 + d], G.W, box, x, y + 8); } });
      sh.write(`${boat.key}-headings`); }
    // 3. the harbour line-up: six lobsters, six schemes, six conditions
    if (boat.key === 'lobster') {
      const LINE = [ ['gelcoat', {}, SE, 'NEW OFF THE YARD'], ['harbour', { grime: 1, finish: 1 }, 5, 'KEPT'], ['spruce', { grime: 2, finish: 1, paint: 1 }, SE, 'WORKED HARD'],
        ['ochre', { finish: 1, paint: 1 }, 5, 'SCRUBBED - PAINT WORN'], ['buff', { grime: 3, finish: 2, paint: 1 }, SE, 'LEFT ON THE MOORING'], ['tarblack', worst, 5, 'NEGLECTED'] ];
      const ims = LINE.map(([sc, cond, d]) => proof(sc, d, cond)), box = boxOf(ims, G.W, G.H), cols = 3;
      const sh = new Sheet(PAD + cols * (box.w + PAD), TOP + 2 * (box.h + PAD + 8) + PAD);
      sh.text('harbour line-up - six lobster boats', PAD, 4);
      LINE.forEach(([sc, , , label], i) => { const x = PAD + (i % cols) * (box.w + PAD), y = TOP + (i / cols | 0) * (box.h + PAD + 8);
        sh.text(`${sc} ${label}`, x, y, DIM); sh.blit(ims[i], G.W, box, x, y + 8); });
      sh.write('harbour-lineup'); } }
}

if (JSON_OUT) console.log(JSON.stringify(report, null, 1));
else log(report.failures.length ? `\n${report.failures.length} refusal(s)` : '\nall checks pass');
process.exit(report.failures.length ? 1 : 0);
