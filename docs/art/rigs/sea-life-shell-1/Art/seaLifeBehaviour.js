/* SEA LIFE, BEHAVIOUR of the lobster and the two crabs in shallow water.  Plain arithmetic: no state kept, nothing saved.
   The same inputs give the same answer in any order.  Words and hash as in BenthicMovement.cs and StableHash.cs.

     schedule(seed, speciesId, placeId, slotId, { totalSeconds, flowSeconds, hour, dayIndex, season }, { level, rising, cycle })
       -> { present, x, y, heading, state, frame, moment, activity, underStone }
       heading: degrees clockwise from north, where the BODY faces.  A sidling crab travels to its own right (heading + 90);
       to go left the frames run backward.  row = round(heading / 45) mod 8.
     react(state, { distance, closingSpeed }, dt) -> { phase, phaseSeconds, settle, kind }

   HOW A DAY IS MADE.  flowSeconds is cut into rounds.  A round is a stay at home, then perhaps a trip: leave home, walk out,
   stay, walk back, settle.  Whether the trip is made is chosen from the hour, the season and the hash, and only if the tide
   formula says that every step of it will have the water it needs.  At home an animal stands in the open only while the
   water there stays deep enough for the whole of that stay; else it is dug in (crabs) or drawn in under its stone (lobster).
   The green crab's round is one tide: up the mud before high water, back down after it.
   Exposes globalThis.SeaLifeBehaviour. */
