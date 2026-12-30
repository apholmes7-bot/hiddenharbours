#!/usr/bin/env node
// THE SAILING SIDECAR of each sail hull in this kit, in the sail kit's form (schema hidden-harbours/boat-sailing@1,
// the sections gameplay/sail/<stem>.sailing.json carries and SailingSidecarReader reads). Plain Node 16 or later, no
// packages, no network.
//
//   node docs/art/rigs/new-hulls-sail-paddle-kit/checks/sailing-sidecar.mjs            # derive, compare with the file; writes nothing
//   node docs/art/rigs/new-hulls-sail-paddle-kit/checks/sailing-sidecar.mjs --write    # write gameplay/<stem>.sailing.json
//
// WHY THIS IS NOT THE SAIL KIT'S OWN WRITER. sail-rig-kit/_sailKit.js writes this file for the two sloops: its HULLS
// table is those two, and its sailing() reads a headsail, a forestay, a wheel, winches and a companionway door on
// every line. A una-rig dinghy has none of them, and the kit may not be edited from here. So this writer:
//   - LOADS _sailKit.js where it lies, untouched, and uses its hullForm(), its autoTrim() and its G_SHAPE as they are:
//     the hull form, the trim law and the polar's shape are the fleet's, not a copy;
//   - copies the polar's light-air cap R (private to the kit) value for value, and the kit's formulae for the
//     apparent wind, v(twa, tws) and best VMG;
//   - writes the same sections under the same names, with the headsail rows left out and SAIL_PLAN.headsail 'none'.
// The file is stamped with the rig's LF sha256 after exportSymbol, as the kit stamps its own.
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import { ROOT, BOATS, lfText, lfSha, rigPath, loadRig } from './hull-walk.mjs';

const KIT = 'docs/art/rigs/sail-rig-kit/_sailKit.js';
const SAIL_HULLS = [
  { hull: 'sailing_dinghy', awsRef: 10,
    presets: { in_irons: { awa: 8, aws: 10 }, close_hauled: { awa: 38, aws: 12 }, close_reach: { awa: 60, aws: 12 }, beam_reach: { awa: 90, aws: 10 }, broad_reach: { awa: 130, aws: 10 }, run: { awa: 172, aws: 8 } } },
];
const BANDS = [['in_irons', 0, 25, 'head to wind: the sail flogs, the boom wanders about the centreline, she carries no way'], ['close_hauled', 25, 50, 'sheet hard in, board right down, the crew sitting out'],
  ['close_reach', 50, 80, 'sheet eased a little, the fastest dry point'], ['beam_reach', 80, 100, 'wind abeam, boom about half out, board half up'], ['broad_reach', 100, 150, 'boom well out, board nearly up'],
  ['run', 150, 180, 'boom squared right off, board up: she rolls, and an unplanned gybe brings the boom across the cockpit']];
const R_CAP = [[35, 0.70], [45, 0.80], [60, 0.90], [90, 0.95], [120, 0.85], [150, 0.70], [180, 0.60]];   // _sailKit.js R_CAP, value for value
const DEG = Math.PI / 180, FACINGS = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
const r1 = (v) => Math.round(v * 10) / 10, r2 = (v) => Math.round(v * 100) / 100, r3 = (v) => Math.round(v * 1000) / 1000;
const clamp01 = (v) => Math.max(0, Math.min(1, v)), wrap180 = (a) => ((a + 180) % 360 + 360) % 360 - 180;
const interp = (tab, x) => { if (x <= tab[0][0]) return tab[0][1]; for (let i = 1; i < tab.length; i++) { const a = tab[i - 1], b = tab[i]; if (x <= b[0]) return a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]); } return tab[tab.length - 1][1]; };

function loadKit() { const ctx = { console, performance: { now: () => 0 } }; ctx.globalThis = ctx; vm.createContext(ctx); vm.runInContext(lfText(path.join(ROOT, KIT)), ctx, { filename: '_sailKit.js' }); return ctx.SAIL_KIT; }

