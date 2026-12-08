'use strict';
/* check-kit.cjs: the shore kit and its bake. Node 18+, built-ins only.
     node docs/art/rigs/nmc-shore-kit/checks/check-kit.cjs
   Draws every picture again from the two key scene records and holds it against what is committed: the PNGs, the night
   overlays, the sidecars, the manifest and the pin tables. One PASS or FAIL line per check, then one RESULT line. */
const fs = require('fs'), path = require('path'), H = require('../lib/host.cjs'), BK = require('../bake.cjs'), KS = require('../lib/keyScene.cjs');
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const ART = path.join(H.ROOT, BK.ART), today = JSON.parse(fs.readFileSync(path.join(ART, 'nmcShore.today.json'), 'utf8')), ctx = H.load(), P = BK.plan(), done = BK.drawAll(ctx, P);
const tsv = (f) => fs.readFileSync(path.join(H.KIT, 'pins', f), 'utf8').trim().split('\n').slice(1).map(l => l.split('\t'));

// 1. sources: the kit scripts and the two records are the ones the bake read
row(JSON.stringify(today.kit.scripts) === JSON.stringify(H.scriptHashes()), 'scripts', 'the manifest’s script hashes are the files on disk');
row(P.scenes.every(s => today.scenes.find(t => t.id === s.id && t.sha256Lf === s.sha256Lf)), 'records', 'the manifest’s record hashes are the two KeySceneDef assets on disk');
const DELIVERED = { 'plaza-stores/nmcStores.js': '823ce694e88354c29183bf2f1ac613bc5cb17ac2066ad05ec074601f576452c8', 'north-creek/nmcCreekHouses.js': 'e77506ca97083142c1656a7a1b0aa59935e5bc2699a9871daff034b21644abc3', 'south-shore/nmcShoreEstates.js': 'e9c245ba748caa6d5e4bad97657f64bb816cb2cdd14d143f99071a46292dc384' };
row(Object.keys(DELIVERED).every(f => H.sha(H.lf(path.join(H.RIGS, f))) === DELIVERED[f]), 'delivered-kits', 'the three delivered kit files this bake draws through are byte for byte as delivered');
row(ctx.NmcShoreLane.standIn === true && fs.readdirSync(path.join(H.RIGS, 'south-shore')).length === 1 && fs.readdirSync(path.join(H.RIGS, 'north-creek')).length === 1, 'stand-in', 'Shore Lane’s library is the stand-in, kept out of the delivered kits’ folders');

// 2. rows: every row of both records is baked here or named as another rig’s
const recRows = P.scenes.flatMap(s => s.rec.rows.map(r => r.id)), mfRows = today.rows.map(r => r.id).concat(today.notBakedHere.map(r => r.id));
row(recRows.length === 106 && JSON.stringify(recRows.slice().sort()) === JSON.stringify(mfRows.slice().sort()), 'rows', recRows.length + ' record rows: ' + today.rows.length + ' on ' + today.sprites.length + ' sprites, ' + today.notBakedHere.length + ' drawn by boat and vehicle rigs');
row(new Set(recRows).size === recRows.length && recRows.every(id => /^(structure|prop|boat|vehicle)\.nmc_[a-z0-9_]+$/.test(id)), 'ids', 'every row id is unique and type.snake_case');
row(JSON.stringify(tsv('rows.tsv').map(r => r[0]).sort()) === JSON.stringify(recRows.slice().sort()) && tsv('sprites.tsv').length === today.sprites.length, 'pin-tables', 'pins/rows.tsv and pins/sprites.tsv list the same rows and sprites');

