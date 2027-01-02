/* WHAT THE GAME LOADS for a region's banks, path steps, brook ledges and lips. Reads the region's list (StPetersBanks.json, made by
   places11.js) and writes, into the game's own folders:

     node game11.js                 pages of pieces: _index, _normal, _mask, _colour (the cliff shader's own maps, so a piece takes the
                                    same light, wet foot, foam and snow as the wall beside it), and the layout: where each piece and lip lies
     node game11.js --ground <dir>  the ground weights under and beside them: the cells that differ from the splat pictures in <dir> (the island's, without this
                                     paint) as Data/Terrain/StPetersShorePaint.json, which the terrain plan lays over its own paint

   The light's head was laid in a step of its own: its groups are listed under "later". */
'use strict';
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const PNG = require('./png11.js'), C = require('./coastRig11.js'), PL = require('./places11.js');
const ROOT = path.join(__dirname, '../../../..'), D = path.join(ROOT, 'Assets/_Project'), RD = Math.round, FL = Math.floor;
const LIST = JSON.parse(fs.readFileSync(path.join(__dirname, 'StPetersBanks.json'), 'utf8')), PXM = 24.5, PAGE = 1024, LEAST_DROP = 1.5;
const HEAD = ["the light's head, neck", "the light's head, back", 'the hollow under the head', 'the neck, two steps', 'the neck, outer edge', 'the neck, by the shore path', "the light's head"];
if (!C.LUT) { const lut = (n) => PNG.read(path.join(D, 'Art/Terrain/CliffPx', n)); C.LUT = { red: lut('CliffPx_palette.png'), tan: lut('CliffPx_palette_board_bedded.png') }; C.LUT.soil = C.LUT.red; }

const pieces = []; const add = (group, p, kind) => pieces.push({ group, kind, form: p.form, skin: p.skin, variant: p.variant, mirror: !!p.mirror, x: p.x, y: p.y, top: p.top, ground: !!p.ground });
for (const [k, s] of Object.entries(LIST.stretches)) for (const p of s.pieces) add(k, p, p.join ? 'join' : /^Steps|^Rise|^Slip/.test(p.form) ? 'steps' : /^Brook/.test(p.form) ? 'brook' : 'bank');
for (const p of LIST.rises) add(p.at, p, 'steps');
/* a corner and its own mirror picture on nearly the same spot make a doorway with two equal posts: a tall one becomes one whole bank, a low one beside the path's steps is earth like the steps */
for (let i = pieces.length - 1; i > 0; i--) { const p = pieces[i], q = pieces.slice(0, i).find(o => o.group === p.group && o.kind === 'bank' && p.kind === 'bank' && o.form === p.form && o.variant === p.variant && o.mirror !== p.mirror && Math.abs(o.x - p.x) < .6 && Math.abs(o.y - p.y) < .2); if (q && q.form === 'Bank2') p.skin = q.skin = 'soil'; else if (q && C.BANKS.FORMS[q.form].px >= 190) { q.x = RD((q.x + p.x) * 16) / 32; q.variant = i % 2 ? 'A' : 'B'; pieces.splice(i, 1); } }
/* the drawn head's last bank comes nearer to its wall and has one more beside it: the wall ends where its face would lean flatter than the rock is drawn */
{ const p = pieces.find(o => o.group === "the light's head, neck" && o.form === 'Bank95' && Math.abs(o.x - 182.75) < .02); p.x += .4375; pieces.push({ ...p, variant: 'C', mirror: false, x: p.x + 1.4375, y: p.y + .5, top: p.top }); }
/* the red headland at the west point is no block set on the grass: on its low side the rock comes down in two steps to the stones, on its high side the edge comes toward us in three */
{ const w = (form, variant, x, y, top, mirror) => pieces.push({ group: 'west point', kind: 'bank', form, skin: 'red', variant, mirror: !!mirror, x, y, top, ground: false });
  w('Bank65', 'A', -50.75, -24.1875, 5.6); w('Bank4', 'C', -52.1875, -23.71875, 4.1); w('Bank2', 'B', -53.40625, -23.28125, 2.9); w('Bank8', 'D', -45.1875, -27.3125, 6, true); }
/* the long bank is one face now: its corner pieces, with a dark cheek, would stand in it like posts */
pieces.forEach((p, i) => { if (p.group === 'main beach' && p.kind === 'bank' && p.skin === 'soil' && p.x > 18.2 && p.x < 57.5 && p.variant > 'B') p.variant = 'AB'[i % 2]; });
/* the dark gully where the two walls' rock changes is cut into the walls themselves (their mix's gully and teeth): a piece in front of it is not drawn */
LIST.stands.slice(1).forEach(p => add("the light's head", p, 'stand'));

/* A slanting bank is one face, not a row of boxes: where a stretch's edge steps up or down, the step is spread over the metres beside it in small
   uneven blocks, and every piece moves its own columns by it, so neighbours agree. Flat runs, path steps and brook ledges stay as they are drawn. */
const BEND = {};
/* the long bank behind the main beach goes in and out in shallow bends, top and foot together */
const WAVE = [[18.2, 0], [20.4, .5], [23.6, -.15], [26.8, .35], [30.2, -.5], [33.8, .3], [37.6, -.35], [41.6, .4], [45.2, -.25], [49, 0]];
const wave = (x) => { if (x <= WAVE[0][0] || x >= WAVE[WAVE.length - 1][0]) return 0; let i = 1; while (WAVE[i][0] < x) i++; const [a, b] = [WAVE[i - 1], WAVE[i]], u = (x - a[0]) / (b[0] - a[0]); return a[1] + (b[1] - a[1]) * u * u * (3 - 2 * u); };
/* and at one place it has let go: the edge has come down in steps and lies as earth and a raft of turf at the foot. u: how far into it a column is, 0 outside, 1 in the middle, in uneven blocks */
const SLUMP = { group: 'main beach', x: 22.7, half: 1.9, drop: 24, heap: 13 };
const slumpAt = (p, px) => { if (p.run || p.kind !== 'bank' || p.skin !== 'soil' || p.group !== SLUMP.group) return 0; const h = globalThis.PxLang.hash2, q = FL((px + 3) / 8), v = ((q * 8 + 1) / 32 - SLUMP.x) / SLUMP.half + (h(q, 9, 4421) - .5) * .16; return Math.abs(v) >= 1 ? 0 : Math.min(1, Math.pow(1 - v * v, .8) * (.88 + .24 * h(q, 10, 4423))); };
const HALF_W = 62;
const dipOf = (p, px) => p.run ? Math.max(0, HIGH(p) - runAt(p, 'T', px) + runAt(p, 'F', px)) : RD(slumpAt(p, px) * SLUMP.drop);
/* rock beside the brook and at the west point stands in blocks a little before and behind each other, so neither its edge nor the foam at its foot is ruled */
const BROKEN = ['brook mouth, west side', 'brook mouth, lower fall', 'brook mouth, east side', 'west point'];
const wander = (p, px) => { if (!BROKEN.includes(p.group)) return 0; const h = globalThis.PxLang.hash2; let q = FL(px / 48), a = q * 48 + FL(h(q, 1, 4441) * 26); if (px < a) { q--; a = q * 48 + FL(h(q, 1, 4441) * 26); } const m = a + 14 + FL(h(q, 2, 4441) * 14), c = px < m ? (a + m) / 2 : m + 11, k = px < m ? 3 : 4; return RD(9 * Math.sin(c / 37 + 1.3) + (h(q, k, 4441) - .5) * 13); };
for (const [k, s] of Object.entries(LIST.stretches)) {
  if (s.brow.length < 2) continue;
  const flats = []; for (let i = 1; i < s.brow.length; i++) { const a = s.brow[i - 1], b = s.brow[i]; if (b[0] - a[0] < .02) continue; const l = flats[flats.length - 1]; if (l && Math.abs(l.y - a[1]) < .02) l.z = b[0]; else flats.push({ a: a[0], z: b[0], y: a[1] }); }
  for (const [x, y] of s.wallStops) { const l = flats[flats.length - 1], f = flats[0]; if (Math.abs(x - l.z) < 2) { l.z = Math.max(l.a + .1, x - .1); flats.push({ a: l.z, z: l.z + 9, y, wall: 1 }); } else if (Math.abs(x - f.a) < 2) { f.a = Math.min(f.z - .1, x + .1); flats.unshift({ a: f.a - 9, z: f.a, y, wall: 1 }); } }
  const ways = pieces.filter(p => p.group === k && p.ground).map(p => [p.x - 1.25, p.x + 1.25]), pts = [];
  flats.forEach((f, i) => { const g = flats[i + 1]; if (!i) pts.push([f.a, f.y]); if (!g) { pts.push([f.z, f.y]); return; }
    const d = Math.abs(g.y - f.y), want = Math.max(.5, d * .8), x = (f.z + g.a) / 2, room = (q) => q.wall ? 0 : (q.z - q.a) * .48; let l = Math.min(want, room(f)), r = Math.min(want, room(g)); if (g.wall) l = Math.min(want * 2, room(f) * 1.6); if (f.wall) r = Math.min(want * 2, room(g) * 1.6);
    for (const [a, z] of ways) { if (z <= x && x - l < z) l = x - z; if (a >= x && x + r > a) r = a - x; if (a < x && z > x) l = r = 0; }
    pts.push([x - Math.max(0, l), f.y], [x + Math.max(.001, r), g.y]); });
  const line = (x) => { let i = 1; while (i < pts.length - 1 && pts[i][0] < x) i++; const [a, b] = [pts[i - 1], pts[i]]; return a[1] + (b[1] - a[1]) * Math.min(1, Math.max(0, (x - a[0]) / (b[0] - a[0] || 1))); };
  const at0 = k === 'main beach' ? (x) => line(x) + wave(x) : line;
  /* the line in whole pixels and in blocks: a new block when the edge has moved four pixels or more, each eight to twenty wide */
  const hash = globalThis.PxLang.hash2, x0 = FL(pts[0][0] * 32), x1 = Math.ceil(pts[pts.length - 1][0] * 32), out = new Int32Array(x1 - x0 + 1); let x = x0, y = RD(at0(x0 / 32) * 32), q = 0;
  while (x <= x1) { const w = 8 + FL(hash(q++, 7, 4409) * 13), at = RD(at0((x + w / 2) / 32) * 32); if (Math.abs(at - y) >= 4 || Math.abs(at0((x + w) / 32) * 32 - at) < .5) y = at; for (let i = 0; i < w && x <= x1; i++) out[x++ - x0] = y; }
  /* a bank that ends at a step or a ledge keeps its own level to its end: it never takes the level of the far side */
  BEND[k] = (px, p) => { if (ways.some(([a, z]) => Math.abs(p.x - (a + z) / 2) < 2.2)) return topOf(p); return out[Math.min(out.length - 1, Math.max(0, px - x0))]; };
}
/* soil slumps along its edge; rock keeps its square steps, and only climbs or drops in three or four broken steps over the last metre and a quarter to meet a wall */
const topOf = (p) => RD(p.y * 32) + C.BANKS.FORMS[p.form].px;
const shiftOf = (p, px) => {
  if (p.run) return runAt(p, 'F', px) - RD(p.y * 32);
  if (p.kind !== 'bank' || !BEND[p.group]) return 0; if (p.skin === 'soil') return BEND[p.group](px, p) - topOf(p);
  const by = wander(p, px), st = LIST.stretches[p.group].wallStops.find(s => Math.abs(s[0] - p.x) < 2); if (!st) return by; const d = RD(st[1] * 32) - topOf(p); if (Math.abs(d) > 40) return by;
  const u = 1 - Math.abs(st[0] * 32 - px) / 40, k = u <= 0 ? 0 : u < .22 ? .2 : u < .5 ? .45 : u < .72 ? .75 : 1; const f = Math.sign(st[0] - p.x) * (px - st[0] * 32) > 0 ? 1 : k; return RD(d * f + by * (1 - f));
};
/* the open end of a soil bank comes down in steps to a foot of earth and its few stones; the bottom stays where it is */
const OPEN = Object.fromEntries(Object.entries(LIST.stretches).filter(([k, s]) => BEND[k] && !s.wallStops.length && !HEAD.includes(k)).map(([k]) => { const l = pieces.filter(p => p.group === k && p.kind === 'bank'); return [k, l.length && l.every(p => p.skin === 'soil') ? [Math.min(...l.map(p => p.x)), Math.max(...l.map(p => p.x))] : null]; }));
const LOW = [[14, .22], [30, .38], [44, .55], [64, .72], [80, .88]];
const wallSide = (p) => { if (p.kind !== 'bank') return 0; const s = p.run && WALL_ENDS[p.group] ? { wallStops: WALL_ENDS[p.group] } : LIST.stretches[p.group]; if (!s) return 0; for (const [x] of s.wallStops) if (Math.abs(x - p.x) < 2) return x > p.x ? 1 : -1; return 0; };

