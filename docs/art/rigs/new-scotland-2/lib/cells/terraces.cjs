'use strict';
/* THE TERRACES. A row is a list of houses, west to east, joined into one cell: rowOf(name, { seed, note, houses }).
   ROWS below holds Rope Row, Middle Row and Long Row; any other street is one more list. The parts are drawn by lib/pieces/terraces.js.

   A house (metres; x runs from its own west end; every number may be left to its default):
     w            width, w x 16 whole
     fl           [door sill over the pavement, height of the street floor, of the next, ...]; storeys are counted 0 cellar, 1 street floor, 2 ...
     ridge        height of the ridge. roof { mat 'slateG' 'slateP', band: a second slate in bands, kind 'steep' }   skew: ['W', 'E'] raised copings
     stone        granS granW granP granG, or render harlC harlO harlR harlB harlG   tex 'ashlar' 'small' 'band'   lower, lowerTex: another stone for the street floor   trim   sash (window frames)
     heads        'flat' 'key' 'hood' 'frame' 'ped' 'round' 'bare'   panes '2' '6' '1'   course: storeys with a string course, or 0   quoins 'W' 'E' 1   strip ['W', 'E']   eave 'blocks'
     rows         rows[k] = the windows of storey k: x, or { x, w, h, k 'pair' 'three', head, box: [paint, bloom], cat: coat, lie, curtain, blind, ship, jug, shut }
     look         look[k] = what all windows of storey k share
     pit          depth of the sunk area before the cellar; rail: {} its railing
     door         { x, paint, leaf 'four' 'six' 'glass' 'pair' 'boards', fan 'flat' 'round' 0, lit, head 'slab' 'pillars' 'ped' 'plain' 'porch', steps 'flight' 'cheeks' 'west' 'east' 'one', lamp 'W' 'E', step: [[thing, side, colour], ...] }
     bays         [{ x, w, d, s, kind 'stone' 'timber' 'box', mat, from, to, roof 'slate' 'lead' 'rail' 'spire' 'gable', panes, look, line, plants }]
     dormers      [{ kind 'canted' 'gable' 'box' 'round' 'shed' 'wall', x, w, n, h, mat }]   gable { x, w, top, win, disc }   studio, hatch, skylights
     chimneys     [{ x, w, pots, up, mat, aerial }]   pipe { x }
     shop         { x, w, word, paint, trim, board, ink, door 'W' 'E' 'C' null, doorPaint, goods 'fruit' 'bread' 'boots' 'cloth' 'meat' 'tools' 'books' 'bottles' 'cafe', awning: [c1, c2], crates }
     life         [{ what 'bicycle' 'boot' 'balcony' 'ivy' 'vane' 'tub' 'bench' 'cat' 'roofCat', ... }] */
const fs = require('fs'), path = require('path'), vm = require('vm'), B = require('../build.cjs');
const S = 32, D = 9;

/* the drawing code stands in the street builder's own room */
function host() { const h = B.street(); if (!h.N2Terraces) vm.runInContext(fs.readFileSync(path.join(__dirname, '../pieces/terraces.js'), 'utf8'), h, { filename: 'terraces.js' }); return h; }
/* a list that would draw one thing over another is refused, with the place named */
function check(name, q) { const bad = (t) => { throw Error(`${name}: ${t}`); }, top = q.fl.reduce((a, b) => a + b, 0); if (Math.abs(q.w * 16 - Math.round(q.w * 16)) > 1e-9) bad('width ' + q.w); if (q.ridge < top + 1.6) bad('ridge ' + q.ridge + ' over a wall of ' + top.toFixed(2));
  for (let k = 0; k < q.fl.length; k++) { const on = []; for (const v of (q.rows || [])[k] || []) { const o = typeof v === 'number' ? { x: v } : v, sty = Object.assign({}, q.look && q.look[k], o), hw = sty.k === 'pair' ? .97 : sty.k === 'three' ? 1.3 : (sty.w || 1) / 2; on.push([o.x - hw - .1, o.x + hw + .1, 'window ' + o.x]); if (sty.shut) { const r = on[on.length - 1]; r[0] -= .35; r[1] += .35; } }
    if (k === 1 && q.door) on.push([q.door.x - .76, q.door.x + .76, 'door']); if (k === 1 && q.shop) on.push([q.shop.x - q.shop.w / 2 - .24, q.shop.x + q.shop.w / 2 + .24, 'shop']); for (const b of q.bays || []) if (k >= b.from && k <= b.to) on.push([b.x - b.w / 2, b.x + b.w / 2, 'bay ' + b.x]);
    if (k === 0 && q.door && q.pit) on.push([q.door.x - .85, q.door.x + .85, 'steps']); on.sort((a, b) => a[0] - b[0]); for (let i = 0; i < on.length; i++) { if (on[i][0] < 0 || on[i][1] > q.w) bad(`storey ${k}, ${on[i][2]} stands over the edge`); if (i && on[i][0] < on[i - 1][1] - .001) bad(`storey ${k}, ${on[i - 1][2]} and ${on[i][2]} meet`); } } }
