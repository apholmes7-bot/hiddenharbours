'use strict';
/* families.cjs: every house that stands in the four villages, drawn again by the kit that drew it, with room for this kit's own faces.
   Six builders drew those houses. Each is loaded as it is and never edited: its light pass is asked to take a few faces more (boards, a
   ladder, a garden) and a changed ramp or two (paint gone chalky, a door painted), then its own finishing runs over the lot, so what is
   added has the same light, the same steps of tone and the same edge as the house it stands against.
   A house drawn with nothing added must equal the picture in the game, pixel for pixel: checks/check.cjs proves it for all of them.
   What is added casts nothing: the shade and sun maps of a dressed house are the undressed house's own. */
const fs = require('fs'), path = require('path'), vm = require('vm');
const H = require('../../st-peters-village-1/lib/host.cjs'), D = require('../../st-peters-village-1/lib/draw.cjs');
const { RIGS, ROOT } = H, SPR = 'Assets/_Project/Art/Sprites/';
const once = (f) => { let v; return () => v || (v = f()); };

// ---- the six builders ------------------------------------------------------------------------------------------------------------------
/* each: ctx() its context, jobs() its houses by name, draw(job, key) -> { w, h, px, py, rgba }; `key` makes the builder forget its model */
const FAM = {
  /* St Peters: HouseIso (village-return/houses-kit), as the game's Village_*.png sheets */
  sp: { ctx: () => H.house(), light: (c) => c.CoastalPass.light,
    draw: (j, key) => { const c = H.house(), R = c.HouseIso, o = Object.assign({}, j.opts, { _htw: key }), d = D.dirOf(j.cell);
      if (j.spv) { const V = H.yard().SPV.houses[j.spv], s = D.houseX(o, j.cell, V.add ? { key: j.spv, build: V.add, wall: V.wall, warp: V.warp } : null); return { w: s.w, h: s.h, px: s.px, py: s.py, rgba: s.rgba.slice() }; }   // the three new houses of st-peters-village-1, with what that kit lays on them
      const px = R.render(d, o);
      return { w: R.W, h: R.H, px: R.pivot.x, py: R.pivot.y, rgba: new Uint8Array(px.buffer, px.byteOffset, px.length) }; } },
  /* Cumberland's houses and its two farmhouses */
  cmb: { kit: once(() => require('../../cmb-village-kit/bake.cjs')), ctx: once(() => FAM.cmb.kit().load()), light: (c) => c.CoastalPass.light,
    draw: (j, key) => { const c = FAM.cmb.ctx(), HB = require('../../cmb-houses-kit/bake.cjs'), sp = Object.assign({}, j.sp, { options: Object.assign({}, j.sp.options, { _htw: key }) }), f = HB.picture(c, sp).f; return { w: f.w, h: f.h, px: f.px, py: f.py, rgba: f.day }; } },
  /* Rice Point: the road's houses (group D) and the point house (group E) */
  rpt: { kit: once(() => require('../../rice-point-kit/bake.cjs')), ctxs: {}, ctx: (j) => { const K = FAM.rpt.kit(), G = K.use(j.group); return FAM.rpt.ctxs[j.group] || (FAM.rpt.ctxs[j.group] = require('../../rice-point-kit/lib/host.cjs').load(G)); }, light: (c) => c.CoastalPass.light,
    draw: (j, key) => { const K = FAM.rpt.kit(), c = FAM.rpt.ctx(j), sp = Object.assign({}, j.sp, { options: Object.assign({}, j.sp.options, { _htw: key }) }), f = K.finish(K.draw(c, sp)); return { w: f.w, h: f.h, px: f.px, py: f.py, rgba: f.day }; } },
  /* Nine Mile Creek, the south shore and Shore Lane */
  shore: { kit: once(() => require('../../nmc-shore-kit/bake.cjs')), ctx: once(() => require('../../nmc-shore-kit/lib/host.cjs').load()), light: (c) => c.CoastalPass.light,
    draw: (j, key) => { const K = FAM.shore.kit(), c = FAM.shore.ctx(), sp = Object.assign({}, j.sp, { options: Object.assign({}, j.sp.options, { _htw: key }) }), f = K.finish(K.draw(c, sp)); return { w: f.w, h: f.h, px: f.px, py: f.py, rgba: f.day }; } },
  /* Nine Mile Creek, the north creek */
  creek: { cfg: once(() => require('../../north-creek-bake/bake.cjs').CFG), ctx: once(() => require('../../north-creek-bake/bakeLib.cjs').load(FAM.creek.cfg().files)), light: (c) => c.CoastalPass.light,
    draw: (j, key) => { const SB = require('../../north-creek-bake/sceneBake.cjs'), c = FAM.creek.ctx(), o = Object.assign({}, j.job.opts, { _htw: key }), d = SB.draw(c, FAM.creek.cfg(), Object.assign({}, j.job, { opts: o, sample: Object.assign({}, j.job.sample, { opts: o }) })).c; return { w: d.w, h: d.h, px: d.px, py: d.py, rgba: d.rgba }; } },
  /* Nine Mile Creek, the three houses for sale */
  sale: { ctx: once(() => require('../../nmc-wholesale-homes-kit/bake.cjs').load()), light: (c) => typeof c.CoastalPass.light === 'function' ? c.CoastalPass.light() : c.CoastalPass.light,
    draw: (j, key) => { const c = FAM.sale.ctx(), NF = c.NmcFishPlant, L = FAM.sale.light(c), sky = c.WeatherSky.at(D.SKY), f0 = (NF.PIECES[j.piece].defaults._htw = key, NF.frame(j.piece, 4, { sky })), m = f0.built.mdl; if (m.aoRes !== 32 || m.sunRes !== 64) { m.aoRes = 32; m.sunRes = 64; if (!m._own) { m.ao = null; m.sun = new Map(); } }
      const fr = L.frame(m, f0.cell.C, f0.cell.w, f0.cell.h); if (!fr.C) fr.C = f0.cell.C; const px = L.relight(fr, sky, { lights: [], emit: () => 0 }); lone(fr, px); return { w: fr.W, h: fr.H, px: f0.cell.px, py: f0.cell.py, rgba: new Uint8Array(px.buffer, px.byteOffset, px.length) }; } },
};
/* the sale houses' own clean-up (nmc-wholesale-homes-kit/bake.cjs despeckle, the same law): a lone pixel inside one face takes its neighbours' tone */
function lone(fr, rgba) { const W = fr.W, Hh = fr.H, fid = fr.gb.fid, a = fr.gb.a, s = new Uint8ClampedArray(rgba), c = (i) => (s[i * 4] << 16) | (s[i * 4 + 1] << 8) | s[i * 4 + 2];
  for (let y = 1; y < Hh - 1; y++) for (let x = 1; x < W - 1; x++) { const i = y * W + x; if (!a[i]) continue; const f = fid[i], k = [i - 1, i + 1, i - W, i + W]; if (!k.every(j => a[j] && fid[j] === f)) continue; const v = c(k[0]); if (v === c(i) || !k.every(j => c(j) === v)) continue; for (let q = 0; q < 3; q++) rgba[i * 4 + q] = s[k[0] * 4 + q]; } }

