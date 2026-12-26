'use strict';
/* A picture put together by depth: the boat, what stands on her, the crew and what they hold, each drawn as the game would draw it and laid in by
   how near every pixel is, so who is in front is the depth's answer and not a guess.
     const s = scene({ W, H, back }), b = s.boat({ dir, x, y, scheme, cut, door })
     b.faces(F, MATS)  faces in the boat's own metres        b.crew({ build, clip, frame, at, facing })   facing in degrees clockwise from the bow */
const { load, yawOf } = require('./load.cjs');
const G = load(), { S, C, B, D } = G, FP = { x: 40, y: 90 };
const hex = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
function scene(o) {
  const W = o.W, H = o.H, img = D.mk(W, H, hex(o.back || '#7c8a86')), z = new Float32Array(W * H).fill(Infinity), who = new Array(W * H).fill(null);
  if (o.paper) o.paper(img);
  const px = (i, r, g, b) => { img.rgba[i * 4] = r; img.rgba[i * 4 + 1] = g; img.rgba[i * 4 + 2] = b; };
  /* r: { W, H, rgba, dep } laid with its pixel (0,0) at x0,y0; d0: how much farther the whole of it is; keep(i): false leaves a pixel out */
  const lay = (r, x0, y0, d0, id, keep) => { let n = 0; for (let y = 0; y < r.H; y++) for (let x = 0; x < r.W; x++) { const i = y * r.W + x; if (!r.rgba[i * 4 + 3]) continue; if (keep && !keep(i, x, y)) continue; const X = x0 + x, Y = y0 + y; if (X < 0 || Y < 0 || X >= W || Y >= H) continue; const k = Y * W + X, d = r.dep[i] + (d0 || 0); if (d >= z[k]) continue; z[k] = d; who[k] = id; n++; px(k, r.rgba[i * 4], r.rgba[i * 4 + 1], r.rgba[i * 4 + 2]); } return n; };
  /* o: { dir, x, y the pixel her origin stands on, d0, scheme, cut: true lifts house and roof off, door 0..1, water: height the sea stands at on her, tubs } */
  function boat(b) {
    const yaw = yawOf(b.dir), P = B.pivot, zb = new Float32Array(B.W * B.H), opt = Object.assign({ scheme: b.scheme || 'gelcoat', doorOpen: b.door || 0, tubs: !!b.tubs, zbuf: zb }, b.opts || {}), rgba = b.cut ? B.renderCut(b.dir, 'house', opt) : B.render(b.dir, opt), id = b.id || 'boat', d0 = b.d0 || 0;
    /* her cut-away draws the opened room moved a whole hull's diagonal towards the eye; take that off again, so that people stand in the room */
    if (b.cut) { const lo = [9e9, 9e9, 9e9], hi = [-9e9, -9e9, -9e9]; for (const f of B.faceList(opt)) for (const p of f.v) for (let k = 0; k < 3; k++) { lo[k] = Math.min(lo[k], p[k]); hi[k] = Math.max(hi[k], p[k]); } const shift = Math.hypot(hi[0] - lo[0], hi[1] - lo[1], hi[2] - lo[2]); for (let i = 0; i < zb.length; i++) if (zb[i] < -shift / 2 - 1) zb[i] += shift; }
    /* a pixel's height over her keel, from its row and its depth */
    const up = (i) => { const Y = -(((i / B.W) | 0) + 0.5 - P.y) / S.S; return Y * S.CE - zb[i] * S.SE; };
    lay({ W: B.W, H: B.H, rgba, dep: zb }, b.x - P.x, b.y - P.y, d0, id, b.water == null ? null : (i) => up(i) > b.water - 0.03);
    const at = (p) => { const q = S.place(p, S.cam(yaw)); return { sx: b.x + q.sx, sy: b.y + q.sy, d: q.d + d0 }; };
    const faces = (F, MATS, more) => { more = more || {}; const R = more.R || 96, a = at(more.at || [0, 0, 1]), cx = Math.round(a.sx), cy = Math.round(a.sy), w = more.W || R * 2, h = more.H || R * 2, X = cx - (w >> 1), Y = cy - (h >> 1); const r = S.paint(F, MATS, { W: w, H: h, cx: b.x - X, cy: b.y - Y, yaw }); return lay(r, X, Y, d0 - (more.near || 0), more.id || 'thing'); };
    const crew = (p) => { const r = C.render({ build: p.build, clip: p.clip, frame: p.frame || 0, yaw: ((yaw + (p.facing || 0)) % 360 + 360) % 360, opts: p.opts, look: p.look }), q = at(p.at); return lay(r, Math.round(q.sx) - FP.x, Math.round(q.sy) - FP.y, q.d, p.id || 'crew'); };
    /* an animal lying at a point of the boat, its head at a heading in degrees clockwise from the bow; held: hung by its grip from the point */
    const animal = (a, more) => { const r = G.DC.draw(a.kind, a.size, a.pose, ((Math.round(((a.heading || 0) + yaw) / 45) % 8) + 8) % 8, { bands: a.bands, frame: a.frame, hen: a.hen, W: 48, H: 48 }), q = at(a.at); return lay(r, Math.round(q.sx) - r.cx, Math.round(q.sy) - r.cy, q.d - ((more && more.near) || 0.012), (more && more.id) || 'animal'); };
    /* a station of the boat's own plan, with the catch that lies there in that state */
    const station = (id, st, o) => { const spot = (b.plan || G.plan).stations[id]; if (!spot) throw new Error('no place for ' + id); const F = G.ST.place(G.ST.faces(id, st, o), spot); if (F.length) faces(F, G.ST.MATS, { at: spot.at, id }); if (!(o && o.bare)) for (const q of G.ST.slots(id, st, o)) animal(Object.assign({}, q, { at: S.mover(spot.facing, spot.at)(q.at), heading: q.heading + spot.facing }), { id: id + ':catch' }); return spot; };
    /* someone at a station: who (a build), at which station and stand, in which clip and frame; what the clip says is in their hands is drawn there.
       w.animal: { kind, size } the one they have.  w.things false: the hands empty.
       A clip that walks in begins behind the stand and says on every frame how far it has come */
    const worker = (w) => { const spot = (b.plan || G.plan).stations[w.station], facing = spot.facing + (w.turn || 0), Q = C.pinsOf(C.evalClip(w.clip, C.uOf(w.clip, w.frame || 0), C.buildOf(w.build))), go = Q.travel && C.DECKWORK.BEHIND[w.clip] ? Q.travel.forward - C.DECKWORK.BEHIND[w.clip] : 0, feet = S.mover(facing, G.ST.standOf(w.station, spot, w.which))([0, go, 0]); crew({ build: w.build, clip: w.clip, frame: w.frame, at: feet, facing, opts: w.opts, look: w.look, id: w.id });
      if (w.things === false) return feet; const m = S.mover(facing, feet), props = (Q.life && Q.life.props) || []; for (const p of props) prop(p, m, facing, w); return feet; };
    /* one thing out of a clip's list (or one's own in the same form), in a frame m of the boat */
    const prop = (p, m, facing, w) => { const a = m(p.p); if (p.piece === 'animal') { if (p.inside) return; animal(Object.assign({ bands: p.bands }, w.animal || { kind: 'lobster', size: 105 }, { pose: p.pose, at: a, heading: facing + (p.turn || 0) }), { near: p.held ? 0.05 : 0.012 }); return; }
      const T = p.R || [1, 0, 0, 0, 1, 0, 0, 0, 1], F = p.piece === 'hoist' ? G.ST.thing('hoist', { points: [p.p, p.to] }).map((f) => Object.assign({}, f, { v: f.v.map(m) })) : p.piece === 'warp' ? G.ST.thing('warp', { points: [p.from, p.p, [(p.p[0] + p.to[0]) / 2 + 0.05, (p.p[1] + p.to[1]) / 2, 0.22], p.to] }).map((f) => Object.assign({}, f, { v: f.v.map(m) })) : G.ST.thing(p.piece, p).map((f) => Object.assign({}, f, { v: f.v.map(([x, y, z]) => m([T[0] * x + T[1] * y + T[2] * z + p.p[0], T[3] * x + T[4] * y + T[5] * z + p.p[1], T[6] * x + T[7] * y + T[8] * z + p.p[2]])) })); faces(F, G.ST.MATS, { at: a, near: p.held && p.piece !== 'pot' ? 0.04 : 0, id: p.piece }); };
    return { yaw, at, faces, crew, animal, station, worker, prop, zb };
  }
  return { img, z, who, lay, boat, px, W, H };
}
/* a point in a crew member's own frame (right, ahead, up from the feet), put on the boat: at, facing degrees clockwise from the bow */
const onBoat = (at, facing) => S.mover(facing || 0, at);
module.exports = { FP, scene, onBoat, hex, G };
