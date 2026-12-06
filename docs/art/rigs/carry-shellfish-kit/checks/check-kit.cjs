'use strict';
/* check-kit.cjs: proves the carry and shellfish kit's look rules and wiring mechanically. Exit 0 = every check passed.
     node docs/art/rigs/carry-shellfish-kit/checks/check-kit.cjs
   Node 18+, built-ins only. It re-runs the bake in memory (bake.cjs build()) and holds every file on disk to it byte for
   byte, then reads every committed picture back and checks it: binary alpha, no outline colours, no dots, no dark one-pixel
   ring, no lone-pixel noise, no speck (every 8-connected patch of one colour 4 pixels or more, in every picture with no
   exception; the beds are also checked tiled and joined in pairs), a meta with PPU 32 / point filter / no compression /
   no mips / one rect = the whole picture / the pivot at the ground point; the containers' size at 32 px/m in the 40 degree
   view, top and near side in every facing, the straight facings' near wall one flat tone darker than the rim above it,
   whole fish and lobster shapes in the right numbers, even steps, grips and weights; the beds' size, that every piece
   stands alone (corners bare, closed gaps of rock inside full and part, no straight run of the outline over 6 px, light
   patches holding a 3 x 3 px square, bare as a few larger patches with no scatter), that any two pieces of a state put
   side by side or one above the other are exactly what the field drawing makes (seam cells and near sides agree), that no
   pair of pieces of any states makes a straight run over 6 px or a speck across the seam, that variants differ, that part
   picked is full with clumps taken out; then the set-piece rows (every sprite reference resolves, anchors, identity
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
for (const dir of P.DIRS) for (const f of fs.readdirSync(abs(dir)))
  check(out.has(dir + '/' + f), 'no stray file in the kit’s sprite folders', dir + '/' + f);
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

// dots: a painted pixel with no pixel of its own colour among its eight neighbours. wrap = the picture tiles with itself (a
// bed: every piece's outermost cells are the same, so its own opposite edge stands for any neighbour of its state)
function dotsIn(w, h, rgba, wrap) {
  const key = (x, y) => {
    if (wrap) { x = ((x % w) + w) % w; y = ((y % h) + h) % h; } else if (x < 0 || y < 0 || x >= w || y >= h) return -1;
    const o = (y * w + x) * 4; return rgba[o + 3] ? (rgba[o] << 16 | rgba[o + 1] << 8 | rgba[o + 2]) : -1;
  };
  let dots = 0, holes = 0;
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    const k = key(x, y), ring = [[-1, 0], [1, 0], [0, -1], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]].map(([a, b]) => key(x + a, y + b));
    if (k >= 0 && !ring.includes(k)) dots++;
    if (k < 0 && wrap && ring.every((v) => v >= 0)) holes++;      // a lone pixel of bare rock inside a bed reads as a dot too
  }
  return dots + holes;
}

/* specks: an 8-connected patch of one colour under MIN_PATCH pixels anywhere in a picture (the fills included). A diagonal
   one-pixel line is one long patch, so it passes. wrap = the picture tiles with itself (a bed). No picture is excepted: the
   lobster crate, once the deck catch kit's pixels with one and two pixel patches, is redrawn here and held to it too. */
