'use strict';
/* Hidden Harbours: how the land animals spend their day.  Pure: no clock, no unseeded random numbers, no files, nothing saved.

   schedule(kit, seed, speciesId, placeId, slotId, time, tide, weather)  -> { present, x, y, heading, state, frame, moment, coat }
     time    { totalSeconds, flowSeconds, hour, dayIndex, season }  1,800 seconds to a day in both clocks; season 0 Early Spring .. 3 Hard Winter
     tide    { level, rising, cycle }                    weather { sea01, wind, visibility, rain, snow }
   react(kit, speciesId, state, { distance, closingSpeed, onPath, vehicle }, windScale, dt) -> { phase, phaseSeconds, calm, settle }
   `kit` is { species: { id: habits json }, places: { id: place json }, motion: { id: { state: { n, ms, v, travel, travelFrames, moment } } } }.

   How a moment in time becomes a place.  Flow time is cut into beats.  Every beat has ONE target, drawn from the seed, the beat's
   number and the hour the beat began, and never from where the animal was.  In a beat it goes from the last beat's target to this
   one along proven legs, then does short acts there.  Two targets are all that is ever looked at, so any moment can be asked first.
   What it chooses hangs on the hour and the day (total seconds); how far it has walked hangs on flow seconds. */
const DAY = 1800, HOUR = 75;

// ---- SealSchedule.cs, SealHash, bit for bit -------------------------------------------------------------------------
function hashId(id) { let h = 2166136261 >>> 0; if (id != null) for (let i = 0; i < id.length; i++) { h = (h ^ id.charCodeAt(i)) >>> 0; h = Math.imul(h, 16777619) >>> 0; } return h; }
function mix(h) { h = (h ^ (h >>> 16)) >>> 0; h = Math.imul(h, 0x85ebca6b) >>> 0; h = (h ^ (h >>> 13)) >>> 0; h = Math.imul(h, 0xc2b2ae35) >>> 0; return (h ^ (h >>> 16)) >>> 0; }
function unit32(seed, place, spot, bucket, salt) { const lo = bucket >>> 0, hi = Math.floor(bucket / 4294967296) >>> 0; let h = mix(((seed >>> 0) ^ 0x9E3779B9) >>> 0); for (const v of [place, spot, lo, hi, salt]) h = mix((h ^ v) >>> 0); return h; }
const unit = (seed, place, spot, bucket, salt) => unit32(seed, place, spot, bucket, salt) / 4294967296;
/* one salt for each kind of choice (the seal holds 0x51 to 0x54 and 0x61) */
const SALT = { phase: 0x71, night: 0x72, lookout: 0x73, spot: 0x74, roam: 0x75, bask: 0x76, heading: 0x77, length: 0x78, act: 0x79, season: 0x7A, reactTurn: 0x7B };

const mod = (a, n) => ((a % n) + n) % n;
const inWin = (h, w) => w[0] <= w[1] ? h >= w[0] && h < w[1] : h >= w[0] || h < w[1];
/* the window hour h lies in, and the day it began on */
function windowOf(list, h, day) { for (let i = 0; i < list.length; i++) if (inWin(h, list[i])) return { i, day: list[i][0] > list[i][1] && h < list[i][1] ? day - 1 : day }; return null; }
const bySeason = (v, s) => v && !Array.isArray(v) && typeof v === 'object' && v.all !== undefined ? (v[s] !== undefined ? v[s] : v.all) : v;

