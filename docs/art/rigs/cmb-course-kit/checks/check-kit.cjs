'use strict';
/* check-kit.cjs: the Cumberland golf course kit (Group C) and its bake. Node 18+, built-ins only.
     node docs/art/rigs/cmb-course-kit/checks/check-kit.cjs
   Draws every course picture and bunker lip sheet again from the clubhouse's and the course's key scene records and holds it against what
   is committed (the PNGs, the _glow picture, the sidecars, the manifest, the pin tables, the metas); holds each bunker's eight lip pieces
   to make the whole ring with no pixel twice; holds the bridges square to the way they carry, the carts at four facings, the hole boards'
   and flags' words to their records; and holds the look rules a file can show: no retired keyline colour on a silhouette edge, no
   half-transparent pixel, no scattered single pixel, one texel size (32 px a metre, point filtered, uncompressed), boards in plain
   working words or blank and waiting for a name. One PASS or FAIL line per check, then one RESULT line. */
const fs = require('fs'), path = require('path'), H = require('../../nmc-shore-kit/lib/host.cjs'), KS = require('../../nmc-shore-kit/lib/keyScene.cjs');
const BK = require('../bake.cjs'), MB = require('../../cmb-marina-kit/bake.cjs'), RB = require('../../cmb-resort-kit/bake.cjs'), CS = require('../../cmb-marina-kit/contact-sheet.cjs'), DSP = require('../../cmb-marina-kit/lib/despeckle.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..'), ART = path.join(ROOT, BK.ART);
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const tsv = (f) => fs.readFileSync(path.join(KIT, 'pins', f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
const shaFile = (f) => H.sha(fs.readFileSync(f)), shaLf = (f) => H.sha(H.lf(f)), today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbCourse.today.json'), 'utf8'));
const side = (name) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', name + '.gameplay.json'), 'utf8'));
const WORD = (w) => w === 'PRO SHOP' || w === 'CUMBERLAND LINKS' || /^HOLE \d+ PAR [345]$/.test(w);   // plain working words, and the club's name as the owner gave it (2026-12-05)

// 1. sources: the scripts the bake reads and the two records are the files on disk
row(today.kit.scripts.every(s => shaLf(path.join(RIGS, s.path)) === s.sha256Lf) && today.kit.scripts.length === BK.SCRIPTS.length, 'scripts', 'the manifest’s ' + today.kit.scripts.length + ' script hashes are the files on disk');
row(today.scenes.length === 2 && today.scenes.every(s => shaLf(path.join(ROOT, s.file)) === s.sha256Lf && s.placed === false), 'records', 'the two KeySceneDef assets are the ones baked from, and neither is placed');

// 2. rows: every row of both records is on a course sprite, a bunker sheet, or drawn on the clubhouse
const recs = BK.SCENES.map(s => KS.read(path.join(ROOT, s.file))), recRows = recs.flatMap(r => r.rows.map(q => q.id)), byId = new Map(recs.flatMap(r => r.rows.map(q => [q.id, q])));
const mfRows = today.rows.map(r => r.id).concat(today.onClubhouse.map(r => r.id), today.notBakedHere.map(r => r.id));
row(JSON.stringify(recRows.slice().sort()) === JSON.stringify(mfRows.slice().sort()) && !today.notBakedHere.length, 'rows', recRows.length + ' record rows: ' + today.rows.filter(r => !r.radiusM).length + ' on a course sprite, ' + today.rows.filter(r => r.radiusM).length + ' on a bunker sheet, ' + today.onClubhouse.length + ' drawn on the clubhouse, none elsewhere');
row(new Set(recRows).size === recRows.length && recRows.every(id => /^[a-z]+\.cmb_[a-z0-9_]+$/.test(id)), 'ids', 'every row id is unique and type.snake_case');
row(recs.every(r => r.rows.every(q => q.kit === 'CmbCourse (docs/art/rigs/cmb-course-kit, Group C)')), 'kit-label', 'every row’s kit is this kit, no longer marked planned');
const pinRows = tsv('rows.tsv').map(r => r[0] + '>' + r[1]).sort(), wantRows = today.rows.map(r => r.id + '>' + r.sprite).concat(today.onClubhouse.map(r => r.id + '>' + r.sprite)).sort();
row(JSON.stringify(pinRows) === JSON.stringify(wantRows), 'pin-rows', 'pins/rows.tsv is the manifest’s rows, each to its sprite or its bunker sheet');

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

// 4. the bunker lips: drawn again, the committed sheets, each piece a named sprite in the meta, its pivot as pinned; the eight pieces of a
//    radius laid at their common pivot are the whole ring, every pixel in one piece only
const lips = BK.drawLips(ctx, P), lp = tsv('lips.tsv');
for (const L of lips) { const file = path.join(ART, L.name + '.png'), m = meta(file), rows = lp.filter(r => r[0] === L.name + '.png');
  const ok = H.sha(H.png(L.w, L.h, L.day)) === shaFile(file) && rows.every(r => r[9] === shaFile(file)) && rows.length === 8 && L.frames.every((fr, i) => +rows[i][2] === fr.oct && m.includes('      name: ' + fr.sprite + '\n') && pivotRe(fr.pivotUnity[0], fr.pivotUnity[1]).test(m))
    && oneTexel(m) && /spriteMode: 2\n/.test(m) && L.w <= 4096 && L.h <= 4096;
  row(ok, 'lip ' + L.name, '8 pieces, ' + L.w + 'x' + L.h + ': drawn again, the committed bytes, a sprite a piece');
  const whole = BK.unstep(BK.picture(ctx, { kind: 'cmbBunkerLip', dir: 4, options: { r: L.r }, ids: [] })); let twice = 0, wrong = 0, covered = 0;
  const seen = new Uint8Array(whole.w * whole.h);
  for (const fr of L.frames) { const [x0, , fw, fh] = fr.rect, y0 = L.h - fh, ox = whole.px - fr.pivotPx[0], oy = whole.py - fr.pivotPx[1];
    for (let y = 0; y < fh; y++) for (let x = 0; x < fw; x++) { const a = ((y0 + y) * L.w + x0 + x) * 4; if (!L.day[a + 3]) continue; const X = x + ox, Y = y + oy, b = (Y * whole.w + X) * 4;
      if (X < 0 || Y < 0 || X >= whole.w || Y >= whole.h || !whole.day[b + 3]) { wrong++; continue; } if (seen[Y * whole.w + X]++) twice++; covered++;
      if (L.day[a] !== whole.day[b] || L.day[a + 1] !== whole.day[b + 1] || L.day[a + 2] !== whole.day[b + 2]) wrong++; } }
  let solid = 0; for (let i = 0; i < whole.w * whole.h; i++) if (whole.day[i * 4 + 3]) solid++;
  row(!twice && !wrong && covered === solid, 'lip-ring r' + L.r, 'the eight pieces at their pivot are the whole ring: ' + covered + ' of ' + solid + ' px, ' + twice + ' twice, ' + wrong + ' off the ring'); }
row(JSON.stringify(lips.map(L => L.r)) === JSON.stringify([...new Set(today.rows.filter(r => r.radiusM).map(r => r.radiusM))].sort()) && today.rows.filter(r => r.radiusM).every(r => r.radiusM * 2 === +byId.get(r.id).options['cmb.size'][0]), 'lip-radii', 'a sheet for each bowl radius the records give (' + lips.map(L => L.r + ' m').join(', ') + '), each bunker at its own');

// 5. the boards: plain working words, or the club's name; the hole boards and flags as their records letter them
const boards = done.flatMap(q => (side(q.sp.name).boards || []).map(b => Object.assign({ sprite: q.sp.name }, b)));
row(boards.length === 9 && boards.every(b => b.words && WORD(b.words) && !b.waitingFor) && boards.filter(b => b.words === 'CUMBERLAND LINKS').length === 3 && boards.every(b => b.cornersPx && b.cornersPx.length === 4), 'board-words', boards.map(b => b.sprite.replace('CmbCourse_', '') + ' ' + (b.words || '[blank: ' + b.waitingFor + ']')).join(' | '));
const club = side('CmbCourse_Clubhouse');
row(today.onClubhouse.length === 2 && today.onClubhouse.every(o => club.boards.some(q => q.id === o.part && q.rows.includes(o.id))) && club.boards.find(b => b.id === 'proShop').words === 'PRO SHOP' && club.light.lights.length >= 4, 'on-clubhouse', today.onClubhouse.map(o => o.id.replace(/^\w+\.cmb_/, '') + ' as the clubhouse’s ' + o.part).join(', ') + '; ' + club.light.lights.length + ' lights');
const holes = done.filter(q => q.sp.kind === 'cmbHoleSign'), flags = done.filter(q => q.sp.kind === 'cmbGreenFlag');
row(holes.length === 5 && holes.every(q => q.sp.ids.every(id => String(byId.get(id).options['cmb.lettering']).replace(/\s+/g, ' ') === side(q.sp.name).boards[0].words)), 'hole-boards', holes.map(q => side(q.sp.name).boards[0].words).join(', ') + ': each its record’s lettering');
row(flags.length === 5 && flags.every(q => q.sp.ids.every(id => new RegExp('numbered ' + q.sp.options.n + '$').test(byId.get(id).options['cmb.cloth']))), 'flags', flags.map(q => q.sp.options.n).join(', ') + ': each its record’s number');
const gate = side('CmbCourse_GateSign');
row(gate.boards.length === 2 && gate.boards.every(b => b.words === 'CUMBERLAND LINKS' && !b.waitingFor) && gate.boards.filter(b => b.seen).length === 1 && gate.light.lights.length === 4 && gate.size.w === 2.74, 'gate-sign', 'the resort’s gate sign, CUMBERLAND / LINKS on both faces, 2.74 m wide for its words, for the club’s name, the face seen at its facing marked, a gooseneck pair a face');

// 6. facings: the carts at all four, the tee markers' halves shared, the boards and flags facing the camera; the bridges square to their way
const carts = done.filter(q => q.sp.kind === 'cmbGolfCart').map(q => q.sp.dir).sort();
row(JSON.stringify(carts) === '[0,2,4,6]' && today.rows.filter(r => /golf_cart/.test(r.id)).every(r => today.sprites.find(s => s.name === r.sprite).dir === r.dir), 'cart-facings', 'golf carts at facings ' + carts.join(' ') + '; each cart row at its own');
row(today.rows.filter(r => /tee_markers/.test(r.id)).every(r => { const d = today.sprites.find(s => s.name === r.sprite).dir; return d === r.dir || (d + 4) % 8 === r.dir; }), 'tee-facings', 'each tee’s markers at its facing or the same pair turned half round');
row(holes.concat(flags).every(q => q.sp.dir === 4), 'face-camera', 'the hole boards and flags drawn facing the camera (facing 4)');
const bridges = today.rows.filter(r => /bridge/.test(r.id)), skew = bridges.map(r => { const run = byId.get(r.id).options['cmb.run'], q = RB.frameOf(r.dir)([+run[0], +run[1]]); return Math.abs(Math.atan2(q[0], Math.abs(q[1]))) * 180 / Math.PI; });
row(bridges.length === 2 && skew.every(a => a < 1.5), 'bridges-square', 'each bridge’s deck runs along its way, its ends square to it: ' + bridges.map((r, i) => r.id.replace(/^\w+\.cmb_/, '') + ' ' + skew[i].toFixed(2) + ' deg off').join(', '));

// 7. the look a file can show: no retired keyline on a silhouette edge, no half-transparent pixel, no scattered single pixel (a dot: none of its
//    eight neighbours has its colour; the owner's rule 1 of 2026-12-05), in every picture
const look = (rgba, w, h) => { let key = 0, soft = 0; const dots = DSP.dots(rgba, w, h), A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, a = rgba[i + 3]; if (a !== 0 && a !== 255) soft++; if (!a || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1))) continue;
    if (MB.OLD_KEYLINES.some(k => rgba[i] === k[0] && rgba[i + 1] === k[1] && rgba[i + 2] === k[2])) key++; } return { key, soft, dots }; };
{ let key = 0, soft = 0, dots = 0, count = 0; for (const f of fs.readdirSync(ART).filter(f => f.endsWith('.png'))) { const { w, h, rgba } = CS.readPng(path.join(ART, f)), r = look(rgba, w, h); key += r.key; soft += r.soft; dots += r.dots; count++; }
  row(key === 0 && soft === 0 && dots === 0, 'look Course', count + ' pictures: ' + key + ' keyline-coloured edge px, ' + soft + ' half-transparent px, ' + dots + ' scattered single px'); }
