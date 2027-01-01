'use strict';
/* scene.cjs: a floor at any heading with pieces, goods and people on it, put together the way the game would: every picture is drawn whole,
   back to front by its sort point. Nothing is cut to fit. People: character/rig13 as it is (rig 12's bodies and clips and more). */
const { MARKS23, RATTLE } = require('./marks.cjs'), LINES = Object.assign({}, require('./pieces.cjs').PIECES, require('./lines.cjs').LINES, MARKS23, require('./power.cjs').POWER), D = require('./draw.cjs'), B = require('../bake.cjs'), P = require('./pieces.cjs'), I = require('../../catch-storage-1/lib/img.cjs'), F = require('../../nmc-rooms-1/lib/people.cjs'), RAMP = require('./ramps.cjs');
const SN = require('./snow.cjs'), BJ = {}, BLD = (k) => BJ[k] || (BJ[k] = JSON.parse(require('fs').readFileSync(__dirname + '/../data/building_' + k + '.json', 'utf8')));
/* the finished sheets, as they lie in sprites/: bake first */
let A = null; const art = () => { if (!A) { const J = JSON.parse(require('fs').readFileSync(__dirname + '/../data/pieces.json', 'utf8')).pieces; A = {}; for (const k of Object.keys(J)) { let sheet = null; A[k] = { data: J[k], get sheet() { return sheet || (sheet = I.read(__dirname + '/../sprites/' + k + '.png')); } }; } } return A; };
function pic(key, state, h) { const a = art()[key], c = a.data.cell, j = a.data.rows.indexOf(state); if (j < 0) throw new Error(key + ' has no state ' + state); const im = I.sub(a.sheet, h * c.w, j * c.h, c.w, c.h); im.px = a.data.pivot.x; im.py = a.data.pivot.y; return im; }
/* goods lie on a belt or a table, so they sort in front of the piece under them and of the next square, and behind whoever stands before it */
const LIFT = [0.72, 0.55];
/* the floor's own turn: `face` is the way its near side looks. at(e, n) is a point of the floor in metres from the floor's middle */
function scene(w, h, cx, cy, face, o) { o = o || {}; const im = I.make(w, h, o.bg || '#6f7a4c'), list = [], MACH = [], h0 = face, at = (e, n) => D.turn(e, n, h0), px = (e, n, z) => { const [a, b] = at(e, n); return [Math.round(cx + a * 32), Math.round(cy - (b * D.SE + (z || 0) * D.CE) * 32), b]; };
  let out = 0; const put = (p, e, n, z, bias) => { const q = px(e, n, (z || 0) - (out ? 0.3 : 0)); list.push({ y: -(q[2] - (bias || 0)) + out, i: list.length, im: p, x: q[0], sy: q[1] }); };
  const slab = (im2, y) => { const q = px(0, 0, 0); list.push({ y, i: list.length, im: im2, x: q[0], sy: q[1] }); };
  const api = { im, at, px, own: (f) => (f + face + 4) % 8,
    floor(x0, x1, y0, y1) { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const a = (x + 0.5001 - cx) / 32, b = -(y + 0.5001 - cy) / (32 * D.SE), [e, n] = D.turn(a, b, (12 - h0 + 8 - 4) % 8); if (e < x0 || e > x1 || n < y0 || n > y1) continue;
      const i = Math.floor(e), j = Math.floor(n), u = e - i, v = n - j, s = (i + j) & 1 ? u : v, k = u < 0.036 || v < 0.05 ? 2 : ((s % 0.25) + 0.25) % 0.25 < 0.036 ? 3 : (i + j) & 1 ? 4 : 3.5, c = RAMP.wfFloor[Math.floor(k)], c2 = k === 3.5 ? RAMP.wfFloor[4] : c, f = k === 3.5 ? 0.965 : 1; im.rgba.set([(c2 >> 16 & 255) * f, (c2 >> 8 & 255) * f, (c2 & 255) * f, 255], (y * w + x) * 4); } return api; },
    /* the shelter round the floor's middle. in: roof and near wall lifted */
    shelter(inside, glow) { const s = B.shelter(face), l = s.layers; I.over(im, l.floor, cx - l.floor.px, cy - l.floor.py); slab(l.far, -90); slab(l.front, 90); if (!inside) { slab(l.near, 91); slab(l.roof, 92); } if (glow) api.glow = [l.glow, cx - l.glow.px, cy - l.glow.py]; return api; },
    /* Plant or Works round the floor's middle. o.inside: roof and near walls lifted; o.open: the large doors stand open; o.stage: still being built */
    /* o.snow: how deep it lies, 0 to 1; o.swept: ramp, platform and step are swept */
    building(key, o) { const d = D.DIRS[face], b = (l) => { const m = BLD(key).pictures[d].files[l]; if (!m) return null; const p = I.read(__dirname + '/../' + m.file); p.px = m.pivot.x; p.py = m.pivot.y; const q = o.snow && BLD(key).pictures[d].snow[l === 'floor' && o.swept ? 'floorSwept' : l]; return q ? SN.lay(p, SN.read(__dirname + '/../' + q).m, o.snow) : p; }, lay = (l, y) => { const p = b(l); if (p) slab(p, y); }; if (o.stage) { lay('stage_' + o.stage, -95); return api; } const F = BLD(key).pictures[d].frontSeen, dr = o.open ? 'open' : 'shut', f = b('floor'); I.over(im, f, cx - f.px, cy - f.py); lay('far', -90); if (!F) lay(dr, -89); lay('front', 90); if (!o.inside) { lay('near', 91); if (F) lay(dr, 92); lay('roof', 93); }
      api.glow = (o.inside ? ['glowIn'] : F && o.open ? ['glowOut', 'glowOpen'] : ['glowOut']).map(b).filter(Boolean).map((p) => [p, cx - p.px, cy - p.py]); return api; },
    /* what stands outside before the building: 0.3 m lower, and drawn after it */
    outside(fn) { out = 200; fn(api); out = 0; return api; },
    mark(key, state, e, n, own, z) { const p = pic(key, state, (face + (own || 0)) % 8), q = px(e, n, z || 0); if (z) put(p, e, n, z, 3); else I.over(im, p, q[0] - p.px, q[1] - p.py); return api; },
    /* a piece stands with its show face `own` eighths clockwise from the floor's own near side (0, 2, 4, 6) */
    piece(key, state, e, n, own) { put(pic(key, state, (face + (own || 0)) % 8), e, n, 0); const L = LINES[key], y = list[list.length - 1].y; if (L && L.squares && L.squares[0]) { const q = (own || 0) & 2 ? [L.squares[1], L.squares[0]] : L.squares; MACH.push({ e, n, w: q[0] / 2, d: q[1] / 2, y, own: (own || 0) & 2, in: !!art()['over_' + key] }); if (art()['over_' + key]) { put(pic('over_' + key, state, (face + (own || 0)) % 8), e, n, 0); list[list.length - 1].y = y + 2e-6; } } return api; },
    goods(key, state, e, n, z, own) { put(pic(key, state, (face + (own || 0)) % 8), e, n, z, LIFT[face & 1]); const g = list[list.length - 1]; const hx = (own || 0) & 2 ? 0.22 : 0.30, hy = 0.52 - hx; for (const m of MACH) { const a = Math.abs(e - m.e), b = Math.abs(n - m.n); if (a < m.w + hx - 0.02 && b < m.d + hy - 0.02) g.y = m.in && (m.own ? b < m.d - 0.3 : a < m.w - 0.3) ? m.y + 1e-6 : Math.max(g.y, m.y + 1e-6); } return api; },
    /* wear lies on its machine: call it right after the piece */
    wear(key, state, e, n, own) { put(pic('wear_' + key, state, (face + (own || 0)) % 8), e, n, 0); list[list.length - 1].y += 5e-7; return api; },
    /* a person looking `looks` (N is away from the near side), on the floor's own compass */
    person(who, clip, frame, e, n, looks, held) { const d = (looks + face + 4) % 8, f = F.figure(who, D.DIRS[d], clip, frame), load = Array.isArray(held), g = held && pic(load ? held[0] : held, load ? held[1] : 'held', d), [hf, hz] = load ? held.slice(2) : [0.30, 0.98]; const back = d === 0 || d === 1 || d === 7;
      if (g) { const [x, y] = D.turn(0, -hf, d); const m = { w: 100, h: 110, rgba: I.make(100, 110).rgba, px: 50, py: 95 }, s = () => I.over(m, g, 50 - g.px + Math.round(x * 32), 95 - g.py - Math.round((y * D.SE + hz * D.CE) * 32)); if (back) s(); I.over(m, f, 50 - f.px, 95 - f.py); if (!back) s(); put(m, e, n, 0); } else put(f, e, n, 0); return api; },
    done() { list.sort((a, b) => a.y - b.y || a.i - b.i).forEach((q) => I.over(im, q.im, q.x - q.im.px, q.sy - q.im.py)); return im; } };
  return api; }
