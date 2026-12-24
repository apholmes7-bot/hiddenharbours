'use strict';
/* check-kit.cjs: the look rules and the delivery rules, checked mechanically on what the bake wrote. Node 18+, built-ins only.
     node docs/art/rigs/nmc-work-vehicles-kit/checks/check-kit.cjs        exits 1 on any FAIL
   1  re-bake: the bake, run in memory, gives every committed file byte for byte (the pictures, vehicles.data.json, sources.json)
   2  pixels: each picture's size is the data's; alpha only 0 or 255; no keyline colour (#1a1c22, #101d21); no dark outline round the
      silhouette (the owner's rule 2: under 5% of any picture's edge pixels darker than the pixel inside them)
   3  noise: no lone pixel (four neighbours one other colour) and no 2 x 2 checker inside one face (the render's own faces); no stepped
      band (four pixels in a line inside one face, each a different colour from the last: a gradient or dither); and, on the written
      pictures, no one-pixel line, speck or crack anywhere, inside the silhouette or along it, and no one-pixel limb (the owner's
      rule 1: a shape is two pixels or larger; lib/look.cjs slivers(), clear counted as a colour)
   4  size: each picture's width is the body's width (facing n, s) or length (facing e, w) times 32, less 6 px, plus 20 px
   5  wheels: in every side facing (e, w) the body hides the top of each wheel: the tyre shows at most 80% of its height (the owner's
      rule 3: wheels partly hidden by the body, never a flat side view on full round wheels)
   6  data: every body has a full entry in vehicles.data.json with the street and shore kit's field names (sizes, wheelbase, wheel,
      style, era, two paints in hex, four pictures each, a parked spot), its numbers the scripts'; the tractor and forklift add the
      wheel radius per axle and which axle steers (the forklift's rear, the tractor's front), the mast's travel, the fork heel point
      and blade length, the seat; the pallet has its boards, stringers and fork pockets; each parked spot on main reads back from its
      key scene with the same At, Z and Dir (a proposed spot is marked so)
   7  reference only: no picture, meta, row or fixture of this kit anywhere under Assets/
   8  words and LFS: "bucket", never "pail"; PNGs are LFS-tracked by .gitattributes; every picture is LFS by git check-attr */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..'), H = require(KIT + '/lib/host.cjs'), BK = require(KIT + '/bake.cjs'), LOOK = require(KIT + '/lib/look.cjs');
const ROOT = H.ROOT, rd = (rel) => fs.readFileSync(path.join(ROOT, rel)), ex = (rel) => fs.existsSync(path.join(ROOT, rel));
const lines = []; let fails = 0;
const check = (name, ok, detail) => { lines.push((ok ? 'PASS ' : 'FAIL ') + name + (detail ? '  (' + detail + ')' : '')); if (!ok) fails++; };
const t0 = Date.now(), B = BK.bake(ROOT), ctx = B.ctx, WV = ctx.NmcWorkVehicles;

// 1 re-bake
{ const bad = []; for (const [rel, buf] of B.files) if (!ex(rel) || !rd(rel).equals(buf)) bad.push(rel);
  check('re-bake gives every committed file byte for byte', !bad.length, B.files.size + ' files' + (bad.length ? '; differ: ' + bad.slice(0, 6).join(', ') + (bad.length > 6 ? ' ...' : '') : '')); }

// the pictures, as the data lists them
const VD = JSON.parse(rd(BK.VDATA).toString('utf8')), pics = [];
for (const v of VD.vehicles) for (const pt of v.paints) for (const s of pt.pictures) pics.push({ rel: BK.REF + '/' + s.file, w: s.w, h: s.h, facing: s.facing, across: s.facing === 'n' || s.facing === 's' ? v.widthM : v.lengthM });
for (const pt of VD.pallet.paints) for (const s of pt.pictures) pics.push({ rel: BK.PREF + '/' + s.file, w: s.w, h: s.h, facing: s.facing, across: s.facing === 'n' || s.facing === 's' ? VD.pallet.widthM : VD.pallet.lengthM });
const imgs = new Map(); for (const s of pics) if (ex(s.rel)) imgs.set(s.rel, H.unpng(rd(s.rel)));