const MIN_PATCH = 4;
function smallPatches(w, h, rgba, wrap) {
  const N = w * h, key = new Int32Array(N).fill(-1), seen = new Uint8Array(N), out = [];
  for (let i = 0; i < N; i++) if (rgba[i * 4 + 3]) key[i] = (rgba[i * 4] << 16) | (rgba[i * 4 + 1] << 8) | rgba[i * 4 + 2];
  for (let s = 0; s < N; s++) {
    if (key[s] < 0 || seen[s]) continue;
    const px = [s]; seen[s] = 1;
    for (let q = 0; q < px.length; q++) {
      const x = px[q] % w, y = (px[q] / w) | 0;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
        let X = x + dx, Y = y + dy;
        if (wrap) { X = (X + w) % w; Y = (Y + h) % h; } else if (X < 0 || Y < 0 || X >= w || Y >= h) continue;
        const j = Y * w + X; if (seen[j] || key[j] !== key[s]) continue;
        seen[j] = 1; px.push(j);
      }
    }
    if (px.length < MIN_PATCH) out.push({ c: '#' + key[s].toString(16).padStart(6, '0'), x: s % w, y: (s / w) | 0, n: px.length });
  }
  return out;
}
const speckCheck = (what, w, h, rgba, wrap) => {
  const sp = smallPatches(w, h, rgba, wrap);
  check(sp.length === 0, 'no speck: every patch of one colour is ' + MIN_PATCH + ' pixels or more (8-connected)' + (wrap ? ', tiled' : ''),
    what + ' (' + sp.length + ' patches: ' + sp.slice(0, 4).map((s) => s.c + ' at ' + s.x + ',' + s.y + ' x' + s.n).join('; ') + ')');
};

function lookRules(rel, w, h, rgba, wrap) {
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
  check(outline === 0, 'no outline colour', rel);
  check(lone === 0, 'no lone pixel inside one other colour (no dither or noise)', rel + ' (' + lone + ' px)');
  check(colours.size <= 32, 'flat stepped tones (32 colours at most, no gradient)', rel + ' (' + colours.size + ')');
  const d = dotsIn(w, h, rgba, wrap);
  check(d === 0, 'look rule 1: no one-pixel shape (no dots)' + (wrap ? ', tiled' : ''), rel + ' (' + d + ')');
  if (colours.size >= 3 && edge.length) {
    const darkest = [...colours.keys()].sort((a, b) => lum(a) - lum(b))[0];
    const share = edge.filter((c) => c === darkest).length / edge.length;
    check(share < 0.5, 'no dark one-pixel ring (darkest colour under half the edge)', rel + ' (' + Math.round(share * 100) + '%)');
  }
}

const drawn = new Map();
for (const pic of plan.pictures) {
  const rel = pic.folder + '/' + pic.name + '.png', file = abs(rel);
  if (!fs.existsSync(file)) { check(false, 'picture exists', rel); continue; }
  const im = PNG.decode(fs.readFileSync(file)), meta = fs.existsSync(file + '.meta') ? fs.readFileSync(file + '.meta', 'utf8') : '';
  check(sources.pictures[rel] === PNG.sha(im.rgba), 'sources.json pins the picture’s pixels', rel);
  lookRules(rel, im.w, im.h, im.rgba, pic.variant !== undefined);
  speckCheck(rel, im.w, im.h, im.rgba, false);
  if (pic.variant !== undefined) speckCheck(rel, im.w, im.h, im.rgba, true);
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
  drawn.set(pic.name, r);
}

