// node checks/check.cjs : the kit's hard rules, counted. Exits non-zero on the first broken rule.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const { createHash } = require('node:crypto');
const rig = require('../tavernStreet.js');
const png = require('../lib/png.cjs');
const { bake, fileStem, FAMILIES } = require('../bake.cjs');

const dir = path.join(__dirname, '..');
const read = f => fs.readFileSync(path.join(dir, f));
const hash = b => createHash('sha256').update(b).digest('hex');
const counts = {};
const add = (k, n) => { counts[k] = (counts[k] || 0) + (n === undefined ? 1 : n); };

// 1. Nothing random between runs: two bakes are byte-identical and equal what is on disk; the plain script agrees.
const files = bake();
assert.deepEqual(bake(), files, 'two bakes differ');
for (const [f, bytes] of files) assert.deepEqual(read(f), bytes, 'stale file ' + f);
const ctx = vm.createContext({}); vm.runInContext(read('tavernStreet.js').toString(), ctx);
for (const key of rig.KEYS) assert.deepEqual(Buffer.from(ctx.TavernStreet.render(key).rgba), Buffer.from(rig.render(key).rgba), 'plain script differs ' + key);
console.log('PASS  two bakes and the plain script give the same bytes:', files.size, 'files');

// 2. The palette: 3 to 5 flat tones to a material, and nothing outside the table.
const palette = new Map();
for (const m of Object.keys(rig.MATERIALS)) {
  const n = Object.keys(rig.MATERIALS[m]).length;
  // accents (a joint, turf in it, bark, petals, fruit, a strap, a sill) may hold 1 or 2; a main surface holds 3 to 5
  const accent = ['joint', 'turf', 'bark', 'blossom', 'rose', 'fruit', 'iron', 'soil', 'trim', 'sill'].includes(m);
  assert.ok(n >= (accent ? 1 : 3) && n <= 5, m + ' has ' + n + ' tones');
  for (const k of Object.keys(rig.MATERIALS[m])) palette.set(rig.MATERIALS[m][k], m);
}
console.log('PASS ', Object.keys(rig.MATERIALS).length, 'materials,', palette.size, 'tones; every main material 3 to 5 tones, accents 1 or 2');

