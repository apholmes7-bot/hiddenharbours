#!/usr/bin/env node
// THE PROOF SHEETS of the cargo kit's hulls: every picture is the rig's own render() / renderCut(), composed onto a
// plain ground. Plain Node 16 or later, no packages, no network; PNGs are written with Node's own zlib.
//
//   node docs/art/rigs/new-hulls-cargo-kit/checks/proofs.mjs                 # every sheet, 1x and -4x (nearest neighbour)
//   node docs/art/rigs/new-hulls-cargo-kit/checks/proofs.mjs --hull island_landing_craft
//   node docs/art/rigs/new-hulls-cargo-kit/checks/proofs.mjs --only headings # one kind of sheet
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';
import { ROOT, BOATS, lfText, rigPath, walkPath } from './hull-walk.mjs';

const KIT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), OUT = path.join(KIT, 'proofs');
const FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], SE = 3, NW = 7;
const GROUND = '#6e7a80', INK = '#e8eef0', DIM = '#16242e', SAND = '#d8c39a', SEA = '#2f6079';   // master palette: slate, paper white, deepwater navy, sand, sea
const args = process.argv.slice(2), opt = (k) => { const i = args.indexOf(k); return i < 0 ? null : args[i + 1]; };
const ONLY_HULL = opt('--hull'), ONLY = opt('--only');

/* ---------- png ---------- */
const CRC = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (buf) => { let c = 0xffffffff; for (let i = 0; i < buf.length; i++) c = CRC[(c ^ buf[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
function png(rgba, w, h) {
  const raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); }
  const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type, 'ascii'), data]);
    const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

/* ---------- a sheet ---------- */
const rgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
// a 3x5 pixel font for the labels (the wear tool's)
const FONT = { A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100',
  G: '011100101101011', H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111',
  M: '101111111101101', N: '110101101101101', O: '010101101101010', P: '110101110100100', Q: '010101101111011', R: '110101110101101',
  S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101', X: '101101010101101',
  Y: '101101010010010', Z: '111001010100111', 0: '111101101101111', 1: '010110010010111', 2: '110001010100111', 3: '110001010001110',
  4: '101101111001001', 5: '111100110001110', 6: '011100111101111', 7: '111001010010010', 8: '111101111101111', 9: '111101111001110',
  '-': '000000111000000', '/': '001001010100100', '.': '000000000000010', ':': '000010000010000', ' ': '000000000000000', '>': '100010001010100',
  '+': '000010111010000', '_': '000000000000111', ',': '000000000010100', '(': '010100100100010', ')': '010001001001010', '=': '000111000111000' };
