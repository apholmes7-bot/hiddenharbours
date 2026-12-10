#!/usr/bin/env node
// Tree rig pass 6: hold the editor's bake glue (tools/tree-pass-6/glue6.js) to the rig's own harness
// (docs/art/rigs/_treeBake6.js). Both bake the given stages (mature by default) in memory; every sheet must be the
// same path, size and bytes, and Trees6.json the same text. Writes nothing. No Unity.
//
//   node tools/tree-pass-6/glue-check.mjs [stage ...]
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
const RIGS = path.join(ROOT, 'docs/art/rigs');
const DIR = 'Assets/_Project/Art/Foliage/Trees6/';
const stages = process.argv.slice(2).length ? process.argv.slice(2) : ['mature'];

for (const f of ['weatherSky.js', 'treeIsoRig4.js', 'treeMaps4.js', 'treeIsoRig6.js', '_treeBake6.js'])
  (0, eval)(fs.readFileSync(path.join(RIGS, f), 'utf8'));
(0, eval)(fs.readFileSync(path.join(ROOT, 'tools/tree-pass-6/glue6.js'), 'utf8'));

const harness = new Map();
let harnessJson = null;
await globalThis.TREE_BAKE6({ dir: DIR, stages,
  writePng: async (p, w, h, rgba) => { harness.set(p, { w, h, rgba: Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength) }); },
  writeText: async (p, t) => { harnessJson = t; } });

const G = globalThis.TREE_GLUE6, bad = [];
G.begin(DIR);
let sheets = 0, bytes = 0;
for (const key of globalThis.TreeRig6.SPECIES.map(s => s.key)) {
  for (const s of JSON.parse(G.species(key, stages))) {
    const h = harness.get(s.path);
    const b = G.take(s.path);
    sheets++; bytes += b.length;
    if (!h) { bad.push('glue only: ' + s.path); continue; }
    if (h.w !== s.w || h.h !== s.h) bad.push(s.path + ': ' + s.w + 'x' + s.h + ' vs harness ' + h.w + 'x' + h.h);
    else if (!h.rgba.equals(Buffer.from(b.buffer, b.byteOffset, b.byteLength))) bad.push(s.path + ': bytes differ');
    harness.delete(s.path);
  }
}
for (const p of harness.keys()) bad.push('harness only: ' + p);
if (G.held() !== 0) bad.push('glue still holds ' + G.held() + ' sheets');
if (G.json() !== harnessJson) bad.push('Trees6.json differs');
if (bad.length) { console.error('glue6 vs harness: ' + bad.length + ' differences\n  ' + bad.slice(0, 40).join('\n  ')); process.exit(1); }
console.log('glue6 vs harness (' + stages.join(',') + '): ' + sheets + ' sheets, ' + bytes + ' raw bytes, Trees6.json equal');
