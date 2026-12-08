#!/usr/bin/env node
// PROOF SHEETS for the two fishing hulls of this kit. Plain Node 16 or later: no packages, no network. PNGs are
// written with Node's own zlib. Every picture of a hull is the rig's own render() / renderCut(), untouched; this
// script only crops, tiles, labels and (for the -4x copies) scales by whole pixels, nearest neighbour.
//
//   node docs/art/rigs/new-hulls-fishing-kit/checks/proofs.mjs                 # every sheet, both hulls
//   node docs/art/rigs/new-hulls-fishing-kit/checks/proofs.mjs --hull purse_seiner
//   node docs/art/rigs/new-hulls-fishing-kit/checks/proofs.mjs --only lineup   # sheets whose name contains the word
//
// Sheets (each as <name>.png at 1x and <name>-4x.png): <hull>-01-headings, -02-schemes, -03-gear-states,
// -04-deck-plan, -05-cutaway, -07-wear; and fleet-06-lineup (both hulls with the Cape Islander, the side dragger
// and the stern trawler, rendered from their own rigs).
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import zlib from 'node:zlib';
import { fileURLToPath, pathToFileURL } from 'node:url';

export const KIT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
export const ROOT = path.resolve(KIT, '..', '..', '..', '..');
export const DIRS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
export const HULLS = [
  { stem: 'purseSeinerIsoRig', sym: 'PurseSeinerIso', hull: 'purse_seiner', label: 'PURSE SEINER 27 M', mainKey: 'house', tall: [{ boom: 0 }, { boom: 1 }],
    gear: [['NET STACKED', { net: 0 }], ['SKIFF ABOARD', { skiff: 0 }], ['SKIFF LAUNCHED', { skiff: 1 }], ['NET HALF OUT, SKIFF AWAY', { net: 0.5, skiff: 1 }],
      ['NET PAID OUT, SKIFF AWAY', { net: 1, skiff: 1 }], ['BOOM LOWERED', { boom: 0 }], ['BOOM TOPPED', { boom: 1 }],
      ['HATCHES SHUT', { hatch: 0 }], ['HATCHES OPEN', { hatch: 1 }], ['DOORS SHUT', { doorOpen: 0 }], ['DOORS OPEN', { doorOpen: 1 }]] },
  { stem: 'scallopDraggerIsoRig', sym: 'ScallopDraggerIso', hull: 'scallop_dragger', label: 'SCALLOP DRAGGER 22 M', mainKey: 'house', tall: [{ dredges: 0 }, { dredges: 0.5 }, { dredges: 0.75 }, { dredges: 0.9 }],
    gear: [['DREDGES STOWED', { dredges: 0 }], ['DREDGES HOISTED', { dredges: 0.5 }], ['DREDGES OVER THE STERN', { dredges: 0.75 }], ['DREDGES DOWN', { dredges: 1 }], ['PORT DREDGE DOWN', { dredgePort: 1, dredgeStar: 0 }],
      ['BLOCKS IN', { blocks: 0 }], ['BLOCKS OUT', { blocks: 1 }],
      ['HATCH SHUT', { hatch: 0 }], ['HATCH OPEN', { hatch: 1 }], ['DOORS SHUT', { doorOpen: 0 }], ['DOORS OPEN', { doorOpen: 1 }]] },
];
const FLEET = [
  { file: 'docs/art/rigs/capeIslanderIsoRig.js', sym: 'CapeIslanderIso', label: 'CAPE ISLANDER 12.8 M' },
  { file: 'docs/art/rigs/sideDraggerIsoRig.js', sym: 'SideDraggerIso', label: 'SIDE DRAGGER 25 M' },
  { file: 'docs/art/rigs/sternTrawlerIsoRig.js', sym: 'SternTrawlerIso', label: 'STERN TRAWLER 38 M' },
];
export const GROUND = [0x6d, 0x74, 0x7b, 255];          // the plain mid-grey ground of every sheet
const INK = [0xf2, 0xf2, 0xee, 255], DIM = [0x2c, 0x31, 0x36, 255];

