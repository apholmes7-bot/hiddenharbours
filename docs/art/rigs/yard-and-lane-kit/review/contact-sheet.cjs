'use strict';
/* contact-sheet.cjs: the review pictures (Node 18+, built-ins only).
     review/yard-and-lane-contact-sheet.png   every piece at scale 2 (nearest neighbour), on mid-green and on mid-grey
     review/yard-and-lane-test-layout.png     a 6 x 4 m yard laid from the pieces at scale 2: picket fence on two sides with a
                                              gate, hedge on two sides, a flagstone path loop through the gate to a gravel lane,
                                              a gravel pad off the lane; then an open gate and the mailboxes by a north-south lane;
                                              then, with --refs, the JOINS: the delivered east-west rows turning into this kit's
                                              north-south runs
   --refs <dir>: a folder holding the delivered rows' sprites, for the JOINS only (never committed with the kit):
     NmcShore_hedge_1.png and NmcShore_picketFence_1.png (the Shore Lane kit, PR 1675) and hedge_192e43.png (the town props,
     PR 1674). Without it the JOINS are left out.
   No night pictures: none of these pieces has a window or a lamp, so nothing changes at night.
   Run: node docs/art/rigs/yard-and-lane-kit/review/contact-sheet.cjs [--out <dir>] [--refs <dir>] */
const fs = require('fs'), path = require('path');
const { rows } = require('../lib/catalogue.cjs'), { finish, text } = require('../lib/finish.cjs'), PNG = require('../lib/png.cjs'), R = require('../lib/raster.cjs');
const GREEN = [110, 128, 88], GREY = [128, 128, 128], INK = [24, 30, 24], INK2 = [236, 236, 228];
const pics = new Map(rows.map(r => [r.name, finish(r.draw())]));

function sheet(W, H, bg) { const img = new Uint8ClampedArray(W * H * 4); for (let i = 0; i < W * H; i++) { img.set(bg, i * 4); img[i * 4 + 3] = 255; } return img; }
function band(img, W, y0, y1, bg) { for (let y = y0; y < y1; y++) for (let x = 0; x < W; x++) { img.set(bg, (y * W + x) * 4); img[(y * W + x) * 4 + 3] = 255; } }
function blit(img, W, H, pic, x, y, s) { for (let py = 0; py < pic.h * s; py++) for (let px = 0; px < pic.w * s; px++) { const si = (((py / s) | 0) * pic.w + ((px / s) | 0)) * 4; if (!pic.rgba[si + 3]) continue;
  const X = x + px, Y = y + py; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const di = (Y * W + X) * 4; img[di] = pic.rgba[si]; img[di + 1] = pic.rgba[si + 1]; img[di + 2] = pic.rgba[si + 2]; img[di + 3] = 255; } }

// ---- the contact sheet -------------------------------------------------------------------------------------------------------
function contactSheet() {
  const S = 2, PAD = 10, FAM = [['FLAG', 'FLAGSTONE PATH 1 M'], ['LANE', 'GRAVEL LANE 3 M AND PADS'], ['PICKET', 'PICKET FENCE'], ['HEDGE', 'HEDGES'], ['MAIL', 'MAILBOXES FOR A NORTH-SOUTH LANE']];
  const lines = []; // each line: { title, items: [name] } wrapped at a width
  const MAXW = 1900;
  for (const [fam, title] of FAM) { let cur = [], w = PAD; for (const r of rows.filter(r => r.fam === fam)) { const pw = pics.get(r.name).w * S + PAD; if (w + pw > MAXW && cur.length) { lines.push({ title, items: cur }); cur = []; w = PAD; } cur.push(r.name); w += Math.max(pw, 56); } if (cur.length) lines.push({ title, items: cur }); }
  const lh = lines.map(l => Math.max(...l.items.map(n => pics.get(n).h)) * S + 16);
  const W = MAXW + PAD, half = lh.reduce((a, b) => a + b + 12, 0) + 14, H = half * 2 + 16;
  const img = sheet(W, H, GREEN); band(img, W, half + 8, H, GREY);
  text(img, W, 6, 4, 'YARD AND LANE KIT  SCALE 2  ON MID-GREEN', INK); text(img, W, 6, half + 12, 'THE SAME ON MID-GREY', INK);
  for (const [k, y00] of [[0, 14], [1, half + 22]]) { let y = y00;
    lines.forEach((l, li) => { text(img, W, 6, y, l.title, k ? INK2 : INK); let x = PAD; const top = y + 8, base = top + lh[li] - 16;
      for (const n of l.items) { const p = pics.get(n); blit(img, W, H, p, x, base - p.h * S, S); text(img, W, x, base + 2, n.replace(/^(flagPath|lane|picket|hedgeLow|hedge|mailboxes|mailbox)/, (m) => m === 'hedgeLow' ? 'LOW ' : m === 'hedge' ? '' : m === 'mailboxes' ? '3 BOX ' : ''), k ? INK2 : INK); x += Math.max(p.w * S + PAD, 56); }
      y += lh[li] + 12; }); }
  return { W, H, img };
}