(function (root) {
  'use strict';
  /* EVERY NUMBER, with its unit.  "ours": chosen here, not from a source; tune freely. */
  const TABLE = {
    clock: { secondsPerHour: 75, hoursPerDay: 24, daysPerSeason: 28 },
    tide: { amplitudeMetres: 2.2, neapFraction: 0.45, envelopeHours: 336, periodHours: 12.4206, phaseHours: 1, highWaterTurn: 0.25 },
    water: { leastMetres: 0.3, spareMetres: 0.05, lookStepSeconds: 8 },
    species: {
      'fish.lobster': { kind: 'lobster', shelter: 'stone', gait: 'walk', speedMetresPerSecond: 0.07, homeSeconds: 70, awaySeconds: 90, settleSeconds: 7, turnDegreesPerSecond: 90, drawInMetres: 0.35, displaySeconds: 3, displayChance: 0.4,
        out: { nightFromHour: 21.3, nightToHour: 5.5, night: 0.95, dusk: 0, day: 0 }, winter: 0.5 },
      'fish.rock_crab': { kind: 'crab', shelter: 'dig', gait: 'sidle', speedMetresPerSecond: 0.16, homeSeconds: 45, awaySeconds: 50, settleSeconds: 1.5, turnDegreesPerSecond: 180, displaySeconds: 3, displayChance: 0.35,
        out: { nightFromHour: 21, nightToHour: 5.5, night: 0.6, dusk: 0.9, day: 0.45 }, winter: 0.4 },
      'fish.green_crab': { kind: 'greencrab', shelter: 'dig', gait: 'sidle', speedMetresPerSecond: 0.085, stayHours: 4, settleSeconds: 1.5, turnDegreesPerSecond: 180, awaySeconds: 24, displaySeconds: 3, displayChance: 0.35,
        out: { nightFromHour: 21, nightToHour: 5.5, night: 0.95, dusk: 0.95, day: 0.9 }, winter: 0.4 },
    },
    duskFromHour: 19, duskToHour: 21,
    digSeconds: 0.64, frames: { walk: [4, 0.14], sidle: [4, 0.12], rest: [2, 0.9], feed: [4, 0.2], burrow: [4, 0.16] },
    react: { noticeMetres: 2.5, defendMetres: 1.8, leaveMetres: 1.2, rushSeconds: 1.0, rearSeconds: 0.5, calmAfterSeconds: 2, quietBeforeReturnSeconds: 20, returnSeconds: 15,
      awaySeconds: { lobster: 0.84, crab: 2.5, greencrab: 2.5 }, awayMetresPerSecond: { lobster: 1.14, crab: 0.16, greencrab: 0.085 } },
    /* metres, x east, y north; high: the highest ground on any of a slot's paths, 0 = mean water.  Every path is proved against the game's own maps */
    places: {
      stp_landing_weed: [
        { slot: 'a', species: 'fish.lobster', home: [209.25, 12.75], homeGround: -1.00, high: -1.00, away: [[212.0784, 9.9216], [210.6181, 8.9912]] },
        { slot: 'b', species: 'fish.lobster', home: [213.25, 14.25], homeGround: -1.06, high: -1.05, away: [[215.3021, 8.6118], [217.4926, 10.0074]] }],
      stp_landing_shelf: [
        { slot: 'a', species: 'fish.lobster', home: [238.25, 32.75], homeGround: -3.19, high: -2.99, away: [[242.4926, 28.5074], [240.3021, 27.1118]] },
        { slot: 'b', species: 'fish.lobster', home: [242.25, 34.25], homeGround: -3.85, high: -3.72, away: [[246.4926, 30.0074], [244.3021, 28.6118]] }],
      stp_west_ledges: [
        { slot: 'a', species: 'fish.lobster', home: [-22.25, -54.75], homeGround: -2.01, high: -1.92, away: [[-19.4216, -57.5784], [-18.0074, -58.9926]] }],
      stp_west_silt: [
        { slot: 'a', species: 'fish.rock_crab', home: [-56.25, -31.25], homeGround: -2.44, high: -2.43, away: [[-51.5515, -29.5399], [-53.2189, -29.5]] },
        { slot: 'b', species: 'fish.rock_crab', home: [-59.75, -35.25], homeGround: -2.45, high: -2.42, away: [[-63.2855, -38.7855], [-62.2249, -37.7249]] },
        { slot: 'c', species: 'fish.green_crab', home: [-58.75, -32.75], homeGround: -2.43, high: -1.20, away: [[-62.25, -32.75]], forage: null }],
      stp_north_east_mud: [
        { slot: 'a', species: 'fish.green_crab', home: [130.25, 130.25], homeGround: -1.84, high: -1.12, away: [[128.1662, 118.4323]], forage: [130.1662, 118.4323] },
        { slot: 'b', species: 'fish.green_crab', home: [123.25, 122.25], homeGround: -1.56, high: -0.99, away: [[123.25, 112.25]], forage: [125.25, 112.25] },
        { slot: 'c', species: 'fish.rock_crab', home: [127.25, 124.25], homeGround: -1.53, high: -1.52, away: [[124.25, 124.25], [124.2956, 123.7291]] }],
    },
  };
  const HOUR = TABLE.clock.secondsPerHour, TAU = Math.PI * 2;
  // ---- StableHash.cs ---------------------------------------------------------------------------------------------------
  const PRIME = 16777619, byte = (h, b) => Math.imul(h ^ b, PRIME) >>> 0;
  const foldInt = (h, v) => { for (let i = 0; i < 4; i++) h = byte(h, (v >>> (i * 8)) & 255); return h; };
  const foldText = (h, s) => { for (let i = 0; i < s.length; i++) { const c = s.charCodeAt(i); h = byte(h, c & 255); h = byte(h, c >> 8); } return h; };
  const finalize = (h) => { h = (h ^ (h >>> 15)) >>> 0; h = Math.imul(h, 2246822519) >>> 0; return (h ^ (h >>> 13)) >>> 0; };
  const unit = (h) => finalize(h) / 4294967296;
  // ---- TideModel.cs ----------------------------------------------------------------------------------------------------
  function levelAt(t) { const T = TABLE.tide, h = t / HOUR; return T.amplitudeMetres * (T.neapFraction + (1 - T.neapFraction) * (0.5 + 0.5 * Math.cos(TAU * h / T.envelopeHours))) * Math.sin(TAU * (h + T.phaseHours) / T.periodHours); }
  const cycleAt = (t) => Math.floor((t / HOUR + TABLE.tide.phaseHours) / TABLE.tide.periodHours - TABLE.tide.highWaterTurn);
  const highWater = (c) => ((c + TABLE.tide.highWaterTurn) * TABLE.tide.periodHours - TABLE.tide.phaseHours) * HOUR;
  // the least level between two times: the tide is smooth, so a look every few seconds and at both ends is enough with the spare
  function least(a, b, shift) { let m = Math.min(levelAt(a), levelAt(b)); for (let t = a; t < b; t += TABLE.water.lookStepSeconds) m = Math.min(m, levelAt(t)); return m + shift; }

  const mod = (a, n) => ((a % n) + n) % n, bearing = (a, b) => mod(Math.atan2(b[0] - a[0], b[1] - a[1]) * 180 / Math.PI, 360), far = (a, b) => Math.hypot(b[0] - a[0], b[1] - a[1]);
  const turn = (a, b, k) => mod(a + (mod(b - a + 180, 360) - 180) * Math.max(0, Math.min(1, k)), 360);
  const playing = (state, t) => { const [n, s] = TABLE.frames[state]; return Math.floor(mod(t, n * s) / s) % n; };
  const slotOf = (placeId, slotId) => (TABLE.places[placeId] || []).find((s) => s.slot === slotId);

  // ---- one trip as a list of legs: { from, to, seconds, state, heading, back } ------------------------------------------
  const FACE = { stone: 180, dig: 180 };                            // at home the body faces the camera, out of its stone
  function trip(Sp, slot, away, h) {
    const L = [], still = (p, s, state, heading, moment) => L.push({ from: p, to: p, seconds: s, state, heading, moment: moment || '' }), v = Sp.speedMetresPerSecond;
    const go = (a, b, heading, back) => L.push({ from: a, to: b, seconds: far(a, b) / v, state: Sp.gait, heading, back: !!back, moment: '' });
    const show = unit(foldInt(h, 11)) < Sp.displayChance, stay = (p, s, heading) => { const d = show ? Sp.displaySeconds : 0, a = (s - d) / 2; still(p, a, 'feed', heading); if (show) still(p, d, 'defend', heading, 'claw_display'); still(p, a, 'feed', heading); };
    if (Sp.gait === 'walk') { const out = bearing(slot.home, away), home = mod(out + 180, 360); still(slot.home, Sp.settleSeconds, 'rest', out); go(slot.home, away, out); stay(away, Sp.awaySeconds, out); go(away, slot.home, home); still(slot.home, Sp.settleSeconds, 'rest', FACE.stone); }
    else {                                                           // a crab goes out to its right and comes back to its left, the body turned one way all along
      const face = mod(bearing(slot.home, away) - 90, 360); still(slot.home, Sp.settleSeconds, 'rest', face); go(slot.home, away, face);
      if (Sp.stayHours) { const time = Sp.stayHours * HOUR, f = slot.forage && far(away, slot.forage) / v, loop = f ? 2 * f + 2 * Sp.awaySeconds : time, n = Math.max(1, Math.floor(time / loop)), spare = (time - (f ? n * loop : 0)) / 2;
        if (!f) stay(away, time, face); else { const g = mod(bearing(away, slot.forage) - 90, 360); still(away, spare, 'rest', g); for (let i = 0; i < n; i++) { still(away, Sp.awaySeconds, 'feed', g); go(away, slot.forage, g); if (i === 0) stay(slot.forage, Sp.awaySeconds, g); else still(slot.forage, Sp.awaySeconds, 'feed', g); go(slot.forage, away, g, true); } still(away, spare, 'rest', face); } }
      else stay(away, Sp.awaySeconds, face);
      go(away, slot.home, face, true); still(slot.home, Sp.settleSeconds, 'rest', FACE.dig);
    }
    return L;
  }
  const total = (L) => L.reduce((a, l) => a + l.seconds, 0);
  // a bed-time round: when its stay at home starts, when its trip starts and ends (all on the flow clock)
  function round(Sp, slot, h0, n) {
    const h = foldInt(h0, n), away = slot.away[Math.floor(unit(foldInt(h, 3)) * slot.away.length)], legs = trip(Sp, slot, away, h), D = total(legs);
    return { h, legs, D };
  }
  function roundAt(Sp, slot, h0, n) {                               // rounds of the lobster and the rock crab: one length, so any time finds its own
    const longest = 2 * Sp.settleSeconds + Sp.awaySeconds + 2 * Math.max(...slot.away.map((a) => far(slot.home, a))) / Sp.speedMetresPerSecond, P = Sp.homeSeconds + longest;
    const r = round(Sp, slot, h0, n), start = n * P - unit(h0) * P; return Object.assign(r, { start, leave: start + Sp.homeSeconds, back: start + Sp.homeSeconds + r.D, end: start + P });
  }
  function chance(Sp, t, season) { const hr = mod(t / HOUR, 24), O = Sp.out, base = hr >= TABLE.duskFromHour && hr < TABLE.duskToHour ? O.dusk : hr >= O.nightFromHour || hr < O.nightToHour ? O.night : O.day; return season === 3 ? base * Sp.winter : base; }

  function schedule(seed, speciesId, placeId, slotId, time, tide) {
    const none = { present: false, x: 0, y: 0, heading: 180, state: 'rest', frame: 0, moment: '', activity: 'Sheltering', underStone: false }, slot = slotOf(placeId, slotId), Sp = TABLE.species[speciesId];
    if (!slot || !Sp || slot.species !== speciesId) return none;
    const t = time.totalSeconds, flow = time.flowSeconds == null ? t : time.flowSeconds, gap = t - flow, shift = tide && tide.level != null ? tide.level - levelAt(t) : 0, W = TABLE.water, need = W.leastMetres + W.spareMetres;
    const h0 = foldText(foldInt(2166136261, seed | 0), `${placeId}/${slotId}/${speciesId}`), stone = Sp.shelter === 'stone';
    const made = (r) => { if (r.made == null) { const a = r.leave + gap, b = r.back + gap; r.made = unit(foldInt(r.h, 7)) < chance(Sp, a, time.season) && least(a, b, shift) - Math.max(slot.high, slot.homeGround) >= need;
      if (r.made && stone) { const hb = mod(b / HOUR, 24); r.made = hb >= Sp.out.nightFromHour || hb < Sp.out.nightToHour; } } return r.made; };
    const wetHome = (a, b) => least(a + gap, b + gap, shift) - slot.homeGround >= need;
    // the round we are in, and the stretches of it: at home, out, at home
    let r, next, prev;
    if (Sp.stayHours) { const c = cycleAt(t + 0.5 * TABLE.tide.periodHours * HOUR), one = (n) => { const q = round(Sp, slot, h0, n), mid = highWater(n) - gap; return Object.assign(q, { leave: mid - q.D / 2, back: mid + q.D / 2 }); }, R = [one(c - 1), one(c), one(c + 1)];
      R.forEach((q, i) => { q.start = i ? R[i - 1].back : q.leave - 1; }); [prev, r, next] = R; if (flow < r.start) return none; if (flow >= r.back) { prev = r; r = next; } }
    else { const P = roundAt(Sp, slot, h0, 0), len = P.end - P.start, n = Math.floor((flow - P.start) / len); r = roundAt(Sp, slot, h0, n); next = roundAt(Sp, slot, h0, n + 1); prev = roundAt(Sp, slot, h0, n - 1);
      if (flow >= r.back) { prev = r; r = next; r.start = prev.back; } else r.start = prev.back; }
    const out = made(r) && flow >= r.leave && flow < r.back, S = { present: true, x: slot.home[0], y: slot.home[1], heading: FACE[Sp.shelter], state: 'rest', frame: playing('rest', flow), moment: '', activity: stone ? 'Sheltering' : 'Resting', underStone: stone };
    if (out) {
      let e = flow - r.leave, i = 0; while (i + 1 < r.legs.length && e >= r.legs[i].seconds) e -= r.legs[i++].seconds;
      const l = r.legs[i], k = l.seconds ? Math.min(1, e / l.seconds) : 1, before = i ? r.legs[i - 1].heading : FACE[Sp.shelter], swing = Math.abs(mod(l.heading - before + 180, 360) - 180) / Sp.turnDegreesPerSecond, f = TABLE.frames[l.state];
      S.x = l.from[0] + (l.to[0] - l.from[0]) * k; S.y = l.from[1] + (l.to[1] - l.from[1]) * k; S.heading = l.from === l.to && swing ? turn(before, l.heading, e / swing) : l.heading; S.state = l.state; S.frame = f ? playing(l.state, e) : 0; if (l.back) S.frame = f[0] - 1 - S.frame; S.moment = l.moment;
      S.activity = l.from === l.to ? 'Resting' : Sp.gait === 'walk' ? 'Walking' : 'Scuttling'; S.underStone = stone && (i === 0 || i === r.legs.length - 1);
      if (!S.underStone || !stone) { /* in the open */ }
      const atHome = i === 0 || i === r.legs.length - 1; if (atHome) tuck(i === 0, e, l.seconds);
      return S;
    }
    /* at home.  Stretches between trips are cut at every round's leaving and coming home; one that has water all through is spent in
       the open, any other hidden.  The change is made inside the open stretch, never in plain sight. */
    const parts = cuts(), at = parts.findIndex((p) => flow < p.b), p = parts[at], open = p.open; if (!open) return Object.assign(S, { present: false, state: stone ? 'rest' : 'burrow', frame: stone ? 0 : 3, activity: 'Sheltering' });
    const pre = parts[at - 1], post = parts[at + 1];
    if (post && !post.open && !post.trip) hide(p.b - flow); if (pre && !pre.open && !pre.trip) hide(flow - p.a);
    return S;
    function cuts() { const len = Math.max(1, Math.ceil((r.leave - r.start) / 60)), P = []; const add = (a, b, trip) => { if (b - a > 1e-9) P.push(trip ? { a, b, trip: true, open: true } : { a, b, open: wetHome(a - 1, b + 1) }); };
      const spread = (a, b) => { const n = Math.max(1, Math.ceil((b - a) / 60)); for (let i = 0; i < n; i++) add(a + (b - a) * i / n, a + (b - a) * (i + 1) / n); };
      add(prev.leave, prev.back, made(prev)); if (!made(prev)) { P.length = 0; spread(prev.leave, prev.back); } spread(r.start, r.leave); if (made(r)) add(r.leave, r.back, true); else spread(r.leave, r.back); spread(r.back, next.leave); return P; }
    // s seconds from being hidden: a crab digs in or comes up, a lobster draws in under its stone or comes out to its door
    function hide(s) { const n = TABLE.frames.burrow; if (stone) { const far0 = Sp.drawInMetres, k = Math.min(1, s * Sp.speedMetresPerSecond / far0); S.y = slot.home[1] + far0 * (1 - k); if (k < 1) { S.state = 'walk'; S.frame = 3 - playing('walk', s); } } else if (s < TABLE.digSeconds) { S.state = 'burrow'; S.frame = Math.max(0, n[0] - 1 - Math.floor(s / n[1])); S.moment = ''; } }
    // a trip that starts or ends beside a hidden stay: come up first, or dig in last
    function tuck(first, e, len) { const a = first ? r.start : r.back, b = first ? r.leave : next.leave, n = Math.max(1, Math.ceil((b - a) / 60)), near = first ? [a + (b - a) * (n - 1) / n, b] : [a, a + (b - a) / n]; if (!wetHome(near[0] - 1, near[1] + 1)) hide(first ? e : len - e); }
  }

  // ---- when somebody comes near ---------------------------------------------------------------------------------------
  function react(state, near, dt) {
    const R = TABLE.react, s = state || {}, kind = s.kind || 'lobster', d = near.distance, rush = near.closingSpeed > 0 && d / near.closingSpeed < R.rushSeconds && d < R.noticeMetres;
    let phase = s.phase || 'calm', time = (s.phaseSeconds || 0) + dt, settle = d > R.noticeMetres ? (s.settle || 0) + dt : 0;
    const to = (p) => { phase = p; time = 0; }, leave = d < R.leaveMetres || rush;
    if (phase === 'calm') { if (leave) to('defend'); else if (d < R.noticeMetres) to('rear'); }
    else if (phase === 'rear') { if (leave || (d < R.defendMetres && time >= R.rearSeconds)) to('defend'); else if (settle >= R.calmAfterSeconds) to('calm'); }
    else if (phase === 'defend') { if (leave && time >= R.rearSeconds) to('away'); else if (settle >= R.calmAfterSeconds) to('calm'); }
    else if (phase === 'away') { if (time >= R.awaySeconds[kind]) to('hidden'); }
    else if (phase === 'hidden') { if (settle >= R.quietBeforeReturnSeconds) to('return'); }
    else if (phase === 'return') { if (d < R.noticeMetres) to('away'); else if (time >= R.returnSeconds) to('calm'); }
    return { phase, phaseSeconds: time, settle, kind };
  }
  root.SeaLifeBehaviour = { TABLE, schedule, react, levelAt, cycleAt, highWater, bearing, hash: { foldInt, foldText, finalize, unit } };
})(typeof globalThis !== 'undefined' ? globalThis : this);
