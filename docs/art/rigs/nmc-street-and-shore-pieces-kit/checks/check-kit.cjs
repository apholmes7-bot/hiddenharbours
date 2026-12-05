'use strict';
/* check-kit.cjs: the look rules and the delivery rules, checked mechanically on what the bake wrote. Node 18+, built-ins only.
     node docs/art/rigs/nmc-street-and-shore-pieces-kit/checks/check-kit.cjs        exits 1 on any FAIL
   1  re-bake: the bake, run in memory, gives every committed file byte for byte (sprites, metas, rows, fixtures, manifest, the vehicle
      pictures and data, sources)
   2  metas: every sprite's meta is one sprite, its rect the whole picture, 32 px to the metre, point filter, no compression, no mips,
      alignment 9 with the manifest's pivot; every new folder has its meta
   3  pixels (the boat and bluff sprites and the vehicle pictures): alpha only 0 or 255; no keyline colour (#1a1c22, #101d21); no dark outline round the silhouette (the owner's rule 2:
      under 5% of any picture's edge pixels darker than the pixel inside them)
   4  noise: no lone pixel (four neighbours one other colour) and no 2 x 2 checker inside one face (the render's own faces); no stepped
      band (four pixels in a line inside one face, each a different colour from the last: a gradient or dither); and, on the written
      pictures, no one-pixel line or speck anywhere, inside the silhouette or along it, and no one-pixel limb (the owner's rule 1: a
      shape is two pixels or larger; lib/look.cjs slivers())
   5  size: each sprite's width is its footprint's width at that facing times 32 (less 6 px, plus 20 px for mirrors, oars, motors, turf)
   6  wheels: in every side facing (E, W) the body hides the top of each wheel: the tyre shows at most 80% of its height (the owner's
      rule 3: never a flat side view on full round wheels)
   7  rows: one SetPieceDef per piece, its id type.snake_case with a SetPieceDef prefix (harbour prop station structure), unique among the
      set pieces and in the identity ledger, and an identity fixture whose Guid is the row's meta's
   8  words: "bucket", never "pail"; PNGs are LFS-tracked by .gitattributes, the vehicle pictures included
   9  vehicles, reference only: no vehicle picture, meta, row or fixture anywhere under Assets/ (and no Vehicles folder); every body has
      a full entry in vehicles.data.json (sizes, wheelbase, wheel, style, era, two paints in hex, four pictures each, a parked spot), its
      numbers vehicles.js's, and each parked spot's row reads back from the key scene with the same At, Z and Dir (or is marked proposed)
  10  boats and bluff unchanged: every boat and bluff sprite, meta, row and fixture, and their entries in the manifest, have the sha256
      checks/boats-and-bluff.pin.json recorded before the vehicles moved */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..'), H = require(KIT + '/lib/host.cjs'), BK = require(KIT + '/bake.cjs'), LOOK = require(KIT + '/lib/look.cjs');
const ROOT = H.ROOT, rd = (rel) => fs.readFileSync(path.join(ROOT, rel)), ex = (rel) => fs.existsSync(path.join(ROOT, rel));
const lines = []; let fails = 0;
const check = (name, ok, detail) => { lines.push((ok ? 'PASS ' : 'FAIL ') + name + (detail ? '  (' + detail + ')' : '')); if (!ok) fails++; };
const t0 = Date.now(), B = BK.bake(ROOT), ctx = B.ctx, man = B.manifest;

// 1 re-bake
{ const bad = []; for (const [rel, buf] of B.files) if (!ex(rel) || !rd(rel).equals(buf)) bad.push(rel);
  check('re-bake gives every committed file byte for byte', !bad.length, B.files.size + ' files' + (bad.length ? '; differ: ' + bad.slice(0, 6).join(', ') + (bad.length > 6 ? ' ...' : '') : '')); }

