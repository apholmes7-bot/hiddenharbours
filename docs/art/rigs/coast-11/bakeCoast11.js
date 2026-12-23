/* COAST RIG 11: the bake. Makes every picture the game would import, in the layouts and names it already has.

     node bakeCoast11.js <outDir> [--only faces,lips,floor,joins,rocks,banks] [--list]      --list writes nothing, prints names and sha256

   faces/  Sandstone_<dir>[_S76|_S62]_{index,normal,mask}.png    red-brown, 384 x 288
           SandstoneTan_<dir>...                                 tan, same places, same beds
           Till_<dir>...                                         the soil face
   lips/   TurfLip.png, TurfLip_Bank.png, TurfLip_Edge.png, TurfLip_Ledge.png, the two new ones TurfLip_Away.png and TurfLip_Side.png, and LipSeasons.json
   floor/  <Name><_Lo||_Hi>.png + _normal, _light, _detail, and TerrainRelight.json, as pass9/bakePass9.js writes them
   joins/  <Form>_sandstone.png + _unlit, _mask, _normal: 8 columns (A, B red-brown, C, D tan, then the four mirrored),
           3 rows (dry, wet, awash), and Joins.json
   rocks/  <Form>_<stone>.png + _unlit, _mask, _normal, as the rock kit's sheets (when rocks11.js is present)
   banks/  <Form>_<skin>.png + _unlit, _mask, _normal, laid out like joins/: 8 columns (A to D, then the four mirrored), 3 rows, and Banks.json
   manifest.json  every file with its size and sha256 (of the raw RGBA). No clock, no randomness: two bakes are equal. */
'use strict';
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const PNG = require('./png11.js'), C = require('./coastRig11.js');
const ROOT = path.join(__dirname, '..', '..', '..', '..');
const DIRS = ['W', 'SW', 'S', 'SE', 'E'], SLOPES = { wall: '', steep: '_S76', ramp: '_S62' }, STEP = ['_Lo', '', '_Hi'], NAMES = { red: 'Sandstone', tan: 'SandstoneTan', soil: 'Till' };
const sha = (d) => crypto.createHash('sha256').update(Buffer.from(d.buffer, d.byteOffset, d.byteLength)).digest('hex');
if (!C.LUT) { const lut = (n) => PNG.read(path.join(ROOT, 'Assets/_Project/Art/Terrain/CliffPx', n)); C.LUT = { red: lut('CliffPx_palette.png'), tan: lut('CliffPx_palette_board_bedded.png') }; C.LUT.soil = C.LUT.red; }

