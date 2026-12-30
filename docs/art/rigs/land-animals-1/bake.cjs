'use strict';
/* The sheets and their contracts, from the rigs.   node docs/art/rigs/land-animals-1/bake.cjs [outDir]     Node 18+, no packages.
   One PNG per coat (rows = headings, clockwise from north; columns = the contract's order) and one JSON beside it. */
const fs = require('fs'), path = require('path'), crypto = require('crypto'), { A, KIT, L } = require('./tools/load.cjs');
const sha = (b) => crypto.createHash('sha256').update(b).digest('hex');
/* [file, rig, states (null = all), note] */
function list() {
  const o = [], add = (file, rig, id, states, note) => { if (rig) o.push({ file, rig, id, states, note }); }, B = A.beaver;
  add('RedFox', A.fox, 'wildlife.red_fox', null); add('RedFox_silver', Object.assign({}, globalThis.SilverFoxIso, { file: A.fox.file, global: 'SilverFoxIso' }), 'wildlife.red_fox', null, 'The same frames in the silver coat. One fox wears it, the one in the fields of Nine Mile Creek. A second sheet, not a tint.'); add('SnowshoeHare', A.hare, 'wildlife.snowshoe_hare', null); if (A.hare) add('SnowshoeHare_winter', Object.assign({}, globalThis.SnowshoeHareWinterIso, { file: A.hare.file, global: 'SnowshoeHareWinterIso' }), 'wildlife.snowshoe_hare', null, 'The same frames in the white coat, for Hard Winter. A second sheet, not a tint.');
  if (A.raccoon && A.raccoon.MOTION) add('Raccoon', A.raccoon, 'wildlife.raccoon', null);
  if (B && B.MOTION) { add('Beaver', B, 'wildlife.beaver', B.AORDER.filter(a => !B.MOTION[a].water)); add('Beaver_water', B, 'wildlife.beaver', B.AORDER.filter(a => B.MOTION[a].water), 'The swimming states. Baked wet: what is under the water line is tinted and half clear.'); }
  if (A.coyote && A.coyote.MOTION) add('Coyote', A.coyote, 'wildlife.coyote', null); return o;
}
function sheet(e) {
  const R = e.rig, order = R.sheetOrder().filter(o => !e.states || e.states.includes(o.anim)), w = order.length * R.W, h = 8 * R.H, rgba = new Uint8ClampedArray(w * h * 4), eyes = [];
  for (let d = 0; d < 8; d++) order.forEach((o, c) => { const px = R.render(d, { anim: o.anim, frame: o.f }); for (let y = 0; y < R.H; y++) rgba.set(px.subarray(y * R.W * 4, (y + 1) * R.W * 4), ((d * R.H + y) * w + c * R.W) * 4); for (const [x, y] of px.eyes) eyes.push((d * R.H + y) * w + c * R.W + x); });
  return { w, h, rgba, order, eyes };
}
function contract(e, s) {
  const R = e.rig, states = {}; for (const a of R.AORDER) if (!e.states || e.states.includes(a)) states[a] = Object.assign({ firstColumn: s.order.findIndex(o => o.anim === a), frames: R.ANIMS[a].n, ms: R.ANIMS[a].ms }, R.MOTION[a], R.MOTION[a].v ? { strideMetresPerLoop: +(R.MOTION[a].v * R.ANIMS[a].n * R.ANIMS[a].ms / 1000).toFixed(4) } : {});
  return { schema: 'hidden-harbours/land-animal@1', sheet: e.file + '.png', rig: e.rig.file, global: e.rig.global, speciesIdProposed: e.id, note: e.note || undefined, rigSha256: sha(Buffer.concat(['animalPainter.js', 'quadruped.js', e.rig.file].map(f => fs.readFileSync(path.join(KIT, f))))), sheetRgbaSha256: sha(Buffer.from(s.rgba.buffer)),
    cell: { w: R.W, h: R.H }, pivotTopLeft: R.pivot, pivotNormalisedBottomLeft: { x: R.pivot.x / R.W, y: +((R.H - R.pivot.y) / R.H).toFixed(6) }, rows: 8, columns: s.order.length, size: [s.w, s.h], pixelsPerUnit: 32, facingsAreCounterClockwise: false,
    rowNote: 'Row r is heading r: 0 north (away from the camera), 45 degrees a row, clockwise. All eight are drawn; none is a mirror. The pivot is the ground (or the water line) under the body.', spriteName: e.file.toLowerCase() + '_<state>_<frame>_d<row>', groundShadow: false, bodyMetres: { length: R.BODY.length_m, withTail: R.BODY.total_m, shoulder: R.BODY.height_m },
    states, transitions: R.TRANSITIONS.filter(t => !e.states || t.some(a => e.states.includes(a))), moments: R.MOMENTS, order: s.order.map((o, col) => ({ col, state: o.anim, frame: o.f })) };
}
const text = (e, s) => JSON.stringify(contract(e, s), null, 1) + '\n';
/* the small props, each bare and in snow; the den also in spring and autumn */
function props() { const P = globalThis.AnimalProps, o = []; for (const n of P.names()) for (const [f, q] of P.sheets(n)) o.push([f, P.draw(n, q)]); return o; }
const propText = () => { const o = { schema: 'hidden-harbours/land-animal-props@1', pixelsPerUnit: 32, note: 'The pivot is the ground point the piece stands on. No shadow is drawn.', pieces: {} }; for (const [n, q] of props()) o.pieces[n] = Object.assign({ file: n + '.png', w: q.w, h: q.h, pivotTopLeft: q.pivot, rgbaSha256: sha(Buffer.from(q.rgba.buffer)) }, (globalThis.AnimalProps.INFO || {})[n.replace(/_(snow|spring|autumn)$/, '')]); return JSON.stringify(o, null, 1) + '\n'; };
module.exports = { props, propText, list, sheet, contract, text, sha };
if (require.main === module) { const out = path.resolve(process.argv[2] || path.join(KIT, 'sheets')); fs.mkdirSync(out, { recursive: true }); for (const e of list()) { const s = sheet(e); fs.writeFileSync(path.join(out, e.file + '.png'), L.png(s.w, s.h, s.rgba)); fs.writeFileSync(path.join(out, e.file + '.contract.json'), text(e, s)); console.log(e.file, s.w + 'x' + s.h, s.order.length + ' columns'); }
  const P = globalThis.AnimalProps, pd = path.join(out, 'props'); fs.mkdirSync(pd, { recursive: true }); for (const [n, q] of props()) fs.writeFileSync(path.join(pd, n + '.png'), L.png(q.w, q.h, q.rgba)); fs.writeFileSync(path.join(pd, 'props.json'), propText()); }
