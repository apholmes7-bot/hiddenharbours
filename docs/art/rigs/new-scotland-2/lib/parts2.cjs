'use strict';
/* The parts in which the city can be built, and to which of them a thing belongs. The ground goes in only twice: the hill's with part 1, with every wall, street and stair on it, and the yard's with the yard. After that a part
   is houses and what stands round them, on streets that are there already: so no wall, stair or lamp waits for another part's street. Used by lib/lists.cjs and checks/art2.cjs. */
const P = require('../ground/places2.cjs');
const PARTS = [
  ['harbour', 'today\'s harbour, as it is', 'the finished region; nothing of this kit in it'],
  ['hill', 'the hill and its tram', 'the ground of both regions, but for the yard\'s, with all terrace walls, streets, stairs and the brook; the tram with its two stations and both cars, the tea room at Halfway, the look-out. Today\'s houses stand among the new walls; today\'s spruce grows on the plots until their houses come'],
  ['warehouses', 'the warehouse row', 'seven warehouses, the lane behind, the iron bridges; the oil store on the quay'],
  ['offices', 'Office Street and the garden', 'seven houses, the time ball, the garden over them'],
  ['rows', 'the rows east of the tram, and the gaps in today\'s streets', 'Rope Row, Middle Row, Long Row, Back Row, with their lamps, gardens and washing'],
  ['works', 'the works by the brook', 'five small sheds and their yards'],
  ['yard', 'the great yard', 'the yard\'s own piece of ground with its wall moved out; the slip and its ship, four shops, the big crane'],
  ['high_street', 'High Street and the crescent', 'shops, library, concert hall, hospital, the park; the lamps of Quarry Road, which makes it a street for lorries'],
  ['church_street', 'Church Street', 'the school, two churches, five rows'],
  ['top', 'Upper Row, Top Row and the allotments', 'the last rows under the wood'],
  ['quarry', 'the quarry', 'office, saw shed, derrick; the road is there already']], ORDER = PARTS.map(p => p[0]);
/* the line between the two pieces of ground: south of it and east of x 230 is the yard's. Along it nothing of today's ground is changed (checks/art2.cjs looks) */
const YARD = { x: 230, y: 61, what: 'south of y 61 and east of x 230' }, inYard = (x, y) => x > YARD.x && y < YARD.y;
const between = (v, a, b) => v >= a && v <= b;
/* a place on the map: whose street is it? */
const partAt = (x, y) => between(x, 187.8, 204.2) && y > 104 && y < 418 || between(x, 140, 189) && between(y, 239, 262) /* Halfway and the old bench */ || between(x, 202, 207.8) && between(y, 261, 268) /* its stop */ || between(x, 140, 216) && between(y, 395.6, 418) /* the look-out */ || x < -160 && y > 262 /* the sea walk */ ? 'hill'
  : y < 92 && x > 318 ? 'yard' : between(y, 50, 142) && between(x, 104, 320) ? 'warehouses' : between(y, 92, 180) && between(x, 326, 452) ? 'works' : between(y, 142, 239) && between(x, 100, 189.7) ? 'offices' : x >= 340 ? (y < 299 && !between(x, 372, 446) || y < 286 ? 'high_street' : 'quarry') /* Quarry Road */
  : y < 286 ? 'rows' : y < 319 || between(x, 106, 172) && y < 346 || x < -60 && y < 346 ? 'high_street' : y < 351 ? 'church_street' : 'top';
