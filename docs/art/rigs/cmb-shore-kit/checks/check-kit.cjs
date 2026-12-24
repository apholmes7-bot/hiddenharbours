'use strict';
/* check-kit.cjs: the Cumberland shore kit (Group D) and its bake. Node 18+, built-ins only.
     node docs/art/rigs/cmb-shore-kit/checks/check-kit.cjs
   Draws every shore picture again from the north beach's record and the marina point's rows and holds it against what is committed (the
   PNGs, the _glow pictures, the sidecars, the manifest, the pin tables, the metas); holds the CANTEEN board to its record, the stairs to
   their record's head and foot, the swimming line roped float to float, the canteen and the huts facing the camera on their footprints;
   and holds the look rules a file can show: no retired keyline colour on a silhouette edge, no half-transparent pixel, no scattered single
   pixel, one texel size (32 px a metre, point filtered, uncompressed), window glass only in a night picture. One PASS or FAIL line per
   check, then one RESULT line. */
const fs = require('fs'), path = require('path'), H = require('../../nmc-shore-kit/lib/host.cjs'), KS = require('../../cmb-finish/records.cjs');
const BK = require('../bake.cjs'), MB = require('../../cmb-marina-kit/bake.cjs'), CS = require('../../cmb-marina-kit/contact-sheet.cjs'), DSP = require('../../cmb-marina-kit/lib/despeckle.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..'), ART = path.join(ROOT, BK.ART);
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const tsv = (f) => fs.readFileSync(path.join(KIT, 'pins', f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
const shaFile = (f) => H.sha(fs.readFileSync(f)), shaLf = (f) => H.sha(H.lf(f)), today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbShore.today.json'), 'utf8'));
const side = (name) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', name + '.gameplay.json'), 'utf8'));
const LABEL = 'CmbShore (docs/art/rigs/cmb-shore-kit, Group D)';

// 1. sources: the scripts the bake reads and the two records are the files on disk
row(today.kit.scripts.every(s => shaLf(path.join(RIGS, s.path)) === s.sha256Lf) && today.kit.scripts.length === BK.SCRIPTS.length, 'scripts', 'the manifest’s ' + today.kit.scripts.length + ' script hashes are the files on disk');
row(today.scenes.length === 2 && today.scenes.every(s => shaLf(path.join(ROOT, s.file)) === s.sha256Lf && s.placed === false), 'records', 'the two KeySceneDef assets are the ones baked from, and neither is placed');

// 2. rows: every Group D row of both records is on a shore sprite or drawn on the canteen
const recs = BK.SCENES.map(s => KS.read(path.join(ROOT, s.file))), dRows = recs.flatMap(r => r.rows.filter(q => String(q.options['cmb.artGroup'] || '') === 'D')), byId = new Map(dRows.map(q => [q.id, q]));
const recIds = dRows.map(q => q.id), mfRows = today.rows.map(r => r.id).concat(today.onCanteen.map(r => r.id), today.notBakedHere.map(r => r.id));
row(JSON.stringify(recIds.slice().sort()) === JSON.stringify(mfRows.slice().sort()) && !today.notBakedHere.length, 'rows', recIds.length + ' Group D rows (' + dRows.filter(q => /north_beach/.test(String(q.options['cmb.ownerScene']))).length + ' on the north beach, ' + dRows.filter(q => /cmb_marina"?$/.test(String(q.options['cmb.ownerScene']))).length + ' at the marina point): ' + today.rows.length + ' on a shore sprite, ' + today.onCanteen.length + ' drawn on the canteen, none elsewhere');
row(recs[0].rows.every(q => String(q.options['cmb.artGroup']) === 'D'), 'beach-all-d', 'every row of the north beach’s record is Group D’s');
row(new Set(recIds).size === recIds.length && recIds.every(id => /^[a-z]+\.cmb_[a-z0-9_]+$/.test(id)), 'ids', 'every row id is unique and type.snake_case');
row(dRows.every(q => q.kit === LABEL), 'kit-label', 'every Group D row’s kit is this kit, no longer marked planned (the point’s ledges no longer a reuse of the shore rock kit: its sandstone sheets carry scattered single pixels)');
const pinRows = tsv('rows.tsv').map(r => r[0] + '>' + r[1]).sort(), wantRows = today.rows.map(r => r.id + '>' + r.sprite).concat(today.onCanteen.map(r => r.id + '>' + r.sprite)).sort();
row(JSON.stringify(pinRows) === JSON.stringify(wantRows), 'pin-rows', 'pins/rows.tsv is the manifest’s rows, each to its sprite');

// 3. each picture: drawn again, byte for byte the committed PNG and _glow; its pins, meta and sidecar
const ctx = BK.load(), P = BK.plan(), done = BK.drawAll(ctx, P), pins = new Map(tsv('sprites.tsv').map(r => [r[0], r]));
row(pins.size === done.length && done.every(q => pins.has(q.sp.name)), 'pin-sprites', done.length + ' sprites, each in pins/sprites.tsv');
const meta = (f) => fs.readFileSync(f + '.meta', 'utf8');
const oneTexel = (m) => /spritePixelsToUnits: 32\n/.test(m) && /filterMode: 0\n/.test(m) && /enableMipMap: 0\n/.test(m) && !/textureCompression: [1-9]/.test(m) && !/crunchedCompression: 1/.test(m);
const pivotRe = (x, y) => new RegExp('pivot: \\{x: ' + String(+x).replace('.', '\\.') + ', y: ' + String(+y).replace('.', '\\.') + '\\}');
for (const { sp, f } of done) { const p = pins.get(sp.name) || [], file = path.join(ART, sp.name + '.png'), day = H.png(f.w, f.h, f.day), m = meta(file);
  const glowOk = f.night ? H.sha(H.png(f.w, f.h, f.night)) === p[8] && shaFile(path.join(ART, sp.name + '_glow.png')) === p[8] : p[8] === '-' && !fs.existsSync(path.join(ART, sp.name + '_glow.png'));
  const sfile = path.join(KIT, 'gameplay', sp.name + '.gameplay.json'), sc = JSON.parse(fs.readFileSync(sfile, 'utf8'));
  row(H.sha(day) === p[7] && shaFile(file) === p[7] && +p[3] === f.w && +p[4] === f.h && +p[5] === f.px && +p[6] === f.py, 'png ' + sp.name, f.w + 'x' + f.h + ', pivot ' + f.px + ',' + f.py + ': drawn again, the committed bytes');
  row(glowOk, 'glow ' + sp.name, f.night ? 'its _glow picture, ' + f.lit + ' lit px, the same size' : 'nothing lit, no _glow picture');
  row(oneTexel(m) && pivotRe((f.px / f.w).toFixed(6), ((f.h - f.py) / f.h).toFixed(6)).test(m) && (!f.night || oneTexel(meta(path.join(ART, sp.name + '_glow.png')))), 'meta ' + sp.name, '32 px a metre, point filtered, no mipmaps, uncompressed, the pivot');
  row(shaLf(sfile) === p[9] && ['foot', 'colliders', 'decks', 'sort', 'walk', 'layer', 'sprite'].every(k => k in sc), 'sidecar ' + sp.name, 'as pinned; foot, colliders, decks, sort, walk, layer');
  if (sp.building) row(p[10] === '1' && f.night && sc.building && sc.building.door && sc.building.glowingWindows > 0, 'building ' + sp.name, 'a door, ' + (sc.building ? sc.building.glowingWindows : 0) + ' glowing windows, a night picture'); }

// 4. the board: the canteen's, lettered as its row, with its two goosenecks lit by the game
const boards = done.flatMap(q => (side(q.sp.name).boards || []).map(b => Object.assign({ sprite: q.sp.name }, b))), can = side('CmbShore_Canteen'), sign = byId.get('prop.cmb_canteen_sign');
row(boards.length === 1 && boards[0].sprite === 'CmbShore_Canteen' && boards[0].words === String(sign.options['cmb.lettering']) && boards[0].seen && boards[0].cornersPx.length === 4, 'board-words', 'one board, on the canteen: ' + boards.map(b => b.words).join(', ') + ', its record’s lettering, seen, its four corners recorded');
row(today.onCanteen.length === 1 && today.onCanteen[0].id === 'prop.cmb_canteen_sign' && can.boards[0].rows.includes('prop.cmb_canteen_sign') && can.light.lights.length === 2, 'on-canteen', 'the sign’s row drawn on the canteen over its hatch; ' + can.light.lights.length + ' gooseneck lights in the sidecar');

// 5. facings: the canteen and the huts facing the camera, square on their record footprints, as their rows and their board's row say; the rest at their rows'
const turned = done.filter(q => q.sp.kind === 'cmbCanteen' || q.sp.kind === 'cmbChangeHut');
row(turned.length === 3 && turned.every(q => q.sp.dir === 4 && q.sp.ids.every(id => byId.get(id).dir === 4)) && sign.dir === 4, 'face-camera', 'the canteen, its board and the two change huts at facing 4, in their rows and their pictures');
const foot = (q) => { const r = byId.get(q.sp.ids[0]), s = r.options['cmb.size'], K = side(q.sp.name).size; return Math.abs(K.w - +s[0]) < 0.01 && Math.abs(K.d - +s[1]) < 0.01; };
row(turned.every(foot), 'footprints', turned.map(q => q.sp.name.replace('CmbShore_', '') + ' ' + side(q.sp.name).size.w + ' x ' + side(q.sp.name).size.d + ' m').join(', ') + ': each its record’s size, square to the grid');
row(done.filter(q => !turned.includes(q)).every(q => q.sp.ids.every(id => byId.get(id).dir === q.sp.dir)), 'row-facings', 'every other piece drawn at its rows’ own facing');

// 6. the stairs: the record's head and foot, the run laid on the bank's profile, risers of an even height a flight
const st = done.find(q => q.sp.kind === 'cmbBeachStairs'), sr = byId.get('structure.cmb_beach_stairs'), segs = st.sp.options.segs, from = sr.options['cmb.from'], to = sr.options['cmb.to'];
const headOk = Math.abs(segs[0][3] - (+from[2] - sr.z)) < 0.011 && Math.abs(segs[segs.length - 1][4] - (+to[2] - sr.z)) < 0.011 && Math.abs(segs[0][1] - (sr.at[0] - +from[0])) < 0.011 && Math.abs(segs[segs.length - 1][2] - (sr.at[0] - +to[0])) < 0.011;
const joined = segs.every((s, i) => !i || (Math.abs(s[1] - segs[i - 1][2]) < 1e-6 && Math.abs(s[3] - segs[i - 1][4]) < 1e-6));
const rises = segs.filter(s => s[0] === 'flight').map(s => (s[3] - s[4]) / s[5]);
row(headOk && joined && rises.every(r => r > 0.14 && r < 0.21) && side(st.sp.name).ground && side(st.sp.name).ground.profile.length >= 8, 'stairs', 'head at the record’s from (z ' + from[2] + '), foot at its to (z ' + to[2] + '); ' + segs.map(s => s[0]).join(', ') + ', end to end; risers ' + rises.map(r => r.toFixed(3)).join(' and ') + ' m; the bank’s profile in the sidecar');

// 7. the swimming line: each float but the northmost carries the rope to the next; the umbrellas and towels in two colourways
const buoys = today.rows.filter(r => /swim_buoy/.test(r.id)).sort((a, b) => a.at[1] - b.at[1]), ropeOf = (r) => done.find(q => q.sp.name === r.sprite).sp.options;
row(buoys.length === 6 && buoys.every((r, i) => i === buoys.length - 1 ? !ropeOf(r).rope : ropeOf(r).rope && Math.abs(ropeOf(r).L - (buoys[i + 1].at[1] - r.at[1])) < 0.01), 'swim-line', buoys.length + ' floats, ' + (buoys.length - 1) + ' roped to the next north (' + [...new Set(buoys.slice(0, -1).map(r => ropeOf(r).L))].join(', ') + ' m), the northmost without');
const ways = (k) => [...new Set(done.filter(q => q.sp.kind === k).map(q => q.sp.options.c))].sort().join('');
row(ways('cmbBeachUmbrella') === 'AB' && ways('cmbBeachTowel') === 'AB', 'colourways', 'umbrellas and towels each in two colourways, A and B');
const banks = done.filter(q => q.sp.kind === 'cmbBankFace');
row(banks.length === 3 && banks.every(q => q.sp.ids.every(id => { const s = byId.get(id).options['cmb.size']; return q.sp.options.L === +s[0] && q.sp.options.d === +s[1] && q.sp.options.h === +s[2]; })), 'bank-size', 'three runs of bank, each its record’s 20 x 1 x 3 m, each broken its own way');

// 8. the look a file can show: no retired keyline on a silhouette edge, no half-transparent pixel, no scattered single pixel (a dot: none of its
//    eight neighbours has its colour; the owner's rule 1), in every picture; a night picture only where there is window glass
const look = (rgba, w, h) => { let key = 0, soft = 0; const dots = DSP.dots(rgba, w, h), A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, a = rgba[i + 3]; if (a !== 0 && a !== 255) soft++; if (!a || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1))) continue;
    if (MB.OLD_KEYLINES.some(k => rgba[i] === k[0] && rgba[i + 1] === k[1] && rgba[i + 2] === k[2])) key++; } return { key, soft, dots }; };
{ let key = 0, soft = 0, dots = 0, count = 0; for (const f of fs.readdirSync(ART).filter(f => f.endsWith('.png'))) { const { w, h, rgba } = CS.readPng(path.join(ART, f)), r = look(rgba, w, h); key += r.key; soft += r.soft; dots += r.dots; count++; }
  row(key === 0 && soft === 0 && dots === 0, 'look Shore', count + ' pictures: ' + key + ' keyline-coloured edge px, ' + soft + ' half-transparent px, ' + dots + ' scattered single px'); }
row(done.filter(q => !q.sp.building).every(q => !q.f.night) && done.filter(q => q.sp.building).every(q => q.f.night), 'night-glass-only', 'only the canteen and the huts have night pictures, their window glass: the goosenecks are lit by the game, from the sidecar’s lights');

// 9. Group D as the handoff lists it: each piece has a picture
const names = new Set(done.map(q => q.sp.name));
const LIST = [['change huts', ['CmbShore_ChangeHut_1', 'CmbShore_ChangeHut_2']], ['lifeguard chair', ['CmbShore_LifeguardChair']], ['canteen with sign', ['CmbShore_Canteen']],
  ['beach umbrellas and towels', ['CmbShore_BeachUmbrella_A', 'CmbShore_BeachUmbrella_B', 'CmbShore_BeachTowel_A', 'CmbShore_BeachTowel_B']], ['a float line of buoys', ['CmbShore_SwimBuoy', 'CmbShore_SwimBuoy_end']],
  ['dune fence', ['CmbShore_DuneFence']], ['the coast faces where the ground steps (rough and vertical)', ['CmbShore_BankFace_1', 'CmbShore_BankFace_2', 'CmbShore_BankFace_3']],
  ['rock pieces for the point', ['CmbShore_Ledge_0', 'CmbShore_Ledge_1', 'CmbShore_Ledge_2']], ['the stairs down the bank', ['CmbShore_BeachStairs']]];
const missing = LIST.filter(([, ks]) => !ks.every(k => names.has(k))).map(([l]) => l);
row(!missing.length && can.boards[0].words === 'CANTEEN', 'group-d', LIST.length + ' items of the handoff’s Group D list each have their pictures (the north beach’s grassed bank is the ground paint’s, as the key scenes recommend at Q6); the CANTEEN board is on the canteen' + (missing.length ? '; missing: ' + missing.join(', ') : ''));

// lamp kinds (the owner's rulings of 2026-12-05, rounds 5 and 6): the canteen is an old seasonal shack, so its two goosenecks are
// incandescent, warm, each in its kind's colour; no other piece here has a lamp, and none is painted
{ const LKc = require('../../cmb-marina-kit/lib/lampKinds.cjs'), lamps = [];
  for (const f of fs.readdirSync(path.join(KIT, 'gameplay')).filter(f => f.endsWith('.gameplay.json'))) { const sc = JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', f), 'utf8')); for (const l of ((sc.light || {}).lights || [])) lamps.push([f, l]); }
  row(lamps.length === 2 && lamps.every(([f, l]) => /Canteen/.test(f) && l.lampKind === 'incandescent' && l.colour === LKc.KINDS.incandescent), 'lamp-kinds', lamps.length + ' lamps, the canteen’s goosenecks, incandescent (' + LKc.KINDS.incandescent + ')'); }
// eras (round 7): the canteen and the change huts are old, rustic; no other sidecar names an era
{ const wrong = [], got = [];
  for (const f of fs.readdirSync(path.join(KIT, 'gameplay')).filter(f => f.endsWith('.gameplay.json'))) { const sc = JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', f), 'utf8'));
    const needs = sc.building || ((sc.light || {}).lights || []).length || (sc.boards || []).length;
    if (needs ? sc.era !== 'rustic' : sc.era !== undefined) wrong.push(f); else if (needs) got.push(f.replace(/^CmbShore_|\.gameplay\.json$/g, '')); }
  row(!wrong.length && got.includes('Canteen') && got.length === 3, 'eras', got.length + ' buildings rustic: ' + got.join(', ') + (wrong.length ? '; wrong: ' + wrong.join(', ') : '')); }
console.log('RESULT  ' + (n - bad) + ' / ' + n + ' passed' + (bad ? ', ' + bad + ' FAILED' : ''));
process.exitCode = bad ? 1 : 0;