// ---- 3. the containers: size at 32 px/m, the view, top and near side, even steps, grips, weights ------------------------------
const opaqueBox = (r) => { let x0 = 1e9, y0 = 1e9, x1 = -1, y1 = -1; for (let y = 0; y < r.h; y++) for (let x = 0; x < r.w; x++) if (r.rgba[(y * r.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); } return { w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
const runs = (a) => { const o = []; let k = 1; for (let i = 1; i <= a.length; i++) { if (i < a.length && a[i] === a[i - 1]) k++; else { o.push([a[i - 1], k]); k = 1; } } return o; };
for (const piece of plan.pieces.filter((p) => p.kind === 'carry')) {
  const D = piece.dims, M = P.PPM, Q = Math.SQRT1_2, near = (a, b) => Math.abs(a - b) <= 1.5;
  for (const pic of piece.pictures) {
    const r = drawn.get(pic.name) || pic.draw(), box = opaqueBox(r), d = pic.dir, straight = d % 2 === 0, along = d % 4 === 0;
    if (straight) {
      const across = along ? D.length : D.width, deep = along ? D.width : D.length, want = deep * M * SIN + piece.top * M * COS;
      check(near(box.w, across * M), piece.label + ': straight-on width at 32 px/m', pic.name + ' ' + box.w + ' vs ' + (across * M).toFixed(1));
      check(near(box.h, want), piece.label + ': straight-on height is the 40 degree view', pic.name + ' ' + box.h + ' vs ' + want.toFixed(1));
    } else {
      const w = (D.length + D.width) * Q * M, h = (D.length + D.width) * Q * 0.5 * M + piece.top * COS * M;
      check(near(box.w, w), piece.label + ': diagonal width at 32 px/m', pic.name + ' ' + box.w + ' vs ' + w.toFixed(1));
      check(near(box.h, h), piece.label + ': diagonal height with the 2:1 depth step', pic.name + ' ' + box.h + ' vs ' + h.toFixed(1));
    }
    const n = r.stats.top + r.stats.side;
    check(r.stats.top >= 0.15 * n && r.stats.side >= 0.15 * n, 'look rule 4: top and near side both shown', pic.name + ' top ' + r.stats.top + ', side ' + r.stats.side);
    if (straight) {
      // seen straight on, the near wall is one darker flat tone (nothing drawn on it) under the near rim, so the box shows its top
      const col = (x, y) => { const o = (y * r.w + x) * 4; return r.rgba[o + 3] ? hex(r.rgba[o], r.rgba[o + 1], r.rgba[o + 2]) : null; };
      const c0 = col(r.w >> 1, r.h - 1); let rows = 0;
      for (let y = r.h - 1; y >= 0; y--) { let one = true; for (let x = 0; x < r.w; x++) { const c = col(x, y); if (c && c !== c0) one = false; } if (!one) break; rows++; }
      const rim = col(r.w >> 1, r.h - 1 - rows), want = Math.floor(piece.top * M * COS) - 1;
      check(rows >= want && rim && lum(rim) > lum(c0), piece.label + ': straight on, the near wall is one flat tone darker than the rim above it',
        pic.name + ' ' + rows + ' rows of ' + c0 + ' (want ' + want + '), rim ' + rim);
    }
    // the contents are whole drawn shapes: four to six fish in the full tray and two or three in the part tray; the lobsters a
    // dark red mass with bold shapes on it, two or more full and one or more part
    const shapes = r.stats.shapes || 0, want = { fishTray: { empty: [0, 0], part: [2, 3], full: [4, 6] }, lobsterCrate: { empty: [0, 0], part: [1, 2], full: [2, 4] } }[piece.part];
    if (want) check(shapes >= want[pic.state][0] && shapes <= want[pic.state][1], piece.label + ' ' + pic.state + ': ' + want[pic.state].join(' to ') + ' whole shapes in the contents', pic.name + ' ' + shapes);
    const prof = (fromTop) => { const o = []; for (let x = 0; x < r.w; x++) { let y = fromTop ? 0 : r.h - 1; while (y >= 0 && y < r.h && !r.rgba[(y * r.w + x) * 4 + 3]) y += fromTop ? 1 : -1; o.push(y); } return o; };
    for (const fromTop of [true, false]) {
      const p = prof(fromTop), rs = runs(p);
      if (straight) { check(new Set(p).size === 1, piece.label + ': straight-on ' + (fromTop ? 'top' : 'foot') + ' edge is flat', pic.name); continue; }
      const apex = rs.reduce((b, x, i) => ((fromTop ? x[0] < rs[b][0] : x[0] > rs[b][0]) ? i : b), 0);
      const bad = rs.filter((x, i) => i > 0 && i < rs.length - 1 && i !== apex && x[1] !== 2);
      check(bad.length === 0, 'diagonal ' + (fromTop ? 'top' : 'foot') + ' edge steps evenly, two by two', pic.name + ' runs ' + rs.map((x) => x[1]).join(','));
    }
    // the grips land on the picture, on the container's end faces
    for (const g of ['gripL', 'gripR']) {
      const [gx, gy] = B.pointPx(piece.grips[g], d, r);   // an end seen edge-on puts its grip on the picture's edge
      check(gx >= -1 && gy >= 0 && gx <= r.w + 1 && gy <= r.h, piece.label + ': ' + g + ' lands on the picture', pic.name + ' ' + gx + ',' + gy);
    }
  }
  const G = piece.grips, W8 = piece.weight;
  check(Math.abs(Math.abs(G.gripL[0]) - D.length / 2) < 1e-9 && Math.abs(Math.abs(G.gripR[0]) - D.length / 2) < 1e-9 && G.gripL[0] > 0 && G.gripR[0] < 0,
    piece.label + ': the two grips are on the two end faces, left hand at +x', JSON.stringify(G));
  check(G.gripL[1] === 0 && G.gripR[1] === 0 && G.gripL[2] === G.gripR[2] && G.gripL[2] > 0 && G.gripL[2] < piece.top, piece.label + ': the grips are level, below the top', JSON.stringify(G));
  check(W8.fullKg > W8.emptyKg && W8.emptyKg > 0 && W8.partFill > 0 && W8.partFill < 1, piece.label + ': weights recorded (empty < full, part fill between)', JSON.stringify(W8));
}
const fullKg = (part) => plan.pieces.find((p) => p.part === part).weight.fullKg;
check(Math.abs(fullKg('fishTray') - 25) <= 3, 'fish tray about 25 kg full', '' + fullKg('fishTray'));
check(Math.abs(fullKg('lobsterCrate') - 45) <= 5, 'lobster crate about 45 kg full', '' + fullKg('lobsterCrate'));
check(fullKg('clamTote') >= 25 && fullKg('clamTote') <= 35, 'clam tote a bushel of clams full (25 to 35 kg)', '' + fullKg('clamTote'));
const tray = plan.pieces.find((p) => p.part === 'fishTray').dims, crate = plan.pieces.find((p) => p.part === 'lobsterCrate').dims;
check(tray.length === 0.8 && tray.width === 0.5 && tray.height === 0.2, 'fish tray 0.80 x 0.50 x 0.20 m', JSON.stringify(tray));
check(crate.length === 0.9 && crate.width === 0.6 && crate.height === 0.35, 'lobster crate the deck catch kit’s 0.90 x 0.60 x 0.35 m', JSON.stringify(crate));

// ---- 4. the beds: size, a patch that stands alone, joins, variety, nesting -------------------------------------------------
const SB = ctx.ShellfishBeds;
const blit = (dst, dw, src, sw, sh, ox, oy) => { for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) for (let c = 0; c < 4; c++) dst[((oy + y) * dw + ox + x) * 4 + c] = src[(y * sw + x) * 4 + c]; };
const litterOf = (k) => SB.PAL[k].litter.map((h) => parseInt(h.slice(1), 16));
const opaqueAt = (w, h, rgba) => (x, y) => x >= 0 && y >= 0 && x < w && y < h && rgba[(y * w + x) * 4 + 3] > 0;
const colourAt = (w, rgba) => (x, y) => (rgba[(y * w + x) * 4] << 16) | (rgba[(y * w + x) * 4 + 1] << 8) | rgba[(y * w + x) * 4 + 2];
// the longest straight run of the outline: painted pixels in a row or column whose neighbour on one side is bare (past the
// picture's edge counts as bare, so a piece is measured as it lies alone)
function longestRun(w, h, rgba) {
  const on = opaqueAt(w, h, rgba); let best = 0;
  for (const [dx, dy] of [[0, -1], [0, 1], [-1, 0], [1, 0]]) {
    const horiz = dy !== 0, A = horiz ? h : w, Bn = horiz ? w : h;
    for (let a = 0; a < A; a++) for (let b = 0, run = 0; b < Bn; b++) {
      const x = horiz ? b : a, y = horiz ? a : b;
      if (on(x, y) && !on(x + dx, y + dy)) best = Math.max(best, ++run); else run = 0;
    }
  }
  return best;
}
// 8-connected patches of painted pixels, all colours together or (one) per colour; each a list of pixel indices
function patches(w, h, rgba, perColour, keep) {
  const on = opaqueAt(w, h, rgba), colour = colourAt(w, rgba), seen = new Uint8Array(w * h), out = [];
  for (let s = 0; s < w * h; s++) {
    const sx = s % w, sy = (s / w) | 0; if (seen[s] || !on(sx, sy) || (keep && !keep(colour(sx, sy)))) continue;
    const c0 = colour(sx, sy), px = [s]; seen[s] = 1;
    for (let q = 0; q < px.length; q++) {
      const x = px[q] % w, y = (px[q] / w) | 0;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
        const X = x + dx, Y = y + dy, j = Y * w + X;
        if (!on(X, Y) || seen[j] || (perColour && colour(X, Y) !== c0) || (keep && !keep(colour(X, Y)))) continue;
        seen[j] = 1; px.push(j);
      }
    }
    out.push({ c: c0, px });
  }
  return out;
}
const holds3x3 = (w, px) => { const set = new Set(px); return px.some((s) => { const x = s % w; if (x + 2 >= w) return false; for (let b = 0; b < 3; b++) for (let a = 0; a < 3; a++) if (!set.has(s + b * w + a)) return false; return true; }); };
// closed gaps of bare rock: 4-connected bare regions of 4 px or more that do not reach the picture's edge
function closedGaps(w, h, rgba) {
  const on = opaqueAt(w, h, rgba), seen = new Uint8Array(w * h); let n = 0;
  for (let s = 0; s < w * h; s++) {
    if (seen[s] || on(s % w, (s / w) | 0)) continue;
    const q = [s]; seen[s] = 1; let edge = false;
    for (let i = 0; i < q.length; i++) {
      const x = q[i] % w, y = (q[i] / w) | 0; if (x === 0 || y === 0 || x === w - 1 || y === h - 1) edge = true;
      for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const X = x + a, Y = y + b, j = Y * w + X; if (X >= 0 && Y >= 0 && X < w && Y < h && !seen[j] && !on(X, Y)) { seen[j] = 1; q.push(j); } }
    }
    if (!edge && q.length >= 4) n++;
  }
  return n;
}
for (const piece of plan.pieces.filter((p) => p.kind === 'bed')) {
  const k = piece.shell, lights = SB.LIGHT[k].map((h) => parseInt(h.slice(1), 16)), lit = litterOf(k);
  for (const pic of piece.pictures) {
    const r = drawn.get(pic.name), w = r.w, h = r.h, on = opaqueAt(w, h, r.rgba);
    check(r.w === 64 && r.h === 40 && r.px === 32 && r.py === 40, piece.label + ': 64 x 40 px, pivot at the middle of the near edge', pic.name);
    // a ragged patch that stands alone: bare corners, no straight run of the outline over 6 px
    const corners = [[0, 0], [w - 3, 0], [0, h - 3], [w - 3, h - 3]].every(([x0, y0]) => { for (let y = y0; y < y0 + 3; y++) for (let x = x0; x < x0 + 3; x++) if (on(x, y)) return false; return true; });
    check(corners, piece.label + ': the 3 x 3 px corners are bare rock', pic.name);
    const run = longestRun(w, h, r.rgba);
    check(run <= 6, piece.label + ': no straight run of the outline over 6 px', pic.name + ' ' + run + ' px');
    // light only in patches holding a 3 x 3 px square (no lone light cell)
    const badLight = patches(w, h, r.rgba, true).filter((p) => lights.includes(p.c) && !holds3x3(w, p.px));
    check(badLight.length === 0, piece.label + ': every light patch holds a 3 x 3 px square', pic.name + ' (' + badLight.length + ')');
    if (pic.state !== 'bare') {
      // bare rock shows through closed gaps inside the patch
      const gaps = closedGaps(w, h, r.rgba), want = pic.state === 'full' ? 2 : 1;
      check(gaps >= want, piece.label + ' ' + pic.state + ': ' + want + ' or more closed gaps of bare rock inside the outline', pic.name + ' ' + gaps);
    } else {
      // a few larger patches and shell clumps, no scatter
      const all = patches(w, h, r.rgba, false), shell = patches(w, h, r.rgba, false, (c) => !lit.includes(c));
      check(all.length >= 1 && all.length <= 4 && all.every((p) => p.px.length >= 48), piece.label + ' bare: one to four patches of 48 px or more, no scatter',
        pic.name + ' ' + all.map((p) => p.px.length).join(','));
      check(shell.every((p) => holds3x3(w, p.px)), piece.label + ' bare: every broken shell clump holds a 3 x 3 px square', pic.name + ' ' + shell.length + ' clumps');
    }
  }
  check(Math.abs(piece.groundMetres[0] - 2) < 1e-9 && Math.abs(piece.groundMetres[1] - 40 / (32 * SIN)) < 1e-3, piece.label + ': 2.00 m across, 1.94 m deep', JSON.stringify(piece.groundMetres));
  for (const st of SB.STATES) {
    // every ordered pair of variants, side by side and one above the other, put together is exactly what the field drawing
    // makes of the two (the seam cells and the near sides agree, whichever neighbour is there), and the outline across the
    // seam still has no straight run over 6 px
    for (const a of SB.VARIANTS) for (const b of SB.VARIANTS) {
      const A = SB.render(k, st, a).rgba, Bv = SB.render(k, st, b).rgba;
      const h2 = new Uint8Array(128 * 40 * 4); blit(h2, 128, A, 64, 40, 0, 0); blit(h2, 128, Bv, 64, 40, 64, 0);
      const jh = SB.renderLayout(k, [[{ state: st, variant: a }, { state: st, variant: b }]]).rgba;
      check(Buffer.compare(Buffer.from(h2), Buffer.from(jh)) === 0, piece.label + ' ' + st + ': ' + a + ' beside ' + b + ' is the field drawing, no seam', '');
      const v2 = new Uint8Array(64 * 80 * 4); blit(v2, 64, A, 64, 40, 0, 0); blit(v2, 64, Bv, 64, 40, 0, 40);
      const jv = SB.renderLayout(k, [[{ state: st, variant: a }], [{ state: st, variant: b }]]).rgba;
      check(Buffer.compare(Buffer.from(v2), Buffer.from(jv)) === 0, piece.label + ' ' + st + ': ' + a + ' above ' + b + ' is the field drawing, no seam', '');
      const runH = longestRun(128, 40, h2), runV = longestRun(64, 80, v2);
      check(runH <= 6 && runV <= 6, piece.label + ' ' + st + ': ' + a + ' beside and above ' + b + ' make no straight run over 6 px', runH + ' / ' + runV + ' px');
      check(dotsIn(128, 40, h2, true) === 0 && dotsIn(64, 80, v2, true) === 0, piece.label + ' ' + st + ': no dots across the seams of ' + a + ' and ' + b, '');
      speckCheck(piece.label + ' ' + st + ': ' + a + ' beside ' + b, 128, 40, h2, true);
      speckCheck(piece.label + ' ' + st + ': ' + a + ' above ' + b, 64, 80, v2, true);
    }
    // variants differ in the middle (beyond the joining band), so a row of pieces shows no repeat
    const mids = SB.VARIANTS.map((v) => SB.render(k, st, v).rgba);
    for (let i = 0; i < mids.length; i++) for (let j = i + 1; j < mids.length; j++) {
      let diff = 0, any = 0;
      for (let y = 8; y < 32; y++) for (let x = 8; x < 56; x++) {
        const o = (y * 64 + x) * 4, pa = mids[i][o + 3] ? (mids[i][o] << 16 | mids[i][o + 1] << 8 | mids[i][o + 2]) : -1, pb = mids[j][o + 3] ? (mids[j][o] << 16 | mids[j][o + 1] << 8 | mids[j][o + 2]) : -1;
        if (pa >= 0 || pb >= 0) { any++; if (pa !== pb) diff++; }
      }
      check(any > 0 && diff / any >= 0.4, piece.label + ' ' + st + ': variants ' + SB.VARIANTS[i] + ' and ' + SB.VARIANTS[j] + ' differ in the middle', Math.round(100 * diff / Math.max(1, any)) + '% of painted pixels');
    }
  }
  // any two pieces of different states, any variants, meet with no dots, no specks and no straight run over 6 px either
  for (const s1 of SB.STATES) for (const s2 of SB.STATES) if (s1 !== s2) for (const a of SB.VARIANTS) for (const b of SB.VARIANTS) {
    const A = SB.render(k, s1, a).rgba, Bv = SB.render(k, s2, b).rgba, h2 = new Uint8Array(128 * 40 * 4), v2 = new Uint8Array(64 * 80 * 4);
    blit(h2, 128, A, 64, 40, 0, 0); blit(h2, 128, Bv, 64, 40, 64, 0); blit(v2, 64, A, 64, 40, 0, 0); blit(v2, 64, Bv, 64, 40, 0, 40);
    const tag = s1 + ' ' + a + ' and ' + s2 + ' ' + b;
    check(dotsIn(128, 40, h2, false) === 0 && dotsIn(64, 80, v2, false) === 0, piece.label + ': ' + tag + ' beside and above leave no dots', '');
    const runH = longestRun(128, 40, h2), runV = longestRun(64, 80, v2);
    check(runH <= 6 && runV <= 6, piece.label + ': ' + tag + ' beside and above make no straight run over 6 px', runH + ' / ' + runV + ' px');
    speckCheck(piece.label + ': ' + s1 + ' ' + a + ' beside ' + s2 + ' ' + b, 128, 40, h2, false);
    speckCheck(piece.label + ': ' + s1 + ' ' + a + ' above ' + s2 + ' ' + b, 64, 80, v2, false);
  }
  // part picked is full with clumps taken out, and bare is part with more taken out (litter aside): the state swaps in place
  const shell = (rgba, i) => rgba[i * 4 + 3] && !lit.includes(rgba[i * 4] << 16 | rgba[i * 4 + 1] << 8 | rgba[i * 4 + 2]);
  for (const v of SB.VARIANTS) for (const [more, less] of [['full', 'part'], ['part', 'bare']]) {
    const A = SB.render(k, more, v).rgba, L = SB.render(k, less, v).rgba; let extra = 0;
    for (let i = 0; i < 64 * 40; i++) if (shell(L, i) && !shell(A, i)) extra++;
    check(extra === 0, piece.label + ' ' + v + ': ' + less + ' has no shellfish that ' + more + ' lacks', extra + ' px');
  }
  const cover = (st) => SB.VARIANTS.reduce((s, v) => s + SB.render(k, st, v).cover, 0) / SB.VARIANTS.length;
  check(cover('full') > 0.55 && cover('part') > 0.25 && cover('part') < 0.55 && cover('bare') < 0.25, piece.label + ': full, part picked and bare read apart',
    SB.STATES.map((s) => s + ' ' + Math.round(cover(s) * 100) + '%').join(', '));
}

