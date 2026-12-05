'use strict';
/* check-kit.cjs: holds the yard and lane kit to the look rules and its data to the patterns (Node 18+, built-ins only).
   Run from the repository root:  node docs/art/rigs/yard-and-lane-kit/checks/check-kit.cjs
     --pictures-from <dir>   check only the look rules, on the pictures under another tree (e.g. an older bake), and stop
   Last line: RESULT: PASS or RESULT: FAIL. */
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..');
const { rows, RUNS, SPRITE_DIR, DATA_DIR } = require('../lib/catalogue.cjs');
const { finish } = require('../lib/finish.cjs'), PNG = require('../lib/png.cjs'), R = require('../lib/raster.cjs');
const abs = (rel) => path.join(ROOT, rel), read = (rel) => fs.readFileSync(abs(rel), 'utf8').replace(/\r\n/g, '\n');
const Pc = require('../yardLanePieces.cjs');
const argAt = process.argv.indexOf('--pictures-from'), OTHER = argAt > 0 ? path.resolve(process.argv[argAt + 1]) : null;
let fails = 0, checks = 0;
const ok = (cond, what) => { checks++; if (!cond) { fails++; console.log('FAIL  ' + what); } return cond; };
const section = (s) => console.log('-- ' + s);

/* ---- pictures ---- */
section('pictures: ' + rows.length);
const KEYLINES = new Set(['1a1c22', '101d21']);
const hex = (p, i) => ((p[i] << 16) | (p[i + 1] << 8) | p[i + 2]).toString(16).padStart(6, '0');
const toneHex = (c) => c.map(v => v.toString(16).padStart(2, '0')).join('');
const STONES = new Set([toneHex(Pc.T.gLight), toneHex(Pc.T.gDark)]), GRAVEL = toneHex(Pc.T.gBase), TRACK = toneHex(Pc.T.gTrack);
// tones round 2 retired: the gravel's darker verge and worn band, the flagstones' darker bottom lip
const RETIRED = { LANE: new Set(['6e5f4b', '877c69']), FLAG: new Set(['7a786f']) };
const N4 = (x, y) => [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]];
/* a pixel of tone c is held when some 2 x 2 square of c contains it: the smallest flat shape the owner allows */
const held2 = (at, x, y, c) => [[0, 0], [-1, 0], [0, -1], [-1, -1]].some(([dx, dy]) => at(x + dx, y + dy) === c && at(x + dx + 1, y + dy) === c && at(x + dx, y + dy + 1) === c && at(x + dx + 1, y + dy + 1) === c);
const hedgeKind = (name) => name.startsWith('hedgeLow') ? 'hedgeLow' : 'hedge';
/* 4-connected patches of one tone: [{ tone, size }] */
function patches(w, h, at) {
  const seen = new Uint8Array(w * h), out = [];
  for (let y0 = 0; y0 < h; y0++) for (let x0 = 0; x0 < w; x0++) { const c = at(x0, y0); if (c === null || seen[y0 * w + x0]) continue;
    const st = [[x0, y0]]; seen[y0 * w + x0] = 1; let n = 0;
    while (st.length) { const [x, y] = st.pop(); n++; for (const [X, Y] of [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]) if (at(X, Y) === c && !seen[Y * w + X]) { seen[Y * w + X] = 1; st.push([X, Y]); } }
    out.push({ tone: c, size: n }); }
  return out;
}
for (const r of rows) {
  const rel = r.sprite, src = OTHER ? path.join(OTHER, rel) : abs(rel); if (!ok(fs.existsSync(src), rel + ' is missing (run bake.cjs)')) continue;
  const img = PNG.read(src), fresh = finish(r.draw()), { w, h, rgba } = img;
  if (!OTHER) ok(w === fresh.w && h === fresh.h && Buffer.compare(Buffer.from(rgba.buffer, rgba.byteOffset, rgba.byteLength), Buffer.from(fresh.rgba.buffer, fresh.rgba.byteOffset, fresh.rgba.byteLength)) === 0,
    rel + ' differs from a fresh draw (re-run bake.cjs)');
  let alpha = 0, key = 0, lone = 0, speck = 0, checker = 0; const cols = new Set();
  const at = (x, y) => (x < 0 || y < 0 || x >= w || y >= h) ? null : (rgba[(y * w + x) * 4 + 3] ? hex(rgba, (y * w + x) * 4) : null);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const i = (y * w + x) * 4, a = rgba[i + 3]; if (a !== 0 && a !== 255) alpha++; if (!a) continue;
    const c = hex(rgba, i); cols.add(c); if (KEYLINES.has(c)) key++;
    const n4 = [at(x - 1, y), at(x + 1, y), at(x, y - 1), at(x, y + 1)];
    if (n4.every(v => v !== null && v === n4[0] && v !== c)) lone++;
    // a speck: no neighbour inside the picture of its own tone (on a silhouette too) -- the noise the owner rules out
    if (![[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]].some(([X, Y]) => X >= 0 && Y >= 0 && X < w && Y < h && at(X, Y) === c)) speck++;
    if (x + 3 < w && y + 3 < h) { const b = at(x + 1, y); let chk = b !== null && b !== c;
      for (let yy = 0; chk && yy < 4; yy++) for (let xx = 0; chk && xx < 4; xx++) if (at(x + xx, y + yy) !== ((xx + yy) % 2 ? b : c)) chk = false; if (chk) checker++; }
  }
  ok(alpha === 0, `${rel}: ${alpha} pixels with alpha other than 0 or 255`);
  ok(key === 0, `${rel}: ${key} pixels in a retired keyline colour`);
  ok(lone === 0, `${rel}: ${lone} lone pixels (4 neighbours one other colour)`);
  ok(speck === 0, `${rel}: ${speck} single-pixel specks (no neighbour of the same tone); allowed: 0`);
  const P4 = patches(w, h, at);
  if (RETIRED[r.fam]) { let old = 0; for (const c of cols) if (RETIRED[r.fam].has(c)) old++; ok(old === 0, `${rel}: uses ${old} retired tone(s) (the darker verge / lip)`); }
  if (r.fam === 'HEDGE') { const small = P4.filter(p => p.size < 3).length;   // texture patches are shapes of 3 px and more
    ok(small === 0, `${rel}: ${small} patches under 3 px (texture must be shapes, not specks)`);
    // texture cells are flat shapes 2 px or more each way: every pixel of a cell tone inside the picture is held by a 2 x 2
    const G = Pc.HG[hedgeKind(r.name)], bases = new Set(['top', 's', 'e'].map(f => toneHex(G.pal[f][1])));
    const cells = new Set(['top', 's', 'e'].flatMap(f => [toneHex(G.pal[f][0]), toneHex(G.pal[f][2])]).filter(c => !bases.has(c))); let thin = 0;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = at(x, y); if (c && cells.has(c) && N4(x, y).every(([X, Y]) => at(X, Y)) && !held2(at, x, y, c)) thin++; }
    ok(thin === 0, `${rel}: ${thin} cell pixels not in a 2 x 2 of their tone (a shape under 2 px)`); }
  if (r.fam === 'LANE') { let stone = 0, plain = 0, thin = 0, rim = 0;
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = at(x, y); if (!c) continue;
      if (STONES.has(c)) stone++; else if (c === GRAVEL) plain++;
      if ((STONES.has(c) || c === TRACK) && !held2(at, x, y, c)) thin++;
      // the edge onto grass (a clear pixel beside it inside the frame) is the plain gravel itself: no darker verge
      if (c !== GRAVEL && N4(x, y).some(([X, Y]) => X >= 0 && Y >= 0 && X < w && Y < h && at(X, Y) === null)) rim++; }
    const big = P4.filter(p => STONES.has(p.tone) && p.size > 8).length, cover = stone / Math.max(1, stone + plain);
    ok(cover >= 0.06 && cover <= 0.12, `${rel}: stones cover ${(100 * cover).toFixed(1)}% of the gravel; expected 6-12% (few, calm stones on a flat base)`);
    ok(big === 0, `${rel}: ${big} stone clusters over 8 px`);
    ok(thin === 0, `${rel}: ${thin} stone or track pixels not in a 2 x 2 of their tone (a shape under 2 px)`);
    ok(rim === 0, `${rel}: ${rim} edge pixels onto the grass are not the plain gravel tone (a verge band)`); }
  if (r.fam === 'FLAG') { let step = 0;   // each slab one flat tone, slabs parted by clear joints: no tone change between touching pixels
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = at(x, y); if (!c) continue; for (const [X, Y] of [[x + 1, y], [x, y + 1]]) { const d = at(X, Y); if (d && d !== c) step++; } }
    ok(step === 0, `${rel}: ${step} tone changes not across a clear joint (a lip or edge line inside a slab)`); }
  ok(checker === 0, `${rel}: ${checker} 4x4 two-tone checkerboards (dither)`);
  ok(cols.size <= 24, `${rel}: ${cols.size} colours (flat stepped tones expect a small ramp set)`);
  ok(fresh.px >= 0 && fresh.px <= w && fresh.py >= 0 && fresh.py <= h, `${rel}: the pivot lies outside the picture`);
  // one pixel size: 32 px a metre east, 20.57 px a metre north, 24.51 px a metre up
  if (r.layer === 'floor') {
    ok(w === Math.round(32 * r.size.e), `${rel}: floor width ${w} px, expected 32 x ${r.size.e} m`);
    ok(h === Math.ceil(R.DEPTH * r.size.n - 1e-6), `${rel}: floor height ${h} px, expected ceil(20.57 x ${r.size.n} m)`);
  } else {
    const need = Math.round(R.LIFT * r.size.h);
    ok(h >= need - 1, `${rel}: height ${h} px is short of ${r.size.h} m standing (${need} px)`);
    if (r.name === 'picketEW' || r.name === 'picketPostBayEW') ok(w === 32, `${rel}: an east-west picket bay is ${w} px wide, expected 32`);
  }
  if (OTHER) continue;
  // its meta
  const meta = fs.existsSync(abs(rel + '.meta')) ? read(rel + '.meta') : '';
  if (!ok(meta, rel + '.meta is missing')) continue;
  ok(/^  spritePixelsToUnits: 32$/m.test(meta), rel + '.meta: PPU is not 32');
  ok(/^    filterMode: 0$/m.test(meta), rel + '.meta: filter is not point');
  ok((meta.match(/^    textureCompression: (\d+)$/mg) || ['x']).every(l => / 0$/.test(l)), rel + '.meta: a platform compresses the texture');
  ok(/^    enableMipMap: 0$/m.test(meta) && /^  spriteMode: 2$/m.test(meta) && /^      alignment: 9$/m.test(meta), rel + '.meta: not spriteMode 2 / alignment 9 / mips off');
  ok(new RegExp(`^        width: ${w}$`, 'm').test(meta) && new RegExp(`^        height: ${h}$`, 'm').test(meta), rel + '.meta: the sprite rect is not the whole picture');
  const pv = meta.match(/^      pivot: \{x: ([-\d.]+), y: ([-\d.]+)\}$/m);
  ok(pv && Math.abs(+pv[1] - fresh.px / w) < 1e-6 && Math.abs(+pv[2] - (1 - fresh.py / h)) < 1e-6, rel + '.meta: the pivot is not the ground point');
}