// 2 metas
const sprites = [];
for (const p of man.pieces) for (const s of p.sprites) sprites.push({ id: p.id, piece: p, rel: s.sprite, w: s.w, h: s.h, px: s.pivotPx[0], py: s.pivotPx[1], facing: s.facing, rigDir: s.rigDir });
// the vehicle pictures: no meta (they are not sprites), but every look rule holds for them
const VD = JSON.parse(rd(BK.VDATA).toString('utf8')), refs = [];
for (const v of VD.vehicles) for (const pt of v.paints) for (const s of pt.pictures) refs.push({ id: v.name + '_' + pt.paint, rel: BK.REF + '/' + s.file, w: s.w, h: s.h, facing: s.facing, v });
const pictures = sprites.concat(refs);
{ const bad = [];
  for (const s of sprites) { const m = rd(s.rel + '.meta').toString('utf8'), want = (k, v) => { const re = new RegExp('^\\s*' + k + ': (.*)$', 'mg'); let a, n = 0; while ((a = re.exec(m))) { n++; if (a[1].trim() !== String(v)) return false; } return n > 0; };
    const pv = /^      pivot: \{x: (-?[0-9.]+), y: (-?[0-9.]+)\}$/m.exec(m), pvx = s.px / s.w, pvy = (s.h - s.py) / s.h;
    const ok = want('spritePixelsToUnits', 32) && want('filterMode', 0) && want('textureCompression', 0) && want('enableMipMap', 0) && want('spriteMode', 2) && want('alignment', 9)
      && want('width', s.w) && want('height', s.h) && (m.match(/^    - serializedVersion: 2$/mg) || []).length === 1 && pv && Math.abs(+pv[1] - pvx) < 1e-6 && Math.abs(+pv[2] - pvy) < 1e-6;
    if (!ok) bad.push(s.rel); }
  check('every sprite meta: one sprite, whole-picture rect, PPU 32, point filter, no compression, no mips, pivot at the foot', !bad.length, sprites.length + ' sprites' + (bad.length ? '; bad: ' + bad.slice(0, 4).join(', ') : ''));
  const folders = [BK.ART, ...['Boats', 'Bluff'].map(f => BK.ART + '/' + f)].filter(f => !ex(f + '.meta'));
  check('every new folder has its meta', !folders.length, folders.join(', ')); }

// 3 pixels
const KEYLINE = new Set([0x1a1c22, 0x101d21]), lumOf = (a, i) => 0.299 * a[i] + 0.587 * a[i + 1] + 0.114 * a[i + 2];
const imgs = new Map(); for (const s of pictures) imgs.set(s.rel, H.unpng(rd(s.rel)));
{ let partial = 0, keyl = 0, worstRing = 0, worstRel = ''; const sizeBad = [];
  for (const s of pictures) { const im = imgs.get(s.rel), a = im.rgba, W = im.w, Hh = im.h; if (W !== s.w || Hh !== s.h) sizeBad.push(s.rel);
    let edge = 0, ring = 0;
    for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const i = (y * W + x) * 4; if (a[i + 3] !== 0 && a[i + 3] !== 255) partial++; if (!a[i + 3]) continue;
      if (KEYLINE.has(a[i] << 16 | a[i + 1] << 8 | a[i + 2])) keyl++;
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const ox = x + dx, oy = y + dy, out = ox < 0 || oy < 0 || ox >= W || oy >= Hh || !a[(oy * W + ox) * 4 + 3]; if (!out) continue;
        const ix = x - dx, iy = y - dy; edge++; if (ix >= 0 && iy >= 0 && ix < W && iy < Hh && a[(iy * W + ix) * 4 + 3] && lumOf(a, (iy * W + ix) * 4) - lumOf(a, i) > 24) ring++; break; } }
    const f = edge ? ring / edge : 0; if (f > worstRing) { worstRing = f; worstRel = s.rel; } }
  check('picture sizes are the manifest’s and the vehicle data’s', !sizeBad.length, pictures.length + ' pictures' + (sizeBad.length ? '; ' + sizeBad.slice(0, 4).join(', ') : ''));
  check('alpha only 0 or 255', !partial, partial + ' partial pixels');
  check('no keyline colour (#1a1c22, #101d21)', !keyl, keyl + ' pixels');
  check('no dark outline (silhouette pixels darker than the pixel inside them by more than 24: under 5% of any edge)', worstRing < 0.05, 'worst ' + (100 * worstRing).toFixed(1) + '% in ' + path.basename(worstRel)); }