/* the whole first line on a floor of 8 x 5 squares: mud goes in on the left, a packed crate comes out on the right. f: the belt's frame */
function line(s, f, de, dn) { const S0 = s; de = de || 0; dn = dn || 0; s = { piece: (k, t, e, n, o) => (S0.piece(k, t, e + de, n + dn, o), s), goods: (k, t, e, n, z, o) => (S0.goods(k, t, e + de, n + dn, z, o), s) }; const g = f / 8 * 0.5, z = P.TOP; f %= 8; const k = 'run' + f;
  s.piece('washTrough', 'muddy', -3, 0.5).piece('beltStraight', k, -1.5, 0.5).piece('beltStraight', k, -0.5, 0.5).piece('beltStraight', k, 0.5, 0.5).piece('packingTable', 'work', 2, 0.5).piece('crateStand', 'fill2', 3.5, 0.5).piece('crank', 'half' + f, -0.5, -0.5); if (!de) s.piece('nailPost', 'hung', -1.5, -1.5);
  s.goods('trayGoods', 'rinsed', -1.65 + g, 0.5, z).goods('trayGoods', 'rinsed', -0.15 + g, 0.5, z); return S0; }
/* the two lines of step 4, all Mark 1, on the shelter's 12 x 5 squares: [piece, its state, e, n, own turn, who works there] */
const FISH = [['scaleMark1', 'run', -4.5, 1, 0], ['beltStraight', 'run', -2.5, 1, 0], ['filletMark1', 'run', -0.5, 0.5, 0], ['beltStraight', 'run', 1.5, 1, 0], ['packMark1', 'run', 4, 0.5, 0], ['crank', 'half', -2.5, 0, 0], ['iceHand', 'full', 2.5, -1.5, 2]];
const CANS = [['fillerMark1', 'run', -4, 0.5, 0], ['beltStraight', 'run', -2.5, 1, 0], ['closerMark1', 'run', -1, 1, 0], ['beltStraight', 'run', 0.5, 1, 0], ['cookerMark1', 'run', 2.5, 0.5, 0], ['beltEnd', 'run', 4.5, 1, 0], ['crank', 'half', 0.5, 0, 0]];
const setUp = (s, L, f) => { for (const [k, st, e, n, o] of L) s.piece(k, st === 'run' ? 'run' + f % (/Mark[23]|motor|generator/.test(k) ? 4 : 8) : st === 'half' ? 'half' + (7 - f % 8) : st, e, n, o); return s; };
const onBelt = (s, list, f) => { for (const [k, e, n] of list) s.goods('fishTray', k, e + f / 16, n, P.TOP); return s; };
/* the same line in Mark 2 and in Mark 3, with a corner and an end */
const MARK = (m) => [['beltStraight', -5.5, 1, 0], ['closer', -4, 1, 0], ['beltStraight', -2.5, 1, 0], ['pack', 0, 0.5, 0], ['beltStraight', 2.5, 1, 0], ['beltRight', 3.5, 1, 0], ['beltStraight', 3.5, 0, 2], ['beltEnd', 3.5, -1, 2]].map(([k, e, n, o]) => [k + 'Mark' + m, 'run', e, n, o]);
/* the Mark 2 line again, turned by a motor; its cable lies along the row before it */
const LEAD = [...[-5.5, -4.5, -3.5, -1.5, -0.5, 0.5, 1.5, 2.5, 3.5].map((e) => ['straight', e, -1, 0]), ['tee', -2.5, -1, 4], ['end', 4.5, -1, 0]];
const TWO = MARK(2), THREE = MARK(3), POWERED = TWO.concat([['motor', 'run', -2.5, 0, 0], ['dialPost', 'need3', 5.5, -1, 0]]);
module.exports = { BLD, LEAD, POWERED, TWO, THREE, RATTLE, FISH, CANS, setUp, onBelt, scene, line, pic, art, I, D, P, F };
