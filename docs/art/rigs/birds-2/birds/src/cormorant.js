/* DOUBLE-CRESTED CORMORANT iso rig (Nannopterum auritum), second drawing. Same turntable as the herring gull (45deg steps CW,
   elev 40, 32 px = 1 m), flat stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.82 m bill to tail, 1.20 m span.
   What names it at 1x: a black bird that stands up like a bottle, a long S neck, a hooked bill held a little high, an orange throat,
   a stiff tail on the rock, and wings hung out to dry. The old drawing's state names keep their order; new states follow them.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.CormorantIso. */
  const BODY = { label:'DOUBLE-CRESTED CORMORANT', length_m:0.82, wingspan_m:1.20, mass_kg:1.7, standZ:0.232, perchZ:0.232, floatZ:-0.020, draft:0.10 };
  const MATS = {
    black: { ramp:['#07090c','#0c1013','#12181c','#1a2227','#253036'] },
    bronze:{ ramp:['#0a0b0c','#0f1112','#17191a','#212424','#2e3130'] },   // the back and the wing coverts: a warmer black, not a brown
    gular: { ramp:['#7d4312','#b0641c','#e0892b','#ec9f42','#f5b863'] },
    bill:  { ramp:['#4a483d','#6b6858','#8f8b77','#a6a28f','#bcb9a8'] },
    leg:   { ramp:['#07090c','#0c1013','#13191c','#1a2227','#253036'] },
    eye:   { ramp:['#17524d','#1f6f68','#2a8d83','#46c4b6','#6fd6ca'] },
    fish:  { ramp:['#5d6b73','#8795a0','#b3c0c8','#d5dfe4','#eef3f5'] },
  };
  const FOLDW={ f:1 }, W0={ waterZ:0 };
  // necks: where the head is, measured from the root of the neck
  const N = { out:{ hdy:0.185, hdz:0.030, na:0.10, ne:0.05, hp:0.02 }, up:{ hdy:0.030, hdz:0.205, na:0.75, ne:1.05, hp:0.30 }, stand:{ hdy:0.050, hdz:0.200, na:0.80, ne:0.70, hp:0.16 },
    perch:{ hdy:0.055, hdz:0.160, na:0.55, ne:0.55, hp:0.12 }, tall:{ hdy:0.030, hdz:0.245, na:1.25, ne:1.35, hp:0.22 }, low:{ hdy:0.125, hdz:0.105, na:0.45, ne:0.35, hp:0.0 } };
  const SIT = { pitch:1.14, z:0.232, ta:0.92, tl:0.15, lm:1, fl:[-0.010,0], fr:[-0.030,0] };
  const DRY = { f:0, wp:1.57, sw:-0.55, es:0.22, hs:0.80, dh:0.42, eh:0.30, ph:0.30, ck:1, lk:0.98 };
  const st = (o)=>mk(FOLDW,SIT,N.stand,o), sw = (o)=>mk(FOLDW,W0,{ pitch:0.06, z:-0.008, tl:0.1, ta:0.02 },N.up,o);
  const CLIPS = [
    { id:'fly', n:8, ms:65, loop:1, surface:'air', gull:'fly', motion:{ v:8.5, vz:0, alt:[0.5,4], note:'low and straight, neck out, quick even beats; never wheels or soars' },
      pose:i=>mk({ pitch:0.05, tl:0.35 },N.out,flyBeat(i,0.86,0.030)) },
    { id:'glide', n:2, ms:300, loop:1, surface:'air', gull:'glide', motion:{ v:7.5, vz:-0.6, alt:[0.3,3], note:'a short flat glide on the way in' },
      pose:i=>mk({ pitch:0.04, tl:0.5, f:0, dh:0.10+0.03*i, eh:0.06+0.03*i, ph:-0.04, sw:0.06, es:0.02, hs:0.18, roll:i?-0.03:0.03, z:0.004*i },N.out) },
    { id:'dive', n:5, ms:110, surface:'water', gull:'peck', motion:{ v:1.2, vz:0, alt:[0,0], next:'surface', travel:0.5, ring_frame:4, note:'from floating: a small leap, bill first, tail last. The bird is then hidden for UNDER.spell_s and moved; surface plays there. f4: the water closes over the tail; ring from splashRig.js at the pivot' },
      keys:[[0,sw({ pitch:0.16, z:0.000, hdy:0.05, hdz:0.200, hp:0.05 })],[1,sw({ pitch:-0.14, z:0.050, hdy:0.17, hdz:0.05, na:0.45, ne:-0.75, hp:-0.85, tl:0.3 })],[2,sw({ pitch:-0.62, z:0.030, hdy:0.14, hdz:-0.10, na:-0.2, ne:-0.95, hp:-1.0, tl:0.4 })],[3,sw({ pitch:-1.05, z:-0.060, hdy:0.08, hdz:-0.17, na:-0.9, ne:-1.2, hp:-1.2, tl:0.6 })],[4,sw({ pitch:-1.25, z:-0.165, hdy:0.03, hdz:-0.11, na:-1.2, ne:-1.3, hp:-1.3, tl:0.5 })]] },
    { id:'surface', n:4, ms:130, surface:'water', gull:'float', motion:{ v:0.4, vz:0, alt:[0,0], next:'float', travel:0.2, ring_frame:0, note:'neck first, like a stick, then the back; ring at f0' },
      keys:[[0,sw({ pitch:0.55, z:-0.215, hdy:0.05, hdz:0.215, hp:0.35 })],[1,sw({ pitch:0.34, z:-0.120 })],[2,sw({ pitch:0.16, z:-0.050 })],[3,sw({ hy:-0.25 })]] },
    { id:'splash', n:4, ms:120, surface:'water', gull:'splash', motion:{ v:2.0, vz:0, alt:[0,0], next:'float', travel:0.9, ring_frame:1, note:'water landing: feet first, skis, settles; burst from splashRig.js at f1' },
      keys:[[0,mk({ f:0, dh:0.55,eh:0.45,ph:0.30,sw:-0.10,es:-0.05,hs:0.15, pitch:0.55, tl:1, lm:2, ha:0.75, he:1, z:0.24 },W0,N.low)],[1,mk({ f:0, dh:0.70,eh:0.62,ph:0.35,sw:-0.05,es:-0.05,hs:0.3, pitch:0.42, tl:0.9, lm:2, ha:1.0, z:0.10 },W0,N.low,{hdz:0.14})],[2,mk({ f:0.62, dh:0.35,eh:0.45,ph:0.0,sw:0.2,es:-0.2,hs:0.7,ck:0.8, pitch:0.18, tl:0.4, z:0.0 },W0,N.up,{hdy:0.07,hdz:0.18})],[3,sw({})]] },
    { id:'float', n:4, ms:480, loop:1, surface:'water', gull:'float', motion:{ v:0.35, vz:0, alt:[0,0], note:'swims low, only back and neck out, bill tilted up; looks about' },
      pose:i=>sw({ z:-0.008+0.006*Math.sin(i/4*PI2), hy:[0,0.42,0.12,-0.38][i], hdz:0.205+0.004*(i%2) }) },
    { id:'patter', n:4, ms:80, loop:1, surface:'water', gull:'takeoff', motion:{ v:3.0, vz:0.2, alt:[0,0.2], cycles:[3,5], next:'fly', ring_frame:0, note:'the run along the water: wings beat twice a cycle, a foot strikes on f0 (left) and f2 (right); smallest burst at each' },
      pose:i=>{ const b=beat([5,7,1,3][i],0.72,0.012,{rise:0.14}); return mk(W0,{ pitch:0.24, tl:0.5, lm:1, fl:[[0.05,-0.03,-0.13,-0.02][i],[0,0.0,0.07,0.09][i]], fr:[[-0.13,-0.02,0.05,-0.03][i],[0.07,0.09,0,0.0][i]] },N.out,{hdz:0.07,na:0.3},b,{ z:0.150+0.018*(i%2) }); } },
    { id:'land', n:7, ms:115, surface:'ground', gull:'land', motion:{ v:1.6, vz:-0.9, alt:[0.6,0], next:'stand', travel:0.6, note:'reach, two back-beats, touch at f4, fold, shake' },
      keys:[[0,mk({ f:0, dh:0.30,eh:0.25,ph:0.10,sw:0,es:-0.05,hs:0.2, pitch:0.35, tl:1, lm:2, ha:0.55, he:1, z:0.62 },N.low)],[1,mk({ f:0, dh:0.72,eh:0.62,ph:0.42,sw:-0.10,es:-0.1,hs:0.2, wp:0.75, pitch:0.55, tl:1, lm:2, ha:0.5, z:0.52 },N.low)],[2,mk({ f:0, dh:-0.30,eh:-0.32,ph:-0.20,sw:-0.25,es:-0.2,hs:0.25, wp:0.85, pitch:0.68, tl:1, lm:2, ha:0.4, z:0.42 },N.low)],[3,mk({ f:0, dh:0.66,eh:0.62,ph:0.35,sw:-0.05,es:-0.1,hs:0.45, wp:0.85, pitch:0.75, tl:0.8, ta:0.2, lm:2, ha:0.25, z:0.31 },N.low,{hdz:0.13})],[4,mk(SIT,N.stand,{ f:0.45, dh:0.40,eh:0.55,ph:0.1,sw:0,es:-0.2,hs:0.6,ck:0.85, z:0.215, pitch:0.80, ta:0.6 })],[5,mk(SIT,N.stand,{ f:0.85, dh:0.22,eh:0.35,ph:-0.1,ck:0.62, lk:0.86, pitch:1.06 })],[6,st({ puff:0.6, hy:0.18, hdz:0.180, z:0.223 })]] },
    { id:'stand', n:4, ms:620, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'upright, propped on its tail; looks slowly about' },
      pose:i=>st({ hy:[0,0.55,0.15,-0.50][i], hdz:[0.200,0.206,0.200,0.204][i] }) },
    { id:'dry', n:5, ms:420, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], cycles:[10,43], note:'THE PICTURE: wings hung out, slow fanning; from stand and perch only' },
      pose:i=>{ const s=Math.sin(i/5*PI2), c=Math.cos(i/5*PI2); return mk(SIT,N.stand,DRY,{ tl:0.6, hy:0.35*s, hdz:0.200, sw:DRY.sw+0.07*c, es:DRY.es+0.05*c, hs:DRY.hs+0.12*s, dh:DRY.dh+0.05*s }); } },
    { id:'perch', n:3, ms:640, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], note:'the pivot is the perch top (pile, buoy, ledge lip)' },
      pose:i=>mk(FOLDW,SIT,N.perch,{ z:0.232, pitch:1.05, ta:0.50, hy:[0.2,-0.35,0.0][i], hdz:[0.160,0.164,0.168][i], fl:[-0.012,0], fr:[-0.012,0] }) },
    { id:'takeoff', n:4, ms:130, surface:'ground', gull:'takeoff', motion:{ v:2.5, vz:1.0, alt:[0,0.5], next:'fly', travel:1.3, note:'the calm lift from rock or perch: leans, opens, one deep beat, away low' },
      keys:[[0,mk(SIT,N.low,{ f:0.45, dh:0.40,eh:0.45,ph:0.15,sw:0.1,es:-0.2,hs:0.6,ck:0.85, pitch:0.55, ta:0.35, z:0.195, tl:0.3 })],[1,mk({ f:0, dh:0.80,eh:0.68,ph:0.62,sw:0,es:0,hs:0.12, pitch:0.36, tl:0.8, lm:1, fl:[-0.05,0], fr:[-0.05,0], z:0.245 },N.low,{hdy:0.15,hdz:0.08})],[2,mk({ f:0, dh:-0.05,eh:0.0,ph:0.12,sw:-0.05,es:-0.08,hs:0.05, pitch:0.26, tl:0.7, lm:2, ha:-0.6, he:0.9, z:0.37 },N.out,{hdz:0.06})],[3,mk({ f:0, dh:-0.44,eh:-0.46,ph:-0.42,sw:0,es:-0.05,hs:0.12, pitch:0.14, tl:0.5, lm:3, z:0.50 },N.out)]] },
    // ---- new states ----
    { id:'walk', n:8, ms:105, loop:1, surface:'ground', gull:'walk', motion:{ v:0.28, vz:0, alt:[0,0], note:'an upright waddle, rolling from foot to foot' },
      pose:i=>walk(st({ pitch:1.04, ta:0.80, z:0.229 }),i,8,0.28,105,{ y0:-0.020, lift:0.040, head:0.55, roll:0.10 }) },
    { id:'alert', n:2, ms:420, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'the warning: neck straight up, thin, bill level' },
      pose:i=>st({ hdy:N.tall.hdy, hdz:N.tall.hdz-0.004*i, na:1.25, ne:1.35, hp:0.12, pitch:1.22, hy:i?0.30:-0.16, z:0.225 }) },
    { id:'crouch', n:1, ms:260, surface:'ground', gull:'takeoff', motion:{ v:0, vz:0, alt:[0,0], next:'alarm', note:'leans out and loosens the wings: it is about to go' },
      pose:i=>mk(SIT,N.low,FOLDW,{ pitch:0.52, ta:0.34, z:0.190, dh:0.7, hdy:0.135, hdz:0.09 }) },
    { id:'alarm', n:3, ms:85, surface:'ground', gull:'takeoff', motion:{ v:3.5, vz:1.5, alt:[0,0.45], next:'fly', travel:0.9, note:'the alarm take-off from rock or perch: steeper and quicker than takeoff' },
      keys:[[0,mk({ f:0, dh:0.92,eh:0.86,ph:0.80,sw:0,es:0,hs:0.1, pitch:0.55, tl:0.9, lm:1, fl:[-0.05,0], fr:[-0.07,0], z:0.240 },N.low,{hdz:0.11})],[1,mk({ f:0, dh:-0.12,eh:-0.10,ph:0.10,sw:-0.1,es:-0.1,hs:0.05, wp:0.20, pitch:0.50, tl:0.9, lm:2, ha:-0.5, z:0.38 },N.out,{hdz:0.09})],[2,mk({ f:0, dh:-0.55,eh:-0.55,ph:-0.50,sw:0,es:-0.05,hs:0.12, pitch:0.34, tl:0.7, lm:2, ha:-1.0, he:0.9, z:0.52 },N.out,{hdz:0.06})]] },
    { id:'settle', n:3, ms:240, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand', note:'the scare is over: the neck sinks, the feathers shake down' },
      keys:[[0,st({ hdz:0.219, hdy:0.035, na:1.1, ne:1.2, pitch:0.98 })],[1,st({ puff:1, hdz:0.200, hy:0.3 })],[2,st({ puff:0.4, hdz:0.186, hy:-0.12 })]] },
    { id:'preen', n:4, ms:260, loop:1, surface:'ground', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[4,9], note:'on dry ground: bill into the breast, then under the wing' },
      pose:i=>st([{ hdy:0.10, hdz:0.090, na:0.95, ne:-0.7, hp:-1.0, hy:0.25 },{ hdy:0.095, hdz:0.070, na:1.0, ne:-0.8, hp:-1.15, hy:0.35 },{ hdy:0.06, hdz:0.085, na:1.1, ne:-0.6, hp:-0.9, hy:0.95, dh:0.35 },{ hdy:0.06, hdz:0.070, na:1.1, ne:-0.7, hp:-1.0, hy:1.10, dh:0.45 }][i]) },
    { id:'gulp', n:4, ms:380, surface:'water', gull:'peck', motion:{ v:0, vz:0, alt:[0,0], next:'float', note:'after a good dive: the fish across the bill (f0, f1), bill up and down it goes' },
      keys:[[0,sw({ fish:1, hp:0.10, hdz:0.200 })],[1,sw({ fish:1, hp:0.62, hdz:0.215 })],[2,sw({ hp:1.05, hdz:0.215, hdy:0.02, puff:0.5 })],[3,sw({ hp:-0.05, hdz:0.165, hdy:0.075, hy:-0.45 })]] },
    { id:'shake', n:3, ms:120, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], cycles:[2,3], note:'half-open wings shaken before and after drying' },
      pose:i=>mk(SIT,N.stand,DRY,{ hdz:0.18, tl:0.6, sw:[-0.10,0.10,-0.02][i], es:[-0.10,-0.20,0.0][i], hs:[0.9,1.0,0.8][i], dh:[0.45,0.15,0.30][i], eh:[0.40,0.05,0.2][i], ph:[0.2,0.1,0.35][i], ck:0.8, lk:0.80, hy:[0.2,-0.2,0.1][i] }) },
    { id:'alert_float', n:1, ms:420, loop:1, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0], note:'the warning on the water: neck straight up, body sunk lower; then it dives or patters' },
      pose:i=>sw({ z:-0.045, hdy:0.02, hdz:0.255, na:1.35, ne:1.4, hp:0.10 }) },
    { id:'sleep', n:1, ms:900, loop:1, surface:'ground', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], note:'night: neck down, bill laid back over the shoulder' },
      pose:i=>st({ pitch:0.80, ta:0.6, z:0.225, hdy:0.015, hdz:0.105, na:0.5, ne:2.2, hp:-0.1, hy:2.3, puff:0.7 }) },
  ];
  const SP = {
    file:'cormorantIsoRig.js', global:'CormorantIso', cell:[48,64], pivotY:46, rest:'stand', BODY, MATS, CLIPS, edgeDrop:1,
    TRUNK:{ nose:0.030, rump:0.03, st:[[0.185,0.046,0.052,-0.040],[0.130,0.072,0.074,-0.066],[0.050,0.086,0.084,-0.086],[-0.040,0.084,0.080,-0.084],[-0.120,0.064,0.062,-0.062],[-0.190,0.036,0.036,-0.034]], mat:(i,s)=> s>0.55&&i>0&&i<4?'bronze':'black' },
    NECK:{ seg:6, r:t=>0.050-0.021*Math.min(1,t*1.5), mat:()=>'black' },
    HEAD:{ root:[0,0.168,0.030], follow:0.45, r:0.037, l:1.30, w:0.92, mat:()=>'black', eye:[0.020,0.012], eyeSee:0.22, eyeTone:2, tip:[0,0.120,-0.010],
      bill:(r)=>[{ a:[0,0.044,0.002],b:[0,0.112,0.004],mat:'bill',tone:3 },{ a:[0,0.112,0.004],b:[0,0.114,-0.022],mat:'bill',tone:3 }],
      lines:[{ a:[0.030,0.000,-0.020],b:[0.012,0.066,-0.020],n:[0.80,0.45,-0.35],mat:'gular',tone:2,part:'throat',bias:0.045,see:-0.05 },{ a:[-0.030,0.000,-0.020],b:[-0.012,0.066,-0.020],n:[-0.80,0.45,-0.35],mat:'gular',tone:2,part:'throat',bias:0.045,see:-0.05 }] },
    WING:{ root:[0.060,0.085,0.045], arm:0.17, fore:0.19, hand:0.19, chord:[0.20,0.205,0.185,0.140,0.050], lead:0.30, covert:0.48,
      under:(i,j)=>'black', upper:(i,j)=> j===0&&i<3?'bronze':'black',
      shell:[[0.150,0.028,0.062,0.070,0.040,0.078,0.000],[0.080,0.012,0.092,0.088,0.058,0.098,-0.020],[-0.020,0.008,0.092,0.088,0.056,0.096,-0.022],[-0.120,0.006,0.074,0.064,0.048,0.070,-0.006],[-0.210,0.005,0.050,0.036,0.034,0.038,0.004],[-0.265,0.003,0.036,0.014,0.027,0.014,0.014]],
      shellMat:(i,j)=> i<3&&j<3?'bronze':'black' },
    TAIL:{ y:-0.170, z:0.012, len:0.175, quads:(t)=>{ const w=0.030+0.045*t; return [{ p:[[-0.024,0],[0.024,0],[w,0.135],[-w,0.135]], mat:'black' },{ p:[[-w,0.135],[w,0.135],[w*0.45,0.175],[-w*0.45,0.175]], mat:'black' }]; } },
    LEG:{ hip:[0.036,-0.095,-0.035], up:0.075, low:0.080, track:0.042, foot:[0.058,0.060], web:1, tone:2 }, fish:0.12,
    creature:{ label:BODY.label, species_id:'bird.double_crested_cormorant', length_m:0.82, wingspan_m:1.20, mass_kg:1.7, body_centre_z:{ stand:0.232, perch:0.232, float:-0.020 }, draft_m:0.10, footprint_m:{ stand:[0.20,0.30], wings_spread:[1.0,0.35], wings_open:[1.20,0.45] } },
    TRANSITIONS:[['float','dive'],['dive','surface'],['surface','float'],['surface','gulp'],['gulp','float'],['float','patter'],['patter','fly'],['fly','glide'],['glide','fly'],['fly','splash'],['glide','splash'],['splash','float'],
      ['fly','land'],['glide','land'],['land','stand'],['land','perch'],['stand','dry'],['dry','stand'],['perch','dry'],['dry','perch'],['stand','takeoff'],['perch','takeoff'],['dry','takeoff'],['takeoff','fly'],
      ['stand','walk'],['walk','stand'],['stand','preen'],['preen','stand'],['stand','shake'],['shake','dry'],['shake','stand'],['dry','shake'],['stand','sleep'],['sleep','stand'],['stand','perch'],['perch','stand'],
      ['stand','alert'],['perch','alert'],['dry','alert'],['walk','alert'],['preen','alert'],['sleep','alert'],['shake','alert'],['alert','settle'],['settle','stand'],['alert','crouch'],['crouch','alarm'],['alarm','fly'],
      ['float','alert_float'],['gulp','alert_float'],['alert_float','float'],['alert_float','dive'],['alert_float','patter']],
    anchorsAt:{ stand:{anim:'stand'}, float:{anim:'float'}, perch:{anim:'perch'}, dry:{anim:'dry'} },
    SECTIONS:__SECTIONS__,
  };