/* shortest way over the proven legs.  Cached by place: a table the game can bake once */
const ROUTES = new WeakMap();
function route(place, a, b) {
  let c = ROUTES.get(place); if (!c) ROUTES.set(place, c = {}); const key = a + '>' + b; if (c[key]) return c[key];
  const N = place.nodes, dist = { [a]: 0 }, prev = {}, open = new Set(Object.keys(N)); while (open.size) { let u = null; for (const k of open) if (dist[k] !== undefined && (u === null || dist[k] < dist[u] || (dist[k] === dist[u] && k < u))) u = k; if (u === null || u === b) break; open.delete(u); for (const [p, q] of place.legs) { const v = p === u ? q : q === u ? p : null; if (v === null) continue; const d = dist[u] + Math.hypot(N[p][0] - N[q][0], N[p][1] - N[q][1]); if (dist[v] === undefined || d < dist[v]) { dist[v] = d; prev[v] = u; } } }
  if (dist[b] === undefined) throw new Error(place.id + ': no way from ' + a + ' to ' + b); const pts = []; for (let u = b; u !== undefined; u = prev[u]) pts.unshift(N[u]); const wet = [], id = (p) => Object.keys(N).find(k => N[k] === p); for (let i = 1; i < pts.length; i++) { const p = id(pts[i - 1]), q = id(pts[i]); wet.push((place.swim || []).some(w => (w[0] === p && w[1] === q) || (w[0] === q && w[1] === p))); } return c[key] = { pts, wet, length: dist[b] };
}
const headingOf = (dx, dy) => mod(Math.round(Math.atan2(dx, dy) / (Math.PI / 4)), 8);
const STEP = [[0, 1], [1, 1], [1, 0], [1, -1], [0, -1], [-1, -1], [-1, 0], [-1, 1]].map(([x, y]) => { const l = Math.hypot(x, y); return [x / l, y / l]; });

/* what beat k is for: { node, kind, out } */
function planOf(cx, k) {
  const { H, P, u } = cx, start = k * H.beatSeconds + cx.phase, ts = cx.total - (cx.flow - start), day = Math.floor(ts / DAY), h = mod(ts, DAY) / HOUR;
  const season = day < cx.day && mod(cx.day, 28) === 0 ? mod(cx.season - 1, 4) : cx.season, S = (v) => bySeason(v, season), home = { node: P.den.node, kind: 'home', season };
  if (P.seasons && !P.seasons.includes(season)) return home;
  const out = windowOf(S(H.out), h, day); if (!out) { const b = S(H.bask); if (b && inWin(h, b.hours) && P.bask && P.bask.length) { const block = Math.floor(k / b.beats); if (u(block, SALT.bask) < b.share) return { node: P.bask[Math.floor(u(block, SALT.spot) * P.bask.length) % P.bask.length], kind: 'bask', season }; } return home; }
  const night = out.day * 4 + out.i; if (H.everyNights) { const due = mod(out.day + Math.floor(cx.shared(0, SALT.phase) * H.everyNights), H.everyNights) === 0; if (!due && cx.shared(night, SALT.night) >= H.extraNights) return home; } else { const sh = S(H.share); if (sh != null && sh < 1 && cx.shared(night, SALT.night) >= sh) return home; }
  const m = windowOf(S(H.momentHours), h, day); if (m && P.lookouts.length) { const L = P.lookouts, w = L[(Math.floor(cx.shared(m.day * 4 + m.i, SALT.lookout) * L.length) + cx.slot) % L.length]; return { node: w.nodes[mod(k + (H.takesTurns ? cx.slot : 0), w.nodes.length)], kind: 'moment', season, lookout: w.id }; }
  const R = P.roam.filter(r => !r.season || r.season.includes(season)); return { node: R[(Math.floor(cx.shared(k, SALT.roam) * R.length) + cx.slot) % R.length].node, kind: 'roam', season, feed: 1 };
}