class Sheet {
  constructor(w, h, ground) { this.w = w; this.h = h; this.px = new Uint8ClampedArray(w * h * 4); this.rect(0, 0, w, h, ground || GROUND); }
  set(x, y, c) { if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; const i = (y * this.w + x) * 4; this.px[i] = c[0]; this.px[i + 1] = c[1]; this.px[i + 2] = c[2]; this.px[i + 3] = 255; }
  rect(x0, y0, w, h, hex) { const c = rgb(hex); for (let y = y0; y < y0 + h; y++) for (let x = x0; x < x0 + w; x++) this.set(x, y, c); }
  // a rendered cell (rgba, cell width), its box, onto (x0, y0); solid: paint every opaque pixel that colour
  blit(im, W, box, x0, y0, solid) { const s = solid ? rgb(solid) : null;
    for (let y = box.y0; y <= box.y1; y++) for (let x = box.x0; x <= box.x1; x++) { const si = (y * W + x) * 4; if (!im[si + 3]) continue;
      this.set(x0 + x - box.x0, y0 + y - box.y0, s || [im[si], im[si + 1], im[si + 2]]); } }
  text(s, x, y, hex) { const c = rgb(hex || INK); let cx = x;
    for (const ch of String(s).toUpperCase()) { const g = FONT[ch] || FONT[' '];
      for (let r = 0; r < 5; r++) for (let q = 0; q < 3; q++) if (g[r * 3 + q] === '1') this.set(cx + q, y + r, c);
      cx += 4; } }
  line(x0, y0, x1, y1, hex) { const c = rgb(hex), n = Math.max(1, Math.ceil(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0))));
    for (let i = 0; i <= n; i++) this.set(Math.round(x0 + (x1 - x0) * i / n), Math.round(y0 + (y1 - y0) * i / n), c); }
  poly(pts, hex) { for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length]; this.line(a[0], a[1], b[0], b[1], hex); } }
  fill(pts, hex, holes) { const c = rgb(hex); let y0 = Infinity, y1 = -Infinity, x0 = Infinity, x1 = -Infinity;
    for (const p of pts) { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); }
    for (let y = Math.floor(y0); y <= Math.ceil(y1); y++) for (let x = Math.floor(x0); x <= Math.ceil(x1); x++)
      if (pip([x + 0.5, y + 0.5], pts) && !(holes || []).some((h) => pip([x + 0.5, y + 0.5], h))) this.set(x, y, c); }
  write(stem) { fs.mkdirSync(OUT, { recursive: true }); fs.writeFileSync(path.join(OUT, stem + '.png'), png(this.px, this.w, this.h));
    const K = 4, big = new Uint8ClampedArray(this.w * K * this.h * K * 4);
    for (let y = 0; y < this.h * K; y++) for (let x = 0; x < this.w * K; x++) { const s = ((y / K | 0) * this.w + (x / K | 0)) * 4, d = (y * this.w * K + x) * 4;
      big[d] = this.px[s]; big[d + 1] = this.px[s + 1]; big[d + 2] = this.px[s + 2]; big[d + 3] = 255; }
    fs.writeFileSync(path.join(OUT, stem + '-4x.png'), png(big, this.w * K, this.h * K));
    console.log('sheet  proofs/' + stem + '.png (+ -4x)  ' + this.w + ' x ' + this.h); }
}
const pip = (pt, poly) => { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const a = poly[i], b = poly[j];
  if ((a[1] > pt[1]) !== (b[1] > pt[1]) && pt[0] < (b[0] - a[0]) * (pt[1] - a[1]) / ((b[1] - a[1]) || 1e-12) + a[0]) c = !c; } return c; };
