/* GREAT BLUE HERON iso rig (Ardea herodias), second drawing. Same turntable as the herring gull (45deg steps CW, elev 40,
   32 px = 1 m), flat stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 1.17 m bill to tail, 1.83 m span, about 1.1 m tall.
   What names it at 1x: a tall grey bird on long legs, a pale S neck, a black stripe over the eye, a yellow dagger, and in the air a
   blue-grey wing with dark flight feathers, the neck folded and the legs trailing. The old state names keep their order.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.HeronIso. */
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
    SECTIONS:__SECTIONS__,
  };