// ---- the test layout -----------------------------------------------------------------------------------------------------------
/* plan metres; a piece stands with its ground point at (e, n). Floor first, then raised pieces from north to south. */
function yardPlan() {
  const P = [];
  const put = (name, e, n, order) => P.push({ name, e, n, order: order || 0 });
  // the lane, east-west along n = -2.5 (3 m modules), a tee north to a parking pad
  put('laneEndW', 0, -2.5); put('laneEW', 3, -2.5); put('laneEW', 6, -2.5); put('laneTeeN', 9, -2.5); put('laneEndE', 12, -2.5); put('gravelPadNS', 9, 1.5);
  // the flagstone path: in through the gate to a loop round a strip of lawn
  put('flagPathNS', 2.5, -0.5); put('flagPathTeeS', 2.5, 0.5); put('flagPathCornerNE', 1.5, 0.5); put('flagPathEW', 3.5, 0.5); put('flagPathCornerNW', 4.5, 0.5);
  put('flagPathNS', 1.5, 1.5); put('flagPathNS', 4.5, 1.5); put('flagPathCornerSE', 1.5, 2.5); put('flagPathEW', 2.5, 2.5); put('flagPathEW', 3.5, 2.5); put('flagPathCornerSW', 4.5, 2.5);
  // the hedge: north side east-west (0..6 at n 4), west side north-south (4..1 at e 0). The corner at the north-west vertex
  // (it runs south and east) stands half a metre south of it and draws the west side's first metre; then bays, then the end
  for (let e = 0.5; e < 6; e++) put('hedgeEW', e, 4); for (const n of [1.5, 2.5]) put('hedgeNS', 0, n);
  put('hedgeCornerSE', 0, 3.5); put('hedgeEndS', 0, 1, 2);
  // the picket fence: west stub (0,0)-(0,1), south side (0..6 at n 0) with a gate between posts at 2 and 3, east side (6, 0..3);
  // a post bay (its post at its middle) every second bay where the side is long enough
  put('picketNS', 0, 0.5); for (const e of [0.5, 1.5, 3.5, 5.5]) put('picketEW', e, 0); put('picketPostBayEW', 4.5, 0); put('picketGateEW', 2.5, 0);
  for (const n of [0.5, 2.5]) put('picketNS', 6, n); put('picketPostBayNS', 6, 1.5);
  for (const [e, n] of [[0, 0], [0, 1], [2, 0], [3, 0], [6, 0], [6, 3]]) put('picketPost', e, n, 1);
  return { P, e0: -2.2, e1: 14, n0: -4.4, n1: 6.6 };
}
function sidePlan() {
  const P = [], put = (name, e, n, order) => P.push({ name, e, n, order: order || 0 });
  // a north-south lane with its mailboxes on the west verge (doors east) and the east verge (doors west)
  put('laneEndS', 3, 0); put('laneNS', 3, 3); put('laneBendSE', 3, 6); put('laneEW', 6, 6); put('laneEndE', 9, 6);
  put('mailboxEastWhite', 1.2, 1.5); put('mailboxEastBlack', 1.2, 2.6); put('mailboxEastCedar', 1.2, 3.7); put('mailboxesWest', 4.9, 2.6);
  // a gate standing open: a north-south fence with its leaf swung east, and an east-west fence with its leaf swung north
  for (const n of [0.5, 2.5]) put('picketNS', 8, n); put('picketGateEW', 8.5, 1); for (const [e, n] of [[8, 0], [8, 1], [8, 2], [8, 3]]) put('picketPost', e, n, 1);
  for (const e of [10.5, 12.5]) put('picketEW', e, 1); put('picketGateNS', 11, 1.5); for (const [e, n] of [[10, 1], [11, 1], [12, 1], [13, 1]]) put('picketPost', e, n, 1);
  // the low box hedge round a bed: all four corner fills (named by the ways the hedge leaves each vertex)
  for (const e of [12, 13]) { put('hedgeLowEW', e, 4); put('hedgeLowEW', e, 6); }
  // (each corner draws its arm's first metre, so this 1 m deep bed needs no north-south bay)
  put('hedgeLowCornerNE', 11.5, 4.5, 1); put('hedgeLowCornerNW', 13.5, 4.5, 1); put('hedgeLowCornerSE', 11.5, 5.5, 1); put('hedgeLowCornerSW', 13.5, 5.5, 1);
  return { P, e0: -0.5, e1: 14.4, n0: -1.8, n1: 8.2 };
}
/* the JOINS: each delivered east-west row (a crop of its sprite, ends cut off) laid as a row of a ring or a fence, and this
   kit's corners and north-south runs turning off it. A delivered row is { pic } in the plan, standing at its ground row. */
