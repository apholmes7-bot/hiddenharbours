/* Hidden Harbours: bake ground pass 10. The same files, in the same format, as ../terrain/pass9/bakePass9.js writes.

     node docs/art/rigs/ground-10/bakeGround10.js <outDir> [--only grass,lawn] [--jobs 4]

     <Name>[_v2|_v3][_Lo|_Hi].png         the colour map, unlit, opaque
     ..._normal.png  _light.png  _detail.png   the other three, alphas as pass 9's
     TerrainRelight.json                  pass 9's layout, one row per tile of THIS pass (see the intake for joining the two)
     GroundSeasons.json                   one row per palette of TerrainRelight.json, in its order: five bands for each season,
                                          and apart from them nightOption, which nothing has to use

   No clock and no unseeded randomness: the same source gives the same bytes, whatever the order or the number of jobs. */
'use strict';
const fs = require('fs'), path = require('path'), { Worker, isMainThread, parentPort, workerData } = require('worker_threads');
const L = require('./lib/load10.js'), png = require('./lib/png10.js');
const sha = L.kit(['groundRig10.js']), G10 = globalThis.GroundRig10, B = require('./lib/bake10.js')(globalThis.TerrainLight6);

function bakeOne(T, dir) {
  const b = G10.build(T.key, T.step, { variant: T.variant }), { row, maps } = B.maps(T.name, T.key, T.step, b.tile, b.relief);
  for (const [kind, a] of Object.entries(maps)) png.write(path.join(dir, T.name + (kind === 'albedo' ? '' : '_' + kind) + '.png'), a, B.SIZE, B.SIZE, true);
  return { row, roles: b.roles.slice(), cls: b.roles.map(r => G10.ROLES[r][0]) };
}
function seasons(done) {
  const rows = [];
  for (const { row, roles, cls } of done) roles.forEach((role, i) => { const r = { tile: row.name, palette: i, role, surface: cls[i] }; for (const s of G10.SEASONS) r[s] = G10.ramp(role, s); rows.push(r); });
  return { kit: 'Hidden Harbours ground seasons', version: 1, seasons: G10.SEASONS, bands: 5, order: 'one row per palette of TerrainRelight.json, tile by tile in its order; five bands dark to light', bakedSeason: 'summer', rows };
}
/* AN OPTION, NOT A SEASON. At night the three grasses come out nearly one colour. These are grass's own rows again, thin turf a
   little lighter and rank meadow darker, to be worn only while it is night. The rows above are the ones to use if in doubt. */
const NIGHT = { grass: [1.15, 1, .76] };
function nightOption(rows) {
  const hex = (h, k) => '#' + [1, 3, 5].map(i => Math.min(255, Math.round(parseInt(h.slice(i, i + 2), 16) * k)).toString(16).padStart(2, '0')).join(''), out = [];
  for (const r of rows) {
    const T = G10.TILES.find(t => t.name === r.tile), k = NIGHT[T.key]; if (!k) continue;
    const n = { ...r }; for (const s of G10.SEASONS) n[s] = r[s].map(h => hex(h, k[T.step])); out.push(n);
  }
  return out;
}
/* bake(dir, {only, jobs, reverse}) -> Promise of the two documents it wrote */
async function bake(dir, o) {
  o = o || {}; fs.mkdirSync(dir, { recursive: true });
  const list = G10.TILES.filter(t => !o.only || o.only.includes(t.key)), todo = list.map((t, i) => i), out = new Array(list.length); if (o.reverse) todo.reverse();
  const jobs = Math.max(1, Math.min(o.jobs || 4, list.length));
  await Promise.all(Array.from({ length: jobs }, () => new Promise((ok, no) => {
    const w = new Worker(__filename, { workerData: { dir } }), next = () => { if (!todo.length) { w.postMessage(null); return; } const i = todo.shift(); w.postMessage({ i, T: list[i] }); };
    w.on('message', m => { if (m && m.done) out[m.i] = m.done; next(); }); w.on('error', no); w.on('exit', c => c ? no(new Error('bake worker ' + c)) : ok());
  })));
  const relight = {
    kit: 'Hidden Harbours terrain relight bake', version: 1, light: 'terrainLight6.js', driver: 'bakeGround10.js', rigSha256: sha, size: B.SIZE, ladder: G10.STEPS,
    rows: 'every sha256 is over raw RGBA, rows top-down as the PNG stores them',
    alpha: { normal: 'G.pond / pondMax * 255', light: 'pal * 8 + band0', detail: 'bit d: the texel is its mark\'s tip toward tipDirections[d] and G.proud > ' + B.PROUD },
    tipDirections: B.TIP_DIRS, tiles: out.map(d => d.row),
  }, year = seasons(out);
  fs.writeFileSync(path.join(dir, 'TerrainRelight.json'), JSON.stringify(relight, null, 1) + '\n');
  /* a row to a line, so a colour change reads as one line in a diff */
  const { rows, ...head } = year, lines = (q) => q.map(r => '  ' + JSON.stringify(r)).join(',\n');
  fs.writeFileSync(path.join(dir, 'GroundSeasons.json'), JSON.stringify(head, null, 1).slice(0, -2) + ',\n "rows": [\n' + lines(rows) + '\n ],\n "nightOption": {\n  "use": "optional: these rows in place of the same tile and palette above, at night only; the light still darkens them",\n  "rows": [\n' + lines(nightOption(rows)) + '\n  ]\n }\n}\n');
  return { relight, year };
}
module.exports = { bake, seasons };

if (!isMainThread) {
  if (workerData && workerData.dir) { parentPort.on('message', m => { if (!m) { parentPort.close(); return; } parentPort.postMessage({ i: m.i, done: bakeOne(m.T, workerData.dir) }); }); parentPort.postMessage({ ready: 1 }); }
} else if (require.main === module) {
  const a = process.argv.slice(2), opt = (k) => a.includes(k) ? a[a.indexOf(k) + 1] : null, dir = a[0];
  if (!dir || dir.startsWith('--')) { console.error('usage: node bakeGround10.js <outDir> [--only grass,lawn] [--jobs 4]'); process.exit(2); }
  const only = opt('--only');
  bake(dir, { only: only && only.split(','), jobs: +opt('--jobs') || 4 }).then(({ relight, year }) => console.log(`${relight.tiles.length} tiles, ${relight.tiles.length * 4} maps, ${year.rows.length} palettes in four seasons -> ${dir}`));
}