/* the four maps of a ground tile, by pass 9's own rules (bakePass9.js): alphas hold the pond, palette and band, and the tip bits */
const hex = (c) => '#' + c.map(v => v.toString(16).padStart(2, '0')).join('');
function tileMaps(b, name) {
  const TL = globalThis.TerrainLight6, t = b.tile, G = TL.gbuf(t, { relief: b.relief }), N = G.N, v = (k) => Uint8ClampedArray.from(TL.view(G, k, TL.UNLIT)), albedo = v('unlit'), normal = v('normal'), light = v('light'), detail = v('detail');
  if (t.pals.length > 16) throw new Error('coast-11: more than 16 palettes in ' + b.key);
  let pm = 1e-3, h0 = 1e9, h1 = -1e9; for (let i = 0; i < N; i++) { pm = Math.max(pm, G.pond[i]); h0 = Math.min(h0, G.H[i]); h1 = Math.max(h1, G.H[i]); }
  /* coast-11 leaves mark ids at 0 on every tile, so no texel is a mark's tip and the tip byte is 0 */
  for (let i = 0; i < N; i++) { albedo[i * 4 + 3] = 255; normal[i * 4 + 3] = G.pond[i] / pm * 255; light[i * 4 + 3] = t.pal[i] * 8 + G.band0[i]; detail[i * 4 + 3] = 0; }
  const row = { name, key: b.key, step: b.step, palettes: [].concat(...t.pals.map(p => p.map(hex))), heightMin: h0, heightMax: h1, heightRange: Math.max(1e-3, h1 - h0), pondMax: pm, sha256: { albedo: sha(albedo), normal: sha(normal), light: sha(light), detail: sha(detail) } };
  return { maps: { '': albedo, _normal: normal, _light: light, _detail: detail }, row };
}
/* a sheet of 8 x 3 cells from one builder(variant, tide, mirror) -> {w, h, albedo, unlit, mask, normal} */
function sheet(make) {
  let out = null; const T = ['dry', 'wet', 'awash'];
  for (let c = 0; c < 8; c++) for (let r = 0; r < 3; r++) { const b = make(c % 4, T[r], c > 3); if (!out) { out = { w: b.w * 8, h: b.h * 3, pivot: b.pivot, maps: {} }; for (const k of ['albedo', 'unlit', 'mask', 'normal']) out.maps[k] = new Uint8ClampedArray(out.w * out.h * 4); }
    for (const k of ['albedo', 'unlit', 'mask', 'normal']) for (let y = 0; y < b.h; y++) out.maps[k].set(b[k].subarray(y * b.w * 4, (y + 1) * b.w * 4), ((r * b.h + y) * out.w + c * b.w) * 4); }
  return out;
}
/* every picture, one at a time: emit(folder/name, w, h, rgba) */
function bake(emit, only) {
  const want = (k) => !only || only.includes(k), side = {};
  if (want('faces')) for (const skin of ['red', 'tan', 'soil']) for (const sl of Object.keys(SLOPES)) for (const a of DIRS) { const { ch } = C.face(skin, a, sl); for (const k of ['_index', '_normal', '_mask']) emit(`faces/${NAMES[skin]}_${a}${SLOPES[sl]}${k}`, 384, 288, ch[k]); }
  if (want('lips')) for (const n of [...Object.keys(C.LIP.STRIPS), ...Object.keys(C.LIP.FAR)]) { const s = C.lip(n, 'summer'); emit('lips/' + n, s.W, s.H, s.rgba); }
  if (want('floor') && C.FLOOR) { side.floor = []; for (const key of Object.keys(C.FLOOR.MAKE)) for (let q = 0; q < 3; q++) { const name = key[0].toUpperCase() + key.slice(1) + STEP[q], m = tileMaps(C.floor(key, q), name); side.floor.push(m.row); for (const k of Object.keys(m.maps)) emit('floor/' + name + k, 256, 256, m.maps[k]); } }
  if (want('joins') && C.JOINS) { side.joins = {}; for (const f of Object.keys(C.JOINS.FORMS)) { const s = sheet((variant, tide, mirror) => C.join(f, { variant, tide, mirror })); side.joins[f] = { cell: C.JOINS.FORMS[f].cell, pivot: s.pivot, role: C.JOINS.FORMS[f].role, height: C.JOINS.FORMS[f].height }; for (const k of Object.keys(s.maps)) emit(`joins/${f}_sandstone${k === 'albedo' ? '' : '_' + k}`, s.w, s.h, s.maps[k]); } }
  if (want('rocks') && C.ROCKS) for (const f of C.ROCKS.FORMS) for (const stone of C.ROCKS.STONES) { for (let dress = 0; dress < 3; dress++) { const s = sheet((variant, tide, mirror) => C.rock(f, { variant, tide, mirror, stone, dress })); for (const k of Object.keys(s.maps)) emit(`rocks/${C.ROCKS.NAME[f]}_${stone}${['', '_barnacled', '_weeded'][dress]}${k === 'albedo' ? '' : '_' + k}`, s.w, s.h, s.maps[k]); } }
  if (want('banks') && C.BANKS) { side.banks = {}; for (const f of Object.keys(C.BANKS.FORMS)) { const F = C.BANKS.FORMS[f]; for (const skin of F.skins) { const s = sheet((variant, tide, mirror) => C.bank(f, { skin, variant, tide, mirror })); side.banks[f] = bankCard(f, s.pivot); for (const k of Object.keys(s.maps)) emit(`banks/${f}_${skin}${k === 'albedo' ? '' : '_' + k}`, s.w, s.h, s.maps[k]); } } }
  return side;
}
/* what the placer needs to know of a bank piece: where its foot and brow are in the cell, how wide each variant stands, and whether it lies on the ground */
function bankCard(f, pivot) { const F = C.BANKS.FORMS[f], v = [0, 1, 2, 3]; return { role: F.role, skins: F.skins, cell: F.cell, pivot, browRow: C.BANKS.TOP, metres: F.metres, ground: !!F.steps, faces: F.back ? 'away' : 'you', widthM: v.map(q => +(C.bank(f, { variant: q, skin: F.skins[0] }).half / 16).toFixed(2)), openSide: v.map(q => F.steps ? 'none' : C.BANKS.SHAPE[q].open ? 'left, mirrored right' : 'none') }; }
/* a join piece described the way the rock importer reads a rock: a row for RockPx.json and a sidecar with its foot point and size */
function joinCard(form) {
  const F = C.JOINS.FORMS[form], key = form[0].toLowerCase() + form.slice(1), m = (v) => +(v / 32).toFixed(2), variants = [0, 1, 2, 3].map(v => {
    const b = C.join(form, { variant: v }), [px, py] = b.pivot, at = (x, y) => b.albedo[(y * b.w + x) * 4 + 3] > 0; let top = 0, x0 = b.w, x1 = 0, tx = px;
    out: for (let y = 0; y < b.h; y++) for (let x = 0; x < b.w; x++) if (at(x, y)) { top = y; tx = x; break out; } for (let y = py - 14; y < py; y++) for (let x = 0; x < b.w; x++) if (at(x, y)) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); }
    const foot = { x: px, y: py }; return { id: key + 'ABCD'[v], variant: v, sizeM: m(x1 - x0 + 1), topM: m(py - top), cell: [b.w, b.h], anchors: { footprint: { rx: m((x1 - x0 + 1) / 2), ry: .3, ground: foot }, perch: { x: tx, y: top, zM: m(py - top), flat: false }, snags: [], hazard: null, pool: null, weedLine: { y: py - 46, zM: m(46) }, pivot: foot } }; });
  return { row: { key, name: form, role: F.role, cell: F.cell, nativeStone: 'sandstone', stones: ['sandstone'], sidecar: `sidecar/${key}.json` }, card: { exportSymbol: 'CoastRig11', form: key, name: form, role: F.role, note: 'covers a join in the cliff', cell: F.cell, sheet: { cols: 8, rows: 3, colAxis: 'A B red-brown, C D tan, then the same 4 facing the other way', rowAxis: ['dry', 'wet', 'awash'] }, pivot: 'bottom-centre ground contact', stones: { sandstone: variants } } };
}
/* the painter as ONE script a skin, for a baker that loads a single file and asks it for PxCliffCoursed.painter(options):
   the three parts in order, then that name, with the skin already chosen */
