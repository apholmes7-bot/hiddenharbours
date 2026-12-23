/* RIG 13 ADD-ON: AT THE HELM (globalThis.CharacterIso13.HELM).

   THE FIVE STATES RIG 12 NEVER GOT, under rig 10's own names. drive_helm_go_fast, drive_helm_bowrider and drive_helm_express_cruiser are the
   rig's `drive` pose held to that boat's cushion and wheel; astride_helm_jet_ski is its `astride` pose on that machine's seat, grips and
   footwells; row_oars is one stroke of `oars_row` read at sixteen frames. The numbers are rig 10's contracts, seated-helm.contract.json and
   row-stroke.contract.json, copied here because a rig file cannot read another file: `node tools/check.cjs helms` compares every one of them
   with the contract, so a contract that moves fails the check and does not quietly part from the art.

   THE OUTBOARD DORY. She has no wheel: her operator sits aft on the stern bench, on its starboard end, turned half inboard, with the
   left hand on the tiller. Seat, boards and grip are the hull's and the engine's own: helmMotor and pilotMotor in
   gameplay/doryIsoRig.dory_iso.walk.json, GRIP and YA in doryMotorRig.js. steer is the engine's sign: + is the tiller to port, and she turns
   to starboard. The engine turns 32 degrees each way; an arm on that seat holds the grip from 18 to starboard to 24 to port without standing up. The game must
   hold the drawn tiller inside that while somebody sits there, or the hand comes off it.

   LOAD ORDER: after .life, before .poses. PINS: the drive and saddle clips keep the rig's own (pins.wheel, pins.saddle); the tiller clips write
   pins.life with contact, props (the grip) and steer_deg. */
