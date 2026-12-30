'use strict';
/* extract.cjs: reads what stands on St Peters from the game's own files and writes data/st-peters.json. Nothing is typed in.
     node docs/art/rigs/island-map-1/tools/extract.cjs
   Places and outlines come from the scene and its prefabs (a building's outline is the hull of its own wall colliders; one
   without any takes its picture's side file: footprint and facing). Ways, brooks and ponds come from the terrain plan; the
   village's streets come from the village plan, and only where the painted ground carries them. All in world units. */
const fs = require('fs'), path = require('path'), crypto = require('crypto'), { KIT, ROOT, png } = require('../lib/kit.cjs'), { TERRAIN } = require('../lib/ground.cjs');
const A = path.join(ROOT, 'Assets/_Project'), txt = f => fs.readFileSync(f, 'utf8').replace(/\r/g, ''), r2 = v => Math.round(v * 100) / 100, NS = 0.6428;
const guid = new Map(); (function walk(d) { for (const f of fs.readdirSync(d, { withFileTypes: true })) { const p = path.join(d, f.name); if (f.isDirectory()) walk(p); else if (/\.(png|prefab)\.meta$/.test(f.name)) { const m = /guid: (\w+)/.exec(txt(p)); if (m) guid.set(m[1], p.slice(0, -5)); } } })(A);

