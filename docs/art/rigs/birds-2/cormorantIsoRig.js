/* DOUBLE-CRESTED CORMORANT iso rig (Nannopterum auritum), second drawing. Same turntable as the herring gull (45deg steps CW,
   elev 40, 32 px = 1 m), flat stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.82 m bill to tail, 1.20 m span.
   What names it at 1x: a black bird that stands up like a bottle, a long S neck, a hooked bill held a little high, an orange throat,
   a stiff tail on the rock, and wings hung out to dry. The old drawing's state names keep their order; new states follow them.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.CormorantIso. */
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
    SECTIONS:{ "FLOCK": { "note": "Loose company, never a wheeling flock. flee_radius_m is where the game looks: the careful distance on foot; flee_hasty_m the hasty one.", "size": [ 1, 5 ], "spacing_m": 1.6, "alt_m": [ 0.5, 3 ], "flee_radius_m": 4, "flee_hasty_m": 8, "alert_margin_m": 4, "settle_after_s": 6, "return_after_s": 40, "relocate_m": [ 24, 40 ] }, "UNDER": { "note": "Between dive and surface the bird is not drawn: hide it for spell_s, move it travel_m, play surface there. This is not a state.", "after": "dive", "before": "surface", "spell_s": [ 18, 40 ], "travel_m": [ 6, 25 ], "between_dives_s": [ 8, 20 ], "dives_before_drying": [ 4, 10 ] }, "DRY": { "note": "Wings hung out. Only on a perch or flat rock clear of the water, not in rain, not at night.", "entered_from": [ "stand", "perch" ], "hold_s": [ 20, 90 ], "needs_clear_m": [ 1, 0.35 ], "prefers": [ "rock_ledge", "piling", "buoy_top", "breakwater", "wharf_edge" ], "not_in": [ "rain", "night" ] }, "LAND": { "note": "Ends in stand (rock, ledge, breakwater) or perch (a pile or buoy top).", "needs_clear_m": [ 1.2, 0.7 ], "approach_into_wind": true, "min_flat_m": 0.25 }, "PERCH": { "note": "The pivot is the top of the perch. It wants room for the tail behind it.", "rules": { "min_width_m": 0.12, "flat_ok_min_m": 0.25, "max_slope_deg": 30, "clearance_above_m": 0.8, "tail_room_behind_m": 0.2 }, "candidates": [ "piling", "mooring_post", "buoy_top", "rock_ledge", "breakwater_rock", "wharf_edge" ], "exit": "takeoff" }, "WATER": { "note": "float has the body centre at the surface: the back is awash. It leaves the water by patter (a run), never in one jump.", "float_body_z": -0.008, "splash_burst_frame": 1, "splash_rig": "splashRig.js", "patter_burst_frames": [ 0, 2 ], "drift_with_current": false, "dive_yield": { "note": "for show only: nothing is taken from the player and no bite changes. The fish drawn is a plain silver one, no species.", "catch_p": 0.5 } }, "PHOTO": { "picture": [ "dry" ], "held_s": { "dry": [ 20, 90 ] }, "comes_every_s": 560, "when": "a dry day", "scores_proposed": { "dry": 1, "gulp": 0.95, "walk": 0.8, "stand": 0.75, "perch": 0.75, "preen": 0.8, "float": 0.7, "surface": 0.8, "takeoff": 0.7, "land": 0.8, "fly": 0.6, "glide": 0.6, "splash": 0.75, "patter": 0.8, "shake": 0.85, "alert": 0.6, "alert_float": 0.55, "crouch": 0.5, "alarm": 0.5, "settle": 0.7, "sleep": 0.7, "dive": 0.9, "under": 0 } } },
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
