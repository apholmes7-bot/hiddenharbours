/* Hidden Harbours: HOW PORPOISES AND WHALES LIVE. Pure Node, no packages, no clock, no unseeded chance.
   Global SeaMammalHabits. The game side copies this; vectors/ holds the answers its copy must give.

   schedule() has NO MEMORY. Each group swims a closed loop. One time round is one cycle, always the same length,
   and it surfaces at marked places on the loop. Where everyone is follows from the time alone. The weather, the
   tide and the hour only decide whether a surfacing is SHOWN: the animal is in the same place either way, under water.

   react() is the short memory a loaded place keeps: what one animal does about boats. It never enters a save. */
(function (root) {
  'use strict';
  const TAU = Math.PI * 2, DAY = 1800, SEASON_DAYS = 28, SEASONS = ['High Summer', 'The Turn', 'Hard Winter', 'Early Spring'];
  const clamp = (v, a, b) => v < a ? a : v > b ? b : v, lerp = (a, b, t) => a + (b - a) * t, ramp = (a, b, x) => clamp((x - a) / (b - a), 0, 1), smooth = (a, b, x) => { const t = ramp(a, b, x); return t * t * (3 - 2 * t); }, fmod = (a, n) => a - n * Math.floor(a / n);

  /* ---- SealHash, bit for bit (SealSchedule.cs) ---- */
  const hashId = (s) => { let h = 2166136261; for (let i = 0; i < s.length; i++) { h = (h ^ s.charCodeAt(i)) >>> 0; h = Math.imul(h, 16777619) >>> 0; } return h; };
  const mix = (h) => { h = (h ^ (h >>> 16)) >>> 0; h = Math.imul(h, 0x85ebca6b) >>> 0; h = (h ^ (h >>> 13)) >>> 0; h = Math.imul(h, 0xc2b2ae35) >>> 0; return (h ^ (h >>> 16)) >>> 0; };
  function unit(seed, placeHash, spotHash, bucket, salt) { const lo = fmod(bucket, 4294967296) >>> 0, hi = Math.floor(bucket / 4294967296) >>> 0;
    let h = mix(((seed >>> 0) ^ 0x9E3779B9) >>> 0); h = mix((h ^ placeHash) >>> 0); h = mix((h ^ spotHash) >>> 0); h = mix((h ^ lo) >>> 0); h = mix((h ^ hi) >>> 0); h = mix((h ^ salt) >>> 0); return h / 4294967296; }
  const SALT = { size: 0xA1, here: 0xA2, maybe: 0xA3, rest: 0xA4, spy: 0xA5, spyWho: 0xA6, lag: 0xA7, sea: 0xA8, side: 0xA9 };

  /* ---- GullFlush.cs, its default numbers ---- */
  const FLUSH = { moving: 0.15, slowLengths: 1.25, fastLengths: 3, fastSpeed: 5, reaction: 2, margin: 2, lean: 0.35 };
  const leadMetres = (speed, length) => Math.max(0, length) * (FLUSH.slowLengths + (FLUSH.fastLengths - FLUSH.slowLengths) * clamp(speed / FLUSH.fastSpeed, 0, 1)) + Math.max(0, speed) * FLUSH.reaction;
  const outline = (h, x, y) => { const lx = x - h.x, ly = y - h.y, al = lx * h.bowX + ly * h.bowY, ac = lx * h.bowY - ly * h.bowX; return Math.hypot(Math.max(0, Math.abs(al) - h.halfLength), Math.max(0, Math.abs(ac) - h.halfBeam)); };
  // Threatens, plus half the animal's length all round, leadScale (1.5 for the slow whales) and extra seconds ahead
  function threatens(h, x, y, half, leadScale, side, extra) { const sp = Math.hypot(h.vx, h.vy); if (!(sp > FLUSH.moving)) return null;
    const vx = h.vx / sp, vy = h.vy / sp, px = vy, py = -vx, lx = x - h.x, ly = y - h.y, a = lx * vx + ly * vy, l = lx * px + ly * py, c = Math.abs(h.bowX * vx + h.bowY * vy), s = Math.abs(h.bowX * vy - h.bowY * vx);
    const ha = h.halfLength * c + h.halfBeam * s, hc = h.halfLength * s + h.halfBeam * c, lead = leadMetres(sp, 2 * h.halfLength) * leadScale + half + sp * (extra || 0);
    if (Math.abs(l) > hc + FLUSH.margin + half || a < -ha - half || a > ha + lead) return null;
    const sd = Math.abs(l) > 1e-6 ? Math.sign(l) : side; return { heading: Math.atan2(sd * px + vx * FLUSH.lean, sd * py + vy * FLUSH.lean), ahead: a - ha, across: Math.abs(l) - hc }; }

  function create(data) {   // data = { species: {id: numbers}, places: {id: place}, bedAt(placeId, x, y) }
    const memo = {};
    /* ---- a lane, measured once ---- */
    function lane(place, L) { if (memo[place.id + L.id]) return memo[place.id + L.id]; const P = L.loop, n = P.length, at = [0]; for (let i = 0; i < n; i++) { const a = P[i], b = P[(i + 1) % n]; at.push(at[i] + Math.hypot(b[0] - a[0], b[1] - a[1])); } const len = at[n];
      const find = (s) => { s = fmod(s, len); let lo = 0, hi = n; while (hi - lo > 1) { const m = (lo + hi) >> 1; if (at[m] <= s) lo = m; else hi = m; } return [lo, (s - at[lo]) / (at[lo + 1] - at[lo])]; };
      const pt = (s) => { const [i, u] = find(s), a = P[i], b = P[(i + 1) % n]; return [lerp(a[0], b[0], u), lerp(a[1], b[1], u)]; }, bed = (s) => { const [i, u] = find(s); return lerp(L.bed[i], L.bed[(i + 1) % n], u); };
      const dir = (s) => { const a = pt(s - 1.5), b = pt(s + 1.5), m = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1; return [(b[0] - a[0]) / m, (b[1] - a[1]) / m]; };
      return (memo[place.id + L.id] = { len, pt, bed, dir }); }
    const stateOf = (S, n) => S.states[n], secs = (S, n) => stateOf(S, n).frames * stateOf(S, n).ms / 1000;

    /* ---- one cycle as a list of pieces: [state, seconds, metres, tag]. Same length in time every cycle ---- */
    function script(seed, S, place, L, G, k) { const id = place.id + '|' + L.id + '|' + G.id + '|' + k + '|' + seed; if (memo.s && memo.s.id === id) return memo.s; const m = lane(place, L), ph = hashId(place.id), gh = hashId(G.id), out = []; let s = L.start, run = 0;
      const marks = L.marks, fixed = []; let sum = 0, long = [];
      marks.forEach((mk, i) => { const gap = mk.s - s; fixed.push(gap); s = mk.s; const seq = []; let used = true;
        if (mk.maybe != null) used = unit(seed, ph, gh, k * 64 + i, SALT.maybe) < mk.maybe;
        for (const n of mk.do) { if (n === 'rest') { const r = S.rest, t = lerp(r.seconds[0], r.seconds[1], unit(seed, ph, gh, k, SALT.rest)); seq.push(['log', t, t * stateOf(S, 'log').v]); } else seq.push([n, secs(S, n), secs(S, n) * stateOf(S, n).v]); }
        for (const q of seq) { s += q[2]; sum += q[1]; } fixed[fixed.length - 1] = { gap, seq, used, i }; });
      const tail = L.start + m.len - s; fixed.push({ gap: tail, seq: [], used: true, i: marks.length });
      // short gaps go at cruising speed; the long ones share what time is left
      let d = 0; for (const f of fixed) { f.long = f.gap > S.cruise * 28 || f.i === 0 || f.i === marks.length; if (f.long) d += f.gap; else sum += f.gap / S.cruise; }
      const v = d / (L.seconds - sum); let t = 0; s = L.start;
      for (const f of fixed) { const gt = f.long ? f.gap / v : f.gap / S.cruise; if (gt > 0) out.push({ t0: t, t1: t + gt, s0: s, s1: s + f.gap, state: 'travel', long: f.long }); t += gt; s += f.gap;
        f.seq.forEach((q, j) => { out.push({ t0: t, t1: t + q[1], s0: s, s1: s + q[2], state: q[0], mark: f.i, first: j === 0, used: f.used }); t += q[1]; s += q[2]; }); }
      return (memo.s = { id, out, v, count: fixed.length }); }

    /* depth while travelling: down from the last surfacing, up to the next, deeper on a long stretch, never into the ground */
    const T0 = (S) => S.states.travel.depth[0];
    function under(S, prev, next, seg, t, floor) { const want = seg.long ? S.deep : T0(S), a = prev ? prev : want, b = next ? next : want, r = S.sink, d = a > want ? Math.max(want, a - r * (t - seg.t0)) : Math.min(want, a + r * (t - seg.t0)); return Math.max(0, Math.min(d, floor, b + r * (seg.t1 - t))); }
    const runEnd = (O, j) => { while (j < O.length - 1 && O[j + 1].state !== 'travel') j++; return j; };      // the last piece of this whole surfacing
    const seaShare = (S, sea) => 1 - ramp(0.25, 0.65, sea);

    function schedule(seed, speciesId, placeId, groupId, time, tide, weather) { const S = data.species[speciesId], place = data.places[placeId], G = place.groups.find((g) => g.id === groupId), L = place.lanes.find((l) => l.id === G.lane), m = lane(place, L), ph = hashId(placeId), gh = hashId(groupId), rows = [];
      const now = time.totalSeconds, k0 = Math.floor((now + G.phase * L.seconds) / L.seconds), size = groupSize(seed, S, place, G, L, k0), slots = S.slots;
      for (let i = 0; i < size; i++) { const lag = i === 0 ? 0 : lerp(S.lag[0], S.lag[1], unit(seed, ph, gh, i, SALT.lag)) + (i - 1) * S.lag[0] * 0.8, tt = now + G.phase * L.seconds - lag, k = Math.floor(tt / L.seconds), tau = tt - k * L.seconds, sc = script(seed, S, place, L, G, k), O = sc.out;
        let j = 0; while (j < O.length - 1 && tau >= O[j].t1) j++; const q = O[j], u = (tau - q.t0) / (q.t1 - q.t0), s = lerp(q.s0, q.s1, u) + slots[i][0] * S.length;
        const w = where(L, m, s, tide.level), b = slots[i][1] * S.length * (G.side || 1), x = w.x + w.nx * b, y = w.y + w.ny * b, heading = Math.atan2(w.dx, w.dy);
        const floor = Math.max(0.4, tide.level - m.bed(s) - S.belly - 0.3), born = (k * L.seconds) - G.phase * L.seconds, here = isHere(seed, S, place, G, L, k, size, i, born);
        let state = q.state, f = 0, depth, moment = false, shown = false, name = q.state;
        const at = tau - q.t0;
        if (state !== 'travel') { shown = q.used && !(L.gate && where(L, m, q.s0 + slots[i][0] * S.length, levelAgo(place, tide, at)).held) && here && unit(seed, ph, gh, k * 1024 + q.mark * 8 + i, SALT.sea) < seaShare(S, weather.sea01);
          if (state === 'log' && S.rest && S.rest.spyhop) { const sp = secs(S, 'spyhop'); if (unit(seed, ph, gh, k, SALT.spy) < S.rest.spyhop && Math.floor(unit(seed, ph, gh, k, SALT.spyWho) * size) === i && q.t1 - tau <= sp) { name = 'spyhop'; } } }
        if (state !== 'travel' && shown) { state = name; const st = stateOf(S, state), a = name === 'spyhop' ? at - (q.t1 - q.t0 - secs(S, 'spyhop')) : at; f = st.loop ? Math.floor(a * 1000 / st.ms) % st.frames : Math.min(st.frames - 1, Math.floor(a * 1000 / st.ms)); depth = st.depth[f]; moment = here && st.moment.indexOf(f) >= 0; }
        else { if (state !== 'travel') depth = Math.min(floor, T0(S)); else { let p = null, n = null; for (let z = j - 1; z >= 0; z--) if (O[z].state !== 'travel') { p = O[z]; break; } for (let z = j + 1; z < O.length; z++) if (O[z].state !== 'travel') { n = O[z]; break; } const D = (e, end) => { if (!e) return null; const st = stateOf(S, e.state); return end ? Math.min(S.deep, st.depth[st.frames - 1]) : Math.min(T0(S), st.depth[0]); }; depth = under(S, D(p, true), D(n, false), q, tau, floor); }
          state = 'travel'; const st = stateOf(S, 'travel'); f = Math.floor(fmod(tt * 1000 / st.ms, st.frames)); }
        rows.push({ present: here, changing: !!w.changing, x, y, heading: heading < 0 ? heading + TAU : heading, depth, state, frame: f, moment, speed: Math.abs(q.s1 - q.s0) / (q.t1 - q.t0), left: state === 'travel' ? 0 : O[runEnd(O, j)].t1 - tau, run: state === 'travel' ? 0 : O[runEnd(O, j)].s1 - lerp(q.s0, q.s1, u), animal: i }); }
      return rows; }

    /* out of hours, out of season or too few: a whole cycle at a time, so nobody comes or goes at the surface */
    function clock(sec) { const d = Math.floor(sec / DAY); return { day: d, hour: (sec / DAY - d) * 24, season: SEASONS[fmod(Math.floor(d / SEASON_DAYS), 4)] }; }
    function groupSize(seed, S, place, G, L, k) { const c = clock(k * L.seconds - G.phase * L.seconds); return S.group[0] + Math.min(S.group[1] - S.group[0], Math.floor(unit(seed, hashId(place.id), hashId(G.id), c.day, SALT.size) * (S.group[1] - S.group[0] + 1))); }
    function isHere(seed, S, place, G, L, k, size, i, born) { const c = clock(born), sz = groupSize(seed, S, place, G, L, k); if (i >= sz) return false; if (S.seasons.indexOf(c.season) < 0) return false; let ok = false; for (const [a, b] of S.hours) if (c.hour >= a && c.hour < b) ok = true; return ok; }

    /* the place on the loop. A loop with a shallow end has a second way round for low water, the same length and always
       in the deep. The tide slides everyone from one to the other, slowly enough to swim, and nobody surfaces on the
       changed stretch until the shallow end is fully open. */
    function where(L, m, s, level) { const p = m.pt(s), d = m.dir(s), g = L.gate, o = { x: p[0], y: p[1], dx: d[0], dy: d[1], nx: d[1], ny: -d[0], held: false }; if (!g) return o;
      const q = fmod(s + m.len / 2, m.len) - m.len / 2; if (Math.abs(q) >= g.reach) return o; const w = 1 - smooth(g.shut, g.open, level); if (w <= 0) return o;
      const Q = g.loop, n = Q.length - 1, at = (e) => { const u = clamp(e / (2 * g.reach), 0, 1) * n, i = Math.min(n - 1, Math.floor(u)); return [lerp(Q[i][0], Q[i + 1][0], u - i), lerp(Q[i][1], Q[i + 1][1], u - i)]; }, bl = (e) => { const a = m.pt(e - g.reach), b = at(e); return [lerp(a[0], b[0], w), lerp(a[1], b[1], w)]; };
      const e0 = q + g.reach, ka = at(Math.max(0, e0 - 1.5)), kb = at(Math.min(2 * g.reach, e0 + 1.5)), kl = Math.hypot(kb[0] - ka[0], kb[1] - ka[1]) || 1, wn = w * smooth(0, 5, Math.min(e0, 2 * g.reach - e0)); const tight = 1 - 0.8 * 4 * w * (1 - w) * smooth(0, 12, Math.min(e0, 2 * g.reach - e0));      // side by side: blend the two sides, not the two headings
      const e = q + g.reach, c = bl(e), a = bl(Math.max(0, e - 1.5)), b = bl(Math.min(2 * g.reach, e + 1.5)), k = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, near = smooth(0, 5, Math.min(e, 2 * g.reach - e)); let dx = lerp(d[0], (b[0] - a[0]) / k, near), dy = lerp(d[1], (b[1] - a[1]) / k, near); const l = Math.hypot(dx, dy) || 1; return { x: c[0], y: c[1], dx: dx / l, dy: dy / l, nx: tight * lerp(d[1], (kb[1] - ka[1]) / kl, wn), ny: tight * lerp(-d[0], -(kb[0] - ka[0]) / kl, wn), held: true, changing: w > 0.02 && w < 0.98 }; }
    // the level a few seconds ago, from the level now: a surfacing that has begun is finished
    function levelAgo(place, tide, ago) { const T = place.tide, A = T.amplitude, L = clamp(tide.level - T.mean, -A, A), w = TAU / (T.hours / 24 * DAY), ph = Math.acos(L / A) * (tide.rising ? -1 : 1); return T.mean + A * Math.cos(ph - w * ago); }

    /* ---- boats ----------------------------------------------------------------------------------------------
       s = { speciesId, placeId, animal, want: this tick's schedule row, next: optional }, plus what react wrote last time.
       hulls = [{x, y, bowX, bowY, halfLength, halfBeam, vx, vy}]. Returns the new state; draw x, y, heading, depth, state, frame. */
    const surf = (S, n) => S.surface.indexOf(n) >= 0;
    function react(prev, hulls, dt, level) { const s = Object.assign({}, prev), S = data.species[s.speciesId], w = s.want, half = S.length / 2, R = S.react; s.t = (s.t || 0) + dt; const side = s.side || (s.side = s.animal % 2 ? -1 : 1);
      if (!s.mode) { Object.assign(s, { mode: 'calm', x: w.x, y: w.y, heading: w.heading, depth: w.depth, state: w.state, frame: w.frame, moment: w.moment, sink: 0, shy: 0, hold: false, was: w.state }); if (surf(S, w.state) && (blocked(s, S, hulls, w) || hulls.some((h) => threatens(h, w.x, w.y, half, S.leadScale, side, 0)))) { s.hold = true; s.state = 'travel'; s.depth = S.states.travel.depth[0]; s.moment = false; } }   // a place that loads with a hull on top of it: nobody saw it, so it is under
      s.shy = Math.max(0, s.shy - dt); const lv = level == null ? 0 : level;
      const X = s.x, Y = s.y; let thr = null; for (const h of hulls) { const q = threatens(h, X, Y, half, S.leadScale, side, 0); if (q && (!thr || q.ahead < thr.ahead)) thr = q; }
      const up = surf(S, s.state) && s.sink < S.sunk;
      const enter = (mode) => { s.mode = mode; s.t = 0; };
      const travelFrame = () => { const st = stateOf(S, 'travel'); s.state = 'travel'; s.frame = Math.floor(fmod(s.t * 1000 / st.ms, st.frames)); s.moment = false; };
      if (s.mode === 'calm') {
        const begins = surf(S, w.state) && !(surf(S, s.was)); if (begins) s.hold = blocked(s, S, hulls, w); if (!surf(S, w.state)) s.hold = false;
        if (surf(S, w.state) && !s.hold && !up && s.sink <= 0 && blocked(s, S, hulls, w)) s.hold = true;
        if (thr) { s.shy = R.shySeconds; s.flee = thr.heading; s.left = up ? w.left : 0; s.ev = s.state; s.evT = 0; if (up) enter('dive'); else { s.turn = Math.sin(thr.heading - s.heading) > 0 ? 'veer_right' : 'veer_left'; enter('veer'); } }
        else { s.x = w.x; s.y = w.y; s.heading = w.heading; if (s.hold) { travelFrame(); s.t += 0; s.depth = Math.min(S.states.travel.depth[0], Math.max(0.4, lv - bed(s, s.x, s.y) - S.belly - 0.3)); } else { s.depth = w.depth; s.state = w.state; s.frame = w.frame; s.moment = w.moment; } s.was = w.state; return s; } }
      s.was = w.state;
      if (thr) { s.flee = thr.heading; s.shy = R.shySeconds; }
      const water = Math.max(0.4, lv - bed(s, s.x, s.y) - S.belly - 0.3);
      if (s.mode === 'dive') { // finish the movement it is in, but sink through it: the live water line covers it
        const st = stateOf(S, s.ev); s.evT += dt; s.sink += R.sinkSpeed * dt; swim(s, S, s.heading, stateOf(S, s.ev).v || S.cruise * 0.6, dt, lv); s.left -= dt; s.moment = false;
        if (!st.loop) s.frame = Math.min(st.frames - 1, s.frame + (s.evT * 1000 >= st.ms ? 1 : 0)); if (s.evT * 1000 >= st.ms) s.evT = 0; s.depth = Math.min(Math.max(water, 0.4), st.depth[s.frame] + s.sink);
        if (s.sink >= S.sunk) { s.sink = 0; s.depth = Math.max(s.depth, Math.min(water, S.states.travel.depth[0])); s.turn = Math.sin(s.flee - s.heading) > 0 ? 'veer_right' : 'veer_left'; enter('veer'); } return s; }
      if (s.mode === 'veer') { const st = stateOf(S, s.turn); s.frame = Math.min(st.frames - 1, Math.floor(s.t * 1000 / st.ms)); s.state = s.turn; s.moment = false; s.depth = toward(s.depth, Math.min(water, S.deep), R.sinkSpeed * dt); swim(s, S, s.flee, R.fleeSpeed * 0.8, dt, lv); if (s.t >= secs(S, s.turn)) enter('under'); return s; }
      if (s.mode === 'under') { travelFrame(); s.depth = toward(s.depth, Math.min(water, S.deep), R.sinkSpeed * dt); swim(s, S, s.flee, R.fleeSpeed, dt, lv); let clear = !thr; for (const h of hulls) if (nearPath(h, s.x, s.y) < 25 + half) clear = false; if (clear && s.t > R.underSeconds) enter('return'); if (s.t > R.giveUpSeconds && !thr) enter('return'); return s; }
      if (s.mode === 'return') { travelFrame(); if (thr) { enter('under'); return s; } s.depth = toward(s.depth, Math.min(water, S.deep), R.sinkSpeed * dt); const dx = w.x - s.x, dy = w.y - s.y, d = Math.hypot(dx, dy), sp = Math.min(R.returnSpeed, d / dt); if (d > 1e-6) { const hd = Math.atan2(dx, dy); if (d < 3) { s.heading = turnTo(s.heading, hd, R.turnRate * dt); s.x += dx / d * sp * dt; s.y += dy / d * sp * dt; } else swim(s, S, hd, sp, dt, lv, true); }
        if (Math.hypot(w.x - s.x, w.y - s.y) < 0.2 && !surf(S, w.state) && Math.abs(w.depth - s.depth) < 0.5 + S.deep) { s.depth = toward(s.depth, w.depth, R.sinkSpeed * dt); if (Math.abs(s.depth - w.depth) < 0.35) { s.sink = 0; s.hold = false; enter('calm'); } } return s; }
      return s; }
    const toward = (a, b, d) => a < b ? Math.min(b, a + d) : Math.max(b, a - d);
    const turnTo = (a, b, d) => { let q = fmod(b - a + Math.PI, TAU) - Math.PI; q = clamp(q, -d, d); return fmod(a + q, TAU); };
    const bed = (s, x, y) => data.bedAt(s.placeId, x, y);
    function swim(s, S, to, v, dt, lv, straight) { s.heading = turnTo(s.heading, to, S.react.turnRate * dt); const go = straight ? to : s.heading; for (const off of [0, 0.5, -0.5, 1, -1, 1.6, -1.6, 2.4, -2.4, Math.PI]) { const h = go + off, x = s.x + Math.sin(h) * v * dt, y = s.y + Math.cos(h) * v * dt, ax = s.x + Math.sin(h) * S.length, ay = s.y + Math.cos(h) * S.length; if (lv - bed(s, x, y) >= S.minWater && lv - bed(s, ax, ay) >= S.minWater && !inKeepOff(s.placeId, ax, ay)) { if (off) s.heading = turnTo(s.heading, h, S.react.turnRate * dt * 2); s.x = x; s.y = y; return; } } }
    const inKeepOff = (p, x, y) => data.places[p].keepOff.some((k) => k.half ? Math.hypot(Math.max(0, Math.abs(x - k.x) - k.half[0]), Math.max(0, Math.abs(y - k.y) - k.half[1])) < (k.margin || 0) || (Math.abs(x - k.x) < k.half[0] && Math.abs(y - k.y) < k.half[1]) : false);
    // the line a moving hull runs along: 50 m behind her to 20 s ahead
    function nearPath(h, x, y) { const sp = Math.hypot(h.vx, h.vy); if (!(sp > FLUSH.moving)) return Infinity; const vx = h.vx / sp, vy = h.vy / sp, a = clamp((x - h.x) * vx + (y - h.y) * vy, -50, sp * 20 + h.halfLength); return Math.hypot(x - h.x - vx * a, y - h.y - vy * a) - h.halfBeam; }
    /* may it come up here and now? never within 3 m and half a length of any hull, never where a moving one will be
       before it is done, and for a while after a fright never within 25 m of her path */
    function blocked(s, S, hulls, w) { const half = S.length / 2, need = 3 + half, T = w.left || 3; for (const h of hulls) { for (const q of [0, 0.25, 0.5, 0.75, 1]) { const x = w.x + Math.sin(w.heading) * (w.run || 0) * q, y = w.y + Math.cos(w.heading) * (w.run || 0) * q; if (outline(h, x, y) < need + 0.5) return true; if (threatens(h, x, y, half, S.leadScale, 1, T)) return true; } if (s.shy > 0 && nearPath(h, w.x, w.y) < 25 + half) return true; } return false; }
    return { schedule, react, script, lane, clock, seaShare, data };
  }
  root.SeaMammalHabits = { create, hashId, mix, unit, SALT, FLUSH, leadMetres, threatens, outline, DAY, SEASONS };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.SeaMammalHabits;
})(typeof globalThis !== 'undefined' ? globalThis : this);
