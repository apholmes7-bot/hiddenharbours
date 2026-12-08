#!/usr/bin/env node
// THE PROOF SHEETS for the harbour kit's hulls, painted by the rigs themselves.
//
//   node docs/art/rigs/new-hulls-harbour-kit/checks/proofs.mjs                 # every sheet of every hull, into ../proofs
//   node docs/art/rigs/new-hulls-harbour-kit/checks/proofs.mjs --hull harbour_tug
//
// Plain Node 16 or later: no packages, no network; PNGs are written with node:zlib. Every sheet is written twice:
// <name>.png at 1x (one rig pixel is one PNG pixel) and <name>-4x.png, the same picture at four times, nearest
// neighbour. Per hull: -headings (eight headings, default scheme), -schemes (every scheme at SE), -gear (each moving
// part at both ends), -deckplan (the walk file, in metres), -cutaway (renderCut at every key, SE and NW, and the main
// room's key at all eight headings). For the kit: lineup (the fleet's five and the kit's hulls at SE on one baseline,
// in colour and in solid black) and tow (the tow pictures). The rigs paint no time of day, so there is no night row.
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import zlib from 'node:zlib';
import { fileURLToPath } from 'node:url';
import { ROOT, BOATS, lfText, loadRig, walkPath } from './hull-walk.mjs';

const HERE = path.dirname(fileURLToPath(import.meta.url)), OUT = path.join(HERE, '..', 'proofs');
const FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'], SE = 3, NW = 7;
// what each hull's sheets show: the main room's cutaway key, and the gear strip's cells [label, state, heading]
const SHEETS = {
  coast_guard_lifeboat: { stem: 'lifeboat', main: 'house', gear: [
    ['TOW 0 - LINE ON ITS REEL', { tow: 0 }, NW], ['TOW 1 - LINE STREAMED ASTERN', { tow: 1 }, NW],
    ['SEARCHLIGHT -90', { searchlight: -90 }, 5], ['SEARCHLIGHT +90', { searchlight: 90 }, 5],
    ['CABIN DOOR SHUT', { doorOpen: 0 }, 0], ['CABIN DOOR OPEN', { doorOpen: 1 }, 0]] },
  harbour_tug: { stem: 'tug', main: 'bridge', gear: [
    ['TOW 0 - LINE ON THE WINCH', { tow: 0 }, SE], ['TOW 1 - LINE STREAMED ASTERN', { tow: 1 }, SE],
    ['HOOK -1 - SWUNG TO PORT', { hook: -1 }, NW], ['HOOK +1 - SWUNG TO STARBOARD', { hook: 1 }, NW],
    ['DOORS SHUT', { doorOpen: 0 }, 1], ['DOORS OPEN', { doorOpen: 1 }, 1]] },
  buoy_tender: { stem: 'tender', main: 'bridge', gear: [
    ['CRANE STOWED', { crane: 0, hoist: 0 }, SE], ['CRANE SWUNG OUT', { crane: 1, hoist: 0 }, SE],
    ['BUOY ON DECK', { crane: 0, hoist: 0 }, 1], ['BUOY ON THE HOOK', { crane: 1, hoist: 1 }, 1],
    ['DOORS SHUT', { doorOpen: 0 }, 0], ['DOORS OPEN', { doorOpen: 1 }, 0]] },
};
// the fleet's hulls of the line-up, smallest first: [file, symbol, hull id or null (the rig is one hull), label]
const FLEET = [
  ['docs/art/rigs/consoleIsoRig.js', 'ConsoleIso', null, 'CONSOLE SKIFF 7.0 M'],
  ['docs/art/rigs/lobsterBoatIsoRig.js', 'LobsterBoatIso', null, 'LOBSTER BOAT 12.0 M'],
  ['docs/art/rigs/capeIslanderIsoRig.js', 'CapeIslanderIso', null, 'CAPE ISLANDER 12.8 M'],
  ['docs/art/rigs/sideDraggerIsoRig.js', 'SideDraggerIso', 'side_dragger', 'SIDE DRAGGER 25 M'],
  ['docs/art/rigs/sternTrawlerIsoRig.js', 'SternTrawlerIso', 'stern_trawler', 'STERN TRAWLER 38 M'],
];
const GREY = [128, 128, 128], SEA = [86, 104, 116], PAPER = [233, 228, 212], INK = [29, 29, 29];

