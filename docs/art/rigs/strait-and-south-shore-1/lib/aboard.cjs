'use strict';
/* aboard.cjs: people IN a small boat, one cell, true hiding both ways (his boots behind the plank, the plank behind his knees).
     const A = require('./aboard.cjs');
     A.aboard('dory', 'E', { scheme: 'dory-buff', oars: 'row' }, [{ d: <life2 person def>, at: [x, y, z], face: 'bow'|'aft'|'port'|'star'|degrees, winter }])  -> a cell
     A.rower(dress, o)      a seated rower for the dory or the punt, hands on the handles of the oars
   at: rig metres (x starboard, y bow, z up from the keel datum) of the point between his feet. face: degrees to the right of the bow.
   It borrows, and changes nothing: hulls.cjs draws the boat, life2.cjs draws the person; both keep a depth for each pixel, read here through two wrappers. */
const LIB = __dirname + '/';
const H = require(LIB + 'hulls.cjs'), L2 = require(LIB + 'life2.cjs'), S = 32, SE = Math.sin(40 * Math.PI / 180), CE = Math.cos(40 * Math.PI / 180);
const FACE = { bow: 0, star: 90, aft: 180, port: 270 };
function withDepth(d, winter) { const { C } = L2.RIG(), own = C.paint; let first = null; C.paint = (...a) => { const r = own(...a); if (!first) first = r; return r; }; try { const c = L2.person(d, winter || null); return { c, r: first }; } finally { C.paint = own; } }
function drawHull(kind, heading, o) { const M = H.HH(), own = M.render; let q = null; M.render = (s) => (q = own(s)); try { const c = H.makeHull(kind, heading, o); return { c, q }; } finally { M.render = own; } }
const unit = (v) => { const n = [0, 0, 0]; for (let i = 0; i < v.length; i++) { const a = v[i], b = v[(i + 1) % v.length]; n[0] += (a[1] - b[1]) * (a[2] + b[2]); n[1] += (a[2] - b[2]) * (a[0] + b[0]); n[2] += (a[0] - b[0]) * (a[1] + b[1]); } const l = Math.hypot(...n) || 1; return n.map(x => x / l); };
/* a world normal (east, north, up) as the kit's three bytes: view right, view up, toward the camera; the side we see */
const enc = (e, n, u) => { let x = e, y = n * SE + u * CE, z = -n * CE + u * SE; if (z < 0) { x = -x; y = -y; z = -z; } return [x, y, z].map(k => Math.round((k * .5 + .5) * 255)); };
function aboard(kind, heading, o, crew) { const { c, q } = drawHull(kind, heading, o || {}), ct = q.C.ct, st = q.C.st, dirB = c.dir;
  const parts = crew.map(m => { const deg = typeof m.face === 'number' ? m.face : FACE[m.face || 'bow'], rel = Math.round(deg / 45), dir = ((8 - dirB + rel) % 8 + 8) % 8, day = withDepth(Object.assign({ noShadow: true }, m.d, { dir }), null), w = m.winter ? withDepth(Object.assign({ noShadow: true }, m.d, { dir }), m.winter) : null, p = m.at, yr = p[0] * st + p[1] * ct, xr = p[0] * ct - p[1] * st;
    return { day, w, ox: Math.round(xr * S), oy: -Math.round((yr * SE + (p[2] - c.plane) * CE) * S), d0: yr * CE - p[2] * SE, th: -dir * Math.PI / 4, z: p[2] }; });
  let x0 = -c.px, y0 = -c.py, x1 = x0 + c.w, y1 = y0 + c.h; for (const p of parts) for (const k of [p.day, p.w]) if (k) { const b = k.c; for (let y = 0; y < b.h; y++) for (let x = 0; x < b.w; x++) if (b.day[(y * b.w + x) * 4 + 3]) { const X = x - b.px + p.ox, Y = y - b.py + p.oy; if (X < x0) x0 = X; if (Y < y0) y0 = Y; if (X >= x1) x1 = X + 1; if (Y >= y1) y1 = Y + 1; } }
  const W = x1 - x0, HH = y1 - y0, N = W * HH, mk = () => new Uint8ClampedArray(N * 4), out = { day: mk(), dusk: mk(), winter: mk(), glow: mk(), normal: mk(), height: mk() }; let anyG = false; const dep = new Float32Array(N).fill(1e9), depW = new Float32Array(N).fill(1e9), HX = -c.px - x0, HY = -c.py - y0, qx0 = q.cx - c.px, qy0 = q.cy - Math.round(c.plane * CE * S) - c.py;
  const cache = new Map(), hn = (f) => { let v = cache.get(f); if (!v) { const n = unit(q.faces[f].v); cache.set(f, v = enc(n[0] * ct - n[1] * st, n[0] * st + n[1] * ct, n[2])); } return v; };
  const setH = (i, z) => { const mm = Math.max(0, Math.round((z + 10) * 1000)); out.height[i * 4] = mm >> 8; out.height[i * 4 + 1] = mm & 255; out.height[i * 4 + 3] = 255; };
  for (let y = 0; y < c.h; y++) for (let x = 0; x < c.w; x++) { const s = (y * c.w + x) * 4; if (!c.day[s + 3]) continue; const i = (y + HY) * W + x + HX, a = i * 4, qi = (y + qy0) * q.W + x + qx0; for (const k of ['day', 'dusk', 'winter', 'glow']) { const b = k === 'winter' && o && o.swept ? c.day : c[k] || (k === 'winter' ? c.day : null); if (b && b[s + 3]) { if (k === 'glow') anyG = true; for (let j = 0; j < 4; j++) out[k][a + j] = b[s + j]; } }
    const v = (q.cy - (y + qy0 + .5)) / S; dep[i] = depW[i] = (v * CE - q.Z[qi]) / SE; const n = q.face[qi] >= 0 ? hn(q.face[qi]) : [128, 200, 200]; out.normal.set([...n, 255], a); setH(i, q.Z[qi] - c.plane); }
  const lamps = (c.lamps || []).map(l => Object.assign({}, l, { x: l.x + HX, y: l.y + HY }));
  for (const p of parts) for (const [k, D, seasonDay] of [[p.day, dep, true], [p.w || p.day, depW, false]]) { const b = k.c, r = k.r, nf = new Map(), cs = Math.cos(p.th), sn = Math.sin(p.th); for (let y = 0; y < b.h; y++) for (let x = 0; x < b.w; x++) { const m = y * b.w + x, s = m * 4; if (!b.day[s + 3]) continue; const X = x - b.px + p.ox - x0, Y = y - b.py + p.oy - y0, i = Y * W + X, a = i * 4, f = r.face[m], d = p.d0 + (f >= 0 ? r.dep[m] : -.3); if (d >= D[i]) continue; D[i] = d;
      if (!seasonDay) { for (let j = 0; j < 4; j++) out.winter[a + j] = b.day[s + j]; continue; }
      for (let j = 0; j < 4; j++) { out.day[a + j] = b.day[s + j]; out.dusk[a + j] = b.dusk[s + j]; out.glow[a + j] = b.glow ? b.glow[s + j] : 0; } if (out.glow[a + 3]) anyG = true;
      let n = nf.get(f); if (!n && f >= 0) { const u = unit(r.faces[f].v); nf.set(f, n = enc(u[0] * cs - u[1] * sn, u[0] * sn + u[1] * cs, u[2])); } out.normal.set([...(n || [128, 128, 255]), 255], a); const v = (b.py - (y + .5)) / S; setH(i, p.z - c.plane + (f >= 0 ? v * CE - r.dep[m] * SE : 1)); } if (seasonDay) for (const l of b.lamps || []) lamps.push(Object.assign({}, l, { x: l.x - b.px + p.ox - x0, y: l.y - b.py + p.oy - y0 })); }
  return Object.assign({}, c, { w: W, h: HH, px: -x0, py: -y0, day: out.day, dusk: out.dusk, winter: out.winter, glow: anyG ? out.glow : null, normal: out.normal, height: out.height, lamps, below: null, crew: crew.length }); }