// 2 pixels
const KEYLINE = new Set([0x1a1c22, 0x101d21]), lumOf = (a, i) => 0.299 * a[i] + 0.587 * a[i + 1] + 0.114 * a[i + 2];
{ let partial = 0, keyl = 0, worstRing = 0, worstRel = ''; const sizeBad = [];
  for (const s of pics) { const im = imgs.get(s.rel); if (!im) { sizeBad.push(s.rel + ' missing'); continue; } const a = im.rgba, W = im.w, Hh = im.h; if (W !== s.w || Hh !== s.h) sizeBad.push(s.rel);
    let edge = 0, ring = 0;
    for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) { const i = (y * W + x) * 4; if (a[i + 3] !== 0 && a[i + 3] !== 255) partial++; if (!a[i + 3]) continue;
      if (KEYLINE.has(a[i] << 16 | a[i + 1] << 8 | a[i + 2])) keyl++;
      for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const ox = x + dx, oy = y + dy, out = ox < 0 || oy < 0 || ox >= W || oy >= Hh || !a[(oy * W + ox) * 4 + 3]; if (!out) continue;
        const ix = x - dx, iy = y - dy; edge++; if (ix >= 0 && iy >= 0 && ix < W && iy < Hh && a[(iy * W + ix) * 4 + 3] && lumOf(a, (iy * W + ix) * 4) - lumOf(a, i) > 24) ring++; break; } }
    const f = edge ? ring / edge : 0; if (f > worstRing) { worstRing = f; worstRel = s.rel; } }
  check('picture sizes are the data’s', !sizeBad.length && pics.length === 40, pics.length + ' pictures' + (sizeBad.length ? '; ' + sizeBad.slice(0, 4).join(', ') : ''));
  check('alpha only 0 or 255', !partial, partial + ' partial pixels');
  check('no keyline colour (#1a1c22, #101d21)', !keyl, keyl + ' pixels');
  check('no dark outline (silhouette pixels darker than the pixel inside them by more than 24: under 5% of any edge)', worstRing < 0.05, 'worst ' + (100 * worstRing).toFixed(1) + '% in ' + path.basename(worstRel)); }

// 3 noise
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
  for (const p of P) for (const f of p.facings) { const s = BK.shot(ctx, p, BK.FACE[f]), a = s.rgba;
    const r = noise(s.w, s.h, (i) => a[i * 4 + 3] ? (a[i * 4] << 16 | a[i * 4 + 1] << 8 | a[i * 4 + 2]) : -1, (i) => s.surf[i] < 0 ? null : s.surf[i]);
    for (const k in tot) tot[k] += r[k]; if (r.lone || r.checker || r.band) where.push(BK.spriteName(p, f) + ' ' + JSON.stringify(r)); }
  check('no lone pixel inside a face', !tot.lone, tot.lone + ' pixels' + (where.length ? '; ' + where.slice(0, 3).join('; ') : ''));
  check('no 2 x 2 checker inside a face (dither)', !tot.checker, tot.checker + ' blocks');
  check('no stepped band inside a face (gradient)', !tot.band, tot.band + ' runs');
  let inside = 0, limb = 0, crack = 0; const thin = [];
  for (const sp of pics) { const im = imgs.get(sp.rel); if (!im) continue; const r = LOOK.slivers(im); inside += r.inside; limb += r.limb;
    const a = im.rgba, W = im.w, Hh = im.h, op = (x, y) => x >= 0 && y >= 0 && x < W && y < Hh && a[(y * W + x) * 4 + 3] > 0; let c = 0;
    for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) if (!op(x, y) && ((op(x - 1, y) && op(x + 1, y)) || (op(x, y - 1) && op(x, y + 1)))) c++;
    crack += c; if (r.inside || r.limb || c) thin.push(path.basename(sp.rel) + ' ' + r.inside + '/' + r.limb + '/' + c); }
  check('no one-pixel line or speck, inside the silhouette or along it (shapes two pixels or larger)', !inside, inside + ' pixels' + (thin.length ? '; ' + thin.slice(0, 3).join(', ') : ''));
  check('no one-pixel limb (a line one pixel wide with clear both sides)', !limb, limb + ' pixels');
  check('no one-pixel crack (a clear pixel between two opaque ones, across or down)', !crack, crack + ' pixels'); }