row(done.filter(q => !q.sp.building).every(q => !q.f.night), 'night-glass-only', 'only the clubhouse has a night picture: lamps, lanterns, goosenecks and the carts’ lamps are lit by the game, from their sidecars’ lights');

// 8. Group C as the handoff lists it: each piece has a picture
const names = new Set(done.map(q => q.sp.name).concat(lips.map(m => m.name)));
const LIST = [['clubhouse and pro shop', ['CmbCourse_Clubhouse']], ['cart shed', ['CmbCourse_CartShed']], ['parked golf carts (four facings)', ['CmbCourse_GolfCart_d0', 'CmbCourse_GolfCart_d2', 'CmbCourse_GolfCart_d4', 'CmbCourse_GolfCart_d6']],
  ['tee markers', ['CmbCourse_TeeMarkers_d2', 'CmbCourse_TeeMarkers_d4']], ['greens flags', ['CmbCourse_GreenFlag_1', 'CmbCourse_GreenFlag_18']], ['bunker edge pieces', ['CmbCourse_BunkerLip_r5', 'CmbCourse_BunkerLip_r6', 'CmbCourse_BunkerLip_r7']],
  ['ball washer', ['CmbCourse_BallWasher_d4']], ['benches', ['CmbCourse_Bench_d0', 'CmbCourse_Bench_d2', 'CmbCourse_Bench_d4', 'CmbCourse_Bench_d6']], ['course signs', ['CmbCourse_HoleSign_1', 'CmbCourse_GateSign']],
  ['footbridges square to the path', ['CmbCourse_Footbridge', 'CmbCourse_Footbridge_cart']]];