(function (root) {
  'use strict';
  const C = root.CharacterIso13;
  if (!C || !C.LIFE) throw new Error('characterIsoRig13.helm.js: load characterIsoRig13.life.js first');
  if (C.HELM) return;
  const X = C.LIFE.lib, { clip, lerp, G, SIDES, base, copy, palm, face, pin, prop, DEG, TAU } = X;
  /* hull frame metres (x starboard, y bow, z up from the keel); seatZ, wheelZ and wheelY are figure frame, from floorOrigin */
  const ROWS = {
    drive_helm_go_fast: { hull: 'boat.go_fast', source: 'drive', floorOrigin: [0.42, -2.18, 0.62], seat: [0.42, -2.20, 1.18], wheel: [0.42, -1.78, 1.40], seatZ: 0.56, wheelZ: 0.78, wheelY: 0.40 },
    drive_helm_bowrider: { hull: 'boat.bowrider', source: 'drive', floorOrigin: [0.50, -0.36, 0.34], seat: [0.50, -0.38, 0.70], wheel: [0.50, 0.02, 1.00], seatZ: 0.36, wheelZ: 0.66, wheelY: 0.38 },
    drive_helm_express_cruiser: { hull: 'boat.express_cruiser', source: 'drive', floorOrigin: [0.52, -1.54, 1.17], seat: [0.52, -1.56, 1.68], wheel: [0.52, -1.14, 1.96], seatZ: 0.51, wheelZ: 0.79, wheelY: 0.40 },
    astride_helm_jet_ski: { hull: 'boat.jet_ski', source: 'astride', floorOrigin: [0, -0.13, 0.30], seat: [0, -0.15, 0.76], wheel: [0, 0.262, 0.988], seatZ: 0.46, wheelZ: 0.688, wheelY: 0.392,
      saddle: { seat: [0, -0.02, 0.46], gripL: [-0.27, 0.392, 0.688], gripR: [0.27, 0.392, 0.688], pegL: [-0.34, 0.23, 0], pegR: [0.34, 0.23, 0] } } };
  const ROW = { state: 'row_oars', source: 'oars_row', strokesInSource: 2, frames: 16, ms: 55 };
  const put = (n, row, frames, ms, mount) => { if (C.ANIMS[n]) throw new Error('rig 13 already has the clip ' + n); C.CALIBRATED[n] = row; C.ANIMS[n] = { frames, ms }; C.ANIM_MOUNT[n] = mount; };
  for (const n in ROWS) { const r = ROWS[n], src = C.ANIMS[r.source]; put(n, { anim: r.source, carry: null, opts: r.source === 'drive' ? { seatZ: r.seatZ, wheelZ: r.wheelZ, wheelY: r.wheelY } : { saddle: r.saddle } }, src.frames, src.ms, C.ANIM_MOUNT[r.source]); }
  put(ROW.state, { anim: 'walk', carry: 'oars', opts: null, uScale: 1 / ROW.strokesInSource }, ROW.frames, ROW.ms, C.ANIM_MOUNT.walk);

  /* ================= the outboard dory ================= */
  /* he sits on the starboard end of the stern bench, turned half inboard, his feet on the boards by the centreline: the tiller then lies in front
     of his left side and not behind his shoulder. sweep: port and starboard limits of the tiller, degrees. To starboard it comes in against his ribs. */
  const DORY = { hull: 'boat.dory (motor)', bench: [0, -1.665, 0.3584], boards: 0.091, motor: { pivotY: -2.38, grip: [0, 0.60, 0.808], maxSteer: 32 }, sit: [0.30, -1.665, 0.3584], sweep: [-18, 24], frames: 8 };
  DORY.floorOrigin = [DORY.sit[0], DORY.sit[1] + 0.02, DORY.boards]; DORY.seatZ = +(DORY.sit[2] - DORY.boards).toFixed(4);
  /* the grip in the figure frame at a steer angle: the engine's own rotation about its swivel */
  const gripAt = (deg) => { const a = deg * DEG, g = DORY.motor.grip; return [-g[1] * Math.sin(a) - DORY.floorOrigin[0], DORY.motor.pivotY + g[1] * Math.cos(a) - DORY.floorOrigin[1], g[2] - DORY.floorOrigin[2]]; };
  const SEAT = { turn: -50, chest: 14, lean: 7, knee: 0.17, foot: 0.262, apart: 0.105 };
  function seated(t, I, K, steer, o) { o = o || {}; const D = K.D, g = gripAt(steer), hum = 0.0022 * Math.sin(2 * TAU * t), br = Math.sin(TAU * t), out = Math.max(0, steer / DORY.sweep[1]), home = Math.max(0, steer / DORY.sweep[0]), back = o.back || 0;
    copy(I, base(K, 'drive', 0)); I.pins = {}; g[2] += hum;
    I.pelvis.p = [0, -0.02, DORY.seatZ + 0.10]; I.pelvis.yaw = SEAT.turn; I.pelvis.pitch = -4; I.pelvis.roll = 0;
    const twist = SEAT.chest - 10 * out + 16 * home - 30 * back; I.spine.yaw = twist * 0.45; I.chest.yaw = twist * 0.55; I.spine.pitch = SEAT.lean + 5 * out + 7 * home; I.chest.pitch = 4 + 0.8 * br + 4 * home; I.spine.roll = 0; I.chest.roll = 0;
    const body = I.pelvis.yaw + twist, look = lerp(o.look || 0, -140, back), turn = Math.max(-66, Math.min(66, look - body)); I.neck.yaw = turn * 0.42; I.head.yaw = turn * 0.58; I.neck.pitch = -5; I.head.pitch = -2; I.neck.roll = 0; I.head.roll = 0;
    for (const s of SIDES) { const f = X.spin([G(s) * SEAT.apart * K.k.x, SEAT.foot * K.k.l + (s === 'R' ? 0 : -0.03), 0], SEAT.turn); I.legs[s] = { p: [f[0], f[1], D.ankle], yaw: SEAT.turn + G(s) * 9, pitch: 0, splay: 0.22 }; }
    I.plant = { L: true, R: true };
    palm(I, K, 'L', g, [-0.55, -0.35, -0.9]); const kn = X.spin([0.13 * K.k.x, 0.25 * K.k.l, 0], SEAT.turn); palm(I, K, 'R', [kn[0], kn[1], DORY.seatZ + SEAT.knee * K.k.l + 0.004 * br], [0.9, -0.2, -0.4]);
    face(I, 'open', 'flat', 'flat');
    pin(I, { phase: back ? 'looking back' : steer ? 'steering' : 'looking ahead', contact: { L: { what: 'tiller', at: X.r4(g) }, R: { what: 'own knee' } }, steer_deg: +steer.toFixed(2), seat: { seatZ: DORY.seatZ, floorOrigin: DORY.floorOrigin.slice() } }); prop(I, 'tiller grip', 'L', g, null, true); }
  clip('tiller_helm_dory', { frames: 6, ms: 170, group: 'helm', set: 'job', bodies: 'whoever runs an outboard', mount: 'wheel' }, (t, u, I, K) => seated(t, I, K, 0));
  clip('tiller_helm_dory_back', { frames: 6, ms: 170, group: 'helm', set: 'job', bodies: 'whoever runs an outboard', mount: 'wheel' }, (t, u, I, K) => seated(t, I, K, 0, { back: 1 }));
  clip('tiller_swing_dory', { frames: DORY.frames, ms: 90, oneShot: true, group: 'helm', set: 'job', bodies: 'whoever runs an outboard', mount: 'wheel', held: 'by the engine\'s angle: frame k is steer -18 + 6k degrees', ends: ['the engine at -18 degrees', 'the engine at +24 degrees'] },
    (t, u, I, K) => { const st = lerp(DORY.sweep[0], DORY.sweep[1], t); seated(0, I, K, st, { look: st * 0.7 }); });
  C.HELM = { VERSION: '1.0.0', ROWS, ROW, DORY, gripAt, names: () => Object.keys(ROWS).concat([ROW.state, 'tiller_helm_dory', 'tiller_helm_dory_back', 'tiller_swing_dory']) };
})(typeof globalThis !== 'undefined' ? globalThis : window);