/* ---- the shared lean, and the joins with the delivered east-west rows ---- */
section('lean and joins');
const pic = new Map();   // name -> the picture as baked, its ground point from its meta
for (const r of rows) { const src = OTHER ? path.join(OTHER, r.sprite) : abs(r.sprite); if (!fs.existsSync(src) || !fs.existsSync(src + '.meta')) continue;
  const im = PNG.read(src), pv = fs.readFileSync(src + '.meta', 'utf8').match(/^      pivot: \{x: ([-\d.]+), y: ([-\d.]+)\}$/m); if (!pv) continue;
  pic.set(r.name, Object.assign(im, { px: Math.round(+pv[1] * im.w), py: Math.round((1 - +pv[2]) * im.h) })); }
const toneAt = (p, x, y) => { const X = x + p.px, Y = y + p.py; return (X < 0 || Y < 0 || X >= p.w || Y >= p.h || !p.rgba[(Y * p.w + X) * 4 + 3]) ? null : hex(p.rgba, (Y * p.w + X) * 4); };
const { LEAN, HG, PK, T } = Pc;
ok(LEAN.px === 10 && LEAN.hinge.hedge === 0 && LEAN.hinge.fence === 0.5, 'the shared lean is not 10 px a metre of height, hinged at the ground (hedges) and at 0.5 m (fences)');
// every north-south standing bay spans the columns the shared lean gives its westmost and eastmost points (e, z)
const LEANS = [['hedgeNS', [-HG.hedge.layers[2].a, HG.hedge.h], [HG.hedge.layers[1].a, 0], LEAN.hinge.hedge],
  ['hedgeLowNS', [-HG.hedgeLow.layers[0].a, HG.hedgeLow.h], [HG.hedgeLow.layers[0].a, 0], LEAN.hinge.hedge],
  ['picketNS', [-0.06, PK.rails[1] + PK.rail], [0.02, 0.08], LEAN.hinge.fence]];