// ---- the houses ---------------------------------------------------------------------------------------------------------------------------
const NMCB = SPR + 'Buildings/NineMileCreek/', SHOREP = SPR + 'NineMileCreek/Shore/', CREEKP = SPR + 'NineMileCreek/NorthCreek/';
const LIST = require('./houses.cjs');
const spOpts = once(() => { const J = JSON.parse(fs.readFileSync(path.join(ROOT, SPR, 'Buildings/Village/Buildings.json'), 'utf8')); return Object.fromEntries(J.buildings.filter(b => b.rig === 'house').map(b => [b.key, vm.runInNewContext('(' + b.optionsJs + ')')])); });
const creekPlan = once(() => require('../../north-creek-bake/sceneBake.cjs').plan(FAM.creek.cfg())), shorePlan = once(() => FAM.shore.kit().plan());
/* a house's job: which builder, its options, its facing, and the game's own picture of it */
const jobs = new Map();
function job(key) { if (jobs.has(key)) return jobs.get(key); const at = key.indexOf('@open'), q = LIST.HOUSES.find(h => h.key === (at < 0 ? key : key.slice(0, at))); if (!q) throw new Error('no house ' + key); const j = Object.assign({}, q);
  if (q.fam === 'sp') { const V = q.of && !q.opts ? spOpts()[q.of] : null; if (q.spv) { j.opts = H.yard().SPV.houses[q.spv].opts; j.today = [SPR + 'StPeters/HallSquare/Village_' + q.spv + '_d' + q.cell + '.png']; j.single = true; } else if (q.ginny) { j.opts = Object.assign({}, spOpts().sageCottage, q.ginny); j.today = [SPR + 'Buildings/Ginny/Village_ginnyCottage.png', '_d' + q.cell]; } else if (q.opts) j.opts = q.opts; else if (V) j.opts = V; else throw new Error(key + ': no options'); if (q.of && !q.fresh) j.today = [SPR + 'Buildings/Village/Village_' + q.of + '.png', '_d' + q.cell]; }
  else if (q.fam === 'cmb') { const HB = require('../../cmb-houses-kit/bake.cjs'), VB = FAM.cmb.kit(); const P = (q.farm ? VB : HB).plan().sprites, sp = P.find(s => s.name === q.sprite); if (!sp) throw new Error(key + ': no sprite ' + q.sprite); j.sp = sp; j.cell = (8 - sp.dir) % 8; j.today = [SPR + (q.farm ? 'Cumberland/Village/' : 'Cumberland/Houses/') + sp.name + '.png']; }
  else if (q.fam === 'rpt') { FAM.rpt.ctx(q); const K = FAM.rpt.kit(), sp = K.plan(FAM.rpt.ctxs[q.group]).sprites.find(s => s.name === q.sprite); if (!sp) throw new Error(key + ': no sprite ' + q.sprite); j.sp = sp; j.cell = 4; j.today = [K.ART + '/' + sp.name + '.png']; }
  else if (q.fam === 'shore') { const sp = shorePlan().sprites.find(s => s.name === q.sprite); if (!sp) throw new Error(key + ': no sprite ' + q.sprite); j.sp = sp; j.cell = 4; j.today = [SHOREP + sp.name + '.png']; }
  else if (q.fam === 'creek') { const b = creekPlan().jobs.filter(z => z.piece === 'creekHouse')[q.n]; if (!b) throw new Error(key + ': no creek house ' + q.n); j.job = b; j.cell = (8 - b.dir) % 8; j.today = [CREEKP + b.sprite + '.png']; }
  else if (q.fam === 'sale') { j.cell = 4; j.today = [NMCB + q.sprite + '_exterior.png']; }
  if (at >= 0) j.sp = Object.assign({}, j.sp, { options: Object.assign({}, j.sp.options, { stage: 'bunkhouse' }) });
  jobs.set(key, j); return j; }