/* a rock corner with nothing beside it (or only a piece that stands further back): the run goes on round it, out of sight. Its shoulder comes down in steps, its side leans out
   to the foot in rows of broken stone and turns to the side light, and what fell off it lies at the foot. Otherwise it is a slab cut with a rule */
const halfOf = (p) => { const s = T_HALF[p.form + p.skin + p.variant + p.mirror]; if (s) return s; const b = C.bank(p.form, { skin: p.skin, variant: 'ABCD'.indexOf(p.variant), mirror: p.mirror, tide: 'dry' }), y = C.BANKS.TOP + 30; let a = b.w, z = -1; for (let x = 0; x < b.w; x++) if (b.index[(y * b.w + x) * 4 + 3]) { a = Math.min(a, x); z = x; } return T_HALF[p.form + p.skin + p.variant + p.mirror] = [(b.pivot[0] - a) / 32, (z + 1 - b.pivot[0]) / 32]; }, T_HALF = {};
const rocky = (p) => p.kind === 'bank' && p.skin !== 'soil' && C.BANKS.FORMS[p.form].px > 100;
const openSides = (p) => { if (p.open) return p.open; p.open = [false, false]; if (!rocky(p)) return p.open; const [l, r] = halfOf(p); [p.x - l, p.x + r].forEach((e, i) => { const at = e + (i ? .15 : -.15); p.open[i] = !pieces.some(q => { if (q === p || q.group !== p.group || q.kind !== 'bank' && q.kind !== 'brook') return false; if (q.kind === 'brook') return Math.abs(q.x - at) < 1; const [a, z] = halfOf(q); return q.x - a < at && q.x + z > at && q.y <= p.y + .3; }) && !LIST.stretches[p.group].wallStops.some(([x]) => Math.abs(x - e) < 1.5 && (i ? 1 : -1) * (x - p.x) > 0); }); return p.open; };
const SHOULDER = [[6, 22], [13, 14], [22, 7]];
/* a side where the next piece stands well forward of this one: the land between them comes toward us, so its own grass edge runs down the screen over this face. How many rows down, or 0 */
const landSides = (p) => { if (p.land) return p.land; p.land = [0, 0]; if (p.kind !== 'bank' || p.ground) return p.land; const half = halfOf(p); [0, 1].forEach(i => { const at = p.x + (i ? half[1] + .15 : -half[0] - .15); let down = 0; for (const q of pieces) { if (q === p || q.group !== p.group || q.kind !== 'bank') continue; const [a, z] = halfOf(q); if (q.x - a < at && q.x + z > at) { if (q.y > p.y - 1) { down = 0; break; } down = Math.max(down, RD(topOf(p) - topOf(q)) + 8); } } p.land[i] = Math.min(down, C.BANKS.FORMS[p.form].px); }); return p.land; };
/* the lower fall's bank beside its steps is lower than the highest tide: at high water only its tufts stood out of the sea */
for (let i = pieces.length; i--;) { const p = pieces[i]; if (p.group === 'brook mouth, lower fall' && p.kind === 'bank' && p.form === 'Bank2' && p.skin === 'soil') pieces.splice(i, 1); }
/* the beach's last tan block stands narrow in front of the wall: a face without a dark slot down its middle */
for (const p of pieces) if (p.group === 'main beach' && p.form === 'Bank65' && p.x === 64.5) p.variant = 'A';
for (const p of pieces.filter(p => !p.run && rocky(p))) openSides(p).forEach((o, i) => { if (!o || C.BANKS.FORMS[p.form].px < 190) return; const e = p.x + (i ? 1 : -1) * halfOf(p)[i]; if (pieces.some(q => q.kind === 'join' && Math.abs(q.x - e) < 2.4 && Math.abs(q.y - p.y) < 1.5)) return; pieces.push({ group: p.group, kind: 'join', form: 'Rockfall4', skin: p.skin, variant: i ? 'A' : 'B', mirror: !!i, x: RD((e + (i ? -.25 : .25)) * 32) / 32, y: RD((p.y - .22) * 32) / 32, top: undefined, ground: false }); });

/* RUNS. A row of cards cut square, each a step before or behind the last, is what made the low banks and points look boxed: straight feet, upright ends and right angles, and the tide
   drew each of them a second time. A run is one bank instead: its foot and its edge are two bending lines, its height falls away to nothing at an open end, and its water line follows its foot.
   The lines come from the places the pieces had, smoothed, with shallow bends of their own; what stays put is where a run meets a wall, a path's steps or a brook's ledge ("hold").
   wall: where a run meets a wall, that wall's own water line at mean level and its brow there, so rock and water go on without a step.
   rise: the edge's own line at a closed end, where the land behind it climbs back to the wall's brow.
   from, to: which pieces it takes in. lead: how far an open end runs on past them, and where its foot goes. */
