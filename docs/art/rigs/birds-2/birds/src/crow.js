/* AMERICAN CROW iso rig (Corvus brachyrhynchos). Same turntable as the herring gull (45deg steps CW, elev 40, 32 px = 1 m), flat
   stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.45 m bill to tail, 0.93 m span.
   What names it at 1x: all black, level on longish legs, a thick straight bill, a square fan of a tail, a swaggering walk; and that it
   carries a mussel up and lets it fall on the stones. State names are the gull's where they fit.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.CrowIso. */
  const BODY={ label:'AMERICAN CROW', length_m:0.45, wingspan_m:0.93, mass_kg:0.45, standZ:0.185 };
  const MATS={
    black: { ramp:['#08080c','#0d0e13','#15161d','#1e2029','#2a2d39'] },   // a cold black with a violet gloss
    back:  { ramp:['#17191f','#20232b','#2b2f39','#373c48','#444a58'] },   // the light side: back and shoulders catch the sky
    head:  { ramp:['#0f1116','#171a21','#21252e','#2c313c','#393f4c'] },
    eye:   { ramp:['#5f6672','#7d8592','#a0a8b5','#bcc4ce','#d5dbe2'] },   // a glint: the eye itself is as dark as the bird
    flight:{ ramp:['#050508','#090a0e','#0f1015','#16171e','#1d1f28'] },   // flight feathers and tail: a step darker, so the wing has a shape
    bill:  { ramp:['#0a0b0d','#121417','#1c1f23','#2a2e33','#3a4046'] },
    leg:   { ramp:['#08080c','#0d0e13','#15161d','#1e2029','#2a2d39'] },
    fish:  { ramp:['#2f3f5e','#46597c','#64799e','#8a9cbc','#b3c0d6'] },    // the mussel: blue shell
  };
  const N={ out:{ hdy:0.080, hdz:0.010, na:0.1, ne:0.05, hp:-0.06 }, stand:{ hdy:0.056, hdz:0.070, na:0.7, ne:0.7, hp:-0.04 }, tall:{ hdy:0.044, hdz:0.098, na:1.1, ne:1.1, hp:0.04 }, low:{ hdy:0.082, hdz:0.034, na:0.4, ne:0.2, hp:-0.06 } };
  const ST=mk({ f:1, pitch:0.24, z:0.185, tl:0.1, ta:0.08, lm:1, fl:[0.018,0], fr:[-0.006,0] },N.stand), st=(...o)=>mk(ST,...o), AIR={ pitch:0.04, tl:0.45 };
  const CLIPS=[
    { id:'fly', n:8, ms:80, loop:1, surface:'air', gull:'fly', motion:{ v:7.5, vz:0, alt:[4,12], note:'rowing: steady, even, never in a hurry' }, pose:i=>mk(AIR,N.out,flyBeat(i,0.82,0.030)) },
    { id:'glide', n:2, ms:300, loop:1, surface:'air', gull:'glide', motion:{ v:7.0, vz:-0.6, alt:[2,10] }, pose:i=>mk(AIR,N.out,{ f:0, dh:0.15+0.03*i, eh:0.08+0.03*i, ph:0.04, sw:0.0, es:0.0, hs:0.12, tl:0.8, roll:i?-0.04:0.04 }) },
    { id:'land', n:6, ms:105, surface:'ground', gull:'land', motion:{ v:1.6, vz:-0.9, alt:[0.5,0], next:'stand', travel:0.5 },
      keys:[[0,mk(N.low,{ f:0, dh:0.30,eh:0.25,ph:0.1,sw:0,es:0,hs:0.15, pitch:0.30, tl:1, lm:2, ha:0.35, z:0.48 })],[1,mk(N.low,{ f:0, dh:0.72,eh:0.62,ph:0.42,sw:-0.05,es:-0.05,hs:0.2, wp:0.65, pitch:0.45, tl:1, lm:2, ha:0.4, z:0.385 })],[2,mk(N.low,{ f:0, dh:-0.15,eh:-0.18,ph:-0.1,sw:-0.1,es:-0.1,hs:0.2, wp:0.45, pitch:0.48, tl:1, lm:2, ha:0.35, z:0.295 })],[3,mk(N.low,{ f:0, dh:0.70,eh:0.64,ph:0.4,sw:0,es:-0.05,hs:0.35, wp:0.5, pitch:0.40, tl:0.8, lm:2, ha:0.2, z:0.230 })],[4,mk(ST,{ f:0.45, dh:0.45,eh:0.50,ph:0.15,ck:0.85, z:0.178 })],[5,mk(ST,{ dh:0.18, puff:0.6, tl:0.5 })]] },
    { id:'stand', n:4, ms:480, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'never quite still: head to one side, then the other' }, pose:i=>st({ hy:[0,0.65,0.20,-0.60][i], hdz:[0.070,0.074,0.070,0.074][i] }) },
    { id:'walk', n:8, ms:85, loop:1, surface:'ground', gull:'walk', motion:{ v:0.42, vz:0, alt:[0,0], note:'a swagger, shoulders rolling, head nodding' }, pose:i=>walk(st({ pitch:0.20 }),i,8,0.42,85,{ y0:0.006, lift:0.052, head:0.75, roll:0.10 }) },
    { id:'perch', n:2, ms:560, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], note:'pile, wreck, ridge' }, pose:i=>st({ pitch:0.42, fl:[0.004,0], fr:[0.004,0], hy:i?-0.5:0.4, hdz:0.062 }) },
    { id:'takeoff', n:4, ms:105, surface:'ground', gull:'takeoff', motion:{ v:2.5, vz:1.0, alt:[0,0.45], next:'fly', travel:0.9, note:'a hop and away' },
      keys:[[0,mk(ST,N.low,{ f:0.42, dh:0.50,eh:0.50,ph:0.25, z:0.155, pitch:0.22 })],[1,mk(N.low,{ f:0, dh:0.80,eh:0.70,ph:0.62,sw:0,es:0,hs:0.12, pitch:0.34, tl:0.9, lm:2, ha:-0.1, z:0.245 })],[2,mk(N.low,{ f:0, dh:-0.04,eh:0,ph:0.18,sw:0,es:-0.05,hs:0.1, pitch:0.26, tl:0.8, lm:2, ha:-0.6, z:0.350 })],[3,mk(N.out,{ f:0, dh:-0.44,eh:-0.46,ph:-0.42,sw:0.02,es:-0.04,hs:0.14, pitch:0.14, tl:0.6, z:0.455 })]] },
    { id:'peck', n:3, ms:150, loop:1, surface:'ground', gull:'peck', motion:{ v:0, vz:0, alt:[0,0], cycles:[2,6], note:'on the ground: turns a stone, hammers a shell' }, pose:i=>st([{ hdy:0.090, hdz:0.020, na:0.4, ne:-0.2, hp:-0.6 },{ hdy:0.105, hdz:-0.045, na:0.0, ne:-0.8, hp:-0.95, pitch:0.08 },{ hdy:0.108, hdz:-0.092, na:-0.3, ne:-1.0, hp:-1.2, pitch:-0.04 }][i]) },
    { id:'pick', n:3, ms:260, surface:'ground', gull:'peck', motion:{ v:0, vz:0, alt:[0,0], next:'lift', note:'has a mussel out of the bed and holds it up' }, keys:[[0,st({ hdy:0.108, hdz:-0.092, na:-0.3, ne:-1.0, hp:-1.2, pitch:-0.04 })],[1,st({ fish:1, hdy:0.090, hdz:0.030, na:0.4, ne:0.1, hp:-0.3 })],[2,mk(ST,N.low,{ fish:1, dh:0.6, z:0.165, pitch:0.20 })]] },
    { id:'lift', n:3, ms:115, surface:'ground', gull:'takeoff', motion:{ v:1.5, vz:1.0, alt:[0,0.35], next:'carry', travel:0.5, note:'takeoff with the mussel in the bill' },
      keys:[[0,mk(ST,N.low,{ fish:1, f:0.40, dh:0.55,eh:0.55,ph:0.25, z:0.170, pitch:0.26 })],[1,mk(N.low,{ fish:1, f:0, dh:0.80,eh:0.70,ph:0.62,sw:0,es:0,hs:0.12, pitch:0.38, tl:0.9, lm:2, ha:-0.1, z:0.255 })],[2,mk(N.low,{ fish:1, f:0, dh:-0.42,eh:-0.44,ph:-0.40,sw:0,es:-0.05,hs:0.12, pitch:0.32, tl:0.8, lm:2, ha:-0.6, z:0.350 })]] },
    { id:'carry', n:8, ms:75, loop:1, surface:'air', gull:'fly', motion:{ v:3.0, vz:1.0, alt:[0,5], note:'THE PICTURE: labours up with the mussel' }, pose:i=>mk({ pitch:0.26, tl:0.7 },N.out,flyBeat(i,0.95,0.030),{ fish:1, hp:0 }) },
    { id:'drop', n:3, ms:170, surface:'air', gull:'glide', motion:{ v:0.5, vz:0, alt:[5,5], next:'glide', note:'opens the bill at the top and looks down after it (the falling shell is the page\'s)' }, keys:[[0,mk(N.out,{ fish:1, f:0, pitch:0.34, dh:0.55,eh:0.48,ph:0.35,sw:0,es:0,hs:0.12, tl:1, hp:-0.35 })],[1,mk(N.low,{ f:0, pitch:0.26, dh:0.20,eh:0.18,ph:0.2,sw:0,es:0,hs:0.12, tl:1, hp:-0.85, hdz:0.012 })],[2,mk(N.low,{ f:0, pitch:0.12, dh:0.28,eh:0.20,ph:0.10,sw:0,es:0,hs:0.12, tl:0.9, hp:-0.65, hdz:0.010 })]] },
    { id:'preen', n:3, ms:240, loop:1, surface:'ground', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[3,7] }, pose:i=>st([{ hdy:0.068, hdz:0.020, na:0.6, ne:-0.7, hp:-1.0 },{ hdy:0.030, hdz:0.045, na:0.9, ne:-0.3, hp:-0.7, hy:1.5, dh:0.25 },{ hdy:0.028, hdz:0.028, na:0.9, ne:-0.4, hp:-0.8, hy:1.9, dh:0.40 }][i]) },
    { id:'call', n:3, ms:200, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand', note:'bows into each caw, tail fanned' }, keys:[[0,st({ hdy:0.050, hdz:0.086, hp:0.15 })],[1,st({ pitch:0.02, hdy:0.098, hdz:0.036, na:0.3, ne:0.1, hp:0.10, tl:0.9, dh:0.25 })],[2,st({ pitch:0.12, hdy:0.082, hdz:0.054, hp:0.05, tl:0.5 })]] },
    { id:'alert', n:1, ms:380, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'the warning: drawn up, slim' }, pose:()=>st(N.tall,{ pitch:0.42 }) },
    { id:'crouch', n:1, ms:190, surface:'ground', gull:'takeoff', motion:{ v:0, vz:0, alt:[0,0], next:'alarm' }, pose:()=>st(N.low,{ z:0.148, pitch:0.16, dh:0.35 }) },
    { id:'alarm', n:3, ms:80, surface:'ground', gull:'takeoff', motion:{ v:3.5, vz:1.5, alt:[0,0.45], next:'fly', travel:0.8 },
      keys:[[0,mk(N.low,{ f:0, dh:0.92,eh:0.84,ph:0.76,sw:0,es:0,hs:0.1, pitch:0.50, tl:0.9, lm:2, ha:-0.1, z:0.225 })],[1,mk(N.low,{ f:0, dh:0,eh:0.02,ph:0.2,sw:-0.05,es:-0.05,hs:0.1, wp:0.28, pitch:0.45, tl:0.9, lm:2, ha:-0.5, z:0.345 })],[2,mk(N.low,{ f:0, dh:-0.52,eh:-0.54,ph:-0.5,sw:0.02,es:-0.04,hs:0.15, pitch:0.30, tl:0.7, z:0.465 })]] },
    { id:'settle', n:2, ms:240, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand' }, keys:[[0,st({ hdz:0.084, na:0.9, ne:0.9, pitch:0.32 })],[1,st({ puff:1, hy:0.2 })]] },
    { id:'sleep', n:1, ms:900, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0] }, pose:()=>st({ pitch:0.40, z:0.160, hdy:0.004, hdz:0.050, na:0.9, ne:2.1, hp:-0.2, hy:2.5, puff:0.6 }) },
  ];
  const SP={
    file:'crowIsoRig.js', global:'CrowIso', cell:[40,64], pivotY:44, rest:'stand', BODY, MATS, CLIPS, edgeDrop:1,
    TRUNK:{ nose:0.022, rump:0.03, st:[[0.105,0.034,0.034,-0.036],[0.065,0.054,0.050,-0.056],[0.000,0.060,0.054,-0.062],[-0.060,0.048,0.046,-0.048],[-0.115,0.026,0.030,-0.022]], mat:(i,s)=>s>0.3&&i>0?'back':'black' },
    NECK:{ seg:4, r:t=>0.040-0.006*t, mat:t=>t>0.6?'head':'black' },
    HEAD:{ root:[0,0.092,0.020], follow:0.4, r:0.041, l:1.25, w:0.92, front:0.130, mat:()=>'head', eye:[0.014,0.008], eyeSee:0.30, eyeTone:2, tip:[0,0.106,-0.010], bill:()=>[{ a:[0,0.046,0.004],b:[0,0.108,-0.006],mat:'bill',tone:3 },{ a:[0,0.046,-0.014],b:[0,0.088,-0.014],mat:'bill',tone:3 }], lines:[] },
    WING:{ root:[0.040,0.048,0.032], arm:0.120, fore:0.140, hand:0.165, chord:[0.150,0.155,0.145,0.120,0.055], lead:0.32, covert:0.5, under:(i,j)=>j===1||i===3?'flight':'black', upper:(i,j)=>j===1||i===3?'flight':'back',
      shell:[[0.090,0.018,0.044,0.050,0.028,0.056,0.000],[0.040,0.008,0.060,0.062,0.036,0.068,-0.014],[-0.030,0.005,0.058,0.060,0.034,0.066,-0.016],[-0.100,0.004,0.044,0.042,0.030,0.046,-0.004],[-0.170,0.003,0.030,0.020,0.024,0.022,0.006],[-0.200,0.002,0.024,0.008,0.020,0.008,0.012]], shellMat:(i,j)=>i>=3||j===3?'flight':j<2?'back':'black' },
    TAIL:{ y:-0.100, z:0.008, len:0.130, quads:(t)=>{ const w=0.024+0.046*t; return [{ p:[[-0.020,0],[0.020,0],[w,0.115],[-w,0.115]], mat:'flight' },{ p:[[-w,0.115],[w,0.115],[w*0.7,0.130],[-w*0.7,0.130]], mat:'flight' }]; } },
    LEG:{ hip:[0.024,-0.020,-0.040], up:0.075, low:0.078, track:0.028, foot:[0.036,0.03], tone:2, thigh:'black' }, fish:0.055,
    creature:{ label:BODY.label, species_id_proposed:'bird.american_crow', length_m:0.45, wingspan_m:0.93, mass_kg:0.45, body_centre_z:{ stand:0.185, perch:0.185 }, footprint_m:{ stand:[0.12,0.24], wings_open:[0.93,0.35] } },
    TRANSITIONS:[['fly','glide'],['glide','fly'],['fly','land'],['glide','land'],['land','stand'],['land','perch'],['stand','walk'],['walk','stand'],['stand','peck'],['peck','stand'],['peck','pick'],['pick','lift'],['lift','carry'],['takeoff','fly'],['carry','drop'],['drop','glide'],['stand','preen'],['preen','stand'],['stand','call'],['call','stand'],['stand','perch'],['perch','stand'],['perch','sleep'],['sleep','perch'],['stand','takeoff'],['perch','takeoff'],
      ['stand','alert'],['walk','alert'],['peck','alert'],['preen','alert'],['perch','alert'],['sleep','alert'],['pick','alert'],['alert','settle'],['settle','stand'],['alert','crouch'],['crouch','alarm'],['alarm','fly']],
    anchorsAt:{ stand:{anim:'stand'}, perch:{anim:'perch'} }, SECTIONS:__SECTIONS__,
  };