function parse(file) { const parts = txt(file).split(/\n--- !u!(\d+) &(-?\d+)(?: stripped)?\n/), go = new Map(), tr = new Map(), by = new Map(), hit = [], spr = new Map(), pre = [], g = (r, b) => (r.exec(b) || [])[1];
  for (let i = 1; i + 2 <= parts.length; i += 3) { const k = parts[i], id = parts[i + 1], b = parts[i + 2] || '', me = g(/m_GameObject: \{fileID: (-?\d+)/, b);
    if (k === '1') go.set(id, { name: g(/m_Name: (.*)/, b) || '', on: g(/m_IsActive: (\d)/, b) !== '0' });
    else if (k === '4') { const p = /m_LocalPosition: \{x: ([^,]+), y: ([^,]+)/.exec(b); tr.set(id, { go: me, p: p ? [+p[1], +p[2]] : [0, 0], f: g(/m_Father: \{fileID: (-?\d+)/, b) }); if (me) by.set(me, id); }
    else if (k === '212') { const s = /m_Sprite: \{fileID: (-?\d+), guid: (\w+)/.exec(b); if (s) spr.set(me, [s[1], s[2]]); }
    else if (k === '60') hit.push([me, [...b.matchAll(/- \{x: ([-\d.e]+), y: ([-\d.e]+)\}/g)].map(q => [+q[1], +q[2]])]);
    else if (k === '61') { const s = /\n  m_Size: \{x: ([^,]+), y: ([^}]+)/.exec(b), o = /m_Offset: \{x: ([^,]+), y: ([^}]+)/.exec(b); if (s) hit.push([me, [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(q => [+o[1] + q[0] * s[1] / 2, +o[2] + q[1] * s[2] / 2])]); }
    else if (k === '1001') { const v = q => (new RegExp('propertyPath: ' + q.replace(/\./g, '\\.') + '\\n\\s+value: (.*)').exec(b) || [])[1]; pre.push({ name: v('m_Name') || '', p: [+(v('m_LocalPosition.x') || 0), +(v('m_LocalPosition.y') || 0)], f: g(/m_TransformParent: \{fileID: (-?\d+)/, b), src: guid.get(g(/m_SourcePrefab: \{fileID: \d+, guid: (\w+)/, b)) }); } }
  const where = t => { let x = 0, y = 0, on = true; const n = []; while (tr.has(t)) { const a = tr.get(t), q = go.get(a.go) || { name: '?', on: true }; x += a.p[0]; y += a.p[1]; n.unshift(q.name); on = on && q.on; t = a.f; } return { x, y, path: n.join('/'), on }; };
  return { go, tr, by, hit, spr, pre, where }; }
const hull = P => { P = P.slice().sort((a, b) => a[0] - b[0] || a[1] - b[1]); const c = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]), half = L => { const h = []; for (const p of L) { while (h.length > 1 && c(h[h.length - 2], h[h.length - 1], p) <= 0.01) h.pop(); h.push(p); } h.pop(); return h; }; return half(P).concat(half(P.slice().reverse())).map(p => p.map(r2)); };

const S = parse(path.join(A, 'Scenes/StPeters.unity')), objs = [];
for (const [id, t] of S.tr) if (t.go) { const w = S.where(id); if (w.on) objs.push(Object.assign(w, { go: t.go })); }
const find = p => objs.find(o => o.path === p);
/* wall colliders under one object: its own, or those of a child called Walls */
function walls(D, at, name) { const P = []; for (const [g, pts] of D.hit) { const t = D.by.get(g), w = D.where(t); if (w.path === name || w.path === name + '/Walls') pts.forEach(p => P.push([p[0] + w.x + at[0], p[1] + w.y + at[1]])); } return P; }
function side(o) { const [fid, gd] = S.spr.get(o.go), f = guid.get(gd), j = JSON.parse(txt(f.replace(/\.png$/, '.json'))), re = /name: (\S+)\n\s+rect:[\s\S]*?internalID: (-?\d+)/g, t = txt(f + '.meta'); let m, cell = 0; while ((m = re.exec(t))) if (m[2] === fid) cell = +/_d(\d)/.exec(m[1])[1];
  const a = cell * Math.PI / 4, w = j.footprintWd / 2, l = j.footprintLn / 2; return { cell, pts: [[-w, -l], [w, -l], [w, l], [-w, l]].map(([x, y]) => [o.x + x * Math.cos(a) + y * Math.sin(a), o.y + (y * Math.cos(a) - x * Math.sin(a)) * NS]) }; }
/* [our id, where it hangs in the scene or its prefab instance, the name on the map] */
const LIST = [
  ['school', 'IslandVillage/school', 'School'], ['general_store', 'IslandShops/generalStore', "LeBlanc's Store"], ['post_office', 'IslandShops/postOffice', 'Post office'], ['tavern', '>tavern', 'Tavern'], ['island_hall', 'StPetersHallSquare/island_hall', 'Island hall'],
  ['ginny_cottage', 'GinnyPlot/sageCottage', "Aunt Ginny's"], ['ginny_woodshed', 'GinnyPlot/woodshed'], ['ginny_net_store', 'GinnyPlot/netStore'], ['ginny_lean_to', 'GinnyPlot/leanTo'],
  ['harbour_gable', 'IslandVillage/harbourGable', 'Harbour gable'], ['sage_cottage', 'IslandVillage/sageCottage', 'Sage cottage'], ['cream_saltbox', 'IslandVillage/creamSaltbox', 'Cream saltbox'], ['white_gable', 'IslandVillage/whiteGable', 'White gable'], ['red_saltbox', 'IslandVillage/redSaltbox', 'Red saltbox'], ['white_farmhouse', 'IslandVillage/whiteFarmhouse', 'White farmhouse'],
  ['basil_house', '>basil_house', "Basil's"], ['net_loft_west', '>net_loft', 'Net loft'], ['tavern_woodshed', '>woodshed'], ['smokehouse', '>smokehouse', 'Smokehouse'], ['privy', '>privy'], ['henhouse', '>henhouse'],
  ['cannery', 'StPetersCannery', 'Old cannery'], ['net_loft_east', 'StPetersKeyScenes/keyscene.stp_east_end/structure.stp_net_loft', 'Net loft'], ['net_shed', 'StPetersKeyScenes/keyscene.stp_east_end/structure.stp_net_shed', 'Net shed'], ['bait_store', 'StPetersKeyScenes/keyscene.stp_landing/structure.stp_bait_store', 'Bait store'], ['fuel_shed', '>fuel_shed', 'Fuel shed'],
  ['light_tower', '>Tower', 'North-East Light'], ['keepers_house', '>KeepersHouse', "Keeper's house"], ['light_shed', 'StPetersLightStation/lightstation.stp_ne_light/Shed'], ['whelps_cottage', 'StPetersKeepers/OdileMarchandCottage', "Odile's cottage"],
];
const cachePre = new Map(), buildings = [];
for (const [id, p, name] of LIST) { let at, P, from; if (p[0] === '>') { const q = S.pre.find(z => z.name === p.slice(1)); const w = q.f && q.f !== '0' ? S.where(q.f) : { x: 0, y: 0 }; at = [w.x + q.p[0], w.y + q.p[1]]; if (!cachePre.has(q.src)) { const D = parse(q.src); for (const t of D.tr.values()) if (!D.tr.has(t.f)) t.p = [0, 0]; cachePre.set(q.src, D); } const D = cachePre.get(q.src), root = [...D.tr.values()].find(t => !D.tr.has(t.f)), nm = D.go.get(root.go).name;
    P = walls(D, at, nm); if (!P.length) for (const [g, pts] of D.hit) { const w2 = D.where(D.by.get(g)); if (w2.path.split('/').length <= 3 && !/Run|Furn/.test(w2.path)) pts.forEach(v => P.push([v[0] + w2.x + at[0], v[1] + w2.y + at[1]])); } from = 'prefab colliders'; }
  else { const o = find(p); if (!o) throw new Error('not in the scene: ' + p); at = [o.x, o.y]; P = walls(S, [0, 0], p); from = 'scene colliders'; if (!P.length) { const s = side(o); P = s.pts; from = 'picture side file, cell ' + s.cell; } }
  if (!P.length) { console.log('no outline: ' + id); continue; } buildings.push({ id, name: name || null, at: at.map(r2), outline: hull(P), from, scene: p.replace('>', 'prefab ') }); }

const spots = {}; for (const n of ['NedsLetter', 'StPetersDisembark', 'Player', 'PassageToNineMileCreek']) { const o = find(n); spots[n] = [o.x, o.y].map(r2); } spots.SlipDory = S.pre.find(q => q.name === 'SlipDory').p.map(r2);

/* the wharf's two decks, from their contracts */
const deck = f => { const s = JSON.parse(txt(path.join(A, 'Art/Sprites/StPeters/SetPieces', f))).surface; return [s.x, s.y, s.x + s.width, s.y + s.depth].map(r2); };
const wharf = { decks: [deck('stpLandingDeck.contract.json'), deck('stpLandingDeckExtension.contract.json')] };
const list = re => objs.filter(o => re.test(o.path)).map(o => ({ n: o.path.split('/').pop(), at: [r2(o.x), r2(o.y)] })).sort((a, b) => a.at[0] - b.at[0] || a.at[1] - b.at[1]);
const trees = list(/^IslandWoods\/[^/]+$/).map(t => [t.n.replace(/_\d+$/, ''), ...t.at]), clamHoles = list(/^ClamHoles\/ClamHole$/).map(t => t.at);
const buoys = S.pre.filter(q => /^NavMark/.test(q.name)).map(q => ({ id: q.name.replace('NavMark_', ''), at: q.p.map(r2) })).sort((a, b) => a.id < b.id ? -1 : 1);
const fences = {}; for (const o of objs) { const m = /^Yards\/(\w+)\/(splitRail|picketPanel|stoneWall|postRail|wireFence|\w*Fence\w*|\w*[rR]ail\w*)_(\d+)$/.exec(o.path); if (m) (fences[m[1]] = fences[m[1]] || []).push([+m[3], r2(o.x), r2(o.y)]); } for (const k in fences) fences[k] = fences[k].sort((a, b) => a[0] - b[0]).map(q => q.slice(1));

/* the terrain plan: ways, brooks, ponds, coasts by name */
const PL = path.join(TERRAIN, 'StPetersPlan'), one = (t, k) => (new RegExp('\\n  ' + k + ': (.*)').exec(t) || [])[1], unq = s => (s || '').replace(/^'|'$/g, '').replace(/''/g, "'"), arr = (t, k) => { const m = new RegExp('\\n  ' + k + ':\\n((?:  - .*\\n?)+)').exec(t); return m ? [...m[1].matchAll(/x: ([-\d.]+), y: ([-\d.]+)/g)].map(q => [r2(+q[1]), r2(+q[2])]) : []; };
const src = JSON.parse(txt(path.join(TERRAIN, 'StPetersPlan.sources.json'))), ways = [], brooks = [], ponds = [], coasts = [];
for (const f of fs.readdirSync(PL).filter(q => /\.asset$/.test(q))) { const t = txt(path.join(PL, f)), id = one(t, 'Id'), name = unq(one(t, 'DisplayName'));
  if (/^Path_/.test(f)) { const pts = arr(t, 'Points'); if (pts.length) ways.push({ id, name, width: +one(t, 'Width') || 1, pts }); } if (/^Stream_/.test(f)) brooks.push({ id, name, pts: arr(t, 'Points'), out: arr(t, 'RunOut') }); if (/^Pond_/.test(f)) { const c = /x: ([-\d.]+), y: ([-\d.]+)/.exec(one(t, 'Centre') || one(t, 'Center')), q = /x: ([-\d.]+), y: ([-\d.]+)/.exec(one(t, 'Radii')); ponds.push({ id, name, at: [+c[1], +c[2]], radii: [+q[1], +q[2]] }); } if (/^Coast_/.test(f)) coasts.push({ id, name }); }
const L = src.lines; ways.push({ id: 'road.bar_head', name: 'Bar-head road', width: 4, pts: L['StPetersStarterSplat.VillageToBarHeadPath'].map(p => p.map(r2)) }, { id: 'road.slip', name: 'Slip road', width: 4, pts: L['StPetersStarterSplat.VillageToSlipPath'].map(p => p.map(r2)) });
/* streets: the village plan's, kept where the painted ground has a way or worn earth under at least half of their length */
const splat = Object.fromEntries('ABCDEF'.split('').map(c => [c, png.read(path.join(TERRAIN, 'StPetersSplat' + c + '.png'))])), paint = (slot, x, y) => { const p = splat['ABCDEF'[slot >> 2]], i = Math.floor((x + 380) * 2), j = Math.floor((260 - y) * 2); return p.v[(j * p.w + i) * 4 + (slot & 3)]; };
const V = JSON.parse(txt(path.join(ROOT, 'docs/art/rigs/st-peters-village-1/plan/st-peters-village-1.plan.json'))), streets = [], left = [];
for (const p of V.paths) { let n = 0, on = 0; for (let i = 0; i + 1 < p.pts.length; i++) { const [a, b] = [p.pts[i], p.pts[i + 1]], k = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1])); for (let q = 0; q <= k; q++) { n++; const x = a[0] + (b[0] - a[0]) * q / k, y = a[1] + (b[1] - a[1]) * q / k; if (Math.max(paint(20, x, y), paint(7, x, y), paint(3, x, y)) > 60) on++; } } (on / n >= 0.5 ? streets : left).push({ id: p.id.replace(/_l[a]ne$/, '_path'), width: p.widthMetres, painted: r2(on / n), pts: p.pts.map(q => q.map(r2)) }); }
/* every kind of painted ground at one spot, for the proof */
const sha = f => crypto.createHash('sha256').update(txt(f)).digest('hex');
const out = { note: 'Written by tools/extract.cjs from the game; do not edit by hand.', units: 'world units, one metre each; x east, y north', scene: 'Assets/_Project/Scenes/StPeters.unity', sceneSha256: sha(path.join(A, 'Scenes/StPeters.unity')), start: V.fixed.start, square: V.square.heart.poly, spots, buildings, notStanding: V.buildings.filter(b => !b.stays && !buildings.some(q => q.id === b.id || (b.id === 'net_loft' && q.id === 'net_loft_west'))).map(b => ({ id: b.id, name: b.name })), wharf, ways, streets, streetsLeftOut: left.map(q => ({ id: q.id, painted: q.painted })), brooks, ponds, coasts, trees, clamHoles, buoys, fences };
fs.writeFileSync(process.argv[2] || path.join(KIT, 'data/st-peters.json'), JSON.stringify(out, null, 1).replace(/\[\s+([-\d.]+),\s+([-\d.]+)\s+\]/g, '[$1, $2]').replace(/\[\s+("\w+"),\s+([-\d.]+),\s+([-\d.]+)\s+\]/g, '[$1, $2, $3]') + '\n');
console.log(buildings.length + ' buildings, ' + trees.length + ' trees, ' + ways.length + ' ways, ' + streets.length + ' streets (' + left.length + ' left out), ' + clamHoles.length + ' clam holes');