function derive(S, boat, KITX) {
  const { G, H: R } = loadRig(boat), g = R.geometry(), SAIL = R.SAIL, walk = R.walk();
  const sp = (o) => R.sailPose(Object.assign({ hoist: 1, crew: 1 }, o));   // the sidecar is her sailing: crew aboard
  const hf = KITX.hullForm(R);
  hf.provenance = 'SAIL_KIT.hullForm() (sail-rig-kit/_sailKit.js, loaded as it lies) on this rig’s loft: trapezoidal integration below z = DWL over 120 stations x 24 waterlines, sea water 1025 kg/m3. CANOE BODY ONLY: the centreboard and the rudder blade are not integrated. ' +
    'DWL is where the loft carries her design weight (the walk’s qa.flotation).';
  const mainA = SAIL.main.area_m2, SA = r2(mainA), SAD = r2(SA / Math.pow(hf.volume_m3, 2 / 3));
  const HEEL_MAX = R.HEEL.max, HEEL_K = R.HEEL.k;
  const autoTrim = (awa) => ({ main: KITX.autoTrim(awa).main });
  const trimmed = (awa, aws) => sp(Object.assign({ awa, aws, frame: 0 }, autoTrim(Math.abs(awa))));
  const report = (p) => ({ mode: p.mode, boom_deg: r1(p.boom), aoa_main_deg: r1(p.aoaMain), fill_main: r2(p.fillMain), luff_main: r2(p.luffMain), stall_main: p.stall ? 1 : 0, heel_deg: r1(p.heelDeg), sails_to: p.side < 0 ? 'port' : 'starboard' });

  const POINTS_OF_SAIL = BANDS.map(([id, a0, a1, note]) => { const pr = S.presets[id], opts = id === 'in_irons' ? { awa: pr.awa, aws: pr.aws, main: 1 } : Object.assign({ awa: pr.awa, aws: pr.aws }, autoTrim(pr.awa));
    return { id, awa_abs_deg: [a0, a1], builder_preset: Object.assign({ hoist: 1 }, opts), rig_reports: report(sp(Object.assign({ frame: 0 }, opts))), note }; });
  POINTS_OF_SAIL.push({ id: 'becalmed', awa_abs_deg: 'any', builder_preset: { aws: 0, hoist: 1 }, rig_reports: report(sp({ awa: 60, aws: 0, frame: 0 })), note: 'aws under 0.5 kn: the sail hangs, no fill, no heel' });

  const TRIM_TABLE = { aws_kn: S.awsRef, trim: 'AUTO_TRIM', frame: 0, rows: [] };
  for (let a = 0; a <= 180; a += 5) TRIM_TABLE.rows.push(Object.assign({ awa: a, main: autoTrim(a).main }, report(trimmed(a, S.awsRef))));

  const HEEL = { law: SAIL.pose_law.heel_deg, max_deg: HEEL_MAX, empty_max_deg: R.HEEL.empty, k: HEEL_K, saturates_at_aws_kn: r1(Math.sqrt(HEEL_MAX / HEEL_K)), side: 'to leeward: the sail’s side (sailPose().side: -1 = port)',
    axis: 'roll about the boat origin (keel bottom amidships); the waterline on the sprite tilts, the shader’s cut stays level',
    override: 'opts.heelDeg (signed, + to starboard, held to ' + R.HEEL.hold + ') puts a heel on her whatever the wind; opts.heel:false holds her upright',
    crew: 'a dinghy is held up by her crew’s weight on the windward side deck, which the rig does not draw: the law is what she shows with the crew sitting out (opts.crew > 0; every number in this file is with crew aboard). With nobody aboard (opts.crew 0, the rig’s default) she never leans past empty_max_deg, by the law or by heelDeg. A capsize is the game’s to rule and is not a pose here.',
    samples: [4, 8, 12, 16, 20, 25].map((aws) => ({ aws, close_hauled: r1(trimmed(40, aws).heelDeg), beam_reach: r1(trimmed(90, aws).heelDeg), run: r1(trimmed(170, aws).heelDeg) })) };

  const STATES = [
    { id: 'sailing', label: 'sail set', opts: { hoist: 1 }, note: 'the sail up. The working state: every POINTS_OF_SAIL preset is this state plus wind and trim.' },
    { id: 'stored', label: 'sail lowered', opts: { hoist: 0 }, note: 'THE DEFAULT AND THE STORED STATE: the sail lowered and rolled on the boom with three ties, the boom on the centreline, the tiller extension folded.' },
    { id: 'half_hoist', opts: { hoist: 0.5 }, note: 'the sail half way up, the rest on the boom: a frame of the hoist, not a reef. She has no reef points.' },
    { id: 'board_down', opts: { board: 1 }, orthogonal: true, note: 'the centreboard down: its head sits flush in the trunk (default 0: up, the head standing out). Independent of the sail.' },
    { id: 'rudder_up', opts: { rudderUp: 1 }, orthogonal: true, note: 'the rudder blade kicked up astern, for the beach and the slipway (default 0: down). Independent of the sail.' },
  ];
  const ids = (action) => walk.interact.filter((i) => i.action === action).map((i) => i.id);
  const tr = (id, param, from, to, action, note) => ({ id, param, from, to, drives: action ? { action, interact_ids: ids(action) } : null, grind_handle: null, note });
  const TRANSITIONS = [
    tr('hoist_main', 'hoist', 0, 1, 'hoist_main', 'luff = P*hoist up the mast; run 1 -> 0 to lower. Continuous: sample as many frames as the cue wants.'),
    tr('lower_board', 'board', 0, 1, 'toggle_centreboard', '0 up, 1 down. Continuous.'),
    tr('drop_rudder', 'rudderUp', 1, 0, 'toggle_rudder', '1 kicked up, 0 down. Continuous.'),
  ];
  const sweep = (a0, a1, n, aws) => { const out = []; for (let i = 0; i <= n; i++) { const awa = a0 + (a1 - a0) * i / n, p = trimmed(awa, aws); out.push({ awa: r1(wrap180(awa)), boom_signed_deg: r1(p.boomSigned), mode: p.mode }); } return out; };
  const MANOEUVRES = { sign: 'signed angles: negative = boom to PORT (wind over the starboard bow), positive = to starboard',
    tack: { from_awa: 40, to_awa: -40, aws_kn: S.awsRef, boom_sweep_deg: r1(2 * trimmed(40, S.awsRef).boom), through: 'in irons (|awa| < 25): the sail flogs, the boom wanders 6 degrees either side of the centreline by frame, heel drops to 15%', path: sweep(40, -40, 8, S.awsRef) },
    gybe: { from_awa: 160, to_awa: 200, aws_kn: S.awsRef, boom_sweep_deg: r1(2 * trimmed(160, S.awsRef).boom), through: 'dead downwind: the boom flies across the cockpit from one side to the other as awa crosses 180', path: sweep(160, 200, 8, S.awsRef),
      note: 'the rig snaps the boom across at awa 180. The game owns the swing between: lerp boom_signed_deg and pass it as opts.boom.' },
    crew: 'the helm and the crew change sides on every tack and gybe (anchors.seats: helm_port / helm_stbd, crew_port / crew_stbd); the tiller extension is drawn to the windward side. Both wait on sit.' };
  const ctl = (action, param, range, effect, extra) => Object.assign({ action, interact_ids: ids(action), param, range, effect, grind_handle: null }, extra || {});
  const CONTROLS = [
    ctl('enter_helm', 'rudder', [-1, 1], 'the rudder turns ' + g.parts.find((p) => p.id === 'rudder').maxDeg + ' degrees a side; the tiller and its extension follow (geometry().parts rudder.tiller.poses)', { sense: '-1 .. +1, the blade’s trailing edge to port .. starboard' }),
    ctl('trim_main', 'main', [0, 1], 'boom limit = 4 + 82*(1-main) deg; the boom sits at min(limit, |awa|-6) to leeward. 1 = hardened (4 deg), 0 = eased (86 deg)'),
    ctl('hoist_main', 'hoist', [0, 1], 'luff = P*hoist; under 0.02 the sail is stowed on the boom and reads no wind'),
    ctl('toggle_centreboard', 'board', [0, 1], '0 up, 1 down'),
    ctl('toggle_rudder', 'rudderUp', [0, 1], '1 kicked up, 0 down'),
  ];
  const WIND = {
    awa: 'degrees, wrapped to -180..180 by the rig; + = wind over the STARBOARD bow (the sail sets to port)', aws: 'knots',
    from_true: { heading_deg: 'dir * 45 (N = 0, clockwise) plus any yaw the game runs between facings', twa_deg: 'wrap180(wind_from_deg - heading_deg)',
      aws_kn: 'sqrt(tws^2 + v^2 + 2*tws*v*cos(twa))', awa_deg: 'sign(twa) * atan2(tws*sin|twa|, tws*cos|twa| + v)', v: 'boat speed through the water, knots (POLAR_REFERENCE or the game’s own)' },
    thresholds: { becalmed_below_aws_kn: 0.5, in_irons_below_awa_deg: 25, fill_saturates_at_aws_kn: 6, luff_below_aoa_deg: 8, stall_above_aoa_deg: 40, blanketed_above_awa_deg: 150, heel_saturates_at_aws_kn: r1(Math.sqrt(HEEL_MAX / HEEL_K)), heel_max_deg: HEEL_MAX },
    note: 'the rig only ever sees awa/aws/the sheet. Everything before that (true wind, boat speed, leeway, current) is gameplay’s; this block is the glue so the sprite agrees with the physics. The thresholds are the sloops’ own but for the two heel numbers.'
  };
  const G_SHAPE = KITX.G_SHAPE, gShape = (twa) => twa < 35 ? 0 : interp(G_SHAPE, twa), rCap = (twa) => interp(R_CAP, twa);
  const apparent = (twa, tws, v) => { const t = Math.abs(twa) * DEG, ax = tws * Math.cos(t) + v, ay = tws * Math.sin(t); return { awa: r1(Math.sign(twa || 1) * Math.atan2(ay, ax) / DEG), aws: r1(Math.hypot(ax, ay)) }; };
  const twsH = r2(80 / SAD), vh = hf.hull_speed_kn, TWS = [4, 6, 8, 10, 12, 14, 16, 18, 20, 25], TWA = G_SHAPE.map((x) => x[0]);
  const speed = (twa, tws) => r2(Math.min(vh * (1 - Math.exp(-tws / twsH)) * gShape(twa), rCap(twa) * tws));
  const rows = [], vmg = [];
  for (const tws of TWS) { let up = null, dn = null;
    for (const twa of TWA) { const v = speed(twa, tws), ap = apparent(twa, tws, v), p = trimmed(ap.awa, ap.aws);
      rows.push({ twa, tws, v_kn: v, awa: ap.awa, aws: ap.aws, heel_deg: r1(p.heelDeg), mode: p.mode });
      const c = v * Math.cos(twa * DEG); if (twa < 90 && (!up || c > up.vmg_kn)) up = { twa, v_kn: v, vmg_kn: r2(c), awa: ap.awa }; if (twa > 90 && (!dn || -c > dn.vmg_kn)) dn = { twa, v_kn: v, vmg_kn: r2(-c), awa: ap.awa }; }
    vmg.push({ tws, upwind: up, downwind: dn }); }
  const POLAR_REFERENCE = {
    status: 'REFERENCE, art-side. Gameplay owns the polar and the drive. This one exists so a first physics pass and the sprite agree; replace the model, keep the glue. It is the sloops’ model (sail-rig-kit/_sailKit.js) run on this hull’s numbers.',
    model: { v_kn: 'min( v_hull * (1 - exp(-tws / tws_h)) * G(twa),  R(twa) * tws )', v_hull_kn: vh, v_hull_rule: '1.34 * sqrt(LWL_ft): the displacement-hull limit; G lets a reach run 3% over it', tws_h_kn: twsH, tws_h_rule: '80 / (SA/D): the true wind that brings her to 63% of hull speed',
      G: G_SHAPE, G_rule: 'linear between the points; 0 below twa 35 (no-go)', R: R_CAP, R_rule: 'boat speed never exceeds this fraction of the TRUE wind: the light-air governor; linear between the points' },
    inputs: { LWL_m: hf.LWL_m, displacement_kg: hf.displacement_kg, upwind_sail_area_m2: SA, SA_D: SAD, DL_ratio: hf.DL_ratio },
    grid: { tws_kn: TWS, twa_deg: TWA }, best_vmg: vmg, rows,
    no_go: 'G = 0 below twa 35. The rig reads IN IRONS below awa 25, and awa is tighter than twa when she is moving: a boat sailed at the polar’s edge shows a flogging sail. Pinch to the sprite’s 25 deg apparent, not the polar’s 35 true.',
    surfing_planing: 'NOT MODELLED, and for this hull it matters: a light dinghy with a flat run planes on a reach in a breeze and passes 1.03 * v_hull easily. The shape caps there. Planing is gameplay’s to add.'
  };
  const ANIMATION = { frames: 8, loop: 'phase = 2*pi*frame/8: the cloth’s flutter at the luff and the in-irons boom wander; rock:true adds rock(frame) (roll/pitch/heave)',
    rock: { frames: R.ROCK.frames, roll_deg: R.ROCK.rollA, pitch_deg: R.ROCK.pitchA, heave_px: R.ROCK.heaveA, period_s: R.ROCK.period, suggested_ms_per_frame: Math.round(R.ROCK.period * 1000 / 8) },
    grind: null, door_cue: null, heel: 'a render param: heel is not animated by the rig, it follows aws/awa/fill each frame' };
  // the painted box, measured off the alpha channel, by state
  const W = R.W, Hh = R.H, envStates = { close_hauled_max_heel: Object.assign({ awa: 38, aws: 20, hoist: 1, frame: 0 }, autoTrim(38)), beam_reach: Object.assign({ awa: 90, aws: S.awsRef, hoist: 1, frame: 0 }, autoTrim(90)),
    run_boom_out: Object.assign({ awa: 172, aws: S.awsRef, hoist: 1, frame: 0 }, autoTrim(172)), stored: { hoist: 0, frame: 0 }, heel_held: { awa: -90, aws: 20, hoist: 1, frame: 0, main: 0.3, heelDeg: R.HEEL.hold } };
  const ENV = { elev_deg: R.defaultElev, cell: { w: W, h: Hh, pivot: [R.pivot.x, R.pivot.y] }, _units: 'cell px, [x0,y0,x1,y1] inclusive, measured off the alpha channel of render(dir, opts) at elev ' + R.defaultElev + ', frame 0, heel from the pose law unless opts hold it', states: {} };
  let U = [W, Hh, -1, -1], inside = true;
  for (const k of Object.keys(envStates)) { const by = {}, px = []; let u = [W, Hh, -1, -1];
    FACINGS.forEach((f, d) => { const a = R.render(d, envStates[k]); let x0 = W, y0 = Hh, x1 = -1, y1 = -1, n = 0;
      for (let y = 0; y < Hh; y++) for (let x = 0; x < W; x++) if (a[(y * W + x) * 4 + 3]) { n++; if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
      by[f] = [x0, y0, x1, y1]; px.push(n); u = [Math.min(u[0], x0), Math.min(u[1], y0), Math.max(u[2], x1), Math.max(u[3], y1)]; if (x0 <= 0 || y0 <= 0 || x1 >= W - 1 || y1 >= Hh - 1) inside = false; });
    ENV.states[k] = { opts: envStates[k], by_facing: by, union: u, union_size: [u[2] - u[0] + 1, u[3] - u[1] + 1], painted_px: px }; U = [Math.min(U[0], u[0]), Math.min(U[1], u[1]), Math.max(U[2], u[2]), Math.max(U[3], u[3])]; }
  ENV.union = U; ENV.union_size = [U[2] - U[0] + 1, U[3] - U[1] + 1]; ENV.inside_cell = inside;

  const out = {
    schema: 'hidden-harbours/boat-sailing@1', rig: boat.rig, exportSymbol: boat.sym, derivedFromRigSha256: lfSha(rigPath(boat)),
    hull: boat.hull,
    pairs_with: { walk: boat.rig.replace(/\.js$/, '') + '.' + boat.hull + '.walk.json', same_rig_hash: true, uses: ['interact', 'anchors', 'DWL'],
      note: 'this hull is on the hull layout: her deck, anchors and interactions are in the walk file, not in a gameplay sidecar of the sloops’ kind. geometry().SAIL carries the sail plan.' },
    units: 'metres · degrees · knots · kg',
    frame: { origin: 'amidships / keel bottom / centreline', axes: '+x starboard, +y bow, +z up', scale_px_per_m: R.PX, LOA_m: R.loa, polygon_winding: 'CCW viewed from +Z (above)' },
    authoring: 'Generated by checks/sailing-sidecar.mjs off the live rig: sailPose() sampled for every pose number, the loft integrated by SAIL_KIT.hullForm() for the hull form, the bake measured for the envelope, the interactions read from the rig’s walk(). ' +
      'Regenerate with node docs/art/rigs/new-hulls-sail-paddle-kit/checks/sailing-sidecar.mjs --write. Do not edit by hand.',
    HULL_FORM: hf,
    SAIL_PLAN: { rig: SAIL.rig, I_m: null, J_m: null, P_m: SAIL.main.P_m, E_m: SAIL.main.E_m, main_area_m2: mainA, headsail_area_m2: 0, headsail: 'none', headsail_overlap: null, upwind_area_m2: SA, SA_D: SAD,
      masthead_z: SAIL.mast.head_z, boom_length_m: SAIL.boom.length_m, boom_underside_over_cockpit_sole_m: SAIL.boom.clearance_over_cockpit_sole_m,
      provenance: 'the area is the drawn sail’s own (geometry().SAIL.main). I and J are null: a una rig has no foretriangle, and her mast is unstayed.' },
    AUTO_TRIM: { law: 'main sheet limit = clamp(|awa|-18, 0, 86) deg -> main = clamp01(1-(limit-4)/82)', meaning: '18 deg of attack on the sail: full fill (fill saturates at aoa 18), no luff, no stall, on every point of sail outside the in-irons band. SAIL_KIT.autoTrim()’s main, as the sloops use it.',
      note: 'an NPC boat can sail on this alone; a player’s sheet replaces it.' },
    POINTS_OF_SAIL, TRIM_TABLE, HEEL, STATES, TRANSITIONS, MANOEUVRES, CONTROLS, WIND, POLAR_REFERENCE, ANIMATION, SPRITE_ENVELOPE: ENV,
    _excluded: { polar_ownership: 'the polar is gameplay’s. POLAR_REFERENCE is a reference model, not a claim about the boat.', reefing: 'no reef points modelled. hoist < 1 shortens the luff and rolls the rest on the boom: a frame of the hoist, not a reef.',
      crew_weight: 'the crew’s weight, hiking and a capsize are not posed. Heel is the law’s, or opts.heelDeg.', planing: 'not modelled (POLAR_REFERENCE.surfing_planing).',
      headsail: 'none: a una rig. Every headsail row of the sloops’ file is left out, not zeroed, but SAIL_PLAN.headsail_area_m2, which is 0.',
      underbody: 'the centreboard and rudder blade under the water are drawn only with opts.underbody; afloat the water hides them.' },
    _confirm: { polar_numbers: 'REFERENCE model: replace with the game’s; keep WIND.from_true and the pose loop.', no_go_coupling: 'the polar’s 35 deg true against the rig’s 25 deg apparent in-irons band: rule which the player feels.',
      heel_law: 'heel = min(' + HEEL_MAX + ', ' + HEEL_K + '*aws^2*...) is drawn for the look of a dinghy sailed flat-ish by a sitting-out crew. Rule whether the game heels her further, and whether she can capsize.',
      reader: 'SailingSidecarReader was not run on this file (no editor here). The fields it reads are present under the sloops’ names; SAIL_PLAN.I_m / J_m are null and there is no gameplay sidecar beside it, which the bake may assume.' },
  };
  return out;
}

const write = process.argv.includes('--write');
const KITX = loadKit(); let stale = 0;
for (const S of SAIL_HULLS) { const boat = BOATS.find((b) => b.hull === S.hull); if (!boat || !fs.existsSync(rigPath(boat))) { console.log('no rig for ' + S.hull + ': skipped'); continue; }
  const file = path.join(ROOT, 'docs/art/rigs/new-hulls-sail-paddle-kit/gameplay', boat.rig.replace(/\.js$/, '') + '.sailing.json'), rel = path.relative(ROOT, file).replace(/\\/g, '/');
  const text = JSON.stringify(derive(S, boat, KITX), null, 2) + '\n', have = fs.existsSync(file) ? lfText(file) : null;
  if (write && have !== text) { fs.writeFileSync(file, text); console.log('WROTE   ' + rel + '  (' + Buffer.byteLength(text) + ' B)'); }
  else if (have === text) console.log('same    ' + rel + '  (' + Buffer.byteLength(text) + ' B)');
  else { console.log((have == null ? 'MISSING ' : 'DIFFERS ') + rel); stale++; } }
if (stale) { console.log(stale + ' sailing sidecar(s) differ from their rig: run with --write'); process.exitCode = 1; }
