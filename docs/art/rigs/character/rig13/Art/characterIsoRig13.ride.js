/* RIG 13 ADD-ON: ASTRIDE A MACHINE (globalThis.CharacterIso13.RIDE).

   The rider of the quad, the trike and the dirt bike, solved from the machine's own contact points: the palms are on the grips and the soles on
   the pegs or boards on every frame, wherever the bars are turned. Until now the game sat them there with `drive`, a helm pose made for a wheel
   0.3 m ahead of the seat; the bars of these machines are 0.66 to 0.72 m ahead.

   FRAME. The machine's own: metres, x to the rider's right, y to the nose, z up, the origin on the ground under the middle of the wheelbase, the
   machine upright and level. A rider drawn as a part of the machine's picture then takes her lean, her nose-up and her height from her, and
   a palm on a grip stays on it. A machine that leans on the ground (the bike) states the angle in pins.ride.machine_lean_deg.

   SIGNS. steer: +1 is full left, as in atvIsoRig.js. lean and slide: + is a bend to the right (+x).

   A CLIP IS AN AXIS, NOT A FILM. ride_<m>_bend, _slide, _pace, _back, _air are held by the value the machine already has (steer, slip, speed
   change, height); only _sit is played by time, and _on by the time since the hand took the bar (read backwards to get off).
   AXES says which value each frame stands for.

   LOAD ORDER: after .life, before .poses. MACHINES is copied from atvIsoRig.js, because a rig file cannot read another file;
   `node tools/ride.cjs check` compares every number, at nine places of the bars, and measures each gap in metres and at 32 headings in pixels. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C || !C.LIFE) throw new Error('characterIsoRig13.ride.js: load characterIsoRig13.life.js first');
  if (C.RIDE) return;
  const X = C.LIFE.lib, { clip, lerp, G, SIDES, base, copy, palm, face, pin, DEG, TAU } = X;
  const clamp01 = (v) => Math.max(0, Math.min(1, v)), sm = (v) => { v = clamp01(v); return v * v * (3 - 2 * v); };

  /* ================= the machines ================= */
  /* seatY: where the hips sit, the middle of the saddle. bars: how they turn. leanBend, leanSlide: how far she leans at full lock and in the hardest
     slide (leanMax is her rig's own end). side: where the foot of a leg too short for the peg hangs, against her engine. */
  const MACHINES = {
    bike: { body: 'dirtbike', seat: [0, -0.30, 0.94], grips: [[-0.33, 0.42, 1.04], [0.33, 0.42, 1.04]], pegs: [[-0.27, -0.06, 0.42], [0.27, -0.06, 0.42]], peg: 'peg',
      bars: { kind: 'raked', deg: 35, rake: 27, axF: 0.74, rF: 0.35, forkL: 0.60 }, leanMax: 28, leanBend: 16, leanSlide: 21, side: 0.215,
      seatY: -0.31, pitch: 25, bend: 0.895, knee: 0.30, toe: 8 },
    trike: { body: 'trike', seat: [0, -0.34, 0.76], grips: [[-0.31, 0.36, 0.92], [0.31, 0.36, 0.92]], pegs: [[-0.32, -0.08, 0.34], [0.32, -0.08, 0.34]], peg: 'peg',
      bars: { kind: 'raked', deg: 30, rake: 25, axF: 0.60, rF: 0.29, forkL: 0.52 }, leanMax: 0, leanBend: 0, leanSlide: 0, side: 0.24,
      seatY: -0.35, pitch: 25, bend: 0.885, knee: 0.36, toe: 10 },
    quad: { body: 'quad', seat: [0, -0.30, 0.90], grips: [[-0.31, 0.36, 1.04], [0.31, 0.36, 1.04]], pegs: [[-0.33, -0.04, 0.365], [0.33, -0.04, 0.365]], peg: 'board',
      bars: { kind: 'upright', deg: 28, stem: [0, 0.40] }, leanMax: 0, leanBend: 0, leanSlide: 0, side: 0.25,
      seatY: -0.32, pitch: 24, bend: 0.885, knee: 0.36, toe: 10 } };

  /* a grip with the bars turned: atvIsoRig.js's own turn (raked about the head, or upright about the stem) */
  function gripAt(M, side, steer) { const p = M.grips[side === 'L' ? 0 : 1], b = M.bars, a = steer * b.deg * DEG, c = Math.cos(a), s = Math.sin(a);
    if (b.kind === 'upright') { const x = p[0] - b.stem[0], y = p[1] - b.stem[1]; return [b.stem[0] + x * c - y * s, b.stem[1] + x * s + y * c, p[2]]; }
    const u = [0, -Math.sin(b.rake * DEG), Math.cos(b.rake * DEG)], o = [0, b.axF + u[1] * b.forkL, b.rF + u[2] * b.forkL], v = [p[0] - o[0], p[1] - o[1], p[2] - o[2]], d = v[0] * u[0] + v[1] * u[1] + v[2] * u[2],
      k = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]]; return [0, 1, 2].map((i) => o[i] + v[i] * c + k[i] * s + u[i] * d * (1 - c)); }
  /* a point of the level ground, in the frame of a machine leaning `deg` to the right about her tyre line */
  const underLean = (p, deg) => { const c = Math.cos(deg * DEG), s = Math.sin(deg * DEG); return [p[0] * c - p[2] * s, p[1], p[0] * s + p[2] * c]; };

  /* ================= the pose ================= */
  /* q: steer (-1..1, + left), side (-1..1, + right: into the bend), slide (0..1, with side), lean (the machine's own, degrees, + right),
        pace (-1 braking .. 1 speeding up), up (0 on the seat .. 1 stood on the pegs), sink (0..1, a landing taken), back (0..1, looking behind),
        t (0..1, the breath), foot (0..1, the inside foot out on the ground) */
  const Q0 = { steer: 0, side: 0, slide: 0, lean: 0, pace: 0, up: 0, sink: 0, back: 0, t: 0, foot: 0 };
  function sit(I, K, M, q0) { const q = Object.assign({}, Q0, q0), D = K.D, bike = M.body === 'dirtbike', k = K.k, arm = D.upper + D.fore + D.palmLen, br = Math.sin(TAU * q.t), go = Math.max(0, q.pace), stop = Math.max(0, -q.pace), sd = q.side, up = q.up;
    copy(I, base(K, 'idle', 0)); I.pins = {}; I.tool = null; I.plant = { L: true, R: true };
    /* the hips: on the saddle; stood up they go back and rise by what the legs give */
    const hipOff = 0.044 * k.l, sole = M.pegs[0][2] + D.ankle, tall = sole + (D.thigh + D.shin) * 0.93 + hipOff, low = M.seat[2] + 0.085;
    const z = lerp(low + 0.004 * br, Math.max(low + 0.10, Math.min(tall, low + 0.34 * k.l)), up) + 0.035 * q.sink * (up > 0 ? 1 : 0);
    /* a small body keeps nearer the middle: its arms are too short to hang out over the side */
    const small = clamp01((0.51 - arm) / 0.03), lean = sd * (bike ? 1 : 1 - 0.9 * small), inX = bike ? -0.035 * sd * (0.3 + q.slide) : 0.115 * lean * (1 + 0.2 * q.slide);
    I.pelvis.p = [inX, M.seatY + 0.04 * go - 0.06 * up - 0.02 * q.sink, z];
    /* the machine leans and the rider with her; in a hard slide the bike is laid down and the trunk stays nearer upright over the pegs */
    const roll = bike ? 3 * sd - 11 * sd * q.slide : (15 + 3 * q.slide) * lean;
    I.pelvis.roll = roll * 0.35; I.pelvis.yaw = 5 * sd; I.pelvis.pitch = 2 + 10 * up + 8 * go - 8 * stop + 10 * q.sink;
    I.spine.roll = roll * 0.40; I.chest.roll = roll * 0.25; I.spine.yaw = (-q.steer * M.bars.deg * 0.30) + 14 * q.back + (bike ? 0 : (7 + 9 * small) * sd * (1 + 0.6 * q.slide)); I.chest.yaw = (-q.steer * M.bars.deg * 0.50) + 16 * q.back;
    const grips = { L: gripAt(M, 'L', q.steer), R: gripAt(M, 'R', q.steer) };
    /* the trunk comes forward until both elbows have their bend: more bend speeding up and on a landing, straight arms on the brakes and in the air */
    const bend = lerp(M.bend, 0.99, Math.max(stop, up * (1 - q.sink) * 0.8)) - 0.16 * go - 0.26 * q.sink, want = M.pitch + 20 * go - 24 * stop + 6 * up + 30 * q.sink + 1.7 * br;
    const set = (deg) => { I.spine.pitch = deg * 0.58; I.chest.pitch = deg * 0.42; }, far = () => Math.max(...SIDES.map((s) => { const h = X.shoulder(I, K, s), g = grips[s]; return Math.hypot(h[0] - g[0], h[1] - g[1], h[2] - g[2]); }));
    /* on the brakes the trunk stays up and back behind straight arms, and the hips are what slide forward */
    const most = stop > 0 ? lerp(36, 17, stop) : Math.max(want, bike ? 38 + 14 * go + 14 * q.sink : 36 + 14 * go + 14 * q.sink + 4 * Math.abs(sd)); let deg = want; set(deg); for (let i = 0; i < 60 && far() > arm * bend && deg < most; i++) set(deg += 1);
    /* past that the outer arm straightens, then the hips come forward on the saddle: the trunk never folds over the tank */
    for (let i = 0; i < (stop > 0 ? 26 : bike ? 8 : 24) && far() > arm * 0.985; i++) I.pelvis.p[1] += 0.012;
    for (let i = 0; i < 24 && far() > arm * 0.985 && deg < 52 + 10 * small; i++) set(deg += 1);
    /* a short body stands less tall, then slides up the saddle, before it lets go of a bar */
    for (let i = 0; i < 24 && far() > arm * 0.985; i++) { if (up > 0 && I.pelvis.p[2] > low + 0.02) I.pelvis.p[2] -= 0.012; else I.pelvis.p[1] += 0.012; }
    /* and at the last it leans out less */
    for (let i = 0; i < 12 && far() > arm * 0.99; i++) { I.pelvis.p[0] *= 0.88; for (const b of ['pelvis', 'spine', 'chest']) I[b].roll *= 0.88; }
    /* the head: level with the ground, whatever the trunk and the machine do, and turned into the bend */
    const trunk = deg + I.pelvis.pitch, list = roll + q.lean * 0.65, look = 30 * sd + 118 * q.back - I.pelvis.yaw - I.spine.yaw - I.chest.yaw, ty = Math.max(-72, Math.min(72, look));
    I.neck.pitch = -trunk * 0.38; I.head.pitch = -trunk * 0.40 + 4 * q.sink - 9 * stop; I.neck.roll = -list * 0.42; I.head.roll = -list * 0.42; I.neck.yaw = ty * 0.42; I.head.yaw = ty * 0.58;
    /* the feet: the arch over the peg, toes ahead; the knees along the tank on the bike, broad over the boards on the others */
    const hung = { L: 0, R: 0 };
    for (const s of SIDES) { const g = G(s), p = M.pegs[s === 'L' ? 0 : 1], inner = g * sd > 0;
      const L = { p: [p[0] + g * (M.peg === 'board' ? 0.01 : 0), p[1] - 0.04, p[2] + D.ankle], yaw: g * M.toe, pitch: 3 * up, splay: M.knee + 0.18 * up + 0.22 * q.sink + 0.16 * stop + (inner ? 0.25 * Math.abs(sd) * (bike ? 0.6 : 0.3) : 0) };
      /* a leg too short for the peg hangs beside the engine, toes down, bent a little at the knee */
      const hip = X.hip(I, K, s), leg = D.thigh + D.shin, away = Math.hypot(...L.p.map((v, i) => v - hip[i])), w = sm((away - leg - 0.03) / 0.05);
      if (w > 0) { const x = g * M.side, y = hip[1] + 0.10 * k.l, r = leg * 0.95, to = [x, y, Math.max(L.p[2], hip[2] - Math.sqrt(Math.max(0, r * r - (x - hip[0]) ** 2 - (y - hip[1]) ** 2)))]; L.p = L.p.map((v, i) => lerp(v, to[i], w)); L.pitch = lerp(L.pitch, HANG, w); L.yaw = lerp(L.yaw, g * 4, w); L.splay = lerp(L.splay, 0.12, w); I.plant[s] = false; hung[s] = w; }
      I.legs[s] = L; }
    /* the inside foot out and ahead, sole just over the dirt */
    if (q.foot > 0 && sd) { const s = sd > 0 ? 'R' : 'L', g = G(s), leg = D.thigh + D.shin - 0.02, L = I.legs[s], hip = X.hip(I, K, s); let to = underLean([g * 0.56 * k.l, 0.26 * k.l, D.ankle + 0.03], q.lean);
      const d = to.map((v, i) => v - hip[i]), len = Math.hypot(...d); if (len > leg) to = hip.map((v, i) => v + d[i] * leg / len);
      L.p = L.p.map((v, i) => lerp(v, to[i], q.foot) + (i === 2 ? 0.02 * Math.sin(Math.PI * q.foot) : 0)); L.yaw = g * lerp(M.toe, 16, q.foot); L.pitch = -10 * q.foot; L.roll = q.lean * q.foot; L.splay = lerp(L.splay, 0.45, q.foot); I.plant[s] = false; }
    /* the hands: on the grips. The elbows are out and a little up; the outer one higher in a slide */
    for (const s of SIDES) { const outer = G(s) * sd < 0; palm(I, K, s, grips[s], [G(s) * (0.85 + 0.2 * q.sink), -0.45, (-0.42 + 0.30 * go + 0.30 * up + 0.38 * q.sink + (outer ? 0.5 * q.slide : 0))]); }
    face(I, q.back > 0.3 || sd > 0.4 ? 'right' : sd < -0.4 ? 'left' : 'open', stop > 0.4 || q.slide > 0.6 || q.sink > 0.5 ? 'knit' : 'flat', q.sink > 0.8 ? 'grit' : 'flat');
    I.pins.ride = { machine: M.body, q: Object.assign({}, q), machine_lean_deg: +q.lean.toFixed(2), trunk_deg: +deg.toFixed(1), gripL: X.r4(grips.L), gripR: X.r4(grips.R), pegL: M.pegs[0].slice(), pegR: M.pegs[1].slice(), hung, foot_out: q.foot > 0 ? (sd > 0 ? 'R' : 'L') : null };
    pin(I, { phase: q.foot > 0 ? 'foot out' : up > 0 ? 'on the pegs' : 'sat', contact: { L: { what: 'grip', at: X.r4(grips.L) }, R: { what: 'grip', at: X.r4(grips.R) } } }); return q; }

  /* ================= the axes ================= */
  const lead = (v) => Math.sign(v) * Math.pow(Math.abs(v), 0.8);
  /* the pose of a bend to the right by v (-1..1), and of a slide to the right by v with the bars turned back against it */
  const bend = (M, v) => ({ steer: -v, side: lead(v), lean: M.leanBend * v });
  const slide = (M, v) => ({ steer: 0.55 * v, side: Math.sign(v) * sm(Math.abs(v) * 1.6), slide: Math.abs(v), lean: M.leanSlide * Math.sign(v) * sm(Math.abs(v) * 1.4), foot: M.leanMax ? clamp01((Math.abs(v) - 0.1) / 0.9) : 0, up: M.body === 'quad' ? 0.2 * Math.abs(v) : 0 });
  const AXES = {
    sit: { frames: 6, ms: 190, q: (M, k) => ({ t: k / 6 }), of: 'time: one breath' },
    bend: { frames: 9, ms: 80, q: (M, k) => bend(M, (k - 4) / 4), of: 'the bars: frame k is (k - 4) / 4 of full lock, + right' },
    slide: { frames: 10, ms: 60, q: (M, k) => slide(M, [-1, -0.8, -0.6, -0.4, -0.2, 0.2, 0.4, 0.6, 0.8, 1][k]), of: 'the slip: fifths of the most she slides, left then right; the foot goes out and comes in through them' },
    pace: { frames: 4, ms: 80, q: (M, k) => ({ pace: [-1, -0.5, 0.5, 1][k] }), of: 'the change of speed: hard on the brakes, half, half throttle, full' },
    back: { frames: 3, ms: 90, q: (M, k) => ({ back: [0.4, 0.8, 1][k], pace: -0.15 }), of: 'going backwards: the turn to look over the shoulder' },
    air: { frames: 14, ms: 40, q: (M, k) => [{ up: 0.18 }, { up: 0.38 }, { up: 0.55 }, { up: 0.72 }, { up: 0.88 }, { up: 0.74 }, { up: 0.58 }, { up: 0.46, sink: 0.15 }, { up: 0.34, sink: 0.45 }, { up: 0.22, sink: 0.75 }, { up: 0.12, sink: 0.95 }, { up: 0.12, sink: 0.65 }, { up: 0.08, sink: 0.35 }, { up: 0.04, sink: 0.12 }][k], of: 'a bump or ramp: 0-3 rising, 4 stood at the lip, 5-6 in the air, 7 touching, 8-10 the sink, 11-13 coming up. Rough ground uses 0, 1 and 13' } };

  /* ================= getting on, and off (read backwards) ================= */
  /* rig 13's own mount, held to this machine, with its end carried over into the sit above so the ride begins on the same picture */
  function on(M, t, I, K) { const Ks = Object.assign({}, K, { anim: 'mountUp', saddle: { seat: M.seat.slice(), gripL: M.grips[0].slice(), gripR: M.grips[1].slice(), pegL: M.pegs[0].slice(), pegR: M.pegs[1].slice(), bench: false, leanDeg: 0, supplied: true }, mountSide: -1, reachX: MOUNT[M.body] });
    copy(I, base(Ks, 'mountUp', t)); const h = sm((t - 0.16) / 0.30);
    /* the near hand takes the bar before the leg goes over, and keeps it */
    X.toward(I, K, 'L', X.cp(I.arms.L), gripAt(M, 'L', 0), h, [-0.8, -0.5, -0.3]); const w = clamp01((t - 0.60) / 0.40); if (w <= 0) return;
    const A = X.cp(I), B = X.cp(I); sit(B, K, M, {}); X.mix(I, A, B, w, K); I.pins = w >= 1 ? B.pins : {}; }
  /* the clip's own clock: EVEN[m] is the t of each frame, spaced so that no joint of any grown body goes far in one (`ride.cjs even` makes them) */
  const EVEN = {
    bike: [0, 0.043, 0.072, 0.109, 0.133, 0.163, 0.192, 0.221, 0.248, 0.272, 0.313, 0.337, 0.358, 0.378, 0.398, 0.409, 0.417, 0.424, 0.432, 0.441, 0.452, 0.469, 0.52, 0.568, 0.6, 0.623, 0.648, 0.678, 0.709, 0.742, 0.783, 0.867, 1],
    trike: [0, 0.039, 0.063, 0.098, 0.119, 0.14, 0.171, 0.196, 0.221, 0.244, 0.266, 0.31, 0.338, 0.362, 0.387, 0.412, 0.429, 0.446, 0.467, 0.499, 0.557, 0.593, 0.62, 0.648, 0.682, 0.716, 0.751, 0.8, 0.926, 1],
    quad: [0, 0.039, 0.063, 0.1, 0.121, 0.142, 0.172, 0.197, 0.224, 0.247, 0.268, 0.311, 0.336, 0.358, 0.379, 0.399, 0.411, 0.421, 0.432, 0.446, 0.463, 0.508, 0.56, 0.592, 0.617, 0.64, 0.667, 0.699, 0.731, 0.771, 0.841, 0.957, 1] };
  const evenly = (m, u) => { const e = EVEN[m]; if (!e) return u; const f = clamp01(u) * (e.length - 1), i = Math.min(e.length - 2, Math.floor(f)); return lerp(e[i], e[i + 1], f - i); };
  const MOUNT = { dirtbike: 0.98, trike: 1.15, quad: 1.19 };

  const HANG = 24;

  const NAMES = [];
  for (const m in MACHINES) { const M = MACHINES[m]; for (const a in AXES) { const A = AXES[a], n = 'ride_' + m + '_' + a; NAMES.push(n);
    clip(n, { frames: A.frames, ms: A.ms, oneShot: a !== 'sit', group: 'saddle', set: 'job', bodies: 'whoever rides', mount: 'saddle', held: a === 'sit' ? null : A.of },
      (t, u, I, K) => { const live = K.o && K.o.ride; sit(I, K, M, live || (a === 'sit' ? { t: u } : A.q(M, Math.round(t * (A.frames - 1))))); }); } }
  for (const m in MACHINES) { const n = 'ride_' + m + '_on'; NAMES.push(n); clip(n, { frames: EVEN[m] ? EVEN[m].length : 14, ms: 40, oneShot: true, group: 'saddle', set: 'job', bodies: 'whoever rides', mount: 'saddle', held: null }, (t, u, I, K) => on(MACHINES[m], evenly(m, t), I, K)); }
  C.RIDE = { VERSION: '1.0.0', MACHINES, AXES, names: () => NAMES.slice(), gripAt, bend, slide, sit, on, MOUNT, EVEN };
})(typeof globalThis !== 'undefined' ? globalThis : window);