function house(name, q, seed) { host(); check(name, q); const top = q.fl.reduce((a, b) => a + b, 0), w = q.w;
  return B.house({ name, rig: 'new-scotland-2/lib/pieces/terraces.js', version: '1', opts: { id: name, seed: q.seed || seed, w, d: D, fl: q.fl, base: q.fl[0], clad: q.stone, tex: 'ashlar', dress: q.trim || 'granL', bays: [{ w, n: 0 }], courses: false, top: { t: 'side', rise: q.ridge - top, side: -.08, ov: .1, roof: 'slateG', rtex: 'slate' }, doors: 'on', shopAll: 'on', dark: q.dark != null ? q.dark : .5, n2t: q } }); }
/* the row's cell. doors: where each front door is, x from the row's middle, and the height of its sill */
function rowOf(name, spec) { const W = spec.houses.reduce((a, q) => a + q.w, 0), doors = []; let x = -W / 2; spec.houses.forEach((q, i) => check(name + ', house ' + (i + 1), q));
  const parts = spec.houses.map((q, i) => { const c = house(name + '_' + i, q, (spec.seed || 1) * 10 + i + 1), dx = Math.round((x + q.w / 2) * S); if (q.door) doors.push({ x: +(x + q.door.x).toFixed(3), sill: q.fl[0] }); if (q.shop) doors.push({ x: +(x + q.shop.x).toFixed(3), sill: q.fl[0], shop: q.shop.word || 1 }); x += q.w; return [c, dx, 0]; });
  return B.join(name, parts, { metres: { w: W, d: D, h: Math.max(...spec.houses.map(q => q.ridge)) }, storeys: [], doors, note: spec.note || '' }); }

/* ------------------------------------------------ the lists */
const ROWS = {};

/* ROPE ROW: three doors up steps; the painter's house at the east end, its washing on the balcony */
ROWS.rope_a = { seed: 11, note: 'three houses, a painter\'s attic', houses: [
  { w: 8, stone: 'granS', fl: [1.2, 3.25, 2.8, 2.3], ridge: 13.2, pit: 1.25, rail: {}, heads: 'flat', skew: ['W'], quoins: 'W',
    rows: [[], [], [1.5], [{ x: 1.5, curtain: 'cream' }, 5.4]],
    door: { x: 1.5, paint: 'timR', lit: 1, fanLamp: 1, head: 'slab', lamp: 'E', step: [['milk', 'E']] },
    bays: [{ x: 5.4, w: 3.3, kind: 'timber', mat: 'timT', from: 0, to: 2, roof: 'slate', look: { 1: { curtain: 'rose' } } }],
    chimneys: [{ x: .9, w: 1.5, pots: 5 }], dormers: [{ kind: 'canted', x: 2.6, w: 1.2, mat: 'timT' }, { kind: 'canted', x: 5.6, w: 1.2, mat: 'timT' }], pipe: { x: 3.2 } },
  { w: 7.5, stone: 'granP', tex: 'small', fl: [.17, 3.3, 3.0, 2.6], ridge: 12.5, heads: 'key', skew: ['W'], course: [2],
    rows: [[], [1.35, 3.6], [{ x: 1.35, box: ['timN', 'rose'] }, 3.6, { x: 5.95, cat: 'awnK' }], [1.35, 3.6, 5.95]],
    door: { x: 5.95, paint: 'timM', leaf: 'six', head: 'ped', lit: 1, step: [['scraper', 'W']] },
    roof: { mat: 'slateP' }, chimneys: [{ x: .8, w: 1.2, pots: 3, turn: 2 }], dormers: [{ kind: 'gable', x: 2.2, w: 1.5, mat: 'harlC', curtain: 'rose' }, { kind: 'gable', x: 5.4, w: 1.5, mat: 'harlC' }], pipe: { x: 7.25 } },
  { w: 8.5, stone: 'harlC', fl: [1.0, 3.25, 2.9, 2.4], ridge: 13.5, pit: 1.25, rail: {}, quoins: 1, skew: ['W', 'E'], heads: 'frame',
    rows: [[], [], [1.7], [1.7, { x: 5.6, k: 'pair' }]],
    door: { x: 1.7, paint: 'timN', fan: 'round', lit: 1, steps: 'cheeks', pots: 'rose' },
    bays: [{ x: 5.6, w: 3.7, kind: 'stone', mat: 'granW', from: 0, to: 2, roof: 'rail', line: [['shirt', 'white'], ['sock', 'timR'], ['towel', 'prodB']] }],
    roof: { mat: 'slateG', band: 'slateP' }, chimneys: [{ x: 7.5, w: 1.7, pots: 6 }], studio: { x: 5.2, w: 3.4, n: 1.1, l: 1.9 } }] };
