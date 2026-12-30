#!/usr/bin/env node
// THE PROOF SHEETS of this kit. Plain Node 16 or later, no packages, no network: every boat is painted by her own
// rig's render(), the sheets are assembled here and written as PNG through Node's zlib.
//
//   node docs/art/rigs/new-hulls-sail-paddle-kit/checks/proofs.mjs                 # every hull and the line-up
//   node docs/art/rigs/new-hulls-sail-paddle-kit/checks/proofs.mjs --hull canoe    # one hull (and the line-up)
//
// It writes proofs/<hull>-<n>-<sheet>.png at 1x (one rig pixel = one pixel, 32 px a metre) and the same sheet
// scaled 4x by nearest neighbour as ...-4x.png (a sheet too large for that is cut into -4x-a, -4x-b, ...).
//   1 headings   the eight headings in the default scheme (a sail hull: furled, then set on a beam reach)
//   2 schemes    every scheme at SE
//   3 states     the state strip (a sail hull: also a row through the points of sail)
//   4 plan       the deck plan, drawn from the walk file alone: areas, holes, interact and reach points, the helm,
//                cleats, washboards, lamps, sitting places, a scale bar, and a numbered key
//   5 cutaway    (a ship) every cutaway key at SE and NW
//   6 lineup     kit-wide: the silhouettes at SE on one baseline beside the dory, the punt, the 30 ft sloop and the
//                side dragger, each from its own rig; a colour row and a solid black row. 1x only, as asked
//   7 wear       the cleanest and the worst wear at the eight headings
// The labels are drawn with the 3 x 5 letters below. Nothing here touches a rig's pixels: no scaling but the 4x
// copy, no blending, no outline (the older rigs are asked for outline: false; the punt and the 30 ft sloop draw
// their edge line whatever is asked, and the line-up says so).
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import zlib from 'node:zlib';
import { ROOT, BOATS, lfText, rigPath, walkPath, loadRig } from './hull-walk.mjs';

const OUT = path.join(ROOT, 'docs/art/rigs/new-hulls-sail-paddle-kit/proofs');
const FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], SE = 3, NW = 7;
const GREY = [128, 128, 128, 255], INK = [22, 26, 30, 255], PAPER = [236, 234, 226, 255], BLACK = [0, 0, 0, 255];
const MAX_SIDE = 16000;   // a PNG side longer than this is cut