for (const [name, wp, ep, hinge] of LEANS) { const p = pic.get(name); if (!ok(p, name + ': no picture for the lean check')) continue; let x0 = Infinity, x1 = -Infinity;
  for (let y = -p.py; y < p.h - p.py; y++) for (let x = -p.px; x < p.w - p.px; x++) if (toneAt(p, x, y)) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); }
  const X = ([e, z]) => 32 * e - LEAN.px * (z - hinge), w0 = Math.ceil(X(wp) - 0.5), w1 = Math.floor(X(ep) - 0.5);
  ok(x0 === w0 && x1 === w1, `${name}: spans columns ${x0}..${x1}; the shared lean (10 px a metre) puts it at ${w0}..${w1}`); }
/* the delivered rows, measured on their sprites (rows from the ground point; PR 1675 Shore Lane privet and picket, PR 1674 town
   box hedge). Bands: T top, S face, L the ledge under a clipped top, M the mulch foot. */
const ROW = { hedgeEW: { from: -45, bands: 'T16 S3 L2 S30 M1', face: -29 }, hedgeLowEW: { from: -32, bands: 'T15 S24', face: -17 } };
const bandOf = (kind, c) => { const G = HG[kind]; if (!c) return '.'; if (G.pal.top.some(t => toneHex(t) === c)) return 'T'; if (G.pal.ledge && toneHex(G.pal.ledge) === c) return 'L';
  if (G.pal.mulch && toneHex(G.pal.mulch) === c) return 'M'; if (G.pal.s.some(t => toneHex(t) === c)) return 'S'; return '?'; };