function painterFile(skin) { return ['stone11.js', 'block11.js', 'soil11.js'].map(f => fs.readFileSync(path.join(__dirname, f), 'utf8')).join('\n') + `\nglobalThis.PxCliffCoursed = { painter: function () { return CoastRig11.painter({ skin: '${skin}' }); } };\n`; }
module.exports = { painterFile, joinCard, bankCard, bake, sheet, tileMaps, sha, DIRS, SLOPES, NAMES, STEP };
if (require.main === module) {
  const a = process.argv.slice(2), list = a.includes('--list'), only = a.includes('--only') ? a[a.indexOf('--only') + 1].split(',') : null, out = a.find((v, i) => !v.startsWith('--') && a[i - 1] !== '--only');
  if (!out && !list) { console.error('usage: node bakeCoast11.js <outDir> [--only faces,lips,floor,joins,rocks] [--list]'); process.exit(2); }
  const files = {}; const side = bake((name, w, h, d) => { files[name + '.png'] = { w, h, sha256: sha(d) }; if (list) console.log(name + '.png', w, h, sha(d)); else { const f = path.join(out, name + '.png'); fs.mkdirSync(path.dirname(f), { recursive: true }); PNG.write(f, { w, h, d }); } }, only);
  if (!list) { const J = (f, o) => fs.writeFileSync(path.join(out, f), JSON.stringify(o, null, 1) + '\n'); J('manifest.json', { schema: 'hidden-harbours/coast-11@1', files }); if (side.joins) J('joins/Joins.json', { schema: 'hidden-harbours/coast-11-joins@1', sheet: { cols: 8, rows: 3, colAxis: 'A B red-brown, C D tan, then the same four mirrored', rowAxis: ['dry', 'wet', 'awash'] }, forms: side.joins }); if (side.joins) { fs.mkdirSync(path.join(out, 'joins/sidecar'), { recursive: true }); const cards = Object.keys(C.JOINS.FORMS).map(joinCard); J('joins/RockPx.forms.json', cards.map(q => q.row)); for (const q of cards) J('joins/' + q.row.sidecar, q.card); } if (side.banks) J('banks/Banks.json', { schema: 'hidden-harbours/coast-11-bank-pieces@1', sheet: { cols: 8, rows: 3, colAxis: 'A B plain ends, C D open on the left, then the four mirrored', rowAxis: ['dry', 'wet', 'awash'] }, pxPerMetreOfHeight: +C.BANKS.PXM.toFixed(3), forms: side.banks }); if (side.floor) J('floor/TerrainRelight.json', { kit: 'coast-11 ground', version: 1, light: 'terrainLight6.js', driver: 'bakeCoast11.js', size: 256, ladder: STEP, tiles: side.floor }); if (!only || only.includes('faces')) { fs.mkdirSync(path.join(out, 'painter'), { recursive: true }); for (const k of ['red', 'tan', 'soil']) fs.writeFileSync(path.join(out, 'painter', `coast11Painter.${k}.js`), painterFile(k)); } if (!only || only.includes('lips')) fs.copyFileSync(path.join(__dirname, 'LipSeasons.json'), path.join(out, 'lips/LipSeasons.json')); console.log(Object.keys(files).length + ' pictures'); }
}
