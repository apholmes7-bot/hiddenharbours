'use strict';
/* The front row: the shopping block (../frontages.cjs), the five landmarks (cityLandmarks.js) and two Nine Mile Creek buildings set
   beside them as the proof of scale. node front.cjs <outDir> [names...] */
const fs = require('fs'), path = require('path'), vm = require('vm');
const { RIGS, D, DAY, DUSK, steady, shadowOf, glowOf, trim, write } = require('./cells.cjs');
const frontage = require('./frontages.cjs');
const lazy = (f) => { let v, d; return () => { if (!d) { d = 1; v = f(); } return v; }; };
const host = lazy(() => { const h = require(path.join(RIGS, 'nmc-main-street-plaza-kit/lib/host.cjs')).load(); frontage.fitRoofs(h); vm.runInContext(fs.readFileSync(path.join(__dirname, 'cityLandmarks.js'), 'utf8'), h, { filename: 'cityLandmarks.js' }); return h; });
/* the small and thin parts: held to one tone a face, so that a rail or a column does not carry the light pass's scraps */
const PARTS = /^(crane\.|portico|steps|canopy|porch|rail\.|pergola|flag|portal\.|lancet|rose|tower\.(quoin|pinnacle|finial)|door\.|platform\.(edge|bumper|step|end)|roof\.(fascia|bracket|ridge|cowl|chimneyCap)|chair|seat|table|umbrella|shed\.(pierCap|lightFrame)|sign\.(goose|board)|load|dormer|face\.|cornice\.(cap|course)|nave\.co)/;
const hsh = (a, b) => { let h = Math.imul(a | 0, 374761393) + Math.imul(b | 0, 668265263) | 0; h ^= h >>> 13; h = Math.imul(h, 1274126177); return ((h ^ h >>> 16) >>> 0) / 4294967296; };
function stores(name, kind, opts, o) { const h = host(), v = { route: 'stores', kind, piece: kind, dir: 4, name, opts, scenes: new Set(['nmcMainStreet']) }, r = D.render(h, v), fr = h.NmcStores.frame(kind, 4, opts), L = h.CoastalPass.light;
  if (o.steady) steady(fr, r.rgba, o.steady); if (o.clean) require('./town.cjs').cleanDay(fr, r.rgba); const dusk = L.relight(fr, h.WeatherSky.at(DUSK), { emit: () => 0, lights: [], outline: false }); steady(fr, dusk); for (let i = 3; i < dusk.length; i += 4) dusk[i] = r.rgba[i];
  /* rooms: a shop front is trading or shut; the rooms over it are dealt by window number */
  const tags = fr.mdl.TAGS, seed = o.seed || 1, state = (nm, i) => { const n = +(/:(\d+)/.exec(nm) || [0, 0])[1], shop = /^(shop|lobby)\./.test(tags[fr.gb.tg[i]] || ''); if (shop) return o.shut ? 'off' : 'on'; const q = hsh(n, seed); if (/^dim/.test(nm)) return o.own ? 'dim' : q < 0.55 ? 'off' : 'dim'; return o.own ? 'on' : q < 0.3 ? 'off' : q < 0.5 ? 'dim' : 'on'; };
  const glow = glowOf(fr, state), sky = h.WeatherSky.at(DAY), dims = fr.mdl.dims || {};
  const lamps = (fr.mdl.lamps || []).map(l => ({ x: Math.round(fr.C.ox - l.p[0] * 32), y: Math.round(fr.C.oy + l.p[1] * 32 * Math.sin(40 * Math.PI / 180) - l.p[2] * 32 * Math.cos(40 * Math.PI / 180)), z: +l.p[2].toFixed(2), kind: o.lampKind || 'wall lamp' }));
  const c = trim({ name, w: r.w, h: r.h, px: r.px, py: r.py, day: r.rgba, dusk, glow, winter: require('./snowOn.cjs')(fr, r.rgba, o.afloat ? /bridge\.deck/ : /roof\.glass/), shadow: o.noShadow ? null : shadowOf(L, fr, sky, 0, r.px, r.py), lamps, rig: o.rig, version: o.version, metres: { w: dims.w, d: dims.d, h: dims.h && +dims.h.toFixed(2) }, storeys: o.storeys });
  /* afloat: z = 0 is the water, and what is lower than it is under it */
  if (o.afloat) { const x0 = r.px - c.px, y0 = r.py - c.py; c.below = new Uint8Array(c.w * c.h); for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const i = (y + y0) * fr.W + x + x0; if (fr.gb.a[i] && fr.gb.Z[i] < 0) c.below[y * c.w + x] = 1; } }
  return c; }