// 4 noise
function noise(W, Hh, key, face) { let lone = 0, checker = 0, band = 0; const K = (x, y) => key(y * W + x), Fc = (x, y) => face(y * W + x);
  for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const c = K(x, y), f = Fc(x, y); if (f == null) continue;
    if (x > 0 && y > 0 && x < W - 1 && y < Hh - 1) { const n = [[x - 1, y], [x + 1, y], [x, y - 1], [x, y + 1]]; const k0 = K(...n[0]);
      if (k0 !== c && n.every(q => K(...q) === k0 && Fc(...q) === f)) lone++; }
    if (x < W - 1 && y < Hh - 1 && Fc(x + 1, y) === f && Fc(x, y + 1) === f && Fc(x + 1, y + 1) === f) { const b = K(x + 1, y), d = K(x + 1, y + 1), e = K(x, y + 1); if (c === d && b === e && c !== b) checker++; }
    for (const [dx, dy] of [[1, 0], [0, 1]]) { if (x + 3 * dx >= W || y + 3 * dy >= Hh) continue; let ok = true; const seen = new Set([c]);
      for (let k = 1; k <= 3 && ok; k++) { const qx = x + k * dx, qy = y + k * dy, qc = K(qx, qy); if (Fc(qx, qy) !== f || qc === K(qx - dx, qy - dy) || seen.has(qc)) ok = false; seen.add(qc); }
      if (ok) band++; } }
  return { lone, checker, band }; }
{ const P = BK.plan(ctx), tot = { lone: 0, checker: 0, band: 0 }, where = [];
  for (const p of P) for (const f of p.facings) { const s = BK.shot(ctx, p, BK.FACE[f], false), a = s.rgba;
    const r = noise(s.w, s.h, (i) => a[i * 4 + 3] ? (a[i * 4] << 16 | a[i * 4 + 1] << 8 | a[i * 4 + 2]) : -1, (i) => s.surf[i] < 0 ? null : s.surf[i]);
    for (const k in tot) tot[k] += r[k]; if (r.lone || r.checker || r.band) where.push(BK.spriteName(p, f) + ' ' + JSON.stringify(r)); }
  check('light-pass pieces: no lone pixel inside a face', !tot.lone, tot.lone + ' pixels' + (where.length ? '; ' + where.slice(0, 3).join('; ') : ''));
  check('light-pass pieces: no 2 x 2 checker inside a face (dither)', !tot.checker, tot.checker + ' blocks');
  check('light-pass pieces: no stepped band inside a face (gradient)', !tot.band, tot.band + ' runs');
  let inside = 0, limb = 0; const thin = [];
  for (const sp of pictures) { const r = LOOK.slivers(imgs.get(sp.rel)); inside += r.inside; limb += r.limb; if (r.inside || r.limb) thin.push(path.basename(sp.rel) + ' ' + r.inside + '/' + r.limb); }
  check('no one-pixel line or speck, inside the silhouette or along it (shapes two pixels or larger)', !inside, inside + ' pixels' + (thin.length ? '; ' + thin.slice(0, 3).join(', ') : ''));
  check('no one-pixel limb (a line one pixel wide with clear both sides)', !limb, limb + ' pixels'); }

// 5 size
{ const bad = []; let n = 0;
  for (const p of man.pieces) { const [e0, e1, n0, n1] = p.footprintM;
    for (const s of p.sprites) { const across = s.facing === 'n' || s.facing === 's' ? e1 - e0 : n1 - n0, want = across * 32; n++;
      if (s.w < want - 6 || s.w > want + 20) bad.push(path.basename(s.sprite) + ' ' + s.w + ' px for ' + across.toFixed(2) + ' m'); } }
  for (const s of refs) { const across = s.facing === 'n' || s.facing === 's' ? s.v.widthM : s.v.lengthM, want = across * 32; n++;
    if (s.w < want - 6 || s.w > want + 20) bad.push(path.basename(s.rel) + ' ' + s.w + ' px for ' + across.toFixed(2) + ' m'); }
  check('picture widths are the footprint in metres times 32 (-6 / +20 px)', !bad.length, n + ' pictures' + (bad.length ? '; ' + bad.slice(0, 4).join(', ') : '')); }

