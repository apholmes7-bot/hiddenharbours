'use strict';
/* Bakes every picture and every file of faces.  Same input, same bytes.  Node 18 or later, nothing to install.
     node docs/art/rigs/catch-storage-1/bake.cjs [--out=<dir>]        writes sheets/, held/ and manifest.json; four processes */
const fs = require('fs'), path = require('path'), cp = require('child_process'), crypto = require('crypto');
const { load } = require('./lib/load.cjs'), I = require('./lib/img.cjs'), HERE = __dirname;
const FACE = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], cw = (k) => (8 - k) % 8, WET = ['crust', 'shell', 'lobster', 'crab', 'greencrab', 'mussel', 'clam', 'oyster', 'scallop'];
// cells down (rows) or across, all of one size
function join(cells, down) { const { w, h } = cells[0], n = cells.length, o = I.make(down ? w : w * n, down ? h * n : h); cells.forEach((c, i) => { for (let y = 0; y < h; y++) o.rgba.set(c.rgba.subarray(y * w * 4, (y + 1) * w * 4), ((down ? i * h + y : y) * o.w + (down ? 0 : i * w)) * 4); }); return o; }
function trim(im, px, py) { let x0 = im.w, y0 = im.h, x1 = -1, y1 = -1; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.rgba[(y * im.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } const o = I.sub(im, x0, y0, x1 - x0 + 1, y1 - y0 + 1); o.px = px - x0; o.py = py - y0; return o; }
const D8 = [0, 1, 2, 3, 4, 5, 6, 7];
/* every file this kit makes: { file, group, replaces, cell, pivot, layout, look, step, make() } ; make gives a picture or a text */
function plan() {
  const { g } = load(), C = g.CatchFill, B = g.CatchContainers, out = [], add = (o) => out.push(o), laid = new Map();
  const fill = (id, look, step, d) => { const k = id + look + d, c = B[id]; if (!laid.has(k)) laid.set(k, C.settle(c, look, d)); return C.compose(c, laid.get(k), step, d); };
  // the pail: rows turn counter-clockwise, as its rig has them
  const P = { group: 'pail', cell: [48, 52], pivot: [24, 42], layout: '8 rows; row r is the pail turned r x 45 degrees counter-clockwise, as today' };
  add({ ...P, file: 'Bucket_pail_empty.png', replaces: true, step: 'empty', make: () => join(D8.map((d) => ({ w: 48, h: 52, rgba: B.pail.view(d).rgba })), true) });
  for (const l of g.CatchLooks.LOOKS) for (const s of B.pail.steps) { const R = ['fish', 'shell', 'crust'].includes(l);
    add({ ...P, file: `Bucket_pail_${s}_${l}.png`, replaces: R, look: l, step: s, make: () => join(D8.map((d) => fill('pail', l, s, d)), true) });
    if (WET.includes(l) && g.StorageWater) add({ ...P, file: `Bucket_pail_${s}_${l}_wet.png`, replaces: false, look: l, step: s, wet: true, make: () => join(D8.map((d) => g.StorageWater.wet(fill('pail', l, s, d), s, d)), true) }); }
  for (const w of g.StorageLaid.WHAT) add({ group: 'laid', file: `LaidTool_clam_bucket_${w}.png`, replaces: w === 'empty' || w === 'clams', cell: [32, 32], pivot: [16, 16], layout: '8 cells; the mouth points k x 45 degrees clockwise from north', look: w, step: w === 'empty' ? 'empty' : 'laid', make: () => join(D8.map((k) => g.StorageLaid.view(w, k))) });
  const H = { group: 'hod', cell: [40, 40], pivot: [20, 30], layout: '8 rows clockwise from north; draw back, heap, front' };
  for (const l of ['back', 'front']) add({ ...H, file: `Hod2_${l}.png`, replaces: true, step: 'empty', make: () => join(D8.map((k) => ({ w: 40, h: 40, rgba: g.StorageHod[l](cw(k)) })), true) });
  for (const l of B.hod.looks) for (const s of B.hod.steps) add({ ...H, file: `Hod2_heap_${s}${l === 'clam' ? '' : '_' + l}.png`, replaces: l === 'clam', look: l, step: s, make: () => join(D8.map((k) => fill('hod', l, s, cw(k))), true) });
  // in two hands: one trimmed picture a facing
  const SC = g.StorageCarry, cap = (s) => s[0].toUpperCase() + s.slice(1), carry = (name, l, s, d, draw, R) => { let im = null; const get = () => im || (im = trim(draw(), SC.CX, SC.CY)), o = { group: 'carry', file: name, replaces: R, look: l, step: s, facing: FACE[cw(d)], layout: 'one picture, trimmed', make: get }; Object.defineProperty(o, 'cell', { enumerable: true, get: () => [get().w, get().h] }); Object.defineProperty(o, 'pivot', { enumerable: true, get: () => [get().px, get().py] }); add(o); };
  D8.forEach((d) => { const FC = FACE[cw(d)]; for (const [id, n, plain] of [['tray', 'CarryFishTray', 'fish'], ['tote', 'CarryClamTote', 'shell']]) { carry(`${n}_Empty_${FC}.png`, null, 'empty', d, () => ({ w: SC.N, h: SC.N, rgba: B[id].view(d).rgba }), true);
      for (const l of B[id].looks) for (const s of B[id].steps) carry(`${n}_${cap(s)}${l === plain ? '' : '_' + l}_${FC}.png`, l, s, d, () => fill(id, l, s, d), l === plain); }
    for (const k of ['lobster', 'crab']) for (const s of ['part', 'full']) carry(`CarryLobsterCrate_${cap(s)}${k === 'crab' ? '_crab' : ''}_${FC}.png`, k, s, d, () => g.StorageCrate.view(k, s, d), false);
    for (const k of ['lobster', 'crab']) for (const s of ['part', 'full']) carry(`CarryLobsterCrateOpen_${cap(s)}${k === 'crab' ? '_crab' : ''}_${FC}.png`, k, s, d, () => fill('carryOpen', k, s, d), false); });
  // on deck
  const SD = g.StorageDeck, T = { group: 'deck', cell: [48, 48], pivot: [24, 30], layout: '8 cells clockwise from north', replaces: false };
  add({ ...T, file: 'DeckTray_Empty.png', step: 'empty', make: () => join(D8.map((k) => ({ w: 48, h: 48, rgba: B.deck.view(cw(k)).rgba }))) });
  add({ ...T, file: 'DeckTray_Empty_ice.png', step: 'empty', ice: true, make: () => join(D8.map((k) => { const v = B.deckIce.view(cw(k)), rgba = new Uint8ClampedArray(v.rgba); B.deckIce.bed(rgba, v, cw(k), 0); return { w: 48, h: 48, rgba }; })) });
  add({ ...T, file: 'DeckTray_Lid.png', step: 'lid', make: () => join(D8.map((k) => SD.lid(cw(k)))) });
  for (const l of B.deck.looks) for (const s of B.deck.steps) for (const id of ['deck', 'deckIce']) add({ ...T, file: `DeckTray_${s}_${l}${id === 'deck' ? '' : '_ice'}.png`, look: l, step: s, ice: id !== 'deck', make: () => join(D8.map((k) => fill(id, l, s, cw(k)))) });
  const O = { group: 'crate', cell: [36, 36], pivot: [18, 24], layout: "8 cells, in DeckCrate.png's own order", replaces: false };
  add({ ...O, file: 'DeckCrateOpen_Empty.png', step: 'empty', make: () => join(D8.map((k) => ({ w: 36, h: 36, rgba: B.open.view(cw(k)).rgba }))) });
  for (const s of B.open.steps) add({ ...O, file: `DeckCrateOpen_${cap(s)}.png`, look: 'lobster', step: s, make: () => join(D8.map((k) => fill('open', 'lobster', s, cw(k)))) });
  add({ ...O, file: 'DeckCrateStack.png', cell: [36, SD.stackCell.h], pivot: [SD.stackCell.px, SD.stackCell.py], step: 'shut, two high', make: () => join(D8.map((k) => SD.stack(k))) });
  // the later parts add their own rows
  for (const k of ['market', 'cold', 'dried', 'pallets']) for (const o of require(`./lib/${k}.cjs`).plan({ join })) add(o);
  for (const o of require('./lib/snow.cjs').plan(out)) add(o);
  // faces
  const J = (file, make, o) => add(Object.assign({ kind: 'faces', group: 'held', file, replaces: false, make }, o));
  J('pail_empty.json', () => g.StorageHeld.pail('empty'), { step: 'empty', max: 250 });
  for (const l of g.CatchLooks.LOOKS) for (const s of B.pail.steps) J(`pail_${s}_${l}.json`, () => g.StorageHeld.pail(s, l), { look: l, step: s, max: 250 });
  for (const ice of [false, true]) { const x = ice ? '_ice' : ''; J(`deckTray_empty${x}.json`, () => SD.trayFaces('empty', null, ice), { step: 'empty', ice, max: 400 }); for (const l of B.deck.looks) for (const s of B.deck.steps) J(`deckTray_${s}_${l}${x}.json`, () => SD.trayFaces(s, l, ice), { look: l, step: s, ice, max: 400 }); }
  J('deckTray_lid.json', () => SD.lidFaces(), { step: 'lid', max: 400 }); for (const s of ['empty', 'part', 'full']) J(`crateOpen_${s}.json`, () => SD.openFaces(s), { step: s, max: 400 }); J('crateStack.json', () => SD.stackFaces(), { step: 'shut, two high', max: 400 });
  return out;
}
const text = (o) => { const { faces, materials, ...head } = o; return JSON.stringify(head, null, 1).replace(/\n\}$/, '') + `,\n "materials": ${JSON.stringify(materials)},\n "faces": [\n  ${faces.map((f) => JSON.stringify(f)).join(',\n  ')}\n ]\n}\n`; };
function bytes(o) { const m = o.make(); if (o.kind === 'faces') return { buf: Buffer.from(text(m)), faces: m.faces.length }; if (Buffer.isBuffer(m)) return { buf: m, w: m.readUInt32BE(16), h: m.readUInt32BE(20) }; return { buf: I.PNG.encode(m.w, m.h, m.rgba), w: m.w, h: m.h }; }
const dirOf = (o) => (o.kind === 'faces' ? 'held/' : o.folder ? 'sheets/' + o.folder + '/' : 'sheets/');
function row(o, b) { const r = { file: dirOf(o) + o.file, state: o.replaces ? 'R' : 'N', group: o.group }; if (o.kind === 'faces') { r.faces = b.faces; r.mostFaces = o.max; } else { r.size = [b.w, b.h]; if (o.cell) r.cell = o.cell; if (o.pivot) r.pivot = o.pivot; if (o.layout) r.layout = o.layout; if (o.facing) r.facing = o.facing; } if (o.target) r.replaces = o.target; if (o.look) r.look = o.look; if (o.step) r.step = o.step; if (o.ice) r.ice = true; if (o.wet) r.wet = true; r.sha256 = crypto.createHash('sha256').update(b.buf).digest('hex'); return r; }
module.exports = { plan, bytes, join, trim, FACE, cw, dirOf };
if (require.main === module) {
  const out = (process.argv.find((a) => a.startsWith('--out=')) || '').slice(6) || HERE, part = process.argv.find((a) => a.startsWith('--part='));
  if (part) { const [i, n] = part.slice(7).split('/').map(Number), rows = [], all = plan(), key = (o) => o.group + '|' + (o.look || '') + '|' + (o.facing || ''), ks = [...new Set(all.map(key))];
    all.forEach((o, k) => { if (ks.indexOf(key(o)) % n !== i) return; const b = bytes(o), f = path.join(out, dirOf(o), o.file); fs.mkdirSync(path.dirname(f), { recursive: true }); let ch = 1; if (fs.existsSync(f) && fs.readFileSync(f).equals(b.buf)) ch = 0; else fs.writeFileSync(f, b.buf); rows.push([k, ch, row(o, b)]); }); process.stdout.write(JSON.stringify(rows)); }
  else Promise.all([0, 1, 2, 3].map((i) => new Promise((ok, no) => cp.execFile(process.execPath, [__filename, `--part=${i}/4`, `--out=${out}`], { maxBuffer: 1 << 26 }, (e, so, se) => (e ? no(new Error(se)) : ok(JSON.parse(so))))))).then((r) => { const rows = r.flat().sort((a, b) => a[0] - b[0]);
    fs.writeFileSync(path.join(out, 'manifest.json'), '{\n "about": "Every file of this kit. state R replaces a picture of the game by the same name, N is new. cell and pivot in pixels, the pivot from the cell\'s top left corner. 32 px = 1 m.",\n "files": [\n  ' + rows.map((x) => JSON.stringify(x[2])).join(',\n  ') + '\n ]\n}\n'); console.log(`${rows.length} files, ${rows.reduce((s, x) => s + x[1], 0)} changed`); });
}
