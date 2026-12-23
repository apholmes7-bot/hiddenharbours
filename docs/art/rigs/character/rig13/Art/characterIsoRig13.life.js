/* RIG 13 ADD-ON: EVERYDAY LIFE (globalThis.CharacterIso13.LIFE).

   WHAT IT IS. The clips people use when nobody asks anything of them: turning on the spot, waiting, looking about, greeting, being hungry or
   tired, and what children do. It is also the small framework the other rig 13 clip files (helm, dance, work) register their clips with.

   LOAD ORDER. characterIsoRig13.js, .keyed, .stow, .tavern, .tavernHold, .closing, THIS FILE, .helm, .dance, .work, then .poses LAST. Like
   rig 12's tavern add-on it wraps CharacterIso13.definePoses, so the pose library gains these clips when it registers; nothing in it is changed
   or removed. Loaded after the poses it refuses (a thrown error) rather than half-install.

   FRAME. Figure frame, metres: x the figure's right, y ahead, z up, the pivot on the ground between the feet. Sizes are written on the Fisher
   and scaled to the body: x and foot places by its width and leg, reaches by its arm. Heights of things in the world are not scaled.

   PINS. pins.life on every frame: phase, progress (0..1), contact { L, R } (null, or what the palm is on and where), props (the held or placed
   pieces: grip point and 3 x 3 attitude), miss_m (each palm's distance from where the clip wanted it), and where it applies heading_deg,
   travel_m, speed_mps. A turn keeps the pivot where it is and turns the body inside the cell: the feet stay planted in the world by
   themselves; when the clip ends the game adds turn_deg to the facing and plays idle, whose frame 0 is the same picture. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C || !/^13\./.test(C.revision)) throw new Error('characterIsoRig13.life.js: load characterIsoRig13.js first');
  if (!C.TAVERN) throw new Error('characterIsoRig13.life.js: load characterIsoRig13.tavern.js first');
  if (C.posesLoaded && C.posesLoaded()) throw new Error('characterIsoRig13.life.js: load this file before characterIsoRig13.poses.js');
  if (C.LIFE) return;
  const VERSION = '1.0.0', T = C.TAVERN.lib, DEG = Math.PI / 180, TAU = 2 * Math.PI;
  const CLIPS = {}, POSE = {}, NAMES = [];
  let L = null, BASE = null;

  // ---- small maths ----
  const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], mul = (a, s) => [a[0] * s, a[1] * s, a[2] * s];
  const len = (a) => Math.hypot(a[0], a[1], a[2]), lerp = (a, b, t) => a + (b - a) * t, lerp3 = (a, b, t) => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
  const clamp01 = (x) => Math.max(0, Math.min(1, x)), sm = (x) => { x = clamp01(x); return x * x * (3 - 2 * x); }, seg = (t, a, b) => sm((t - a) / (b - a));
  const bell = (t, a, b) => (t <= a || t >= b) ? 0 : Math.sin(Math.PI * (t - a) / (b - a)), hump = (t, a, b, c, d) => seg(t, a, b) * (1 - seg(t, c, d));
  const G = (s) => s === 'L' ? -1 : 1, r4 = (v) => v.map((x) => +x.toFixed(4)), SIDES = ['L', 'R'], cp = (o) => JSON.parse(JSON.stringify(o));
  /* a value through keys [[t, v], ...], eased between them (numbers or points) */
  const key = (t, K) => { if (t <= K[0][0]) return cp(K[0][1]); for (let i = 1; i < K.length; i++) if (t <= K[i][0]) { const q = seg(t, K[i - 1][0], K[i][0]), a = K[i - 1][1], b = K[i][1]; return Array.isArray(a) ? a.map((x, j) => lerp(x, b[j], q)) : lerp(a, b, q); } return cp(K[K.length - 1][1]); };
  /* the same on a loop: the last key wraps to the first */
  const loopKey = (u, K) => key(u, K.concat([[1 + K[0][0], K[0][1]]]).concat([]).map((k) => k));
  const spin = (p, deg) => { const c = Math.cos(deg * DEG), s = Math.sin(deg * DEG); return [p[0] * c + p[1] * s, -p[0] * s + p[1] * c, p[2]]; };   // clockwise seen from above, as every yaw here
  const mat3 = C.TAVERN.mat3, A3 = mat3.ap;

  // ---- the body, as the solver will see it ----
  const PARTS = ['pelvis', 'spine', 'chest', 'neck', 'head'];
  const base = (K, name, u) => T.base(K, name, u), copy = (I, J) => { T.copyIntent(I, J); if (J.meta) I.meta = cp(J.meta); };
  const stooped = (I, K) => { const so = K.stoop || 0; if (!so) return I; const o = {}; for (const k of PARTS) o[k] = Object.assign({}, I[k]);
    o.spine.pitch = (o.spine.pitch || 0) + so * 0.5; o.chest.pitch = (o.chest.pitch || 0) + so * 0.5; o.neck.pitch = (o.neck.pitch || 0) - so * 0.6; o.head.pitch = (o.head.pitch || 0) - so * 0.25; return o; };
  const bodyW = (I, K) => L.bodyOf(stooped(I, K), K.B), chestW = (I, K) => bodyW(I, K).Wc, pelvisW = (I, K) => bodyW(I, K).Wp;
  const headW = (I, K) => { const J = stooped(I, K), sk = K.B.sk, Wc = L.bodyOf(J, K.B).Wc, Wn = L.fk(Wc, { p: sk.rest[sk.ix.neck], R: L.eul(J.neck) }); return L.fk(Wn, { p: sk.rest[sk.ix.head], R: L.eul(J.head) }); };
  const shoulder = (I, K, s) => L.fkp(chestW(I, K), K.B.sk.rest[K.B.sk.ix['shoulder_' + s]]), hip = (I, K, s) => L.fkp(pelvisW(I, K), K.B.sk.rest[K.B.sk.ix['hip_' + s]]);
  const armLen = (K) => K.D.upper + K.D.fore + K.D.palmLen, sc = (K) => Math.min(1.08, armLen(K) / 0.635);
  const elOf = (A, s) => A.el || [G(s) * 0.12, -1, -0.1];
  function inReach(I, K, s, w, m) { const sh = shoulder(I, K, s), arm = armLen(K) - (m == null ? 0.004 : m), d = sub(w, sh), dl = len(d); return dl > arm ? add(sh, mul(d, arm / dl)) : w.slice(); }
  /* the palm on a figure-frame point; want is remembered, so a checker can read the miss */
  const palm = (I, K, s, w, el) => { I.arms[s] = { w: inReach(I, K, s, w), el: el || [G(s) * 0.5, -0.9, -0.3] }; (I.want = I.want || {})[s] = w.slice(); };
  const handOf = (I, K, s, A) => A.c ? L.fkp(chestW(I, K), A.c) : A.w.slice();
  /* the palm from where arm A has it toward w by k, by way of an optional point via */
  function toward(I, K, s, A, w, k, el, via) { if (!(k > 0)) { I.arms[s] = cp(A); return; } const from = handOf(I, K, s, A), e0 = elOf(A, s), q = clamp01(k);
    let p = lerp3(from, w, q); if (via) { const a = lerp3(from, via, q), b = lerp3(via, w, q); p = lerp3(a, b, q); }
    I.arms[s] = { w: inReach(I, K, s, p), el: lerp3(e0, el || e0, q) }; if (q >= 1) (I.want = I.want || {})[s] = w.slice(); }
  /* a point given from the chest's centre (chest frame, arm-scaled) in the figure frame */
  const chestPt = (I, K, p) => L.fkp(chestW(I, K), mul(p, K.k.a));
  const headPt = (I, K, p) => L.fkp(headW(I, K), add(K.D.headMid, mul(p, K.D.kH || 1)));
  const mouth = (I, K) => L.fkp(headW(I, K), C.TAVERN.TUNABLES.mouth);
  const FOOT = { toe: 0.178, heel: 0.083 };
  function footPivot(p, pitch, h, fk) { if (!pitch) return p.slice(); fk = fk || 1; const t = Math.abs(pitch) * DEG, c = Math.cos(t), s = Math.sin(t);
    if (pitch > 0) { const toe = FOOT.toe * fk; return [p[0], p[1] + toe - toe * c + h * s, p[2] - h + toe * s + h * c]; }
    const heel = FOOT.heel * fk; return [p[0], p[1] - heel + heel * c - h * s, p[2] - h + heel * s + h * c]; }
  /* a planted foot rocked on its toe (pitch > 0) or heel (< 0) about the ground point it stands on, its own yaw included */
  const rockFoot = (leg, pitch, K) => { const y = leg.yaw || 0, q = footPivot([0, 0, leg.p[2]], pitch, K.D.ankle, K.D.footK), d = spin([0, q[1], 0], y); return { p: [leg.p[0] + d[0], leg.p[1] + d[1], q[2]], yaw: y, pitch }; };
  /* a foot from one planted place to another by q: lifted in the middle, the heel leading off and the heel (or toe) down */
  function step(a, b, q, K, o) { o = o || {}; const e = sm(q), pk = Math.sin(Math.PI * clamp01(q)), p = lerp3(a.p, b.p, e), yaw = lerp(a.yaw || 0, b.yaw || 0, e); if (q <= 0) return { p: a.p.slice(), yaw: a.yaw || 0, pitch: a.pitch || 0 }; if (q >= 1) return { p: b.p.slice(), yaw: b.yaw || 0, pitch: b.pitch || 0 };
    p[2] += (o.lift == null ? 0.045 : o.lift) * K.k.l * pk; const pitch = lerp(a.pitch || 0, b.pitch || 0, e) + (o.pitch == null ? 14 : o.pitch) * Math.sin(Math.PI * Math.min(1, q * 1.6)) * (q < 0.625 ? 1 : 0); return { p, yaw, pitch }; }
  const lean = (I, deg, headShare) => { I.spine.pitch += deg * 0.6; I.chest.pitch += deg * 0.4; I.head.pitch -= deg * (headShare == null ? 0.5 : headShare); };
  /* the whole pose turned about the pivot (yaw, clockwise) and moved: the same picture as the figure facing deg further round */
  function turned(J, deg, d) { const I = cp(J), at = d || [0, 0, 0]; I.pelvis.p = add(spin(J.pelvis.p, deg), at); I.pelvis.yaw = (J.pelvis.yaw || 0) + deg;
    for (const s of SIDES) { I.legs[s].p = add(spin(J.legs[s].p, deg), at); I.legs[s].yaw = (J.legs[s].yaw || 0) + deg; if (I.arms[s].w) I.arms[s].w = add(spin(J.arms[s].w, deg), at); } return I; }
  const face = T.face;
  /* a blend of two intents by w, arms included (both hands taken in the chest's own frame) */
  function mix(I, J0, J1, w, K) { copy(I, J0); L.blendIntent(I, J1, w); for (const s of SIDES) { const a = J0.arms[s], b = J1.arms[s]; if (w <= 0) { I.arms[s] = cp(a); continue; } if (w >= 1) { I.arms[s] = cp(b); continue; }
    if (a.c && b.c) I.arms[s] = { c: lerp3(a.c, b.c, w), el: lerp3(elOf(a, s), elOf(b, s), w) }; else I.arms[s] = { w: inReach(I, K, s, lerp3(handOf(J0, K, s, a), handOf(J1, K, s, b), w)), el: lerp3(elOf(a, s), elOf(b, s), w) }; } }

  // ---- pins ----
  const pin = (I, o) => I.pins.life = Object.assign({ phase: '', progress: 0, contact: { L: null, R: null }, props: [] }, o || {});
  const prop = (I, piece, hand, p, R, held) => { const o = { piece, hand: hand || null, held: !!held, p: r4(p), R: mat3.r4(R || mat3.I()) }; I.pins.life.props.push(o); return o; };
  function post(S, P) { const X = P.life; if (!X) return; const w = S.I.want || {}, h = { L: P.handL, R: P.handR }; X.miss_m = {}; for (const s of SIDES) if (w[s]) X.miss_m[s] = +len(sub(h[s], w[s])).toFixed(4); }

  /* ---- registering a clip: its table row, and the pose fn(t, u, I, K, clip): t runs 0..1 to the last frame of a one-shot, 0..1 to the wrap of a loop ---- */
  function clip(name, o, fn) { if (C.ANIMS[name]) throw new Error('rig 13 already has the clip ' + name); if (!(o.frames > 0) || !(o.ms > 0)) throw new Error(name + ': frames and ms');
    CLIPS[name] = Object.assign({ set: 'job', bodies: 'every body' }, o); NAMES.push(name); C.ANIMS[name] = o.oneShot ? { frames: o.frames, ms: o.ms, oneShot: true } : { frames: o.frames, ms: o.ms }; C.ANIM_MOUNT[name] = o.mount || 'free';
    POSE[name] = (u, I, K) => { const t = o.oneShot ? clamp01(u * o.frames / Math.max(1, o.frames - 1)) : u; fn(t, u, I, K, CLIPS[name]); if (I.pins.life) I.pins.life.progress = +t.toFixed(3); }; }
  const define = C.definePoses;
  C.definePoses = function (fn) { return define.call(C, function (lib) { const out = fn(lib); L = lib; BASE = out.POSES; out.POST = out.POST || {};
    for (const n of NAMES) { if (out.POSES[n]) throw new Error('the pose library already has ' + n); out.POSES[n] = POSE[n]; out.POST[n] = (S, P) => post(S, P); } return out; }); };

  /* ================= A2. the quarter turn on the spot ================= */
  /* right: the eyes and head go first, the right foot opens to the new way, the hips and shoulders follow over it, the left foot steps round to
     match and the weight settles. Two steps, each foot down before the other lifts. The last frame is idle f0 turned 90 degrees. */
  const TURN = { deg: 90, first: [0.08, 0.46], second: [0.50, 0.92], hips: [[0, 0], [0.16, 4], [0.50, 48], [0.92, 90], [1, 90]], head: [[0, 0], [0.20, 26], [0.50, 20], [0.92, 0], [1, 0]], chest: [[0, 0], [0.22, 9], [0.55, 6], [0.92, 0], [1, 0]], lift: 0.040, dip: 0.014, sway: 0.030, armOut: 0.020 };
  function quarter(t, I, K, side) { const J0 = base(K, 'idle', 0), J1 = turned(J0, side * TURN.deg), a = side > 0 ? 'R' : 'L', b = side > 0 ? 'L' : 'R';
    const yaw = side * key(t, TURN.hips), w = Math.abs(yaw) / TURN.deg; copy(I, J0);
    I.pelvis.p = lerp3(J0.pelvis.p, J1.pelvis.p, w); I.pelvis.yaw = J0.pelvis.yaw + yaw;
    const q1 = (t - TURN.first[0]) / (TURN.first[1] - TURN.first[0]), q2 = (t - TURN.second[0]) / (TURN.second[1] - TURN.second[0]);
    /* the weight goes over the foot that stays: to the outer foot for the first step, on to the inner for the second */
    const on = (s, k) => { const f = I.legs[s].p; I.pelvis.p[0] += (f[0] - I.pelvis.p[0]) * k; I.pelvis.p[1] += (f[1] - I.pelvis.p[1]) * k; };
    I.legs[a] = step(J0.legs[a], J1.legs[a], q1, K, { lift: TURN.lift, pitch: 10 }); I.legs[b] = step(J0.legs[b], J1.legs[b], q2, K, { lift: TURN.lift, pitch: 16 });
    on(b, 0.30 * bell(t, 0, 0.50)); on(a, 0.34 * bell(t, 0.44, 1)); I.pelvis.p[2] -= TURN.dip * K.k.l * (bell(t, 0.02, 0.5) + bell(t, 0.46, 0.98));
    I.plant = { L: true, R: true }; if (q1 > 0 && q1 < 1) I.plant[a] = false; if (q2 > 0 && q2 < 1) I.plant[b] = false;
    const hd = side * key(t, TURN.head), ch = side * key(t, TURN.chest); I.neck.yaw += hd * 0.4; I.head.yaw += hd * 0.6; I.chest.yaw += ch * 0.6; I.spine.yaw += ch * 0.4;
    const o = bell(t, 0.1, 0.95) * TURN.armOut * K.k.x; for (const s of SIDES) I.arms[s].c = add(J0.arms[s].c, [G(s) * o, (s === a ? -0.03 : 0.04) * bell(t, 0.1, 0.95) * K.k.a, 0.5 * o]);
    if (hd) I.face.eyes = J0.face.eyes;
    pin(I, { phase: q1 < 0 ? 'look' : q1 < 1 ? 'first step' : q2 <= 0 ? 'weight across' : q2 < 1 ? 'second step' : 'settled', heading_deg: +yaw.toFixed(2), turn_deg: side * TURN.deg, foot: q1 > 0 && q1 < 1 ? a : q2 > 0 && q2 < 1 ? b : null }); }
  clip('turnRight', { frames: 10, ms: 85, oneShot: true, group: 'turn', set: 'common', ends: ['idle f0', 'idle f0, facing 90 degrees further to the right'], turn_deg: 90 }, (t, u, I, K) => quarter(t, I, K, 1));
  clip('turnLeft', { frames: 10, ms: 85, oneShot: true, group: 'turn', set: 'common', ends: ['idle f0', 'idle f0, facing 90 degrees further to the left'], turn_deg: -90 }, (t, u, I, K) => quarter(t, I, K, -1));

  /* ---- the body's own surface, so a hand laid on it or a back against a wall fits every build: how far out the trunk stands at a height
     (rest idle, figure frame), measured once per body on its mesh ---- */
  const SURF = new WeakMap(); let measuring = false;
  function surface(K) { let M = SURF.get(K.B); if (M) return M; if (measuring) return null; measuring = true; const S = C.evalClip('idle', 0, K.B), F = C.posed(S, K.B); measuring = false;
    const pts = []; for (const f of F) if (/^(torso|skirt|shawl)$/.test(String(f.part))) for (const v of f.v) pts.push(v);
    const near = (z, x, dz, dx) => pts.filter((p) => Math.abs(p[2] - z) < dz && Math.abs(p[0] - x) < dx);
    const trunk = F.filter((f) => /^(torso|shawl)$/.test(String(f.part))), tv = [].concat(...trunk.map((f) => f.v));
    M = { front: (z, x) => { const q = near(z, x || 0, 0.07, 0.10); return q.length ? Math.max(...q.map((p) => p[1])) : 0.12; }, back: (z) => { const q = tv.filter((p) => Math.abs(p[2] - z) < 0.09); return q.length ? Math.min(...q.map((p) => p[1])) : -0.12; } };
    SURF.set(K.B, M); return M; }
  /* the palm's place on the stomach, in the chest's frame: on the surface over the belt */
  const bellyC = (K, s, dx) => { const z = lerp(K.D.waistZ, K.D.chestZ, 0.15) - 0.06 * K.D.zs, M = surface(K), y = M ? M.front(z, 0) : 0.12; return [G(s) * (dx == null ? 0.035 : dx) * K.k.x, y + 0.030, z - K.D.chestZ]; };
  const onBelly = (I, K, s, k, dx, off) => { const c = bellyC(K, s, dx), A = I.arms[s]; const w = L.fkp(chestW(I, K), off ? add(c, off) : c); toward(I, K, s, A, w, k, [G(s) * 0.85, -0.75, -0.25]); };
  /* a slow shift of weight: the hips go over one foot, the back answers, the feet stay */
  const shift = (I, K, x) => { I.pelvis.p[0] += 0.030 * x * K.k.f; I.pelvis.roll = (I.pelvis.roll || 0) - 2.2 * x; I.spine.roll = (I.spine.roll || 0) + 2.6 * x; I.chest.roll = (I.chest.roll || 0) + 0.8 * x; };
  /* a level turn of the head, shared with the neck and, past what a neck does kindly, the chest */
  const look = (I, yaw, pitch) => { const c = Math.sign(yaw) * Math.max(0, Math.abs(yaw) - 46) * 0.6; I.chest.yaw += c * 0.6; I.spine.yaw += c * 0.4; I.neck.yaw += (yaw - c) * 0.42; I.head.yaw += (yaw - c) * 0.58; if (pitch) { I.neck.pitch += pitch * 0.4; I.head.pitch += pitch * 0.6; } };
  const pocketW = (I, K, s) => add(hip(I, K, s), [G(s) * 0.035 * K.k.x, 0.065 * K.k.l + 0.01, -0.055 * K.k.l]);
  const IDLE_ENDS = ['idle f0', 'idle f0'];

  /* ================= A3. waiting ================= */
  /* against a wall or a post: the seat and the shoulders on it, one foot out in front, the other sole flat on it behind, hands in the pockets.
     The wall stands WALL.y behind the pivot for every body (a post the same, its near face there). */
  const WALL = { y: -0.30, foot: 0.235, soleZ: 0.27, pitch: 78 };
  function leaning(I, K, u) { const D = K.D, M = surface(K), J0 = base(K, 'idle', 0), seat = M ? M.back(D.pelvisZ) : -0.14, blades = M ? M.back(lerp(D.chestZ, D.shZ, 0.5)) : -0.14, br = Math.sin(TAU * u); copy(I, J0);
    /* the hips come down by what the slanted leg gives away, so a short leg stands as firm as a long one */
    const py = WALL.y - seat + 0.004, fy = py + WALL.foot * K.k.l, leg = (D.thigh + D.shin) * 0.992, dz = Math.sqrt(leg * leg - Math.pow(WALL.foot * K.k.l, 2)); I.pelvis.p = [0.018 * K.k.f, py, D.ankle + dz + (D.pelvisZ - D.hipZ)]; I.pelvis.pitch = 0; I.pelvis.roll = 1.5;
    /* the shoulders come back to the wall as well: the small of the back does not reach it */
    const gap = (WALL.y - blades) - (WALL.y - seat), rise = lerp(D.chestZ, D.shZ, 0.5) - D.pelvisZ, tilt = Math.atan2(-gap, rise) / DEG; const so = K.stoop || 0; /* an old back straightens against a wall */ I.spine.pitch = tilt * 0.9 - 1 - so * 0.5; I.chest.pitch = tilt * 0.1 + 1 + 0.9 * br - so * 0.3; I.neck.pitch = 8 + so * 0.5; I.head.pitch = -2;
    I.legs.R = { p: [J0.legs.R.p[0] + 0.012, fy, D.ankle], yaw: 9, pitch: 0 }; I.legs.L = { p: [J0.legs.L.p[0], WALL.y + D.ankle + 0.004, WALL.soleZ * K.k.l], yaw: -4, pitch: WALL.pitch, splay: 0.1 };
    I.plant = { L: true, R: true }; for (const s of SIDES) palm(I, K, s, inReach(I, K, s, pocketW(I, K, s)), [G(s) * 0.75, -0.5, -0.2]);
    look(I, 24 * Math.sin(TAU * u), 3 * Math.max(0, -br)); face(I, u > 0.58 && u < 0.66 ? 'shut' : 'open', 'flat', 'flat');
    pin(I, { phase: 'lean', wall: { y: WALL.y, facing: 'away from it' }, contact: { L: { what: 'own pocket' }, R: { what: 'own pocket' } } }); }
  function leanMove(t, I, K, out) { const q = out ? 1 - t : t, J0 = base(K, 'idle', 0), J1 = cp(I); leaning(J1, K, 0); const k = seg(q, 0.10, 0.86); mix(I, J0, J1, k, K);
    I.legs.R = step(J0.legs.R, J1.legs.R, (q - 0.02) / 0.40, K, { lift: 0.03, pitch: 6 }); const q2 = (q - 0.46) / 0.52, e = sm(q2); I.legs.L = q2 <= 0 ? cp(J0.legs.L) : { p: [lerp(J0.legs.L.p[0], J1.legs.L.p[0], e), lerp(J0.legs.L.p[1], J1.legs.L.p[1], e) + 0.05 * Math.sin(Math.PI * clamp01(q2)), lerp(J0.legs.L.p[2], J1.legs.L.p[2], sm(q2 * 1.15))], yaw: lerp(J0.legs.L.yaw, J1.legs.L.yaw, e), pitch: lerp(0, WALL.pitch, e), splay: 0.1 * e };
    I.plant = { L: q2 <= 0, R: q <= 0.02 || q >= 0.42 }; I.pelvis.p[2] -= 0.012 * bell(q, 0.05, 0.6) * K.k.l; face(I, 'open', 'flat', 'flat');
    pin(I, { phase: q <= 0 ? 'stand' : q >= 1 ? 'lean' : out ? 'push off' : 'back to the wall', wall: { y: WALL.y, facing: 'away from it' } }); }
  clip('leanWallIn', { frames: 8, ms: 95, oneShot: true, group: 'wait', set: 'common', ends: ['idle f0', 'leanWall f0'] }, (t, u, I, K) => leanMove(t, I, K, false));
  clip('leanWall', { frames: 12, ms: 210, group: 'wait', set: 'common' }, (t, u, I, K) => leaning(I, K, u));
  clip('leanWallOut', { frames: 8, ms: 90, oneShot: true, group: 'wait', set: 'common', ends: ['leanWall f0', 'idle f0'] }, (t, u, I, K) => leanMove(t, I, K, true));

  /* on a crate or a step (the seat of sitDown, sitIdle and standUp): elbows on the knees, hands together, a look each way, and back */
  clip('sitWait', { frames: 18, ms: 140, oneShot: true, group: 'wait', set: 'common', mount: 'seat', ends: ['sitIdle f0', 'sitIdle f0'] }, (t, u, I, K) => { const J0 = base(K, 'sitIdle', 0), k = hump(t, 0.02, 0.30, 0.72, 1); copy(I, J0); const rub = Math.sin(TAU * 3 * t) * k;
    I.spine.pitch += 14 * k; I.chest.pitch += 8 * k; I.neck.pitch -= 11 * k; I.head.pitch -= 14 * k; look(I, key(t, [[0, 0], [0.28, 0], [0.42, -32], [0.52, -32], [0.66, 28], [0.76, 28], [0.92, 0], [1, 0]]), 0);
    const kn = lerp3(J0.legs.L.p, J0.legs.R.p, 0.5), z = 0.44 + 0.10 * K.k.l; for (const s of SIDES) toward(I, K, s, J0.arms[s], [G(s) * 0.024 + 0.006 * rub, kn[1] - 0.02 * K.k.l, z + (s === 'R' ? 0.018 : -0.012) + 0.006 * rub * G(s)], k, [G(s) * 0.95, -0.35, -0.3]);
    face(I, t > 0.55 && t < 0.60 ? 'shut' : 'open', 'flat', 'flat'); I.pins = {}; pin(I, { phase: k >= 1 ? 'elbows on knees' : 'lean', seat: { seatZ: 0.44 } }); });

  /* out to sea: the hand up as a visor, level, the eyes along the horizon from one side to the other */
  const VISOR = { brow: [0.082, 0.082, 0.082], chin: [0.11, 0.12, -0.08], chest: [0.12, 0.18, 0.18] };
  clip('lookSea', { frames: 18, ms: 130, oneShot: true, group: 'wait', set: 'common', ends: IDLE_ENDS }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), k = hump(t, 0.04, 0.28, 0.76, 0.98), q = clamp01(t < 0.5 ? t / 0.28 : (0.98 - t) / 0.22); copy(I, J0); shift(I, K, 0.7 * k); lean(I, 3.5 * k, 0.6);
    look(I, key(t, [[0, 0], [0.26, -10], [0.38, -34], [0.44, -34], [0.64, 30], [0.72, 30], [0.92, 0], [1, 0]]), -4 * k); const s = 'R', A = J0.arms[s], from = handOf(I, K, s, A), P = [from, chestPt(I, K, VISOR.chest), headPt(I, K, VISOR.chin), headPt(I, K, VISOR.brow)], e = sm(q) * 3, i = Math.min(2, Math.floor(e));
    const E = [elOf(A, s), [0.6, -0.6, -0.6], [0.9, -0.1, -0.7], [0.95, 0.10, -0.75]]; if (q > 0) I.arms[s] = { w: inReach(I, K, s, lerp3(P[i], P[i + 1], e - i)), el: lerp3(E[i], E[i + 1], e - i) };
    face(I, q >= 1 ? 'narrow' : 'open', q >= 1 ? 'knit' : 'flat', 'flat'); pin(I, { phase: q >= 1 ? 'looking out' : t < 0.5 ? 'hand up' : 'hand down', contact: { L: null, R: q >= 1 ? { what: 'own brow' } : null } }); });

  /* cold hands: up to the mouth, a breath into them, a rub, and down */
  clip('warmHands', { frames: 18, ms: 120, oneShot: true, group: 'wait', set: 'common', ends: IDLE_ENDS }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), up = hump(t, 0.02, 0.24, 0.84, 1), blow = hump(t, 0.24, 0.32, 0.44, 0.52), rubK = hump(t, 0.50, 0.58, 0.80, 0.88), r = Math.sin(TAU * (t - 0.50) * 9) * rubK; copy(I, J0);
    I.spine.pitch += 6 * up; I.chest.pitch += 5 * up; I.head.pitch += 4 * hump(t, 0.10, 0.26, 0.46, 0.56);
    const m = mouth(I, K), c = chestPt(I, K, [0, 0.245, 0.06]), at = lerp3(add(m, [0, 0.055, -0.045]), c, seg(t, 0.44, 0.56)); for (const s of SIDES) toward(I, K, s, J0.arms[s], add(at, [G(s) * 0.022, 0.030 * r * G(s), 0.022 * r * G(s)]), up, [G(s) * 0.8, -0.5, -0.8], chestPt(I, K, [G(s) * 0.13, 0.20, -0.10]));
    face(I, 'open', 'flat', blow > 0.5 ? 'open' : 'flat'); pin(I, { phase: blow > 0.5 ? 'breath' : rubK > 0.5 ? 'rub' : 'hands', contact: up >= 1 ? { L: { what: 'other hand' }, R: { what: 'other hand' } } : { L: null, R: null } }); });

  /* a stone nudged with the toe: it rolls on and stops. STONE is where the game lays it, and where it comes to rest */
  const STONE = { from: [0.10, 0.272, 0.030], to: [0.13, 0.62, 0.030], hit: 5, frames: 12 };
  clip('nudgeStone', { frames: STONE.frames, ms: 105, oneShot: true, group: 'wait', set: 'common', ends: IDLE_ENDS, contact: 'frame 5, the toe meets the stone' }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), h = STONE.hit / (STONE.frames - 1), D = K.D, toe = FOOT.toe * D.footK, at = STONE.from[1] - 0.046 - toe; copy(I, J0);
    const w = hump(t, 0, 0.20, 0.78, 1); shift(I, K, -0.9 * w); I.pelvis.p[2] -= 0.010 * w * K.k.l; const F0 = J0.legs.R; const y = key(t, [[0, F0.p[1]], [0.26, F0.p[1] - 0.085], [h, at], [h + 0.16, at + 0.045], [0.94, F0.p[1]], [1, F0.p[1]]]), z = 0.030 * hump(t, 0.02, 0.24, 0.62, 0.92) * K.k.l;
    const pt = key(t, [[0, 0], [0.24, 22], [h, 6], [h + 0.16, -8], [0.92, 0], [1, 0]]), fx = lerp(F0.p[0], STONE.from[0], hump(t, 0.05, h, h + 0.1, 0.95)); const p = footPivot([fx, y, D.ankle], pt, D.ankle, D.footK); I.legs.R = { p: [p[0], p[1], p[2] + z], yaw: lerp(F0.yaw, 2, hump(t, 0.05, h, h + 0.1, 0.95)), pitch: pt }; I.plant = { L: true, R: t <= 0.02 || t >= 0.94 };
    look(I, 6 * w, 13 * hump(t, 0, 0.18, 0.46, 0.80)); for (const s of SIDES) I.arms[s].c = add(I.arms[s].c, [G(s) * 0.02 * w, G(s) * -0.05 * bell(t, 0.1, 0.8) * K.k.a, 0.01 * w]);
    const r = sm(Math.sqrt(clamp01((t - h) / (0.90 - h)))) , sp = lerp3(STONE.from, STONE.to, t <= h ? 0 : 1 - Math.pow(1 - clamp01((t - h) / (0.92 - h)), 2.2)); face(I, 'open', 'flat', t > h && t < 0.9 ? 'smile' : 'flat');
    pin(I, { phase: t < h - 1e-6 ? 'foot back' : t < h + 1e-6 ? 'touch' : r < 1 ? 'rolls' : 'stops' }); prop(I, 'stone', null, sp, null, false); });

  /* ================= A4. two people standing and talking =================
     talkStanding and listenNod are rig 12's and stay the talker and the listener; these are the greetings round them. */
  clip('wave', { frames: 14, ms: 95, oneShot: true, group: 'talk', set: 'common', ends: IDLE_ENDS }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), k = hump(t, 0.02, 0.26, 0.76, 0.98), w = Math.sin(TAU * (t - 0.26) * 5.2) * hump(t, 0.22, 0.30, 0.70, 0.80); copy(I, J0); shift(I, K, -0.6 * k); I.head.roll += 5 * k; I.head.yaw += 6 * k; I.chest.yaw -= 4 * k;
    toward(I, K, 'R', J0.arms.R, chestPt(I, K, [0.315 + 0.085 * w, 0.12, 0.47 - 0.02 * Math.abs(w)]), k, [0.55, -0.35, -1], chestPt(I, K, [0.36, 0.17, 0.02])); face(I, 'open', k > 0.6 ? 'up' : 'flat', k > 0.3 ? 'smile' : 'flat'); pin(I, { phase: k >= 1 ? 'wave' : t < 0.5 ? 'hand up' : 'hand down' }); });
  clip('walkNod', { frames: 8, ms: 110, group: 'talk', set: 'common', travels: 'as walk' }, (t, u, I, K) => { const J = base(K, 'walk', u); copy(I, J); const n = Math.pow(bell(u, 0.10, 0.72), 1.3); I.neck.pitch += 7 * n; I.head.pitch += 15 * n; I.chest.pitch += 2.5 * n; I.head.yaw += 9 * bell(u, 0, 1); face(I, 'open', 'flat', 'smile'); pin(I, { phase: n > 0.5 ? 'nod' : 'walk', speed_mps: J.meta && J.meta.speed }); });
  clip('pointWay', { frames: 18, ms: 115, oneShot: true, group: 'talk', set: 'common', ends: IDLE_ENDS, points: '35 degrees to the right of his facing' }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), k = hump(t, 0.06, 0.28, 0.76, 0.98), A = 35 * DEG, jab = 0.035 * (bell(t, 0.36, 0.48) + bell(t, 0.52, 0.64)); copy(I, J0); shift(I, K, 0.6 * k); I.chest.yaw += 12 * k; I.spine.yaw += 5 * k;
    look(I, key(t, [[0, 0], [0.24, 24], [0.46, 24], [0.58, -22], [0.74, -22], [0.94, 0], [1, 0]]), 0); const sh = shoulder(I, K, 'R'), r = 0.91 * armLen(K) + jab * K.k.a, w = add(sh, [Math.sin(A) * r, Math.cos(A) * r, 0.045 + jab]);
    toward(I, K, 'R', J0.arms.R, w, k, [0.8, -0.3, -0.7], chestPt(I, K, [0.26, 0.30, -0.02])); face(I, 'open', k > 0.5 ? 'up' : 'flat', t > 0.34 && t < 0.72 && Math.floor(t * 18) % 2 ? 'open' : 'flat'); pin(I, { phase: k >= 1 ? 'point' : t < 0.5 ? 'arm up' : 'arm down', points_deg: 35 }); });

  /* ================= B. hungry and tired =================
     Stage 1 is one passing gesture over the ordinary idle. Stage 2 has its own idle and its own walk. The feet of both idles are idle's own, and the feet
     of both walks are walk's own on a slower clock (122 ms for 110: 0.90 of the speed), so the game can change between them on any frame it
     changes idle for walk, and nothing slides. */
  clip('peckish', { frames: 16, ms: 120, oneShot: true, group: 'need', set: 'common', ends: IDLE_ENDS }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), k = hump(t, 0.02, 0.26, 0.78, 1), a = TAU * 2 * clamp01((t - 0.28) / 0.46); copy(I, J0); shift(I, K, 0.5 * k); I.spine.pitch += 4 * k; I.chest.pitch += 3 * k; look(I, 0, 9 * hump(t, 0.10, 0.30, 0.52, 0.72));
    onBelly(I, K, 'R', k, 0.03, [0.028 * Math.sin(a) * k, 0, 0.024 * (1 - Math.cos(a)) * k * 0.6]); face(I, 'open', k > 0.6 ? 'up' : 'flat', 'flat'); pin(I, { phase: k >= 1 ? 'hand on stomach' : 'hand', contact: { L: null, R: k >= 1 ? { what: 'own stomach' } : null } }); });
  clip('yawn', { frames: 16, ms: 130, oneShot: true, group: 'need', set: 'common', ends: IDLE_ENDS }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), k = hump(t, 0.10, 0.34, 0.66, 0.92), y = hump(t, 0.16, 0.42, 0.58, 0.74); copy(I, J0); I.spine.pitch -= 5 * y; I.chest.pitch -= 5 * y; I.neck.pitch -= 5 * y; I.head.pitch -= 9 * y; I.pelvis.p[2] += 0.004 * y; look(I, 0, 9 * hump(t, 0.72, 0.84, 0.88, 1));
    const m = mouth(I, K); toward(I, K, 'L', J0.arms.L, add(m, [-0.012, 0.058, -0.022]), k, [-0.75, -0.45, -0.75], chestPt(I, K, [-0.12, 0.22, -0.04])); I.arms.R.c = add(I.arms.R.c, [0.02 * y, -0.03 * y, 0]); face(I, y > 0.35 ? 'shut' : 'half', y > 0.35 ? 'up' : 'flat', y > 0.2 ? 'open' : 'flat'); pin(I, { phase: y > 0.35 ? 'yawn' : t < 0.4 ? 'breath in' : 'settle', contact: { L: k >= 1 ? { what: 'over the mouth' } : null, R: null } }); });
  /* the carriage of a hungry body: rounded over an empty middle, a hand there; of a worn one: everything hangs, the head last */
  function hungry(I, K, b) { I.pelvis.pitch = (I.pelvis.pitch || 0) - 3; I.spine.pitch += 5; I.chest.pitch += 4 + 0.9 * b; I.head.pitch -= 1; onBelly(I, K, 'R', 1, 0.035, [0, 0, 0.004 * b]); face(I, 'open', 'up', 'flat'); }
  function worn(I, K, b, hang) { I.pelvis.p[2] -= 0.012 * K.k.l; I.pelvis.pitch = (I.pelvis.pitch || 0) - 4; I.spine.pitch += 5; I.chest.pitch += 6 + 1.5 * b; I.neck.pitch += 2; I.head.pitch += 1 - 1.2 * b; for (const s of SIDES) { const c = I.arms[s].c; I.arms[s] = { c: [c[0] - G(s) * 0.012, c[1] * hang + 0.040 * K.k.a, c[2] + 0.004], el: [G(s) * 0.25, -1, -0.1] }; } }
  clip('hungryIdle', { frames: 8, ms: 230, group: 'need', set: 'common' }, (t, u, I, K) => { copy(I, base(K, 'idle', 0)); const b = Math.sin(TAU * u); I.pins = {}; shift(I, K, 0.8 + 0.12 * b); hungry(I, K, b); if (u > 0.5 && u < 0.7) I.face.eyes = 'half'; pin(I, { phase: 'hungry', contact: { L: null, R: { what: 'own stomach' } } }); });
  clip('hungryWalk', { frames: 8, ms: 122, group: 'need', set: 'common', travels: '0.90 of walk' }, (t, u, I, K) => { const J = base(K, 'walk', u); copy(I, J); I.pins = {}; hungry(I, K, 0); const v = (J.meta && J.meta.speed || 0) * 110 / 122; I.meta.speed = +v.toFixed(3); pin(I, { phase: 'hungry', speed_mps: I.meta.speed, contact: { L: null, R: { what: 'own stomach' } } }); });
  clip('wornIdle', { frames: 8, ms: 260, group: 'need', set: 'common' }, (t, u, I, K) => { copy(I, base(K, 'idle', 0)); const b = Math.sin(TAU * u); I.pins = {}; shift(I, K, -0.7 - 0.15 * b); worn(I, K, b, 1); face(I, 'half', 'flat', 'flat'); if (u > 0.55 && u < 0.8) I.face.eyes = 'shut'; pin(I, { phase: 'worn out' }); });
  clip('wornWalk', { frames: 8, ms: 122, group: 'need', set: 'common', travels: '0.90 of walk' }, (t, u, I, K) => { const J = base(K, 'walk', u); copy(I, J); I.pins = {}; const c1 = Math.cos(TAU * u); I.pelvis.roll *= 1.35; I.spine.roll = (I.spine.roll || 0) * 1.3; worn(I, K, 0, 0.55); I.head.roll += 1.6 * c1; face(I, 'half', 'flat', 'flat'); const v = (J.meta && J.meta.speed || 0) * 110 / 122; I.meta.speed = +v.toFixed(3); pin(I, { phase: 'worn out', speed_mps: I.meta.speed }); });

/*LIFE-MORE*/
  C.LIFE = { VERSION, of: 'characterIsoRig13 ' + C.revision, CLIPS, names: () => NAMES.slice(), TURN, WALL, STONE,
    fits: (n, build) => { const c = CLIPS[n]; if (!c || !c.ages) return true; const B = C.buildOf(build); return c.ages.indexOf(B.b.age) >= 0; },
    props: (n, k, build, o) => { const S = C.evalClip(n, C.uOf(C.ANIMS[n] ? n : n, k), C.buildOf(build), o), P = C.pinsOf(S); return (P.life && P.life.props) || (P.tavern && P.tavern.props) || []; },
    lib: { clip, add, sub, mul, len, lerp, lerp3, clamp01, sm, seg, bell, hump, G, r4, SIDES, cp, key, loopKey, spin, mat3, A3, base, copy, stooped, bodyW, chestW, pelvisW, headW, shoulder, hip, armLen, sc, elOf, inReach, palm, handOf, toward, surface, bellyC, onBelly, shift, look, pocketW, chestPt, headPt, mouth,
      footPivot, rockFoot, step, lean, turned, face, mix, pin, prop, TAU, DEG, pose: () => L } };
})(typeof globalThis !== 'undefined' ? globalThis : window);
