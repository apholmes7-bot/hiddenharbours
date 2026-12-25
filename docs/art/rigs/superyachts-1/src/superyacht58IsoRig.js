/* SUPERYACHT, 58 M: the sharp one. Every side of her is a plane and every end a slanted cut: a grey hull folded along one hard line, black
   bands of glass, two pale blades of deck that thin out aft and come to a point forward, a long low foredeck with a landing circle, one raked
   mast between two dark funnels. Her tender goes out through the stern down a slip; to starboard a piece of her side folds down for swimmers.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keel's bottom. */
(function (root) {
  'use strict';
  const L=58, UL=51.8, BEAM=10.2, DWL=3.00, ZT=8.4, PX=32, W=2000, H=1480, cx=1000, cy=880;
  const Z_PLAT=3.40, Z_MAIN=6.00, Z_UP=8.70, Z_SUN=11.40, Z_TOP=13.80;
  // Her plan is drawn in straight lines that all break on the same four frames (KINK, as u from stern to stem), so that every crease is one clean cut.
  // TAB: u, half breadth of the flat bottom, at the water, at the fold, at ZT, keel
  const ln_=(T,x)=>{ if(x<=T[0][0]) return T[0][1]; for(let i=0;i+1<T.length;i++) if(x<=T[i+1][0]) return T[i][1]+(T[i+1][1]-T[i][1])*(x-T[i][0])/(T[i+1][0]-T[i][0]); return T[T.length-1][1]; };
  const KINK=[5/72,12/72,42/72,60/72], STEM=(z)=>6.35*Math.min(1,Math.max(0,(z-0.4)/7.4)), FOLD=(u)=>ln_([[0,5.45],[KINK[2],5.45],[1,6.55]],u);
  const cutPlan=(...w)=>ln_.bind(null,[0,...KINK,1].map((u,i)=>[u,w[i]])), P_WATER=cutPlan(4.26,4.74,4.96,4.96,2.92,0.06), P_FOLD=cutPlan(4.40,4.90,5.10,5.10,3.72,0.10), P_TOP=cutPlan(4.00,4.44,4.60,4.60,3.86,0.15);
  const TAB=Array.from({ length:73 },(_,i)=>i/72).map(u=>[u,ln_([[0,2.6],[0.12,3.7],[0.55,3.7],[0.8,1.5],[1,0.04]],u),P_WATER(u),P_FOLD(u),P_TOP(u),ln_([[0,1.9],[0.2,0.5],[0.4,0],[0.85,0],[1,0.45]],u)]);
  const KNUCK=[0,0.2,0.4,0.5,KINK[2]-0.01,KINK[2]+0.01,0.7,0.85,1].map(u=>[u,FOLD(u)]);
  const HULL={ stem:STEM, stemFrom:0.58, b:0.45, up:0.30, p0:1, p1:1, rows:[], boot:0.30, line:0.10, bow:17, th:0.16 };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-29,3.52],[-28.45,3.56],[-24.75,6.42],[-15.2,6.42],[-13.4,7.10],[5.6,7.10],[7.2,6.70],[29,7.80]];
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], TEAKS=['#4f3a22','#6d5230','#8b6b42','#a88657','#c0a072','#d2b68c','#e3cda8'], IRONS=['#0e1114','#171b21','#232a32','#333c46','#4a555f'];
  const BONE=['#645f54','#837d6f','#a29b8b','#bdb6a5','#d5cfbf','#e8e3d5','#f5f2e8'];
  const WEARS={
    'storm-white':{ name:'Storm and White', hull:'#7d8a93', boot:'#2f8f92', line:PEARL, shell:PEARL, accent:'#2b3a46', crown:PEARL, teak:TEAKS, cush:'#dcd9cf', cush2:'#4f7f98', padg:'#54626c', note:'a storm-grey hull, white blades, a sea-green waterline, blue seats' },
    'graphite-amber':{ name:'Graphite and Amber', hull:'#343b42', boot:'#d08b32', line:BONE, shell:BONE, accent:'#d08b32', crown:BONE, teak:TEAKS, cush:'#dad3c4', cush2:'#c0843c', padg:'#4c5257', note:'a graphite hull, pale blades, amber waterline and seats' },
    'ice-navy':{ name:'Ice and Navy', hull:'#c9d6dc', boot:'#20385a', line:PEARL, shell:PEARL, accent:'#20385a', crown:PEARL, teak:TEAKS, cush:'#dfe0da', cush2:'#2f527c', padg:'#4a5c6e', note:'an ice-blue hull, white blades, navy waterline and seats' },
    'sand-ink':{ name:'Sand and Ink', hull:'#b9a88c', boot:'#2a3440', line:BONE, shell:BONE, accent:'#2a3440', crown:BONE, teak:TEAKS, cush:'#e2dccd', cush2:'#3d4c5c', padg:'#555a5c', note:'a sand hull, bone blades, ink waterline and seats' },
    'moss-bone':{ name:'Moss and Bone', hull:'#5c6b52', boot:'#8a5a34', line:BONE, shell:BONE, accent:'#8a5a34', crown:BONE, teak:TEAKS, cush:'#ded6c4', cush2:'#8a5a34', padg:'#525a50', note:'a moss hull, bone blades, leather-brown waterline and seats' },
  };
  const EXTRA_MATS={};
  const ROCK_={ frames:12, rollA:1.5, pitchA:0.5, heaveA:1.4, period:7.4 };
  //@@YARD
  for(const u of KINK){ const i=COLS.findIndex(c=>c>u); if(Math.abs(COLS[i]-u)<0.012) COLS.splice(i,1); COLS.push(u); COLS.sort((a,b)=>a-b); }
  const _sheer=broken(sheerTab), Y_T=-24.4, floorAt=(y)=>y<Y_T?Z_PLAT:Z_MAIN, S2=[-1,1];

  // ==== her own ways of drawing: slanted panes and folds laid on the skin ====
  // a flat-sided outline in (y, z), drawn on the skin of side s and bent with it
  const inSkin=(s,P,off,m,b,db)=>{ const ys=P.map(p=>p[0]), lo=Math.min(...ys), hi=Math.max(...ys), Y=ys.slice(); for(let y=lo+1.6;y<hi-0.5;y+=1.6) Y.push(y); const Q=Y.sort((p,q)=>p-q).filter((y,i,a)=>!i||y-a[i-1]>0.004), f=[], o=typeof off==='function'?off:()=>off;
    for(let i=0;i+1<Q.length;i++){ const a=Q[i], c=Q[i+1], [a0,a1]=spanY(P,a+1e-5), [c0,c1]=spanY(P,c-1e-5); fc(f,[skin(s,a,a0,o(a,a0)),skin(s,c,c0,o(c,c0)),skin(s,c,c1,o(c,c1)),skin(s,a,a1,o(a,a1))],m,b,db==null?0.18:db,[s,0,0]); } return f; };
  // the same outline, g wider all round
  const grown=(P,g)=>{ const n=P.length; let A=0; for(let i=0;i<n;i++){ const p=P[i], q=P[(i+1)%n]; A+=p[0]*q[1]-q[0]*p[1]; } const w=Math.sign(A), E=P.map((p,i)=>{ const q=P[(i+1)%n], l=Math.hypot(q[0]-p[0],q[1]-p[1]); return [p,[(q[0]-p[0])/l,(q[1]-p[1])/l],[(q[1]-p[1])/l*w,-(q[0]-p[0])/l*w]]; }); return E.map(([p,d,nn],i)=>{ const [,e,m]=E[(i+n-1)%n], k=1+m[0]*nn[0]+m[1]*nn[1]; return [p[0]+(m[0]+nn[0])*g/k,p[1]+(m[1]+nn[1])*g/k]; }); };
  // a band of black glass let into her side: ends cut on the slant, the corners cut again
  const slit=(y0,y1,z0,z1,sa,sf,k)=>{ const h=z1-z0; k=k==null?0.3:k; return [[y0+sa*k,z0],[y1,z0],[y1+sf*(1-k),z1-h*k],[y1+sf*(1-k)-h*k*0.6,z1],[y0+sa,z1],[y0,z0+h*k]]; };
  const band=(s,P,o)=>{ o=o||{}; add(inSkin(s,grown(P,0.09),0.012,'hull',HB-1.5,0.20)); add(inSkin(s,P,0.024,o.m||'win',o.b||0,0.24)); };

  // a plate that stands on her side: P in (y, z), th thick
  const wing=(s,P,th,m,b)=>{ const f=[], o=P.map(([y,z])=>skin(s,y,z,0.012)), q=P.map(([y,z])=>{ const p=skin(s,y,z); return [p[0]-s*th,p[1],z]; }), n=P.length; fc(f,o,m,b,0.12,[s,0,0]); fc(f,q,'shell',-0.4,0.02,[-s,0,0]); const c=[0,1,2].map(k=>o.reduce((u,p)=>u+p[k]/n,0)); for(let i=0;i<n;i++){ const j=(i+1)%n, w=[0,(o[i][1]+o[j][1])/2-c[1],(o[i][2]+o[j][2])/2-c[2]], e=[0,-(o[j][2]-o[i][2]),o[j][1]-o[i][1]], g=e[1]*w[1]+e[2]*w[2]<0?-1:1; fc(f,[o[i],o[j],q[j],q[i]],m,b+0.2,0.03,vm(e,g)); } return f; };
  // a solid between outlines of one count, listed upward, each counter-clockwise from above
  const horn=(R,m,b,tb)=>{ const f=loft(R,[[m,b]]); return fc(f,R[R.length-1],m,tb==null?b+0.6:tb,0,[0,0,1]); };

  // ==== the hull: what opens in her first, then the shell ====
  shellDoor({ id:'boardingDoor', s:1, y0:-6.6, y1:-1.4, z0:3.26, z1:5.42, hinge:'down', inner:'teak', group:'boardingSide', deg:88, note:'the boarding side: five metres of her starboard side fold down to a platform just over the water' });
  for(const s of S2) railGate({ id:'gate'+(s>0?'S':'P'), s, y0:-9.2, y1:-8.0, z:Z_MAIN });
  for(const g of PARTS.filter(p=>p.group==='gates')){ const b=g.build; g.build=(t)=>b(t).map(f=>f.mat==='teak'?Object.assign(f,{ mat:'hull', b:1.5 }):f); }                  // the gate's cap in the paint of the rest
  buildHull({ sternTop:Z_PLAT, floor:floorAt, cap:'hull', capB:1.5, inMat:'shell', butts:[-19.2,-12.6,2.4,9.4,16.4,21.6].map(y=>[y,Z_LINE+0.02,SHEER(y)-0.06]) });
  // the stern below the platform, with a notch amidships for the slip
  const SL={ w:1.9, y:-26.2, dip:24*DEG }; for(let i=F.length-1;i>=0;i--){ const v=F[i].v; if(v.every(p=>Math.abs(p[1]+L/2)<1e-6)&&v.some(p=>p[0]>1)&&v.some(p=>p[0]<-1)) F.splice(i,1); }
  at('hull','shell'); { const Z_=[1.9,DWL-0.5,Z_BOOT,Z_LINE,Z_PLAT], M_=[['boot',-0.3],['boot',0],['line',0.2],['hull',HB]]; for(let k=0;k<4;k++) for(const s of S2) add(fc([],[[s*SL.w,-L/2,Z_[k]],hp(s,0,Z_[k]),hp(s,0,Z_[k+1]),[s*SL.w,-L/2,Z_[k+1]]],M_[k][0],M_[k][1],0,[0,-1,0])); const f=[]; for(const s of S2) pX(f,-s,s*SL.w,-L/2,SL.y,1.9,Z_PLAT,'hull',-0.8); pY(f,-1,SL.y,-SL.w,SL.w,1.9,Z_PLAT,'hull',-0.8); add(f); }
  at('hull','trim'); for(const s of S2){ band(s,slit(3.6,16.2,3.95,4.85,1.0,1.0)); band(s,slit(-23.2,-9.6,3.95,4.85,1.0,1.0)); if(s<0) band(s,slit(-7.8,1.0,3.95,4.85,1.0,1.0)); }
  // a line of the accent paint runs along the fold and thins out to a point at either end
  { const zf=(y)=>{ let z=5.5; for(let i=0;i<8;i++) z=FOLD(uAt(y,z)); return z; }, A=-23.6, B=22.8, w=(y)=>0.17*Math.min(1,(y-A)/3,(B-y)/5), Y=[A]; while(Y[Y.length-1]<B-1.5) Y.push(Y[Y.length-1]+1.4); Y.push(B); at('hull','trim'); for(const s of S2){ const f=[]; for(let i=0;i+1<Y.length;i++){ const a=Y[i], b=Y[i+1]; fc(f,[skin(s,a,zf(a)+0.02,0.012),skin(s,b,zf(b)+0.02,0.012),skin(s,b,zf(b)+0.02+w(b),0.012),skin(s,a,zf(a)+0.02+w(a),0.012)],'accent',0.3,0.10,[s,0,0]); } add(f);
    // air for the engines: slanted slots; then leads for her lines, and the anchors in their pockets
    for(let i=0;i<5;i++){ const y=-20.4+i*0.62; add(inSkin(s,[[y,5.78],[y+0.26,5.78],[y+0.62,6.24],[y+0.36,6.24]],0.02,'iron',-0.2,0.12)); } for(const [y,d] of [[19.6,0.42],[4.6,0.42],[-17.2,0.20]]) fairlead(s,y,d); anchor(s,23.9,6.15); } }
  // the boarding door has its own pane, so the dark line runs on along her
  part({ id:'boardingGlass', group:'boardingSide', lv:'hull', ro:'part', pivot:[half(-4,3.26),-4,3.26], axis:[0,1,0], range:[0,88], note:'the pane in the boarding door', build:(t)=>{ const P=slit(-7.0+0.9,-1.9-0.9,3.95,4.85,1.0,1.0), f=inSkin(1,grown(P,0.09),0.012,'hull',HB-1.5,0.20).concat(inSkin(1,P,0.024,'win',0,0.24)); return t>0?moved(f,turnY(half(-4,3.26),3.26,-88*DEG*t)):f; } });
  // where the low side ends her hull kicks up, and a slanted plate of it runs on to the edge of the deck above
  at('bridge','wall'); for(const s of S2){ add(wing(s,[[-13.35,7.08],[-10.3,7.08],[-8.9,8.40],[-12.0,8.40]],0.16,'hull',HB+0.30)); }

  // ==== decks: their outlines, and the blades ====
  const hm=(y)=>half(y,Z_MAIN)-0.26, H_MAIN=planOf(hm,Y_T,26.6,34), PL={ x0:-1.5, x1:1.5, y0:-23.3, y1:-18.9 };
  const H_PLAT=planOf((y)=>half(y,Z_PLAT)-(y<-28.3?0.02:0.26),-28.98,Y_T,10);
  const H_UP=[[0,-18.05],[3.3,-18.05],[4.42,-16.2],[4.44,-15.4],[4.5,-13.4],[4.5,-8.6],[4.5,-7.4],[4.5,0.6],[4.5,1.7],[4.36,3.0],[2.05,6.3],[0,8.2]], H_SUN=[[0,-16.0],[2.8,-16.0],[3.80,-14.0],[3.84,-12.8],[3.9,-10.8],[3.9,-7.8],[3.9,-6.8],[3.9,-3.4],[3.88,0.4],[2.1,3.3],[0,5.1]];
  // the houses' outlines at the floor
  const HM=[[0,-13.6],[2.9,-13.6],[3.62,-12.6],[3.62,-6],[3.62,1.2],[3.62,2.8],[1.9,5.3],[0,7.0]], HU=[[0,-11.0],[2.6,-11.0],[3.3,-10.0],[3.3,-5],[3.3,0.1],[3.3,1.4],[1.7,3.6],[0,4.9]], HS=[[0,-6.4],[2.45,-6.4],[2.45,-3.4],[2.45,-1.6],[1.3,-0.4],[0,0.4]];
  const DP=deck('platform',{ lv:'hull', key:'platform', z:Z_PLAT, H:H_PLAT, inset:0.05, insetFwd:0, note:'the swim platform, forty centimetres over the water' }), D1=deck('main',{ lv:'main_deck', key:'deck', z:Z_MAIN, H:H_MAIN, inset:0.02, note:'the pool deck, the side decks and the foredeck' });
  const D2=deck('upper',{ lv:'bridge', key:'upper', z:Z_UP, H:H_UP, inset:0.32, note:'the upper terrace and the walk round the wheelhouse' }), D3=deck('sun',{ lv:'sun', key:'sun', z:Z_SUN, H:H_SUN, inset:0.32, note:'the sun deck' });
  // stairs out of doors: port up to the upper terrace, starboard up to the sun deck
  const stA=stair({ id:'out_main_upper', v0:-3.62, v1:-2.72, a:-17.6, b:-14.1, za:Z_MAIN, zb:Z_UP, lv:'main_deck', cutLo:'deck', cutHi:'upper', note:'the port stair to the upper terrace' }), stB=stair({ id:'out_upper_sun', v0:2.2, v1:3.1, a:-15.3, b:-11.9, za:Z_UP, zb:Z_SUN, lv:'bridge', cutLo:'upper', cutHi:'sun', note:'the starboard stair to the sun deck' });
  // and indoors one stair, two flights side by side, up through every floor to port of the middle
  const PF={ v0:-2.25, v1:-1.35, a:-1.9, b:-5.2, open:'s' }, SF={ v0:-1.25, v1:-0.35, a:-5.2, b:-1.9, open:'n' }, inner=(id,dk,up,za,zb,cutLo,cutHi,o)=>flight(id,Object.assign({ ax:'y', za, zb, draw:[dk,up], cutLo, cutHi, up, plan:1, note:'the inside stair' },o));
  const IN=[inner('in_below_main','below','house',Z_PLAT,Z_MAIN,'below','deck',PF),inner('in_main_upper','house','bridge',Z_MAIN,Z_UP,'deck','upper',SF),inner('in_upper_sun','bridge','sun',Z_UP,Z_SUN,'upper','sun',PF)]; D1.holes.push(stairWell(IN[0])); D2.holes.push(stairWell(IN[1])); D3.holes.push(stairWell(IN[2]));
  D2.holes.push(stairWell(stA)); D3.holes.push(stairWell(stB)); D1.holes.push([PL.x0,PL.x1,PL.y0,PL.y1]);
  const PLATE_P={ holes:[[-SL.w,SL.w,-30,SL.y]] };
  at('hull','floor'); add(plate(H_PLAT,Z_PLAT,PLATE_P)); at('main_deck','floor'); const roofed=(H_)=>{ const w=hwOf(H_); return (x,y)=>y>H_[0][1]&&y<H_[H_.length-1][1]&&Math.abs(x)<w(y); }; add(plate(H_MAIN,Z_MAIN,{ holes:D1.holes, mat:(y)=>y>21.0?['shell',0.2]:['teak',0], ys:[21.0], under:roofed(HM) })); { const f=[], w=half(25.8,Z_MAIN)-0.04; fc(f,[[-w,25.8,Z_MAIN-0.01],[w,25.8,Z_MAIN-0.01],[0.03,27.45,Z_MAIN-0.01],[-0.03,27.45,Z_MAIN-0.01]],'shell',0.2,0,[0,0,1]); add(f); }
  // the blades: a long floor, its edge a knife; the bulwark on it rises and falls in straight lines
  const bladeUp=broken([[-19,0.02],[-15.4,0.02],[-13.4,0.96],[-8.6,0.96],[-7.4,0.40],[0.6,0.40],[1.7,0.96],[8.2,0.80]]), bladeSun=broken([[-17,0.02],[-12.8,0.02],[-10.8,0.90],[-7.8,0.90],[-6.8,0.62],[5.2,0.62]]);
  const PROF=[[-0.45,-0.36,0],[0.06,-0.36,0],[0.32,-0.02,0],[0.02,0.06,1],[-0.18,0.05,1],[-0.26,0,0]], SHM=[['shell',-0.8],['shell',-0.7],['shell',0.1],['shell',0.8],['shell',-0.5]];
  at('bridge','floor'); add(plate(H_UP,Z_UP,{ holes:D2.holes, under:roofed(HU) })); at('bridge','roof'); add(moulding(H_UP,Z_UP,PROF,SHM,bladeUp));
  at('sun','floor'); add(plate(H_SUN,Z_SUN,{ holes:D3.holes, under:roofed(HS) })); at('sun','roof'); add(moulding(H_SUN,Z_SUN,PROF,SHM,bladeSun));
  for(const [H_,z,h,y,lv] of [[H_UP,Z_UP,bladeUp,-13.8,'bridge'],[H_SUN,Z_SUN,bladeSun,-11.2,'sun']]){ at(lv,'trim'); add(rail(aftLine(offs(H_,-0.10),y,(q)=>z+h(q)+0.04),{ topZ:z+1.06, step:1.5, wires:2 })); }
  { const top=(H_,y0,y1,s,z,h)=>H_.filter(p=>p[1]>=y0-0.01&&p[1]<=y1+0.01&&p[0]>0).map(p=>[s*(p[0]-0.10),p[1],z+h(p[1])+0.04]); for(const s of S2){ at('bridge','trim'); add(rail(top(H_UP,-7.4,0.6,s,Z_UP,bladeUp),{ topZ:Z_UP+0.98, step:1.6, wires:1 })); } at('sun','trim'); const a=top(H_SUN,-6.8,5.0,1,Z_SUN,bladeSun), b=top(H_SUN,-6.8,5.0,-1,Z_SUN,bladeSun).reverse(); add(rail(a.concat([[0,4.98,Z_SUN+0.66]],b),{ topZ:Z_SUN+0.98, step:1.6, wires:0 })); }
  at('bridge','fit'); add(wellRail(stairWell(stA),Z_UP,'n')); at('sun','fit'); add(wellRail(stairWell(stB),Z_SUN,'n'));
  // steel on the low parts of her own edge
  const edge=(s,ys,h)=>ys.map(y=>{ const z=SHEER(y); return [s*(half(y,z)-0.14),y,z+0.05]; }); at('main_deck','trim'); for(const s of S2){ add(rail(edge(s,[-24.5,-20,-15.3]),{ topZ:7.12, step:1.55, wires:1 })); add(rail(edge(s,[7.0,12,17.6,19.2,22,26.8]),{ h:0.34, step:1.6, wires:0 })); }

  // brackets that hold the bulwark up at the bow, and the staff at the stem
  at('hull','lining'); for(const s of S2) for(let y=10.6;y<25.4;y+=1.48){ const z1=SHEER(y)-0.14, X=(z,d)=>s*(half(y,z)-0.26-d), f=[]; for(const d of [-1,1]) fc(f,[[X(Z_MAIN,0),y+d*0.035,Z_MAIN],[X(Z_MAIN,0.24),y+d*0.035,Z_MAIN],[X(z1,0.05),y+d*0.035,z1],[X(z1,0),y+d*0.035,z1]],'shell',d<0?0.2:-0.6,0.01,[0,d,0]); fc(f,[[X(Z_MAIN,0.24),y-0.035,Z_MAIN],[X(Z_MAIN,0.24),y+0.035,Z_MAIN],[X(z1,0.05),y+0.035,z1],[X(z1,0.05),y-0.035,z1]],'shell',0.4,0.02,[-s,0,0.2]); add(f); }
  at('main_deck','fit'); add(tube([0,27.7,SHEER(27.7)],[0,28.5,SHEER(28)+2.1],0.035,'steel',0.7));

  // ==== the houses: black glass between two pale planes, the fronts raked like an arrow head ====
  const shift=(H_,ya,yc,back)=>H_.map(([x,y])=>[x,y-back*clamp01((y-ya)/(yc-ya))]);
  storey({ id:'main', dk:'main', lv:'house', H:HM, T:shift(HM,1.2,2.8,1.3), z0:Z_MAIN, z1:Z_UP-0.34, sill:0.42, head:2.02, mull:2.6, post:'iron' });
  storey({ id:'upper', dk:'upper', lv:'bridge', H:HU, T:shift(HU,0.1,1.4,1.2), z0:Z_UP, z1:Z_SUN-0.34, sill:0.42, head:2.02, mull:2.6, post:'iron' });
  storey({ id:'sun', dk:'sun', lv:'sun', H:HS, T:shift(HS,-3.4,-1.6,0.8), z0:Z_SUN, z1:Z_TOP-0.2, sill:0.42, head:1.9, mull:2.6, post:'iron' });
  // slanted pale cuts across the ends of the glass
  const cut=(lv,x,y0,y1,z0,z1,sl)=>{ at(lv,'wall'); for(const s of S2) add(fc([],[[s*(x+0.03),y0,z0],[s*(x+0.03),y1,z0],[s*(x+0.03),y1+sl,z1],[s*(x+0.03),y0+sl,z1]],'shell',0,0.05,[s,0,0])); };
  cut('house',3.62,-12.62,-12.1,Z_MAIN+0.42,Z_MAIN+2.02,1.5); cut('house',3.62,-0.2,0.6,Z_MAIN+0.42,Z_MAIN+2.02,-1.5); cut('bridge',3.3,-10.02,-9.6,Z_UP+0.42,Z_UP+2.02,1.5);

  // ==== the crown: a hardtop cut like a gem, one raked mast, two dark funnels that lean out ====
  const H_HT=[[0,-12.2],[2.1,-12.2],[3.1,-10.0],[3.2,-6],[3.15,-2.5],[1.65,0.1],[0,1.2]]; at('top','roof'); add(loft([[-0.9,-0.26],[0.02,-0.26],[0.26,-0.02],[-0.35,0.16]].map(([d,u])=>ringOf(offs(H_HT,d),Z_TOP+u)),[['shell',-0.8],['shell',-0.7],['shell',0.5]])); add(lid(offs(H_HT,-0.35),Z_TOP+0.16,'shell',0.9));
  // dark panes let into it either side of the mast, and two cut domes
  for(const s of S2){ const pane=(P,m,b,z,d)=>fc([],P.map(([x,y])=>[s*x,y,Z_TOP+0.16+z]),m,b,d,[0,0,1]), P=[[1.22,-6.0],[2.52,-5.6],[2.52,-3.0],[1.25,-0.75],[0.30,-0.1],[0.30,-3.4]]; at('top','trim'); add(pane(grown(P,0.07),'shell',-1.6,0.01,0.06)); add(pane(P,'glas',-3.6,0.02,0.09)); const R6=(r,z)=>Array.from({ length:6 },(_,k)=>{ const a=Math.PI/3*k; return [s*2.42+Math.cos(a)*r,-6.75+Math.sin(a)*r,Z_TOP+z]; }); at('top','rig'); add(horn([R6(0.26,0.14),R6(0.44,0.42),R6(0.40,0.80),R6(0.16,1.02)],'crown',0)); add(tube([s*1.15,-8.2,Z_TOP+1.0],[s*1.5,-9.4,Z_TOP+5.2],0.022,'steel',0.6)); }
  const rectR=(w,y0,y1,z,x)=>{ x=x||0; return [[x-w,y0,z],[x+w,y0,z],[x+w,y1,z],[x-w,y1,z]]; };
  { const q=(w,y0,y1,z,k)=>[[0,y0,z],[w,y0+k,z],[w*0.8,y1-k,z],[0,y1,z],[-w*0.8,y1-k,z],[-w,y0+k,z]]; at('top','rig'); const Z=Z_TOP+0.16;
    add(horn([q(0.95,-9.6,-4.4,Z,0.5),q(0.62,-10.5,-6.9,Z+1.3,0.4),q(0.42,-11.7,-9.1,Z+3.3,0.3)],'crown',0));
    // two straight yards, the lower one the longer, with a stub at each end
    for(const [z,y,x,h] of [[Z+3.30,-10.9,1.75,0.34],[Z+4.55,-11.9,0.95,0.22]]){ add(horn([rectR(x-0.10,y-h,y+h,z),rectR(x,y-h,y+h-0.10,z+0.16)],'crown',-0.2,0.8)); for(const s of S2) add(horn([rectR(0.09,y-0.09,y+0.09,z+0.16,s*(x-0.22)),rectR(0.07,y-0.13,y+0.01,z+0.52,s*(x-0.22))],'crown',0)); }
    add(horn([q(0.30,-11.9,-10.2,Z+3.46,0.25),q(0.14,-13.1,-12.4,Z+6.2,0.15)],'crown',0));
    for(const s of S2){ const g=(x0,x1,y0,y1,z)=>{ const a=Math.min(s*x0,s*x1), b=Math.max(s*x0,s*x1); return [[a,y0,z],[b,y0,z],[b,y1,z],[a,y1,z]]; }; add(horn([g(1.35,2.05,-9.7,-7.2,Z),g(1.95,2.60,-11.3,-9.3,Z+2.7)],'iron',0.9,-0.6)); } }

  part({ id:'radar', lv:'top', ro:'rig', pivot:[0,-7.0,Z_TOP+2.1], axis:[0,0,1], range:[0,360], note:'the radar scanner; it turns', build:(t)=>{ const Z=Z_TOP, f=cyl([0,-7.0,Z+0.5],[0,-7.0,Z+2.0],0.14,0.10,8,'crown',0); return f.concat(moved(cbox(-1.1,1.1,-7.1,-6.9,Z+2.0,Z+2.18,0.05,'crown',{ bot:1, bt:0.6 }),turnZ([0,-7.0],2*Math.PI*t))); } });

  // ==== the stern: a folded door between two stairs, the garage behind it, a slip that dips into the water ====
  const TD={ w:1.8, z1:5.52, g:2.15, y0:-24.1, y1:-16.2 };
  at('hull','wall'); { const f=[], w=hm(Y_T)+0.05; for(const s of S2) pY(f,-1,Y_T,Math.min(s*TD.w,s*w),Math.max(s*TD.w,s*w),Z_PLAT,Z_MAIN,'hull',0.1); pY(f,-1,Y_T,-TD.w,TD.w,TD.z1,Z_MAIN,'hull',0.1); add(f); }
  at('hull','trim'); { const f=[], {w,z1,g,y0,y1}=TD, z0=Z_PLAT+0.005; pZ(f,1,z0,-g,g,Y_T,y1,'padg',0.2); pZ(f,-1,5.60,-g,g,Y_T,y1,'shell',-1); pY(f,-1,y1,-g,g,z0,5.60,'shell',-0.4); for(const s of S2){ pX(f,-s,s*g,Y_T,y1,z0,5.60,'shell',-0.5); pY(f,1,Y_T+0.12,Math.min(s*w,s*g),Math.max(s*w,s*g),z0,5.60,'shell',-0.6); pX(f,-s,s*w,Y_T,Y_T+0.12,z0,z1,'steel',0); f.push(...box(s*0.90-0.05,s*0.90+0.05,Y_T+0.1,y1+0.5,z0,z0+0.05,'steel',{ bt:0.4 })); pX(f,-s,s*(g-0.01),-23.4,-17.0,4.9,4.96,'glow',0.6,0.02); }
    // the empty cradle: two cross beams with pads for the two keels, on wheels that run on the rails
    for(const y of [-22.5,-18.7]){ f.push(...box(-1.25,1.25,y-0.08,y+0.08,z0+0.10,z0+0.18,'steel',{ bt:0.6, bs:-0.3 })); for(const s of S2) f.push(...box(s*0.90-0.14,s*0.90+0.14,y-0.28,y+0.28,z0+0.05,z0+0.22,'iron',{ bs:0.6, bt:1.2 })); } add(f); }
  part({ id:'tenderDoor', lv:'hull', ro:'part', pivot:[0,Y_T,TD.z1], axis:[1,0,0], range:[0,96], note:'the stern door: hinged along its top, it lifts like a wing over the platform; the slip dips and the rails run out with it', build:(t)=>{ const f=[], w=TD.w-0.02, A=[Y_T-0.02,Z_PLAT+0.04], B=[Y_T-0.30,4.30], C=[Y_T-0.02,TD.z1-0.02], D=[Y_T+0.10,TD.z1-0.02], E=[Y_T+0.10,Z_PLAT+0.04], q=(p,r,m,b,n,x0,x1,db)=>fc(f,[[x0==null?-w:x0,...p],[x1==null?w:x1,...p],[x1==null?w:x1,...r],[x0==null?-w:x0,...r]],m,b,db||0,n);
    q(A,B,'hull',HB-0.1,[0,-1,-0.2]); q(B,C,'hull',HB+0.4,[0,-1,0.2]); q(C,D,'hull',0.2,[0,0,1]); q(E,A,'hull',-0.6,[0,0,-1]); q(E,D,'shell',-0.2,[0,1,0]); for(const s of S2) fc(f,[A,B,C,D,E].map(p=>[s*w,...p]),'hull',-0.3,0,[s,0,0]);
    const P=(x,k,e)=>[x,lerp(B[0],C[0],k)-e,lerp(B[1],C[1],k)]; fc(f,[P(-1.45,0.22,0.02),P(1.05,0.22,0.02),P(1.45,0.50,0.02),P(1.45,0.80,0.02),P(-1.05,0.80,0.02),P(-1.45,0.52,0.02)],'win',0,0.05,[0,-1,0.2]); for(const x of [-1.2,-0.4,0.4,1.2]) q([E[0]+0.02,E[1]+0.1],[D[0]+0.02,D[1]-0.1],'shell',-1.1,[0,1,0],x-0.05,x+0.05,0.02);
    const T=turnX(Y_T,TD.z1,-96*DEG*t), g=moved(f,T); if(t>0.02) for(const s of S2) g.push(...tube([s*1.72,Y_T+0.06,TD.z1-0.62],T([s*1.72,Y_T+0.06,lerp(TD.z1,Z_PLAT,0.55)]),0.045,'steel',0.4)); return g; } });
  const dipOf=(t)=>SL.dip*clamp01((t-0.2)/0.5);
  part({ id:'slip', state:'tenderDoor', lv:'hull', ro:'part', pivot:[0,SL.y,Z_PLAT], axis:[1,0,0], range:[0,24], note:'the after middle of the platform: hinged along its fore edge, its after edge dips 0.73 m under the water, and the tender floats off it', build:(t)=>{ const w=SL.w+0.004, y0=-L/2+0.02, f=plate([[0,y0],[w,y0],[w,SL.y],[0,SL.y]],Z_PLAT), z=Z_PLAT-0.16; pZ(f,1,Z_PLAT+0.006,-w,w,SL.y-0.05,SL.y,'teak',-1.8,0.02); for(const s of S2) pZ(f,1,Z_PLAT+0.006,Math.min(s*w,s*(w-0.05)),Math.max(s*w,s*(w-0.05)),y0,SL.y,'teak',-1.8,0.02); pY(f,-1,y0,-w,w,z,Z_PLAT,'hull',0); for(const s of S2){ pX(f,s,s*w,y0,SL.y,z,Z_PLAT,'hull',-0.4); pZ(f,1,Z_PLAT+0.008,s*0.90-0.11,s*0.90+0.11,y0+0.05,SL.y-0.1,'steel',-0.2,0.02); } return moved(f,turnX(SL.y,Z_PLAT,dipOf(t))); } });
  part({ id:'garageRails', state:'tenderDoor', lv:'hull', ro:'part', pivot:[0,-24.2,Z_PLAT+0.06], axis:[0,-1,0], range:[0,4.7], note:'two rails that run aft out of the garage, over the platform and down the slip; the number is metres', build:(t)=>{ const f=[], out=4.7*clamp01((t-0.5)/0.5), a=-24.2-out, b=-19.6-out, d=dipOf(t), Z=(y)=>Z_PLAT+0.06+(y<SL.y?(y-SL.y)*Math.tan(d):0), Y=[a,b]; if(a<SL.y&&b>SL.y) Y.splice(1,0,SL.y); for(const s of S2) for(let i=0;i+1<Y.length;i++) f.push(...beam([s*0.90,Y[i],Z(Y[i])+0.04],[s*0.90,Y[i+1],Z(Y[i+1])+0.04],0.09,0.08,'steel',0.7)); return f; } });
  for(const s of S2){ stair({ id:'stern_'+(s<0?'port':'star'), v0:s*3.0, v1:s*4.10, a:-28.0, b:Y_T, za:Z_PLAT, zb:Z_MAIN, lv:'hull', solid:1, rail:s<0?3:2, cutLo:'platform', cutHi:'deck', note:'the stern stairs, either side' }); ob('platform',s*4.05,s*6,-28.2,-24.3); }
  door({ id:'beach_door', name:'Beach door', lv:'hull', face:'aft', at:Y_T-0.01, a:2.02, b:2.86, z0:Z_PLAT, leaves:1, to:'hi', thick:0.36, cut:'below', room:'below' });
  // the edge of the pool deck over the stern door, and steel along it
  at('main_deck','trim'); add(box(-2.95,2.95,Y_T-0.30,Y_T+0.02,Z_MAIN-0.38,Z_MAIN+0.02,'shell',{ bot:1, bt:0.8 })); add(pY([],-1,Y_T-0.31,-1.35,1.35,Z_MAIN-0.30,Z_MAIN-0.08,'accent',0,0.05));                  // the plate for her name, left blank
  add(rail([[-2.95,Y_T+0.10,Z_MAIN],[2.95,Y_T+0.10,Z_MAIN]],{ h:1.05, step:1.2 }));
  put('platform','deckshower',-2.75,-2.15,-25.15,-24.55,'s');
  // broad treads down into the water at either after corner, with a hoop to hold
  at('hull','fit'); for(const s of S2){ for(let k=0;k<5;k++) add(box(Math.min(s*2.05,s*2.95),Math.max(s*2.05,s*2.95),-29.16-k*0.05,-28.99,Z_PLAT-0.24-k*0.3,Z_PLAT-0.18-k*0.3,'teak',{ bot:1, bt:0.4 })); for(const x of [2.1,2.9]){ add(tube([s*x,-28.6,Z_PLAT],[s*x,-28.6,Z_PLAT+0.85],0.03,'steel',0.8)); add(tube([s*x,-28.6,Z_PLAT+0.85],[s*x,-29.1,Z_PLAT+0.6],0.03,'steel',0.9)); add(tube([s*x,-29.1,Z_PLAT+0.6],[s*x,-29.1,1.9],0.03,'steel',0.4)); } }

  // ==== the boarding side: what stands behind the door, and the two hoops on the platform ====
  { const y0=-6.6, y1=-1.4, xb=Math.min(half(y0,3.26),half(y1,3.26))-1.0; at('hull','trim'); add(alcove(1,y0,y1,3.26,5.42,1.0,{ back:'shell', backB:0 })); const f=[]; pX(f,1,xb+0.02,-5.0,-3.0,3.30,5.24,'win',0.4,0.03); for(const [a,b,c,d] of [[-5.14,-5.0,3.28,5.24],[-3.0,-2.86,3.28,5.24],[-5.14,-2.86,5.24,5.36]]) pX(f,1,xb+0.03,a,b,c,d,'steel',0,0.04); pX(f,1,xb+0.03,-4.02,-3.98,3.30,5.24,'steel',-0.4,0.05); for(const [a,b] of [[-6.3,-5.5],[-2.5,-1.7]]) pX(f,1,xb+0.02,a,b,4.0,4.9,'win',0,0.03); for(const y of [y0+0.25,y1-0.25]) pZ(f,-1,5.41,xb+0.1,xb+0.9,y-0.05,y+0.05,'glow',1,0.02); add(f); for(const [i,y] of [[1,-5.6],[2,-2.4]]) lamp('boarding_'+i,'down',[xb+0.5,y,5.36],{ lv:'hull' }); }
  part({ id:'boardingRails', group:'boardingSide', lv:'hull', ro:'part', pivot:[6.6,-4.0,3.40], axis:[0,0,1], range:[0,0.95], note:'two low hoops to hold on the boarding platform; they stand once it is down', build:(t)=>{ if(t<0.95) return []; const f=[], z=3.38; for(const y of [-5.2,-2.8]){ const A=(d,h)=>[6.75,y+d,z+h]; f.push(...tube(A(-0.32,0),A(-0.32,0.80),0.035,'steel',0.6),...tube(A(0.32,0),A(0.32,0.80),0.035,'steel',0.6),...tube(A(-0.36,0.82),A(0.36,0.82),0.035,'steel',1),...tube(A(-0.32,0.42),A(0.32,0.42),0.025,'steel',0.6)); } for(const y of [-6.2,-1.8]) f.push(...cyl([6.8,y,z],[6.8,y,z+0.30],0.09,0.10,8,'steel',0.5,{ bc:1.2 })); return f; } });

  // ==== doors ====
  door({ id:'saloon_doors', name:'Saloon doors', lv:'house', face:'aft', at:-13.64, a:-1.2, b:1.2, z0:Z_MAIN, leaves:2, cut:'deck', room:'house' }); door({ id:'side_port', name:'Side door, port', lv:'house', face:'port', at:-3.66, a:-6.25, b:-5.35, z0:Z_MAIN, to:'lo', cut:'deck', room:'house' }); door({ id:'side_star', name:'Dining room door', lv:'house', face:'star', at:3.66, a:-6.9, b:-6.0, z0:Z_MAIN, to:'lo', cut:'deck', room:'house' });
  door({ id:'library_doors', name:'Library doors', lv:'bridge', face:'aft', at:-11.04, a:-1.1, b:1.1, z0:Z_UP, leaves:2, cut:'upper', room:'bridge' }); for(const s of S2) door({ id:'wing_'+(s>0?'star':'port'), name:'Wing door, '+(s>0?'starboard':'port'), lv:'bridge', face:s>0?'star':'port', at:s*3.34, a:-0.85, b:0.05, z0:Z_UP, to:'lo', cut:'upper', room:'bridge' });
  door({ id:'sun_door', name:'Stair head door', lv:'sun', face:'aft', at:-6.44, a:-2.15, b:-1.25, z0:Z_SUN, leaves:1, to:'hi', cut:'sun', room:'sun' });

  // ==== the pool deck ====
  pool({ id:'pool', dk:'main', lv:'main_deck', x0:PL.x0,x1:PL.x1,y0:PL.y0,y1:PL.y1, z0:Z_MAIN, zt:Z_MAIN+0.80, zb:Z_MAIN-0.24, steps:'n' }); stair({ id:'pool_steps', v0:-1.2, v1:1.2, a:PL.y1+0.32+1.12, b:PL.y1+0.32, za:Z_MAIN, zb:Z_MAIN+0.80, lv:'main_deck', rail:0, solid:1, cutLo:'deck', cutHi:'deck', note:'four steps up to the pool edge' });
  EXTRA.push({ id:'pool_edge', cut:'deck', z:Z_MAIN+0.80, poly:rect(-1.4,PL.y1+0.06,1.0,PL.y1+0.30), note:'the edge of the pool, where one sits or gets in' });
  for(const s of S2) for(const y of [-22.5,-20.9,-19.3]) put('main','sunbed',s>0?2.52:-4.42,s>0?4.42:-2.52,y-0.38,y+0.38,s>0?'w':'e',{ c:'cush2', p:'cush' });
  put('main','bar',1.35,3.55,-15.9,-14.6,'s',{ stools:3 }); for(const y of [-16.5,-15.3]) put('main','armchair',-2.35,-1.55,y,y+0.8,'e',{ c:'cush2' });
  // ==== the foredeck: seats under the brow, the landing circle, the lines and the anchors ====
  for(const s of S2) put('main','sofa',s>0?1.2:-3.2,s>0?3.2:-1.2,7.0,7.9,'n',{ c:'cush2', p:'cush' }); put('main','coffee',-0.45,0.45,8.35,9.0,'n'); pad({ id:'pad', x:0, y:14.3, z:Z_MAIN, r:3.2, lv:'main_deck' });
  for(const s of S2){ bitts(s*2.35,19.6,Z_MAIN,'main_deck',{ dk:'main' }); capstan(s*0.72,21.7,Z_MAIN,'main_deck','main'); at('main_deck','fit'); add(beam([s*0.66,22.0,Z_MAIN+0.1],[s*1.05,23.9,Z_MAIN+0.08],0.12,0.12,'iron',1)); bitts(s*4.36,-17.2,Z_MAIN,'main_deck',{ dk:'main' }); bitts(s*4.2,4.6,Z_MAIN,'main_deck',{ dk:'main' }); } at('main_deck','fit'); add(cbox(-0.5,0.5,19.0,20.0,Z_MAIN,Z_MAIN+0.24,0.1,'shell',{ bt:0.7 })); ob('main',-0.5,0.5,19.0,20.0);
  // ==== the upper terrace: a fire, seats round it, dinner under the sun deck; a pad to lie on in the point ahead of the wheelhouse ====
  put('upper','firebowl',-0.55,0.55,-16.3,-15.2,'n'); put('upper','sofa',-1.6,1.6,-17.70,-16.92,'n',{ c:'cush2', p:'cush' }); put('upper','sofa',-2.12,-1.32,-17.1,-15.5,'e',{ c:'cush2', p:'cush' }); put('upper','sofa',1.62,2.42,-17.7,-16.3,'w',{ c:'cush2', p:'cush' });
  put('upper','dining',-1.8,1.4,-13.95,-11.75,'n',{ seats:8 }); put('upper','sunpad',-0.95,0.95,5.65,6.95,'n',{ c:'cush2', p:'cush' }); for(const s of S2) put('upper','wing',s*3.62-0.2,s*3.62+0.2,2.5,2.9,s>0?'w':'e');
  // ==== the sun deck: the hot tub, a bar and seats under the hardtop, a pad forward ====
  tub({ id:'hot_tub', dk:'sun', lv:'sun', x:-0.8, y:-14.0, r:1.10, z0:Z_SUN, zt:Z_SUN+0.55, zb:Z_SUN-0.20, n:8 }); at('sun','fit'); add(box(-1.15,-0.45,-12.60,-12.28,Z_SUN,Z_SUN+0.26,'teak',{ bt:0.3, bs:-0.6 }));
  put('sun','sunpad',0.85,2.75,-15.6,-14.4,'n',{ c:'cush2', p:'cush' }); put('sun','bar',0.1,2.3,-8.9,-7.6,'s',{ stools:3 }); put('sun','sofa',-3.4,-2.6,-11.2,-8.8,'e',{ c:'cush2', p:'cush' }); put('sun','coffee',-2.0,-1.4,-10.5,-9.5,'w'); put('sun','sunpad',-0.95,0.95,1.5,2.85,'n',{ c:'cush2', p:'cush' });
  at('top','trim'); for(const s of S2) for(const [x,y,l] of [[3.0,-9.8,-0.9],[3.0,-4.4,-0.9]]){ add(beam([s*(x+0.55),y-l,Z_SUN+0.02],[s*x,y,Z_TOP-0.2],0.10,0.60,'shell',-0.1,{ caps:0, h2:0.44 })); ob('sun',s*(x+0.36),s*(x+0.8),Math.min(y,y-l)-0.3,Math.max(y,y-l)+0.3); ob('sun',s*(x+0.05),s*(x+0.45),y-0.35,y+0.55); }

  // ==== the rooms ====
  const leanOf=(ya,yc,back)=>(x,y,t)=>[x,y-back*clamp01((y-ya)/(yc-ya))*(t*1.04+0.04)];
  // the garage's rails and cradle, seen from indoors
  FXD.cradle=(f,z,B)=>{ for(const s of S2){ B(s*0.90-0.05,s*0.90+0.05,f.y0,f.y1,z,z+0.05,'rm_metal',{ bt:0.6 }); for(const y of [-22.5,-18.7]) B(s*0.90-0.14,s*0.90+0.14,y-0.28,y+0.28,z+0.05,z+0.22,'rm_dark',{ bs:0.8, bt:1.6 }); } for(const y of [-22.5,-18.7]) B(-1.25,1.25,y-0.08,y+0.08,z+0.10,z+0.18,'rm_metal',{ bt:0.8 }); };
  // the lowest floor: garage and beach rooms, engines, gym and games, the boarding lobby, four guest cabins, the crew forward
  const HL=planOf((y)=>Math.min(half(y,3.42),half(y,5.6))-0.28,-24.1,22.2,33);
  const bare=(H_,e)=>{ const o=H_.slice(); for(let i=1;i+1<o.length;){ const a=o[i-1], b=o[i], c=o[i+1], l=Math.hypot(c[0]-a[0],c[1]-a[1]), d=Math.abs((c[0]-a[0])*(b[1]-a[1])-(c[1]-a[1])*(b[0]-a[0]))/l; if(d<(e||0.02)) o.splice(i,1); else i++; } return o; };
  floorPlan('below',{ key:'below', hull:true, z0:Z_PLAT, zt:5.66, H:bare(HL,0.03), win:(y,x)=>x>0&&y>-6.5&&y<-1.5?[0.05,2.0]:(y>-22.9&&y<-8.8)||(y>4.2&&y<16.8)||(x<0&&y>-7.4&&y<1.6)?[0.55,1.45]:null });
  room('garage','Tender garage',-2.15,2.15,-24.1,-16.2,{ floor:'rm_steel' }); room('toys','Dive and board store',-9,-2.15,-24.1,-16.2,{ floor:'rm_oak' }); room('changing','Changing room',2.15,9,-24.1,-21.0,{ floor:'rm_tile' }); room('beach_way','Beach passage',2.15,3.35,-21.0,-16.2,{ floor:'rm_pale' }); room('sauna','Sauna',3.35,9,-21.0,-18.6,{ floor:'rm_pale' }); room('beach_wc','Beach washroom',3.35,9,-18.6,-16.2,{ floor:'rm_tile' });
  room('engines','Engine room',-9,2.15,-16.2,-10.2,{ floor:'rm_steel' }); room('eng_way','Passage',2.15,3.35,-16.2,-10.2,{ floor:'rm_steel' }); room('laundry','Laundry',3.35,9,-16.2,-13.2,{ floor:'rm_tile' }); room('stores','Cold store',3.35,9,-13.2,-10.2,{ floor:'rm_steel' });
  room('gym','Gym',-9,-0.3,-10.2,-6.6,{ floor:'rm_rug' }); room('games','Games room',-0.3,9,-10.2,-6.6,{ floor:'rm_rug2' }); room('lobby','Boarding lobby',-9,9,-6.6,-1.0,{ floor:'rm_marble' });
  gapX('a1',-17.4,-16.5,-2.15); gapX('a2',-17.4,-16.5,2.15); gapY('a3',2.3,3.2,-21.0); gapX('a4',-20.3,-19.4,3.35); gapX('a5',-18.0,-17.1,3.35); gapY('a6',2.3,3.2,-16.2); gapX('a7',-11.4,-10.5,2.15); gapX('a8',-14.2,-13.3,3.35); gapX('a9',-13.1,-12.2,3.35); gapY('b1',2.3,3.2,-10.2); gapX('b2',-9.8,-8.9,-0.3); gapY('b3',2.0,3.2,-6.6); gapY('b4',-1.5,-0.6,-6.6);
  for(const [i,y,bx] of [[0,-1.0,2.32],[1,3.7,1.62]]) for(const s of S2){ const n=i*2+(s<0?1:2), q=(a,b)=>s<0?[-b,-a]:[a,b]; room('guest'+n,'Guest cabin '+n,...q(0.55,9),y,y+2.9,{ floor:'rm_rug2' }); room('bath'+n,'Washroom, cabin '+n,...q(0.55,9),y+2.9,y+4.7,{ floor:'rm_tile' }); gapX('g'+n+'a',y+0.95,y+1.85,s*0.55); gapY('g'+n+'b',...q(0.72,1.55),y+2.9);
    fx('bed',...q(bx,bx+2.27),y+0.65,y+2.25,s<0?'e':'w',{ c:i?'rm_green':'rm_blanket', of:'guest'+n, label:'Guest bed '+n }); fx('locker',...q(0.75,i?1.5:2.1),y+0.06,y+0.5,'n'); fx('sidetable',...q(bx+1.75,bx+2.2),y+0.08,y+0.55,'n'); fx('shower',...q(i?2.6:3.2,i?3.45:4.1),y+3.0,y+3.9,'n'); fx('basin',...q(1.75,2.5),y+2.98,y+3.45,'n'); fx('wc',...q(0.75,1.3),y+4.0,y+4.62,'s'); }
  room('corridor','Guest passage',-0.55,0.55,-1.0,8.4,{ floor:'rm_rug2' }); gapY('c1',-0.45,0.45,-1.0); gapY('c2',-0.45,0.45,8.4);
  room('crew_mess','Crew mess',-9,9,8.4,12.2,{ floor:'rm_oak' }); room('crew_way','Crew passage',-0.5,0.5,12.2,15.6,{ floor:'rm_steel' }); gapY('c3',-0.42,0.42,12.2); gapY('c4',-0.42,0.42,15.6); for(const s of S2){ const n=s<0?1:2, q=(a,b)=>s<0?[-b,-a]:[a,b]; room('crew'+n,'Crew cabin '+n,...q(0.5,9),12.2,15.6,{ floor:'rm_rug' }); gapX('k'+n,12.35,13.2,s*0.5); fx('bunk',...q(1.36,2.26),13.2,15.47,s<0?'e':'w',{ two:1, head:'lo', of:'crew'+n, label:'Crew bunk '+n }); fx('locker',...q(1.45,2.55),12.26,12.68,'n'); }
  room('crew_wash','Crew washroom',-9,9,15.6,17.8,{ floor:'rm_tile' }); room('store','Bosun’s store',-9,9,17.8,23,{ floor:'rm_steel', walk:false });
  fx('cradle',-1.3,1.3,-24.0,-17.1,'n',{ act:0 }); fx('toy',-4.55,-3.4,-23.8,-21.2,'e'); fx('boards',-4.65,-4.1,-20.6,-19.2,'e',{ n:4 }); fx('locker',-4.65,-4.15,-18.8,-16.9,'e',{ label:'Diving kit' }); fx('shower',3.75,4.6,-23.95,-23.05,'w'); fx('towels',3.5,4.5,-21.5,-21.08,'s'); fx('sauna',3.9,4.66,-20.9,-18.7,'w'); fx('wc',3.95,4.6,-18.5,-17.95,'w'); fx('basin',4.2,4.66,-17.3,-16.4,'w');
  for(const x of [-3.5,-0.6]) fx('engine',x,x+1.3,-15.9,-11.6,'n',{ shaft:0.2 }); fx('genset',-1.9,-0.9,-15.9,-14.2,'n'); fx('genset',1.05,2.05,-15.9,-14.2,'n'); fx('board',-4.62,-4.2,-15.9,-11.4,'e'); fx('workbench',-1.9,-0.2,-10.85,-10.3,'s'); fx('washer',4.05,4.66,-16.0,-14.0,'w'); fx('fridge',4.0,4.66,-12.0,-10.4,'w'); fx('shelf',4.25,4.66,-13.1,-12.1,'w',{ stores:1, act:0 });
  for(const x of [-4.5,-3.45]) fx('treadmill',x,x+0.85,-8.25,-6.72,'s'); fx('bike',-2.35,-1.75,-7.9,-6.72,'s'); fx('weights',-4.5,-3.4,-10.1,-9.6,'n'); fx('pressbench',-3.1,-1.9,-10.1,-8.92,'n'); fx('games',0.35,1.5,-9.5,-7.6,'e'); fx('sofa',3.75,4.62,-9.6,-7.2,'w'); fx('coffee',2.7,3.2,-9.0,-8.0,'w');
  fx('sofa',-4.6,-3.75,-5.4,-2.6,'e'); fx('plant',-4.5,-3.9,-2.1,-1.5,'n'); fx('locker',0.5,1.9,-1.5,-1.06,'s',{ label:'Coats and boots' }); fx('sidebar',0.4,0.85,-5.2,-3.2,'e',{ act:0 }); fx('rug',1.5,3.7,-5.5,-2.5,'n'); fx('towels',3.35,4.12,-6.52,-6.12,'n'); fx('armchair',2.2,3.0,-2.0,-1.2,'s');
  fx('dining',-2.95,-0.75,9.2,11.4,'n',{ seats:6, t:'rm_pale' }); fx('counter',0.75,2.7,11.55,12.12,'s',{ sink:0.3, things:3 }); fx('fridge',0.8,1.5,8.47,9.1,'n',{ act:0 }); fx('sofa',2.3,3.12,9.0,10.8,'w',{ c:'rm_seat2' }); fx('shower',-1.65,-0.85,16.75,17.65,'s'); fx('wc',0.95,1.5,16.3,16.95,'s'); fx('basin',-0.4,0.4,17.25,17.72,'s'); fx('shelf',-1.5,-0.1,17.92,18.3,'n',{ stores:1, act:0 }); fx('crate',0.5,1.2,18.0,18.7,'n',{ act:0 }); fx('crate',-0.4,0.4,19.2,20.0,'n',{ act:0 });
  // the main deck: saloon, dining room, galley, and the owner's rooms forward with the bow in the window
  floorPlan('house',{ key:'deck', z0:Z_MAIN, zt:Z_UP-0.36, H:bare(offs(HM,-0.12)), lean:leanOf(1.2,2.8,1.3), sill:0.42, head:2.02 });
  room('saloon','Saloon',-9,9,-14,-8.2,{ floor:'rm_oak' }); room('day_head','Washroom',-9,-1.9,-8.2,-6.4,{ floor:'rm_tile' }); room('main_way','Passage',-1.9,-0.2,-8.2,-6.4,{ floor:'rm_marble' }); room('main_hall','Stair hall',-9,-0.2,-6.4,-1.0,{ floor:'rm_marble' }); room('dining','Dining room',-0.2,9,-8.2,-4.6,{ floor:'rm_oak' }); room('galley','Galley',-0.2,9,-4.6,-1.0,{ floor:'rm_tile' }); room('owner_dress','Owner’s dressing room',-9,-0.2,-1.0,1.2,{ floor:'rm_rug2' }); room('owner_bath','Owner’s bathroom',-0.2,9,-1.0,1.2,{ floor:'rm_marble' }); room('owner','Owner’s cabin',-9,9,1.2,7,{ floor:'rm_rug2' });
  gapY('m1',-1.6,-0.5,-8.2); gapX('m2',-7.7,-6.8,-1.9); gapY('m3',-1.6,-0.5,-6.4); gapX('m4',-7.6,-6.7,-0.2); gapY('m5',2.5,3.3,-4.6); gapX('m6',-1.85,-1.1,-0.2); gapY('m7',-3.3,-2.45,-1.0); gapY('m8',-3.0,-2.0,1.2); gapY('m9',2.0,2.9,1.2);
  fx('rug',-2.9,0.9,-12.7,-9.3,'n'); fx('sofa',-3.42,-2.55,-12.7,-10.1,'e'); fx('sofa',-2.1,0.5,-9.35,-8.5,'s'); fx('coffee',-1.7,-0.5,-11.4,-10.4,'n'); fx('armchair',0.6,1.4,-11.8,-11.0,'w'); fx('armchair',0.6,1.4,-10.6,-9.8,'w'); fx('bar',2.25,3.45,-11.6,-9.0,'w',{ stools:3 }); fx('tv',1.5,2.7,-13.35,-12.9,'n'); fx('lamp',-2.75,-2.35,-13.2,-12.8,'n');
  fx('wc',-3.4,-2.85,-7.08,-6.45,'s'); fx('basin',-3.45,-2.95,-8.1,-7.45,'e'); fx('dining',0.5,2.85,-7.6,-5.2,'n',{ seats:6 }); fx('fire',0.2,1.7,-4.98,-4.66,'s',{ act:0 });
  fx('range',2.9,3.46,-3.4,-1.9,'w'); fx('counter',1.2,2.8,-1.65,-1.08,'s',{ sink:0.5, things:2 }); fx('fridge',-0.1,0.52,-4.45,-3.2,'e'); fx('island',1.1,2.1,-3.7,-2.5,'s',{ things:3 });
  fx('locker',-2.2,-0.5,-0.93,-0.45,'n'); fx('locker',-0.72,-0.28,-0.3,1.05,'w'); fx('bath',0.0,1.7,0.45,1.12,'s'); fx('shower',2.6,3.46,-0.92,-0.1,'w'); fx('wc',0.0,0.55,-0.92,-0.25,'n'); fx('basin',0.8,1.8,-0.94,-0.46,'n');
  fx('rug',-1.8,1.8,2.0,4.6,'n'); fx('bed',-1.0,1.0,1.28,3.55,'n',{ of:'owner', label:'Owner’s bed', c:'rm_blanket' }); fx('sidetable',-1.6,-1.12,1.3,1.8,'n'); fx('sidetable',1.12,1.6,1.3,1.8,'n'); fx('armchair',1.75,2.55,2.75,3.55,'w'); fx('desk',-0.6,0.6,4.85,5.35,'s'); fx('chair',-0.25,0.25,4.3,4.8,'n',{ act:0 }); fx('armchair',-2.55,-1.75,2.75,3.55,'e');
  // the upper deck: the library, the captain, the wheelhouse over the bow
  floorPlan('bridge',{ key:'upper', z0:Z_UP, zt:Z_SUN-0.36, H:bare(offs(HU,-0.12)), lean:leanOf(0.1,1.4,1.2), sill:0.42, head:2.02, wheel:{ x:0, y:1.52, z:Z_UP+0.79 } });
  room('library','Library',-9,9,-11.2,-6.4,{ floor:'rm_oak' }); room('up_hall','Upper hall',-9,-0.2,-6.4,-1.0,{ floor:'rm_marble' }); room('captain','Captain’s cabin',-0.2,9,-6.4,-2.9,{ floor:'rm_rug2' }); room('cap_wash','Captain’s washroom',-0.2,9,-2.9,-1.0,{ floor:'rm_tile' }); room('wheelhouse','Wheelhouse',-9,9,-1.0,5,{ floor:'rm_oak' });
  gapY('u1',-1.4,-0.5,-6.4); gapX('u2',-6.25,-5.35,-0.2); gapY('u3',0.1,0.95,-2.9); gapY('u4',-1.3,-0.4,-1.0);
  fx('rug',-2.0,1.8,-10.2,-7.4,'n'); fx('shelf',-3.12,-2.76,-10.0,-7.4,'e'); fx('shelf',2.76,3.12,-10.0,-7.4,'w'); fx('sofa',-2.0,-1.15,-9.9,-7.9,'e',{ c:'rm_seat2' }); fx('coffee',-0.7,0.3,-9.4,-8.4,'n'); fx('armchair',0.95,1.75,-10.1,-9.3,'w'); fx('armchair',0.95,1.75,-8.5,-7.7,'w'); fx('fire',0.4,2.0,-6.85,-6.46,'s'); fx('lamp',2.2,2.6,-10.6,-10.2,'n');
  fx('bed',0.86,3.13,-4.15,-2.96,'w',{ of:'captain', label:'Captain’s bed', c:'rm_green' }); fx('desk',1.4,2.7,-6.33,-5.75,'n'); fx('locker',2.65,3.12,-5.6,-4.4,'w'); fx('shower',2.3,3.1,-2.82,-1.95,'w'); fx('wc',2.45,3.1,-1.68,-1.1,'w'); fx('basin',0.1,0.9,-1.5,-1.06,'s');
  fx('console',-1.6,1.6,1.7,2.72,'s',{ n:6, pat:'dssbsd' }); fx('helmchair',-0.3,0.3,0.82,1.38,'n',{ act:0 }); fx('helmchair',0.95,1.55,0.82,1.38,'n',{ act:0 }); fx('chart',0.9,2.3,-0.93,-0.32,'n'); fx('sidebar',-0.6,0.6,2.76,3.25,'s',{ act:0 });
  // the stair head on the sun deck
  floorPlan('sun',{ key:'sun', z0:Z_SUN, zt:Z_TOP-0.24, H:bare(offs(HS,-0.12)), lean:leanOf(-3.4,-1.6,0.8), sill:0.42, head:1.9, cuts:[['x',-0.2,-3.2,1]] }); room('stairhead','Stair head',-9,-0.2,-6.4,1,{ floor:'rm_marble' }); room('sun_wc','Sun deck washroom',-0.2,9,-5.2,-3.2,{ floor:'rm_tile' }); room('sun_bar','Bar store',-0.2,9,-6.4,-5.2,{ floor:'rm_tile', walk:false }); room('nook','Look-out',-0.2,9,-3.2,1,{ floor:'rm_marble' }); gapX('s1',-4.9,-4.1,-0.2); gapX('s2',-2.2,-1.1,-0.2); fx('wc',1.6,2.2,-5.12,-4.45,'n'); fx('basin',0.6,1.4,-3.70,-3.27,'s'); fx('armchair',0.55,1.35,-1.9,-1.1,'n'); fx('fridge',1.6,2.25,-6.2,-5.35,'w',{ act:0 }); fx('shelf',0.0,1.3,-6.2,-5.85,'n',{ stores:1, act:0 });
  for(const f of IN) well(f.up,Object.assign(stairWell(f),{ open:f.open }));
  EXTRA.push({ id:'boarding_platform', cut:'below', z:3.40, poly:rect(4.2,-6.3,6.85,-1.7), holes:[-5.2,-2.8].map(y=>rect(6.45,y-0.62,7.1,y+0.62)), when:{ state:'boardingSide', min:0.98 }, note:'the boarding platform folded out of her starboard side, off the lobby' });

  // ==== lamps ====
  for(const [lv,z,L_] of [['bridge',Z_UP-0.40,[[0,-17.6],[-2.0,-14.9],[2.4,-13.9],[4.1,-9.0],[-4.1,-9.0],[4.1,-3.0],[-4.1,-3.0]]],['sun',Z_SUN-0.40,[[0,-15.2],[0,-12.0],[3.55,-6.5],[-3.55,-6.5]]],['top',Z_TOP-0.30,[[-1.6,-9.8],[1.4,-9.8]]]]) L_.forEach(([x,y],i)=>lamp(lv+'_down_'+(i+1),'down',[x,y,z],{ lv }));
  for(const s of S2){ const q=s<0?'port':'star'; lamp('stern_step_'+q,'step',[s*2.94,-26.0,3.95],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.5] }); lamp('pad_flood_'+q,'flood',[s*3.1,9.3,Z_MAIN+0.35],{ lv:'main_deck', dk:'main', dir:[-s*0.4,1,-0.25] }); lamp('fore_step_'+q,'step',[s*(half(19,Z_MAIN+0.35)-0.30),19,Z_MAIN+0.35],{ lv:'main_deck', n:[-s,0,0], dir:[-s,0,-0.5] }); }
  for(const [i,y] of [[1,-21.8],[2,-20.0]]) lamp('pool_lamp_'+i,'pool',[PL.x0+0.01,y,Z_MAIN+0.3],{ lv:'main_deck', n:[1,0,0], dir:[1,0,0] }); lamp('tub_lamp','pool',[-0.8,-13.0,Z_SUN-0.05],{ lv:'sun', n:[0,-1,0], dir:[0,-1,0], reach:1.6 });
  for(const s of S2) for(let i=0;i<7;i++){ const y=-25+i*7.0, p=skin(s,y,DWL-0.7,0.01); lamp('sea_'+(s<0?'port':'star')+'_'+(i+1),'under',p,{ lv:'hull', n:[s,0,-0.15], dir:[s,0,-0.2] }); } for(const x of [-3.2,3.2]) lamp('sea_stern_'+(x<0?1:2),'under',[x,-L/2-0.01,DWL-0.7],{ lv:'hull', n:[0,-1,-0.15], dir:[0,-1,-0.2] });
  lamp('nav_port','port',[-4.62,0.6,Z_UP+1.12],{ lv:'bridge', dir:[-1,0,0] }); lamp('nav_star','star',[4.62,0.6,Z_UP+1.12],{ lv:'bridge', dir:[1,0,0] }); lamp('nav_mast','mast',[0,-9.7,Z_TOP+3.72],{ lv:'top', dir:[0,1,0] }); lamp('nav_anchor','anchor',[0,-12.75,Z_TOP+6.5],{ lv:'top', dir:[0,0,1] }); lamp('nav_stern','stern',[0,-24.62,Z_MAIN+0.14],{ lv:'main_deck', dir:[0,-1,0] });
  for(const [H_,z,y,lv] of [[H_UP,Z_UP,1,'bridge'],[H_SUN,Z_SUN,-2,'sun']]){ at(lv,'trim'); add(glowLine(aftLine(offs(H_,0.10),y,z-0.43),0.06,1)); }

  // ==== what a player boards by ====
  for(const s of S2){ const q=s>0?'S':'P', n=s>0?'starboard':'port'; sideStair({ id:'sideStair'+q, s, y:-8.6, z:Z_MAIN }); gangway({ id:'gangway'+q, s, y:-8.6, z:Z_MAIN }); ACTS.push({ id:'board_'+n, action:'board', label:'Boarding gate, '+n, prompt:'Go ashore · let down the stair', at:[s*half(-8.6,Z_MAIN),-8.6,Z_MAIN+0.6], cand:[[s*4.4,-8.6],[s*4.2,-8.6]], z:Z_MAIN, more:{ gate:'gate'+q, stair:'sideStair'+q, gangway:'gangway'+q } }); }
  for(const s of S2) ob('platform',s*2.0,s*3.0,-28.72,-28.5);
  ACTS.push({ id:'swim_steps', action:'board', label:'Swim steps', prompt:'Climb down', at:[-2.5,-29,Z_PLAT], cand:[[-2.5,-28.2],[-2.5,-28.0],[-2.5,-27.6]], z:Z_PLAT }, { id:'tender', action:'launch', label:'Tender door', prompt:'Send out the tender', at:[0,-24.3,Z_PLAT+1], cand:[[1.7,-20.6],[1.75,-19]], z:Z_PLAT, more:{ state:'tenderDoor' } }, { id:'boarding_side', action:'board', label:'Boarding side', prompt:'Fold the platform down · up', at:[4.9,-4.0,Z_PLAT+1], cand:[[4.0,-4.0],[3.8,-4.0]], z:Z_PLAT, more:{ state:'boardingSide' } });

  const META={ rig:'superyacht58IsoRig', sym:'Superyacht58Iso', hull:'superyacht_58', label:'Superyacht, 58 m', main:'main', spawn:[4.2,-8.6,Z_MAIN], helm:{ x:0, y:1.10, z:Z_UP+0.51 },
    spec:{ loa:58, beam:10.2, draught:3.0, airDraught:17.4, grossTons:700, floors:4 },
    floors:[['platform','the swim platform',null,[]],['below','the lowest floor','below',['main_deck','house','bridge','sun','top']],['deck','the main deck','house',['bridge','sun','top']],['upper','the upper deck','bridge',['sun','top']],['sun','the sun deck','sun',['top']]],
    anchors:{ garage:{ tender:'tender_twin_70', door:'tenderDoor', rails:'garageRails', slip:'slip', stow:[0,-20.45,3.63], out:[0,-33.0,2.58], headingOffset:0, opening:{ x0:-TD.w, x1:TD.w, z0:Z_PLAT, z1:TD.z1 }, inside:{ x0:-TD.g, x1:TD.g, y0:TD.y0, y1:TD.y1, z0:Z_PLAT, z1:5.60 }, note:'the keels amidships of the twin-hulled tender, heading as the yacht. The door lifts, the after middle of the platform (slip) dips till its edge is 0.73 m under the water, the rails run out down it, and she slides out stern first along them until she floats at 0.42 m; out is where she lies clear of the yacht, afloat' } } };
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
