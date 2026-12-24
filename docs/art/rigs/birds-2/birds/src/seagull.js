/* HERRING GULL iso rig (Larus argentatus), the new motion. Same turntable as before (45deg steps CW, elev 40, 32 px = 1 m), flat
   stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.60 m bill to tail, 1.40 m span.
   What names it at 1x: a white bird with a grey back, black wing tips with a white spot, a yellow bill, pink legs. The thirteen old
   states keep their names and order; the wrist now folds on the upstroke, the landing folds up over three frames, the foot holds,
   the folded wing lies along the tail, and it can preen, peck and call on dry ground. flock() is the old one, line for line.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.SeagullIso. */
  const BODY={ label:'HERRING GULL', length_m:0.60, wingspan_m:1.40, mass_kg:1.0, standZ:0.200, perchZ:0.190, floatZ:0.040, draft:0.05 };
  const MATS={
    white: { ramp:['#8e979c','#b0b8ba','#d9dcd8','#e8eae7','#f4f5f3'] },
    breast:{ ramp:['#7b868c','#98a2a6','#bac1c1','#cdd2d0','#dfe2df'] },   // white in its own shade: breast and belly, one step under the head
    mantle:{ ramp:['#565f66','#6f7980','#8a9298','#9da5aa','#b0b7bb'] },
    tip:   { ramp:['#0f1214','#15191b','#1c2124','#252b2f','#2f363b'] },
    bill:  { ramp:['#7a5f1c','#ab862c','#d4a83a','#e2bd5e','#ecd088'] },
    leg:   { ramp:['#7c565a','#a5747a','#c99298','#d6a8ad','#e2bfc3'] },
    eye:   { ramp:['#0b0d0f','#111517','#1a1f22','#2a3135','#3a4248'] },
    fish:  { ramp:['#5d6b73','#8795a0','#b3c0c8','#d5dfe4','#eef3f5'] },
  };
  const N={ out:{ hdy:0.105, hdz:0.018, na:0.15, ne:0.1, hp:-0.08 }, stand:{ hdy:0.062, hdz:0.095, na:0.7, ne:0.8, hp:-0.03 }, swim:{ hdy:0.058, hdz:0.085, na:0.7, ne:0.8, hp:-0.03 }, tall:{ hdy:0.052, hdz:0.135, na:1.1, ne:1.2, hp:0.02 }, low:{ hdy:0.100, hdz:0.050, na:0.4, ne:0.3, hp:-0.05 }, down:{ hdy:0.095, hdz:-0.005, na:0, ne:-0.5, hp:-0.70 } };
  const W0={ waterZ:0 }, ST=mk({ f:1, pitch:0.10, z:0.200, tl:0.1, ta:0.04, lm:1, fl:[0.018,0], fr:[-0.004,0] },N.stand), st=(...o)=>mk(ST,...o), sw=(...o)=>mk({ f:1, pitch:0.04, z:0.040, tl:0.1, ta:0.16 },W0,N.swim,...o), AIR={ pitch:0.04, tl:0.35 };
  const PREEN=(b,i)=>b([{ hdy:0.075, hdz:0.035, na:0.7, ne:-0.7, hp:-1.0 },{ hdy:0.040, hdz:0.060, na:0.9, ne:-0.3, hp:-0.7, hy:1.5, dh:0.35 },{ hdy:0.036, hdz:0.044, na:0.9, ne:-0.4, hp:-0.75, hy:2.0, dh:0.5 }][i]);
  const PECK=(b,i,d)=>b([{ hdy:0.090, hdz:0.040, na:0.5, ne:0, hp:-0.5 },{ hdy:0.120, hdz:0.040-d*0.55, na:0.1, ne:-0.6, hp:-0.9, pitch:-0.04 },{ hdy:0.128, hdz:0.040-d, na:-0.1, ne:-0.9, hp:-1.2, pitch:-0.16 }][i]);
  const CLIPS=[
    { id:'fly', n:8, ms:85, loop:1, surface:'air', gull:'fly', motion:{ v:9.0, vz:0, alt:[6,25] }, pose:i=>mk(AIR,N.out,flyBeat(i,0.88,0.035,{ sweep:0.04, hand:0.06, z:0.08 })) },
    { id:'glide', n:2, ms:320, loop:1, surface:'air', gull:'glide', motion:{ v:8.0, vz:-0.4, alt:[3,25] }, pose:i=>mk(AIR,N.out,{ f:0, dh:0.17+0.03*i, eh:0.03+0.03*i, ph:-0.12, sw:-0.04, es:0.08, hs:0.40, tl:0.45, roll:i?-0.05:0.05, z:0.08+0.004*i }) },
    { id:'swoop', n:4, ms:120, loop:1, surface:'air', gull:'swoop', motion:{ v:8.0, vz:-2.5, alt:[1,8], note:'banked pass; page steers the heading round the target' }, pose:i=>mk(N.low,{ f:0, z:0.10, pitch:[-0.18,-0.24,-0.20,-0.14][i], roll:[0.42,0.52,0.46,0.34][i], dh:[0.05,0.12,0.02,-0.02][i], eh:[-0.02,0.06,-0.05,-0.08][i], ph:[-0.15,-0.05,-0.18,-0.20][i], sw:[0.20,0.30,0.24,0.14][i], es:[0.02,-0.06,0.0,0.05][i], hs:[0.75,0.95,0.85,0.62][i], tl:0.4, hp:-0.25 }) },
    { id:'dive', n:4, ms:100, surface:'air', gull:'dive', motion:{ v:3.0, vz:-2.5, alt:[0.3,6], next:'splash', hold_frames:[2,3], hold_ms:280, note:'tips, half folds, goes in bill first; then falls with f2 and f3 in turn (hold_frames, hold_ms each: wings let out a little, drawn in again) until the surface' }, keys:[[0,mk(N.down,{ f:0, pitch:-0.25, dh:0.42, eh:0.32, ph:0.10, sw:0.25, es:-0.18, hs:0.8, tl:0.4 })],[1,mk(N.down,{ f:0, pitch:-0.70, dh:0.45, eh:0.30, ph:0.10, sw:0.40, es:-0.22, hs:1.0, tl:0.2, hdy:0.055, hdz:-0.055, na:-0.7, ne:-0.9, hp:-1.0 })],[2,mk(N.down,{ f:0, pitch:-0.98, roll:0.06, dh:0.36, eh:0.24, ph:0.08, sw:0.46, es:-0.20, hs:1.05, tl:0.2, hdy:0.040, hdz:-0.075, na:-1.0, ne:-1.1, hp:-1.15 })],[3,mk(N.down,{ f:0, pitch:-1.16, roll:-0.04, dh:0.38, eh:0.18, ph:0.05, sw:0.84, es:-0.18, hs:1.32, ck:0.92, tl:0.05, hdy:0.034, hdz:-0.080, na:-1.1, ne:-1.2, hp:-1.25 })]] },
    { id:'splash', n:5, ms:115, surface:'water', gull:'splash', motion:{ v:1.2, vz:0, alt:[0,0], next:'float', travel:0.6, ring_frame:2, note:'brakes with wings up, sits, folds; splashRig.js burst at f2' },
      keys:[[0,mk(W0,N.low,{ f:0, dh:0.62,eh:0.52,ph:0.32,sw:0,es:0,hs:0.3, wp:0.5, pitch:0.40, tl:0.9, lm:2, ha:0.4, z:0.30 })],[1,mk(W0,N.low,{ f:0, dh:-0.05,eh:-0.08,ph:-0.05,sw:-0.05,es:-0.05,hs:0.25, wp:0.35, pitch:0.36, tl:1, lm:2, ha:0.5, z:0.19 })],[2,mk(W0,N.low,{ f:0, dh:0.62,eh:0.55,ph:0.38,sw:0.05,es:-0.05,hs:0.45, pitch:0.22, tl:0.8, z:0.075 })],[3,sw({ f:0.55, dh:0.34,eh:0.40,ph:0.10,ck:0.8,lk:0.85, pitch:0.10, z:0.045, tl:0.4 })],[4,sw({ puff:0.5, tl:0.3, hdz:0.080 })]] },
    { id:'float', n:3, ms:460, loop:1, surface:'water', gull:'float', motion:{ v:0.15, vz:0, alt:[0,0], note:'drifts with the surface current' }, pose:i=>sw({ hy:[0,0.45,-0.35][i], z:[0.040,0.046,0.042][i] }) },
    { id:'preen', n:3, ms:250, loop:1, surface:'water', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[2,5] }, pose:i=>PREEN(sw,i) },
    { id:'peck', n:3, ms:150, loop:1, surface:'water', gull:'peck', motion:{ v:0, vz:0, alt:[0,0], cycles:[1,3] }, pose:i=>PECK(sw,i,0.075) },
    { id:'land', n:6, ms:115, surface:'ground', gull:'land', motion:{ v:1.6, vz:-0.9, alt:[0.6,0], next:'stand', travel:0.5, note:'reach, two back-beats, touch at f4, fold and shake' },
      keys:[[0,mk(N.low,{ f:0, dh:0.30,eh:0.24,ph:0.05,sw:0,es:0,hs:0.3, pitch:0.30, tl:1, lm:2, ha:0.35, z:0.55 })],[1,mk(N.low,{ f:0, dh:0.72,eh:0.62,ph:0.42,sw:-0.05,es:-0.05,hs:0.3, wp:0.62, pitch:0.45, tl:1, lm:2, ha:0.4, z:0.44 })],[2,mk(N.low,{ f:0, dh:-0.14,eh:-0.16,ph:-0.10,sw:-0.1,es:-0.1,hs:0.3, wp:0.42, pitch:0.45, tl:1, lm:2, ha:0.35, z:0.34 })],[3,mk(N.low,{ f:0, dh:0.70,eh:0.64,ph:0.38,sw:0,es:-0.05,hs:0.45, wp:0.45, pitch:0.36, tl:0.8, lm:2, ha:0.2, z:0.255 })],[4,mk(ST,{ f:0.45, dh:0.45,eh:0.50,ph:0.15,ck:0.85, z:0.194 })],[5,mk(ST,{ dh:0.18, puff:0.6, tl:0.4 })]] },
    { id:'stand', n:3, ms:600, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0] }, pose:i=>st({ hy:[0,0.55,-0.45][i], hdz:[0.095,0.098,0.095][i] }) },
    { id:'walk', n:8, ms:95, loop:1, surface:'ground', gull:'walk', motion:{ v:0.40, vz:0, alt:[0,0] }, pose:i=>walk(ST,i,8,0.40,95,{ y0:0.006, lift:0.050, head:0.6, roll:0.06 }) },
    { id:'perch', n:2, ms:620, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], note:'contact plane = the perch top; feet grip its edge' }, pose:i=>st({ z:0.190, fl:[0.004,0], fr:[0.004,0], hy:i?-0.45:0.35, hdz:0.080 }) },
    { id:'takeoff', n:4, ms:125, surface:'ground', gull:'takeoff', motion:{ v:2.5, vz:1.0, alt:[0,0.45], next:'fly', travel:0.9 },
      keys:[[0,mk(ST,N.low,{ f:0.42, dh:0.50,eh:0.50,ph:0.2,sw:0.1,es:-0.15,hs:0.6, z:0.170, pitch:0.16 })],[1,mk(N.low,{ f:0, dh:0.80,eh:0.68,ph:0.60,sw:0,es:0,hs:0.2, pitch:0.30, tl:0.8, lm:2, ha:-0.1, z:0.265 })],[2,mk(N.low,{ f:0, dh:-0.04,eh:0,ph:0.18,sw:0,es:-0.05,hs:0.15, pitch:0.26, tl:0.7, lm:2, ha:-0.6, z:0.385 })],[3,mk(N.out,{ f:0, dh:-0.46,eh:-0.48,ph:-0.44,sw:0.04,es:-0.04,hs:0.20, pitch:0.15, tl:0.5, z:0.510 })]] },
    // ---- new states ----
    { id:'call', n:3, ms:640, loop:1, surface:'perch', gull:'perch', motion:{ v:0, vz:0, alt:[0,0], cycles:[1,3], note:'THE PICTURE: the long call from a pile head. Bill down on the breast (f0), then thrown up and held open (f1, f2)' },
      pose:i=>st([{ z:0.190, fl:[0.004,0], fr:[0.004,0], hdy:0.106, hdz:0.056, na:0.5, ne:-0.2, hp:-0.60, pitch:0.02 },{ z:0.194, fl:[0.004,0], fr:[0.004,0], hdy:0.080, hdz:0.125, na:0.7, ne:0.9, hp:0.62, pitch:0.16 },{ z:0.194, fl:[0.004,0], fr:[0.004,0], hdy:0.062, hdz:0.140, na:0.9, ne:1.1, hp:0.95, pitch:0.20, puff:0.4 }][i]) },
    { id:'preen_dry', n:3, ms:250, loop:1, surface:'ground', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[2,5] }, pose:i=>PREEN(st,i) },
    { id:'peck_dry', n:3, ms:160, loop:1, surface:'ground', gull:'peck', motion:{ v:0, vz:0, alt:[0,0], cycles:[1,3] }, pose:i=>PECK(st,i,0.150) },
    { id:'alert', n:1, ms:400, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'the warning: neck up' }, pose:()=>st(N.tall,{ pitch:0.20 }) },
    { id:'alert_float', n:1, ms:400, loop:1, surface:'water', gull:'float', motion:{ v:0, vz:0, alt:[0,0] }, pose:()=>sw(N.tall) },
    { id:'crouch', n:1, ms:220, surface:'ground', gull:'takeoff', motion:{ v:0, vz:0, alt:[0,0], next:'alarm' }, pose:()=>st(N.low,{ z:0.160, pitch:0.10, dh:0.5 }) },
    { id:'alarm', n:3, ms:90, surface:'ground', gull:'takeoff', motion:{ v:3.5, vz:1.5, alt:[0,0.5], next:'fly', travel:0.9, note:'steeper and quicker than takeoff' },
      keys:[[0,mk(N.low,{ f:0, dh:0.92,eh:0.82,ph:0.75,sw:0,es:0,hs:0.15, pitch:0.50, tl:0.9, lm:2, ha:-0.1, z:0.245 })],[1,mk(N.low,{ f:0, dh:-0.02,eh:0.02,ph:0.20,sw:-0.05,es:-0.05,hs:0.15, wp:0.28, pitch:0.45, tl:0.9, lm:2, ha:-0.5, z:0.380 })],[2,mk(N.low,{ f:0, dh:-0.52,eh:-0.54,ph:-0.50,sw:0.03,es:-0.04,hs:0.2, pitch:0.32, tl:0.7, z:0.515 })]] },
    { id:'settle', n:2, ms:260, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand' }, keys:[[0,st({ hdz:0.116, na:0.95, ne:1.0, pitch:0.15 })],[1,st({ puff:0.9, hy:0.15 })]] },
    { id:'sleep', n:1, ms:900, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'bill under the back feathers' }, pose:()=>st({ hdy:-0.005, hdz:0.062, na:1.0, ne:2.2, hp:-0.2, hy:2.6, puff:0.5, z:0.190 }) },
  ];
  /* RUNTIME FLOCK: copied unchanged from the old rig (the game holds its port against it, draw for draw). It reads the new clips' own
     frame counts and times, as the old one read the old clips'. */
  const FLOCK={ size:[3,9], radius_m:6, alt_m:[3,14], period_s:[7,14], glide_duty:0.45, swoop_every_s:[4,9], spacing_m:1.6, attract_radius_m:40, flee_radius_m:2.5, settle_after_s:20 };
  function mulberry(seed){ let a=seed>>>0; return function(){ a|=0; a=(a+0x6D2B79F5)|0;
    let t=Math.imul(a^(a>>>15),1|a); t=(t+Math.imul(t^(t>>>7),61|t))^t; return ((t^(t>>>14))>>>0)/4294967296; }; }
  function flock(n, t, opts){
    opts=opts||{}; const rng=mulberry((opts.seed||7)*2654435761), R=opts.radius!=null?opts.radius:FLOCK.radius_m, tt=t/1000, out=[];
    for (let i=0;i<n;i++){
      const rr=R*(0.6+rng()*0.7), per=FLOCK.period_s[0]+rng()*(FLOCK.period_s[1]-FLOCK.period_s[0]), ph=rng()*6.28, ccw=rng()<0.5?1:-1;
      const alt=FLOCK.alt_m[0]+rng()*(FLOCK.alt_m[1]-FLOCK.alt_m[0]), sq=0.7+rng()*0.3, gph=rng()*6.28, swEvery=FLOCK.swoop_every_s[0]+rng()*(FLOCK.swoop_every_s[1]-FLOCK.swoop_every_s[0]);
      const a=ccw*(tt/per*6.283)+ph, x=rr*Math.cos(a), y=rr*sq*Math.sin(a);
      const vx=-rr*Math.sin(a)*ccw, vy=rr*sq*Math.cos(a)*ccw, heading=Math.atan2(vx,vy);
      const sw=((tt+ph)%swEvery)/swEvery, swooping=i===0 && sw<0.28;
      const gl=Math.sin(tt/3.1+gph)>1-2*FLOCK.glide_duty;
      const anim=swooping?'swoop':(gl?'glide':'fly');
      const zed=swooping ? alt*(0.25+0.75*Math.abs(sw/0.28-0.5)*2) : alt+Math.sin(tt*0.7+gph)*0.6;
      out.push({ x, y, z:zed, heading, dir:dirOf(heading), anim, frame:mod(Math.floor(t/ANIMS[anim].ms+ph*3), ANIMS[anim].n), scale:0.92+rng()*0.16 });
    }
    return out;
  }
  const SP={
    file:'seagullIsoRig.js', global:'SeagullIso', cell:[56,64], pivotY:46, rest:'stand', BODY, MATS, CLIPS, edgeDrop:1, billEdge:1, lineWeight:0.6, exports:{ FLOCK, flock },
    TRUNK:{ nose:0.030, rump:0.03, st:[[0.140,0.042,0.042,-0.042],[0.090,0.070,0.062,-0.070],[0.010,0.080,0.070,-0.080],[-0.075,0.066,0.060,-0.062],[-0.145,0.040,0.044,-0.034],[-0.185,0.024,0.032,-0.014]], mat:(i,s)=>s>0.5&&i>0&&i<4?'mantle':i<2&&s<0.5?'breast':'white' },
    NECK:{ seg:4, r:t=>0.043-0.008*t, mat:t=>t<0.35?'breast':'white' },
    HEAD:{ root:[0,0.120,0.026], follow:0.4, front:0.190, r:0.046, l:1.28, w:0.90, mat:()=>'white', eye:[0.018,0.010], eyeSee:0.26, eyeTone:2, tip:[0,0.118,-0.012],
      bill:(r)=>[{ a:[0,0.052,-0.004],b:[0,0.116,-0.010],mat:'bill',tone:2 }], lines:[] },
    WING:{ root:[0.050,0.062,0.040], arm:0.195, fore:0.215, hand:0.250, chord:[0.155,0.160,0.138,0.090,0.022], lead:0.34, covert:0.72, under:(i,j)=>i===3||(i===2&&j===1)?'tip':'white', upper:(i,j)=>i===3||(i===2&&j===1)?'tip':j===1?'white':'mantle',
      spot:[0.62,0.84], spotMat:'white', spotOn:['tip'],
      shell:[[0.120,0.024,0.056,0.062,0.036,0.070,0.004],[0.060,0.010,0.080,0.081,0.050,0.088,-0.014],[-0.030,0.006,0.078,0.080,0.046,0.086,-0.016],[-0.115,0.005,0.062,0.058,0.040,0.062,-0.002],[-0.205,0.004,0.046,0.030,0.034,0.030,0.012],[-0.300,0.002,0.036,0.010,0.028,0.010,0.018]], shellMat:(i,j)=>i>=3?(i===3&&j<2?'mantle':'tip'):j===3?'white':'mantle' },
    TAIL:{ y:-0.165, z:0.016, len:0.125, quads:(t)=>{ const w=0.028+0.055*t; return [{ p:[[-0.022,0],[0.022,0],[w,0.125],[-w,0.125]], mat:'white' }]; } },
    LEG:{ hip:[0.030,-0.012,-0.050], up:0.078, low:0.082, track:0.034, foot:[0.044,0.04], web:1, tone:2 }, fish:0.1,
    creature:{ label:BODY.label, species_id:'bird.herring_gull', length_m:0.60, wingspan_m:1.40, mass_kg:1.0, body_centre_z:{ stand:0.200, perch:0.190, float:0.040 }, draft_m:0.05, footprint_m:{ stand:[0.16,0.30], wings_open:[1.40,0.40] } },
    TRANSITIONS:[['stand','walk'],['walk','stand'],['stand','takeoff'],['walk','takeoff'],['perch','takeoff'],['takeoff','fly'],['fly','glide'],['glide','fly'],['fly','swoop'],['glide','swoop'],['swoop','fly'],['swoop','dive'],['swoop','land'],['swoop','splash'],['glide','land'],['glide','splash'],['glide','dive'],['dive','splash'],['splash','float'],['float','preen'],['preen','float'],['float','peck'],['peck','float'],['float','takeoff'],['land','stand'],['land','perch'],
      ['perch','call'],['stand','call'],['call','perch'],['call','stand'],['stand','preen_dry'],['preen_dry','stand'],['stand','peck_dry'],['peck_dry','stand'],['stand','sleep'],['sleep','stand'],['stand','alert'],['walk','alert'],['perch','alert'],['call','alert'],['preen_dry','alert'],['peck_dry','alert'],['sleep','alert'],['float','alert_float'],['preen','alert_float'],['alert_float','float'],['alert_float','takeoff'],['alert','settle'],['settle','stand'],['alert','crouch'],['crouch','alarm'],['alarm','fly']],
    anchorsAt:{ stand:{anim:'stand'}, float:{anim:'float'}, perch:{anim:'perch'} }, SECTIONS:__SECTIONS__,
  };