const expand = (b) => b.split(' ').map(t => t[0].repeat(+t.slice(1))).join('');
const column = (get, kind, x, y0, y1) => { let s = ''; for (let y = y0; y <= y1; y++) s += bandOf(kind, get(x, y)); return s; };
for (const [name, R0] of Object.entries(ROW)) { const p = pic.get(name), kind = hedgeKind(name); if (!ok(p, name + ': no picture for the join check')) continue;
  const want = expand(R0.bands), y1 = R0.from + want.length - 1; let bad = 0;
  for (let x = -p.px; x < p.w - p.px; x++) if (column((X, Y) => toneAt(p, X, Y), kind, x, R0.from - 4, y1 + 2) !== '....' + want + '..') bad++;
  ok(bad === 0, `${name}: ${bad} columns do not draw the delivered row's bands ${R0.bands} from row ${R0.from}`); }
{ // Shore Lane picket: pickets 2 px wide, the tip row -23 shaded, the face to -3; rails -21..-19 and -9..-8 between; 6 a metre
  const p = pic.get('picketEW'); if (ok(p, 'picketEW: no picture for the join check')) { const F = toneHex(T.pkFace), D = toneHex(T.pkRail);
    const prof = (x) => { let s = ''; for (let y = -26; y <= 0; y++) { const c = toneAt(p, x, y); s += c === F ? 'f' : c === D ? 'd' : c ? '?' : '.'; } return s; };
    const PICK = '...d' + 'f'.repeat(20) + '...', GAP = '.....fff' + '.'.repeat(9) + 'ff' + '.'.repeat(8);
    let picks = 0, bad = 0; for (let x = -p.px; x < p.w - p.px; x++) { const s = prof(x); if (s === PICK) picks++; else if (s !== GAP) bad++; }
    ok(bad === 0 && picks === 12, `picketEW: ${bad} columns are neither the delivered picket nor its rails, ${picks / 2} pickets a bay (6 expected)`); }
  // the post: rim rows -30..-28 in the cap edge tone round a light top -29..-28, the cap face -27, a 3 px post to -1 under a 5 px cap
  for (const name of ['picketPost', 'picketPostBayEW']) { const q = pic.get(name); if (!ok(q, name + ': no picture for the join check')) continue;
    const at2 = (x, y) => toneAt(q, x, y), Tt = toneHex(T.pkTop), Cc = toneHex(T.pkCap), F = toneHex(T.pkFace); let bad = 0;
    for (const x of [-2, 2]) { if (at2(x, -31) || [-30, -29, -28].some(y => at2(x, y) !== Tt) || at2(x, -27) !== F) bad++; }
    for (const x of [-1, 0, 1]) { if (at2(x, -31) || at2(x, -30) !== Tt || at2(x, -29) !== Cc || at2(x, -28) !== Cc) bad++; for (let y = -27; y <= -1; y++) if (at2(x, y) !== F) { bad++; break; } }
    if (name === 'picketPost') for (const x of [-3, 3]) for (let y = -32; y <= 0; y++) if (at2(x, y)) { bad++; break; }
    ok(bad === 0, `${name}: ${bad} columns differ from the delivered post and cap`); } }