const RUNS = [
  { group: 'main beach', from: -6, to: 10.3, hold: [1, 1], wall: [[-59.6, -54], 0], bend: [.42, .14] },
  { group: 'main beach', from: 49, to: 70, hold: [1, 1], after: 47.34375, wall: [0, [-75.7, -69.95]], bend: [.3, .16], over: 3 },
  { group: 'west point', from: -60, to: -42, hold: [0, 1], wall: [0, [-33, -26.7]], end: -40.2, clear: 4.2, bend: [.3, .16], lead: [[-51.7, -20.5]], knots: [[-49.6, -23.9, 5.4, 1], [-50.4, -22.8, 4.3, 1], [-51, -21.7, 3.3, 1]] },          /* it ends where the land behind it goes under at high water */
  { group: 'the marsh, north side', from: -56, to: -43, hold: [0, 1], past: [0, .75], bend: [.4, .16], lead: [[-57.2, -11.9]] },
  { group: 'the marsh, north side', from: -40.6, to: -38, hold: [1, 0], past: [.8, 0], bend: [.2, .1], lead: [[-35.6, -10.9]] },
  /* the cliff west of Gap Brook runs out into the beach: rock, then a worn bank of earth and turf, then nothing */
  { group: 'brook mouth', from: 0, to: 0, hold: [1, 0], wall: [[-56.4, -50.3], 0], earth: [156.6, 999], bend: [.3, .12], lead: [[161.9, -51.7]], knots: [[154.2, -56, -50.2], [155.8, -54.9, -50.5], [157.6, -54.4, -51], [159.6, -53.6, -51.4]] },
  /* and the wall north of it comes down to one slanting point of rock and earth */
  { group: 'brook mouth', from: 0, to: 0, hold: [0, 1], wall: [0, [-45.3, -39.4]], earth: [-999, 165.6], bend: [.24, .12], lead: [[163.7, -44.4]], knots: [[164.7, -47.6, -43.6], [165.9, -47.8, -42.7], [167.4, -47, -41.2]], end: 168.8 },
  { group: "the light's head, neck", from: 168, to: 186, hold: [0, 1], bend: [.36, .16], lead: [[166, 40.3]], rise: [[182.6, 39.2], [183.6, 40], [184.6, 40.9], [185.6, 41.45]] },          /* its edge climbs to the brow of the wall beside it: a bank that stopped two metres short of it left the grass cut off in an upright line */
];
/* where the walls stop, on their brows, and these runs go on. The west point's wall leans out to the left, so it stops early */
const WALL_ENDS = { 'brook mouth': [[153.68, -50.17], [168.31, -40.14]], 'west point': [[-40.1, -27.8]] };
const smooth = (u) => { u = Math.min(1, Math.max(0, u)); return u * u * (3 - 2 * u); };
RUNS.forEach((R, n) => {
  const hash = globalThis.PxLang.hash2, mine = pieces.filter(p => p.group === R.group && (p.kind === 'bank' || p.kind === 'join' && p.form === 'Rockfall4' && 0) && p.x >= R.from && p.x <= R.to).sort((a, b) => a.x - b.x), K = [];
  for (const p of mine) { if (R.knots && R.knots.some(k => Math.abs(k[0] - p.x) < .01 || p.x <= Math.max(...R.knots.map(q => q[0])))) continue; K.push([p.x, p.y, p.top, p.y + C.BANKS.FORMS[p.form].px / 32, 1]); }
  /* a knot: x, its water line at mean level, its brow. The foot stands where the ground carries that line */
  const knot = (x, line, brow) => { let y = brow - .3; while (y - PL.height(x, y) * PXM / 32 > line && y > brow - 13) y -= .05; return [x, y, PL.height(x, y) + (brow - y) * 32 / PXM, brow, 1]; };
  for (const k of R.knots || []) K.push(k.length === 4 ? [k[0], k[1], k[2], k[1] + (k[2] - PL.height(k[0], k[1])) * PXM / 32, 1] : knot(...k));
  K.sort((a, b) => a[0] - b[0]); for (let i = K.length - 1; i > 0; i--) if (K[i][0] - K[i - 1][0] < 1) { K[i - 1] = K[i - 1].map((v, q) => (v + K[i][q]) / 2); K.splice(i, 1); }
  const stops = (LIST.stretches[R.group] || { wallStops: [] }).wallStops, a0 = K[0], z0 = K[K.length - 1];
  const low = (at) => { const e = PL.height(at[0], at[1]); return [at[0], at[1], e, at[1], 1]; };
  if (!R.hold[0]) K.unshift(low(R.lead[0])); else if (R.wall && R.wall[0]) { const x = a0[0] - 1.2; while (K[1] && K[0][0] < x + 2.4 && !R.knots) K.shift(); K.unshift(knot(x, ...R.wall[0])); } else { const s = stops.find(s => Math.abs(s[0] - a0[0]) < 2); if (R.after) { const q = pieces.find(p => p.group === R.group && Math.abs(p.x - R.after) < .05), c = RD((q.x + .7) * 32); K.unshift([q.x + .7, q.y + shiftOf(q, c) / 32, q.top, (topOf(q) + shiftOf(q, c)) / 32, 1]); } else K.unshift([a0[0] - (R.past ? R.past[0] : 1.2), a0[1], a0[2], s ? s[1] : a0[3], 1]); }
  if (!R.hold[1]) K.push(low(R.lead[R.lead.length - 1])); else if (R.wall && R.wall[1]) { const x = R.end || z0[0] + 1.2; while (K[1] && K[K.length - 1][0] > x - (R.clear || 2.4) && (!R.knots || R.clear)) K.pop(); K.push(knot(x, ...R.wall[1])); } else { const s = stops.find(s => Math.abs(s[0] - z0[0]) < 2.6); K.push([z0[0] + (R.past ? R.past[1] : 1.2), z0[1], z0[2], s ? s[1] : z0[3], 1]); }
  const raw = (x, q) => { if (x <= K[0][0]) return K[0][q]; for (let i = 1; i < K.length; i++) if (x <= K[i][0]) { const u = (x - K[i - 1][0]) / (K[i][0] - K[i - 1][0]); return K[i - 1][q] + (K[i][q] - K[i - 1][q]) * u; } return K[K.length - 1][q]; };
  const a = K[0][0], z = K[K.length - 1][0], soft = (x, q) => { const w = Math.min(1.5, Math.max(.05, Math.min(x - a, z - x) * .8)); let s = 0; for (let i = -6; i <= 6; i++) s += raw(x + w * i / 6, q); return s / 13; };
  const wave = (x, t) => { const e = Math.min(smooth((x - a) / 1.4), smooth((z - x) / 1.4)); return e * (R.bend[0] * Math.sin(x / 1.19 + n * 2.1 + t * .5) + R.bend[1] * Math.sin(x / .47 + n + t)); };
  const edgeAt = (x) => { const r = R.rise; if (!r || x <= r[0][0]) return soft(x, 3); let i = 1; while (i < r.length - 1 && x > r[i][0]) i++; const u = Math.min(1, (x - r[i - 1][0]) / (r[i][0] - r[i - 1][0])), y = r[i - 1][1] + (r[i][1] - r[i - 1][1]) * u, k = smooth((x - r[0][0]) / .8); return soft(x, 3) * (1 - k) + y * k; };
  const ground = (x, y) => [-.6, -.3, 0, .3, .6].reduce((s, d) => s + PL.height(x + d, y - .2) / 5, 0);
  const X0 = FL(a * 32), X1 = Math.ceil(z * 32), out = { X0, X1, F: new Int32Array(X1 - X0 + 1), T: new Int32Array(X1 - X0 + 1), E: new Float64Array(X1 - X0 + 1) }, rock = (x) => { if (R.earth) return x > R.earth[0] && x < R.earth[1] ? 'soil' : 'red'; const p = mine.reduce((b, q) => Math.abs(q.x - x) < Math.abs(b.x - x) ? q : b); return p.skin; };
  for (let px = X0, q = 0; px <= X1; q++) { const x = px / 32, foot = (v) => soft(v, 1) + wave(v, 0), sl = Math.max(Math.abs(foot(x + .3) - foot(x - .3)), Math.abs(edgeAt(x + .3) - edgeAt(x - .3))) / .6, hard = rock(x) !== 'soil', wide = Math.max(5, Math.min(hard ? 24 : 12, FL((hard ? 7 : 4) / Math.max(.05, sl)))), line = (v) => foot(v) * 32 - ground(v, foot(v)) * PXM, w = (() => { let w = 4 + FL(hash(q, 21 + n, 4457) * (wide - 3)); while (w > 3 && Math.max(Math.abs(foot(x + w / 32) - foot(x)) * 32, Math.abs(line(x + w / 32) - line(x))) > 9) w--; return w; })(), m = Math.min(z, x + w / 64), at = (hold) => hold;
    const e = Math.min(smooth((x - a) / 1.2), smooth((z - x) / 1.2)), jig = hard ? RD((hash(q, 22 + n, 4457) - .5) * 9 * e) : RD((hash(q, 23 + n, 4457) - .5) * 5 * e), F = RD(foot(m) * 32) + jig, top = RD((edgeAt(m) + .55 * wave(m, .6)) * 32) + RD((hash(q, 24 + n, 4457) - .5) * 5 * e), h = Math.max(0, top - F), E = ground(m, F / 32) - .12;
    for (let i = 0; i < w && px <= X1; i++, px++) { out.F[px - X0] = F; out.T[px - X0] = F + h; out.E[px - X0] = E; } }
  for (let i = pieces.length; i--;) if (mine.includes(pieces[i])) pieces.splice(i, 1);
  const forms = ['Bank2', 'Bank3', 'Bank4', 'Bank5', 'Bank65', 'Bank8', 'Bank95'], at = (f, px) => out[f][Math.min(X1 - X0, Math.max(0, px - X0))], count = Math.max(1, Math.ceil((z - a - 2.6) / 2.5));
  for (let i = 0; i <= count; i++) { const x = RD((a + 1.3 + (z - a - 2.6) * i / count) * 32) / 32, c = RD(x * 32); let high = 0; for (let q = -HALF_W; q <= HALF_W; q++) high = Math.max(high, at('T', c + q) - at('F', c + q)); let skin = rock(x), form = forms.find(f => C.BANKS.FORMS[f].px >= high) || 'Bank95'; if (skin === 'soil' && !C.BANKS.FORMS[form].skins.includes('soil')) form = 'Bank65';
    pieces.push({ group: R.group, kind: 'bank', form, skin, seam: 0, variant: 'AB'[(i + n) % 2], mirror: hash(i, 25 + n, 4457) > .5, x, y: at('F', c) / 32, tall: Math.max(0, high - C.BANKS.FORMS[form].px), top: at('E', c) + Math.max(high, C.BANKS.FORMS[form].px) / PXM, ground: false, run: out, over: R.over || 0, open: [false, false], land: [0, 0] }); }
});
const runAt = (p, f, px) => p.run[f][Math.min(p.run.X1 - p.run.X0, Math.max(0, px - p.run.X0))];
/* where earth meets rock the rock's own courses reach into the earth, some far and some hardly: no upright line */
for (const p of pieces.slice()) if (p.run && p.skin !== 'soil') { const q = pieces.filter(o => o.run === p.run && o.skin === 'soil' && Math.abs(o.x - p.x) < 3.2)[0]; if (!q) continue; p.seam = q.x > p.x ? 1 : -1;
  /* and earth lies behind them, so no gap shows through */
  const x = RD((p.x * .6 + q.x * .4) * 32) / 32; pieces.push(Object.assign({}, q, { x, y: runAt(p, 'F', RD(x * 32)) / 32, top: p.run.E[RD(x * 32) - p.run.X0] + C.BANKS.FORMS[q.form].px / PXM, mirror: !q.mirror, seam: 0, behind: p })); }
