// Offline contact sheets. Scenery and cast shadows stay on these plates.
'use strict';
const path = require('node:path');
const png = require('../lib/png.cjs');
const { text } = require('../lib/finish.cjs');
const ref = name => png.read(path.join(__dirname, 'refs', name));
const TILE = 68, H = 64, GAP = 4, W = TILE * 4 + GAP * 5, HEADER = 16, ROW = HEADER + H + 15;
const inks = new Map();
function rgb(hex) {
  if (!inks.has(hex)) inks.set(hex, Buffer.from(hex + 'ff', 'hex'));
  return inks.get(hex);
}
function surface(w, h, colour) {
  const rgba = Buffer.alloc(w * h * 4);
  if (colour) rgba.fill(rgb(colour));
  return { w, h, rgba };
}
function rect(p, x, y, w, h, c) {
  const x1 = Math.min(x + w, p.w);
  if (x1 <= 0 || x >= p.w) return;
  for (let j = Math.max(0, y); j < Math.min(y + h, p.h); j++)
    p.rgba.fill(rgb(c), 4 * (j * p.w + Math.max(x, 0)), 4 * (j * p.w + x1));
}
function stamp(dst, src, left, top, x0 = 0, width = src.w) {
  for (let y = 0; y < src.h; y++) for (let x = 0; x < width; x++) {
    const X = left + x, Y = top + y, i = (y * src.w + x0 + x) * 4;
    if (X < 0 || Y < 0 || X >= dst.w || Y >= dst.h || !src.rgba[i + 3]) continue;
    dst.rgba.set(src.rgba.subarray(i, i + 4), (Y * dst.w + X) * 4);
  }
}
function ellipse(p, x, y, rx, ry, colour) {
  for (let j = -ry; j < ry; j++) {
    const dx = Math.round(rx * Math.sqrt(1 - ((j + 0.5) / ry) ** 2));
    rect(p, x - dx, y + j, dx * 2, 1, colour);
  }
}
function rush(p, x, y, base, tip) {
  rect(p, x, y - 3, 9, 3, base);
  rect(p, x - 2, y - 6, 3, 4, base);
  rect(p, x + 2, y - 8, 3, 7, base);
  rect(p, x + 7, y - 5, 3, 4, base);
  rect(p, x - 3, y - 7, 3, 3, tip);
  rect(p, x + 2, y - 10, 2, 5, tip);
  rect(p, x + 8, y - 6, 3, 3, tip);
}
function tideEdge() {
  const p = surface(TILE, H, 'b19a7f');
  // Strips of damp sand and the receding tide, kept behind the rim.
  const edge = [15,15,14,14,12,12,10,10,10,11,12,12,13,13,15,16,16];
  edge.forEach((v, i) => {
    rect(p, i * 4, 0, 4, v + 5, '938676');
    rect(p, i * 4, 0, 4, v + 2, '78786d');
    rect(p, i * 4, 0, 4, v, '628b8a');
    rect(p, i * 4, 0, 4, v - 5, '47747b');
  });
  for (const [x,y,w,c] of [
    [3,5,12,'78a3a0'],[0,7,7,'78a3a0'],[44,6,13,'78a3a0'],[49,4,15,'78a3a0'],
    [25,2,9,'85a7a5'],[8,12,8,'a7bdb0'],[16,10,7,'a7bdb0'],[50,11,6,'a7bdb0'],
    [4,24,9,'a38d72'],[10,26,7,'a38d72'],[53,26,13,'c1ad91'],[59,24,9,'c1ad91'],
    [2,37,11,'c2aa89'],[6,39,12,'c2aa89'],[52,37,8,'a38d72'],[0,48,9,'9b866c'],
    [11,55,13,'c0a987'],[17,57,12,'c0a987'],[43,58,9,'a28b71'],[39,60,9,'a28b71']
  ]) rect(p, x, y, w, 2, c);
  // A clump of marram on the dry side. No grass on the prop silhouette.
  ellipse(p, 5, 62, 15, 6, '917950');
  ellipse(p, 67, 61, 10, 5, '957e56');
  rush(p, 2, 59, '687045', '989959');
  rush(p, 61, 59, '676740', '979055');
  return p;
}
function laneEdge() {
  const p = surface(TILE, H, '648152');
  rect(p, 0, 0, TILE, 12, '4e704a');
  for (const [x,y,w] of [[0,10,8],[17,9,11],[39,8,12],[51,9,17],[12,32,6],
    [4,34,10],[55,23,9],[58,25,10],[45,42,7],[52,40,10],[4,47,12]]) {
    rect(p, x, y, w, 3, y < 12 ? '57794c' : '79945a');
  }
  const verge = [53,52,54,54,53,53,52,53,54,54,54,52,52,51,51,52,53];
  verge.forEach((v,i) => {
    rect(p, i * 4, v, 4, H, '927551');
    rect(p, i * 4, v + 2, 4, H, 'b3956e');
  });
  rect(p, 12, 58, 8, 2, 'c0a67f');
  rect(p, 18, 60, 11, 2, 'c0a67f');
  rect(p, 54, 58, 10, 2, 'a38762');
  ellipse(p, 4, 26, 17, 5, '4c6c46');
  stamp(p, ref('YardLane_picketPostBayEW.png'), -15, -5);
  rush(p, 2, 30, '48683e', '7c954f');
  rush(p, 11, 32, '48683e', '8ca25f');
  rush(p, 61, 45, '4a693e', '89a057');
  return p;
}
// The two sky keys from Resources/DayNightProfile.asset, applied in
// linear light. The context board holds exposure fixed for comparison.
// A separate very dark plate also applies the dusk intensity key.
const KEYS = { daylight: [0.98, 1, 1], dusk: [0.36, 0.40, 0.52] };
function grade(p, key, exposure = 1) {
  const lut = KEYS[key].map(f => Uint8ClampedArray.from({ length: 256 }, (_, i) => {
    const s = i / 255;
    const v = (s <= 0.04045 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4) * f * exposure;
    return 255 * (v <= 0.0031308 ? 12.92 * v : 1.055 * v ** (1 / 2.4) - 0.055);
  }));
  for (let i = 0; i < p.rgba.length; i += 4)
    for (let c = 0; c < 3; c++) p.rgba[i + c] = lut[c][p.rgba[i + c]];
  return p;
}
function panels(files, key, exposure = 1) {
  function piece(name) {
    const record = JSON.parse(files.get('gameplay/' + name + '.gameplay.json'));
    return { ...record, art: png.read(files.get('sprites/' + record.sprite.file)) };
  }
  const cask = piece('seawaterBarrel'), letter = piece('nedsLetter');
  const [px, py] = cask.sprite.pivotPx;
  const tubs = [tideEdge(), tideEdge()];
  tubs.forEach((p, i) => {
    ellipse(p, 38, 46, i ? 13 : 15, 7, '927d66');
    ellipse(p, 35, 46, i ? 10 : 12, 7, '776652');
  });
  stamp(tubs[0], cask.art, 34 - px, 45 - py);
  // Existing St Peters landing uses baitBarrel_4, x 80..99, pivot (10,27).
  stamp(tubs[1], ref('baitBarrel.png'), 34 - 10, 45 - 27, 80, 20);
  const { host, topLeftInHostPx: [lx, ly] } = letter.anchors;
  const box = ref(host.file), x = 32 - host.pivotPx[0], y = 47 - host.pivotPx[1];
  const boxes = [laneEdge(), laneEdge()];
  for (const p of boxes) {
    ellipse(p, 37, 48, 10, 3, '4b683f');
    ellipse(p, 33, 47, 5, 2, '3b5639');
    stamp(p, box, x, y);
  }
  stamp(boxes[0], letter.art, x + lx, y + ly);
  return [...tubs, ...boxes].map(p => grade(p, key, exposure));
}
function board(files, key, exposure = 1) {
  const p = surface(W, ROW, '19262b'), paper = 'e4dfcc', water = '89b9ba', gold = 'dbbc80';
  const label = (x,y,s,c) => text(p.rgba, p.w, x, y, s, rgb(c));
  const title = (exposure === 1 ? key : 'DUSK AT 0.18').toUpperCase();
  label(GAP, 5, 'ST PETERS', paper);
  label(47, 5, '/', '708282');
  label(55, 5, title, gold);
  const scale = '32 PX/M';
  label(W - GAP - scale.length * 4 + 1, 5, scale, water);
  rect(p, 63 + title.length * 4, 7, W - 106 - title.length * 4, 1, '405557');
  const captions = ['SEAWATER', 'BAIT / REF', 'WITH LETTER', 'BOX ONLY'];
  panels(files, key, exposure).forEach((tile, i) => {
    const x = GAP + (TILE + GAP) * i;
    stamp(p, tile, x, HEADER);
    const s = captions[i];
    label(x + TILE / 2 - s.length * 2, HEADER + H + 5, s, i % 2 ? '93a6a6' : paper);
  });
  return p;
}
function encode(p, factor = 1) {
  if (factor === 1) return png.write(null, p.w, p.h, p.rgba);
  const q = surface(p.w * factor, p.h * factor);
  for (let y = 0; y < q.h; y++) for (let x = 0; x < q.w; x++) {
    const i = (Math.floor(y / factor) * p.w + Math.floor(x / factor)) * 4;
    q.rgba.set(p.rgba.subarray(i, i + 4), (y * q.w + x) * 4);
  }
  return png.write(null, q.w, q.h, q.rgba);
}
function plates(files) {
  const out = new Map(), both = surface(W, ROW * 2);
  for (const [i, key] of ['daylight', 'dusk'].entries()) {
    const page = board(files, key);
    stamp(both, page, 0, i * ROW);
    for (const n of [1, 5]) out.set(key + '-' + n + 'x.png', encode(page, n));
  }
  out.set('comparison-4x.png', encode(both, 4));
  out.set('dusk-low-light-5x.png', encode(board(files, 'dusk', 0.18), 5));
  return out;
}
module.exports = { plates, panels, grade };
