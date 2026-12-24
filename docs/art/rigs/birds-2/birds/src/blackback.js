/* GREAT BLACK-BACKED GULL iso rig (Larus marinus): a look on the herring gull's new rig, 1.125 times its size. Same turntable (45deg
   steps CW, elev 40, 32 px = 1 m), flat stepped tones, no outline, no shadow baked. STRICT WORLD SCALE: 0.70 m bill to tail, 1.60 m span.
   What names it at 1x: a gull too big and too dark: slate-black back and wings, a clean white trailing edge, a bigger white spot at
   the tip, a heavy bill, slow beats. States, order and columns are the herring gull's.
   Assembled from birds/src/ by birds/tools/assemble.cjs: edit the source, not this file. Exposes globalThis.BlackBackIso. */
//@base seagull
  // ---- the look: what differs from the herring gull above ----
  Object.assign(BODY,{ label:'GREAT BLACK-BACKED GULL', length_m:0.70, wingspan_m:1.60, mass_kg:1.7, standZ:0.225, perchZ:0.214, floatZ:0.045, draft:0.06 });
  MATS.mantle.ramp=['#101417','#171c20','#20272c','#2a3238','#353f46'];
  MATS.breast.ramp=['#737e84','#8f999e','#b0b8b9','#c5cbca','#d9dddb'];
  SP.WING.spot=[0.50,0.90]; SP.WING.chord=[0.165,0.172,0.150,0.100,0.030]; SP.WING.covert=0.74;
  SP.lineWeight=0.6; SP.HEAD.r=0.050; SP.HEAD.eyeSee=0.36; SP.HEAD.bill=()=>[{ a:[0,0.054,0.002],b:[0,0.118,-0.004],mat:'bill',tone:2 },{ a:[0,0.054,-0.016],b:[0,0.108,-0.020],mat:'bill',tone:2 }];
  Object.assign(SP,{ file:'blackbackIsoRig.js', global:'BlackBackIso', scale:1.125, cell:[56,80], pivotY:56, exports:{} });
  for (const c of CLIPS){ if (c.id==='walk') c.motion.v=0.45; if (/^(fly|glide|swoop)$/.test(c.id)) c.ms=Math.round(c.ms*1.25); if (c.id==='fly') c.motion.v=8.5; }
  Object.assign(SP.creature,{ label:BODY.label, length_m:0.70, wingspan_m:1.60, mass_kg:1.7, body_centre_z:{ stand:0.225, perch:0.214, float:0.045 }, draft_m:0.06, footprint_m:{ stand:[0.18,0.34], wings_open:[1.60,0.45] } }); delete SP.creature.species_id; SP.creature.species_id_proposed='bird.great_black_backed_gull';