const GROUP = { tram: 'hill', infill: 'rows', library: 'high_street', concert_hall: 'high_street', hospital: 'high_street', crescent: 'high_street', school: 'church_street', church_spire: 'church_street', church_round: 'church_street', garden: 'offices', back: 'rows', rope: 'rows', middle: 'rows', long: 'rows', high: 'high_street', church: 'church_street', upper: 'top', top: 'top' };
const LOT = Object.fromEntries(P.lots.map(l => { const n = l.id.slice(8); return [l.id, GROUP[l.group] || GROUP[n] || GROUP[n.replace(/_[a-z]$/, '')] || l.group]; }));
const STREET = { 'Office Street': 'offices', 'Garden Walk': 'offices', 'Warehouse Lane': 'warehouses', 'Rope Row': 'rows', 'Middle Row': 'rows', 'Long Row': 'rows', 'Back Row': 'rows', 'Tram Street': 'hill', 'Tram Street, upper': 'hill', 'the closes': 'hill', 'the closes, upper': 'hill', 'the ways to the doors in the walls': 'hill', 'the Long Stair': 'hill', 'the paths under the hill': 'hill', 'today\'s streets': 'hill', 'the cargo quay': 'hill', 'the tea room': 'hill', 'High Street': 'high_street', 'the crescent': 'high_street', 'Quarry Road': 'high_street', 'Church Street': 'church_street', 'Upper Row': 'top', 'Top Row and the look-out': null /* by its place */, 'the great yard': 'yard', 'the works quarter': 'works', 'the quarry': 'quarry' };
/* what is part of the ground itself comes with it, wherever it stands */
const GROUND = /^n2_(wall_|flight|closegate|parapet|steprail|sheave|bollard|culvert|fall$|riffle|bridge_ropewalk|footbridge|wind_plate|tram_(green|red))/;
const partOf = (i) => i.lot ? LOT[i.lot] : i.lamp ? STREET[i.street] || partAt(i.x, i.y) : GROUND.test(i.c) && !inYard(i.x, i.y) ? 'hill' : /^n2_sign_arm/.test(i.c) ? 'high_street' : partAt(i.x, i.y);
/* ---- when a thing of today gives way: with the hill if a wall, a street, a stair or the brook needs its place; else with the house, the garden or the yard that comes there. Till then today's spruce stands on the plots.
   why, reason: from lib/scene.cjs */
const partGone = (i, why, reason) => { if (inYard(i.x, i.y)) return 'yard'; const [k, id] = ((why === 'near' && reason(i.x, i.y)) || why).split(':'); return k === 'lot' ? LOT[id] : k === 'part' ? id : k === 'way' ? /warehouse/.test(id) ? 'warehouses' : 'hill' : k === 'near' || k === 'bed' ? partAt(i.x, i.y) : k === 'row yard' ? 'warehouses' : 'hill'; };
/* ---- a way (lib/ground2.cjs): yards, courts and paths to a door come with their houses, streets and stairs with the hill */
const wayPart = (q) => { const n = q.id.slice(4), a = q.pts[0], b = q.pts[q.pts.length - 1], m = q.pts.length === 2 ? [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2] : q.pts[q.pts.length >> 1]; return /^ware_/.test(n) ? 'warehouses' : /^slip_/.test(n) ? 'yard' : /^office_/.test(n) ? 'offices' : /^quarry_floor|^corner_loading/.test(n) ? 'quarry' : /^works/.test(n) ? 'works' : /^(civic_court|crescent|park|hospital)/.test(n) ? 'high_street' : /^(school|round_church)/.test(n) ? 'church_street' : inYard(...m) ? 'yard' : 'hill'; };
/* ---- people: by their work, or by the place */
const WORK = [[/^yard gangs/, 'yard'], [/stone lorry/, 'quarry'], [/^pupils/, 'church_street'], [/^market/, 'harbour'], [/^(ferry people|pensioners|a lone fiddler)/, 'hill'], [/^clerks|late clerk|captains/, 'offices'], [/^allotment/, 'top']];
const partOfPerson = (w) => { const m = WORK.find(q => q[0].test(w.who)); return m ? m[1] : partAt(...w.at); };
/* what is only somebody's place at one moment in the pictures, and not where he lives: people, animals, cars, both trams */
const MOMENT = /^([pqv]_|b_|n2_(p_|cat_|pigeons|gulls?_|lorry|tram_(green|red)|hospital_ambulance))/;
module.exports = { PARTS, ORDER, YARD, inYard, partAt, partOf, partGone, wayPart, partOfPerson, LOT, STREET, GROUND, MOMENT };
