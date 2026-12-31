/* HELICOPTER, PILOT AND FOUR, 9.5 M: the 78 m yacht's own. The soft one, like her mother: one smooth pale shell with a low band of dark glass swept round
   its nose, a cowl like a pebble over the engine, a waist, a slim boom, and the small tail rotor turning inside a round shroud in the fin.
   Four doors that open like a book, front and back. Slim curved skids. Three blades.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y nose, +z up; origin on the ground under the mast. */
(function (root) {
  'use strict';
  const LEN=9.5, BEAM=2.15, PX=32, W=440, H=380, cx=220, cy=222, FLOOR=0.52;
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], STONE=['#5d5b55','#79766e','#97938a','#b3aea3','#cbc6ba','#dfdacf','#f0ece2'], SAND=['#695b45','#887758','#a8946f','#c2ae88','#d6c5a3','#e6d9bd','#f3ead5'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'];
  const WEARS={
    'midnight-pearl':{ name:'Midnight and Pearl', hull:'#22365c', boot:'#7c2f28', line:PEARL, shell:PEARL, accent:'#c9b07a', crown:PEARL, teak:TEAKS, cush:'#d9d2c2', cush2:'#3f6480', padg:'#4a5a66', note:'her mother’s own colours: a pearl shell, a midnight belly, a gold line' },
    'spruce-cream':{ name:'Spruce and Cream', hull:'#1f4a40', boot:'#5a3428', line:SAND, shell:SAND, accent:'#b88f45', crown:SAND, teak:TEAKS, cush:'#e4dcc8', cush2:'#8a5a34', padg:'#55605a', note:'cream over spruce, leather seats' },
    'oxblood-ivory':{ name:'Oxblood and Ivory', hull:'#5e2430', boot:'#23303f', line:PEARL, shell:STONE, accent:'#c9b07a', crown:STONE, teak:TEAKS, cush:'#dcd5c6', cush2:'#7c3b42', padg:'#565a60', note:'ivory over oxblood, wine seats' },
    'fog-copper':{ name:'Fog and Copper', hull:'#93a5a9', boot:'#33424a', line:'#a9603a', shell:PEARL, accent:'#a9603a', crown:PEARL, teak:TEAKS, cush:'#cfd3cf', cush2:'#a9603a', padg:'#46545c', note:'pearl over fog grey with a copper line' },
    'white-seaglass':{ name:'White and Sea Glass', hull:'#dfe5e0', boot:'#2f7f80', line:'#5fa8a2', shell:PEARL, accent:'#5fa8a2', crown:PEARL, teak:TEAKS, cush:'#e2ddd0', cush2:'#5fa8a2', padg:'#4a6268', note:'white all over with a sea-glass line' },
  };
  const EXTRA_MATS={ oil:'#d3a035' }, SEAT=0.22, ROCK_={ frames:12, rollA:1.4, pitchA:0.9, heaveA:1.0, period:4.2 };       // SEAT: her seats are low, so that heads stay under the roof. ROCK_: the sway of her while she hangs in the air; on the deck she stands still
  const META={ rig:'heliShroudIsoRig', sym:'HeliShroudIso', hull:'heli_shroud', label:'Helicopter, pilot and four, 9.5 m', kind:'aircraft', sole:FLOOR, spawn:[1.60,1.55,0], reach:1.75, rock:ROCK_,
    helm:{ x:0.36, y:1.62, z:FLOOR+SEAT, label:'Pilot’s seat', prompt:'Take the controls' },
    spec:{ loa:9.5, beam:2.15, bodyBeam:1.73, height:2.84, rotorDiameter:10.0, blades:3, engines:1, seats:5, belongsTo:'superyacht_78' },
    levels:[{ id:'hull', deck:'ground', lv:'hull', sole:0, ceil:null, kind:'open', soleZ:0, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'she stands on the ground or on her pad' } }],
    cuts:[['ground','she stands whole',[]],['cabin','roof, glass and rotor lifted: the seats',['top']]],
    craft:{ rotorR:5.0, tailR:6.2, skidR:2.55, discLow:2.60, hub:[0,0,2.725], length:9.5, height:2.84, seats:5, ties:[[-1.554,-1.554],[1.554,-1.554],[1.554,1.554],[-1.554,1.554]] } };
  //@@AIR
  const S2=[-1,1], YB=0.10;                                                                       // YB: the wall behind the seats
  // ==== her lines ====
  const YF=2.92;                                                                                 // where the glass ends on the nose
  const body=bodyOf({ top:[[-5.3,1.60],[-4.5,1.575],[-3.5,1.57],[-2.6,1.60],[-1.9,1.67],[-1.0,1.83],[0,1.96],[0.8,2.00],[1.3,1.96],[1.7,1.86],[2.2,1.64],[2.6,1.42],[2.92,1.24],[3.12,1.11],[3.24,0.99],[3.3,0.82]],
    bot:[[-5.3,1.30],[-4.5,1.24],[-3.5,1.13],[-2.6,0.98],[-1.9,0.76],[-1.2,0.52],[-0.5,0.40],[0.5,0.36],[1.8,0.37],[2.4,0.41],[2.8,0.48],[3.1,0.60],[3.24,0.70],[3.3,0.82]],
    mid:[[-5.3,1.45],[-3.5,1.35],[-2.6,1.28],[-1.6,1.10],[-0.6,0.92],[0.5,0.86],[2,0.84],[3.3,0.82]],
    wide:[[-5.3,0.13],[-4.5,0.155],[-3.5,0.19],[-2.6,0.25],[-1.9,0.40],[-1.2,0.62],[-0.5,0.79],[0.3,0.865],[1.2,0.86],[1.9,0.81],[2.4,0.725],[2.8,0.58],[3.05,0.42],[3.18,0.29],[3.25,0.18],[3.3,0]], pu:[[-3,2.0],[-1,2.4],[1.5,2.5],[3,2.2]], pl:[[-3,2.0],[0,2.7],[3,2.2]] });
  // the accent line: low along the cabin, then up over the waist, so that the dark of the belly takes the boom and runs into the fin
  const zAcc=curve([[-5.3,1.60],[-4.5,1.54],[-3.5,1.42],[-2.4,1.24],[-1.2,1.00],[0,0.86],[1.5,0.80],[2.6,0.80],[3.3,0.82]]), zSill=curve([[-5.3,1.62],[-4.5,1.57],[-3.5,1.50],[-2.4,1.42],[-1.2,1.35],[-0.72,1.29],[0,1.16],[1,1.07],[3.3,1.04]]), zEave=curve([[-5.3,1.63],[-3.5,1.55],[-2.4,1.54],[-1.2,1.50],[-0.72,1.50],[0,1.60],[0.8,1.67],[1.6,1.70],[3.3,1.70]]);
  // the lower edge of the glass runs level along her sides, then round over the nose
  const aSill=(y)=>{ const a=body.aZ(y,Math.min(zSill(y),body.top(y))), t=clamp01((y-1.55)/(YF-1.55)); return y>=YF-1e-6?1:lerp(a,1,1-Math.pow(1-Math.pow(t,2.6),1/2.0)); }, aEave=(y)=>Math.max(aSill(y),body.aZ(y,zEave(y)));
  const aA=(d)=>(y)=>body.aZ(y,Math.min(body.top(y),zAcc(y)+d*(0.55+0.45*sm(-4.2,-1.6,y)))), ROWS=[()=>-0.82,()=>-0.60,()=>-0.44,(y)=>body.aZ(y,0.57),(y)=>lerp(body.aZ(y,0.57),aA(-0.05)(y),0.5),aA(-0.05),aA(0.05),(y)=>lerp(aA(0.05)(y),aSill(y),0.5),aSill,(y)=>lerp(aSill(y),aEave(y),0.5),aEave].concat([0.22,0.42,0.60,0.76,0.90].map(t=>(y)=>lerp(aEave(y),1,t))), R_={ door:3, a0:5, a1:6, sill:8, eave:10, top:15 };
  const lean=broken([[0,0],[1.08,-0.10],[1.60,-0.30],[2.10,-0.55],[2.5,-0.28],[2.8,0]]), COLS=[-5.05,-4.7,-4.35,-4.0,-3.65,-3.3,-3.0,-2.7,-2.4,-2.1,-1.85,-1.6,-1.35,-1.1,-0.9,-0.72,-0.5,-0.2,YB,0.34,0.58,0.83,1.08,1.34,1.60,1.85,2.10,2.36,2.58,2.74,2.86,YF,3.0,3.08,3.16,3.22,3.27,3.3].map(y=>[y,lean(y)]);
  const K=(y)=>COLS.findIndex(c=>Math.abs(c[0]-y)<1e-6), KB=K(YB), KD=K(1.08), KA=K(2.10), KQ=K(-0.72), KS=K(2.74), KF=K(YF);
  const isGlass=(k,i)=>i>=R_.sill&&(k>=KA?k<KF:k>=KQ&&i<R_.eave), DOOR=(k,i)=>i>=R_.door&&i<R_.eave&&k>=KB&&k<KA?(k>=KD?'F':'A'):null;
  const HULLB=0.5, SHB=0.25, GLB=-1.5;
  // the panes at her sides are painted as the yachts' lit rooms are: dark by day, amber at night while someone is aboard. The windscreen stays dark, and so does a leaf's inner side
  const UNLIT=[], warm=(l)=>{ const f=l.find(q=>q.mat==='glas'&&q.db>0.01); if(f){ UNLIT.push(Object.assign({},f,{ db:f.db+0.01 })); f.mat='win'; } return l; };
  // a leaf that stands open no longer hangs before the lit room
  const dark=(l)=>l.map(f=>f.mat==='win'?Object.assign({},f,{ mat:'glas' }):f);
  const herPaint=(k,i)=>i>=R_.a0&&i<R_.a1?['accent',0.5]:i<R_.a0&&i>=-1?['hull',HULLB]:['shell',SHB];
  const where=(k,i,s)=>{ const d=s?DOOR(k,i):null, up=k>=KB&&i>=R_.sill; return d?d+(s<0?'P':'S')+(up?'g':'l'):up?'roof':'body'; }, screen=(k,i)=>k>=KA&&k<KF&&i>=R_.sill;
  const net=body.net(COLS,ROWS,(k,i,s)=>{ if(isGlass(k,i)) return null; const m=herPaint(k,i); return [m[0],m[1],0,where(k,i,s)]; }), NP=net.P, zP=(k,i)=>[NP[k][i][0],body.sec(...NP[k][i])[1]];
  at('hull','shell'); add(net.lists.body); at('top','roof'); add(net.lists.roof);
  // the windscreen: three broad panes, one before and one round each corner, their edges on her lines
  { const g=(s,k,i,o)=>body.p(s,NP[k][i][0],NP[k][i][1],o), SP=12; const pane_=(o)=>[...S2.map(s=>[...rng(KA,KS).map(k=>g(s,k,R_.sill,o)),...rng(SP,R_.sill+1).map(i=>g(s,KA,i,o))]),[...rng(KS,KF).map(k=>g(1,k,R_.sill,o)),...rng(KF-1,KS).map(k=>g(-1,k,R_.sill,o)),...rng(SP,R_.top).map(i=>g(-1,KA,i,o)),...rng(R_.top,SP).map(i=>g(1,KA,i,o))]];
    at('top','roof'); const dir=[[-1,0.6,0.8],[1,0.6,0.8],[0,1,1]]; pane_(0).forEach((v,i)=>add(glassPane(v,dir[i]))); for(const s of S2){ const a=g(s,KS,R_.sill,0.004), b=g(s,KA,SP,0.004), h=0.024; add(fc([],[[a[0]-h,a[1],a[2]],[a[0]+h,a[1],a[2]],[b[0]+h,b[1],b[2]],[b[0]-h,b[1],b[2]]],'steel',0.2,0.03,[0,0.5,1])); } }
  // the inside: a lining under the skin, the floor, the wall behind the seats
  const TH=0.045, lin=body.net(COLS.slice(KB),ROWS,(k,i,s)=>{ k+=KB; if((i<R_.door-1&&COLS[k][0]<2.3)||screen(k,i)) return null; if(isGlass(k,i)) return null; return [i>=R_.sill?'crown':'cush',-1.0,0,where(k,i,s)]; },{ off:-TH, inw:1 });
  at('hull','lining'); add(lin.lists.body); at('top','lining'); add(lin.lists.roof);
  { const Y=[YB,0.6,1.2,1.7,2.1,2.4,2.62,2.78,2.88], w=(y)=>Math.max(0.05,body.x(y,FLOOR)-0.012); at('hull','floor'); add(fc([],Y.map(y=>[w(y),y,FLOOR]).concat(Y.slice().reverse().map(y=>[-w(y),y,FLOOR])),'padg',0.4,0,[0,0,1])); }
  // ==== the cowl over the engine: a pebble on her back ====
  const cowl=bodyOf({ top:[[-2.9,1.56],[-2.3,1.77],[-1.5,2.06],[-0.7,2.25],[0,2.30],[0.5,2.25],[0.9,2.15],[1.2,2.03],[1.38,1.92],[1.45,1.82]], bot:1.40, mid:[[-2.9,1.44],[-1.5,1.60],[0,1.74],[1.45,1.80]], wide:[[-2.9,0.10],[-2.3,0.22],[-1.5,0.37],[-0.6,0.47],[0,0.48],[0.5,0.45],[0.9,0.37],[1.2,0.25],[1.38,0.13],[1.45,0]], pu:2.3 });
  const CROWS=[-0.1,0.14,0.30,0.45,0.60,0.75,0.90].map(a=>()=>a), CCOLS=[-2.9,-2.65,-2.4,-2.15,-1.9,-1.65,-1.4,-1.15,-0.9,-0.65,-0.4,-0.15,YB,0.3,0.5,0.7,0.88,1.04,1.18,1.29,1.38,1.43,1.45].map(y=>[y,0]), cn=cowl.net(CCOLS,CROWS,(k,i)=>i===-1?null:['shell',SHB+0.1,0,CCOLS[k][0]>=YB-1e-6?'roof':'body']);
  at('hull','shell'); add(cn.lists.body); at('top','roof'); add(cn.lists.roof);
  at('hull','wall'); add(fc([],body.wall(YB,body.aZ(YB,FLOOR),-0.03,8),'cush',-0.7,0,[0,1,0])); add(fc([],cowl.wall(YB,-0.1,-0.03,5),'iron',0.2,0.01,[0,1,0]));
  at('hull','shell'); for(const s of S2) add(warm(body.pane(s,NP,KQ,KB,R_.sill,R_.eave,0.03,{ fb:SHB+0.2 })));                 // the small fixed window behind the doors
  // ==== the doors: two leaves a side that open like a book ====
  // the edge of an opening: up its two sides and along its foot or its head, nothing across it at the height of the sill
  const DT=0.05, reveal=(s,k0,k1,i0,i1,top)=>{ const f=[], q=(k,i,o)=>body.p(s,NP[k][i][0],NP[k][i][1],o), run=(a,b,w)=>fc(f,[q(...a,0),q(...b,0),q(...b,-TH),q(...a,-TH)],'shell',-0.9,0,w); for(let k=k0;k<k1;k++) run([k,top?i1:i0],[k+1,top?i1:i0],[0,0,top?-1:1]); for(let i=i0;i<i1;i++){ run([k0,i],[k0,i+1],[0,1,0]); run([k1,i],[k1,i+1],[0,-1,0]); } return f; };
  for(const s of S2) for(const d of ['F','A']){ const q=d+(s<0?'P':'S'), k0=d==='F'?KD:KB, k1=d==='F'?KA:KD, f=d==='F', py=f?NP[KA][R_.door][0]:YB, px=body.x(py,0.80)-0.03, ang=s*(f?68:-78)*DEG, id='door'+(f?'Fore':'Back')+(s<0?'Port':'Star');
    at('hull','lining'); add(reveal(s,k0,k1,R_.door,R_.sill,0)); at('top','lining'); add(reveal(s,k0,k1,R_.sill,R_.eave,1));
    for(const up of [0,1]){ const r0=up?R_.sill:R_.door, r1=up?R_.eave:R_.sill, L_=(net.lists[q+(up?'g':'l')]||[]).concat(lin.lists[q+(up?'g':'l')]||[],body.edge(s,NP,k0,k1,r0,r1,DT,'shell',-0.6,1));
      if(up) L_.push(...warm(body.pane(s,NP,k0,k1,r0,r1,0.045,{ fb:SHB+0.2 }))); for(let i=r0;i<r1;i++) for(const k of [k0,k1]){ const m=herPaint(k0,i); L_.push(...body.seam(s,NP,k,i,i+1,0.036,m[0],m[1]-1.2)); }
      if(!up) for(let k=k0;k<k1;k++) L_.push(...body.line(s,[zP(k,r0),zP(k+1,r0)],0.034,'hull',HULLB-1.3));
      if(!up){ const hy=f?1.18:0.98, h2=hy+(f?0.19:-0.19), hz=(y)=>zSill(y)-0.10; L_.push(...body.mark(s,[[hy,hz(hy)],[h2,hz(h2)],[h2,hz(h2)+0.05],[hy,hz(hy)+0.05]],'iron',1.2)); }
      part({ id:id+(up?'Glass':''), group:'doors', lv:up?'top':'hull', ro:'part', pivot:[s*px,py,0.6], axis:[0,0,1], range:[0,Math.round(ang/DEG)], note:(f?'the pilot’s row':'the back row')+', '+(s<0?'port':'starboard')+(up?': the glass of the leaf':': the leaf below its glass'), build:(t)=>t<=0?moved(L_,p=>p):moved(dark(L_),turnZ([s*px,py],ang*t)) }); } }
  // ==== the seats and what the pilot holds ====
  at('hull','fit'); for(const [id,x] of [['helm',0.36],['mate',-0.36]]) add(chair({ id, x, y:1.62, z:FLOOR, w:0.50, d:0.50, h:SEAT, bh:0.56, c:'cush2', post:0 })); add(bench({ id:'back', x0:-0.72, x1:0.72, y0:0.16, y1:0.70, z:FLOOR, back:'s', c:'cush2', seats:3, h:SEAT, bh:0.56 }));
  add(dash({ x0:-0.50, x1:0.50, y:2.24, z:FLOOR, d:0.36, h:0.50, lean:0.18, n:3, m:'iron' })); add(cbox(-0.09,0.09,1.42,2.26,FLOOR,FLOOR+0.24,0.03,'iron',{ bs:0.4, bt:1.2 }));
  add(bar([[0.36,2.02,FLOOR],[0.36,1.98,0.78],[0.36,1.91,0.92]],0.018,'iron',0.6)); add(cbox(0.325,0.395,1.87,1.93,0.90,1.00,0.015,'iron',{ bs:1, bt:2 })); add(bar([[0.13,1.36,0.62],[0.12,1.80,0.82]],0.018,'iron',1)); for(const x of [0.27,0.45]) add(box(x-0.05,x+0.05,2.16,2.19,FLOOR+0.05,FLOOR+0.20,'steel',{ bs:0 }));
  // what her people leave in her: a headset on the pilot's seat, a folded chart between the seats, a soft bag on the floor, an oilskin over one end of the bench and a striped blanket over the other
  { const T=FLOOR+SEAT+0.56, y=1.43, h=0.36, B=[0,0.98,FLOOR]; add(bar(bow3([h-0.105,y,T+0.07],[h,y,T+0.32],[h+0.105,y,T+0.07],6),0.022,'iron',1.6)); for(const s of S2) add(cbox(h+s*0.11-0.035,h+s*0.11+0.035,y-0.05,y+0.05,T,T+0.12,0.015,'iron',{ bs:1, bt:2 }));
    add(cbox(-0.12,0.08,1.86,2.14,FLOOR+0.24,FLOOR+0.265,0.01,'cush',{ bs:0, bt:1.2 })); add(cbox(B[0]-0.23,B[0]+0.23,B[1]-0.11,B[1]+0.11,B[2],B[2]+0.23,0.07,'teak',{ bs:-0.6, bt:0.5 })); for(const s of S2) add(cbox(B[0]+s*0.12-0.025,B[0]+s*0.12+0.025,B[1]-0.118,B[1]+0.118,B[2],B[2]+0.242,0.05,'teak',{ bs:-2.4, bt:-1.6 }));
    const over=(x0,x1,d,m,b)=>cbox(x0,x1,0.145,0.30,T-d,T+0.03,0.03,m,{ bs:b, bt:b+0.9 }); add(over(0.30,0.60,0.30,'oil',0)); add(cbox(0.53,0.61,0.295,0.34,T-0.42,T-0.02,0.02,'oil',{ bs:-0.9 })); add(over(-0.64,-0.28,0.24,'cush',0)); for(const x of [-0.56,-0.36]) add(cbox(x-0.03,x+0.03,0.14,0.306,T-0.243,T+0.036,0.02,'accent',{ bs:0.2, bt:1 })); }
  // a warm lamp high on the wall behind the bench
  airLamp('cabin','room',[0,YB+0.045,1.66],{ dir:[0,0.45,-0.89], hx:0.12, hy:0.035, hz:0.04, reach:2.2 }); add(cbox(-0.14,0.14,YB+0.004,YB+0.095,1.70,1.725,0.01,'steel',{ bt:0.6, bot:1 }));
  // ==== the tail: a slim boom, a plate across it with turned-up ends, the fin with the small rotor inside its ring ====
  at('hull','shell'); const TC=[0,-5.55,1.45], TR=0.47;
  add(duct({ c:TC, r:TR, lip:0.09, th:0.13, tl:0.17, te:0.035, line:[[-4.80,1.26],[-4.98,1.02],[-5.28,0.83],[-5.6,0.75],[-5.9,0.82],[-6.12,1.07],[-6.2,1.42],[-6.16,1.78],[-6.12,2.05],[-6.17,2.44],[-6.10,2.55],[-5.86,2.53],[-5.5,2.27],[-5.15,1.93],[-4.80,1.66]], mat:()=>['hull',HULLB], ring:['accent',0.6], wall:['iron',0.6], edge:0.3 }));
  { const yL=(x)=>-4.05-0.22*Math.abs(x), ch=(x)=>0.44-0.12*Math.abs(x), Z=1.46, w=0.92; const f=[]; for(const s of S2){ const q=(x,t,z)=>[s*x,yL(x)-ch(x)*t,Z+z]; fc(f,[q(0.1,0,0),q(w,0,0),q(w,0.35,0.028),q(0.1,0.35,0.035)],'shell',0.4,0,[0,0,1]); fc(f,[q(0.1,0.35,0.035),q(w,0.35,0.028),q(w,1,0),q(0.1,1,0)],'shell',0.1,0,[0,0,1]); fc(f,[q(0.1,0,0),q(w,0,0),q(w,1,-0.01),q(0.1,1,-0.01)],'shell',-0.9,0,[0,0,-1]);
      const E=(y,z,h)=>[s*(w+h),y,z], y0=yL(w)+0.04, P=[[y0-0.02,1.36],[y0-0.40,1.30],[y0-0.52,1.80],[y0-0.30,1.84]]; for(const h of [0.022,-0.022]) fc(f,P.map(([y,z])=>E(y,z,h)),'hull',HULLB,0.01,[s*h,0,0]); for(let i=0;i<4;i++){ const a=P[i], b=P[(i+1)%4]; fc(f,[E(...a,-0.022),E(...b,-0.022),E(...b,0.022),E(...a,0.022)],'hull',HULLB+0.3,0,[0,b[1]-a[1],a[0]-b[0]]); } } add(f); }
  // ==== the skids ====
  at('hull','fit'); add(skids({ x:1.03, y0:-1.05, y1:1.68, toe:[2.30,0.38], r:0.040, leg:0.040, mat:'iron', b:1.4, lb:1.7, legs:[[1.32,0.30,0.40,0.05],[-0.50,0.30,0.42,-0.05]] }));
  // ==== the rotors ====
  rotor({ c:[0,0,2.725], r:5.0, n:3, w:0.27, wt:0.20, root:0.60, droop:0.10, rest:Math.PI, mat:'iron', tip:'accent', th:0.05, hub:()=>{ const f=[]; f.push(...cyl([0,0,2.20],[0,0,2.64],0.075,0.065,6,'steel',0)); f.push(...cyl([0,0,2.64],[0,0,2.76],0.17,0.17,8,'iron',0.6)); f.push(...cyl([0,0,2.76],[0,0,2.84],0.16,0.09,8,'steel',-0.3)); for(let k=0;k<3;k++){ const a=k*2*Math.PI/3, d=[Math.sin(a),Math.cos(a)]; f.push(...beam([d[0]*0.12,d[1]*0.12,2.72],[d[0]*0.66,d[1]*0.66,2.725],0.17,0.10,'steel',-1.5,{ w2:0.12, h2:0.07 })); } return f; } });
  // the small rotor in its ring. Behind it, across the ring, one flat dark plate, the same tone from both sides, so that the blades read clear of whatever lies beyond her
  { const T=tailRotor({ c:TC, r:TR-0.03, n:6, w:0.17, w0:0.07, mat:'steel' }), [x,y,z]=TC, r=TR-0.03, P=(a,q,u,h)=>[x+h,y+Math.cos(a)*q-Math.sin(a)*u,z+Math.sin(a)*q+Math.cos(a)*u], hub=()=>cyl([x-0.07,y,z],[x+0.07,y,z],0.10,0.10,8,'steel',0.2,{ caps:2 });
    at('hull','trim'); for(const d of S2) add(fc([],ngon(20,TR,(a,b)=>[x+d*0.004,y+a,z+b]),'iron',-9,0,[d,0,0]));
    const fan=(a0,w,b)=>{ const f=hub(); for(let k=0;k<6;k++) for(const d of S2){ const a=a0+k*Math.PI/3; fc(f,[P(a,0.07,-0.04,d*0.04),P(a,0.07,0.04,d*0.04),P(a,r,w/2,d*0.04),P(a,r,-w/2,d*0.04)],'steel',b,0,[d,0,0]); } return f; };
    T.still=()=>fan(0.3,0.15,0.8); T.slow=(k)=>fan(0.3+(k%8)*0.35,0.20,0.8);
    // at speed: three broad arcs near the rim and three nearer the hub, each drawn out thin behind
    T.fast=(k)=>{ const f=hub(), n=8; for(const [q,w0,w1,len,o] of [[r,0.05,0.13,1.45,0],[r*0.60,0.05,0.10,1.30,1.05]]) for(let i=0;i<3;i++){ const a=o+i*2*Math.PI/3+(k%4)*Math.PI/6; for(let t=0;t<n;t++){ const u=a+len*t/n, v=a+len*(t+1)/n, A=lerp(w0,w1,t/n), B=lerp(w0,w1,(t+1)/n); for(const d of S2) fc(f,[P(u,q,0,d*0.04),P(v,q,0,d*0.04),P(v,q-B,0,d*0.04),P(u,q-A,0,d*0.04)],'steel',0.4,0,[d,0,0]); } } return f; }; }
  // ==== what makes her a machine: intakes, the pipe, seams, the ring at the mast, steps ====
  at('top','roof'); for(const s of S2){ add(cowl.slot(s,0.38,1.14,0.21,0.17,'shell',-1.1,0.006,0.008)); add(cowl.slot(s,0.45,1.09,0.21,0.125,'iron',-0.6,0.010,0.016)); }
  add(cyl([0,0,2.24],[0,0,2.42],0.23,0.12,10,'shell',0.1,{ bc:0.4 }));
  const EX=[[0,-1.62,1.93],[0,-2.12,2.00]]; at('hull','fit'); add(cyl(EX[0],EX[1],0.13,0.125,10,'iron',0.8,{ caps:0 })); add(cyl([0,EX[1][1]+0.05,EX[1][2]-0.007],EX[1],0.145,0.145,10,'iron',2.2,{ mc:'iron', bc:-2 }));
  at('hull','trim'); for(const s of S2){ add(body.hoop(s,-2.42,0.02,1,0.040,'shell',-0.7)); add(cowl.slot(s,-1.42,-0.86,0.30,0.075,'iron',0.4)); add(cowl.hoop(s,-0.62,0.02,1,0.040,'shell',-0.7));
    const c=[[-1.0,1.10],[-0.98,1.26],[-1.52,1.34],[-1.56,1.18]]; for(let i=0;i<4;i++){ const a=c[i], b=c[(i+1)%4]; add(body.line(s,[a,[(a[0]+b[0])/2,(a[1]+b[1])/2],b],0.040,'shell',-0.75)); } }      // the locker for bags behind the cabin
  at('hull','fit'); for(const s of S2){ const x=0.88, y=1.10; add(cbox(s*x-0.08,s*x+0.08,y-0.25,y+0.25,0.245,0.275,0.03,'iron',{ bs:0.4, bt:1.6, bot:1 })); }
  // ==== her lamps ====
  at('hull','trim'); add(body.over([[-0.10,3.262],[0.10,3.262],[0.19,3.215],[0.215,3.13],[0.17,3.05],[-0.17,3.05],[-0.215,3.13],[-0.19,3.215]],'iron',0.4,0.020,0.010)); for(const s of S2){ const id=s<0?'port':'star'; add(body.over([[s*0.012,3.215],[s*0.075,3.213],[s*0.125,3.18],[s*0.135,3.135],[s*0.10,3.10],[s*0.012,3.10]],'glow',0.8,0.042,0.016)); const p=body.p(s,3.155,body.aX(3.155,0.075),0.02); LAMPS.push({ id:'landing_'+id, kind:'flood', x:p[0], y:p[1], z:p[2], dir:[s*0.08,0.80,-0.59], lv:'hull', colour:LAMP_COL.flood, reach:9, part:null });
    airLamp('nav_'+id,id,[s*0.965,-4.62,1.845],{ dir:[s,0.3,0], hx:0.045, hy:0.075, hz:0.04 }); }
  airLamp('nav_tail','stern',[0,-6.155,1.86],{ dir:[0,-1,0], hx:0.04, hy:0.045, hz:0.05 }); airLamp('beacon','mast',[0,-5.97,2.575],{ dir:[0,0,1], hx:0.035, hy:0.07, hz:0.035, reach:1.2 });
  // ==== nobody aboard at night ====
  part({ id:'unlit', lv:'top', ro:'part', pivot:[0,0,0], axis:[0,0,1], note:'0 someone aboard: at night the panes at her sides are lit; 1 nobody aboard: they are dark. Doors shut; by day the two are the same', build:(t)=>t<=0?[]:UNLIT.map(f=>Object.assign({},f)) });
  // ==== tied down for the night: a fitted cloth over the glass and the engine, a bung in the pipe, socks on the blades and straps to four rings ====
  part({ id:'cover', lv:'top', ro:'part', pivot:[0,0,0], axis:[0,0,1], note:'0 nothing; 1 tied down: cloth over glass and engine, the blades strapped to four rings in the deck. Doors shut and rotors still', build:(t)=>{ if(t<=0) return []; const f=[], G=0.05, C='cush2', y0=-0.98, y1=3.17, hem=(y)=>{ const z=lerp(1.0,0.90,sm(1.5,3,y))+0.16*sm(0.6,-1.0,y), a=body.aZ(y,Math.min(z,body.top(y))), u=clamp01((y-2.6)/(y1-2.6)); return y>=y1-1e-6?1:lerp(a,1,1-Math.sqrt(1-Math.pow(u,3))); };
      const YS=[y0,-0.72,-0.45,-0.2,0.1,0.4,0.7,1.0,1.3,1.6,1.9,2.15,2.4,2.6,2.78,2.92,3.03,3.11,3.15,y1], rows=[0,0.12,0.24,0.36,0.48,0.60,0.72,0.84,0.94].map(q=>(y)=>lerp(hem(y),1,q)), N_=body.net(YS.map(y=>[y,0]),rows,(k,i)=>i===-1?null:[C,i===0?-0.55:0.1],{ off:G }); f.push(...N_.lists.body);
      const M_=cowl.net([-1.55,-1.3,-1.05,-0.8,-0.5,-0.2,0.1,0.4,0.7,0.9,1.06,1.2,1.3,1.38,1.43,1.45].map(y=>[y,0]),CROWS,(k,i)=>i===-1?null:[C,0.1],{ off:G }); f.push(...M_.lists.body); f.push(...cyl([0,0,2.30],[0,0,2.48],0.28,0.155,10,C,-0.2,{ bc:0.2 })); f.push(...cyl([0,EX[1][1]+0.02,EX[1][2]],[0,EX[1][1]-0.05,EX[1][2]+0.01],0.16,0.13,10,'accent',0.4,{ bc:0.6 }));
      for(const s of S2){ for(const y of [0.55,1.62]) f.push(...body.hoop(s,y,hem(y),0.96,0.03,C,-0.95,0.02,G+0.006)); f.push(...cowl.hoop(s,-0.55,0.05,0.97,0.03,C,-0.95,0.02,G+0.006)); f.push(...cowl.hoop(s,-1.53,0,1,0.06,'cush',0,0.02,G+0.006)); f.push(...body.hoop(s,y0+0.02,hem(y0),0.70,0.06,'cush',0,0.02,G+0.006)); for(const y of [1.15,-0.15]) f.push(...body.hoop(s,y,-0.95,hem(y),0.05,'iron',0.8,0.02,0.012)); }
      // the blades: a sock on each tip, straps from the socks down to the rings
      const Z=(q)=>2.725-0.10*Math.pow(q/5,2), tip=(k,q,u)=>{ const a=Math.PI+k*2*Math.PI/3; return [Math.sin(a)*q+Math.cos(a)*(u||0),Math.cos(a)*q-Math.sin(a)*(u||0)]; }, ties=META.craft.ties, eye=(p)=>{ for(const [a,b] of [[-0.05,0],[0.05,0]]) f.push(...tube([p[0]+a,p[1],0.01],[p[0]+a*0.4,p[1],0.09],0.018,'steel',0.4)); };
      for(let k=0;k<3;k++){ const a=tip(k,4.42), b=tip(k,5.03); f.push(...beam([...a,Z(4.42)],[...b,Z(5.0)],0.29,0.10,C,0.5,{ w2:0.27, db:0.03 })); }
      const st=(k,q,j)=>{ const a=tip(k,q), p=ties[j]; f.push(...tube([a[0],a[1],Z(q)-0.04],[p[0],p[1],0.08],0.024,C,-9)); }; st(0,4.5,0); st(0,4.5,1); st(1,4.5,3); st(2,4.5,2); ties.forEach(eye); return f; } });
  // ==== where one stands to board her, what one can do ====
  for(const s of S2) AREAS.push({ id:'ground_'+(s<0?'port':'star'), cut:'ground', z:0, poly:s<0?rect(-2.30,-0.55,-1.30,2.30):rect(1.30,-0.55,2.30,2.30), note:'the ground beside her doors, '+(s<0?'port':'starboard') });
  for(const s of S2) for(const [q,y] of [['fore',1.65],['back',0.62]]) ACTS.push({ id:'board_'+q+'_'+(s<0?'port':'star'), action:'board', label:q==='fore'?(s>0?'Pilot’s door':'Front door'):'Back door', prompt:'Climb in', at:[s*0.86,y,FLOOR+0.05] });
  EXCL.push({ id:'cabin_floor', of:'area', z:FLOOR, reason:'one sits in her: '+q3(body.top(1)-0.05-FLOOR)+' m from floor to roof, too low to stand; the seats are entered from the ground' });
  for(const s of S2) for(const [q,y] of [['fore',1.37],['aft',-0.55]]) CLEATS.push({ id:'skid_'+q+'_'+(s<0?'port':'star'), type:'tie', pos:[s*1.03,y,0.06].map(q3) });
  // people aboard are flat upright pictures, taller on the screen than the room under any roof of hers: so this rule goes with her
  META.anchors={ aboard:{ behind:'top', seenThrough:'doors', cut:'cabin', rule:'While her roof is on, people aboard are drawn behind her roof and glass: they are seen only through a door that stands open, their picture cut to that opening, and with the doors shut not at all. In the cut named here the roof is lifted and they are drawn whole' } };
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