/* the acts of a beat after it has arrived: whole phrases while they fit, then a filler that can stop anywhere */
function actsOf(cx, k, plan, room) {
  const { H, M, u, P } = cx, fixed = P.face ? P.face[plan.node] : undefined, acts = [], book = H.acts[(P.book || {})[plan.node]] || H.acts[plan.kind] || H.acts.roam; let t = 0, n = 0; const len = (it) => { if (it.hide) return it.t[1]; const m = M[it.s]; if (it.t) return it.t[0] + u(k * 64 + n++, SALT.length) * (it.t[1] - it.t[0]); return (it.loops || 1) * m.n * m.ms / 1000; };
  const base = fixed !== undefined ? fixed : Math.floor(u(k, SALT.heading) * 8); let list = book.phrases, order = plan.kind === 'moment' ? 0 : Math.floor(u(k, SALT.act) * list.length), off = [0, 0];
  for (let guard = 0; guard < 12; guard++) { const ph = list[(order + guard) % list.length], items = ph.map(it => Object.assign({}, it, { len: len(it) })), sum = items.reduce((a, i) => a + i.len, 0); if (t + sum > room - 0.05) break; for (const it of items) { const h = mod(base + (it.turn || 0) + (it.free ? guard : 0), 8), m = M[it.s] || {}, a = { hide: it.hide, s: it.s, from: t, len: it.len, h, x: off[0], y: off[1], rev: it.rev }; if (m.travel) { const w = it.rev ? -m.travel : m.travel, o2 = [off[0] + STEP[h][0] * w, off[1] + STEP[h][1] * w]; a.travel = m.travel; if (it.rev) { a.x = o2[0]; a.y = o2[1]; } off = o2; } acts.push(a); t += it.len; } }
  acts.push({ hide: book.filler === 'under', s: book.filler || 'stand', from: t, len: 1e9, h: acts.length ? acts[acts.length - 1].h : base, x: off[0], y: off[1] }); return acts;
}

function schedule(kit, seed, speciesId, placeId, slotId, time, tide, weather) {
  const H = kit.species[speciesId], P = kit.places[placeId], M = kit.motion[speciesId], sh = hashId(speciesId), ph = hashId(placeId), id = mix((sh ^ hashId(slotId)) >>> 0), slot = Math.max(0, P.slots.indexOf(slotId));
  const cx = { H, P, M, slot, total: time.totalSeconds, flow: time.flowSeconds, day: time.dayIndex, season: time.season, u: (b, s) => unit(seed, ph, id, b, s), shared: (b, s) => unit(seed, ph, sh, b, s) }; cx.phase = cx.u(0, SALT.phase) * H.beatSeconds;
  const B = H.beatSeconds, k = Math.floor((cx.flow - cx.phase) / B), t = cx.flow - cx.phase - k * B, plan = planOf(cx, k), before = planOf(cx, k - 1), coat = P.coat || (H.winterCoat && plan.season === 3 ? 'winter' : 'summer'), w = weather || {}, T = H.staysHome;
  const den = P.nodes[P.den.node], away = { present: false, x: den[0], y: den[1], heading: P.den.heading, state: H.idle, frame: 0, moment: null, coat };
  // now, not at the beat's start: a gale or the tide sends it in.  The host walks it to cover (README, "When it is called home")
  if ((w.wind || 0) >= T.wind || (w.sea01 || 0) >= T.sea01 || (w.rain || 0) >= T.rain || (w.snow || 0) >= T.snow || (w.visibility != null && w.visibility < T.visibility)) return away;
  if (P.tide && tide && (tide.level > P.tide.belowLevel)) return away;
  const R = route(P, before.node, plan.node); if (before.kind === 'home' && plan.kind === 'home') return away;
  const fr = (m, s) => Math.floor(s * 1000 / m.ms + 1e-6), U = H.travel, land = R.length > U.farMetres ? U.far : U.near, carry = U.carry && plan.kind === 'moment' && before.kind === 'moment' && before.node === (P.carry || {}).from && plan.node === P.carry.to;
  // out of the water first, then leg by leg, each at the pace of the ground it crosses
  const lead = R.length && U.leave && (P.swimNodes || []).includes(before.node) ? U.leave : null, legs = []; let go = lead ? M[lead].n * M[lead].ms / 1000 : 0; if (lead && t < go) { const a = R.pts[0], b = R.pts[1]; return { present: true, x: a[0], y: a[1], heading: headingOf(b[0] - a[0], b[1] - a[1]), state: lead, frame: Math.min(M[lead].n - 1, fr(M[lead], t)), moment: M[lead].moment || null, coat }; }
  for (let i = 1; i < R.pts.length; i++) { const wet = !!(R.wet && R.wet[i - 1]), s = wet ? (carry ? U.carry[1] : U.swim) : (carry ? U.carry[0] : land), len = Math.hypot(R.pts[i][0] - R.pts[i - 1][0], R.pts[i][1] - R.pts[i - 1][1]); legs.push({ a: R.pts[i - 1], b: R.pts[i], s, len, from: go }); go += len / M[s].v; }
  if (t < go) { let L = legs[0]; for (const q of legs) if (t >= q.from) L = q; const m = M[L.s], d = Math.min(1, (t - L.from) * m.v / (L.len || 1)), dx = L.b[0] - L.a[0], dy = L.b[1] - L.a[1]; return { present: true, x: L.a[0] + dx * d, y: L.a[1] + dy * d, heading: m.backward ? headingOf(-dx, -dy) : headingOf(dx, dy), state: L.s, frame: mod(fr(m, t), m.n), moment: m.moment || null, coat }; }
  if (plan.kind === 'home') return away;
  const at = P.nodes[plan.node], acts = actsOf(cx, k, plan, B - go), q = t - go; let a = acts[0]; for (const c of acts) if (q >= c.from) a = c; if (a.hide) return Object.assign(away, { x: at[0], y: at[1] }); const m = M[a.s], s = q - a.from; let f = fr(m, s); f = m.loop ? mod(f, m.n) : Math.min(m.n - 1, f); if (a.rev) f = m.n - 1 - f;
  let x = at[0] + a.x, y = at[1] + a.y; if (a.travel) { const [f0, f1] = m.travelFrames, c = Math.max(0, Math.min(1, ((a.rev ? a.len - s : s) * 1000 / m.ms - f0) / (f1 - f0))); x += STEP[a.h][0] * a.travel * c; y += STEP[a.h][1] * a.travel * c; }
  return { present: true, x, y, heading: a.h, state: a.s, frame: f, moment: m.moment || null, coat };
}

