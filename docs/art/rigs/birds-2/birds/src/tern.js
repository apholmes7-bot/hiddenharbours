/* COMMON TERN iso rig (Sterna hirundo). Same turntable as the herring gull (45deg steps CW, elev 40, 32 px = 1 m), flat stepped
   tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.33 m bill to tail tip, 0.80 m span. It is a small bird: 11 px long.
   What names it at 1x: a white dart with a black cap, long narrow bent wings, a forked tail, a red-orange bill, and that it hangs on
   beating wings above its fish and then drops. State names are the gull's where the slot means the same thing.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.TernIso. */
  const BODY={ label:'COMMON TERN', length_m:0.33, wingspan_m:0.80, mass_kg:0.12, standZ:0.100 };
  const MATS={
    white: { ramp:['#8e979c','#b4bcbf','#dadfdf','#eceeed','#f8f9f8'] },
    mantle:{ ramp:['#5f6b74','#7f8c95','#a3afb6','#b7c1c6','#c9d1d5'] },
    tip:   { ramp:['#1d2226','#2b3237','#3d464c','#4d575e','#5e6970'] },
    cap:   { ramp:['#07090b','#0c0f12','#14181c','#1c2126','#262c32'] },
    bill:  { ramp:['#7c1f12','#a8301c','#d8492a','#e66a4a','#f08d70'] },
    leg:   { ramp:['#7c1f12','#a8301c','#d8492a','#e66a4a','#f08d70'] },
    fish:  { ramp:['#5d6b73','#8795a0','#b3c0c8','#d5dfe4','#eef3f5'] },
  };
  const N={ out:{ hdy:0.050, hdz:0.012, na:0.1, ne:0.05, hp:-0.10 }, down:{ hdy:0.080, hdz:0.012, na:-0.2, ne:-0.7, hp:-0.78 }, stand:{ hdy:0.036, hdz:0.040, na:0.7, ne:0.7, hp:0.0 }, tall:{ hdy:0.030, hdz:0.066, na:1.1, ne:1.2, hp:0.10 }, low:{ hdy:0.052, hdz:0.018, na:0.3, ne:0.2, hp:0 } };
  const AIR={ pitch:0.04, tl:0.35 }, ST=mk({ f:1, pitch:0.05, z:0.100, tl:0, lm:1, fl:[0.010,0], fr:[-0.004,0] },N.stand), st=(...o)=>mk(ST,...o);
  const spring=(i,o)=>flyBeat(i,1.0,0.045,mk({ sweep:0.06, hand:0.10, fold:1.15 },o));
  const HOV=[[0.62,0.55,0.30],[0.30,0.35,0.42],[-0.05,0.02,0.22],[-0.15,-0.13,0.08],[-0.20,-0.14,-0.28],[0.02,0.12,-0.42],[0.34,0.36,-0.05],[0.58,0.56,0.12]];
  const CLIPS=[
    { id:'fly', n:8, ms:60, loop:1, surface:'air', gull:'fly', motion:{ v:7.0, vz:0, alt:[3,10], note:'as if on a spring: deep beats, the body bounces against them; bill pointed down' }, pose:i=>mk(AIR,N.out,spring(i)) },
    { id:'glide', n:2, ms:260, loop:1, surface:'air', gull:'glide', motion:{ v:6.5, vz:-0.5, alt:[2,8] }, pose:i=>mk(AIR,N.out,{ f:0, dh:0.16+0.03*i, eh:0.06+0.03*i, ph:-0.08, sw:-0.04, es:0.10, hs:0.55, tl:0.6, roll:i?-0.04:0.04 }) },
    { id:'hover', n:8, ms:55, loop:1, surface:'air', gull:'glide', motion:{ v:0, vz:0, alt:[3,6], cycles:[6,12], note:'THE PICTURE: hangs head to wind on beating wings, tail fanned, looking straight down' },
      pose:i=>{ const h=HOV[(i+4)%8]; return mk(N.down,{ pitch:0.62, f:0, wp:0.35, dh:h[0], eh:h[1], ph:h[2], sw:[0.10,0.08,0.05,0.08,0.12,0.16,0.16,0.12][(i+4)%8], es:0, hs:0.35, tl:1, ta:0.35, z:[-0.02,0,0.02,0.025,0.012,0,-0.012,-0.02][(i+4)%8] }); } },
    { id:'plunge', n:4, ms:130, surface:'air', gull:'dive', motion:{ v:0.6, vz:-2.5, alt:[6,0], next:'dip', travel:0.5, hold_frames:[2,3], hold_ms:260, note:'tips over, half folds, falls bill first; then falls with f2 and f3 in turn (hold_frames, hold_ms each: wings let out a little, drawn in again) until the water' },
      keys:[[0,mk(N.down,{ pitch:-0.12, f:0, dh:0.52, eh:0.40, ph:0.18, sw:0.20, es:-0.16, hs:0.75, tl:0.5, hp:-1.15 })],[1,mk({ pitch:-0.55, f:0, dh:0.50, eh:0.30, ph:0.0, sw:0.35, es:-0.25, hs:0.95, tl:0.3, hdy:0.030, hdz:-0.036, na:-0.6, ne:-0.9, hp:-1.15 })],[2,mk({ pitch:-1.02, roll:0.07, f:0, dh:0.38, eh:0.25, ph:0.05, sw:0.46, es:-0.20, hs:1.05, tl:0.2, hdy:0.022, hdz:-0.046, na:-1.0, ne:-1.2, hp:-1.30 })],[3,mk({ pitch:-1.27, roll:-0.05, f:0, dh:0.34, eh:0.18, ph:0.05, sw:0.86, es:-0.15, hs:1.30, ck:0.92, tl:0, hdy:0.016, hdz:-0.048, na:-1.2, ne:-1.35, hp:-1.40 })]] },
    { id:'dip', n:3, ms:110, surface:'water', gull:'splash', motion:{ v:0, vz:0, alt:[0,0], next:'rise', ring_frame:0, note:'in and out of the top half metre; burst from splashRig.js at f0' },
      keys:[[0,mk({ waterZ:0, pitch:-1.2, z:0.020, f:0, dh:0.45, eh:0.45, ph:0.40, sw:0.70, es:-0.1, hs:1.1, tl:0.3, hdy:0.016, hdz:-0.048, na:-1.2, ne:-1.35, hp:-1.40 })],[1,mk({ waterZ:0, pitch:-0.35, z:0.012, f:0, dh:0.80, eh:0.70, ph:0.55, sw:0.40, es:0, hs:0.7, tl:0.8, hdy:0.030, hdz:-0.030, na:-0.6, ne:-0.9, hp:-1.0 })],[2,mk({ waterZ:0, pitch:0.30, z:0.035, f:0, dh:0.95, eh:0.85, ph:0.65, sw:0.05, es:0, hs:0.3, tl:1 },N.low)]] },
    { id:'rise', n:4, ms:85, surface:'water', gull:'takeoff', motion:{ v:2.0, vz:1.5, alt:[0,0.5], next:'carry', travel:0.6, note:'up from the water with the fish across the bill; without one, go on with fly' },
      keys:[[0,mk(N.low,{ fish:1, pitch:0.50, z:0.080, f:0, dh:0.20, eh:0.22, ph:0.40, sw:-0.05, es:-0.05, hs:0.1, tl:1, waterZ:0 })],[1,mk(N.low,{ fish:1, pitch:0.48, z:0.180, f:0, dh:-0.42, eh:-0.45, ph:-0.35, sw:0, es:-0.05, hs:0.2, tl:1 })],[2,mk(N.low,{ fish:1, pitch:0.38, z:0.270, f:0, dh:0.05, eh:0.30, ph:-0.60, sw:0.22, es:-0.38, hs:1.0, tl:0.8 })],[3,mk(N.out,{ fish:1, pitch:0.24, z:0.370, f:0, dh:-0.40, eh:-0.42, ph:-0.40, sw:0.03, es:-0.04, hs:0.22, tl:0.5 })]] },
    { id:'carry', n:8, ms:60, loop:1, surface:'air', gull:'fly', motion:{ v:7.0, vz:0, alt:[3,10], note:'fly with the fish across the bill' }, pose:i=>mk(AIR,N.out,spring(i),{ fish:1, hp:0 }) },
    { id:'land', n:6, ms:95, surface:'ground', gull:'land', motion:{ v:1.6, vz:-0.9, alt:[0.5,0], next:'stand', travel:0.5, note:'light: two back-beats, touch at f4, wings up a moment, fold' },
      keys:[[0,mk(N.low,{ f:0, dh:0.30,eh:0.25,ph:0.1,sw:0,es:0,hs:0.35, pitch:0.30, tl:1, lm:2, ha:0.3, z:0.40 })],[1,mk(N.low,{ f:0, dh:0.75,eh:0.65,ph:0.45,sw:-0.05,es:-0.05,hs:0.3, wp:0.7, pitch:0.45, tl:1, lm:2, ha:0.35, z:0.31 })],[2,mk(N.low,{ f:0, dh:-0.15,eh:-0.18,ph:-0.1,sw:-0.1,es:-0.1,hs:0.35, wp:0.5, pitch:0.45, tl:1, lm:2, ha:0.3, z:0.23 })],[3,mk(N.low,{ f:0, dh:0.75,eh:0.70,ph:0.40,sw:0,es:-0.05,hs:0.45, wp:0.55, pitch:0.35, tl:0.8, lm:2, ha:0.2, z:0.150 })],[4,mk(ST,{ f:0.35, dh:0.70,eh:0.70,ph:0.35,sw:0.1,es:-0.15,hs:0.7, z:0.096 })],[5,mk(ST,{ dh:0.18, puff:0.6, tl:0.4 })]] },
    { id:'stand', n:3, ms:600, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'low on short legs, facing the wind with its company' }, pose:i=>st({ hy:[0,0.55,-0.45][i], hdz:[0.040,0.042,0.040][i] }) },
    { id:'walk', n:8, ms:75, loop:1, surface:'ground', gull:'walk', motion:{ v:0.22, vz:0, alt:[0,0], note:'a quick shuffle, a few steps only' }, pose:i=>walk(ST,i,8,0.22,75,{ y0:0.003, lift:0.030, head:0.6, roll:0.05 }) },
    { id:'takeoff', n:4, ms:95, surface:'ground', gull:'takeoff', motion:{ v:2.5, vz:1.0, alt:[0,0.4], next:'fly', travel:0.8 },
      keys:[[0,mk(ST,N.low,{ f:0.35, dh:0.55,eh:0.55,ph:0.3,sw:0.05,es:-0.15,hs:0.6, z:0.088, pitch:0.15 })],[1,mk(N.low,{ f:0, dh:0.85,eh:0.72,ph:0.65,sw:0,es:0,hs:0.2, pitch:0.30, tl:0.8, lm:2, ha:-0.2, z:0.150 })],[2,mk(N.low,{ f:0, dh:-0.05,eh:0,ph:0.2,sw:-0.05,es:-0.05,hs:0.2, pitch:0.24, tl:0.7, lm:2, ha:-0.7, z:0.250 })],[3,mk(N.low,{ f:0, dh:-0.50,eh:-0.52,ph:-0.48,sw:0.06,es:-0.04,hs:0.25, pitch:0.14, tl:0.5, z:0.350 })]] },
    { id:'preen', n:3, ms:240, loop:1, surface:'ground', gull:'preen', motion:{ v:0, vz:0, alt:[0,0], cycles:[4,9] }, pose:i=>st([{ hdy:0.045, hdz:0.012, na:0.6, ne:-0.7, hp:-1.0 },{ hdy:0.030, hdz:0.020, na:0.9, ne:-0.4, hp:-0.7, hy:1.4, dh:0.12 },{ hdy:0.028, hdz:0.010, na:0.9, ne:-0.6, hp:-0.9, hy:1.8, dh:0.18 }][i]) },
    { id:'call', n:2, ms:260, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], cycles:[2,4], note:'bill up at a neighbour coming in; the harsh long call' }, pose:i=>st({ hp:0.35+0.25*i, hdz:0.052+0.006*i, hdy:0.040 }) },
    { id:'stretch', n:2, ms:420, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand', note:'both wings straight up, then down' }, pose:i=>i?mk(ST,{ f:0.55, dh:0.6,eh:0.7,ph:0.4,sw:0.2,es:-0.2,hs:0.6 }):mk(ST,{ f:0, dh:1.05,eh:1.0,ph:0.9,sw:0.1,es:0.1,hs:0.4, tl:0.4 }) },
    { id:'sleep', n:1, ms:900, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0] }, pose:i=>st({ hdy:0.008, hdz:0.030, na:0.8, ne:2.0, hp:-0.2, hy:2.4, puff:0.6, z:0.086 }) },
    { id:'alert', n:1, ms:400, loop:1, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], note:'the warning: neck up, body slim' }, pose:i=>st(N.tall,{ pitch:0.22 }) },
    { id:'crouch', n:1, ms:200, surface:'ground', gull:'takeoff', motion:{ v:0, vz:0, alt:[0,0], next:'alarm' }, pose:i=>st(N.low,{ z:0.080, pitch:0.12, dh:0.25, fl:[0,0], fr:[0,0] }) },
    { id:'alarm', n:3, ms:75, surface:'ground', gull:'takeoff', motion:{ v:3.5, vz:1.5, alt:[0,0.4], next:'fly', travel:0.8, note:'the alarm take-off, steeper and quicker' },
      keys:[[0,mk(N.low,{ f:0, dh:0.95,eh:0.88,ph:0.8,sw:0,es:0,hs:0.15, pitch:0.50, tl:1, lm:2, ha:-0.1, z:0.135 })],[1,mk(N.low,{ f:0, dh:0,eh:0.02,ph:0.2,sw:-0.08,es:-0.05,hs:0.15, pitch:0.45, tl:1, lm:2, ha:-0.5, z:0.245 })],[2,mk(N.low,{ f:0, dh:-0.55,eh:-0.55,ph:-0.5,sw:0.03,es:-0.04,hs:0.25, pitch:0.32, tl:0.8, z:0.355 })]] },
    { id:'settle', n:2, ms:260, surface:'ground', gull:'stand', motion:{ v:0, vz:0, alt:[0,0], next:'stand' }, keys:[[0,st({ hdz:0.056, na:0.95, ne:1.0, pitch:0.12 })],[1,st({ puff:1, hdz:0.044, hy:0.15 })]] },
  ];
  const SP={
    file:'ternIsoRig.js', global:'TernIso', cell:[32,48], pivotY:34, rest:'stand', BODY, MATS, CLIPS, edgeDrop:1,
    TRUNK:{ nose:0.014, rump:0.02, st:[[0.075,0.020,0.022,-0.018],[0.045,0.032,0.031,-0.031],[0.000,0.035,0.032,-0.035],[-0.045,0.026,0.025,-0.025],[-0.085,0.013,0.014,-0.012]], mat:(i,s)=>s>0.45&&i>0?'mantle':'white' },
    NECK:{ seg:3, r:t=>0.026-0.004*t, mat:(t,s)=>'white' },
    HEAD:{ root:[0,0.068,0.012], follow:0.4, r:0.031, l:1.25, w:0.95, mat:(i,s)=>s>0.30?'cap':'white', eye:[0,0], eyeSee:9, eyeTone:2, tip:[0,0.080,-0.004],
      bill:(r)=>[{ a:[0,0.034,-0.004],b:[0,0.082,-0.006],mat:'bill',tone:2 }],
      lines:[] },
    WING:{ root:[0.026,0.035,0.018], arm:0.085, fore:0.120, hand:0.185, chord:[0.095,0.100,0.088,0.062,0.012], lead:0.35, covert:0.55, under:(i,j)=>i===3&&j===1?'tip':'white', upper:(i,j)=>i===3||(i===2&&j===1)?'tip':'mantle',
      shell:[[0.062,0.012,0.028,0.028,0.018,0.030,0.000],[0.025,0.005,0.038,0.036,0.024,0.038,-0.008],[-0.030,0.004,0.034,0.031,0.022,0.033,-0.004],[-0.085,0.003,0.022,0.018,0.016,0.018,0.003],[-0.150,0.002,0.014,0.007,0.011,0.007,0.006]], shellMat:(i,j)=>i>=3||(i===2&&j===3)?'tip':'mantle' },
    TAIL:{ y:-0.080, z:0.004, len:0.130, quads:(t)=>{ const w=0.012+0.030*t; return [{ p:[[-0.012,0],[0.012,0],[0.012+w*0.4,0.045],[-0.012-w*0.4,0.045]], mat:'white' },{ p:[[0.002,0.040],[0.014+w*0.4,0.040],[0.014+w,0.135],[0.010+w,0.135]], mat:'white' },{ p:[[-0.014-w*0.4,0.040],[-0.002,0.040],[-0.010-w,0.135],[-0.014-w,0.135]], mat:'white' }]; } },
    LEG:{ hip:[0.016,-0.004,-0.022], up:0.038, low:0.045, track:0.018, foot:[0.012,0.02], tone:2 }, fish:0.075,
    creature:{ label:BODY.label, species_id_proposed:'bird.common_tern', length_m:0.33, wingspan_m:0.80, mass_kg:0.12, body_centre_z:{ stand:0.100 }, footprint_m:{ stand:[0.08,0.20], wings_open:[0.80,0.30] } },
    TRANSITIONS:[['fly','glide'],['glide','fly'],['fly','hover'],['glide','hover'],['hover','fly'],['hover','plunge'],['plunge','dip'],['dip','rise'],['dip','fly'],['rise','carry'],['rise','fly'],['carry','land'],['carry','fly'],['carry','hover'],['fly','land'],['glide','land'],['land','stand'],
      ['stand','walk'],['walk','stand'],['stand','preen'],['preen','stand'],['stand','call'],['call','stand'],['stand','stretch'],['stretch','stand'],['stand','sleep'],['sleep','stand'],['stand','takeoff'],['takeoff','fly'],
      ['stand','alert'],['walk','alert'],['preen','alert'],['call','alert'],['sleep','alert'],['alert','settle'],['settle','stand'],['alert','crouch'],['crouch','alarm'],['alarm','fly']],
    anchorsAt:{ stand:{anim:'stand'}, hover:{anim:'hover'}, carry:{anim:'carry'} }, SECTIONS:__SECTIONS__,
  };
