#!/usr/bin/env node
// THE PROOF SHEETS of the shellfish and lease hulls, drawn by each rig's own renderer.
//
//   node docs/art/rigs/new-hulls-shellfish-kit/checks/proofs.mjs              # every sheet of every hull, into ../proofs
//   node docs/art/rigs/new-hulls-shellfish-kit/checks/proofs.mjs --hull mussel_boat
//
// Plain Node 16 or later: no packages, no network. PNGs are written with Node's own zlib. Every sheet is written
// twice: <name>.png at 1x (the size the player sees) and <name>-4x.png, nearest-neighbour. Nothing here is read by
// the game: the sheets are for review.
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import zlib from 'node:zlib';
import { fileURLToPath, pathToFileURL } from 'node:url';

export const KIT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const ROOT = path.resolve(KIT, '..', '..', '..', '..');
export const RIGS = path.join(ROOT, 'docs/art/rigs');
export const HULLS = [
  { key: 'mussel-boat', rig: 'musselBoatIsoRig.js', sym: 'MusselBoatIso', hull: 'mussel_boat',
    gear: [['boom stowed', { boom: 0 }], ['boom out', { boom: 1 }], ['backbone, boom stowed', { boom: 0, backbone: true }], ['backbone on the hook', { boom: 1, backbone: true }],
      ['door shut', { doorOpen: 0 }], ['door open', { doorOpen: 1 }]], gearDirs: [3, 7] },
  { key: 'oyster-skiff', rig: 'oysterSkiffIsoRig.js', sym: 'OysterSkiffIso', hull: 'oyster_skiff',
    gear: [['tongs racked', { tongs: 0 }], ['tongs over the side', { tongs: 1 }], ['outboard down', { tilt: 0 }], ['outboard tilted', { tilt: 1 }]], gearDirs: [3, 7] },
  { key: 'lease-scow', rig: 'leaseScowIsoRig.js', sym: 'LeaseScowIso', hull: 'lease_scow',
    gear: [['davit inboard', { davit: 0 }], ['davit out', { davit: 1 }], ['deck loaded', { anchorsLaid: 0, buoysLaid: 0, socksLaid: 0 }], ['half laid', { anchorsLaid: 0.5, buoysLaid: 0.5, socksLaid: 0.5 }], ['all laid', { anchorsLaid: 1, buoysLaid: 1, socksLaid: 1 }], ['outboard tilted', { tilt: 1 }]], gearDirs: [3, 7] },
];
export const FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
const SE = 3, NW = 7;
const SEA = '#2f6079', INK = '#e8eef0', DIM = '#a9c7d4', GREY = '#6e7a80';   // master palette: slate blue mid, sea-foam white, pale sky haze, fog grey mid