function joinPlan(dir) {
  const P = [], put = (name, e, n, order) => P.push({ name, e, n, order: order || 0 });
  const crop = (file, x0, x1, pvx, pvy) => { const im = PNG.read(path.join(dir, file)), w = x1 - x0, rgba = new Uint8ClampedArray(w * im.h * 4);
    for (let y = 0; y < im.h; y++) rgba.set(im.rgba.subarray((y * im.w + x0) * 4, (y * im.w + x1) * 4), y * w * 4);
    return { w, h: im.h, rgba, px: pvx - x0, py: pvy }; };
  const row = (pic, e, n) => P.push({ pic, e, n, order: 0, layer: 'raised' });
  // a ring of each hedge, 4 m across: the delivered row on its south and north sides, this kit's corners and bays on the others
  for (const [kind, pic, e0] of [['hedge', crop('NmcShore_hedge_1.png', 200, 328, 200, 46), 0], ['hedgeLow', crop('hedge_192e43.png', 300, 428, 300, 38), 7]]) {
    row(pic, e0, 0); row(pic, e0, 4);
    for (const e of [e0, e0 + 4]) for (const n of [1.5, 2.5]) put(kind + 'NS', e, n);
    put(kind + 'CornerNE', e0, 0.5); put(kind + 'CornerNW', e0 + 4, 0.5); put(kind + 'CornerSE', e0, 3.5); put(kind + 'CornerSW', e0 + 4, 3.5); }
  // the Shore Lane picket row between two of its posts (1.5 m apart, no shrub between), and this kit's fence leaving one post
  // north, the other south
  const pk = crop('NmcShore_picketFence_1.png', 521, 574, 523, 38), e1 = 14, e2 = e1 + 48 / 32;
  row(pk, e1, 0);
  put('picketNS', e1, 0.5); put('picketPostBayNS', e1, 1.5); put('picketNS', e1, 2.5); put('picketPost', e1, 3, 1);
  put('picketNS', e2, -0.5); put('picketPostBayNS', e2, -1.5); put('picketNS', e2, -2.5); put('picketPost', e2, -3, 1);
  return { P, e0: -1.5, e1: 18, n0: -4.2, n1: 6.2 };
}
function layout(plan, bg, S) {
  const { P, e0, e1, n0, n1 } = plan, ox = -Math.round(e0 * 32), oy = Math.round(n1 * R.DEPTH) + 40;
  const W1 = Math.round((e1 - e0) * 32), H1 = Math.round((n1 - n0) * R.DEPTH) + 40, img1 = sheet(W1, H1, bg);
  const at = (p) => [ox + Math.round(p.e * 32), oy - Math.round(p.n * R.DEPTH)];
  const byLayer = (l) => P.filter(p => (p.layer || rows.find(r => r.name === p.name).layer) === l);
  const draw = (p) => { const pic = p.pic || pics.get(p.name), [x, y] = at(p); blit(img1, W1, H1, pic, x - pic.px, y - pic.py, 1); };
  byLayer('floor').forEach(draw);
  byLayer('raised').sort((a, b) => (at(a)[1] - at(b)[1]) || (a.order - b.order) || (a.e - b.e)).forEach(draw);
  // scale up
  const W = W1 * S, H = H1 * S, img = new Uint8ClampedArray(W * H * 4);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const s = (((y / S) | 0) * W1 + ((x / S) | 0)) * 4, d = (y * W + x) * 4; img[d] = img1[s]; img[d + 1] = img1[s + 1]; img[d + 2] = img1[s + 2]; img[d + 3] = 255; }
  return { W, H, img };
}
function testLayout(refs) {
  const S = 2, parts = [layout(yardPlan(), GREEN, S), layout(yardPlan(), GREY, S), layout(sidePlan(), GREEN, S)];
  if (refs) parts.push(layout(joinPlan(refs), GREEN, S));
  const W = Math.max(...parts.map(p => p.W)), H = parts.reduce((a, p) => a + p.H + 16, 16), img = sheet(W, H, [60, 66, 60]); let y = 16;
  text(img, W, 6, 4, 'TEST LAYOUT  SCALE 2: A 6 X 4 M YARD (GREEN, THEN GREY), THEN A NORTH-SOUTH LANE, OPEN GATES AND A HEDGED BED', INK2);
  parts.forEach((p, k) => { if (k === 3) text(img, W, 6, y - 11, 'JOINS: DELIVERED EAST-WEST ROWS (SHORE LANE PRIVET 1675, TOWN BOX 1674, SHORE LANE PICKET 1675) TURNING INTO THIS KIT', INK2);
    for (let yy = 0; yy < p.H; yy++) img.set(p.img.subarray(yy * p.W * 4, (yy + 1) * p.W * 4), ((y + yy) * W) * 4); y += p.H + 16; });
  return { W, H, img };
}

if (require.main === module) {
  const i = process.argv.indexOf('--out'), out = i > 0 ? process.argv[i + 1] : __dirname, j = process.argv.indexOf('--refs'), refs = j > 0 ? process.argv[j + 1] : null;
  const cs = contactSheet(); PNG.write(path.join(out, 'yard-and-lane-contact-sheet.png'), cs.W, cs.H, cs.img);
  const tl = testLayout(refs); PNG.write(path.join(out, 'yard-and-lane-test-layout.png'), tl.W, tl.H, tl.img);
  console.log('contact sheet', cs.W + 'x' + cs.H, '; test layout', tl.W + 'x' + tl.H, '->', out);
}
module.exports = { contactSheet, testLayout };