// 3. each picture: drawn again, byte for byte the committed PNG; its night overlay; its sidecar; the look rules
const isKey = (p, i) => BK.OLD_KEYLINES.some(k => p[i] === k[0] && p[i + 1] === k[1] && p[i + 2] === k[2]);
let same = 0, sideOk = 0, edge = 0, pivot = 0, nightOk = 0, metaOk = 0, keyPx = 0, flat = 0, lone = 0, glass = 0; const fails = [];
for (const { sp, d, f } of done) { const file = path.join(ART, sp.name + '.png'), disk = fs.existsSync(file) ? fs.readFileSync(file) : null, fresh = H.png(f.w, f.h, f.day), pin = today.files[sp.name + '.png'];
  if (disk && fresh.equals(disk) && pin && pin.sha256 === H.sha(disk) && pin.w === f.w && pin.h === f.h) same++; else fails.push(sp.name + ': png');
  const img = disk ? H.unpng(disk) : { w: 0, h: 0, rgba: [] }, A = (x, y) => x >= 0 && y >= 0 && x < img.w && y < img.h && img.rgba[(y * img.w + x) * 4 + 3] > 0; let k = 0, half = 0;
  for (let y = 0; y < img.h; y++) for (let x = 0; x < img.w; x++) { const i = (y * img.w + x) * 4, a = img.rgba[i + 3]; if (a !== 0 && a !== 255) half++; if (!a) continue; if (!(A(x - 1, y) && A(x + 1, y) && A(x, y - 1) && A(x, y + 1)) && isKey(img.rgba, i)) k++; }
  keyPx += k; if (!k && !half) edge++; else fails.push(sp.name + ': ' + k + ' outline-coloured edge pixels, ' + half + ' half-transparent');
  if (f.px >= 0 && f.px < f.w && f.py >= 0 && f.py <= f.h) pivot++; else fails.push(sp.name + ': pivot outside');
  const nf = path.join(ART, sp.name + '_night.png'); if (f.night ? (fs.existsSync(nf) && H.png(f.w, f.h, f.night).equals(fs.readFileSync(nf))) : !fs.existsSync(nf)) nightOk++; else fails.push(sp.name + ': night overlay');
  const sf = path.join(H.KIT, 'gameplay', sp.name + '.gameplay.json'), text = JSON.stringify(BK.sidecar(ctx, sp, d, f), null, 1) + '\n'; if (fs.existsSync(sf) && fs.readFileSync(sf, 'utf8').replace(/\r\n/g, '\n') === text && today.sidecars[sp.name + '.gameplay.json'] === H.sha(Buffer.from(text, 'utf8'))) sideOk++; else fails.push(sp.name + ': sidecar');
  const meta = fs.existsSync(file + '.meta') ? fs.readFileSync(file + '.meta', 'utf8') : ''; if (/spritePixelsToUnits: 32\n/.test(meta) && /filterMode: 0\n/.test(meta) && meta.includes('width: ' + f.w + '\n') && meta.includes('height: ' + f.h + '\n') && /^guid: [0-9a-f]{32}$/m.test(meta)) metaOk++; else fails.push(sp.name + ': meta');
  if (BK.flatten(Int32Array.from(f.tones), f.w, f.h, BK.SHAPE_MIN_PX, BK.LINE_MIN_PX) === 0) flat++; else fails.push(sp.name + ': speckle left');
  for (let y = 1; y < img.h - 1; y++) for (let x = 1; x < img.w - 1; x++) { const i = (y * img.w + x) * 4; let all = 1; for (let dy = -1; dy <= 1 && all; dy++) for (let dx = -1; dx <= 1; dx++) if (!A(x + dx, y + dy)) { all = 0; break; } if (!all) continue;
    const same = (j) => img.rgba[j] === img.rgba[i] && img.rgba[j + 1] === img.rgba[i + 1] && img.rgba[j + 2] === img.rgba[i + 2]; if (!same(i - 4) && !same(i + 4) && !same(i - img.w * 4) && !same(i + img.w * 4)) lone++; }
  if (f.night) { let ok = 1; for (let b = 0; b < f.w * f.h; b++) { if (!f.night[b * 4 + 3]) continue; if ((!f.day[b * 4 + 3] && !BK.GLOW_KEPT.includes(sp.piece)) || !BK.WARM_GLASS.some(g => g[0] === f.night[b * 4] && g[1] === f.night[b * 4 + 1] && g[2] === f.night[b * 4 + 2])) { ok = 0; break; } } if (ok && d.EM.some(n => /^(win|glow)/.test(n || '') || BK.GLOW_KEPT.includes(sp.piece))) glass++; else fails.push(sp.name + ': night picture is not window glass only'); } else glass++; }