// 4 size
{ const bad = [];
  for (const s of pics) { const want = s.across * BK.PPU; if (s.w < want - 6 || s.w > want + 20) bad.push(path.basename(s.rel) + ' ' + s.w + ' px for ' + s.across.toFixed(2) + ' m'); }
  check('picture widths are the width or length in metres times 32 (-6 / +20 px)', !bad.length, pics.length + ' pictures' + (bad.length ? '; ' + bad.slice(0, 4).join(', ') : '')); }

// 5 wheels: the body hides the top of each wheel in a side view
{ const bad = []; let n = 0, worst = 0; const cosE = Math.cos(BK.ELEV * Math.PI / 180);
  for (const [kind, base, paints] of BK.VEH) { const S = WV.VEHICLES[kind], T = WV.WORK[kind];
    const axles = S ? S.axles.map(an => ({ n: an, R: S.R, out: S.W / 2 })) : T.axles.map(a => ({ n: a.n, R: a.R, out: a.half })), sinE = Math.sin(BK.ELEV * Math.PI / 180);
    for (const f of ['e', 'w']) { const r = ctx.NmcStores.render(kind, BK.FACE[f], { sky: ctx.WeatherSky.at(BK.DAY), weather: 0, paint: paints[0] }), TG = r.fr.mdl.TAGS, gb = r.fr.gb;
      // the axle's column on screen: the nose (-n) points east in facing e, so x = pivot - n x 32 there, + n x 32 in facing w
      // the near wheel only: rows from its ground line (the pivot's, plus its outer face's offset toward the camera) up by its height
      for (const a of axles) { const xc = r.px + (f === 'e' ? -a.n : a.n) * BK.PPU, half = a.R * BK.PPU * 0.9, full = 2 * a.R * cosE * BK.PPU, yg = r.py + a.out * sinE * BK.PPU; let y0 = 1e9, y1 = -1;
        for (let y = 0; y < r.h; y++) for (let x = Math.max(0, Math.round(xc - half)); x <= Math.min(r.w - 1, Math.round(xc + half)); x++) { const i = y * r.w + x;
          if (gb.a[i] && TG[gb.tg[i]] === 'wheel' && y >= yg - full - 2 && y <= yg + 2) { y0 = Math.min(y0, y); y1 = Math.max(y1, y); } }
        if (y1 < 0) { bad.push(base + '_' + f + ' no wheel at ' + a.n); continue; }
        const frac = (y1 - y0 + 1) / full; n++; worst = Math.max(worst, frac); if (frac > 0.8) bad.push(base + '_' + f + ' axle ' + a.n + ' ' + (100 * frac).toFixed(0) + '%'); } } }
  check('side facings: the body hides the top of every wheel (the tyre shows at most 80% of its height)', !bad.length && n === 16, n + ' wheels, the most shown ' + (100 * worst).toFixed(0) + '%' + (bad.length ? '; ' + bad.slice(0, 4).join(', ') : '')); }

