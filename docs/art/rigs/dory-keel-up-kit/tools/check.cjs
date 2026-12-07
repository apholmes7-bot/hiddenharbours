#!/usr/bin/env node
/* The keel-up dory's checker: loads doryIsoRig.js then doryKeelUpRig.js the way the bake does (plain scripts, in order),
   runs the gates, compares the sidecar with what the rig says now, and writes the contact sheet.

     node docs/art/rigs/dory-keel-up-kit/tools/check.cjs            gates + sidecar compare (exit 1 on any failure)
     node docs/art/rigs/dory-keel-up-kit/tools/check.cjs --write    also rewrite the sidecar, the sheet and SHA256SUMS.txt

   Gates:
     parity    the prop's painter, fed the dory's own faces NOT turned over, in the dory's cell, covers exactly the
               pixels DoryIso.render covers at every dir (both with the KEY ring): same camera, same raster.
     rest      her rail meets the top of both cribs (within restTol_m) and no point of the hull is under minClear_m.
     palette   every pixel is a step of one of the prop's ramps: flat bands, nothing blended, no dither.
     ringless  the default render carries no KEY pixel; {outline:true} does (the A/B arm still works).
     repair    each new plank shows in at least one dir, and every dir shows new wood.
     stable    two renders of every dir are byte-identical (no hidden randomness).
     cell      one cell for all eight dirs, nothing painted on its edge row or column.
     edge      the depth-edge darkening takes exactly one ramp step (the edge pass alone, {despeckle:false}, against
               the same render with no edge pass), and no tone of the prop is near-black (under TUNABLES.minLum).
     lone      no pixel without a neighbour of its own colour (8-neighbour) and no 2 x 2 checker cell (two colours on
               the diagonals: a one-pixel diagonal line), by default and with the opt-in ground dressing; and no hole
               (one empty pixel inside her, which a sheet shows as a dot of backdrop): texture is never single pixels;
               the tufts are flat clumps of at least 2 x 2.
     boat      what was asked of her at the two baked views (P.VIEWS: the broadside and the three-quarter), on the
               views sheet's mid-green: no painted ground (no shade face, no grass pixel by default); her planking's
               two main tones at least BOAT.overGround_lum over the green; the turn of the bilge one tone step (her
               bottom's main tone one ramp step over her garboard's); each plank seam and her gunwale a band at least
               2 px thick (at BOAT.thickShare of their pixels, the rest is band ends); her keel batten, skeg and outer
               stem in sight; both cribs in sight, every course of each.
     sidecar   gameplay/prop.stp_whelps_dory_keel_up.gameplay.json is what gameplay() prints, rig hashes included.
     sheet     the contact sheet (eight dirs) and the views sheets (the two baked views at 1x and 4x on mid-green)
               are what the rig draws now.
     sums      SHA256SUMS.txt lists the kit's files as they are. */
'use strict';
const vm = require('vm'), fs = require('fs'), path = require('path'), zlib = require('zlib'), crypto = require('crypto');
const KIT = path.resolve(__dirname, '..'), RIGS = path.resolve(KIT, '..'), REPO = path.resolve(RIGS, '../../..');
const DORY_JS = path.join(RIGS, 'doryIsoRig.js'), RIG_JS = path.join(KIT, 'doryKeelUpRig.js');
const SIDECAR = path.join(KIT, 'gameplay', 'prop.stp_whelps_dory_keel_up.gameplay.json');
const SHEET = path.join(RIGS, 'previews', 'doryKeelUp.contact.png');
const VIEWS1 = path.join(RIGS, 'previews', 'doryKeelUp.views.png'), VIEWS4 = path.join(RIGS, 'previews', 'doryKeelUp.views4x.png');
const WRITE = process.argv.includes('--write');
const REST_TOL_M = 0.001, SHEET_GAP_PX = 2, SHEET_BG = [118, 128, 108];   // the sheet's own layout, not the prop's
const VIEW_BG = [84, 118, 60], VIEW_PAD_PX = 6;                            // the views sheets: a mid-green yard, 1x and 4x
const BOAT = { overGround_lum: 40, thickShare: 0.85, minCrib_px: 80 };     // the boat gate's bars