// ---- one drawing ------------------------------------------------------------------------------------------------------------------------------
/* draw(key, dress): dress = null for the house as it stands, or { key, add(view) -> faces, warp(faces, MATS, view) }. Faces are authored in the
   view's own metres (e to the right, n away from the camera, z up, from the house's ground point) in NmcStores' face form, whatever way the
   house stands. Returns { w, h, px, py, rgba, fr, dx, dy, own } : own[i] is the index of the face under a pixel, or -1 */
const base = new Map(); let seq = 0;
function draw(key, dress) { const j = job(key); if (!dress && base.has(key)) return base.get(key); const B = dress ? (dress.bare ? bared(key, dress.bare) : draw(key, null)) : null, F = FAM[j.fam], ctx = F.ctx(j), L = F.light(ctx), m0 = L.model, f0 = L.frame, frames = [], mdls = [];
  const tag = dress ? 'htw' + (++seq) : 'htw0', C = B && B.fr.C, y = H.yard().NmcStores.RAMP;
  L.model = (faces, MATS, q) => { if (!dress) { const b0 = m0(faces, MATS, q); mdls.push(b0); return b0; } const M = {}; for (const k of Object.keys(MATS)) M[k] = Object.assign({}, MATS[k], { ramp: MATS[k].ramp.slice() });
    let host = faces.map((f, i) => Object.assign({}, f, { hi: i })); if (dress.warp) host = dress.warp(host, M) || host; const mine = dress.faces.map(f => { const n = 'htw_' + f.mat; if (!M[n]) { const r = (dress.ramps && dress.ramps[f.mat]) || y[f.mat]; if (!r) throw new Error('no ramp ' + f.mat); M[n] = { ramp: r }; } return Object.assign({}, f, { mat: n, v: f.v.map(p => { const e = -p[0], n2 = -p[1]; return [e * C.ct + n2 * C.st, -e * C.st + n2 * C.ct, p[2]]; }) }); });
    const all = host.concat(mine), mdl = m0(all, M, q); if (dress.own) { mdls.push(mdl); return mdl; } mdl.hostOf = all.map(f => f.hi != null ? f.hi : -1 - (f.id | 0)); mdl.ao = B.fr.mdl.ao; const S = { get: (k) => { for (const b of [B.fr.mdl].concat(B.mdls)) if (b.faces.length === B.fr.mdl.faces.length && b.sun.get(k)) return b.sun.get(k); } }; mdl._own = true; mdl.sun = { size: 0, get: (k) => S.get(k), set: () => { throw new Error(key + ': the dressed house asked for a sun the undressed one never had'); }, clear() {}, delete() {}, keys: () => [][Symbol.iterator]() }; return mdl; };
  L.frame = (mdl, c, W, Hh, o) => { const fr = f0(mdl, c, W, Hh, o); if (!fr.C) fr.C = c; frames.push(fr); return fr; };
  let r; try { r = F.draw(j, tag); } finally { L.model = m0; L.frame = f0; }
  const fr = frames[frames.length - 1]; if (!fr) throw new Error(key + ': no frame seen'); r.fr = fr; r.mdls = mdls; r.dx = fr.C.ox - r.px; r.dy = fr.C.oy - r.py; r.job = j; if (r.dx !== Math.round(r.dx) || r.dy !== Math.round(r.dy)) throw new Error(key + ': off the pixel grid');
  if (!dress) base.set(key, r); return r; }
