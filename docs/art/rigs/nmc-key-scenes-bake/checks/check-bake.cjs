'use strict';
/* check-bake.cjs: the key scene bake against its inputs. Node 18+, built-ins only. No Unity.
     node docs/art/rigs/nmc-key-scenes-bake/checks/check-bake.cjs
   Re-bakes every sprite in memory and holds the committed PNG, meta and manifest to it. One PASS or FAIL line per check,
   then one RESULT line. */
const fs = require('fs'), path = require('path');
const B = require('../bake.cjs');
let n = 0, bad = 0; const row = (ok, id, msg) => { n++; if (!ok) bad++; console.log((ok ? 'PASS' : 'FAIL') + '  ' + id + (msg ? '  ' + msg : '')); };
const TODAY = 'Assets/_Project/Art/Sprites/NineMileCreek/SetPieces/nmcSetPieces.today.json';
const hex = (r, i) => '#' + [0, 1, 2].map(q => r.rgba[i * 4 + q].toString(16).padStart(2, '0')).join('');
const ctx = B.load(), SP = ctx.NmcSetPieces;

// the kit is the pinned kit: the three scripts hash to what the wharf's bake pins, so nothing here edited the source
const today = JSON.parse(fs.readFileSync(path.join(B.ROOT, TODAY), 'utf8'));
row(B.SCRIPTS.every((f, i) => today.kit.scripts[i].path === f && today.kit.scripts[i].sha256Lf === B.shaLf(path.join(B.KIT, f))), 'kit.pinned', 'the three kit scripts are the bytes ' + TODAY + ' pins');
row(SP.VERSION === today.kit.version, 'kit.version', SP.VERSION);