// ---- 5. the set-piece rows: references resolve, anchors, identity fixtures present ---------------------------------------
const metaIndex = new Map();
for (const dir of P.DIRS) for (const f of fs.readdirSync(abs(dir)).filter((f) => f.endsWith('.png.meta'))) {
  const m = fs.readFileSync(path.join(abs(dir), f), 'utf8'); metaIndex.set(m.match(/^guid: (\w+)/m)[1], m.match(/^      internalID: (-?\d+)/m)[1]);
}
const ids = new Set();
for (const piece of plan.pieces) {
  const rel = P.SETPIECE_DIR + '/' + piece.asset + '.asset', text = fs.readFileSync(abs(rel), 'utf8'), bed = piece.kind === 'bed';
  const refs = [...text.matchAll(/Sprite: \{fileID: (-?\d+), guid: (\w+), type: 3\}/g)], sels = bed ? piece.states.length * piece.variants.length : piece.states.length;
  check(refs.length === 8 * sels, 'set-piece row has 8 frames per state' + (bed ? ' and variant' : ''), rel + ' (' + refs.length + ')');
  for (const m of refs) check(metaIndex.get(m[2]) === m[1], 'set-piece sprite reference resolves to a baked sprite', rel + ' ' + m[2]);
  check(new RegExp('^  Id: ' + piece.id.replace('.', '\\.') + '$', 'm').test(text) && /^prop\.[a-z0-9_]+$/.test(piece.id) && !ids.has(piece.id), 'set-piece id is a new prop.snake_case', piece.id);
  ids.add(piece.id);
  check(/^  PixelsPerMetre: 32$/m.test(text) && /^  ElevationDeg: 40$/m.test(text) && /^  HasLight: 0$/m.test(text), 'set-piece row: 32 px/m, 40 degrees, no light', rel);
  check(new RegExp('^  Layer: ' + (bed ? 'floor' : 'raised') + '\\n  Walk: ' + (bed ? 'on' : 'solid') + '$', 'm').test(text), 'set-piece row: layer and walk', rel);
  const guid = fs.readFileSync(abs(rel) + '.meta', 'utf8').match(/^guid: (\w+)/m)[1], fx = abs(P.FIXTURE_DIR + '/' + guid + '.json');
  const fxj = fs.existsSync(fx) ? JSON.parse(fs.readFileSync(fx, 'utf8')) : null;
  check(fxj && fxj.Guid === guid && fxj.Id === piece.id && fxj.Type === 'HiddenHarbours.Art.SetPieceDef' && fs.existsSync(fx + '.meta'), 'identity fixture for the new row', rel);
  const dirs = [...text.split('  CellSize:')[0].matchAll(/^    RigDir: (\d)$/gm)].map((m) => +m[1]);
  check(dirs.join(',') === (bed ? '0,0,0,0,0,0,0,0' : '0,7,6,5,4,3,2,1'), bed ? 'a bed does not turn: every frame is rig dir 0' : 'frames run clockwise (rig dir 0,7,6,...,1)', rel);
  if (!bed) {
    for (const [n, p] of [['gripL', piece.grips.gripL], ['gripR', piece.grips.gripR]]) {
      const re = new RegExp('- Name: ' + n + '\\n\\s+Position: \\{x: (-?[\\d.]+), y: (-?[\\d.]+), z: (-?[\\d.]+)\\}', 'g'), all = [...text.matchAll(re)];
      check(all.length === piece.states.length && all.every((m) => Math.abs(+m[1] - p[0]) < 1e-6 && Math.abs(+m[2] - p[1]) < 1e-6 && Math.abs(+m[3] - p[2]) < 1e-6),
        'set-piece row carries the ' + n + ' anchor in every state', rel);
    }
    check(/\\?"handsNeeded\\?":2/.test(text) && (text.match(/"weightKg":/g) || []).length === piece.states.length, 'set-piece row carries hands needed and the weight per state', rel);
  }
}

// ---- 6. folders, words ------------------------------------------------------------------------------------------------------
for (const dir of P.DIRS) check(fs.existsSync(abs(dir) + '.meta'), 'new folder has a meta', dir);
const words = [];
const walk = (d) => { for (const f of fs.readdirSync(d)) { const p = path.join(d, f); if (fs.statSync(p).isDirectory()) walk(p); else if (/\.(js|cjs|json|md)$/.test(f)) words.push(p); } };
walk(KIT); words.push(abs(P.CARRY_DIR + '/carryShellfishKit.contract.json'));
const NOT_THE_WORD = new RegExp('\\b' + 'pa' + 'ils?' + '\\b', 'i');
for (const f of words) check(!NOT_THE_WORD.test(fs.readFileSync(f, 'utf8')), 'the word is bucket, never the other one', path.relative(ROOT, f));

console.log((fails ? 'FAIL' : 'PASS') + ' check-kit: ' + passes + ' checks passed, ' + fails + ' failed (' + plan.pictures.length + ' pictures)');
process.exit(fails ? 1 : 0);
