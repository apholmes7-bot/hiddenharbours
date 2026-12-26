/* TENDER, TWIN-HULLED FAST BOAT, 7.0 M: the 58 m yacht's own. Two slim hulls with upright cut bows and a dark tunnel between them, faceted sides with a
   black stripe let in, a flat deck from bow to bow, blue lounges fore and aft, the wheel amidships under a small flat dark roof on two raked struts.
   For the garage the struts swing down and the roof lies flat over the wheel.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keels' bottom, on the centreline between the hulls. */
(function (root) {
  'use strict';
  const L=7.0, UL=7.0, BEAM=2.70, DWL=0.42, ZT=1.17, PX=32, W=312, H=272, cx=156, cy=156;
  // the outer side of either hull: [u, at the bottom, at the water, at the edge of the fold, at ZT, keel z]
  const TAB=[[0,0.90,1.14,1.24,1.21,0.10],[0.13,0.90,1.21,1.34,1.27,0.04],[0.30,0.90,1.22,1.35,1.28,0.01],[0.50,0.90,1.22,1.35,1.28,0],[0.66,0.90,1.20,1.35,1.28,0.01],[0.80,0.91,1.10,1.26,1.20,0.04],[0.92,0.92,0.99,1.10,1.05,0.09],[1,0.90,0.925,0.965,0.945,0.16]];
  const KNUCK=[[0,0.64],[0.17,0.665],[0.87,0.785],[1,0.80]];
  const HULL={ stem:(z)=>z>0.495?-0.20*(z-0.495):-0.6*(0.495-z), stemFrom:0.78, stern:(z)=>Math.max(0,0.25*(z-0.495)), b:0.35, p0:1, p1:1, rows:[], hdb:0.15 };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-3.5,0.62],[-2.76,0.62],[-2.40,1.02],[0,1.08],[1.9,1.14],[3.10,1.10],[3.5,0.96]];
  const PALE=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], BONE=['#645f54','#837d6f','#a29b8b','#bdb6a5','#d5cfbf','#e8e3d5','#f5f2e8'], TEAKS=['#4f3a22','#6d5230','#8b6b42','#a88657','#c0a072','#d2b68c','#e3cda8'];
  const INK=['#0e1114','#171b21','#232a32','#333c46','#4a555f'], STONE=['#8e877a','#a29b8b','#b5ad9c','#c6beac','#d5cfbf'];                       // the stripe in her side: black, but stone on a dark hull, where black is lost
  const WEARS={
    'storm-white':{ name:'Storm and White', hull:'#7d8a93', boot:'#2f8f92', line:PALE, shell:PALE, accent:'#2b3a46', crown:PALE, teak:TEAKS, cush:'#dcd9cf', cush2:'#4f7f98', padg:'#54626c', wool:'#b5492f', oil:'#d9a13a', note:'her mother’s own colours: storm grey, white, blue seats' },
    'graphite-amber':{ name:'Graphite and Amber', hull:'#343b42', boot:'#d08b32', line:BONE, shell:BONE, accent:'#d08b32', crown:BONE, teak:TEAKS, cush:'#dad3c4', cush2:'#c0843c', padg:'#4c5257', wool:'#4a6f80', oil:'#5c8a86', band:STONE, note:'graphite with an amber line and amber seats' },
    'ice-navy':{ name:'Ice and Navy', hull:'#c9d6dc', boot:'#20385a', line:PALE, shell:PALE, accent:'#20385a', crown:PALE, teak:TEAKS, cush:'#dfe0da', cush2:'#2f527c', padg:'#4a5c6e', wool:'#b5492f', oil:'#d9a13a', note:'ice blue with navy line and seats' },
    'sand-ink':{ name:'Sand and Ink', hull:'#b9a88c', boot:'#2a3440', line:BONE, shell:BONE, accent:'#2a3440', crown:BONE, teak:TEAKS, cush:'#e2dccd', cush2:'#3d4c5c', padg:'#555a5c', wool:'#a8452f', oil:'#d9a13a', note:'sand and bone with ink line and seats' },
    'moss-bone':{ name:'Moss and Bone', hull:'#5c6b52', boot:'#8a5a34', line:BONE, shell:BONE, accent:'#8a5a34', crown:BONE, teak:TEAKS, cush:'#ded6c4', cush2:'#8a5a34', padg:'#525a50', wool:'#4f7a8c', oil:'#d9a13a', note:'moss and bone with leather seats' },
  };
  const EXTRA_MATS={ band:INK, wool:'#b5492f', oil:'#d9a13a' }, ROCK_={ frames:8, rollA:2.0, pitchA:1.4, heaveA:1.4, period:2.4 };
  const META={ rig:'tenderTwinIsoRig', sym:'TenderTwinIso', hull:'tender_twin_70', label:'Twin-hulled fast boat, 7.0 m', kind:'open', sole:0.49, spawn:[0.80,-2.12,0.49], helm:{ x:0.26, y:0.12, z:1.00 }, rock:ROCK_,
    spec:{ loa:7.0, beam:2.70, draught:0.42, heightRaised:2.80, heightStowed:1.55, seats:11, belongsTo:'superyacht_58' },
    cuts:[['cockpit','the way in, right aft, and the bathing steps',[]],['deck','the bow deck',[]],['cabin','the lounges and the wheel: the roof lifts off',['top']]],
    craft:{ stow:{ roof:1 }, height:{ up:2.80, stowed:1.55 }, floatsAt:0.42 } };
  //@@BOAT
  const _sheer=broken(sheerTab), S2=[-1,1], SOLE=META.sole, STEPZ=0.62, BRZ=0.84, Y0=-2.50, Y1=2.50;
  // ==== a hull of two: each has its outer side from the table above and a flat inner side of its own ====
  const INN=broken([[0,0.62],[0.13,0.57],[0.72,0.57],[0.87,0.66],[1,0.885]]), inn=(y)=>INN((y+L/2)/UL), wi=broken([[-2.5,1.10],[1.6,1.10],[2.5,0.98]]);
  const YK=[-3.5,-3.12,-2.76,-2.50,-2.40,-2.30,-2.05,-1.2,0,1.12,1.9,2.2,2.5,2.6,3.10,3.30,3.5], UK=YK.map(y=>(y+L/2)/UL), YC=2.92, YE=3.10;   // the frames; the bow deck's edge at the centre and at the hulls
  const bandLo=(u)=>station(u).zk, bandHi=(y,u)=>bandLo(u)+(y<=-2.299||y>=2.599?0:lerp(0.15,0.095,(y+2.3)/4.9));                                      // the black stripe: tall aft, a blade forward
  const bandIn=(y)=>y<=-2.299||y>=2.599?0:0.035;
  const topZ=(u)=>{ let z=ZT; for(let i=0;i<8;i++) z=SHEER(yAtU(u,z)); return z; };
  const IN=(s,u,z,off)=>[s*(INN(u)-(off||0)),yAtU(u,z),z];
  at('hull','shell');
  for(const s of S2) for(let i=0;i+1<UK.length;i++){ const a=UK[i], b=UK[i+1], ya=YK[i], yb=YK[i+1], za=topZ(a), zb=topZ(b), A=station(a), B=station(b), Zb=DWL+0.075;
    const q=(z0a,z0b,z1a,z1b,m,t,o0,o1)=>{ z0a=Math.min(z0a,za); z1a=Math.min(z1a,za); z0b=Math.min(z0b,zb); z1b=Math.min(z1b,zb); add(fc([],[hp(s,a,z0a,-(o0?o0[0]:0)),hp(s,b,z0b,-(o0?o0[1]:0)),hp(s,b,z1b,-(o1?o1[1]:0)),hp(s,a,z1a,-(o1?o1[0]:0))],m,t,0,[s,0,0.001])); };
    const ka=A.kz, kb=B.kz, ma=lerp(ka,DWL,0.5), mb=lerp(kb,DWL,0.5), d=[bandIn(ya),bandIn(yb)], l0=[bandLo(a),bandLo(b)], h0=[bandHi(ya,a),bandHi(yb,b)];
    q(ka,kb,ma,mb,'boot',-0.4); q(ma,mb,Zb,Zb,'boot',1); q(Zb,Zb,l0[0],l0[1],'hull',HB);
    if(d[0]||d[1]){ q(l0[0],l0[1],h0[0],h0[1],'band',-2.2,null,d); q(h0[0],h0[1],h0[0]+0.001,h0[1]+0.001,'band',-2,d,null); }
    q(h0[0],h0[1],za,zb,'hull',HB+0.1);
    // the inner side: up to the deck forward and aft, up to the well's floor between; what lies back in the tunnel is dark
    const ym=(ya+yb)/2, mouth=ym>YC-0.10||ym<-2.95, ta=ym>YC-0.3?za:ym<Y0?Math.min(za,STEPZ):SOLE-0.03, tb=ym>YC-0.3?zb:ym<Y0?Math.min(zb,STEPZ):SOLE-0.03, w=[-s,0,0.001], Zi=mouth?Zb:DWL, M=mouth?'hull':'iron', t=mouth?HB-0.6:-2.5;
    add(fc([],[IN(s,a,Zi),IN(s,b,Zi),IN(s,b,tb),IN(s,a,ta)],M,t,0,w)); add(fc([],[IN(s,a,ma),IN(s,b,mb),IN(s,b,Zi),IN(s,a,Zi)],mouth?'boot':'iron',mouth?-0.6:-2.5,0,w)); add(fc([],[hp(s,a,ka),hp(s,b,kb),IN(s,b,mb),IN(s,a,ma)],'boot',-0.8,0,[-s,0,-0.5])); }
  for(const s of S2){ const zt=topZ(1), zs=[station(1).kz,DWL-0.05,DWL+0.075,station(1).zk,zt], zq=[station(0).kz,DWL-0.05,DWL+0.075,STEPZ];                               // the cut bow, the flat stern
    for(let k=0;k<4;k++) add(fc([],[IN(s,1,zs[k]),hp(s,1,zs[k]),hp(s,1,zs[k+1]),IN(s,1,zs[k+1])],k<2?'boot':'hull',HB+0.8,0,[0,1,0])); for(let k=0;k<3;k++) add(fc([],[IN(s,0,zq[k]),hp(s,0,zq[k]),hp(s,0,zq[k+1]),IN(s,0,zq[k+1])],k<2?'boot':'hull',k<2?0:HB,0,[0,-1,0])); }
  // ==== the tunnel: its dark mouths, and its roof ====
  const DK=(y)=>SHEER(y), ye=(x)=>lerp(YC,YE,Math.abs(x)/inn(YE)), xE=inn(YE);
  at('hull','shell'); for(const s of S2){ const f=(o,z)=>[[0,YC-o,DK(YC)-z],[s*(xE+o*0.2),YE-o,DK(YE)-z]], A=f(0,0), B=f(0,0.11), C=f(0.09,0.11), D=[[0,YC-0.09,DWL+0.02],[s*xE,YE-0.09,DWL+0.02]];
    add(fc([],[A[0],A[1],B[1],B[0]],'shell',0.1,0.01,[0,1,0])); add(fc([],[B[0],B[1],C[1],C[0]],'iron',-2.5,0,[0,0,-1])); add(fc([],[C[0],C[1],D[1],D[0]],'iron',-4,0,[0,1,0])); }
  const BY=-3.00; add(pY([],-1,BY,-0.62,0.62,BRZ-0.10,BRZ,'shell',0.1,0.01)); add(pZ([],-1,BRZ-0.10,-0.62,0.62,BY,BY+0.08,'iron',-2.5)); add(pY([],-1,BY+0.08,-0.62,0.62,DWL+0.02,BRZ-0.10,'iron',-4)); add(pZ([],-1,SOLE-0.04,-0.60,0.60,BY+0.08,YC-0.09,'iron',-3));
  // ==== decks: the bow deck from hull to hull, the horns, the sides, the bathing steps and the bridge between them ====
  at('hull','floor');
  for(const s of S2){ const o=(y)=>[s*half(y,DK(y)),y,DK(y)], n=(y)=>[s*inn(y),y,DK(y)]; add(fc([],[[0,Y1,DK(Y1)],o(Y1),o(YE),n(YE),[0,YC,DK(YC)]],'shell',0.2,0,[0,0,1]));
    const uh=(YE+L/2)/UL, hz=(u,f)=>{ const z=topZ(u); return f?hp(s,u,z):IN(s,u,z); }; const U=UK.filter(u=>u>=uh-1e-6); add(fc([],[o(YE),hz(U[1],1),hz(U[1],0),n(YE)],'shell',0.6,0,[0,0,1])); for(let i=1;i+1<U.length;i++) add(fc([],[hz(U[i],1),hz(U[i+1],1),hz(U[i+1],0),hz(U[i],0)],'shell',0.6,0,[0,0,1]));
    // the side deck, one flat plane folded down at the quarter
    const ys=[-2.76,-2.40,-1.2,0,1.12,1.9,Y1]; for(let i=0;i+1<ys.length;i++){ const a=ys[i], b=ys[i+1]; add(fc([],[o(a),o(b),[s*wi(b),b,DK(b)-0.015],[s*wi(a),a,i?DK(a)-0.015:STEPZ]],'shell',i?0.2:0.5,0,[0,0,1])); if(i) add(fc([],[[s*wi(a),a,DK(a)-0.015],[s*wi(b),b,DK(b)-0.015],[s*wi(b),b,SOLE],[s*wi(a),a,SOLE]],'shell',-0.7,0,[-s,0,0])); }
    add(fc([],[[s*wi(-2.4),-2.40,DK(-2.4)-0.015],[s*wi(-2.4),-2.76,STEPZ],[s*wi(-2.4),Y0,STEPZ],[s*wi(-2.4),Y0,SOLE],[s*wi(-2.4),-2.40,SOLE]],'shell',-0.6,0,[-s,0,0]));
    // the bathing step: teak in a pale rim
    const st=(y,d)=>[s*(half(y,STEPZ)-d),y,STEPZ], si=(y,d)=>[s*(inn(y)+d),y,STEPZ]; add(fc([],[hp(s,0,STEPZ),st(-3.12,0),st(-2.76,0),[s*half(-2.76,STEPZ),Y0,STEPZ],si(Y0,0),si(-2.76,0),IN(s,0,STEPZ)],'shell',0.2,0,[0,0,1]));
    const e=0.004; add(fc([],[[s*(half(-3.38,STEPZ)-0.07),-3.38,STEPZ+e],[s*(half(-2.8,STEPZ)-0.07),-2.80,STEPZ+e],[s*(inn(-2.8)+0.07),-2.80,STEPZ+e],[s*(inn(-3.38)+0.07),-3.38,STEPZ+e]],'teak',0,0.01,[0,0,1])); }
  add(pZ([],1,BRZ,-0.62,0.62,BY,Y0,'shell',0.2)); add(pY([],1,Y0,-0.62,0.62,STEPZ,BRZ,'shell',-0.4)); add(pZ([],1,BRZ+0.004,-0.54,0.54,BY+0.07,Y0-0.03,'teak',0,0.01)); for(const s of S2) add(pX([],s,s*0.62,BY,Y0,STEPZ,BRZ,'shell',-0.2));
  // the well
  add(fc([],[[-wi(Y0),Y0,SOLE],[wi(Y0),Y0,SOLE],[wi(1.6),1.6,SOLE],[wi(Y1),Y1,SOLE],[-wi(Y1),Y1,SOLE],[-wi(1.6),1.6,SOLE]],'teak',-0.1,0,[0,0,1])); for(let i=-3;i<=3;i++) add(pZ([],1,SOLE+0.004,i*0.28-0.024,i*0.28+0.024,Y0,Y1,'teak',-1.0,0.01));
  at('hull','lining'); add(pY([],1,Y0,-1.10,1.10,SOLE,STEPZ,'shell',-0.4)); add(pY([],-1,Y1,-wi(Y1),wi(Y1),SOLE,DK(Y1),'shell',-0.7));
  // ==== lounges ====
  // a solid between two outlines of one count; a cushion with its edge folded over
  const slab=(P,z0,Q_,z1,m,bs,bt,o)=>{ const f=[], n=P.length, c=[0,1].map(k=>P.reduce((t,p)=>t+p[k]/n,0)); for(let i=0;i<n;i++){ const j=(i+1)%n, a=P[i], b=P[j]; let w=[b[1]-a[1],a[0]-b[0],0]; if(w[0]*((a[0]+b[0])/2-c[0])+w[1]*((a[1]+b[1])/2-c[1])<0) w=vm(w,-1); fc(f,[[...a,z0],[...b,z0],[...Q_[j],z1],[...Q_[i],z1]],m,bs,o&&o.db,w); } fc(f,Q_.map(p=>[...p,z1]),(o&&o.mt)||m,bt,o&&o.db,[0,0,1]); return f; };
  const inset=(P,d)=>{ const n=P.length, c=[0,1].map(k=>P.reduce((t,p)=>t+p[k]/n,0)); return P.map(p=>{ const v=[c[0]-p[0],c[1]-p[1]]; return [p[0]+Math.sign(v[0])*Math.min(d,Math.abs(v[0])*0.6),p[1]+Math.sign(v[1])*Math.min(d,Math.abs(v[1])*0.6)]; }); };
  const cushion=(P,z0,z1,m,b)=>{ const Q_=inset(P,0.035); return slab(P,z0,P,z1-0.035,m,b-0.5,b).concat(slab(P,z1-0.035,Q_,z1,m,b+0.2,b+0.6)); };
  const R4=(x0,x1,y0,y1)=>[[x0,y0],[x1,y0],[x1,y1],[x0,y1]], SEAT=SOLE+0.42, BACK=1.23, seat=(id,x,y,face,label)=>SEATS.push({ id, x, y, z:SEAT, face, label });
  at('hull','fit');
  { // aft: an L, across the stern and up the port side, and a small table one can walk round
    const c='cush2'; add(slab(R4(-1.10,0.44,Y0,-1.98),SOLE,R4(-1.10,0.44,Y0,-1.94),SEAT-0.11,'shell',-0.4,0)); add(slab(R4(-1.10,-0.60,-1.98,-0.86),SOLE,R4(-1.10,-0.56,-1.98,-0.82),SEAT-0.11,'shell',-0.4,0));
    add(cushion(R4(-0.96,-0.50,-2.34,-1.93),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.48,-0.03,-2.34,-1.93),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.01,0.44,-2.34,-1.93),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.96,-0.55,-1.91,-1.37),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.96,-0.55,-1.35,-0.81),SEAT-0.11,SEAT,c,0.2));
    for(const [a,b] of [[-1.10,-0.48],[-0.48,0.44]]) add(slab(R4(a,b,-2.50,-2.32),SEAT-0.08,R4(a+0.02,b-0.02,-2.50,-2.40),BACK,c,-0.1,0.5)); for(const [a,b] of [[-2.32,-1.58],[-1.58,-0.84]]) add(slab(R4(-1.12,-0.94,a,b),SEAT-0.08,R4(-1.13,-1.02,a+0.02,b-0.06),BACK,c,-0.1,0.5));
    add(pY([],-1,Y0-0.004,-1.10,0.46,STEPZ,1.06,'shell',0)); add(slab(R4(0.44,0.49,Y0,-1.92),SOLE,R4(0.44,0.49,Y0,-1.95),1.06,'shell',0,0.4));
    const T=[[-0.02,-1.36],[0.08,-1.44],[0.36,-1.44],[0.36,-1.00],[0.26,-0.92],[-0.02,-0.92]]; add(cyl([0.17,-1.18,SOLE],[0.17,-1.18,SOLE+0.42],0.05,0.05,5,'steel',0)); add(slab(T,SOLE+0.42,T,SOLE+0.46,'iron',0.6,0)); add(slab(inset(T,0.03),SOLE+0.46,inset(T,0.03),SOLE+0.462,'shell',0,0,{ db:0.01 }));
    seat('aft_1',-0.73,-2.12,0,'After seat'); seat('aft_2',-0.255,-2.12,0,'After seat'); seat('aft_3',0.215,-2.12,0,'After seat'); seat('side_1',-0.75,-1.64,90,'Side seat'); seat('side_2',-0.75,-1.08,90,'Side seat'); }
  { // forward: a U that opens to the wheel; its back is left out in the middle, the way up to the bow deck
    const c='cush2', g=0.33; for(const s of S2){ const m=(P)=>P.map(p=>[s*p[0],p[1]]);
      add(slab(m([[0.64,1.55],[1.10,1.55],[1.10,1.95],[0.64,1.95]]),SOLE,m([[0.60,1.51],[1.10,1.51],[1.10,1.95],[0.60,1.95]]),SEAT-0.11,'shell',-0.4,0));
      add(cushion(m([[0.59,1.50],[0.97,1.50],[0.95,1.92],[0.59,1.92]]),SEAT-0.11,SEAT,c,0.2)); add(cushion(m([[g+0.02,1.94],[0.95,1.94],[0.90,2.36],[g+0.02,2.36]]),SEAT-0.11,SEAT,c,0.2));
      add(slab(m([[0.95,1.52],[1.12,1.52],[1.06,2.03],[0.91,2.03]]),SEAT-0.08,m([[1.03,1.60],[1.13,1.60],[1.08,2.03],[1.00,2.03]]),BACK+0.03,c,-0.1,0.5)); add(slab(m([[0.91,2.05],[1.06,2.05],[1.00,2.53],[0.84,2.34]]),SEAT-0.08,m([[1.00,2.05],[1.08,2.05],[1.01,2.54],[0.91,2.44]]),BACK+0.03,c,-0.1,0.5));
      add(slab(m([[g+0.02,2.34],[0.84,2.34],[0.98,2.53],[g+0.02,2.53]]),SEAT-0.08,m([[g+0.04,2.44],[0.915,2.44],[1.012,2.54],[g+0.04,2.54]]),BACK+0.03,c,-0.1,0.5));
      const id=s<0?'port':'star'; seat('fore_'+id+'_1',s*0.77,1.71,s<0?90:270,'Fore seat'); seat('fore_'+id+'_2',s*0.62,2.15,180,'Fore seat'); }
    add(slab(R4(-0.96,0.96,1.98,Y1),SOLE,R4(-0.96,0.96,1.94,Y1),SEAT-0.11,'shell',-0.4,0)); add(cushion(R4(-g,g,1.94,2.30),SEAT-0.11,SEAT,c,0.2)); add(box(-g-0.03,g+0.03,2.30,Y1,SEAT-0.11,SEAT,'padg',{ bs:-0.4, bt:0 })); }
  // ==== amidships: two chairs, a low folded console, the wheel ====
  for(const [id,x] of [['mate',-0.26],['helm',0.26]]){ const z=SOLE, y=0.12; add(cbox(x-0.13,x+0.13,y-0.12,y+0.14,z,z+0.03,0.04,'iron',{ bs:0, bt:-0.6 })); add(cyl([x,y,z+0.03],[x,y,z+0.36],0.06,0.05,5,'steel',0)); add(slab(R4(x-0.16,x+0.16,y-0.16,y+0.16),z+0.33,R4(x-0.225,x+0.225,y-0.22,y+0.22),z+0.40,'iron',0.4,0.5));
    add(cushion(R4(x-0.23,x+0.23,y-0.17,y+0.24),z+0.39,z+0.51,'cush2',0.2)); const B=(w0,w1,a,b,c,d,z0,z1,m,bs,bt)=>add(slab(R4(x-w0,x+w0,y-a,y-b),z+z0,R4(x-w1,x+w1,y-c,y-d),z+z1,m,bs,bt)); B(0.225,0.225,0.25,0.13,0.31,0.21,0.42,0.75,'cush2',-0.1,-0.1); B(0.225,0.16,0.31,0.21,0.35,0.26,0.75,0.95,'cush2',0,0.6); B(0.18,0.18,0.275,0.25,0.335,0.31,0.36,0.72,'iron',0.6,1);
    SEATS.push({ id, x, y, z:z+0.51, face:0, label:id==='mate'?'Second chair':'Helm' }); }
  { const R0=[[0,0.58],[0.47,0.58],[0.52,0.72],[0.32,1.01],[0,1.01]], R2=[[0,0.80],[0.42,0.80],[0.475,0.82],[0.30,0.965],[0,0.965]], zt=1.255; add(loft([ringOf(R0,SOLE),ringOf(R0,1.07),ringOf(R2,zt)],[['shell',-0.3],(i)=>i===0?['iron',0.7]:['shell',0.3]])); add(lid(R2,zt,'iron',-1.2));
    const D=(x,t)=>[x,lerp(0.58,0.80,t),lerp(1.07,zt,t)+0.005]; for(const [a,b] of [[-0.40,-0.06],[0.06,0.12],[0.40,0.46]]) add(fc([],[D(a,0.24),D(b,0.24),D(b,0.84),D(a,0.84)],'glas',2.2,0.03,[0,-1,1]));
    add(pY([],1,1.014,-0.30,0.30,0.80,0.85,'accent',0.6,0.01)); add(pY([],1,1.014,-0.22,0.22,0.56,0.74,'iron',0.4,0.01)); }
  for(const s of S2) add(box(Math.min(s*0.505,s*0.60),Math.max(s*0.505,s*0.60),0.52,0.96,SOLE,SOLE+0.03,'iron',{ bs:0, bt:-1 }));                     // the plates the struts stand on
  setWheel({ x:0.26, y:0.54, z:SOLE+0.79 });
  // what shows in the seams between the backs: their own colour, darker, not the white behind
  at('hull','fit'); add(pY([],1,-2.46,-1.08,0.42,SEAT,BACK-0.01,'cush2',-1.0)); add(pX([],1,-1.07,-2.32,-0.92,SEAT,BACK-0.01,'cush2',-1.0)); for(const s of S2) add(pX([],-s,s*1.045,1.94,2.14,SEAT,BACK+0.02,'cush2',-1.0));
  // ==== people's things ====
  { // a striped blanket over the back of the after seat
    const f=[], y0=-2.512, zt=BACK+0.012, B=(a,b,m,o)=>{ fc(f,[[a,y0-o,0.93],[b,y0-o,0.93],[b,y0-o,zt+o],[a,y0-o,zt+o]],m,0.3,0.01+o,[0,-1,0]); fc(f,[[a,y0-o,zt+o],[b,y0-o,zt+o],[b,-2.39+o,zt+o],[a,-2.39+o,zt+o]],m,0,0.01+o,[0,0,1]); fc(f,[[a,-2.39+o,zt+o],[b,-2.39+o,zt+o],[b,-2.335+o,0.98],[a,-2.335+o,0.98]],m,0.3,0.01+o,[0,1,0.2]); }; B(0.08,0.41,'wool',0); B(0.14,0.20,'cush',0.006); B(0.29,0.35,'cush',0.006); add(f); }
  { // a chart and two mugs on the table
    const z=SOLE+0.466, Q4=(P,m,b,d)=>add(fc([],P.map(p=>[p[0],p[1],z+d]),m,b,0.01+d,[0,0,1])); Q4([[0.02,-1.38],[0.26,-1.41],[0.28,-1.13],[0.04,-1.10]],'cush',-0.6,0); Q4([[0.02,-1.38],[0.17,-1.40],[0.12,-1.24],[0.03,-1.22]],'cush2',0.4,0.004);
    add(cyl([0.27,-1.02,z],[0.27,-1.02,z+0.10],0.055,0.055,5,'wool',0.6,{ bc:0.6 })); add(cyl([0.06,-1.00,z],[0.06,-1.00,z+0.10],0.055,0.055,5,'wool',0.6,{ bc:0.6 })); }
  // an oilskin over the back of the second chair
  add(slab(R4(-0.47,-0.05,-0.25,-0.05),SOLE+0.56,R4(-0.42,-0.10,-0.27,-0.12),SOLE+0.965,'oil',0,0.2));
  // ==== the roof: t 1 swings the struts down, the roof lies flat over the wheel and the screen folds forward ====
  const HR=[[0,-0.94],[0.72,-1.06],[0.97,-0.40],[0.78,0.96],[0,1.20]], FT=[0.80,0.94], ZR=2.40, ZS=1.476, a0=Math.atan2(ZR-FT[1],-0.02-FT[0]), LS=Math.hypot(ZR-FT[1],-0.02-FT[0]), a1=Math.PI-Math.asin((ZS-FT[1])/LS);
  const lens=(x,y,z,w,d,h,m,b)=>cbox(x-w/2,x+w/2,y-d/2,y+d/2,z,z+h,0.015,m,{ bs:b, bt:b });
  part({ id:'roof', lv:'top', ro:'roof', pivot:[0,FT[0],FT[1]], axis:[1,0,0], range:[0,q3((a1-a0)/DEG)], note:'the roof, its two struts and the screen: 0 up, 1 swung down flat over the wheel for the garage', build:(t)=>{ const f=[], an=lerp(a0,a1,t), hy=FT[0]+Math.cos(an)*LS, zr=FT[1]+Math.sin(an)*LS, dy=-0.10*t, G=HR.map(p=>[p[0],p[1]+dy]), z1=zr+0.056, P2=(s,l)=>l.map(p=>[s*p[0],p[1]+dy,z1+(p[2]||0.002)]);
      for(const s of S2){ const P=(y,z,x)=>[s*x,y,z], a=[P(FT[0]-0.24,SOLE+0.02,0.520),P(FT[0]+0.12,SOLE+0.02,0.520),P(hy+0.15,zr+0.01,0.67),P(hy-0.15,zr+0.01,0.67)], b=a.map(p=>[p[0]+s*0.065,p[1],p[2]]); fc(f,a,'iron',0,0,[-s,0,0]); fc(f,b,'iron',0.6,0,[s,0,0]); fc(f,[a[1],a[2],b[2],b[1]],'iron',1.0,0,[0,1,0.4]); fc(f,[a[0],a[3],b[3],b[0]],'iron',3.2,0,[0,-1,-0.4]); }
      f.push(...loft([[-0.14,0],[0,0.018],[0,0.042],[-0.06,0.056]].map(([o,u])=>ringOf(offs(G,o),zr+u)),[['iron',-1],['iron',1.4],['iron',0]])); f.push(...lid(offs(G,-0.13),zr,'iron',-1)); f.push(...lid(offs(G,-0.06),z1,'iron',-2.4));
      // two long dark panes with a spine between them
      for(const s of S2){ fc(f,P2(s,[[0.07,-0.76],[0.58,-0.845],[0.755,-0.38],[0.61,0.76],[0.07,0.93]]),'glas',-4.0,0.01,[0,0,1]); }
      // the white light on its stalk (it folds aft); two small lamps under the roof
      { const y=-0.94+dy, q=t*Math.PI/2, e=[0,y-0.02-Math.sin(q)*0.24,zr+0.028+Math.cos(q)*0.30]; f.push(...tube([0,y+0.06,zr+0.03],[0,y-0.02,zr+0.03],0.02,'steel',0.4),...tube([0,y-0.02,zr+0.03],e,0.018,'steel',0.6)); f.push(...lens(0,e[1],e[2]-(t>0.5?0.03:0),0.09,0.09,0.075,'glow',1)); }
      for(const s of S2){ f.push(...box(s*0.34-0.07,s*0.34+0.07,0.25+dy,0.39+dy,zr-0.012,zr,'steel',{ bot:1 })); fc(f,[[s*0.34-0.05,0.27+dy,zr-0.014],[s*0.34+0.05,0.27+dy,zr-0.014],[s*0.34+0.05,0.37+dy,zr-0.014],[s*0.34-0.05,0.37+dy,zr-0.014]],'glow',1,0.02,[0,0,-1]); }
      return f; } });
  part({ id:'screen', group:'roof', state:'roof', lv:'hull', ro:'part', pivot:[0,0.95,1.26], axis:[1,0,0], range:[0,-120], note:'the screen, folded forward with the roof', build:(t)=>{ const f=[], z0=1.250, A=[[0,0.965],[0.30,0.965],[0.475,0.82],[0.49,0.56]], up=[[0,0.70,1.54],[0.27,0.70,1.54],[0.42,0.53,1.47],[0.49,0.56,z0]], dn=[[0,1.24,1.21],[0.30,1.24,1.21],[0.50,1.04,1.23],[0.49,0.56,z0]], B=up.map((p,i)=>[0,1,2].map(k=>lerp(p[k],dn[i][k],t)));
      for(const s of S2){ const m=(p)=>[s*p[0],p[1],p[2]==null?z0:p[2]]; fc(f,[A[0],A[1],B[1],B[0]].map(m),'glas',-1.8,0.02,[0,1,0.4]); fc(f,[A[1],A[2],B[2],B[1]].map(m),'glas',-1.6,0.02,[s,1,0.4]); fc(f,[A[2],A[3],B[2]].map(m),'glas',-1.4,0.02,[s,0,0.4]); f.push(...tube(m(B[0]),m(B[1]),0.014,'steel',1,0.03),...tube(m(B[1]),m(B[2]),0.014,'steel',1,0.03),...tube(m(B[2]),m(B[3]),0.014,'steel',0.6,0.03),...tube(m(A[1]),m(B[1]),0.012,'steel',0.2,0.03)); } return f; } });
  // ==== fittings ====
  at('hull','floor');
  // the bow deck's grey tread, cut to the notch, and the locker's lid in the middle of it
  for(const s of S2){ const Z=(x,y)=>[s*x,y,DK(y)+0.004]; add(fc([],[Z(0.30,2.60),Z(0.90,2.60),Z(0.93,2.72),Z(0.87,2.97),Z(0.30,2.88)],'padg',0,0.01,[0,0,1])); add(fc([],[Z(0,2.60),Z(0.24,2.60),Z(0.24,2.84),Z(0,2.80)],'shell',-0.8,0.01,[0,0,1])); }
  { const x=-0.62, y=2.77, z=DK(y)+0.004, k=0.14; at('hull','fit'); add(cyl([x,y,z],[x,y,z+0.06],k,k*0.92,10,'cush',-0.5,{ bc:-0.2 })); add(fc([],ngon(8,k*0.46,(a,b)=>[x+a,y+b,z+0.064]),'teak',-2.2,0.02,[0,0,1])); }                     // a coiled line by the port bow cleat
  for(const s of S2){ const n=s<0?'port':'star', base=(x,y,z)=>add(cbox(x-0.05,x+0.05,y-0.15,y+0.15,z,z+0.012,0.03,'iron',{ bs:0, bt:-1.4, db:0.005 }));
    at('hull','trim'); for(const [id,x,y] of [['bow_',0.965,2.99],['spring_',1.19,0.45],['quarter_',1.19,-2.18]]){ base(s*x,y,DK(y)); cleat(id+n,s*x,y,DK(y)+0.012); }
    add(onSkin(s,-2.40,3.30,(y)=>SHEER(y)-0.075,(y)=>SHEER(y),0.006,'accent',0.5,0,{ step:0.6 }));
    // a grey tread on the side deck, where one steps over the side
    { const a=-0.80, b=-0.12, e=0.004; add(fc([],[[s*1.14,a,DK(a)+e-0.004],[s*1.25,a,DK(a)+e],[s*1.25,b,DK(b)+e],[s*1.14,b,DK(b)+e-0.004]],'padg',0,0.015,[0,0,1])); }
    // the outlet of the drive in each stern
    add(pY([],-1,-3.504,s<0?-1.06:0.74,s<0?-0.74:1.06,0.50,0.585,'iron',-2,0.02)); }
  // lamps: the side lights stand on the hulls, the white light on the roof
  { const nav=(id,k,p,d,m,b,o)=>{ at('hull','trim'); if(!o) add(lens(p[0],p[1],p[2]-0.035,0.09,0.15,0.075,m,b)); LAMPS.push(Object.assign({ id, kind:k, x:p[0], y:p[1], z:p[2], dir:d, lv:'hull', colour:LAMP_COL[k], reach:LAMP_R[k], part:null },o)); };
    nav('nav_port','port',[-1.09,2.32,DK(2.32)+0.035],[-1,0.4,0],'glowN',-9); nav('nav_star','star',[1.09,2.32,DK(2.32)+0.035],[1,0.4,0],'glowN',9); nav('nav_stern','stern',[0,-2.53,1.02],[0,-1,0],'glow',1); nav('nav_mast','mast',[0,-0.96,ZR+0.365],[0,1,0],'glow',1,{ lv:'top', part:'roof' }); for(const s of S2) nav('roof_'+(s<0?'port':'star'),'down',[s*0.34,0.32,ZR-0.02],[0,0,-1],'glow',1,{ lv:'top', part:'roof', reach:2.6 });
    for(const s of S2){ const n=s<0?'port':'star'; lamp('foot_'+n,'step',[s*0.618,1.72,SOLE+0.17],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.4], reach:1.0 }); lamp('step_'+n,'step',[s*0.82,Y0-0.004,s<0?STEPZ+0.16:SOLE+0.07],{ lv:'hull', n:[0,s<0?-1:1,0], dir:[0,s<0?-1:1,-0.4], reach:1.0 }); } lamp('foot_aft','step',[-0.20,-1.955,SOLE+0.17],{ lv:'hull', n:[0,1,0], dir:[0,1,-0.4], reach:1.0 }); }
  // where one walks
  const stepP=(s)=>[[0.85,-3.27],[1.00,-3.27],[1.00,-2.95],[0.87,-2.80],[0.87,s>0?-2.45:-2.73]].concat(s>0?[[0.72,-2.45],[0.72,-2.73]]:[],[[0.64,-2.73],[0.64,-2.77],[0.85,-2.77]]), flip=(P)=>P.map(p=>[-p[0],p[1]]).reverse();
  AREAS.push({ id:'way_in', cut:'cockpit', z:SOLE, poly:rect(0.72,-2.48,0.87,-1.68), note:'inside the gap at the starboard quarter' },
    { id:'well_aft', cut:'cabin', z:SOLE, headroom:1.9, poly:[[-0.32,-1.70],[0.87,-1.70],[0.87,-0.47],[-0.87,-0.47],[-0.87,-0.58],[-0.32,-0.58]], holes:[rect(-0.23,-1.65,0.58,-0.70)], note:'the floor of the after lounge, round the table and behind the chairs' },
    { id:'pass_star', cut:'cabin', z:SOLE, headroom:1.9, poly:rect(0.80,-0.50,0.87,1.26), note:'past the wheel to starboard' }, { id:'pass_port', cut:'cabin', z:SOLE, headroom:1.9, poly:rect(-0.87,-0.50,-0.80,1.26), note:'past the wheel to port' },
    { id:'well_fore', cut:'cabin', z:SOLE, poly:[[-0.87,1.23],[0.87,1.23],[0.87,1.27],[0.36,1.27],[0.36,1.71],[-0.36,1.71],[-0.36,1.27],[-0.87,1.27]], note:'before the wheel, in among the fore seats' },
    { id:'bow_step', cut:'cabin', kind:'stair', ramp:{ axis:'y', a0:1.62, a1:2.52, z0:SOLE, z1:q3(DK(2.6)) }, zMid:q3((SOLE+DK(2.6))/2), cutLo:'cabin', cutHi:'deck', poly:rect(-0.10,1.60,0.10,2.58), note:'up over the middle of the fore seat, where its back is left out' },
    { id:'bow_deck', cut:'deck', z:q3(DK(2.6)), poly:[[-0.16,2.54],[0.16,2.54],[0.36,2.67],[0.86,2.74],[0.80,2.86],[0.62,2.82],[0,2.69],[-0.24,2.74],[-0.26,2.61]], note:'the flat deck from bow to bow' },
    { id:'step_star', cut:'cockpit', z:STEPZ, poly:stepP(1), note:'the starboard bathing step: the way aboard' }, { id:'step_port', cut:'cockpit', z:STEPZ, poly:flip(stepP(-1)), note:'the port bathing step' }, { id:'bridge', cut:'cockpit', z:BRZ, poly:rect(-0.66,-2.77,0.66,-2.73), note:'the bridge over the tunnel, from step to step' });
  ACTS.push({ id:'board_star', action:'board', label:'Starboard bathing step', prompt:'Step across', at:[0.94,-3.5,STEPZ] },{ id:'board_port', action:'board', label:'Port bathing step', prompt:'Step across', at:[-0.94,-3.5,STEPZ] },{ id:'board_side_star', action:'board', label:'Over the starboard side', prompt:'Step ashore', at:[1.28,-0.45,q3(DK(-0.45))] },{ id:'board_side_port', action:'board', label:'Over the port side', prompt:'Step ashore', at:[-1.28,-0.45,q3(DK(-0.45))] },{ id:'board_bow', action:'board', label:'Bow deck', prompt:'Step ashore', at:[0,YC,q3(DK(YC))] });
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
