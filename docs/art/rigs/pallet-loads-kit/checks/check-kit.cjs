'use strict';
/* check-kit.cjs: proves the pallet loads kit's look rules and wiring mechanically. Exit 0 = every check passed.
     node docs/art/rigs/pallet-loads-kit/checks/check-kit.cjs
   Node 18+, built-ins only. It re-runs the bake in memory (bake.cjs build()) and holds every file on disk to it byte for
   byte, then reads every committed picture back and checks it: binary alpha, no outline colours, no dots, no dark one-pixel
   ring, no lone-pixel noise, no speck (every 8-connected patch of one colour 4 pixels or more), a meta with PPU 32 / point filter / no compression / no mips / one rect = the whole picture / the
   pivot at the ground point; each picture's size at 32 px/m in the 40 degree view and its top and near side; the fork
   pockets open and clear in every facing that sees an end; that the kit's pallet, forks and goods numbers are still main's
   (it reads PalletGma.asset, the two carriers, the fork implement and the three goods); the load facts (fits the pallet,
   the shipped forks can pick it up, the gross the fork code will read); then the set-piece rows (every sprite reference
   resolves, anchors, identity fixture present) and the words.
   A line on a true 40 degree diagonal steps one and two pixels; its one-pixel steps touch the next at a corner. So a "lone"
   pixel here is one whose four neighbours are one other colour AND which touches no pixel of its own colour at a corner. */
const fs = require('fs'), path = require('path');
const KIT = path.resolve(__dirname, '..');
const P = require(path.join(KIT, 'lib/plan.cjs')), PNG = require(path.join(KIT, 'lib/png.cjs')), B = require(path.join(KIT, 'bake.cjs'));
const ROOT = P.ROOT, abs = (rel) => path.join(ROOT, rel);
let fails = 0, passes = 0;
const check = (ok, what, detail) => { if (ok) passes++; else { fails++; console.log('FAIL ' + what + (detail ? ': ' + detail : '')); } };
const near = (a, b, tol) => Math.abs(a - b) <= (tol == null ? 1e-6 : tol);

// ---- 1. the bake reproduces every file byte for byte, and sources.json pins the scripts --------------------------------------
const { out, plan, ctx } = B.build();
const PL = ctx.PalletLoads, PAL = PL.PALLET;
for (const [rel, data] of out) {
  const f = abs(rel), have = fs.existsSync(f) ? fs.readFileSync(f) : null;
  check(have && Buffer.compare(have, data) === 0, 'baked file matches the bake byte for byte', rel + (have ? '' : ' (missing)'));
}
for (const dir of P.DIRS) for (const f of fs.readdirSync(abs(dir)))
  check(out.has(dir + '/' + f), 'no stray file in the kit’s sprite folder', dir + '/' + f);
const sources = JSON.parse(fs.readFileSync(path.join(KIT, 'sources.json'), 'utf8'));
for (const s of sources.scripts) {
  const now = require('crypto').createHash('sha256').update(P.lf(abs(s.path))).digest('hex');
  check(now === s.sha256Lf, 'sources.json pins the script', s.path);
}

// ---- 2. every picture on disk: the look rules ----------------------------------------------------------------------------------
const OUTLINE = ['#1a1c22', '#101d21', '#131b1e', '#171a14'];
const hex = (r, g, b) => '#' + [r, g, b].map((v) => v.toString(16).padStart(2, '0')).join('');
const lum = (h) => { const n = parseInt(h.slice(1), 16); return 0.299 * (n >> 16) + 0.587 * ((n >> 8) & 255) + 0.114 * (n & 255); };
const metaNum = (meta, re) => { const m = meta.match(re); return m ? +m[1] : NaN; };
const SIN = Math.sin(40 * Math.PI / 180), COS = Math.cos(40 * Math.PI / 180);
const colourAt = (im, x, y) => (x < 0 || y < 0 || x >= im.w || y >= im.h || im.rgba[(y * im.w + x) * 4 + 3] === 0) ? null
  : hex(im.rgba[(y * im.w + x) * 4], im.rgba[(y * im.w + x) * 4 + 1], im.rgba[(y * im.w + x) * 4 + 2]);

