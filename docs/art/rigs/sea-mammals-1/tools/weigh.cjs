'use strict';
/* The humpback as pictures and as one bending body, in bytes. Three clips: travel under, roll, tail up. */
const T = require('./sheets.cjs'), { L } = T, zlib = require('zlib'), R = T.rigOf('humpbackWhale'), M = R.bodyMesh(), C = R.clips(), three = ['travel', 'roll', 'tail_up'];
const out = {}; let raw = 0, file = 0, n = 0; const all = { raw: 0, file: 0, n: 0 }; const K = JSON.parse(L.fs.readFileSync(L.ROOT + '/contracts/HumpbackWhale.contract.json')).sheets; for (const s of K) { const f = L.fs.statSync(L.ROOT + '/sheets/' + s.sheet).size, r = s.width * s.height * 4; all.raw += r; all.file += f; all.n++; if (three.some((a) => s.columnOrder.some((o) => o.anim === a))) { raw += r; file += f; n++; } }
const V = M.points.length, F = M.faces.length, B = M.bones.length;
// position 12, normal 12, uv 8, 4 bone numbers 4, 4 weights 8 bytes a point; 2 bytes an index; a clip = 7 floats a bone and frame
const mesh = V * 44 + F * 3 * 2, clip = (l) => l.reduce((s, a) => s + C[a].frames.length * B * 28, 0), pack = zlib.gzipSync(Buffer.from(JSON.stringify({ M, C }))).length;
out.pictures = { clips: three, sheets: n, unpackedMiB: +(raw / 1048576).toFixed(1), filesMB: +(file / 1e6).toFixed(2) }; out.allPictures = { sheets: all.n, unpackedMiB: +(all.raw / 1048576).toFixed(1), filesMB: +(all.file / 1e6).toFixed(2) };
out.mesh = { points: V, triangles: F, bones: B, bodyKB: +(mesh / 1024).toFixed(1), threeClipsKB: +(clip(three) / 1024).toFixed(1), allClipsKB: +(clip(Object.keys(C)) / 1024).toFixed(1), asFileKB: +(pack / 1024).toFixed(1) };
L.fs.writeFileSync(L.ROOT + '/contracts/weighing.json', JSON.stringify(out, null, 1) + '\n'); console.log(JSON.stringify(out));