/* single stones off the end of a run or a wall, some in the water: form, stone, x, y */
const LOOSE = [
  ['block', 0, 166.3, -47.6], ['block', 1, 167.7, -47.1], ['scree', 2, 165.2, -47.2], ['scree', 0, 169.6, -47.3], ['cobbles', 2, 164.4, -46.5], ['cobbles', 1, 167.1, -48.4],
  ['block', 0, 159.6, -54.6], ['scree', 1, 158.1, -55.3], ['wedge', 1, 156.5, -56.3], ['cobbles', 0, 161.4, -53.9], ['cobbles', 2, 166.4, -53.7], ['cobbles', 1, 163.4, -54.3],
  ['scree', 1, -52.9, -21.7], ['block', 1, -51.6, -21.8], ['cobbles', 1, -51.9, -20.6], ['block', 1, 129.1, -68.7], ['block', 0, 125.6, -70.6], ['scree', 1, 124.7, -71.6], ['scree', 0, 130.1, -68.9], ['wedge', 2, -53.3, -21.3],
];
for (const [form, v, x, y] of LOOSE) pieces.push({ group: x < -30 ? 'west point' : x < 80 ? 'main beach' : x < 140 ? 'the two walls' : 'brook mouth', kind: 'rock', form, skin: 'red', variant: 'ABCD'[v], mirror: false, x: RD(x * 32) / 32, y: RD(y * 32) / 32, top: undefined, ground: false });
/* two heaps nearly on one spot at the west point's bend made one square corner at low water: one of them stays */
{ const i = pieces.findIndex(p => p.group === 'west point' && p.form === 'Rockfall4' && Math.abs(p.x + 45.84) < .1); pieces.splice(i, 1); }
/* what fell off a face lies along its foot, so it leans with it, and no heap or gully stands on one level line */
const footOf = (p, px) => { const R = pieces.find(q => q.run && q.group === p.group && p.x > q.run.X0 / 32 && p.x < q.run.X1 / 32); return R ? runAt(R, 'F', px) : 0; };
for (const p of pieces) if (p.kind === 'join' && !p.set) { const e = pieces.find(q => q.behind && Math.abs(q.x - p.x) < 2.5); if (e) p.x = RD((e.x + (e.behind.x > e.x ? .4 : -.4)) * 32) / 32; /* clear of the corner where the wall begins */ if (Math.abs(p.x + 1.75) < .3) p.x -= .4; const c = footOf(p, RD(p.x * 32)); if (c) p.y = (c - 7) / 32; }
/* and toward its two sides the water stands higher on it, so its outline is round and has no corners */
const lean = (p, w, pivot, ends) => { const hash = globalThis.PxLang.hash2, s = RD(p.x * 7) + 3, out = new Int32Array(w), low = new Int32Array(w), c = RD(p.x * 32), f0 = footOf(p, c); for (let x = 0, q = 0; x < w; q++) { const l = p.kind === 'stand' ? 9 + FL(hash(q, 31, 4463 + s) * 13) : 3 + FL(hash(q, 31, 4463 + s) * 4), px = c + x - pivot, d = RD(Math.max(-22, Math.min(22, (footOf(p, px + (l >> 1)) - f0) * .85)) + (hash(q, 32, 4463 + s) - .5) * (p.kind === 'stand' ? 9 : 1.6)), z = RD((hash(FL(x / 17), 33, 4463 + s) - .5) * 13 + 5 * Math.sin(x / 19 + s)); for (let i = 0; i < l && x < w; i++, x++) { out[x] = p.kind === 'rock' ? 0 : d; const e = Math.min(x - ends[0], ends[1] - x); low[x] = out[x] + z + (p.kind === 'rock' ? 0 : RD(p.kind === 'stand' ? 34 * (1 - smooth(e / 34)) : 22 * (1 - smooth(e / 26)))); } } return [out, low]; };
const HIGH = (p) => C.BANKS.FORMS[p.form].px + (p.tall || 0);
/* a face higher than the tallest drawing: its middle courses go on */
function taller(p, b) { const T = C.BANKS.TOP, H = C.BANKS.FORMS[p.form].px, A = T + 70, B = T + H - 50, h = b.h + p.tall, o = Object.assign({}, b, { h, pivot: [b.pivot[0], b.pivot[1] + p.tall] }); for (const n of MAPNAMES) { o[n] = new Uint8ClampedArray(b.w * h * 4); for (let y = 0; y < h; y++) { const s = y < B ? y : y < B + p.tall ? A + (y - B) % (B - A) : y - p.tall; o[n].set(b[n].subarray(s * b.w * 4, (s + 1) * b.w * 4), y * b.w * 4); } } return o; }