// what each hull shows on sheets 1, 3 and 5. [label, render options]
const SHOW = {
  sea_kayak: {
    states: [['PADDLE STOWED', {}], ['NO PADDLE', { paddle: false }], ['STROKE 0', { stroke: 0 }], ['STROKE .25', { stroke: 0.25 }], ['STROKE .5', { stroke: 0.5 }], ['STROKE .75', { stroke: 0.75 }],
      ['RUDDER PORT', { rudder: -1 }], ['RUDDER STBD', { rudder: 1 }], ['RUDDER UP', { rudderUp: 1 }], ['ROCK FRAME 2', { rock: true, frame: 2 }], ['ROCK FRAME 6', { rock: true, frame: 6 }]] },
  canoe: {
    states: [['PADDLE STOWED', {}], ['NO PADDLE', { paddle: false }], ['STROKE 0', { stroke: 0 }], ['STROKE .25', { stroke: 0.25 }], ['STROKE .5', { stroke: 0.5 }], ['STROKE .75', { stroke: 0.75 }],
      ['PORT STROKE 0', { stroke: 0, paddleSide: -1 }], ['PORT STROKE .5', { stroke: 0.5, paddleSide: -1 }], ['ROCK FRAME 2', { rock: true, frame: 2 }], ['ROCK FRAME 6', { rock: true, frame: 6 }]] },
  sailing_dinghy: {
    sail: { furled: { hoist: 0 }, set: { hoist: 1, awa: 90, aws: 12, main: 0.12, board: 0.5 },
      points: [['IN IRONS AWA 4', { hoist: 1, awa: 4, aws: 10, main: 1, frame: 2, board: 1 }], ['CLOSE HAULED AWA 38', { hoist: 1, awa: 38, aws: 12, main: 0.76, board: 1 }], ['CLOSE REACH AWA 60', { hoist: 1, awa: 60, aws: 12, main: 0.54, board: 1 }],
        ['BEAM REACH AWA 90', { hoist: 1, awa: 90, aws: 10, main: 0.17, board: 0.5 }], ['BROAD REACH AWA 130', { hoist: 1, awa: 130, aws: 10, main: 0 }], ['RUN AWA 172', { hoist: 1, awa: 172, aws: 8, main: 0 }],
        ['PORT TACK AWA -38', { hoist: 1, awa: -38, aws: 12, main: 0.76, board: 1 }], ['PORT TACK AWA -90', { hoist: 1, awa: -90, aws: 10, main: 0.17, board: 0.5 }], ['PORT TACK AWA -172', { hoist: 1, awa: -172, aws: 8, main: 0 }],
        ['BECALMED', { hoist: 1, awa: 60, aws: 0 }], ['SHEET HARD AWS 20', { hoist: 1, awa: 38, aws: 20, main: 1, board: 1 }], ['HEEL HELD 25, CREW ABOARD', { hoist: 1, awa: -80, aws: 22, main: 0.3, heelDeg: 25, crew: 1 }], ['AWS 16, NOBODY ABOARD: 6 DEG', { hoist: 1, awa: 60, aws: 16, main: 0.54, board: 1 }], ['AWS 16, CREW ABOARD: 20 DEG', { hoist: 1, awa: 60, aws: 16, main: 0.54, board: 1, crew: 1 }]] },
    schemeOpts: { hoist: 1, awa: -90, aws: 10, main: 0.17 },
    states: [['LOWERED (DEFAULT)', {}], ['HALF HOIST', { hoist: 0.5, awa: 60, aws: 8 }], ['HOISTED', { hoist: 1, awa: 60, aws: 8 }], ['BOARD UP (DEFAULT)', { board: 0 }], ['BOARD DOWN', { board: 1 }], ['UNDERBODY, BOARD DOWN', { board: 1, underbody: true }],
      ['RUDDER PORT', { rudder: -1 }], ['RUDDER STBD', { rudder: 1 }], ['RUDDER UP', { rudderUp: 1 }], ['BOOM PUT AT +45', { hoist: 1, boom: 45, aws: 0 }], ['HEEL PUT AT -15', { heelDeg: -15 }], ['ROCK FRAME 2', { rock: true, frame: 2 }]] },
  banks_schooner: {
    stateNotes: ['SAILS ARE FURLED IN EVERY STATE: THIS RIG HAS NO SET-SAIL STATE'],
    states: [['DORIES NESTED (DEFAULT)', {}], ['DORY .25 LIFTED', { dory: 0.25 }], ['DORY .6 SWUNG OUT', { dory: 0.6 }], ['DORY 1 OVER THE SIDE', { dory: 1 }], ['SLIDES OPEN', { doorOpen: 1 }], ['ROCK FRAME 2', { rock: true, frame: 2 }], ['ONLY HULL (NO RIGGING LEVEL)', { only: 'hull' }], ['ONLY SPARS (THE RIGGING LEVEL)', { only: 'spars' }]] },
};
// the hulls the line-up stands ours beside, each painted by its own rig
const NEIGHBOURS = [
  { file: 'doryIsoRig.js', sym: 'DoryIso', label: 'DORY', opts: { outline: false } },
  { file: 'puntIsoRig.js', sym: 'PuntIso', label: 'PUNT', opts: { outline: false } },
  { file: 'sail-rig-kit/sloop-30/sloopIsoRig.js', sym: 'SloopIso', label: 'SLOOP 30 SET', opts: { awa: 90, aws: 12, outline: false } },
  { file: 'sail-rig-kit/sloop-30/sloopIsoRig.js', sym: 'SloopIso', label: 'SLOOP 30 STOWED', opts: { hoist: 0, cover: true, furl: 1, aws: 0, outline: false } },
  { file: 'sideDraggerIsoRig.js', sym: 'SideDraggerIso', label: 'SIDE DRAGGER', opts: { outline: false } },
];