/* a corner beside the row's bay and the first north-south bay past it, laid as a run lays them (a north-arm corner stands
   behind the row, a south-arm one in front): no gap near the join, and beside a north-arm corner the join column keeps the
   row's face bands */
function laid(parts) { const m = new Map(); const y = (n) => -Math.round(n * R.DEPTH);
  for (const [name, e, n] of parts.slice().sort((a, b) => y(a[2]) - y(b[2]))) { const p = pic.get(name); if (!p) return null;
    for (let Y = 0; Y < p.h; Y++) for (let X = 0; X < p.w; X++) { const i = (Y * p.w + X) * 4; if (p.rgba[i + 3]) m.set((X - p.px + Math.round(e * 32)) + ',' + (Y - p.py + y(n)), hex(p.rgba, i)); } }
  return (x, yy) => m.get(x + ',' + yy) || null; }
for (const kind of ['hedge', 'hedgeLow']) { const R0 = ROW[kind + 'EW'], want = expand(R0.bands), y1 = R0.from + want.length - 1;
  for (const [c, rowE, n, seam] of [['CornerNE', 0.5, 0.5, -1], ['CornerNW', -0.5, 0.5, 0], ['CornerSE', 0.5, -0.5, null], ['CornerSW', -0.5, -0.5, null]]) {
    const get = laid([[kind + 'EW', rowE, 0], [kind + c, 0, n], [kind + 'NS', 0, 3 * n]]); if (!ok(get, `${kind}${c}: no picture for the join check`)) continue;
    let holes = 0; for (let x = -2; x <= 1; x++) for (let y = R0.from; y <= y1; y++) if (!get(x, y)) holes++;
    ok(holes === 0, `${kind}${c}: ${holes} clear pixels at the join with the row`);
    if (seam !== null) ok(column(get, kind, seam, R0.face, y1) === want.slice(R0.face - R0.from), `${kind}${c}: the join column does not keep the row's bands below its top`); } }