/* the grocer on the corner of the close */
ROWS.rope_b = { seed: 12, note: 'three houses, the grocer at the east end', houses: [
  { w: 8.5, stone: 'granW', fl: [.9, 3.3, 2.9, 2.3], ridge: 13.8, pit: 1.25, rail: {}, heads: 'flat', skew: ['W'], strip: ['W'],
    rows: [[5.6], [], [1.5, 4.6, 6.6], [1.5, 4.6, { x: 6.6, curtain: 'cream' }]],
    door: { x: 1.5, paint: 'timP', head: 'pillars', lit: 1 }, bays: [{ x: 5.6, w: 3.3, kind: 'box', mat: 'timM', from: 1, to: 1, roof: 'lead', corbel: 'brackets', look: { 1: { jug: 'yel' } } }],
    gable: { x: 5.6, w: 5, top: 13.5, win: { w: .94 } }, roof: { mat: 'slateP' }, chimneys: [{ x: .85, w: 1.4, pots: 4 }], skylights: [{ x: 1.9, n: 1.6 }], pipe: { x: 2.85 } },
  { w: 7, stone: 'harlB', fl: [1.1, 3.2, 2.8, 2.4], ridge: 12.9, heads: 'frame', panes: '6', quoins: 1, trim: 'trimS',
    rows: [[], [1.25, 3.2], [1.25, 3.4, 5.6], [1.25, 3.4, 5.6]], look: { 2: { box: ['timM', 'white'] } },
    door: { x: 5.6, paint: 'timM', lit: 1, head: 'slab', steps: 'west', lamp: 'W', step: [['milk', 'W']] },
    chimneys: [{ x: 6.2, w: 1.2, mat: 'granS', pots: 4, turn: 1, aerial: 1 }], dormers: [{ kind: 'round', x: 2, w: 1.5, mat: 'trimW' }, { kind: 'round', x: 5, w: 1.5, mat: 'trimW' }], life: [{ what: 'tub', x: 2.2, bloom: 'yel' }, { what: 'bicycle', x: .95, n: .3, mat: 'timR' }] },
  { w: 8.5, stone: 'granS', fl: [.17, 3.75, 2.9], ridge: 13.4, roof: { mat: 'slateG', kind: 'steep' }, heads: 'flat', skew: ['W', 'E'], quoins: 'E', course: 0, eave: 'blocks',
    rows: [[], [], [1.1, { x: 3.7, k: 'pair' }, { x: 6.7, k: 'pair', cat: 'prodO' }]],
    door: { x: 1.05, paint: 'timR', head: 'plain', lit: 1 }, shop: { x: 5.2, w: 5.8, word: 'GROCER', paint: 'awnG', trim: 'cream', board: 'awnG', ink: 'cream', door: 'E', goods: 'fruit', awning: ['awnG', 'canvasW'], crates: [[3, 'apple'], [3.75, 'cabbage'], [4.5, 'orange'], [5.25, 'pear']] },
    dormers: [{ kind: 'box', x: 2.2, w: 1.7, mat: 'trimW', ped: 1, n: .4 }, { kind: 'box', x: 6, w: 2.5, mat: 'trimW', n: .4 }], skylights: [{ x: 4.2, n: 2.5, w: .7 }], chimneys: [{ x: .9, w: 1.6, pots: 5 }] }] };
/* four narrow houses, their doors on the pavement */
ROWS.rope_c = { seed: 13, note: 'four houses with their doors on the pavement', houses: [
  { w: 7, stone: 'granS', tex: 'small', fl: [.17, 3.2, 2.8, 2.4], ridge: 12.3, heads: 'flat', skew: ['W'], strip: ['W'],
    rows: [[], [3.6, 5.6], [1.35], [1.35]], look: { 1: { head: 'round' } }, door: { x: 1.35, paint: 'timT', fan: 'round', lit: 1, step: [['milk', 'E', 'gilt']] },
    bays: [{ x: 4.6, w: 2.9, d: .8, s: .65, kind: 'timber', mat: 'timN', from: 2, to: 3, roof: 'spire', peak: 12.6, corbel: 'brackets' }], chimneys: [{ x: .8, w: 1.3, pots: 4 }], skylights: [{ x: 2.2, n: 1.5 }] },
  { w: 6.5, stone: 'harlR', fl: [.17, 3.1, 2.7, 2.2], ridge: 11.8, heads: 'frame', panes: '6', trim: 'trimS',
    rows: [[], [{ x: 1.7, shut: 'timT' }], [1.4, 4.9], [1.4, 4.9]], door: { x: 4.9, paint: 'timT', head: 'porch', porch: 'trimW', lit: 1, step: [['boots', 'W', 'yel']] },
    roof: { mat: 'slateP' }, chimneys: [{ x: .7, w: 1.1, mat: 'granW', pots: 3 }], dormers: [{ kind: 'shed', x: 3.4, w: 3, mat: 'trimW', lights: 3 }], pipe: { x: 3.15 }, life: [{ what: 'bench', x: 1.7, mat: 'timT' }] },
  { w: 7.5, stone: 'granW', fl: [.34, 3.3, 2.9, 1.9], ridge: 12.9, heads: 'flat', skew: ['W'], course: [2],
    rows: [[], [{ x: 1.7, jug: 'rose' }, 6.1], [1.4, 3.75, 6.1], [3.75]], door: { x: 3.75, paint: 'timP', leaf: 'six', head: 'pillars', lit: 1, lamp: 'E' },
    dormers: [{ kind: 'wall', x: 1.4, w: 2.1, h: 1.1 }, { kind: 'wall', x: 6.1, w: 2.1, h: 1.1 }], chimneys: [{ x: .75, w: 1.1, pots: 3, turn: 3 }], life: [{ what: 'ivy', x: .3, w: .9, z: .4, h: 6.6, lean: .3 }] },
  { w: 7, stone: 'granP', fl: [.17, 3.3, 2.9], ridge: 12.5, roof: { mat: 'slateG', kind: 'steep' }, heads: 'key', skew: ['W', 'E'], course: [2],
    rows: [[], [], [1.4, { x: 4.8, k: 'pair' }]], door: { x: 1.4, paint: 'timM', head: 'ped', lit: 1, step: [['tub', 'E', 'rose']] },
    bays: [{ x: 4.8, w: 3.2, kind: 'stone', mat: 'granP', from: 1, to: 1, roof: 'rail', plants: 'yel', look: { 1: { ship: 'timR' } } }], dormers: [{ kind: 'canted', x: 1.9, w: 1.1, mat: 'slateP' }, { kind: 'canted', x: 5, w: 1.5, mat: 'slateP' }], chimneys: [{ x: .85, w: 1.3, pots: 4, turn: 1 }] }] };

