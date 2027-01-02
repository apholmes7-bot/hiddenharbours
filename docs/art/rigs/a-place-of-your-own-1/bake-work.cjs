/* The people of the lot from rig 13, as sheets: `node bake-work.cjs <folder>`. Eight ways down (0 from behind, then clockwise),
   frames across, the tool drawn in the hands by the rig's own things and sorted against the body by depth. The large stone being rolled is a sheet
   of its own: eight ways down, sixteen turns about its long axis across. */
'use strict';
const path = require('path'), { C, P, D, ev } = require('../character/rig13/tools/yard.cjs'), { held } = require('../carried-things-1/lib/held.cjs'), BIG = 260, MID = 130, FOOT = 170, TURNS = 16;
/* the lot's name: the rig's clip, every how many frames, and what is in the hands; shovel and hatchet are drawn by carried-things-1 */
const ME = { idle: ['idle', 1], walk: ['walk', 1], idle_tray: ['carryCrateIdle', 1], walk_tray: ['carryCrateWalk', 1], lift: ['crateLift', 2], place: ['crateSetDown', 2], reach_ground: ['reach', 1], reach_side: ['stackShelf', 2],
  scrub: ['wipeDown', 1], bench: ['bench', 1], sleep: ['sleep', 1], dig: ['dig', 1, 'shovel'], chop: ['chop', 1, 'hatchet'], split: ['axeSwing', 2, 'axe'], mow: ['scytheMow', 2, 'scythe'], bar: ['barHeave', 2, 'bar'], bar_loose: ['barLoose', 2, 'bar'],
  push: ['shoveSquare', 2], roll_start: ['rollStart', 2], roll: ['rollPush', 2] }, OTHERS = { idle: ['idle', 1], walk: ['walk', 1] };
const ap = (R, v) => [0, 1, 2].map((i) => R[i * 3] * v[0] + R[i * 3 + 1] * v[1] + R[i * 3 + 2] * v[2]);
function lay(img, z, r, px, py) { for (let y = 0; y < r.H; y++) for (let x = 0; x < r.W; x++) { const i = y * r.W + x, X = x - px + MID, Y = y - py + FOOT; if (!r.rgba[i * 4 + 3] || X < 0 || Y < 0 || X >= BIG || Y >= BIG) continue; const k = Y * BIG + X;
  if (r.dep[i] >= z[k]) continue; z[k] = r.dep[i]; for (let c = 0; c < 4; c++) img.rgba[k * 4 + c] = r.rgba[i * 4 + c]; } }
function thing(img, z, yaw, faces, R, p) { const cam = Object.assign({}, C.camOf({ yaw }), { W: BIG, H: BIG, cx: MID, cy: FOOT }); lay(img, z, C.paint(faces.map((f) => Object.assign({}, f, { v: f.v.map((v) => ap(R, v).map((x, i) => x + p[i])) })), cam, P.build('bar', {}).mats, {}), MID, FOOT); }
const blank = () => { const img = D.mk(BIG, BIG, [0, 0, 0]); img.rgba.fill(0); return img; }, far = () => new Float32Array(BIG * BIG).fill(Infinity), list = {}, ways = Array.from({ length: 8 }, (_, d) => d * 45), out = process.argv[2], I = [1, 0, 0, 0, 1, 0, 0, 0, 1];
function sheet(name, cells) { let l = BIG, r = 0, t = BIG, b = 0; for (const c of cells.flat()) for (let i = 0; i < BIG * BIG; i++) if (c.rgba[i * 4 + 3]) { const x = i % BIG, y = (i / BIG) | 0; l = Math.min(l, x); r = Math.max(r, x); t = Math.min(t, y); b = Math.max(b, y); }
  l--; t--; const w = r + 2 - l, h = b + 2 - t, g = D.mk(w * cells[0].length, h * cells.length, [0, 0, 0]); g.rgba.fill(0);
  cells.forEach((row, j) => row.forEach((c, i) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) for (let k = 0; k < 4; k++) g.rgba[((j * h + y) * g.W + i * w + x) * 4 + k] = c.rgba[((y + t) * BIG + x + l) * 4 + k]; }));
  D.png(g, path.join(out, name + '.png')); list[name] = { cell: [w, h], pivot: [MID - l, FOOT - t], columns: cells[0].length }; }
function person(who, build, clips) { for (const [name, [clip, every, tool]] of Object.entries(clips)) sheet(who + '_' + name, ways.map((yaw) => Array.from({ length: Math.ceil(C.ANIMS[clip].frames / every) }, (_, k) => { const frame = k * every, img = blank(), z = far(), e = ev(clip, frame, build);
  const prop = tool && e.l ? e.l.props && e.l.props.find((p) => p.piece === tool) : null; if (prop) thing(img, z, yaw, P.build(tool, {}).faces, prop.R, prop.p); else if (tool) thing(img, z, yaw, held(tool, e.p.tool), I, [0, 0, 0]);
  lay(img, z, C.render({ build, clip, frame, yaw }), C.pivot.x, C.pivot.y); return img; }))); }
person('Me', C.BUILDS.fisher, ME); for (const who of ['Nan', 'Hand', 'Skipper']) person(who, C.BUILDS[who.toLowerCase()], OTHERS);
sheet('StoneLarge_rolled', ways.map((yaw) => Array.from({ length: TURNS }, (_, k) => { const a = -k / TURNS * 2 * Math.PI, c = Math.cos(a), s = Math.sin(a), img = blank(); thing(img, far(), yaw, P.build('round', {}).faces, [1, 0, 0, 0, c, -s, 0, s, c], [0, 0, 0.25]); return img; })));
require('fs').writeFileSync(path.join(__dirname, 'work.json'), JSON.stringify(list, null, 1) + '\n'); console.log(JSON.stringify(list));