// ---- PNG and the canvas ---------------------------------------------------------------------------------------
const CRC = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (b) => { let c = 0xffffffff; for (let i = 0; i < b.length; i++) c = CRC[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
function writePng(file, w, h, rgba) { const raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1);
  const ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6;
  fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))])); }

const FONT = { A: '.#.#.####.##.#', B: '##.#.###.#.###.', C: '.###..#..#...##', D: '##.#.##.##.###.', E: '####..##.#..###', F: '####..##.#..#..', G: '.###..#.##.#.##', H: '#.##.####.##.#',
  I: '###.#..#..#.###', J: '..#..#..##.#.#.', K: '#.##.###.#.##.#', L: '#..#..#..#..###', M: '#.######.##.##.#', N: '##.#.##.##.##.#', O: '.#.#.##.##.#.#.', P: '##.#.###.#..#..',
  Q: '.#.#.##.#.#..##', R: '##.#.###.#.##.#', S: '.###...#...###.', T: '###.#..#..#..#.', U: '#.##.##.##.####', V: '#.##.##.##.#.#.', W: '#.##.##.######.#', X: '#.##.#.#.#.##.#',
  Y: '#.##.#.#..#..#.', Z: '###..#.#.#..###', 0: '###.#.##.##.####'.slice(0, 15), 1: '.#.##..#..#.###', 2: '##...#.#.#..###', 3: '##...#.#...###.', 4: '#.##.####..#..#', 5: '####..##...###.',
  6: '.###..##.#.#.#.', 7: '###..#.#..#..#.', 8: '.#.#.#.#.#.#.#.', 9: '.#.#.#.##..###.', ' ': '...............', '.': '.............#.', ',': '..........#.#..', ':': '....#.....#....',
  '-': '......###......', '/': '..#..#.#.#..#..', '(': '.#.#..#..#...#.', ')': '.#...#..#..#.#.', '+': '....#.###.#....', '=': '...###...###...', '%': '#....#.#.#....#', "'": '.#..#..........',
  '<': '..#.#.#...#...#', '>': '#...#...#.#.#..', '*': '...#.#.#.#.#...', '_': '............###', '#': '#.#####.#####.#', '?': '##...#.#.....#.' };
FONT['0'] = '####.##.##.####'; FONT['8'] = '####.#####.####'; FONT['9'] = '####.####..####'; FONT['6'] = '####..####.####'; FONT.A = '.#.#.#####.##.#'; FONT.H = '#.##.#####.##.#';
FONT.M = '#.#####.##.##.#'; FONT.W = '#.##.##.#####.#';

