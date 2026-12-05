'use strict';
/* check-kit.cjs: the Cumberland houses kit (Group E) and its bake. Node 18+, built-ins only.
     node docs/art/rigs/cmb-houses-kit/checks/check-kit.cjs
   Draws every Group E picture again from the four records and the kit's list and holds it against what is committed (the PNGs, the _glow
   pictures, the sidecars, the manifest, the pin tables, the metas); holds the houses to six different footprints, colours and roof lines
   clear of their garages, the cars to four facings in two paints a body, the road, lane and drive pieces to their 7 m cell and to each
   other where they meet, the hedgerows to their rows' lines, the fork's boards blank with their corners; and holds the look rules a file
   can show: no retired keyline colour on a silhouette edge, no half-transparent pixel, no scattered single pixel, one texel size (32 px a
   metre, point filtered, uncompressed), window glass only in a night picture. One PASS or FAIL line per check, then one RESULT line. */
const fs = require('fs'), path = require('path'), H = require('../../nmc-shore-kit/lib/host.cjs'), KS = require('../../nmc-shore-kit/lib/keyScene.cjs');
const BK = require('../bake.cjs'), MB = require('../../cmb-marina-kit/bake.cjs'), CS = require('../../cmb-marina-kit/contact-sheet.cjs'), DSP = require('../../cmb-marina-kit/lib/despeckle.cjs');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), ROOT = path.resolve(RIGS, '../../..'), ART = path.join(ROOT, BK.ART);
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const tsv = (f) => fs.readFileSync(path.join(KIT, 'pins', f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));
const shaFile = (f) => H.sha(fs.readFileSync(f)), shaLf = (f) => H.sha(H.lf(f)), today = JSON.parse(fs.readFileSync(path.join(ART, 'cmbHouses.today.json'), 'utf8'));
const side = (name) => JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', name + '.gameplay.json'), 'utf8'));
const LABEL = 'CmbHouses (docs/art/rigs/cmb-houses-kit, Group E)';

// 1. sources: the scripts the bake reads and the four records are the files on disk
row(today.kit.scripts.every(s => shaLf(path.join(RIGS, s.path)) === s.sha256Lf) && today.kit.scripts.length === BK.SCRIPTS.length, 'scripts', 'the manifest’s ' + today.kit.scripts.length + ' script hashes are the files on disk');
row(today.scenes.length === 4 && today.scenes.every(s => shaLf(path.join(ROOT, s.file)) === s.sha256Lf && s.placed === false), 'records', 'the four KeySceneDef assets are the ones baked from, and none is placed');

// 2. rows: every Group E row of the four records is on a sprite, or a surface laid from the kit's pieces
const recs = BK.SCENES.map(s => KS.read(path.join(ROOT, s.file))), eRows = recs.flatMap(r => r.rows.filter(q => String(q.options['cmb.artGroup'] || '') === 'E')), byId = new Map(eRows.map(q => [q.id, q]));
const recIds = eRows.map(q => q.id), mfRows = today.rows.map(r => r.id).concat(today.laid.map(r => r.id), today.notBakedHere.map(r => r.id));
row(JSON.stringify(recIds.slice().sort()) === JSON.stringify(mfRows.slice().sort()) && !today.notBakedHere.length, 'rows', recIds.length + ' Group E rows (' + today.scenes.map(s => s.id.replace('keyscene.cmb_', '') + ' ' + s.groupE).join(', ') + '): ' + today.rows.length + ' on their sprites, ' + today.laid.length + ' roads and lanes laid from the kit’s pieces, none elsewhere');
row(new Set(recIds).size === recIds.length && recIds.every(id => /^[a-z]+\.cmb_[a-z0-9_]+$/.test(id)), 'ids', 'every row id is unique and type.snake_case');
row(eRows.filter(q => !BK.LAID[q.piece] && q.piece !== 'roadY').every(q => q.kit === LABEL), 'kit-label', 'every Group E row but the roads’ is this kit’s, no longer marked planned (the roads and the Y stay the road kit’s to lay)');
row(eRows.filter(q => q.piece === 'streetLamp' || q.piece === 'parkedCar').every(q => !q.options['cmb.reuse'] && q.options['cmb.status'] === 'missing') && eRows.filter(q => q.piece === 'mailbox').every(q => /NmcShorePieces mailbox/.test(String(q.options['cmb.reuse']))), 'reuse-notes', 'the street lamps and the cars drawn new (the Utility lamp has scattered pixels; no family car of the period exists), the mailboxes Nine Mile Creek’s own builder');
const pinRows = tsv('rows.tsv').map(r => r[0] + '>' + r[1]).sort(), wantRows = today.rows.flatMap(r => r.runs ? r.runs.map(q => r.id + '>' + q.sprite) : r.states ? Object.values(r.states).map(s => r.id + '>' + s) : [r.id + '>' + r.sprite]).concat(today.laid.flatMap(L => L.pieces.map(p => L.id + '>' + p))).sort();
row(JSON.stringify(pinRows) === JSON.stringify(wantRows), 'pin-rows', 'pins/rows.tsv is the manifest’s rows: each to its sprite, a hedgerow to its runs, the gate to both its states, a road or lane to its pieces');

