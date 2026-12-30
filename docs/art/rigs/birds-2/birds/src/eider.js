/* COMMON EIDER iso rig (Somateria mollissima). Same turntable as the herring gull (45deg steps CW, elev 40, 32 px = 1 m), flat
   stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.60 m bill to tail, 0.95 m span.
   What names it at 1x: a big heavy sea duck, the drake white above and black below with a black cap on a white head and a long
   sloping bill; the hen a plain warm brown. They lie in rafts and dive one after another. The clips that end in _hen are the hen's:
   one sheet carries both, so a raft can be mixed. State names are the gull's where they fit.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.EiderIso. */
  const BODY={ label:'COMMON EIDER', length_m:0.60, wingspan_m:0.95, mass_kg:2.1, standZ:0.170, floatZ:0.020, draft:0.09 };
  const MATS={
    white: { ramp:['#8a9292','#b0b7b6','#d5dad8','#e8ecea','#f6f8f7'] },
    black: { ramp:['#07090b','#0c0f12','#13181c','#1b2126','#262e34'] },
    cap:   { ramp:['#07090b','#0c0f12','#13181c','#1b2126','#262e34'] },
    breast:{ ramp:['#93807a','#b39d95','#d3beb5','#e2d1c9','#eee1da'] },   // the drake's breast, a pale rose buff
    back:  { ramp:['#78858a','#98a5a9','#b4c0c2','#c9d3d3','#dde4e3'] },   // the white back, a cool step under the head
    green: { ramp:['#5c7a63','#7a9a80','#9ab89e','#b1cab4','#c8dbca'] },
    bill:  { ramp:['#4f5a48','#6c7a60','#8d9b7c','#a6b296','#bfc9b2'] },
    leg:   { ramp:['#4c4d24','#686a32','#878a44','#a0a35e','#b9bb7e'] },
    brown: { ramp:['#2c1e14','#3c2a1c','#503826','#614632','#735540'] },
    fawn:  { ramp:['#3f2d1f','#553d2b','#6e503a','#846349','#977559'] },   // the hen's head
    barred:{ ramp:['#22170f','#2f2016','#3f2c1e','#4d3727','#5c4432'] },
  };
  const HEN={ white:'fawn', black:'barred', cap:'brown', green:'brown', breast:'barred', back:'brown' };
  const N={ swim:{ hdy:0.062, hdz:0.098, na:0.7, ne:0.8, hp:-0.10 }, stand:{ hdy:0.070, hdz:0.120, na:0.7, ne:0.9, hp:-0.06 }, out:{ hdy:0.112, hdz:0.012, na:0.05, ne:0.0, hp:-0.10 }, tall:{ hdy:0.050, hdz:0.168, na:1.2, ne:1.3, hp:-0.02 }, low:{ hdy:0.115, hdz:0.060, na:0.4, ne:0.2, hp:-0.05 } };
  const W0={ waterZ:0 }, sw=(...o)=>mk({ f:1, pitch:0.02, z:0.020, tl:0.1, ta:0.12 },W0,N.swim,...o), ST=mk({ f:1, pitch:0.26, z:0.170, tl:0.1, ta:0.10, lm:1, fl:[0.012,0], fr:[-0.012,0] },N.stand), st=(...o)=>mk(ST,...o), AIR={ pitch:0.03, tl:0.35 };
  const DIVE=[[0,sw({ pitch:0.12, f:0.60, dh:0.30, eh:0.35, ph:0, ck:0.8, lk:0.8, hdz:0.090, hp:-0.3 })],[1,sw({ pitch:-0.40, z:0.030, f:0.50, dh:0.35, eh:0.35, ph:0, ck:0.8, lk:0.8, hdy:0.120, hdz:-0.050, na:-0.3, ne:-0.9, hp:-0.95, tl:0.5 })],[2,sw({ pitch:-0.90, z:0.000, f:0.55, dh:0.30, eh:0.30, ph:0, ck:0.8, lk:0.8, hdy:0.070, hdz:-0.100, na:-0.9, ne:-1.2, hp:-1.2, tl:0.7 })],[3,sw({ pitch:-1.20, z:-0.110, hdy:0.040, hdz:-0.090, na:-1.1, ne:-1.3, hp:-1.3, tl:0.8 })]];
  const UP=[[0,sw({ pitch:0.60, z:-0.150, hdz:0.115 })],[1,sw({ pitch:0.34, z:-0.050 })],[2,sw({ pitch:0.10, z:0.040, puff:0.6, tl:0.5 })]];
  const FLOATP=i=>sw({ hy:[0,0.40,0.10,-0.35][i], z:0.020+0.006*Math.sin(i/4*PI2) }), FLYP=i=>mk(AIR,N.out,flyBeat(i,0.72,0.020,{ sweep:0.05 }));
  const PREEN=i=>sw([{ hdy:0.075, hdz:0.045, na:0.7, ne:-0.7, hp:-1.0 },{ hdy:0.040, hdz:0.066, na:0.9, ne:-0.3, hp:-0.7, hy:1.5, dh:0.4 },{ hdy:0.036, hdz:0.048, na:0.9, ne:-0.5, hp:-0.9, hy:1.9, dh:0.6 }][i]);
  const SLEEPP=()=>sw({ hdy:-0.005, hdz:0.060, na:1.0, ne:2.2, hp:-0.15, hy:2.6, puff:0.5 });
  const CLIPS=[
    { id:'fly', n:8, ms:50, loop:1, surface:'air', gull:'fly', motion:{ v:9.0, vz:0, alt:[0.5,3], note:'low over the water in a line, head carried low, steady heavy beats' }, pose:FLYP },
    { id:'glide', n:2, ms:240, loop:1, surface:'air', gull:'glide', motion:{ v:8.0, vz:-0.6, alt:[0.3,2] }, pose:i=>mk(AIR,N.out,{ f:0, dh:0.08+0.03*i, eh:-0.02+0.03*i, ph:-0.16, sw:0.04, es:0.04, hs:0.30, tl:0.6, roll:i?-0.04:0.04 }) },
    { id:'dive', n:4, ms:115, surface:'water', gull:'peck', motion:{ v:0.8, vz:0, alt:[0,0], next:'surface', travel:0.3, ring_frame:3, note:'a short leap with half-open wings; then hidden for UNDER.spell_s; ring at f3' }, keys:DIVE },
    { id:'surface', n:3, ms:130, surface:'water', gull:'float', motion:{ v:0.2, vz:0, alt:[0,0], next:'float', travel:0.1, ring_frame:0, note:'pops up like a cork' }, keys:UP },
    { id:'splash', n:5, ms:115, surface:'water', gull:'splash', motion:{ v:2.5, vz:-0.5, alt:[0.3,0], next:'float', travel:1.2, ring_frame:2, note:'comes in low and ploughs to a stop on its breast; burst at f2' },
      keys:[[0,mk(W0,N.low,{ f:0, dh:0.50,eh:0.42,ph:0.25,sw:0,es:0,hs:0.3, wp:0.45, pitch:0.35, tl:1, lm:2, ha:0.7, z:0.27 })],[1,mk(W0,N.low,{ f:0, dh:-0.10,eh:-0.12,ph:-0.12,sw:-0.05,es:-0.05,hs:0.3, wp:0.35, pitch:0.35, tl:1, lm:2, ha:0.8, z:0.17 })],[2,mk(W0,N.low,{ f:0, dh:0.60,eh:0.52,ph:0.35,sw:0.05,es:-0.05,hs:0.45, pitch:0.22, tl:0.9, lm:2, ha:1.0, z:0.06 })],[3,sw({ f:0.55, dh:0.32,eh:0.38,ph:0.1,ck:0.8,lk:0.85, pitch:0.08, z:0.025, tl:0.4 })],[4,sw({ puff:0.6, tl:0.5, hdz:0.092 })]] },
    { id:'float', n:4, ms:460, loop:1, surface:'water', gull:'float', motion:{ v:0.35, vz:0, alt:[0,0], note:'rides the swell; looks about' }, pose:FLOATP },
    { id:'patter', n:4, ms:80, loop:1, surface:'water', gull:'takeoff', motion:{ v:3.0, vz:0.2, alt:[0,0.2], cycles:[3,5], next:'fly', ring_frame:0, note:'the run along the water: a heavy bird; a foot strikes on f0 and f2' },
      pose:i=>mk(W0,{ pitch:0.18, tl:0.6, lm:1, fl:[[0.05,-0.03,-0.13,-0.02][i],[0,0,0.05,0.06][i]], fr:[[-0.13,-0.02,0.05,-0.03][i],[0.05,0.06,0,0][i]] },N.low,beat([5,7,1,3][i],0.70,0.012,{ rise:0.16 }),{ z:0.125+0.014*(i%2) }) },
    { id:'stand', n:3, ms:640, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'on a ledge near the water' }, pose:i=>st({ hy:[0,0.50,-0.40][i] , hdz:[0.120,0.123,0.120][i] }) },
    { id:'walk', n:8, ms:95, loop:1, surface:'ground', gull:'walk', motion:{ v:0.25, vz:0, alt:[0,0], note:'a heavy roll' }, pose:i=>walk(ST,i,8,0.25,95,{ y0:0.0, lift:0.035, head:0.5, roll:0.13 }) },
    { id:'land', n:6, ms:110, surface:'ground', gull:'land', motion:{ v:1.6, vz:-0.9, alt:[0.5,0], next:'stand', travel:0.6 },
      keys:[[0,mk(N.low,{ f:0, dh:0.30,eh:0.22,ph:0.05,sw:0.05,es:0,hs:0.3, pitch:0.30, tl:1, lm:2, ha:0.4, z:0.50 })],[1,mk(N.low,{ f:0, dh:0.70,eh:0.60,ph:0.40,sw:0,es:-0.05,hs:0.3, wp:0.65, pitch:0.50, tl:1, lm:2, ha:0.45, z:0.40 })],[2,mk(N.low,{ f:0, dh:-0.15,eh:-0.18,ph:-0.12,sw:-0.08,es:-0.1,hs:0.3, wp:0.45, pitch:0.50, tl:1, lm:2, ha:0.4, z:0.30 })],[3,mk(N.low,{ f:0, dh:0.68,eh:0.62,ph:0.38,sw:0,es:-0.05,hs:0.45, wp:0.5, pitch:0.42, tl:0.8, lm:2, ha:0.2, z:0.22 })],[4,mk(ST,{ f:0.45, dh:0.42,eh:0.48,ph:0.15,ck:0.85, z:0.162 })],[5,mk(ST,{ dh:0.20, puff:0.6, tl:0.5 })]] },
    { id:'takeoff', n:4, ms:110, surface:'ground', gull:'takeoff', motion:{ v:2.5, vz:1.0, alt:[0,0.45], next:'fly', travel:1.1, note:'from a ledge; from the water it is patter' },
      keys:[[0,mk(ST,N.low,{ f:0.40, dh:0.50,eh:0.50,ph:0.2,sw:0.1,es:-0.15,hs:0.6, z:0.150, pitch:0.16 })],[1,mk(N.low,{ f:0, dh:0.75,eh:0.64,ph:0.55,sw:0.05,es:0,hs:0.2, pitch:0.30, tl:0.8, lm:2, ha:-0.1, z:0.225 })],[2,mk(N.low,{ f:0, dh:-0.05,eh:0,ph:0.15,sw:0,es:-0.05,hs:0.15, pitch:0.24, tl:0.7, lm:2, ha:-0.6, z:0.330 })],[3,mk(N.out,{ f:0, dh:-0.40,eh:-0.42,ph:-0.38,sw:0.05,es:-0.04,hs:0.20, pitch:0.14, tl:0.5, z:0.440 })]] },
    { id:'preen_float', n:3, ms:260, loop:1, surface:'water', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[4,8] }, pose:PREEN },
    { id:'stretch', n:3, ms:300, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0], next:'float', note:'rears up and flaps: the raft\'s flash of black and white' }, pose:i=>i===2?sw({ puff:0.7, tl:0.6, ta:0.3, hdz:0.115, pitch:0.14, f:0.85, dh:0.25, eh:0.25, ck:0.7, lk:0.75 }):mk(W0,N.stand,{ hdy:0.05, pitch:0.75+0.1*i, z:0.070+0.01*i, tl:0.9, ta:0.4, f:0, dh:i?0.10:0.72, eh:i?0:0.60, ph:i?-0.1:0.42, sw:0, es:0, hs:0.3, wp:0.55 }) },
    { id:'call', n:3, ms:240, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0], next:'float', note:'the drake throws his head back and coos (Early Spring)' }, keys:[[0,sw({ hdz:0.120, hp:0.10 })],[1,sw({ hdy:-0.020, hdz:0.115, na:1.4, ne:1.9, hp:0.85 })],[2,sw({ hdy:0.085, hdz:0.085, hp:-0.05, puff:0.4 })]] },
    { id:'sleep_float', n:1, ms:900, loop:1, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0] }, pose:SLEEPP },
    { id:'alert_float', n:1, ms:400, loop:1, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0], note:'the warning: heads up all through the raft; then they dive or patter' }, pose:()=>sw(N.tall) },
    { id:'alert', n:1, ms:400, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0] }, pose:()=>st(N.tall,{ pitch:0.36 }) },
    { id:'crouch', n:1, ms:220, surface:'ground', gull:'takeoff', motion:{ v:0, vz:0, alt:[0,0], next:'alarm' }, pose:()=>st(N.low,{ z:0.135, pitch:0.14, dh:0.5 }) },
    { id:'alarm', n:3, ms:85, surface:'ground', gull:'takeoff', motion:{ v:3.5, vz:1.5, alt:[0,0.45], next:'fly', travel:0.9, note:'the alarm take-off, from a ledge' },
      keys:[[0,mk(N.low,{ f:0, dh:0.90,eh:0.80,ph:0.72,sw:0,es:0,hs:0.2, pitch:0.55, tl:1, lm:2, ha:-0.1, z:0.205 })],[1,mk(N.low,{ f:0, dh:-0.02,eh:0.02,ph:0.18,sw:-0.05,es:-0.05,hs:0.15, wp:0.30, pitch:0.48, tl:1, lm:2, ha:-0.5, z:0.325 })],[2,mk(N.low,{ f:0, dh:-0.48,eh:-0.50,ph:-0.46,sw:0.05,es:-0.04,hs:0.2, pitch:0.32, tl:0.8, z:0.445 })]] },
    { id:'settle', n:2, ms:260, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0], next:'float' }, keys:[[0,sw({ hdy:0.055, hdz:0.134, na:0.95, ne:1.05 })],[1,sw({ puff:0.8, tl:0.5, hy:0.2, hdz:0.102 })]] },
    // ---- the hen ----
    { id:'float_hen', look:'hen', n:4, ms:460, loop:1, surface:'water', gull:'float', motion:{ v:0.35, vz:0, alt:[0,0] }, pose:FLOATP },
    { id:'dive_hen', look:'hen', n:4, ms:115, surface:'water', gull:'peck', motion:{ v:0.8, vz:0, alt:[0,0], next:'surface_hen', travel:0.3, ring_frame:3 }, keys:DIVE },
    { id:'surface_hen', look:'hen', n:3, ms:130, surface:'water', gull:'float', motion:{ v:0.2, vz:0, alt:[0,0], next:'float_hen', travel:0.1, ring_frame:0 }, keys:UP },
    { id:'fly_hen', look:'hen', n:8, ms:50, loop:1, surface:'air', gull:'fly', motion:{ v:9.0, vz:0, alt:[0.5,3] }, pose:FLYP },
    { id:'preen_hen', look:'hen', n:3, ms:260, loop:1, surface:'water', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[4,8] }, pose:PREEN },
    { id:'sleep_hen', look:'hen', n:1, ms:900, loop:1, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0] }, pose:SLEEPP },
    { id:'alert_hen', look:'hen', n:1, ms:400, loop:1, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0] }, pose:()=>sw(N.tall) },
    { id:'patter_hen', look:'hen', n:4, ms:80, loop:1, surface:'water', gull:'takeoff', motion:{ v:3.0, vz:0.2, alt:[0,0.2], cycles:[3,5], next:'fly_hen', ring_frame:0 },
      pose:i=>mk(W0,{ pitch:0.18, tl:0.6, lm:1, fl:[[0.05,-0.03,-0.13,-0.02][i],[0,0,0.05,0.06][i]], fr:[[-0.13,-0.02,0.05,-0.03][i],[0.05,0.06,0,0][i]] },N.low,beat([5,7,1,3][i],0.70,0.012,{ rise:0.16 }),{ z:0.125+0.014*(i%2) }) },
    { id:'splash_hen', look:'hen', n:3, ms:130, surface:'water', gull:'splash', motion:{ v:2.5, vz:-0.5, alt:[0.3,0], next:'float_hen', travel:0.9, ring_frame:1 },
      keys:[[0,mk(W0,N.low,{ f:0, dh:-0.10,eh:-0.12,ph:-0.12,sw:-0.05,es:-0.05,hs:0.3, wp:0.35, pitch:0.35, tl:1, lm:2, ha:0.8, z:0.17 })],[1,mk(W0,N.low,{ f:0, dh:0.60,eh:0.52,ph:0.35,sw:0.05,es:-0.05,hs:0.45, pitch:0.22, tl:0.9, lm:2, ha:1.0, z:0.06 })],[2,sw({ f:0.55, dh:0.32,eh:0.38,ph:0.1,ck:0.8,lk:0.85, pitch:0.08, z:0.025, tl:0.4 })]] },
  ];
  const SP={
    file:'eiderIsoRig.js', global:'EiderIso', cell:[40,56], pivotY:40, rest:'stand', BODY, MATS, CLIPS, LOOKS:{ hen:HEN }, edgeDrop:1, lineWeight:0.3,
    // white breast and back, black flanks, belly and stern
    TRUNK:{ nose:0.035, rump:0.03, st:[[0.130,0.052,0.044,-0.050],[0.080,0.083,0.068,-0.078],[0.005,0.096,0.078,-0.092],[-0.080,0.084,0.070,-0.078],[-0.145,0.054,0.050,-0.046],[-0.185,0.028,0.034,-0.018]], mat:(i,s)=> i===0?'breast':i===1?(s>0.55?'white':s>-0.35?'breast':'black'):i>=3?'black':s>0.3?'white':'black' },
    NECK:{ seg:4, r:t=>0.046-0.008*t, mat:(t,s)=>t>0.5?'white':'breast' },
    HEAD:{ root:[0,0.115,0.030], follow:0.4, front:0.200, r:0.048, l:1.35, w:0.84, mat:(i,s)=>s>0.28&&i<4?'cap':'white', eye:[0.016,0.012], eyeSee:9, eyeTone:2, tip:[0,0.115,-0.022],
      bill:(r)=>[{ a:[0.010,0.048,0.006],b:[0.010,0.108,-0.022],mat:'bill',tone:2 },{ a:[-0.010,0.048,0.006],b:[-0.010,0.108,-0.022],mat:'bill',tone:2 }],
      lines:[{ a:[0.040,-0.050,0.000],b:[0.034,-0.064,-0.024],n:[0.9,-0.4,0],mat:'green',tone:2,part:'green',bias:0.02,see:0.1,only:['white'] },{ a:[-0.040,-0.050,0.000],b:[-0.034,-0.064,-0.024],n:[-0.9,-0.4,0],mat:'green',tone:2,part:'green',bias:0.02,see:0.1,only:['white'] }] },
    WING:{ root:[0.058,0.050,0.042], arm:0.130, fore:0.155, hand:0.180, chord:[0.185,0.195,0.180,0.135,0.055], lead:0.32, covert:0.58, under:(i,j)=>i>=3||j===1?'black':'white', upper:(i,j)=>j===0&&i<2?'white':'black',
      shell:[[0.105,0.028,0.058,0.072,0.042,0.082,0.010],[0.045,0.010,0.086,0.092,0.058,0.102,0.000],[-0.040,0.006,0.084,0.092,0.054,0.100,-0.002],[-0.120,0.005,0.068,0.066,0.046,0.072,0.008],[-0.180,0.004,0.050,0.036,0.038,0.038,0.018],[-0.210,0.002,0.040,0.012,0.034,0.012,0.028]], shellMat:(i,j)=>i<3&&j<2&&!(i===0&&j===1)?'back':'black' },
    TAIL:{ y:-0.170, z:0.014, len:0.080, quads:(t)=>{ const w=0.026+0.036*t; return [{ p:[[-0.022,0],[0.022,0],[w,0.055],[-w,0.055]], mat:'black' },{ p:[[-w,0.055],[w,0.055],[0.010,0.080],[-0.010,0.080]], mat:'black' }]; } },
    LEG:{ hip:[0.036,-0.036,-0.055], up:0.062, low:0.064, track:0.040, foot:[0.050,0.050], web:1, tone:2 },
    creature:{ label:BODY.label, species_id_proposed:'bird.common_eider', length_m:0.60, wingspan_m:0.95, mass_kg:2.1, body_centre_z:{ stand:0.170, float:0.020 }, draft_m:0.09, footprint_m:{ stand:[0.20,0.30], wings_open:[0.95,0.42] } },
    TRANSITIONS:[['fly','glide'],['glide','fly'],['fly','splash'],['glide','splash'],['splash','float'],['float','dive'],['dive','surface'],['surface','float'],['float','preen_float'],['preen_float','float'],['float','stretch'],['stretch','float'],['float','call'],['call','float'],['float','sleep_float'],['sleep_float','float'],['float','patter'],['patter','fly'],
      ['fly','land'],['glide','land'],['land','stand'],['stand','walk'],['walk','stand'],['stand','takeoff'],['takeoff','fly'],['stand','float'],['float','stand'],['float','alert_float'],['preen_float','alert_float'],['sleep_float','alert_float'],['alert_float','settle'],['settle','float'],['alert_float','dive'],['alert_float','patter'],
      ['stand','alert'],['walk','alert'],['alert','stand'],['alert','crouch'],['crouch','alarm'],['alarm','fly'],['float_hen','dive_hen'],['dive_hen','surface_hen'],['surface_hen','float_hen'],['float_hen','preen_hen'],['preen_hen','float_hen'],['float_hen','sleep_hen'],['sleep_hen','float_hen'],['float_hen','alert_hen'],['alert_hen','float_hen'],['alert_hen','dive_hen'],['alert_hen','patter_hen'],['float_hen','patter_hen'],['patter_hen','fly_hen'],['fly_hen','splash_hen'],['splash_hen','float_hen']],
    anchorsAt:{ stand:{anim:'stand'}, float:{anim:'float'} }, SECTIONS:__SECTIONS__,
  };