for (const f of [DORY_JS, RIG_JS]) vm.runInThisContext(fs.readFileSync(f, 'utf8'), { filename: f });
const D = globalThis.DoryIso, P = globalThis.DoryKeelUpIso;
const sha = (f) => crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const rel = (f) => path.relative(REPO, f).split(path.sep).join('/');
let fails = 0; const ok = (name, cond, msg) => { console.log((cond ? 'PASS ' : 'FAIL ') + name + (msg ? '  ' + msg : '')); if (!cond) fails++; };

// ---- parity -------------------------------------------------------------------------------------------------------
{
  const cell = { W: D.W, H: D.H, cx: D.pivot.x, cy: D.pivot.y }; let worst = 0;
  for (let d = 0; d < 8; d++) {
    const mine = P.toRGBA(P.paintFaces(D.faceList({}), d, { outline: true, holes: false }, cell, false)), theirs = D.render(d);
    let diff = 0; for (let i = 3; i < mine.length; i += 4) if ((mine[i] > 0) !== (theirs[i] > 0)) diff++;
    worst = Math.max(worst, diff);
  }
  ok('parity', worst === 0, 'worst dir differs on ' + worst + ' px of cover');
}
// ---- rest ---------------------------------------------------------------------------------------------------------
{
  const r = P.rest(), off = Math.max(...r.rail.map((c) => Math.abs(c.lowestRail_m - r.cribTop_m)));
  ok('rest', off <= REST_TOL_M && r.lowestHull_m >= P.TUNABLES.minClear_m,
    'pitch ' + r.pitchDeg + ' deg, lift ' + r.lift_m + ' m, rail off the crib tops by ' + off.toFixed(4) + ' m, lowest hull ' + r.lowestHull_m + ' m');
}
// ---- renders, once and again --------------------------------------------------------------------------------------
const R = [], R2 = [], RO = [];
for (let d = 0; d < 8; d++) { R.push(P.render(d)); R2.push(P.render(d)); RO.push(P.render(d, { outline: true })); }
const hex = (a, i) => '#' + [a[i], a[i + 1], a[i + 2]].map((c) => c.toString(16).padStart(2, '0')).join('');
{
  const M = P.MATS, legal = new Set();
  for (const k of Object.keys(M)) for (const c of M[k].ramp) legal.add(c.toLowerCase());
  let bad = 0, key = 0, keyO = 0, edge = 0; const K = P.KEY.toLowerCase();
  for (let d = 0; d < 8; d++) for (let i = 0; i < R[d].length; i += 4) {
    if (!R[d][i + 3]) { if (RO[d][i + 3] && hex(RO[d], i) === K) keyO++; continue; }
    const c = hex(R[d], i); if (!legal.has(c)) bad++; if (c === K) key++;
    const p = i / 4, x = p % P.W, y = (p / P.W) | 0; if (x === 0 || y === 0 || x === P.W - 1 || y === P.H - 1) edge++;
  }
  ok('palette', bad === 0, bad + ' px off the ramps');
  ok('ringless', key === 0 && keyO > 0, 'default KEY px ' + key + ', {outline:true} ring px ' + keyO);
  ok('cell', edge === 0, P.W + 'x' + P.H + ' pivot (' + P.pivot.x + ',' + P.pivot.y + '), ' + edge + ' px on the cell edge');
  let same = true; for (let d = 0; d < 8; d++) for (let i = 0; i < R[d].length; i++) if (R[d][i] !== R2[d][i]) { same = false; break; }
  ok('stable', same, 'eight dirs rendered twice');
}
// ---- edge and lone: one tone step, nothing near-black, no single pixels ---------------------------------------------
{
  const M = P.MATS, where = {}; for (const k of Object.keys(M)) M[k].ramp.forEach((c, i) => { (where[c.toLowerCase()] = where[c.toLowerCase()] || []).push([M[k].ramp, i]); });
  const lum = (a, i) => 0.2126 * a[i] + 0.7152 * a[i + 1] + 0.0722 * a[i + 2], E = P.TUNABLES.edge, steps = E.steps;
  let edged = 0, notOne = 0, dark = 0;
  for (let d = 0; d < 8; d++) {
    const A = P.render(d, { despeckle: false }); E.steps = 0; const B = P.render(d, { despeckle: false }); E.steps = steps;
    for (let i = 0; i < A.length; i += 4) { if (!A[i + 3]) continue; const a = hex(A, i), b = hex(B, i); if (a === b) continue; edged++;
      if (!(where[b] || []).some(([r, k]) => k >= steps && r[k - steps].toLowerCase() === a)) notOne++; }
    for (const img of [R[d], P.render(d, { ground: true })]) for (let i = 0; i < img.length; i += 4) if (img[i + 3] && lum(img, i) < P.TUNABLES.minLum) dark++;
  }
  ok('edge', steps === 1 && notOne === 0 && dark === 0, edged + ' edge px over the eight dirs, ' + notOne + ' not exactly one step down; ' + dark + ' px under luminance ' + P.TUNABLES.minLum);
  const N8 = [[1, 0], [-1, 0], [0, 1], [0, -1], [1, 1], [1, -1], [-1, 1], [-1, -1]], lone = (img) => { let n = 0;
    for (let y = 0; y < P.H; y++) for (let x = 0; x < P.W; x++) { const i = (y * P.W + x) * 4; if (!img[i + 3]) continue; const c = hex(img, i);
      if (!N8.some(([dx, dy]) => { const nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= P.W || ny >= P.H) return false; const j = (ny * P.W + nx) * 4; return img[j + 3] && hex(img, j) === c; })) n++; }
    return n; };
  const checker = (img) => { let n = 0; for (let y = 0; y + 1 < P.H; y++) for (let x = 0; x + 1 < P.W; x++) {
      const a = (y * P.W + x) * 4, b = a + 4, c = a + P.W * 4, d = c + 4; if (!img[a + 3] || !img[b + 3] || !img[c + 3] || !img[d + 3]) continue;
      if (hex(img, a) === hex(img, d) && hex(img, b) === hex(img, c) && hex(img, a) !== hex(img, b)) n++; } return n; };
  const holes = (img) => { let n = 0; for (let y = 1; y + 1 < P.H; y++) for (let x = 1; x + 1 < P.W; x++) { const i = (y * P.W + x) * 4; if (img[i + 3]) continue;
      if (img[i - 4 + 3] && img[i + 4 + 3] && img[i - P.W * 4 + 3] && img[i + P.W * 4 + 3]) n++; } return n; };
  const RG = []; for (let d = 0; d < 8; d++) RG.push(P.render(d, { ground: true }));
  const lg = R.map(lone), lh = RG.map(lone), cg = R.map(checker), ch = RG.map(checker), hg = R.map(holes);
  ok('lone', [lg, lh, cg, ch, hg].every((a) => a.every((n) => n === 0)), 'lone px per dir ' + lg.join(' ') + ' (default), ' + lh.join(' ') +
    ' (with the opt-in ground dressing); checker cells ' + cg.join(' ') + ' / ' + ch.join(' ') + '; holes ' + hg.join(' '));
}
// ---- repair: each new plank painted alone (the others back in her own wood), counted at every dir --------------------
{
  const fresh = new Set(P.RAMPS.FRESH.map((c) => c.toLowerCase())), count = (rgba) => { let n = 0; for (let i = 0; i < rgba.length; i += 4) if (rgba[i + 3] && fresh.has(hex(rgba, i))) n++; return n; };
  const perDir = R.map(count), cell = { W: P.W, H: P.H, cx: P.pivot.x, cy: P.pivot.y };
  const perPlank = P.TUNABLES.fresh.map((pl, k) => {
    const faces = P.faceList({}).map((f) => (f.part === 'fresh' && f.plank !== k) ? Object.assign({}, f, { mat: 'paint' }) : f);
    const px = []; for (let d = 0; d < 8; d++) px.push(count(P.toRGBA(P.paintFaces(faces, d, {}, cell, false)))); return px;
  });
  perPlank.forEach((px, k) => console.log('      plank ' + k + ' (' + P.TUNABLES.fresh[k].note + '): px per dir ' + px.join(' ')));
  ok('repair', perDir.every((n) => n > 0) && perPlank.every((px) => px.some((n) => n > 0)), 'new-wood px per dir ' + perDir.join(' '));
}
// ---- boat: what was asked of her at the two baked views, on the views sheets' mid-green ------------------------------
const VIEW_DIRS = [P.VIEWS.broadside, P.VIEWS.threeQuarter];
{
  const G = new Set(P.RAMPS.GRASS.map((c) => c.toLowerCase())), cell = { W: P.W, H: P.H, cx: P.pivot.x, cy: P.pivot.y }, F0 = P.faceList({});
  const lumHex = (c) => 0.2126 * parseInt(c.slice(1, 3), 16) + 0.7152 * parseInt(c.slice(3, 5), 16) + 0.0722 * parseInt(c.slice(5, 7), 16);
  const bgLum = 0.2126 * VIEW_BG[0] + 0.7152 * VIEW_BG[1] + 0.0722 * VIEW_BG[2], ramp = P.MATS.paint.ramp.map((c) => c.toLowerCase());
  // the pixels a set of faces wins in the full render (those faces painted in the grass ramp, which nothing else uses)
  const mask = (d, pick) => { const img = P.toRGBA(P.paintFaces(F0.map((f) => pick(f) ? Object.assign({}, f, { mat: 'grass' }) : f), d, {}, cell, false));
    const m = new Uint8Array(P.W * P.H); let n = 0; for (let i = 0; i < m.length; i++) if (img[i * 4 + 3] && G.has(hex(img, i * 4))) { m[i] = 1; n++; } return { m, n }; };
  // a band's thickness at each of its pixels: the shorter of its runs through that pixel down the column and along the row
  const thick = (m) => { let n = 0, ok2 = 0; for (let y = 0; y < P.H; y++) for (let x = 0; x < P.W; x++) { if (!m[y * P.W + x]) continue; n++;
      let v = 1; for (let k = y - 1; k >= 0 && m[k * P.W + x]; k--) v++; for (let k = y + 1; k < P.H && m[k * P.W + x]; k++) v++;
      let h = 1; for (let k = x - 1; k >= 0 && m[y * P.W + k]; k--) h++; for (let k = x + 1; k < P.W && m[y * P.W + k]; k++) h++;
      if (Math.min(v, h) >= 2) ok2++; } return n ? ok2 / n : 0; };
  const mode = (img, m) => { const c = {}; for (let i = 0; i < m.length; i++) if (m[i]) { const h = hex(img, i * 4); c[h] = (c[h] || 0) + 1; } return Object.entries(c).sort((a, b) => b[1] - a[1]).map((e) => e[0]); };
  let good = !F0.some((f) => f.part === 'shade'); const notes = [];
  for (const d of VIEW_DIRS) {
    const img = R[d]; let grass = 0; for (let i = 0; i < img.length; i += 4) if (img[i + 3] && G.has(hex(img, i))) grass++;
    const plank = mask(d, (f) => f.mat === 'paint' && f.skin), tones = mode(img, plank.m).slice(0, 2), over = Math.min(...tones.map(lumHex)) - bgLum;
    const bot = mode(img, mask(d, (f) => f.mat === 'paint' && f.skin === 'bottom').m)[0], gar = mode(img, mask(d, (f) => f.mat === 'paint' && f.skin === 'garboard').m)[0];
    const bilge = ramp.indexOf(bot) - ramp.indexOf(gar);
    const seams = [1, 2].map((k) => thick(mask(d, (f) => f.seam === k).m)), gun = thick(mask(d, (f) => f.part === 'gunwale' || (f.mat === 'trim' && f.b === -1.3)).m);
    const keel = mask(d, (f) => f.part === 'keel').n, stem = mask(d, (f) => f.part === 'stem').n;
    const cribs = P.TUNABLES.cribs.map((c) => { const all = mask(d, (f) => f.crib === c.id).n, per = P.TUNABLES.crib.courses.map((_, k) => mask(d, (f) => f.crib === c.id && f.course === k).n); return { id: c.id, all, per }; });
    const pass = grass === 0 && over >= BOAT.overGround_lum && bilge === 1 && seams.concat(gun).every((t) => t >= BOAT.thickShare) && keel > 0 && stem > 0 &&
      cribs.every((c) => c.all >= BOAT.minCrib_px && c.per.every((n) => n > 0));
    good = good && pass;
    notes.push('dir ' + d + (pass ? '' : ' FAILS') + ': grass px ' + grass + '; planking ' + tones.join(' ') + ' at +' + over.toFixed(0) + ' lum over the green; bilge ' + bilge + ' step (' + bot + ' over ' + gar + ')' +
      '; seams >= 2 px at ' + seams.map((t) => (100 * t).toFixed(0) + '%').join(', ') + ', gunwale ' + (100 * gun).toFixed(0) + '%; keel px ' + keel + ', stem px ' + stem +
      '; cribs ' + cribs.map((c) => c.id + ' ' + c.all + ' px (courses ' + c.per.join('/') + ')').join(', '));
  }
  for (const n of notes) console.log('      ' + n);
  ok('boat', good, 'views ' + VIEW_DIRS.join(' and ') + ' (use ' + P.VIEWS.use + '), on mid-green rgb(' + VIEW_BG.join(',') + ')');
}
// ---- sidecar ------------------------------------------------------------------------------------------------------
const doc = Object.assign({ derivedFromRigSha256: sha(RIG_JS), sourceRigSha256: { [rel(DORY_JS)]: sha(DORY_JS) } }, P.gameplay());
const text = JSON.stringify(doc, null, 2) + '\n';
if (WRITE) { fs.mkdirSync(path.dirname(SIDECAR), { recursive: true }); fs.writeFileSync(SIDECAR, text); }
ok('sidecar', fs.existsSync(SIDECAR) && fs.readFileSync(SIDECAR, 'utf8') === text, rel(SIDECAR));