const bares = new Map(), bared = (key, warp) => { if (!bares.has(key)) { draw(key, null); bares.set(key, draw(key, { faces: [], warp, own: true })); } return bares.get(key); };
/* the face index under a pixel of the finished picture */
const faceAt = (r, x, y) => { const X = x + r.dx, Y = y + r.dy, fr = r.fr; if (X < 0 || Y < 0 || X >= fr.W || Y >= fr.H) return -1; const i = Y * fr.W + X; return fr.gb.a[i] ? fr.gb.fid[i] : -1; };
/* the picture in the game; a one-picture sheet carries its pivot in the importer's own field */
function picture(j) { const g = H.game(...j.today); if (!j.single) return g; const m = /spritePivot: \{x: ([-\d.e]+), y: ([-\d.e]+)\}/.exec(fs.readFileSync(path.join(ROOT, j.today[0] + '.meta'), 'utf8')); return Object.assign({}, g, { px: Math.round(+m[1] * g.w), py: Math.round((1 - +m[2]) * g.h) }); }
/* the game's own pivot for a house, in pixels below its ground point: the sale houses are pivoted on the foot of the front wall, the rest on the
   middle of the footprint. What this kit bakes keeps the pivot of the picture it takes over from */
const shift = (key) => { const j = job(key); if (j.fam !== 'sale') return 0; return picture(j).py - draw(key, null).py; };
/* the undressed redraw against the picture in the game: the number of pixels that differ, each way, on the ground point */
function against(key) { const j = job(key), r = draw(key, null); if (!j.today) return null; const g0 = picture(j), g = Object.assign({}, g0, { py: g0.py - shift(key) }), at = (s, X, Y) => { const x = X + s.px, y = Y + s.py; if (x < 0 || y < 0 || x >= s.w || y >= s.h) return -1; const i = (y * s.w + x) * 4; return s.rgba[i + 3] ? (s.rgba[i] << 16) | (s.rgba[i + 1] << 8) | s.rgba[i + 2] : -1; };
  let bad = 0, n = 0; const x0 = -Math.max(g.px, r.px), x1 = Math.max(g.w - g.px, r.w - r.px), y0 = -Math.max(g.py, r.py), y1 = Math.max(g.h - g.py, r.h - r.py); for (let Y = y0; Y < y1; Y++) for (let X = x0; X < x1; X++) { const a = at(g, X, Y), b = at(r, X, Y); if (a >= 0 || b >= 0) n++; if (a !== b) bad++; } return { bad, n, game: j.today[0] }; }
module.exports = { shift, picture, FAM, job, draw, against, faceAt, LIST, H, D, SPR };
