'use strict';
/* catalogue.cjs: every piece the kit bakes, with its size in metres, its ground point, its layer and its data row.
   One list, read by bake.cjs, checks/check-kit.cjs and review/contact-sheet.cjs. */
const Pc = require('../yardLanePieces.cjs');

/* the picture's file is YardLane_<name>.png; its Def PropPiece_YardLane_<name>.asset unless it belongs to a run Def */
const SPRITE_DIR = 'Assets/_Project/Art/Sprites/Yard/YardAndLane';
const DATA_DIR = 'Assets/_Project/Data/PropPieces/YardAndLane';

const rows = [];
const add = (name, fam, layer, size, anchor, display, extra) => rows.push(Object.assign({ name, fam, layer, size, anchor, display, draw: (Pc[fam] || {})[name] }, extra || {}));
const SQ1 = { e: 1, n: 1, h: 0 }, SQ3 = { e: 3, n: 3, h: 0 };
const FPA = 'the module centre on the ground (the path’s centre line)';
const ARMS = { N: 'north', E: 'east', S: 'south', W: 'west' };
const armWords = (a) => a.split('').map(c => ARMS[c]).join(', ');

// ---- flagstone footpath ----
add('flagPathEW', 'FLAG', 'floor', SQ1, FPA, 'Flagstone path', { run: 'ew', runDef: 'flagPath' });
add('flagPathNS', 'FLAG', 'floor', SQ1, FPA, 'Flagstone path', { run: 'ns', runDef: 'flagPath' });
for (const k of ['CornerNE', 'CornerSE', 'CornerSW', 'CornerNW', 'TeeN', 'TeeE', 'TeeS', 'TeeW', 'EndN', 'EndE', 'EndS', 'EndW', 'Cross']) {
  const arms = Pc.FLAG['flagPath' + k].arms, kind = k.startsWith('Corner') ? 'corner' : k.startsWith('Tee') ? 'tee' : k.startsWith('End') ? 'end' : 'cross';
  add('flagPath' + k, 'FLAG', 'floor', SQ1, 'the junction’s centre on the ground (where the centre lines meet)',
    { corner: 'Flagstone path corner', tee: 'Flagstone path junction', end: 'Flagstone path end', cross: 'Flagstone path crossing' }[kind], { arms, note: 'opens ' + armWords(arms) });
}
// ---- gravel lane ----
add('laneEW', 'LANE', 'floor', SQ3, 'the module centre on the ground (the lane’s centre line)', 'Gravel lane', { run: 'ew', runDef: 'lane' });
add('laneNS', 'LANE', 'floor', SQ3, 'the module centre on the ground (the lane’s centre line)', 'Gravel lane', { run: 'ns', runDef: 'lane' });
for (const k of ['BendNE', 'BendSE', 'BendSW', 'BendNW', 'TeeN', 'TeeE', 'TeeS', 'TeeW', 'EndN', 'EndE', 'EndS', 'EndW', 'Cross']) {
  const arms = Pc.LANE['lane' + k].arms, kind = k.slice(0, k.search(/[NESW]/));
  add('lane' + k, 'LANE', 'floor', SQ3, 'the junction’s centre on the ground (where the centre lines meet)',
    { Bend: 'Gravel lane bend', Tee: 'Gravel lane junction', End: 'Gravel lane end', Cross: 'Gravel lane crossing' }[kind], { arms, note: 'opens ' + armWords(arms) });
}
add('gravelPadNS', 'LANE', 'floor', { e: 3, n: 5, h: 0 }, 'the pad’s centre on the ground', 'Gravel parking pad', { note: '3 m across, 5 m north-south' });
add('gravelPadEW', 'LANE', 'floor', { e: 5, n: 3, h: 0 }, 'the pad’s centre on the ground', 'Gravel parking pad', { note: '5 m east-west, 3 m across' });
// ---- picket fence ----
const NSFENCE = ' (the picture leans its top west 10 px a metre of height, hinged at 0.5 m, so the rails stand over this point)';
add('picketEW', 'PICKET', 'raised', { e: 1, n: 0.08, h: 0.94 }, 'the bay’s middle on the fence line, at the ground (stands upright)', 'White picket fence', { run: 'ew', runDef: 'picket', block: 0.15 });
add('picketNS', 'PICKET', 'raised', { e: 0.08, n: 1, h: 0.94 }, 'the bay’s middle on the fence line, at the ground' + NSFENCE, 'White picket fence', { run: 'ns', runDef: 'picket', block: 0.15 });
add('picketPostBayEW', 'PICKET', 'raised', { e: 1, n: 0.14, h: 1.1 }, 'the bay’s middle on the fence line, at the ground, where its post stands (upright)', 'White picket fence', { run: 'ew', runDef: 'picketPostBay', block: 0.15 });
add('picketPostBayNS', 'PICKET', 'raised', { e: 0.14, n: 1, h: 1.1 }, 'the bay’s middle on the fence line, at the ground, where its post stands (the pickets lean as the north-south bay; the post stands upright)', 'White picket fence', { run: 'ns', runDef: 'picketPostBay', block: 0.15 });
add('picketPost', 'PICKET', 'raised', { e: 0.14, n: 0.14, h: 1.1 }, 'the post’s foot', 'White picket post', { note: 'every corner, end and gate post of the fence', collide: 0.14 });
add('picketGateEW', 'PICKET', 'raised', { e: 0.92, n: 0.08, h: 1.11 }, 'the leaf’s middle on the fence line, at the ground (1 m between the two posts’ centres)', 'White picket gate', { run: 'ew', runDef: 'picketGate' });
add('picketGateNS', 'PICKET', 'raised', { e: 0.08, n: 0.92, h: 1.11 }, 'the leaf’s middle on the fence line, at the ground' + NSFENCE, 'White picket gate', { run: 'ns', runDef: 'picketGate' });
// ---- hedges ----
for (const [kind, label] of [['hedge', 'Privet hedge'], ['hedgeLow', 'Low box hedge']]) {
  const { h, d } = Pc.HG[kind];
  add(kind + 'EW', 'HEDGE', 'raised', { e: 1, n: d, h }, 'the bay’s middle on the hedge line, at the ground (stands upright)', label, { run: 'ew', runDef: kind, block: d });
  add(kind + 'NS', 'HEDGE', 'raised', { e: d, n: 1, h }, 'the bay’s middle on the hedge line, at the ground (its top leans west 10 px a metre of height, hinged at the ground; east face showing)', label, { run: 'ns', runDef: kind, block: d });
  for (const [c, words] of [['CornerNE', 'runs north and east (a yard’s south-west corner)'], ['CornerSE', 'runs south and east (a yard’s north-west corner)'], ['CornerSW', 'runs south and west (a yard’s north-east corner)'], ['CornerNW', 'runs north and west (a yard’s south-east corner)']]) {
    const way = c[6] === 'N' ? 'north' : 'south';
    add(kind + c, 'HEDGE', 'raised', { e: d, n: 1 + d / 2, h }, 'half a metre ' + way + ' of the corner’s vertex (where the two hedge lines cross), at the ground: where the ' + way + 'ern arm’s first bay would stand', label + ' corner', { note: words + '; it draws the corner and the arm’s first metre, so the north-south run starts 1 m from the vertex' }); }
  add(kind + 'EndS', 'HEDGE', 'raised', { e: d, n: 0, h }, 'the end of the hedge line, at the ground', label + ' end', { note: 'a north-south hedge’s south end (its south face)' });
}
// ---- mailboxes for a north-south lane ----
for (const c of ['White', 'Black', 'Cedar']) for (const s of ['East', 'West'])
  add('mailbox' + s + c, 'MAIL', 'raised', { e: 0.5, n: 0.26, h: 1.44 }, 'the post’s foot', c + ' post box', { note: 'door to the ' + s.toLowerCase() + ' (a lane on that side)', collide: 0.12, shadow: true });
