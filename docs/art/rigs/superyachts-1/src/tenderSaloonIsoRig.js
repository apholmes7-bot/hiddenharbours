/* TENDER, SALOON LAUNCH, 9.6 M: the 104 m yacht's guest boat. Long, low and smooth: an upright bow, round quarters that lean in, a teak leaf let into
   the white foredeck, and one tinted roof like a pebble set down on the deck, with cream chairs showing at the open slot in its side. Aft of it a
   crescent of cockpit with a curved seat; then the deck falls away to a bathing step. People sit in her; to walk to the wheel the roof opens like a shell.
   Shut, she is low enough for the garage as she is: nothing folds.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keel's bottom. */
(function (root) {
  'use strict';
  const L=9.6, UL=9.30, BEAM=2.80, DWL=0.50, ZT=1.54, PX=32, W=384, H=352, cx=192, cy=208;
  // the first seven rows turn the round quarters
  const TAB=[[0,0.30,0.56,0.70,0.60,0.14],[0.004,0.46,0.77,0.91,0.80,0.135],[0.010,0.56,0.88,1.03,0.915,0.13],[0.018,0.64,0.975,1.13,1.01,0.125],[0.030,0.71,1.065,1.225,1.10,0.115],[0.046,0.76,1.13,1.295,1.165,0.105],[0.066,0.78,1.16,1.33,1.20,0.09],
    [0.22,0.80,1.22,1.366,1.29,0.03],[0.45,0.74,1.22,1.374,1.342,0],[0.62,0.56,1.10,1.335,1.335,0.01],[0.75,0.34,0.84,1.17,1.22,0.04],[0.86,0.15,0.50,0.85,0.94,0.10],[0.94,0.05,0.22,0.48,0.58,0.18],[1,0.015,0.03,0.05,0.07,0.30]];
  const KNUCK=[[0,0.88],[0.3,0.92],[0.6,0.98],[1,1.12]];
  const HULL={ stem:(z)=>0.18*Math.pow(clamp01((z-0.20)/1.25),0.8), stemFrom:0.66, b:0.35, p1:1.7, rows:[], col:0.7, bow:12, bowP:1.35, boot:0.065, line:0.05, hdb:0.15 };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-4.8,0.63],[-4.28,0.63],[-3.95,0.77],[-3.55,1.02],[-3.1,1.14],[-2,1.175],[0,1.21],[2,1.28],[4.8,1.44]];
  const WHITES=['#6b7a82','#8d9ba1','#aab6b9','#c5cfce','#dbe2de','#ebf0eb','#f8faf5'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'], CREAMS=['#8a7f68','#a99c80','#c4b798','#d9cdaf','#e7ddc4','#f1e9d6','#f9f4e6'];
  const WEARS={
    'white-azure':{ name:'White and Azure', hull:WHITES, boot:'#1f3550', line:'#3f7fa8', shell:WHITES, crown:'#3f7fa8', teak:TEAKS, cush:CREAMS, cush2:'#4f86a8', note:'her mother’s own colours' },
    'white-ember':{ name:'White and Ember', hull:WHITES, boot:'#4a2c28', line:'#b5502e', shell:WHITES, crown:'#b5502e', teak:TEAKS, cush:CREAMS, cush2:'#b06a48', note:'white with an ember roof' },
    'pearl-jade':{ name:'Pearl and Jade', hull:'#dfe6df', boot:'#23443f', line:'#2f7d6b', shell:WHITES, crown:'#2f7d6b', teak:TEAKS, cush:CREAMS, cush2:'#4f8f7d', note:'pearl and jade' },
    'ink-gold':{ name:'Ink and Gold', hull:'#1e2733', boot:'#7a5a2a', line:'#b8893b', shell:'#dcd8cb', crown:'#b8893b', teak:TEAKS, cush:CREAMS, cush2:'#8a6a3a', note:'an ink hull under a brass roof' },
    'silver-plum':{ name:'Silver and Plum', hull:'#a7b0b5', boot:'#3a2a3a', line:'#6c3c5c', shell:WHITES, crown:'#6c3c5c', teak:TEAKS, cush:CREAMS, cush2:'#84587a', note:'silver and plum' },
  };
  const EXTRA_MATS={}, ROCK_={ frames:8, rollA:2.8, pitchA:1.5, heaveA:1.4, period:2.9 };
  const OPEN_DEG=26, SOLE_=0.52;
  const META={ rig:'tenderSaloonIsoRig', sym:'TenderSaloonIso', hull:'tender_saloon_96', label:'Saloon launch, 9.6 m', kind:'open', sole:SOLE_, spawn:[0.2,-3.0,SOLE_], helm:{ x:0, y:0.10, z:SOLE_+0.51 }, rock:ROCK_,
    spec:{ loa:9.6, beam:2.80, draught:0.50, height:2.09, heightRoofOpen:3.48, seats:13, belongsTo:'superyacht_104' },
    cuts:[['cockpit','the open cockpit aft',[]],['deck','the foredeck',[]],['cabin','under the roof: it lifts off',['top']]],
    craft:{ stow:{ roof:0 }, height:{ up:2.09, stowed:2.09, roofOpen:3.48 }, floatsAt:0.50 } };
  //@@BOAT
  const _sheer=curve(sheerTab), S2=[-1,1], SOLE=META.sole, ZD=(y)=>SHEER(y)+0.05, Y_STEP=-4.27;      // the deck lies flush with the gunwale; aft of Y_STEP it is the bathing step
  const uniq=(a)=>a.sort((p,q)=>p-q).filter((v,i,b)=>!i||v-b[i-1]>0.003);
  // ==== the pebble: an egg in plan, its after end round, its fore end long. A column i runs from the deck up to the crown ====
  const YC=-0.95, YA=-0.55, CW=1.10, NC=32, ZTOP=2.085, DG=NC/180;
  const EGG=(d)=>Array.from({ length:NC+1 },(_,i)=>{ const f=i/NC*Math.PI, c=Math.cos(f), s=Math.sin(f), p=c>0?2.35:2.15; return [i===0||i===NC?0:(CW+d)*Math.pow(s,2/p),YC-Math.sign(c)*Math.pow(Math.abs(c),2/p)*((c>0?1.55:2.50)+d)]; });
  const HE=EGG(0), eggW=hwOf(HE), z0=(i)=>ZD(HE[i][1])+0.05;
  // full shoulders, so that whoever sits by the wall has room over the head; the screen ahead keeps its long rake
  const prof=(i)=>{ const f=Math.cos(i/NC*Math.PI), w=sm(0,1,Math.abs(f)); return f<0?[lerp(3.6,2.3,w),lerp(2.9,1.6,w)]:[lerp(3.4,3.0,w),lerp(2.9,2.6,w)]; };
  const dome=(i,q,o)=>{ const [a,b]=prof(i), s=Math.pow(1-Math.pow(clamp01(q),a),1/b), z=lerp(z0(i),ZTOP,q), k=1-(o||0)*0.9; return [HE[i][0]*s*k,YA+(HE[i][1]-YA)*s*k,z-(o||0)]; };
  const rimAt=curve([[0,0.05],[34,0.09],[50,0.25],[68,0.42],[90,0.47],[110,0.52],[130,0.61],[150,0.72],[180,0.78]].map(([d,q])=>[d*DG,q]));        // how high the roof's edge runs, by the angle from right aft; 1 is the crown
  const qRim=(i)=>rimAt(i);
  // the roof itself is one round shoulder, a gentle band inside it and a flat crown, all parallel to its edge: u is how far out, 1 the edge, 0 the middle.
  // One shoulder, not two: two would change their tone at different places and the step would look ragged
  const CROWN=0.42, SHO=0.82, SHZ=0.76, sRim=(i)=>{ const [a,b]=prof(i); return Math.pow(1-Math.pow(qRim(i),a),1/b); }, band=(i,u,o)=>{ const [a,b]=prof(i); if(u>CROWN) return dome(i,Math.pow(1-Math.pow(sRim(i)*u,b),1/a),o); const s=sRim(i)*u*(1-(o||0)*0.9); return [HE[i][0]*s,YA+(HE[i][1]-YA)*s,ZTOP-(o||0)]; };
  const both=(H_)=>{ const r=H_.slice(); for(let i=NC-1;i>0;i--) r.push([-H_[i][0],H_[i][1],H_[i][2]]); return r; };
  const domeRing=(q,o)=>both(HE.map((_,i)=>dome(i,typeof q==='function'?q(i):q,o))), bandRing=(u,o)=>both(HE.map((_,i)=>band(i,u,o))), shoulder=(o)=>both(HE.map((_,i)=>{ const p=band(i,SHO,o), q=band(i,SHZ,o); return [p[0],p[1],q[2]]; }));      // the shoulder's upper edge, set a little further out than the pebble itself, for the heads by the wall
  // ==== the hull ====
  buildHull({ sternTop:0.63, floor:ZD, cap:'hull', capB:0.7, capW:0.08, noCap:(y)=>y<Y_STEP-0.02, lines:[], butts:[] });
  for(const s of S2) for(let k=0;k<3;k++) add(onSkin(s,-4.25,-2.9,(y)=>lerp(0.60,SHEER(y),k/3),(y)=>lerp(0.60,SHEER(y),(k+1)/3),-0.02,'hull',HB,-0.03,{ step:0.14 }));   // a second skin behind the turn of the quarters
  { const z=sheerU(1), y=yAtU(1,z), w=xAt(1,z)+0.03; at('hull','trim'); for(const s of S2) add(fc([],[[s*w,y-0.02,z-0.03],[0,y+0.10,z-0.03],[0,y+0.12,z+0.05],[s*w,y-0.02,z+0.05]],'hull',HB+0.5,0.01,[s,1,0])); }   // the nose under the rail, closed
  // the cockpit: its outer edge, an arc round the after end; its fore edge follows the roof
  const CX=1.02, CY=-2.85, CR=1.17, arcP=2.3, PASS=[0.42,1.02];
  const arcX=(y)=>y>CY?CX:CX*Math.pow(Math.max(0,1-Math.pow((CY-y)/CR,arcP)),1/arcP), HF=EGG(0.17), foreW=hwOf(HF), DOOR=0.33;
  const yHorn=(()=>{ let y=HF[0][1]; while(foreW(y)<CX-0.10) y+=0.01; return y; })();
  const yPass=CY-CR*Math.pow(1-Math.pow(PASS[0]/CX,arcP),1/arcP);                                // where the arc meets the way through to starboard
  // the deck in strips across her, less what is cut out of it
  const wDeck=(y)=>Math.max(0.02,half(y,SHEER(y))-0.05), yF=yAtU(1,SHEER(4.7))-0.02;
  const cuts=(y,s)=>{ const o=[]; if(y>HE[0][1]&&y<HE[NC][1]) o.push([0,eggW(y)]); if(y<yHorn&&y>CY-CR){ const a=y>HF[0][1]?foreW(y):0; o.push([a,arcX(y)]); } if(y>HF[0][1]&&y<HE[0][1]+0.2) o.push([0,DOOR]); if(s>0&&y<CY&&y>Y_STEP) o.push([PASS[0],PASS[1]]); return o.sort((a,b)=>a[0]-b[0]); };
  const YS=uniq([-4.8,-4.76,-4.71,-4.63,-4.52,-4.37,Y_STEP,-4.12,-3.95,-3.8,-3.65,-3.5,-3.35,-3.2,CY,yHorn,yF,CY-CR,CY-CR+0.02,CY-CR+0.05,yPass].concat(HE.map(p=>p[1]),HF.map(p=>p[1]).filter(y=>y<yHorn),[2.0,2.5,3.0,3.4,3.8,4.1,4.35,4.5]));
  at('hull','floor');
  for(const s of S2) for(let i=0;i+1<YS.length;i++){ const a=YS[i], b=YS[i+1], e=1e-4, run=(y)=>{ const w=wDeck(y), o=[]; let x=0; for(const c of cuts(y,s)){ if(c[0]>x+1e-6) o.push([x,Math.min(w,c[0])]); x=Math.max(x,c[1]); } if(x<w) o.push([x,w]); return o; }, A=run(a+e), B=run(b-e), n=Math.min(A.length,B.length); for(let k=0;k<n;k++){ const p=A[A.length-n+k], q=B[B.length-n+k]; add(fc([],[[s*p[0],a,ZD(a)],[s*p[1],a,ZD(a)],[s*q[1],b,ZD(b)],[s*q[0],b,ZD(b)]],'shell',0.3,0,[0,0,1])); } }
  const HATCH=2.72;
  // the teak leaf: its edge holds a white margin off the gunwale and off the roof
  const leafO=(y)=>Math.max(0,wDeck(y)-0.17), HG=EGG(0.15), leafI=(y)=>y<HG[NC][1]?hwOf(HG)(y):0, yL0=(()=>{ let y=0.2; while(leafO(y)-leafI(y)<0.02&&y<1.5) y+=0.01; return y; })(), yL1=(()=>{ let y=4.6; while(leafO(y)<0.03) y-=0.01; return y; })();
  { const ys=uniq([yL0,yL1,2.0,2.5,3.0,3.4,3.7,3.95,4.15].concat(HG.map(p=>p[1]).filter(y=>y>yL0))); for(const s of S2) for(let i=0;i+1<ys.length;i++){ const a=ys[i], b=ys[i+1]; add(fc([],[[s*leafI(a),a,ZD(a)+0.006],[s*leafO(a),a,ZD(a)+0.006],[s*leafO(b),b,ZD(b)+0.006],[s*leafI(b-1e-4),b,ZD(b)+0.006]],'teak',0.1,0.015,[0,0,1])); }
    for(const s of S2) for(let k=0;k<6;k++){ const pt=(y)=>{ const x=leafO(y)-0.155*(k+1); return x; }; for(let i=0;i<24;i++){ const a=lerp(yL0,yL1,i/24), b=lerp(yL0,yL1,(i+1)/24), xa=pt(a), xb=pt(b); if(Math.min(xa-leafI(a),xb-leafI(b))<0.05||Math.min(xa,xb)<0.07) continue; add(fc([],[[s*(xa-0.020),a,ZD(a)+0.010],[s*(xa+0.020),a,ZD(a)+0.010],[s*(xb+0.020),b,ZD(b)+0.010],[s*(xb-0.020),b,ZD(b)+0.010]],'teak',-0.9,0.02,[0,0,1])); } }
    for(const [a,b] of [[HG[NC][1]+0.02,2.2],[2.2,HATCH-0.24],[HATCH+0.24,3.3],[3.3,yL1-0.12]]) add(fc([],[[-0.055,a,ZD(a)+0.012],[0.055,a,ZD(a)+0.012],[0.055,b,ZD(b)+0.012],[-0.055,b,ZD(b)+0.012]],'teak',0.8,0.025,[0,0,1])); }
  // the bathing step, a white edge round it
  { const P=[]; for(const y of [Y_STEP,-4.37,-4.52,-4.63,-4.71,-4.76,-4.785,-4.8]) P.push([half(y,0.63)+0.02,y]); const R1=P.concat(P.slice().reverse().map(p=>[-p[0],p[1]])); at('hull','trim'); for(let i=0;i+1<R1.length;i++){ const a=R1[i], b=R1[i+1], w=[a[1]===b[1]?0:Math.sign(a[0])*Math.abs(b[1]-a[1]),-Math.abs(b[0]-a[0]),0]; add(fc([],[[a[0],a[1],0.62],[b[0],b[1],0.62],[b[0],b[1],0.69],[a[0],a[1],0.69]],'hull',0.5,0.01,w)); } add(fc([],R1.map(p=>[p[0],p[1],0.682]),'shell',0.3,0.004,[0,0,1])); at('hull','floor'); }
  { const w=(y)=>Math.max(0.05,half(y,0.63)-0.10), ys=[-4.70,-4.62,-4.52,-4.40,Y_STEP-0.03]; for(let i=0;i+1<ys.length;i++) add(fc([],[[-w(ys[i]),ys[i],0.686],[w(ys[i]),ys[i],0.686],[w(ys[i+1]),ys[i+1],0.686],[-w(ys[i+1]),ys[i+1],0.686]],'teak',0.2,0.01,[0,0,1])); for(const y of [-4.58,-4.46,-4.36]) add(pZ([],1,0.69,-w(y)+0.03,w(y)-0.03,y-0.020,y+0.020,'teak',-0.9,0.015)); }
  // ==== inside: the sole, its walls, the bulkhead with the way through ====
  const curtain=(P,za,zb,m,b,side,db)=>{ const f=[], A=(z,p)=>typeof z==='function'?z(p[1]):z; for(let i=0;i+1<P.length;i++){ const p=P[i], q=P[i+1]; fc(f,[[p[0],p[1],A(za,p)],[q[0],q[1],A(za,q)],[q[0],q[1],A(zb,q)],[p[0],p[1],A(zb,p)]],m,b,db||0,[side*(q[1]-p[1]),side*(p[0]-q[0]),0]); } return f; };
  at('hull','floor'); add(fc([],ringOf(HE,SOLE),'teak',-0.2,0,[0,0,1]));
  { const P=[]; for(let i=0;i<=8;i++) P.push([arcX(lerp(CY-CR,CY,Math.pow(i/8,1.6))),lerp(CY-CR,CY,Math.pow(i/8,1.6))]); P.push([CX,-1.9]); const H_=[[0,CY-CR]].concat(P.slice(1),[[0,-1.9]]); add(fc([],ringOf(H_,SOLE-0.002),'teak',-0.2,0,[0,0,1])); add(pZ([],1,SOLE-0.002,PASS[0]-0.02,PASS[1]+0.02,Y_STEP-0.01,CY,'teak',-0.2)); for(let i=-4;i<=4;i++) add(pZ([],1,SOLE+0.004,i*0.2-0.018,i*0.2+0.018,i>2?Y_STEP+0.02:-3.5,-2.2,'teak',-1.1,0.01)); }
  for(let i=-4;i<=4;i++) add(pZ([],1,SOLE+0.004,i*0.2-0.018,i*0.2+0.018,Math.abs(i)<2?-2.75:-2.1+Math.abs(i)*0.03,0.75,'teak',-1.1,0.01));
  const mir=(P,s)=>P.map(p=>[s*p[0],p[1]]), clipD=(H_)=>{ const h=hwOf(H_), P=H_.filter(p=>p[0]>DOOR||p[1]>YC); let y=H_[0][1]; while(h(y)<DOOR) y+=0.002; return [[DOOR,y]].concat(P); };
  const PI=clipD(HE), PO=clipD(HF).filter(p=>p[1]<yHorn).concat([[foreW(yHorn),yHorn]]), DPOST=[PO[0][1],PI[0][1]];
  at('hull','lining'); for(const s of S2){ add(curtain(mir(PI,s),SOLE,ZD,'shell',-0.8,s>0?-1:1)); add(curtain(mir(PO,s),SOLE,ZD,'shell',-0.5,s>0?1:-1)); add(pX([],-s,s*DOOR,DPOST[0],DPOST[1],SOLE,ZD(-2.5),'shell',-0.5)); add(curtain([[s*foreW(yHorn),yHorn],[s*arcX(yHorn),yHorn]],SOLE,ZD,'shell',-0.5,s>0?1:-1)); }
  // the outer wall of the cockpit: port and round the stern to the way through; to starboard it runs aft beside the way
  const ARC=[[-CX,yHorn],[-CX,-2.45],[-CX,CY]]; for(let i=1;i<=13;i++){ const f=i/13*2.02, c=Math.cos(f), n=Math.sin(f); ARC.push([-CX*Math.sign(c)*Math.pow(Math.abs(c),2/arcP),CY-CR*Math.pow(n,2/arcP)]); }
  { const k=ARC.findIndex(p=>p[0]>PASS[0]-0.03); if(k>0) ARC.length=k; ARC.push([PASS[0],yPass]); }
  const STAR=[[CX,yHorn],[CX,-3.0],[CX,-3.3],[CX,-3.6],[CX,-3.9],[CX,Y_STEP]], yE=ARC[ARC.length-1][1];
  add(curtain(ARC,SOLE,ZD,'shell',-0.6,-1)); add(curtain(STAR,SOLE,ZD,'shell',-0.6,-1)); add(curtain([[PASS[0],Y_STEP],[PASS[0],yE]],SOLE,ZD,'shell',-0.6,1)); add(pY([],1,Y_STEP,PASS[0],PASS[1],SOLE,0.68,'shell',-0.6));
  // the coaming: low along the sides, a curved wall behind the seat where the deck falls away; a teak cap on it
  const inn=(P,d)=>P.map((p,i)=>{ const a=P[Math.max(0,i-1)], b=P[Math.min(P.length-1,i+1)], m=Math.hypot(b[0]-a[0],b[1]-a[1])||1; return [p[0]-(b[1]-a[1])/m*d,p[1]+(b[0]-a[0])/m*d]; });
  const ZC=1.29, zc=(d)=>(p)=>ZC+(d||0)-(p[1]<CY?0.24*sm(-0.20,PASS[0]+0.02,p[0]):0), sweep=(P,sec)=>{ const f=[], R=sec.map(([d,z])=>inn(P,d).map((p,i)=>[p[0],p[1],typeof z==='function'?z(P[i]):z])); for(let k=0;k+1<R.length;k++){ const M=sec[k+1]; for(let i=0;i+1<P.length;i++){ const a=R[k][i], b=R[k][i+1], c=R[k+1][i+1], d=R[k+1][i]; if(M[2]) fc(f,[a,b,c,d],M[2],M[3],0.005,M[4]?[0,0,1]:null); } } return f; };
  at('hull','trim'); add(sweep(ARC,[[-0.05,(p)=>ZD(p[1])],[-0.03,zc(),'shell',0.1],[0.09,zc(),'teak',0.5,1],[0.09,SOLE+0.3,'shell',-0.6]])); add(sweep(STAR.slice().reverse().slice(1),[[-0.05,(p)=>ZD(p[1])],[-0.03,(p)=>ZD(p[1])+0.07*sm(-3.95,-3.3,p[1]),'shell',0.1],[0.05,(p)=>ZD(p[1])+0.07*sm(-3.95,-3.3,p[1]),'teak',0.5,1],[0.05,(p)=>ZD(p[1])-0.02,'shell',-0.6]]));
  { const e=ARC[ARC.length-1], o=inn(ARC,-0.05).pop(), q=inn(ARC,0.09).pop(), w=inn(ARC,0.56).pop(), z=zc()(e); add(fc([],[[o[0],o[1],SOLE],[q[0],q[1],SOLE],[q[0],q[1],z],[o[0],o[1],z]],'shell',0,0.01,[1,0,0])); add(fc([],[[q[0],q[1],SOLE],[w[0],w[1],SOLE],[w[0],w[1],SOLE+0.42],[q[0],q[1],z-0.02]],'shell',-0.2,0.01,[1,0,0])); }
  // the seat round the stern
  { const SA=ARC.slice(1), Z=SOLE; at('hull','fit'); add(sweep(SA,[[0.53,Z],[0.50,Z+0.30,'shell',-0.5],[0.56,Z+0.30,'cush',-0.6],[0.56,Z+0.40,'cush',-0.3],[0.54,Z+0.43,'cush',0.4,1],[0.24,Z+0.43,'cush',0.2,1],[0.20,zc(-0.05),'cush2',0],[0.17,zc(0.03),'cush2',0.4],[0.09,zc(0.03),'cush2',0.7,1]])); }
  { const P1=inn(ARC,0.25), P2=inn(ARC,0.545); at('hull','fit'); for(const k of [4,8,12]) if(k<ARC.length-1){ const w=[(P1[k+1][0]-P1[k][0]),(P1[k+1][1]-P1[k][1])], m=0.012/Math.hypot(...w), q=(p,z,e)=>[p[0]+w[0]*m*e,p[1]+w[1]*m*e,z]; add(fc([],[q(P1[k],SOLE+0.435,-1),q(P1[k],SOLE+0.435,1),q(P2[k],SOLE+0.435,1),q(P2[k],SOLE+0.435,-1)],'cush',-1.2,0.02,[0,0,1])); }
    for(const [i,k] of [[0,2],[1,6],[2,10],[3,14]].filter(([,k])=>k<ARC.length-1)){ const p=inn(ARC,0.40)[k], a=ARC[k-1], b=ARC[k+1], n=[-(b[1]-a[1]),b[0]-a[0]]; SEATS.push({ id:'cockpit_'+(i+1), x:p[0], y:p[1], z:SOLE+0.43, face:Math.round((Math.atan2(n[0],n[1])/DEG+360)%360), label:'Cockpit seat' }); } }
  // a pale desk with one dark strip of screens, and a wheel drawn plain and thick, so that the helm can be read at true size
  const helmDash=(x0,x1,y,z)=>{ const h=0.80, d=0.24, zl=z+h-0.16, yb=y+d*0.7, f=[]; pY(f,-1,y,x0,x1,z,zl,'shell',-0.5); fc(f,[[x0,y,zl],[x1,y,zl],[x1,yb,z+h],[x0,yb,z+h]],'shell',0,0,[0,-1,1]); pZ(f,1,z+h,x0,x1,yb,y+d,'shell',0.5); pY(f,1,y+d,x0,x1,z,z+h,'shell',-0.3); for(const [x,s] of [[x0,-1],[x1,1]]) fc(f,[[x,y,z],[x,y+d,z],[x,y+d,z+h],[x,yb,z+h],[x,y,zl]],'shell',-0.2,0,[s,0,0]); const L_=(x,t)=>[x,lerp(y,yb,t),lerp(zl,z+h,t)+0.006]; fc(f,[L_(x0+0.08,0.30),L_(x1-0.08,0.30),L_(x1-0.08,0.92),L_(x0+0.08,0.92)],'glas',-0.4,0.03,[0,-1,1]); add(f); };
  const thickWheel=(w)=>{ const G=WHEEL_GEO, r=G.rake*DEG, v=[0,Math.sin(-r),Math.cos(r)], n=[0,-Math.cos(r),Math.sin(r)], P=(a,b,d)=>[w.x+a,w.y+b*v[1]+d*n[1],w.z+b*v[2]+d*n[2]], N=14, o=[], ri=G.rad-0.060; META.wheel=w;
    for(let k=0;k<N;k++){ const a=2*Math.PI*k/N, b=2*Math.PI*(k+1)/N, Q=(t,rr,d)=>P(Math.cos(t)*rr,Math.sin(t)*rr,d); fc(o,[Q(a,ri,0.02),Q(a,G.rad,0.02),Q(b,G.rad,0.02),Q(b,ri,0.02)],'iron',0.6,0.03,n); fc(o,[Q(a,G.rad,0.02),Q(b,G.rad,0.02),Q(b,G.rad,-0.03),Q(a,G.rad,-0.03)],'iron',0.6,0.03,[Math.cos(a),0,Math.sin(a)]); }
    for(const s of G.spokes){ const C=Math.cos(s*DEG), S=Math.sin(s*DEG), k=0.024; fc(o,[P(-S*k,C*k,0.016),P(C*ri-S*k,S*ri+C*k,0.016),P(C*ri+S*k,S*ri-C*k,0.016),P(S*k,-C*k,0.016)],'iron',0.6,0.03,n); } fc(o,ngon(8,0.055,(a,b)=>P(a,b,0.024)),'iron',0.6,0.035,n); o.push(...tube(P(0,0,0),P(0,0,-0.30),0.03,'iron',0.6));
    _wheel=o; stamp(o,'hull','fit',false,1); for(const f of o) F.push(f); };
  // ==== the saloon: eight tub chairs that follow the curve of the wall, the wheel ahead on the centreline ====
  const LC=0.34;                                                                               // low seats: a head needs 0.95 m over the cushion, under a roof that must pass the garage door
  const lounge=(id,x,y,deg)=>{ const f=[], z=SOLE, U=[[-0.25,0.17],[-0.265,-0.06],[-0.20,-0.21],[-0.07,-0.265],[0.07,-0.265],[0.20,-0.21],[0.265,-0.06],[0.25,0.17]], h=[0.50,0.58,0.74,0.80,0.80,0.74,0.58,0.50], V=U.map(p=>[p[0]*0.68,p[1]*0.62+0.02]);
    f.push(...cbox(-0.19,0.19,-0.17,0.20,0,0.18,0.05,'iron',{ bs:0.8 })); f.push(...cbox(-0.21,0.21,-0.17,0.25,0.18,LC,0.06,'cush2',{ bs:-0.2, bt:0.6 }));
    for(let i=0;i+1<U.length;i++){ const j=i+1, q=(P,k,zz)=>[P[k][0],P[k][1],zz], w=[U[j][1]-U[i][1],U[i][0]-U[j][0],0]; fc(f,[q(U,i,0.16),q(U,j,0.16),q(U,j,h[j]-0.03),q(U,i,h[i]-0.03)],'cush',-0.3,0,[-w[0],-w[1],0].map(v=>-v)); fc(f,[q(U,i,h[i]-0.03),q(U,j,h[j]-0.03),q(V,j,h[j]),q(V,i,h[i])],'cush',0.8,0,[0,0,1]); fc(f,[q(V,i,LC-0.02),q(V,j,LC-0.02),q(V,j,h[j]),q(V,i,h[i])],'cush',-0.5,0,[-w[0],-w[1],0]); }
    for(const i of [0,7]) fc(f,[[U[i][0],U[i][1],0.16],[V[i][0],V[i][1],0.16],[V[i][0],V[i][1],h[i]],[U[i][0],U[i][1],h[i]-0.03]],'cush',0,0,[0,1,0]);
    const T=turnZ([0,0],deg*DEG), v=T([0,1,0]), face=Math.round((Math.atan2(v[0],v[1])/DEG+360)%360); SEATS.push({ id, x, y, z:z+LC, face, label:'Lounge chair' }); return moved(f,(p)=>{ const q=T(p); return [q[0]+x,q[1]+y,q[2]+z]; }); };
  at('hull','fit'); [[-0.18,0.64,0],[-0.70,0.65,0],[-1.22,0.63,4],[-1.70,0.56,12]].forEach(([y,x,k],i)=>{ add(lounge('port_'+(i+1),-x,y,-90+k)); add(lounge('star_'+(i+1),x,y,90-k)); });
  add(chair({ id:'helm', x:0, y:0.10, z:SOLE, w:0.50, d:0.46, c:'cush', bh:0.44 })); helmDash(-0.52,0.52,0.57,SOLE); thickWheel({ x:0, y:0.52, z:SOLE+0.80 });
  { const P=HE.filter(p=>p[1]>0.80), w=eggW(0.80); at('hull','fit'); add(fc([],ringOf([[0,0.80],[w,0.80]].concat(P),ZD(0.8)-0.03).map(p=>[p[0]*0.99,p[1]-0.01,p[2]]),'shell',-0.2,0,[0,0,1])); add(pY([],-1,0.80,-w,w,SOLE,ZD(0.8)-0.03,'shell',-0.6)); { const z=ZD(0.8)-0.028; add(pZ([],1,z,-0.62,0.62,1.02,1.06,'iron',0.6,0.01)); add(cyl([0,0.92,z],[0,0.92,z+0.07],0.07,0.05,8,'iron',0.8)); } }
  // ==== the roof: it hinges at the foot of the screen and its after end lifts ====
  at('hull','trim'); { const R0=HE.map((p,i)=>[p[0],p[1],i]).filter(p=>p[0]>DOOR||p[1]>YC); for(const s of S2) for(let i=0;i+1<R0.length;i++){ const a=R0[i], b=R0[i+1], q=(p,z,d)=>{ const v=offs(HE,d)[p[2]]; return [s*v[0],v[1],z]; }, za=ZD(a[1]), zb=ZD(b[1]), w=[s*(b[1]-a[1]),a[0]-b[0],0]; add(fc([],[q(a,za,0.03),q(b,zb,0.03),q(b,zb+0.05,0.03),q(a,za+0.05,0.03)],'shell',-0.9,0.005,w)); add(fc([],[q(a,za+0.05,0.03),q(b,zb+0.05,0.03),q(b,zb+0.05,-0.05),q(a,za+0.05,-0.05)],'shell',0.2,0.005,[0,0,1])); } }
  const S0=12, S1=20, TINT=-2.22, RIMT=-1.25;                                                                           // the open slot runs from column S0 to column S1
  const HINGE=[HE[NC][1]-0.02,z0(NC)], NAVM=dome(NC,qRim(NC)), SLAMP=[-0.35,-1.25];
  part({ id:'roof', lv:'top', ro:'roof', pivot:[0,HINGE[0],HINGE[1]], axis:[1,0,0], range:[0,-OPEN_DEG], note:'the roof with its screen: 0 shut and flush, as she runs and as she lies in the garage; 1 open like a shell, its after end up, so that one can walk to the wheel', build:(t)=>{ let f=[];
      const base=domeRing(0), rim=domeRing(qRim), n=base.length, open=(hi)=>hi>=S0&&hi<S1;
      // glass under the roof's edge: the screen ahead, a slim tail aft, an open slot between
      f.push(...loft([base,rim],[(hi)=>open(hi)?null:hi<6?['crown',-0.99]:['glas',-1.3]]));
      const rings=[rim,shoulder(),bandRing(CROWN)]; f.push(...loft(rings,[['crown',RIMT],['crown',TINT]])); fc(f,rings[rings.length-1],'crown',TINT,0,[0,0,1]);
      // the lining
      const inR=[domeRing(qRim,0.04),shoulder(0.04),bandRing(CROWN,0.04)]; f.push(...loft(inR,[['shell',-1.6]]).map(q=>Object.assign(q,{ v:q.v.slice().reverse() }))); fc(f,inR[inR.length-1],'shell',-1.6,0,[0,0,-1]);
      // the edge of the roof, its posts, the pillars of the screen
      for(let i=0;i<n;i++){ const j=(i+1)%n, hi=i<n/2?i:n-1-i; f.push(...tube(rim[i],rim[j],0.022,'steel',hi>=S0&&hi<=S1?0.6:0.2,0.02)); }
      for(const i of [S0,S1,S1+6]) for(const k of [i,n-i]) f.push(...tube(base[k],rim[k],i>S1?0.013:0.022,'steel',0.4,0.03));
      // her white lamp sits in the lip over the screen, so that the crown stays bare; two warm ones in the lining over the aisle
      { const [,y,z]=NAVM; f.push(...cbox(-0.105,0.105,y-0.07,y+0.02,z-0.02,z+0.035,0.03,'steel',{ bs:0.2, bt:0.6, db:0.03 })); f.push(...cbox(-0.065,0.065,y-0.035,y+0.045,z-0.02,z+0.055,0.02,'glow',{ bs:1, bt:0.6, db:0.04 })); }
      for(const y of SLAMP){ f.push(...box(-0.09,0.09,y-0.09,y+0.09,ZTOP-0.075,ZTOP-0.035,'steel',{ bot:1, bs:-1 })); pZ(f,-1,ZTOP-0.079,-0.06,0.06,y-0.06,y+0.06,'glow',1,0.02); }
      if(t<0.02) return f; const T=turnX(HINGE[0],HINGE[1],-OPEN_DEG*DEG*t); f=moved(f,T); for(const k of [S1-2,n-S1+2]){ const a=base[S1], s=k<n/2?1:-1; f.push(...tube([s*(Math.abs(a[0])-0.03),a[1]-0.10,a[2]],T(rim[k]),0.022,'steel',0.5,0.01)); } return f; } });
  // ==== on her sides and deck: a thin coloured line under the gunwale, air slots in the quarters, a hatch, cleats, lamps ====
  at('hull','trim'); for(const s of S2){ add(onSkin(s,-3.35,4.15,(y)=>SHEER(y)-0.14,(y)=>SHEER(y)-0.075,0.02,'line',0.3,-0.015,{ step:0.4 })); add(onSkin(s,-3.05,-2.15,0.88,0.96,0.02,'iron',0.8,-0.015,{ step:0.3, slant:0.07 })); add(onSkin(s,-3.09,-2.11,0.845,0.88,0.022,'steel',0.6,-0.015,{ step:0.3 })); }
  at('hull','fit'); { const y=HATCH, z=ZD(y); add(cbox(-0.27,0.27,y-0.22,y+0.22,z,z+0.04,0.13,'steel',{ bs:-0.2, bt:0.3, db:0.03 })); add(cbox(-0.21,0.21,y-0.165,y+0.165,z+0.04,z+0.05,0.10,'glas',{ bs:-0.4, bt:-1.2, db:0.035 })); }
  cleat('bow',0,4.08,ZD(4.08)+0.01); for(const s of S2){ const q=s<0?'port':'star'; cleat('spring_'+q,s*1.245,0.35,ZD(0.35)); cleat('quarter_'+q,s*1.13,-3.62,ZD(-3.62)); }
  for(const s of S2){ const y=2.0, x=s*(wDeck(y)-0.085), z=ZD(y), k=s<0?'port':'star', c=s*9; at('hull','trim'); add(cbox(x-0.055,x+0.055,y-0.12,y+0.10,z,z+0.05,0.03,'steel',{ bs:-0.4, bt:0.5 })); add(cbox(x-0.045,x+0.045,y-0.03,y+0.08,z+0.05,z+0.11,0.02,'glowN',{ bs:c, bt:c })); LAMPS.push({ id:'nav_'+k, kind:k, x, y:y+0.03, z:z+0.08, dir:[s,0.4,0], lv:'hull', colour:LAMP_COL[k], reach:LAMP_R[k] }); }
  { const x=-0.30, y=-4.075, z=1.17; at('hull','trim'); add(cbox(x-0.075,x+0.075,y,y+0.06,z-0.05,z+0.05,0.02,'steel',{ bs:-0.6, bt:0.4 })); add(cbox(x-0.045,x+0.045,y-0.03,y+0.02,z-0.03,z+0.03,0.01,'glow',{ bs:1, bt:0.6 })); LAMPS.push({ id:'nav_stern', kind:'stern', x, y:y-0.03, z, dir:[0,-1,0], lv:'hull', colour:LAMP_COL.stern, reach:LAMP_R.stern }); }
  LAMPS.push({ id:'nav_mast', kind:'mast', x:0, y:NAVM[1]+0.03, z:NAVM[2]+0.02, dir:[0,1,0], lv:'top', colour:LAMP_COL.mast, reach:LAMP_R.mast, part:'roof' });
  { const k=ARC.findIndex(p=>p[1]<-3.05), p=inn(ARC,0.52)[k], a=ARC[k-1], b=ARC[k+1], m=Math.hypot(b[0]-a[0],b[1]-a[1]), n=[-(b[1]-a[1])/m,(b[0]-a[0])/m,0]; lamp('foot_seat','step',[p[0]+n[0]*0.02,p[1]+n[1]*0.02,SOLE+0.17],{ lv:'hull', n, dir:[n[0],n[1],-0.4], reach:1.1 }); } lamp('foot_way','step',[PASS[1]-0.01,-3.75,SOLE+0.17],{ lv:'hull', n:[-1,0,0], dir:[-1,0,-0.4], reach:1.0 });
  for(const s of S2) lamp('foot_saloon_'+(s<0?'port':'star'),'step',[s*DOOR,(DPOST[0]+DPOST[1])/2,SOLE+0.17],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.4], reach:1.0 });
  SLAMP.forEach((y,i)=>LAMPS.push({ id:'saloon_'+(i?'aft':'fore'), kind:'down', x:0, y, z:ZTOP-0.08, dir:[0,0,-1], lv:'hull', colour:'warm', reach:1.2, part:'roof' }));   // on the hull's level: they light the chairs also while the roof is lifted off the picture
  // ==== somebody's things: a towel over the port coaming, a sun hat and a book left on the seat ====
  at('hull','fit'); { const x=-CX, zt=ZC+0.012, zi=SOLE+0.62, ys=[-2.80,-2.74,-2.48,-2.42], m=['line','cush','line'], b=[0.6,0.5,0.6]; for(let i=0;i<3;i++){ const a=ys[i], c=ys[i+1]; add(pX([],-1,x-0.060,a,c,ZD(-2.6)+0.01,zt,m[i],b[i]-0.4,0.02)); add(pZ([],1,zt,x-0.060,x+0.105,a,c,m[i],b[i],0.03)); add(fc([],[[x+0.105,a,zt],[x+0.105,c,zt],[x+0.215,c,zi],[x+0.215,a,zi]],m[i],b[i]-0.4,0.03,[1,0,0.2])); } }
  { const p=inn(ARC,0.38)[8], z=SOLE+0.436; add(fc([],ngon(10,0.17,(a,b)=>[p[0]+a,p[1]+b,z+0.012]),'teak',0.3,0.03,[0,0,1])); add(cyl([p[0],p[1],z+0.01],[p[0],p[1],z+0.045],0.092,0.088,8,'line',0.2,{ db:0.03 })); add(cyl([p[0],p[1],z+0.045],[p[0],p[1],z+0.10],0.088,0.066,8,'teak',0.3,{ bc:1.0, db:0.03 })); }
  { const k=12, p=inn(ARC,0.38)[k], a=ARC[k-1], b=ARC[k+1], m=Math.hypot(b[0]-a[0],b[1]-a[1]), T=turnZ([p[0],p[1]],Math.atan2(b[1]-a[1],b[0]-a[0])+0.3), z=SOLE+0.435; add(moved(box(p[0]-0.12,p[0]+0.12,p[1]-0.085,p[1]+0.085,z,z+0.035,'crown',{ bs:0.2, bt:0.6, db:0.03 }),T)); }
  // ==== where one walks ====
  AREAS.push({ id:'cockpit', cut:'cockpit', z:SOLE, poly:[[-0.15,-3.17],[0.33,-3.17],[0.47,-3.30],[0.55,-3.52],[0.735,-3.52],[0.735,-2.82],[0.67,-2.77],[0.50,-2.84],[0.36,-2.90],[-0.16,-2.90]], note:'the crescent of floor between the roof and the curved seat' },
    { id:'saloon', cut:'cabin', z:SOLE, headroom:2.4, poly:[[-0.10,-3.00],[0.10,-3.00],[0.08,-2.10],[0.06,-1.65],[0.14,-1.30],[0.15,-0.42],[-0.15,-0.42],[-0.14,-1.30],[-0.06,-1.65],[-0.08,-2.10]], when:{ state:'roof', min:0.98 }, note:'under the roof, only while it stands open: in between the chairs and up to the wheel' },
    { id:'step', cut:'cockpit', z:0.686, poly:rect(-0.74,-4.55,0.74,-4.40), note:'the bathing step at the stern' },
    { id:'step_way', cut:'cockpit', kind:'stair', ramp:{ axis:'y', a0:-4.02, a1:-4.32, z0:SOLE, z1:0.686 }, zMid:0.603, cutLo:'cockpit', cutHi:'cockpit', poly:[[0.68,-4.50],[0.79,-4.50],[0.74,-3.85],[0.735,-3.45],[0.60,-3.45],[0.68,-3.95]], note:'the way through the starboard quarter, down from the step to the cockpit' },
    { id:'foredeck', cut:'deck', z:q3(ZD(2.6)), poly:[[-0.62,1.95],[0.62,1.95],[0.50,2.7],[0.24,3.5],[-0.24,3.5],[-0.50,2.7]], note:'the foredeck: reached from a wharf or a yacht’s deck, not from the cockpit' });
  ACTS.push({ id:'board_step', action:'board', label:'Bathing step', prompt:'Step across', at:[0,-4.75,0.686] },{ id:'board_port', action:'board', label:'Port side', prompt:'Step over the side', at:[-1.05,-2.9,1.24] },{ id:'board_star', action:'board', label:'Starboard side', prompt:'Step over the side', at:[1.2,-2.9,1.2] },{ id:'board_bow', action:'board', label:'Bow', prompt:'Step ashore', at:[0,4.3,1.42] });
  finish();
  // with the roof shut the chairs and the wheel are taken from the cockpit: one point each, set apart. `inside` is the point to use while the roof stands open
  { const H_=root[META.sym].HULLS[META.hull], plain=H_.walk, SPOT={ helm:[0.10,-2.92], seat_port_4:[-0.12,-2.92], seat_port_3:[0.32,-2.93], seat_port_2:[0.51,-2.90], seat_port_1:[0.70,-2.86], seat_star_4:[0.71,-3.04], seat_star_3:[0.52,-3.10], seat_star_2:[0.71,-3.22], seat_star_1:[0.72,-3.40], seat_cockpit_1:[-0.12,-3.14], seat_cockpit_2:[0.10,-3.15], seat_cockpit_3:[0.31,-3.14], seat_cockpit_4:[0.57,-3.36] };
    let done=null; H_.walk=root[META.sym].walk=()=>{ if(done) return done; done=plain(); const A=done.walk.areas.find(a=>a.id==='cockpit'); for(const i of done.interact) if(SPOT[i.id]){ const p=SPOT[i.id]; if(i.area==='saloon') i.inside=Object.assign({ area:i.area, when:{ state:'roof', min:0.98 } },i.reach); if(!inside(p[0],p[1],A.poly)) throw new Error('reach '+i.id); i.reach={ x:p[0], y:p[1], z:q3(SOLE) }; i.area='cockpit'; } return done; }; }
})(typeof globalThis !== 'undefined' ? globalThis : this);
