/* SAILING DINGHY, 4.2 M: carried by the 104 m yacht between her two launches. A round-bilged clinker boat, painted outside, varnished within: a short
   foredeck, a thwart over the centreboard case, benches round the stern, a tiller, and a gunter rig. That is an old rig made for stowing: a short mast,
   a yard that slides up it to carry the head of the main sail, and a small jib. So every spar is shorter than the boat, and all of them lie down in her.
   States: rig 0 up .. 1 the mast laid aft in her with the yard, the boom and the rolled sails (this is how she goes into the hall);
   sails 0 set .. 1 lowered and lashed along the boom; boom -1 .. 1, which is 60 degrees to port .. 60 to starboard, 0 amidships (the sails go with it).
   Asked for nothing, she sails: the boom at -0.4, over the port quarter, so that whoever steers sits to windward with the sail opposite;
   rudder -1 .. 1, which is 35 degrees either way, the tiller with it (+ puts the tiller to port).
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keel's bottom. */
(function (root) {
  'use strict';
  const L=4.2, UL=3.94, BEAM=1.60, DWL=0.18, ZT=0.86, PX=32, W=232, H=272, cx=116, cy=190;
  const TAB=[[0,0.12,0.44,0.60,0.655,0.09],[0.22,0.22,0.60,0.71,0.745,0.03],[0.48,0.24,0.655,0.765,0.775,0],[0.70,0.16,0.50,0.665,0.715,0.015],[0.86,0.06,0.25,0.42,0.51,0.05],[0.95,0.02,0.09,0.18,0.25,0.09],[1,0.012,0.018,0.026,0.032,0.13]];
  const KNUCK=[[0,0.34],[0.5,0.36],[1,0.50]];
  const HULL={ stem:(z)=>0.20*Math.pow(clamp01((z-0.10)/0.76),0.75), stemFrom:0.62, stern:()=>0.17, b:0.35, p0:0.8, p1:0.9, rows:[], col:0.36, bow:9, boot:0.04, line:0.035, hdb:0.06 };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-2.0,0.62],[-1.0,0.565],[0,0.57],[1.0,0.65],[2.1,0.84]];
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], STONE=['#5d5b55','#79766e','#97938a','#b3aea3','#cbc6ba','#dfdacf','#f0ece2'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'];
  const WEARS={
    'white-azure':{ name:'White and Azure', hull:'#e9eee9', boot:'#1f3550', line:'#3f7fa8', shell:PEARL, accent:'#1f3550', crown:'#3f7fa8', teak:TEAKS, cush:'#e2ddd0', cush2:'#4f8db0', padg:'#46606e', note:'her mother’s own colours' },
    'white-ember':{ name:'White and Ember', hull:'#e9eee9', boot:'#3a2c2a', line:'#b5502e', shell:PEARL, accent:'#3a2c2a', crown:'#b5502e', teak:TEAKS, cush:'#e4dcc8', cush2:'#3f6480', padg:'#5a5450', note:'white with ember' },
    'pearl-jade':{ name:'Pearl and Jade', hull:'#dfe6df', boot:'#23443c', line:'#2f7d6b', shell:PEARL, accent:'#23443c', crown:'#2f7d6b', teak:TEAKS, cush:'#e2ddd0', cush2:'#4f9080', padg:'#4a625c', note:'pearl with jade' },
    'ink-gold':{ name:'Ink and Gold', hull:'#1e2733', boot:'#7c5a24', line:'#b8893b', shell:STONE, accent:'#b8893b', crown:'#b8893b', teak:TEAKS, cush:'#e2d9c4', cush2:'#7c3b42', padg:'#4a5058', note:'ink hull, brass head to her sail' },
    'silver-plum':{ name:'Silver and Plum', hull:'#a7b0b5', boot:'#3a2434', line:'#6c3c5c', shell:PEARL, accent:'#3a2434', crown:'#6c3c5c', teak:TEAKS, cush:'#dcd5cc', cush2:'#7f9fa8', padg:'#4c5560', note:'silver with plum' },
  };
  const EXTRA_MATS={ wool:'#b5492f' }, ROCK_={ frames:8, rollA:5.0, pitchA:2.4, heaveA:1.6, period:2.2 };
  const META={ rig:'sailDinghyIsoRig', sym:'SailDinghyIso', hull:'sail_dinghy_42', label:'Sailing dinghy, 4.2 m', kind:'open', sole:0.22, spawn:[0,-0.7,0.22], helm:{ x:0.53, y:-1.02, z:0.555 }, rock:ROCK_,
    spec:{ loa:4.2, beam:1.60, draught:0.18, heightRaised:4.68, heightStowed:0.86, seats:2, belongsTo:'superyacht_104' },
    cuts:[['cockpit','the open boat',[]]],
    craft:{ stow:{ rig:1 }, height:{ up:4.68, stowed:0.86 }, floatsAt:0.18, sailing:{ boom:-0.4 } } };
  //@@BOAT
  const _sheer=curve(sheerTab), S2=[-1,1], SOLE=META.sole, GW=0.06, ZS=0.50, ZQ=0.555, TY=yAtU(0,0.5), FD=1.10;
  const wi=(y,z)=>Math.max(0,half(y,z)-0.035);
  buildHull({ sternTop:sheerU(0), floor:()=>SOLE, cap:'teak', capB:0.7, noCap:()=>true, lines:[], butts:[] });
  for(let i=F.length-1;i>=0;i--) if(F[i].v.some(p=>Math.abs(p[0])<1e-9)) F.splice(i,1);                        // a varnished stem of her own, below
  const YB=(z)=>yAtU(1,z), ZB=sheerU(1), strake=(k)=>(y)=>lerp(Z_LINE,SHEER(y),k); at('hull','trim');
  for(let i=0,n=6;i<n;i++){ const z0=lerp(0.13,ZB+0.03,i/n), z1=lerp(0.13,ZB+0.03,(i+1)/n), P=(s,z)=>[s*(xAt(1,z)+0.012),YB(z)-0.02,z], Q=(s,z)=>[s*0.016,YB(z)+0.055,z]; for(const s of S2) add(fc([],[P(s,z0),Q(s,z0),Q(s,z1),P(s,z1)],'teak',-0.1,0.02,[s,0.3,0])); add(fc([],[Q(-1,z0),Q(1,z0),Q(1,z1),Q(-1,z1)],'teak',0.2,0.02,[0,1,0])); if(i===n-1) add(fc([],[P(-1,z1),P(1,z1),Q(1,z1),Q(-1,z1)],'teak',0.7,0.03,[0,0,1])); }
  // three broad strakes a side that follow her sheer, each in one flat tone, darker from the gunwale down; the top one in the coat's colour. They go right
  // down into the water: her sides flare, so a dark band there would show as a row of dots. A strake's lower edge stands a finger proud of the next: no line
  // is drawn, the change of tone is the lap
  for(let i=F.length-1;i>=0;i--){ if(F[i].mat==='hull') F.splice(i,1); else if((F[i].mat==='line'||F[i].mat==='boot')&&F[i].v.some(p=>p[2]>DWL-0.01)){ F[i].mat='hull'; F[i].b=-0.75; } }
  at('hull','shell'); for(const s of S2) for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], K=[0,0.32,0.62,1], M=[['hull',-0.75],['hull',0.35],['crown',0.1]], z=(u,k)=>lerp(Z_LINE,sheerU(u),k); for(let k=0;k<3;k++) add(fc([],[hp(s,a,z(a,K[k]),0.010),hp(s,b,z(b,K[k]),0.010),hp(s,b,z(b,K[k+1]),0),hp(s,a,z(a,K[k+1]),0)],M[k][0],M[k][1],0,[s,0,0.001]));
    for(let k=0;k<4;k++){ const l=lerp(DWL-0.09,Z_LINE,k/4), h=lerp(DWL-0.09,Z_LINE,(k+1)/4); add(fc([],[hp(s,a,l,0.012),hp(s,b,l,0.012),hp(s,b,h,0.012),hp(s,a,h,0.012)],'hull',-0.75,0.01,[s,0,0.001])); } }
  // inside: her planks from within, the gunwale, the varnished transom and its knees
  for(const s of S2) for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], sa=sheerU(a), sb=sheerU(b), I=(u,z,d)=>{ const p=hp(s,u,z); return [s*Math.max(0,Math.abs(p[0])-0.03-(d||0)),p[1],z]; }, up=(p,d)=>[p[0],p[1],p[2]+d], n=3;
    at('hull','lining'); for(let k=0;k<n;k++){ const t0=k/n, t1=(k+1)/n, z=(sh,t)=>lerp(SOLE-0.03,sh,t); add(fc([],[I(a,z(sa,t0)),I(b,z(sb,t0)),I(b,z(sb,t1)),I(a,z(sa,t1))],'shell',[-0.6,-0.35,-0.1][k],0,[-s,0,0.1])); }
    at('hull','trim'); const o=hp(s,a,sa,0.028), q=hp(s,b,sb,0.028); add(fc([],[up(o,0.03),up(q,0.03),up(I(b,sb,GW-0.03),0.03),up(I(a,sa,GW-0.03),0.03)],'teak',0.7,0.01,[0,0,1])); add(fc([],[up(o,0.03),up(q,0.03),up(q,-0.035),up(o,-0.035)],'teak',-0.2,0.01,[s,0,0])); add(fc([],[up(I(a,sa,GW-0.03),0.03),up(I(b,sb,GW-0.03),0.03),I(b,sb,GW-0.03),I(a,sa,GW-0.03)],'teak',-0.6,0.01,[-s,0,0])); }
  { const zs=[DWL-0.09,0.36,0.50,sheerU(0)], P=(s,z,d)=>[s*xAt(0,z),TY+d,z]; at('hull','trim'); for(let k=0;k<3;k++){ add(fc([],[P(-1,zs[k],-0.012),P(1,zs[k],-0.012),P(1,zs[k+1],-0.012),P(-1,zs[k+1],-0.012)],'teak',0.0,0.01,[0,-1,0])); add(fc([],[P(-1,zs[k],0.04),P(1,zs[k],0.04),P(1,zs[k+1],0.04),P(-1,zs[k+1],0.04)],'teak',-0.4,0,[0,1,0])); }
    const z=sheerU(0), w=xAt(0,z); add(box(-w-0.01,w+0.01,TY-0.03,TY+0.05,z-0.03,z+0.035,'teak',{ bs:-0.2, bt:0.7 })); }
  // the bottom boards, the case, the seats, the foredeck
  at('hull','floor'); add(plate(planOf((y)=>wi(y,SOLE)+0.01,TY+0.03,FD+0.10,10),SOLE,{ mat:'shell', b:-1.6, plank:0 }));
  // on either side of the boards her bilge rises to the planking, so that no water shows inside her when she rolls
  for(const s of S2) for(let i=0;i<8;i++){ const y=[lerp(TY+0.03,FD+0.10,i/8),lerp(TY+0.03,FD+0.10,(i+1)/8)], o=y.map(v=>wi(v,SOLE+0.09)+0.012), n=o.map(v=>Math.min(0.375,v*0.6)); add(fc([],[[s*n[0],y[0],SOLE+0.004],[s*n[1],y[1],SOLE+0.004],[s*o[1],y[1],SOLE+0.09],[s*o[0],y[0],SOLE+0.09]],'shell',-1.2,0.005,[-s*0.3,0,1])); }
  add(pZ([],1,SOLE+0.010,-0.37,0.37,-1.55,0.66,'teak',-3.2,0.01)); for(const x of [-0.285,-0.095,0.095,0.285]) add(pZ([],1,SOLE+0.014,x-0.079,x+0.079,-1.55,0.66,'teak',-2.1,0.02));
  at('hull','fit'); add(box(-0.040,0.040,-0.38,0.60,SOLE,ZS+0.02,'teak',{ bs:-0.3, bt:0.4 })); add(pZ([],1,ZS+0.026,-0.020,0.020,-0.05,0.55,'iron',0,0.02)); add(box(-0.016,0.016,-0.30,-0.10,ZS+0.02,ZS+0.09,'steel',{ bs:0, bt:0.6 }));
  const seat=(H_,z,th)=>{ const f=fc([],H_.map(p=>[p[0],p[1],z]),'teak',-0.5,0.01,[0,0,1]); for(let i=0;i<H_.length;i++){ const a=H_[i], b=H_[(i+1)%H_.length]; fc(f,[[a[0],a[1],z-th],[b[0],b[1],z-th],[b[0],b[1],z],[a[0],a[1],z]],'teak',-0.6,0,[b[1]-a[1],a[0]-b[0],0]); } add(f); };
  { const y0=0.06, y1=0.33; seat([[-wi(y0,ZS),y0],[wi(y0,ZS),y0],[wi(y1,ZS),y1],[-wi(y1,ZS),y1]],ZS,0.045); }
  { const y0=0.70, y1=0.95, z=ZS+0.03; seat([[-wi(y0,z),y0],[wi(y0,z),y0],[wi(y1,z),y1],[-wi(y1,z),y1]],z,0.045); }
  for(const s of S2){ const P=[]; for(let i=0;i<=5;i++){ const y=lerp(-1.42,-0.22,i/5); P.push([s*wi(y,ZS),y]); } const H_=[[s*0.42,-1.42],[s*0.42,-0.32],[s*0.46,-0.22]], Q=P.concat(H_.slice().reverse()); seat(s>0?Q.slice().reverse():Q,ZS,0.045); }
  // a long cushion on either bench, in the coat's seat colour, and a basket with a cloth by the mast
  for(const s of S2){ const O=[], I=[[0.445,-1.38],[0.445,-0.36],[0.48,-0.27]]; for(let i=0;i<=5;i++){ const y=lerp(-1.38,-0.27,i/5); O.push([wi(y,ZQ)-0.035,y]); } const P=I.concat(O.slice().reverse()).map(p=>[s*p[0],p[1]]), f=fc([],P.map(p=>[p[0],p[1],ZQ]),'cush2',0.4,0.02,[0,0,1]); for(let i=0;i<P.length;i++){ const a=P[i], b=P[(i+1)%P.length]; fc(f,[[a[0],a[1],ZS],[b[0],b[1],ZS],[b[0],b[1],ZQ],[a[0],a[1],ZQ]],'cush2',-0.7,0.01,[s*(b[1]-a[1]),s*(a[0]-b[0]),0]); } add(f); for(const y of [-0.82]) add(fc([],[[s*0.45,y-0.017,ZQ+0.004],[s*(wi(y,ZQ)-0.04),y-0.017,ZQ+0.004],[s*(wi(y,ZQ)-0.04),y+0.017,ZQ+0.004],[s*0.45,y+0.017,ZQ+0.004]],'cush2',-0.6,0.03,[0,0,1])); }
  { const x0=0.15, x1=0.45, y0=0.42, y1=0.63, z=SOLE+0.014; add(cbox(x0,x1,y0,y1,z,z+0.17,0.04,'teak',{ bs:-0.7, bt:-0.4 })); add(cbox(x0+0.03,x1-0.03,y0+0.025,y1-0.025,z+0.17,z+0.205,0.04,'wool',{ bs:0, bt:0.5, db:0.01 })); }
  { const y0=TY+0.04, y1=-1.42; seat([[-wi(y0,ZS),y0],[wi(y0,ZS),y0],[wi(y1,ZS),y1],[0.42,y1],[-0.42,y1],[-wi(y1,ZS),y1]],ZS,0.045); }
  { const ZF=(y)=>SHEER(y)-0.005, HF=planOf((y)=>Math.max(0,half(y,ZF(y))-0.02),FD,YB(0.8)-0.02,9); at('hull','floor'); add(plate(HF,(y)=>ZF(y),{ mat:'teak', b:-0.2, plank:0 })); for(const x of [-0.27,-0.09,0.09,0.27]) for(let i=0;i<4;i++){ const a=lerp(FD+0.03,1.80,i/4), b=lerp(FD+0.03,1.80,(i+1)/4); if(half(b,ZF(b))<Math.abs(x)+0.07) break; add(fc([],[[x-0.023,a,ZF(a)+0.005],[x+0.023,a,ZF(a)+0.005],[x+0.023,b,ZF(b)+0.005],[x-0.023,b,ZF(b)+0.005]],'teak',-1.3,0.02,[0,0,1])); }
    at('hull','fit'); const w=half(FD,ZF(FD))-0.03; add(box(-w,w,FD-0.035,FD+0.01,ZF(FD)-0.07,ZF(FD)+0.045,'teak',{ bs:-0.2, bt:0.7 })); { const q=(z)=>wi(FD+0.02,z)-0.005, zt=ZF(FD)-0.05, zm=0.40; for(const [a,b] of [[SOLE,zm],[zm,zt]]) add(fc([],[[-q(a),FD+0.02,a],[q(a),FD+0.02,a],[q(b),FD+0.02,b],[-q(b),FD+0.02,b]],'teak',-1.8,0,[0,-1,0])); } cleat('bow',0,1.66,ZF(1.66)); }
  for(const s of S2) cleat('quarter_'+(s<0?'port':'star'),s*(half(-1.62,SHEER(-1.62))-0.03),-1.62,SHEER(-1.62)+0.03);
  // ---- how the parts stand to one another. The rig carries the boom, the boom the sails; so a pose is read for all four at once -------------
  const REST={ rig:0, sails:0, boom:META.craft.sailing.boom, rudder:0 }; let POSE=REST;
  const poseOf=(s)=>{ s=s&&typeof s==='object'?s:{}; const v=(k,lo)=>Math.max(lo,Math.min(1,+(s[k]==null?REST[k]:s[k])||0)); return { rig:v('rig',0), sails:v('sails',0), boom:v('boom',-1), rudder:v('rudder',-1) }; };
  // the boom hangs high enough to pass over two seated heads. To stow her the sails come down first (rig 0 .. 0.35), then the mast
  const MY=0.82, MZ=0.60, M1=3.02, BZ=1.36, BL=2.22, YL=2.72, down=()=>sm(0.33,1,POSE.rig), furl=()=>Math.max(POSE.sails,sm(0,0.35,POSE.rig)), swing=()=>POSE.boom*60*DEG*(1-sm(0,0.35,POSE.rig));
  // the mast turns aft about its bolt at the mast thwart; what hangs on it goes with it, the boom folding in against it
  const withMast=(fs)=>{ const a=down()*89*DEG; return a?moved(fs,turnX(MY,MZ,a)):fs; };
  const rake=(z)=>MY-0.035*(z-MZ), onMast=(z)=>[0,rake(z),z];
  const STAY=[0,YB(ZB)-0.02,ZB+0.03];
  part({ id:'rig', lv:'rigging', ro:'rig', pivot:[0,MY,MZ], axis:[1,0,0], range:[0,89], note:'0 the mast up, 1 the mast laid aft in her with everything that hangs on it: her stowed state', build:()=>{ const f=[]; f.push(...cyl(onMast(SOLE+0.02),onMast(1.6),0.042,0.040,6,'teak',0)); f.push(...cyl(onMast(1.6),onMast(M1),0.040,0.030,6,'teak',0)); f.push(...cyl(onMast(M1),onMast(M1+0.03),0.034,0.026,6,'steel',0.4)); f.push(...cyl(onMast(2.72),onMast(2.80),0.046,0.046,6,'steel',0.2));
      const g=withMast(f), T=withMast([{ v:[onMast(2.76),onMast(2.76),onMast(2.76)] }])[0].v[0]; if(POSE.rig<0.9){ for(const s of S2) g.push(...tube([s*(half(0.80,0.64)-0.01),0.80,SHEER(0.80)+0.02],T,0.016,'iron',9)); if(furl()>0.45||down()) g.push(...tube(STAY,T,0.016,'iron',9)); }   // while the jib is set her own front edge is the forestay: a line beside it would show as a row of dots
      g.push(...box(-0.07,-0.045,MY-0.07,MY+0.07,SOLE,MZ+0.05,'steel',{ bs:0, bt:0.5 })); g.push(...box(0.045,0.07,MY-0.07,MY+0.07,SOLE,MZ+0.05,'steel',{ bs:0, bt:0.5 })); return g; } });
  // a point of the boom's own plane: r aft of the mast, z up, and d across to starboard; swung with the boom, lowered with the mast
  const GO=()=>onMast(BZ), swung=(r,z,d,tw)=>{ const g=GO(), a=swing()+(tw||0), y=rake(z), C=Math.cos(a), S=Math.sin(a); return [g[0]+S*r+C*(d||0),y-C*r+S*(d||0),z]; };
  // while the mast comes down the boom keeps its own rise, so that its end and the yard's pass over the transom; only when both have slid forward do they lie flat
  const fold=()=>sm(0.33,0.86,POSE.rig), RISE=0.12, boomP=(r,h,d)=>{ const a=down()*89*DEG+lerp(RISE,0.012,sm(0.86,1,POSE.rig)), c=Math.cos(a), s=Math.sin(a), off=0.06*fold(); return swung(off+r*c-h*s,BZ-0.82*fold()+r*s+h*c,d); };
  part({ id:'boom', state:'boom', lv:'rigging', ro:'rig', pivot:[0,rake(BZ),BZ], axis:[0,0,1], range:[-60,60], note:'-1..1: the boom 60 degrees to port .. 60 to starboard, 0 amidships; it turns about the mast', build:()=>{ const f=cyl(boomP(0.05,0,0),boomP(BL,0,0),0.030,0.026,6,'teak',0,{ caps:2 }); f.push(...cyl(boomP(BL-0.10,0,0),boomP(BL-0.05,0,0),0.034,0.034,6,'steel',0.4)); const g=withMast(f); if(POSE.rig<0.1) g.push(...tube(boomP(BL-0.18,-0.03,0),[0,TY+0.10,SHEER(TY)+0.03],0.016,'cush',9)); return g; } });
  // the sails: a main of five cloths, the head one in the coat's colour, and a jib of three. Two skins, so either side is seen in its own light
  const sheet=(f,L0,E0,cloths,cols,bel,mats)=>{ const V=[], n=cloths.length, G=[]; for(let i=0;i<n;i++){ V.push([cloths[i][0],i]); if(i+1<n) V.push([cloths[i+1][0]-0.015,i,1]); } V.push([1,n-1]);
    let way=[0,-1]; for(const [v] of V){ const a=L0(v), b=E0(v), m0=Math.hypot(b[0]-a[0],b[1]-a[1]); if(v<0.95&&m0>1e-6) way=[(b[0]-a[0])/m0,(b[1]-a[1])/m0]; const [dx,dy]=way, m=1, r=[]; for(let k=0;k<=cols;k++){ const u=k/cols, w=bel(u,v)*Math.min(1,m0/0.5); r.push([1,-1].map(e=>[lerp(a[0],b[0],u)-dy/m*(w+e*0.002),lerp(a[1],b[1],u)+dx/m*(w+e*0.002),lerp(a[2],b[2],u)])); r[k].n=[-dy/m,dx/m,0]; } G.push(r); }
    for(let i=0;i+1<V.length;i++) for(let k=0;k<cols;k++) for(const e of [0,1]){ const q=[G[i][k],G[i][k+1],G[i+1][k+1],G[i+1][k]].map(p=>p[e]), c=cloths[V[i][1]]; const w=vm(G[i][k].n,e?-1:1), n=nrm(q), Q=n[0]*w[0]+n[1]*w[1]<0?[q[0],q[3],q[2],q[1]]:q; fc(f,Q,c[1],c[2]-(V[i][2]?1:0)); } };
  part({ id:'sails', lv:'rigging', ro:'rig', pivot:[0,rake(BZ),BZ], axis:[0,0,1], range:[0,1], note:'0 the main and the jib set, 1 lowered and lashed along the boom; they go with the boom and with the mast', build:()=>{ const f=[], t=furl(), set=1-t, b=swing(), side=b>=0?1:-1, k=Math.max(0.45,Math.min(1,Math.abs(b)/(18*DEG))), ya=lerp(86*DEG,RISE,sm(0,0.9,t)), foot=lerp(1.96,BZ+0.17,sm(0.1,1,t)), yr=0.065;
      // the sails never stand quite flat: with the boom amidships they still belly to one side and fall away aloft, so she is a sailing boat from ahead and astern too
      const fo=fold(), Y=(r,h)=>fo>0?boomP(r+0.04,0.14+(h||0)*0.5,0.02):swung(yr+Math.cos(ya)*r,foot+Math.sin(ya)*r,0.30*side*set*sm(0,YL,r)*(1.45-k),0.10*k*side*set*sm(0,YL,r));
      f.push(...cyl(Y(-0.10),Y(YL*0.5),0.026,0.028,6,'teak',0.1)); f.push(...cyl(Y(YL*0.5),Y(YL),0.028,0.018,6,'teak',0.1));
      if(t<0.97){ const luff=(v)=>{ const s0=foot-BZ-0.08, s1=YL-0.06, d=v*(s0+s1); return d<s0?swung(0.05,BZ+0.08+d,0):Y(d-s0,0); }, clew=boomP(BL-0.12,0.06,0), peak=Y(YL-0.06), leech=(v)=>{ const p=[lerp(clew[0],peak[0],v),lerp(clew[1],peak[1],v),lerp(clew[2],peak[2],v)], o=0.10*Math.sin(Math.PI*v)*set, d=vn([clew[0]-luff(0)[0],clew[1]-luff(0)[1],0]); return [p[0]+d[0]*o,p[1]+d[1]*o,p[2]]; };
        const wt=['shell',1.9], cr=['crown',1.2]; sheet(f,luff,leech,[[0,...wt],[0.17,...wt],[0.35,...wt],[0.54,...wt],[0.74,...cr]],3,(u,v)=>side*k*0.13*set*Math.sin(Math.PI*Math.pow(u,0.85))*(1-0.45*v));
        // the jib: along the forestay, its clew led to the lee side
        const tack=[0,STAY[1]-0.03,STAY[2]+0.07], head=onMast(2.68), hz=lerp(1,0.04,t), jl=(v)=>[0,lerp(tack[1],head[1]+0.03,v*hz),lerp(tack[2],head[2],v*hz)], jc=[side*lerp(0.12,0.36,k)*(0.75+0.25*Math.min(1,Math.abs(b)/(60*DEG))*1.6),0.80+0.05*k,SHEER(0.9)+0.17], je=(v)=>{ const h=jl(1); return [lerp(jc[0],h[0],v),lerp(jc[1],h[1],v)+0.04*Math.sin(Math.PI*v),lerp(jc[2],h[2],v)]; };
        if(hz>0.15&&!down()) sheet(f,jl,je,[[0,...wt],[0.34,...wt],[0.68,...cr]],2,(u,v)=>side*(0.01+k*0.08)*Math.sin(Math.PI*Math.pow(u,0.9))*(1-v*0.5)); if(t<0.5&&!down()) f.push(...tube(jc,[side*(wi(0.35,0.55)-0.02),0.35,SHEER(0.35)+0.02],0.016,'cush',9)); }
      if(t>0.25){ const q=sm(0.25,1,t), r=0.085*q; const R=(a)=>boomP(a,0.055+(fo>0?0.02:0.02),0); f.push(...cyl(R(0.16),R(0.42),r*0.55,r,7,'shell',0)); f.push(...cyl(R(0.42),R(1.55),r,r*0.92,7,'shell',0,{ caps:0 })); f.push(...cyl(R(1.55),R(2.08),r*0.92,r*0.45,7,'crown',-0.4)); for(const a of [0.42,0.85,1.28,1.72]) f.push(...cyl(R(a-0.02),R(a+0.02),r*1.12,r*1.12,7,'accent',0.4)); }
      const g=withMast(f);
      if(t>0.6){ const z=SHEER(1.4); g.push(...cbox(-0.16,0.14,1.22,1.50,z+0.0,z+0.10,0.06,'shell',{ bs:-0.3, bt:0.4 })); g.push(...cbox(-0.10,0.20,1.40,1.56,z+0.01,z+0.13,0.05,'crown',{ bs:-0.6, bt:0 })); }
      return g; } });
  // the rudder on the transom and its tiller; unshipped and laid in her when the mast is down
  part({ id:'rudder', lv:'hull', ro:'part', pivot:[0,TY-0.05,0.5], axis:[0,0,1], range:[-35,35], note:'-1..1: 35 degrees either way, the tiller with it; it comes off and lies in her while the mast is down', build:()=>{ const f=[], y=TY-0.045, blade=[[0,0.66],[0,0.02],[-0.10,0.0],[-0.12,0.10],[-0.10,0.36],[-0.06,0.50],[-0.05,0.66]], w=0.018; for(const s of S2) fc(f,blade.map(([a,z])=>[s*w,y+a,z]),'teak',-0.2,0,[s,0,0]); for(let i=0;i<blade.length;i++){ const a=blade[i], c=blade[(i+1)%blade.length]; fc(f,[[-w,y+a[0],a[1]],[w,y+a[0],a[1]],[w,y+c[0],c[1]],[-w,y+c[0],c[1]]],'teak',-0.4,0,[0,(a[1]-c[1]),-(a[0]-c[0])].map(v=>-v)); }
      f.push(...beam([0,y-0.03,0.675],[0,y+0.92,0.735],0.050,0.040,'teak',-1.3,{ w2:0.036, h2:0.034 })); f.push(...box(-0.028,0.028,y-0.055,y+0.02,0.60,0.70,'steel',{ bs:0, bt:0.5 }));
      if(POSE.rig<0.3) return moved(f,turnZ([0,y],POSE.rudder*35*DEG)); const lie=(p)=>[-0.30+(p[2]-0.35)*0.50,-0.30+(p[1]-y)*1.0-0.55,SOLE+0.05+p[0]]; return moved(f,lie); } });
  // core lists build each part by its own number; here all are read together, so the lists are drawn up again
  { const listOf=(s)=>{ POSE=poseOf(s); const o=F.slice(); try { for(const p of PARTS) for(const f of p.build(POSE[p.id])) o.push(f); } finally { POSE=REST; } return o; }; faceList=listOf; partFaces=(id,s)=>{ POSE=poseOf(typeof s==='number'?{ [id]:s }:s); const o=[]; try { for(const p of PARTS) if(p.id===id) o.push(...p.build(POSE[id])); } finally { POSE=REST; } return o; }; }
  // small lamps: a red and a green on the foredeck, a white one on the transom, one under the thwart
  const bead=(id,kind,p,dir,m,b)=>{ const [x,y,z]=p, f=box(x-0.035,x+0.035,y-0.04,y+0.04,z-0.05,z,'steel',{ bs:0, bt:0.5 }); f.push(...box(x-0.030,x+0.030,y-0.035,y+0.035,z,z+0.06,m,{ bs:b, bt:b })); at('hull','trim'); add(f); LAMPS.push({ id, kind, x, y, z:z+0.03, dir, lv:'hull', colour:LAMP_COL[kind], reach:LAMP_R[kind], part:null }); };
  bead('nav_port','port',[-(half(1.42,SHEER(1.42))-0.09),1.42,SHEER(1.42)+0.05],[-1,0,0],'glowN',-9); bead('nav_star','star',[half(1.42,SHEER(1.42))-0.09,1.42,SHEER(1.42)+0.05],[1,0,0],'glowN',9); bead('nav_stern','stern',[-0.30,TY+0.01,sheerU(0)+0.08],[0,-1,0],'glow',1);
  { const x=0.041; at('hull','fit'); for(const s of S2) add(fc([],[[s*x,-0.18,SOLE+0.09],[s*x,-0.06,SOLE+0.09],[s*x,-0.06,SOLE+0.13],[s*x,-0.18,SOLE+0.13]],'glow',1,0.02,[s,0,0])); LAMPS.push({ id:'case', kind:'step', x:0, y:-0.12, z:SOLE+0.11, dir:[0,0,-1], lv:'hull', colour:'warm', reach:0.9, part:null }); }
  SEATS.push({ id:'helm', x:0.53, y:-1.02, z:ZQ, face:270 }, { id:'crew', label:'Crew', x:-0.54, y:-0.60, z:ZQ, face:90 });
  AREAS.push({ id:'cockpit', cut:'cockpit', z:SOLE, poly:rect(-0.16,-1.18,0.16,-0.62), note:'the bottom boards between the benches' });
  ACTS.push({ id:'board_star', action:'board', label:'Over the side', prompt:'Step across', at:[0.72,-0.6,0.60] },{ id:'board_port', action:'board', label:'Over the side', prompt:'Step across', at:[-0.72,-0.6,0.60] },{ id:'sails', action:'open_close', label:'Sails', prompt:'Lower · hoist', at:[0,0.55,0.95], more:{ state:'sails' } });
  finish();
  // she has a tiller, not a wheel; and two of her parts swing both ways from the middle
  walk().interact.find(i=>i.id==='helm').prompt='Take the tiller';
  // low benches along her sides: one sits across the boat, facing the sail, with the legs out before one; `feet` is the place on the boards
  for(const s of walk().anchors.seats){ s.pose='legs_out'; s.feet={ x:q3(s.x-Math.sign(s.x)*0.36), y:s.y, z:q3(SOLE+0.014) }; }
  { const g=geometry(); for(const p of g.parts) if(p.id==='boom') p.rest=REST.boom; g.states.boom='-1..1 (the boom: 60 degrees to port .. 60 to starboard, 0 amidships; the sails go with it; left out she stands at -0.4, as she sails)'; g.states.rudder='-1..1 (the rudder: 35 degrees either way, the tiller with it; + turns her to starboard)'; for(const p of g.parts){ if(p.id==='boom') p.on='rig'; if(p.id==='sails') p.on='boom'; } }
})(typeof globalThis !== 'undefined' ? globalThis : this);
