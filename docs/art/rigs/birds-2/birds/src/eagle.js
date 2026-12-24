/* BALD EAGLE iso rig (Haliaeetus leucocephalus), the adult. Same turntable as the herring gull (45deg steps CW, elev 40, 32 px = 1 m),
   flat stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.85 m bill to tail, 2.0 m span: the biggest bird here.
   What names it at 1x: a great dark plank with a white head and a white tail, a heavy yellow bill; upright on its bough, looking down.
   State names are the gull's where they fit. Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file.
   Exposes globalThis.EagleIso. */
  const BODY={ label:'BALD EAGLE', length_m:0.85, wingspan_m:2.00, mass_kg:4.6, standZ:0.296, perchZ:0.296 };
  const MATS={
    brown: { ramp:['#17110d','#221913','#30241b','#3f3025','#4e3d30'] },
    dark:  { ramp:['#100c0a','#18120e','#221a14','#2d231b','#382c23'] },
    tawny: { ramp:['#2e2017','#3f2d1f','#513a2a','#624936','#705541'] },   // the wing's upper coverts, the palest brown
    under: { ramp:['#241c18','#352a23','#463930','#57493e','#66574b'] },   // flight feathers from below, greyer
    white: { ramp:['#8f9696','#b3b9b8','#d7dbd8','#e9ecea','#f6f8f6'] },
    bill:  { ramp:['#8a5f10','#bd861c','#ecb230','#f3c65c','#f9da8c'] },
    leg:   { ramp:['#8a5f10','#bd861c','#ecb230','#f3c65c','#f9da8c'] },
    eye:   { ramp:['#07090b','#0c0f12','#14181c','#1c2126','#262c32'] },
    fish:  { ramp:['#5d6b73','#8795a0','#b3c0c8','#d5dfe4','#eef3f5'] },
  };
  const N={ sit:{ hdy:0.060, hdz:0.130, na:0.7, ne:0.7, hp:-0.05 }, down:{ hdy:0.115, hdz:0.085, na:0.45, ne:-0.1, hp:-0.75 }, out:{ hdy:0.120, hdz:0.015, na:0.1, ne:0.0, hp:-0.08 }, tall:{ hdy:0.050, hdz:0.170, na:1.1, ne:1.1, hp:0.02 }, low:{ hdy:0.130, hdz:0.055, na:0.35, ne:0.1, hp:-0.12 } };
  const SIT=mk({ f:1, pitch:1.02, z:0.296, tl:0.12, ta:0.05, lm:1, fl:[0.030,0], fr:[0.018,0] },N.sit), sit=(...o)=>mk(SIT,...o), AIR={ pitch:0.03, tl:0.55 };
  const CLIPS=[
    { id:'fly', n:8, ms:110, loop:1, surface:'air', gull:'fly', motion:{ v:8.0, vz:0, alt:[6,20], note:'slow, deep, heavy beats' }, pose:i=>mk(AIR,N.out,flyBeat(i,0.85,0.050,{ sweep:0.02, fold:0.40, z:0.05 })) },
    { id:'glide', n:2, ms:420, loop:1, surface:'air', gull:'glide', motion:{ v:7.5, vz:-0.3, alt:[4,20], note:'flat as a plank: also its soaring' }, pose:i=>mk(AIR,N.out,{ f:0, dh:0.05+0.02*i, eh:0.03+0.02*i, ph:0.06, sw:0.02, es:0.0, hs:0.08, tl:0.9, roll:i?-0.03:0.03, z:0.05 }) },
    { id:'perch', n:4, ms:900, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], note:'on its bough, upright, turning its head' }, pose:i=>sit({ hy:[0,0.55,0.10,-0.50][i] }) },
    { id:'look_down', n:3, ms:700, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], cycles:[2,5], note:'THE PICTURE: leans out and looks straight down' }, pose:i=>sit(N.down,{ pitch:0.86, hy:[0,0.35,-0.30][i], hp:[-0.75,-0.80,-0.72][i] }) },
    { id:'preen', n:3, ms:320, loop:1, surface:'perch', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[4,9] }, pose:i=>sit([{ hdy:0.105, hdz:0.040, na:0.6, ne:-0.8, hp:-1.2 },{ hdy:0.040, hdz:0.070, na:0.9, ne:-0.4, hp:-0.8, hy:1.3, dh:0.35 },{ hdy:0.036, hdz:0.045, na:0.9, ne:-0.6, hp:-1.0, hy:1.6, dh:0.5 }][i]) },
    { id:'call', n:3, ms:260, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], next:'perch', note:'head thrown up, a thin chatter' }, keys:[[0,sit({ hp:0.25, hdz:0.140 })],[1,sit({ hp:0.75, hdy:0.035, hdz:0.150, na:1.0, ne:1.2 })],[2,sit({ hp:0.45, hdz:0.142, hy:0.70 })]] },
    { id:'stretch', n:2, ms:480, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], next:'perch', note:'one wing opened along the tail and folded' }, pose:i=>sit({ wR:{ f:i?0.80:0.45, dh:0.05, eh:0.0, ph:-0.1, wp:0.9, ck:0.85, lk:0.8 }, tl:0.6 }) },
    { id:'launch', n:4, ms:150, surface:'perch', gull:'takeoff', motion:{ v:3.0, vz:0.6, alt:[0,0.4], next:'fly', travel:1.8, note:'the calm start: tips forward off the bough, opens, two strokes; it falls a little before it climbs' },
      keys:[[0,sit(N.low,{ pitch:0.55, z:0.265, f:0.45, dh:0.40, eh:0.45, ph:0.2, ck:0.85 })],[1,mk(N.low,{ f:0, dh:0.70,eh:0.60,ph:0.55,sw:0,es:0,hs:0.1, pitch:0.15, tl:0.8, lm:2, ha:-0.2, z:0.270 })],[2,mk(N.out,{ f:0, dh:0.05,eh:0.08,ph:0.2,sw:0,es:-0.05,hs:0.05, pitch:0.10, tl:0.8, lm:2, ha:-0.9, he:0.8, z:0.300 })],[3,mk(N.out,{ f:0, dh:-0.42,eh:-0.44,ph:-0.38,sw:0.02,es:-0.04,hs:0.12, pitch:0.08, tl:0.6, z:0.380 })]] },
    { id:'snatch', n:5, ms:130, surface:'water', gull:'dive', motion:{ v:5.0, vz:0, alt:[0.3,0], next:'carry', travel:3.2, ring_frame:2, note:'never a plunge: skims in with the feet swung forward, one grab at the surface at f2 (burst there), and labours up' },
      keys:[[0,mk(N.low,{ f:0, dh:0.30,eh:0.25,ph:0.15,sw:0,es:0,hs:0.1, pitch:0.15, tl:0.9, lm:2, ha:0.4, z:0.480 })],[1,mk(N.low,{ f:0, dh:0.65,eh:0.56,ph:0.40,sw:-0.05,es:0,hs:0.15, pitch:0.28, tl:1, lm:2, ha:0.9, z:0.360, hp:-0.5 })],[2,mk(N.low,{ f:0, dh:0.78,eh:0.66,ph:0.55,sw:-0.05,es:0,hs:0.15, pitch:0.36, tl:1, lm:2, ha:0.6, z:0.270, hp:-0.7, waterZ:0 })],[3,mk(N.low,{ f:0, dh:0.0,eh:0.02,ph:0.15,sw:0,es:-0.05,hs:0.1, pitch:0.30, tl:1, lm:2, ha:0.1, z:0.400 })],[4,mk(N.out,{ f:0, dh:-0.42,eh:-0.44,ph:-0.38,sw:0.02,es:-0.04,hs:0.12, pitch:0.16, tl:0.8, lm:2, ha:-0.3, z:0.480 })]] },
    { id:'carry', n:8, ms:110, loop:1, surface:'air', gull:'fly', motion:{ v:7.0, vz:0, alt:[4,15], note:'fly with the feet down, holding something; the fish is not drawn' }, pose:i=>mk(AIR,N.out,flyBeat(i,0.88,0.050,{ sweep:0.02, fold:0.40, z:0.05 }),{ lm:2, ha:-0.5, he:0.8 }) },
    { id:'land', n:6, ms:140, surface:'perch', gull:'land', motion:{ v:1.6, vz:0.4, alt:[0.3,0], next:'perch', travel:0.8, note:'swings up to the bough from below, two back-beats, grips at f4' },
      keys:[[0,mk(N.low,{ f:0, dh:0.28,eh:0.22,ph:0.12,sw:0,es:0,hs:0.12, pitch:0.40, tl:1, lm:2, ha:0.4, z:0.440 })],[1,mk(N.low,{ f:0, dh:0.66,eh:0.58,ph:0.42,sw:-0.05,es:-0.05,hs:0.15, wp:0.65, pitch:0.60, tl:1, lm:2, ha:0.6, z:0.430 })],[2,mk(N.low,{ f:0, dh:-0.18,eh:-0.20,ph:-0.12,sw:-0.1,es:-0.1,hs:0.15, wp:0.45, pitch:0.70, tl:1, lm:2, ha:0.6, z:0.410 })],[3,mk(N.low,{ f:0, dh:0.62,eh:0.56,ph:0.36,sw:0,es:-0.05,hs:0.3, wp:0.55, pitch:0.80, tl:0.9, lm:2, ha:0.3, z:0.380 })],[4,sit({ f:0.45, dh:0.38, eh:0.45, ph:0.12, ck:0.85, pitch:0.86, z:0.285, tl:0.5 })],[5,sit({ puff:0.7, dh:0.35, hdz:0.120, tl:0.3 })]] },
    { id:'alert', n:1, ms:500, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], note:'the warning: tall and thin, staring' }, pose:()=>sit(N.tall,{ pitch:1.15 }) },
    { id:'crouch', n:1, ms:300, surface:'perch', gull:'takeoff', motion:{ v:0, vz:0, alt:[0,0], next:'alarm' }, pose:()=>sit(N.low,{ pitch:0.62, z:0.255, dh:0.7 }) },
    { id:'alarm', n:3, ms:110, surface:'perch', gull:'takeoff', motion:{ v:3.5, vz:1.5, alt:[0,0.5], next:'fly', travel:1.2 },
      keys:[[0,mk(N.low,{ f:0, dh:0.85,eh:0.74,ph:0.66,sw:0,es:0,hs:0.1, pitch:0.50, tl:0.9, lm:2, ha:-0.1, z:0.370 })],[1,mk(N.low,{ f:0, dh:0.0,eh:0.02,ph:0.18,sw:-0.05,es:-0.05,hs:0.05, wp:0.25, pitch:0.42, tl:0.9, lm:2, ha:-0.5, z:0.480 })],[2,mk(N.out,{ f:0, dh:-0.48,eh:-0.50,ph:-0.44,sw:0,es:-0.04,hs:0.12, pitch:0.28, tl:0.7, lm:2, ha:-1.0, he:0.8, z:0.600 })]] },
    { id:'settle', n:2, ms:320, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], next:'perch' }, keys:[[0,sit({ hdz:0.152, na:0.9, ne:0.9, pitch:1.08 })],[1,sit({ puff:0.9, dh:0.3, hy:0.15 })]] },
    { id:'sleep', n:1, ms:1000, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0] }, pose:()=>sit({ hdy:0.030, hdz:0.085, na:0.6, ne:0.3, hp:-0.35, puff:0.8, pitch:0.95 }) },
  ];
  const SP={
    file:'eagleIsoRig.js', global:'EagleIso', cell:[72,88], pivotY:58, rest:'perch', BODY, MATS, CLIPS, edgeDrop:1,
    TRUNK:{ nose:0.030, rump:0.05, st:[[0.190,0.060,0.056,-0.058],[0.130,0.092,0.086,-0.090],[0.040,0.108,0.100,-0.108],[-0.060,0.096,0.090,-0.094],[-0.150,0.064,0.064,-0.058],[-0.215,0.040,0.044,-0.032]], mat:(i,s)=>i>=4?'white':'brown' },
    NECK:{ seg:5, r:t=>0.066-0.016*t, mat:(t,s)=>t>0.30?'white':'brown' },
    HEAD:{ root:[0,0.165,0.030], follow:0.45, r:0.056, l:1.22, w:0.90, mat:()=>'white', eye:[0.026,0.008], eyeSee:0.36, eyeTone:2, tip:[0,0.128,-0.030],
      bill:(r)=>[{ a:[0,0.060,0.006],b:[0,0.118,0.000],mat:'bill',tone:2 },{ a:[0,0.062,-0.018],b:[0,0.100,-0.022],mat:'bill',tone:2 },{ a:[0,0.118,0.000],b:[0,0.122,-0.034],mat:'bill',tone:2 }], lines:[] },
    WING:{ root:[0.075,0.090,0.055], arm:0.260, fore:0.300, hand:0.290, chord:[0.370,0.390,0.310,0.235,0.150], lead:0.30, covert:0.45, bend:[-0.30,-0.06,0.36], rows:[0,0.24,0.52,1],
      fingers:{ n:4, fan:0.21, w:0.046, len:[1.62,1.72,1.52,1.18] },
      // from above: brown edge, pale coverts, dark flight feathers; from below the other way round: dark coverts, paler feathers
      upper:(i,j)=>i>=3?'dark':['brown','tawny','dark'][j], under:(i,j)=>i>=3?'dark':['dark','brown','under'][j],
      shell:[[0.155,0.036,0.074,0.086,0.050,0.096,0.000],[0.080,0.014,0.108,0.112,0.070,0.124,-0.030],[-0.040,0.010,0.106,0.110,0.064,0.120,-0.034],[-0.160,0.008,0.084,0.080,0.054,0.088,-0.014],[-0.270,0.006,0.060,0.046,0.042,0.050,0.004],[-0.330,0.003,0.046,0.016,0.034,0.018,0.018]], shellMat:(i,j)=>i>=3||j===3?'dark':'brown' },
    TAIL:{ y:-0.200, z:0.006, len:0.240, quads:(t)=>{ const w=0.050+0.085*t; return [{ p:[[-0.040,0],[0.040,0],[w,0.19],[-w,0.19]], mat:'white' },{ p:[[-w,0.19],[w,0.19],[w*0.6,0.24],[-w*0.6,0.24]], mat:'white' }]; } },
    LEG:{ hip:[0.044,-0.050,-0.060], up:0.105, low:0.060, track:0.052, foot:[0.055,0.05], tone:2, thigh:'dark' }, fish:0.2,
    creature:{ label:BODY.label, species_id_proposed:'bird.bald_eagle', length_m:0.85, wingspan_m:2.0, mass_kg:4.6, body_centre_z:{ stand:0.296, perch:0.296 }, footprint_m:{ stand:[0.25,0.35], wings_open:[2.0,0.6] } },
    TRANSITIONS:[['perch','look_down'],['look_down','perch'],['perch','preen'],['preen','perch'],['perch','call'],['call','perch'],['perch','stretch'],['stretch','perch'],['perch','sleep'],['sleep','perch'],['perch','launch'],['look_down','launch'],['launch','fly'],['fly','glide'],['glide','fly'],['fly','snatch'],['glide','snatch'],['snatch','carry'],['snatch','fly'],['carry','glide'],['carry','land'],['fly','land'],['glide','land'],['land','perch'],
      ['perch','alert'],['look_down','alert'],['preen','alert'],['sleep','alert'],['alert','settle'],['settle','perch'],['alert','crouch'],['crouch','alarm'],['alarm','fly']],
    anchorsAt:{ perch:{anim:'perch'}, look_down:{anim:'look_down'} }, SECTIONS:__SECTIONS__,
  };