for (const scene of B.SCENES) {
  const P = B.plan(scene), tag = scene.suffix, dir = path.join(B.ROOT, B.ART, scene.folder), M = JSON.parse(fs.readFileSync(path.join(dir, scene.folder + '.bake.json'), 'utf8'));
  row(M.schema === B.SCHEMA && M.scene === 'keyscene.nmc_' + scene.suffix && M.scene === P.rec.id, tag + '.record', M.scene + ' from ' + M.record);
  row(M.recordSource === P.rec.source && /sha256 [0-9a-f]{64}$/.test(P.rec.source), tag + '.source', 'the manifest names the record’s own source line');
  row(M.kit.scripts.every((s, i) => s.sha256Lf === today.kit.scripts[i].sha256Lf), tag + '.inputs', 'the kit hashes are current');
  row(M.bake.outline === false && M.bake.lit === 0 && JSON.stringify(M.bake.sky) === JSON.stringify(today.bake.sky) && M.bake.ppu === SP.PPU, tag + '.sky', 'ringless, unlit, the sky every Nine Mile Creek sheet uses, ' + SP.PPU + ' px a metre');
  const ids = P.mine.map(p => p.id);
  row(JSON.stringify(M.placements.map(p => p.id)) === JSON.stringify(ids) && new Set(ids).size === ids.length, tag + '.ids', ids.length + ' kit pieces of the record, each placed once, in the record’s order');
  row(M.placements.every((q, i) => q.atX === P.mine[i].At[0] && q.atY === P.mine[i].At[1] && q.z === P.mine[i].Z && q.dir === P.mine[i].Dir && q.sortY === P.mine[i].SortY), tag + '.where', 'every placement stands where the record stands it');
  row(JSON.stringify(M.held || []) === JSON.stringify(P.held) && P.held.every(h => !fs.existsSync(path.join(dir, h.sprite + '.png')) && h.ids.every(id => !M.placements.some(q => q.id === id))), tag + '.held', P.held.length + ' picture(s) held back by name, with their reason; no file and no placement for them');
  row(JSON.stringify(M.otherKits.map(o => o.id)) === JSON.stringify(P.others.map(o => o.id)), tag + '.others', P.others.length + ' piece(s) of other kits listed, not baked here');
  row(JSON.stringify(M.sprites.map(s => s.sprite)) === JSON.stringify(P.sprites.map(s => s.sprite)) && new Set(M.sprites.map(s => s.guid)).size === M.sprites.length, tag + '.sprites', M.sprites.length + ' sprites, unique names and guids');
  row(M.placements.every(q => M.sprites.some(s => s.sprite === q.sprite && s.usedBy.includes(q.id))), tag + '.used', 'every placement names a sprite that names it back');
  row(M.placements.every(q => q.lightsJson ? ['sodium', 'incandescent'].includes(q.lampKind) && /^#[0-9a-f]{6}$/.test(q.lampColour) && ['rustic', 'mid', 'contemporary'].includes(q.era) : !q.lampKind && !q.era), tag + '.lamps', M.placements.filter(q => q.lightsJson).length + ' lit placements carry a lamp kind, a cast colour and an era; nothing is painted lit');
  const drawn = (M.approaches || []).filter(a => !a.meets);
  const files = fs.readdirSync(dir).sort(), want = M.sprites.concat(drawn).flatMap(s => [s.file, s.file + '.meta']).concat([scene.folder + '.bake.json', scene.folder + '.bake.json.meta']).sort();
  row(JSON.stringify(files) === JSON.stringify(want), tag + '.files', 'the folder holds the manifest, the sprites, the approaches and their metas, nothing else');
  // the approaches: re-measured against the network's seats and re-drawn, held to the same look rules as every sprite
  { const A = B.approaches(SP, scene, P), bad = [];
    if (JSON.stringify(A.map(a => a.id)) !== JSON.stringify((M.approaches || []).map(a => a.id))) bad.push('ids');
    for (const a of A) { const m = (M.approaches || []).find(q => q.id === a.id); if (!m || m.meets !== a.meets) { bad.push(a.id); continue; } if (a.meets) continue;
      const b = B.bakeSprite(ctx, a.piece, a.dir, a.opts), f = B.readPng(fs.readFileSync(path.join(dir, m.file))), asset = M.folder + '/' + m.file;
      let soft = 0, key = 0; for (let i = 0; i < f.w * f.h; i++) { const al = f.rgba[i * 4 + 3]; if (al !== 0 && al !== 255) soft++; if (al && B.KEYLINES.includes(hex(f, i))) key++; }
      if (B.sha(Buffer.from(b.rgba)) !== m.rgbaSha256 || B.sha(Buffer.from(f.rgba)) !== m.rgbaSha256 || b.px !== m.pivotX || b.py !== m.pivotY || m.optionsJson !== JSON.stringify(a.opts)
        || m.atX !== a.at[0] || m.atY !== a.at[1] || m.seatY !== a.seat[1] || m.farEdgeY !== a.farY || m.deckEdgeY !== a.edgeY || soft || key || b.specks
        || fs.readFileSync(path.join(dir, m.file + '.meta'), 'utf8') !== B.spriteMeta(asset, m.sprite, m.w, m.h, m.pivotX / m.w, (m.h - m.pivotY) / m.h)
        || a.side * (a.farY - a.seat[1]) < 0) bad.push(a.id); }
    row(!bad.length, tag + '.approaches', bad.length ? bad.join(' ') : drawn.length + ' approach(es) drawn from the bridge’s drawn deck end past the network’s seat, ringless, flat, unlit, repeatable'); }
  const fails = { png: [], repeat: [], meta: [], alpha: [], keyline: [], specks: [], pivot: [], sidecar: [] };
  for (let k = 0; k < M.sprites.length; k++) { const s = M.sprites[k], p = P.sprites[k], b = B.bakeSprite(ctx, p.piece, p.dir, p.opts), f = B.readPng(fs.readFileSync(path.join(dir, s.file)));
    if (f.w !== s.w || f.h !== s.h || B.sha(Buffer.from(f.rgba)) !== s.rgbaSha256) fails.png.push(s.sprite);
    if (b.w !== s.w || b.h !== s.h || b.px !== s.pivotX || b.py !== s.pivotY || B.sha(Buffer.from(b.rgba)) !== s.rgbaSha256) fails.repeat.push(s.sprite);
    const asset = M.folder + '/' + s.file, meta = fs.readFileSync(path.join(dir, s.file + '.meta'), 'utf8');
    if (meta !== B.spriteMeta(asset, s.sprite, s.w, s.h, s.pivotX / s.w, (s.h - s.pivotY) / s.h) || s.guid !== B.idHex(asset) || !meta.includes('guid: ' + s.guid + '\n')) fails.meta.push(s.sprite);
    let soft = 0, key = 0; for (let i = 0; i < f.w * f.h; i++) { const a = f.rgba[i * 4 + 3]; if (a !== 0 && a !== 255) soft++; if (a && B.KEYLINES.includes(hex(f, i))) key++; }
    if (soft) fails.alpha.push(s.sprite + ':' + soft); if (key) fails.keyline.push(s.sprite + ':' + key); if (b.specks) fails.specks.push(s.sprite + ':' + b.specks);
    if (s.pivotX < 0 || s.pivotX >= s.w) fails.pivot.push(s.sprite);
    const g = M.gameplay[k], kit = SP.gameplay(p.piece, p.opts);
    if (g.sprite !== s.sprite || g.id !== kit.id || g.walk !== kit.walk || g.layer !== kit.layer || JSON.stringify(g.colliders) !== JSON.stringify(kit.colliders) || !fs.existsSync(path.join(B.ROOT, g.sidecar))) fails.sidecar.push(s.sprite); }
  const say = (a, good) => a.length ? a.join(' ') : good;
  row(!fails.png.length, tag + '.png', say(fails.png, 'every PNG decodes at its manifest size and pixel hash'));
  row(!fails.repeat.length, tag + '.repeats', say(fails.repeat, 'a fresh bake gives the same pixels, size and pivot'));
  row(!fails.meta.length, tag + '.meta', say(fails.meta, 'every meta is the bake’s, with the manifest’s guid, rect and pivot'));
  row(!fails.alpha.length, tag + '.alpha', say(fails.alpha, 'alpha is 0 or 255: no soft edge'));
  row(!fails.keyline.length, tag + '.ringless', say(fails.keyline, 'no pixel of ' + B.KEYLINES.join(' or ') + ' anywhere, so none on a silhouette edge'));
  row(!fails.specks.length, tag + '.flat', say(fails.specks, 'no lone pixel left inside an untextured face'));
  row(!fails.pivot.length, tag + '.pivot', say(fails.pivot, 'every ground point lies within its sprite’s width'));
  row(!fails.sidecar.length, tag + '.gameplay', say(fails.sidecar, 'every sprite carries the kit’s gameplay (layer, walk, colliders) and names its sidecar'));
}
// the bridge: square to Route 91, drivable down the middle, walkable either side, blocked at the parapets
{ const M = JSON.parse(fs.readFileSync(path.join(B.ROOT, B.ART, 'TownBridge/TownBridge.bake.json'), 'utf8')), q = M.placements.find(p => p.piece === 'routeBridge'), g = M.gameplay.find(p => p.piece === 'routeBridge');
  const axis = (s) => s.polygon.every((p, i) => { const r = s.polygon[(i + 1) % 4]; return p[0] === r[0] || p[1] === r[1]; }), wide = (s) => +(s.polygon[1][0] - s.polygon[0][0]).toFixed(3);
  const drive = g.surfaces.filter(s => s.use === 'drive'), walk = g.surfaces.filter(s => s.use === 'walk'), block = g.surfaces.filter(s => s.use === 'block');
  row(q.dir % 2 === 0 && g.surfaces.every(axis), 'bridge.square', 'rig dir ' + q.dir + ': the deck’s edges run with the map’s axes, as Route 91 does');
  const mid = (drive[0].polygon[0][0] + drive[0].polygon[1][0]) / 2;
  row(drive.length === 1 && wide(drive[0]) === g.extra.bridge.roadwayM && Math.abs(mid - q.atX) < 1e-6, 'bridge.drive', 'one roadway ' + wide(drive[0]) + ' m wide, centred on the bridge, at +' + drive[0].heightM + ' m');
  row(walk.length === 2 && walk.every(s => wide(s) > 0.8) && block.length === 2 && block.every(s => wide(s) > 0), 'bridge.walk', 'two sidewalks ' + walk.map(wide).join(' and ') + ' m wide; two parapet strips block');
  row(g.walk === 'deck' && g.colliders.length === 0, 'bridge.under', 'no ground collider: the boardwalks and small craft pass under the end and middle spans'); }
// the Falls: rock only
{ const P = B.plan(B.SCENES.find(s => s.suffix === 'the_falls')), s = P.sprites.find(x => x.piece === 'cascade'), built = SP.built('cascade', s.opts);
  const waterFaces = built.b.faces.filter(f => B.WATER_MATERIALS.includes(f.mat)).length, painter = typeof SP.PIECES.cascade.paint === 'function';
  row(waterFaces === 0 && painter, 'falls.rock_only', 'the baked model has no water face; the kit’s water painter (paint) is not called by the bake');
  row(/NmcSetPieces\.paint|\.paint\(/.test(fs.readFileSync(path.join(__dirname, '../bake.cjs'), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '')) === false, 'falls.no_painter', 'bake.cjs has no call to a painter'); }
row(typeof SP.flat === 'function' && Object.keys(SP.FLAT.listed).every(k => SP.PIECES[k]) && SP.FLAT.aoRes >= SP.PPU && SP.FLAT.sunRes >= SP.PPU && /flatPass: true/.test(fs.readFileSync(path.join(__dirname, '../bake.cjs'), 'utf8')), 'flat.kit', 'the flat-tone pass is the kit’s own and the bake opts into it; its light maps are as fine as the art grid (' + SP.FLAT.aoRes + ' and ' + SP.FLAT.sunRes + ' a metre)');
console.log(bad ? 'RESULT: FAIL - ' + bad + ' of ' + n + ' checks failed' : 'RESULT: PASS - all ' + n + ' checks pass');
process.exitCode = bad ? 1 : 0;
