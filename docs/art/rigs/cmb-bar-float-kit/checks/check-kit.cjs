'use strict';
/* check-kit.cjs: the bar float's own checks. node docs/art/rigs/cmb-bar-float-kit/checks/check-kit.cjs [--no-rebake]
   Reads the record, the manifest, the pins and the baked sheets, and bakes the float again into a scratch folder to see the
   same bytes come out (about 20 s; --no-rebake skips that). Prints one line a check and a total; exits 1 on a failure. */
const fs = require('fs'), path = require('path'), os = require('os'), cp = require('child_process');
const KIT = path.resolve(__dirname, '..'), ROOT = path.resolve(KIT, '../../../..'), ART = path.join(ROOT, 'Assets/_Project/Art/Sprites/Cumberland/BarFloat');
const H = require('../../nmc-shore-kit/lib/host.cjs'), KS = require('../../nmc-shore-kit/lib/keyScene.cjs'), CS = require('../contact-sheet.cjs');
const DSP = require('../../cmb-marina-kit/lib/despeckle.cjs'), LK = require('../../cmb-marina-kit/lib/lampKinds.cjs'), BK = require('../bake.cjs');
let pass = 0, fail = 0; const ok = (name, cond, why) => { if (cond) { pass++; console.log('PASS ' + name); } else { fail++; console.log('FAIL ' + name + (why ? ': ' + why : '')); } };
const today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbBarFloat.today.json'), 'utf8'));
const pins = fs.readFileSync(path.join(KIT, 'pins/sheets.tsv'), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
const rec = KS.read(path.join(ROOT, 'Assets/_Project/Data/KeyScenes/KeyScene_cmb_marina.asset'));
const rowsTsv = fs.readFileSync(path.join(ROOT, 'docs/design/cmb-key-scenes/rows.tsv'), 'utf8').trim().split('\n').map(l => l.split('\t')), hd = rowsTsv[0];
const plan = (id) => { const r = rowsTsv.find(c => c[0] === id); return r ? Object.fromEntries(hd.map((h, i) => [h, r[i]])) : null; };
const near = (a, b, e) => Math.abs(a - b) <= (e || 0.01);

// the sources the sheets were baked from are the files here now
ok('sources', today.sources.every(s => { const f = path.join(ROOT, 'docs/art/rigs', s.file); return fs.existsSync(f) && H.sha(H.lf(f)) === s.sha256Lf; }), 'a source changed since the bake');
// the three rows: rows of the record, ids unchanged, drawn at the float's point, the bar and the stage where the plan puts them
{ const ids = BK.PARTS.map(p => p.row), got = today.rows.map(r => r.id), recIds = rec.rows.map(r => r.id);
  ok('rows', JSON.stringify(ids) === JSON.stringify(got) && ids.every(id => recIds.includes(id)), got.join(','));
  const L = today.module.layout.plan, fl = plan('dock.cmb_bar_float'), bar = plan('structure.cmb_float_bar'), st = plan('structure.cmb_float_stage');
  // at the row's facing (4) the module's +x is west and +y south: world east = -x, world north = -y
  const centre = (r) => [(r.x[0] + r.x[1]) / 2, (r.y[0] + r.y[1]) / 2], w = (r) => [r.x[1] - r.x[0], r.y[1] - r.y[0]];
  const cb = centre(L.bar), cs = centre(L.stage), sz = (r) => JSON.parse(r.size);
  ok('plan-float', JSON.stringify(sz(fl)) === JSON.stringify([today.module.lengthM, today.module.widthM]) && near(+fl.z, today.module.freeboard) && +fl.dir === 4, fl.size + ' z ' + fl.z);
  ok('plan-bar', near(+bar.x - +fl.x, -cb[0]) && near(+bar.y - +fl.y, -cb[1]) && JSON.stringify(sz(bar)) === JSON.stringify(w(L.bar)), bar.x + ',' + bar.y + ' ' + bar.size);
  ok('plan-stage', near(+st.x - +fl.x, -cs[0]) && near(+st.y - +fl.y, -cs[1]) && JSON.stringify(sz(st)) === JSON.stringify(w(L.stage)) && +st.dir === 0 && today.module.layout.stage.faces.startsWith('north'), st.x + ',' + st.y + ' ' + st.size);
  ok('offsets', today.rows.every(r => JSON.stringify(r.drawnAt) === JSON.stringify(today.rows[0].drawnAt))); }
// the sheets: pinned, real PNGs (not LFS pointers), the hashes of the pins and the manifest, under the cap, under LFS, metas one texel
{ const files = today.parts.flatMap(p => p.sheets.map(s => Object.assign({ part: p.key }, s)));
  ok('pins', pins.length === files.length && files.every(f => pins.some(c => c[0] === f.file && c[1] === f.part && +c[3] === f.width && +c[4] === f.height && c[5] === f.sha256)));
  const real = files.filter(f => { const b = fs.readFileSync(path.join(ART, f.file)); return b[0] === 0x89 && b[1] === 0x50; });
  ok('png', real.length === files.length, (files.length - real.length) + ' LFS pointer(s): run git lfs checkout');
  ok('sha', real.every(f => H.sha(fs.readFileSync(path.join(ART, f.file))) === f.sha256));
  ok('cap', files.every(f => f.width <= 4096 && f.height <= 4096));
  const lfs = cp.execSync('git check-attr filter -- ' + files.map(f => JSON.stringify(path.relative(ROOT, path.join(ART, f.file)))).join(' '), { cwd: ROOT, encoding: 'utf8' });
  ok('lfs', lfs.trim().split('\n').every(l => / filter: lfs$/.test(l)));
  const meta = (f) => fs.readFileSync(path.join(ART, f) + '.meta', 'utf8');
  ok('metas', files.every(f => { const m = meta(f.file); return /spritePixelsToUnits: 32\n/.test(m) && /filterMode: 0\n/.test(m) && /enableMipMap: 0\n/.test(m) && !/textureCompression: [1-9]/.test(m) && (m.match(/^      name: /gm) || []).length === 8; }));
  ok('no-glow', !fs.readdirSync(ART).some(f => /_glow\.png$/.test(f)));
  // eight facings a part, frame f at dir (8 - f) % 8, one pivot for all three (the float's centre on the waterline)
  ok('facings', today.parts.every(p => p.frames.length === 8 && p.frames.every(f => f.dir === (8 - f.frame) % 8)));
  ok('pivot', [0, 1, 2, 3, 4, 5, 6, 7].every(fr => { const n = today.parts.map(p => p.frames.find(f => f.frame === fr)); return n.every(f => f.nativePivot[0] === n[0].nativePivot[0] && f.nativePivot[1] === n[0].nativePivot[1]); }));
  // the look: no dot by the kit's rule or main's, no retired outline colour on a silhouette edge
  const L = CS.load(); let kitDots = 0, mainDots = 0, keys = 0; const KEY = [[0x1a, 0x1c, 0x22], [0x10, 0x1d, 0x21]];
  for (const f of real) { const im = L.sheets[f.file], W = im.w, Hh = im.h, px = im.rgba; kitDots += DSP.dots(px, W, Hh); const c = new Int32Array(W * Hh);
    for (let i = 0; i < W * Hh; i++) c[i] = px[i * 4 + 3] ? ((px[i * 4] << 16) | (px[i * 4 + 1] << 8) | px[i * 4 + 2]) + 1 : 0;
    for (let y = 1; y < Hh - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x, v = c[i]; if (!v) continue; const n4 = [c[i - W], c[i + W], c[i - 1], c[i + 1]];
      if (n4.some(q => !q)) { if (KEY.some(k => px[i * 4] === k[0] && px[i * 4 + 1] === k[1] && px[i * 4 + 2] === k[2])) keys++; continue; }
      if (n4.some(q => q === v)) continue; const d = [c[i - W - 1], c[i - W + 1], c[i + W - 1], c[i + W + 1]].filter(q => q === v).length; if (d === 0 || d >= 3) mainDots++; } }
  ok('no-dots', kitDots === 0 && mainDots === 0, 'kit ' + kitDots + ', main ' + mainDots);
  ok('no-outline', keys === 0, keys + ' edge pixels');
  // the three parts never share a pixel, and put back together they are the whole float (CS.compose throws on a shared pixel)
  let whole = true; try { for (let fr = 0; fr < 8; fr++) CS.compose(L, fr); } catch (e) { whole = e.message; } ok('parts-disjoint', whole === true, whole); }
// the lamps: the game's to light, each LED (the marina is new), the float contemporary, a pixel in each facing
{ const lamps = today.lamps, by = (k) => lamps.filter(l => l.fitting === k).length;
  ok('lamps', lamps.length === 42 && by('pendant') === 3 && by('stageWash') === 6 && by('festoon') === 33, lamps.length + ' lamps');
  ok('lamp-kinds', lamps.every(l => l.lampKind === 'LED' && l.colour === LK.KINDS.LED && l.when === 'night' && l.painted === false && l.castsShadows === true && l.px.length === 8));
  let era = null; try { era = LK.eraOf(today.era, lamps, 'the bar float'); } catch (e) { era = e.message; } ok('era', era === 'contemporary', era);
  ok('lamp-parts', lamps.filter(l => l.fitting === 'pendant').every(l => l.part === 'barFloat_bar') && lamps.filter(l => l.fitting === 'stageWash').every(l => l.part === 'barFloat_stage')); }
// the figures' places: the bar's, the tables', the band's, the dance floor's
{ const st = today.stations, n = (k) => st.filter(s => s.kind === k).length;
  ok('stations', n('barWork') === 2 && n('barFront') === 3 && n('barStool') === 6 && n('dineTable') === 6 && n('micStand') === 1 && n('keysStand') === 1 && n('conga') === 1 && n('danceSpot') === 4 && st.every(s => s.px.length === 8), st.length + ' stations');
  ok('band-faces-bar', st.filter(s => /micStand|keysStand|conga/.test(s.kind)).every(s => near(s.rot, Math.PI, 0.001)) && st.filter(s => s.kind === 'barWork').every(s => s.rot === 0)); }
// the bake gives the same bytes again
if (!process.argv.includes('--no-rebake')) { const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'cmbbf-')), log = console.log; console.log = () => {};
  let again; try { again = BK.bake(tmp, { real: false }); } finally { console.log = log; }
  ok('rebake', today.parts.every(p => p.sheets.every(s => again.files[s.file] && again.files[s.file].sha256 === s.sha256)), 'the bake no longer reproduces the pinned sheets'); fs.rmSync(tmp, { recursive: true, force: true }); }
console.log((fail ? 'FAILED ' : 'OK ') + pass + '/' + (pass + fail)); process.exit(fail ? 1 : 0);