// ---- the contact sheet: eight dirs in a row, 1 art pixel = 1 png pixel, on a flat backdrop -------------------------
function png(w, h, rgba) {
  const raw = Buffer.alloc((w * 4 + 1) * h); for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); }
  const crcT = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crcT[n] = c >>> 0; }
  const crc = (b) => { let c = 0xffffffff; for (const x of b) c = crcT[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
  const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
  const ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6; ih[10] = 0; ih[11] = 0; ih[12] = 0;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}
function sheet(cells, cw, ch) {
  const w = cells.length * cw + (cells.length + 1) * SHEET_GAP_PX, h = ch + 2 * SHEET_GAP_PX, out = new Uint8ClampedArray(w * h * 4);
  for (let i = 0; i < w * h; i++) { out[i * 4] = SHEET_BG[0]; out[i * 4 + 1] = SHEET_BG[1]; out[i * 4 + 2] = SHEET_BG[2]; out[i * 4 + 3] = 255; }
  cells.forEach((c, k) => { const ox = SHEET_GAP_PX + k * (cw + SHEET_GAP_PX), oy = SHEET_GAP_PX;
    for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const s = (y * cw + x) * 4; if (!c[s + 3]) continue; const o = ((oy + y) * w + ox + x) * 4; out[o] = c[s]; out[o + 1] = c[s + 1]; out[o + 2] = c[s + 2]; } });
  return { w, h, rgba: out };
}
const S = sheet(R, P.W, P.H), bytes = png(S.w, S.h, S.rgba);
// the views sheets: the two baked views, each trimmed to what it paints and padded, side by side on the mid-green
function views(scale) {
  const cut = VIEW_DIRS.map((d) => { const r = R[d]; let x0 = P.W, x1 = -1, y0 = P.H, y1 = -1;
    for (let y = 0; y < P.H; y++) for (let x = 0; x < P.W; x++) if (r[(y * P.W + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
    return { r, x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1 }; });
  const w1 = cut.reduce((a, c) => a + c.w + VIEW_PAD_PX, VIEW_PAD_PX), h1 = Math.max(...cut.map((c) => c.h)) + 2 * VIEW_PAD_PX, w = w1 * scale, h = h1 * scale, out = new Uint8ClampedArray(w * h * 4);
  for (let i = 0; i < w * h; i++) { out[i * 4] = VIEW_BG[0]; out[i * 4 + 1] = VIEW_BG[1]; out[i * 4 + 2] = VIEW_BG[2]; out[i * 4 + 3] = 255; }
  let ox = VIEW_PAD_PX; for (const c of cut) { const oy = VIEW_PAD_PX + (h1 - 2 * VIEW_PAD_PX - c.h);   // standing on one ground line
    for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const s = ((c.y0 + y) * P.W + c.x0 + x) * 4; if (!c.r[s + 3]) continue;
      for (let v = 0; v < scale; v++) for (let u = 0; u < scale; u++) { const o = (((oy + y) * scale + v) * w + (ox + x) * scale + u) * 4; out[o] = c.r[s]; out[o + 1] = c.r[s + 1]; out[o + 2] = c.r[s + 2]; } }
    ox += c.w + VIEW_PAD_PX; }
  return { w, h, bytes: png(w, h, out) };
}
const V1 = views(1), V4 = views(4);
if (WRITE) { fs.mkdirSync(path.dirname(SHEET), { recursive: true }); fs.writeFileSync(SHEET, bytes); fs.writeFileSync(VIEWS1, V1.bytes); fs.writeFileSync(VIEWS4, V4.bytes); }
const same = (f, b) => fs.existsSync(f) && Buffer.compare(fs.readFileSync(f), b) === 0;
ok('sheet', same(SHEET, bytes) && same(VIEWS1, V1.bytes) && same(VIEWS4, V4.bytes), rel(SHEET) + ' (' + S.w + 'x' + S.h + ', dirs 0..7 left to right); ' +
  rel(VIEWS1) + ' (' + V1.w + 'x' + V1.h + ') and ' + rel(VIEWS4) + ' (' + V4.w + 'x' + V4.h + '): dirs ' + VIEW_DIRS.join(', ') + ' on mid-green');

// ---- the kit's own checksums ---------------------------------------------------------------------------------------
{
  const files = [RIG_JS, SIDECAR, path.join(KIT, 'tools', 'check.cjs'), path.join(KIT, 'README.md')].filter((f) => fs.existsSync(f));
  const sums = files.map((f) => sha(f) + '  ' + path.relative(KIT, f).split(path.sep).join('/')).join('\n') + '\n', at = path.join(KIT, 'SHA256SUMS.txt');
  if (WRITE) fs.writeFileSync(at, sums);
  ok('sums', fs.existsSync(at) && fs.readFileSync(at, 'utf8') === sums, rel(at));
}
console.log(fails ? fails + ' gate(s) failed' : 'all gates pass');
process.exit(fails ? 1 : 0);