const boxOf = (ims, W, H) => { let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (const im of ims) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (im[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x0, y0, x1, y1, w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
const PAD = 8, TOP = 16;
// a row of pictures sharing one box, each under its label
function rowSheet(title, cells, W, H, perRow, ground) {
  const box = boxOf(cells.map((c) => c.im), W, H), n = perRow || cells.length, rows = Math.ceil(cells.length / n);
  const sh = new Sheet(PAD + n * (box.w + PAD), TOP + rows * (box.h + PAD + 8) + 2, ground);
  sh.text(title, PAD, 5);
  cells.forEach((c, i) => { const x = PAD + (i % n) * (box.w + PAD), y = TOP + (i / n | 0) * (box.h + PAD + 8); sh.text(c.label, x, y, INK); sh.blit(c.im, W, box, x, y + 8, c.solid); });
  return sh;
}

/* ---------- the rigs ---------- */
function load(file, sym) { const c = {}; c.globalThis = c; vm.createContext(c); vm.runInContext(lfText(file), c, { filename: path.basename(file) }); return c[sym]; }
const kitHull = (boat) => load(rigPath(boat), boat.sym).byId(boat.hull);

/* ---------- 1. eight headings · 2. schemes · 3. gear and load · 5. cutaway ---------- */
function headings(boat, H) { rowSheet(boat.hull + ' - eight headings - scheme ' + H.defaultScheme + ' - 32 px per m', FACINGS.map((f, d) => ({ label: f, im: H.render(d, {}) })), H.W, H.H, 4).write(boat.hull + '-headings'); }
function schemes(boat, H) { rowSheet(boat.hull + ' - every paint scheme - SE', H.schemeIds.map((s) => ({ label: s + (s === H.defaultScheme ? ' (default)' : ''), im: H.render(SE, { scheme: s }) })), H.W, H.H, 4).write(boat.hull + '-schemes'); }
function gear(boat, H) {
  const g = H.geometry(), keys = Object.keys(g.states), cells = [], all = {};
  for (const k of keys) all[k] = 1;
  for (const d of [SE, NW]) {
    cells.push({ label: FACINGS[d] + ' all at 0', im: H.render(d, {}) });
    for (const k of keys) cells.push({ label: FACINGS[d] + ' ' + k + ' 1', im: H.render(d, { [k]: 1 }) });
    cells.push({ label: FACINGS[d] + ' all at 1', im: H.render(d, all) });
  }
  rowSheet(boat.hull + ' - gear and load - every moving part at both ends of its range', cells, H.W, H.H, keys.length + 2).write(boat.hull + '-gear');
}
function cutaway(boat, H) {
  const g = H.geometry(), keys = Object.keys(g.cutaway.gate), cells = [];
  for (const k of keys) for (const d of [SE, NW]) cells.push({ label: k + ' ' + FACINGS[d], im: H.renderCut(d, k, {}) });
  rowSheet(boat.hull + ' - cutaway - renderCut at every key - SE and NW', cells, H.W, H.H, keys.length > 3 ? 4 : keys.length * 2).write(boat.hull + '-cutaway');
  const main = boat.mainKey || keys.find((k) => /bridge|wheel/.test(k)) || keys[0];
  rowSheet(boat.hull + ' - cutaway key ' + main + ' - eight headings', FACINGS.map((f, d) => ({ label: f, im: H.renderCut(d, main, {}) })), H.W, H.H, 4).write(boat.hull + '-cutaway-' + main);
}

/* ---------- 4. the deck plan, drawn from the walk file over the hull's outline ---------- */
function deckplan(boat, H) {
  const w = JSON.parse(lfText(walkPath(boat))), K = boat.planPx || 40, M = 40;
  // the outline: every exterior face's plan, bow to the right (x -> down, y -> right)
  let y0 = Infinity, y1 = -Infinity, x0 = Infinity, x1 = -Infinity; const F = H.faceList({});
  for (const f of F) for (const p of f.v) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
  const zs = Array.from(new Set(w.walk.areas.filter((a) => a.z != null).map((a) => a.cut))), cuts = Object.keys(H.geometry().cutaway.gate);
  const PW = Math.max(900, Math.ceil((y1 - y0) * K) + 2 * M), PH = Math.ceil((x1 - x0) * K) + 2 * M + 10;
  const sh = new Sheet(PW, TOP + cuts.length * PH + 70, '#a7b0b3');
  // labels never overprint each other: one that would is moved down, a line at a time, until it is clear
  const placed = [];
  const lab = (t, x, y, col) => { const w = String(t).length * 4 + 2; let yy = y;
    for (let n = 0; n < 40 && placed.some((r) => x < r.x + r.w && r.x < x + w && yy < r.y + 7 && r.y < yy + 7); n++) yy += 7;
    placed.push({ x, y: yy, w }); sh.text(t, x, yy, col); };
  sh.text(boat.hull + ' - deck plan from the walk file - ' + K + ' px per m - bow to the right, starboard down', PAD, 5, DIM);
  const COL = { area: '#e8eef0', stair: '#e8b23a', ladder: '#e07b27', hole: '#a7b0b3', hull: '#6e7a80', edge: '#16242e', reach: '#c0392b', berth: '#4a8aa6', helm: '#2ba39a', cleat: '#241a14', wash: '#7fa87e', nav: '#f4d58d', cargo: '#8a6f4e', ex: '#b49a74' };
  cuts.forEach((cut, ci) => {
    const oy = TOP + ci * PH + 10, X = (y) => Math.round(M + (y - y0) * K), Y = (x) => Math.round(oy + M + (x - x0) * K), P = (p) => [X(p[1]), Y(p[0])];
    sh.text('cut key ' + cut + (ci === 0 ? ' (the open decks)' : ' (the room it shows)'), PAD, oy, DIM);
    for (const f of F) sh.fill(f.v.map((p) => P(p)), COL.hull);
    if (ci === 0) {
      for (const e of w._excluded || []) if (e.poly) { sh.fill(e.poly.map(P), COL.ex); lab(e.id, P(e.poly[0])[0] + 2, P(e.poly[0])[1] + 2, DIM); }
      for (const b of w.washboards || []) sh.poly(b.outer_edge.map(P), COL.wash);
      for (const s of ((w.anchors.cargo || {}).stacks) || []) { const q = [[s.x - s.w / 2, s.y - s.l / 2], [s.x + s.w / 2, s.y - s.l / 2], [s.x + s.w / 2, s.y + s.l / 2], [s.x - s.w / 2, s.y + s.l / 2]]; sh.cargoQ = sh.cargoQ || []; sh.cargoQ.push([q.map(P), s.id]); }
    }
    const here = (a) => (a.cut === cut) || (a.cutLo === cut && a.cut !== cut);
    for (const a of w.walk.areas.filter(here)) { const kind = a.kind || 'area';
      sh.fill(a.poly.map(P), COL[kind], a.holes.map((h) => h.map(P))); sh.poly(a.poly.map(P), COL.edge); for (const h of a.holes) sh.poly(h.map(P), COL.edge); }
    if (ci === 0) for (const [q] of sh.cargoQ || []) sh.poly(q, COL.cargo);
    for (const a of w.walk.areas.filter(here)) { let sx = 0, sy = 0; for (const p of a.poly) { sx += P(p)[0] / a.poly.length; sy += P(p)[1] / a.poly.length; }
      lab(a.id + (a.kind ? ' (' + a.kind + ')' : ''), Math.round(sx - a.id.length * 2), Math.round(sy - 2), DIM); }
    const dot = (p, hex, r) => sh.rect(p[0] - r, p[1] - r, 2 * r + 1, 2 * r + 1, hex);
    const areaCut = new Map(w.walk.areas.map((a) => [a.id, a.cut]));
    for (const b of w.anchors.berths || []) if (cut === 'below' || cuts.length === 1) { sh.poly(b.poly.map(P), COL.berth); lab(b.id, P(b.poly[0])[0] + 2, P(b.poly[0])[1] + 2, COL.berth); }
    for (const i of w.interact || []) if ((areaCut.get(i.area) || cuts[0]) === cut) { const p = P([i.reach.x, i.reach.y]); dot(p, COL.reach, 1); lab(i.id, p[0] + 4, p[1] - 2, COL.reach); }
    if (w.anchors.helm && (areaCut.get((w.interact.find((i) => i.id === 'helm') || {}).area) || cuts[0]) === cut) { const p = P([w.anchors.helm.x, w.anchors.helm.y]); dot(p, COL.helm, 2); }
    if (ci === 0) { for (const c of w.cleats || []) { const p = P(c.pos); dot(p, COL.cleat, 1); lab(c.id, p[0] - c.id.length * 2, p[1] + (c.pos[0] > 0 ? 4 : -8), COL.cleat); }
      for (const [k, n] of Object.entries(w.anchors.nav || {})) { const p = P([n.x, n.y]); dot(p, COL.nav, 1); lab('nav ' + k, p[0] + 4, p[1] + 3, COL.nav); } }
  });
  // the scale bar and the key
  const by = TOP + cuts.length * PH + 14; sh.rect(M, by, 5 * K, 3, DIM); for (let m = 0; m <= 5; m++) sh.rect(M + m * K, by - 3, 1, 9, DIM); sh.text('0', M - 1, by + 9, DIM); sh.text('5 m', M + 5 * K - 4, by + 9, DIM);
  [['walk area', COL.area], ['stair', COL.stair], ['ladder', COL.ladder], ['excluded (with outline)', COL.ex], ['interact reach', COL.reach], ['berth', COL.berth], ['helm seat', COL.helm], ['cleat', COL.cleat], ['washboard edge', COL.wash], ['nav lamp', COL.nav], ['cargo footprint', COL.cargo]]
    .forEach(([t, c], i) => { const x = M + 6 * K + (i % 6) * 110, y = by - 4 + (i / 6 | 0) * 12; sh.rect(x, y, 7, 7, c); sh.text(t, x + 10, y + 1, DIM); });
  sh.text('LOA ' + w.loa_m + ' m - beam ' + w.beam_m + ' m - DWL ' + w.DWL + ' m - walker radius ' + w.walk.radius + ' m - areas are the walker centre (already inset)', M, by + 30, DIM);
  sh.write(boat.hull + '-deckplan');
}

/* ---------- 6. the silhouette line-up, 7. the beaching picture ---------- */
const FLEET = [
  { label: 'cape islander 13 m', file: 'docs/art/rigs/capeIslanderIsoRig.js', sym: 'CapeIslanderIso' },
  { label: 'lobster boat 12 m', file: 'docs/art/rigs/lobsterBoatIsoRig.js', sym: 'LobsterBoatIso' },
  { label: 'side dragger 25 m', file: 'docs/art/rigs/sideDraggerIsoRig.js', sym: 'SideDraggerIso' },
  { label: 'coastal packet 60 m', file: 'docs/art/rigs/coastalPacketIsoRig.js', sym: 'CoastalPacketIso' },
];
function lineup(boats) {
  const cells = [];
  for (const f of FLEET) { const G = load(path.join(ROOT, f.file), f.sym); cells.push({ label: f.label, im: G.render(SE, {}), W: G.W, H: G.H }); }
  for (const b of boats) { const H = kitHull(b); cells.push({ label: H.label.replace('·', '-') + ' (new)', im: H.render(SE, {}), W: H.W, H: H.H }); }
  for (const c of cells) c.box = boxOf([c.im], c.W, c.H);
  const hMax = Math.max(...cells.map((c) => c.box.h)), wSum = cells.reduce((s, c) => s + c.box.w + PAD, PAD);
  const sh = new Sheet(wSum, TOP + 2 * (hMax + PAD + 8) + 2, GROUND);
  sh.text('silhouette line-up - SE - all at 32 px per m - one baseline - colour, then solid black', PAD, 5);
  for (const row of [0, 1]) { let x = PAD; const y = TOP + row * (hMax + PAD + 8);
    for (const c of cells) { sh.text(c.label, x, y); sh.blit(c.im, c.W, c.box, x, y + 8 + hMax - c.box.h, row ? '#000000' : null); x += c.box.w + PAD; } }
  sh.write('lineup-silhouettes');
}
function beach(boat, H) {
  // a plain sand shore under her bow, seen from abeam: sea where she floats, sand from just short of where the ramp's lip lands
  const d = 2, im = H.render(d, { ramp: 1, load: 1 }), box = boxOf([im], H.W, H.H), LM = 96, sh = new Sheet(box.w + LM + PAD, box.h + TOP + 2 * PAD + 14, SEA);
  const G = load(rigPath(boat), boat.sym), tip = G.rampTip(1), px = H.PX;
  // at this heading the bow points left: a point at y metres forward of the pivot lands at screen x = pivot.x - y * px
  const sx = (y) => LM + Math.round(H.pivot.x - y * px) - box.x0, shore = sx(tip.y - 1.2);
  sh.rect(0, TOP, shore, sh.h - TOP, SAND); sh.rect(shore, TOP, 3, sh.h - TOP, '#b49a74');
  sh.blit(im, H.W, box, LM, TOP + PAD);
  sh.text(boat.hull + ' - on the beach at high water - heading ' + FACINGS[d] + ' - ramp 1, load 1 - 1x', PAD, 5);
  sh.text('sand', PAD, sh.h - 9, DIM); sh.text('sea', shore + 10, sh.h - 9);
  sh.write(boat.hull + '-beached');
}

/* ---------- main ---------- */
const want = (k) => !ONLY || ONLY === k;
const boats = BOATS.filter((b) => !ONLY_HULL || b.hull === ONLY_HULL);
for (const boat of boats) {
  const H = kitHull(boat);
  if (want('headings')) headings(boat, H);
  if (want('schemes')) schemes(boat, H);
  if (want('gear')) gear(boat, H);
  if (want('deckplan')) deckplan(boat, H);
  if (want('cutaway')) cutaway(boat, H);
  if (want('beach') && boat.hull === 'island_landing_craft') beach(boat, H);
}
if (want('lineup')) lineup(BOATS);