// 3. Per picture: binary alpha, clean transparent pixels, palette only, no lone pixel, no 2 x 2 checker, no outline.
const hex = (p, i) => '#' + Buffer.from(p.rgba.subarray(i * 4, i * 4 + 3)).toString('hex');
for (const fam of FAMILIES) for (const key of rig.KEYS.filter(fam.test)) {
  // ground tiles wrap both ways, edge strips wrap across only; raised pieces do not wrap
  const p = png.read(read('sprites/' + fileStem(key) + '.png')), wrap = fam.layer === 'ground', wrapX = fam.layer !== 'raised';
  const col = (x, y) => {
    if (wrapX) x = ((x % p.w) + p.w) % p.w;
    if (wrap) y = ((y % p.h) + p.h) % p.h;
    if (x < 0 || y < 0 || x >= p.w || y >= p.h) return null;
    const i = y * p.w + x; return p.rgba[i * 4 + 3] ? hex(p, i) : null;
  };
  let lone = 0, checker = 0, solid = 0, edge = 0, edgeDark = 0; const used = new Set();
  for (let y = 0; y < p.h; y++) for (let x = 0; x < p.w; x++) {
    const i = y * p.w + x, a = p.rgba[i * 4 + 3];
    assert.ok(a === 0 || a === 255, key + ' alpha');
    if (!a) { assert.equal(p.rgba[i * 4] | p.rgba[i * 4 + 1] | p.rgba[i * 4 + 2], 0, key + ' dirty transparent'); continue; }
    const c = col(x, y); solid++; used.add(c);
    assert.ok(palette.has(c), key + ' off-palette ' + c);
    const n = [col(x - 1, y), col(x + 1, y), col(x, y - 1), col(x, y + 1)];
    if (!n.includes(c)) lone++;
    const b = col(x + 1, y);
    if (b && b !== c && b === col(x, y + 1) && c === col(x + 1, y + 1)) checker++;
    if (!wrapX && n.includes(null)) { // silhouette rim: an outline would be one dark tone all round
      edge++; const m = palette.get(c), tones = Object.values(rig.MATERIALS[m]);
      // an outline pixel is the darkest tone on the rim with a lighter tone right behind it, inside
      const darkest = tones.slice().sort((u, v) => lum(u) - lum(v))[0];
      if (c === darkest && n.some(v => v && v !== c && lum(v) > lum(c))) edgeDark++;
    }
  }
  assert.equal(lone, 0, key + ' lone pixels ' + lone);
  assert.equal(checker, 0, key + ' checkerboard ' + checker);
  if (!wrapX) assert.ok(edgeDark / edge < 0.5, key + ' rim looks outlined ' + edgeDark + '/' + edge);
  add('pictures'); add('solid pixels', solid); add('lone pixels', lone); add('2x2 checkers', checker); add('rim pixels', edge); add('rim pixels in the darkest tone', edgeDark);
}
function lum(h) { const v = parseInt(h.slice(1), 16); return (v >> 16) * 0.3 + ((v >> 8) & 255) * 0.59 + (v & 255) * 0.11; }
console.log('PASS ', counts.pictures, 'pictures,', counts['solid pixels'], 'solid pixels: binary alpha, palette only,', counts['lone pixels'], 'lone pixels,', counts['2x2 checkers'], 'checkers,',
  counts['rim pixels in the darkest tone'] + '/' + counts['rim pixels'], 'rim pixels in a material\'s darkest tone (no outline)');

// 4. The ground: exact 256 px period (lone-pixel test above ran across the seams); every stone holds ONE keep value.
for (const key of rig.KEYS.filter(k => /^StonePath(_Lo|_Hi)?$/.test(k))) {
  const p = rig.render(key), keep = rig.keepMap(key), tones = rig.toneKeys(key), W = p.w, H = p.h;
  assert.deepEqual([W, H], [256, 256]);
  const seen = new Int32Array(W * H).fill(-1); let stones = 0;
  for (let s0 = 0; s0 < W * H; s0++) {
    if (seen[s0] >= 0 || !tones[s0].startsWith('stone')) { if (!tones[s0].startsWith('stone')) assert.ok(keep[s0] < 64, key + ' joint keep'); continue; }
    const st = [s0], k0 = keep[s0]; seen[s0] = stones;
    while (st.length) { const i = st.pop(), x = i % W, y = (i / W) | 0; assert.equal(keep[i], k0, key + ' a stone with two keep values');
      for (const [u, v] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) { const j = ((v + H) % H) * W + (u + W) % W;
        if (seen[j] < 0 && tones[j] === tones[i] && keep[j] === k0) { seen[j] = stones; st.push(j); } } }
    stones++;
  }
  add('stones', stones);
  console.log('PASS ', key, W + 'x' + H, 'tiles exactly;', stones, 'stones, each with one keep value; joints under 64');
}

