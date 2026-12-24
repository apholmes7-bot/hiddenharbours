/* GREAT BLUE HERON iso rig (Ardea herodias), second drawing. Same turntable as the herring gull (45deg steps CW, elev 40,
   32 px = 1 m), flat stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 1.17 m bill to tail, 1.83 m span, about 1.1 m tall.
   What names it at 1x: a tall grey bird on long legs, a pale S neck, a black stripe over the eye, a yellow dagger, and in the air a
   blue-grey wing with dark flight feathers, the neck folded and the legs trailing. The old state names keep their order.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.HeronIso. */
(function (root) {
  // ==== the shared moves: flight beat, landing, walk, water. Copied into every rig by birds/tools/assemble.cjs. ====
  const PI2 = Math.PI*2, mk=(...a)=>Object.assign({},...a);
  // one wing beat in 8 frames: three down, five up with the wrist folded. amp scales the beat, bob the body's answer (metres).
  const BEAT = [ // dh    eh    ph    sw    es    hs    ck
    [ 0.78, 0.62, 0.66, 0.05, 0.00, 0.12, 1.00],
    [ 0.36, 0.40, 0.62, 0.00,-0.04, 0.05, 1.00],
    [-0.16,-0.10, 0.10,-0.04,-0.08, 0.02, 1.00],
    [-0.52,-0.56,-0.52, 0.00,-0.05, 0.12, 1.00],
    [-0.42,-0.24,-0.86, 0.10,-0.22, 0.55, 0.96],
    [-0.04, 0.22,-0.78, 0.22,-0.38, 1.00, 0.92],
    [ 0.38, 0.52,-0.20, 0.20,-0.34, 0.95, 0.92],
    [ 0.68, 0.70, 0.34, 0.12,-0.16, 0.50, 0.96] ];
  const BOB = [-0.6,0.0,0.8,1.0,0.55,0.05,-0.5,-0.9];
  function beat(i, amp, bob, o){ const b=BEAT[((i%8)+8)%8], j=Math.floor(i), k=o||{}, up=k.fold==null?1:k.fold;
    return { f:0, dh:b[0]*amp+(k.rise||0), eh:b[1]*amp+(k.rise||0)*0.6, ph:b[2]*amp, sw:b[3]*up+(k.sweep||0), es:b[4]*up, hs:b[5]*up+(k.hand||0), ck:b[6], z:(k.z||0)+BOB[((i%8)+8)%8]*bob }; }
  // clips start at the foot of the beat (row 4), so that a take-off, which ends on its downstroke, runs straight on into flight
  const flyBeat=(i,amp,bob,o)=>beat(i+4,amp,bob,o);
  // a walk: the planted foot goes back exactly as fast as the bird goes forward (v), the lifted one swings past; the head
  // waits in the world while the body passes under it, then thrusts, twice a cycle.
  function walk(base, i, n, v, ms, o){ const cyc=n*ms/1000, D=0.625, half=v*cyc*D/2, p=(q)=>{ const t=((i/n+q)%1+1)%1; if (t<D) return [o.y0+half-v*cyc*t, 0]; const u=(t-D)/(1-D), e=u*u*(3-2*u); return [o.y0-half+2*half*e, Math.sin(Math.PI*u)*o.lift]; };
    const ph=((i/n*2)%1+1)%1, step=v*cyc/2, hold=0.62, hd = ph<hold ? step*(hold/2-ph) : step*(-hold/2+hold*(ph-hold)/(1-hold));
    return mk(base,{ lm:1, fl:p(0), fr:p(0.5), hdy:base.hdy+hd*o.head, z:base.z-0.006*Math.cos(i/n*PI2*2), roll:o.roll*Math.sin(i/n*PI2) }); }

  const BODY = { label:'GREAT BLUE HERON', length_m:1.17, wingspan_m:1.83, mass_kg:2.4, stands_m:1.1, standZ:0.52, wade:0.12 };
  const MATS = {
    grey:  { ramp:['#33414d','#4a5c6b','#647a8b','#7b92a3','#93a9b8'] },   // back and wing coverts
    slate: { ramp:['#12181d','#1a2229','#232d36','#2c3741','#374550'] },   // flight feathers, belly side, tail end
    pale:  { ramp:['#4c5e6c','#6b8191','#879dad','#9db1bf','#b1c2cd'] },   // the wing's upper coverts
    dull:  { ramp:['#1f2a32','#2d3a44','#3d4c58','#4c5d6a','#5b6d7a'] },   // flight feathers from below
    neck:  { ramp:['#6b5f59','#8c7e77','#ada099','#c4b9b2','#d8cfc8'] },   // greyish buff
    white: { ramp:['#8f9696','#b3b9b8','#d3d8d6','#e6eae8','#f4f6f5'] },
    stripe:{ ramp:['#07090b','#0d1114','#15191d','#1e242a','#2a3138'] },   // the stripe over the eye and its plume
    bill:  { ramp:['#7d5c14','#ad8220','#d9a93a','#e8bf58','#f3d583'] },
    leg:   { ramp:['#29261f','#3d392f','#545041','#6b6654','#837d69'] },
    eye:   { ramp:['#8c7a12','#c9b021','#f0d23c','#f7e27a','#fcf0b0'] },
    fish:  { ramp:['#46606f','#6d8796','#9db4c0','#d3e0e6','#eef3f5'] },
  };
  const WET={ waterZ:BODY.wade }, DEPTH=BODY.wade;
  // necks: na/ne are absolute, so the S is the same whatever the trunk does
  const N = { s:{ hdy:0.165, hdz:0.330, na:0.25, ne:0.55, hp:0.02 }, tall:{ hdy:0.120, hdz:0.430, na:0.90, ne:1.15, hp:0.06 }, tuck:{ hdy:0.135, hdz:0.070, na:-0.70, ne:1.00, nk:1.45, hp:0.0 }, stalk:{ hdy:0.270, hdz:0.255, na:0.20, ne:0.45, hp:-0.10 },
    coil:{ hdy:0.190, hdz:0.160, na:0.95, ne:-0.45, hp:-0.42 }, hunch:{ hdy:0.115, hdz:0.115, na:0.10, ne:-0.30, hp:-0.10 }, low:{ hdy:0.230, hdz:0.150, na:0.30, ne:0.10, hp:0.0 } };
  const LEGS={ lm:1, fl:[0.045,0], fr:[-0.015,0] }, STAND=mk({ f:1, pitch:0.42, z:0.520, tl:0.1, ta:-0.10 },LEGS);
  const st=(...o)=>mk(STAND,N.s,WET,...o), dryst=(...o)=>mk(STAND,N.s,...o), hunt=(...o)=>mk(STAND,N.coil,WET,{ pitch:0.20, z:0.495, fl:[0.085,0], fr:[-0.055,0] },...o);
  const AIR={ pitch:0.05, tl:0.4, lm:3 };
  const CLIPS=[
    { id:'fly', n:8, ms:130, loop:1, surface:'air', gull:'fly', motion:{ v:7.5, vz:0, alt:[3,12], note:'slow deep beats, neck folded, legs straight out behind; alone and in a straight line' },
      pose:i=>mk(AIR,N.tuck,flyBeat(i,0.95,0.045,{ z:0.09, fold:0.45 })) },
    { id:'glide', n:2, ms:400, loop:1, surface:'air', gull:'glide', motion:{ v:7.0, vz:-0.6, alt:[2,12], note:'wings bowed, on the way down' },
      pose:i=>mk(AIR,N.tuck,{ f:0, dh:0.14+0.03*i, eh:0.02+0.03*i, ph:-0.22, sw:0.02, es:0.02, hs:0.16, tl:0.6, roll:i?-0.02:0.02, z:0.09+0.004*i }) },
    { id:'takeoff', n:4, ms:160, surface:'ground', gull:'takeoff', motion:{ v:2.5, vz:1.0, alt:[0,0.8], next:'fly', travel:1.6, note:'the calm lift from water or ground: crouch, open, two deep strokes; the legs hang, then trail' },
      keys:[[0,mk(STAND,N.low,{ f:0.40, dh:0.50,eh:0.55,ph:0.20,sw:0.1,es:-0.2,hs:0.7,ck:0.85, z:0.430, pitch:0.38, fl:[0.02,0], fr:[-0.02,0] })],[1,mk({ f:0, dh:0.86,eh:0.72,ph:0.70,sw:0,es:0,hs:0.12, pitch:0.34, tl:0.7, lm:2, ha:-0.10, he:1, z:0.560 },N.low)],[2,mk({ f:0, dh:-0.02,eh:0.02,ph:0.18,sw:-0.05,es:-0.08,hs:0.05, pitch:0.26, tl:0.7, lm:2, ha:-0.55, z:0.740 },N.low,{ hdz:0.11, hdy:0.17 })],[3,mk(AIR,N.tuck,beat(3,0.95,0.0,{ fold:0.45 }),{ pitch:0.14, z:0.900, lm:2, ha:-1.0 })]] },
    { id:'land', n:6, ms:145, surface:'ground', gull:'land', motion:{ v:1.6, vz:-0.9, alt:[0.8,0], next:'stand', travel:0.8, note:'legs reach, two back-beats, touch at f4, fold; ends in stand (water) or stand_dry' },
      keys:[[0,mk({ f:0, dh:0.32,eh:0.26,ph:0.08,sw:0,es:-0.05,hs:0.2, pitch:0.30, tl:1, lm:2, ha:0.30, z:0.950 },N.tuck,{ hdz:0.09 })],[1,mk({ f:0, dh:0.78,eh:0.68,ph:0.50,sw:-0.08,es:-0.1,hs:0.2, wp:0.60, pitch:0.45, tl:1, lm:2, ha:0.38, z:0.820 },N.low)],[2,mk({ f:0, dh:-0.22,eh:-0.25,ph:-0.15,sw:-0.15,es:-0.15,hs:0.2, wp:0.42, pitch:0.55, tl:1, lm:2, ha:0.35, z:0.720 },N.low,{ hdz:0.18 })],[3,mk({ f:0, dh:0.72,eh:0.66,ph:0.42,sw:-0.05,es:-0.1,hs:0.4, wp:0.65, pitch:0.55, tl:0.8, lm:2, ha:0.22, z:0.600 },N.low,{ hdz:0.22 })],[4,mk(STAND,N.s,{ f:0.50, dh:0.40,eh:0.60,ph:0.15,sw:0,es:-0.2,hs:0.6,ck:0.88, z:0.490 })],[5,mk(STAND,N.s,{ puff:0.6, hdz:0.315 })]] },
    { id:'stand', n:3, ms:900, loop:1, surface:'wading', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'in the shallows, still, looking about' },
      pose:i=>st({ hy:[0,0.45,-0.35][i], hdz:[0.330,0.338,0.334][i] }) },
    { id:'stalk', n:8, ms:300, loop:1, surface:'wading', gull:'walk', motion:{ v:0.18, vz:0, alt:[0,0], note:'the slow wade: a foot drawn clear of the water, set down without a ring; the neck holds, then slides on' },
      pose:i=>{ const w=walk(mk(STAND,N.stalk,WET,{ pitch:0.30, z:0.505 }),i,8,0.18,300,{ y0:0.015, lift:0.150, head:0.62, roll:0.02 }); return mk(w,{ hdz:N.stalk.hdz+0.020*Math.cos(i/4*PI2) }); } },
    { id:'poise', n:2, ms:800, loop:1, surface:'wading', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], cycles:[2,6], note:'frozen over a fish, neck drawn back like a spring' },
      pose:i=>hunt({ hdy:0.190-0.016*i, hdz:0.160-0.012*i, hp:-0.42-0.12*i }) },
    { id:'strike', n:4, ms:90, surface:'wading', gull:'peck', motion:{ v:0, vz:0, alt:[0,0], next:'swallow', ring_frame:2, note:'f1 the lunge, f2 the bill under the water (smallest burst of splashRig.js at the bill), f3 out again with the fish' },
      keys:[[0,hunt({ hdy:0.150, hdz:0.170, hp:-0.60 })],[1,hunt({ pitch:0.06, hdy:0.390, hdz:-0.090, na:0.05, ne:-0.80, hp:-0.85, z:0.480 })],[2,hunt({ pitch:-0.08, hdy:0.420, hdz:-0.245, na:-0.10, ne:-1.00, hp:-1.00, z:0.470 })],[3,hunt({ pitch:0.24, hdy:0.272, hdz:0.165, na:0.30, ne:0.35, hp:-0.12, fish:1, z:0.500 })]] },
    { id:'roost', n:2, ms:1100, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], note:'dry and hunched, neck sunk between the shoulders' },
      pose:i=>mk(STAND,N.hunch,{ pitch:0.62, z:0.515, fl:[0.012,0], fr:[0.012,0], hy:[0,0.40][i], hdz:[0.115,0.122][i], puff:0.3 }) },
    // ---- new states ----
    { id:'swallow', n:4, ms:420, surface:'wading', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand', hold_frame:1, note:'THE PICTURE goes on: the fish held crosswise (f0, f1), then bill up and down it goes, head first (f2)' },
      keys:[[0,st({ hdy:0.200, hdz:0.290, hp:-0.05, fish:1 })],[1,st({ hdy:0.190, hdz:0.310, hp:0.10, fish:1 })],[2,st({ hdy:0.120, hdz:0.380, na:0.8, ne:1.2, hp:1.00, fish:2 })],[3,st({ hdy:0.135, hdz:0.345, na:0.5, ne:0.75, hp:0.30, puff:0.5, hy:0.2 })]] },
    { id:'stand_dry', n:2, ms:900, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'on sand, mud or grass' },
      pose:i=>dryst({ hy:[0,-0.45][i], hdz:[0.330,0.338][i] }) },
    { id:'walk_dry', n:8, ms:190, loop:1, surface:'ground', gull:'walk', motion:{ v:0.42, vz:0, alt:[0,0], note:'long slow strides on dry ground; the head waits, then thrusts' },
      pose:i=>walk(mk(STAND,N.s,{ pitch:0.36, z:0.500 }),i,8,0.42,190,{ y0:0.015, lift:0.085, head:0.55, roll:0.025 }) },
    { id:'preen', n:3, ms:360, loop:1, surface:'ground', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[4,9], note:'on dry ground: down the breast, then along the wing' },
      pose:i=>dryst([{ hdy:0.200, hdz:0.090, na:0.90, ne:-1.0, hp:-1.25 },{ hdy:0.190, hdz:0.040, na:0.95, ne:-1.1, hp:-1.40 },{ hdy:0.090, hdz:0.150, na:0.9, ne:-0.6, hp:-0.8, hy:1.5, dh:0.4 }][i]) },
    { id:'alert', n:1, ms:500, loop:1, surface:'wading', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'the warning in the water: neck straight up like a post' },
      pose:i=>st(N.tall,{ pitch:0.52 }) },
    { id:'alert_dry', n:1, ms:500, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'the same on dry ground and on a roost' },
      pose:i=>dryst(N.tall,{ pitch:0.52 }) },
    { id:'crouch', n:1, ms:300, surface:'ground', gull:'takeoff', motion:{ v:0, vz:0, alt:[0,0], next:'alarm', note:'bends the legs and loosens the wings' },
      pose:i=>mk(STAND,N.low,{ z:0.425, pitch:0.30, dh:0.8, fl:[0.02,0], fr:[-0.02,0] }) },
    { id:'alarm', n:3, ms:110, surface:'ground', gull:'takeoff', motion:{ v:3.5, vz:1.5, alt:[0,0.6], next:'fly', travel:1.2, note:'the alarm take-off, from water, ground or roost: steeper and quicker' },
      keys:[[0,mk({ f:0, dh:0.95,eh:0.86,ph:0.85,sw:0,es:0,hs:0.1, pitch:0.50, tl:0.9, lm:2, ha:-0.05, z:0.560 },N.low,{ hdz:0.20 })],[1,mk({ f:0, dh:-0.02,eh:0.02,ph:0.20,sw:-0.1,es:-0.1,hs:0.05, wp:0.25, pitch:0.45, tl:0.9, lm:2, ha:-0.35, z:0.740 },N.low)],[2,mk({ f:0, dh:-0.55,eh:-0.55,ph:-0.50,sw:0,es:-0.05,hs:0.12, pitch:0.32, tl:0.7, lm:2, ha:-0.70, z:0.900 },N.low,{ hdz:0.12, hdy:0.19 })]] },
    { id:'settle', n:2, ms:320, surface:'wading', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand', note:'the scare is over: the neck folds back into its S' },
      keys:[[0,st({ hdy:0.135, hdz:0.400, na:0.7, ne:0.95 })],[1,st({ hdy:0.155, hdz:0.350, na:0.38, ne:0.68, puff:0.9 })]] },
  ];
  const SP={
    file:'heronIsoRig.js', global:'HeronIso', cell:[64,96], pivotY:72, rest:'stand', BODY, MATS, CLIPS, edgeDrop:1, billEdge:1,
    TRUNK:{ nose:0.030, rump:0.05, st:[[0.200,0.044,0.050,-0.055],[0.140,0.072,0.078,-0.085],[0.050,0.088,0.090,-0.100],[-0.050,0.080,0.084,-0.090],[-0.150,0.056,0.062,-0.058],[-0.220,0.034,0.036,-0.030]], mat:(i,s)=> i===0?'neck':s>-0.35?'grey':'slate' },
    NECK:{ seg:9, r:t=>t<0.35?0.050-0.048*t:0.0332-0.010*(t-0.35), mat:(t,s)=>'neck' },
    HEAD:{ root:[0,0.185,0.020], follow:0.55, r:0.046, l:1.30, w:0.95, mat:()=>'white', eye:[0.026,-0.004], eyeSee:0.16, eyeTone:2, tip:[0,0.195,-0.008],
      bill:(r)=>[{ a:[0,0.050,0.000],b:[0,0.190,-0.004],mat:'bill',tone:2 }],
      // the stripe: from over the eye back into the plume, one line a side, and the plume behind
      lines:[{ a:[0.040,0.000,0.012],b:[0.026,-0.075,0.004],n:[0.95,-0.20,0.25],mat:'stripe',tone:1,part:'stripe',bias:0.03,see:0.02 },{ a:[-0.040,0.000,0.012],b:[-0.026,-0.075,0.004],n:[-0.95,-0.20,0.25],mat:'stripe',tone:1,part:'stripe',bias:0.03,see:0.02 },{ a:[0,-0.066,0.000],b:[0,-0.120,-0.024],mat:'stripe',tone:1,part:'stripe',bias:0.01 }] },
    WING:{ root:[0.066,0.110,0.050], arm:0.27, fore:0.31, hand:0.28, chord:[0.310,0.330,0.255,0.180,0.080], lead:0.30, covert:0.52, bend:[-0.34,-0.06,0.34], rows:[0,0.22,0.60,1],
      fingers:{ n:3, fan:0.10, w:0.046, len:[1.24,1.26,0.98] },
      // from above: grey edge, pale coverts, and the dark flight feathers along the trailing edge and round the tip; from below all dull
      upper:(i,j)=>i>=3?'slate':['grey','pale','slate'][j], under:(i,j)=>i>=3?'slate':['slate','grey','dull'][j],
      shell:[[0.170,0.030,0.066,0.072,0.044,0.080,0.000],[0.090,0.012,0.098,0.092,0.062,0.102,-0.030],[-0.030,0.008,0.098,0.092,0.058,0.100,-0.040],[-0.150,0.006,0.080,0.070,0.048,0.078,-0.030],[-0.250,0.005,0.054,0.040,0.034,0.046,-0.014],[-0.310,0.003,0.036,0.014,0.024,0.016,0.004]],
      shellMat:(i,j)=> i>=4||(i>=2&&j===3)?'slate':'grey' },
    TAIL:{ y:-0.200, z:0.010, len:0.120, quads:(t)=>{ const w=0.034+0.050*t; return [{ p:[[-0.028,0],[0.028,0],[w,0.12],[-w,0.12]], mat:'grey' }]; } },
    LEG:{ hip:[0.036,-0.040,-0.060], up:0.250, low:0.250, track:0.042, foot:[0.060,0.05], tone:2, trail:1 }, fishAt:[0.186,0.180],
    creature:{ label:BODY.label, species_id:'bird.great_blue_heron', length_m:1.17, wingspan_m:1.83, mass_kg:2.4, stands_m:1.1, body_centre_z:{ stand:0.52 }, footprint_m:{ stand:[0.25,0.45], wings_open:[1.83,0.6] } },
    TRANSITIONS:[['stand','stalk'],['stalk','stand'],['stand','poise'],['stalk','poise'],['poise','strike'],['poise','stalk'],['poise','stand'],['strike','swallow'],['strike','stand'],['swallow','stand'],['stand','takeoff'],['stalk','takeoff'],['poise','takeoff'],['roost','takeoff'],['stand_dry','takeoff'],['takeoff','fly'],
      ['fly','glide'],['glide','fly'],['fly','land'],['glide','land'],['land','stand'],['land','roost'],['land','stand_dry'],['stand','stand_dry'],['stand_dry','stand'],['stand_dry','walk_dry'],['walk_dry','stand_dry'],['walk_dry','stalk'],['stalk','walk_dry'],['stand_dry','preen'],['preen','stand_dry'],['stand_dry','roost'],['roost','stand_dry'],
      ['stand','alert'],['stalk','alert'],['poise','alert'],['swallow','alert'],['roost','alert_dry'],['stand_dry','alert_dry'],['walk_dry','alert_dry'],['preen','alert_dry'],['alert','settle'],['settle','stand'],['alert_dry','stand_dry'],['alert_dry','roost'],['alert','crouch'],['alert_dry','crouch'],['crouch','alarm'],['alarm','fly']],
    anchorsAt:{ stand:{anim:'stand'}, poise:{anim:'poise'}, roost:{anim:'roost'}, strike:{anim:'strike',frame:2} },
    SECTIONS:{ "FLOCK": { "note": "Alone: one to a territory, 60 m from the next. flee_radius_m is where the game looks: the careful distance on foot; flee_hasty_m the hasty one.", "size": [ 1, 1 ], "spacing_m": 60, "alt_m": [ 3, 12 ], "flee_radius_m": 6.5, "flee_hasty_m": 16, "alert_margin_m": 4, "settle_after_s": 6, "return_after_s": 40, "relocate_m": [ 24, 40 ] }, "WADE": { "note": "stand, stalk, poise, strike, swallow, alert and settle are baked WADING: the pivot is on the bottom, the water stands baked_water_z above it. On dry ground use stand_dry, walk_dry, preen, alert_dry, roost.", "baked_water_z": 0.12, "depth_m": [ 0.04, 0.22 ], "bottoms": [ "mud", "sand", "eelgrass", "marsh_edge", "pond_edge" ], "tide": "falling to the first of the flood", "wet_states": [ "stand", "stalk", "poise", "strike", "swallow", "alert", "settle" ] }, "STRIKE": { "note": "poise, strike, swallow. The picture is the strike and the fish held in the bill after it. For show only: nothing is taken from the player and no bite changes.", "burst_frame": 2, "splash_rig": "splashRig.js", "poise_s": [ 2, 10 ], "catch_p": 0.4, "without_a_fish": "play stand after strike instead of swallow" }, "ROOST": { "note": "Dry and hunched. The pivot is the surface.", "candidates": [ "rock", "marsh_bank", "wharf_corner", "breakwater", "dead_snag" ], "rules": { "min_flat_m": 0.25, "clearance_above_m": 1.3 }, "at": [ "high water", "night", "rain" ] }, "LAND": { "note": "Ends in stand where the water is wadeable, stand_dry or roost where it is dry.", "needs_clear_m": [ 1.83, 1.2 ], "approach_into_wind": true, "min_flat_m": 0.3 }, "PHOTO": { "picture": [ "strike", "swallow" ], "feeding": [ "stalk", "stand", "poise", "strike", "swallow" ], "held_s": { "strike and swallow": 2 }, "comes_every_s": 60, "when": "while it feeds", "scores_proposed": { "strike": 1, "swallow": 0.95, "poise": 0.9, "stalk": 0.85, "stand": 0.75, "stand_dry": 0.7, "roost": 0.7, "preen": 0.8, "walk_dry": 0.75, "takeoff": 0.75, "land": 0.8, "fly": 0.65, "glide": 0.65, "alert": 0.6, "alert_dry": 0.6, "crouch": 0.5, "alarm": 0.55, "settle": 0.7 } } },
  };

  // ==== the shared bird: pose sampling, geometry, painter. Written once in birds/src/core.js and copied into every rig by
  // ==== birds/tools/assemble.cjs, so each rig is still ONE file with ONE global. Edit the source, not the copy.
  const S = 32, DEG = Math.PI/180, DEFAULT_ELEV = 40;
  const W = SP.cell[0], H = SP.cell[1], cx = W/2, cy = SP.pivotY;
  const SC = SP.scale||1;
  const KEY = '#101a19', WATER = '#123034', KEYLINE_DEFAULT = false;
  const GAIN = 3.0, BIAS = 2.7, EDGE = 0.10, SS = 4, COVER = 6;   // SS x SS samples a pixel; COVER of them make it solid
  const LN = (()=>{ const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();   // the light: upper left
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));
  const FLAT_TONES = { on:true, cleanPasses:12, waterStep:0.14, rimStep:1 };
  const ANIMS = {}, POSE = {}, MOTION = {}, AORDER = SP.CLIPS.map(c=>c.id);
  const A = Object.assign, mod = (a,n)=>((a%n)+n)%n, lerp = (a,b,t)=>a+(b-a)*t, clamp = (v,a,b)=>v<a?a:v>b?b:v;
  const hex2rgb=(h)=>[parseInt(h.slice(1,3),16),parseInt(h.slice(3,5),16),parseInt(h.slice(5,7),16)];
  const WRGB = hex2rgb(WATER);

  // ---- poses ----------------------------------------------------------------------------------------
  // All angles are radians. BODY FRAME: +x right wing, +y bill, +z up. pitch/roll turn the trunk; z is its centre over the
  // contact plane. HEAD: hdy/hdz is the head's place from the neck root in the LEVEL frame (so the head stays quiet while the
  // trunk pitches), hy its yaw, hp the bill's rise, na/ne the angle at which the neck leaves the trunk and reaches the head, nk how far it goes that way before it turns.
  // WINGS: f = 1 is the folded wing (a shell on the flank); below that the wing is open: dh/eh/ph the rise of arm, forearm
  // and hand, sw/es/hs their sweep back, ck the chord, lk the length, wp the wing's own pitch (null = the trunk's).
  // WING.bend adds to sw/es/hs of every open wing (the arm forward, the hand back: the bend at the wrist). WING.rows cuts the wing into
  // more rows of feathers than two; WING.fingers opens the tip into separate feathers.
  // wL/wR override one side. TAIL: tl spread, ta bend up. LEGS: lm 0 tucked, 1 planted (fl/fr = [y, z] of each sole on the
  // contact plane), 2 hanging (ha swing, he reach), 3 trailing. fish: a small plain silver fish across the bill.
  const BASE = { pitch:0, roll:0, z:0, hdy:0.1, hdz:0.1, hx:0, hy:0, hp:0, na:0.6, ne:0.6, nk:0.42, f:1, dh:0, eh:0, ph:0, sw:0.1, es:0.1, hs:0.2, ck:1, lk:1, wp:null,
    tl:0, ta:0, lm:0, fl:[0,0], fr:[0,0], ha:0, he:1, sl:0, waterZ:null, fish:0, gape:0, wL:null, wR:null, puff:0 };
  function mix(a,b,t){   // blend two poses; switches (lm, waterZ, fish) change at the later key
    const o={}; for (const k of Object.keys(b)){ const p=a[k], q=b[k];
      if (k==='lm'||k==='waterZ'||k==='fish') o[k]= t<0.999 ? p : q;
      else if (Array.isArray(q)&&Array.isArray(p)) o[k]=q.map((v,i)=>lerp(p[i],v,t));
      else if (q&&typeof q==='object'||p&&typeof p==='object'){ const P=A({}, pick(a), p||{}), Q=A({}, pick(b), q||{}); o[k]=mix(P,Q,t); }
      else if (typeof q==='number'&&typeof p==='number') o[k]=lerp(p,q,t);
      else if (k==='wp') o[k]= (p==null&&q==null) ? null : lerp(p==null?a.pitch:p, q==null?b.pitch:q, t);
      else o[k]=t<0.5?p:q; }
    return o; }
  const pick=(p)=>{ const o={}; for (const k of ['f','dh','eh','ph','sw','es','hs','ck','lk','wp']) o[k]=p[k]===undefined?BASE[k]:p[k]; return o; };
  function sample(c){   // keys [[frame, pose]...] -> n poses
    if (c.pose) return Array.from({length:c.n},(_,i)=>A({},BASE,c.pose(i,c.n)));
    const K=c.keys.map(([t,p])=>[t,A({},BASE,p)]), out=[];
    for (let i=0;i<c.n;i++){ let k=0; while (k+1<K.length && K[k+1][0]<=i) k++;
      const a=K[k], b=K[k+1] || (c.loop ? [c.n,K[0][1]] : a), t = b[0]>a[0] ? (i-a[0])/(b[0]-a[0]) : 0;
      out.push(t<=0 ? a[1] : mix(a[1],b[1],t)); }
    return out; }
  for (const c of SP.CLIPS){ ANIMS[c.id]={ n:c.n, ms:c.ms }; POSE[c.id]=sample(c).map(p=>{ if (p.waterZ===null) delete p.waterZ; return p; }); MOTION[c.id]=A({ loop:!!c.loop },c.motion); }

  // ---- camera ---------------------------------------------------------------------------------------
  function camBasis(opts){ const dir=opts.dir||0, th=-dir*Math.PI/4, e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG;
    return { ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e) }; }
  function projVert(x,y,z,B){ const xr=x*B.ct - y*B.stt, yr=x*B.stt + y*B.ct;
    return { xr, yr, zr:z, sx:cx+xr*S, sy:cy-(yr*B.se+z*B.ce)*S, d:(yr*B.ce-z*B.se) }; }
  const turn=(n,B)=>[n[0]*B.ct-n[1]*B.stt, n[0]*B.stt+n[1]*B.ct, n[2]];
  const shadeOf=(n,se,ce)=>n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2];
  const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  const unit=(v)=>{ const m=Math.hypot(v[0],v[1],v[2])||1; return [v[0]/m,v[1]/m,v[2]/m]; };

  function resolve(opts){
    opts=opts||{}; const anim=POSE[opts.anim]?opts.anim:SP.rest, poses=POSE[anim], p=poses[mod(opts.frame||0,poses.length)], r=A({},BASE,p);
    r.anim=anim; r.outline=opts.outline===true||(opts.outline==null&&KEYLINE_DEFAULT); r.flat=opts.flat!=null?!!opts.flat:FLAT_TONES.on;
    r.waterZ=opts.waterZ!==undefined?opts.waterZ:(p.waterZ!==undefined?p.waterZ:null); return r; }

  // the small fish, [right, down, tone] in pixels from where the bill holds it: a dark back, a pale belly, a forked tail
  const FISH={ side:[[1,-1,2],[0,-1,3],[0,0,3],[1,0,3],[2,0,2],[0,1,3],[1,1,2],[0,2,2],[-1,3,2],[0,3,2],[-2,4,2],[0,4,2]],
    end:[[-3,0,3],[-2,-1,1],[-2,0,3],[-1,-1,1],[-1,0,3],[-1,1,3],[0,-1,1],[0,0,3],[1,0,1],[2,-1,1],[2,0,1],[3,-1,1],[3,1,1],[2,1,1]],
    down:[[0,0,3],[1,0,2],[0,-1,3],[1,-1,2],[0,-2,2],[-1,-3,2],[0,-3,2],[1,-3,2],[-1,-4,2],[1,-4,2]] };

  // ---- geometry -------------------------------------------------------------------------------------
  // F: faces { v, n (one normal a corner, or none = flat), mat, matBack, ds (seen from both sides), part }.
  // L: drawn lines { a, b, mat, tone, part, bias }: legs, bill, stripes. One pixel wide, never lost between pixel centres.
  function facesOf(r,B){
    const F=[], L=[], anchors={}, marks=[];
    const rot=(p,pitch,roll)=>{ const cP=Math.cos(pitch),sP=Math.sin(pitch),cR=Math.cos(roll),sR=Math.sin(roll);
      const x1=p[0]*cR-p[2]*sR, z1=p[0]*sR+p[2]*cR; return [x1, p[1]*cP-z1*sP, p[1]*sP+z1*cP]; };
    const T=(p)=>{ const q=rot(p,r.pitch,r.roll); return [q[0],q[1],q[2]+r.z]; };
    const loft=(rings, matOf, part, capA, capB)=>{   // rings of points, wound so that every face looks outward
      const m=rings.length, n=rings[0].length, N=rings.map((ring,i)=>ring.map((p,j)=>{
        const a=rings[Math.max(0,i-1)][j], b=rings[Math.min(m-1,i+1)][j], c=ring[(j+n-1)%n], d=ring[(j+1)%n]; return unit(cross(sub(d,c),sub(b,a))); }));
      const cent=rings.map(ring=>ring.reduce((s,p)=>[s[0]+p[0]/n,s[1]+p[1]/n,s[2]+p[2]/n],[0,0,0]));
      // the sign once for the whole loft: normals point away from the axis
      let sgn=0; const mid=m>>1; for (let j=0;j<n;j++){ const o=sub(rings[mid][j],cent[mid]), q=N[mid][j]; sgn+=o[0]*q[0]+o[1]*q[1]+o[2]*q[2]; }
      const s=sgn<0?-1:1; for (const ring of N) for (const q of ring){ q[0]*=s; q[1]*=s; q[2]*=s; }
      const put=(v,nn,mat)=>{ if (s<0){ v=v.slice().reverse(); nn=nn.slice().reverse(); } F.push({v,n:nn,mat,part,b:0,db:0}); };
      for (let i=0;i+1<m;i++) for (let j=0;j<n;j++){ const k=(j+1)%n; put([rings[i][j],rings[i][k],rings[i+1][k],rings[i+1][j]], [N[i][j],N[i][k],N[i+1][k],N[i+1][j]], matOf(i,j,n)); }
      const cap=(p,i,front)=>{ if (!p) return; const o=unit(sub(p,cent[i])); for (let j=0;j<n;j++){ const k=(j+1)%n;
        const v=front?[p,rings[i][k],rings[i][j]]:[p,rings[i][j],rings[i][k]], nn=front?[o,N[i][k],N[i][j]]:[o,N[i][j],N[i][k]]; put(v,nn,matOf(front?0:m-2,j,n)); } };
      cap(capA,0,true); cap(capB,m-1,false); };

    // trunk: stations [y, half width, top, bottom] from breast to rump
    const TR=SP.TRUNK, NR=12, pf=1+r.puff*0.12, trunk=TR.st.map(([y,hw,zt,zb])=>{ const c=(zt+zb)/2,h=(zt-zb)/2, ring=[];
      for (let j=0;j<NR;j++){ const a=j/NR*2*Math.PI, q=TR.sq||1; const ca=Math.cos(a),sa=Math.sin(a); ring.push(T([Math.sign(ca)*Math.pow(Math.abs(ca),q)*hw*pf, y, c+Math.sign(sa)*Math.pow(Math.abs(sa),q)*h*pf])); } return ring; });
    const s0=TR.st[0], s1=TR.st[TR.st.length-1];
    loft(trunk, (i,j,n)=>TR.mat(i, Math.sin((j+0.5)/n*2*Math.PI)), 'trunk', T([0,s0[0]+TR.nose,(s0[2]+s0[3])/2]), T([0,s1[0]-TR.rump,(s1[2]+s1[3])/2]));

    // neck and head. The neck is a curve in the plane of the head's yaw, from the trunk's own root to the back of the head.
    const HD=SP.HEAD, root=T(HD.root), cy_=Math.cos(r.hy), sy_=Math.sin(r.hy);
    const off=(y,z,x)=>[root[0]+(x||0)*cy_-y*Math.sin(r.hy*HD.follow), root[1]+(x||0)*sy_+y*Math.cos(r.hy*HD.follow), root[2]+z];
    const hc=off(r.hdy,r.hdz,r.hx);
    // coming at us, a sitting bird's head falls right on its breast from this high camera: HEAD.front lifts it (metres) by as much as it faces us
    if (B&&HD.front) hc[2]+=HD.front*r.f*Math.pow(Math.max(0,sy_*B.stt-cy_*B.ct),3)*Math.max(0,Math.cos(r.pitch))*clamp(r.hdz/0.06,0,1);
    if (B){   // the head's centre is set on a pixel, so eye, bill and stripes keep their pixels from frame to frame
      const v=projVert(hc[0]*SC,hc[1]*SC,hc[2]*SC,B), dx=(Math.round(v.sx-0.5)+0.5-v.sx)/S/SC, du=(v.sy-Math.round(v.sy-0.5)-0.5)/S/SC, yr=du*B.se; hc[0]+=dx*B.ct+yr*B.stt; hc[1]+=-dx*B.stt+yr*B.ct; hc[2]+=du*B.ce; }
    const hd=[-sy_*Math.cos(r.hp), cy_*Math.cos(r.hp), Math.sin(r.hp)], hu=[sy_*Math.sin(r.hp), -cy_*Math.sin(r.hp), Math.cos(r.hp)], hr=[cy_,sy_,0];
    const HP=(x,y,z)=>[hc[0]+hr[0]*x+hd[0]*y+hu[0]*z, hc[1]+hr[1]*x+hd[1]*y+hu[1]*z, hc[2]+hr[2]*x+hd[2]*y+hu[2]*z];
    const back=HP(0,-HD.r*0.35,-HD.r*0.25), len=Math.hypot(...sub(back,root)), k=len*r.nk;
    const P1=[root[0],root[1]+Math.cos(r.na)*k,root[2]+Math.sin(r.na)*k], yawN=(p)=>p;
    const nd=[-sy_*Math.cos(r.ne), cy_*Math.cos(r.ne), Math.sin(r.ne)], P2=[back[0]-nd[0]*k, back[1]-nd[1]*k, back[2]-nd[2]*k];
    const NN=SP.NECK.seg, bez=(t)=>{ const u=1-t; return [0,1,2].map(i=>u*u*u*root[i]+3*u*u*t*P1[i]+3*u*t*t*P2[i]+t*t*t*back[i]); };
    const side0=[1,0,0], nrings=[]; for (let i=0;i<=NN;i++){ const t=i/NN, p=bez(t), q=unit(sub(bez(Math.min(1,t+0.03)),bez(Math.max(0,t-0.03))));
      const sd=unit([lerp(side0[0],hr[0],t),lerp(side0[1],hr[1],t),0]), up=cross(sd,q), rr=SP.NECK.r(t)*(1+r.puff*0.15), ring=[];
      for (let j=0;j<8;j++){ const a=j/8*2*Math.PI; ring.push([0,1,2].map(m=>p[m]+sd[m]*Math.cos(a)*rr+up[m]*Math.sin(a)*rr)); } nrings.push(ring); }
    loft(nrings, (i,j,n)=>SP.NECK.mat((i+0.5)/NN, Math.sin((j+0.5)/n*2*Math.PI)), 'neck');
    const hrings=[]; for (const [t,q] of [[-0.86,0.50],[-0.45,0.88],[0.05,1],[0.55,0.82],[0.9,0.48]]){ const ring=[]; for (let j=0;j<8;j++){ const a=j/8*2*Math.PI; ring.push(HP(Math.cos(a)*HD.r*HD.w*q, t*HD.r*HD.l, Math.sin(a)*HD.r*q)); } hrings.push(ring); }
    loft(hrings, (i,j,n)=>HD.mat(i, Math.sin((j+0.5)/n*2*Math.PI)), 'head', HP(0,-HD.r*HD.l,0), HP(0,HD.r*HD.l,0));
    anchors.head=hc;
    // the bill: drawn, not modelled, so that it is there in every frame. BILL.lines(HP, r, gape) gives the lines in head space
    const bl=(ln)=>ln.map(o=>L.push(A({part:'bill',bias:0.05},o,{a:HP(...o.a),b:HP(...o.b)})));
    bl(HD.bill(r)); anchors.bill=HP(...HD.tip);
    for (const o of (HD.lines||[])) if (!o.side || true) marks.push(A({},o,{a:HP(...o.a),b:HP(...o.b),nrm:o.n?[0,1,2].map(m=>hr[m]*o.n[0]+hd[m]*o.n[1]+hu[m]*o.n[2]):null}));
    const eyes=[1,-1].map(s=>({ p:HP(s*HD.r*HD.w*0.95, HD.eye[0], HD.eye[1]), n:[0,1,2].map(m=>hr[m]*s*0.94+hd[m]*0.34+hu[m]*0.10) }));
    if (r.fish>0.5&&SP.fishAt){   // a fish drawn pixel by pixel, so that its tail is there from every side: 1 = held across the bill, 2 = going down head first
      const b0=B||camBasis({}), at2=(p,x,y)=>[p[0]+(x*b0.ct-y*b0.se*b0.stt)/S/SC,p[1]+(-x*b0.stt-y*b0.se*b0.ct)/S/SC,p[2]-y*b0.ce/S/SC], bx=hd[0]*b0.ct-hd[1]*b0.stt, down=r.fish>1.5, end=Math.abs(bx)<0.2;
      const p=down?HP(...HD.tip):HP(0,SP.fishAt[end?1:0],-0.004), sx=bx<-0.2?-1:1;
      for (const [x,y,t] of FISH[down?'down':end?'end':'side']){ const q=at2(p,x*sx,y); L.push({a:q,b:q,mat:'fish',tone:t,part:'fish',bias:0.09}); } }
    else if (r.fish>0.5){ const fl=SP.fish||0.11, t=HP(0,HD.tip[1]*0.82,HD.tip[2]-0.005); const a=[t[0]-hr[0]*fl*0.5,t[1]-hr[1]*fl*0.5,t[2]-0.012], b=[t[0]+hr[0]*fl*0.5,t[1]+hr[1]*fl*0.5,t[2]-0.012];
      L.push({a,b,mat:'fish',tone:3,part:'fish',bias:0.09}); L.push({a:[a[0],a[1],a[2]-0.02],b:[t[0],t[1],t[2]-0.032],mat:'fish',tone:1,part:'fish',bias:0.085}); }

    // wings
    const WG=SP.WING;
    for (const s of [-1,1]){ const w=A(pick(r), (s<0?r.wL:r.wR)||{}), sh0=[s*WG.root[0],WG.root[1],WG.root[2]];
      if (w.f>=0.999){   // the folded wing: a shell from the bend of the wing to the tip of the primaries, over the rump
        const st=WG.shell, rows=st.map(([y,x0,z0,x1,z1,x2,z2])=>[[x0,z0],[(x0+x1)/2+0.004,(z0+z1)/2+0.004],[x1,z1],[(x1+x2)/2+0.003,(z1+z2)/2],[x2,z2]].map(([x,z])=>T([s*(x+(x>0.02?w.dh*0.06:0)),y,z+w.dh*0.10])));
        const Q=rows.map((row,i)=>row.map((p,j)=>{ const a=rows[Math.max(0,i-1)][j],b=rows[Math.min(rows.length-1,i+1)][j],c=row[Math.max(0,j-1)],d=row[Math.min(4,j+1)]; const q=unit(cross(sub(b,a),sub(d,c))); return s>0?q:[-q[0],-q[1],-q[2]]; }));
        for (const row of Q) for (const q of row){ const up=rot([s*0.5,0,0.8],r.pitch,r.roll); if (q[0]*up[0]+q[1]*up[1]+q[2]*up[2]<0){ q[0]*=-1;q[1]*=-1;q[2]*=-1; } }
        for (let i=0;i+1<rows.length;i++) for (let j=0;j<4;j++){ const v=[rows[i][j],rows[i][j+1],rows[i+1][j+1],rows[i+1][j]], n=[Q[i][j],Q[i][j+1],Q[i+1][j+1],Q[i+1][j]], mt=WG.shellMat(i,j);
          F.push({v:s>0?v:v.slice().reverse(),n:s>0?n:n.slice().reverse(),mat:mt,matBack:mt,ds:1,part:'wing'+s,b:0,db:0.012}); }
        anchors[s<0?'wingL':'wingR']=T([s*st[st.length-1][1],st[st.length-1][0],st[st.length-1][2]]); continue; }
      // the open wing: shoulder, elbow, wrist, mid hand, tip. Two rows of feathers: coverts in front, flight feathers behind.
      const pitch=w.wp==null?r.pitch:w.wp, sh=T(sh0), lk=w.lk*(1-0.35*clamp(w.f,0,1));
      const dirOf3=(sw,dh)=>rot([s*Math.cos(sw)*Math.cos(dh), -Math.sin(sw)*Math.cos(dh), Math.sin(dh)],pitch,r.roll), chd=(sw)=>rot([s*Math.sin(sw),Math.cos(sw),0],pitch,r.roll);
      const add=(p,d,l)=>[p[0]+d[0]*l,p[1]+d[1]*l,p[2]+d[2]*l], fd=clamp(w.f,0,1);
      const bd=WG.bend||[0,0,0], swA=lerp(w.sw+bd[0],1.15,fd), swE=lerp(w.es+bd[1],-0.75,fd), swH=lerp(w.hs+bd[2],1.45,fd);
      const el=add(sh,dirOf3(swA,w.dh),WG.arm*lk), wr=add(el,dirOf3(swE,w.eh),WG.fore*lk), mh=add(wr,dirOf3((swE+swH*2)/3,(w.eh+w.ph*2)/3),WG.hand*0.5*lk), tp=add(mh,dirOf3(swH,w.ph),WG.hand*0.5*lk);
      const pts=[sh,el,wr,mh,tp], cds=[chd(lerp(swA,0,0.6)),chd((swA*0.4+swE*0.6)*0.7),chd((swE+swH)/2*0.8),chd(swH*0.9),chd(swH)], C=WG.chord.map(c=>c*w.ck);
      const at=(i,t)=>{ const c=C[i]; return add(pts[i],cds[i],lerp(c*WG.lead,-c*(1-WG.lead),t)); };   // t 0 leading edge .. 1 trailing edge
      const rowsT=WG.rows||[0,WG.covert,1], FG=WG.fingers, NS=FG?3:4;
      const sheet=(v,i,j)=>F.push({v:s>0?v:v.slice().reverse(),mat:WG.under(i,j),matBack:WG.upper(i,j),ds:1,part:'wing'+s,b:0,db:-0.01});
      for (let i=0;i<NS;i++) for (let j=0;j+1<rowsT.length;j++) sheet([at(i,rowsT[j]),at(i+1,rowsT[j]),at(i+1,rowsT[j+1]),at(i,rowsT[j+1])],i,j);
      let lead=null, far=tp; if (FG) for (let k=0;k<FG.n;k++){   // the tip: single feathers fanned back from the hand, the first the longest but one
        const a0=at(3,k/FG.n), a1=at(3,(k+1)/FG.n), a=swH+(k-0.5)*FG.fan*(1-fd), l=WG.hand*0.5*lk*FG.len[k], d=dirOf3(a,w.ph), c=chd(a), m=add([0,1,2].map(q=>(a0[q]+a1[q])/2),d,l), h=FG.w/2;
        sheet([a0,add(m,c,h),add(m,c,-h),a1],3,k); if (!lead) lead=[a0,m]; if (k===1) far=m; }
      for (let i=0;i<NS;i++) L.push({a:at(i,0.3),b:at(i+1,0.3),mat:WG.upper(i,0),tone:1,part:'spar',fill:true});   // a wing seen edge on stays one unbroken line
      if (lead) L.push({a:lead[0],b:lead[1],mat:WG.upper(3,0),tone:1,part:'spar',fill:true});
      if (WG.spot){ const [t0,t1]=WG.spot; const a=[0,1,2].map(m=>lerp(mh[m],tp[m],t0)), b=[0,1,2].map(m=>lerp(mh[m],tp[m],t1)); marks.push({a,b,mat:WG.spotMat,tone:3,part:'spot',only:WG.spotOn,bias:0.03}); }
      anchors[s<0?'wingL':'wingR']=far; anchors[s<0?'wristL':'wristR']=wr; }

    // tail
    const TL=SP.TAIL, ct=Math.cos(r.ta), st=Math.sin(r.ta), tp=(x,d)=>T([x,TL.y-d*ct,TL.z+d*st]);
    for (const q of TL.quads(r.tl)) F.push({v:q.p.map(([x,d])=>tp(x,d)),mat:q.under||q.mat,matBack:q.mat,ds:1,part:'tail',b:q.b||0,db:q.db||-0.005});
    anchors.tail=tp(0,TL.len);

    // legs
    if (r.lm){ const LG=SP.LEG;
      for (const s of [-1,1]){ const hip=T([s*LG.hip[0],LG.hip[1],LG.hip[2]]), ft=s<0?r.fl:r.fr; let ank, foot, toe=true;
        if (r.lm===1){ foot=[s*LG.track,ft[0],ft[1]]; const D=sub(foot,hip), dist=Math.hypot(...D), a=LG.up, b=LG.low, dd=Math.min(dist,(a+b)*0.999), q=clamp((a*a+dd*dd-b*b)/(2*a*dd),-1,1), h=Math.sqrt(Math.max(0,1-q*q))*a, u=unit(D);
          const bx=[0,-1,0], dot=bx[1]*u[1], pv=unit([-u[0]*dot,-1-u[1]*dot,-u[2]*dot]); ank=[0,1,2].map(m=>hip[m]+u[m]*a*q+pv[m]*h); }
        else if (r.lm===2){ const a1=r.ha-0.30, a2=r.ha+0.20, e=r.he; ank=[hip[0],hip[1]+Math.sin(a1)*LG.up*e,hip[2]-Math.cos(a1)*LG.up*e]; foot=[hip[0]+s*0.01,ank[1]+Math.sin(a2)*LG.low*e,ank[2]-Math.cos(a2)*LG.low*e]; }
        else { ank=T([s*LG.hip[0]*0.6,LG.hip[1]-LG.up,LG.hip[2]+0.02]); foot=T([s*LG.hip[0]*0.5,LG.hip[1]-LG.up-LG.low,LG.hip[2]+0.035]); toe=false; }
        const lt=r.lm===3&&LG.trail!=null?LG.trail:LG.tone;
        if (LG.thigh) L.push({a:hip,b:ank,mat:LG.thigh,tone:2,part:'leg'+s,bias:0.0});
        else L.push({a:hip,b:ank,mat:'leg',tone:lt,part:'leg'+s,bias:0.0});
        L.push({a:ank,b:foot,mat:'leg',tone:lt,part:'leg'+s,bias:0.0});
        if (toe && LG.foot){ const [fl,fw]=LG.foot; if (LG.web) F.push({v:[[foot[0]-fw*0.2,foot[1]-0.02,foot[2]+0.002],[foot[0]+fw*0.2,foot[1]-0.02,foot[2]+0.002],[foot[0]+fw/2,foot[1]+fl,foot[2]+0.002],[foot[0]-fw/2,foot[1]+fl,foot[2]+0.002]],mat:'leg',matBack:'leg',ds:1,part:'foot'+s,b:-9+LG.tone,db:0,fixed:LG.tone});
          L.push({a:[foot[0],foot[1]-0.01,foot[2]],b:[foot[0],foot[1]+fl,foot[2]],mat:'leg',tone:LG.tone,part:'leg'+s,bias:0.0}); }
        anchors[s<0?'footL':'footR']=foot; } }
    if (SC!==1){ const z=(p)=>[p[0]*SC,p[1]*SC,p[2]*SC]; for (const f of F) f.v=f.v.map(z); for (const l of L.concat(marks)){ l.a=z(l.a); l.b=z(l.b); } for (const e of eyes) e.p=z(e.p); for (const k in anchors) anchors[k]=z(anchors[k]); }   // a bigger bird of the same build
    return { F, L, marks, eyes, anchors, hc, hd };
  }

  // ---- paint ----------------------------------------------------------------------------------------
  // The herring gull's painter: every surface lands on the nearer step of its five-step ramp under one light from the upper
  // left. New here: a pixel is voted by SS x SS samples (so an edge is not left to where one pixel centre falls).
  let last=null;
  const LOOK={}; for (const c of SP.CLIPS) if (c.look) LOOK[c.id]=SP.LOOKS[c.look];   // a clip may wear another dress: material names swapped, same shape
  function _paint(r,o){
    const B=camBasis(o), G=facesOf(r,B), WW=W*SS, HH=H*SS, zb=new Float32Array(WW*HH).fill(Infinity), fi=new Int16Array(WW*HH).fill(-1), tn=new Float32Array(WW*HH), zz=new Float32Array(WW*HH);
    const parts=[], pid={}; G.F.forEach((f,q)=>{ if (!(f.part in pid)){ pid[f.part]=parts.length; parts.push(f.part); } f.pi=pid[f.part];
      const rv=f.v.map(p=>projVert(p[0],p[1],p[2],B)), e1=[rv[1].xr-rv[0].xr,rv[1].yr-rv[0].yr,rv[1].zr-rv[0].zr], e2=[rv[2].xr-rv[0].xr,rv[2].yr-rv[0].yr,rv[2].zr-rv[0].zr];
      let fn=unit(cross(e1,e2)); const front=(fn[1]*B.ce-fn[2]*B.se)<0; f.show=f.mat; if (!front&&f.ds){ fn=[-fn[0],-fn[1],-fn[2]]; f.show=f.matBack||f.mat; }
      const flatT=shadeOf(fn,B.se,B.ce)*GAIN+BIAS+(f.b||0), tv=f.fixed!=null?rv.map(()=>f.fixed):f.n?f.n.map(q=>{ let v=turn(q,B); return shadeOf(v,B.se,B.ce)*GAIN+BIAS+(f.b||0); }):rv.map(()=>flatT);
      for (let t=1;t+1<rv.length;t++) tri(rv[0],rv[t],rv[t+1],tv[0],tv[t],tv[t+1],q,f.db||0); });
    function tri(a,b,c,ta,tb,tc,q,db){ const ax=a.sx*SS,ay=a.sy*SS,bx=b.sx*SS,by=b.sy*SS,qx=c.sx*SS,qy=c.sy*SS, ar=(bx-ax)*(qy-ay)-(qx-ax)*(by-ay); if (Math.abs(ar)<1e-6) return;
      const x0=Math.max(0,Math.floor(Math.min(ax,bx,qx))),x1=Math.min(WW-1,Math.ceil(Math.max(ax,bx,qx))),y0=Math.max(0,Math.floor(Math.min(ay,by,qy))),y1=Math.min(HH-1,Math.ceil(Math.max(ay,by,qy)));
      for (let y=y0;y<=y1;y++) for (let x=x0;x<=x1;x++){ const px=x+0.5,py=y+0.5, w0=((bx-px)*(qy-py)-(qx-px)*(by-py))/ar, w1=((qx-px)*(ay-py)-(ax-px)*(qy-py))/ar, w2=1-w0-w1;
        if (w0<-0.001||w1<-0.001||w2<-0.001) continue; const d=w0*a.d+w1*b.d+w2*c.d, i=y*WW+x; if (d-db<zb[i]){ zb[i]=d-db; fi[i]=q; tn[i]=w0*ta+w1*tb+w2*tc; zz[i]=w0*a.zr+w1*b.zr+w2*c.zr; } } }
    const N=W*H, mat=new Array(N).fill(null), tone=new Float32Array(N), dep=new Float32Array(N).fill(Infinity), zw=new Float32Array(N), prt=new Int16Array(N).fill(-1), lock=new Uint8Array(N);
    for (let y=0;y<H;y++) for (let x=0;x<W;x++){ const cnt=new Map(); let n=0;
      for (let v=0;v<SS;v++) for (let u=0;u<SS;u++){ const i=(y*SS+v)*WW+x*SS+u, q=fi[i]; if (q<0) continue; n++; const f=G.F[q], key=f.show+'|'+f.pi, c=cnt.get(key)||{n:0,t:0,d:0,z:0,f}; c.n++; c.t+=tn[i]; c.d+=zb[i]; c.z+=zz[i]; cnt.set(key,c); }
      if (n<COVER) continue; let best=null; for (const c of cnt.values()) if (!best||c.n>best.n) best=c;
      const i=y*W+x; mat[i]=(LOOK[r.anim]||{})[best.f.show]||best.f.show; tone[i]=clamp(best.t/best.n,0,4); dep[i]=best.d/best.n; zw[i]=best.z/best.n; prt[i]=best.f.pi; }
    // depth edges: where one part stands clear in front of another, the far one drops a tone
    const drop=new Uint8Array(N); for (let y=0;y<H;y++) for (let x=0;x<W;x++){ const i=y*W+x; if (!mat[i]) continue; for (const j of [x+1<W?i+1:-1,y+1<H?i+W:-1]){ if (j<0||!mat[j]||prt[i]===prt[j]) continue; if (Math.abs(dep[i]-dep[j])>EDGE) drop[dep[i]>dep[j]?i:j]=1; } }
    for (let i=0;i<N;i++) if (drop[i]) tone[i]=Math.max(0,Math.round(tone[i])-SP.edgeDrop);
    // the drawn lines, then the marks, then the eye
    const seen={}, note=(k,x,y)=>{ (seen[k]=seen[k]||[]).push([x,y]); };
    const line=(l,only)=>{ const a=projVert(l.a[0],l.a[1],l.a[2],B), b=projVert(l.b[0],l.b[1],l.b[2],B); let ax=a.sx-0.5,ay=a.sy-0.5,bx=b.sx-0.5,by=b.sy-0.5; const n=Math.max(1,Math.ceil(Math.max(Math.abs(bx-ax),Math.abs(by-ay))-0.05));
      let px=null; for (let t=0;t<=n;t++){ const u=t/n, x=Math.round(ax+(bx-ax)*u), y=Math.round(ay+(by-ay)*u); if (x<0||x>=W||y<0||y>=H) continue; const i=y*W+x, d=a.d+(b.d-a.d)*u-(l.bias||0);
        if (only && (!mat[i]||!only.includes(mat[i]))) continue; if (l.fill){ if (!mat[i]){ mat[i]=(LOOK[r.anim]||{})[l.mat]||l.mat; tone[i]=l.tone; dep[i]=d; zw[i]=a.zr+(b.zr-a.zr)*u; prt[i]=-3; } continue; } if (d>=dep[i]) continue;
        mat[i]=(LOOK[r.anim]||{})[l.mat]||l.mat; tone[i]=l.tone; dep[i]=d; zw[i]=a.zr+(b.zr-a.zr)*u; prt[i]=-2; lock[i]=1; note(l.part,x,y); } };
    const view=[0,-B.ce,B.se], vis=(n)=>{ const t=turn(n,B); return t[1]*view[1]+t[2]*view[2]; };
    for (const l of G.L.filter(l=>l.fill)) line(l);
    for (const l of G.L.filter(l=>/leg/.test(l.part))) line(l);
    for (const l of G.L.filter(l=>!l.fill&&!/leg/.test(l.part))) line(l);
    // the bill's shaded edge: where it stands free over the ground, one row of its darkest step goes under it (beside it, away from
    // the light, when it points up or down), or a yellow bill is lost on sand
    if (SP.billEdge&&seen.bill){ const q=seen.bill, X=q.map(p=>p[0]), Y=q.map(p=>p[1]), up=Math.max(...Y)-Math.min(...Y)>Math.max(...X)-Math.min(...X), e=[];
      for (const side of [up,!up]) if (!e.length&&(side===up||Math.max(...X)>Math.min(...X))) for (const [x,y] of q){ const i=y*W+x, j=side?i+1:i+W; if ((side?x+1<W:y+1<H)&&!mat[j]&&/bill/.test(mat[i])&&!e.some(k=>k[1]===j)) e.push([i,j]); }
      for (const [i,j] of e){ mat[j]=mat[i]; tone[j]=0; dep[j]=dep[i]; zw[j]=zw[i]; prt[j]=-2; lock[j]=1; } if (e.length===1) tone[e[0][0]]=0; }
    for (const m of G.marks) if (!m.nrm || vis(m.nrm)>(m.see||0.05)) line(m,m.only);
    for (const e of G.eyes){ if (vis(e.n)<=SP.HEAD.eyeSee || (r.waterZ!=null&&e.p[2]<r.waterZ)) continue; const v=projVert(e.p[0],e.p[1],e.p[2],B), x=Math.round(v.sx-0.5), y=Math.round(v.sy-0.5), i=y*W+x; if (x<0||x>=W||y<0||y>=H||!mat[i]||v.d-0.045>=dep[i]) continue;
      mat[i]='eye'; tone[i]=SP.HEAD.eyeTone; lock[i]=2; note('eye',x,y); }
    // crumbs: a bird is one piece; what hangs free of it goes
    { const seen=new Uint8Array(N), groups=[]; for (let i=0;i<N;i++){ if (!mat[i]||seen[i]) continue; const g=[i]; seen[i]=1; for (let k=0;k<g.length;k++){ const x=g[k]%W,y=(g[k]/W)|0; for (let dy=-1;dy<=1;dy++) for (let dx=-1;dx<=1;dx++){ const X=x+dx,Y=y+dy; if (X<0||Y<0||X>=W||Y>=H) continue; const j=Y*W+X; if (mat[j]&&!seen[j]){ seen[j]=1; g.push(j); } } } groups.push(g); } groups.sort((p,q)=>q.length-p.length); for (const g of groups.slice(1)) for (const i of g) mat[i]=null; }
    // to colours
    const rgba=new Uint8ClampedArray(N*4), pack=new Int32Array(N).fill(-1);
    const tint=(c,z)=>{ let a=255; if (r.waterZ!=null&&z<r.waterZ-0.004){ const dz=r.waterZ-z, m0=Math.min(0.72,0.30+dz*0.9), q=r.flat?Math.min(0.72,0.30+Math.round((m0-0.30)/FLAT_TONES.waterStep)*FLAT_TONES.waterStep):m0; c=c.map((v,i)=>v*(1-q)+WRGB[i]*q); a=dz>0.35?115:160; } return [Math.round(c[0]),Math.round(c[1]),Math.round(c[2]),a]; };
    const idx=new Int8Array(N); for (let y=0;y<H;y++) for (let x=0;x<W;x++){ const i=y*W+x; if (!mat[i]) continue; const t=tone[i], b=Math.floor(t); idx[i]=clamp(r.flat||lock[i]?Math.round(t):b+((t-b)>BAYER[x&3][y&3]?1:0),0,4); }
    const set=(i,c)=>{ rgba[i*4]=c[0];rgba[i*4+1]=c[1];rgba[i*4+2]=c[2];rgba[i*4+3]=c[3]; pack[i]=c[3]<<24|c[0]<<16|c[1]<<8|c[2]; };
    for (let i=0;i<N;i++) if (mat[i]) set(i,tint(hex2rgb(MATS[mat[i]].ramp[idx[i]]),zw[i]));
    if (r.outline) for (let y=0;y<H;y++) for (let x=0;x<W;x++){ const i=y*W+x; if (mat[i]) continue; for (const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const X=x+dx,Y=y+dy; if (X<0||X>=W||Y<0||Y>=H) continue; const j=Y*W+X; if (!mat[j]) continue;
      set(i,tint(hex2rgb(r.flat?MATS[mat[j]].ramp[Math.max(0,idx[j]-FLAT_TONES.rimStep)]:KEY),zw[j])); break; } }
    if (r.flat) clean(rgba,pack,lock);
    last={ seen, mat, prt, parts }; return rgba; }
  // no lone pixel, no checker cell: colour only, so the outline of {flat:false} is the outline of the flat picture
  function clean(rgba,pack,lock){
    const at=(x,y)=>(x<0||x>=W||y<0||y>=H)?-1:pack[y*W+x], cp=(i,j)=>{ for (let c=0;c<3;c++) rgba[i*4+c]=rgba[j*4+c]; const a=rgba[i*4+3]; pack[i]=a<<24|rgba[i*4]<<16|rgba[i*4+1]<<8|rgba[i*4+2]; };
    for (let pass=0;pass<FLAT_TONES.cleanPasses;pass++){ let ch=0;
      for (let y=0;y<H;y++) for (let x=0;x<W;x++){ const i=y*W+x, c=pack[i]; if (c===-1||lock[i]===2) continue;
        let twin=false; const near=new Map(); for (let dy=-1;dy<=1;dy++) for (let dx=-1;dx<=1;dx++){ if (!dx&&!dy) continue; const n=at(x+dx,y+dy); if (n===-1) continue; const j=(y+dy)*W+x+dx; if (n===c){ if (lock[j]!==2) twin=true; } else if (lock[j]!==2){ const e=near.get(n)||{n:0,j}; e.n+=((dx&&dy)?1:2)*(lock[j]&&SP.lineWeight||1); if (!lock[j]) e.n+=0.5; near.set(n,e); } }
        let chk=false; if (!lock[i]||pass>=2) for (const [dx,dy] of [[1,1],[-1,1],[1,-1],[-1,-1]]){ const a=at(x+dx,y+dy),b=at(x+dx,y),d=at(x,y+dy); if (a===c&&b!==-1&&b===d&&b!==c) chk=true; }
        // a small island of one tone (one or two pixels) is a dot at 1x too
        if (twin&&!chk&&!lock[i]){ let four=0; for (const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]) if (at(x+dx,y+dy)===c||at(x+dx,y+dy)===-1) four++; if (four===0&&pass<2) chk=true; }
        if ((twin&&!chk)||!near.size) continue; let best=null; for (const e of near.values()) if (!best||e.n>best.n) best=e; cp(i,best.j); lock[i]=0; ch++; }
      if (!ch&&pass>=2) break; } }
  function render(dir,opts){ return _paint(resolve(opts), A({},opts,{dir})); }
  function marksOf(dir,opts){ render(dir,opts); return last.seen; }   // which pixels the eye, throat, stripe... took in this picture
  function project(dir,p,elev){ const v=projVert(p[0],p[1],p[2],camBasis({dir,elev})); return { dx:v.sx-cx, dy:v.sy-cy }; }
  function anchors(dir,opts){ const r=resolve(opts), B=camBasis(A({},opts||{},{dir})), {anchors:An}=facesOf(r,B), out={};
    for (const k in An){ const v=projVert(An[k][0],An[k][1],An[k][2],B); out[k]={ dx:Math.round(v.sx-cx), dy:Math.round(v.sy-cy), z:+An[k][2].toFixed(3) }; } return out; }
  function sheetOrder(){ const o=[]; for (const a of AORDER) for (let f=0;f<ANIMS[a].n;f++) o.push({anim:a,f}); return o; }
  const dirOf=(h)=>mod(Math.round(h/(Math.PI/4)),8);

  // ---- gameplay sidecar -----------------------------------------------------------------------------
  function gameplayGeometry(){
    const STATES={}; for (const c of SP.CLIPS){ const e=A({ frames:c.n, ms:c.ms, v:0, vz:0, alt:[0,0], loop:!!c.loop }, c.motion); e.surface=c.surface; e.gull_fallback=c.gull; e.baked_z=POSE[c.id].map(p=>+(p.z*SC).toFixed(3)); STATES[c.id]=e; }
    const out={ schema:'hidden-harbours/creature-gameplay@1', rig:SP.file, exportSymbol:SP.global, units:'metres',
      frame:{ origin:'contact point under the body centre (rock, sand, perch top, water surface; the point straight below when airborne)', axes:'+x right wing, +y bill, +z up', scale_px_per_m:S, cell:[W,H], pivot:[cx,cy], dirs:8, dir0:'bill toward +y (N), 45deg steps CW' },
      authoring:'Generated by '+SP.global+'.gameplayGeometry() from the tables the picture uses. Do not hand-edit: birds/tools/build.cjs --write.',
      extractor_contract:'per section: rig export -> this sidecar -> absent section = the creature does not support the feature (not an error).',
      creature:SP.creature, STATES, TRANSITIONS:SP.TRANSITIONS };
    const pc=SP.anchorsAt||{}; for (const k of Object.keys(SP.SECTIONS)) out[k]=SP.SECTIONS[k];
    out.ANCHORS_PX={ note:'screen offsets from the pivot at dir 0 (bill toward N); '+SP.global+'.anchors(dir,{anim,frame}) for the rest' };
    for (const [k,q] of Object.entries(pc)) out.ANCHORS_PX[k]=anchors(0,q);
    if (out.PERCH) { const a=anchors(0,{anim:out.PERCH.anim||'perch'}); out.PERCH=A({},out.PERCH,{ feet_px:{ dir0:{ L:a.footL, R:a.footR } } }); }
    return out; }

  root[SP.global] = A({ W, H, pivot:{x:cx,y:cy}, KEY, WATER, KEYLINE_DEFAULT, FLAT_TONES, BODY, ANIMS, AORDER, MOTION, POSE, MATS, CLIPS:SP.CLIPS,
    defaultElev:DEFAULT_ELEV, resolve, render, anchors, project, sheetOrder, dirOf, gameplayGeometry, facesOf, camBasis, projVert, marksOf, layers:()=>last }, SP.exports||{});
})(typeof globalThis!=='undefined'?globalThis:window);
