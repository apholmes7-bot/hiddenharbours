'use strict';
/* convert.cjs: the 94 room plans in one form (FORM.md). node convert.cjs [--out folder] [--dry]
   Reads the four kits' plan files, writes plans/<place>_<building>.json and pictures.json. The same input gives the same bytes. Node 18+, built-ins only. */
const fs = require('fs'), path = require('path'), K = require('./lib/kits.cjs'), DL = require('./lib/dialects.cjs');
const r3 = (v) => Math.round(v * 1000) / 1000 + 0, pt = (a) => a.map(r3), dot = (a, p) => a[0] * p[0] + a[1] * p[1];
/* how a house stands: which house direction is right on the screen, and which is down (toward the camera). +y is the front door's side, +x is to your left as you come in */
const SCREEN = { 4: { right: [-1, 0], down: [0, 1] }, 0: { right: [1, 0], down: [0, -1] }, 2: { right: [0, -1], down: [-1, 0] }, 6: { right: [0, 1], down: [1, 0] } };
const rectOf = (q) => pt([Math.min(q.x0, q.x1), Math.min(q.y0, q.y1), Math.max(q.x0, q.x1), Math.max(q.y0, q.y1)]);
const nearEdge = (sc, b) => r3(Math.max(dot(sc.down, [b[0], b[1]]), dot(sc.down, [b[2], b[3]])));
/* which way a person at p looks to face rect b: across the bigger gap */
function toward(sc, p, b) {
  const c = [Math.max(b[0], Math.min(p[0], b[2])) - p[0], Math.max(b[1], Math.min(p[1], b[3])) - p[1]], d = Math.hypot(c[0], c[1]) < 0.02 ? [(b[0] + b[2]) / 2 - p[0], (b[1] + b[3]) / 2 - p[1]] : c, e = dot(sc.right, d), s = dot(sc.down, d);
  return Math.abs(e) > Math.abs(s) ? (e > 0 ? 'east' : 'west') : s > 0 ? 'south' : 'north';
}
/* where a piece's north side and its west end go when its show face turns from south to f: the head of a bed, and of a bunk */
const HEAD = { south: 'north', north: 'south', east: 'west', west: 'east' }, WEST_END = { south: 'west', east: 'south', north: 'east', west: 'north' };

/* the edge about a set of rectangles, as closed polygons */
function around(rects) {
  const uniq = (L) => [...new Set(L)].sort((a, b) => a - b), X = uniq(rects.flatMap((b) => [b[0], b[2]])), Y = uniq(rects.flatMap((b) => [b[1], b[3]]));
  const inn = (i, j) => i >= 0 && j >= 0 && i + 1 < X.length && j + 1 < Y.length && rects.some((b) => X[i] >= b[0] - 1e-6 && X[i + 1] <= b[2] + 1e-6 && Y[j] >= b[1] - 1e-6 && Y[j + 1] <= b[3] + 1e-6);
  const E = new Map(), add = (a, b) => E.set(a.join(), (E.get(a.join()) || []).concat([b]));
  for (let j = 0; j + 1 < Y.length; j++) for (let i = 0; i + 1 < X.length; i++) if (inn(i, j)) {
    if (!inn(i, j - 1)) add([i, j], [i + 1, j]);
    if (!inn(i + 1, j)) add([i + 1, j], [i + 1, j + 1]);
    if (!inn(i, j + 1)) add([i + 1, j + 1], [i, j + 1]);
    if (!inn(i - 1, j)) add([i, j + 1], [i, j]);
  }
  const out = [];
  while (E.size) {
    const s = E.keys().next().value, P = []; let c = s.split(',').map(Number);
    do { P.push(c); const k = c.join(), L = E.get(k), n = L.shift(); if (!L.length) E.delete(k); c = n; } while (c.join() !== s);
    const at = (Q, i) => Q[(i + Q.length) % Q.length], Q = P.filter((p, i) => { const a = at(P, i - 1), b = at(P, i + 1); return (p[0] - a[0]) * (b[1] - p[1]) !== (p[1] - a[1]) * (b[0] - p[0]); });
    out.push(Q.map((p) => [X[p[0]], Y[p[1]]]));
  }
  return out;
}

