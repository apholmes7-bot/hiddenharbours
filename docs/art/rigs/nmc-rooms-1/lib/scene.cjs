'use strict';
/* scene.cjs: a building's plan to pictures: the bare room, every loose piece, and the two together for the review sheets.
   A row is [key, e, n, face, options]. A key that starts with "appliance:" is a kitchen or washroom piece of appliance-kit, loaded
   unmodified and drawn in its own flat tones; it is named in the plan and is not baked again here. */
const fs = require('fs'), path = require('path'), vm = require('vm'), crypto = require('crypto');
const FH = require('../../shop-fittings-1/lib/host.cjs'), D = require('../../shop-fittings-1/lib/draw.cjs');
const HERE = path.resolve(__dirname, '..'), PLANS = path.join(HERE, 'plans');
const fronts = JSON.parse(fs.readFileSync(path.join(HERE, 'plan/fronts.json'), 'utf8'));
function load() { const files = [path.join(HERE, 'rooms.js')].concat(fs.existsSync(PLANS) ? fs.readdirSync(PLANS).filter((f) => f.endsWith('.js')).sort().map((f) => path.join(PLANS, f)) : []); const ctx = FH.load(files);
  vm.runInContext(FH.lf(path.join(FH.RIGS, 'appliance-kit/applianceIsoRig.js')), ctx, { filename: 'applianceIsoRig.js' });
  for (const k in fronts.ramps) if (!ctx.NmcStores.RAMP[k]) ctx.NmcStores.RAMP[k] = fronts.ramps[k]; return ctx; }   // the shopfronts' own paint
const APPDIR = { S: 0, E: 2, N: 4, W: 6 };
const appCache = new Map();
function appliance(ctx, name, face, opts) { const A = ctx.ApplianceIso, k = name + face + JSON.stringify(opts || {}); if (appCache.has(k)) return appCache.get(k); const px = A.render(name, APPDIR[face], opts || {}), im = { w: A.W, h: A.H, px: A.pivot.x, py: A.pivot.y, rgba: new Uint8Array(px) }; const t = D.trim(im); appCache.set(k, t); return t; }
/* the same options always give the same name */
function pieceName(key, o, face) { const q = Object.assign({}, o); delete q.id; delete q.z; const h = crypto.createHash('sha256').update(JSON.stringify(Object.keys(q).sort().map((k) => [k, q[k]]))).digest('hex').slice(0, 5); return ['sf', key, q.goods || q.trade || null, Object.keys(q).length ? h : null, face].filter(Boolean).join('_'); }
const pieces = new Map();
function piece(ctx, row) { const [key, , , face, o0] = row, o = o0 || {}, nm = pieceName(key, o, face); if (pieces.has(nm)) return pieces.get(nm); const { id, z, ...q } = o, C = ctx.ShopFittings.make(key, Object.assign({ face }, q)), im = D.trim(D.draw(ctx, [{ C, face }])), P = { name: nm, key, face, o: q, im, C, foot: C.foot }; pieces.set(nm, P); return P; }
const turned = (f, face) => face === 'E' || face === 'W' ? [f[1], f[0]] : f;
/* the plan's rows with their boxes in building metres */
function rowsOf(ctx, spec) { return spec.rows.map((r, i) => { const [key, e, n, face, o] = r, app = key.startsWith('appliance:'), nm = app ? key.slice(10) : key, f = app ? ctx.ApplianceIso.PROPS[nm].foot : ctx.ShopFittings.foot(key, o), [w, d] = turned(f, face), P = app ? { mount: 'ground', walk: 'solid', h: ({ toilet: 0.9, basin: 0.9, fridge: 1.7, cookStove: 0.95 })[nm] || 0.95 } : ctx.ShopFittings.PIECES[key];
  return { i, key, e, n, z: (o && o.z) || 0, face, o: o || {}, w, d, app, mount: P.mount, walk: app && o && o.kept && /toilet|basin/.test(nm) ? 'behind' : P.walk, big: !!P.big || !!(o && o.big), h: app ? P.h : ctx.ShopFittings.height(key, o), box: P.mount === 'wall' ? [e - w / 2, e + w / 2, n - (face === 'S' ? d : d / 2), n] : [e - w / 2, e + w / 2, n - d / 2, n + d / 2], row: r }; }); }
function bare(ctx, spec) { const f = fronts[spec.front || spec.id] || spec.frontData, C = ctx.NmcRooms.shell(spec, f); return D.trim(D.draw(ctx, [{ C }])); }
/* everything in place on one canvas, painter's order by the south edge, as the game sorts (wall pieces by their wall, table pieces with what holds them) */
function compose(ctx, spec, o) { o = o || {}; const f = fronts[spec.front || spec.id] || spec.frontData, room = bare(ctx, spec), pad = 8, up = 40, im = { w: room.w + pad * 2, h: room.h + pad + up, px: room.px + pad, py: room.py + up, rgba: new Uint8Array((room.w + pad * 2) * (room.h + pad + up) * 4) };
  D.blit(im, room, pad, up, 1); const base = o.state === 'closed' && spec.closed ? Object.assign({}, spec, { rows: spec.rows.filter((q, i) => !(spec.closedHide || []).includes(i)).concat(spec.closed) }) : o.state === 'festive' && spec.festive ? Object.assign({}, spec, { rows: spec.rows.concat(spec.festive) }) : spec; const list = rowsOf(ctx, base).filter((r) => !(o.skip && o.skip(r))).map((r) => ({ r, sort: r.walk === 'on' ? 1e6 + r.n : r.mount === 'wall' ? r.n - 0.01 : r.mount === 'table' ? r.n - r.d / 2 - 0.5 : r.mount === 'hang' ? r.n - 0.6 : r.mount === 'over' ? r.n - r.d / 2 - 0.62 : r.n - r.d / 2, pic: r.app ? appliance(ctx, r.key.slice(10), r.face, r.o.opts) : piece(ctx, r.row).im }));
  for (const p of o.people || []) list.push({ r: { e: p.e, n: p.n, z: 0 }, sort: p.n - 0.1, pic: p.pic });
  list.sort((a, b) => b.sort - a.sort); for (const { r, pic } of list) { const x = Math.round(im.px + D.X(r.e)) - pic.px, y = Math.round(im.py + D.Y(r.n, f.floor + (r.z || 0))) - pic.py; D.blit(im, pic, x, y, 1); }
  return im; }
module.exports = { HERE, FH, D, fronts, load, piece, pieceName, rowsOf, bare, compose, appliance, turned, pieces };
