/* LANDING LAUNCH, 11.0 M: the 104 m yacht's own, carried behind her port side door. A long open launch with a blunt round nose, and the whole of the nose
   between its two shoulders is a door: let down it stops just above level, and a second teak leaf that lay folded inside it swings out over its edge and
   down on the sand, so that one walks ashore dry. A flat teak well with a folding bench down either side, the helm aft on an
   island one step up, a low swept screen, and over it two overlapping roof scales in her mother's colour. For the garage the roof sinks 0.72 m on its
   legs and the screen lies down.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keel's bottom. */
(function (root) {
  'use strict';
  const L=11.0, UL=9.58, BEAM=3.20, DWL=0.55, ZT=1.78, PX=32, W=520, H=480, cx=260, cy=268;
  const TAB=[[0,0.80,1.33,1.44,1.02,0.16],[0.10,0.90,1.42,1.52,1.20,0.09],[0.28,0.96,1.48,1.555,1.40,0.02],[0.50,0.96,1.48,1.555,1.52,0],[0.70,0.88,1.42,1.53,1.545,0],[0.84,0.70,1.25,1.41,1.47,0.05],[0.93,0.54,1.07,1.26,1.35,0.12],[0.975,0.45,0.95,1.12,1.21,0.18],[1,0.38,0.82,0.98,1.06,0.24]];
  const KNUCK=[[0,0.82],[0.5,0.90],[0.85,1.06],[1,1.18]];
  const stemY=(z)=>_stem(z), stemTab=[[0.12,0],[0.34,0.44],[0.58,0.76],[1.10,1.03],[1.76,1.26]];
  const HULL={ stem:(z)=>stemY(z), stemFrom:0.60, stern:(z)=>0.22*clamp01((z-0.25)/0.8), b:0.35, up:0.45, p1:1.0, rows:[], col:0.8, bow:13, bowP:1.7, boot:0.05, line:0.05, hdb:0.15 };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-5.5,0.88],[-4.6,1.07],[-3.2,1.17],[-0.5,1.24],[2.0,1.37],[3.8,1.53],[5.4,1.75]];
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], STONE=['#5d5b55','#79766e','#97938a','#b3aea3','#cbc6ba','#dfdacf','#f0ece2'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'];
  const WEARS={
    'white-azure':{ name:'White and Azure', hull:'#e9eee9', boot:'#1f3550', line:'#3f7fa8', shell:PEARL, accent:'#1f3550', crown:'#3f7fa8', teak:TEAKS, cush:'#e2ddd0', cush2:'#4f8db0', padg:'#46606e', note:'her mother’s own colours, with blue seats' },
    'white-ember':{ name:'White and Ember', hull:'#e9eee9', boot:'#3a2c2a', line:'#b5502e', shell:PEARL, accent:'#3a2c2a', crown:'#b5502e', teak:TEAKS, cush:'#e4dcc8', cush2:'#3f6480', padg:'#5a5450', note:'white with ember scales and blue seats' },
    'pearl-jade':{ name:'Pearl and Jade', hull:'#dfe6df', boot:'#23443c', line:'#2f7d6b', shell:PEARL, accent:'#23443c', crown:'#2f7d6b', teak:TEAKS, cush:'#e2ddd0', cush2:'#4f9080', padg:'#4a625c', note:'pearl with jade scales and seats' },
    'ink-gold':{ name:'Ink and Gold', hull:'#1e2733', boot:'#7c5a24', line:'#b8893b', shell:STONE, accent:'#b8893b', crown:'#b8893b', teak:TEAKS, cush:'#e2d9c4', cush2:'#7c3b42', padg:'#4a5058', note:'ink hull, pale inside, brass scales, wine seats' },
    'silver-plum':{ name:'Silver and Plum', hull:'#a7b0b5', boot:'#3a2434', line:'#6c3c5c', shell:PEARL, accent:'#3a2434', crown:'#6c3c5c', teak:TEAKS, cush:'#dcd5cc', cush2:'#7f9fa8', padg:'#4c5560', note:'silver with plum scales and grey-blue seats' },
  };
  // wool: a rug and a throw; oil: a yellow oilskin; pane: the inner face of the screen, one middle tone whichever way she heads
  const EXTRA_MATS={ wool:'#b5492f', oil:'#d9a13a', pane:['#35505c','#3d5b67','#456672'] }, ROCK_={ frames:8, rollA:2.6, pitchA:1.5, heaveA:1.3, period:3.0 };
  const META={ rig:'tenderLandingIsoRig', sym:'TenderLandingIso', hull:'tender_landing_11', label:'Landing launch, 11 m', kind:'open', sole:0.64, spawn:[0,2.6,0.64], helm:{ x:0.34, y:-3.00, z:1.41 }, rock:ROCK_,
    spec:{ loa:11.0, beam:3.20, draught:0.55, heightRaised:3.21, heightStowed:2.33, seats:16, belongsTo:'superyacht_104' },
    cuts:[['cockpit','the open well',[]],['cabin','beside the helm: the roof lifts off',['top']]],
    craft:{ stow:{ roof:1 }, height:{ up:3.21, stowed:2.33 }, floatsAt:0.55 } };
  //@@BOAT
  const _sheer=curve(sheerTab), _stem=curve(stemTab), S2=[-1,1], SOLE=META.sole, FZ=SOLE+0.26, CW=0.24, YP=-4.72, ZP=0.80, AFT=(y)=>y<YP?ZP:SOLE;
  { const n=F.length; buildHull({ sternTop:ZP, floor:AFT, cap:'teak', noCap:()=>true });
    for(let i=F.length-1;i>=n;i--) if(F[i].v.some(p=>Math.abs(p[0])<1e-9)) F.splice(i,1);                         // her nose is a door, not a stem
    for(let i=n;i<F.length;i++) if(F[i].mat==='line'){ F[i].mat='boot'; F[i].b=0; } }                             // one dark band 0.10 m high at the water: anything thinner breaks into dashes
  // her sides from inside: a lining and a broad teak capping, thinner towards the door so that the way ashore stays wide
  const cwU=(u)=>lerp(CW,0.10,sm(0.70,1,u)), inner=(y,z)=>Math.max(0,half(y,z)-cwU(uAt(y,z))), zs1=sheerU(1);
  for(const s of S2) for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], sa=sheerU(a), sb=sheerU(b), z=AFT(Math.max(yAtU(a,sa),yAtU(b,sb))+0.03)-0.02, I=(u,zz,d)=>{ const p=hp(s,u,zz); return [s*(Math.abs(p[0])-cwU(u)-(d||0)),p[1],zz]; }, up=(p,d)=>[p[0],p[1],p[2]+d];
    at('hull','lining'); const za=lerp(z,sa,0.62), zb=lerp(z,sb,0.62); if(sa-z>0.12){ add(fc([],[I(a,z),I(b,z),I(b,zb),I(a,za)],'shell',-0.55,0,[-s,0,0])); add(fc([],[I(a,za),I(b,zb),I(b,sb),I(a,sa)],'shell',-0.15,0,[-s,0,0])); }
    at('hull','trim'); const o=hp(s,a,sa,0.03), q=hp(s,b,sb,0.03); add(fc([],[up(o,0.05),up(q,0.05),up(I(b,sb,0.03),0.05),up(I(a,sa,0.03),0.05)],'teak',0.7,0.02,[0,0,1])); add(fc([],[up(o,0.05),up(q,0.05),up(q,-0.05),up(o,-0.05)],'teak',-0.1,0.02,[s,0,0])); add(fc([],[up(I(a,sa,0.03),0.05),up(I(b,sb,0.03),0.05),I(b,sb,0.03),I(a,sa,0.03)],'teak',-0.4,0.02,[-s,0,0])); }
  // ==== the round nose: a chin under the door, two cheeks beside it, and the door itself ====
  const BU=0.13, DW=0.905, ZH=SOLE, ZC=0.585, nose=(a,z,d)=>[a*xAt(1,z),yAtU(1,z)+BU*(1-a*a)-(d||0),z], YH=yAtU(1,ZH)+0.01;
  const bandOf=(z)=>z<Z_BOOT-0.001?['boot',0]:z<Z_LINE-0.001?['boot',0]:z>zs1-0.16?['crown',0.2]:['hull',HULL.b];
  at('hull','shell'); { const kz=station(1).kz, zs=[kz,lerp(kz,DWL,0.5),ZC], n=8; for(let k=0;k<2;k++) for(let i=0;i<n;i++){ const a=-1+2*i/n, b=-1+2*(i+1)/n; add(fc([],[nose(a,zs[k]),nose(b,zs[k]),nose(b,zs[k+1]),nose(a,zs[k+1])],'boot',k?0:-0.4,0,[0,1,0])); } }
  { const zs=[ZC,Z_BOOT,Z_LINE,0.95,1.30,zs1-0.15,zs1]; for(const s of S2) for(let k=0;k+1<zs.length;k++){ const [m,b]=bandOf(zs[k]); add(fc([],[nose(s*DW,zs[k]),nose(s,zs[k]),nose(s,zs[k+1]),nose(s*DW,zs[k+1])],m,b,0,[0,1,0])); }
    // the shoulder beside the door in one darker tone, so that the door reads as a door; a lamp in it that lights the sand ahead
    for(const s of S2){ for(let k=0;k<5;k++){ const z0=lerp(ZC,zs1-0.15,k/5), z1=lerp(ZC,zs1-0.15,(k+1)/5), w=0.094; add(fc([],[nose(s*DW,z0,-0.006),nose(s*(DW+w),z0,-0.006),nose(s*(DW+w),z1,-0.006),nose(s*DW,z1,-0.006)],'hull',-0.75,0.02,[0,1,0])); }
      const c=nose(s*0.965,1.36,-0.01), K=frame([0,0,0],vn([s*0.55,0.83,0.12])), q=(r,e)=>ngon(6,r,(a,b)=>va(va(c,vm(K.ax,e)),va(vm(K.r,a),vm(K.u,b)))); add(fc([],q(0.085,0.02),'steel',0,0.04,K.ax)); add(fc([],q(0.058,0.03),'glow',1,0.06,K.ax)); LAMPS.push({ id:'beach_'+(s<0?'port':'star'), kind:'flood', x:c[0], y:c[1], z:c[2], dir:[s*0.15,0.9,-0.4], lv:'hull', colour:'white', reach:6 }); }
    // the ends of her two sides, seen once the door is down
    at('hull','lining'); for(const s of S2){ const A=(z)=>nose(s*DW,z), B=(z)=>{ const p=hp(s,1,z); return [s*(Math.abs(p[0])-cwU(1)),p[1]-0.06,z]; }; for(const [z0,z1] of [[ZC,1.05],[1.05,zs1]]) add(fc([],[A(z0),B(z0),B(z1),A(z1)],'shell',-0.7,0,[-s,0.3,0])); } }
  at('hull','trim'); for(const s of S2){ const o=nose(s,zs1), i=nose(s*DW,zs1), x=s*(Math.abs(o[0])-cwU(1)-0.03), T=(p,dx,dy,z)=>[p[0]+dx,p[1]+dy,z]; add(fc([],[T(o,s*0.03,0,zs1+0.05),T(i,0,0.03,zs1+0.05),[x,o[1]-0.02,zs1+0.05]],'teak',0.7,0.02,[0,0,1])); add(fc([],[T(o,s*0.03,0,zs1+0.05),T(i,0,0.03,zs1+0.05),T(i,0,0.03,zs1-0.05),T(o,s*0.03,0,zs1-0.05)],'teak',-0.1,0.02,[0,1,0])); }
  // the door: a curved skin outside, a flat ramp inside, bars across it. It stops just above level, clear of the water; a second leaf that lies folded
  // inside it swings out over its top edge and rests on the sand. t 0 shut, 1 the whole way ashore laid out
  const DR=(()=>{ const yi=(z)=>lerp(YH,yAtU(1,zs1)-0.10,(z-ZH)/(zs1-ZH)), p0=Math.atan2(zs1-ZH,yi(zs1)-YH), len=Math.hypot(zs1-ZH,yi(zs1)-YH), down=2*DEG; return { yi, p0, len, down }; })();
  const LEAF=1.10, LW=0.80, LH=[DR.len+0.055,0.06], leafHinge=(a)=>[YH+LH[0]*Math.cos(a)-LH[1]*Math.sin(a),ZH+LH[0]*Math.sin(a)+LH[1]*Math.cos(a)], KNEE=leafHinge(DR.down), LEAF_DOWN=-Math.asin((KNEE[1]-0.595)/LEAF), RAMP_END=[KNEE[0]+LEAF*Math.cos(LEAF_DOWN),0.595];
  part({ id:'bowDoor', lv:'hull', ro:'part', pivot:[0,YH,ZH], axis:[1,0,0], range:[0,q3((DR.down-DR.p0)/DEG)], note:'the bow door: 0 shut; it swings down till it is level, then the second leaf inside it swings out over its edge; 1 the way ashore laid out, 2.3 m long, its end on the sand', build:(t)=>{ const f=[], t1=sm(0,0.62,t), t2=sm(0.45,1,t), zs=[ZC,Z_BOOT,Z_LINE,0.92,1.22,zs1-0.15,zs1], n=8, G=DW-0.012, P=(a,z)=>nose(a*G,z), xi=(z)=>G*xAt(1,z)-0.02, Qi=(s,z)=>[s*xi(z),DR.yi(z),z];
      for(let k=0;k+1<zs.length;k++){ const [m,b]=bandOf(zs[k]); for(let i=0;i<n;i++){ const a=-1+2*i/n, c=-1+2*(i+1)/n; fc(f,[P(a,zs[k]),P(c,zs[k]),P(c,zs[k+1]),P(a,zs[k+1])],m,b,0,[0,1,0]); } for(const s of S2) fc(f,[P(s,zs[k]),Qi(s,Math.max(ZH,zs[k])),Qi(s,Math.max(ZH,zs[k+1])),P(s,zs[k+1])],'shell',-0.6,0,[s,0,0]); }
      // the ramp: teak between two pale borders, dark bars to grip
      const q=(x0,x1,z0,z1,d)=>[[x0(z0),DR.yi(z0)-d,z0],[x1(z0),DR.yi(z0)-d,z0],[x1(z1),DR.yi(z1)-d,z1],[x0(z1),DR.yi(z1)-d,z1]], X=(k,o)=>(z)=>k*xi(z)+(o||0);
      fc(f,q(X(-1),X(1),ZH,zs1,0),'shell',-0.2,0,[0,-1,0.2]); fc(f,q(X(-1,0.09),X(1,-0.09),ZH,zs1,0.012),'teak',0.1,0.02,[0,-1,0.2]);
      for(let i=0;i<6;i++){ const z=lerp(ZH+0.10,zs1-0.13,i/5); fc(f,q(X(-1,0.16),X(1,-0.16),z,z+0.045,0.03),'padg',0.2,0.04,[0,-1,0.2]); }
      // its top edge goes on the line of the capping
      const T=(a,o,z)=>{ const p=P(a,zs1); return [p[0],p[1]+o,z]; }; for(let i=0;i<n;i++){ const a=-1+2*i/n, c=-1+2*(i+1)/n, I=(b)=>[b*xi(zs1),DR.yi(zs1)-0.04,zs1+0.05]; fc(f,[T(a,0.03,zs1+0.05),T(c,0.03,zs1+0.05),I(c),I(a)],'teak',0.7,0.02,[0,0,1]); fc(f,[T(a,0.03,zs1+0.05),T(c,0.03,zs1+0.05),T(c,0.03,zs1-0.05),T(a,0.03,zs1-0.05)],'teak',-0.1,0.02,[0,1,0]); } fc(f,[[-xi(zs1),DR.yi(zs1)-0.04,zs1+0.05],[xi(zs1),DR.yi(zs1)-0.04,zs1+0.05],[xi(zs1),DR.yi(zs1)-0.04,zs1-0.03],[-xi(zs1),DR.yi(zs1)-0.04,zs1-0.03]],'teak',-0.3,0.02,[0,-1,0]);
      { const c=P(0,1.30), h=(x,o)=>[x,c[1]+o,1.30]; f.push(...tube(h(-0.16,0.045),h(0.16,0.045),0.016,'steel',0.8,0.04)); for(const x of [-0.16,0.16]) f.push(...tube(h(x,-0.02),h(x,0.045),0.016,'steel',0.2,0.04)); }
      // two eyes on the ramp, where the stays hold it
      const eye=(s)=>{ const z=lerp(ZH,zs1,0.86); return [s*(xi(z)-0.055),DR.yi(z)-0.035,z]; }; for(const s of S2){ const [x,y,z]=eye(s); f.push(...box(x-0.04,x+0.04,y-0.03,y+0.03,z-0.05,z+0.05,'steel',{ bs:0.3, bt:0.3, bot:1, db:0.03 })); }
      const da=(DR.down-DR.p0)*t1, turn=turnX(YH,ZH,da), g=moved(f,turn);
      for(const s of S2) g.push(...tube([s*(xi(1.42)-0.03),yAtU(1,1.42)-0.10,1.42],turn(eye(s)),0.020,'steel',0.6));
      // the second leaf: teak both sides, dark bars on the side one treads
      { const H0=leafHinge(DR.p0+da), a=lerp(DR.p0+da+Math.PI,LEAF_DOWN,t2), C=Math.cos(a), S=Math.sin(a), p=(x,u,n)=>[x,H0[0]+u*C-n*S,H0[1]+u*S+n*C], q=(x0,x1,u0,u1,n)=>[p(x0,u0,n),p(x1,u0,n),p(x1,u1,n),p(x0,u1,n)], up=[0,-S,C], dn=[0,S,-C], th=-0.038;
        fc(g,q(-LW,LW,0,LEAF,0),'teak',0.1,0.01,up); fc(g,q(-LW,LW,0,LEAF,th),'teak',0.1,0.01,dn); for(const [n,w,d] of [[0.006,up,0.02],[th-0.006,dn,0.02]]) for(let i=0;i<5;i++){ const u=lerp(0.14,LEAF-0.16,i/4); fc(g,q(-LW+0.08,LW-0.08,u,u+0.05,n),'padg',0.2,d,w); }
        for(const s of S2) fc(g,[p(s*LW,0,0),p(s*LW,LEAF,0),p(s*LW,LEAF,th),p(s*LW,0,th)],'teak',-0.6,0.01,[s,0,0]); for(const [u,w] of [[0,[0,-C,-S]],[LEAF,[0,C,S]]]) fc(g,[p(-LW,u,0),p(LW,u,0),p(LW,u,th),p(-LW,u,th)],'teak',-0.6,0.01,w); }
      return g; } });
  // ==== inside ====
  const HS=planOf((y)=>inner(y,SOLE)+0.02,YP,yAtU(1,SOLE)-0.02,22); HS[HS.length-1][1]=YH; HS[HS.length-2][1]=YH;
  at('hull','floor'); add(plate(HS,SOLE,{ mat:'teak', b:-0.1, plank:0.26 })); add(plate(planOf((y)=>inner(y,ZP)+0.02,yAtU(0,ZP),YP,6),ZP,{ mat:'teak', b:0.2, plank:0 })); for(let i=-4;i<=4;i++) add(pZ([],1,ZP+0.005,i*0.26-0.014,i*0.26+0.014,yAtU(0,ZP),YP,'teak',-0.9,0.02));
  at('hull','trim'); for(const s of S2){ const z=sheerU(0), a=hp(s,0,z,0.03), x=s*(Math.abs(hp(s,0,z)[0])-CW-0.03); add(fc([],[[a[0],a[1],z-0.05],[x,a[1],z-0.05],[x,a[1],z+0.05],[a[0],a[1],z+0.05]],'teak',-0.2,0.03,[0,-1,0])); }
  at('hull','lining'); add(pY([],1,YP,-1.2,1.2,SOLE,ZP,'shell',-0.6)); for(const s of S2){ const a=hp(s,0,ZP), b=hp(s,0,sheerU(0)); add(fc([],[a,b,[s*(Math.abs(b[0])-CW),b[1],b[2]],[s*(Math.abs(a[0])-CW),a[1],a[2]]],'hull',0.2,0,[0,-1,0])); }
  // the benches: a pale locker each side with a lit foot, five cushions on it that fold up against her side, five more to lean on
  const BY=[-0.52,2.73], NB=5, BX=0.80, BO=1.27, BZ=SOLE+0.45;
  at('hull','fit'); for(const s of S2){ const x0=s>0?1.02:-BO, x1=s>0?BO:-1.02; add(cbox(x0,x1,BY[0]+0.02,BY[1]-0.02,SOLE,BZ-0.12,0.04,'shell',{ bs:-0.3, bt:0.2 })); add(pZ([],1,BZ-0.02,s>0?1.10:-BO,s>0?BO:-1.10,BY[0]+0.02,BY[1]-0.02,'cush2',-1.4)); for(let i=0;i<NB;i++){ const a=lerp(BY[0],BY[1],i/NB)+0.015, b=lerp(BY[0],BY[1],(i+1)/NB)-0.015; add(soft(s>0?BO-0.10:-BO-0.02,s>0?BO+0.02:-BO+0.10,a,b,BZ+0.02,BZ+0.40,'cush2',-0.1,0.04)); SEATS.push({ id:(s<0?'port_':'star_')+(i+1), x:s*1.0, y:(a+b)/2, z:BZ, face:s<0?90:270 }); } }
  // two towels left folded between two places; when the benches go up they are taken along
  const towels=()=>{ const y=lerp(BY[0],BY[1],2/NB), f=[]; f.push(...soft(-1.13,-0.90,y-0.17,y+0.17,BZ,BZ+0.07,'oil',0.2,0.03)); f.push(...soft(-1.12,-0.91,y-0.15,y+0.15,BZ+0.07,BZ+0.13,'cush',0.2,0.03)); return f; };
  part({ id:'benches', lv:'hull', ro:'part', pivot:[BO-0.12,0.67,BZ], axis:[0,1,0], range:[0,90], note:'the two benches: 0 down, 1 folded up against her sides, for crates and bicycles', build:(t)=>{ const f=[]; for(const s of S2) for(let i=0;i<NB;i++){ const a=lerp(BY[0],BY[1],i/NB)+0.015, b=lerp(BY[0],BY[1],(i+1)/NB)-0.015, x=s*(BO-0.12); const g=soft(Math.min(s*BX,x),Math.max(s*BX,x),a,b,BZ-0.12,BZ,'cush2',0.2,0.04); fc(g,[[s*BX,a,BZ-0.12],[x,a,BZ-0.12],[x,b,BZ-0.12],[s*BX,b,BZ-0.12]],'shell',-0.4,0,[0,0,-1]); f.push(...moved(g,turnY(x,BZ,-s*90*DEG*t))); } if(t<0.02) f.push(...towels()); return f; } });
  // in the well: two flush tracks to lash a load to, fenders in a rack to port, a ring to starboard, a grab hoop at each after corner
  for(const s of S2) add(pZ([],1,SOLE+0.008,s*0.46-0.025,s*0.46+0.025,-0.80,4.55,'padg',0.2,0.03));
  { for(const y of [3.20,3.45,3.70]){ const x=-(inner(y,1.0)-0.13); add(cyl([x,y,SOLE+0.06],[x,y,SOLE+0.12],0.06,0.105,8,'cush',-0.3,{ caps:0 })); add(cyl([x,y,SOLE+0.12],[x,y,SOLE+0.54],0.105,0.105,8,'cush',0)); add(cyl([x,y,SOLE+0.54],[x,y,SOLE+0.60],0.09,0.03,8,'accent',0.6)); } add(tube([-(inner(3.05,1.0)-0.26),3.05,SOLE+0.36],[-(inner(3.85,1.0)-0.26),3.85,SOLE+0.36],0.016,'steel',0.6)); add(tube([-(inner(3.05,1.0)-0.26),3.05,SOLE+0.36],[-(inner(3.05,1.0)-0.01),3.05,SOLE+0.36],0.016,'steel',0.4)); add(tube([-(inner(3.85,1.0)-0.26),3.85,SOLE+0.36],[-(inner(3.85,1.0)-0.01),3.85,SOLE+0.36],0.016,'steel',0.4)); }
  { const yc=3.45, zc=SOLE+0.47, N=12, P=(r,a,d)=>{ const y=yc+Math.cos(a)*r, z=zc+Math.sin(a)*r; return [inner(y,z)-0.03-d,y,z]; }; for(let i=0;i<N;i++){ const a=2*Math.PI*i/N, b=2*Math.PI*(i+1)/N, m=i%3===0?'cush':'crown'; add(fc([],[P(0.17,a,0.05),P(0.30,a,0.05),P(0.30,b,0.05),P(0.17,b,0.05)],m,0.5,0.03,[-1,0,0])); add(fc([],[P(0.30,a,0.05),P(0.30,b,0.05),P(0.30,b,-0.02),P(0.30,a,-0.02)],m,0,0.02,[0,Math.cos(a),Math.sin(a)])); } }
  for(const s of S2){ const x=s*1.07; add(tube([x,YP+0.06,SOLE],[x,YP+0.06,1.42],0.02,'steel',0.4)); add(tube([x,YP+0.42,SOLE],[x,YP+0.42,1.42],0.02,'steel',0.4)); add(tube([x,YP+0.06,1.42],[x,YP+0.42,1.42],0.024,'steel',1)); }
  // a pale desk with one dark strip of screens, and a wheel drawn plain and thick, so that the helm can be read at true size
  const helmDash=(x0,x1,y,z)=>{ const h=0.80, d=0.24, zl=z+h-0.16, yb=y+d*0.7, f=[]; pY(f,-1,y,x0,x1,z,zl,'shell',-0.5); fc(f,[[x0,y,zl],[x1,y,zl],[x1,yb,z+h],[x0,yb,z+h]],'shell',0,0,[0,-1,1]); pZ(f,1,z+h,x0,x1,yb,y+d,'shell',0.5); pY(f,1,y+d,x0,x1,z,z+h,'shell',-0.3); for(const [x,s] of [[x0,-1],[x1,1]]) fc(f,[[x,y,z],[x,y+d,z],[x,y+d,z+h],[x,yb,z+h],[x,y,zl]],'shell',-0.2,0,[s,0,0]); const L_=(x,t)=>[x,lerp(y,yb,t),lerp(zl,z+h,t)+0.006]; fc(f,[L_(x0+0.08,0.30),L_(x1-0.08,0.30),L_(x1-0.08,0.92),L_(x0+0.08,0.92)],'glas',-0.4,0.03,[0,-1,1]); add(f); };
  const thickWheel=(w)=>{ const G=WHEEL_GEO, r=G.rake*DEG, v=[0,Math.sin(-r),Math.cos(r)], n=[0,-Math.cos(r),Math.sin(r)], P=(a,b,d)=>[w.x+a,w.y+b*v[1]+d*n[1],w.z+b*v[2]+d*n[2]], N=14, o=[], ri=G.rad-0.060; META.wheel=w;
    for(let k=0;k<N;k++){ const a=2*Math.PI*k/N, b=2*Math.PI*(k+1)/N, Q=(t,rr,d)=>P(Math.cos(t)*rr,Math.sin(t)*rr,d); fc(o,[Q(a,ri,0.02),Q(a,G.rad,0.02),Q(b,G.rad,0.02),Q(b,ri,0.02)],'iron',0.6,0.03,n); fc(o,[Q(a,G.rad,0.02),Q(b,G.rad,0.02),Q(b,G.rad,-0.03),Q(a,G.rad,-0.03)],'iron',0.6,0.03,[Math.cos(a),0,Math.sin(a)]); }
    for(const s of G.spokes){ const C=Math.cos(s*DEG), S=Math.sin(s*DEG), k=0.024; fc(o,[P(-S*k,C*k,0.016),P(C*ri-S*k,S*ri+C*k,0.016),P(C*ri+S*k,S*ri-C*k,0.016),P(S*k,-C*k,0.016)],'iron',0.6,0.03,n); } fc(o,ngon(8,0.055,(a,b)=>P(a,b,0.024)),'iron',0.6,0.035,n); o.push(...tube(P(0,0,0),P(0,0,-0.30),0.03,'iron',0.6));
    _wheel=o; stamp(o,'hull','fit',false,1); for(const f of o) F.push(f); };
  // the helm on its island: a floor one step up, a rounded cowl ahead of it, two chairs, and a lounge that looks aft behind it
  const IX=0.68, WY=-2.58, HC=plan({ y0:-2.30, y1:-1.62, w:IX, ra:0.02, rf:0.46, A:[[0,0],[0.98,0],[1,1]], B:arc(6,2.3) });
  at('hull','floor'); add(box(-IX,IX,-3.62,-2.30,SOLE,FZ,'shell',{ bs:-0.4, mt:'teak', bt:0 }));
  at('hull','fit'); add(chair({ id:'helm', x:0.34, y:-3.00, z:FZ, w:0.50, d:0.46, c:'cush', bh:0.44 })); add(chair({ id:'mate', x:-0.34, y:-3.00, z:FZ, w:0.50, d:0.46, c:'cush', bh:0.44 })); helmDash(-0.55,0.55,WY+0.06,FZ); thickWheel({ x:0.34, y:WY, z:FZ+0.80 });
  at('hull','fit'); add(loft([[0,SOLE],[0,SOLE+0.10],[-0.015,1.14],[-0.06,1.38],[-0.15,1.48]].map(([d,z])=>ringOf(offs(HC,d),z)),[['iron',0],['shell',-0.2],['shell',0.1],['shell',0.4]])); add(lid(offs(HC,-0.15),1.48,'shell',0.6));
  // the cowl runs on aft as a pale cheek either side of the desk, so that her helm is one quiet shape from abeam
  for(const s of S2){ const P=[[-2.62,FZ],[-2.62,1.56],[-2.50,1.70],[-2.34,1.70],[-2.00,1.475],[-2.00,FZ]], x1=0.63, x0=0.575; add(fc([],P.map(([y,z])=>[s*x1,y,z]),'shell',0.1,0,[s,0,0])); add(fc([],P.map(([y,z])=>[s*x0,y,z]),'shell',-0.3,0,[-s,0,0])); for(let i=0;i<4;i++){ const a=P[i], b=P[i+1]; add(fc([],[[s*x0,a[0],a[1]],[s*x1,a[0],a[1]],[s*x1,b[0],b[1]],[s*x0,b[0],b[1]]],'shell',0.5,0,[0,a[1]-b[1],b[0]-a[0]])); } }
  add(bench({ id:'fore', x0:-0.52, x1:0.52, y0:-1.68, y1:-1.16, z:SOLE, back:'s', c:'cush2', seats:2, h:0.45, bh:0.38, bt:0.12 }));
  add(bench({ id:'aft', x0:-0.62, x1:0.62, y0:-4.52, y1:-3.64, z:SOLE, back:'n', c:'cush2', seats:2, h:0.46, bh:0.36, bt:0.14 }));
  for(const [x,y0,y1,h] of [[0.52,-1.68,-1.16,0.45],[0.62,-4.52,-3.64,0.46]]) add(cbox(-x+0.004,x-0.004,y0+0.004,y1-0.004,SOLE+h-0.13,SOLE+h-0.112,0.05,'cush2',{ bs:-1.2, bt:-1.4, db:0.01 }));   // a dark bed under the lounge cushions
  // ==== the screen and the two roof scales: t 1 sinks the scales and lays the screen down for the garage ====
  const DROP=0.72, ZR=2.86, RA=plan({ y0:-3.72, y1:-1.28, w0:1.00, w1:1.10, ra:0.55, rf:1.05, A:flatArc(0.3,5,2.2), B:arc(7,2.2) }), RB=plan({ y0:-4.52, y1:-2.60, w0:0.84, w1:0.98, ra:0.62, rf:0.7, A:flatArc(0.25,5,2.2), B:arc(5,2.2) });
  // a thin blade: the coat's colour runs out to the edge, and only the edge itself is pale; one seam down the middle
  const scale=(f,Hh,z,tone)=>{ f.push(...loft([[-0.14,0.010],[0,0],[0,0.075],[-0.45,0.115]].map(([o,u])=>ringOf(offs(Hh,o),z+u)),[['shell',-1.0],['shell',0.8],['crown',tone]])); f.push(...lid(offs(Hh,-0.45),z+0.115,'crown',tone)); f.push(...lid(offs(Hh,-0.14),z+0.010,'shell',-1.2));
    const y0=Hh[0][1], y1=Hh[Hh.length-1][1], w=hwOf(Hh); for(const s of S2) for(let i=0;i<8;i++){ const a=lerp(y0+0.13,y1-0.13,i/8), b=lerp(y0+0.13,y1-0.13,(i+1)/8), Z=(y)=>z+0.079+0.040*clamp01(Math.min(y-y0,y1-y)/0.45), X=0.34; fc(f,[[s*(X-0.022),a,Z(a)],[s*(X+0.022),a,Z(a)],[s*(X+0.022),b,Z(b)],[s*(X-0.022),b,Z(b)]],'crown',tone-1,0.03,[0,0,1]); } };
  part({ id:'roof', lv:'top', ro:'roof', pivot:[0,-2.9,ZR], axis:[0,0,1], range:[0,-DROP], note:'the roof scales and the screen: 0 up, 1 sunk on their legs and the screen laid down, for the garage', build:(t)=>{ const f=[], zr=ZR-DROP*t;
      scale(f,RB,zr-0.12,-1.6); scale(f,RA,zr,-0.6);
      const leg=(s,a,b)=>f.push(...beam([s*a[0],a[1],a[2]],[s*b[0],b[1],b[2]],0.05,a[3],'shell',-0.2,{ caps:0, h2:b[3] })); for(const s of S2){ leg(s,[0.66,-2.63,FZ-0.05,0.12],[0.76,lerp(-2.70,-2.66,t),zr+0.01,0.10]); leg(s,[0.66,-3.50,FZ-0.05,0.30],[0.76,lerp(-3.86,-3.7,t),zr-0.06,0.16]); }
      // the screen: low, bent round the cowl, swept back
      const PS=HC.filter(p=>p[1]>-2.29).map(p=>p), base=(p)=>[Math.max(0,p[0]-0.13*(p[0]/IX)),p[1]-0.13*sm(-2.3,-1.7,p[1]),1.46], top=(p)=>{ const b=base(p), h=lerp(0.44,0.10,t); return [b[0]*lerp(0.90,0.82,t),b[1]-lerp(0.42,0.60,t)*sm(-2.6,-1.75,p[1])-0.04,b[2]+h]; };
      const V=PS.filter((p,i)=>!i||Math.hypot(p[0]-PS[i-1][0],p[1]-PS[i-1][1])>0.02); for(const s of S2) for(let i=1;i<V.length;i++){ const a=V[i-1], b=V[i]; if(Math.hypot(a[0]-b[0],a[1]-b[1])<1e-6) continue; const m=(v)=>[s*v[0],v[1],v[2]], A=base(a), B=base(b), D=top(a), C=top(b); if(i===1) f.push(...tube(m(A),m(D),0.022,'steel',0.9,0.04)); fc(f,[m(A),m(B),m(C),m(D)],'glas',-1.5,0.02,[s*(b[1]-a[1]),a[0]-b[0],0.5]); { const k=(v)=>[v[0]*0.965,v[1]-0.02,v[2]-0.004].map((c,i)=>i?c:s*c); fc(f,[k(A),k(B),k(C),k(D)],'pane',0,0,[-s*(b[1]-a[1]),b[0]-a[0],-0.5]); } f.push(...tube(m(D),m(C),0.018,'steel',0.9,0.04)); }
      const Lb=(x,y,z,m,b)=>f.push(...cbox(x-0.05,x+0.05,y-0.05,y+0.05,z,z+0.09,0.015,m,{ bs:b, bt:b })); Lb(-1.02,-2.35,zr+0.06,'glowN',-9); Lb(1.02,-2.35,zr+0.06,'glowN',9); f.push(...tube([0,-3.95,zr-0.02],[0,-3.95,zr+0.10+(1-t)*0.16],0.022,'steel',0.4)); Lb(0,-3.95,zr+0.10+(1-t)*0.16-0.0,'glow',1);
      f.push(...box(-0.11,0.11,-3.01,-2.79,zr-0.04,zr+0.01,'steel',{ bot:1, bs:0 })); pZ(f,-1,zr-0.044,-0.07,0.07,-2.97,-2.83,'glow',1,0.02); return f; } });
  LAMPS.push({ id:'helm_down', kind:'down', x:0, y:-2.95, z:ZR-0.04, dir:[0,0,-1], lv:'hull', colour:'warm', reach:1.65, part:'roof' });   // on the hull's level: it lights the helm also while the roof is lifted off the picture
  for(const [id,k,p,d] of [['nav_port','port',[-1.02,-2.35,ZR+0.105],[-1,0,0]],['nav_star','star',[1.02,-2.35,ZR+0.105],[1,0,0]],['nav_mast','mast',[0,-3.95,ZR+0.305],[0,1,0]]]) LAMPS.push({ id, kind:k, x:p[0], y:p[1], z:p[2], dir:d, lv:'top', colour:LAMP_COL[k], reach:LAMP_R[k], part:'roof' });
  // ==== on her skin: a coloured band under the capping that widens towards the quarters, a rubbing strake, slots, seams ====
  at('hull','trim'); for(const s of S2){ add(onSkin(s,-5.28,yAtU(1,1.66),(y)=>SHEER(y)-0.10-0.05-0.13*(1-sm(-4.9,2.5,y)),(y)=>SHEER(y)-0.03,0.012,'crown',0.2,0.0,{ step:0.3 })); add(onSkin(s,-5.0,4.9,(y)=>_zk((y+5.5)/9.9)-0.045,(y)=>_zk((y+5.5)/9.9)+0.03,0.045,'iron',0.6,0.0,{ step:0.6 })); }
  // cleats, lamps, rails
  for(const s of S2){ const w=s<0?'port':'star', cap=(y)=>[s*(half(y,SHEER(y))-0.12),y,SHEER(y)+0.05]; cleat('bow_'+w,...cap(4.55)); cleat('spring_'+w,...cap(-1.35)); cleat('quarter_'+w,...cap(-4.60)); const r=[]; for(let i=0;i<=4;i++) r.push(cap(lerp(2.75,4.25,i/4))); add(rail(r,{ h:0.31, step:0.75, wires:0 })); }
  lamp('nav_stern','stern',[0,-5.18,0.95],{ lv:'hull', dir:[0,-1,0] });
  for(const s of S2){ const w=s<0?'port':'star'; for(const y of [0.14,2.07]) lamp('foot_'+w+'_'+(y<1?1:2),'step',[s*1.015,y,SOLE+0.18],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.4], reach:1.0 }); }
  lamp('foot_aft','step',[0,-4.525,SOLE+0.27],{ lv:'hull', n:[0,-1,0], dir:[0,-1,-0.4], reach:1.0 });
  // ==== people's things, clear of the way to the ramp: a hamper and a rolled rug to starboard, a throw over the lounge, a coil and a boathook aft ====
  at('hull','fit');
  { const x0=0.72, x1=1.10, y0=2.80, y1=3.13, z=SOLE; add(cbox(x0,x1,y0,y1,z,z+0.25,0.03,'teak',{ bs:-1.5, bt:-1 })); add(cbox(x0-0.015,x1+0.01,y0-0.015,y1+0.015,z+0.25,z+0.32,0.03,'teak',{ bs:-0.6, bt:0.2, db:0.01 })); for(const y of [y0+0.07,y1-0.07]) add(pX([],-1,x0-0.02,y-0.022,y+0.022,z+0.05,z+0.32,'cush',0.4,0.02)); }
  { const A=[0.985,3.24,SOLE+0.09], B=[0.915,4.04,SOLE+0.09], P=(t)=>[0,1,2].map(k=>lerp(A[k],B[k],t)); add(cyl(A,B,0.088,0.088,8,'wool',0,{ caps:2, bc:1.6 })); for(const t of [0.22,0.78]) add(cyl(P(t-0.03),P(t+0.03),0.096,0.096,8,'cush',0,{ caps:0, db:0.02 })); }
  { const zb=SOLE+0.46+0.36, x0=-0.56, x1=-0.16, m=(a,b)=>[a,b], Y=[-3.64,-3.78]; for(const [a,b,q,t] of [[x0,x0+0.07,'cush',0.6],[x0+0.07,x1-0.07,'wool',0.6],[x1-0.07,x1,'cush',0.6]]){ add(pY([],1,Y[0]+0.012,a,b,zb-0.26,zb+0.012,q,t-0.6,0.02)); add(pZ([],1,zb+0.012,a,b,Y[1]-0.012,Y[0]+0.012,q,t,0.02)); add(pY([],-1,Y[1]-0.012,a,b,SOLE+0.47,zb+0.012,q,t-0.3,0.02)); add(pZ([],1,SOLE+0.472,a,b,Y[1]-0.22,Y[1]-0.012,q,t,0.02)); } }
  { const c=[-0.95,-5.02], z=ZP+0.006, ring=(r0,r1,zz,b)=>{ for(let k=0;k<12;k++){ const a=2*Math.PI*k/12, e=2*Math.PI*(k+1)/12, q=(r,t)=>[c[0]+Math.cos(t)*r,c[1]+Math.sin(t)*r]; add(fc([],[[...q(r0,a),zz],[...q(r1,a),zz],[...q(r1,e),zz],[...q(r0,e),zz]],'cush',b,0.02,[0,0,1])); add(fc([],[[...q(r1,a),z],[...q(r1,e),z],[...q(r1,e),zz],[...q(r1,a),zz]],'cush',b-0.8,0.02,[Math.cos(a),Math.sin(a),0])); } }; ring(0.07,0.17,z+0.045,-0.4); ring(0.05,0.11,z+0.085,0.5); }
  { const P=(y)=>[inner(y,1.0)-0.045,y,1.0+0.03*(y+4.4)], n=4, a=-4.40, b=-2.45; for(let i=0;i<n;i++) add(tube(P(lerp(a,b,i/n)),P(lerp(a,b,(i+1)/n)),0.024,'teak',0,0.02)); add(tube(P(b),P(b+0.18),0.024,'steel',0.4,0.02)); { const p=P(b+0.10); add(tube(p,[p[0]-0.01,p[1]+0.05,p[2]-0.11],0.022,'steel',0.4,0.02)); } for(const y of [-4.1,-2.8]){ const p=P(y); add(box(p[0]-0.03,p[0]+0.04,y-0.03,y+0.03,p[2]-0.06,p[2]+0.05,'iron',{ bs:1, bt:1 })); } }
  // where one walks
  AREAS.push({ id:'well', cut:'cockpit', z:SOLE, poly:[[-1.0,-1.44],[-0.76,-1.44],[-0.76,-0.92],[0.76,-0.92],[0.76,-1.44],[1.0,-1.44],[1.0,-0.76],[0.56,-0.76],[0.56,2.54],[0.48,2.60],[0.48,3.36],[0.60,3.44],[0.56,4.15],[0.59,4.5],[0.50,q3(YH)],[-0.50,q3(YH)],[-0.60,4.5],[-0.86,3.7],[-0.92,2.97],[-0.56,2.97],[-0.56,-0.76],[-1.0,-0.76]], note:'the flat of the well, benches either side' });
  for(const s of S2){ const w=s<0?'port':'star', a=s<0?-1.04:0.92, b=s<0?-0.92:1.04; AREAS.push({ id:'side_'+w, cut:'cabin', z:SOLE, poly:rect(a,YP+0.23,b,-1.44), headroom:1.95, note:'beside the helm' }); }
  AREAS.push({ id:'platform', cut:'cockpit', z:ZP, poly:[[-0.52,-5.17],[0.92,-5.17],[0.92,q3(YP+0.23)],[-0.92,q3(YP+0.23)],[-0.92,-4.62],[-0.52,-4.76]], note:'the stern platform' });
  AREAS.push({ id:'bow_ramp', cut:'cockpit', ramp:{ axis:'y', a0:q3(YH), a1:q3(KNEE[0]), z0:SOLE, z1:q3(KNEE[1]) }, when:{ state:'bowDoor', min:0.98 }, poly:rect(-0.50,YH,0.50,KNEE[0]), note:'the bow door let down, just above level' });
  AREAS.push({ id:'bow_leaf', cut:'cockpit', ramp:{ axis:'y', a0:q3(KNEE[0]), a1:q3(RAMP_END[0]), z0:q3(KNEE[1]), z1:q3(RAMP_END[1]) }, when:{ state:'bowDoor', min:0.98 }, poly:rect(-0.50,KNEE[0],0.50,RAMP_END[0]+0.1), note:'the second leaf, from the edge of the door down to the sand' });
  ACTS.push({ id:'board_platform', action:'board', label:'Stern platform', prompt:'Step across', at:[0,-5.4,ZP] }, { id:'board_bow', action:'board', label:'Bow ramp', prompt:'Step ashore', at:[0,RAMP_END[0],RAMP_END[1]], more:{ when:{ state:'bowDoor', min:0.98 } } });
  ACTS.push({ id:'bow_door', action:'open_close', label:'Bow door', prompt:'Let down · shut', at:[0.62,YH-0.10,1.30], more:{ state:'bowDoor' } }, { id:'fold_benches', action:'open_close', label:'Benches', prompt:'Fold up · let down', at:[-0.80,1.1,BZ], more:{ state:'benches' } });
  META.anchors={ pilot:P3_([0.34,WY-0.06,FZ]) };                                           // her helm floor is a step above the well
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