const TOWN = 'main-street/nmcMainStreet.js msBlock', LM = 'main-port-city-kit/scene/cityLandmarks.js on plaza-stores/nmcStores.js';
const shop = (id, o) => () => stores(id, 'msBlock', o.opts || frontage[o.key], { rig: TOWN + ' + main-port-city-kit/frontages.cjs', version: '10-05', storeys: frontage[o.key].fl, seed: o.seed, clean: true });
const mark = (kind, opts, o) => () => stores(o.name, kind, opts, Object.assign({ rig: LM, version: '1.0.0', steady: PARTS, clean: true, own: true }, o));
/* the public house's blind stands out less than the first study's (0.80 m, not 1.27), so that the bar window shows under it */
const tap = { ...frontage.tap, bays: frontage.tap.bays.map(b => ({ ...b, s: { ...b.s, aw: { ...b.s.aw, pj: .8, drop: .34 } } })) };
const LIST = {
  latch: shop('latch', { key: 'tap', opts: tap, seed: 3 }), kettle: shop('kettle', { key: 'grocer', seed: 7 }), bolt: shop('bolt', { key: 'draper', seed: 2 }),
  hotel: mark('fl_hotel', { porch: { d: 2.2, z: 0, h: 3.05, e0: -2.8, e1: 2.8 } }, { name: 'hotel', storeys: [3.45, 3.45, 3.9, 3.2] }),
  exchange: mark('fl_exchange', { porch: { d: 3.7, z: 0, h: 5.2, e0: -4.4, e1: 4.4 }, hour: 14 }, { name: 'exchange', storeys: [3.9, 3.9] }),
  exchange_eve: mark('fl_exchange', { porch: { d: 3.7, z: 0, h: 5.2, e0: -4.4, e1: 4.4 }, hour: 20.75 }, { name: 'exchange_eve', storeys: [3.9, 3.9] }),
  chapel: mark('fl_chapel', {}, { name: 'chapel', storeys: [9.5] }),
  shed: mark('fl_shed', {}, { name: 'shed', storeys: [5.6], lampKind: 'gooseneck' }),
  crane: mark('fl_crane', { jib: [-11, -13.5], load: true, zHook: 2.5 }, { name: 'crane', storeys: [], lampKind: 'work lamp' }),
  /* the two Nine Mile Creek buildings, as their own kits draw them */
  nmc_post: () => { const v = [...require(path.join(RIGS, 'nmc-main-street-plaza-kit/lib/plan.cjs')).plan(host()).variants.values()].find(q => q.users.includes('structure.nmc_main_street_post_office')); return stores('nmc_post', 'msBlock', v.opts, { rig: TOWN + ' (Nine Mile Creek post office, unchanged)', version: '10-05', storeys: v.opts.fl, seed: 2 }); },
  nmc_chandlery: () => { const bake = require(path.join(RIGS, 'nmc-buildings-bake/bake.cjs')), c = bake.load(), P = c.NmcSetPieces, r = P.render('chandlery', 4, { flat: true, lit: 0, outline: false }), fr = r.frame, sky = c.WeatherSky.at(DUSK), dusk = P.relight(fr, sky, { lit: 0 }), day = r.rgba; const letterer = require(path.join(RIGS, 'nmc-wholesale-homes-kit/bake.cjs'));
    steady(fr, day); steady(fr, dusk); for (const s of P.built('chandlery', {}).b.anchors.words) if (s.text) { letterer.letter(fr, day, s, [24, 32, 40]); letterer.letter(fr, dusk, s, [24, 32, 40]); }
    const glow = glowOf(fr, (nm, i) => 'on'); return trim({ name: 'nmc_chandlery', w: r.w, h: r.h, px: r.px, py: r.py, day, dusk, glow, shadow: shadowOf(c.CoastalPass.light, fr, c.WeatherSky.at(DAY), 0, r.px, r.py), front: r.py + 70, lamps: [], rig: 'nmc-set-pieces-kit (Nine Mile Creek chandlery, unchanged)', version: '10-05', metres: null }); },
};
const make = (n) => LIST[n](); module.exports = { list: () => Object.keys(LIST), make, stores, host, PARTS };
if (require.main === module) { const out = process.argv[2], ns = process.argv.slice(3); fs.mkdirSync(out, { recursive: true }); for (const n of ns.length ? ns : Object.keys(LIST)) { const t = Date.now(), c = make(n); write(out, c); console.log(n, c.w + 'x' + c.h, 'pivot', c.px, c.py, 'front', c.front, 'lamps', c.lamps.length, Date.now() - t, 'ms'); } }