/* specks: an 8-connected patch of one colour under MIN_PATCH pixels anywhere in the picture (the fills included). A diagonal
   one-pixel line is one long patch, so it passes. SMALL_OK names deliberate small details that may stay under the size, by
   colour and the picture they are in; this kit has none. */
const MIN_PATCH = 4, SMALL_OK = [];
function smallPatches(im) {
  const { w, h, rgba } = im, key = new Int32Array(w * h).fill(-1), seen = new Uint8Array(w * h), out = [];
  for (let i = 0; i < w * h; i++) if (rgba[i * 4 + 3]) key[i] = (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2];
  for (let s = 0; s < w * h; s++) {
    if (key[s] < 0 || seen[s]) continue;
    const px = [s]; seen[s] = 1;
    for (let q = 0; q < px.length; q++) {
      const x = px[q] % w, y = (px[q] / w) | 0;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
        const X = x + dx, Y = y + dy, j = Y * w + X;
        if (X < 0 || Y < 0 || X >= w || Y >= h || seen[j] || key[j] !== key[s]) continue;
        seen[j] = 1; px.push(j);
      }
    }
    const c = '#' + key[s].toString(16).padStart(6, '0');
    if (px.length < MIN_PATCH && !SMALL_OK.includes(c)) out.push({ c, x: s % w, y: (s / w) | 0, n: px.length });
  }
  return out;
}

function lookRules(rel, im) {
  const at = (x, y) => colourAt(im, x, y);
  let badAlpha = 0, outline = 0, lone = 0, dots = 0, opaque = 0; const colours = new Map(), edge = [];
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) {
    const a = im.rgba[(y * im.w + x) * 4 + 3]; if (a !== 0 && a !== 255) badAlpha++;
    const c = at(x, y); if (!c) continue; opaque++;
    colours.set(c, (colours.get(c) || 0) + 1);
    if (OUTLINE.includes(c)) outline++;
    const n = [at(x - 1, y), at(x + 1, y), at(x, y - 1), at(x, y + 1)], d = [at(x - 1, y - 1), at(x + 1, y - 1), at(x - 1, y + 1), at(x + 1, y + 1)];
    if (![...n, ...d].includes(c)) dots++;
    if (n.some((v) => v === null)) edge.push(c);
    else if (n.every((v) => v === n[0]) && n[0] !== c && !d.includes(c)) lone++;
  }
  check(opaque > 0, 'picture is not empty', rel);
  check(badAlpha === 0, 'alpha is 0 or 255 only', rel + ' (' + badAlpha + ' px)');
  check(outline === 0, 'no outline colour', rel);
  check(lone === 0, 'no lone pixel inside one other colour (no dither or noise)', rel + ' (' + lone + ' px)');
  check(dots === 0, 'look rule 1: no one-pixel shape (no dots)', rel + ' (' + dots + ')');
  const specks = smallPatches(im);
  check(specks.length === 0, 'no speck: every patch of one colour is ' + MIN_PATCH + ' pixels or more (8-connected)',
    rel + ' (' + specks.length + ' patches: ' + specks.slice(0, 4).map((s) => s.c + ' at ' + s.x + ',' + s.y + ' x' + s.n).join('; ') + ')');
  check(colours.size <= 32, 'flat stepped tones (32 colours at most, no gradient)', rel + ' (' + colours.size + ')');
  if (colours.size >= 3 && edge.length) {
    const darkest = [...colours.keys()].sort((a, b) => lum(a) - lum(b))[0];
    const share = edge.filter((c) => c === darkest).length / edge.length;
    check(share < 0.5, 'no dark one-pixel ring (darkest colour under half the edge)', rel + ' (' + Math.round(share * 100) + '%)');
  }
}

