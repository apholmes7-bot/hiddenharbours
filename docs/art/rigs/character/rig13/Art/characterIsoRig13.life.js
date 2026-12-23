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

/*LIFE-MORE*/
  C.LIFE = { VERSION, of: 'characterIsoRig13 ' + C.revision, CLIPS, names: () => NAMES.slice(), TURN,
    fits: (n, build) => { const c = CLIPS[n]; if (!c || !c.ages) return true; const B = C.buildOf(build); return c.ages.indexOf(B.b.age) >= 0; },
    props: (n, k, build, o) => { const S = C.evalClip(n, C.uOf(C.ANIMS[n] ? n : n, k), C.buildOf(build), o), P = C.pinsOf(S); return (P.life && P.life.props) || (P.tavern && P.tavern.props) || []; },
    lib: { clip, add, sub, mul, len, lerp, lerp3, clamp01, sm, seg, bell, hump, G, r4, SIDES, cp, key, loopKey, spin, mat3, A3, base, copy, stooped, bodyW, chestW, pelvisW, headW, shoulder, hip, armLen, sc, elOf, inReach, palm, handOf, toward, chestPt, headPt, mouth,
      footPivot, rockFoot, step, lean, turned, face, mix, pin, prop, TAU, DEG, pose: () => L } };
})(typeof globalThis !== 'undefined' ? globalThis : window);
