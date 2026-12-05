'use strict';
/* plan.cjs: what the two scenes' records ask for, as bake variants. One variant is one picture: a kind, its options and its
   facing. Pieces that share all three share a sprite. Node built-ins only. */
const path = require('path'), crypto = require('crypto');
const { ROOT } = require('./host.cjs'), { read } = require('./keySceneRecord.cjs');
const SCENES = [
  { key: 'nmcMainStreet', id: 'keyscene.nmc_main_street', asset: 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_main_street.asset', title: 'Main street' },
  { key: 'nmcPlaza', id: 'keyscene.nmc_plaza', asset: 'Assets/_Project/Data/KeyScenes/KeyScene_nmc_plaza.asset', title: 'The plaza' },
];
const OUT_DIR = 'Assets/_Project/Art/Sprites/NineMileCreek/Town';
/* the bake sky every Nine Mile Creek sheet uses, and the night the lit pictures are drawn under */
const DAY = { time: 14, cloud: 0.1, wind: 0.3 }, NIGHT = { time: 22.5, cloud: 0.05 };
/* a kit's family is its first token (docs/design/nmc-key-scenes/README.md) */
const family = (kit) => String(kit).split(/[ .,(]/)[0];
/* families another route draws: the road fleet's meshes and the house kits. This bake leaves them alone. */
const OTHER = {
  VehicleIso: 'the road fleet (Vehicles module meshes, docs/art/rigs/dually-iso-kit)', VanIso: 'the road fleet (docs/art/rigs/road-fleet-kit/hightop-van)',
  TrailerIso: 'the road fleet (docs/art/rigs/road-fleet-kit/trailers)', AeroSemiIso: 'the road fleet (docs/art/rigs/road-fleet-kit/semi-aero)',
  WalkupIso: 'the multi-unit house kit (docs/art/rigs/multiunit-kit/walkup)', RowhouseIso: 'the multi-unit house kit (docs/art/rigs/multiunit-kit/rowhouse)',
  ManorIso: 'the village houses kit (docs/art/rigs/village-return/houses-kit)',
};
const NATIVE_STORES = { NmcMainStreet: true, NmcShoreEstates: true };
const rigOptions = (p) => { const o = {}; for (const k of Object.keys(p.options)) if (!k.startsWith('nmc.')) o[k] = p.options[k]; return o; };
/* the owner's rule: every shop sign sits under gooseneck lamps. A storefront bay (by.s) draws them when s.goose is set. */
function withSignLamps(opts) { const o = JSON.parse(JSON.stringify(opts));
  for (const k of ['bays', 'chamBays', 'chamWBays', 'east', 'west']) if (Array.isArray(o[k])) for (const by of o[k]) if (by && by.s && typeof by.s === 'object') by.s.goose = true;
  return o; }
const stable = (v) => Array.isArray(v) ? '[' + v.map(stable).join(',') + ']' : v && typeof v === 'object' ? '{' + Object.keys(v).sort().map(k => JSON.stringify(k) + ':' + stable(v[k])).join(',') + '}' : JSON.stringify(v);
function route(ctx, p) { const fam = family(p.kit), NS = ctx.NmcStores, SP = ctx.NmcSetPieces, TP = ctx.NmcTownProps;
  if (OTHER[fam]) return { route: 'other', why: OTHER[fam] };
  /* the shared set pieces (bench, boardwalk lamp, picnic table, chandlery) keep the one copy the shared kit bakes: none is baked here */
  if (fam === 'NmcSetPieces') return SP.PIECES[p.piece] ? { route: 'other', why: 'the shared set pieces kit (docs/art/rigs/nmc-set-pieces-kit, its own sheet SetPiece_' + p.piece + '): one copy, not baked again here' } : { route: 'missing', why: 'NmcSetPieces has no piece ' + p.piece };
  if (fam === 'NmcStores' && (p.piece === 'grocery' || p.piece === 'lumber')) return { route: 'stores', kind: p.piece, source: 'plaza-stores/nmcStores.js ' + NS.revision + ', sign lamps by nmcTownProps.js' };
  if (NATIVE_STORES[fam] && NS.B[p.piece]) return { route: 'stores', kind: p.piece, source: (fam === 'NmcMainStreet' ? 'main-street/nmcMainStreet.js ' + ctx.NmcMainStreet.revision : 'south-shore/nmcShoreEstates.js ' + ctx.NmcShoreEstates.revision) };
  if (NS.B[TP.prefix + p.piece]) return { route: 'stores', kind: TP.prefix + p.piece, source: 'nmc-main-street-plaza-kit/nmcTownProps.js ' + TP.revision + ' (the record names ' + fam + ', whose props file was not delivered)' };
  return { route: 'missing', why: 'no kit in the repository draws ' + fam + ' ' + p.piece }; }
/* -> { scenes: [{ ...scene, record, rows: [{ piece, route, variant }] }], variants: Map name -> { name, route, kind, piece, opts, optsBefore, dir, users: [ids] } } */
function plan(ctx) { const variants = new Map(), scenes = [];
  for (const sc of SCENES) { const record = read(path.join(ROOT, sc.asset)), rows = [];
    for (const p of record.pieces) { const r = route(ctx, p); if (r.route !== 'stores') { rows.push({ piece: p, route: r }); continue; }
      const before = rigOptions(p), opts = p.piece === 'msBlock' ? withSignLamps(before) : before, key = r.kind + '|' + stable(opts) + '|' + p.dir;
      const name = p.piece + '_' + crypto.createHash('sha1').update(key).digest('hex').slice(0, 6);
      let v = variants.get(name); if (!v) { v = { name, route: r.route, kind: r.kind, source: r.source, piece: p.piece, opts, optsBefore: before, dir: p.dir, users: [], scenes: new Set() }; variants.set(name, v); }
      v.users.push(p.id); v.scenes.add(sc.key); rows.push({ piece: p, route: r, variant: name }); }
    scenes.push(Object.assign({}, sc, { record, rows })); }
  return { scenes, variants }; }
module.exports = { SCENES, OUT_DIR, DAY, NIGHT, family, plan, withSignLamps, stable, rigOptions };