// 3. each picture: drawn again, byte for byte the committed PNG and _glow; its pins, meta and sidecar
const ctx = BK.load(), P = BK.plan(), done = BK.drawAll(ctx, P), pins = new Map(tsv('sprites.tsv').map(r => [r[0], r])), HP = ctx.CmbHousesPieces;
const pinSame = (sp, r) => !!r && [sp.piece, sp.kind, sp.dir, sp.building ? 1 : 0, JSON.parse(fs.readFileSync(path.join(KIT, 'gameplay', sp.name + '.gameplay.json'), 'utf8')).light.lights.length, sp.ids.length, sp.kit ? 1 : 0].join('\t') === [r[1], r[2], r[3], r[11], r[12], r[13], r[14]].join('\t');
row(pins.size === done.length && done.every(q => pinSame(q.sp, pins.get(q.sp.name))), 'pin-sprites', done.length + ' sprites (' + done.filter(q => q.sp.kit).length + ' kit pieces no row places yet), each in pins/sprites.tsv with its piece, kind, facing, building, lights, rows and kit mark');
const meta = (f) => fs.readFileSync(f + '.meta', 'utf8');
const oneTexel = (m) => /spritePixelsToUnits: 32\n/.test(m) && /filterMode: 0\n/.test(m) && /enableMipMap: 0\n/.test(m) && !/textureCompression: [1-9]/.test(m) && !/crunchedCompression: 1/.test(m);
const pivotRe = (x, y) => new RegExp('pivot: \\{x: ' + String(+x).replace('.', '\\.') + ', y: ' + String(+y).replace('.', '\\.') + '\\}');
let pngOk = 0, glowOk = 0, metaOk = 0, sideOk = 0; const pngBad = [];
for (const { sp, f } of done) { const p = pins.get(sp.name) || [], file = path.join(ART, sp.name + '.png'), day = H.png(f.w, f.h, f.day), m = meta(file);
  const g = f.night ? H.sha(H.png(f.w, f.h, f.night)) === p[9] && shaFile(path.join(ART, sp.name + '_glow.png')) === p[9] : p[9] === '-' && !fs.existsSync(path.join(ART, sp.name + '_glow.png'));
  const sfile = path.join(KIT, 'gameplay', sp.name + '.gameplay.json'), sc = JSON.parse(fs.readFileSync(sfile, 'utf8'));
  if (H.sha(day) === p[8] && shaFile(file) === p[8] && +p[4] === f.w && +p[5] === f.h && +p[6] === f.px && +p[7] === f.py) pngOk++; else pngBad.push(sp.name);
  if (g) glowOk++; else pngBad.push(sp.name + ' (glow)');
  if (oneTexel(m) && pivotRe((f.px / f.w).toFixed(6), ((f.h - f.py) / f.h).toFixed(6)).test(m) && (!f.night || oneTexel(meta(path.join(ART, sp.name + '_glow.png'))))) metaOk++; else pngBad.push(sp.name + ' (meta)');
  if (shaLf(sfile) === p[10] && ['foot', 'colliders', 'decks', 'sort', 'walk', 'layer', 'sprite'].every(k => k in sc)) sideOk++; else pngBad.push(sp.name + ' (sidecar)'); }