if (OTHER) { console.log(`${checks} checks, ${fails} failed (look rules only, pictures from ${OTHER})`); console.log('RESULT: ' + (fails ? 'FAIL' : 'PASS')); process.exit(fails ? 1 : 0); }

/* ---- Defs, ids, fixtures ---- */
section('data');
const ID_RE = /^proppiece(kit)?\.[a-z0-9]+(_[a-z0-9]+)*$/;
const assets = fs.readdirSync(abs(DATA_DIR)).filter(f => f.endsWith('.asset'));
const ours = new Map(), sprites = new Map();
for (const r of rows) { const meta = read(r.sprite + '.meta'); sprites.set(`${meta.match(/^      internalID: (-?\d+)/m)[1]}|${meta.match(/^guid: (\w+)/m)[1]}`, r.name); }
ok(assets.length === RUNS.length + rows.filter(r => !r.runDef).length + 1, `${assets.length} Def assets, expected ${RUNS.length} runs + ${rows.filter(r => !r.runDef).length} single pieces + 1 kit`);
for (const f of assets) {
  const rel = DATA_DIR + '/' + f, text = read(rel), id = (text.match(/^  Id: (.+)$/m) || [])[1], guid = read(rel + '.meta').match(/^guid: (\w{32})$/m)[1];
  const kit = /PropPieceKitDef$/m.test(text.match(/^  m_EditorClassIdentifier: (.+)$/m)[1]);
  ok(id && ID_RE.test(id) && id.startsWith(kit ? 'proppiecekit.' : 'proppiece.'), `${rel}: id ${id} is not a well-formed ${kit ? 'proppiecekit' : 'proppiece'} id`);
  ok(!ours.has(id), `${rel}: id ${id} is used twice`); ours.set(id, { rel, guid, kit });
  const fx = `Assets/Tests/EditMode/Fixtures/DefIdentityAdditions/${guid}.json`;
  if (ok(fs.existsSync(abs(fx)) && fs.existsSync(abs(fx + '.meta')), `${rel}: no identity fixture ${fx} (+ .meta)`)) {
    const j = JSON.parse(read(fx)); ok(j.Guid === guid && j.Id === id && j.Type === (kit ? 'HiddenHarbours.World.PropPieceKitDef' : 'HiddenHarbours.World.PropPieceDef'), `${fx}: does not name this Def`); }
  if (!kit) for (const m of text.matchAll(/^  - \{fileID: (-?\d+), guid: (\w+), type: 3\}$/mg)) ok(sprites.has(`${m[1]}|${m[2]}`), `${rel}: a sprite reference ${m[1]}/${m[2]} names no baked sprite`);
  else for (const m of text.matchAll(/\{fileID: 11400000, guid: (\w+), type: 2\}/g)) ok([...ours.values()].some(o => o.guid === m[1]) || assets.some(a => read(DATA_DIR + '/' + a + '.meta').includes(m[1])), `${rel}: names a Def ${m[1]} that is not in the kit folder`);
}
// no id of ours is already used by an existing Def anywhere under Assets
const existing = new Map();
(function walk(dir) { for (const e of fs.readdirSync(dir, { withFileTypes: true })) { const p = path.join(dir, e.name); if (e.isDirectory()) walk(p); else if (e.name.endsWith('.asset') && !p.includes(path.join('PropPieces', 'YardAndLane'))) {
  const m = fs.readFileSync(p, 'utf8').match(/^  Id: (proppiece[a-z]*\..+)$/m); if (m) existing.set(m[1].trim(), p); } } })(abs('Assets/_Project/Data'));