/* MIDDLE ROW */
ROWS.middle_a = { seed: 21, note: 'three houses, one with a turret bay', houses: [
  { w: 8, stone: 'granS', fl: [1.2, 3.25, 2.8, 2.3], ridge: 13.1, pit: 1.25, rail: {}, heads: 'flat', skew: ['W'], quoins: 'W',
    rows: [[], [], [1.5], [{ x: 1.5, box: ['timR', 'white'] }]], door: { x: 1.5, paint: 'timM', head: 'slab', lit: 1, step: [['scraper', 'E']] },
    bays: [{ x: 5.4, w: 3.5, d: .95, kind: 'stone', mat: 'granS', from: 0, to: 3, roof: 'spire', peak: 13.7 }], dormers: [{ kind: 'gable', x: 2.3, w: 1.4, mat: 'harlC' }], chimneys: [{ x: 7.1, w: 1.5, pots: 4 }] },
  { w: 8.5, stone: 'granW', lower: 'granL', lowerTex: 'band', trim: 'granL', fl: [1.1, 3.35, 3.1, 2.2], ridge: 13.8, pit: 1.25, rail: {}, heads: 'hood', skew: ['W'], eave: 'blocks', panes: '6',
    rows: [[4.8, 6.9], [4.8, 6.9], [{ x: 2, h: 2.15, up: .06 }, { x: 4.4, h: 2.15, up: .06 }, { x: 6.7, h: 2.15, up: .06 }], [2, 4.4, 6.7]], look: { 3: { head: 'flat' }, 1: { head: 'bare', curtain: 'cream' } },
    door: { x: 2, paint: 'timT', leaf: 'pair', w: 1.25, head: 'pillars', lit: 1, lamp: 'E', stepW: 1.9 }, course: 0, dormers: [{ kind: 'round', x: 2, w: 1.4, mat: 'trimW' }, { kind: 'round', x: 4.4, w: 1.4, mat: 'trimW' }, { kind: 'round', x: 6.7, w: 1.4, mat: 'trimW' }],
    chimneys: [{ x: .95, w: 1.7, pots: 6 }], life: [{ what: 'balcony', x: 4.35, w: 6.6, z: 4.5, d: .7, pots: [3.2, 5.5], bloom: 'rose' }] },
  { w: 8, stone: 'harlO', fl: [.9, 3.2, 2.8, 2.2], ridge: 13, pit: 1.25, rail: {}, heads: 'frame', quoins: 1, skew: ['W', 'E'], trim: 'granL',
    rows: [[2.3], [2.3], [2.3, 5.9], [2.3, 5.9]], look: { 1: { k: 'pair' }, 2: { k: 'pair' } }, door: { x: 5.9, paint: 'timN', head: 'slab', lit: 1, steps: 'cheeks', balls: 1, step: [['milk', 'W']] },
    gable: { x: 4.1, w: 4, top: 12.4, win: { n: 2 }, ball: 1 }, roof: { mat: 'slateP' }, chimneys: [{ x: .85, w: 1.3, mat: 'granW', pots: 4, turn: 2 }], pipe: { x: 4.1 } }] };