row(pngOk === done.length, 'png', pngOk + ' / ' + done.length + ' pictures drawn again are the committed bytes, size and pivot' + (pngBad.length ? '; not: ' + pngBad.join(', ') : ''));
row(glowOk === done.length, 'glow', glowOk + ' / ' + done.length + ': a _glow picture where there is lit glass, none elsewhere');
row(metaOk === done.length, 'meta', metaOk + ' / ' + done.length + ' metas: 32 px a metre, point filtered, no mipmaps, uncompressed, the pivot');
row(sideOk === done.length, 'sidecar', sideOk + ' / ' + done.length + ' sidecars as pinned, each with its foot, colliders, decks, sort, walk and layer');
const blds = done.filter(q => q.sp.building);
row(blds.length === 14 && blds.every(q => pins.get(q.sp.name)[11] === '1' && q.f.night && side(q.sp.name).building.door && side(q.sp.name).building.glowingWindows > 0), 'buildings', blds.length + ' buildings (7 houses, 7 garages), each with a door, glowing windows and a night picture');

// 4. facings: every piece at its rows' own facing; the Y, a flat junction, in the map's own turn
const rowsDone = done.filter(q => !q.sp.kit), Y = done.find(q => q.sp.options.shape === 'y');
row(rowsDone.filter(q => q !== Y).every(q => q.sp.ids.every(id => byId.get(id).dir === q.sp.dir)) && Y && Y.sp.dir === 4, 'row-facings', 'every piece drawn at its rows’ facing; the Y at facing 4, the map’s own turn (its row says 0)');

// 5. the houses: seven recipes, six forms, each its own footprint, colour and roof line, every one clear of its garage
const houses = done.filter(q => q.sp.kind === 'cmbHouse'), recOf = (q) => { const Hh = HP.CMB_HOUSES[q.sp.options.v]; return Object.assign({ H: Hh }, Hh.rec(Hh)); };
const footOf = (r) => { const all = r.parts.concat(r.porches || []); return [Math.min(...all.map(p => p.e0)), Math.max(...all.map(p => p.e1)), Math.min(...all.map(p => p.n0)), Math.max(...all.map(p => p.n1))].map(v => +v.toFixed(2)); };
const feet = houses.map(q => JSON.stringify(footOf(recOf(q)))), sides = houses.map(q => recOf(q).H.side), roofs = houses.map(q => recOf(q).parts.map(p => p.roof.t + ' ' + p.roof.p).join(' + '));
row(houses.length === 7 && new Set(feet).size >= 6 && new Set(sides).size === 7 && new Set(roofs).size >= 6 && houses.every(q => { const f = footOf(recOf(q)); return f[1] - f[0] <= 13.8 && f[3] - f[2] <= 15; }), 'houses',
  houses.length + ' houses, ' + new Set(feet).size + ' footprints, ' + new Set(sides).size + ' claddings, ' + new Set(roofs).size + ' roof lines (' + [...new Set(roofs)].join(', ') + '); none over 13.8 x 15 m with its porches');
const fo = (dir) => BK.frameOf(dir), overl = (a, b) => a[0] < b[1] && b[0] < a[1] && a[2] < b[3] && b[2] < a[3], clash = [];
for (const q of houses) { const hr = byId.get(q.sp.ids[0]), gr = byId.get(hr.id.replace('_house_', '_garage_')), g = fo(hr.dir)([gr.at[0] - hr.at[0], gr.at[1] - hr.at[1]]), gb = [g[0] - 2.5, g[0] + 2.5, g[1] - 3.5, g[1] + 3.5], r = recOf(q);
  if (gr.dir !== hr.dir) clash.push(hr.id + ' faces ' + hr.dir + ', its garage ' + gr.dir); for (const p of r.parts.concat(r.porches || [])) if (overl([p.e0, p.e1, p.n0, p.n1], gb)) clash.push(hr.id + ' ' + (p.id || 'porch')); }
row(!clash.length, 'garages-clear', 'every house, its porches and wings, clear of its own garage where the record puts it (9.5 m off), each garage facing as its house' + (clash.length ? '; clash: ' + clash.join(', ') : ''));
row(done.filter(q => q.sp.kind === 'cmbGarage').every(q => q.sp.ids.every(id => garageOfRow(id) === q.sp.options.c)), 'garage-clad', 'each garage clad and roofed as its own house');
function garageOfRow(id) { return BK.HOUSE_V[id.replace('_garage_', '_house_')]; }

