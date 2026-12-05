'use strict';
/* check-kit.cjs: the Cumberland marina kit (Group A) and its two bakes. Node 18+, built-ins only.
     node docs/art/rigs/cmb-marina-kit/checks/check-kit.cjs
   Draws every shore picture again from the two key scene records and holds it against what is committed (the PNGs, the _glow
   pictures, the sidecars, the manifest, the pin tables); reads the water sheets back against their manifest, pins and metas; and holds
   the look rules a file can show: no retired keyline colour on a silhouette edge, no half-transparent pixel, a night picture the size
   of its day picture, one texel size (32 px a metre, point filtered, uncompressed), boards in plain working words or blank and waiting
   for a name. The water side is not redrawn here (about two minutes): bakeWater.cjs into a scratch folder and a diff does that.
   One PASS or FAIL line per check, then one RESULT line. */
const fs = require('fs'), path = require('path'), H = require('../../nmc-shore-kit/lib/host.cjs'), KS = require('../../nmc-shore-kit/lib/keyScene.cjs');
const BK = require('../bake.cjs'), WB = require('../bakeWater.cjs'), CS = require('../contact-sheet.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..');
const ART = path.join(ROOT, BK.ART), WART = path.join(ROOT, WB.ART), DATA = path.join(ROOT, 'Assets/_Project/Data/KeyScenes');
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const tsv = (f) => fs.readFileSync(path.join(KIT, 'pins', f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
const shaFile = (f) => H.sha(fs.readFileSync(f)), shaLf = (f) => H.sha(H.lf(f)), today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbMarina.today.json'), 'utf8'));
const water = JSON.parse(fs.readFileSync(path.join(WART, 'cmbMarinaWater.today.json'), 'utf8'));
const WORDS = new Set(['FUEL', 'OFFICE', 'CHANDLERY', 'WASHROOMS SHOWERS', 'BOAT SHED', 'NO WAKE', 'CUMBERLAND COVE MARINA']);   // plain working words, and the marina's name as the owner gave it

// 1. sources: the scripts both bakes read and the two records are the files on disk
row(today.kit.scripts.every(s => shaLf(path.join(RIGS, s.path)) === s.sha256Lf), 'shore-scripts', 'the shore manifest’s script hashes are the files on disk');
row(water.sources.every(s => shaLf(path.join(RIGS, s.file)) === s.sha256Lf), 'water-scripts', 'the water manifest’s source hashes (bakeWater.cjs among them) are the files on disk');
row(today.scenes.every(s => shaLf(path.join(ROOT, s.file)) === s.sha256Lf && s.placed === false), 'records', 'the two KeySceneDef assets are the ones baked from, and neither is placed');

// 2. rows: every row of both records is drawn by one of the two bakes, waits on a question, or is named as reused or another kit's
const recs = BK.SCENES.map(id => KS.read(path.join(DATA, 'KeyScene_' + id.replace('keyscene.', '') + '.asset'))), recRows = recs.flatMap(r => r.rows.map(q => q.id));
const mfRows = today.rows.map(r => r.id).concat(today.boardsOnBuildings.map(r => r.id), today.notBakedHere.map(r => r.id));
row(JSON.stringify(recRows.slice().sort()) === JSON.stringify(mfRows.slice().sort()), 'rows', recRows.length + ' record rows: ' + today.rows.length + ' on a shore sprite, ' + today.boardsOnBuildings.length + ' boards on a building, ' + today.notBakedHere.length + ' drawn elsewhere');
row(new Set(recRows).size === recRows.length && recRows.every(id => /^[a-z]+\.cmb_[a-z0-9_]+$/.test(id)), 'ids', 'every row id is unique and type.snake_case');
const byWater = today.notBakedHere.filter(r => /^bakeWater\.cjs/.test(r.drawnBy)).map(r => r.id).sort(), wRows = water.rows.map(r => r.id).sort();
row(JSON.stringify(byWater) === JSON.stringify(wRows), 'water-rows', wRows.length + ' rows the shore manifest gives the water bake are the water manifest’s rows');
row(today.notBakedHere.every(r => r.drawnBy && r.drawnBy.length > 3), 'elsewhere', 'each row drawn elsewhere names who draws it (' + [...new Set(today.notBakedHere.map(r => r.drawnBy.split(':')[0].split(' (')[0]))].join(', ') + ')');
row(JSON.stringify(tsv('rows.tsv').map(r => r[0] + '>' + r[2]).sort()) === JSON.stringify(today.rows.map(r => r.id + '>' + r.sprite).concat(today.boardsOnBuildings.map(r => r.id + '>' + r.sprite)).sort()), 'pin-rows', 'pins/rows.tsv is the manifest’s rows, each to its sprite');

// 3. each shore picture: drawn again, byte for byte the committed PNG and _glow; its pins, meta and sidecar
const ctx = BK.load(), P = BK.plan(), done = BK.drawAll(ctx, P), pins = new Map(tsv('sprites.tsv').map(r => [r[0], r]));
row(pins.size === done.length && done.every(q => pins.has(q.sp.name)), 'pin-sprites', done.length + ' sprites, each in pins/sprites.tsv');
const meta = (f) => fs.readFileSync(f + '.meta', 'utf8');
const oneTexel = (m) => /spritePixelsToUnits: 32\n/.test(m) && /filterMode: 0\n/.test(m) && /enableMipMap: 0\n/.test(m) && !/textureCompression: [1-9]/.test(m) && !/crunchedCompression: 1/.test(m);
for (const { sp, f } of done) { const p = pins.get(sp.name) || [], file = path.join(ART, sp.name + '.png'), day = H.png(f.w, f.h, f.day), m = meta(file);
  const glowOk = f.night ? H.sha(H.png(f.w, f.h, f.night)) === p[8] && shaFile(path.join(ART, sp.name + '_glow.png')) === p[8] : p[8] === '-' && !fs.existsSync(path.join(ART, sp.name + '_glow.png'));
  const side = path.join(KIT, 'gameplay', sp.name + '.gameplay.json'), text = fs.readFileSync(side, 'utf8'), sc = JSON.parse(text);
  const pv = new RegExp('pivot: \\{x: ' + String(+(f.px / f.w).toFixed(6)).replace('.', '\\.') + ', y: ' + String(+((f.h - f.py) / f.h).toFixed(6)).replace('.', '\\.') + '\\}');
  row(H.sha(day) === p[7] && shaFile(file) === p[7] && +p[3] === f.w && +p[4] === f.h && +p[5] === f.px && +p[6] === f.py, 'png ' + sp.name, f.w + 'x' + f.h + ', pivot ' + f.px + ',' + f.py + ': drawn again, the committed bytes');
  row(glowOk, 'glow ' + sp.name, f.night ? 'its _glow picture, ' + f.lit + ' lit px, the same size' : 'nothing lit, no _glow picture');
  row(oneTexel(m) && pv.test(m) && (!f.night || oneTexel(meta(path.join(ART, sp.name + '_glow.png')))), 'meta ' + sp.name, '32 px a metre, point filtered, no mipmaps, uncompressed, the pivot');
  row(shaLf(side) === p[9] && ['foot', 'colliders', 'sort', 'walk', 'layer', 'sprite'].every(k => k in sc) && !/\bpails?\b/i.test(text), 'sidecar ' + sp.name, 'as pinned; foot, colliders, sort, walk, layer; no "pail"');
  if (sp.building) row(p[10] === '1' && f.night && sc.building && sc.building.door && sc.building.glowingWindows > 0, 'building ' + sp.name, 'a door, ' + (sc.building ? sc.building.glowingWindows : 0) + ' glowing windows, a night picture'); }

// 4. the boards: on their buildings, plain working words or blank and waiting for a name; the shore manifest lists every one
const boards = done.flatMap(q => (JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', q.sp.name + '.gameplay.json'), 'utf8')).boards || []).map(b => Object.assign({ sprite: q.sp.name }, b)));
row(boards.length > 0 && boards.every(b => (b.words && WORDS.has(b.words) && !b.waitingFor) || (!b.words && b.waitingFor)), 'board-words', boards.map(b => b.words || '[blank: ' + b.waitingFor + ']').join(' | '));
row(today.boardsOnBuildings.every(b => boards.some(q => q.sprite === b.sprite && q.id === b.board)), 'boards-on-buildings', 'each sign row is drawn on its host’s sprite as a board with corners');

// 5. the water sheets: the committed bytes, the pins, a meta with every sprite, under the import cap
const wp = tsv('water.tsv'); let wOk = true, wMsg = [];
for (const [sheet, part, w, h, sha, gsha, sprites] of wp) { const file = path.join(WART, sheet), m = meta(file), names = sprites.split(',');
  const ok = shaFile(file) === sha && water.files[sheet] && water.files[sheet].sha256 === sha && +w <= 4096 && +h <= 4096 && oneTexel(m) && /spriteMode: 2\n/.test(m) && names.length === 8 && names.every(s => m.includes('      name: ' + s + '\n'))
    && (gsha === '-' ? !fs.existsSync(file.replace(/\.png$/, '_glow.png')) : shaFile(file.replace(/\.png$/, '_glow.png')) === gsha && oneTexel(meta(file.replace(/\.png$/, '_glow.png'))));
  if (!ok) { wOk = false; wMsg.push(sheet); } }
row(wOk && wp.length === Object.keys(water.files).filter(f => !/_glow\.png$/.test(f)).length, 'water-sheets', wp.length + ' sheets: the committed bytes, 8 named sprites each in a multi-sprite meta, 32 px a metre, point filtered' + (wMsg.length ? '; bad: ' + wMsg.join(', ') : ''));
row(water.parts.every(p => p.frames.length === 8 && p.frames.every(q => q.dir === (8 - q.frame) % 8)), 'water-facings', 'every part in 8 facings, dir = (8 - frame) % 8');

// 6. the look a file can show: no retired keyline on a silhouette edge, no half-transparent pixel, no scattered single pixel (a dot: none of
//    its eight neighbours has its colour; the owner's rule 1 of 2026-12-05), in every picture of both bakes
const DSP = require('../lib/despeckle.cjs');
const look = (file) => { const { w, h, rgba } = CS.readPng(file); let key = 0, soft = 0; const dots = DSP.dots(rgba, w, h); const A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, a = rgba[i + 3]; if (a !== 0 && a !== 255) soft++; if (!a || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1))) continue;
    if (BK.OLD_KEYLINES.some(k => rgba[i] === k[0] && rgba[i + 1] === k[1] && rgba[i + 2] === k[2])) key++; } return { key, soft, dots }; };
for (const dir of [ART, WART]) { let key = 0, soft = 0, dots = 0, count = 0; for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.png'))) { const r = look(path.join(dir, f)); key += r.key; soft += r.soft; dots += r.dots; count++; }
  row(key === 0 && soft === 0 && dots === 0, 'look ' + path.basename(dir), count + ' pictures: ' + key + ' keyline-coloured edge px, ' + soft + ' half-transparent px, ' + dots + ' scattered single px'); }

// 7. Group A as the handoff lists it: each piece has a picture
const shoreNames = new Set(done.map(q => q.sp.name)), parts = new Set(water.parts.map(p => p.key));
const LIST = [['floats that tile both ways', ['float_walk', 'float_walk_end']], ['fingers', ['finger_12', 'finger_8']], ['gangway at any tide', [0, 1, 2, 3, 4, 5, 6, 7, 8].map(s => 'gangway_16_s' + s)],
  ['fuel float with pumps', ['CmbMarina_FuelPump_gas', 'CmbMarina_FuelPump_diesel', 'CmbMarina_FuelLocker']], ['pump-out', ['pump_out']], ['power and water pedestals', ['pedestal']], ['dock boxes', ['dock_box']],
  ['dock carts', ['CmbMarina_DockCart']], ['breakwater rubble', ['breakwater_8', 'breakwater_head', 'jetty_rubble_8']], ['jetty deck', ['jetty_deck_8']], ['launch ramp surface', ['ramp_run']],
  ['cradles', ['CmbMarina_Cradle', 'CmbMarina_JackStands']], ['the travel lift', ['CmbMarina_TravelLift']], ['the flagpole, redrawn', ['CmbMarina_Flagpole']], ['marina lamps', ['lamp_post', 'dock_light']], ['three marina buildings with signs', ['CmbMarina_Office', 'CmbMarina_Washrooms', 'CmbMarina_BoatShed']]];
const missing = LIST.filter(([, ks]) => !ks.every(k => shoreNames.has(k) || parts.has(k))).map(([l]) => l);
row(!missing.length, 'group-a', LIST.length + ' items of the handoff’s Group A list each have their pictures' + (missing.length ? '; missing: ' + missing.join(', ') : ''));

// 9. lamp kinds (the owner's rulings of 2026-12-05, rounds 5 and 6): every lamp names its kind and its kind's colour; the marina's fittings are
//    new, so every lamp here is LED. No lamp is painted; the game casts the light.
{ const LKc = require('../lib/lampKinds.cjs'), GP = path.join(__dirname, '..', 'gameplay'), lamps = [];
  for (const f of fs.readdirSync(GP).filter(f => f.endsWith('.gameplay.json'))) { const sc = JSON.parse(fs.readFileSync(path.join(GP, f), 'utf8')); for (const l of ((sc.light || {}).lights || [])) lamps.push(l); }
  row(lamps.length > 0 && lamps.every(l => l.lampKind === 'LED' && l.colour === LKc.KINDS.LED), 'lamp-kinds', lamps.length + ' lamps, each an LED fitting in its cool white (' + LKc.KINDS.LED + ')'); }
// the water side's lit fixtures (the same rulings): the pedestal's dome, the dock light, the lamp post's lantern and the gate's lamp each name
// their lamp in the water manifest, LED in its colour, lit by the game and not painted; no other water part names a lamp
{ const LKc = require('../lib/lampKinds.cjs'), lit = water.parts.filter(p => p.lamp), want = ['dock_light', 'gate', 'lamp_post', 'pedestal'];
  row(JSON.stringify(lit.map(p => p.key).sort()) === JSON.stringify(want) && lit.every(p => p.lamp.lampKind === 'LED' && p.lamp.colour === LKc.KINDS.LED && p.lamp.painted === false), 'water-lamp-kinds', lit.length + ' water fixtures with a lamp (' + lit.map(p => p.key).join(', ') + '), each LED (' + LKc.KINDS.LED + '), lit by the game'); }
// eras (the owner's round 7): the marina is new, so every building, and every piece with a lamp or a board, says contemporary, and so
// does each lit fixture on the water side; a contemporary piece's lamps are LED, metal halide or neon
{ const GP = path.join(__dirname, '..', 'gameplay'), want = [], wrong = [];
  for (const f of fs.readdirSync(GP).filter(f => f.endsWith('.gameplay.json'))) { const sc = JSON.parse(fs.readFileSync(path.join(GP, f), 'utf8')), ls = (sc.light || {}).lights || [];
    if (sc.building || ls.length || (sc.boards || []).length) { want.push(f); if (sc.era !== 'contemporary') wrong.push(f); } else if (sc.era !== undefined) wrong.push(f); }
  const wl = water.parts.filter(p => p.lamp), wOk = wl.length === 4 && wl.every(p => p.lamp.era === 'contemporary');
  row(want.length > 0 && !wrong.length && wOk, 'eras', want.length + ' sidecars (the four buildings and the NO WAKE sign) and the ' + wl.length + ' lit water fixtures say contemporary' + (wrong.length ? '; wrong: ' + wrong.join(', ') : '')); }
// the travel lift as a vehicle (round 13, item 5, as round 8's vehicles): its picture reference only, its dimensions data in vehicles.json,
// a machine on its own wheels the player does not drive; the data's size and place are the sidecar's and the record row's
{ const V = JSON.parse(fs.readFileSync(path.join(KIT, 'vehicles.json'), 'utf8')), v = V.vehicles.find(x => x.id === 'travel_lift') || {}, sc = JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', 'CmbMarina_TravelLift.gameplay.json'), 'utf8'));
  const r = KS.read(path.join(DATA, 'KeyScene_cmb_marina_ashore.asset')).rows.find(q => q.id === 'prop.cmb_travel_lift'), p = (v.parked || [])[0] || {};
  const ok = V.vehicles.length === 1 && v.selfPropelled === true && v.playerDriven === false && v.heightM === sc.size.h && v.lengthM <= sc.size.d && v.widthM <= sc.size.w && v.wheels === 4 && v.wheelbaseM > 0 && v.trackM > 0 && v.wheelDiameterM > 0
    && r && p.row === r.id && p.scene === 'keyscene.cmb_marina_ashore' && JSON.stringify(p.at) === JSON.stringify(r.at) && p.groundZ === r.z && p.facing === r.dir && fs.existsSync(path.join(ART, 'CmbMarina_TravelLift.png')) && /CmbMarina_TravelLift/.test(v.referencePictures.end);
  row(ok, 'travel-lift-vehicle', 'vehicles.json: the travel lift, ' + v.lengthM + ' x ' + v.widthM + ' x ' + v.heightM + ' m on four ' + v.wheelDiameterM + ' m wheels, self-propelled, not driven by the player; its row’s place and facing; its picture reference only'); }
console.log('RESULT  ' + (n - bad) + ' / ' + n + ' passed' + (bad ? ', ' + bad + ' FAILED' : ''));
process.exitCode = bad ? 1 : 0;
