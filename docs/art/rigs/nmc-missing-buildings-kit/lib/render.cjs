'use strict';
/* render.cjs: one piece, rendered and through the look pass. The skies are the ones every Nine Mile Creek sheet uses: day
   WeatherSky.at({ time: 14, cloud: 0.1, wind: 0.3 }); night WeatherSky.at({ time: 22.5, cloud: 0.05 }), its lights on (need 1) and
   off (need 0). Returns the day picture, the night with the lights off, the night with them on, the glow, all on one canvas, and
   what the model says about itself (its size, its signs, panes, lamps, doors, footprint blocks and bounds). */
const H = require('./host.cjs'), L = require('./look.cjs'), { faces } = require('./fonts.cjs'), { COURSES } = require('../pieces.cjs');
let CTX = null; const ctx = () => CTX || (CTX = H.load());
/* faces that take one tone each (flat trim and roofing, whose only variation is the light pass's coarse occlusion), by kind */
const FLAT = /^(court\.line|fence\.(rail|post|gate)|light\.(pole|arm|head)|net\.|trim\.(frieze|cornice|band|fascia|corner)|coping|fascia|band|plinth|slab|sign\.edge|canopy|balcony\.slab|fin|roof\.(seam|ridge|verge|hip|cap|fascia|decking|cresting)|door\.(frame|canopy)|win\.(trim|sill|hood))/;
const UNIFY = { camper: /^camper\.(skin|belt|door)|^awning|^winAwn/ };

function pass(c, fr, rgba, p) { const r = { w: fr.W, h: fr.H, px: fr.C.ox, py: fr.C.oy, rgba: Uint8Array.from(rgba), fr };
  L.flatten(r); L.open(r); L.unify(r, FLAT); if (UNIFY[p.kind]) L.unify(r, UNIFY[p.kind]); L.courses(r, COURSES[p.kind] || []); return r; }

function renderPiece(p) {
  const c = ctx(), NS = c.NmcStores, WS = c.WeatherSky, kind = 'mb_' + p.kind;
  const DAY = WS.at({ time: 14, cloud: 0.1, wind: 0.3 }), NIGHT = WS.at({ time: 22.5, cloud: 0.05 });
  const fr = NS.frame(kind, p.dir, p.opts), x = fr.mdl.dims.x;
  const day = pass(c, fr, NS.relight(fr, DAY, {}), p), off = pass(c, fr, NS.relight(fr, NIGHT, { need: 0 }), p), on = pass(c, fr, NS.relight(fr, NIGHT, { need: 1 }), p);
  if (p.mesh) { const fu = NS.frame(kind, p.dir, Object.assign({}, p.opts, { mesh: false }));
    if (fu.W !== fr.W || fu.H !== fr.H || fu.C.ox !== fr.C.ox || fu.C.oy !== fr.C.oy) throw new Error(p.key + ': the court under the mesh is not on the same canvas');
    const under = (sky, o) => pass(c, fu, NS.relight(fu, sky, o), p), MESH = '#cdd3d5', T = 0.3;
    L.meshTint(day, under(DAY, {}), 'fence.mesh', MESH, T); L.meshTint(off, under(NIGHT, { need: 0 }), 'fence.mesh', MESH, T); L.meshTint(on, under(NIGHT, { need: 1 }), 'fence.mesh', MESH, T); }
  const dayRef = { rgba: Uint8Array.from(day.rgba) }, signs = x.signs.map(s => Object.assign({}, s));
  const F = faces(NS.FONT); L.letters(day, signs, F, 'day'); L.letters(off, signs, F, 'off', dayRef); L.letters(on, signs, F, 'lit', dayRef);
  L.warmGlass(on, x.wins);
  const keep = signs.filter(s => !s.blank).map(s => s.px); for (const im of [day, off, on]) for (let k = 0, did = 1; did && k < 4; k++) did = L.despeckle(im, keep) + L.speck(im, keep); // until neither finds a dot
  const g = L.glow(on, off), cv = L.canvasFor(day, p.target || null, 2);
  const out = { cv, day: L.fit(day, cv, p.key), off: L.fit(off, cv, p.key + ' night'), on: L.fit(on, cv, p.key + ' lit'), glow: Object.assign(L.fit(g, cv, p.key + ' glow'), { n: g.n }) };
  // each lit sign's own picture (its tube pixels alone, full colour, flat), on the same canvas as the day picture
  out.signGlows = signs.filter(s => s.neon).map(s => { const sg = L.signGlow(day, s); return Object.assign(L.fit(sg, cv, p.key + ' sign ' + s.text), { n: sg.n, sign: s.id }); });
  const dx = cv.px - fr.C.ox, dy = cv.py - fr.C.oy; for (const s of signs) { s.px = [s.px[0] + dx, s.px[1] + dy, s.px[2], s.px[3]]; if (s.tube) { s.tubePixels = s.tube.length; delete s.tube; } }
  // bounds in the piece's own metres: x = e, y = n, z (model points are (-e, -n, z))
  let b = [1e9, -1e9, 1e9, -1e9, 1e9, -1e9]; for (const f of fr.mdl.faces) for (const v of f.v) { const e = -v[0], n = -v[1], z = v[2];
    b = [Math.min(b[0], e), Math.max(b[1], e), Math.min(b[2], n), Math.max(b[3], n), Math.min(b[4], z), Math.max(b[5], z)]; }
  out.model = { dims: Object.assign({}, fr.mdl.dims, { x: undefined }), signs, wins: x.wins, lamps: x.lamps, blocks: x.blocks, st: fr.mdl.st, bounds: b.map(v => +v.toFixed(3)) };
  return out; }
module.exports = { renderPiece, ctx };