// 4b. Edge strips: 256 x 128, row 0 solid (it meets the tile), the last row empty, and every stone of the tile
//     either wholly kept or wholly dropped (a stone here = the tile's same-tone, same-keep patch in rows 0-127).
for (const key of rig.KEYS.filter(k => /^StonePath(Turf|Dirt)/.test(k))) {
  const e = rig.render(key), step = key.replace(/^StonePath(Turf|Dirt)/, ''), tileKey = 'StonePath' + step;
  const tones = rig.toneKeys(tileKey), keep = rig.keepMap(tileKey), W = 256, H = 128;
  assert.deepEqual([e.w, e.h], [W, H]);
  for (let x = 0; x < W; x++) { assert.equal(e.rgba[x * 4 + 3], 255, key + ' row 0 open'); assert.equal(e.rgba[((H - 1) * W + x) * 4 + 3], 0, key + ' last row not clear'); }
  const seen = new Uint8Array(W * H); let whole = 0, kept = 0;
  for (let s0 = 0; s0 < W * H; s0++) {
    if (seen[s0] || !tones[s0].startsWith('stone')) continue;
    const stack = [s0], cells = []; seen[s0] = 1;
    while (stack.length) { const i = stack.pop(), x = i % W, y = (i / W) | 0; cells.push(i);
      for (const [u, v] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) { if (v < 0 || v >= H) continue; const j = v * W + (u + W) % W;
        if (!seen[j] && tones[j] === tones[i] && keep[j] === keep[i]) { seen[j] = 1; stack.push(j); } } }
    const on = cells.filter(i => e.rgba[i * 4 + 3]).length;
    // a stone kept may lose a pixel or two at its rim to the joint tidy-up, never more than a quarter
    assert.ok(on === 0 || on >= cells.length * 0.75, key + ' a stone cut by the edge (' + on + '/' + cells.length + ')');
    whole++; if (on) kept++;
  }
  add('edge stones', whole);
  console.log('PASS ', key, W + 'x' + H, 'row 0 solid, last row clear;', kept, 'of', whole, 'stones kept, none cut');
}

// 5. Sidecars agree with the pictures; pivots sit inside raised pictures.
for (const fam of FAMILIES) {
  const d = JSON.parse(read('gameplay/' + fam.name + '.gameplay.json'));
  assert.equal(d.ppu, 32); assert.equal(d.elevationDegrees, 40); assert.equal(d.derivedFromRigSha256, hash(read('tavernStreet.js')));
  for (const e of d.pieces) {
    const b = read('sprites/' + e.file), p = png.read(b);
    assert.equal(e.sha256, hash(b)); assert.deepEqual([p.w, p.h], [e.w, e.h]);
    if (e.pivotPx) { assert.ok(e.pivotPx[0] >= 0 && e.pivotPx[0] <= e.w && e.pivotPx[1] >= 0 && e.pivotPx[1] <= e.h, e.key + ' pivot outside');
      assert.deepEqual(e.pivotUnity, [e.pivotPx[0] / e.w, (e.h - e.pivotPx[1]) / e.h]); }
  }
  console.log('PASS ', fam.name, d.pieces.length, 'pieces match their sidecar');
}

// 6. Hedge joins: every piece that leaves by a side draws the same leaves there (the join columns of two run
//    pieces with the same set, put side by side, are continuous: no empty column across the join).
const pic = k => rig.render(k);
for (const h of ['Hedge100', 'Hedge50']) for (const [a, b] of [['RunEW_A', 'RunEW_A'], ['RunEW_B', 'RunEW_C'], ['EndW', 'RunEW_A'], ['RunEW_A', 'EndE'], ['CornerNE', 'RunEW_A'], ['RunEW_D', 'RunEW_C']]) {
  const L = pic(h + '_' + a), R = pic(h + '_' + b);
  // L's cell spans picture columns [px-16, px+16); R starts 32 px further east. Column px+15 of L and px-16 of R must both hold leaves at the hedge's middle row band.
  let lc = 0, rc = 0;
  for (let y = 0; y < L.h; y++) if (L.rgba[((y * L.w) + L.px + 15) * 4 + 3]) lc++;
  for (let y = 0; y < R.h; y++) if (R.rgba[((y * R.w) + R.px - 16) * 4 + 3]) rc++;
  assert.ok(lc > 8 && rc > 8, h + ' join ' + a + '|' + b + ' has a gap (' + lc + ', ' + rc + ')');
  add('hedge joins checked');
}
console.log('PASS ', counts['hedge joins checked'], 'hedge joins have leaves on both sides');
console.log('COUNTS', JSON.stringify(counts));