ROWS.middle_b = { seed: 22, note: 'three houses, a hatch open on the middle roof', houses: [
  { w: 7.5, stone: 'granP', fl: [1.0, 3.2, 2.8, 2.3, 1.75], ridge: 13.3, pit: 1.25, rail: {}, heads: 'flat', sash: 'trimW', skew: ['W'], strip: ['W'], course: [2, 4],
    rows: [[4.0, 6.1], [4.0, 6.1], [1.6, { x: 4.0, curtain: 'harlR' }, 6.1], [1.6, 4.0, { x: 6.1, box: ['timT', 'yel'] }], [1.6, 4.0, 6.1]], door: { x: 1.6, paint: 'cream', leaf: 'six', fan: 'round', lit: 1 },
    chimneys: [{ x: .9, w: 1.5, pots: 5, up: 1.5 }] },
  { w: 8, stone: 'granS', fl: [1.2, 3.25, 2.8, 2.3], ridge: 14, pit: 1.25, rail: {}, heads: 'flat', skew: ['W'], quoins: 'W',
    rows: [[], [], [6.4], [2.7, 6.4]], door: { x: 6.4, paint: 'timR', head: 'slab', lit: 1, fanLamp: 1, step: [['boots', 'W', 'awnK']] },
    bays: [{ x: 2.7, w: 3.4, kind: 'timber', mat: 'timP', from: 0, to: 2, roof: 'gable', top: 7.1, look: { 1: { ship: 'timR' } } }], roof: { mat: 'slateP', band: 'slateG' }, hatch: { x: 5.4, n: 1.4, mat: 'timT' }, dormers: [{ kind: 'gable', x: 2.6, w: 1.6, mat: 'timP' }], chimneys: [{ x: .9, w: 1.4, pots: 4 }], pipe: { x: 4.85 } },
  { w: 8, stone: 'granW', tex: 'small', fl: [1.1, 3.2, 2.8, 2.3], ridge: 13.5, heads: 'flat', skew: ['W', 'E'], quoins: 'E',
    rows: [[], [6.4], [1.4, 6.4], [1.4, 3.9, 6.4]], door: { x: 1.4, paint: 'timT', leaf: 'glass', head: 'ped', lit: 1, steps: 'east', step: [['tub', 'W', 'yel']] },
    bays: [{ x: 3.95, w: 2.4, d: .6, kind: 'box', mat: 'timT', from: 2, to: 2, roof: 'slate', corbel: 'brackets', panes: 2, rise: .4 }], dormers: [{ kind: 'canted', x: 4.2, w: 2.1, s: .6, mat: 'granW', cat: 'awnK' }], chimneys: [{ x: .95, w: 1.6, pots: 6, turn: 1 }], life: [{ what: 'bicycle', x: 6.5, n: .3, mat: 'timN' }] }] };
/* doors on the pavement again; the wide house in the middle has two bays and a door between */
ROWS.middle_c = { seed: 23, note: 'three houses, the wide one in the middle', houses: [
  { w: 7, stone: 'harlG', fl: [.17, 3.2, 2.8, 2.4], ridge: 12.4, heads: 'frame', trim: 'trimS', panes: '6', skew: ['W'], strip: ['W'],
    rows: [[], [{ x: 4.5, k: 'three' }], [1.4, 4.5], [1.4, { x: 4.5, blind: .4 }]], look: { 2: { k: 'pair' } }, door: { x: 1.4, paint: 'timR', head: 'porch', porch: 'timR', lit: 1, step: [['milk', 'E', 'gilt']] },
    dormers: [{ kind: 'gable', x: 3.6, w: 2, ww: 1.1, mat: 'harlG', ball: 1 }], roof: { mat: 'slateP' }, chimneys: [{ x: .8, w: 1.2, mat: 'granS', pots: 3 }], pipe: { x: 6.75 }, life: [{ what: 'tub', x: 6.4, bloom: 'white', mat: 'timR' }] },
  { w: 9.5, stone: 'granS', fl: [.34, 3.3, 2.9, 2.4], ridge: 13.4, heads: 'flat', skew: ['W'], quoins: 1, eave: 'blocks',
    rows: [[], [], [{ x: 4.75, head: 'round' }], [1.95, 4.75, { x: 7.55, cat: 'prodO' }]], door: { x: 4.75, paint: 'timN', leaf: 'pair', w: 1.25, head: 'ped', lit: 1, lamp: 'W', step: [['scraper', 'E']] },
    bays: [{ x: 1.95, w: 3.1, kind: 'stone', mat: 'granS', from: 1, to: 2, ground: 1, roof: 'slate' }, { x: 7.55, w: 3.1, kind: 'stone', mat: 'granS', from: 1, to: 2, ground: 1, roof: 'slate', look: { 1: { cat: 'canvasW', lie: 1 } } }],
    dormers: [{ kind: 'round', x: 2, w: 1.4, mat: 'trimW' }, { kind: 'canted', x: 4.75, w: 1.5, mat: 'timN' }, { kind: 'round', x: 7.5, w: 1.4, mat: 'trimW' }], chimneys: [{ x: .95, w: 1.7, pots: 6 }] },
  { w: 7.5, stone: 'granW', fl: [.17, 3.3, 2.9, 2.2], ridge: 12.8, heads: 'key', skew: ['W', 'E'], course: [2],
    rows: [[], [3.5, 5.9], [1.35], [1.35]], look: { 1: { box: ['timM', 'rose'] } }, door: { x: 1.35, paint: 'timM', leaf: 'boards', head: 'plain', lit: 1 },
    bays: [{ x: 4.7, w: 3.2, d: .75, s: .6, kind: 'timber', mat: 'timM', from: 2, to: 3, roof: 'gable', top: 8.8, look: { 2: { curtain: 'cream' } } }], roof: { mat: 'slateG', band: 'slateP', every: 6, rows: 2 }, chimneys: [{ x: 6.65, w: 1.3, pots: 4, turn: 4, aerial: 1 }], skylights: [{ x: 2.2, n: 1.4, lit: 1 }] }] };