export function loadGlobal(file, sym) { const ctx = {}; ctx.globalThis = ctx; vm.createContext(ctx);
  vm.runInContext(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'), ctx, { filename: path.basename(file) });
  if (!ctx[sym]) throw new Error(file + ': no global ' + sym); return ctx[sym]; }
export const loadHull = (h) => { const G = loadGlobal(path.join(KIT, 'hull-rigs', h.rig), h.sym); return G.byId(h.hull); };

/* ---- PNG, by Node's own zlib ---- */
const CRC = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (buf) => { let c = 0xffffffff; for (let i = 0; i < buf.length; i++) c = CRC[(c ^ buf[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
export function encodePng(rgba, w, h) {
  const raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); }
  const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type, 'ascii'), data]);
    const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr[8] = 8; ihdr[9] = 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

/* ---- a sheet: a flat ground, pictures blitted at 1x, labels in a 3x5 font ---- */
const rgb = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
const FONT = { A: '010101111101101', B: '110101110101110', C: '011100100100011', D: '110101101101110', E: '111100110100111', F: '111100110100100',
  G: '011100101101011', H: '101101111101101', I: '111010010010111', J: '001001001101010', K: '101101110101101', L: '100100100100111',
  M: '101111111101101', N: '110101101101101', O: '010101101101010', P: '110101110100100', Q: '010101101111011', R: '110101110101101',
  S: '011100010001110', T: '111010010010010', U: '101101101101111', V: '101101101101010', W: '101101111111101', X: '101101010101101',
  Y: '101101010010010', Z: '111001010100111', 0: '111101101101111', 1: '010110010010111', 2: '110001010100111', 3: '110001010001110',
  4: '101101111001001', 5: '111100110001110', 6: '011100111101111', 7: '111001010010010', 8: '111101111101111', 9: '111101111001110',
  '-': '000000111000000', '/': '001001010100100', '.': '000000000000010', ':': '000010000010000', ' ': '000000000000000', '>': '100010001010100',
  ',': '000000000010100', '(': '010100100100010', ')': '010001001001010', '+': '000010111010000', '=': '000111000111000', 'x': '000101010101000' };
export class Sheet {
  constructor(w, h, ground) { this.w = w; this.h = h; this.px = new Uint8ClampedArray(w * h * 4); this.fill(0, 0, w, h, ground || SEA); }
  set(x, y, c) { x |= 0; y |= 0; if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; const i = (y * this.w + x) * 4; this.px[i] = c[0]; this.px[i + 1] = c[1]; this.px[i + 2] = c[2]; this.px[i + 3] = 255; }
  fill(x0, y0, w, h, hex) { const c = rgb(hex); for (let y = y0; y < y0 + h; y++) for (let x = x0; x < x0 + w; x++) this.set(x, y, c); }
  // blit the box of an RGBA picture W wide; solid = paint every opaque pixel that colour (a silhouette)
  blit(im, W, box, x0, y0, solid) { const s = solid ? rgb(solid) : null;
    for (let y = box.y0; y <= box.y1; y++) for (let x = box.x0; x <= box.x1; x++) { const si = (y * W + x) * 4; if (!im[si + 3]) continue;
      this.set(x0 + x - box.x0, y0 + y - box.y0, s || [im[si], im[si + 1], im[si + 2]]); } }
  text(s, x, y, hex) { const c = rgb(hex || INK); let cx = x;
    for (const ch of String(s)) { const g = FONT[ch] || FONT[ch.toUpperCase()] || FONT[' '];
      for (let r = 0; r < 5; r++) for (let q = 0; q < 3; q++) if (g[r * 3 + q] === '1') this.set(cx + q, y + r, c);
      cx += 4; } }
  line(x0, y0, x1, y1, hex) { const c = rgb(hex), n = Math.max(1, Math.ceil(Math.max(Math.abs(x1 - x0), Math.abs(y1 - y0))));
    for (let i = 0; i <= n; i++) this.set(Math.round(x0 + (x1 - x0) * i / n), Math.round(y0 + (y1 - y0) * i / n), c); }
  poly(pts, hex) { for (let i = 0; i < pts.length; i++) { const a = pts[i], b = pts[(i + 1) % pts.length]; this.line(a[0], a[1], b[0], b[1], hex); } }
  fillPoly(pts, hex, holes) { const c = rgb(hex), ys = pts.map((p) => p[1]), y0 = Math.floor(Math.min(...ys)), y1 = Math.ceil(Math.max(...ys));
    const pip = (x, y, P) => { let k = false; for (let i = 0, j = P.length - 1; i < P.length; j = i++) { const a = P[i], b = P[j];
        if ((a[1] > y) !== (b[1] > y) && x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0]) k = !k; } return k; };
    const xs = pts.map((p) => p[0]), x0 = Math.floor(Math.min(...xs)), x1 = Math.ceil(Math.max(...xs));
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) if (pip(x + 0.5, y + 0.5, pts) && !(holes || []).some((h) => pip(x + 0.5, y + 0.5, h))) this.set(x, y, c); }
  write(dir, stem) { fs.mkdirSync(dir, { recursive: true });
    fs.writeFileSync(path.join(dir, stem + '.png'), encodePng(this.px, this.w, this.h));
    const K = 4, big = new Uint8ClampedArray(this.w * K * this.h * K * 4);
    for (let y = 0; y < this.h * K; y++) for (let x = 0; x < this.w * K; x++) { const s = ((y / K | 0) * this.w + (x / K | 0)) * 4, d = (y * this.w * K + x) * 4;
      big[d] = this.px[s]; big[d + 1] = this.px[s + 1]; big[d + 2] = this.px[s + 2]; big[d + 3] = 255; }
    fs.writeFileSync(path.join(dir, stem + '-4x.png'), encodePng(big, this.w * K, this.h * K));
    console.log('sheet   ' + stem + '.png (+ -4x)  ' + this.w + ' x ' + this.h); }
}
export const boxOf = (ims, W, H) => { let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (const im of ims) for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (im[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x0, y0, x1, y1, w: x1 - x0 + 1, h: y1 - y0 + 1 }; };
const PAD = 8, TOP = 16, LAB = 8;
// one row of pictures under their labels; every picture cropped to the row's common box, so nothing jumps
function rowSheet(title, cells, W, H, dir, stem, perRow) {
  const box = boxOf(cells.map((c) => c.im), W, H), n = perRow || cells.length, rows = Math.ceil(cells.length / n);
  const cw = Math.max(box.w, 4 * Math.max(...cells.map((c) => c.label.length)));
  const sh = new Sheet(PAD + n * (cw + PAD), TOP + rows * (box.h + LAB + PAD));
  sh.text(title, PAD, 5);
  cells.forEach((c, i) => { const x = PAD + (i % n) * (cw + PAD), y = TOP + (i / n | 0) * (box.h + LAB + PAD); sh.text(c.label, x, y, DIM); sh.blit(c.im, W, box, x, y + LAB); });
  sh.write(dir, stem);
}

/* ---- the deck plan: the walk file over the hull's outline, in metres ---- */
function deckPlan(h, G, dir) {
  const walkFile = path.join(KIT, 'gameplay', h.rig.replace(/\.js$/, '') + '.' + h.hull + '.walk.json');
  if (!fs.existsSync(walkFile)) { console.log('skip    ' + h.key + '-deck-plan: no walk file yet'); return; }
  const w = JSON.parse(fs.readFileSync(walkFile, 'utf8')), K = 40;   // px per metre on the plan
  let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; const F = G.faceList({});
  for (const f of F) for (const p of f.v) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
  const mx = 16, my = 26, pw = Math.ceil((y1 - y0) * K), ph = Math.ceil((x1 - x0) * K), legendW = 250;
  // the plan lies bow to the right: screen x = +y (bow), screen y = +x (starboard down)
  const X = (p) => mx + (p[1] - y0) * K, Y = (p) => my + (p[0] - x0) * K, P = (p) => [X(p), Y(p)];
  const items = [];
  const sh = new Sheet(mx * 2 + pw + legendW, Math.max(my * 2 + ph + 22, 60), '#16242e');
  sh.text(w.label + ' - deck plan from ' + path.basename(walkFile) + ' - bow to the right, starboard down', mx, 6);
  // the hull's outline: every exterior face in plan, then its rim
  const mask = new Uint8Array(sh.w * sh.h);
  for (const f of F) { const q = f.v.map(P), xs = q.map((p) => p[0]), ys = q.map((p) => p[1]);
    for (let y = Math.floor(Math.min(...ys)); y <= Math.ceil(Math.max(...ys)); y++) for (let x = Math.floor(Math.min(...xs)); x <= Math.ceil(Math.max(...xs)); x++) {
      let k = false; for (let i = 0, j = q.length - 1; i < q.length; j = i++) { const a = q[i], b = q[j]; if ((a[1] > y + 0.5) !== (b[1] > y + 0.5) && x + 0.5 < (b[0] - a[0]) * (y + 0.5 - a[1]) / (b[1] - a[1]) + a[0]) k = !k; }
      if (k && x >= 0 && y >= 0 && x < sh.w && y < sh.h) mask[y * sh.w + x] = 1; } }
  for (let y = 0; y < sh.h; y++) for (let x = 0; x < sh.w; x++) if (mask[y * sh.w + x]) sh.set(x, y, rgb('#1e3a4c'));
  for (let y = 1; y < sh.h - 1; y++) for (let x = 1; x < sh.w - 1; x++) if (mask[y * sh.w + x] && !(mask[y * sh.w + x - 1] && mask[y * sh.w + x + 1] && mask[(y - 1) * sh.w + x] && mask[(y + 1) * sh.w + x])) sh.set(x, y, rgb(GREY));
  // walk areas (filled), their holes (left dark, rimmed), washboards, then the points
  const tones = ['#4f8a6b', '#7fa87e', '#4a8aa6', '#8a6f4e', '#b49a74', '#2ba39a'];
  w.walk.areas.forEach((a, i) => { sh.fillPoly(a.poly.map(P), tones[i % tones.length], a.holes.map((hh) => hh.map(P)));
    for (const hh of a.holes) sh.poly(hh.map(P), '#c0392b'); sh.poly(a.poly.map(P), INK);
    const c = a.poly.reduce((s, p) => [s[0] + p[0] / a.poly.length, s[1] + p[1] / a.poly.length], [0, 0]);
    items.push(['A' + (i + 1), a.id + ' z ' + (a.z != null ? a.z : a.ramp.z0 + '>' + a.ramp.z1), tones[i % tones.length]]); sh.text('A' + (i + 1), X(c) - 3, Y(c) - 2, '#16242e'); });
  for (const b of w.washboards || []) for (let i = 0; i + 1 < b.outer_edge.length; i++) { const a = P(b.outer_edge[i]), c = P(b.outer_edge[i + 1]); sh.line(a[0], a[1], c[0], c[1], '#e8b23a'); }
  const dot = (p, hex, tag) => { const x = Math.round(X(p)), y = Math.round(Y(p)); sh.fill(x - 1, y - 1, 3, 3, hex); if (tag) sh.text(tag, x + 3, y - 2, hex); };
  (w.interact || []).forEach((it, i) => { dot([it.reach.x, it.reach.y], '#f4d58d', String(i + 1)); sh.line(X([it.reach.x, it.reach.y]), Y([it.reach.x, it.reach.y]), X([it.at.x, it.at.y]), Y([it.at.x, it.at.y]), '#f4d58d');
    items.push([String(i + 1), it.id + ' (' + it.action + ')', '#f4d58d']); });
  if (w.anchors && w.anchors.helm) { dot([w.anchors.helm.x, w.anchors.helm.y], '#e07b27', 'H'); items.push(['H', 'helm seat', '#e07b27']); }
  (w.cleats || []).forEach((c) => dot(c.pos, '#e8eef0', 'C')); items.push(['C', 'cleats (' + (w.cleats || []).length + ')', '#e8eef0']);
  const nav = (w.anchors && w.anchors.nav) || {}; for (const k of Object.keys(nav)) dot([nav[k].x, nav[k].y], '#c0392b', 'N'); if (Object.keys(nav).length) items.push(['N', 'nav lamps (' + Object.keys(nav).join(', ') + ')', '#c0392b']);
  if (w.walk.spawn) { dot([w.walk.spawn.x, w.walk.spawn.y], '#2ba39a', 'S'); items.push(['S', 'spawn', '#2ba39a']); }
  if ((w.washboards || []).length) items.push(['-', 'washboards (outer edge)', '#e8b23a']);
  items.push(['-', 'holes in a walk area', '#c0392b']);
  items.forEach((it, i) => { sh.text(it[0], mx * 2 + pw, my + i * 8, it[2]); sh.text(it[1], mx * 2 + pw + 14, my + i * 8, INK); });
  // the scale bar: metres
  const by = my + ph + 10; sh.line(mx, by, mx + Math.floor(y1 - y0) * K, by, INK);
  for (let m = 0; m <= Math.floor(y1 - y0); m++) { sh.line(mx + m * K, by - 2, mx + m * K, by + 2, INK); sh.text(String(m), mx + m * K - 1, by + 5, DIM); }
  sh.text('m', mx + Math.floor(y1 - y0) * K + 8, by + 5, DIM);
  sh.write(dir, h.key + '-deck-plan');
}

/* ---- the silhouette line-up: the existing small fleet beside the new hulls, one baseline, 32 px a metre ---- */
function lineup(dir) {
  const OLD = [['dory', 'doryIsoRig.js', 'DoryIso'], ['punt', 'puntIsoRig.js', 'PuntIso'], ['console skiff', 'consoleIsoRig.js', 'ConsoleIso'],
    ['lobster boat 12 m', 'lobsterBoatIsoRig.js', 'LobsterBoatIso'], ['cape islander', 'capeIslanderIsoRig.js', 'CapeIslanderIso']];
  const cells = [];
  for (const [label, file, sym] of OLD) { const G = loadGlobal(path.join(RIGS, file), sym); cells.push({ label, im: G.render(SE, { outline: false }), W: G.W, H: G.H }); }
  for (const h of HULLS) { if (!fs.existsSync(path.join(KIT, 'hull-rigs', h.rig))) continue; const G = loadHull(h); cells.push({ label: h.key.replace('-', ' ') + ' (new)', im: G.render(SE, {}), W: G.W, H: G.H }); }
  for (const c of cells) c.box = boxOf([c.im], c.W, c.H);
  const hmax = Math.max(...cells.map((c) => c.box.h)), wsum = cells.reduce((s, c) => s + Math.max(c.box.w, c.label.length * 4) + PAD, PAD);
  const sh = new Sheet(wsum, TOP + 2 * (hmax + LAB + PAD) + 4, GREY);
  sh.text('line-up at 1x - SE heading - 32 px a metre - one baseline - in colour, then solid black', PAD, 5, '#16242e');
  let x = PAD;
  for (const c of cells) { const cw = Math.max(c.box.w, c.label.length * 4);
    for (const r of [0, 1]) { const y = TOP + r * (hmax + LAB + PAD); if (!r) sh.text(c.label, x, y, '#16242e');
      sh.blit(c.im, c.W, c.box, x, y + LAB + hmax - c.box.h, r ? '#000000' : null); }
    x += cw + PAD; }
  sh.write(dir, 'lineup');
}

function sheetsFor(h, dir) {
  const G = loadHull(h), W = G.W, H = G.H, scheme = G.defaultScheme;
  rowSheet(h.key + ' - eight headings - ' + scheme, FACINGS.map((f, d) => ({ label: f, im: G.render(d, {}) })), W, H, dir, h.key + '-headings');
  rowSheet(h.key + ' - every paint scheme - SE', G.schemeIds.map((s) => ({ label: s, im: G.render(SE, { scheme: s }) })), W, H, dir, h.key + '-schemes', 4);
  const gear = []; for (const d of h.gearDirs) for (const [label, st] of h.gear) gear.push({ label: FACINGS[d] + ' ' + label, im: G.render(d, st) });
  rowSheet(h.key + ' - gear states - every moving part at both ends', gear, W, H, dir, h.key + '-gear', h.gear.length);
  deckPlan(h, G, dir);
  const g = G.geometry(), keys = Object.keys(g.cutaway.gate).filter((k) => g.cutaway.gate[k].length || g.cutaway.shows[k] != null);
  if (G.interiorFaces().length) {
    const cut = []; for (const k of Object.keys(g.cutaway.gate)) for (const d of [SE, NW]) cut.push({ label: k + ' ' + FACINGS[d], im: G.renderCut(d, k, {}) });
    rowSheet(h.key + ' - cutaway - every key at SE and NW', cut, W, H, dir, h.key + '-cutaway-keys');
    for (const k of keys) rowSheet(h.key + ' - cutaway key ' + k + ' - eight headings', FACINGS.map((f, d) => ({ label: f, im: G.renderCut(d, k, {}) })), W, H, dir, h.key + '-cutaway-' + k);
  }
  if (G.WEAR) { const M = G.WEAR, worst = Object.fromEntries(M.order.map((t) => [t, M.tracks[t].steps.length - 1]));
    const cells = []; for (const [name, cond] of [['clean', {}], ['worst', worst]]) for (let d = 0; d < 8; d++) cells.push({ label: name + ' ' + FACINGS[d], im: G.render(d, { wear: cond }) });
    rowSheet(h.key + ' - wear - cleanest and worst - eight headings', cells, W, H, dir, h.key + '-wear-headings', 8);
    const tr = []; let per = 0; for (const t of M.order) { per = Math.max(per, M.tracks[t].steps.length); }
    for (const t of M.order) for (let s = 0; s < per; s++) { const st = M.tracks[t].steps[s]; tr.push({ label: st ? t + ': ' + st : '', im: st ? G.render(SE, { wear: { [t]: s } }) : new Uint8ClampedArray(W * H * 4) }); }
    rowSheet(h.key + ' - wear - one track per row, the others clean - SE', tr, W, H, dir, h.key + '-wear-tracks', per);
  }
}

function main(argv) {
  const hi = argv.indexOf('--hull'), only = hi >= 0 ? argv[hi + 1] : null, dir = path.join(KIT, 'proofs');
  for (const h of HULLS) { if (only && h.hull !== only) continue; if (!fs.existsSync(path.join(KIT, 'hull-rigs', h.rig))) { console.log('skip    ' + h.key + ': no rig yet'); continue; } sheetsFor(h, dir); }
  lineup(dir);
}
if (process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href) main(process.argv.slice(2));
