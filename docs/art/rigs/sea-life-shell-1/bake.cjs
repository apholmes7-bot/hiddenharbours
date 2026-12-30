'use strict';
/* Bakes every sheet of this kit into sheets/, the held meshes into held/ and colour-card.json.  Plain Node, nothing else:
     node docs/art/rigs/sea-life-shell-1/bake.cjs [--check] [--only=text,text] [--out=folder]
   --check writes nothing and fails if a file on disk is not what the rigs draw now.  Same input, same bytes. */
const fs = require('fs'), path = require('path'), { KIT, PNG, image } = require('./lib/util.cjs'), { load } = require('./lib/load.cjs');
const LEAF = { clam: 'soft_shell_clam', mussel: 'blue_mussel', oyster: 'american_oyster', scallop: 'sea_scallop', quahog: 'northern_quahog', surfclam: 'atlantic_surf_clam', lobster: 'lobster', crab: 'rock_crab', greencrab: 'green_crab' };
// the plate's scale, page pixels to the metre, on the small and the large page: the largest multiple of 20 that FieldGuidePlate.fit allows (checked)
const PLATE_P = { lobster: [180, 320], crab: [280, 460], greencrab: [520, 800], clam: [720, 1320], mussel: [1200, 2000], oyster: [820, 1400], quahog: [840, 1000], surfclam: [500, 720], scallop: [800, 900] };
function sheet(rows, cols, w, h, cell) { const im = image(cols * w, rows * h);
  for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) { const a = cell(r, c); for (let y = 0; y < h; y++) im.rgba.set(a.subarray(y * w * 4, (y + 1) * w * 4), ((r * h + y) * im.w + c * w) * 4); } return im; }
/* [file, W, H, rows, cols, make] */
function plan(g) {
  const C = g.Crustacean2, S = g.Shellfish2, out = [], add = (f, w, h, rows, cols, cell) => out.push({ file: f, w, h, rows, cols, make: () => sheet(rows, cols, w, h, cell) });
  for (const k of C.KINDS) { for (const pose of C.posesOf(k)) { if (['held', 'lay', 'crawl'].includes(pose)) continue; const n = C.POSES[pose].n;
      add(`Crust2_${k}_${pose}.png`, 64, 64, 8, n, (d, f) => C.render(k, { pose, dir: d, frame: f })); add(`Live_${k}_${pose}.png`, 64, 64, 8, n, (d, f) => C.render(k, { pose, dir: d, frame: f, water: true })); }
    add(`Crust2Held_${k}.png`, 64, 64, 8, 2, (d, f) => C.render(k, { pose: 'held', dir: d, frame: f })); add(`CatchItem2_${k}.png`, 64, 64, 1, 4, (d, f) => C.render(k, { pose: 'lay', frame: f }));
    const deck = C.deckSheet(k); out.push({ file: `${{ lobster: 'Lobster', crab: 'RockCrab', greencrab: 'GreenCrab' }[k]}Deck.png`, w: 48, h: 48, rows: 1, cols: 8, make: () => ({ w: deck.W, h: deck.H, rgba: deck.rgba }) }); }
  for (const k in LEAF) { ['small', 'large'].forEach((z, i) => add(`ShellPlate_${LEAF[k]}_${z}.png`, 160, 96, 1, 1, () => (C.KINDS.includes(k) ? C : S).renderPlate(k, PLATE_P[k][i] / 32)));
    const [w, h] = g.SeaLifePlates.ICONS[LEAF[k]]; add(`ShellIcon_${LEAF[k]}.png`, w, h, 1, 1, () => g.SeaLifePlates.icon(LEAF[k]).rgba); }
  add('DenStone_back.png', 64, 64, 1, 1, () => g.SeaLifeDen.back()); add('DenStone_front.png', 64, 64, 1, 1, () => g.SeaLifeDen.front());
  if (g.SeaLifeShells) for (const s of g.SeaLifeShells.sheets()) out.push(s);
  return out;
}
const json = (o) => JSON.stringify(o, null, 1) + '\n';
function texts(g) { const t = { 'colour-card.json': json({ about: 'Five tones an animal, darkest first, and its mark colours. water: the same tones under the sea, drawn at alpha ' + g.SeaLifeColours.WATER.alpha + '.', water: g.SeaLifeColours.WATER, species: g.SeaLifeColours.CARD }) };
  for (const k of g.Crustacean2.KINDS) { const h = JSON.parse(JSON.stringify(g.Crustacean2.heldFaces(k))); t[`held/${k}.json`] = `{\n${Object.entries(h).filter(([n]) => n !== 'faces').map(([n, v]) => ` ${JSON.stringify(n)}: ${JSON.stringify(v)}`).join(',\n')},\n "faces": [\n${h.faces.map((f) => '  ' + JSON.stringify(f)).join(',\n')}\n ]\n}\n`; }
  Object.assign(t, vectors(g));
  return t; }