const missing = LIST.filter(([, ks]) => !ks.every(k => names.has(k))).map(([l]) => l), shop = club.boards.some(b => b.words === 'PRO SHOP'), nights = done.filter(q => q.sp.building).every(q => q.f.night);
row(!missing.length && shop && nights, 'group-c', LIST.length + ' items of the handoff’s Group C list each have their pictures (the rough and the fairway are the ground paint’s: no edge pieces); the pro shop is drawn on the clubhouse under its board; the clubhouse has its night picture' + (missing.length ? '; missing: ' + missing.join(', ') : ''));

// 9. lamp kinds (the owner's rulings of 2026-12-05, rounds 5 and 6): every lamp names its kind and that kind's colour. The clubhouse's door
//    lanterns and porch lamp are incandescent; the drive lamps and the signs' goosenecks are new LED fittings.
{ const LKc = require('../../cmb-marina-kit/lib/lampKinds.cjs'), byKind = {}; let ok = true;
  for (const q of done) for (const l of ((side(q.sp.name).light || {}).lights || [])) { ok = ok && LKc.KINDS[l.lampKind] === l.colour; (byKind[l.lampKind] = byKind[l.lampKind] || new Set()).add(q.sp.name.replace('CmbCourse_', '')); }
  const names = Object.keys(byKind).sort();
  ok = ok && names.join() === 'LED' && byKind.LED.has('DriveLamp') && byKind.LED.has('GateSign') && byKind.LED.has('Clubhouse');   // round 7: the club is contemporary, every lamp LED
  row(ok, 'lamp-kinds', names.map(k => k + ' (' + LKc.KINDS[k] + '): ' + [...byKind[k]].join(', ')).join('; ')); }