/* one drawing for each different piece, its empty edges cut off */
const cells = new Map(), plain = (p) => [p.form, p.skin, p.variant, p.mirror ? 'm' : ''].join('_'), HALF = 66, key = (p) => { if (p.k) return p.k; const m = []; if (['join', 'stand', 'rock'].includes(p.kind)) return p.k = plain(p) + '_' + p.kind + RD(p.x * 32) + '_' + RD(p.y * 32); if (p.kind === 'bank') for (let i = -HALF; i < HALF; i++) m.push(shiftOf(p, RD(p.x * 32) + i) + 1000 * dipOf(p, RD(p.x * 32) + i)); const s = wallSide(p) + (p.seam || 0) * 10, e = openEnd(p), c = p.kind === 'bank' ? openSides(p).map(Number).join('') + (landSides(p).some(v => v) ? 'l' + landSides(p) : '') : '00'; return p.k = plain(p) + (p.tall ? '_t' + p.tall : '') + (m.some(v => v) || s || e || c !== '00' ? '_' + crypto.createHash('md5').update(m.join() + s + 'e' + e + (c === '00' ? '' : 'c' + c)).digest('hex').slice(0, 8) : ''); };
const openEnd = (p) => { const o = p.kind === 'bank' && !p.run && OPEN[p.group]; return !o ? 0 : p.x === o[0] ? -1 : p.x === o[1] ? 1 : 0; };
const MAPNAMES = ['index', 'normal', 'relight', 'albedo'];
function bent(p, b) {
  const w = b.w, px = b.pivot[0], sh = new Int32Array(w); let up = 0, down = 0; for (let x = 0; x < w; x++) { sh[x] = shiftOf(p, RD(p.x * 32) + x - px); up = Math.max(up, sh[x]); down = Math.max(down, -sh[x]); }
  const e = openEnd(p), H = HIGH(p), T = C.BANKS.TOP;
  if (e) { let end = -1; for (let n = 0; n < w && end < 0; n++) { const x = e > 0 ? w - 1 - n : n, i = ((T + 8) * w + x) * 4 + 3; if (b.index[i]) end = x; }
    const keep = 20, src = Object.fromEntries(MAPNAMES.map(n => [n, b[n]])); b = Object.assign({}, b); for (const n of MAPNAMES) b[n] = new Uint8ClampedArray(src[n]);
    for (let x = 0; x < w; x++) { const u = (end - x) * e, s = LOW.find(v => u < v[0]); if (!s) continue; const cut = RD(H * (1 - s[1]));
      for (let y = 0; y < T + H; y++) { const from = y - cut < T + keep ? y - cut : y, i = (y * w + x) * 4; for (const n of MAPNAMES) for (let c = 0; c < 4; c++) b[n][i + c] = from < 0 ? 0 : src[n][(from * w + x) * 4 + c]; } } }
  if (p.kind === 'bank') openSides(p).forEach((open, k) => { if (!open) return; const s = k ? 1 : -1, hash = globalThis.PxLang.hash2; let end = -1; for (let n = 0; n < w && end < 0; n++) { const x = s > 0 ? w - 1 - n : n; if (b.index[((T + 30) * w + x) * 4 + 3]) end = x; }
    const src = Object.fromEntries(MAPNAMES.map(n => [n, b[n]])), keep = 26; b = Object.assign({}, b); for (const n of MAPNAMES) b[n] = new Uint8ClampedArray(src[n]);
    for (let x = 0; x < w; x++) { const u = (end - x) * s - 10, d = SHOULDER.find(v => u < v[0]); if (!d) continue; for (let y = 0; y < T + H; y++) { const from = y - d[1] < T + keep ? y - d[1] : y, i = (y * w + x) * 4; for (const n of MAPNAMES) for (let c = 0; c < 4; c++) b[n][i + c] = from < 0 ? 0 : src[n][(from * w + x) * 4 + c]; } }
    for (let y = 0, q = 0; y < b.h;) { const l = 6 + FL(hash(q, 5, 941) * 13), jag = FL(hash(q++, 6, 943) * 7); for (let j = 0; j < l && y < b.h; j++, y++) { const f = Math.min(1, Math.max(0, (y - T) / H)), cut = RD(13 * Math.pow(1 - f, 1.2)) + jag, edge = end - s * cut; for (let x = edge + s; x >= 0 && x < w; x += s) { const i = (y * w + x) * 4; for (const n of MAPNAMES) for (let c = 0; c < 4; c++) b[n][i + c] = 0; }
      for (let j2 = 0; j2 < 9 + jag; j2++) { const i = (y * w + edge - s * j2) * 4; if (b.index[i + 3]) b.normal[i] = Math.min(255, Math.max(0, 128 + s * 96)); } } } });
  if (p.kind === 'bank') landSides(p).forEach((rows, k) => { if (!rows) return; const s = k ? 1 : -1, hash = globalThis.PxLang.hash2; let end = -1; for (let n = 0; n < w && end < 0; n++) { const x = s > 0 ? w - 1 - n : n; if (b.index[((T + 30) * w + x) * 4 + 3]) end = x; }
    const src = Object.fromEntries(MAPNAMES.map(n => [n, b[n]])), mid = w >> 1; b = Object.assign({}, b); for (const n of MAPNAMES) b[n] = new Uint8ClampedArray(src[n]);
    for (let y = T, q = 0; y < T + rows;) { const l = 4 + FL(hash(q, 5, 951) * 7), out = FL(hash(q, 6, 953) * 5) + RD(2 * Math.sin(y / 23)), wide = 7 + FL(hash(q++, 7, 957) * 7); for (let j = 0; j < l && y < T + rows; j++, y++) for (let d = -8; d < out + 3 + wide; d++) { const x = end - s * d, i = (y * w + x) * 4; if (x < 0 || x >= w) continue; const deep = d - out - 3; if (deep < 0) { for (const n of MAPNAMES) for (let c = 0; c < 4; c++) b[n][i + c] = 0; continue; }
      const sx = mid - 24 + (y - T) % 48, from = ((T + deep - 2) * w + sx) * 4; if (!src.index[from + 3]) continue; for (const n of MAPNAMES) for (let c = 0; c < 4; c++) b[n][i + c] = src[n][from + c]; } } });
  /* a run's height: the sod keeps its rows and comes down with the edge, the rows under it are left out, the foot keeps its own */
  if (p.run) { const src = Object.fromEntries(MAPNAMES.map(n => [n, b[n]])); b = Object.assign({}, b); for (const n of MAPNAMES) b[n] = new Uint8ClampedArray(src[n]);
    for (let x = 0; x < w; x++) { const dip = dipOf(p, RD(p.x * 32) + x - px), h = H - dip, keep = Math.min(p.skin === 'soil' ? 28 : 44, Math.max(0, h - 7)); for (let y = 0; y < b.h; y++) { const from = h < 9 || h < 14 && y > T + H + 1 ? -1 : y < T + dip + keep ? y - dip : y, i = (y * w + x) * 4; for (const n of MAPNAMES) for (let c = 0; c < 4; c++) b[n][i + c] = from < 0 ? 0 : src[n][(from * w + x) * 4 + c]; } } }
  { const at = (x) => RD(p.x * 32) + x - px, dips = Array.from({ length: w }, (_, x) => slumpAt(p, at(x))); if (dips.some(v => v)) {
    const src = Object.fromEntries(MAPNAMES.map(n => [n, b[n]])), low = T + H - 12, put = (x, y, sx, sy) => { const i = (y * w + x) * 4, j = (sy * w + sx) * 4; for (const n of MAPNAMES) for (let c = 0; c < 4; c++) b[n][i + c] = sy < 0 ? 0 : src[n][j + c]; };
    b = Object.assign({}, b); for (const n of MAPNAMES) b[n] = new Uint8ClampedArray(src[n]);
    for (let x = 0; x < w; x++) { if (!dips[x]) continue; const dip = RD(dips[x] * SLUMP.drop), heap = Math.min(RD(dips[x] * SLUMP.heap), b.h - T - H); for (let y = 0; y < b.h; y++) put(x, y, x, y < T + dip + 20 ? y - dip : y < low ? y : y - heap >= low ? y - heap : low - 18 + (y - low) % 18); }
    /* what came down with its turf on lies on the heap */
    for (const [cx, up2, wide] of [[SLUMP.x - .55, 15, 30], [SLUMP.x + .75, 7, 22]]) for (let d = 0; d < wide; d++) { const x = RD(cx * 32) + d - RD(p.x * 32) + px, sx = (x + 41) % w; if (x < 0 || x >= w) continue; const e = Math.min(d, wide - 1 - d), tip = RD((d / wide - .5) * 6); for (let y = T - 5; y < T + 9 - (e < 3 ? 4 - e : 0); y++) if (src.index[(y * w + sx) * 4 + 3]) { const to = y - T + low - up2 + tip + RD(dips[x] * 8); if (to >= 0 && to < b.h && (y > T - 2 || e > 2)) put(x, to, sx, y); } }
  } }
  const h = b.h + up + down, o = Object.assign({}, b, { w, h, pivot: [px, b.pivot[1] + up], moved: up, sh }); for (const n of MAPNAMES) o[n] = new Uint8ClampedArray(w * h * 4);
  for (let x = 0; x < w; x++) for (let y = 0; y < b.h; y++) { const i = (y * w + x) * 4, j = ((y + up - sh[x]) * w + x) * 4; for (const n of MAPNAMES) for (let c = 0; c < 4; c++) o[n][j + c] = b[n][i + c]; }
  if (p.run) o.sh = sh.map((v, x) => v - RD((runAt(p, 'E', RD(p.x * 32) + x - px) - runAt(p, 'E', RD(p.x * 32))) * PXM));
  const side = (s) => { for (let n = 0; n < w; n++) { const x = s > 0 ? w - 1 - n : n; let c = 0; for (let y = 0; y < h; y++) if (o.index[(y * w + x) * 4 + 3]) c++; if (c > 20) return x; } return 0; };
  /* the side that meets a wall: broken in rows of stone, not cut with a rule. Where the wall would stand before the run with its own upright edge, the run stands before the wall (over) and is broken deeper */
  if (p.seam) { const hash = globalThis.PxLang.hash2, s = p.seam; for (let y = 0, q = 0; y < h;) { const l = 6 + FL(hash(q, 3, 917) * 13), cut = FL(Math.pow(hash(q++, 4, 919), 1.2) * 42); for (let k = 0; k < l && y < h; k++, y++) { let e = -1; for (let n = 0; n < w; n++) { const x = s > 0 ? w - 1 - n : n; if (o.index[(y * w + x) * 4 + 3]) { e = x; break; } } if (e >= 0) for (let n = 0; n < cut - Math.abs(e - side(s)); n++) { const i = (y * w + e - s * n) * 4; if (i < 0) break; for (const m of MAPNAMES) for (let c = 0; c < 4; c++) o[m][i + c] = 0; } } } }
  const s = wallSide(p); if (s) { const hash = globalThis.PxLang.hash2; let y = 0, q = 0; while (y < h) { const l = 5 + FL(hash(q, 3, 911) * 12), cut = FL(p.over ? Math.pow(hash(q++, 4, 913), .8) * 24 : hash(q++, 4, 913) * (p.run ? 13 : 10)); for (let k = 0; k < l && y < h; k++, y++) { let e = -1; for (let n = 0; n < w; n++) { const x = s > 0 ? w - 1 - n : n; if (o.index[(y * w + x) * 4 + 3]) { e = x; break; } } if (e < 0) continue; for (let n = 0; n < cut - (p.run ? Math.abs(e - side(s)) : 0); n++) { const i = (y * w + e - s * n) * 4; for (const m of MAPNAMES) for (let c = 0; c < 4; c++) o[m][i + c] = 0; } } } }
  return o;
}
const FRAMES = 4;
/* the brook goes over its ledges, as wide as it comes to them (1 m): strands of water between wet stone, white where they break on a lit edge, met by the brook's own water above and below. Four pictures, the strands four rows lower in each */
const POUR = ['#3f6673', '#5f8c99', '#8fb8bf', '#d3e4e2'].map(h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)));
function pour(p, b, frame) {
  const { w, h } = b, T = C.BANKS.TOP, H = C.BANKS.FORMS[p.form].px, hash = globalThis.PxLang.hash2, src = b, s = RD(p.x * 7), over = 24, o = Object.assign({}, b); for (const n of [...MAPNAMES, 'relight']) o[n] = new Uint8ClampedArray(b[n]);
  const lit = (x, y) => { const i = (y * w + x) * 4; return src.index[i + 3] && src.index[i + 2] === 255 && src.normal[i + 1] > 158; };
  for (let y = T - over; y < T + H + 5; y++) { const v = (y - T) / H, wob = RD((hash(FL(y / 9), 1, s) - .5) * 5), hw = v < 0 ? 16 : RD(17 - 1.5 * Math.sin(Math.min(1, v) * 3.1) + 5 * Math.max(0, v - .7)), mid = b.pivot[0] + (v < 0 ? 0 : wob);
    for (let x = mid - hw - 9; x <= mid + hw + 9; x++) { if (x < 0 || x >= w) continue; const i = (y * w + x) * 4, e = hw - Math.abs(x - mid) + FL(hash(FL(y / 5), x < mid ? 2 : 3, s) * 4) - 2, there = src.index[i + 3];
      if (e < 0) { if (there && v >= 0 && src.index[i + 2] === 255 && e > -8) { const r = src.index[i], tier = r % 6; o.index[i] = r - Math.min(tier, 1); } continue; }
      const col = FL((x + hash(FL(y / 23), 5, s) * 3) / 2), row = ((y - frame * 4) % 16 + 16) % 16, strand = hash(col, FL((row + FL(hash(col, 6, s) * 16)) % 16 / 5), s + 3), slow = hash(col, 7, s), top = v >= 0 && lit(x, y);
      if (v > .04 && !top && slow < .2 && e > 4 && e < hw - 1 && there) { const r = src.index[i], tier = r % 6; if (src.index[i + 2] === 255) o.index[i] = r - Math.min(tier, 2); continue; }
      const c = POUR[v < 0 ? (strand > .82 ? 2 : strand > .4 ? 1 : 0) : top ? (strand > .45 ? 3 : 2) : v > .96 ? (strand > .35 ? 3 : 2) : Math.abs(y - T) < 3 ? (strand > .3 ? 2 : 1) : strand > .9 ? 3 : strand > .55 ? 2 : strand > .22 ? 1 : 0];
      o.index[i] = 0; o.index[i + 1] = 2; o.index[i + 2] = 128; o.index[i + 3] = 255; o.albedo[i] = c[0]; o.albedo[i + 1] = c[1]; o.albedo[i + 2] = c[2]; o.albedo[i + 3] = 255; o.normal[i] = 128; o.normal[i + 1] = 150; o.normal[i + 2] = 240; o.normal[i + 3] = 255; o.relight[i] = 255; o.relight[i + 1] = 255; o.relight[i + 2] = 0; o.relight[i + 3] = 255; } }
  return o;
}
/* a placed stone in the maps of a bank: its own colours, its own light */
function stoneOf(p, v) { const b = C.rock(p.form, { variant: v, stone: 'sandstone', tide: 'dry' }), n = b.w * b.h, index = new Uint8ClampedArray(n * 4); for (let i = 0; i < n; i++) if (b.albedo[i * 4 + 3]) index.set([0, 2, 128, 255], i * 4); const relight = new Uint8ClampedArray(b.mask); for (let i = 0; i < n; i++) relight[i * 4 + 2] = 0; return { w: b.w, h: b.h, pivot: b.pivot, index, normal: b.normal, relight, albedo: b.albedo }; }
function leant(p, b) { const ends = [b.w, 0]; for (let i = 0; i < b.w * b.h; i++) if (b.index[i * 4 + 3]) { ends[0] = Math.min(ends[0], i % b.w); ends[1] = Math.max(ends[1], i % b.w); } const [up, low] = lean(p, b.w, b.pivot[0], ends), hi = Math.max(0, ...up), lo = Math.max(0, ...up.map(v => -v)), h = b.h + hi + lo, o = Object.assign({}, b, { h, pivot: [b.pivot[0], b.pivot[1] + hi], sh: low }); for (const n of MAPNAMES) { o[n] = new Uint8ClampedArray(b.w * h * 4); for (let x = 0; x < b.w; x++) for (let y = 0; y < b.h; y++) { const i = (y * b.w + x) * 4, j = ((y + hi - up[x]) * b.w + x) * 4; for (let c = 0; c < 4; c++) o[n][j + c] = b[n][i + c]; } } return o; }
const poured = [];
for (const p of pieces) if (!cells.has(key(p))) {
  const v = 'ABCD'.indexOf(p.variant), own = p.kind === 'join' || p.kind === 'stand' || p.kind === 'rock'; let b = p.kind === 'rock' ? stoneOf(p, v) : own ? C.join(p.form, { variant: v, skin: p.skin, mirror: p.mirror, tide: 'dry' }) : C.bank(p.form, { skin: p.skin, variant: v, mirror: p.mirror, tide: 'dry' });
  const moved = key(p) !== plain(p); if (p.tall) b = taller(p, b); if (own) b = leant(p, b); else if (moved) b = bent(p, b);
  /* the grass along the top carries its snow: three to five rows, column by column, from the top of the sod */
  if (b.albedo && b.relight) { b = Object.assign({}, b, { relight: new Uint8ClampedArray(b.relight) }); for (let x = 0; x < b.w; x++) { let y = 0; while (y < b.h && !b.index[(y * b.w + x) * 4 + 3]) y++; const deep = 3 + FL(globalThis.PxLang.hash2(FL(x / 5), 3, 4431) * 3); for (let k = 0; k < deep && y + k < b.h; k++) { const i = ((y + k) * b.w + x) * 4, a = b.albedo; if (b.index[i + 3] && a[i + 1] > a[i] * 1.04 && a[i + 1] > a[i + 2] * 1.04) b.relight[i + 2] = 255; } } }
  let x0 = b.w, y0 = b.h, x1 = -1, y1 = -1; for (let y = 0; y < b.h; y++) for (let x = 0; x < b.w; x++) if (b.index[(y * b.w + x) * 4 + 3]) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  if (p.kind === 'brook') { x0 = 0; x1 = b.w - 1; y0 = C.BANKS.TOP - 30; y1 = Math.min(b.h - 1, y1 + 4); while (![...Array(b.h).keys()].some(y => b.index[(y * b.w + x0) * 4 + 3])) x0++; while (![...Array(b.h).keys()].some(y => b.index[(y * b.w + x1) * 4 + 3])) x1--;
    for (let f = 1; f < FRAMES; f++) cells.set(key(p) + '~' + f, { b: pour(p, b, f), x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1, half: 0, brow: C.BANKS.TOP }); b = pour(p, b, 0); }
  cells.set(key(p), { b, x0, y0, w: x1 - x0 + 1, h: y1 - y0 + 1, half: b.half || (x1 - x0 + 1) / 2, brow: own ? y0 : C.BANKS.TOP + (b.moved || 0) });
}
const items = [...cells.entries()].map(([k, c]) => Object.assign(c, { k })).sort((a, b) => b.h - a.h || b.w - a.w || (a.k < b.k ? -1 : 1)), pages = [];
/* each drawing goes as high up the first page that holds it as what is already there allows */
for (const t of items) for (let p = 0; t.p === undefined; p++) {
  if (!pages[p]) pages[p] = { y: 0, used: new Int32Array(PAGE) }; const used = pages[p].used; let best = null;
  for (let x = 0; x + t.w <= PAGE; x++) { let y = 0; for (let k = x; k < Math.min(PAGE, x + t.w + 2); k++) y = Math.max(y, used[k]); if (y + t.h <= PAGE && (!best || y < best[1])) best = [x, y]; }
  if (best) { t.p = p; [t.x, t.y] = best; used.fill(t.y + t.h + 2, t.x, Math.min(PAGE, t.x + t.w + 2)); pages[p].y = Math.max(pages[p].y, t.y + t.h + 2); }
}
const MAPS = { index: 'index', normal: 'normal', mask: 'relight', colour: 'unlit' };
for (const p of pages) { p.h = Math.min(PAGE, Math.ceil((p.y - 2) / 4) * 4); p.maps = {}; for (const k of Object.keys(MAPS)) p.maps[k] = new Uint8ClampedArray(PAGE * p.h * 4); }
for (const t of items) for (const [k, from] of Object.entries(MAPS)) { const src = from === 'unlit' ? t.b.albedo : t.b[from]; for (let y = 0; y < t.h; y++) pages[t.p].maps[k].set(src.subarray(((t.y0 + y) * t.b.w + t.x0) * 4, ((t.y0 + y) * t.b.w + t.x0 + t.w) * 4), ((t.y + y) * PAGE + t.x) * 4); }