const outer = (rooms) => around(rooms.flatMap((r) => r.areas).map((a) => pt([a[0] - 0.2, a[1] - 0.2, a[2] + 0.2, a[3] + 0.2])));   // outer walls are 0.2 m thick
const INDEX = new Map(), MISSING = [];
function show(p) { const q = INDEX.get(p.name) || { used: 0 }; Object.assign(q, { file: p.file, frames: p.frames, size: p.size, pivot: p.pivot }, p.inGame ? { inGame: true } : {}); q.used++; INDEX.set(p.name, q); return p.name; }
/* one row. a: what the plan file says; m: what the kit says of the piece */
function row(sc, id, a, m) {
  const o = { id, kit: a.kit, key: a.key }; if (a.name) o.name = a.name; if (a.way) o.way = a.way; if (a.options && Object.keys(a.options).length) o.options = a.options;
  const p = K.picture(a.kit, a.key, a.way, a.options, a.faces, a.picture); o.picture = show(p);
  if (p.frames > 1) { o.frame = K.FRAME[a.faces]; if (a.frame != null && a.frame !== o.frame) throw new Error(id + ': frame ' + a.frame + ' is not ' + a.faces); }
  o.at = pt(a.at); o.z = r3(a.z || 0); o.faces = a.faces; o.high = r3(m.high); o.rect = pt(m.rect); o.blocks = !!m.blocks; o.mount = m.mount; o.layer = m.layer;
  if (m.layer !== 'floor') o.near = r3(m.near != null ? m.near : nearEdge(sc, m.rect));
  if (a.flue) o.flue = a.flue; if (a.goods) o.goods = a.goods; if (a.big) o.big = true;
  return o;
}
/* a piece on another piece is drawn just after it: the tallest thing under its point */
function hosts(rows, all) {
  for (const q of rows) if (q.layer === 'on') {
    const h = all.filter((r) => r !== q && r.mount === 'ground' && r.layer === 'stand' && q.at[0] >= r.rect[0] - 0.05 && q.at[0] <= r.rect[2] + 0.05 && q.at[1] >= r.rect[1] - 0.05 && q.at[1] <= r.rect[3] + 0.05).sort((a, b) => b.high - a.high)[0];
    q.on = h ? h.id : null; if (h) q.near = h.near;
  }
}
const same = (a, b, what) => { if (Math.abs(a[0] - b[0]) > 0.0021 || Math.abs(a[1] - b[1]) > 0.0021) throw new Error(what + ': the plan file has ' + a + ', the kit ' + b); };
const count = (a, b, what) => { if (a.length !== b.length) throw new Error(what + ': ' + a.length + ' rows in the plan file, ' + b.length + ' in the kit'); };
const USE = { seats: 'sit', beds: 'sleep', wash: 'wash', cook: 'cook', toilets: 'toilet', serve: 'serve', stand: 'stand', browse: 'browse' }, bare = (k) => k.replace(/^.*:/, '');
/* the row a place belongs to: the nearest of its kind */
function belongs(rows, key, at, what) {
  const L = rows.filter((r) => r.key === bare(key)), d = (r) => Math.hypot(Math.max(r.rect[0] - at[0], 0, at[0] - r.rect[2]), Math.max(r.rect[1] - at[1], 0, at[1] - r.rect[3])) + Math.hypot(r.at[0] - at[0], r.at[1] - at[1]) * 0.001;
  if (!L.length) throw new Error(what + ': no ' + key); return L.sort((a, b) => d(a) - d(b))[0];
}
function readPlaces(sc, P, rows, map, what) {
  const out = [], lamps = [];
  for (const k in P) for (const q of P[k]) {
    const p = q.at || q.stand, at = map(p);
    if (k === 'lamps') { const N = rows.filter((r) => r.name === q.of), r = N.length ? N.sort((a, b) => Math.hypot(a.at[0] - at[0], a.at[1] - at[1]) - Math.hypot(b.at[0] - at[0], b.at[1] - at[1]))[0] : belongs(rows, q.of, at, what); lamps.push({ id: r.id, name: r.name || null, at: pt(at), z: r3(p[2] || 0), drawn: true }); continue; }
    if (!USE[k]) throw new Error(what + ': a place of kind ' + k);
    const use = USE[k], r = belongs(rows, q.on || 'toilet', at, what), o = { use, on: r.id, at: pt(at) }; if (p[2]) o.z = r3(p[2]);
    o.faces = /sit|sleep|toilet/.test(use) ? r.faces : toward(sc, at, r.rect); if (use === 'sleep') o.pillow = q.pillow || (r.key === 'bunk' ? WEST_END : HEAD)[r.faces];
    if (use === 'toilet' && q.stand) o.stand = pt(map(q.stand)); out.push(o);
  }
  return { places: out, lamps };
}
const ids = (pre, keys) => keys.map((k, i) => pre + k + '.' + i), byName = (rows, names) => [...new Set(names)].flatMap((n) => rows.filter((r) => r.name === n).map((r) => r.id));
/* partitions carry the line they sort at: the strip that is this partition, if the room picture has strips, else the near edge */
function partitions(sc, rects, strips, g) {
  return rects.map((b) => {
    const e = [dot(sc.right, [b[0], b[1]]), dot(sc.right, [b[2], b[3]])].sort((a, c) => a - c), near = nearEdge(sc, b);
    const S = strips.filter((s) => /^part/.test(s.id)).map((s) => { const x0 = dot(sc.right, g) - s.pivot[0] / 32; return { s, d: Math.abs(x0 - e[0]) + Math.abs(x0 + s.cell[2] / 32 - e[1]) + Math.abs(s.near - near) }; }).sort((a, c) => a.d - c.d)[0], hit = S && S.d < 0.45;
    return { rect: b, high: 0.9, near: hit ? S.s.near : near, strip: hit ? S.s.id : null };
  });
}
function doorLine(wall, at, w) { const a = wall === 'north' || wall === 'south' ? [1, 0] : [0, 1]; return [pt([at[0] - a[0] * w / 2, at[1] - a[1] * w / 2]), pt([at[0] + a[0] * w / 2, at[1] + a[1] * w / 2])]; }
function roomIds(rooms) { const seen = {}; for (const r of rooms) { const s = r.name.toLowerCase().normalize('NFD').replace(/[’']/g, '').replace(/[^a-z0-9]+/g, '_').replace(/^the_|^_|_$/g, '') || 'room'; seen[s] = (seen[s] || 0) + 1; r.id = seen[s] > 1 ? s + '_' + seen[s] : s; } return rooms; }
const head = (place, short, q) => Object.assign({ form: 1, id: short + '.' + q.building, place }, q);
const ORDER = ['id', 'rise', 'pictures', 'strips', 'outline', 'rooms', 'partitions', 'doorways', 'doors', 'windows', 'stairs', 'holes', 'fixed', 'rows', 'places', 'lamps', 'lit', 'sets', 'festive'], storeyOf = (o) => Object.fromEntries(ORDER.map((k) => [k, o[k]]));
const stripsOf = (list, near) => list.map((s) => ({ id: s.id, cell: s.rect, pivot: s.pivot, near: r3(near(s.sortsAt)) }));
/* a doorway stands in the wall whose end it cuts: along x or along y */
function ways(list, map, parts) {
  return list.map((d) => {
    const at = pt(map(d.at)), cut = (k) => parts.some((b) => { const o = 1 - k; return b[o + 2] - b[o] < 0.2 && Math.abs((b[o] + b[o + 2]) / 2 - at[o]) < 0.08 && (Math.abs(b[k] - at[k] - d.clear / 2) < 0.02 || Math.abs(b[k + 2] - at[k] + d.clear / 2) < 0.02); }), x = cut(0), y = cut(1);
    return { at, clear: d.clear, along: x !== y ? (x ? 'x' : 'y') : null, kind: d.kind };
  });
}
/* what needs the finished rooms: the room each street door opens into; a doorway whose wall the partitions do not settle joins two rooms, one on either side */
function settle(s) {
  for (const d of s.doors) if (!d.room) { let bd = 9; for (const r of s.rooms) for (const a of r.areas) { const m = Math.hypot(Math.max(a[0] - d.at[0], 0, d.at[0] - a[2]), Math.max(a[1] - d.at[1], 0, d.at[1] - a[3])); if (m < bd) { bd = m; d.room = r.id; } } }
  const roomAt = (p) => s.rooms.findIndex((r) => r.areas.some((a) => p[0] > a[0] && p[0] < a[2] && p[1] > a[1] && p[1] < a[3]));
  for (const d of s.doorways) if (!d.along) { const [x, y] = d.at, over = roomAt([x, y - 0.2]) !== roomAt([x, y + 0.2]), side = roomAt([x - 0.2, y]) !== roomAt([x + 0.2, y]); if (over === side) throw new Error('a doorway in no wall at ' + d.at); d.along = over ? 'x' : 'y'; }
}

// ---- St Peters: house metres ---------------------------------------------------------------------------------------------------------------
function house(f, j) {
  const { P, A } = K.stp(), b = A.byId(j.id), east = b.axes === 'east-door', sc = SCREEN[east ? 6 : 4], M = K.man().stpRooms;
  /* aunt Ginny's door is to the east, and her plan file has +x to the north, your right as you come in. The form has +x to your left in every house, so her x is turned about */
  const map = (p) => east ? [r3(-p[0]), r3(p[1])] : [p[0], p[1]], home = (e, n) => east ? [r3(-n), r3(e)] : [r3(-e), r3(-n)];
  const mrect = (q) => { const a = map([q.x0, q.y0]), c = map([q.x1, q.y1]); return rectOf({ x0: a[0], y0: a[1], x1: c[0], y1: c[1] }); };
  const out = head('st_peters', 'stp', { building: j.id, name: j.name, use: b.shed ? 'work' : b.home === false ? 'public' : 'home', record: null, from: { kit: 'st-peters-rooms-1', plan: 'plan/' + f, dialect: 'house' }, people: j.livesOrWorksHere, special: j.onlyHere, notes: j.note ? [j.note] : [], assumed: j.assumed, outside: null,
    screen: { facing: east ? 6 : 4, right: sc.right, down: sc.down }, size: [j.footprint.width, j.footprint.length], ground: [0, 0], floor: j.floorAboveGround, storeys: [] });
  for (const n of Object.keys(j.storeys)) {
    const s = j.storeys[n], L = P.level(b, n);
    const make = (list, its, pre) => { count(list, its, j.id); const names = ids(pre, list.map((q) => bare(q.key)));
      return list.map((q, i) => { const t = its[i], at = map([q.x, q.y]); same(at, home(t.e, t.n), j.id + ' ' + q.key);
        const kit = q.key.startsWith('appliance:') ? 'appliance-kit' : q.key.startsWith('tavern:') ? 'tavern-flat-and-bar-kit' : 'home-furniture-1', a = home(t.rect[0], t.rect[2]), c = home(t.rect[1], t.rect[3]);
        return row(sc, names[i], { kit, key: bare(q.key), name: q.name, way: q.colourway, faces: q.faces, frame: q.frame, at, z: q.z },
          { high: t.M.h || 0, rect: rectOf({ x0: a[0], y0: a[1], x1: c[0], y1: c[1] }), blocks: !!q.blocks, mount: t.wall ? 'wall' : t.tab ? 'table' : 'ground', layer: t.floor && !/dogBed/.test(t.key) ? 'floor' : t.wall ? 'wall' : t.tab ? 'on' : 'stand', near: t.wall ? (/curtain/.test(t.key) ? -1 : 0) : null }); }); };
    const base = P.items(b, n), rows = make(s.furniture, base, ''); hosts(rows, rows);
    const pl = readPlaces(sc, s.places, rows, map, j.id), pic = M[path.basename(s.picture, '.png')], strips = pic.strips ? stripsOf(pic.strips.pieces, (v) => east ? -v : v) : [], sets = {};
    for (const k of Object.keys(s.sets || {})) { const add = make(s.sets[k].furniture, P.items(b, n, k).slice(base.length), k + ':'); hosts(add, rows.concat(add)); const q = readPlaces(sc, s.sets[k].places, add, map, j.id + ' ' + k); sets[k] = { note: null, takeAway: [], rows: add, places: q.places, lamps: q.lamps }; }
    const fest = make(s.festive, s.festive.length ? P.items({ levels: { [n]: { items: b.festive[n] } } }, n) : [], 'festive:'); hosts(fest, rows.concat(fest));
    const rooms = roomIds(s.rooms.map((r) => ({ id: '', name: r.name, kind: null, floor: r.floor, wall: r.wall, areas: r.areas.map(mrect) }))), parts = s.partitions.map(mrect), w = b.doorW || 1.05, at = pt(map(j.door));
    const st = storeyOf({ id: n, rise: n === 'upper' && j.storeys.ground ? j.storeyRise : 0, pictures: [{ file: K.R + 'st-peters-rooms-1/' + s.picture, size: pic.size, pivot: pic.pivot, pivotZ: 0, strips: pic.strips ? K.R + 'st-peters-rooms-1/' + pic.strips.sheet : null }], strips, outline: outer(rooms), rooms,
      partitions: partitions(sc, parts, strips, [0, 0]), doorways: ways(s.doorways, map, parts), doors: n === 'ground' ? [{ wall: 'south', at, line: doorLine('south', at, w), clear: w, drawn: w, shut: false, main: true, room: null }] : [],
      windows: (L.windows || []).map((q) => ({ wall: east ? 'east' : 'north', at: home(q.e, 0)[east ? 1 : 0], width: q.w || 0.82, sill: q.z0, head: q.z1, drawn: true, chosen: false })), stairs: s.stair ? [{ rect: mrect(s.stair.treads), foot: pt(map(s.stair.foot)), rise: j.storeyRise, to: 'upstairs' }] : [], holes: s.stairwell ? [{ rect: mrect(s.stairwell.hole), arrive: pt(map(s.stairwell.arrive)) }] : [], fixed: [],
      rows, places: pl.places, lamps: pl.lamps, lit: { evening: byName(rows, s.litAtEight), night: [] }, sets, festive: { rows: fest, places: [], lamps: [] } });
    settle(st); out.storeys.push(st);
  }
  return out;
}

// ---- Cumberland and Rice Point: house metres and more -----------------------------------------------------------------------------------------
function plus(kitDir, place, short, f, j) {
  const { P, A, F } = K.cmb(), b = A.byId(j.id), sc = SCREEN[j.facing], M = K.man().rooms, g = [j.centreInOutsideMetres.e0, j.centreInOutsideMetres.n0], down = dot(sc.down, g), map = (p) => [p[0], p[1]];
  if (P.facing(b) !== j.facing) throw new Error(j.id + ': the kit has it facing ' + P.facing(b));
  const out = head(place, short, { building: j.id, name: j.name, use: j.use, record: j.record, from: { kit: kitDir, plan: 'plan/' + f, dialect: 'house plus' }, people: j.who, special: [j.theOneBigThing], notes: j.notes, assumed: null, outside: j.outside, screen: { facing: j.facing, right: sc.right, down: sc.down }, size: null, ground: g, floor: j.floorAboveGround, storeys: [] });
  for (const n of Object.keys(j.storeys)) {
    const s = j.storeys[n], a = b.levels[n], sig = (i) => JSON.stringify([i.kk, i.e, i.n, i.z]);
    const make = (list, its, pre) => { count(list, its, [j.id, n, pre].join(' ')); const names = ids(pre, list.map((q) => q.key));
      return list.map((q, i) => { const t = its[i], layer = q.sortsAt === 'wall' ? 'wall' : q.sortsAt === 'floor' ? 'floor' : typeof q.sortsAt === 'string' ? 'on' : 'stand', home = q.kit === 'home-furniture-1'; same([q.x, q.y], F.house(b, [t.e, t.n]), j.id + ' ' + q.key);
        return row(sc, names[i], { kit: q.kit, key: q.key, name: q.name, way: q.colourway || (home ? K.man().home[q.key].colourways[0] : null), options: q.options, picture: q.picture, faces: q.faces, frame: q.frame, at: [q.x, q.y], z: q.z, flue: q.flue },
          { high: t.M.h || 0, rect: rectOf(F.houseRect(b, t.rect)), blocks: !!q.blocks, mount: t.wall ? 'wall' : t.tab ? 'table' : 'ground', layer, near: layer === 'stand' ? down - q.sortsAt : layer === 'wall' ? (t.M.group === 'curtain' ? 100 : 0) + t.z : null }); }); };
    const its = P.items(b, n), rows = make(s.furniture, its, ''); hosts(rows, rows); const pl = readPlaces(sc, s.places, rows, map, j.id), sets = {}, had = new Set(its.map(sig));
    for (const k of Object.keys(s.sets)) {
      const v = s.sets[k], all = v.takeAway === 'everything', add = make(v.add, P.items(b, n, k).filter((i) => all || !had.has(sig(i))), k + ':'), gone = all ? rows.map((r) => r.id) : byName(rows, v.takeAway);
      if (!all) for (const t of v.takeAway) if (!rows.some((r) => r.name === t)) MISSING.push([out.id, n, k, t]);
      hosts(add, rows.filter((r) => !gone.includes(r.id)).concat(add)); const q = v.places ? readPlaces(sc, v.places, add, map, j.id + ' ' + k) : { places: [], lamps: [] }; sets[k] = { note: v.note || null, takeAway: gone, rows: add, places: q.places, lamps: q.lamps };
    }
    const fest = make(s.festive, (a.festive || []).length ? P.rowsToItems(a.festive) : [], 'festive:'); hosts(fest, rows.concat(fest));
    const pics = [], strips = []; [].concat(s.picture || []).forEach((p, i, L) => { const m = M[path.basename(p, '.png')]; pics.push({ file: K.R + kitDir + '/' + p, size: m.size, pivot: m.pivot, pivotZ: 0, strips: m.strips ? K.R + kitDir + '/' + m.strips.sheet : null }); if (m.strips) for (const q of stripsOf(m.strips.pieces, (v) => down - v)) strips.push(Object.assign(q, L.length > 1 ? { picture: i } : {})); });
    const rooms = roomIds(s.rooms.map((r) => ({ id: '', name: r.name, kind: null, floor: r.floor, wall: r.wall, areas: r.areas.map(rectOf) }))), parts = s.partitions.map(rectOf), open = s.outsideDoors.filter((d) => !d.shut), main = open.find((d) => d.wall === 'south') || open[0];
    const st = storeyOf({ id: n, rise: s.floorAboveGroundFloor, pictures: pics, strips, outline: outer(rooms), rooms, partitions: partitions(sc, parts, strips, g), doorways: ways(s.doorways, map, parts),
      doors: s.outsideDoors.map((d) => ({ wall: d.wall, at: pt(d.at), line: doorLine(d.wall, d.at, d.shut ? d.drawnWidth : d.clear), clear: d.clear, drawn: d.drawnWidth, shut: !!d.shut, main: d === main, room: null })), windows: s.windows.map((w) => ({ wall: w.wall, at: w.at, width: w.width, sill: w.sill, head: w.head, drawn: w.drawn, chosen: !!w.chosen })),
      stairs: s.stairs.map((q) => ({ rect: rectOf(q.treads), foot: pt(q.foot), rise: q.rises, to: q.leadsTo || null })), holes: s.stairwells.map((q) => ({ rect: rectOf(q.hole), arrive: pt(q.arrive) })), fixed: s.fixed.map((q) => ({ what: q.what, rect: rectOf(q.blocks || q.area), high: q.height || null, blocks: true })),
      rows, places: pl.places, lamps: pl.lamps, lit: { evening: byName(rows, s.lampsLit.evening || []), night: byName(rows, s.lampsLit.night || []) }, sets, festive: { rows: fest, places: [], lamps: [] } });
    settle(st); out.storeys.push(st);
  }
  const o = out.storeys[0].outline.flat(), span = (k) => r3(Math.max(...o.map((p) => p[k])) - Math.min(...o.map((p) => p[k]))); out.size = [span(0), span(1)]; return out;
}

// ---- Nine Mile Creek: metres from the building's ground point ----------------------------------------------------------------------------------
function ground(f, j) {
  const { S, ctx, PLANS } = K.nmc(), id = f.replace('.plan.json', ''), spec = PLANS[id], sc = SCREEN[4], M = K.man().nmcRooms[j.picture], E = j.outline.map((p) => p[0]), N = j.outline.map((p) => p[1]), top = Math.max(...N), g = pt([(Math.min(...E) + Math.max(...E)) / 2, (Math.min(...N) + top) / 2]);
  const map = (p) => [r3(g[0] - p[0]), r3(g[1] - p[1])], mrect = (e0, e1, n0, n1) => rectOf({ x0: g[0] - e1, x1: g[0] - e0, y0: g[1] - n1, y1: g[1] - n0 }), FULL = { S: 'south', N: 'north', E: 'east', W: 'west' };
  const make = (list, own, pre) => { const T = S.rowsOf(ctx, { rows: own }), names = ids(pre, list.map((q) => bare(q.piece))); count(list, T, id);
    return list.map((q, i) => { const t = T[i], home = q.from.startsWith('home'), kit = home ? 'home-furniture-1' : q.from, key = bare(q.piece), { way, z, id: name, ...rest } = t.o; if (Math.abs(q.at[0] - t.e) > 0.0051 || Math.abs(q.at[1] - t.n) > 0.0051) throw new Error(id + ' ' + q.piece + ': the plan file has ' + q.at + ', the kit ' + [t.e, t.n]);
      return row(sc, names[i], { kit, key, name: q.id && q.id !== names[i] ? q.id : null, way: home ? way || K.man().home[key].colourways[0] : null, options: kit === 'shop-fittings-1' ? rest : null, picture: q.picture, faces: FULL[q.face], at: map(q.at), z: q.z, goods: q.goods, big: q.big },
        { high: t.h || 0, rect: mrect(...t.box), blocks: q.blocks != null ? q.blocks : t.mount === 'ground' && t.walk === 'solid', mount: t.mount, layer: t.walk === 'on' ? 'floor' : t.mount === 'table' ? 'on' : 'stand', near: g[1] - (t.mount === 'wall' ? t.n - 0.01 : t.mount === 'table' ? t.n - t.d / 2 - 0.5 : t.mount === 'hang' ? t.n - 0.6 : t.mount === 'over' ? t.n - t.d / 2 - 0.62 : t.n - t.d / 2) }); }); };
  const rows = make(j.rows, spec.rows, ''), back = new Map(j.rows.map((q, i) => [q.id, rows[i]])), of = (k) => { const r = back.get(k); if (!r) throw new Error(id + ': no row ' + k); return r; }; hosts(rows, rows);
  const places = [], at = (q, use, r) => ({ use, on: r ? r.id : null, at: map(q.at), faces: q.face ? FULL[q.face] : null });
  for (const k of ['stand', 'serve', 'browse', 'sit', 'cook']) for (const q of j.places[k]) places.push(at(q, k, of(q.row)));
  for (const q of j.places.wash) { const r = of(q.row); places.push(q.use === 'toilet' ? { use: 'toilet', on: r.id, at: r.at, z: 0.43, faces: r.faces, stand: map(q.at) } : at(q, 'wash', r)); }
  for (const q of j.keepers) places.push(Object.assign(at(q, 'keeper', null), { room: q.room }));
  for (const room in j.customers) for (const p of j.customers[room]) places.push({ use: 'customer', on: null, at: map(p), faces: null, room });
  const lamps = j.lamps.map((l) => { const r = of(l.row); return { id: r.id, name: r.name || null, at: map(l.at), z: r3(l.at[2] - j.floorM), drawn: true, colour: l.colour, reach: l.reachM, flicker: l.flicker, night: l.night }; }), evening = [...new Set(lamps.map((l) => l.id))], night = [...new Set(lamps.filter((l) => l.night).map((l) => l.id))], C = j.ceilingLamps;
  C.points.forEach((q, i) => { lamps.push({ id: 'ceiling.' + i, name: null, at: map(q.at), z: r3(C.heightM - j.floorM), drawn: false, colour: C.colour, reach: C.reachM, flicker: false, night: q.night, room: q.room }); evening.push('ceiling.' + i); });
  const rooms = j.rooms.map((r) => ({ id: r.id, name: r.name, kind: r.kind, floor: null, wall: null, areas: r.areas.map((a) => mrect(...a)) })), parts = [], doorways = [];
  for (const w of j.walls) {
    const ns = w.e != null, c = ns ? w.e : w.n, end = ns ? w.n1 : w.e1; let s = ns ? w.n0 : w.e0;
    const put = (p, q) => { if (q - p > 0.01) { const bx = ns ? mrect(c - 0.07, c + 0.07, p, q) : mrect(p, q, c - 0.07, c + 0.07); parts.push({ rect: bx, high: w.heightM, near: nearEdge(sc, bx), strip: null }); } };
    for (const [p, q] of w.doors.slice().sort((x, y) => x[0] - y[0])) { put(s, p); s = q; doorways.push({ at: map(ns ? [c, (p + q) / 2] : [(p + q) / 2, c]), clear: r3(q - p), along: ns ? 'y' : 'x', kind: 'doorway' }); } put(s, end);
  }
  const wallOf = (a, b) => { const de = Math.abs(a[0] - b[0]), dn = Math.abs(a[1] - b[1]); return de > 0.1 && dn > 0.1 ? 'corner' : de > dn ? ((a[1] + b[1]) / 2 < g[1] ? 'south' : 'north') : (a[0] + b[0]) / 2 > g[0] ? 'east' : 'west'; };
  const doors = j.frontDoors.map((d, i) => { const w = r3(Math.hypot(d.to[0] - d.from[0], d.to[1] - d.from[1])); return { wall: wallOf(d.from, d.to), at: map([(d.from[0] + d.to[0]) / 2, (d.from[1] + d.to[1]) / 2]), line: [map(d.from), map(d.to)], clear: w, drawn: w, shut: false, main: i === 0, room: d.room }; })
    .concat(j.backDoors.map((d) => ({ wall: 'north', at: map([(d.e0 + d.e1) / 2, top]), line: [map([d.e0, top]), map([d.e1, top])], clear: r3(d.e1 - d.e0), drawn: r3(d.e1 - d.e0), shut: false, main: false, room: null, back: true, paint: d.mat })));
  const gone = j.closed.hide.map((i) => rows[i].id), shut = make(j.closed.add, spec.closed || [], 'closed:'), fest = make(j.festive, spec.festive || [], 'festive:'); hosts(shut, rows.filter((r) => !gone.includes(r.id)).concat(shut)); hosts(fest, rows.concat(fest));
  const st = storeyOf({ id: 'ground', rise: 0, pictures: [{ file: K.R + 'nmc-rooms-1/pictures/' + j.picture + '.png', size: [M.w, M.h], pivot: M.pivotPx, pivotZ: r3(-j.floorM), strips: null }], strips: [], outline: [j.outline.map(map)], rooms, partitions: parts, doorways, doors,
    windows: j.frontWindows.map((w) => { const a = map(w.from), b = map(w.to), wall = wallOf(w.from, w.to); return { wall, at: wall === 'corner' ? null : r3(wall === 'south' || wall === 'north' ? (a[0] + b[0]) / 2 : (a[1] + b[1]) / 2), width: r3(Math.hypot(a[0] - b[0], a[1] - b[1])), sill: null, head: null, drawn: true, chosen: false, line: [a, b] }; }),
    stairs: j.stairs.map((q) => Object.assign({ rect: mrect(q.e, q.e + q.w, q.n0, q.n1), foot: map([q.e + q.w / 2, q.n0 - 0.55]), rise: null, to: null }, q.rail ? { rail: FULL[q.rail] } : {})), holes: [], fixed: (j.game || []).map((q) => ({ what: q.name, rect: mrect(...q.box), high: null, blocks: true })),
    rows, places, lamps, lit: { evening, night }, sets: { closed: { note: null, takeAway: gone, rows: shut, places: [], lamps: [] } }, festive: { rows: fest, places: [], lamps: [] } });
  settle(st);
  return head('nine_mile_creek', 'nmc', { building: id, name: rooms[0].name, use: /^(shed|whole|plant)/.test(id) ? 'work' : /^(hall|visitor)$/.test(id) ? 'public' : 'shop', record: j.building, from: { kit: 'nmc-rooms-1', plan: 'plan/' + f, dialect: 'ground' }, people: null, special: rows.filter((r) => r.big).map((r) => r.id), notes: j.notes || [], assumed: null, outside: null, screen: { facing: 4, right: sc.right, down: sc.down }, size: j.sizeM, ground: g, floor: j.floorM, storeys: [st] });
}

const SOURCES = [['st-peters-rooms-1', 'stp', 'house', house], ['nmc-rooms-1', 'nmc', 'ground', ground], ['cumberland-rooms-1', 'cmb', 'houseplus', (f, j) => plus('cumberland-rooms-1', 'cumberland', 'cmb', f, j)], ['rice-point-rooms-1', 'rpt', 'houseplus', (f, j) => plus('rice-point-rooms-1', 'rice_point', 'rpt', f, j)]];
/* a row, a room, a place each on one line: a change in one is a change in one line */
function text(v, ind) {
  ind = ind || ''; const flat = JSON.stringify(v); if (v === null || typeof v !== 'object' || flat.length <= 150 || (v.kit && v.key)) return flat; const i2 = ind + ' ';
  return Array.isArray(v) ? '[\n' + v.map((x) => i2 + text(x, i2)).join(',\n') + '\n' + ind + ']' : '{\n' + Object.keys(v).filter((k) => v[k] !== undefined).map((k) => i2 + JSON.stringify(k) + ':' + text(v[k], i2)).join(',\n') + '\n' + ind + '}';
}
function convert(change) {
  INDEX.clear(); MISSING.length = 0; const files = new Map(), plans = [];
  for (const [kit, short, dialect, fn] of SOURCES) for (const f of fs.readdirSync(path.join(K.RIGS, kit, 'plan')).filter((q) => q.endsWith('.plan.json')).sort()) {
    const j = K.json(kit + '/plan/' + f); if (change) change(kit, f, j); const odd = DL.unknown(dialect, j); if (odd.length) throw new Error(kit + '/plan/' + f + ' holds what the form has no place for: ' + odd.join(', '));
    const o = fn(f, j); plans.push(o); files.set('plans/' + short + '_' + o.building + '.json', text(o) + '\n');
  }
  const names = [...INDEX.keys()].sort(), pictures = Object.fromEntries(names.map((k) => [k, INDEX.get(k)]));
  files.set('pictures.json', '{\n "form":1,\n "pictures":{\n' + names.map((k) => '  ' + JSON.stringify(k) + ':' + JSON.stringify(INDEX.get(k))).join(',\n') + '\n }\n}\n');
  return { files, plans, pictures, missingNames: MISSING.slice() };
}
module.exports = { convert, SCREEN, dot, SOURCES };
if (require.main === module) {
  const C = convert(), o = process.argv.indexOf('--out'), out = o > 0 ? path.resolve(process.argv[o + 1]) : __dirname; let rows = 0, st = 0, pl = 0;
  if (!process.argv.includes('--dry')) { fs.mkdirSync(path.join(out, 'plans'), { recursive: true }); for (const [f, t] of C.files) fs.writeFileSync(path.join(out, f), t); }
  for (const p of C.plans) for (const s of p.storeys) { st++; rows += s.rows.length; pl += s.places.length; }
  console.log(C.plans.length + ' plans, ' + st + ' storeys, ' + rows + ' rows, ' + pl + ' places, ' + Object.keys(C.pictures).length + ' pictures named, ' + Object.values(C.pictures).filter((p) => !p.file).length + ' of them not baked');
  for (const m of C.missingNames) console.log('a set takes away a name no row has: ' + m.join(' / '));
}