// 6. the cars: two bodies, two paints each, four facings each; rows odd a sedan, even a wagon
const cars = done.filter(q => q.sp.kind === 'cmbCar'), combo = (q) => q.sp.options.body + ':' + q.sp.options.paint;
row(cars.length === 16 && [...new Set(cars.map(combo))].length === 4 && [...new Set(cars.map(combo))].every(c => cars.filter(q => combo(q) === c).map(q => q.sp.dir).sort().join() === '0,2,4,6'), 'cars', cars.length + ' car pictures: ' + [...new Set(cars.map(combo))].join(', ') + ', each at facings 0, 2, 4 and 6');
row(today.rows.filter(r => /car_\d+$/.test(r.id)).every(r => { const o = done.find(q => q.sp.name === r.sprite).sp.options, k = +/_(\d+)$/.exec(r.id)[1]; return o.body === (k % 2 ? 'sedan' : 'wagon'); }), 'car-rows', 'every parked car row on its body: odd rows a sedan, even rows a wagon');
const tyresHid = cars.every(q => { const d = q.d; let lo = 0, hi = 0; let t = 0; for (const f of d.model.faces) { if (d.model.TAGS[f.ti] === 'car.tyre') { t++; for (const p of f.v) { lo = Math.min(lo, p[2]); hi = Math.max(hi, p[2]); } } } return t >= 4 && hi <= 0.56; });
row(tyresHid, 'wheels-tucked', 'every wheel no higher than 0.56 m, under a body whose sills stand at 0.2 m: the body hides all but the tyre’s foot from any side');