// 6 wheels: the body hides the top of each wheel in a side view
{ const bad = []; let n = 0, worst = 0;
  for (const p of BK.plan(ctx).filter(q => q.group === 'Vehicles')) for (const f of ['e', 'w']) { const S = ctx.NmcStreetShore.VEHICLES[p.kind];
    const r = ctx.NmcStores.render(p.kind, BK.FACE[f], Object.assign({ sky: ctx.WeatherSky.at(BK.DAY), weather: 0 }, p.o)), T = r.fr.mdl.TAGS, gb = r.fr.gb, full = 2 * S.R * Math.cos(BK.ELEV * Math.PI / 180) * BK.PPU;
    // each wheel: the visible tyre's rows within the columns round its axle (the near wheels hide the far ones)
    const cols = new Map(); for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) { const i = y * r.w + x; if (!gb.a[i] || T[gb.tg[i]] !== 'wheel') continue; const k = Math.round(x / (S.R * BK.PPU * 2.6));
      const c = cols.get(k) || [1e9, -1]; c[0] = Math.min(c[0], y); c[1] = Math.max(c[1], y); cols.set(k, c); }
    for (const [, c] of cols) { const frac = (c[1] - c[0] + 1) / full; n++; worst = Math.max(worst, frac); if (frac > 0.8) bad.push(BK.spriteName(p, f) + ' ' + (100 * frac).toFixed(0) + '%'); } }
  check('side facings: the body hides the top of every wheel (the tyre shows at most 80% of its height)', !bad.length && n > 0, n + ' wheels, the most shown ' + (100 * worst).toFixed(0) + '%' + (bad.length ? '; ' + bad.slice(0, 4).join(', ') : '')); }

// 7 rows
{ const ids = new Map(); for (const f of fs.readdirSync(path.join(ROOT, BK.DATA))) if (f.endsWith('.asset')) { const m = /^  Id: (.*)$/m.exec(fs.readFileSync(path.join(ROOT, BK.DATA, f), 'utf8')); if (m) ids.set(m[1].trim(), (ids.get(m[1].trim()) || 0) + 1); }
  const ledger = []; try { const L = JSON.parse(rd('Assets/Tests/EditMode/Fixtures/DefIdentityLedger.json').toString('utf8')); for (const e of L.Entries) ledger.push(e); } catch (e) { /* the baseline's shape is the test's: additions below still count */ }
  for (const f of fs.readdirSync(path.join(ROOT, BK.FIX))) if (f.endsWith('.json') && !f.endsWith('.type.json')) { try { ledger.push(JSON.parse(fs.readFileSync(path.join(ROOT, BK.FIX, f), 'utf8'))); } catch (e) { /* not ours */ } }
  const bad = [];
  for (const p of BK.plan(ctx).filter(q => q.group !== 'Vehicles')) { const arel = BK.DATA + '/SetPiece_' + p.name + '.asset';
    if (!ex(arel) || !ex(arel + '.meta')) { bad.push(p.id + ' no row'); continue; }
    const guid = /^guid: ([0-9a-f]{32})$/m.exec(rd(arel + '.meta').toString('utf8'))[1], frel = BK.FIX + '/' + guid + '.json';
    if (!/^[a-z]+\.[a-z0-9]+(_[a-z0-9]+)*$/.test(p.id) || !['harbour', 'prop', 'station', 'structure'].includes(p.id.split('.')[0])) bad.push(p.id + ' id shape');
    if (ids.get(p.id) !== 1) bad.push(p.id + ' in ' + (ids.get(p.id) || 0) + ' rows');
    if (!ex(frel) || !ex(frel + '.meta')) { bad.push(p.id + ' no fixture'); continue; }
    const fx = JSON.parse(rd(frel).toString('utf8')); if (fx.Type !== 'HiddenHarbours.Art.SetPieceDef' || fx.Guid !== guid || fx.Id !== p.id) bad.push(p.id + ' fixture fields');
    const same = ledger.filter(e => e.Id === p.id); if (same.length !== 1 || same[0].Guid !== guid) bad.push(p.id + ' ledger rows ' + same.length); }
  check('rows: one SetPieceDef per piece, id type.snake_case with a SetPieceDef prefix, unique, identity fixture on the row’s GUID', !bad.length, man.pieces.length + ' rows' + (bad.length ? '; ' + bad.slice(0, 4).join(', ') : '')); }

