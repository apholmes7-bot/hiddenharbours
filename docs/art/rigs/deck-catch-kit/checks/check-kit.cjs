'use strict';
/* check-kit.cjs: proves the deck-catch kit's look rules and wiring mechanically. Exit 0 = every check passed.
     node docs/art/rigs/deck-catch-kit/checks/check-kit.cjs
   Node 18+, built-ins only. It re-runs the bake in memory (bake.cjs build()) and holds every file on disk to it byte for
   byte, then reads every committed picture back and checks it: binary alpha, no outline colours, no dark one-pixel ring, no
   lone-pixel noise or long ramps, a meta with PPU 32 / point filter / no compression / no mips / one rect = the whole picture /
   the pivot at the ground point, the size the metres say at 32 px/m and the 40 degree view; then the buoy marks (one per
   fisher, none shared, all distinct, none the player's), the set-piece rows (every sprite reference resolves, identity
   fixture present) and the words. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..');
const P = require(path.join(KIT, 'lib/plan.cjs')), PNG = require(path.join(KIT, 'lib/png.cjs')), B = require(path.join(KIT, 'bake.cjs'));
const ROOT = P.ROOT, abs = (rel) => path.join(ROOT, rel);
let fails = 0, passes = 0;
const check = (ok, what, detail) => { if (ok) passes++; else { fails++; console.log('FAIL ' + what + (detail ? ': ' + detail : '')); } };

// ---- 1. the bake reproduces every file byte for byte, and sources.json pins the scripts --------------------------------------
const { out, plan, ctx } = B.build();
for (const [rel, data] of out) {
  const f = abs(rel), have = fs.existsSync(f) ? fs.readFileSync(f) : null;
  check(have && Buffer.compare(have, data) === 0, 'baked file matches the bake byte for byte', rel + (have ? '' : ' (missing)'));
}
for (const dir of [P.CATCH_DIR, P.MARKS_DIR]) for (const f of fs.readdirSync(abs(dir)))
  check(out.has(dir + '/' + f), 'no stray file in the kit’s sprite folders', dir + '/' + f);
const sources = JSON.parse(fs.readFileSync(path.join(KIT, 'sources.json'), 'utf8'));
for (const s of sources.scripts) {
  const now = require('crypto').createHash('sha256').update(P.lf(abs(s.path))).digest('hex');
  check(now === s.sha256Lf, 'sources.json pins the script', s.path);
}

// ---- 2. every picture on disk: the look rules ----------------------------------------------------------------------------------
const OUTLINE = ['#1a1c22', '#101d21'];
const hex = (r, g, b) => '#' + [r, g, b].map((v) => v.toString(16).padStart(2, '0')).join('');
const lum = (h) => { const n = parseInt(h.slice(1), 16); return 0.299 * (n >> 16) + 0.587 * ((n >> 8) & 255) + 0.114 * (n & 255); };
const metaNum = (meta, re) => { const m = meta.match(re); return m ? +m[1] : NaN; };
const SIN = Math.sin(40 * Math.PI / 180), COS = Math.cos(40 * Math.PI / 180);
const pictureByName = new Map(plan.pictures.map((p) => [p.name, p]));

function lookRules(rel, w, h, rgba) {
  const at = (x, y) => (x < 0 || y < 0 || x >= w || y >= h || rgba[(y * w + x) * 4 + 3] === 0) ? null : hex(rgba[(y * w + x) * 4], rgba[(y * w + x) * 4 + 1], rgba[(y * w + x) * 4 + 2]);
  let badAlpha = 0, outline = 0, lone = 0, opaque = 0; const colours = new Map(), edge = [];
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const a = rgba[(y * w + x) * 4 + 3]; if (a !== 0 && a !== 255) badAlpha++;
    const c = at(x, y); if (!c) continue; opaque++;
    colours.set(c, (colours.get(c) || 0) + 1);
    if (OUTLINE.includes(c)) outline++;
    const n = [at(x - 1, y), at(x + 1, y), at(x, y - 1), at(x, y + 1)];
    if (n.some((v) => v === null)) edge.push(c);
    else if (n.every((v) => v === n[0]) && n[0] !== c) lone++;
  }
  check(opaque > 0, 'picture is not empty', rel);
  check(badAlpha === 0, 'alpha is 0 or 255 only', rel + ' (' + badAlpha + ' px)');
  check(outline === 0, 'no outline colour (#1a1c22, #101d21)', rel);
  check(lone === 0, 'no lone pixel inside one other colour (no dither or noise)', rel + ' (' + lone + ' px)');
  check(colours.size <= 32, 'flat stepped tones (32 colours at most, no gradient)', rel + ' (' + colours.size + ')');
  // a dark ring: the picture's darkest colour taking half or more of the silhouette's edge
  if (colours.size >= 3) {
    const darkest = [...colours.keys()].sort((a, b) => lum(a) - lum(b))[0];
    const share = edge.filter((c) => c === darkest).length / edge.length;
    check(share < 0.5, 'no dark one-pixel ring (darkest colour under half the edge)', rel + ' (' + Math.round(share * 100) + '%)');
  }
  return { opaque };
}

for (const pic of plan.pictures) {
  const rel = pic.folder + '/' + pic.name + '.png', file = abs(rel);
  if (!fs.existsSync(file)) { check(false, 'picture exists', rel); continue; }
  const im = PNG.decode(fs.readFileSync(file)), meta = fs.existsSync(file + '.meta') ? fs.readFileSync(file + '.meta', 'utf8') : '';
  check(sources.pictures[rel] === PNG.sha(im.rgba), 'sources.json pins the picture’s pixels', rel);
  lookRules(rel, im.w, im.h, im.rgba);
  // the meta
  check(!!meta, 'picture has a meta', rel);
  check(metaNum(meta, /^  spritePixelsToUnits: (\d+)/m) === 32, 'meta PPU 32', rel);
  check(metaNum(meta, /^    filterMode: (\d+)/m) === 0, 'meta point filter', rel);
  check(metaNum(meta, /^    enableMipMap: (\d+)/m) === 0, 'meta mips off', rel);
  check(metaNum(meta, /^  spriteMode: (\d+)/m) === 2, 'meta sprite mode 2', rel);
  check([...meta.matchAll(/^    textureCompression: (\d+)/gm)].every((m) => m[1] === '0'), 'meta no compression', rel);
  check(metaNum(meta, /^        width: (\d+)/m) === im.w && metaNum(meta, /^        height: (\d+)/m) === im.h && metaNum(meta, /^        x: (\d+)/m) === 0 && metaNum(meta, /^        y: (\d+)/m) === 0,
    'meta one rect = the whole picture', rel);
  check((meta.match(/^    - serializedVersion: 2$/gm) || []).length === 1, 'meta has one sprite', rel);
  check(metaNum(meta, /^      alignment: (\d+)/m) === 9, 'meta pivot is custom (alignment 9)', rel);
  const pv = meta.match(/^      pivot: \{x: ([-\d.]+), y: ([-\d.]+)\}/m), r = pic.draw();
  check(pv && Math.abs(+pv[1] - r.px / r.w) < 1e-6 && Math.abs(+pv[2] - (r.h - r.py) / r.h) < 1e-6, 'meta pivot is the ground point', rel);
  check(r.px >= 0 && r.px <= r.w && r.py >= 0 && r.py <= r.h, 'pivot inside the picture', rel);
}

// ---- 3. sizes at 32 px/m and the 40 degree view ----------------------------------------------------------------------------
const opaqueBox = (r) => { let x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1; for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } return { w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
for (const piece of plan.pieces) {
  for (const pic of piece.pictures) {
    const r = pic.draw(), box = opaqueBox(r);
    if (piece.kind === 'deck' && /^(E|W)$/.test(pic.heading)) {
      const len = piece.bodyMetres * P.PPM;   // side-on: the length runs across the screen, unforeshortened
      const lo = piece.key.includes('crab') ? len : len * 0.95, hi = piece.key.includes('crab') ? len * 3.2 : len * 1.35;   // a crab's legs spread past its carapace
      check(box.w >= Math.floor(lo) && box.w <= Math.ceil(hi), 'deck catch side-on width fits its metres at 32 px/m', pic.name + ' ' + box.w + ' px for ' + piece.bodyMetres + ' m');
    }
    if (piece.kind === 'deck' && /^(N|S)$/.test(pic.heading) && piece.key.startsWith('lobster')) {
      const len = piece.bodyMetres * P.PPM * SIN;   // end-on: the length runs into the screen, foreshortened by sin 40
      check(box.h >= Math.floor(len * 0.9) && box.h <= Math.ceil(len * 1.4), 'lobster end-on height is its length x sin 40', pic.name + ' ' + box.h + ' px (' + len.toFixed(1) + ')');
    }
    if (piece.kind === 'held') check(box.h >= 6 && box.h <= Math.ceil(piece.bodyMetres * P.PPM) && box.w <= Math.ceil(piece.bodyMetres * P.PPM) + 1, 'held lobster fits 0.32 m at 32 px/m', pic.name);
    if (piece.kind === 'setpiece' && (pic.dir === 0 || pic.dir === 4)) {
      const D = piece.dims, tall = piece.key === 'lobster_crate_stack' ? D.stackHeight : D.height;
      const ew = (D.length + 0.05) * P.PPM, ns = D.width * P.PPM * SIN + tall * P.PPM * COS;   // the long side across; depth x sin 40 + height x cos 40
      check(Math.abs(box.w - ew) <= 1.5, 'crate width is 0.9 m (+ handles) at 32 px/m', pic.name + ' ' + box.w + ' vs ' + ew.toFixed(1));
      check(Math.abs(box.h - ns) <= 1.5, 'crate height is the 40 degree view of its box', pic.name + ' ' + box.h + ' vs ' + ns.toFixed(1));
    }
    if (piece.kind === 'buoy') check(r.w === 10 && r.h === 32 && r.px === 5 && r.py === 30, 'buoy mark at the deck-loop buoy’s cell and pivot (10 x 32, 5,30)', pic.name);
  }
}

// ---- 4. buoy marks: one per fisher, none shared, mutually distinct, none the player's ----------------------------------------
const BM = ctx.BuoyMarks, rgb = (h) => BM.rgbOf(h), dist = (a, b) => { const p = rgb(a), q = rgb(b); return Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]); };
const coatsDiffer = (a, b) => ['pri', 'sec', 'top'].filter((k) => dist(a[k], b[k]) > 60).length;
const keys = Object.keys(BM.SCHEMES);
// a new scheme (and the player's) must differ from every other in at least two of its three coats, in order (RGB distance
// over 60); two approved deck-loop schemes are kept as they are, and must differ in one coat at least (a close pair is noted)
const kept = (k) => BM.SCHEMES[k].source === 'deck-loop kit';
for (let i = 0; i < keys.length; i++) for (let j = i + 1; j < keys.length; j++) {
  const n = coatsDiffer(BM.SCHEMES[keys[i]], BM.SCHEMES[keys[j]]), both = kept(keys[i]) && kept(keys[j]);
  check(n >= (both ? 1 : 2), 'buoy schemes differ in ' + (both ? 'one coat at least (both approved)' : 'at least two coats, in order'), keys[i] + ' vs ' + keys[j]);
  if (both && n < 2) console.log('NOTE approved schemes ' + keys[i] + ' and ' + keys[j] + ' differ in one coat only (kept as approved)');
}
const used = new Map();
for (const f of BM.FISHERS) {
  check(!!BM.SCHEMES[f.scheme], 'fisher’s scheme exists', f.name + ' ' + f.scheme);
  check(f.scheme !== BM.PLAYER, 'no fisher wears the player’s mark', f.name);
  check(!used.has(f.scheme), 'no scheme shared by two fishers', f.scheme + ': ' + (used.get(f.scheme) || '') + ' and ' + f.name);
  used.set(f.scheme, f.name);
}
check(BM.FISHERS.some((f) => f.id === 'owner.landry_monique' && f.scheme !== 'LobsterBoat'), 'Monique Landry has her own mark, not Leo Arsenault’s', '');
for (const k of ['Dory', 'Punt', 'CapeIslander', 'LobsterBoat', 'SideDragger', 'SternTrawler', 'CoastalPacket', 'Tanker'])
  check(BM.SCHEMES[k] && BM.SCHEMES[k].source === 'deck-loop kit', 'approved deck-loop scheme kept', k);
const deckLoop = path.join(ROOT, 'docs/art/rigs/deck-loop-kit/Art/buoyIsoRig.js');
if (fs.existsSync(deckLoop)) {
  const src = fs.readFileSync(deckLoop, 'utf8');
  for (const k of keys.filter((k) => BM.SCHEMES[k].source === 'deck-loop kit')) {
    const m = src.match(new RegExp(k + ':\\s*\\{\\s*pri:\\s*\'(#[0-9a-f]{6})\',\\s*sec:\\s*\'(#[0-9a-f]{6})\',\\s*top:\\s*\'(#[0-9a-f]{6})\''));
    const s = BM.SCHEMES[k];
    check(m && m[1] === s.pri && m[2] === s.sec && m[3] === s.top, 'kept scheme is the deck-loop kit’s verbatim', k);
  }
}

// ---- 5. the set-piece rows: references resolve, identity fixtures present -----------------------------------------------
const metaIndex = new Map();
for (const dir of [P.CATCH_DIR]) for (const f of fs.readdirSync(abs(dir)).filter((f) => f.endsWith('.png.meta'))) {
  const m = fs.readFileSync(path.join(abs(dir), f), 'utf8'); metaIndex.set(m.match(/^guid: (\w+)/m)[1], m.match(/^      internalID: (-?\d+)/m)[1]);
}
for (const piece of plan.pieces.filter((p) => p.kind === 'setpiece')) {
  const rel = P.SETPIECE_DIR + '/' + piece.asset + '.asset', text = fs.readFileSync(abs(rel), 'utf8');
  const refs = [...text.matchAll(/Sprite: \{fileID: (-?\d+), guid: (\w+), type: 3\}/g)];
  check(refs.length === 8 * piece.states.length, 'set-piece row has 8 frames per state', rel + ' (' + refs.length + ')');
  for (const m of refs) check(metaIndex.get(m[2]) === m[1], 'set-piece sprite reference resolves to a baked sprite', rel + ' ' + m[2]);
  check(new RegExp('^  Id: ' + piece.id.replace('.', '\\.') + '$', 'm').test(text) && /^prop\.[a-z0-9_]+$/.test(piece.id), 'set-piece id is prop.snake_case', piece.id);
  check(/^  PixelsPerMetre: 32$/m.test(text) && /^  ElevationDeg: 40$/m.test(text) && /^  HasLight: 0$/m.test(text), 'set-piece row: 32 px/m, 40 degrees, no light', rel);
  const guid = fs.readFileSync(abs(rel) + '.meta', 'utf8').match(/^guid: (\w+)/m)[1], fx = abs(P.FIXTURE_DIR + '/' + guid + '.json');
  const fxj = fs.existsSync(fx) ? JSON.parse(fs.readFileSync(fx, 'utf8')) : null;
  check(fxj && fxj.Guid === guid && fxj.Id === piece.id && fxj.Type === 'HiddenHarbours.Art.SetPieceDef' && fs.existsSync(fx + '.meta'), 'identity fixture for the new row', rel);
  // the frames go clockwise from the show face toward the camera's north: frame k = rig dir (8 - k) % 8
  const dirs = [...text.split('  CellSize:')[0].matchAll(/^    RigDir: (\d)$/gm)].map((m) => +m[1]);
  check(dirs.join(',') === '0,7,6,5,4,3,2,1', 'frames run clockwise (rig dir 0,7,6,...,1)', rel);
}

// ---- 6. folders, words ------------------------------------------------------------------------------------------------------
for (const dir of [P.CATCH_DIR, P.MARKS_DIR]) check(fs.existsSync(abs(dir) + '.meta'), 'new folder has a meta', dir);
const words = [];
const walk = (d) => { for (const f of fs.readdirSync(d)) { const p = path.join(d, f); if (fs.statSync(p).isDirectory()) walk(p); else if (/\.(js|cjs|json|md)$/.test(f)) words.push(p); } };
walk(KIT); words.push(abs(P.CATCH_DIR + '/deckCatchKit.contract.json'));
const NOT_THE_WORD = new RegExp('\\b' + 'pa' + 'ils?' + '\\b', 'i');
for (const f of words) check(!NOT_THE_WORD.test(fs.readFileSync(f, 'utf8')), 'the word is bucket, never the other one', path.relative(ROOT, f));

console.log((fails ? 'FAIL' : 'PASS') + ' check-kit: ' + passes + ' checks passed, ' + fails + ' failed (' + plan.pictures.length + ' pictures)');
process.exit(fails ? 1 : 0);