/* the baker, west end */
ROWS.middle_d = { seed: 24, note: 'three houses, the baker at the west end', houses: [
  { w: 8, stone: 'granW', fl: [.17, 3.75, 2.8, 2.3], ridge: 13, heads: 'flat', skew: ['W'], strip: ['W'], course: 0,
    rows: [[], [], [1.7, 4.0, { x: 6.3, box: ['timR', 'yel'] }], [1.7, 4.0, 6.3]], door: { x: 6.95, paint: 'timN', head: 'plain', lit: 1 },
    shop: { x: 2.98, w: 5.4, word: 'BREAD', paint: 'timR', trim: 'cream', board: 'cream', ink: 'doorOx', door: 'W', goods: 'bread', awning: ['cream', 'timR'] }, dormers: [{ kind: 'gable', x: 2.4, w: 1.5, mat: 'harlC' }, { kind: 'gable', x: 5.6, w: 1.5, mat: 'harlC', cat: 0 }], roof: { mat: 'slateP' }, chimneys: [{ x: 1.0, w: 1.8, pots: 6, up: 1.5 }] },
  { w: 8.5, stone: 'granS', fl: [1.1, 3.3, 2.9, 2.3], ridge: 13.9, pit: 1.25, rail: {}, heads: 'ped', skew: ['W'], quoins: 'W',
    rows: [[], [], [1.6], [{ x: 1.6, head: 'flat' }, { x: 5.7, k: 'three', head: 'flat' }]], door: { x: 1.6, paint: 'timP', head: 'pillars', lit: 1, lamp: 'E' }, bays: [{ x: 5.7, w: 4, d: .9, kind: 'stone', mat: 'granL', from: 0, to: 2, roof: 'rail', plants: 'rose', panes: 3 }],
    dormers: [{ kind: 'box', x: 5.6, w: 2.6, mat: 'granL', lights: 3 }, { kind: 'box', x: 2, w: 1.2, mat: 'granL', ped: 1 }], chimneys: [{ x: .95, w: 1.6, pots: 4, turn: 1 }], pipe: { x: 3.1 } },
  { w: 7.5, stone: 'harlO', fl: [1.0, 3.2, 2.8, 2.2], ridge: 13.2, pit: 1.25, rail: { mat: 'awnG' }, heads: 'frame', skew: ['W', 'E'], quoins: 'E', lower: 'granG',
    rows: [[1.8], [1.8], [1.4, 3.7, 6], [1.4, 3.7, 6]], look: { 1: { k: 'pair' }, 2: { box: ['awnG', 'red'] } }, door: { x: 5.6, paint: 'awnG', head: 'slab', lit: 1, iron: 'awnG', step: [['milk', 'W']] }, dormers: [{ kind: 'canted', x: 3.8, w: 1.4, mat: 'trimW' }], chimneys: [{ x: 6.7, w: 1.2, mat: 'granS', pots: 3 }], life: [{ what: 'bicycle', x: 2.6, mat: 'timR', basket: 1 }] }] };

/* LONG ROW */
ROWS.long_a = { seed: 31, note: 'three houses', houses: [
  { w: 8.5, stone: 'granW', fl: [1.2, 3.3, 2.9, 2.3], ridge: 13.8, pit: 1.25, rail: {}, heads: 'flat', skew: ['W'], quoins: 'W',
    rows: [[], [], [{ x: 6.8, curtain: 'cream' }], [2.9, { x: 6.8, box: ['timP', 'white'] }]], look: { 3: { k: '2' } }, door: { x: 6.8, paint: 'timT', fan: 'round', lit: 1, lamp: 'W' }, bays: [{ x: 2.9, w: 3.5, kind: 'timber', mat: 'timR', from: 0, to: 2, roof: 'slate', look: { 2: { curtain: 'cream' } } }], roof: { mat: 'slateP' },
    dormers: [{ kind: 'gable', x: 2.9, w: 1.9, ww: 1, mat: 'timR', ball: 1 }, { kind: 'gable', x: 6.4, w: 1.4, mat: 'timR' }], chimneys: [{ x: .95, w: 1.6, pots: 5 }], pipe: { x: 5.2 } },
  { w: 7.5, stone: 'granS', tex: 'small', lower: 'harlC', fl: [.9, 3.2, 2.8, 1.9], ridge: 13, pit: 1.25, rail: {}, heads: 'flat', panes: '6', skew: ['W'],
    rows: [[4.0, 6.1], [4.0, { x: 6.1, cat: 'canvasW', lie: 1 }], [1.6, 3.85, 6.1], [3.85]], door: { x: 1.6, paint: 'timP', head: 'slab', lit: 1, steps: 'cheeks', cheek: 'granW' }, dormers: [{ kind: 'wall', x: 1.6, w: 2, h: 1 }, { kind: 'wall', x: 6.1, w: 2, h: 1, win: { box: ['timP', 'yel'] } }], chimneys: [{ x: .75, w: 1.1, pots: 3 }], skylights: [{ x: 3.85, n: 2 }] },
  { w: 8, stone: 'granP', fl: [1.1, 3.3, 2.9], ridge: 13.6, roof: { mat: 'slateG', kind: 'steep' }, pit: 1.25, rail: {}, heads: 'hood', skew: ['W', 'E'], strip: ['E'],
    rows: [[5.4], [{ x: 5.4, k: 'three' }], [1.6, { x: 5.4, k: 'three' }]], door: { x: 1.6, paint: 'timN', leaf: 'six', head: 'ped', lit: 1 }, dormers: [{ kind: 'canted', x: 1.9, w: 1.2, mat: 'timN' }, { kind: 'box', x: 5.4, w: 2.6, mat: 'timN', ped: 1 }], chimneys: [{ x: .9, w: 1.5, pots: 4, turn: 3 }], life: [{ what: 'balcony', x: 5.4, w: 3.1, z: 4.55, d: .75, line: [['towel', 'timM'], ['shirt', 'harlB'], ['sock', 'timN'], ['shirt', 'white']] }, { what: 'vane', x: 6.6 }] }] };