// rows for the game's own test: the inputs and the answer, over the four seasons, every hour and every state of the tide
const R4 = (v) => Math.round(v * 1e4) / 1e4;
function vectors(g) { const B = g.SeaLifeBehaviour, A = B.TABLE, out = { 'vectors/numbers.json': json(A) };
  for (const sp in A.species) { const rows = [], slots = Object.entries(A.places).flatMap(([p, l]) => l.filter((s) => s.species === sp).map((s) => [p, s.slot]));
    for (let i = 0; i < 288; i++) { const [place, slot] = slots[i % slots.length], season = i % 4, day = season * 28 + (i * 5) % 28, t = day * 1800 + (i * 37 % 288) * 6.25 + 0.125, l = B.levelAt(t), rising = B.levelAt(t + 1) > l, cycle = B.cycleAt(t), seed = [1902, 7, -55][i % 3], flow = i % 5 === 4 ? t + 1234.5 : t;
      const r = B.schedule(seed, sp, place, slot, { totalSeconds: t, flowSeconds: flow, hour: (t / 75) % 24, dayIndex: day, season }, { level: l, rising, cycle });
      rows.push([seed, place, slot, t, flow, R4((t / 75) % 24), day, season, R4(l), rising, cycle, r.present, R4(r.x), R4(r.y), R4(r.heading), r.state, r.frame, r.moment, r.activity]); }
    out[`vectors/schedule_${A.species[sp].kind}.json`] = `{"species": ${JSON.stringify(sp)}, "columns": ${JSON.stringify(['seed', 'place', 'slot', 'totalSeconds', 'flowSeconds', 'hour', 'dayIndex', 'season', 'level', 'rising', 'cycle', 'present', 'x', 'y', 'heading', 'state', 'frame', 'moment', 'activity'])},\n"note": "level is rounded here: work it out from totalSeconds with the tide formula", "rows": [\n${rows.map((r) => JSON.stringify(r)).join(',\n')}\n]}\n`; }
  // somebody wades up, stands, and goes away again, in steps of half a second
  const run = {}; for (const kind of ['lobster', 'crab', 'greencrab']) { let s = { kind }, d = 5; run[kind] = []; for (let i = 0; i < 160; i++) { const v = i < 14 ? 0.3 : i < 30 ? 0.12 : i < 36 ? 0 : i < 60 ? -0.4 : 0; d = Math.max(0.6, d - v); s = B.react(s, { distance: d, closingSpeed: v * 2 }, 0.5); run[kind].push([R4(i * 0.5 + 0.5), R4(d), R4(v * 2), s.phase, R4(s.phaseSeconds), R4(s.settle)]); } }
  out['vectors/reaction.json'] = `{"step": 0.5, "columns": ["seconds", "distance", "closingSpeed", "phase", "phaseSeconds", "settle"],\n${Object.entries(run).map(([k, r]) => `"${k}": [\n${r.map((x) => JSON.stringify(x)).join(',\n')}\n]`).join(',\n')}}\n`;
  return out; }
module.exports = { vectors, plan, texts, LEAF, PLATE_P, sheet };
if (require.main === module) {
  const arg = (k) => (process.argv.find((a) => a.startsWith(k + '=')) || '').slice(k.length + 1), check = process.argv.includes('--check'), only = arg('--only') ? arg('--only').split(',') : null, dir = arg('--out') || KIT;
  const g = load(), todo = plan(g).map((p) => ['sheets/' + p.file, () => { const im = p.make(); if (im.w > 4096 || im.h > 4096) throw new Error(p.file + ' is over 4096 px'); return PNG.encode(im.w, im.h, im.rgba); }]).concat(Object.entries(texts(g)).map(([f, t]) => [f, () => Buffer.from(t)]));
  let n = 0, bad = 0, wrote = 0; for (const [f, make] of todo) { if (only && !only.some((s) => f.includes(s))) continue; n++; const now = make(), file = path.join(dir, f), was = fs.existsSync(file) ? fs.readFileSync(file) : null; if (was && was.equals(now)) continue; if (check) { bad++; console.log((was ? 'differs ' : 'missing ') + f); continue; } fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, now); wrote++; }
  console.log(`${n} files, ${check ? bad + ' differ' : wrote + ' written'}`); process.exit(check && bad ? 1 : 0);
}