for (const s of ['East', 'West'])
  add('mailboxes' + s, 'MAIL', 'raised', { e: 0.5, n: 2.0, h: 1.48 }, 'the plank’s middle, at the ground between its two posts', 'Three post boxes on a plank', { note: 'doors to the ' + s.toLowerCase() + '; the plank runs north and south', collide: 0.12, shadow: true });

/* run Defs: one asset each, its pictures [east-west, north-south], 90 degrees apart, one bay's plan length */
const RUNS = [
  { key: 'flagPath', ew: 'flagPathEW', ns: 'flagPathNS', plan: 1, layer: 'floor', display: 'Flagstone path', id: 'proppiece.yard_flagstone_path', block: 0 },
  { key: 'lane', ew: 'laneEW', ns: 'laneNS', plan: 3, layer: 'floor', display: 'Gravel lane', id: 'proppiece.yard_gravel_lane', block: 0 },
  { key: 'picket', ew: 'picketEW', ns: 'picketNS', plan: 1, layer: 'raised', display: 'White picket fence', id: 'proppiece.yard_picket_fence', block: 0.15, height: 0.94 },
  { key: 'picketPostBay', ew: 'picketPostBayEW', ns: 'picketPostBayNS', plan: 1, layer: 'raised', display: 'White picket fence', id: 'proppiece.yard_picket_fence_post_bay', block: 0.15, height: 1.1 },
  { key: 'picketGate', ew: 'picketGateEW', ns: 'picketGateNS', plan: 1, layer: 'raised', display: 'White picket gate', id: 'proppiece.yard_picket_gate', block: 0, height: 1.11 },
  { key: 'hedge', ew: 'hedgeEW', ns: 'hedgeNS', plan: 1, layer: 'raised', display: 'Privet hedge', id: 'proppiece.yard_privet_hedge', block: 0.9, height: 1.5 },
  { key: 'hedgeLow', ew: 'hedgeLowEW', ns: 'hedgeLowNS', plan: 1, layer: 'raised', display: 'Low box hedge', id: 'proppiece.yard_box_hedge', block: 0.7, height: 1.0 },
];
const snake = (s) => s.replace(/([a-z0-9])([A-Z])/g, '$1_$2').replace(/([A-Z])([A-Z][a-z])/g, '$1_$2').toLowerCase();
const ID_OF = { flagPath: 'flagstone_path', lane: 'gravel_lane', gravelPad: 'gravel_pad', picket: 'picket', hedge: 'privet_hedge', hedgeLow: 'box_hedge', mailbox: 'mailbox', mailboxes: 'mailboxes' };
function singleId(name) {
  const m = name.match(/^(flagPath|lane|gravelPad|picket|hedgeLow|hedge|mailboxes|mailbox)(.*)$/); if (!m) throw new Error('no id for ' + name);
  return 'proppiece.yard_' + ID_OF[m[1]] + (m[2] ? '_' + snake(m[2]) : '');
}
for (const r of rows) { if (!r.runDef) r.id = singleId(r.name); r.sprite = `${SPRITE_DIR}/YardLane_${r.name}.png`; }
module.exports = { rows, RUNS, SPRITE_DIR, DATA_DIR, singleId };