// 8 words and LFS
{ const texts = [...BK.SCRIPTS.map(f => path.join(KIT, f)), path.join(KIT, 'README.md'), path.join(__filename), path.join(KIT, 'review/contact-sheet.cjs')].filter(f => fs.existsSync(f));
  const hits = texts.filter(f => /\bpails?\b/i.test(fs.readFileSync(f, 'utf8').replace(/never "pail"|"pail"/g, ''))).concat(/\bpails?\b/i.test(JSON.stringify(man)) ? ['manifest'] : []);
  check('"bucket", never "pail"', !hits.length, hits.map(f => path.basename(f)).join(', '));
  const ga = rd('.gitattributes').toString('utf8'); check('PNGs are LFS-tracked by .gitattributes', /^\*\.png\s+(.*\s)?(lfs|filter=lfs)(\s|$)/m.test(ga), "the [attr]lfs macro on *.png");
  const cp = require('child_process').spawnSync('git', ['check-attr', 'filter', '--', ...refs.map(s => s.rel)], { cwd: ROOT, encoding: 'utf8' });
  const notLfs = cp.status === 0 ? cp.stdout.split('\n').filter(l => l && !/: filter: lfs$/.test(l)) : ['git check-attr failed'];
  check('the vehicle pictures are LFS (git check-attr filter)', !notLfs.length && refs.length === 40, refs.length + ' pictures' + (notLfs.length ? '; ' + notLfs.slice(0, 3).join(', ') : '')); }