/* ---- boats hulls.cjs has not: put into its own table while the program runs (H.KINDS is that table) */
const FFS = 'fleet-finish-1/src/', G = 'gameplay/', FG = 'fleet-finish-1/gameplay/', M0 = () => H.HH();
const motor = (variant, xs, dy, dz) => () => xs.flatMap(x => M0().capture('skiffMotorRig.js', (c) => c.SkiffMotor.renderMotor(0, { variant, steer: 0, tilt: 0 })).map(f => Object.assign({}, f, { v: f.v.map(p => [p[0] + x, p[1] + dy, p[2] + dz]) })));
Object.assign(H.KINDS, {
  dory_motor: Object.assign({}, H.KINDS.dory, { boat: 'DoryOutboard', label: 'dory with an outboard', o: { build: 'motor' }, over: () => ({ file: 'doryMotorRig.js', call: (c, d) => c.DoryMotor.renderMotor(d, { steer: 0, tilt: 0 }) }) }),
  lifeboat: { boat: 'CoastGuardLifeboat', label: 'rescue lifeboat', file: 'lifeboatIsoRig.js', g: 'LifeboatIso', asset: 'CoastGuardLifeboatIso', m: [14.6, 4.3], walk: G + 'lifeboatIsoRig.coast_guard_lifeboat.walk.json', notes: '' },
  tender: { boat: 'YachtTender', label: 'rigid inflatable tender', file: 'yachtTenderIsoRig.js', g: 'YachtTenderIso', asset: 'YachtTenderIso', m: [5.8, 2.2], open: 1, walk: G + 'yachtTenderIsoRig.yacht_tender.walk.json', notes: '' },
  dinghy: { label: 'sailing dinghy', file: 'dinghyIsoRig.js', g: 'DinghyIso', draft: .14, m: [4.2, 1.4], open: 1, walk: G + 'dinghyIsoRig.sailing_dinghy.walk.json', notes: '' },
  zodiac: { boat: 'ZodiacFrc', label: 'rescue inflatable, 6.5 m', file: FFS + 'zodiacIsoRig.js', g: 'ZodiacFrc__', asset: 'ZodiacFrcIso', own: 1, m: [6.66, 2.76], open: 1, walk: FG + 'zodiacIsoRig.zodiac_frc.walk.json', notes: '', more: motor('guard', [0], .30, -.029) },
  zodiac_big: { boat: 'ZodiacHurricane', label: 'rescue inflatable, 7.3 m', file: FFS + 'zodiacIsoRig.js', g: 'ZodiacHurricane__', asset: 'ZodiacHurricaneIso', own: 1, m: [7.28, 2.8], open: 1, walk: FG + 'zodiacIsoRig.zodiac_hurricane.walk.json', notes: '', more: motor('guard', [-.34, .34], 0, 0) } });
{ const c = M0().hullCtx(FFS + 'zodiacIsoRig.js'); c.ZodiacFrc__ = c.ZodiacIso.byId('zodiac_frc'); c.ZodiacHurricane__ = c.ZodiacIso.byId('zodiac_hurricane'); }