class Img {
  constructor(w, h, bg) { this.w = w; this.h = h; this.d = new Uint8ClampedArray(w * h * 4); if (bg) for (let i = 0; i < w * h; i++) this.d.set(bg, i * 4); }
  px(x, y, c) { x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; this.d.set(c, (y * this.w + x) * 4); }
  rect(x, y, w, h, c) { for (let j = 0; j < h; j++) for (let i = 0; i < w; i++) this.px(x + i, y + j, c); }
  frame(x, y, w, h, c) { for (let i = 0; i < w; i++) { this.px(x + i, y, c); this.px(x + i, y + h - 1, c); } for (let j = 0; j < h; j++) { this.px(x, y + j, c); this.px(x + w - 1, y + j, c); } }
  line(x0, y0, x1, y1, c) { x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1); const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1; let e = dx + dy;
    for (;;) { this.px(x0, y0, c); if (x0 === x1 && y0 === y1) break; const e2 = 2 * e; if (e2 >= dy) { e += dy; x0 += sx; } if (e2 <= dx) { e += dx; y0 += sy; } } }
  poly(pts, c) { for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length]; this.line(a[0], a[1], b[0], b[1], c); } }
  fill(pts, c, holes) { let y0 = Infinity, y1 = -Infinity; for (const p of pts) { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
    const rings = [pts].concat(holes || []);
    for (let y = Math.floor(y0); y <= Math.ceil(y1); y++) { const xs = [], yc = y + 0.5;
      for (const r of rings) for (let i = 0; i < r.length; i++) { const a = r[i], b = r[(i + 1) % r.length]; if ((a[1] <= yc) !== (b[1] <= yc)) xs.push(a[0] + (yc - a[1]) / (b[1] - a[1]) * (b[0] - a[0])); }
      xs.sort((a, b) => a - b); for (let k = 0; k + 1 < xs.length; k += 2) for (let x = Math.ceil(xs[k] - 0.5); x <= Math.floor(xs[k + 1] - 0.5); x++) this.px(x, y, c); } }
  text(s, x, y, c) { s = String(s).toUpperCase(); let X = x; for (const ch of s) { const g = FONT[ch] || FONT['?']; for (let i = 0; i < 15; i++) if (g[i] === '#') this.px(X + i % 3, y + (i / 3 | 0), c); X += 4; } return X; }
  blit(src, sw, sh, ox, oy, solid) { for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) { const j = (y * sw + x) * 4; if (!src[j + 3]) continue; const X = ox + x, Y = oy + y; if (X < 0 || Y < 0 || X >= this.w || Y >= this.h) continue;
    const i = (Y * this.w + X) * 4; if (solid) this.d.set(solid, i); else { this.d[i] = src[j]; this.d[i + 1] = src[j + 1]; this.d[i + 2] = src[j + 2]; this.d[i + 3] = 255; } } }
  crop(x0, w) { const o = new Img(w, this.h); for (let y = 0; y < this.h; y++) o.d.set(this.d.subarray((y * this.w + x0) * 4, (y * this.w + x0 + w) * 4), y * w * 4); return o; }
  scale(k) { const o = new Img(this.w * k, this.h * k); const src = new Uint32Array(this.d.buffer), dst = new Uint32Array(o.d.buffer);
    for (let y = 0; y < o.h; y++) { const sy = (y / k | 0) * this.w, dy = y * o.w; for (let x = 0; x < o.w; x++) dst[dy + x] = src[sy + (x / k | 0)]; } return o; }
}
const textW = (s) => String(s).length * 4 - 1;
const written = [];
function save(img, name, only1x) { const f = path.join(OUT, name + '.png'); writePng(f, img.w, img.h, img.d); written.push(name + '.png ' + img.w + ' x ' + img.h);
  if (only1x) return;
  if (img.w * 4 <= MAX_SIDE) { const b = img.scale(4); writePng(path.join(OUT, name + '-4x.png'), b.w, b.h, b.d); written.push(name + '-4x.png ' + b.w + ' x ' + b.h); return; }
  const per = Math.floor(MAX_SIDE / 4), n = Math.ceil(img.w / per);
  for (let i = 0; i < n; i++) { const w = Math.min(per, img.w - i * per), b = img.crop(i * per, w).scale(4), nm = name + '-4x-' + String.fromCharCode(97 + i) + '.png'; writePng(path.join(OUT, nm), b.w, b.h, b.d); written.push(nm + ' ' + b.w + ' x ' + b.h); } }

