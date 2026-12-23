/* RIG 13 ADD-ON: THE DANCE (globalThis.CharacterIso13.DANCE). A waltz that turns and goes round the floor, and a second, different couple dance.

   ONE SPOT, ONE FACING, ONE CLOCK. Both dancers of a couple are drawn at the SAME spot (the couple's middle) and the SAME facing. The clips carry the
   rest: each figure stands off that spot, he facing the way of it and she facing him, and they turn round each other inside the picture. The clock is
   the tavern band's: 66 beats a minute, three beats a bar, four frames a beat, 227 ms a frame. Frame k of one is always frame k of the other.

   THE WALTZ (waltzLead, waltzFollow). Four bars, twelve beats, 48 frames. The couple turns a quarter turn a bar, clockwise, against its line of
   travel, and the line goes round the floor counter-clockwise, as a dance floor does: a quarter of the way round in one loop, on a circle of
   WALTZ.radius. So one loop is one side of the floor, and four loops are once round. THE GAME: put the couple's middle on the circle at one of eight
   places, facing along it (a facing is 45 degrees of circle); move the middle along the circle at WALTZ.speed while the loop plays, the facing held; at each
   wrap turn the facing a quarter to the left (-90) and play on. Nothing jumps and no foot slides, because the steps were set down on that circle.
   It has to be four bars: a quarter turn a bar comes back to where it began after four, and a travelling loop can only close there.
   Two couples start at opposite sides of the one circle and stay a whole circle's width apart all evening.

   THE TWO-HAND TURN (twoHandTurn). Two bars, six beats, 24 frames, on one spot: at arm's length, both hands joined, going round each other to the left and
   opening and closing as they go. One clip serves both dancers: the partner plays the same clip at the same spot facing the other way. A loop turns
   them half round, so at each wrap each dancer's facing goes on by 180.

   THE STEP IN AND OUT are two beats each, on the spot: from standing (idle's own picture, at the dancer's own place off the couple's middle) into frame 0
   of the loop, and out of it again with a nod.

   PINS (pins.life). at: the dancer's own place from the couple's middle (metres, figure frame), to sort by; heading_deg: which way he or she faces now, from the
   clip's facing; beat; step: which foot stands; contact: what each hand is on; joined: the joined hands' point; partner { clip, at, facing_deg }.
   DANCE.front(clip, frame, dir) says who is drawn in front at each of the eight headings. LOAD ORDER: after .life, before .poses. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C || !C.LIFE) throw new Error('characterIsoRig13.dance.js: load characterIsoRig13.life.js first');
  if (C.DANCE) return;
  const X = C.LIFE.lib, { clip, pair, add, sub, mul, len, lerp, lerp3, clamp01, sm, seg, hump, G, SIDES, cp, base, copy, spin, palm, toward, turned, mix, rockFoot, face, pin, r4, DEG } = X;
  const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], BEAT_MS = C.TAVERN.BEAT_MS, FPB = C.TAVERN.TUNABLES.tempo.framesPerBeat;
  /* apart: from one dancer's middle to the other's, ahead (wide enough that the broadest two stay two figures); side: the follow a little to his right. turn: degrees a beat, against the line of travel.
     hold: hands of the pair at rest (x to his right, y toward her, z from the floor; not scaled, so a tall and a short dancer meet). */
  const WALTZ = { beats: 12, apart: 0.61, side: 0.16, radius: 1.25, lap_loops: 4, turnPerBeat: 30, linePerLoop: -90, swing: 0.90, lift: 0.030, width: [0.085, 0.125, 0.060], drop: 0.040, rise: 0.022, heel: 11, weight: 0.219,
    joined: [-0.405, 0.005, 1.33], side_: [0.222, 0.195, 1.169], arm: [0.137, -0.17, 1.25], poleLead: [0.55, 0, -0.85], poleFollow: [-0.9, -0.63, 2.44], armGap: -0.02, flank: 0.018, palmGap: 0.012, follow_: 1.04, look: { lead: -16, follow: -24 }, lean: { lead: 1, follow: -4 } };
  WALTZ.metresPerBar = +(WALTZ.radius * Math.PI / 2 / (WALTZ.beats / 3)).toFixed(4); WALTZ.speed = +(WALTZ.radius * Math.PI / 2 / (WALTZ.beats * FPB * BEAT_MS / 1000)).toFixed(4);
  const TURN2 = { beats: 6, out: 0.385, in_: 0.315, perBeat: -30, hands: { x: 0.27, low: 1.00, high: 1.22 }, swing: 0.90, lift: 0.034, width: [0.10, 0.10, 0.10], drop: 0.030, rise: 0.016, heel: 9, weight: 0.32 };

  /* ---- the couple's middle and the pair's turn, in floor metres from where the loop began, facing 0 ---- */
  const middle = (t) => { const f = t / WALTZ.beats * Math.PI / 2; return [WALTZ.radius * (Math.cos(f) - 1), WALTZ.radius * Math.sin(f), 0]; };
  const pairYaw = (t) => (WALTZ.linePerLoop / WALTZ.beats + WALTZ.turnPerBeat) * t + 3.5 * Math.sin(2 * Math.PI * (t / 3 - 0.18)) + 3.5 * Math.sin(2 * Math.PI * 0.18);
  const waltz = (lead) => { const g = lead ? -1 : 1; return { beats: WALTZ.beats, T: WALTZ, yaw: (t) => pairYaw(t) + (lead ? 0 : 180), mid: middle, at: (t) => spin([g * WALTZ.side / 2, g * WALTZ.apart / 2, 0], pairYaw(t)), first: lead ? 'L' : 'R' }; };
  const openK = (t) => 0.5 - 0.5 * Math.cos(2 * Math.PI * t / 6 + 0.6);   // 1 when the two are drawn in close
  const twoHand = () => ({ beats: TURN2.beats, T: TURN2, yaw: (t) => TURN2.perBeat * t, mid: () => [0, 0, 0], at: (t) => spin([0, -lerp(TURN2.out, TURN2.in_, openK(t)), 0], TURN2.perBeat * t), first: 'L' });

  /* ---- the footstep on beat k: where the dancer's middle will be half way through standing on it, on that side of it, turned as the body will be ---- */
  function print(M, k, K) { const s = (((k % 2) + 2) % 2 === 0) === (M.first === 'L') ? 'L' : 'R', tm = k + 0.5, y = M.yaw(tm), w = M.T.width[((k % 3) + 3) % 3] * (0.4 + 0.6 * K.k.f), p = add(add(M.mid(tm), M.at(tm)), spin([G(s) * w, 0.012, 0], y)); return { s, p: [p[0], p[1], K.D.ankle], yaw: y + G(s) * 8 }; }
  function dancer(M, t, I, K) { const T = M.T, D = K.D, k = Math.floor(t + 1e-9), o = M.mid(t), y = M.yaw(t), rise = 0.5 - 0.5 * Math.cos(2 * Math.PI * (t / 3 - 0.10)), J = base(K, 'idle', 0); copy(I, J); I.pins = {};
    I.plant = { L: true, R: true }; let stand = '';
    for (const j of [k, k - 1]) { const a = print(M, j, K), b = print(M, j + 2, K), q = (t - (j + 2 - T.swing)) / T.swing, A = { p: sub(a.p, o), yaw: a.yaw }, B = { p: sub(b.p, o), yaw: b.yaw };
      if (q <= 1e-6) { stand = j === k ? a.s : stand || a.s; const h = T.heel * rise * rise * seg(t - j, 0.2, 0.7); I.legs[a.s] = h > 0.3 ? rockFoot(A, h, K) : { p: A.p, yaw: A.yaw, pitch: 0 }; }
      else { const e = sm(q), d = spin(sub(b.p, a.p), -(a.yaw + b.yaw) / 2), p = lerp3(A.p, B.p, e); p[2] += T.lift * K.k.l * Math.sin(Math.PI * q); I.legs[a.s] = { p, yaw: lerp(A.yaw, B.yaw, e), pitch: d[1] >= 0 ? lerp(14, -7, q) * Math.sin(Math.PI * clamp01(q)) : 12 * Math.sin(Math.PI * q) }; I.plant[a.s] = false; } }
    /* the weight: over the foot that has just come down, carried across from the other as it lands */
    const f0 = print(M, k - 1, K), f1 = print(M, k, K), w = lerp3(f0.p, f1.p, seg(t - k, -0.1, 0.5)), c = M.at(t), rel = sub(sub(w, o), c); I.pelvis.p = [c[0] + rel[0] * T.weight, c[1] + rel[1] * T.weight, D.pelvisZ - T.drop * K.k.l + T.rise * rise * K.k.l];
    I.pelvis.yaw = y; const tip = spin([rel[0], rel[1], 0], -y); I.pelvis.roll = -Math.max(-3, Math.min(3, tip[0] * 22)); I.spine.roll = -I.pelvis.roll * 1.2; I.chest.roll = 0; I.chest.pitch = (I.chest.pitch || 0) + 0.8 * rise;
    return { y, c, rise, stand, beat: t }; }
  /* how far a dancer of middling build has swayed off his or her own place at t, in the pair's frame: the two points of the hold go with it, and both dancers know it */
  const MID = { k: { f: 1, l: 1 }, D: { ankle: 0 } };
  function sway(lead, t) { const M = waltz(lead), k = Math.floor(t + 1e-9), f0 = print(M, k - 1, MID), f1 = print(M, k, MID), w = lerp3(f0.p, f1.p, seg(t - k, -0.1, 0.5)), c = add(M.mid(t), M.at(t)), q = spin([w[0] - c[0], w[1] - c[1], 0], -pairYaw(t)); return [q[0] * WALTZ.weight, q[1] * WALTZ.weight, 0]; }
  const inPair = (p, y) => { const q = spin([p[0], p[1], 0], y); return [q[0], q[1], p[2]]; };
  /* the hold: the four hands in the pair's own frame. The lead's right goes to her left side under the arm, her left on his upper arm. */
  /* one clip dances with every partner, so each dancer brings his own part to where the other's hand will be, whatever his size: he turns his right elbow until
     that upper arm lies just under her palm, and she stands with her left side to his. Neither can see the other: both know only the two points of the hold. */
  function underHand(I, K, w, at, el) { const S = X.surface(K), gap = WALTZ.armGap + (S ? S.armR : 0.09), sh = X.shoulder(I, K, 'R'), D = K.D, d = sub(w, sh), l = len(d), u = mul(d, 1 / l), a = D.upper, b = D.fore + D.palmLen, x = Math.max(-a, Math.min(a, (a * a - b * b + l * l) / (2 * l))), h = Math.sqrt(Math.max(0, a * a - x * x)), c = add(sh, mul(u, x)), dn = [0, 0, -1], k = dot(dn, u), v0 = sub(dn, mul(u, k)), v = mul(v0, 1 / (len(v0) || 1)), o = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]; let best = 9, pole = el;
    for (let i = -8; i <= 32; i++) { const f = i * 2.5 * DEG, out = inPair([1, 0, 0], I.pelvis.yaw), g = dot(o, out) >= 0 ? 1 : -1, q = add(mul(v, Math.cos(f)), mul(o, g * Math.sin(f))), e = add(c, mul(q, h)), s = sub(e, sh), t = clamp01(dot(sub(at, sh), s) / dot(s, s)), n = Math.abs(len(sub(at, add(sh, mul(s, t)))) - gap) + 0.0025 * Math.abs(i - 10); if (n < best) { best = n; pole = q; } } return pole; }
  function besideHand(I, K, w, y) { const S = X.surface(K), q = spin(sub(w, I.pelvis.p), -y), half = S ? S.side(w[2]) : K.D.shX * 0.95, off = Math.abs(q[0]) - half, m = off > WALTZ.flank ? off - WALTZ.flank : off < 0 ? off : 0, d = spin([G('L') * Math.max(-0.05, Math.min(0.05, m)), 0, 0], y); I.pelvis.p = add(I.pelvis.p, d); }
  function holdArms(I, K, lead, y, t) { const T = WALTZ, H = { joined: T.joined, palmGap: T.palmGap, poleLead: T.poleLead, poleFollow: T.poleFollow, side_: add(T.side_, mul(sway(false, t), T.follow_)), arm: add(T.arm, mul(sway(true, t), T.follow_)) }, g = lead ? -1 : 1, jo = inPair([H.joined[0], H.joined[1] + g * H.palmGap, H.joined[2]], y);
    if (lead) { const to = inPair(H.side_, y), d = sub(to, X.shoulder(I, K, 'R')), far = len(d) - (X.armLen(K) - 0.006); if (far > 0) I.pelvis.p = add(I.pelvis.p, mul([d[0], d[1], 0], Math.min(0.06, far * 1.25) / (Math.hypot(d[0], d[1]) || 1))); palm(I, K, 'L', jo, [-0.45, -0.25, -0.9]); palm(I, K, 'R', inPair(H.side_, y), underHand(I, K, inPair(H.side_, y), inPair(H.arm, y), H.poleLead)); } else { besideHand(I, K, inPair(H.side_, y), y + 180); palm(I, K, 'R', jo, [0.55, -0.25, -0.85]); palm(I, K, 'L', inPair(H.arm, y), H.poleFollow); } }
  function holdBody(I, lead, t) { const T = WALTZ, r = lead ? 'lead' : 'follow'; I.spine.pitch += T.lean[r]; I.chest.pitch += T.lean[r] * 0.5; I.neck.yaw = T.look[r] * 0.45; I.head.yaw = T.look[r] * 0.55; I.head.roll = (lead ? -2 : -4); I.chest.roll += 2.2 * Math.sin(Math.PI * t / 3); face(I, 'open', 'flat', 'smile'); }
  function waltzAt(t, I, K, lead) { const M = waltz(lead), P = dancer(M, t, I, K), py = lead ? P.y : P.y - 180, q = M.at(t); holdBody(I, lead, t); holdArms(I, K, lead, py, t);
    pin(I, { phase: 'waltz', beat: +t.toFixed(3), at: r4(P.c), heading_deg: +P.y.toFixed(2), step: P.stand, speed_mps: WALTZ.speed, joined: r4(inPair(WALTZ.joined, py)), contact: lead ? { L: { what: 'her right hand' }, R: { what: 'her left side' } } : { L: { what: 'his right arm' }, R: { what: 'his left hand' } }, partner: { clip: lead ? 'waltzFollow' : 'waltzLead', at: r4(mul(q, -1)), facing_deg: +(((P.y + 180) % 360).toFixed(2)) } }); return P; }
  const PAIR = { group: 'dance', set: 'job', bodies: 'whoever dances; grown-ups', ages: ['adult', 'elder', 'young', 'grown'] };
  const who = Object.assign({}, PAIR); delete who.ages;
  for (const lead of [true, false]) { const R = lead ? 'Lead' : 'Follow';
    clip('waltz' + R, Object.assign({}, who, { frames: WALTZ.beats * FPB, ms: BEAT_MS, beats: 12, travels: 'round the floor, ' + WALTZ.metresPerBar + ' m a bar', partner: 'waltz' + (lead ? 'Follow' : 'Lead') }), (t, u, I, K) => { waltzAt(u * WALTZ.beats, I, K, lead); I.meta.speed = null; });
    /* in: her place and his, hands up into the hold, a step each foot. out: the other way, the hands let go, a nod */
    const place = lead ? 0 : 180, spot = waltz(lead).at(0), move = (q, I, K, out) => { const J0 = turned(base(K, 'idle', 0), place, spot), J1 = base(K, 'idle', 0); waltzAt(0, J1, K, lead); const first = lead ? 'R' : 'L', other = lead ? 'L' : 'R', a = out ? [0.06, 0.46] : [0.10, 0.46], b = out ? [0.50, 0.92] : [0.56, 1];
      const k = out ? 1 - seg(q, 0.05, 0.92) : seg(q, 0.05, 1), A = out ? J1 : J0, B = out ? J0 : J1; mix(I, J0, J1, k, K); I.legs[first] = X.step(A.legs[first], B.legs[first], (q - a[0]) / (a[1] - a[0]), K, { lift: 0.03, pitch: 9 }); I.legs[other] = X.step(A.legs[other], B.legs[other], (q - b[0]) / (b[1] - b[0]), K, { lift: 0.03, pitch: 9 });
      const h = out ? 1 - seg(q, 0.02, 0.62) : seg(q, 0.02, 0.70), W = J1.arms; for (const s of SIDES) toward(I, K, s, J0.arms[s], W[s].w, h, W[s].el); if (h >= 1) I.want = { L: W.L.w, R: W.R.w }; else delete I.want;
      const nod = out ? hump(q, 0.52, 0.68, 0.74, 0.95) : 0; I.neck.pitch += 4 * nod; I.head.pitch += 9 * nod; face(I, 'open', 'flat', 'smile'); if (out ? q >= 1 : q <= 0) I.face = cp(J0.face); I.plant = { L: true, R: true }; I.pins = {};
      pin(I, { phase: out ? 'out of the hold' : 'into the hold', beat: +(q * 2).toFixed(3), at: r4(spot), heading_deg: place, contact: h >= 1 ? cp(J1.pins.life.contact) : { L: null, R: null }, joined: h >= 1 ? J1.pins.life.joined : null, partner: { clip: 'waltz' + (out ? 'End' : 'Start') + (lead ? 'Follow' : 'Lead'), at: r4(mul(spot, -1)), facing_deg: (place + 180) % 360 } }); };
    clip('waltzStart' + R, Object.assign({}, who, { frames: 8, ms: BEAT_MS, oneShot: true, beats: 2, ends: ['idle f0, at his or her own place', 'waltz' + R + ' f0'], partner: 'waltzStart' + (lead ? 'Follow' : 'Lead') }), (t, u, I, K) => move(t, I, K, false));
    clip('waltzEnd' + R, Object.assign({}, who, { frames: 8, ms: BEAT_MS, oneShot: true, beats: 2, ends: ['waltz' + R + ' f0', 'idle f0, at his or her own place'], partner: 'waltzEnd' + (lead ? 'Follow' : 'Lead') }), (t, u, I, K) => move(t, I, K, true)); }

  /* ---- the two-hand turn ---- */
  const hands2 = (t) => { const k = openK(t); return [TURN2.hands.x + 0.03 * k, -WALTZ.palmGap, lerp(TURN2.hands.low, TURN2.hands.high, k)]; };
  function turnAt(t, I, K) { const M = twoHand(), P = dancer(M, t, I, K), k = openK(t), h = hands2(t); I.spine.pitch += lerp(-7, 1, k); I.chest.pitch += lerp(-3, 1, k); I.neck.pitch += lerp(4, 0, k); I.head.yaw += -6; I.head.roll = 3 * Math.sin(Math.PI * t / 3); face(I, 'open', k > 0.7 ? 'up' : 'flat', 'smile');
    for (const s of SIDES) palm(I, K, s, inPair([G(s) * h[0], h[1], h[2]], P.y), [G(s) * lerp(0.35, 0.8, k), -0.4, lerp(-0.9, -0.75, k)]);
    pin(I, { phase: 'two-hand turn', beat: +t.toFixed(3), at: r4(P.c), heading_deg: +P.y.toFixed(2), step: P.stand, joined: [r4(inPair([-h[0], 0, h[2]], P.y)), r4(inPair([h[0], 0, h[2]], P.y))], contact: { L: { what: 'partner\'s right hand' }, R: { what: 'partner\'s left hand' } }, partner: { clip: 'twoHandTurn', at: r4(mul(P.c, -1)), facing_deg: 180 } }); return P; }
  clip('twoHandTurn', Object.assign({}, who, { frames: TURN2.beats * FPB, ms: BEAT_MS, beats: 6, turn_deg: 180, partner: 'twoHandTurn, facing the other way' }), (t, u, I, K) => { turnAt(u * TURN2.beats, I, K); I.meta.speed = null; });
  const move2 = (q, I, K, out) => { const spot = twoHand().at(0), J0 = turned(base(K, 'idle', 0), 0, spot), J1 = base(K, 'idle', 0); turnAt(0, J1, K); const A = out ? J1 : J0, B = out ? J0 : J1, k = out ? 1 - seg(q, 0.05, 0.95) : seg(q, 0.05, 1); mix(I, J0, J1, k, K); I.legs.R = X.step(A.legs.R, B.legs.R, (q - 0.08) / 0.40, K, { lift: 0.03, pitch: 9 }); I.legs.L = X.step(A.legs.L, B.legs.L, (q - 0.54) / 0.44, K, { lift: 0.03, pitch: 9 });
    const h = out ? 1 - seg(q, 0.02, 0.60) : seg(q, 0.04, 0.60); for (const s of SIDES) toward(I, K, s, J0.arms[s], J1.arms[s].w, h, J1.arms[s].el); if (h >= 1) I.want = { L: J1.arms.L.w, R: J1.arms.R.w }; else delete I.want; const nod = out ? hump(q, 0.5, 0.68, 0.74, 0.95) : 0; I.neck.pitch += 4 * nod; I.head.pitch += 9 * nod; face(I, 'open', 'flat', 'smile'); if (out ? q >= 1 : q <= 0) I.face = cp(J0.face); I.plant = { L: true, R: true }; I.pins = {};
    pin(I, { phase: out ? 'let go' : 'take hands', beat: +(q * 2).toFixed(3), at: r4(spot), heading_deg: 0, contact: h >= 1 ? cp(J1.pins.life.contact) : { L: null, R: null }, joined: h >= 1 ? J1.pins.life.joined : null, partner: { clip: out ? 'twoHandTurnEnd' : 'twoHandTurnStart', at: r4(mul(spot, -1)), facing_deg: 180 } }); };
  clip('twoHandTurnStart', Object.assign({}, who, { frames: 8, ms: BEAT_MS, oneShot: true, beats: 2, ends: ['idle f0, at the dancer\'s own place', 'twoHandTurn f0'], partner: 'twoHandTurnStart, facing the other way' }), (t, u, I, K) => move2(t, I, K, false));
  clip('twoHandTurnEnd', Object.assign({}, who, { frames: 8, ms: BEAT_MS, oneShot: true, beats: 2, ends: ['twoHandTurn f0', 'idle f0, at the dancer\'s own place'], partner: 'twoHandTurnEnd, facing the other way' }), (t, u, I, K) => move2(t, I, K, true));

  for (const n of ['Start', '', 'End']) { pair({ name: 'waltz' + n, a: 'waltz' + n + 'Lead', b: 'waltz' + n + 'Follow', at: [0, 0, 0], facing: 0 }); pair({ name: 'twoHandTurn' + n, a: 'twoHandTurn' + n, b: 'twoHandTurn' + n, at: [0, 0, 0], facing: 180 }); }

  /* who is drawn in front, facing dir (0..7), frame k: 'lead', 'follow', or for the two-hand turn 'this' (the one whose facing is dir) or 'partner'; side by side reads 'either' */
  function front(name, k, dir) { const t = k / FPB, two = /^twoHand/.test(name), M = two ? twoHand() : waltz(true), p = M.at(/Start|End/.test(name) ? 0 : t), y = spin(p, dir * 45)[1]; return Math.abs(y) < 0.05 ? 'either' : y < 0 ? (two ? 'this' : 'lead') : two ? 'partner' : 'follow'; }
  C.DANCE = { VERSION: '1.0.0', BEAT_MS, FRAMES_PER_BEAT: FPB, WALTZ, TURN2, middle, pairYaw, front, names: () => ['waltzStartLead', 'waltzStartFollow', 'waltzLead', 'waltzFollow', 'waltzEndLead', 'waltzEndFollow', 'twoHandTurnStart', 'twoHandTurn', 'twoHandTurnEnd'] };
})(typeof globalThis !== 'undefined' ? globalThis : window);