for (const id of ours.keys()) ok(!existing.has(id), `id ${id} is already used by ${existing.get(id)}`);
const kitText = read(`${DATA_DIR}/PropPieceKit_yard_and_lane.asset`);
ok(/^  Kit: yardAndLane$/m.test(kitText), 'the kit is not named yardAndLane');
for (const f of fs.readdirSync(abs('Assets/_Project/Data'), { recursive: true }).filter(f => String(f).endsWith('.asset') && !String(f).includes('YardAndLane')))
  if (/^  Kit: yardAndLane$/m.test(fs.readFileSync(abs('Assets/_Project/Data/' + f), 'utf8'))) ok(false, 'another kit is already named yardAndLane: ' + f);

/* ---- metas: every file and folder of ours has one; GUIDs unique across Assets ---- */
section('metas');
for (const d of [SPRITE_DIR, 'Assets/_Project/Data/PropPieces', DATA_DIR]) ok(fs.existsSync(abs(d + '.meta')), d + ' has no folder meta');
for (const d of [SPRITE_DIR, DATA_DIR]) for (const f of fs.readdirSync(abs(d))) if (!f.endsWith('.meta')) ok(fs.existsSync(abs(`${d}/${f}.meta`)), `${d}/${f} has no meta`); else ok(fs.existsSync(abs(`${d}/${f.slice(0, -5)}`)), `${d}/${f} has no file`);
const seen = new Map();
(function walk(dir) { for (const e of fs.readdirSync(dir, { withFileTypes: true })) { const p = path.join(dir, e.name); if (e.isDirectory()) walk(p); else if (e.name.endsWith('.meta')) {
  const m = fs.readFileSync(p, 'utf8').match(/^guid: (\w+)$/m); if (!m) continue; if (seen.has(m[1])) ok(false, `GUID ${m[1]} is shared by ${seen.get(m[1])} and ${p}`); seen.set(m[1], p); } } })(abs('Assets'));

/* ---- sidecars and sources ---- */
section('sidecars and sources');
for (const r of rows) { const f = `docs/art/rigs/yard-and-lane-kit/gameplay/${r.name}.gameplay.json`;
  if (ok(fs.existsSync(abs(f)), f + ' is missing')) { const j = JSON.parse(read(f)), p = PNG.read(abs(r.sprite));
    ok(j.sprite.w === p.w && j.sprite.h === p.h && Array.isArray(j.lights) && j.lights.length === 0 && j.sizeMetres && j.anchor, f + ' does not match its picture'); } }
const src = JSON.parse(read('docs/art/rigs/yard-and-lane-kit/sources.json'));
for (const s of src.scripts) ok(crypto.createHash('sha256').update(read(s.path)).digest('hex') === s.sha256Lf, `${s.path} changed since the bake (re-run bake.cjs)`);
for (const s of src.pictures) { const p = PNG.read(abs(s.path)); ok(crypto.createHash('sha256').update(Buffer.from(p.rgba.buffer, p.rgba.byteOffset, p.rgba.byteLength)).digest('hex') === s.sha256Rgba, `${s.path} pixels differ from sources.json`); }
ok(!rows.some(r => fs.existsSync(abs(r.sprite.replace(/\.png$/, '_glow.png')))), 'a _glow picture exists, but no piece has a light');

console.log(`${checks} checks, ${fails} failed`);
console.log('RESULT: ' + (fails ? 'FAIL' : 'PASS'));
process.exitCode = fails ? 1 : 0;