// eras (round 7): the clubhouse, and every piece with a lamp or a board (the gate sign, the drive lamps, the hole boards), say
// contemporary; no other sidecar names one
{ const wrong = [], got = [];
  for (const q of done) { const sc = side(q.sp.name), needs = q.sp.building || ((sc.light || {}).lights || []).length || (sc.boards || []).length;
    if (needs ? sc.era !== 'contemporary' : sc.era !== undefined) wrong.push(q.sp.name); else if (needs) got.push(q.sp.name.replace('CmbCourse_', '')); }
  row(!wrong.length && got.includes('Clubhouse'), 'eras', got.length + ' sidecars contemporary: ' + got.join(', ') + (wrong.length ? '; wrong: ' + wrong.join(', ') : '')); }
// vehicles (round 8): the golf cart is reference only, built later as a driveable mesh; vehicles.json gives its size (the builder's, as
// its sidecars say), its paint and every row that parks one, as the manifest places them
{ const V = JSON.parse(fs.readFileSync(path.join(KIT, 'vehicles.json'), 'utf8')), v = V.vehicles.find(x => x.id === 'golf_cart'), sz = side('CmbCourse_GolfCart_d0').size;
  const rows = today.rows.filter(r => /^CmbCourse_GolfCart_/.test(r.sprite)).map(r => [r.id, r.scene, r.at.join(), r.z, r.dir].join('|')), got = v.parked.map(p => [p.row, p.scene, p.at.join(), p.groundZ, p.facing].join('|'));
  row(V.vehicles.length === 1 && v.lengthM === sz.d && v.widthM === sz.w && v.heightM === sz.h && JSON.stringify(rows) === JSON.stringify(got), 'vehicles', 'vehicles.json: the golf cart, ' + v.lengthM + ' x ' + v.widthM + ' x ' + v.heightM + ' m, wheelbase ' + v.wheelbaseM + ' m, its paint, and the ' + got.length + ' rows that park it; its pictures are reference only'); }
console.log('RESULT  ' + (n - bad) + ' / ' + n + ' passed' + (bad ? ', ' + bad + ' FAILED' : ''));
process.exitCode = bad ? 1 : 0;
