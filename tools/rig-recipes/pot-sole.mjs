// Gives a boat's pot stowage the clear deck of a redrawn hull: the inside of her bulwarks and her walk sidecar.
// Safe to run again: the outline she has is replaced, never added to.
//
//   node tools/rig-recipes/pot-sole.mjs <Boat> --half "x,y x,y ..." [--walk <file>]   starboard side, stern to bow
//   node tools/rig-recipes/pot-sole.mjs <Boat> --same-as <Boat>     [--walk <file>]   a sister on the same hull
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const fileOf = (boat) => path.join(ROOT, 'Assets/_Project/Data/Boats/DeckGear/PotStowage', `${boat}PotStowage.asset`);
const FIELD = 'SoleOutlineMeters';
const BLOCK = new RegExp(`^  ${FIELD}:.*\\n(?:  - .*\\n)*`, 'gm');

const repeats = (text) => {
  const names = [...text.matchAll(/^  (\w+):/gm)].map((m) => m[1]);
  return names.filter((n, i) => names.indexOf(n) !== i);
};

const [boat, ...rest] = process.argv.slice(2);
const option = (name) => { const i = rest.indexOf(name); return i < 0 ? null : rest[i + 1]; };
if (!boat || (!option('--half') && !option('--same-as'))) { console.error('usage: see the head of this file'); process.exit(2); }

let block;
if (option('--same-as')) {
  block = (fs.readFileSync(fileOf(option('--same-as')), 'utf8').match(BLOCK) || [])[0];
  if (!block || !block.includes('  - ')) throw new Error(`${option('--same-as')} has no ${FIELD}`);
} else {
  const side = option('--half').trim().split(/\s+/).map((p) => p.split(',').map(Number));
  if (side.length < 2 || side.flat().some((n) => !Number.isFinite(n))) throw new Error('--half wants pairs "x,y x,y"');
  const all = side.concat(side.slice().reverse().map(([x, y]) => [-x, y]));
  block = `  ${FIELD}:\n` + all.map(([x, y]) => `  - {x: ${x}, y: ${y}}\n`).join('');
}

const file = fileOf(boat);
let text = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n').replace(BLOCK, '');
if (!/^  AreaIds:\n(?:  - .*\n)+/m.test(text)) throw new Error(`${file}: no AreaIds to stand after`);
text = text.replace(/^  AreaIds:\n(?:  - .*\n)+/m, () => `  AreaIds:\n  - cockpit\n${block}`);
if (option('--walk')) text = text.replace(/^  SourceSidecar:.*$/m, () => `  SourceSidecar: ${option('--walk')}`);
const twice = repeats(text);
if (twice.length) throw new Error(`${file}: listed twice: ${twice.join(', ')}`);
fs.writeFileSync(file, text);
console.log(`${boat}: ${block.split('\n').length - 2} points`);