/* the ground nobody stands on: a bank's own face, column by column, open at every step and ledge that lies on the ground */
/* the heaps lie at the new feet */
const m3 = (v) => +v.toFixed(3), wayUp = (x, y) => PL.onStair(x, y);
function bankBlocks(group) {
  const mine = pieces.filter(p => p.group === group && p.kind === 'bank'), ways = pieces.filter(p => p.group === group && p.ground), out = []; let run = null;
  if (!mine.length) return out;
  const span = (p) => { const c = cells.get(key(p)), h = (c.w / 2 - 3) / 32; return [p.x - h, p.x + h, p]; }, S = mine.map(span), W = ways.map(p => { const c = cells.get(key(p)); return [p.x - c.half / 32 + .12, p.x + c.half / 32 - .12]; });
  const a = Math.min(...S.map(s => s[0])), z = Math.max(...S.map(s => s[1])), turns = S.flatMap(s => { const o = []; for (let q = RD(s[0] * 32) + 1; q < s[1] * 32; q++) if (Math.abs(shiftOf(s[2], q) - dipOf(s[2], q) - shiftOf(s[2], q - 1) + dipOf(s[2], q - 1)) > 1) o.push(q / 32); return o; }), cut = [...new Set([...S.flatMap(s => [s[0], s[1]]), ...turns, ...W.flat()])].filter(v => v >= a && v <= z).sort((p, q) => p - q);
  for (let i = 1; i < cut.length; i++) { const l = cut[i - 1], r = cut[i], x = (l + r) / 2; if (r - l < .001) continue; const on = S.filter(s => s[0] <= x && s[1] >= x), way = W.some(w => w[0] < x && w[1] > x) || on.some(s => { const e = openEnd(s[2]); return e && (s[2].x + e * cells.get(key(s[2])).w / 64 - x) * e < 1.4; });
    if (!on.length || way || on.some(s => s[2].run && runAt(s[2], 'T', RD(x * 32)) - runAt(s[2], 'F', RD(x * 32)) < LEAST_DROP * PXM)) { run = null; continue; } const foot = Math.min(...on.map(s => s[2].y + shiftOf(s[2], RD(x * 32)) / 32 + .1)), brow = Math.max(...on.map(s => (topOf(s[2]) + shiftOf(s[2], RD(x * 32)) - dipOf(s[2], RD(x * 32))) / 32 - .1)); if (!run) out.push(run = { group, brow: [], foot: [] }); run.brow.push([m3(l), m3(brow)], [m3(r), m3(brow)]); run.foot.push([m3(l), m3(foot)], [m3(r), m3(foot)]); }
  return out;
}
/* below a lip: from the line to where the slope under it ends, wherever that is a drop of a metre and a half or more */
const HIGH_DROP = 7;
function lipBlocks(e) {
  const out = []; let run = null, s = { up: [0, 1], right: [1, 0], left: [-1, 0] }[e.faces];
  /* a high cliff stays shut right up to the steps cut in it, where the drawn lip already thins out */
  e.line.forEach((p, i) => { let q = e.foot[i]; if (Math.hypot(q[0] - p[0], q[1] - p[1]) < .6 && PL.height(p[0] - s[0] * .4, p[1] - s[1] * .4) - PL.height(p[0] + s[0] * 2.7, p[1] + s[1] * 2.7) > HIGH_DROP) q = [p[0] + s[0] * .6, p[1] + s[1] * .6]; const d = Math.hypot(q[0] - p[0], q[1] - p[1]), drop = PL.height(p[0] - s[0] * .4, p[1] - s[1] * .4) - PL.height(q[0] + s[0] * .3, q[1] + s[1] * .3); let way = false; for (let k = -2; k <= 8; k++) way = way || wayUp(p[0] + (q[0] - p[0]) * k / 6 - s[0] * .2, p[1] + (q[1] - p[1]) * k / 6 - s[1] * .2);
    if (d < .35 || drop < LEAST_DROP || way) { run = null; return; } if (!run) out.push(run = { group: e.at, brow: [], foot: [] }); run.brow.push(p); run.foot.push(q); });
  return out.filter(r => r.brow.length > 1);
}
/* the lips as they are drawn (loose11.js). Blocked runs and painted ground go by the list's own lines */
const DRAWN = require('./loose11.js').loose(LIST.lips, { height: PL.height, hold: [...PL.RISES.filter(p => p.form !== 'Slip4').map(p => [p.x, p.y + .9, 1.5]), ...LIST.lips.filter(e => /^Rock/.test(e.strip)).flatMap(e => [[...e.line[0], .5], [...e.line[e.line.length - 1], .5]])] });
/* THE UPRIGHT CORNERS OF A BROW. Where a wall's edge jumps from one column to the next, or a bank ends before a wall that stands further back, the grass beside it was cut off as if
   with a rule. A strip of turf hangs over each, drawn with the wall. StPetersBrowCornersTests finds the walls' own and prints them in this form */