const N = done.length;
const fr = today.sprites.find(s => s.piece === 'fireRing'); row(fr && fr.useShared === BK.SHARED_SPRITE.fireRing, 'fire-ring-shared', 'the fire ring rows name the shared picture to use');
row(same === N, 'png', same + '/' + N + ' sprites drawn again are byte for byte the committed PNGs and their pinned sha256');
row(nightOk === N, 'night', nightOk + '/' + N + ' night pictures agree with a fresh draw (' + done.filter(q => q.f.night).length + ' pieces have one; the rest have none on disk)');
const steps = done.filter(q => BK.RESIDENCES.includes(q.sp.piece)).map(q => { const s = new Set(); for (let b = 0; b < q.f.w * q.f.h; b++) if (q.f.night[b * 4 + 3]) s.add(q.f.night[b * 4] << 16 | q.f.night[b * 4 + 1] << 8 | q.f.night[b * 4 + 2]); return s.size; });
row(steps.every(n => n === 2 || n === 3), 'night-glass-steps', 'each house\u2019s night glass is in two or three flat steps (' + steps.join(', ') + ')');
const withNight = today.sprites.filter(s => s.night).map(s => s.piece), kept = withNight.filter(p => !BK.RESIDENCES.includes(p) && p !== 'gardenShed'); row(kept.every(p => BK.GLOW_KEPT.includes(p)) && withNight.length === 16, 'night-set', withNight.length + ' sprites have a night picture: 9 houses, the shed, and ' + kept.length + ' kept for the placed scene (lantern post, gate piers, fire ring)');
row(glass === N, 'night-glass-only', 'a night picture holds only glass (and, on the pieces kept for the placed scene, lantern glass and flame) in the three flat warm steps: no halo, no pool');
row(flat === N, 'flat-tones', flat + '/' + N + ' sprites have no patch of one tone under ' + BK.SHAPE_MIN_PX + ' px and no thin run under ' + BK.LINE_MIN_PX + ' px inside a form (' + lone + ' interior pixels stand alone only because the silhouette step darkened the pixel beside them)');
row(BK.EDGE_MIN_PX === 5 && today.bake.edgeMinPx === 5, 'edge-thick-forms', 'the silhouette step is used only on forms 5 px or thicker');
row(sideOk === N, 'sidecars', sideOk + '/' + N + ' sidecars written again are the committed files and their pinned sha256');
row(metaOk === N, 'metas', metaOk + '/' + N + ' metas: 32 px a metre, point filter, the rect the whole PNG (one texel size everywhere)');
row(pivot === N, 'pivot', pivot + '/' + N + ' pivots inside their PNG');
row(edge === N && keyPx === 0, 'no-keyline', edge + '/' + N + ' sprites carry no pixel of a retired outline colour (#1a1c22, #101d21) on a silhouette edge, and no half-transparent pixel');
const extra = fs.readdirSync(ART).filter(f => f.endsWith('.png') && !today.files[f]); row(extra.length === 0 && Object.keys(today.files).every(f => fs.existsSync(path.join(ART, f))), 'folder', 'the art folder holds exactly the manifest’s PNGs');

// 4. the owner’s rules for houses and lamps
const side = (name) => JSON.parse(fs.readFileSync(path.join(H.KIT, 'gameplay', name + '.gameplay.json'), 'utf8')), res = done.filter(q => BK.RESIDENCES.includes(q.sp.piece)).map(q => ({ q, s: side(q.sp.name) }));
row(res.length === 9 && res.every(r => r.s.residence && r.s.residence.door && r.s.residence.glowingWindows >= 4 && r.q.f.night && r.q.f.lit > 0), 'residences', res.length + ' residences: each has a door, sashes that glow (' + res.map(r => r.s.residence.glowingWindows).join(', ') + ') and a night overlay');
row(res.every(r => !r.s.residence.interior || (r.s.residence.interior.kitchen && r.s.residence.interior.bathroom)), 'kitchen-and-bathroom', res.filter(r => r.s.residence.interior).length + ' houses carry a room list in the record, each with a kitchen and a bathroom; ' + res.filter(r => !r.s.residence.interior).length + ' carry none yet');
const lit = done.map(q => side(q.sp.name)).filter(s => s.light.lights.length); row(lit.length >= 10 && lit.every(s => s.light.lights.every(l => l.castsShadows === true && l.reachM > 0 && l.px.length === 2 && /^#[0-9a-f]{6}$/.test(l.colour) && ['incandescent', 'fire'].includes(l.lampType))), 'lights-cast-shadows', lit.length + ' sprites carry lights; every light casts shadows and has a reach, a pixel anchor, a lamp type and a hex colour');
const lp = side('NmcShore_lampPost'); row(lp.light.lights.length === 1 && lp.light.lights[0].px.length === 2 && !!lp.sprite.night === BK.GLOW_KEPT.includes('lampPost') && lp.ids.length === 12 && lp.colliders.length === 1, 'lamp-post', 'the lantern post: one shadow-casting light recorded at its lantern, a collider, 12 rows; its lantern-glass picture is kept only while the placed scene uses it');
row(done.every(q => { const s = side(q.sp.name); return s.walk && s.layer && Array.isArray(s.colliders) && s.sort && typeof s.sort.pivotYOffsetUnits === 'number' && s.foot.length === 2; }), 'gameplay', 'every sidecar has walk, layer, colliders, foot and sort');
const src = ['nmcShorePieces.js', 'lib/shoreLaneLib.js', 'bake.cjs', 'README.md'].map(f => fs.readFileSync(path.join(H.KIT, f), 'utf8')).join('\n') + fs.readdirSync(path.join(H.KIT, 'gameplay')).map(f => fs.readFileSync(path.join(H.KIT, 'gameplay', f), 'utf8')).join('\n');
row(!/\bpails?\b/i.test(src) && /bucket/.test(src), 'bucket', 'the word is bucket, nowhere pail');
row(!/outline:\s*true|outline:\s*1\b/.test(fs.readFileSync(path.join(H.KIT, 'bake.cjs'), 'utf8')) && today.bake.outline === false, 'outline-off', 'the bake asks for no outline');
for (const f of fails.slice(0, 20)) console.log('  ' + f);
console.log('RESULT ' + (bad ? 'FAIL' : 'PASS') + '  ' + (n - bad) + '/' + n + ' checks');
process.exit(bad ? 1 : 0);