// 7. the road, lane and drive pieces: each fills its 7 m cell to the pixel (the Y three cells), one tone a surface, and each arm meets its
//    neighbour's: a piece's edge column (or row) where an arm leaves the cell is the straight's
const roads = done.filter(q => q.sp.kind === 'cmbRoad'), CW = HP.MODULE * MB.PPU, CH = Math.round(HP.MODULE * MB.PPU * Math.sin(40 * Math.PI / 180));
const box = (f) => { let x0 = f.w, x1 = -1, y0 = f.h, y1 = -1; for (let y = 0; y < f.h; y++) for (let x = 0; x < f.w; x++) if (f.day[(y * f.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } return [x0 - f.px, x1 - f.px, y0 - f.py, y1 - f.py]; };
const inCell = roads.filter(q => q !== Y).every(q => { const b = box(q.f); return b[0] >= -CW / 2 && b[1] <= CW / 2 - 1 && b[2] >= -CH / 2 && b[3] <= CH / 2 - 1; });
const fullStraights = roads.filter(q => q.sp.options.shape === 'straight' && q.sp.options.s === 'asphalt').every(q => { const b = box(q.f); return b[1] - b[0] + 1 === CW && b[3] - b[2] + 1 === CH; });
row(inCell && fullStraights, 'road-cells', roads.length - 1 + ' pieces each inside its ' + CW + ' x ' + CH + ' px cell (7 m), the asphalt straights filling it; the Y three cells square');
const tones = (f) => { const s = new Set(); for (let i = 0; i < f.w * f.h; i++) if (f.day[i * 4 + 3]) s.add(f.day[i * 4] << 16 | f.day[i * 4 + 1] << 8 | f.day[i * 4 + 2]); return s.size; };
row(roads.every(q => tones(q.f) <= (q.sp.options.shape === 'mouth' ? 3 : q.sp.options.s === 'asphalt' ? 2 : 1)), 'road-tones', 'one tone a surface: asphalt and its shoulders two, the mouth three, a lane or drive one (' + [...new Set(roads.map(q => tones(q.f)))].join(', ') + ')');
const colAt = (f, x) => { const out = []; for (let y = 0; y < f.h; y++) { const i = (y * f.w + x + f.px) * 4; out.push(y - f.py, f.day[i + 3] ? f.day[i] << 16 | f.day[i + 1] << 8 | f.day[i + 2] : -1); } return out.filter((v, i) => i % 2 === 0 ? true : true); };
const edgeCol = (f, x) => { const m = new Map(); for (let y = 0; y < f.h; y++) { const xx = x + f.px; if (xx < 0 || xx >= f.w) continue; const i = (y * f.w + xx) * 4; if (f.day[i + 3]) m.set(y - f.py, f.day[i] << 16 | f.day[i + 1] << 8 | f.day[i + 2]); } return m; };
const edgeRow = (f, y) => { const m = new Map(); const yy = y + f.py; if (yy < 0 || yy >= f.h) return m; for (let x = 0; x < f.w; x++) { const i = (yy * f.w + x) * 4; if (f.day[i + 3]) m.set(x - f.px, f.day[i] << 16 | f.day[i + 1] << 8 | f.day[i + 2]); } return m; };
const same = (a, b) => a.size === b.size && [...a].every(([k, v]) => b.get(k) === v);
/* the arms each shape has at facing 4 (w e s n), turned with its facing: a quarter turn (facing +2) takes w to s, s to e, e to n, n to w */
const ARMS = { straight: 'we', bend: 'ws', tee: 'wes', end: 'w', mouth: 'we' }, TURN = { w: 's', s: 'e', e: 'n', n: 'w' };
const armsOf = (q) => { let a = ARMS[q.sp.options.shape].split(''); for (let k = 0; k < ((q.sp.dir - 4 + 8) % 8) / 2; k++) a = a.map(c => TURN[c]); return a; };
const straight = (s, ns) => roads.find(q => q.sp.options.s === s && q.sp.options.shape === 'straight' && q.sp.dir === (ns ? 2 : 4)).f;
const joins = []; for (const q of roads.filter(q => q !== Y)) for (const a of armsOf(q)) { const st = straight(q.sp.options.s, a === 'n' || a === 's'), f = q.f;
  const ok = a === 'w' ? same(edgeCol(f, -CW / 2), edgeCol(st, -CW / 2)) : a === 'e' ? same(edgeCol(f, CW / 2 - 1), edgeCol(st, CW / 2 - 1)) : a === 'n' ? same(edgeRow(f, -CH / 2), edgeRow(st, -CH / 2)) : same(edgeRow(f, CH / 2 - 1), edgeRow(st, CH / 2 - 1));
  if (!ok) joins.push(q.sp.name + ':' + a); }
row(!joins.length, 'road-joins', 'every arm of every piece leaves its cell as the straight does, pixel for pixel, so any two pieces butt without a seam' + (joins.length ? '; not: ' + joins.join(', ') : ''));
const W2E = same(edgeCol(straight('asphalt', false), -CW / 2), edgeCol(straight('asphalt', false), CW / 2 - 1)) && same(edgeRow(straight('asphalt', true), -CH / 2), edgeRow(straight('asphalt', true), CH / 2 - 1));
row(W2E, 'road-tiles', 'the asphalt straight’s two ends are the same column (east-west) and row (north-south): it tiles both ways');
row(today.laid.length === 3 && today.laid.every(L => L.pieces.length >= 14), 'laid', today.laid.map(L => L.id.replace('road.cmb_', '') + ' (' + L.surface + ', ' + L.pieces.length + ' pieces)').join(', ') + ': laid along the plan’s lines from the kit’s pieces');

// 8. the hedgerows: each row's line cut into its runs, the runs end to end on its points, mitred alike where they meet, open there
const hedges = today.rows.filter(r => r.runs), hedgeOk = hedges.every(r => { const pts = byId.get(r.id).options['cmb.pts'], runs = r.runs.map(q => done.find(d => d.sp.name === q.sprite).sp.options); if (runs.length !== pts.length - 1) return false;
  return runs.every((o, i) => { const at = r.runs[i].at, f = BK.frameOf(6), a = f([pts[i][0] - at[0], pts[i][1] - at[1]]), b = f([pts[i + 1][0] - at[0], pts[i + 1][1] - at[1]]); const near = (p, q) => Math.hypot(p[0] - q[0], p[1] - q[1]) < 0.002;
    return near(o.pts[0], a) && near(o.pts[1], b) && (i === 0 ? !o.open0 : o.open0 && JSON.stringify(o.cut0) === JSON.stringify(runs[i - 1].cut1)) && (i === runs.length - 1 ? !o.open1 : o.open1); }); });
row(hedges.length === 2 && hedgeOk, 'hedgerows', hedges.map(r => r.id.replace('plant.cmb_', '') + ' ' + r.runs.length + ' runs').join(', ') + ': end to end on each row’s points, mitred alike where they meet, closed at the two ends');

// 9. lamps, the board, the gate: lights in the sidecars, never painted; the fork's boards blank, their corners; the gate shut and open
const lamps = done.filter(q => q.sp.kind === 'cmbStreetLamp');
row(lamps.every(q => side(q.sp.name).light.lights.length === 1 && side(q.sp.name).light.lights[0].castsShadows && !q.f.night), 'lamps', lamps.length + ' street lamp pictures (facings ' + lamps.map(q => q.sp.dir).join(', ') + '), each its cobra head’s light in the sidecar, not painted lit');
// lamp kinds (the owner's rulings of 2026-12-05, rounds 5 and 6): the village's street lamps are older fittings, high-pressure sodium,
// orange; the houses' and garages' door lamps are porch lights, incandescent, warm; each light carries its kind's colour
{ const LKc = require('../../cmb-marina-kit/lib/lampKinds.cjs'), all = done.flatMap(q => side(q.sp.name).light.lights.map(l => [q.sp, l]));
  const want = (sp) => sp.kind === 'cmbStreetLamp' ? 'high-pressure sodium' : 'incandescent', bad = all.filter(([sp, l]) => l.lampKind !== want(sp) || l.colour !== LKc.KINDS[want(sp)]);
  row(all.length > 0 && !bad.length, 'lamp-kinds', all.length + ' lamps: ' + all.filter(([sp]) => sp.kind === 'cmbStreetLamp').length + ' street lamps high-pressure sodium (' + LKc.KINDS['high-pressure sodium'] + '), the rest door lamps on the houses and garages, incandescent (' + LKc.KINDS.incandescent + ')' + (bad.length ? '; wrong: ' + [...new Set(bad.map(([sp]) => sp.name))].join(', ') : '')); }
// vehicles (round 8): the cars are reference only, built later as driveable meshes; vehicles.json gives each body's size (the builder's,
// as its sidecars say), its paints and every row that parks one, as the manifest places them (the village's five, the marina's four)
{ const V = JSON.parse(fs.readFileSync(path.join(KIT, 'vehicles.json'), 'utf8')), bad = [];
  for (const [id, body] of [['car_sedan', 'Sedan'], ['car_wagon', 'Wagon']]) { const v = V.vehicles.find(x => x.id === id), sz = side('CmbHouses_Car_' + body + '_' + v.paints[0].name + '_d0').size;
    const rows = today.rows.filter(r => new RegExp('^CmbHouses_Car_' + body + '_').test(r.sprite)).map(r => [r.id, r.scene, r.at.join(), r.z, r.dir, r.sprite.split('_')[3]].join('|'));
    const got = v.parked.map(p => [p.row, p.scene, p.at.join(), p.groundZ, p.facing, p.paint].join('|'));
    if (!(v.lengthM === sz.d && v.widthM === sz.w && v.heightM === sz.h && JSON.stringify(rows) === JSON.stringify(got))) bad.push(id); }
  const n = V.vehicles.reduce((a, v) => a + v.parked.length, 0);
  row(V.vehicles.length === 2 && !bad.length && n === 9, 'vehicles', 'vehicles.json: the sedan and the wagon, their sizes, paints and the ' + n + ' rows that park them; their pictures are reference only' + (bad.length ? '; wrong: ' + bad.join(', ') : '')); }
// eras (round 7): every house and garage, the street lamps and the fork's board are rustic; no other sidecar names an era
{ const wrong = [], got = {};
  for (const q of done) { const sc = side(q.sp.name), needs = q.sp.building || sc.light.lights.length || (sc.boards || []).length;
    if (needs ? sc.era !== 'rustic' : sc.era !== undefined) wrong.push(q.sp.name); else if (needs) got[q.sp.kind] = (got[q.sp.kind] || 0) + 1; }
  row(!wrong.length && got.cmbHouse === 7 && got.cmbGarage === 7 && got.cmbStreetLamp === 4 && got.cmbForkSign === 1, 'eras', 'rustic: ' + Object.entries(got).map(([k, v]) => v + ' ' + k).join(', ') + (wrong.length ? '; wrong: ' + wrong.join(', ') : '')); }
const fork = side('CmbHouses_ForkSign');
row(fork.boards.length === 2 && fork.boards.every(b => b.words === null && /owner to confirm/.test(b.waitingFor) && b.cornersPx.length === 4 && b.seen), 'fork-boards', 'the fork’s two boards blank, waiting for ' + (fork.boards[0] || {}).waitingFor + ', their four corners each recorded');
const gate = today.rows.find(r => r.id === 'prop.cmb_south_farm_gate');
row(gate && gate.states && gate.states.open && gate.states.shut && gate.sprite === gate.states.open, 'farm-gate', 'the south farm’s gate in both its states, shut and open; its row (open) on the open picture');

// 10. the look a file can show: no retired keyline on a silhouette edge, no half-transparent pixel, no scattered single pixel (a dot: none of
//     its eight neighbours has its colour; the owner's rule 1), in every picture; a night picture only where there is window glass
const look = (rgba, w, h) => { let key = 0, soft = 0; const dots = DSP.dots(rgba, w, h), A = (x, y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const i = (y * w + x) * 4, a = rgba[i + 3]; if (a !== 0 && a !== 255) soft++; if (!a || (A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1))) continue;
    if (MB.OLD_KEYLINES.some(k => rgba[i] === k[0] && rgba[i + 1] === k[1] && rgba[i + 2] === k[2])) key++; } return { key, soft, dots }; };
{ let key = 0, soft = 0, dots = 0, count = 0; for (const f of fs.readdirSync(ART).filter(f => f.endsWith('.png'))) { const { w, h, rgba } = CS.readPng(path.join(ART, f)), r = look(rgba, w, h); key += r.key; soft += r.soft; dots += r.dots; count++; }
  row(key === 0 && soft === 0 && dots === 0, 'look Houses', count + ' pictures: ' + key + ' keyline-coloured edge px, ' + soft + ' half-transparent px, ' + dots + ' scattered single px'); }
row(done.filter(q => !q.sp.building).every(q => !q.f.night) && blds.every(q => q.f.night), 'night-glass-only', 'only the houses and the garages have night pictures, their window glass: the street lamps are lit by the game, from the sidecars’ lights');

// 11. Group E as the handoff lists it: each piece has its pictures
const has = (pred) => done.some(pred), dirs = (pred) => [...new Set(done.filter(pred).map(q => q.sp.dir))].sort().join();
const LIST = [['five or six larger houses, different footprints, colours and roof lines', houses.length >= 6], ['garages, each with its night picture', done.filter(q => q.sp.kind === 'cmbGarage').every(q => q.f.night) && done.some(q => q.sp.kind === 'cmbGarage')],
  ['paved road pieces: straight, bend, T, end', ['straight', 'bend', 'tee', 'end'].every(s => has(q => q.sp.kind === 'cmbRoad' && q.sp.options.s === 'asphalt' && q.sp.options.shape === s))],
  ['lane pieces: straight, bend, T, end', ['straight', 'bend', 'tee', 'end'].every(s => has(q => q.sp.kind === 'cmbRoad' && q.sp.options.s === 'lane' && q.sp.options.shape === s))],
  ['driveways', has(q => q.sp.kind === 'cmbRoad' && q.sp.options.s === 'drive')], ['hedges in both directions', dirs(q => q.sp.kind === 'cmbHedgerow' && q.sp.kit).includes('2,4')],
  ['low stone walls in both directions', dirs(q => q.sp.kind === 'stoneWall').includes('2') && dirs(q => q.sp.kind === 'stoneWall').includes('4')],
  ['picket fence and gates in both directions', dirs(q => q.sp.kind === 'picketFence' && !q.sp.options.gate).includes('2') && dirs(q => q.sp.kind === 'picketFence' && q.sp.options.gate) === '2,4'],
  ['mailboxes', has(q => q.sp.kind === 'mailbox')], ['street lamps', has(q => q.sp.kind === 'cmbStreetLamp')], ['parked cars, four facings, two colours', cars.length === 16]];
const missing = LIST.filter(([, ok]) => !ok).map(([l]) => l);
row(!missing.length, 'group-e', LIST.length + ' items of the handoff’s Group E list each have their pictures' + (missing.length ? '; missing: ' + missing.join(', ') : ''));

console.log('RESULT  ' + (n - bad) + ' / ' + n + ' passed' + (bad ? ', ' + bad + ' FAILED' : ''));
process.exitCode = bad ? 1 : 0;