const CORNERS = [
  /* the bank's own corner east of the south-west cliff, and a wall's end that ran out in brown threads on the grass: seen by eye */
  { x: -4.06, low: -55.5, high: -54.05, faces: 'left', sortY: -64 },
  { x: -14.25, low: -49.4, high: -47.1, faces: 'left', sortY: -60, back: .6 },
  { x: -25.9, low: -42.1, high: -39.3, faces: 'left', sortY: -53.2, back: .8 }, { x: -26.5, low: -42, high: -39.4, faces: 'left', sortY: -53.1, back: .8 }, { x: -27.1, low: -42, high: -39.5, faces: 'left', sortY: -53, back: .8 },
  { x: -33.406, low: -36.219, high: -34.688, faces: 'left', sortY: -46.405 },
  { x: -33.188, low: -36.688, high: -36.344, faces: 'left', sortY: -46.405 },
  { x: -32.688, low: -37.344, high: -36.563, faces: 'left', sortY: -47.255 },
  { x: -30.406, low: -40.031, high: -39.625, faces: 'left', sortY: -48.829 },
  { x: -27.938, low: -39.875, high: -39.281, faces: 'left', sortY: -48.829 },
  { x: -27.688, low: -39.875, high: -39.219, faces: 'left', sortY: -48.829 },
  { x: -27.281, low: -41.906, high: -39.688, faces: 'left', sortY: -48.829 },
  { x: -26.906, low: -42.5, high: -41.906, faces: 'right', sortY: -52.674 },
  { x: -26.813, low: -42.5, high: -41.719, faces: 'left', sortY: -52.674 },
  { x: -25.125, low: -43.563, high: -43.094, faces: 'left', sortY: -53.829 },
  { x: -24.969, low: -43.906, high: -43.094, faces: 'right', sortY: -53.829 },
  { x: -24.938, low: -44, high: -43.094, faces: 'left', sortY: -54.581 },
  { x: -24.563, low: -46.219, high: -44.031, faces: 'left', sortY: -54.581 },
  { x: -22.281, low: -46.563, high: -46.063, faces: 'left', sortY: -54.983 },
  { x: -19.719, low: -46.75, high: -46.25, faces: 'left', sortY: -54.946 },
  { x: -18.094, low: -47.469, high: -46.969, faces: 'left', sortY: -54.946 },
  { x: -15, low: -49.125, high: -47.438, faces: 'left', sortY: -58.218 },
  { x: -14.031, low: -49.938, high: -49.438, faces: 'left', sortY: -59.464 },
  { x: -12.625, low: -52.063, high: -51.406, faces: 'left', sortY: -60.396 },
  { x: -7.563, low: -53.188, high: -52.344, faces: 'left', sortY: -62.988 },
  { x: 95.969, low: -68.781, high: -68.406, faces: 'right', sortY: -76.988 },
  { x: 108, low: -66.875, high: -66.406, faces: 'right', sortY: -75.325 },
  { x: 108.031, low: -66.406, high: -65.656, faces: 'right', sortY: -75.325 },
  { x: 119.219, low: -66.188, high: -65.813, faces: 'right', sortY: -75.02 },
  { x: 119.25, low: -65.813, high: -65.281, faces: 'right', sortY: -75.02 },
  { x: 123.969, low: -62.719, high: -62.219, faces: 'right', sortY: -73.898 },
  { x: 128.25, low: -62, high: -61.188, faces: 'right', sortY: -70.033 },
  { x: 128.625, low: -61.5, high: -61.125, faces: 'right', sortY: -70.033 },
  { x: 138.719, low: -60.281, high: -59.125, faces: 'right', sortY: -67.069 },
  { x: 140.719, low: -59.938, high: -57.531, faces: 'right', sortY: -67.069 },
  { x: 140.969, low: -58.5, high: -56.25, faces: 'right', sortY: -67.069 },
  { x: 146.156, low: -54.313, high: -53.594, faces: 'right', sortY: -63.149 },
  { x: 149.156, low: -52.313, high: -51.563, faces: 'right', sortY: -62.335 },
  { x: 168.813, low: -39.594, high: -39.188, faces: 'right', sortY: -48.924 },
  { x: 169.125, low: -39.125, high: -38.781, faces: 'right', sortY: -48.924 },
  { x: 179.531, low: -28.781, high: -28.406, faces: 'right', sortY: -39.143 },
  { x: 181.094, low: -27.406, high: -26, faces: 'right', sortY: -38.137 },
  { x: 182.844, low: -24.625, high: -24.281, faces: 'right', sortY: -35.437 },
  { x: 183.406, low: -23.875, high: -22.656, faces: 'right', sortY: -34.582 },
  { x: 183.531, low: -22.5, high: -22.094, faces: 'right', sortY: -33.497 },
  { x: 184.406, low: -20.938, high: -20.531, faces: 'right', sortY: -32.617 },
  { x: 184.875, low: -19.781, high: -19.438, faces: 'right', sortY: -30.822 },
  { x: 185.031, low: -19.375, high: -19, faces: 'right', sortY: -30.822 },
  { x: 185.156, low: -19.281, high: -18.813, faces: 'right', sortY: -30.822 },
  { x: 187.125, low: -14.406, high: -13.75, faces: 'right', sortY: -25.17 },
  { x: 187.531, low: -13.313, high: -11.594, faces: 'right', sortY: -23.945 },
  { x: 188.438, low: -10.938, high: -10.313, faces: 'left', sortY: -19.376 },
  { x: 190.906, low: 43.469, high: 44.094, faces: 'right', sortY: 33.851 },
  { x: 194, low: 45.313, high: 45.75, faces: 'right', sortY: 35.326 },
  { x: 194.531, low: 45.969, high: 46.406, faces: 'right', sortY: 35.535 },
  { x: 201.625, low: 47.5, high: 48.063, faces: 'right', sortY: 38.212 },
  { x: 201.656, low: 48.063, high: 48.563, faces: 'right', sortY: 38.212 },
  { x: 203.5, low: 47.719, high: 48.063, faces: 'right', sortY: 38.796 },
  { x: 204.844, low: 48.219, high: 49.156, faces: 'right', sortY: 39.016 },
  { x: 211.313, low: 52.25, high: 52.844, faces: 'right', sortY: 41.877 },
  { x: 216.406, low: 56.625, high: 57.063, faces: 'right', sortY: 46.341 },
  { x: 216.5, low: 56.906, high: 57.281, faces: 'right', sortY: 46.755 },
];
function cornerLip(c, i) { const { aside } = require('./loose11.js'), s = c.faces === 'right' ? 1 : -1, n = Math.max(4, RD((c.high - c.low) / .09)), line = Array.from({ length: n + 1 }, (_, k) => { const y = c.low + (c.high - c.low) * k / n; return { x: m3(c.x + s * (.16 + aside(c.x * 7 + 3, y * 2.6) * .28)), y: m3(y) }; });
  return { id: 'corner_' + String(i).padStart(2, '0'), group: c.group || "the light's head", strip: 'TurfLip_Side', faces: c.faces, thinFrom: m3(Math.min(.7, (c.high - c.low) * .45)), thinTo: m3(Math.min(.7, (c.high - c.low) * .45)), line, keep: [], over: true, sortY: m3(c.sortY - .3), back: c.back || .2 }; }
const blocks = [...[...Object.keys(LIST.stretches), 'brook mouth'].flatMap(bankBlocks), ...LIST.lips.flatMap(lipBlocks)];

