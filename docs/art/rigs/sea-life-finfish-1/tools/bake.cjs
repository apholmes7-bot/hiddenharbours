'use strict';
/* Bakes this folder's pictures from Art/finfishRig1.js. Same input, same bytes.
     node tools/bake.cjs                       every fish, every file
     node tools/bake.cjs --only=cod,flounder   these fish
     node tools/bake.cjs --out=<dir>           into another folder
   A fish's three sizes are today's own (Assets/_Project/Art/Fishing/Iso/FishIsoAnchors.json), derived from its
   weight band at full precision, as the game's baker does. */
const fs = require('fs'), path = require('path');
const { host, HERE, ISO } = require('./host.cjs'), PNG = require('./png.cjs');
const arg = (k) => (process.argv.find(a => a.startsWith(k + '=')) || '').slice(k.length + 1) || null;
const today = () => JSON.parse(fs.readFileSync(path.join(ISO, 'FishIsoAnchors.json'), 'utf8'));
function scales(F, A, sp) {
  return A.species[sp].rungs.map((r) => { const m = /\s([0-9.]+)\.\.([0-9.]+) kg$/.exec(r.bandSource), S = F.SPECIES[sp], k = S.len * S.girth * S.girth * 390 * (S.massK || 1);
    const lo = Math.cbrt(+m[1] / k), hi = Math.cbrt(+m[2] / k), s = [lo, (lo + hi) * 0.5, hi][r.index];
    if (Math.abs(s - r.scale) > 5e-7) throw new Error(`${sp} ${r.index}: scale ${s} against the recorded ${r.scale}`); return s; });
}
const SUF = ['_sm', '', '_lg'];
function sheet(X, sp, scale, state) {
  const n = X.STATES[state].n, W = X.CELL.W, H = X.CELL.H, w = n * W, h = 8 * H, out = new Uint8ClampedArray(w * h * 4), key = X.REST[state] ? 'rest' : 'anim';
  for (let d = 0; d < 8; d++) for (let f = 0; f < n; f++) { const c = X.detail(d, { species: sp, [key]: state, frame: f, scale }).rgba; for (let y = 0; y < H; y++) out.set(c.subarray(y * W * 4, (y + 1) * W * 4), ((d * H + y) * w + f * W) * 4); }
  return { w, h, rgba: out };
}
function anchors(F, X, A, list) {
  const out = { rig: 'docs/art/rigs/sea-life-finfish-1/Art/finfishRig1.js', global: 'FishIso2 (wrapped)', cell: A.cell, pivotTopLeft: A.pivotTopLeft, dirs: 8, measuredRigConvention: 'Clockwise', facingsAreCounterClockwise: false,
    _note: 'mouth px are offsets from the pivot, per direction row then per frame column, at that size. Water states only: a caught fish is moved to the grip, so it has none. turn and feed are new; turn columns 0-2 go clockwise, 3-5 the other way.', species: {} };
  for (const sp of list) { const sc = scales(F, A, sp); out.species[sp] = { hold: A.species[sp].hold, rungs: A.species[sp].rungs.map((r, i) => { const q = Object.assign({}, r, { states: {} });
      for (const st of X.STATE_ORDER) { if (X.REST[st]) continue; const s = X.STATES[st]; q.states[st] = { frames: s.n, ms: s.ms, mouth: [] }; for (let d = 0; d < 8; d++) { const row = []; for (let f = 0; f < s.n; f++) row.push(F.mouth(d, { species: sp, anim: st, frame: f, scale: sc[i] })); q.states[st].mouth.push(row); } } return q; }) }; }
  return out;
}
function files(only) {
  const ctx = host(), F = ctx.FishIso2, X = ctx.Finfish1, A = today(), list = X.ORDER.filter(s => !only || only.includes(s)), out = new Map(), png = (w, h, a) => PNG.encode(w, h, a);
  for (const sp of list) { const sc = scales(F, A, sp);
    for (let i = 0; i < 3; i++) for (const st of X.STATE_ORDER) { const s = sheet(X, sp, sc[i], st); out.set(`sheets/Fish_${sp}${SUF[i]}_${st}.png`, png(s.w, s.h, s.rgba)); }
    out.set(`icon-cells/FishIconCell_${sp}.png`, png(64, 80, X.iconCell(sp).rgba));
    ['small', 'large'].forEach((n, i) => out.set(`plates/FishPlate_${sp}_${n}.png`, png(F.PW, F.PH, F.renderPlate(sp, X.PLATE_P[sp][i] / 32))));
    const h = X.heldFaces(sp), one = (o) => JSON.stringify(o); const { faces, eyes, ...head } = h;
    out.set(`held/${sp}.json`, Buffer.from(JSON.stringify(head, null, 1).replace(/\n\}$/, '') + `,\n "eyes": [\n  ${eyes.map(one).join(',\n  ')}\n ],\n "faces": [\n  ${faces.map(one).join(',\n  ')}\n ]\n}\n`)); }
  return out;
}
function anchorsFile(F, X, A, list) { const an = anchors(F, X, A, list); return Buffer.from(JSON.stringify(an, (k, v) => v, 1).replace(/\{\s+"dx": (-?\d+),\s+"dy": (-?\d+)\s+\}/g, '{"dx":$1,"dy":$2}').replace(/\},\s+\{"dx"/g, '},{"dx"') + '\n'); }
// one process a fish; the anchors file is written once, for every fish it is asked for
async function bakeAll(only, dir) {
  const os = require('os'), { execFile } = require('child_process'), list = only || host().Finfish1.ORDER, todo = list.slice(); let n = 0;
  const run = async () => { while (todo.length) { const sp = todo.shift(); const k = await new Promise((ok, no) => execFile(process.execPath, [__filename, `--one=${sp}`, `--out=${dir}`], { maxBuffer: 1 << 24 }, (e, so, se) => e ? no(new Error(se)) : ok(+so))); n += k; } };
  await Promise.all(Array.from({ length: Math.min(os.cpus().length, list.length) }, run));
  const ctx = host(); return n + write(dir, 'FinfishAnchors.json', anchorsFile(ctx.FishIso2, ctx.Finfish1, today(), list));
}
function write(dir, f, b) { const p = path.join(dir, f); fs.mkdirSync(path.dirname(p), { recursive: true }); if (fs.existsSync(p) && fs.readFileSync(p).equals(b)) return 0; fs.writeFileSync(p, b); return 1; }
module.exports = { files, scales, today, SUF, bakeAll };
if (require.main === module) {
  const dir = arg('--out') || HERE, one = arg('--one');
  if (one) { let n = 0; for (const [f, b] of files([one])) n += write(dir, f, b); process.stdout.write(String(n)); }
  else bakeAll(arg('--only') ? arg('--only').split(',') : null, dir).then(n => console.log(`baked: ${n} files changed`));
}
