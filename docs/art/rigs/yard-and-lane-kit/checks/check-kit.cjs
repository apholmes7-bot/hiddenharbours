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
const STONES = new Set([toneHex(Pc.T.gLight), toneHex(Pc.T.gDark)]), GRAVEL = toneHex(Pc.T.gBase);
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
  if (r.fam === 'HEDGE') { const small = P4.filter(p => p.size < 3).length;   // leaf masses are shapes of 3 px and more
    ok(small === 0, `${rel}: ${small} patches under 3 px (leaf masses must be shapes, not specks)`); }
  if (r.fam === 'LANE') { let stone = 0, plain = 0; for (const p of P4) { if (STONES.has(p.tone)) stone += p.size; else if (p.tone === GRAVEL) plain += p.size; }
    const big = P4.filter(p => STONES.has(p.tone) && p.size > 8).length, cover = stone / Math.max(1, stone + plain);
    ok(cover >= 0.08 && cover <= 0.16, `${rel}: stones cover ${(100 * cover).toFixed(1)}% of the gravel; expected 8-16% (sparse clusters on a flat base)`);
    ok(big === 0, `${rel}: ${big} stone clusters over 8 px`); }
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
    if (r.name === 'picketEW') ok(w === 32, `${rel}: an east-west picket bay is ${w} px wide, expected 32`);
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