/* where a piece's columns were moved up or down: from which column of the box on, and by how many rows up. The wet foot and the foam go with them */
const stepsOf = (c) => { const s = c.b.sh, o = []; if (!s) return o; for (let x = 0; x < c.w; x++) { const v = s[c.x0 + x]; if (!o.length ? v : v !== o[o.length - 1]) { if (!o.length && x) o.push(0, 0); o.push(x, v); } } return o; };
function layout() {
  const texel = (v) => RD(v * 32) / 32;
  return { schema: 'hidden-harbours/shore-banks@1', region: 'StPeters', note: 'Made by docs/art/rigs/coast-11/game11.js. Metres, y up the screen. box: x, y, width, height on the page in pixels from its top left. foot: the foot point in the box. browRow: the row of the grass edge in the box',
    later: HEAD, pages: pages.length, pageSize: pages.map(p => ({ x: PAGE, y: p.h })),
    pieces: mirrored(pieces.map((p, i) => { const c = cells.get(key(p)), row = c.brow - c.y0, rows = c.b.pivot[1] - c.brow, foot = p.kind === 'join' || p.kind === 'stand' || p.kind === 'rock' ? PL.height(p.x, p.y) : p.top - rows / PXM;
      return { id: `${p.form}_${String(i).padStart(3, '0')}`, group: p.group, kind: p.kind, tan: p.skin === 'tan', ground: p.ground, page: c.p, box: [c.x, c.y, c.w, c.h], foot: [c.b.pivot[0] - c.x0, c.b.pivot[1] - c.y0], browRow: row, x: texel(p.x), y: texel(p.y), ahead: p.over && wallSide(p) ? p.over : 0, footElevation: m3(foot), steps: stepsOf(c), frames: p.kind === 'brook' ? [1, 2, 3].flatMap(f => { const g = cells.get(key(p) + '~' + f); return [g.p, g.x, g.y]; }) : [] }; })),
    lips: [...DRAWN.map((e, i) => ({ id: 'lip_' + String(i).padStart(3, '0'), group: e.at, strip: e.strip, faces: e.faces, thinFrom: e.thin[0], thinTo: e.thin[1], line: e.line.map(p => ({ x: p[0], y: p[1] })), keep: e.keep || [] })), ...CORNERS.map(cornerLip)],
    blocks: blocks.map(b => ({ group: b.group, brow: b.brow.map(p => ({ x: p[0], y: p[1] })), foot: b.foot.map(p => ({ x: p[0], y: p[1] })) })),
    wallStops: Object.entries(LIST.stretches).flatMap(([k, s]) => (WALL_ENDS[k] ? [] : s.wallStops).map(p => { const mine = pieces.filter(q => q.group === k && q.kind === 'bank' && Math.abs(q.x - p[0]) < 2); return { group: k, x: m3(p[0] + (mine.length ? Math.sign(mine[0].x - p[0]) * .25 : 0)), y: p[1] }; })).concat(HEAD_ENDS.map(p => ({ group: "the light's head", x: p[0], y: p[1] })), Object.entries(WALL_ENDS).flatMap(([k, l]) => l.map(p => ({ group: k, x: p[0], y: p[1] })))) };
}

/* what the calm water shows: rock that stands in or at the sea. Soil banks and rock with a foot above the highest tide stand on dry ground and are left out, and a run in the sea comes down
   toward its dry end (the shader's _MirrorSpan), or the mirror picture stops at an upright line */
/* the two ends of the light's wall (Wall_146 and Wall_079): full height, no taper, a bank stands on one and the shore's edge on the other */
const HEAD_ENDS = [[217.74, 60.34], [185.32, 41.32]];
const MIRROR_FOOT = 1.2, FAR_OFF = 9999;
function mirrored(pl) {
  const face = (l) => l.kind !== 'stand' && l.kind !== 'rock' && !l.ground, half = (l, s) => s < 0 ? l.x - l.foot[0] / 32 : l.x + (l.box[2] - l.foot[0]) / 32, dry = pl.map((l, i) => pieces[i].kind === 'brook' || l.ground || (l.kind === 'bank' && pieces[i].skin === 'soil') || l.footElevation >= MIRROR_FOOT);
  return pl.map((l, i) => { if (dry[i]) return Object.assign(l, { mirrorFrom: 0, mirrorTo: 0 }); let a = -FAR_OFF, z = FAR_OFF; pl.forEach((q, k) => { if (!dry[k] || q.group !== l.group || !face(q)) return; const lo = half(q, -1), hi = half(q, 1); if (hi < half(l, -1) - .3 || lo > half(l, 1) + .3) return; if (q.x < l.x) a = Math.max(a, hi); else z = Math.min(z, lo); }); return Object.assign(l, { mirrorFrom: m3(a), mirrorTo: m3(Math.max(a, z)) }); });
}

/* the ground weights: two cells a metre, one channel a material, rounded so each cell still adds up to 255 */
function ground(groups, from) {
  const NAMES = PL.NAMES, W = 1520, H = 1040, img = [...'ABCDEF'].map(k => PNG.read(path.join(from, `StPetersSplat${k}.png`))), get = (i, q) => img[q >> 2].d[i * 4 + (q & 3)], set = (i, q, v) => { img[q >> 2].d[i * 4 + (q & 3)] = v; };
  const near = (p, l) => { let d = 1e9; for (let i = 1; i < l.length; i++) { const a = l[i - 1], b = l[i], v = [b[0] - a[0], b[1] - a[1]], u = Math.min(1, Math.max(0, ((p[0] - a[0]) * v[0] + (p[1] - a[1]) * v[1]) / (v[0] * v[0] + v[1] * v[1] || 1))); d = Math.min(d, Math.hypot(p[0] - a[0] - v[0] * u, p[1] - a[1] - v[1] * u)); } return d; };
  let touched = 0; const seen = new Set();
  const lay = (i, to, c) => { let sum = 0; const was = []; for (let q = 0; q < NAMES.length; q++) { was[q] = get(i, q); sum += was[q]; } const now = was.map(v => v * (1 - c)); now[to] += (sum || 255) * c; const whole = now.map(Math.floor); let left = (sum || 255) - whole.reduce((a, b) => a + b, 0); for (const q of now.map((v, k) => [v - whole[k], k]).sort((a, b) => b[0] - a[0]).map(v => v[1])) if (left-- > 0) whole[q]++; else break; whole.forEach((v, q) => set(i, q, v)); if (!seen.has(i)) { seen.add(i); touched++; } };
  const best = (i) => { let k = 0, b = -1; for (let q = 0; q < NAMES.length; q++) if (get(i, q) > b) { b = get(i, q); k = q; } return NAMES[k]; };
  const each = (l, m, f) => { const xs = l.map(p => p[0]), ys = l.map(p => p[1]); for (let r = Math.max(0, FL((260 - Math.max(...ys) - m) * 2)); r < Math.min(H, (260 - Math.min(...ys) + m) * 2 + 1); r++) for (let c = Math.max(0, FL((Math.min(...xs) - m + 380) * 2)); c < Math.min(W, (Math.max(...xs) + m + 380) * 2 + 1); c++) f(r * W + c, (c + .5) / 2 - 380, 260 - (r + .5) / 2); };
  /* first the brows: grass right out to the edge, over sand, dune grass, shingle and broken stone, a third of a metre past it */
  for (const [k, s] of Object.entries(LIST.stretches)) { if (!groups(k) || s.brow.length < 2) continue; each(s.brow, 3, (i, x, y) => { const b = s.brow; let e = null; for (let q = 1; q < b.length; q++) if (x >= b[q - 1][0] && x <= b[q][0] && b[q][0] > b[q - 1][0]) e = b[q][1]; const soil = pieces.filter(p => p.group === k && p.kind === 'bank' && p.skin === 'soil' && Math.abs(p.x - x) < 2).map(p => (topOf(p) + shiftOf(p, RD(x * 32)) - dipOf(p, RD(x * 32))) / 32); if (e !== null && soil.length) e = Math.max(...soil); if (e === null || y < e - .33 - .25 || y > e + 2.2) return; if (!['Sand', 'Marram', 'Shingle', 'Talus', 'Shelf', 'Ledge'].includes(best(i))) return; lay(i, NAMES.indexOf('Grass'), Math.min(1, Math.max(0, (y - (e - .33)) * 2 + .5))); }); }
  for (const [k, S] of Object.entries(PL.REPAINT)) { if (!groups(k)) continue; for (const [n, half, l, only] of S) each(l, half + 1, (i, x, y) => { if (only && best(i) !== only) return; const c = Math.min(1, Math.max(0, (half - near([x, y], l)) * 2 + .5)); if (c > 0) lay(i, NAMES.indexOf(n), c); }); }
  return { img, touched, cells: [...seen].sort((a, b) => a - b) };
}
module.exports = { layout, pages, pieces, blocks, ground, HEAD };
if (require.main === module) {
  if (process.argv.includes('--ground')) { const from = process.argv[process.argv.indexOf('--ground') + 1]; if (!from) throw new Error('--ground needs the folder with the splat pictures as they are without this paint'); const g = ground(() => true, from), was = [...'ABCDEF'].map(k => PNG.read(path.join(from, `StPetersSplat${k}.png`))), rows = [];
    for (const i of g.cells) { const v = []; let same = true; for (let q = 0; q < 24; q++) { const now = g.img[q >> 2].d[i * 4 + (q & 3)]; if (now !== was[q >> 2].d[i * 4 + (q & 3)]) same = false; if (now) v.push(q, now); } if (!same) rows.push([i, v.length / 2, ...v].join(',')); }
    fs.writeFileSync(path.join(D, 'Data/Terrain/StPetersShorePaint.json'), `{"width": 1520, "height": 1040, "cells": ${rows.length}, "values": [\n${rows.join(',\n')}\n]}\n`); console.log('ground cells repainted: ' + rows.length); }
  else { const art = path.join(D, 'Art/Terrain/ShoreBanks'), data = path.join(D, 'Data/Terrain/StPetersRocks'); fs.mkdirSync(art, { recursive: true }); pages.forEach((p, n) => { for (const k of Object.keys(p.maps)) PNG.write(path.join(art, `StPetersBanks_${n}_${k}.png`), { w: PAGE, h: p.h, d: p.maps[k] }); });
    const j = layout(); fs.writeFileSync(path.join(data, 'ShoreBanks.json'), JSON.stringify(j, null, 1).replace(/\{\s+"x": ([-\d.]+),\s+"y": ([-\d.]+)\s+\}/g, '{"x": $1, "y": $2}').replace(/\[\s+([-\d.,\s]+?)\s+\]/g, (_, a) => '[' + a.replace(/\s+/g, ' ') + ']') + '\n'); console.log(`${pieces.length} pieces from ${items.length} drawings on ${pages.length} pages (${pages.map(p => p.h)}), ${j.lips.length} lips, ${j.blocks.length} blocked runs`); }
}
