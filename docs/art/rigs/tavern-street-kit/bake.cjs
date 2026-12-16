// Node 18+, built-ins only. No network, editor or repository lookup. Writes sprites/ and gameplay/ in this folder.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const png = require('./lib/png.cjs');
const source = require.resolve('./tavernStreet.js');
const rig = require(source);
const sha = bytes => crypto.createHash('sha256').update(bytes).digest('hex');

// key -> file stem, in the project's Prefix_camelCase style; the ground keeps the terrain kit's material names
function fileStem(key) {
  if (key.startsWith('StonePath')) return key;
  const camel = key.replace(/_/g, '').replace(/EW/g, 'Ew').replace(/NS/g, 'Ns');
  return 'TavernStreet_' + camel[0].toLowerCase() + camel.slice(1);
}
const FAMILIES = [
  { name: 'stonePath', test: k => /^StonePath(_Lo|_Hi)?$/.test(k), layer: 'ground',
    sizeMetres: { east: 8, north: 8 }, notes: 'Tileable albedo, 256 px = 8 m, ladder _Lo grassed and settled, base worn, _Hi trodden hardest. Repeat + Point. The _keep map ranks every texel: one value per stone (64-255), joints and turf below 64. Show the path where keep / 255 > 1 - coverage, so an edge drops whole stones, joints first.' },
  { name: 'stonePathEdge', test: k => /^StonePath(Turf|Dirt)/.test(k), layer: 'edge',
    sizeMetres: { along: 8, across: 4 }, notes: 'Edge strips in the terrain edge format, 256 x 128 (Terrain/Edges, TerrainEdge256x128): row 0 lies inside the path, the strip runs outward; repeat across, clamp down, binary alpha. Turf: the joints go first and the last loose stones sit in the grass. Dirt: the earth joints run on and the stones thin out into the road. Steps _Lo, base, _Hi match the tile. Every stone is whole: a stone is kept or dropped by its keep rank.' },
  { name: 'hedge', test: k => k.startsWith('Hedge'), layer: 'raised',
    sizeMetres: { cellEast: 1, cellNorth: 1 / Math.sin(40 * Math.PI / 180), thick: [0.72, 0.54], heights: [1.0, 0.5] },
    notes: 'One piece per 32 x 32 px ground cell, pivot at the cell ground centre (sort there). The piece name gives the sides the hedge leaves by. Runs carry join sets: A (0,0), B (0,1), C (1,0), D (1,1) as (W,E) or (S,N); ends and corners join with set 0. Pick a set for every join between two runs and take the run that has it. A lone cell takes one of the island shrubs, not a hedge piece. Draw north rows first.' },
  { name: 'appleTree', test: k => k.startsWith('AppleTree'), layer: 'raised',
    sizeMetres: { height: 3.2, crown: 2.8, split: 0.75 }, notes: 'One tree, four states on one crown and one set of limbs. Pivot at the foot of the trunk; sort there. A person right behind the crown is hidden by it.' },
  { name: 'flowers', test: k => k.startsWith('Flower'), layer: 'raised',
    sizeMetres: { clump: 0.5, bed: [2.0, 0.5] }, notes: 'Clumps: pivot at the clump ground centre. Bed: pivot at the middle of its front edge; its back edge stands 0.5 m north, against the wall.' },
  { name: 'smokehouse', test: k => k === 'Smokehouse', layer: 'raised',
    sizeMetres: { east: 4, north: 3, wall: 2.1, ridge: 3.11 }, notes: 'Square to the screen, door to the street. Pivot at the middle of the front wall foot; footprint 4 m east by 3 m north from there. The PNG holds no ground, shadow or glow.' }
];

function bake() {
  const files = new Map(), srcHash = sha(fs.readFileSync(source));
  for (const fam of FAMILIES) {
    const pieces = [];
    for (const key of rig.KEYS.filter(fam.test)) {
      const r = rig.render(key), stem = fileStem(key), bytes = png.write(null, r.w, r.h, r.rgba);
      files.set('sprites/' + stem + '.png', bytes);
      const entry = { key, file: stem + '.png', w: r.w, h: r.h, sha256: sha(bytes) };
      if (fam.layer === 'edge') {
        // a strip has no pivot and no keep map of its own
      } else if (fam.layer === 'ground') {
        const k = rig.keepMap(key), g = new Uint8ClampedArray(r.w * r.h * 4);
        for (let i = 0; i < r.w * r.h; i++) { g[i * 4] = g[i * 4 + 1] = g[i * 4 + 2] = k[i]; g[i * 4 + 3] = 255; }
        const kb = png.write(null, r.w, r.h, g), keepStem = key.replace(/(_Lo|_Hi)?$/, m => m + '_keep');
        files.set('sprites/' + keepStem + '.png', kb);
        entry.keep = { file: keepStem + '.png', sha256: sha(kb) };
      } else {
        entry.pivotPx = [r.px, r.py];
        entry.pivotUnity = [r.px / r.w, (r.h - r.py) / r.h];
      }
      pieces.push(entry);
    }
    const data = { schema: 'hidden-harbours/tavern-street-piece@1', generatedBy: 'TavernStreet ' + rig.VERSION, family: fam.name, ppu: rig.PPU, elevationDegrees: rig.ELEVATION,
      layer: fam.layer, sizeMetres: fam.sizeMetres, notes: fam.notes,
      importHints: fam.layer === 'ground' ? { wrap: 'Repeat', filter: 'Point', compression: 'None', mipMaps: false, sRGB: true }
        : fam.layer === 'edge' ? { wrapU: 'Repeat', wrapV: 'Clamp', filter: 'Point', compression: 'None', mipMaps: false, sRGB: true }
        : { spriteMode: 2, alignment: 9, filter: 'Point', compression: 'None', mipMaps: false, tint: '#ffffffff', localScale: [1, 1, 1] },
      castsShadow: fam.layer === 'raised', lights: [], colliders: [], pieces, derivedFromRigSha256: srcHash };
    files.set('gameplay/' + fam.name + '.gameplay.json', Buffer.from(JSON.stringify(data, null, 2) + '\n'));
  }
  return files;
}
if (require.main === module) {
  for (const [name, bytes] of bake()) {
    const out = path.join(__dirname, name);
    fs.mkdirSync(path.dirname(out), { recursive: true });
    fs.writeFileSync(out, bytes);
    console.log(name, bytes.length, 'bytes');
  }
}
module.exports = { bake, fileStem, FAMILIES };