/* the cobbler's front room; doors on the pavement */
ROWS.long_b = { seed: 32, note: 'three houses, the cobbler at the west end', houses: [
  { w: 7.5, stone: 'granS', fl: [.17, 3.5, 2.8, 2.2], ridge: 12.7, heads: 'flat', skew: ['W'], strip: ['W'], course: [3],
    rows: [[], [], [1.5, 3.8, 6.1], [1.5, 3.8, { x: 6.1, blind: .45 }]], door: { x: 6.3, paint: 'timM', head: 'slab', lit: 1 }, shop: { x: 2.75, w: 4.6, paint: 'timN', trim: 'cream', door: 'E', doorPaint: 'timM', goods: 'boots', card: 1 },
    dormers: [{ kind: 'shed', x: 3.8, w: 2.4, mat: 'timN', lights: 2 }], chimneys: [{ x: .85, w: 1.4, pots: 4 }], life: [{ what: 'boot', x: 5.35, z: 3.75, mat: 'timR' }] },
  { w: 8, stone: 'harlC', fl: [.34, 3.3, 2.9, 2.8], ridge: 14.2, heads: 'frame', trim: 'granS', quoins: 1, skew: ['W'], panes: '6',
    rows: [[], [{ x: 5.6, w: 1 }], [1.6, 5.4], [1.6, 5.4]], look: { 3: { k: 'pair' }, 2: { k: 'pair', shut: 0 } }, door: { x: 1.9, paint: 'awnG', head: 'porch', porch: 'awnG', lit: 1, step: [['cat', 'E', 'awnK']] }, gable: { x: 5.4, w: 3.6, top: 13.3, win: { head: 'round' } }, dormers: [{ kind: 'gable', x: 2.1, w: 1.4, mat: 'harlC' }], chimneys: [{ x: .9, w: 1.5, mat: 'granS', pots: 4, turn: 2 }], pipe: { x: 3.6 }, life: [{ what: 'ivy', x: 7.3, w: 1.5, z: .5, h: 6.4, lean: -.5 }] },
  { w: 8.5, stone: 'granW', fl: [.17, 3.3, 2.8, 2.2], ridge: 12.2, heads: 'flat', skew: ['W', 'E'], quoins: 'E',
    rows: [[], [4.3, 6.7], [1.5, 6.9], [1.5, 6.9]], look: { 1: { head: 'round', curtain: 'rose' } }, door: { x: 1.5, paint: 'timT', head: 'ped', lit: 1, step: [['milk', 'E']] }, bays: [{ x: 4.3, w: 3, d: .8, s: .65, kind: 'stone', mat: 'granW', from: 2, to: 3, roof: 'lead' }], roof: { mat: 'slateP' }, dormers: [{ kind: 'canted', x: 4.3, w: 1.7, mat: 'timT' }], chimneys: [{ x: 7.55, w: 1.6, pots: 5, turn: 2 }], life: [{ what: 'roofCat', x: 1.9 }] }] };