export function loadRig(file, sym) {
  const ctx = {}; vm.createContext(ctx);
  vm.runInContext(fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n'), ctx, { filename: path.basename(file) });
  if (!ctx[sym]) throw new Error(file + ': no global ' + sym);
  return ctx[sym];
}
export const rigFile = (h) => path.join(KIT, 'hull-rigs', h.stem + '.js');
export const walkFile = (h) => path.join(KIT, 'gameplay', h.stem + '.' + h.hull + '.walk.json');

/* ---------------- images: { w, h, d: Uint8Array RGBA } ---------------- */
export const img = (w, h, fill) => { const d = new Uint8Array(w * h * 4); if (fill) for (let i = 0; i < w * h; i++) d.set(fill, i * 4); return { w, h, d }; };
export const fromRig = (rgba, w, h) => ({ w, h, d: new Uint8Array(rgba.buffer ? rgba : Uint8Array.from(rgba)) });
export function bbox(im) { let x0 = im.w, y0 = im.h, x1 = -1, y1 = -1;
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.d[(y * im.w + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return x1 < 0 ? null : { x0, y0, x1, y1 }; }
export const union = (a, b) => !a ? b : !b ? a : { x0: Math.min(a.x0, b.x0), y0: Math.min(a.y0, b.y0), x1: Math.max(a.x1, b.x1), y1: Math.max(a.y1, b.y1) };
export function blit(dst, src, dx, dy, r) { r = r || { x0: 0, y0: 0, x1: src.w - 1, y1: src.h - 1 };
  for (let y = r.y0; y <= r.y1; y++) for (let x = r.x0; x <= r.x1; x++) { const s = (y * src.w + x) * 4; if (!src.d[s + 3]) continue;
    const X = dx + x - r.x0, Y = dy + y - r.y0; if (X < 0 || Y < 0 || X >= dst.w || Y >= dst.h) continue;
    const t = (Y * dst.w + X) * 4; dst.d[t] = src.d[s]; dst.d[t + 1] = src.d[s + 1]; dst.d[t + 2] = src.d[s + 2]; dst.d[t + 3] = 255; } }
export function rect(dst, x0, y0, w, h, c) { for (let y = Math.max(0, y0); y < Math.min(dst.h, y0 + h); y++) for (let x = Math.max(0, x0); x < Math.min(dst.w, x0 + w); x++) dst.d.set(c, (y * dst.w + x) * 4); }
export const px = (dst, x, y, c) => { if (x >= 0 && y >= 0 && x < dst.w && y < dst.h) dst.d.set(c, (y * dst.w + x) * 4); };
export function line(dst, x0, y0, x1, y1, c) { x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1);
  const dx = Math.abs(x1 - x0), dy = -Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1; let e = dx + dy;
  for (;;) { px(dst, x0, y0, c); if (x0 === x1 && y0 === y1) break; const e2 = 2 * e; if (e2 >= dy) { e += dy; x0 += sx; } if (e2 <= dx) { e += dx; y0 += sy; } } }
// a 3 x 5 face, drawn at a whole scale
const GLYPH = { A: '75755', B: '65656', C: '74447', D: '65556', E: '74647', F: '74644', G: '74557', H: '55755', I: '72227', J: '11157', K: '55655', L: '44447', M: '57755', N: '57775', O: '75557',
  P: '75744', Q: '75571', R: '75655', S: '74717', T: '72222', U: '55557', V: '55552', W: '55775', X: '55255', Y: '55222', Z: '71247', 0: '75557', 1: '26227', 2: '71747', 3: '71717', 4: '55711',
  5: '74717', 6: '74757', 7: '71122', 8: '75757', 9: '75717', '.': '00002', ',': '00024', ':': '02020', '-': '00700', '+': '02720', '/': '11244', '(': '24442', ')': '21112', '=': '07070', "'": '22000', ' ': '00000', '>': '42124', '%': '51245', '#': '57575' };
export function text(dst, x, y, s, c, k) { k = k || 2; c = c || INK; s = String(s).toUpperCase(); let cx = x;
  for (const ch of s) { const g = GLYPH[ch] || GLYPH['-']; for (let r = 0; r < 5; r++) { const b = +g[r]; for (let q = 0; q < 3; q++) if (b & (4 >> q)) rect(dst, cx + q * k, y + r * k, k, k, c); } cx += 4 * k; }
  return cx; }
export const textW = (s, k) => String(s).length * 4 * (k || 2);
export function scaled(im, k) { const o = img(im.w * k, im.h * k); const row = new Uint8Array(o.w * 4);
  for (let y = 0; y < im.h; y++) { for (let x = 0; x < im.w; x++) { const s = (y * im.w + x) * 4; for (let q = 0; q < k; q++) row.set(im.d.subarray(s, s + 4), (x * k + q) * 4); }
    for (let q = 0; q < k; q++) o.d.set(row, (y * k + q) * o.w * 4); }
  return o; }

/* ---------------- PNG (indexed when 256 colours or fewer, else RGBA), from an image scaled k times ---------------- */
const CRC = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (buf) => { let c = 0xffffffff; for (let i = 0; i < buf.length; i++) c = CRC[(c ^ buf[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type, 'ascii'), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
export function encodePNG(im, k) { k = k || 1;
  const W = im.w * k, H = im.h * k, pal = new Map(), idx = new Uint8Array(im.w * im.h); let indexed = true;
  for (let i = 0; i < im.w * im.h && indexed; i++) { const key = (im.d[i * 4] << 24 | im.d[i * 4 + 1] << 16 | im.d[i * 4 + 2] << 8 | im.d[i * 4 + 3]) >>> 0;
    let n = pal.get(key); if (n == null) { if (pal.size === 256) { indexed = false; break; } n = pal.size; pal.set(key, n); } idx[i] = n; }
  const bpp = indexed ? 1 : 4, raw = Buffer.alloc((W * bpp + 1) * H), rowS = new Uint8Array(W * bpp);
  for (let y = 0; y < im.h; y++) {
    for (let x = 0; x < im.w; x++) for (let q = 0; q < k; q++) { if (indexed) rowS[x * k + q] = idx[y * im.w + x]; else rowS.set(im.d.subarray((y * im.w + x) * 4, (y * im.w + x) * 4 + 4), (x * k + q) * 4); }
    for (let q = 0; q < k; q++) { const o = (y * k + q) * (W * bpp + 1); raw[o] = 0; raw.set(rowS, o + 1); } }
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(W, 0); ihdr.writeUInt32BE(H, 4); ihdr[8] = 8; ihdr[9] = indexed ? 3 : 6;
  const parts = [Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr)];
  if (indexed) { const P = Buffer.alloc(pal.size * 3), T = Buffer.alloc(pal.size); for (const [key, n] of pal) { P[n * 3] = key >>> 24; P[n * 3 + 1] = (key >>> 16) & 255; P[n * 3 + 2] = (key >>> 8) & 255; T[n] = key & 255; }
    parts.push(chunk('PLTE', P), chunk('tRNS', T)); }
  parts.push(chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0)));
  return Buffer.concat(parts); }
export function save(name, im, dir) { dir = dir || path.join(KIT, 'proofs'); fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(path.join(dir, name + '.png'), encodePNG(im, 1)); fs.writeFileSync(path.join(dir, name + '-4x.png'), encodePNG(im, 4));
  console.log('wrote ' + name + '.png (' + im.w + ' x ' + im.h + ') and -4x'); }

/* ---------------- sheets ---------------- */
// rows of cells; every cell of a row is cropped to the SAME rectangle of the rig's cell (the union of the row's
// pictures, grown by 6 px), so a hull that jumped on its pivot between cells would show as a jump on the sheet
export function sheet(title, rows, opts) { opts = opts || {}; const PAD = 10, LAB = 16, HEAD = 22;
  const lay = rows.map((row) => { let b = null; for (const c of row.cells) b = union(b, bbox(c.im)); b = b || { x0: 0, y0: 0, x1: 8, y1: 8 };
    const im0 = row.cells[0].im; b = { x0: Math.max(0, b.x0 - 6), y0: Math.max(0, b.y0 - 6), x1: Math.min(im0.w - 1, b.x1 + 6), y1: Math.min(im0.h - 1, b.y1 + 6) };
    if (row.tight) return { row, tight: row.cells.map((c) => { const q = bbox(c.im) || b; return { x0: Math.max(0, q.x0 - 6), y0: b.y0, x1: Math.min(c.im.w - 1, q.x1 + 6), y1: b.y1 }; }), b, h: b.y1 - b.y0 + 1 };
    return { row, b, w: b.x1 - b.x0 + 1, h: b.y1 - b.y0 + 1 }; });
  const wOf = (L, i) => L.tight ? L.tight[i].x1 - L.tight[i].x0 + 1 : L.w;
  let W = textW(title, 2) + 2 * PAD, H = HEAD + PAD;
  for (const L of lay) { let w = PAD; L.row.cells.forEach((c, i) => { w += Math.max(wOf(L, i), textW(c.label || '', 2)) + PAD; }); W = Math.max(W, w, textW(L.row.title || '', 2) + 2 * PAD); H += (L.row.title ? LAB : 0) + L.h + LAB + PAD; }
  const out = img(W, H, opts.ground || GROUND); text(out, PAD, 8, title, INK, 2);
  let y = HEAD + PAD;
  for (const L of lay) { if (L.row.title) { text(out, PAD, y, L.row.title, DIM, 2); y += LAB; }
    let x = PAD; L.row.cells.forEach((c, i) => { const r = L.tight ? L.tight[i] : L.b, cw = Math.max(wOf(L, i), textW(c.label || '', 2));
      if (c.under) rect(out, x, y, wOf(L, i), L.h, c.under);
      blit(out, c.im, x, y, r); if (c.label) text(out, x, y + L.h + 4, c.label, INK, 2); x += cw + PAD; });
    y += L.h + LAB + PAD; }
  return out; }
const solid = (im, c) => { const o = img(im.w, im.h); for (let i = 0; i < im.w * im.h; i++) if (im.d[i * 4 + 3]) o.d.set(c, i * 4); return o; };

function hullSheets(h, only) {
  const G = loadRig(rigFile(h), h.sym), R = G.byId(h.hull), W = R.W, H = R.H, want = (n) => !only || n.includes(only);
  const shot = (dir, o) => fromRig(R.render(dir, o || {}), W, H), cut = (dir, key, o) => fromRig(R.renderCut(dir, key, o || {}), W, H);
  const geo = R.geometry(), keys = Object.keys(geo.cutaway.gate);
  if (want('headings')) save(h.hull + '-01-headings', sheet(h.label + ': EIGHT HEADINGS, SCHEME ' + R.defaultScheme + ', 32 PX/M',
    [{ cells: DIRS.map((d, i) => ({ im: shot(i), label: d })) }]));
  if (want('schemes')) save(h.hull + '-02-schemes', sheet(h.label + ': EVERY PAINT SCHEME, HEADING SE',
    [{ cells: R.schemeIds.map((s) => ({ im: shot(3, { scheme: s }), label: s + (s === R.defaultScheme ? ' (DEFAULT)' : '') })) },
     { title: 'THE SAME, HEADING NW', cells: R.schemeIds.map((s) => ({ im: shot(7, { scheme: s }), label: s })) }]));
  if (want('gear')) { const rows = []; for (let i = 0; i < h.gear.length; i += 4) rows.push({ cells: h.gear.slice(i, i + 4).map(([l, o]) => ({ im: shot(3, o), label: l })) });
    rows.push({ title: 'THE SAME STATES, HEADING NW', cells: h.gear.slice(0, 4).map(([l, o]) => ({ im: shot(7, o), label: l })) });
    save(h.hull + '-03-gear-states', sheet(h.label + ': GEAR STATES, EVERY MOVING PART AT BOTH ENDS, HEADING SE', rows)); }
  if (want('cutaway')) { const rows = keys.map((k) => ({ title: 'CUT KEY ' + k + (geo.cutaway.shows[k] ? ' (SHOWS ROOM ' + geo.cutaway.shows[k] + ')' : ' (NOTHING LIFTS)'),
      cells: [{ im: cut(3, k), label: k + ' SE' }, { im: cut(7, k), label: k + ' NW' }, { im: cut(3, k, { doorOpen: 1 }), label: k + ' SE, DOORS OPEN' }] }));
    rows.push({ title: 'CUT KEY ' + h.mainKey + ' (THE MAIN ROOM), EIGHT HEADINGS', cells: DIRS.map((d, i) => ({ im: cut(i, h.mainKey), label: d })) });
    rows.push({ title: 'CUT KEY below, EIGHT HEADINGS', cells: DIRS.map((d, i) => ({ im: cut(i, 'below'), label: d })) });
    save(h.hull + '-05-cutaway', sheet(h.label + ': CUTAWAY, RENDERCUT AT EVERY KEY', rows)); }
  if (want('wear')) { if (!G.WEAR) console.log(h.hull + ': no wear on this rig: no wear sheet');
    else { const WM = G.WEAR, clean = {}, worst = {}; for (const t of WM.order) { clean[t] = WM.clean[t]; worst[t] = WM.worst[t]; }
      const rows = [{ title: 'CLEANEST (' + WM.order.map((t) => t + ' ' + clean[t]).join(', ') + ')', cells: DIRS.map((d, i) => ({ im: shot(i, { wear: clean }), label: d })) },
        { title: 'WORST (' + WM.order.map((t) => t + ' ' + worst[t]).join(', ') + ')', cells: DIRS.map((d, i) => ({ im: shot(i, { wear: worst }), label: d })) }];
      for (const t of WM.order) rows.push({ title: 'TRACK ' + t + ', HEADING SE, EVERY STEP (THE OTHER TRACKS CLEAN)',
        cells: WM.tracks[t].steps.map((s) => ({ im: shot(3, { wear: Object.assign({}, clean, { [t]: s }) }), label: t + ' ' + s })) });
      save(h.hull + '-07-wear', sheet(h.label + ': WEAR, CLEANEST AND WORST AT EIGHT HEADINGS, EACH TRACK AT SE', rows)); } }
  if (want('plan')) save(h.hull + '-04-deck-plan', deckPlan(h, R));
}

/* ---------------- the deck plan: drawn from the walk FILE over the hull's plan outline ---------------- */
const COL = { hull: [0x3b, 0x41, 0x47, 255], deck: [0x55, 0x5c, 0x62, 255], area: [0x8f, 0xb3, 0x9a, 255], hole: [0x55, 0x5c, 0x62, 255], edge: [0x1d, 0x22, 0x26, 255], stair: [0xd9, 0xb2, 0x5a, 255],
  berth: [0x9c, 0x8c, 0xc4, 255], reach: [0xf2, 0xf2, 0xee, 255], helm: [0xe0, 0x6a, 0x3a, 255], cleat: [0x2a, 0x2e, 0x31, 255], lamp: [0xf4, 0xd5, 0x4a, 255], door: [0xc6, 0x4a, 0x3a, 255] };
function fillPoly(dst, poly, holes, c, T) { const P = poly.map(T), Hs = (holes || []).map((h) => h.map(T)); let y0 = Infinity, y1 = -Infinity; for (const p of P) { y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
  const inside = (x, y, Q) => { let k = false; for (let i = 0, j = Q.length - 1; i < Q.length; j = i++) { const a = Q[i], b = Q[j]; if (((a[1] > y) !== (b[1] > y)) && (x < (b[0] - a[0]) * (y - a[1]) / ((b[1] - a[1]) || 1e-12) + a[0])) k = !k; } return k; };
  let x0 = Infinity, x1 = -Infinity; for (const p of P) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); }
  for (let y = Math.floor(y0); y <= Math.ceil(y1); y++) for (let x = Math.floor(x0); x <= Math.ceil(x1); x++) if (inside(x + 0.5, y + 0.5, P) && !Hs.some((h) => inside(x + 0.5, y + 0.5, h))) px(dst, x, y, c); }
function strokePoly(dst, poly, c, T) { const P = poly.map(T); for (let i = 0; i < P.length; i++) { const a = P[i], b = P[(i + 1) % P.length]; line(dst, a[0], a[1], b[0], b[1], c); } }
function deckPlan(h, R) {
  const wf = walkFile(h); if (!fs.existsSync(wf)) throw new Error('deck plan: no walk file ' + wf + ' (run checks/hull-walk.mjs --write first)');
  const Wk = JSON.parse(fs.readFileSync(wf, 'utf8')), S = 32, faces = R.faceList({}), keys = Array.from(new Set(Wk.walk.areas.map((a) => a.cut)));
  let ya = Infinity, yb = -Infinity, xm = 0; for (const f of faces) if (f.lv === 0) for (const p of f.v) { ya = Math.min(ya, p[1]); yb = Math.max(yb, p[1]); xm = Math.max(xm, Math.abs(p[0])); }
  const PW = Math.ceil((yb - ya + 2) * S), PH = Math.ceil((2 * xm + 1.2) * S), LEG = 470, PAD = 10, legend = [];
  const out = img(PAD * 2 + PW + LEG, 30 + keys.length * (PH + 26) + 60, GROUND);
  text(out, PAD, 8, h.label + ': DECK PLAN FROM THE WALK FILE, METRES, BOW TO THE RIGHT, STARBOARD UP, 32 PX/M', INK, 2);
  keys.forEach((key, ki) => { const oy = 30 + ki * (PH + 26), T = (p) => [PAD + (p[1] - ya + 1) * S, oy + 16 + PH / 2 - p[0] * S];   // +y (bow) right, +x (starboard) down
    text(out, PAD, oy, 'AREAS WHOSE CUT KEY IS ' + key, DIM, 2);
    for (const f of faces) if (f.lv === 0 || f.lv === 1 || f.lv === 6) fillPoly(out, f.v, null, f.lv === 0 ? COL.hull : COL.deck, T);
    const LG = []; let n = 0; const tag = (p, c, s) => { const q = T(p); rect(out, Math.round(q[0]) - 2, Math.round(q[1]) - 2, 5, 5, c); text(out, Math.round(q[0]) + 4, Math.round(q[1]) - 6, s, INK, 1); };
    for (const a of Wk.walk.areas) if (a.cut === key) { fillPoly(out, a.poly, a.holes, a.kind ? COL.stair : COL.area, T); strokePoly(out, a.poly, COL.edge, T); for (const hh of a.holes || []) strokePoly(out, hh, COL.edge, T); }
    for (const a of Wk.walk.areas) if (a.cut === key && !/_\d+[csp]\d*$/.test(a.id)) { let cx = 0, cy = 0; for (const p of a.poly) { cx += p[0] / a.poly.length; cy += p[1] / a.poly.length; }
      n++; const q = T([cx, cy]); text(out, Math.round(q[0]) - 3, Math.round(q[1]) - 3, 'A' + n, COL.edge, 1);
      LG.push('A' + n + ' ' + a.id + (a.kind ? ' (' + a.kind + ' ' + a.ramp.z0 + '>' + a.ramp.z1 + ')' : ' Z ' + a.z) + ((a.holes || []).length ? ', ' + a.holes.length + ' HOLES' : '')); }
    const zOf = (id) => Wk.walk.areas.find((a) => a.id === id);
    let m = 0; for (const it of Wk.interact) { const a = zOf(it.area); if (!a || a.cut !== key) continue; m++; tag([it.reach.x, it.reach.y], it.action === 'helm' ? COL.helm : it.action === 'open_close' ? COL.door : COL.reach, String(m)); LG.push(m + ' ' + it.id + ' (' + it.action + ')'); }
    if (key === 'below' || keys.length === 1) for (const b of (Wk.anchors.berths || [])) { strokePoly(out, b.poly, COL.berth, T); }
    if (key === 'deck') { (Wk.cleats || []).forEach((c, i) => { tag([c.pos[0], c.pos[1]], COL.cleat, 'C' + (i + 1)); LG.push('C' + (i + 1) + ' ' + c.id + ' (' + c.type + ')'); });
      const nav = Wk.anchors.nav || {}; Object.keys(nav).forEach((k) => { tag([nav[k].x, nav[k].y], COL.lamp, 'L'); }); LG.push('L NAV LAMPS: ' + Object.keys(nav).join(', '));
      for (const s of (Wk.anchors.searchlights || []).concat(Wk.anchors.workLights || [])) tag([s.x, s.y], COL.lamp, 'S'); if (Wk.anchors.searchlights) LG.push('S SEARCHLIGHTS AND WORK LIGHTS');
      LG.push((Wk.washboards || []).length ? 'WASHBOARDS: ' + Wk.washboards.map((w) => w.side + ' ' + w.width_m + ' M').join(', ') : 'WASHBOARDS: NONE (SEE _EXCLUDED)');
      const sp = Wk.walk.spawn; tag([sp.x, sp.y], COL.helm, 'SPAWN'); }
    if (zOf('wheelhouse') && key === zOf('wheelhouse').cut) { tag([Wk.anchors.helm.x, Wk.anchors.helm.y], COL.helm, 'HELM'); }
    LG.forEach((s, i) => { const col = Math.floor(i / Math.floor(PH / 8)), row = i % Math.floor(PH / 8); text(out, PAD + PW + 8 + col * 236, oy + 16 + row * 8, s.slice(0, 58), INK, 1); });
  });
  const by = out.h - 44; rect(out, PAD, by, 5 * S, 4, INK); for (let k = 0; k <= 5; k++) rect(out, PAD + k * S - (k === 5 ? 1 : 0), by - 4, 1, 12, INK); text(out, PAD + 5 * S + 8, by - 3, '5 M (ONE TICK A METRE)', INK, 2);
  text(out, PAD, by + 16, 'GREEN: WALK AREA (PLAYER-CENTRE, HOLES CUT). OCHRE: CLIMB. WHITE: INTERACT REACH. RED: DOOR REACH. ORANGE: HELM, SPAWN. VIOLET: BERTH. YELLOW: LAMP. BLACK: CLEAT.', INK, 1);
  text(out, PAD, by + 26, 'LOA ' + Wk.loa_m + ' M, BEAM ' + Wk.beam_m + ' M, DWL ' + Wk.DWL + ' M, DECK ' + Wk.cockpitZ + ' M. ' + Wk.walk.areas.length + ' AREAS, ' + Wk.interact.length + ' INTERACTS, ' + (Wk.anchors.berths || []).length + ' BERTHS, ' + (Wk.cleats || []).length + ' CLEATS.', INK, 1);
  return out; }

function lineup(only) {
  const cells = [];
  for (const f of FLEET) { const G = loadRig(path.join(ROOT, f.file), f.sym); cells.push({ im: fromRig(G.render(3, {}), G.W, G.H), label: f.label }); }
  for (const h of HULLS) { if (!fs.existsSync(rigFile(h))) continue; const R = loadRig(rigFile(h), h.sym).byId(h.hull); cells.push({ im: fromRig(R.render(3, {}), R.W, R.H), label: h.label }); }
  // one baseline: every hull's lowest opaque row on the same line; each cropped to its own picture
  const B = cells.map((c) => bbox(c.im)), hMax = Math.max.apply(null, B.map((b) => b.y1 - b.y0 + 1)), PAD = 14;
  const W = B.reduce((a, b) => a + (b.x1 - b.x0 + 1) + PAD, PAD), out = img(W, 2 * (hMax + 30) + 40, GROUND);
  text(out, PAD, 8, 'SILHOUETTE LINE-UP, HEADING SE, 32 PX/M, ONE BASELINE: COLOUR, THEN SOLID BLACK', INK, 2);
  [0, 1].forEach((row) => { let x = PAD; const base = 34 + hMax + row * (hMax + 30);
    cells.forEach((c, i) => { const b = B[i]; blit(out, row ? solid(c.im, [0, 0, 0, 255]) : c.im, x, base - (b.y1 - b.y0 + 1), b); text(out, x, base + 5, c.label, INK, 2); x += b.x1 - b.x0 + 1 + PAD; }); });
  save('fleet-06-lineup', out); }

function main(argv) {
  const hi = argv.indexOf('--hull'), only = hi >= 0 ? argv[hi + 1] : null, oi = argv.indexOf('--only'), word = oi >= 0 ? argv[oi + 1] : null;
  for (const h of HULLS) { if (only && h.hull !== only) continue; if (!fs.existsSync(rigFile(h))) { console.log('no rig yet: ' + h.stem + '.js'); continue; } hullSheets(h, word); }
  if (!word || 'lineup'.includes(word)) lineup();
}
if (process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href) main(process.argv.slice(2));