// a grid of rendered cells: rows of [label, rgba]; every cell W x H, a caption under it, a title over the sheet
// a big cell (the schooner's) is trimmed to the painted box of the sheet's cells, the same box for every cell
function trimCells(W, H, rows) { let x0 = W, x1 = -1, y0 = H, y1 = -1;
  for (const r of rows) for (const c of r) { const a = c[1]; if (!a) continue; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (a[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; } }
  x0 = Math.max(0, x0 - 4); y0 = Math.max(0, y0 - 4); const w = Math.min(W, x1 + 5) - x0, h = Math.min(H, y1 + 5) - y0;
  return { W: w, H: h, rows: rows.map((r) => r.map((c) => { if (!c[1]) return c; const b = new Uint8ClampedArray(w * h * 4); for (let y = 0; y < h; y++) b.set(c[1].subarray(((y + y0) * W + x0) * 4, ((y + y0) * W + x0 + w) * 4), y * w * 4); return [c[0], b, c[2]]; })) }; }
const BIG = 600;
function grid(title, W, H, rows, notes) { if (W > BIG) { const flat = [].concat(...rows), t = trimCells(W, H, wrap(flat, flat.length > 4 ? 4 : flat.length)); W = t.W; H = t.H; rows = t.rows; }
  const cols = Math.max.apply(null, rows.map((r) => r.length)), PAD = 4, CAP = 9, TOP = 10 + (notes ? notes.length * 7 : 0);
  const img = new Img(Math.max(cols * (W + PAD) + PAD, textW(title) + 8, ...(notes || []).map((n) => textW(n) + 8)), TOP + rows.length * (H + CAP + PAD) + PAD, GREY);
  img.text(title, 4, 3, INK); (notes || []).forEach((n, i) => img.text(n, 4, 10 + i * 7, INK));
  rows.forEach((r, j) => r.forEach((c, i) => { const x = PAD + i * (W + PAD), y = TOP + j * (H + CAP + PAD); if (c[1]) img.blit(c[1], W, H, x, y, c[2]); img.text(c[0], x + 1, y + H + 2, INK); }));
  return img; }
function wrap(cells, n) { const rows = []; for (let i = 0; i < cells.length; i += n) rows.push(cells.slice(i, i + n)); return rows; }

// ---- the deck plan, from the walk file alone (and the rig's loft for the sheer, drawn pale under it) -------------
const AREA_TONES = [[196, 178, 120, 255], [150, 186, 160, 255], [176, 160, 196, 255], [200, 160, 140, 255], [150, 176, 204, 255], [190, 190, 150, 255]];
function planSheet(boat, H, walk) { const S = 32, L = walk.loa_m, B = walk.beam_m;
  // one panel a level: the areas grouped by their cutaway key (an open boat has one)
  const keys = []; for (const a of walk.walk.areas) if (!keys.includes(a.cut)) keys.push(a.cut);
  const legend = [], marks = [];
  const add = (kind, id, p, extra) => { const n = legend.length + 1; legend.push(n + ' ' + kind + ' ' + id + (extra ? ' ' + extra : '')); marks.push({ n, kind, p, key: extra && extra.key }); return n; };
  const zs = (p) => 'Z ' + (+p.z).toFixed(2);
  const A = walk.anchors || {};
  if (walk.walk.spawn) add('SPAWN', walk.walk.spawn.area, walk.walk.spawn);
  if (A.helm) add('HELM', '(ANCHOR)', A.helm, zs(A.helm));
  if (A.tiller) add('TILLER', '(ANCHOR)', A.tiller, zs(A.tiller));
  if (A.wheel) add('WHEEL', '(ANCHOR)', A.wheel, zs(A.wheel));
  if (A.ladder) add('LADDER', '(ANCHOR)', A.ladder, zs(A.ladder));
  for (const s of A.seats || []) add('SEAT', s.id, s, zs(s) + ' WAITS ON SIT');
  for (const s of A.navLamps || []) add('LAMP', s.id, s, zs(s));
  for (const it of walk.interact || []) { add('USE', it.id + ' AT', it.at, zs(it.at)); if (it.reach) add('REACH', it.id, it.reach, zs(it.reach) + (it.waitsOn ? ' WAITS ON ' + it.waitsOn.join('+') : '')); }
  for (const c of walk.cleats || []) add((c.type || 'CLEAT'), c.id, { x: c.pos[0], y: c.pos[1], z: c.pos[2] }, 'Z ' + c.pos[2].toFixed(2));
  for (const e of walk._excluded || []) if (e.of === 'seat' && e.at && !(A.seats || []).some((s) => s.id === e.id)) add('SEAT', e.id, e.at, zs(e.at) + ' WAITS ON SIT');
  const areaLines = walk.walk.areas.map((a, i) => 'AREA ' + a.id + ' Z ' + (a.z != null ? (+a.z).toFixed(2) : 'RAMP') + ' CUT ' + a.cut + (a.holes && a.holes.length ? ' HOLES ' + a.holes.length : ''));
  const wb = (walk.washboards || []).map((w) => 'WASHBOARD ' + w.side + ' ' + w.width_m + ' M');
  const noWb = (walk._excluded || []).find((e) => e.of === 'washboards');
  const lines = areaLines.concat(wb, noWb ? ['NO WASHBOARDS: SEE _EXCLUDED'] : [], (A.navLamps || []).length ? [] : ['NO FIXED LAMPS'], legend,
    ['', 'SQUARE = USE POINT  CROSS = REACH (FEET)', 'RING = SEAT  DIAMOND = CLEAT/EYE', 'DOT = ANCHOR  DASH = HOLE']);
  const PW = Math.ceil(B * S) + 90, PH = Math.ceil(L * S) + 44, LEG = Math.max.apply(null, lines.map(textW)) + 10;
  const img = new Img(keys.length * PW + LEG + 6, Math.max(PH, lines.length * 7 + 22) + 12, PAPER);
  img.text(boat.hull + ' 4 DECK PLAN FROM THE WALK FILE. 32 PX = 1 M. BOW UP, STARBOARD RIGHT', 4, 3, INK);
  keys.forEach((key, k) => { const ox = k * PW + PW / 2, oy = 14 + 22 + (L / 2) * S; const X = (x) => ox + x * S, Y = (y) => oy - y * S;
    img.text('CUT ' + key, k * PW + 4, 12, INK);
    // the sheer, pale, from the rig's loft
    if (H.loft && H.loft.station) { const o = [], N = 80; for (let i = 0; i <= N; i++) { const st = H.loft.station(i / N); o.push([X(st.ws), Y(st.y)]); } for (let i = N; i >= 0; i--) { const st = H.loft.station(i / N); o.push([X(-st.ws), Y(st.y)]); }
      img.fill(o, [214, 212, 204, 255]); img.poly(o, [120, 124, 128, 255]); }
    walk.walk.areas.forEach((a, i) => { if (a.cut !== key) return; const P = a.poly.map((p) => [X(p[0]), Y(p[1])]), Hs = (a.holes || []).map((h) => h.map((p) => [X(p[0]), Y(p[1])]));
      img.fill(P, AREA_TONES[i % AREA_TONES.length], Hs); img.poly(P, INK); for (const h of Hs) for (let j = 0; j < h.length; j++) { const p = h[j], q = h[(j + 1) % h.length]; if (j % 2 === 0) img.line(p[0], p[1], q[0], q[1], [150, 40, 40, 255]); } });
    for (const w of walk.washboards || []) { const P = w.outer_edge.map((p) => [X(p[0]), Y(p[1])]); for (let j = 0; j + 1 < P.length; j++) img.line(P[j][0], P[j][1], P[j + 1][0], P[j + 1][1], [40, 90, 160, 255]); }
    if (k === 0) { img.rect(X(-B / 2) - 30, Y(-L / 2) + 12, S, 2, INK); img.text('1 M', X(-B / 2) - 30, Y(-L / 2) + 16, INK); }
    // the marks, each numbered beside the hull with a leader
    const here = marks.filter((m) => keys.length === 1 || (m.p.area ? walk.walk.areas.find((a) => a.id === m.p.area) : null) || true);
    const slots = { '-1': [], 1: [] };
    here.slice().sort((a, b) => b.p.y - a.p.y).forEach((m, idx) => { const side = m.p.x > 0.01 ? 1 : m.p.x < -0.01 ? -1 : (idx % 2 ? -1 : 1); let ly = Y(m.p.y) - 2; const used = slots[side];
      while (used.some((u) => Math.abs(u - ly) < 7)) ly += 1; used.push(ly);
      const px = X(m.p.x), py = Y(m.p.y), lx = side > 0 ? X(B / 2) + 12 : X(-B / 2) - 12 - textW(m.n);
      const C = m.kind === 'REACH' ? [30, 110, 60, 255] : m.kind === 'USE' ? [170, 40, 40, 255] : m.kind === 'SEAT' ? [40, 70, 170, 255] : INK;
      img.line(px, py, side > 0 ? lx - 2 : lx + textW(m.n) + 2, ly + 2, [150, 150, 150, 255]);
      if (m.kind === 'USE') img.frame(Math.round(px) - 2, Math.round(py) - 2, 5, 5, C);
      else if (m.kind === 'REACH') { img.line(px - 2, py - 2, px + 2, py + 2, C); img.line(px - 2, py + 2, px + 2, py - 2, C); }
      else if (m.kind === 'SEAT') { img.frame(Math.round(px) - 3, Math.round(py) - 3, 7, 7, C); img.px(px - 3, py - 3, PAPER); img.px(px + 3, py - 3, PAPER); img.px(px - 3, py + 3, PAPER); img.px(px + 3, py + 3, PAPER); }
      else if (/CLEAT|EYE|BITT|RING|POST/i.test(m.kind)) { img.line(px, py - 3, px + 3, py, C); img.line(px + 3, py, px, py + 3, C); img.line(px, py + 3, px - 3, py, C); img.line(px - 3, py, px, py - 3, C); }
      else img.rect(Math.round(px) - 1, Math.round(py) - 1, 3, 3, C);
      img.text(m.n, lx, ly, C); }); });
  lines.forEach((l, i) => img.text(l, keys.length * PW + 4, 14 + i * 7, INK));
  return img; }

// ---- one hull's sheets ------------------------------------------------------------------------------------------
function sheets(boat) { const { H } = loadRig(boat), show = SHOW[boat.hull] || { states: [['DEFAULT', {}]] }, W = H.W, Hh = H.H, id = boat.hull, dflt = H.defaultScheme;
  const eight = (label, o) => FACINGS.map((f, d) => [f + (label ? ' ' + label : ''), H.render(d, o)]);
  // 1 headings
  const rows1 = show.sail ? [eight('FURLED', show.sail.furled), eight('SET, BEAM REACH', show.sail.set)] : [eight('', {})];
  save(grid(id + ' 1 EIGHT HEADINGS, SCHEME ' + dflt + (show.sail ? '. ROW 1 FURLED, ROW 2 SAIL SET ON A BEAM REACH' : ''), W, Hh, rows1), id + '-1-headings');
  // 2 schemes
  save(grid(id + ' 2 EVERY SCHEME AT SE. THE DEFAULT IS ' + dflt, W, Hh, wrap(H.schemeIds.map((s) => [s + (s === dflt ? ' (DEFAULT)' : ''), H.render(SE, Object.assign({ scheme: s }, show.schemeOpts || {}))]), 4)), id + '-2-schemes');
  // 3 states
  const rows3 = wrap(show.states.map(([l, o]) => [l, H.render(SE, o)]), 6);
  if (show.sail && show.sail.points) for (const r of wrap(show.sail.points.map(([l, o]) => [l, H.render(SE, o)]), 6)) rows3.push(r);
  save(grid(id + ' 3 STATES AT SE' + (show.sail ? '. THE LAST ROWS RUN THROUGH THE POINTS OF SAIL' : ''), W, Hh, rows3, show.stateNotes), id + '-3-states');
  // 4 plan
  const walk = JSON.parse(lfText(walkPath(boat)));
  save(planSheet(boat, H, walk), id + '-4-plan');
  // 5 cutaway (a ship)
  if (walk.kind === 'ship' && H.geometry().cutaway) { const keys = Object.keys(H.geometry().cutaway.gate);
    save(grid(id + ' 5 CUTAWAY, EVERY KEY AT SE AND NW', W, Hh, [keys.map((k) => ['SE ' + k, H.renderCut(SE, k, show.cutOpts || {})]), keys.map((k) => ['NW ' + k, H.renderCut(NW, k, show.cutOpts || {})])]), id + '-5-cutaway'); }
  // 7 wear
  if (H.WEAR) { const wo = show.wearOpts || {};
    save(grid(id + ' 7 WEAR. ROW 1 THE CLEANEST (EVERY TRACK AT STEP 0), ROW 2 THE WORST (' + JSON.stringify(H.WEAR.worst).replace(/["{}]/g, '').replace(/,/g, ', ') + ')', W, Hh,
      [eight('CLEAN', Object.assign({ wear: {} }, wo)), eight('WORST', Object.assign({ wear: H.WEAR.worst }, wo))]), id + '-7-wear'); }
  return { H, show }; }

// ---- the line-up ------------------------------------------------------------------------------------------------
function lineup() { const cells = [];
  for (const n of NEIGHBOURS) { const ctx = {}; ctx.globalThis = ctx; vm.createContext(ctx); vm.runInContext(lfText(path.join(ROOT, 'docs/art/rigs', n.file)), ctx, { filename: n.file });
    const R = ctx[n.sym]; cells.push({ label: n.label, a: R.render(SE, n.opts), W: R.W, H: R.H, py: R.pivot.y, ours: false }); }
  for (const boat of BOATS) { if (!fs.existsSync(rigPath(boat))) continue; const { H } = loadRig(boat), show = SHOW[boat.hull] || {};
    if (show.sail) { cells.push({ label: boat.hull + ' SET', a: H.render(SE, show.sail.set), W: H.W, H: H.H, py: H.pivot.y, ours: true }); cells.push({ label: boat.hull + ' FURLED', a: H.render(SE, show.sail.furled), W: H.W, H: H.H, py: H.pivot.y, ours: true }); }
    else cells.push({ label: boat.hull, a: H.render(SE, {}), W: H.W, H: H.H, py: H.pivot.y, ours: true }); }
  // trim each cell to its painted columns; the baseline is every rig's pivot row (the keel bottom amidships)
  for (const c of cells) { let x0 = c.W, x1 = -1, y0 = c.H, y1 = -1; for (let y = 0; y < c.H; y++) for (let x = 0; x < c.W; x++) if (c.a[(y * c.W + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
    c.x0 = x0; c.w = x1 - x0 + 1; c.up = c.py - y0; c.down = y1 - c.py; }
  const GAP = 10, up = Math.max.apply(null, cells.map((c) => c.up)), down = Math.max.apply(null, cells.map((c) => c.down)), rowH = up + down + 22;
  const widths = cells.map((c) => Math.max(c.w, textW(c.label)) + GAP), total = widths.reduce((a, b) => a + b, GAP);
  const img = new Img(Math.max(total, 420), 18 + rowH * 2, GREY);
  img.text('6 LINE-UP AT SE, 1X, 32 PX = 1 M, ONE BASELINE (EACH RIG\'S PIVOT ROW: KEEL BOTTOM AMIDSHIPS). ROW 1 COLOUR, ROW 2 SOLID BLACK', 4, 3, INK);
  img.text('EACH HULL FROM ITS OWN RIG. DORY, PUNT, SLOOP 30 AND SIDE DRAGGER ARE THE FLEET\'S, UNTOUCHED. THE PUNT AND THE SLOOP DRAW THEIR OWN EDGE LINE: NO OPTION DROPS IT', 4, 10, INK);
  for (let r = 0; r < 2; r++) { let x = GAP; const base = 18 + r * rowH + up + 2;
    img.line(4, base, img.w - 5, base, [112, 112, 112, 255]);
    cells.forEach((c, i) => { const ox = x + ((widths[i] - GAP - c.w) >> 1); img.blit(c.a, c.W, c.H, ox - c.x0, base - c.py, r ? BLACK : null); img.text(c.label, x, base + down + 4, INK); x += widths[i]; }); }
  save(img, 'kit-6-lineup', true); }

const only = process.argv.includes('--hull') ? process.argv[process.argv.indexOf('--hull') + 1] : null;
fs.mkdirSync(OUT, { recursive: true });
for (const boat of BOATS) { if (only && boat.hull !== only) continue; if (!fs.existsSync(rigPath(boat))) { console.log('no rig for ' + boat.hull + ': skipped'); continue; } sheets(boat); }
lineup();
console.log(written.join('\n'));