/* how much bigger or smaller its distances are for the wind; the seal's own sum (SealMind.WindScale).  from: person to animal; wind: the way it blows, m/s */
function windScale(H, from, wind) { const s = Math.hypot(wind[0], wind[1]), d = Math.hypot(from[0], from[1]); if (!(s > 1e-4) || !(d > 1e-4)) return 1; const k = Math.min(1, s / H.react.fullScentWind), a = (from[0] * wind[0] + from[1] * wind[1]) / (s * d) * k; return a >= 0 ? 1 + a * (H.react.upwind - 1) : 1 - a * (H.react.downwind - 1); }

/* state: what react gave last time (or null).  The host may set `arrived: true` on it when the animal has reached the cover, or has
   joined the schedule again; without it the time limits below do it.
   distance: metres from the person to the animal; while it is hidden, to the place the schedule has for it now.
   home: true while the schedule has it at home (present: false); then distance is to the den.
   closingSpeed: the PERSON'S OWN speed toward it, never the animal's, so standing still is always 0. */
function react(kit, speciesId, state, who, scale, dt) {
  const K = kit.species[speciesId].react, s = Object.assign({ phase: 'calm', phaseSeconds: 0, calm: 0, settle: 0 }, state || {}), to = (p) => ({ phase: p, phaseSeconds: 0, calm: 0, settle: 0 }); if (!(dt > 0)) return s;
  const d = who && who.distance != null ? who.distance / (scale || 1) : Infinity, c = who ? who.closingSpeed || 0 : 0, near = d < K.look, close = d < K.leave, still = c <= K.stillSpeed, arrived = s.arrived; delete s.arrived; s.phaseSeconds += dt;
  s.calm = near && !still ? 0 : s.calm + dt;
  const scared = near && (who.vehicle || c > (who.onPath ? K.sprintSpeed : K.startleSpeed)) || close && !still && !who.onPath, shy = close;
  if (who && who.home && s.phase === 'calm') return close ? to('hidden') : s;   // at home: it does not come out while someone stands at its door
  switch (s.phase) {
    case 'calm': if (scared) return to('flee'); if (shy) return to('walk'); if (near && !still) return to('alert'); return s;
    case 'alert': if (scared) return to('flee'); if (shy) return to('walk'); s.settle = !near || still ? s.settle + dt : 0; if (s.settle >= K.settleSeconds) return to('calm'); if (!still && near && s.phaseSeconds >= K.alertSeconds) return to('walk'); return s;
    case 'walk': if (scared && !arrived) return to('flee'); if (arrived || s.phaseSeconds >= K.walkSeconds) return to('hidden'); return s;
    case 'flee': if (arrived || s.phaseSeconds >= K.fleeSeconds) return to('hidden'); return s;
    case 'hidden': if (s.calm >= K.hideSeconds && (!close || d === Infinity)) return to('return'); if (close) s.calm = Math.min(s.calm, K.hideSeconds - K.settleSeconds); return s;
    case 'return': if (scared) return to('flee'); if (shy && !arrived) return to('walk'); if (arrived || s.phaseSeconds >= K.returnSeconds) return to('calm'); return s;
  }
  return s;
}
/* where it goes when it leaves: along the proven legs, to the cover that is near, does not lead past the person,
   and cannot be cut off by someone running nine tenths as fast as it does (`room`).
   gives { id, pts: the way from here, metres, passes: the nearest it comes to the person on the way }.  px, py: where the person stands. */