// 6 data
const hex = (h) => /^#[0-9a-f]{6}$/.test(h), num = (x) => typeof x === 'number' && isFinite(x), near = (a, b) => num(a) && Math.abs(a - b) < 1e-9;
const rows = new Map(); const row = (scene, id) => { const k = scene + ' ' + id; if (rows.has(k)) return rows.get(k);
  const f = 'Assets/_Project/Data/KeyScenes/KeyScene_' + scene.replace(/^keyscene\./, '') + '.asset'; let r = null;
  if (ex(f)) { const b = rd(f).toString('utf8').split('\n  - Id: ').find(x => x.split('\n')[0].trim() === id);
    if (b) { const g = (k) => (new RegExp('^    ' + k + ': (.*)$', 'm').exec(b) || [])[1], at = /\{x: (-?[0-9.]+), y: (-?[0-9.]+)\}/.exec(g('At') || '');
      r = { x: at && +at[1], y: at && +at[2], z: +g('Z'), dir: +g('Dir') }; } }
  rows.set(k, r); return r; };
const paintsOk = (tag, list, ramps, dir, glassWanted, bad) => {
  if (!Array.isArray(list) || list.length !== 2 || ramps.length !== 2) { bad.push(tag + 'paints'); return; }
  list.forEach((pt, i) => { const want = ['paint', 'body', 'trim', 'glass', 'ramps', 'rampHex', 'pictures']; if (want.some(k => !(k in pt))) bad.push(tag + 'paint fields ' + pt.paint);
    if (!hex(pt.body) || (pt.trim !== null && !hex(pt.trim)) || (glassWanted ? !hex(pt.glass) : pt.glass !== null)) bad.push(tag + 'paint hex ' + pt.paint);
    if (pt.body !== ctx.NmcStores.RAMP[ramps[i]][3]) bad.push(tag + 'paint ' + pt.paint + ' is not its ramp');
    if (!Array.isArray(pt.pictures) || pt.pictures.map(s => s.facing).join('') !== 'nesw' || !pt.pictures.every(s => ex(dir + '/' + s.file) && Array.isArray(s.pivotPx))) bad.push(tag + 'pictures ' + pt.paint); }); };
{ const bad = [], FIELDS = ['kind', 'name', 'label', 'style', 'era', 'lengthM', 'widthM', 'heightM', 'roofM', 'wheelbaseM', 'axlesM', 'wheelDiameterM', 'paints', 'parked'];
  for (const [kind, base, paints, , glass] of BK.VEH) { const v = VD.vehicles.find(e => e.kind === kind), S = WV.VEHICLES[kind], T = WV.WORK[kind], tag = base + ': ';
    if (!v) { bad.push(tag + 'no entry'); continue; }
    for (const k of FIELDS) if (!(k in v)) bad.push(tag + 'no ' + k);
    for (const k of ['lengthM', 'widthM', 'heightM', 'roofM', 'wheelbaseM']) if (!num(v[k]) || v[k] <= 0) bad.push(tag + k);
    for (const k of ['style', 'era', 'label']) if (typeof v[k] !== 'string' || !v[k].trim()) bad.push(tag + k);
    if (S) { if (v.lengthM !== S.L || v.widthM !== S.W || !near(v.wheelbaseM, Math.round((S.axles[1] - S.axles[0]) * 1000) / 1000) || !near(v.wheelDiameterM, Math.round(2 * S.R * 1000) / 1000)) bad.push(tag + 'numbers are not vehicles.js’s'); }
    else { const [fa, ra] = T.axles, ax = v.axles;
      if (v.lengthM !== T.L || v.widthM !== T.W || !near(v.wheelbaseM, Math.round((ra.n - fa.n) * 1000) / 1000) || !num(v.wheelDiameterM.front) || !num(v.wheelDiameterM.rear)) bad.push(tag + 'numbers are not work.js’s');
      if (!Array.isArray(ax) || ax.length !== 2 || !ax.every(a => num(a.forwardM) && num(a.wheelRadiusM) && a.wheelRadiusM > 0 && num(a.trackM) && typeof a.steers === 'boolean' && typeof a.drives === 'boolean')) bad.push(tag + 'axles');
      else { if (ax[0].wheelRadiusM !== fa.R || ax[1].wheelRadiusM !== ra.R) bad.push(tag + 'wheel radii are not work.js’s');
        if (ax.filter(a => a.steers).length !== 1 || ax.find(a => a.steers).axle !== (kind === 'wvForklift' ? 'rear' : 'front')) bad.push(tag + 'steering axle'); }
      const m = v.mast; if (!m || !num(m.forkLoweredM) || !num(m.forkRaisedM) || !(m.forkRaisedM > m.forkLoweredM) || !near(m.travelM, Math.round((m.forkRaisedM - m.forkLoweredM) * 1000) / 1000) || typeof m.kind !== 'string') bad.push(tag + 'mast travel');
      const fk = v.forks, P3 = (q) => q && num(q.forwardM) && num(q.rightM) && num(q.upM);
      if (!fk || !P3(fk.heelM) || !P3(fk.tipM) || fk.bladeLengthM !== T.forks.blade || !near(fk.heelM.forwardM - fk.tipM.forwardM, -fk.bladeLengthM) || !num(fk.centresM)) bad.push(tag + 'forks heel and blade');
      if (!P3(v.seatM)) bad.push(tag + 'seat');
      if (!num(v.capacityKg) || !num(v.loadCentreM)) bad.push(tag + 'capacity'); }
    paintsOk(tag, v.paints, paints, BK.REF, !!glass, bad);
    const P = v.parked;
    if (!P || typeof P.scene !== 'string' || !(typeof P.row === 'string' || (P.row === null && P.proposed === true)) || !num(P.atM && P.atM.x) || !num(P.atM && P.atM.y) || !num(P.zM) || !(P.dir >= 0 && P.dir <= 7) || typeof P.proposed !== 'boolean') { bad.push(tag + 'parked spot'); continue; }
    if (!P.proposed) { const r = row(P.scene, P.row);
      if (!r) bad.push(tag + P.row + ' not in ' + P.scene);
      else if (Math.abs(r.x - P.atM.x) > 1e-6 || Math.abs(r.y - P.atM.y) > 1e-6 || Math.abs(r.z - P.zM) > 1e-6 || r.dir !== P.dir) bad.push(tag + P.row + ' moved in the key scene'); } }
  check('every body has a full data entry (the street and shore kit’s fields; the tractor and forklift: wheel radius per axle, the steering axle, mast travel, fork heel and blade, seat; a parked spot read back from its key scene)', !bad.length && VD.vehicles.length === BK.VEH.length,
    VD.vehicles.length + ' bodies, ' + VD.vehicles.filter(v => v.parked && !v.parked.proposed).length + ' spots on main' + (bad.length ? '; ' + bad.slice(0, 4).join(', ') : ''));
  const pl = VD.pallet, PL = WV.PALLET, pb = [], fp = pl && pl.forkPockets;
  if (!pl) pb.push('no pallet');
  else { if (pl.lengthM !== 1.219 || pl.widthM !== 1.016 || !near(pl.heightM, Math.round(PL.H * 1000) / 1000)) pb.push('size is not 48 x 40 in');
    if (!pl.stringers || pl.stringers.count !== 3 || pl.stringers.centresAcrossM.length !== 3) pb.push('stringers');
    if (!pl.deckBoards || pl.deckBoards.top.count !== 7 || pl.deckBoards.top.spansAlongM.length !== 7 || pl.deckBoards.bottom.count !== 5 || pl.deckBoards.bottom.spansAlongM.length !== 5) pb.push('deck boards');
    if (!fp || !fp.ends || fp.ends.count !== 2 || !num(fp.ends.widthM) || !num(fp.ends.heightM) || fp.ends.centresAcrossM.length !== 2) pb.push('end pockets');
    if (!fp || !fp.sides || fp.sides.count !== 2 || fp.sides.lengthM !== PL.notch.len || fp.sides.heightM !== PL.notch.depth || fp.sides.centresAlongM.length !== 2) pb.push('side notches');
    // a fork through a side notch passes between the bottom boards, and the notch leaves the stringer standing above it
    if (fp && fp.sides) for (const c of fp.sides.centresAlongM) { const a = c - fp.sides.lengthM / 2, b = c + fp.sides.lengthM / 2; if (pl.deckBoards.bottom.spansAlongM.some(([n0, n1]) => n1 > a + 6e-4 && n0 < b - 6e-4)) pb.push('a bottom board blocks the notch at ' + c); }   // the data rounds to the millimetre
    if (fp && fp.sides && !(fp.sides.heightM < pl.stringers.heightM)) pb.push('notch deeper than the stringer');
    paintsOk('pallet: ', pl.paints, BK.PALLET[2], BK.PREF, false, pb); }
  check('the pallet has a full data entry (48 x 40 in, three stringers, seven top and five bottom boards, fork pockets: two full openings at the ends, two notches in the sides, clear of the bottom boards)', !pb.length, pb.length ? pb.slice(0, 4).join(', ') : 'pockets ' + (fp ? fp.ends.widthM + ' x ' + fp.ends.heightM + ' m at the ends, ' + fp.sides.lengthM + ' x ' + fp.sides.heightM + ' m notches' : '')); }

