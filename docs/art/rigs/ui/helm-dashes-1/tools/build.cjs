'use strict';
// build: draws every sheet and record of the kit. Same input, same bytes.   node tools/build.cjs [only]
const fs = require('fs'), path = require('path'), { encode, PALETTE, BASE, NIGHT, LAMP1, LAMP2, P, M, hex, admit } = require('../lib/px.cjs');
const pc = require('../lib/pieces.cjs'), { WHEELS } = require('../lib/wheels.cjs'), { render } = require('../lib/dash.cjs');
const ROOT = path.resolve(__dirname, '..');
function specs() { const out = []; for (const f of fs.readdirSync(path.join(ROOT, 'dashes')).filter((q) => q.endsWith('.cjs')).sort()) { const s = require(path.join(ROOT, 'dashes', f)); for (const q of Array.isArray(s) ? s : [s]) { if (q.variants && !q.hulls) q.hulls = [].concat(...q.variants.map((v) => v.hulls)); out.push(q); if (q.second) out.push(Object.assign({}, q, { second: null }, q.second)); } } return out; }
function build(o) {
  o = o || {}; const files = new Map(), sheets = {}, em = (dir) => (name, c) => { const f = dir + '/' + name + '.png'; if (c.w > 2048 || c.h > 2048) throw new Error(f + ' is over 2048: ' + c.w + 'x' + c.h); sheets[f] = c; return f; };
  const pieces = {}, put = (j) => { pieces[j.id] = j; return j; }, pe = em('sheets/pieces');
  if (!o.dashesOnly) { for (const id of pc.IDS) if (!/tiller|^cap$/.test(id)) put(pc.bare(id, pe)); else { const j = JSON.parse(fs.readFileSync(path.join(pc.SHARED, 'pieces', id + '.json'), 'utf8')); if (id === 'cap') put(pc.bare(id, pe)); else { j.class = 'lever'; for (const q of [j.body, j.overlay].concat(j.parts)) q.sheet = '../../../helm-instruments/' + q.sheet; j.shared = true; put(j); } }
  for (const id of Object.keys(WHEELS)) put(pc.wheelPiece(id, pe)); for (const f of pc.LEVERS) put(pc.record(f(), pe)); for (const f of pc.EXTRA) put(pc.record(f(), pe)); put(pc.breakers(pe)); put(pc.smallTach(pe));
  } else for (const f of fs.readdirSync(path.join(ROOT, 'data/pieces'))) put(JSON.parse(fs.readFileSync(path.join(ROOT, 'data/pieces', f), 'utf8')));
  const forget = { classes: {} }, dashes = []; for (const s of specs()) { if (o.only && !o.only.split(',').includes(String(s.no))) continue; const j = render(s, em('sheets/dashes'), forget); dashes.push(j); }
  // memory: what one dash asks of the game, RGBA, beside the shared pieces
  for (const d of dashes) { const own = new Set(), v = d.variants && d.variants[0], add = (s) => { if (s) own.add(s.sheet || s); }, pn = v ? v.panel : d.panel; if (pn) { add(pn); add(pn.trim); if (v) add(v.sill); add(d.line); add(d.ledge); add(d.owned); add(d.tile); add(d.caps); add(d.plates); } if (d.stern) { add(d.stern); add(d.stern.trim); } if (d.card) { add(d.card); add(d.card.trim); add(d.card.front); }
    const w = d.wheel && pieces['helm_piece.' + d.wheel]; let b = 0; if (w) for (const q of w.parts) if (!q.sheet.startsWith('..')) b += q.columns * q.cell[0] * q.lines_per_state * q.rows.length * q.cell[1] * 4; for (const s of own) b += sheets[s].w * sheets[s].h * 4; d.memory_mb = Math.round(b / 1048576 * 10) / 10; }
  return { sheets, pieces, dashes, forget };
}
// what is on disk, sheets read when asked for: quick for the pictures
function disk() { const rd = (d) => fs.readdirSync(path.join(ROOT, d)).sort().map((f) => JSON.parse(fs.readFileSync(path.join(ROOT, d, f), 'utf8'))), pieces = {}; for (const p of rd('data/pieces')) pieces[p.id] = p; for (const id of ['dory_tiller', 'punt_tiller']) { const j = JSON.parse(fs.readFileSync(path.join(pc.SHARED, 'pieces', id + '.json'), 'utf8')); j.class = 'lever'; for (const q of [j.body, j.overlay].concat(j.parts)) q.sheet = '../../../helm-instruments/' + q.sheet; pieces[j.id] = j; } return { pieces, dashes: rd('data/dashes').sort((a, b) => a.no - b.no), sheets: {} }; }
function write(b, part) {
  for (const d of ['sheets/pieces', 'sheets/dashes', 'data/pieces', 'data/dashes']) { if (part) { fs.mkdirSync(path.join(ROOT, d), { recursive: true }); continue; } fs.rmSync(path.join(ROOT, d), { recursive: true, force: true }); fs.mkdirSync(path.join(ROOT, d), { recursive: true }); }
  for (const [f, c] of Object.entries(b.sheets)) fs.writeFileSync(path.join(ROOT, f), encode(c.w, c.h, c.rgba()));
  const js = (o) => JSON.stringify(o, null, 1).replace(/\[\s+(-?[\d.]+(?:,\s+-?[\d.]+)*)\s+\]/g, (m, a) => '[' + a.replace(/\s+/g, ' ') + ']') + '\n';
  for (const [id, j] of Object.entries(b.pieces)) if (!j.shared) fs.writeFileSync(path.join(ROOT, 'data/pieces', id.replace('helm_piece.', '') + '.json'), js(j));
  for (const d of b.dashes) fs.writeFileSync(path.join(ROOT, 'data/dashes', d.id.replace('helm_dash.', '') + '.json'), js(d));
  const pal = { note: 'the closed palette. shared: the ramps of docs/art/helm-instruments. added: the ramps this kit adds, each taken from a hull rig or an older dash. Every colour has three partners and no more: night, and the near and far reach of the amber panel lamp.', shared: {}, added: {}, partners: {} }; for (const k in P) pal.shared[k] = P[k].map(hex); for (const k in M) pal.added[k] = M[k].map(hex); pal.paints = {}; for (const d of b.dashes) if (d.trim) pal.paints[d.id] = Object.fromEntries(Object.entries(d.trim.paints).map(([k, v]) => [k, v.day])); for (const c of [...BASE].sort((x, y) => x - y)) pal.partners[hex(c)] = [hex(NIGHT.get(c)), hex(LAMP1.get(c)), hex(LAMP2.get(c))]; fs.writeFileSync(path.join(ROOT, 'data/palette.json'), js(pal));
}
module.exports = { build, write, disk, specs, ROOT };
if (require.main === module) { // node tools/build.cjs            everything
  // node tools/build.cjs 3,4       only these dashes, on the pieces already made
  const only = process.argv[2], b = build({ only, dashesOnly: !!only }); write(b, !!only); for (const d of b.dashes) console.log(String(d.no).padStart(4), d.id.padEnd(28), d.memory_mb + ' MB'); console.log(Object.keys(b.sheets).length + ' sheets, ' + Object.keys(b.pieces).length + ' pieces, ' + PALETTE.size + ' colours'); }