ROWS.long_c = { seed: 33, note: 'three houses, the tallest of the row', houses: [
  { w: 8, stone: 'granS', fl: [1.2, 3.3, 2.9, 2.4], ridge: 13.6, pit: 1.25, rail: {}, heads: 'key', skew: ['W'], strip: ['W'],
    rows: [[4.4, 6.5], [4.4, 6.5], [1.6, 4.05, 6.5], [1.6, 4.05, 6.5]], look: { 1: { curtain: 'cream' } }, door: { x: 1.6, paint: 'timR', leaf: 'six', head: 'pillars', lit: 1, step: [['milk', 'E']] }, dormers: [{ kind: 'shed', x: 5.6, w: 1.6, mat: 'timM', lights: 2 }, { kind: 'shed', x: 2.4, w: 1.6, mat: 'timM', lights: 2 }], chimneys: [{ x: .95, w: 1.6, pots: 5 }], life: [{ what: 'bicycle', x: 5.6, mat: 'timT' }] },
  { w: 7.5, stone: 'granW', fl: [1.2, 3.3, 2.9, 2.5], ridge: 14.6, pit: 1.25, rail: {}, heads: 'flat', skew: ['W'],
    rows: [[], [], [5.9], [5.9]], door: { x: 5.9, paint: 'timM', head: 'slab', lit: 1, lamp: 'W' }, bays: [{ x: 2.5, w: 3.4, d: .9, kind: 'timber', mat: 'trimW', trim: 'timT', from: 0, to: 3, roof: 'spire', peak: 14, look: { 2: { jug: 'red' } } }], roof: { mat: 'slateP' }, dormers: [{ kind: 'gable', x: 5.7, w: 1.4, mat: 'harlC' }], chimneys: [{ x: 6.6, w: 1.4, pots: 4 }], pipe: { x: 4.45 } },
  { w: 8.5, stone: 'harlB', fl: [1.0, 3.3, 2.9, 2.3], ridge: 13.9, pit: 1.25, rail: {}, heads: 'ped', trim: 'granL', quoins: 1, skew: ['W', 'E'],
    rows: [[5.6], [{ x: 4.5, w: 1.1 }, { x: 6.8, w: 1.1 }], [{ x: 1.7, head: 'flat' }, 4.5, 6.8], [{ x: 1.7, head: 'flat' }, { x: 4.5, head: 'flat' }, { x: 6.8, head: 'flat', cat: 'awnK' }]], look: { 2: { box: ['cream', 'rose'] } }, door: { x: 1.7, paint: 'timP', fan: 'round', lit: 1, steps: 'cheeks', pots: 'white' }, hatch: 0, dormers: [{ kind: 'round', x: 4.6, w: 2, mat: 'trimW' }], roof: { mat: 'slateG', band: 'slateP' }, chimneys: [{ x: .95, w: 1.6, mat: 'granS', pots: 6, aerial: 1 }] }] };
ROWS.long_d = { seed: 34, note: 'three houses', houses: [
  { w: 9, stone: 'granP', fl: [1.0, 3.3, 2.9, 2.2], ridge: 13.2, pit: 1.25, rail: {}, heads: 'flat', skew: ['W'], quoins: 1, eave: 'blocks',
    rows: [[], [], [{ x: 4.5, k: 'pair' }], [1.7, 4.5, 7.3]], door: { x: 4.5, paint: 'cream', leaf: 'pair', w: 1.25, stepW: 1.9, head: 'pillars', lit: 1 }, bays: [{ x: 1.7, w: 2.7, kind: 'box', mat: 'timT', from: 1, to: 2, roof: 'lead', corbel: 'brackets', panes: 2 }, { x: 7.3, w: 2.7, kind: 'box', mat: 'timT', from: 1, to: 2, roof: 'lead', corbel: 'brackets', panes: 2, look: { 2: { curtain: 'harlR' } } }],
    dormers: [{ kind: 'canted', x: 2.4, w: 1.2, mat: 'granP' }, { kind: 'canted', x: 6.6, w: 1.2, mat: 'granP' }], roof: { mat: 'slateP' }, chimneys: [{ x: .95, w: 1.6, pots: 5, turn: 1 }] },
  { w: 7, stone: 'granS', tex: 'small', fl: [1.1, 3.2, 2.7, 2.1], ridge: 12.6, heads: 'flat', skew: ['W'], strip: ['W'],
    rows: [[], [1.3], [1.3, 3.5, 5.7], [1.3, 3.5, 5.7]], look: { 2: { head: 'round' } }, door: { x: 5.6, paint: 'timM', leaf: 'glass', head: 'slab', lit: 1, steps: 'west', step: [['boots', 'E', 'timR']] }, dormers: [{ kind: 'box', x: 3.6, w: 2.2, mat: 'trimW', lights: 2 }], chimneys: [{ x: .8, w: 1.2, pots: 3 }] },
  { w: 8, stone: 'granW', fl: [1.2, 3.3, 2.9, 2.3], ridge: 13.8, pit: 1.25, rail: {}, heads: 'flat', skew: ['W', 'E'], quoins: 'E',
    rows: [[], [], [1.6], [1.6]], door: { x: 1.6, paint: 'timN', head: 'slab', lit: 1, fanLamp: 1, step: [['pail', 'E']] }, bays: [{ x: 5.3, w: 3.6, d: .9, kind: 'stone', mat: 'granW', from: 0, to: 2, roof: 'slate', look: { 1: { cat: 'prodO' } } }], gable: { x: 5.3, w: 4.4, top: 13.5, win: { n: 2, h: 1.5 }, disc: 1, discZ: 12 }, roof: { mat: 'slateG' }, chimneys: [{ x: .9, w: 1.5, pots: 4 }], skylights: [{ x: 1.9, n: 1.6, lit: 1 }], pipe: { x: 3 } }] };

const NAMES = Object.keys(ROWS).map(k => 'n2_row_' + k);
module.exports = { list: () => NAMES, match: (n) => /^n2_row_/.test(n) && !!ROWS[n.slice(7)], make: (n) => { const r = ROWS[n.slice(7)]; if (!r) throw Error('no row ' + n); return rowOf(n, r); }, rowOf, house, check, ROWS };