// ---- PNG and a small canvas ----
const crcT = (() => { const t = new Uint32Array(256); for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; t[n] = c >>> 0; } return t; })();
const crc = (b) => { let c = 0xffffffff; for (let i = 0; i < b.length; i++) c = crcT[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (t, d) => { const l = Buffer.alloc(4); l.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([l, td, c]); };
function writePng(file, w, h, rgba) {
  const raw = Buffer.alloc((w * 4 + 1) * h);
  for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.from(rgba.buffer, rgba.byteOffset + y * w * 4, w * 4).copy(raw, y * (w * 4 + 1) + 1); }
  const ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6;
  fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]));
}
// a 3 x 5 face: capitals, figures and a few marks; each glyph is five rows of three bits
const GLYPH = { A: '25755', B: '65656', C: '34443', D: '65556', E: '74647', F: '74644', G: '34553', H: '55755', I: '72227', J: '11152', K: '55655', L: '44447', M: '57755', N: '65555',
  O: '25552', P: '65644', Q: '25563', R: '65655', S: '34216', T: '72222', U: '55557', V: '55552', W: '55775', X: '55255', Y: '55222', Z: '71247', 0: '75557', 1: '26227', 2: '61247', 3: '61216',
  4: '55711', 5: '74616', 6: '34757', 7: '71222', 8: '75757', 9: '75716', ' ': '00000', '.': '00002', ',': '00024', '-': '00700', ':': '02020', '/': '11244', '(': '12221', ')': '42224',
  '+': '02720', '=': '07070', '_': '00007', "'": '22000', '>': '42124', '<': '12421', '#': '57575', '*': '05250' };
