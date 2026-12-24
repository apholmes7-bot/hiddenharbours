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
  const CLIPS = {}, POSE = {}, NAMES = [], PAIRS = [];
  /* two people on one clock: { name, a, b (the clips), at (b's pivot in a's frame), facing (b's, against a's), loops, frames: { what: k } } */
  const pair = (o) => { PAIRS.push(o); };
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
  function mix(I, J0, J1, w, K) { copy(I, J0); L.blendIntent(I, J1, w); for (const s of SIDES) { const p0 = J0.legs[s].splay, p1 = J1.legs[s].splay; if (p0 != null || p1 != null) I.legs[s].splay = lerp(p0 == null ? 0.10 : p0, p1 == null ? 0.10 : p1, w); }
    for (const s of SIDES) { const a = J0.arms[s], b = J1.arms[s]; if (w <= 0) { I.arms[s] = cp(a); continue; } if (w >= 1) { I.arms[s] = cp(b); continue; }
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
    /* the trunk's half width at a height, cut through its faces */
    const side = (z) => { let m = 0; for (const f of trunk) for (let i = 0; i < f.v.length; i++) { const a = f.v[i], b = f.v[(i + 1) % f.v.length]; if ((a[2] - z) * (b[2] - z) <= 0 && a[2] !== b[2]) m = Math.max(m, Math.abs(a[0] + (b[0] - a[0]) * (z - a[2]) / (b[2] - a[2]))); } return m || 0.14; };
    const av = []; for (const f of F) if (/^(upper|sleeve).*R$/.test(f.part)) for (const p of f.v) av.push(p[1]); const armR = av.length ? (Math.max(...av) - Math.min(...av)) / 2 : 0.09;   // his or her own arm, half as thick as it is
    M = { armR, side: (z) => side(z), front: (z, x) => { const q = near(z, x || 0, 0.07, 0.10); return q.length ? Math.max(...q.map((p) => p[1])) : 0.12; }, back: (z) => { const q = tv.filter((p) => Math.abs(p[2] - z) < 0.09); return q.length ? Math.min(...q.map((p) => p[1])) : -0.12; } };
    SURF.set(K.B, M); return M; }
  /* the palm's place on the stomach, in the chest's frame: on the surface over the belt */
  const bellyC = (K, s, dx) => { const z = lerp(K.D.waistZ, K.D.chestZ, 0.15) - 0.06 * K.D.zs, M = surface(K), y = M ? M.front(z, 0) : 0.12; return [G(s) * (dx == null ? 0.035 : dx) * K.k.x, y + 0.030, z - K.D.chestZ]; };
  const onBelly = (I, K, s, k, dx, off) => { const c = bellyC(K, s, dx), A = I.arms[s]; const w = L.fkp(chestW(I, K), off ? add(c, off) : c); toward(I, K, s, A, w, k, [G(s) * 0.85, -0.75, -0.25]); };
  /* a slow shift of weight: the hips go over one foot, the back answers, the feet stay */
  const shift = (I, K, x) => { I.pelvis.p[0] += 0.030 * x * K.k.f; I.pelvis.roll = (I.pelvis.roll || 0) - 2.2 * x; I.spine.roll = (I.spine.roll || 0) + 2.6 * x; I.chest.roll = (I.chest.roll || 0) + 0.8 * x; };
  /* a level turn of the head, shared with the neck and, past what a neck does kindly, the chest */
  const look = (I, yaw, pitch) => { const c = Math.sign(yaw) * Math.max(0, Math.abs(yaw) - 46) * 0.6; I.chest.yaw += c * 0.6; I.spine.yaw += c * 0.4; I.neck.yaw += (yaw - c) * 0.42; I.head.yaw += (yaw - c) * 0.58; if (pitch) { I.neck.pitch += pitch * 0.4; I.head.pitch += pitch * 0.6; } };
  const pocketW = (I, K, s) => add(hip(I, K, s), [G(s) * 0.035 * K.k.x, 0.065 * K.k.l + 0.01, -0.055 * K.k.l]);
  /* bend down (knees, then back) by as little as brings both shoulders within reach of what the hands go to: J is the pose it bends from */
  function bend(K, J, tg, o) { o = Object.assign({ drop: 0.44, back: 0.13, lean: 74 }, o || {}); const at = (q) => { const I = cp(J), l = K.k.l; I.pelvis.p = [J.pelvis.p[0], J.pelvis.p[1] - o.back * q * l, J.pelvis.p[2] - o.drop * q * l]; I.pelvis.pitch = (J.pelvis.pitch || 0) + 0.20 * o.lean * q; I.spine.pitch += 0.45 * o.lean * q; I.chest.pitch += 0.35 * o.lean * q; I.neck.pitch -= 0.16 * o.lean * q; I.head.pitch -= 0.14 * o.lean * q; return I; };
    const short = (I) => Math.max(...SIDES.filter((s) => tg[s]).map((s) => len(sub(tg[s], shoulder(I, K, s))))) - 0.955 * armLen(K); if (short(at(0)) <= 0) return at(0); let a = 0, b = 0; for (let i = 1; i <= 24; i++) { b = i / 24; if (short(at(b)) <= 0) break; a = b; } for (let i = 0; i < 10; i++) { const m = (a + b) / 2; if (short(at(m)) > 0) a = m; else b = m; } return at(b); }
  /* a level walk at a speed the clip fixes for every body (two people under one load): u the cycle, v m/s (minus: backward), T its seconds */
  function tread(I, K, u, v, T, o) { o = Object.assign({ beta: 0.62, lift: 0.045, width: 0.095, toe: 6 }, o || {}); const D = v * o.beta * T; I.plant = { L: true, R: true }; for (const s of SIDES) { const f = (((u + (s === 'R' ? 0.5 : 0)) % 1) + 1) % 1; let y, z = K.D.ankle, pitch = 0; if (f < o.beta) y = D / 2 - D * f / o.beta; else { const q = (f - o.beta) / (1 - o.beta); y = -D / 2 + D * sm(q); z += o.lift * K.k.l * Math.sin(Math.PI * q); pitch = (v > 0 ? lerp(16, -8, q) : lerp(-6, 14, q)) * Math.sin(Math.PI * q); I.plant[s] = false; }
      I.legs[s] = { p: [G(s) * o.width * K.k.f, y + (o.y || 0), z], yaw: G(s) * o.toe, pitch }; } const c = Math.cos(TAU * (u - o.beta / 2)); I.pelvis.p = [0.022 * K.k.f * c, o.py || 0, K.D.pelvisZ - (o.drop || 0.03) * K.k.l + 0.008 * Math.cos(2 * TAU * (u - o.beta / 2))]; I.pelvis.roll = -1.5 * c; I.spine.roll = 1.3 * c; }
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
  clip('lookSea', { frames: 18, ms: 130, oneShot: true, group: 'wait', set: 'common', ends: IDLE_ENDS }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), k = hump(t, 0.02, 0.36, 0.66, 1), q = clamp01(t < 0.5 ? t / 0.36 : (1 - t) / 0.36); copy(I, J0); shift(I, K, 0.7 * k); lean(I, 3.5 * k, 0.6);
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
  clip('wave', { frames: 14, ms: 95, oneShot: true, group: 'talk', set: 'common', ends: IDLE_ENDS }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), k = hump(t, 0, 0.33, 0.67, 1), w = Math.sin(TAU * (t - 0.31) * 5.3) * hump(t, 0.29, 0.38, 0.62, 0.71); copy(I, J0); shift(I, K, -0.6 * k); I.head.roll += 5 * k; I.head.yaw += 6 * k; I.chest.yaw -= 4 * k;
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



  /* ================= G. the children =================
     Written on the two children; the clips are theirs alone (group 'child'). Lengths are metres on a body 1.31 m tall. */
  const KID = 'the children';

  /* a skip: step and hop, step and hop, the knee thrown up on the hop and the arms swung wide. While a foot is down it goes back by exactly the ground covered */
  const SKIP = { frames: 10, ms: 80, speed: 1.25, foot: [[0, 0.125, 0], [1, 0.025, 0], [2, 0.030, 0.070], [3, 0.110, 0], [4, 0.010, 0], [5, -0.115, 0.072], [6, -0.105, 0.120], [7, 0.050, 0.200], [8, 0.150, 0.180], [9, 0.165, 0.070], [10, 0.125, 0]], pitch: [-6, 2, 26, -2, 3, 34, 46, 24, 4, -8, -6], down: [0, 1, 3, 4], up: [-0.022, -0.006, 0.050, -0.016, -0.010] };
  clip('skip', { frames: SKIP.frames, ms: SKIP.ms, group: 'child', bodies: KID, travels: SKIP.speed + ' m/s' }, (t, u, I, K) => { copy(I, base(K, 'idle', 0)); I.pins = {}; const n = SKIP.frames, k = Math.round(u * n) % n, f = (u * n) % n, at = (tab, x) => { const i = Math.floor(x) % n, q = x - Math.floor(x); return lerp3(tab[i].slice(1).concat(0), tab[i + 1].slice(1).concat(0), q); };
    I.plant = { L: false, R: false }; for (const s of SIDES) { const x = (f + (s === 'R' ? n / 2 : 0)) % n, p = at(SKIP.foot, x), i = Math.floor(x), pt = lerp(SKIP.pitch[i], SKIP.pitch[i + 1], x - i), dn = SKIP.down.indexOf(Math.round(x) % n) >= 0 && Math.abs(x - Math.round(x)) < 1e-6; I.legs[s] = dn ? rockFoot({ p: [G(s) * 0.070, p[0], K.D.ankle], yaw: G(s) * 4 }, pt > 3 ? pt : 0, K) : { p: [G(s) * 0.070, p[0], K.D.ankle + p[1] + (p[1] > 0 ? 0.012 : 0)], yaw: G(s) * 4, pitch: pt }; if (dn && pt > 3) I.legs[s].p[1] = p[0]; I.plant[s] = dn; }
    const c = Math.cos(TAU * u), j = k % 5; I.pelvis.p = [-0.010 * c, 0.010, K.D.pelvisZ - 0.030 + SKIP.up[j]]; I.pelvis.yaw = 8 * c; I.chest.yaw = -13 * c; I.pelvis.roll = 2.4 * Math.sin(TAU * u); lean(I, j === 2 ? 3 : 6, 0.7); I.head.roll = 3 * Math.sin(TAU * u);
    for (const s of SIDES) { const w = -G(s) * c; I.arms[s] = { c: [G(s) * (0.185 + 0.030 * Math.abs(w)), 0.03 + 0.19 * w, -0.150 + 0.070 * Math.abs(w)], el: [G(s) * 0.35, -1, -0.3] }; } face(I, 'open', 'up', 'smile'); I.meta.speed = SKIP.speed; pin(I, { phase: j === 2 ? 'hop' : 'step', speed_mps: SKIP.speed }); });

  /* down at a rock pool: hunkered with one hand flat on the rock, the other stirring the water; down, a long look, up */
  const POOL = { at: [0.060, 0.250, 0.035], stir: 0.028, rock: [-0.125, 0.235, 0.045] };
  const poolSit = (K) => { const J = base(K, 'idle', 0); J.pins = {}; J.legs.L.p[1] += 0.03; J.legs.R.p[1] -= 0.02; J.legs.L.yaw = -16; J.legs.R.yaw = 16; const B = bend(K, J, { R: POOL.at, L: POOL.rock }, { drop: 0.62, back: 0.17, lean: 66 }); B.pins = {}; B.neck.pitch -= 9; B.head.pitch -= 12; return B; };
  
  const pool = (I, K, w, h) => { const J0 = base(K, 'idle', 0), J1 = poolSit(K); mix(I, J0, J1, w, K); I.pins = {}; toward(I, K, 'L', J0.arms.L, POOL.rock, sm(w * 1.15), [-0.8, -0.8, 0.1]); toward(I, K, 'R', J0.arms.R, h, sm(w * w), [0.6, -0.8, -0.2]); if (w < 1) delete I.want; };
  const poolEnds = (I, K, w) => { if (w <= 0) I.face = cp(base(K, 'idle', 0).face); else face(I, 'open', 'up', 'flat'); pin(I, { phase: w >= 1 ? 'at the pool' : 'between', pool: { at: POOL.at.slice() }, contact: w >= 1 ? { L: { what: 'the rock' }, R: { what: 'the water' } } : { L: null, R: null } }); };
  clip('poolDown', { frames: 6, ms: 95, oneShot: true, group: 'child', bodies: KID, ends: ['idle f0', 'poolLook f0'] }, (t, u, I, K) => { const w = sm(t); pool(I, K, t >= 1 ? 1 : w, POOL.at); poolEnds(I, K, t >= 1 ? 1 : w); });
  clip('poolLook', { frames: 12, ms: 170, group: 'child', bodies: KID }, (t, u, I, K) => { const st = u < 0.5 ? Math.sin(TAU * u * 2) : 0, c2 = u < 0.5 ? 1 - Math.cos(TAU * u * 2) : 0, pk = bell(u, 0.55, 0.95), h = add(POOL.at, [POOL.stir * st, 0.5 * POOL.stir * c2 + 0.02 * pk, 0.020 * pk]); pool(I, K, 1, h);  I.head.roll += 5 * pk; I.head.yaw += 6 * st - 5 * pk; I.chest.pitch += 1.2 * Math.sin(TAU * u); palm(I, K, 'R', h, [0.6, -0.8, -0.2]); palm(I, K, 'L', POOL.rock, [-0.8, -0.8, 0.1]); face(I, u > 0.44 && u < 0.52 ? 'shut' : 'open', 'up', pk > 0.3 ? 'smile' : 'flat'); pin(I, { phase: u < 0.5 ? 'stirs the water' : 'sees something', pool: { at: POOL.at.slice() }, contact: { L: { what: 'the rock' }, R: { what: 'the water' } } }); });
  clip('poolUp', { frames: 6, ms: 95, oneShot: true, group: 'child', bodies: KID, ends: ['poolLook f0', 'idle f0'] }, (t, u, I, K) => { const w = 1 - sm(t); pool(I, K, t <= 0 ? 1 : t >= 1 ? 0 : w, POOL.at); poolEnds(I, K, t <= 0 ? 1 : t >= 1 ? 0 : w); });

  /* a stone thrown at the sea: back over the shoulder, a step into it, gone at frame 6 */
  const THROW = { frames: 14, let: 7 };
  clip('throwStone', { frames: THROW.frames, ms: 75, oneShot: true, group: 'child', bodies: KID, ends: ['idle f0, the stone in his right hand', 'idle f0'], contact: 'the stone leaves the hand after frame 7' }, (t, u, I, K) => { const J0 = base(K, 'idle', 0), n = THROW.frames - 1, r = THROW.let / n, b = 0.36; J0.pins = {}; copy(I, J0); I.pins = {}; const back = hump(t, 0.02, b - 0.04, b + 0.04, r), fwd = hump(t, b + 0.01, r + 0.09, r + 0.15, 0.98);
    I.pelvis.p = add(I.pelvis.p, [0.014 * back - 0.02 * fwd, -0.030 * back + 0.055 * fwd, -0.012 * back - 0.030 * fwd]); I.pelvis.yaw += 16 * back - 14 * fwd; I.spine.yaw += 9 * back - 9 * fwd; I.chest.yaw += 18 * back - 18 * fwd; I.neck.yaw -= 20 * back - 16 * fwd; I.head.yaw -= 20 * back - 16 * fwd; lean(I, -7 * back + 13 * fwd, 0.7);
    const f0 = J0.legs.L, f1 = { p: add(f0.p, [0.005, 0.150, 0]), yaw: -6 }, q1 = (t - 0.18) / (b + 0.10 - 0.18), q2 = (t - 0.76) / 0.20; I.plant = { L: !(q1 > 0 && q1 < 1) && !(q2 > 0 && q2 < 1), R: true }; I.legs.L = q2 > 0 ? step(f1, f0, q2, K, { lift: 0.06, pitch: 10 }) : step(f0, f1, q1, K, { lift: 0.11, pitch: 6 }); I.legs.R = rockFoot(J0.legs.R, 24 * fwd, K);
    const P = key(t, [[0, [0, 0, 0]], [0.16, [0.24, -0.02, -0.18]], [b - 0.04, [0.30, -0.20, 0.13]], [b + 0.03, [0.30, -0.10, 0.25]], [b + 0.10, [0.27, 0.12, 0.32]], [r, [0.20, 0.30, 0.25]], [r + 0.13, [0.02, 0.30, -0.20]], [1, [0, 0, 0]]]), w = hump(t, 0, 0.16, r + 0.13, 1); toward(I, K, 'R', J0.arms.R, chestPt(I, K, t < 0.16 ? [0.24, -0.02, -0.18] : t > r + 0.13 ? [0.02, 0.30, -0.20] : P), w, [0.7, -0.4, -0.5]); toward(I, K, 'L', J0.arms.L, chestPt(I, K, [-0.12, 0.40, 0.02]), back * 0.9, [-0.7, -0.5, -0.5]); delete I.want;
    face(I, 'open', t > 0.1 && t < 0.6 ? 'knit' : 'up', t > r ? 'smile' : 'flat'); if (t <= 0 || t >= 1) I.face = cp(J0.face); const has = t <= r + 1e-6; pin(I, { phase: t < b ? 'back' : has ? 'over' : 'gone', contact: { L: null, R: has ? { what: 'stone' } : null }, release: { frame: THROW.let, along: [0, 0.93, 0.37], speed_mps: 7 } }); if (has) prop(I, 'stone', 'R', add(handOf(I, K, 'R', I.arms.R), mul([0, 0.02, -0.01], 1)), null, true); });

  /* a chase for two, on the run's own feet: one reaches, one looks back; and one run cycle each for the tag. The two keep CHASE.apart between them and
     change places by the quarter turns */
  const CHASE = { apart: 0.66, back: [0.02, 0.535, 0.800], tag: 3 };
  const onRun = (I, K, u) => { copy(I, base(K, 'run', u)); const m = I.meta && I.meta.speed; I.pins = {}; I.meta = Object.assign({}, I.meta, { speed: m }); return m; };
  const swing = (I, K, s, u) => { I.arms[s] = { c: [G(s) * 0.165, 0.075 + 0.145 * Math.cos(TAU * (u + (s === 'L' ? 0.5 : 0))), -0.075], el: [G(s) * 0.4, -1, -0.25] }; };
  function chaser(I, K, u, w) { const v = onRun(I, K, u), b = Math.cos(TAU * u); lean(I, 4 + 5 * w, 0.9); I.chest.yaw = lerp(I.chest.yaw, -12, 0.75); swing(I, K, 'L', u); const hold = chestPt(I, K, [0.17, 0.36, 0.01 + 0.05 * b]); if (w > 0) toward(I, K, 'R', { w: hold, el: [0.6, -0.7, -0.5] }, CHASE.back, w, [0.6, -0.6, -0.5]); else I.arms.R = { w: inReach(I, K, 'R', hold), el: [0.6, -0.7, -0.5] }; face(I, 'open', w > 0.5 ? 'up' : 'knit', 'smile'); return v; }
  function runner(I, K, u, w) { const v = onRun(I, K, u); I.chest.yaw = (I.chest.yaw || 0) + 14; I.neck.yaw = 26; I.head.yaw = 34; I.head.pitch -= 3; lean(I, -2 - 4 * w, 0.6); I.pelvis.p[2] -= 0.012 * w; swing(I, K, 'L', u); swing(I, K, 'R', u); for (const s of SIDES) I.arms[s].c = add(I.arms[s].c, [G(s) * 0.05 * w, -0.03 * w, 0.10 * w]); face(I, 'open', 'up', w > 0.5 ? 'open' : 'smile'); return v; }
  const CR = { group: 'child', bodies: KID, travels: 'the run\'s own speed' };
  clip('chaseRun', Object.assign({ frames: 6, ms: 80, partner: 'chaseFlee' }, CR), (t, u, I, K) => { const v = chaser(I, K, u, 0); pin(I, { phase: 'after', speed_mps: v }); });
  clip('chaseFlee', Object.assign({ frames: 6, ms: 80, partner: 'chaseRun' }, CR), (t, u, I, K) => { const v = runner(I, K, u, 0); pin(I, { phase: 'away', speed_mps: v }); });
  const tagAt = (u) => Math.max(0, 1 - Math.abs(u * 6 - CHASE.tag) / 2);
  clip('chaseTag', Object.assign({ frames: 6, ms: 80, oneShot: true, partner: 'chaseCaught', ends: ['chaseRun f0', 'then chaseRun f0'], contact: 'frame 3, the hand on the other\'s back' }, CR), (t, u, I, K) => { const w = sm(tagAt(u)), v = chaser(I, K, u, w), on = w >= 1; pin(I, { phase: on ? 'tag' : 'after', speed_mps: v, contact: { L: null, R: on ? { what: 'the other\'s back' } : null } }); });
  clip('chaseCaught', Object.assign({ frames: 6, ms: 80, oneShot: true, partner: 'chaseTag', ends: ['chaseFlee f0', 'then chaseFlee f0'] }, CR), (t, u, I, K) => { const v = runner(I, K, u, sm(clamp01((u * 6 - 2) / 1.2)) * (1 - sm(clamp01((u * 6 - 4.4) / 1.6)))); pin(I, { phase: u * 6 >= CHASE.tag ? 'caught' : 'away', speed_mps: v }); });
  pair({ name: 'the chase', a: 'chaseRun', b: 'chaseFlee', at: [0, CHASE.apart, 0], facing: 0 }); pair({ name: 'the tag', a: 'chaseTag', b: 'chaseCaught', at: [0, CHASE.apart, 0], facing: 0, hand: { on: CHASE.tag, off: CHASE.tag } });

  /* to school: the walk's own feet, a satchel on the right hip, its strap over the left shoulder and a hand on the strap */
  clip('schoolWalk', { frames: 8, ms: 110, group: 'child', bodies: KID, travels: 'the walk\'s own speed' }, (t, u, I, K) => { copy(I, base(K, 'walk', u)); const v = I.meta && I.meta.speed; I.pins = {}; const h = chestPt(I, K, [-0.075, 0.185, -0.055]), b = Math.cos(TAU * 2 * u), hp = pelvisW(I, K), bag = L.fkp(hp, [K.D.hipX + 0.115, -0.015 + 0.012 * Math.sin(TAU * u), 0.095 + 0.006 * b]); palm(I, K, 'L', h, [-0.8, -0.5, -0.5]); face(I, u > 0.4 && u < 0.5 ? 'shut' : 'open', 'flat', 'smile'); I.meta = Object.assign({}, I.meta, { speed: v }); pin(I, { phase: 'walk', speed_mps: v, contact: { L: { what: 'the bag\'s strap' }, R: null }, strap: [r4(chestPt(I, K, [-0.10, 0.02, 0.24])), r4(h), r4(bag)] }); prop(I, 'bag', null, bag, null, true); });

  /* at the desk: the seat low enough that both feet are flat on the floor. DESK is the furniture these were written on: metres, from the pivot */
  const DESK = { seat: 0.32, at: -0.12, top: 0.54, near: 0.06, deep: 0.36, book: [0, 0.235], page: [0.02, 0.225] };
  function atDesk(I, K, u) { const D = K.D, l = K.k.l; copy(I, base(K, 'sitIdle', 0)); I.pins = {}; delete I.pins.seat; I.pelvis.p = [0, DESK.at, DESK.seat + 0.061 * l]; I.pelvis.pitch = -4; I.spine.pitch = 8 + 0.6 * Math.sin(TAU * u); I.chest.pitch = 4; I.head.pitch = 3; I.neck.pitch = 0; for (const s of SIDES) { I.legs[s] = { p: [G(s) * 0.088, 0.075 + (s === 'L' ? 0.02 : -0.03), D.ankle], yaw: G(s) * 6 }; } I.plant = { L: true, R: true }; }
  const deskPin = (I, o) => pin(I, Object.assign({ seat: { z: DESK.seat, y: DESK.at }, desk: { top: DESK.top, near: DESK.near, deep: DESK.deep } }, o));
  const EL2 = (s) => [G(s) * 0.9, -0.6, 0.15], onBook = (s) => [G(s) * 0.125, DESK.book[1] - 0.045, DESK.top + 0.030];
  const DB = { group: 'child', bodies: KID, mount: 'seat' };
  function reads(I, K, u) { atDesk(I, K, u); palm(I, K, 'L', onBook('L'), EL2('L')); const a = 0.56, b = 0.94, q = clamp01((u - a) / (b - a)), o = onBook('R'), l = [-0.05, DESK.book[1] + 0.01, DESK.top + 0.035], tp = [0.05, DESK.book[1] - 0.01, DESK.top + 0.095], h = q <= 0 || q >= 1 ? o : key(q, [[0, o], [0.40, tp], [0.62, l], [1, o]]); palm(I, K, 'R', h, EL2('R')); const x = Math.sin(TAU * u); I.head.yaw = 5 * (u < a ? 2 * (u / a) - 1 : 1 - 2 * q); I.head.roll = 1.5 * x; face(I, 'open', 'flat', 'flat'); deskPin(I, { phase: q > 0 && q < 1 ? 'turns the page' : 'reads', contact: { L: { what: 'book' }, R: { what: q > 0 && q < 1 ? 'the page' : 'book' } } }); prop(I, 'book', null, [DESK.book[0], DESK.book[1], DESK.top + 0.004], null, false); }
  clip('deskRead', Object.assign({ frames: 8, ms: 230 }, DB), (t, u, I, K) => reads(I, K, u));
  clip('deskWrite', Object.assign({ frames: 8, ms: 140 }, DB), (t, u, I, K) => { atDesk(I, K, u); I.spine.pitch += 3; I.head.roll = -5; I.head.pitch = 5; I.head.yaw = 4; const w = u < 0.75, x = w ? lerp(-0.035, 0.065, u / 0.75) : lerp(0.065, -0.035, sm((u - 0.75) / 0.25)), z = w ? 0.010 * ((Math.round(u * 8) % 2)) : 0.028 * Math.sin(Math.PI * (u - 0.75) / 0.25), h = [DESK.page[0] + 0.03 + x, DESK.page[1], DESK.top + 0.040 + z]; palm(I, K, 'R', h, EL2('R')); palm(I, K, 'L', [-0.115, DESK.page[1] - 0.02, DESK.top + 0.022], EL2('L')); face(I, 'open', 'knit', 'flat');
    deskPin(I, { phase: w ? 'writes a line' : 'back to the margin', contact: { L: { what: 'the page' }, R: { what: 'pencil' } } }); prop(I, 'book', null, [DESK.page[0], DESK.page[1], DESK.top + 0.004], null, false); prop(I, 'pencil', 'R', add(h, [0, 0.012, -0.004]), null, true); });
  clip('deskHandUp', Object.assign({ frames: 10, ms: 100, oneShot: true, ends: ['deskRead f0', 'deskRead f0'], hold: [4, 5], contact: 'frames 4 and 5 alternate for as long as the hand stays up' }, DB), (t, u, I, K) => { reads(I, K, 0); const J = cp(I), w = hump(t, 0.02, 0.38, 0.62, 0.98), k = Math.round(t * 9), wv = k === 5 ? 1 : k === 4 ? -1 : 0; I.head.pitch = lerp(3, -7, w); I.head.yaw *= 1 - w; I.spine.pitch = lerp(8, 2, w); I.chest.pitch = lerp(4, -1, w); I.chest.roll = -6 * w; I.pelvis.p[2] += 0.010 * w; const up = chestPt(I, K, [0.235 + 0.025 * wv, 0.10, 0.78]); toward(I, K, 'R', J.arms.R, up, w, [0.8, 0.1, -0.4], chestPt(I, K, [0.27, 0.30, 0.16])); if (I.want) delete I.want.R; palm(I, K, 'L', onBook('L'), EL2('L')); if (t > 0 && t < 1) face(I, 'open', 'up', w > 0.6 ? 'open' : 'smile'); I.pins.life.phase = w >= 1 ? 'hand up' : w > 0 ? 'between' : 'reads'; I.pins.life.contact.R = w > 0 ? null : { what: 'book' }; });
  const KIDS = { SKIP, POOL, THROW, CHASE, DESK };

/*LIFE-MORE*/
  C.LIFE = { VERSION, of: 'characterIsoRig13 ' + C.revision, CLIPS, names: () => NAMES.slice(), TURN, WALL, STONE, KIDS, PAIRS,
    fits: (n, build) => { const c = CLIPS[n]; if (!c || !c.ages) return true; const B = C.buildOf(build); return c.ages.indexOf(B.b.age) >= 0; },
    props: (n, k, build, o) => { const S = C.evalClip(n, C.uOf(C.ANIMS[n] ? n : n, k), C.buildOf(build), o), P = C.pinsOf(S); return (P.life && P.life.props) || (P.tavern && P.tavern.props) || []; },
    lib: { clip, pair, add, sub, mul, len, lerp, lerp3, clamp01, sm, seg, bell, hump, G, r4, SIDES, cp, key, loopKey, spin, mat3, A3, base, copy, stooped, bodyW, chestW, pelvisW, headW, shoulder, hip, armLen, sc, elOf, inReach, palm, handOf, toward, surface, bellyC, onBelly, shift, look, pocketW, bend, tread, chestPt, headPt, mouth,
      footPivot, rockFoot, step, lean, turned, face, mix, pin, prop, TAU, DEG, pose: () => L } };
})(typeof globalThis !== 'undefined' ? globalThis : window);