const drawn = new Map(), onDisk = new Map();
for (const pic of plan.pictures) {
  const rel = pic.folder + '/' + pic.name + '.png', file = abs(rel);
  if (!fs.existsSync(file)) { check(false, 'picture exists', rel); continue; }
  const im = PNG.decode(fs.readFileSync(file)), meta = fs.existsSync(file + '.meta') ? fs.readFileSync(file + '.meta', 'utf8') : '';
  check(sources.pictures[rel] === PNG.sha(im.rgba), 'sources.json pins the picture’s pixels', rel);
  lookRules(rel, im);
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
  drawn.set(pic.name, r); onDisk.set(pic.name, im);
}

// ---- 3. size at 32 px/m in the true 40 degree view, top and near side ---------------------------------------------------------
const opaqueBox = (r) => { let x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1; for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } return { w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
const corners = (hx, hy, z0, z1) => { const o = []; for (const x of [-hx, hx]) for (const y of [-hy, hy]) for (const z of [z0, z1]) o.push([x, y, z]); return o; };
for (const piece of plan.pieces) {
  for (const pic of piece.pictures) {
    const r = drawn.get(pic.name) || pic.draw(), box = opaqueBox(r), L = piece.load[pic.state], a = pic.dir * Math.PI / 4;
    const pts = corners(PAL.width / 2, PAL.depth / 2, 0, PAL.deck);
    if (L.block) pts.push(...corners(L.block[0] / 2, L.block[1] / 2, PAL.deck, PAL.deck + L.heightAboveDeck));
    const sx = pts.map((p) => (p[0] * Math.cos(a) - p[1] * Math.sin(a)) * P.PPM), sy = pts.map((p) => ((p[0] * Math.sin(a) + p[1] * Math.cos(a)) * SIN + p[2] * COS) * P.PPM);
    const w = Math.max(...sx) - Math.min(...sx), h = Math.max(...sy) - Math.min(...sy);
    check(near(box.w, w, 1.6), piece.label + ': width at 32 px/m in the 40 degree view', pic.name + ' ' + box.w + ' vs ' + w.toFixed(1));
    check(near(box.h, h, 1.6), piece.label + ': height at 32 px/m in the 40 degree view', pic.name + ' ' + box.h + ' vs ' + h.toFixed(1));
    // the bare pallet is 0.14 m high: its near side is three or four rows, so the side is held to two full rows of the picture
    const n = r.stats.top + r.stats.side;
    check(r.stats.top >= 0.08 * n && r.stats.side >= 2 * box.w, 'look rule 4: top and near side both shown', pic.name + ' top ' + r.stats.top + ', side ' + r.stats.side);
  }
}

// ---- 4. the fork pockets: open and clear wherever an end faces the camera --------------------------------------------------
const WOOD = new Set(PL.WOOD), POCKET = PL.POCKET;
for (const piece of plan.pieces) for (const pic of piece.pictures) {
  const im = onDisk.get(pic.name), r = drawn.get(pic.name); if (!im) continue;
  const a = pic.dir * Math.PI / 4, seen = P.ENDS_SEEN(pic.dir);
  const scr = (p) => { const x = p[0] * Math.cos(a) - p[1] * Math.sin(a), y = p[0] * Math.sin(a) + p[1] * Math.cos(a); return [r.px + x * P.PPM, r.py - (y * SIN + p[2] * COS) * P.PPM]; };
  let pocketPx = 0;
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (colourAt(im, x, y) === POCKET) pocketPx++;
  check(seen.length ? pocketPx > 0 : pocketPx === 0, 'the pockets show exactly when an end faces the camera', pic.name + ' (' + pocketPx + ' px)');
  for (const m of PL.pocketMouths().filter((q) => seen.includes(q.end))) {
    // the mouth's quad on screen; every pixel whose centre is well inside it must be pocket or pallet wood, most of them pocket
    const [cx, , cz] = m.centre, y = m.centre[1], hw = m.halfWidth, Q = [[cx - hw, y, m.z[0]], [cx + hw, y, m.z[0]], [cx + hw, y, m.z[1]], [cx - hw, y, m.z[1]]].map(scr);
    const inQuad = (px, py) => { let s = 0; for (let i = 0; i < 4; i++) { const [x1, y1] = Q[i], [x2, y2] = Q[(i + 1) % 4]; const c = (x2 - x1) * (py - y1) - (y2 - y1) * (px - x1); if (Math.abs(c) < 1e-9) return false; s += Math.sign(c); } return Math.abs(s) === 4; };
    let total = 0, pocket = 0, foreign = 0;
    for (let yy = 0; yy < im.h; yy++) for (let xx = 0; xx < im.w; xx++) {
      if (!inQuad(xx + 0.5, yy + 0.5)) continue;
      const c = colourAt(im, xx, yy); total++;
      if (c === POCKET) pocket++; else if (!WOOD.has(c)) foreign++;
    }
    check(total >= 6 && pocket >= 0.6 * total, piece.label + ': ' + m.name + ' reads as an opening', pic.name + ' ' + pocket + '/' + total + ' px pocket');
    check(foreign === 0, piece.label + ': ' + m.name + ' is clear (nothing but the pallet in the mouth)', pic.name + ' (' + foreign + ' px)');
    void cz;
  }
  // the two pockets of an end read as two: on the line through their mouths' middles, the middle stringer shows between them
  for (const end of seen) {
    const [l, rr] = PL.pocketMouths().filter((q) => q.end === end).map((q) => scr(q.centre));
    let wood = 0;
    const steps = Math.ceil(Math.hypot(rr[0] - l[0], rr[1] - l[1])) * 4;
    for (let i = 0; i <= steps; i++) { const t = i / steps, c = colourAt(im, Math.floor(l[0] + (rr[0] - l[0]) * t), Math.floor(l[1] + (rr[1] - l[1]) * t)); if (c && c !== POCKET) wood++; }
    check(wood > 0, piece.label + ': the ' + end + ' end shows two pockets with the middle stringer between', pic.name);
  }
}

// ---- 5. the numbers are main's ---------------------------------------------------------------------------------------------
const asset = (rel) => fs.readFileSync(abs(rel), 'utf8');
const field = (text, name) => { const m = text.match(new RegExp('^  ' + name + ': (.*)$', 'm')); return m ? m[1].trim() : null; };
const palletDef = asset('Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset'), palletCarrier = asset('Assets/_Project/Data/Resources/IslandSupply/Carriers/PalletGma.asset');
check(field(palletDef, 'Id') === PAL.id, 'the pallet is main’s pallet.gma', field(palletDef, 'Id'));
for (const [f, v] of [['DepthMeters', PAL.depth], ['WidthMeters', PAL.width], ['PocketBottomMeters', PAL.pocketBottom], ['PocketTopMeters', PAL.pocketTop], ['DeckHeightMeters', PAL.deck]])
  check(near(+field(palletDef, f), v), 'pallet.gma ' + f + ' is the kit’s', field(palletDef, f) + ' vs ' + v);
check(field(palletDef, 'FourWay') === (PAL.fourWay ? '1' : '0'), 'pallet.gma is two-way, as drawn (no side notches)', field(palletDef, 'FourWay'));
const carrierGuid = (fs.readFileSync(abs('Assets/_Project/Data/Resources/IslandSupply/Carriers/PalletGma.asset.meta'), 'utf8').match(/^guid: (\w+)/m) || [])[1];
check(palletDef.includes('Carrier: {fileID: 11400000, guid: ' + carrierGuid + ', type: 2}'), 'pallet.gma names carrier.pallet_gma', carrierGuid);
check(field(palletCarrier, 'Id') === PAL.carrier && near(+field(palletCarrier, 'TareKg'), PAL.tareKg) && near(+field(palletCarrier, 'CapacityKg'), PAL.capacityKg)
  && near(+field(palletCarrier, 'CapacityLitres'), PAL.capacityLitres), 'carrier.pallet_gma tare and capacity are the kit’s', [field(palletCarrier, 'TareKg'), field(palletCarrier, 'CapacityKg'), field(palletCarrier, 'CapacityLitres')].join(', '));
const forks = asset('Assets/_Project/Data/Vehicles/Implements/TractorForks.asset'), forksCarrier = asset('Assets/_Project/Data/Resources/IslandSupply/Carriers/TractorForks.asset'), F = P.FORKS;
check(field(forks, 'Id') === F.implement && field(forksCarrier, 'Id') === F.carrier && near(+field(forksCarrier, 'RatedKg'), F.ratedKg), 'main’s forks: implement.tractor_forks, rated by carrier.tractor_forks', field(forksCarrier, 'RatedKg'));
for (const [f, v] of [['RatedLoadCentreMeters', F.ratedLoadCentre], ['RatedFractionAtMaxLift', F.ratedFractionAtMaxLift], ['MinLiftMeters', F.minLift], ['MaxLiftMeters', F.maxLift],
  ['ForkLengthMeters', F.forkLength], ['ForkThicknessMeters', F.forkThickness], ['TravelHeightMeters', F.travelHeight]])
  check(near(+field(forks, f), v), 'implement.tractor_forks ' + f + ' is the kit’s', field(forks, f) + ' vs ' + v);
check(F.forkThickness <= PAL.pocketTop - PAL.pocketBottom, 'the blades fit the pockets', '');
const GOODS = { 'islandgood.groceries': 'Groceries', 'islandgood.propane': 'Propane', 'islandgood.bait': 'Bait' };
const goodNums = {};
for (const [id, file] of Object.entries(GOODS)) {
  const t = asset('Assets/_Project/Data/Resources/IslandSupply/Goods/' + file + '.asset');
  check(field(t, 'Id') === id, 'the goods row is main’s ' + id, field(t, 'Id'));
  goodNums[id] = { kg: +field(t, 'DailyMassKg') / +field(t, 'DailyUnits'), litres: +field(t, 'DailyVolumeLitres') / +field(t, 'DailyUnits'), container: field(t, 'Container') };
}
check(/20 lb cylinder/.test(goodNums['islandgood.propane'].container), 'the island’s propane comes in 20 lb cylinders, as drawn', goodNums['islandgood.propane'].container);

// ---- 6. the load facts ---------------------------------------------------------------------------------------------------
for (const piece of plan.pieces) {
  const side = JSON.parse(fs.readFileSync(abs(P.KIT_REL + '/gameplay/' + piece.key + '.gameplay.json'), 'utf8'));
  for (const st of piece.states) {
    const f = side.loads[st], L = piece.load[st], tag = piece.label + ' ' + st;
    for (const g of f.goods) {
      const n = goodNums[g.good];
      check(!!n && near(g.kgPerUnit, n.kg, 1e-4) && near(g.litresPerUnit, n.litres, 1e-4), tag + ': ' + g.good + ' per-unit mass and volume are main’s goods table', g.kgPerUnit + ' kg, ' + g.litresPerUnit + ' L');
    }
    check(near(f.goodsKg, f.goods.reduce((a, g) => a + g.units * g.kgPerUnit, 0), 1e-3), tag + ': goods mass = units x mass per unit', '' + f.goodsKg);
    check(near(f.forkCodeGrossKg, PAL.tareKg + f.goodsKg, 1e-3) && near(f.grossKg, f.forkCodeGrossKg + f.extraKg, 1e-3), tag + ': gross = tare + goods (+ anything not a good)', f.grossKg + ' / ' + f.forkCodeGrossKg);
    check(f.goodsKg <= PAL.capacityKg && f.goodsLitres <= PAL.capacityLitres, tag + ': fits carrier.pallet_gma by weight and volume', f.goodsKg + ' kg, ' + f.goodsLitres + ' L');
    check(f.liftable.canPickUp && f.grossKg <= B.ratedKgAt(PAL.pocketTop, PAL.depth / 2) && f.grossKg <= B.ratedKgAt(F.travelHeight, PAL.depth / 2), tag + ': main’s tractor forks can pick it up and carry it at travel height', f.grossKg + ' kg vs ' + f.liftable.ratedAtTravelKg);
    const com = f.centreOfMassM;
    check(Math.abs(com[0]) <= PAL.width / 2 && Math.abs(com[1]) <= PAL.depth / 2 && com[2] > 0 && com[2] < f.overallHeightM, tag + ': centre of mass inside the load', JSON.stringify(com));
    check(near(f.overallHeightM, PAL.deck + f.heightAboveDeckM, 1e-4), tag + ': overall height = deck + load', '' + f.overallHeightM);
    if (L.block) check(L.block[0] <= PAL.width + 1e-9 && L.block[1] <= PAL.depth + 1e-9, tag + ': the load stands inside the pallet’s footprint (nothing overhangs, nothing hangs down)', JSON.stringify(L.block));
    check(piece.part === 'propane' ? f.extraKg > 0 && /cage/.test(f.extraNote) : f.extraKg === 0, tag + ': only the propane cage is weight that is not a good', '' + f.extraKg);
  }
  if (piece.states.length === 2) {
    const [a, b] = piece.states.map((s) => side.loads[s]);
    check(a.count === 2 * b.count && a.goodsKg > b.goodsKg, piece.label + ': half is half of full', a.count + ' / ' + b.count);
  }
}
const G = PL.PIECES.groceries.LOAD, PR = PL.PIECES.propane.LOAD, FT = PL.PIECES.fishTotes.LOAD, T = PL.PIECES.fishTotes.TOTE;
check(G.full.count === 36 && G.half.count === 18 && PR.full.count === 20 && PR.half.count === 10 && FT.full.count === 12 && FT.half.count === 6, 'counts: 36/18 cartons, 20/10 cylinders, 12/6 totes', '');
check(T.length === 0.8 && T.width === 0.5 && T.height === 0.2 && T.emptyKg === 3.5 && T.fullKg === 25, 'the fish tote is the carry kit’s fish tray (0.80 x 0.50 x 0.20 m, 3.5 / 25 kg)', JSON.stringify(T));
const CYL = PL.PIECES.propane.CYL;
check(near(CYL.diameter, 0.305) && near(CYL.height, 0.46) && near(CYL.propaneKg, 9.07), 'a 20 lb cylinder: 0.305 x 0.46 m, 9.07 kg of propane', JSON.stringify(CYL));
check(near(PAL.pocketWidth, 0.451, 1e-3), 'pockets 451 mm wide (three 38 mm stringers across 1016 mm)', '' + PAL.pocketWidth);

// ---- 7. the set-piece rows: references resolve, anchors, identity fixtures present ---------------------------------------
const metaIndex = new Map();
for (const dir of P.DIRS) for (const f of fs.readdirSync(abs(dir)).filter((f) => f.endsWith('.png.meta'))) {
  const m = fs.readFileSync(path.join(abs(dir), f), 'utf8'); metaIndex.set(m.match(/^guid: (\w+)/m)[1], m.match(/^      internalID: (-?\d+)/m)[1]);
}
const otherIds = new Set();
for (const f of fs.readdirSync(abs(P.SETPIECE_DIR)).filter((f) => f.endsWith('.asset') && !plan.pieces.some((p) => p.asset + '.asset' === f))) {
  const m = fs.readFileSync(path.join(abs(P.SETPIECE_DIR), f), 'utf8').match(/^  Id: (.*)$/m); if (m) otherIds.add(m[1].trim());
}
const ids = new Set();
for (const piece of plan.pieces) {
  const rel = P.SETPIECE_DIR + '/' + piece.asset + '.asset', text = fs.readFileSync(abs(rel), 'utf8');
  const refs = [...text.matchAll(/Sprite: \{fileID: (-?\d+), guid: (\w+), type: 3\}/g)];
  check(refs.length === 8 * piece.states.length, 'set-piece row has 8 frames per state', rel + ' (' + refs.length + ')');
  for (const m of refs) check(metaIndex.get(m[2]) === m[1], 'set-piece sprite reference resolves to a baked sprite', rel + ' ' + m[2]);
  check(new RegExp('^  Id: ' + piece.id.replace('.', '\\.') + '$', 'm').test(text) && /^prop\.[a-z0-9_]+$/.test(piece.id) && !ids.has(piece.id) && !otherIds.has(piece.id), 'set-piece id is a new prop.snake_case', piece.id);
  ids.add(piece.id);
  check(/^  PixelsPerMetre: 32$/m.test(text) && /^  ElevationDeg: 40$/m.test(text) && /^  HasLight: 0$/m.test(text), 'set-piece row: 32 px/m, 40 degrees, no light', rel);
  check(/^  Layer: raised\n  Walk: solid\n  Mount: ground$/m.test(text), 'set-piece row: raised, solid, on the ground', rel);
  check(!/^\s+CameraSees: .*: /m.test(text), 'set-piece row: no unquoted colon in a plain YAML value', rel);
  const guid = fs.readFileSync(abs(rel) + '.meta', 'utf8').match(/^guid: (\w+)/m)[1], fx = abs(P.FIXTURE_DIR + '/' + guid + '.json');
  const fxj = fs.existsSync(fx) ? JSON.parse(fs.readFileSync(fx, 'utf8')) : null;
  check(fxj && fxj.Guid === guid && fxj.Id === piece.id && fxj.Type === 'HiddenHarbours.Art.SetPieceDef' && fs.existsSync(fx + '.meta'), 'identity fixture for the new row', rel);
  const dirs = [...text.split('  CellSize:')[0].matchAll(/^    RigDir: (\d)$/gm)].map((m) => +m[1]);
  check(dirs.join(',') === '0,7,6,5,4,3,2,1', 'frames run clockwise (rig dir 0,7,6,...,1)', rel);
  for (const n of ['centreOfMass', 'deckTop', 'loadTop', 'pocketBackL', 'pocketBackR', 'pocketFrontL', 'pocketFrontR'])
    check((text.match(new RegExp('- Name: ' + n + '\\n', 'g')) || []).length === piece.states.length, 'set-piece row carries the ' + n + ' anchor in every state', rel);
  check((text.match(/\\?"pallet\\?":\\?"pallet\.gma\\?"/g) || []).length === piece.states.length || (text.match(/"pallet":"pallet\.gma"/g) || []).length === piece.states.length,
    'set-piece row names pallet.gma in every state', rel);
  for (const m of text.matchAll(/"good":"([a-z_.]+)"/g)) check(!!GOODS[m[1]], 'set-piece row’s goods are rows of main’s goods table', rel + ' ' + m[1]);
}

// ---- 8. folders, words ------------------------------------------------------------------------------------------------------
for (const dir of P.DIRS) check(fs.existsSync(abs(dir) + '.meta'), 'new folder has a meta', dir);
const words = [];
const walk = (d) => { for (const f of fs.readdirSync(d)) { const p = path.join(d, f); if (fs.statSync(p).isDirectory()) walk(p); else if (/\.(js|cjs|json|md)$/.test(f)) words.push(p); } };
walk(KIT); words.push(abs(P.SPRITE_DIR + '/palletLoadsKit.contract.json'));
const NOT_THE_WORD = new RegExp('\\b' + 'pa' + 'ils?' + '\\b', 'i');
for (const f of words) check(!NOT_THE_WORD.test(fs.readFileSync(f, 'utf8')), 'the word is bucket, never the other one', path.relative(ROOT, f));

console.log((fails ? 'FAIL' : 'PASS') + ' check-kit: ' + passes + ' checks passed, ' + fails + ' failed (' + plan.pictures.length + ' pictures)');
process.exit(fails ? 1 : 0);
