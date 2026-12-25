'use strict';
/* The main port city's streets, walks and paths as a road floor network, in the region's own metres (x east, y north).
     node tools/finnigans-landing/network.cjs
     node tools/nmc-roads/bake-chunks.cjs Assets/StreamingAssets/RoadFloor/FinnigansLanding --network Assets/_Project/Data/Terrain/FinnigansLandingRoads/FinnigansLandingRoadNetwork.json --window 5
   The kit's plan is the source (docs/art/rigs/main-port-city-kit/scene/plan.cjs); its order is kept, since a route's pattern follows its index.
   The two road bridges are not here: their decks are drawn pieces, and the streets stop at their feet. */
const fs = require('fs'), path = require('path'), ROOT = path.resolve(__dirname, '../..'), OUT = process.argv[2] || path.join(ROOT, 'Assets/_Project/Data/Terrain/FinnigansLandingRoads');
const plan = require(path.join(ROOT, 'docs/art/rigs/main-port-city-kit/scene/plan.cjs')).region, at = ([x, y]) => [+(x - 420).toFixed(3), +(98 - y).toFixed(3)];
const PRE = { town: 'road', route: 'road', paved: 'road', street: 'road', lane: 'lane', walk: 'walk', footpath: 'path', boardwalk: 'boardwalk' };
/* what a wheeled thing may use: the carriageways and the lanes, never a walk, a path or a yard's paving */
/* slab paving is laid to a straight edge: a ragged one carries the middle past the slab's own width, and slivers of a second slab show there as dashes */
const routes = plan.routes.map(({ id, cls, pts, group, ...r }) => { const o = { id: `${PRE[cls]}.${id.replace('finnigans.', 'finnigans_')}`, cls, ...r }; if (cls === 'walk' && o.surf === 'slab') o.rag = 0; if (group !== undefined) o.group = group; o.pts = pts.map(at); return o; });
/* two trodden ways of our own, after the kit's: along the Point from the end of its bay path to the crossing, and up from the crossing to the main street */
const own = (id, pts) => routes.push({ id: 'path.finnigans_' + id, cls: 'footpath', surf: 'shell', w: 1.4, pts: pts.map(at) });
own('crossing_point', [[-34.6, 333.8], [-24, 336], [-8, 334.5], [8, 330], [20, 321.5], [28, 312.5]]); own('crossing_city', [[28, 246.5], [29.5, 238], [32.5, 229], [35, 223.4]]);
if (new Set(routes.map(r => r.id)).size !== routes.length) throw new Error('two routes share an id');
const doc = { schema: 'hidden-harbours/finnigans-road-network@1', what: 'streets, lanes, walks and paths in the region\'s own metres', source: 'tools/finnigans-landing/network.cjs over docs/art/rigs/main-port-city-kit/scene/plan.cjs', frame: { origin: { x: -640, y: 360 }, grid: { w: 160, h: 90 } }, routes };
fs.mkdirSync(OUT, { recursive: true });
fs.writeFileSync(path.join(OUT, 'FinnigansLandingRoadNetwork.json'), JSON.stringify(doc, null, 0).replace(/\{"id"/g, '\n{"id"') + '\n'); console.log(routes.length + ' routes');
