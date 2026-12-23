'use strict';
/* Bakes every sheet of this kit into sheets/, the held meshes into held/ and colour-card.json.  Plain Node, nothing else:
     node docs/art/rigs/sea-life-shell-1/bake.cjs [--check] [--only=text,text] [--out=folder]
   --check writes nothing and fails if a file on disk is not what the rigs draw now.  Same input, same bytes. */
const fs = require('fs'), path = require('path'), { KIT, PNG, image } = require('./lib/util.cjs'), { load } = require('./lib/load.cjs');
const LEAF = { clam: 'soft_shell_clam', mussel: 'blue_mussel', oyster: 'american_oyster', scallop: 'sea_scallop', quahog: 'northern_quahog', surfclam: 'atlantic_surf_clam', lobster: 'lobster', crab: 'rock_crab', greencrab: 'green_crab' };
// the plate's scale, page pixels to the metre, on the small and the large page: the largest multiple of 20 that FieldGuidePlate.fit allows (checked)
const PLATE_P = { lobster: [180, 320], crab: [280, 460], greencrab: [480, 760], clam: [720, 1320], mussel: [1300, 2000], oyster: [820, 1500], quahog: [840, 1000], surfclam: [500, 720], scallop: [800, 900] };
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
  if (g.SeaLifeShells) for (const s of g.SeaLifeShells.sheets()) out.push(s);
  return out;
}
const json = (o) => JSON.stringify(o, null, 1) + '\n';
function texts(g) { const t = { 'colour-card.json': json({ about: 'Five tones an animal, darkest first, and its mark colours. water: the same tones under the sea, drawn at alpha ' + g.SeaLifeColours.WATER.alpha + '.', water: g.SeaLifeColours.WATER, species: g.SeaLifeColours.CARD }) };
  for (const k of g.Crustacean2.KINDS) { const h = JSON.parse(JSON.stringify(g.Crustacean2.heldFaces(k))); t[`held/${k}.json`] = `{\n${Object.entries(h).filter(([n]) => n !== 'faces').map(([n, v]) => ` ${JSON.stringify(n)}: ${JSON.stringify(v)}`).join(',\n')},\n "faces": [\n${h.faces.map((f) => '  ' + JSON.stringify(f)).join(',\n')}\n ]\n}\n`; }
  if (g.SeaLifeBehaviour && g.SeaLifeBehaviour.TABLE) t['vectors/numbers.json'] = json(g.SeaLifeBehaviour.TABLE);
  return t; }
module.exports = { plan, texts, LEAF, PLATE_P, sheet };
if (require.main === module) {
  const arg = (k) => (process.argv.find((a) => a.startsWith(k + '=')) || '').slice(k.length + 1), check = process.argv.includes('--check'), only = arg('--only') ? arg('--only').split(',') : null, dir = arg('--out') || KIT;
  const g = load(), todo = plan(g).map((p) => ['sheets/' + p.file, () => { const im = p.make(); if (im.w > 4096 || im.h > 4096) throw new Error(p.file + ' is over 4096 px'); return PNG.encode(im.w, im.h, im.rgba); }]).concat(Object.entries(texts(g)).map(([f, t]) => [f, () => Buffer.from(t)]));
  let n = 0, bad = 0, wrote = 0; for (const [f, make] of todo) { if (only && !only.some((s) => f.includes(s))) continue; n++; const now = make(), file = path.join(dir, f), was = fs.existsSync(file) ? fs.readFileSync(file) : null; if (was && was.equals(now)) continue; if (check) { bad++; console.log((was ? 'differs ' : 'missing ') + f); continue; } fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, now); wrote++; }
  console.log(`${n} files, ${check ? bad + ' differ' : wrote + ' written'}`); process.exit(check && bad ? 1 : 0);
}