// 9 vehicles: reference only
{ const walk = (d) => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? [path.join(d, e.name) + '/', ...walk(path.join(d, e.name))] : [path.join(d, e.name)]);
  const stray = walk(path.join(ROOT, 'Assets')).map(f => path.relative(ROOT, f)).filter(f => /nmc_parked_/.test(f) || f.startsWith(BK.ART + '/Vehicles'));
  for (const f of fs.readdirSync(path.join(ROOT, BK.FIX))) if (f.endsWith('.json') && /"prop\.nmc_parked_/.test(fs.readFileSync(path.join(ROOT, BK.FIX, f), 'utf8'))) stray.push(BK.FIX + '/' + f);
  check('no vehicle picture, meta, row or fixture under Assets/ (the vehicles are reference only)', !stray.length, stray.length ? stray.slice(0, 4).join(', ') : 'none');
  const hex = (h) => /^#[0-9a-f]{6}$/.test(h), num = (x) => typeof x === 'number' && isFinite(x), bad = [], V = ctx.NmcStreetShore.VEHICLES;
  const rows = new Map(); const row = (scene, id) => { const k = scene + ' ' + id; if (rows.has(k)) return rows.get(k);
    const f = 'Assets/_Project/Data/KeyScenes/KeyScene_' + scene.replace(/^keyscene\./, '') + '.asset'; let r = null;
    if (ex(f)) { const b = rd(f).toString('utf8').split('\n  - Id: ').find(x => x.split('\n')[0].trim() === id);
      if (b) { const g = (k) => (new RegExp('^    ' + k + ': (.*)$', 'm').exec(b) || [])[1], at = /\{x: (-?[0-9.]+), y: (-?[0-9.]+)\}/.exec(g('At') || '');
        r = { x: at && +at[1], y: at && +at[2], z: +g('Z'), dir: +g('Dir') }; } }
    rows.set(k, r); return r; };
  for (const [kind, base, paints] of BK.VEH) { const v = VD.vehicles.find(e => e.kind === kind), S = V[kind], tag = base + ': ';
    if (!v) { bad.push(tag + 'no entry'); continue; }
    for (const k of ['lengthM', 'widthM', 'heightM', 'roofM', 'wheelbaseM', 'wheelDiameterM']) if (!num(v[k]) || v[k] <= 0) bad.push(tag + k);
    for (const k of ['style', 'era', 'label']) if (typeof v[k] !== 'string' || !v[k].trim()) bad.push(tag + k);
    if (v.lengthM !== S.L || v.widthM !== S.W || Math.abs(v.wheelbaseM - (S.axles[1] - S.axles[0])) > 1e-9 || Math.abs(v.wheelDiameterM - 2 * S.R) > 1e-9) bad.push(tag + 'numbers are not vehicles.js\u2019s');
    if (!Array.isArray(v.paints) || v.paints.length !== 2 || paints.length !== 2) { bad.push(tag + 'paints'); continue; }
    v.paints.forEach((pt, i) => { if (!['body', 'trim', 'glass'].every(k => hex(pt[k]))) bad.push(tag + 'paint hex ' + pt.paint);
      if (pt.body !== ctx.NmcStores.RAMP[paints[i]][3]) bad.push(tag + 'paint ' + pt.paint + ' is not its ramp');
      if (!Array.isArray(pt.pictures) || pt.pictures.map(s => s.facing).join('') !== 'nesw' || !pt.pictures.every(s => ex(BK.REF + '/' + s.file))) bad.push(tag + 'pictures ' + pt.paint); });
    const P = v.parked;
    if (!P || typeof P.scene !== 'string' || typeof P.row !== 'string' || !num(P.atM && P.atM.x) || !num(P.atM && P.atM.y) || !num(P.zM) || !(P.dir >= 0 && P.dir <= 7) || typeof P.proposed !== 'boolean') { bad.push(tag + 'parked spot'); continue; }
    if (!P.proposed) { const r = row(P.scene, P.row);
      if (!r) bad.push(tag + P.row + ' not in ' + P.scene);
      else if (Math.abs(r.x - P.atM.x) > 1e-6 || Math.abs(r.y - P.atM.y) > 1e-6 || Math.abs(r.z - P.zM) > 1e-6 || r.dir !== P.dir) bad.push(tag + P.row + ' moved in the key scene'); } }
  check('every vehicle has a full data entry (sizes, wheelbase, wheel, style, era, two paints, four pictures each, a parked spot read back from its key scene)', !bad.length && VD.vehicles.length === BK.VEH.length,
    VD.vehicles.length + ' bodies, ' + VD.vehicles.filter(v => v.parked && !v.parked.proposed).length + ' spots on main' + (bad.length ? '; ' + bad.slice(0, 4).join(', ') : '')); }

// 10 boats and bluff unchanged
{ const pin = JSON.parse(fs.readFileSync(path.join(KIT, 'checks/boats-and-bluff.pin.json'), 'utf8')), bad = [];
  for (const [rel, want] of Object.entries(pin.files)) if (!ex(rel) || H.sha(rd(rel)) !== want) bad.push(rel);
  const committed = JSON.parse(rd(BK.ART + '/StreetAndShore.bake.json').toString('utf8')).pieces;
  const piecesOk = H.sha(Buffer.from(JSON.stringify(committed))) === pin.manifestPiecesSha256 && committed.every(p => p.group !== 'Vehicles');
  check('boats and bluff unchanged: every sprite, meta, row and fixture, and their manifest entries, as pinned before the vehicles moved', !bad.length && piecesOk,
    Object.keys(pin.files).length + ' files' + (bad.length ? '; differ: ' + bad.slice(0, 4).join(', ') : '') + (piecesOk ? '' : '; the manifest’s entries differ')); }

console.log(lines.join('\n')); console.log((fails ? 'FAIL: ' + fails + ' check(s)' : 'PASS: all checks') + ' in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
process.exit(fails ? 1 : 0);