class Img {
  constructor(w, h, bg) { this.w = w; this.h = h; this.d = new Uint8ClampedArray(w * h * 4); if (bg) this.rect(0, 0, w, h, bg); }
  px(x, y, c) { x |= 0; y |= 0; if (x < 0 || y < 0 || x >= this.w || y >= this.h) return; const j = (y * this.w + x) * 4; this.d[j] = c[0]; this.d[j + 1] = c[1]; this.d[j + 2] = c[2]; this.d[j + 3] = 255; }
  rect(x, y, w, h, c) { for (let Y = y; Y < y + h; Y++) for (let X = x; X < x + w; X++) this.px(X, Y, c); }
  frame(x, y, w, h, c) { this.rect(x, y, w, 1, c); this.rect(x, y + h - 1, w, 1, c); this.rect(x, y, 1, h, c); this.rect(x + w - 1, y, 1, h, c); }
  line(x0, y0, x1, y1, c, t) { x0 = Math.round(x0); y0 = Math.round(y0); x1 = Math.round(x1); y1 = Math.round(y1); const dx = Math.abs(x1 - x0), dy = Math.abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1; let e = dx - dy;
    for (;;) { if (t > 1) this.rect(x0, y0, t, t, c); else this.px(x0, y0, c); if (x0 === x1 && y0 === y1) break; const e2 = 2 * e; if (e2 > -dy) { e -= dy; x0 += sx; } if (e2 < dx) { e += dx; y0 += sy; } } }
  // even-odd fill of rings (the first the outline, the rest its holes), in pixels
  fill(rings, c) { let y0 = Infinity, y1 = -Infinity; for (const r of rings) for (const p of r) { if (p[1] < y0) y0 = p[1]; if (p[1] > y1) y1 = p[1]; }
    for (let y = Math.max(0, Math.floor(y0)); y <= Math.min(this.h - 1, Math.ceil(y1)); y++) { const xs = [], yc = y + 0.5;
      for (const r of rings) for (let i = 0; i < r.length; i++) { const a = r[i], b = r[(i + 1) % r.length]; if ((a[1] <= yc) !== (b[1] <= yc)) xs.push(a[0] + (yc - a[1]) / (b[1] - a[1]) * (b[0] - a[0])); }
      xs.sort((p, q) => p - q); for (let i = 0; i + 1 < xs.length; i += 2) for (let x = Math.ceil(xs[i] - 0.5); x <= Math.floor(xs[i + 1] - 0.5); x++) this.px(x, y, c); } }
  ring(r, c, t) { for (let i = 0; i < r.length; i++) { const a = r[i], b = r[(i + 1) % r.length]; this.line(a[0], a[1], b[0], b[1], c, t); } }
  text(x, y, s, c, k) { k = k || 1; let X = x; for (const ch of String(s).toUpperCase()) { const g = GLYPH[ch] || GLYPH['*'];
      for (let r = 0; r < 5; r++) for (let b = 0; b < 3; b++) if (+g[r] & (4 >> b)) this.rect(X + b * k, y + r * k, k, k, c); X += 4 * k; } return X; }
  blit(src, sw, sh, ox, oy, solid) { for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) { const i = (y * sw + x) * 4; if (!src[i + 3]) continue; this.px(ox + x, oy + y, solid || [src[i], src[i + 1], src[i + 2]]); } }
  scale(n) { const o = new Img(this.w * n, this.h * n); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const i = ((y / n | 0) * this.w + (x / n | 0)) * 4, j = (y * o.w + x) * 4;
      o.d[j] = this.d[i]; o.d[j + 1] = this.d[i + 1]; o.d[j + 2] = this.d[i + 2]; o.d[j + 3] = this.d[i + 3]; } return o; }
  save(name) { fs.mkdirSync(OUT, { recursive: true }); writePng(path.join(OUT, name + '.png'), this.w, this.h, this.d); const b = this.scale(4); writePng(path.join(OUT, name + '-4x.png'), b.w, b.h, b.d);
    console.log('wrote proofs/' + name + '.png  ' + this.w + ' x ' + this.h + '  (and -4x)'); }
}
const textW = (s, k) => String(s).length * 4 * (k || 1);
function bbox(a, W, H) { let x0 = W, y0 = H, x1 = -1, y1 = -1;
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (a[(y * W + x) * 4 + 3]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  return { x0, y0, x1, y1 }; }
// rows of pictures of ONE cell size, every cell cropped to the union of what any of them paints, a caption under each
function sheet(name, title, rows, W, H, bg) {
  let u = { x0: W, y0: H, x1: -1, y1: -1 };
  for (const r of rows) for (const c of r) { const b = bbox(c.a, W, H); u = { x0: Math.min(u.x0, b.x0), y0: Math.min(u.y0, b.y0), x1: Math.max(u.x1, b.x1), y1: Math.max(u.y1, b.y1) }; }
  const pad = 6, cw = u.x1 - u.x0 + 1 + pad * 2, ch = u.y1 - u.y0 + 1 + pad * 2 + 14, top = 20;
  const cols = Math.max(...rows.map((r) => r.length)), img = new Img(Math.max(cols * cw, textW(title, 2) + 12), top + rows.length * ch, bg);
  img.text(6, 5, title, INK, 2);
  rows.forEach((r, j) => r.forEach((c, i) => { img.blit(c.a, W, H, i * cw + pad - u.x0, top + j * ch + pad - u.y0); img.text(i * cw + pad, top + (j + 1) * ch - 13, c.label, INK, 2); }));
  img.save(name);
}

function loadFleet(row) {
  const ctx = {}; vm.createContext(ctx); vm.runInContext(lfText(path.join(ROOT, row[0])), ctx, { filename: row[0] });
  const G = ctx[row[1]], H = row[2] ? G.byId(row[2]) : G; return { G, H, label: row[3], W: H.W, Hh: H.H, pivot: H.pivot };
}
// the painter's projection of a point of the hull's frame, as an offset from the pivot (spec §3; no rock)
function proj(dir, elevDeg, p, PX) { const th = dir * Math.PI / 4, e = elevDeg * Math.PI / 180, xr = p[0] * Math.cos(th) - p[1] * Math.sin(th), yr = p[0] * Math.sin(th) + p[1] * Math.cos(th);
  return [xr * PX, -(yr * Math.sin(e) + p[2] * Math.cos(e)) * PX]; }

// ---- the per-hull sheets ----
function hullSheets(boat) {
  const cfg = SHEETS[boat.hull], { H } = loadRig(boat), g = H.geometry(), W = H.W, Hh = H.H, nm = cfg.stem;
  const title = (s) => (H.label || boat.hull).replace(/[^\x20-\x7e]/g, '-') + ' - ' + s;
  sheet(nm + '-headings', title('EIGHT HEADINGS, SCHEME ' + H.defaultScheme), [FACINGS.map((f, d) => ({ a: H.render(d, {}), label: f }))], W, Hh, SEA);
  sheet(nm + '-schemes', title('EVERY SCHEME AT SE'), [H.schemeIds.map((s) => ({ a: H.render(SE, { scheme: s }), label: s + (s === H.defaultScheme ? ' (DEFAULT)' : '') }))], W, Hh, SEA);
  const gear = cfg.gear.map(([label, st, d]) => ({ a: H.render(d, st), label: label + ' (' + FACINGS[d] + ')' })), half = Math.ceil(gear.length / 2);
  sheet(nm + '-gear', title('GEAR STATES, EACH MOVING PART AT BOTH ENDS'), gear.length > 4 ? [gear.slice(0, half), gear.slice(half)] : [gear], W, Hh, SEA);
  const keys = Object.keys(g.cutaway.gate);
  sheet(nm + '-cutaway', title('CUTAWAY: EVERY KEY AT SE AND NW; KEY ' + cfg.main + ' AT EIGHT HEADINGS'), [
    keys.flatMap((k) => [{ a: H.renderCut(SE, k, {}), label: 'KEY ' + k + ' SE' }, { a: H.renderCut(NW, k, {}), label: 'KEY ' + k + ' NW' }]).slice(0, 8),
    ...(keys.length > 4 ? [keys.slice(4).flatMap((k) => [{ a: H.renderCut(SE, k, {}), label: 'KEY ' + k + ' SE' }, { a: H.renderCut(NW, k, {}), label: 'KEY ' + k + ' NW' }])] : []),
    FACINGS.map((f, d) => ({ a: H.renderCut(d, cfg.main, {}), label: 'KEY ' + cfg.main + ' ' + f }))], W, Hh, SEA);
  deckPlan(boat, H, g, nm);
}

// the deck plan: the walk file drawn in metres, bow to the right, starboard down; one panel per cutaway key
function deckPlan(boat, H, g, nm) {
  const w = JSON.parse(lfText(walkPath(boat))), loa = w.loa_m, PPM = loa <= 16 ? 56 : loa <= 26 ? 40 : 28;
  const keys = Object.keys(g.cutaway.gate), faces = H.faceList({});
  let y0 = Infinity, y1 = -Infinity, hb = 0; for (const f of faces) for (const v of f.v) { if (v[1] < y0) y0 = v[1]; if (v[1] > y1) y1 = v[1]; if (Math.abs(v[0]) > hb) hb = Math.abs(v[0]); }
  const mx = 40, my = 26, pw = Math.ceil((y1 - y0) * PPM) + mx * 2, ph = Math.ceil(hb * 2 * PPM) + my * 2 + 12, top = 22, legendH = 48;
  const img = new Img(pw, top + keys.length * ph + legendH, PAPER);
  img.text(6, 5, (w.label || boat.hull).replace(/[^\x20-\x7e]/g, '-') + ' - DECK PLAN FROM THE WALK FILE, METRES, ' + PPM + ' PX/M', INK, 2);
  const C = { hull: [207, 200, 180], area: [166, 201, 168], edge: [62, 107, 69], stair: [227, 196, 106], ladder: [217, 146, 90], hole: [150, 142, 124], at: [192, 57, 43], reach: [31, 78, 121],
    wash: [45, 111, 159], tow: [142, 47, 142], berth: [120, 150, 200], grid: [214, 208, 190], port: [200, 40, 40], star: [40, 150, 70], white: [250, 246, 220], door: [0, 0, 0], helm: [230, 120, 20] };
  const areaOf = Object.fromEntries(w.walk.areas.map((a) => [a.id, a]));
  const cutOfArea = (id) => (areaOf[id] ? areaOf[id].cut : keys[0]);
  keys.forEach((key, ki) => {
    const oy = top + ki * ph, P = (x, y) => [mx + (y - y0) * PPM, oy + my + (x + hb) * PPM];
    const placed = [], label = (x, y, s, c) => { const tw = textW(s, 1); let X = Math.round(x - tw / 2), Y = Math.round(y);
      for (let n = 0; n < 12 && placed.some((r) => X < r[0] + r[2] + 2 && r[0] < X + tw + 2 && Y < r[1] + 7 && r[1] < Y + 7); n++) Y += 7;
      placed.push([X, Y, tw]); img.rect(X - 1, Y - 1, tw + 1, 7, PAPER); img.text(X, Y, s, c || INK, 1); };
    // the metre grid and the hull's plan shadow (every exterior face, seen from above)
    for (let m = Math.ceil(y0); m <= y1; m++) { const p = P(0, m); img.rect(p[0], oy + my - 8, 1, ph - my * 2 + 4, C.grid); if (m % 2 === 0) img.text(p[0] - 3, oy + ph - my + 2, String(m), C.hole, 1); }
    for (const f of faces) img.fill([f.v.map((v) => P(v[0], v[1]))], C.hull);
    img.text(6, oy + 4, 'CUTAWAY KEY ' + key + (ki === 0 ? ' (THE OPEN DECKS AND THE ROOFS)' : ' (THE ROOM THIS KEY OPENS)'), INK, 1);
    // areas: flat ones green, climbs by kind; holes
    for (const a of w.walk.areas.filter((q) => q.cut === key)) { const col = a.kind === 'stair' ? C.stair : a.kind === 'ladder' ? C.ladder : C.area;
      img.fill([a.poly.map((p) => P(p[0], p[1]))].concat((a.holes || []).map((h) => h.map((p) => P(p[0], p[1])))), col); img.ring(a.poly.map((p) => P(p[0], p[1])), C.edge, 1);
      for (const h of a.holes || []) { img.fill([h.map((p) => P(p[0], p[1]))], C.hole); img.ring(h.map((p) => P(p[0], p[1])), C.edge, 1); } }
    if (ki === 0) {
      for (const wb of w.washboards || []) for (let i = 0; i + 1 < wb.outer_edge.length; i++) { const a = P(wb.outer_edge[i][0], wb.outer_edge[i][1]), b = P(wb.outer_edge[i + 1][0], wb.outer_edge[i + 1][1]); img.line(a[0], a[1], b[0], b[1], C.wash, 2); }
      for (const c of w.cleats || []) { const p = P(c.pos[0], c.pos[1]); img.rect(p[0] - 2, p[1] - 2, 5, 5, INK); img.rect(p[0] - 1, p[1] - 1, 3, 3, C.white); }
      for (const [k, v] of Object.entries((w.anchors && w.anchors.nav) || {})) { const p = P(v.x, v.y), col = k === 'port' ? C.port : k === 'star' ? C.star : C.white; img.rect(p[0] - 3, p[1] - 3, 7, 7, INK); img.rect(p[0] - 2, p[1] - 2, 5, 5, col); }
      for (const [k, v] of Object.entries((w.anchors && w.anchors.tow) || {})) { if (!v || typeof v !== 'object' || v.x == null) continue; const p = P(v.x, v.y);
        for (let i = -3; i <= 3; i++) img.rect(p[0] - (3 - Math.abs(i)), p[1] + i, (3 - Math.abs(i)) * 2 + 1, 1, C.tow); label(p[0], p[1] + 5, 'TOW ' + k, C.tow); }
    }
    for (const d of (w.house && w.house.doors) || []) { if (cutOfArea((w.interact.find((i) => i.id === d.id) || {}).area) !== key && ki !== 0) continue;
      const a = P(d.x0, d.y), b = P(d.x1, d.y); img.line(a[0], a[1], b[0], b[1], C.door, 3); if (d.hinge) { const h = P(d.hinge.x, d.hinge.y); img.rect(h[0] - 2, h[1] - 2, 6, 6, C.at); } }
    for (const a of w.walk.areas.filter((q) => q.cut === key)) { let sx = 0, sy = 0; for (const p of a.poly) { sx += p[0]; sy += p[1]; } const c = P(sx / a.poly.length, sy / a.poly.length);
      label(c[0], c[1] - 3, a.id + (a.kind ? ' (' + a.kind + (a.ramp ? ' ' + a.ramp.z0 + '>' + a.ramp.z1 : '') + ')' : a.z != null ? ' (' + a.z + ' M)' : ' (ON THE SHEER)')); }
    for (const b of (w.anchors && w.anchors.berths) || w.berths || []) { const it = w.interact.find((i) => i.id === b.id || i.id === b.interact) || {}; if (cutOfArea(it.area) !== key) continue;
      const xs = b.poly.map((v) => v[0]), yy = b.poly.map((v) => v[1]), p = P(Math.min(...xs), Math.min(...yy)), q = P(Math.max(...xs), Math.max(...yy));
      img.rect(p[0], p[1], q[0] - p[0], q[1] - p[1], C.berth); img.frame(p[0], p[1], q[0] - p[0], q[1] - p[1], INK); label((p[0] + q[0]) / 2, (p[1] + q[1]) / 2 - 2, 'BERTH ' + (b.id || '')); }
    for (const it of w.interact || []) { if (cutOfArea(it.area) !== key) continue; const a = P(it.at.x, it.at.y), r = P(it.reach.x, it.reach.y), helm = it.action === 'helm';
      img.line(a[0], a[1], r[0], r[1], C.reach, 1); img.rect(r[0] - 2, r[1] - 2, 5, 5, C.reach);
      img.line(a[0] - 3, a[1] - 3, a[0] + 3, a[1] + 3, helm ? C.helm : C.at, 2); img.line(a[0] - 3, a[1] + 3, a[0] + 3, a[1] - 3, helm ? C.helm : C.at, 2); label(a[0], a[1] + 6, it.id, helm ? [150, 70, 0] : C.at); }
    if (ki === 0 && w.walk.spawn) { const p = P(w.walk.spawn.x, w.walk.spawn.y); img.frame(p[0] - 4, p[1] - 4, 9, 9, INK); label(p[0], p[1] + 7, 'SPAWN'); }
  });
  // the legend and the scale bar
  const ly = top + keys.length * ph + 4; let X = 8;
  const key = (c, s, shape) => { if (shape === 'x') { img.line(X, ly, X + 6, ly + 6, c, 2); img.line(X, ly + 6, X + 6, ly, c, 2); } else img.rect(X, ly, 8, 8, c); X = img.text(X + 12, ly + 2, s, INK, 1) + 10; };
  key(C.area, 'WALK AREA'); key(C.stair, 'CLIMB: STAIR'); key(C.ladder, 'CLIMB: LADDER'); key(C.hole, 'HOLE (A FITTING)'); key(C.at, 'INTERACT (AT)', 'x'); key(C.helm, 'HELM', 'x'); key(C.reach, 'ITS REACH POINT');
  X = 8; const ly2 = ly + 14, key2 = (c, s) => { img.rect(X, ly2, 8, 8, c); X = img.text(X + 12, ly2 + 2, s, INK, 1) + 10; };
  key2(C.wash, 'WASHBOARD EDGE'); key2(C.tow, 'TOW POINT'); key2(C.port, 'NAV PORT'); key2(C.star, 'NAV STARBOARD'); key2(C.white, 'NAV WHITE / CLEAT'); key2(C.berth, 'BERTH'); key2(C.door, 'DOOR (RED: HINGE)');
  const sy = ly + 30; img.rect(8, sy, 5 * PPM, 3, INK); for (let m = 0; m <= 5; m++) { img.rect(8 + m * PPM, sy - 3, 1, 9, INK); img.text(8 + m * PPM + 3, sy + 6, m + ' M', INK, 1); }
  img.text(8 + 5 * PPM + 30, sy + 1, 'BOW TO THE RIGHT, STARBOARD DOWN; Z IN METRES ABOVE THE KEEL; DWL ' + w.DWL, INK, 1);
  img.save(nm + '-deckplan');
}

// ---- the kit's sheets ----
function lineup(kit) {
  const all = FLEET.map(loadFleet).map((f) => ({ a: f.H.render(SE, {}), W: f.W, H: f.Hh, label: f.label }))
    .concat(kit.map((b) => { const { H } = loadRig(b); return { a: H.render(SE, {}), W: H.W, H: H.H, label: (H.label || b.hull).replace(/[^\x20-\x7e]/g, '-') + ' (NEW)' }; }));
  for (const c of all) c.b = bbox(c.a, c.W, c.H);
  const gap = 14, rowH = Math.max(...all.map((c) => c.b.y1 - c.b.y0 + 1)) + 24, wide = all.reduce((s, c) => s + Math.max(c.b.x1 - c.b.x0 + 1, textW(c.label, 1)) + gap, gap);
  const img = new Img(wide, 20 + rowH * 2, GREY); img.text(6, 5, 'SILHOUETTE LINE-UP AT SE, 1X, ONE BASELINE (THE LOWEST PAINTED ROW)', INK, 2);
  for (let r = 0; r < 2; r++) { let X = gap; const base = 20 + rowH * (r + 1) - 12;
    for (const c of all) { const cw = Math.max(c.b.x1 - c.b.x0 + 1, textW(c.label, 1)); img.blit(c.a, c.W, c.H, X - c.b.x0, base - 1 - c.b.y1, r ? [0, 0, 0] : null); img.text(X, base + 3, c.label, INK, 1); X += cw + gap; } }
  img.save('lineup');
}
// one boat in a tow picture: its picture's pivot put where a point of the LEAD boat's frame projects
function towPicture(kit) {
  const have = (id) => kit.find((b) => b.hull === id), scenes = [];
  if (have('coast_guard_lifeboat')) scenes.push({ title: 'LIFEBOAT TOWING THE CAPE ISLANDER', lead: have('coast_guard_lifeboat'), state: { tow: 1 }, other: FLEET[2], at: (L, O) => [0, -(L.loa / 2 + 9.5 + 6.4), L.DWL - 0.42], line: true });
  if (have('harbour_tug')) scenes.push({ title: 'TUG ALONGSIDE THE SIDE DRAGGER', lead: have('harbour_tug'), state: {}, other: FLEET[3], at: (L, O) => [-(L.beam / 2 + 3.25 + 0.25), 3.0, L.DWL - O.H.DWL], line: false });
  if (!scenes.length) return;
  const W = 1100, Hh = 640, img = new Img(W * scenes.length, Hh + 20, SEA); img.text(6, 5, 'TOW PICTURES AT SE, 1X (WHOLE HULLS: THE RIGS PAINT NO WATER)', INK, 2);
  scenes.forEach((s, i) => { const { H } = loadRig(s.lead), O = loadFleet(s.other), w = JSON.parse(lfText(walkPath(s.lead)));
    const L = { loa: w.loh_m || w.loa_m, beam: w.beam_m, DWL: H.DWL }, at = s.at(L, O), off = proj(SE, H.defaultElev, at, H.PX), mid = proj(SE, H.defaultElev, [at[0] / 2, at[1] / 2, 0], H.PX);
    const ox = i * W + W / 2 - mid[0], oy = 20 + Hh / 2 + 60 - mid[1];   // the lead's pivot on the sheet
    const drawLead = () => img.blit(H.render(SE, s.state), H.W, H.H, Math.round(ox - H.pivot.x), Math.round(oy - H.pivot.y));
    const drawOther = () => img.blit(O.H.render(SE, {}), O.W, O.Hh, Math.round(ox + off[0] - O.pivot.x), Math.round(oy + off[1] - O.pivot.y));
    const otherFirst = proj(SE, 0, at, 1)[1] === 0 ? true : (at[0] * Math.sin(SE * Math.PI / 4) + at[1] * Math.cos(SE * Math.PI / 4)) > 0;   // the farther boat first
    if (otherFirst) drawOther(); else drawLead();
    if (s.line && w.anchors.tow) { const a = w.anchors.tow.sternLead, e = w.anchors.tow.streamEnd, bow = [at[0], at[1] + 6.35, at[2] + 1.55];   // to the tow's stem head
      const p0 = proj(SE, H.defaultElev, [a.x, a.y, a.z], H.PX), p1 = proj(SE, H.defaultElev, bow, H.PX), sag = (e.z - a.z) * Math.cos(H.defaultElev * Math.PI / 180) * H.PX * -1;
      let prev = null; for (let k = 0; k <= 40; k++) { const t = k / 40, x = ox + p0[0] + (p1[0] - p0[0]) * t, y = oy + p0[1] + (p1[1] - p0[1]) * t + sag * 4 * t * (1 - t) * 0.8;
        if (prev) img.line(prev[0], prev[1], x, y, [0xb4, 0x9a, 0x74], 2); prev = [x, y]; } }
    if (otherFirst) drawLead(); else drawOther();
    img.text(i * W + 8, Hh + 4, s.title, INK, 2); });
  img.save('tow');
}

function main(argv) {
  const hi = argv.indexOf('--hull'), only = hi >= 0 ? argv[hi + 1] : null;
  for (const b of BOATS.filter((x) => !only || x.hull === only)) hullSheets(b);
  lineup(BOATS); towPicture(BOATS);
}
main(process.argv.slice(2));