function coverFor(P, x, y, px, py, leave) {
  const N = P.nodes, seg = (a, b, q) => { const dx = b[0] - a[0], dy = b[1] - a[1], l = dx * dx + dy * dy, t = l ? Math.max(0, Math.min(1, ((q[0] - a[0]) * dx + (q[1] - a[1]) * dy) / l)) : 0; return Math.hypot(q[0] - a[0] - t * dx, q[1] - a[1] - t * dy); };
  for (const [a, b] of P.swim || []) if (seg(N[a], N[b], [x, y]) < 0.3) return { id: 'under', under: true, pts: [[x, y]], metres: 0, cost: 0, passes: Math.hypot(x - px, y - py) };   // in the water it goes under where it is
  let ends = [], d0 = Infinity; for (const [a, b] of P.legs) { const d = seg(N[a], N[b], [x, y]); if (d < d0 - 1e-9) { d0 = d; ends = [a, b]; } } if (d0 > 0.6) { let m = Infinity; for (const k of Object.keys(N)) { const d = Math.hypot(N[k][0] - x, N[k][1] - y); if (d < m) { m = d; ends = [k]; } } }
  const now = Math.hypot(x - px, y - py); let best = null; for (const id of P.cover) for (const e of ends) { const pts = [[x, y], ...route(P, e, id).pts]; if (pts.length > 2 && Math.hypot(pts[2][0] - x, pts[2][1] - y) < 1e-6) pts.splice(1, 1); let l = 0, pass = now, room = now; for (let i = 1; i < pts.length; i++) { const g = Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]); for (let q = 0; q <= g; q += 0.5) room = Math.min(room, Math.hypot(pts[i - 1][0] + (pts[i][0] - pts[i - 1][0]) * q / (g || 1) - px, pts[i - 1][1] + (pts[i][1] - pts[i - 1][1]) * q / (g || 1) - py) - (l + q) * 0.9); l += g; pass = Math.min(pass, seg(pts[i - 1], pts[i], [px, py])); } const end = Math.hypot(N[id][0] - px, N[id][1] - py), floor = Math.min(now, leave), cost = l + (pass < floor - 0.75 ? 300 + 100 * (floor - pass) : 0) + (end < leave ? 60 : 0) + (room < 1.2 ? 200 + 60 * (1.2 - room) : 0); if (!best || cost < best.cost) best = { id, pts, metres: l, cost, passes: pass }; } return best;
}
module.exports = { schedule, react, coverFor, windScale, hashId, mix, unit32, unit, route, headingOf, planOf, SALT, DAY, HOUR, STEP };
