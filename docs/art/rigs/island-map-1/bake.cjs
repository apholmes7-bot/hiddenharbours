'use strict';
/* bake.cjs: writes every sheet, places.json and manifest.json.
     node docs/art/rigs/island-map-1/bake.cjs [--out folder] */
const fs = require('fs'), path = require('path'), crypto = require('crypto'), { KIT, Leaf, LIGHTS, png } = require('./lib/kit.cjs'), P = require('./lib/pictures.cjs');
const ORDER = ['paper', 'water', 'land', 'frame', 'names'];
function put(files, name, leaf) { for (const l of LIGHTS) files['sheets/' + name + '_' + l + '.png'] = png.encode(leaf.lit(l)); }
function stack(s, tide) { const L = s.layers.paper.copy(); for (const n of ORDER.slice(1)) L.over(s.layers[n === 'water' ? 'water_' + tide : n]); return L; }
/** the marks in one row, 13 by 13 to a cell: six places, then you are here in eight headings */
function marks() { const n = Object.keys(P.MARKS), L = new Leaf((n.length + 8) * 13, 13); n.forEach((k, i) => P.mark(L, k, i * 13 + 6, 6)); for (let k = 0; k < 8; k++) P.you(L, (n.length + k) * 13 + 6, 6, k); return { L, cells: n.concat(P.HEADINGS.map(h => 'you_' + h)) }; }
function bake() { const files = {}, sheets = {}; const info = { schema: 'island-map-1/manifest@1', note: 'Written by bake.cjs; do not edit by hand.', scale: 'whole numbers only: 1 at 844x390, 2 at 1280x720', order: ['paper', 'water_low or water_high', 'land', 'frame', 'names', 'marks'], lights: { day: 'the notebook\'s day page', lamp: 'the same drawing in the notebook\'s lamp colours' }, marks: null, calendar: null, files: {} };
  for (const n of ['island', 'village']) { const s = sheets[n] = require('./' + n + '.cjs').sheet(); for (const k of ['paper', 'water_low', 'water_high', 'land', 'frame', 'names']) put(files, n + '/' + k, s.layers[k]); for (const t of ['low', 'high']) put(files, n + '_' + t, stack(s, t)); }
  if (fs.existsSync(path.join(KIT, 'coast.cjs'))) { const s = sheets.coast = require('./coast.cjs').sheet(); put(files, 'coast', stack(s, 'low')); }
  if (fs.existsSync(path.join(KIT, 'calendar.cjs'))) info.calendar = require('./calendar.cjs').bake(files, put);
  const m = marks(); put(files, 'marks', m.L); info.marks = { cell: [13, 13], pivot: [6, 6], cells: m.cells };
  files['places.json'] = Buffer.from(JSON.stringify(require('./lib/places.cjs').places(), null, 1).replace(/\[\s+(-?[\d.]+),\s+(-?[\d.]+)\s+\]/g, '[$1, $2]').replace(/\[\s+(-?[\d.]+),\s+(-?[\d.]+),\s+(-?[\d.]+),\s+(-?[\d.]+)\s+\]/g, '[$1, $2, $3, $4]') + '\n');
  for (const f of Object.keys(files).sort()) info.files[f] = crypto.createHash('sha256').update(files[f]).digest('hex');
  files['manifest.json'] = Buffer.from(JSON.stringify(info, null, 1) + '\n'); return { files, sheets, stack }; }
if (require.main === module) { const i = process.argv.indexOf('--out'), out = i > 0 ? process.argv[i + 1] : KIT, b = bake(); for (const f in b.files) { const p = path.join(out, f); fs.mkdirSync(path.dirname(p), { recursive: true }); fs.writeFileSync(p, b.files[f]); } console.log(Object.keys(b.files).length + ' files'); }
module.exports = { bake, stack, marks };