// Joins src/parts into the finished rigs in src/. Each finished rig is one file that needs nothing else.
//   node docs/art/rigs/fleet-finish-1/checks/build.cjs            write them
//   node docs/art/rigs/fleet-finish-1/checks/build.cjs --check    say whether the files match their parts; write nothing
'use strict';
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '..', '..', '..', '..'), P = path.join(KIT, 'src', 'parts');
const read = (f) => fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n'), part = (n) => read(path.join(P, n)).replace(/\n+$/, '');
// the wear text is the fleet's shared block, taken word for word from the mussel boat's rig
function wearBlock() {
  const t = read(path.join(ROOT, 'docs/art/rigs/musselBoatIsoRig.js')), a = t.indexOf('  // ==== BOAT WEAR'), e = t.indexOf('  // ==== END BOAT WEAR');
  if (a < 0 || e < 0) throw new Error('no wear block in the mussel boat rig');
  return t.slice(a, t.indexOf('\n', e));
}
// a part cut from today's rig brings its own copies of two small sums the core already has
const own = (t) => t.replace(/^  const clamp01=.*\n/m, '').replace(/^  const (GAIN|BIAS|LN|BAYER)\b.*\n/gm, '');
const fill = (t, map) => t.replace(/^[ \t]*\/\/@@(\w+)@@$/gm, (m, k) => { if (!(k in map)) throw new Error('no part ' + k); return map[k]; });
function outputs() {
  const core = fill(part('core.js'), { WEAR: wearBlock() }), common = { CORE: core, TABLES: part('tables.js'), CABIN: part('cabin.js') }, out = {};
  out['capeIslanderIsoRig.js'] = fill(part('cape.js'), Object.assign({ PAINT: own(part('paint-cape.js')) }, common));
  out['lobsterBoatVariantsIsoRig.js'] = fill(part('lobster.js'), Object.assign({ AXES: own(part('axes-lobster.js')), TODAY: part('today-lobster.js') }, common));
  if (fs.existsSync(path.join(P, 'punt.js'))) out['puntIsoRig.js'] = fill(part('punt.js'), Object.assign({ PAINT: own(part('paint-punt.js')), LAYERS: part('layers-punt.js') }, common));
  for (const [n, f] of [['console', 'consoleIsoRig.js'], ['sport', 'sportSkiffMk2IsoRig.js'], ['inflatable', 'zodiacIsoRig.js']]) if (fs.existsSync(path.join(P, n + '.js'))) { const has = (p) => fs.existsSync(path.join(P, p + '-' + n + '.js')) ? own(part(p + '-' + n + '.js')) : '';
    out[f] = fill(part(n + '.js'), Object.assign({ OPEN: part('open.js'), PAINT: has('paint'), WHEEL: has('wheel'), MOTION: has('motion'), LIVERY: has('livery'), BUILDS: has('builds'), SHAPE: has('shape') }, common)); }
  for (const k in out) out[k] = out[k].replace(/[ \t]+$/gm, '') + '\n';
  return out;
}
module.exports = { outputs, KIT, ROOT };
if (require.main === module) {
  const check = process.argv.includes('--check'); let bad = 0;
  for (const [n, t] of Object.entries(outputs())) { const f = path.join(KIT, 'src', n), same = fs.existsSync(f) && read(f) === t;
    if (!same && !check) fs.writeFileSync(f, t); if (!same) bad++; console.log((same ? 'same  ' : check ? 'STALE ' : 'WROTE ') + n + '  ' + Buffer.byteLength(t) + ' B'); }
  if (check && bad) process.exitCode = 1;
}
