'use strict';
/* folk.cjs: rig 12's people with the tavern's clips and this kit's own (people/cafeClips.js), and what they hold, painted by the rig's own painter
   in one go, so that a hand can lie over a plate and a body can hide it. The rig, its poses and the tavern files are loaded, never edited. */
const path = require('path'), vm = require('vm'), H = require('./host.cjs'), D = require('./draw.cjs'), at = path.join(H.RIGS, 'character');
const FILES = [path.join(at, 'rig12/Art/characterIsoRig12.js'), path.join(at, 'rig12-tavern-clips/Art/characterIsoRig12.tavern.js'), path.join(H.KIT, 'people/cafeClips.js'), path.join(at, 'rig12/Art/characterIsoRig12.poses.js'), path.join(at, 'rig12-tavern-clips/Art/tavernProps.js'), path.join(H.KIT, 'people/cafeProps.js')];
function load(files) { const c = vm.createContext({ console }); c.globalThis = c; c.window = c; for (const f of files || FILES) vm.runInContext(H.lf(f), c, { filename: f }); return c; }
let ctx = null; const world = () => ctx || (ctx = load()), rig = () => world().CharacterIso12;
const DIR = [4, 3, 2, 1, 0, 7, 6, 5];   // the way a person looks for each heading: 0 south, 2 east, 4 north, 6 west
/* Aunt Ginny: rig 12's own Ginny in a cook's clothes */
const GINNY = () => Object.assign({}, rig().BUILDS.ginny, { garment: 'pinafore', outfit: 'rust', shirt: 'moss', hat: 'hood', hatCol: 'navy' }), buildOf = (b) => b === 'ginny' ? GINNY() : b;
/* a flat picture of the kit (a dish, coins) as little squares that face the camera, its middle and foot at p */
function flat(SF, RAMP, key, o, p, cam, mats) { const st = SF.make(key, o).stamps[0], C = rig(), q = C.proj(p, cam), x0 = Math.round(q.sx - st.w / 2), y1 = Math.round(q.sy), F = [], S = cam.S, un = (sx, sy, yr) => { const xr = (sx - cam.cx) / S, z = ((cam.cy - sy) / S - yr * cam.se) / cam.ce; return [xr * cam.ct + yr * cam.st, -xr * cam.st + yr * cam.ct, z]; };
  for (let r = 0; r < st.h; r++) for (let c = 0; c < st.w; c++) { const k = st.px[r * st.w + c]; if (!k) continue; const m = 'st_' + k[0] + k[1]; if (!mats[m]) mats[m] = { ramp: ['#' + D.tint(RAMP[k[0]][k[1]]).map((v) => v.toString(16).padStart(2, '0')).join('')], gain: 0, bias: 0, fixed: true }; const x = x0 + c, y = y1 - st.h + r; F.push({ v: [un(x, y + 1, q.yr), un(x + 1, y + 1, q.yr), un(x + 1, y, q.yr), un(x, y, q.yr)], mat: m, b: 0, db: 0.09, part: 'prop', group: null }); }
  return F; }
/* q: { build, clip, frame, h, holds: the dish's name, eaten } -> the picture, and over: what of it stands higher than the table or counter top
   before the person. A top never hides what is above it, so the game lays the over picture on the table and the dishes, hands and all. */
function person(K, q) { const W = world(), C = W.CharacterIso12, B = C.buildOf(buildOf(q.build)), clip = q.clip || 'idle', S = C.evalClip(clip, C.uOf(clip, (q.frame || 0) % C.ANIMS[clip].frames), B), P = C.pinsOf(S), cam = C.camOf({ dir: DIR[q.h || 0] }), faces = C.posed(S, B).slice(), n0 = faces.length, mats = Object.assign({}, B.mats, W.TavernProps.MATS, W.CafeProps.MATS), T = P.tavern, SF = K.ShopFittings, RAMP = K.NmcStores.RAMP, skip = q.skip || [];
  for (const r of (T && T.props) || []) { if (skip.includes(r.piece)) continue; if (r.piece === 'dish') faces.push(...flat(SF, RAMP, 'bpDish', q.eaten ? { of: q.holds || 'eggs', left: 1 } : { of: q.holds || 'eggs' }, r.p, cam, mats)); else if (r.piece === 'coins') faces.push(...flat(SF, RAMP, 'bpCoins', { k: 1 }, r.p, cam, mats)); else faces.push(...(W.CafeProps.has(r.piece) ? W.CafeProps : W.TavernProps).placed(r.piece, r.R, r.p, r.len)); }
  if (!T && q.holds) { const m = [0, 1, 2].map((i) => (P.handL[i] + P.handR[i]) / 2); m[2] -= C.CAFE.TUNABLES.dish.under; faces.push(...flat(SF, RAMP, 'bpDish', { of: q.holds }, m, cam, mats)); }
  /* a jug or a cloth in the hanging hand, between two movements */
  if (!T && q.jug) faces.push(...W.CafeProps.placed('jugBlue', [1, 0, 0, 0, 1, 0, 0, 0, 1], P.handR));
  const R = C.paint(faces, cam, mats, { snap: C.paintSolved(S, B, { dir: DIR[q.h || 0] }).snap }), top = q.top != null ? q.top : (T && T.surface && ((T.surface.table || T.surface.top || {}).z)) || C.CAFE.TUNABLES.tableZ;
  const rgba = new Uint8Array(R.rgba), over = new Uint8Array(rgba.length); for (let i = 0; i < R.face.length; i++) { const f = R.face[i]; if (f < 0) continue; const v = R.faces[f].v; let z = 0; for (const p of v) z += p[2] / v.length; if (z > top) over.set(rgba.subarray(i * 4, i * 4 + 4), i * 4); }
  const im = { w: R.W, h: R.H, px: C.pivot.x, py: C.pivot.y, rgba, night: new Uint8Array(rgba.length) }; return Object.assign(im, { over: Object.assign({}, im, { rgba: over }), pins: P, nFig: n0, face: R.face, faces: R.faces }); }
/* how far the seat lies behind a sitting person's pivot (their feet) */
const seatBack = (b) => -rig().TAVERN.seatOf(buildOf(b)).at[1];
module.exports = { FILES, load, world, rig, person, GINNY, buildOf, seatBack, DIR };