// 7 reference only
{ const walk = (d) => fs.readdirSync(d, { withFileTypes: true }).flatMap(e => e.isDirectory() ? [path.join(d, e.name) + '/', ...walk(path.join(d, e.name))] : [path.join(d, e.name)]);
  const names = new Set(pics.map(s => path.basename(s.rel, '.png')));
  const stray = walk(path.join(ROOT, 'Assets')).map(f => path.relative(ROOT, f)).filter(f => names.has(path.basename(f).replace(/\.png(\.meta)?$/, '')) || /nmc[-_]work[-_]vehicles|NmcWorkVehicles/.test(f));
  check('no picture, meta, row or fixture of this kit under Assets/ (reference only)', !stray.length, stray.length ? stray.slice(0, 4).join(', ') : 'none'); }

// 8 words and LFS
{ const texts = [...BK.SCRIPTS.map(f => path.join(KIT, f)), path.join(KIT, 'README.md'), path.join(__filename), path.join(KIT, 'review/contact-sheet.cjs'), path.join(ROOT, BK.VDATA)].filter(f => fs.existsSync(f));
  const hits = texts.filter(f => /\bpails?\b/i.test(fs.readFileSync(f, 'utf8').replace(/never "pail"|"pail"/g, '')));
  check('"bucket", never "pail"', !hits.length, hits.map(f => path.basename(f)).join(', '));
  const ga = rd('.gitattributes').toString('utf8'); check('PNGs are LFS-tracked by .gitattributes', /^\*\.png\s+(.*\s)?(lfs|filter=lfs)(\s|$)/m.test(ga), 'the [attr]lfs macro on *.png');
  const cp = require('child_process').spawnSync('git', ['check-attr', 'filter', '--', ...pics.map(s => s.rel)], { cwd: ROOT, encoding: 'utf8' });
  const notLfs = cp.status === 0 ? cp.stdout.split('\n').filter(l => l && !/: filter: lfs$/.test(l)) : ['git check-attr failed'];
  check('every picture is LFS (git check-attr filter)', !notLfs.length && pics.length === 40, pics.length + ' pictures' + (notLfs.length ? '; ' + notLfs.slice(0, 3).join(', ') : '')); }

console.log(lines.join('\n')); console.log((fails ? 'FAIL: ' + fails + ' check(s)' : 'PASS: all checks') + ' in ' + ((Date.now() - t0) / 1000).toFixed(1) + ' s');
process.exit(fails ? 1 : 0);