/* ---- the rowing stations: the thwart he sits on, the boards under his boots; the oar handles come from the rig itself, solved from two of its views */
const ROWS = { dory: { seat: [0, -.72, .3056], boards: .09, g: 'DoryIso', file: 'doryIsoRig.js', yaw: 0 }, punt: { seat: [0, -.104, .3], boards: .088, g: 'PuntIso', file: FFS + 'puntIsoRig.js' } };
function handle(kind, t) { const R = ROWS[kind], a = M0().hullCtx(R.file)[R.g], at = (d) => a.oarHandles(d, { state: 'row', t }).find(k => k.side === 'star'), n = at(0), s = at(4), v0 = (a.pivot.y - n.y) / S, v4 = (a.pivot.y - s.y) / S; return [(n.x - a.pivot.x) / S, (v0 - v4) / 2 / SE, (v0 + v4) / 2 / CE]; }
/* a rower on the thwart, facing aft, his palms on the handles at stroke t. dress: { b, p } as in life2. The seat clip is the car driver's, its wheel put where the handles are */
function rower(kind, dress, o) { o = o || {}; const R = ROWS[kind], h = handle(kind, o.t || 0), y0 = R.seat[1] - .02, z0 = R.boards; return { d: Object.assign({}, dress, { clip: 'drive', u: o.u || 0, empty: 1, opts: { seatZ: +(R.seat[2] - z0).toFixed(3), wheelY: +Math.max(.2, Math.min(.5, y0 - h[1])).toFixed(3), wheelZ: +(h[2] - z0).toFixed(3) } }), at: [0, y0, z0], face: 'aft', winter: o.winter }; }

/* ---- at the wheel or the tiller. man(kind, dress, {winter}) -> one entry for aboard(). Places are the rigs' own pilot points, moved a little until his hands met the wheel in the picture */
const HELM = { dory_motor: { clip: 'tiller_helm_dory', at: [.24, -1.645, .091] }, work_skiff: { clip: 'tiller_helm_dory', at: [.3, -1.89, .113] }, skiff: { clip: 'helm_idle', at: [0, -.62, .28] }, tender: { clip: 'helm_idle', at: [0, -.3, .42] }, lifeboat: { clip: 'helm_idle', at: [.3, .42, 4.88] },
  zodiac: { clip: 'drive', opts: { seatZ: .55, wheelY: .36, wheelZ: .737 }, at: [0, -.064, .403] }, zodiac_big: { clip: 'drive', opts: { seatZ: .69, wheelY: .24, wheelZ: .68 }, at: [.36, .185, .42] } };
function helm(kind, dress, o) { const q = HELM[kind]; if (!q) throw new Error('no open helm on ' + kind); return { d: Object.assign({}, dress, { clip: q.clip, opts: q.opts, u: (o && o.u) || 0, empty: 1 }), at: q.at, face: 'bow', winter: o && o.winter }; }
module.exports = { HELM, helm, aboard, withDepth, drawHull, ROWS, handle, rower, H, L2, SE, CE };
