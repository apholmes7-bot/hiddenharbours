'use strict';
/* newbirds.cjs: birds the kits lack, each a look on a birds-2 bird (the way the kit makes its black-backed gull): the base bird's own source, then these lines, then the kit's painter. Nothing in the kit is changed.
   Nobody calls this file: lib/wild.cjs reads it, and K.bird('gannet', 'sit', 0, 'E') works as for any other bird. Sizes are true: metres bill to tail and across. */
const pose = 'const redo=(id,f)=>{ const c=CLIPS.find(q=>q.id===id); delete c.keys; c.pose=f; }, more=(id,n,ms,surface,f,o)=>CLIPS.push(Object.assign({ id, n, ms, loop:1, surface, gull:"stand", motion:{ v:0, vz:0, alt:[0,0] }, pose:f },o));\n';
const NEW = {
  /* a long white cigar, black hands to the wings, a buff head, a dagger bill, a pointed tail */
  gannet: ['seagull', `Object.assign(BODY,{ label:'NORTHERN GANNET', length_m:0.93, wingspan_m:1.75, mass_kg:3.0, standZ:0.250, perchZ:0.240, floatZ:0.050, draft:0.08 });
  Object.assign(MATS,{ buff:{ ramp:['#8a7040','#ad9058','#cfb279','#dfc896','#ead9b4'] }, tip:{ ramp:['#0f1112','#15181a','#1d2123','#262b2e','#30373a'] } });
  MATS.white.ramp=['#8d989d','#b3bdbf','#d8deda','#e9ece8','#f6f7f4']; MATS.breast.ramp=['#7b878d','#9aa6aa','#bdc6c6','#d2d8d5','#e4e8e4']; MATS.bill.ramp=['#4f5f68','#6d7f89','#93a6b0','#aebec6','#c8d4d9']; MATS.leg.ramp=['#121517','#1a1e21','#262c30','#333a3f','#414a50'];
  SP.TRUNK.st=SP.TRUNK.st.map(([y,w,a,b])=>[y*1.12,w*0.94,a*0.94,b*0.94]); SP.TRUNK.mat=(i,s)=>s<-0.35&&i<4?'breast':'white'; SP.NECK.mat=t=>t>0.25?'buff':'white'; SP.NECK.r=t=>0.046-0.008*t;
  Object.assign(SP.HEAD,{ r:0.044, l:1.40, front:0.17, mat:()=>'buff', tip:[0,0.140,-0.012], bill:()=>[{ a:[0,0.052,0.002],b:[0,0.140,-0.010],mat:'bill',tone:3 },{ a:[0,0.052,-0.016],b:[0,0.112,-0.018],mat:'bill',tone:1 }] });
  Object.assign(SP.WING,{ spot:null, arm:0.200, fore:0.230, hand:0.230, chord:[0.140,0.142,0.120,0.080,0.018], upper:(i,j)=>i>=2?'tip':'white', under:(i,j)=>i>=2?'tip':'white', shellMat:(i,j)=>i>=3?'tip':'white' });
  SP.TAIL.len=0.190; SP.TAIL.quads=(t)=>{ const w=0.026+0.028*t; return [{ p:[[-0.024,0],[0.024,0],[w,0.090],[-w,0.090]], mat:'white' },{ p:[[-w,0.090],[w,0.090],[0.006,0.190],[-0.006,0.190]], mat:'white' }]; };
  Object.assign(SP,{ scale:1.25, cell:[72,96], pivotY:66, billEdge:0 });
  redo('stand',i=>st({ pitch:0.42, z:0.205, hdz:0.110, hy:[0,0.6,-0.5][i], fl:[0.004,0], fr:[-0.012,0] }));
  redo('glide',i=>mk(AIR,N.out,{ f:0, dh:0.05+0.02*i, eh:0.02+0.02*i, ph:-0.04, sw:0.00, es:0.06, hs:0.26, tl:0.25, roll:i?-0.05:0.05, z:0.08 }));
  more('sit',3,900,'ground',i=>st({ lm:0, pitch:0.06, z:0.082, hdz:[0.105,0.112,0.100][i], hy:[0,0.7,-0.6][i] }));
  more('skypoint',2,700,'ground',i=>st({ pitch:0.55, z:0.215, hdy:0.026, hdz:0.165+0.006*i, na:1.3, ne:1.5, hp:1.30, dh:0.4 }));
  more('fence',3,380,'ground',i=>st({ pitch:0.46, z:0.210, hdy:0.070, hdz:0.140, na:1.0, ne:1.1, hp:[0.75,0.95,0.60][i], hy:[-0.2,0.15,0.25][i], dh:0.6 }));
  more('plunge',4,110,'air',i=>mk(N.down,[{ f:0, pitch:-0.55, dh:0.44, eh:0.30, ph:0.06, sw:0.30, es:0.10, hs:0.70, tl:0.3 },{ f:0, pitch:-1.10, dh:0.34, eh:0.20, ph:0.05, sw:0.62, es:0.40, hs:0.95, hdy:0.045, hdz:-0.080, na:-1.0, ne:-1.1, hp:-1.2 },{ f:0, pitch:-1.42, dh:0.16, eh:0.08, ph:0.02, sw:1.10, es:1.02, hs:1.30, hdy:0.018, hdz:-0.108, na:-1.35, ne:-1.45, hp:-1.45 },{ f:0, pitch:-1.48, dh:0.08, eh:0.03, ph:0.00, sw:1.28, es:1.30, hs:1.42, hdy:0.010, hdz:-0.112, na:-1.45, ne:-1.5, hp:-1.5 }][i]),{ loop:0, gull:'dive', motion:{ v:1, vz:-12, alt:[0,18] } });`],
  /* bolt upright, dark brown-black above, white below, a straight bill */
  murre: ['guillemot', `Object.assign(BODY,{ label:'COMMON MURRE', length_m:0.42, wingspan_m:0.70, mass_kg:1.0, standZ:0.190, perchZ:0.190 });
  MATS.black.ramp=['#0c0b0b','#141211','#1e1b19','#2a2623','#37322e']; MATS.white.ramp=['#7f888b','#a5aeaf','#ced4d2','#e3e7e4','#f3f5f2']; MATS.leg.ramp=['#0c0b0a','#151311','#221f1b','#302c26','#3e3932'];
  SP.TRUNK.st=SP.TRUNK.st.map(([y,w,a,b])=>[y,w*1.04,a,b*1.30]); SP.TRUNK.mat=(i,s)=>s<0.45?'white':'black'; SP.NECK.mat=(t,s)=>t<0.45&&s<0.2?'white':'black'; SP.WING.shell=SP.WING.shell.map(q=>[q[0],q[1],q[2]+0.006,q[3],q[4]+0.012,q[5]*0.94,q[6]+0.022]); SP.WING.shellMat=(i,j)=>'black'; SP.WING.upper=(i,j)=>'black'; SP.WING.under=(i,j)=>i<2?'white':'black';
  Object.assign(SP,{ scale:1.28, cell:[40,64], pivotY:46, exports:{} });
  redo('stand',i=>st({ pitch:1.12, z:0.142, hdz:0.068, hdy:0.030, hy:[0,0.65,0.15,-0.6][i], tl:0, ta:0.5 })); redo('perch',i=>st({ pitch:1.05, z:0.138, hdz:0.060, hy:i?-0.5:0.4 }));
  more('brood',2,900,'ground',i=>st({ lm:0, pitch:0.62, z:0.092, hdz:0.052, hy:i?0.5:-0.2 })); more('bow',2,420,'ground',i=>st({ pitch:0.8, z:0.140, hdy:0.052, hdz:i?0.006:0.030, na:0.2, ne:-0.6, hp:-0.7 }));`],
  /* small, white belly and face, a deep orange bill */
  puffin: ['guillemot', `Object.assign(BODY,{ label:'ATLANTIC PUFFIN', length_m:0.31, wingspan_m:0.55, mass_kg:0.45 });
  MATS.white.ramp=['#8f9696','#b3b9b8','#d7dbd8','#e9ecea','#f6f8f6']; MATS.bill.ramp=['#8a2f14','#b8441b','#e0602a','#ea8350','#f3a87e']; MATS.leg.ramp=['#8a3a12','#bb541a','#e67326','#ee9350','#f5b585'];
  SP.TRUNK.st=SP.TRUNK.st.map(([y,w,a,b])=>[y,w*1.10,a,b*1.35]); SP.TRUNK.mat=(i,s)=>s<0.45&&i>0?'white':'black'; SP.WING.shell=SP.WING.shell.map(q=>[q[0],q[1],q[2]+0.006,q[3],q[4]+0.012,q[5]*0.94,q[6]+0.022]); SP.WING.shellMat=()=>'black'; SP.WING.upper=()=>'black'; SP.WING.under=(i)=>i<2?'white':'black'; SP.HEAD.r=0.046; SP.HEAD.l=1.1; SP.HEAD.w=1.05; SP.HEAD.mat=(i,s)=>s>0.75||i===0?'black':'white';
  SP.HEAD.tip=[0,0.094,-0.006]; SP.HEAD.bill=()=>[{ a:[0,0.050,0.012],b:[0,0.094,0.006],mat:'bill',tone:3 },{ a:[0,0.050,-0.018],b:[0,0.092,-0.014],mat:'bill',tone:2 }];
  Object.assign(SP,{ scale:1, cell:[36,56], pivotY:40, exports:{} }); redo('stand',i=>st({ pitch:0.98, z:0.136, hdz:0.066, hy:[0,0.65,0.15,-0.6][i] }));`],
  /* a small neat gull: ink-dipped wing tips with no spot, black legs, a plain yellow bill */
  kittiwake: ['seagull', `Object.assign(BODY,{ label:'BLACK-LEGGED KITTIWAKE', length_m:0.40, wingspan_m:0.95, mass_kg:0.4, standZ:0.136, perchZ:0.130, floatZ:0.027 });
  MATS.mantle.ramp=['#55616b','#6b7883','#84929c','#99a6af','#aeb9c0']; MATS.leg.ramp=['#0d0f10','#15181a','#1f2426','#2b3134','#384044']; MATS.bill.ramp=['#7d741f','#a39a30','#c9c04a','#d8d070','#e6e09a'];
  SP.WING.spot=null; SP.WING.upper=(i,j)=>i===3?'tip':j===1&&i<2?'white':'mantle'; SP.WING.under=(i,j)=>i===3?'tip':'white'; SP.HEAD.r=0.052; SP.HEAD.tip=[0,0.100,-0.010]; SP.HEAD.bill=()=>[{ a:[0,0.056,-0.004],b:[0,0.104,-0.010],mat:'bill',tone:2 }];
  Object.assign(SP,{ scale:0.68, cell:[44,56], pivotY:38, exports:{} }); more('sit',3,900,'ground',i=>st({ lm:0, pitch:0.04, z:0.082, hdz:0.092, hy:[0,0.7,-0.6][i] }));`],
  /* sooty brown above, white below, long stiff wings held flat, tilting from side to side just over the swell */
  shearwater: ['seagull', `Object.assign(BODY,{ label:'GREAT SHEARWATER', length_m:0.48, wingspan_m:1.12, mass_kg:0.85 });
  MATS.mantle.ramp=['#2b2520','#3a322b','#4b4138','#5d5247','#6f6356']; MATS.tip.ramp=['#15120f','#1d1915','#27221d','#332d27','#403932']; MATS.bill.ramp=['#0d0f10','#15181a','#1f2426','#2b3134','#384044'];
  SP.WING.spot=null; SP.WING.upper=(i,j)=>i>=2||j===1?'tip':'mantle'; SP.WING.under=(i,j)=>j===1||i===3?'mantle':'white'; SP.WING.chord=[0.110,0.112,0.100,0.070,0.020]; SP.WING.shellMat=(i,j)=>i>=3?'tip':'mantle'; SP.TRUNK.mat=(i,s)=>s>0.15?'mantle':'white'; SP.HEAD.mat=(i,s)=>s>-0.15?'tip':'white'; SP.NECK.mat=(t,s)=>t>0.7?'tip':'white'; SP.TAIL.quads=()=>[{ p:[[-0.020,0],[0.020,0],[0.022,0.100],[-0.022,0.100]], mat:'tip' }]; SP.TAIL.len=0.100;
  Object.assign(SP,{ scale:0.82, cell:[52,64], pivotY:44, billEdge:0, exports:{} });
  redo('glide',i=>mk(AIR,N.out,{ f:0, dh:0.02, eh:-0.02, ph:-0.10, sw:-0.04, es:0.04, hs:0.14, tl:0, roll:i?-0.55:0.55, z:0.06 }));`],
  /* the crow half as big again: shaggy throat, a deep bill, a wedge for a tail */
  raven: ['crow', `Object.assign(BODY,{ label:'COMMON RAVEN', length_m:0.64, wingspan_m:1.28, mass_kg:1.2, standZ:0.255 });
  MATS.black.ramp=['#07080b','#0b0d11','#12151a','#1b1f26','#272c35']; MATS.back.ramp=['#14171c','#1c2027','#272d36','#343b46','#434b58'];
  SP.NECK.r=t=>0.050-0.006*t; SP.HEAD.r=0.043; SP.HEAD.tip=[0,0.122,-0.012]; SP.HEAD.bill=()=>[{ a:[0,0.046,0.008],b:[0,0.112,0.002],mat:'bill',tone:3 },{ a:[0,0.046,-0.012],b:[0,0.118,-0.012],mat:'bill',tone:2 }];
  SP.TAIL.len=0.165; SP.TAIL.quads=(t)=>{ const w=0.024+0.046*t; return [{ p:[[-0.022,0],[0.022,0],[w,0.105],[-w,0.105]], mat:'flight' },{ p:[[-w,0.105],[w,0.105],[0.010,0.165],[-0.010,0.165]], mat:'flight' }]; };
  Object.assign(SP,{ scale:1.38, cell:[60,88], pivotY:62 });`],
  /* low on the water: black head and dagger bill, a white collar, a back barred black and white */
  loon: ['cormorant', `Object.assign(BODY,{ label:'COMMON LOON', length_m:0.80, wingspan_m:1.30, mass_kg:4.0, floatZ:0.010 });
  MATS.white={ ramp:['#8a9494','#aeb7b5','#d3d9d5','#e6e9e5','#f4f6f2'] }; MATS.black.ramp=['#080b0c','#0e1314','#161c1e','#1f2729','#2b3538']; MATS.bill.ramp=['#0b0d0e','#131719','#1e2427','#2a3236','#374045']; MATS.eye.ramp=['#5a1712','#7a2018','#9c2c20','#b84a3a','#cf6d5c'];
  SP.TRUNK.st=SP.TRUNK.st.map(([y,w,a,b])=>[y,w*1.18,a*0.96,b]); SP.TRUNK.mat=(i,s)=>s<0.05&&i<4?'white':'black'; SP.NECK.r=t=>0.052-0.010*t; SP.NECK.mat=(t)=>t>0.30&&t<0.62?'white':'black'; SP.HEAD.r=0.046; SP.HEAD.lines=[]; SP.HEAD.tip=[0,0.128,-0.004]; SP.HEAD.bill=()=>[{ a:[0,0.054,0.000],b:[0,0.130,-0.004],mat:'bill',tone:2 }];
  SP.WING.shellMat=(i,j)=>j<2&&(i===1||i===3)?'white':'black'; SP.TAIL.len=0.060; SP.TAIL.quads=()=>[{ p:[[-0.024,0],[0.024,0],[0.022,0.060],[-0.022,0.060]], mat:'black' }];
  Object.assign(SP,{ scale:1, cell:[52,64], pivotY:46 });
  redo('float',i=>mk(FOLDW,W0,{ pitch:0.02, z:0.012+0.006*Math.sin(i/4*PI2), tl:0, ta:0 },{ hdy:0.044, hdz:0.158, na:1.05, ne:1.0, hp:0.03 },{ hy:[0,0.5,0.1,-0.45][i] }));
  more('wail',2,900,'water',i=>mk(FOLDW,W0,{ pitch:0.04, z:0.012, tl:0, ta:0 },{ hdy:0.074, hdz:0.118+0.012*i, na:0.9, ne:0.4, hp:0.28 }));`],
  /* a brown owl on a bough, facing you: a wide head with two tufts, yellow eyes */
  owl: ['eagle', `Object.assign(BODY,{ label:'GREAT HORNED OWL', length_m:0.55, wingspan_m:1.20, mass_kg:1.4, standZ:0.200, perchZ:0.200 });
  MATS.white={ ramp:['#5c4c3a','#776449','#94805f','#ab9775','#c0ae8d'] }; MATS.brown.ramp=['#2a211a','#3b2f25','#4e4032','#615140','#75634f']; MATS.dark.ramp=['#1d1713','#29211b','#372d24','#473b30','#584a3c']; MATS.eye.ramp=['#8a6a10','#b98f1c','#e8bd35','#f0cf62','#f6df90']; MATS.bill.ramp=['#141516','#1c1e20','#282b2e','#363a3e','#454a4f']; MATS.leg.ramp=MATS.white.ramp;
  SP.NECK.r=t=>0.082; SP.NECK.mat=t=>'brown'; SP.HEAD.r=0.098; SP.HEAD.l=0.86; SP.HEAD.w=1.10; SP.HEAD.front=0.05; SP.HEAD.mat=(i,s)=>i>=3?'white':'brown'; SP.HEAD.eye=[0.070,0.014]; SP.HEAD.tip=[0,0.100,-0.020]; SP.HEAD.bill=()=>[{ a:[0,0.088,-0.010],b:[0,0.098,-0.034],mat:'bill',tone:1 },{ a:[0.066,0.020,0.080],b:[0.082,0.020,0.136],mat:'dark',tone:1 },{ a:[-0.066,0.020,0.080],b:[-0.082,0.020,0.136],mat:'dark',tone:1 }];
  SP.TRUNK.mat=(i,s)=>s<-0.1&&i<5?'white':'brown'; SP.TAIL.quads=(t)=>{ const w=0.050+0.060*t; return [{ p:[[-0.040,0],[0.040,0],[w,0.15],[-w,0.15]], mat:'dark' }]; }; SP.TAIL.len=0.150;
  Object.assign(SP,{ scale:0.70, cell:[56,72], pivotY:50 }); SP.LEG=Object.assign({},SP.LEG,{ low:0.045, up:0.080 }); redo('perch',i=>sit({ z:0.215, hdy:0.030, hdz:0.092, na:1.1, ne:1.1, hp:-0.02, hy:[0,0.9,0.2,-1.0][i] }));`],
};
module.exports = { NEW, pose };
