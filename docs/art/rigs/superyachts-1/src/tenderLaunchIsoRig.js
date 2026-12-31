/* TENDER, COVERED LAUNCH, 8.8 M: the 78 m yacht's own. A small soft sister of her: a long dark hull with a clean bow and a teak foredeck, facing seats for ten
   that end in the open air aft, the wheel ahead, a low swept screen that dies away along her sides, and a thin roof like a pebble on four slim posts,
   dark in a pale rim. For the garage the roof sinks on its posts and the screen folds down.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keel's bottom. */
(function (root) {
  'use strict';
  const L=8.8, UL=8.30, BEAM=2.76, DWL=0.50, ZT=1.56, PX=32, W=400, H=360, cx=200, cy=206;
  const TAB=[[0,0.62,1.06,1.18,1.14,0.10],[0.22,0.66,1.20,1.33,1.36,0.03],[0.5,0.62,1.19,1.34,1.38,0],[0.70,0.42,0.98,1.20,1.31,0.02],[0.86,0.18,0.56,0.84,1.03,0.08],[0.95,0.06,0.22,0.42,0.62,0.18],[1,0.015,0.03,0.05,0.09,0.30]];
  const KNUCK=[[0,0.80],[0.5,0.86],[1,1.10]];
  const HULL={ stem:(z)=>0.50*Math.pow(clamp01((z-0.15)/1.40),0.9), stemFrom:0.62, b:0.35, p1:1.2, rows:[], col:0.8, bow:9, boot:0.10, line:1e-7, hdb:0.15 };                                       // one solid band at the water; no thin line over it
  const SHEER=(y)=>_sheer(y), sheerTab=[[-4.4,1.04],[-2.5,1.12],[0,1.24],[2,1.36],[4.4,1.50]];
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'];
  const WEARS={
    'midnight-pearl':{ name:'Midnight and Pearl', hull:'#22365c', boot:'#7c2f28', line:PEARL, shell:PEARL, accent:'#c9b07a', crown:PEARL, teak:TEAKS, cush:'#d9d2c2', cush2:'#3f6480', padg:'#4a5a66', wool:'#b5492f', oil:'#d9a13a', note:'her mother’s own colours' },
    'spruce-cream':{ name:'Spruce and Cream', hull:'#1f4a40', boot:'#5a3428', line:'#d6c5a3', shell:'#d6c5a3', accent:'#b88f45', crown:'#d6c5a3', teak:TEAKS, cush:'#e4dcc8', cush2:'#8a5a34', padg:'#55605a', wool:'#4f7a8c', oil:'#d9a13a', note:'spruce, cream and leather' },
    'oxblood-ivory':{ name:'Oxblood and Ivory', hull:'#5e2430', boot:'#23303f', line:PEARL, shell:'#cbc6ba', accent:'#c9b07a', crown:'#cbc6ba', teak:TEAKS, cush:'#dcd5c6', cush2:'#7c3b42', padg:'#565a60', wool:'#4a6f7c', oil:'#d2a24a', note:'oxblood and ivory' },
    'fog-copper':{ name:'Fog and Copper', hull:'#93a5a9', boot:'#33424a', line:'#a9603a', shell:PEARL, accent:'#a9603a', crown:PEARL, teak:TEAKS, cush:'#cfd3cf', cush2:'#a9603a', padg:'#46545c', wool:'#34617a', oil:'#d9a13a', note:'fog grey with a copper line' },
    'white-seaglass':{ name:'White and Sea Glass', hull:'#dfe5e0', boot:'#2f7f80', line:'#5fa8a2', shell:PEARL, accent:'#5fa8a2', crown:PEARL, teak:TEAKS, cush:'#e2ddd0', cush2:'#5fa8a2', padg:'#4a6268', wool:'#c25a3e', oil:'#dba53e', note:'white and sea glass' },
  };
  const EXTRA_MATS={ wool:'#b5492f', oil:'#d9a13a' }, ROCK_={ frames:8, rollA:2.2, pitchA:1.1, heaveA:1.4, period:2.8 };
  const META={ rig:'tenderLaunchIsoRig', sym:'TenderLaunchIso', hull:'tender_launch_88', label:'Covered launch, 8.9 m', kind:'open', sole:0.62, spawn:[0,-3.0,0.62], helm:{ x:0.52, y:0.62, z:1.13 }, rock:ROCK_,
    spec:{ loa:8.8, beam:2.76, draught:0.50, heightRaised:2.99, heightStowed:1.99, seats:12, belongsTo:'superyacht_78' },
    cuts:[['cockpit','the open well aft',[]],['deck','the foredeck',[]],['cabin','under the roof: it lifts off',['top']]],
    craft:{ stow:{ roof:1 }, height:{ up:2.99, stowed:1.99 }, floatsAt:0.50 } };
  //@@BOAT
  const _sheer=curve(sheerTab), S2=[-1,1], ZD=(y)=>SHEER(y)-0.05, SOLE=META.sole, ZP=0.80, Q={ x:1.02, y0:-3.70, ym:0.60, xf:0.80, y1:1.30 };      // the well: x wide as far as ym, xf from there on
  buildHull({ sternTop:ZP, floor:(y)=>y<-3.72?ZP:ZD(y)-0.02, cap:'teak', capB:0.7, capW:0.10, inMat:'shell', butts:[] });
  // a solid between two outlines of four corners, foot and top; a coiled line, r across its half
  const slabOf=(P,z0,R,z1,m,bs,bt)=>{ const f=[]; for(let i=0;i<4;i++){ const j=(i+1)%4, a=P[i], b=P[j]; fc(f,[[...a,z0],[...b,z0],[...R[j],z1],[...R[i],z1]],m,bs,0,[b[1]-a[1],a[0]-b[0],0]); } return fc(f,R.map(p=>[...p,z1]),m,bt,0,[0,0,1]); };
  const coil=(x,y,z,r)=>{ add(cyl([x,y,z],[x,y,z+0.07],r,r*0.92,10,'cush',-0.5,{ bc:-0.2 })); add(fc([],ngon(8,r*0.46,(a,b)=>[x+a,y+b,z+0.074]),'teak',-2.2,0.02,[0,0,1])); };
  // ==== decks: the pale side decks, the stern platform out to her skin, the well let down between ====
  const HD=planOf((y)=>Math.max(0,half(y,ZD(y))-0.03),Q.y0,4.34,20), SEAM=0.28, teak=(z,y0,y1,x)=>{ const n=Math.floor((x-0.05)/SEAM); for(let i=-n;i<=n;i++) add(pZ([],1,z+0.004,i*SEAM-0.026,i*SEAM+0.026,y0,y1,'teak',-1.0,0.01)); };
  at('hull','floor'); add(plate(HD,ZD,{ mat:(y)=>['shell',0.3], holes:[[-Q.x,Q.x,Q.y0,Q.ym],[-Q.xf,Q.xf,Q.ym,Q.y1]] }));
  add(plate(planOf((y)=>half(y,ZP)-0.012,-4.402,Q.y0,4),ZP,{ mat:'teak', b:0.2, plank:0 })); teak(ZP,-4.402,Q.y0,1.0);
  add(pZ([],1,SOLE,-Q.x,Q.x,Q.y0,Q.ym,'teak',-0.1)); add(pZ([],1,SOLE,-Q.xf,Q.xf,Q.ym,Q.y1,'teak',-0.1)); teak(SOLE,Q.y0,Q.y1,0.4); for(const x of [-2*SEAM,2*SEAM]) for(const [a,b] of [[Q.y0,-2.84],[0.06,Q.y1]]) add(pZ([],1,SOLE+0.004,x-0.026,x+0.026,a,b,'teak',-1.0,0.01));
  at('hull','lining'); for(const s of S2){ const wall=(x,y0,y1,n)=>{ for(let i=0;i<n;i++){ const a=lerp(y0,y1,i/n), b=lerp(y0,y1,(i+1)/n); add(fc([],[[s*x,a,SOLE],[s*x,b,SOLE],[s*x,b,ZD(b)],[s*x,a,ZD(a)]],'shell',-0.6,0,[-s,0,0])); } }; wall(Q.x,Q.y0,Q.ym,4); wall(Q.xf,Q.ym,Q.y1,1);
    const a=s*Q.xf, b=s*Q.x, c=s*(half(Q.y0,0.95)-0.02); add(pY([],-1,Q.ym,Math.min(a,b),Math.max(a,b),SOLE,ZD(Q.ym),'shell',-0.6)); add(pY([],-1,Q.y0,Math.min(b,c),Math.max(b,c),ZP-0.01,ZD(Q.y0),'shell',-0.2)); }
  add(pY([],1,Q.y0,-Q.x,Q.x,SOLE,ZP,'shell',-0.6)); add(pY([],-1,Q.y1,-Q.xf,Q.xf,SOLE,ZD(Q.y1),'shell',-0.6));
  // the inside of her rail, from the deck up to the teak
  at('hull','lining'); for(const s of S2){ const ys=[-4.39,-4.0,-3.705,-3.70]; for(let y=-3.3;y<4.0;y+=0.4) ys.push(y); ys.push(4.0,4.2,4.34); const P=(y,z)=>[s*Math.max(0.01,half(y,SHEER(y))-0.122),y,z]; for(let i=0;i+1<ys.length;i++){ const a=ys[i], b=ys[i+1]; if(b-a<0.01) continue; const f=(y)=>b<=-3.70?ZP-0.01:ZD(y)-0.01; add(fc([],[P(a,f(a)),P(b,f(b)),P(b,SHEER(b)+0.048),P(a,SHEER(a)+0.048)],'shell',-0.7,0,[-s,0,0])); } }
  { const z=sheerU(1), x=xAt(1,z)+0.03, y=yAtU(1,z); add(pY([],-1,4.27,-0.17,0.17,ZD(4.27)-0.01,SHEER(4.27)+0.05,'shell',-0.7)); at('hull','trim'); for(const s of S2) add(fc([],[[s*x,y-0.02,z-0.05],[0,y+0.12,z-0.05],[0,y+0.12,z+0.05],[s*x,y-0.02,z+0.05]],'teak',-0.1,0.02,[s,1,0])); }                     // her rail closed at the stem
  // ==== the coaming: a low wall round the well, on the deck; it rises out of the deck aft, and it stays when the roof is lifted off ====
  const CP=[[1.13,-2.90],[1.13,-2.30],[1.13,-1.40],[1.13,-0.45],[1.11,0.40],[1.02,1.12],[0.78,1.74],[0.40,2.02],[0,2.02]], CO=(y)=>0.10*sm(-2.9,-2.3,y)+0.10*sm(-0.5,1.2,y);
  const inw=(p,d)=>{ const f=sm(0.3,2.0,p[1]); return [Math.max(0,p[0]-d*(1-f*0.6)),p[1]-d*f*1.1]; }, zc=(p)=>ZD(p[1])+CO(p[1]);
  at('hull','fit'); for(const s of S2) for(let i=1;i<CP.length;i++){ const a=CP[i-1], b=CP[i], A1=inw(a,0.02), B1=inw(b,0.02), A2=inw(a,0.12), B2=inw(b,0.12), q=(p,z)=>[s*p[0],p[1],z], w=[s*(b[1]-a[1]),a[0]-b[0],0.15]; add(fc([],[q(a,ZD(a[1])),q(b,ZD(b[1])),q(B1,zc(b)),q(A1,zc(a))],'shell',0,0.01,w)); add(fc([],[q(A1,zc(a)),q(B1,zc(b)),q(B2,zc(b)),q(A2,zc(a))],'shell',0.9,0.01,[0,0,1])); add(fc([],[q(A2,ZD(a[1])-0.02),q(B2,ZD(b[1])-0.02),q(B2,zc(b)),q(A2,zc(a))],'shell',-0.8,0,[-w[0],-w[1],0])); }
  { const D=[[0.90,Q.y1],[0.72,1.64],[0.37,1.90]]; at('hull','floor'); for(let i=0;i<2;i++){ const a=D[i], b=D[i+1]; add(fc([],[[-a[0],a[1],ZD(a[1])+0.004],[a[0],a[1],ZD(a[1])+0.004],[b[0],b[1],ZD(b[1])+0.004],[-b[0],b[1],ZD(b[1])+0.004]],'shell',-1.0,0.01,[0,0,1])); } }                     // the shelf behind the glass
  // ==== the foredeck: teak in a pale margin that runs round the foot of the screen; a sunk hatch, a low rail ====
  { const lo=(x)=>{ for(let i=CP.length-1;i>0;i--) if(x<=CP[i-1][0]) return lerp(CP[i][1],CP[i-1][1],(x-CP[i][0])/(CP[i-1][0]-CP[i][0]||1)); return CP[0][1]; }, ylo=(x)=>lo(x)+0.13+0.10*x, W0=0.90, edge=(y)=>half(y,ZD(y))-0.27, yhi=(x)=>{ let a=1.4, b=3.74; if(edge(b)>=x) return b; for(let i=0;i<30;i++){ const m=(a+b)/2; if(edge(m)>x) a=m; else b=m; } return a; };
    at('hull','floor'); const strip=(x0,x1,t)=>{ const n=5; for(let i=0;i<n;i++){ const P=(x,k)=>{ const y=lerp(ylo(Math.abs(x)),yhi(Math.abs(x)),k/n); return [x,y,ZD(y)+0.004]; }; if(yhi(Math.abs(x0))-ylo(Math.abs(x0))<0.02&&yhi(Math.abs(x1))-ylo(Math.abs(x1))<0.02) return; add(fc([],[P(x0,i),P(x1,i),P(x1,i+1),P(x0,i+1)],'teak',t,0.01,[0,0,1])); } };
    const xs=[]; for(let i=0;i*0.22<W0;i++) xs.push(i*0.22); for(const s of S2) for(let i=0;i<xs.length;i++){ const a=xs[i]+0.026, b=Math.min(W0,(xs[i+1]||W0)-0.026); if(b>a) strip(s*a,s*b,0); if(i) strip(s*(xs[i]-0.026),s*(xs[i]+0.026),-1.0); } strip(-0.026,0.026,-1.0); }
  at('hull','fit'); add(cbox(-0.30,0.30,2.62,3.10,ZD(2.86)-0.03,ZD(2.86)+0.035,0.09,'shell',{ bs:-0.4, bt:0.5 })); add(pZ([],1,ZD(2.86)+0.040,-0.21,0.21,2.70,3.02,'glas',-2.4,0.01));
  at('hull','trim'); for(const s of S2){ const r=[]; for(let i=0;i<=5;i++){ const y=lerp(2.05,3.95,i/5); r.push([s*Math.max(0.05,half(y,ZD(y))-0.13),y,ZD(y)]); } add(rail(r,{ h:0.26, step:0.8, wires:0 })); }
  // ==== seats: a long side and a short end each, four places and one; the after ones lie open to the sky ====
  const cu=(x0,x1,y0,y1,z0,z1,b)=>add(soft(x0,x1,y0,y1,SOLE+z0,SOLE+z1,'cush2',b,0.03)), G=0.024, Y1=0.06, YR=-2.35, YB=-2.84;
  at('hull','fit'); for(const s of S2){ const X=(a,b)=>s<0?[-b,-a]:[a,b], n=s<0?'port':'star', y=(i)=>lerp(YR,Y1,i/4); add(cbox(...X(0.56,1.01),YR,Y1-0.02,SOLE,SOLE+0.31,0.02,'shell',{ bs:-0.4, bt:0 })); add(cbox(...X(0.44,1.01),YB,YR,SOLE,SOLE+0.31,0.02,'shell',{ bs:-0.4, bt:0 }));
    cu(...X(0.40,0.89),YB+0.10,YR,0.31,0.42,0.2); cu(...X(0.52,0.91),YR,Y1-0.02,0.31,0.42,0.2); const groove=(x0,x1,y0,y1)=>add(pZ([],1,SOLE+0.423,...X(x0,x1),y0,y1,'cush2',-1.0,0.01)); groove(0.63,0.90,YR-G,YR+G);  cu(...X(0.40,1.02),YB-0.01,YB+0.11,0.31,0.76,0.6); SEATS.push({ id:n+'_1', x:s*0.66, y:(YB+0.13+YR)/2, z:SOLE+0.42, face:0 });
    for(let i=0;i<4;i++){ if(i) groove(0.63,0.90,y(i)-G,y(i)+G); SEATS.push({ id:n+'_'+(i+2), x:s*0.71, y:(y(i)+y(i+1))/2, z:SOLE+0.42, face:s<0?90:270 }); } cu(...X(0.90,1.02),YB+0.05,Y1,0.31,0.76,0.3); for(let i=1;i<4;i++) add(pX([],-s,s*0.899,y(i)-G,y(i)+G,SOLE+0.42,SOLE+0.70,'cush2',-1.4,0.01)); }
  // the crew's two chairs, the wheel
  add(chair({ id:'helm', x:0.52, y:0.62, z:SOLE, w:0.48, d:0.44, c:'cush2', bh:0.42 })); add(chair({ id:'mate', x:-0.52, y:0.62, z:SOLE, w:0.48, d:0.44, c:'cush2', bh:0.42 })); add(dash({ x0:0.20, x1:0.79, y:1.08, z:SOLE, d:0.22, h:0.80, lean:0.16, n:2 })); setWheel({ x:0.52, y:1.04, z:SOLE+0.80 });
  // ==== people's things ====
  at('hull','fit');
  // a blanket over the back of the after seat to starboard
  { const x0=0.52, x1=0.86, y0=YB-0.03, y1=YB+0.13, z=SOLE+0.775, m=(a,b,mt,o)=>{ fc(_b,[[a,y0-o,z-0.30],[b,y0-o,z-0.30],[b,y0-o,z+o],[a,y0-o,z+o]],mt,0.2,o,[0,-1,0]); fc(_b,[[a,y0-o,z+o],[b,y0-o,z+o],[b,y1+o,z+o],[a,y1+o,z+o]],mt,0,o,[0,0,1]); fc(_b,[[a,y1+o,z-0.17],[b,y1+o,z-0.17],[b,y1+o,z+o],[a,y1+o,z+o]],mt,0.2,o,[0,1,0]); }, _b=[]; m(x0,x1,'wool',0.004); m(x0+0.06,x0+0.12,'cush',0.012); m(x1-0.12,x1-0.06,'cush',0.012); for(const [x,s] of [[x0,-1],[x1,1]]) fc(_b,[[x,y0,z-0.30],[x,y1,z-0.17],[x,y1,z],[x,y0,z]],'wool',-0.4,0,[s,0,0]); add(_b); }
  // an oilskin over the back of the second chair
  { const x0=-0.73, x1=-0.31, y=0.40, z=SOLE+0.93; add(slabOf([[x0,y-0.03],[x1,y-0.03],[x1,y+0.15],[x0,y+0.15]],z-0.36,[[x0+0.05,y-0.02],[x1-0.05,y-0.02],[x1-0.05,y+0.14],[x0+0.05,y+0.14]],z,'oil',0,0.2)); }
  // a basket with a cloth over it in the after corner of the well
  { const x=0.82, y=-3.36, a=0.16, b=0.19, R=(k)=>[[x-a*k,y-b*k],[x+a*k,y-b*k],[x+a*k,y+b*k],[x-a*k,y+b*k]]; add(slabOf(R(0.86),SOLE,R(1),SOLE+0.20,'teak',-1.0,-1.6)); add(slabOf(R(0.84),SOLE+0.17,R(0.6),SOLE+0.25,'cush',0.2,0.2)); add(pX([],-1,x-a-0.004,y-b*0.96,y+b*0.96,SOLE+0.13,SOLE+0.20,'teak',0.4,0.01)); const H_=[[-1,0.16],[-0.7,0.33],[0.7,0.33],[1,0.16]]; for(let i=0;i<3;i++) add(beam([x+H_[i][0]*a,y,SOLE+H_[i][1]],[x+H_[i+1][0]*a,y,SOLE+H_[i+1][1]],0.05,0.03,'teak',-1.2,{ db:0.01 })); }
  // two fenders to port
  for(const x of [-0.82,-0.59]){ add(cyl([x,-3.58,SOLE+0.075],[x,-3.10,SOLE+0.075],0.075,0.075,8,'cush',0.2)); for(const [p,q] of [[-3.63,-3.58],[-3.05,-3.10]]) add(cyl([x,q,SOLE+0.075],[x,p,SOLE+0.075],0.075,0.03,8,'boot',0.4)); }
  // a coiled line on the platform
  coil(-0.62,-4.06,ZP,0.18);
  // ==== the screen and the roof: t 1 sinks the one and folds the other for the garage ====
  const ZR=2.52, DROP=0.68, HR=plan({ y0:-1.66, y1:1.06, w0:0.96, w1:0.90, ra:0.60, rf:0.95, A:flatArc(0.35,5,2.2), B:arc(6,2.2) }), hs=(y)=>0.33*sm(-1.4,0.7,y)-0.05*sm(0.9,1.8,y);
  part({ id:'roof', lv:'top', ro:'roof', pivot:[0,-0.3,ZR], axis:[0,0,1], range:[0,-DROP], note:'the roof and the screen: 0 up, 1 the roof sunk on its posts and the screen folded, for the garage', build:(t)=>{ const d=-DROP*t, zr=ZR+d, f=[], up=1-0.85*t;
      // the screen: low, swept back, and gone by the after seats; one pane ahead, one at each bow, one long blade a side
      const base=(p)=>[...inw(p,0.06),zc(p)-0.01], top=(p)=>{ const h=hs(p[1]), g=sm(-0.2,2.0,p[1]), q=inw(p,0.06); return [Math.max(0,q[0]-0.10*h*(1-g)-0.40*h*g*(p[0]/1.13)),q[1]-g*h*(1.05+t*0.75),zc(p)-0.01+h*up]; };
      for(const s of S2){ const m=(v)=>[s*v[0],v[1],v[2]]; for(let i=3;i<CP.length;i++){ const a=CP[i-1], b=CP[i]; fc(f,[base(a),base(b),top(b),top(a)].map(m),'glas',-1.6,0.02,[s*(b[1]-a[1]),a[0]-b[0],0.5]); f.push(...tube(m(top(a)),m(top(b)),0.027,'steel',0.9,0.04)); } for(const i of [6,7]) f.push(...tube(m(base(CP[i])),m(top(CP[i])),0.020,'steel',0.4,0.04)); }
      // four slim posts, raked the way she goes
      const pq=(s,x,y,xt,yt)=>f.push(...beam([s*x,y,zc([1,y])-0.04],[s*xt,lerp(yt,y,0.45*t),zr+0.01],0.06,0.13,'iron',0.6,{ caps:0 })); for(const s of S2){ pq(s,1.00,0.98,0.84,0.40); pq(s,1.07,-1.72,0.88,-1.24); }
      // the roof: a dark panel in a pale rim
      f.push(...loft([[-0.12,0],[0,0.02],[-0.03,0.085]].map(([o,u])=>ringOf(offs(HR,o),zr+u)),[['shell',-0.9],['shell',0]])); f.push(...lid(offs(HR,-0.03),zr+0.085,'shell',0.6)); f.push(...lid(offs(HR,-0.12),zr,'shell',-1.2)); { const HI=offs(HR,-0.19), w=hwOf(HI); fc(f,ringOf(HI,zr+0.088),'glas',-2.6,0.02,[0,0,1]); for(const y of [-0.78,0.14]) pZ(f,1,zr+0.092,-w(y),w(y),y-0.03,y+0.03,'shell',0.2,0.04); }
      const L_=(x,y,z,m,b)=>f.push(...cbox(x-0.05,x+0.05,y-0.05,y+0.05,z,z+0.09,0.015,m,{ bs:b, bt:b })); L_(-0.88,0.45,zr+0.06,'glowN',-9); L_(0.88,0.45,zr+0.06,'glowN',9); f.push(...tube([0,-1.50,zr+0.08],[0,-1.50,zr+0.08+(1-t)*0.30],0.022,'steel',0.4)); if(t<0.5) L_(0,-1.50,zr+0.08+(1-t)*0.30,'glow',1); return f; } });
  // ==== cleats on dark pads: one ahead on the deck, the others on the teak of her rail ====
  at('hull','trim'); const pad_=(x,y,z)=>add(cbox(x-0.055,x+0.055,y-0.16,y+0.16,z,z+0.012,0.03,'iron',{ bs:0, bt:-1.4, db:0.03 })); pad_(0,3.94,ZD(3.94)); cleat('bow',0,3.94,ZD(3.94)+0.012); for(const s of S2) for(const [id,y] of [['spring_',-0.9],['quarter_',-3.98]]){ const x=s*(half(y,SHEER(y))-0.05), z=SHEER(y)+0.05; pad_(x,y,z); cleat(id+(s<0?'port':'star'),x,y,z+0.012); }
  for(const s of S2){ add(onSkin(s,-4.2,3.3,(y)=>SHEER(y)-0.12,(y)=>SHEER(y)-0.05,0.035,'accent',0.4,-0.10)); add(port(s,2.0,2.7,0.94,1.10,'win',0,{ k:0.05, frame:0 })); }
  // lamps: the roof carries the running lights, so their places are those of the roof raised; the stern light is let into her stern
  for(const [id,k,p,d] of [['nav_port','port',[-0.88,0.45,ZR+0.105],[-1,0,0]],['nav_star','star',[0.88,0.45,ZR+0.105],[1,0,0]],['nav_mast','mast',[0,-1.50,ZR+0.425],[0,1,0]]]) LAMPS.push({ id, kind:k, x:p[0], y:p[1], z:p[2], dir:d, lv:'top', colour:LAMP_COL[k], reach:LAMP_R[k], part:'roof' });
  at('hull','trim'); add(pY([],-1,-4.405,-0.13,0.13,0.645,0.765,'iron',0,0.02)); add(pY([],-1,-4.410,-0.09,0.09,0.670,0.740,'glow',1,0.03)); LAMPS.push({ id:'nav_stern', kind:'stern', x:0, y:-4.41, z:0.705, dir:[0,-1,0], lv:'hull', colour:LAMP_COL.stern, reach:LAMP_R.stern, part:null });
  for(const s of S2) for(const y of [-1.75,-0.5]) lamp('foot_'+(s<0?'port':'star')+(y<-1?1:2),'step',[s*0.555,y,SOLE+0.16],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.4], reach:1.0 });
  // where one walks
  AREAS.push({ id:'cockpit', cut:'cockpit', z:SOLE, poly:[[-0.26,-3.47],[0.42,-3.47],[0.42,-3.08],[0.17,-3.08],[0.17,-2.95],[-0.17,-2.95],[-0.17,-3.08],[-0.26,-3.08]], note:'the open well aft' },{ id:'aisle', cut:'cabin', z:SOLE, headroom:1.9, poly:[[-0.17,-3.02],[0.17,-3.02],[0.17,-2.14],[0.27,-2.14],[0.27,0.16],[0.05,0.16],[0.05,0.80],[-0.05,0.80],[-0.05,0.16],[-0.27,0.16],[-0.27,-2.14],[-0.17,-2.14]], note:'between the seats, up to the wheel' },{ id:'platform', cut:'cockpit', z:ZP, poly:rect(-0.20,-4.14,0.82,-3.76), note:'the stern platform' },{ id:'stern_step', cut:'cockpit', kind:'stair', ramp:{ axis:'y', a0:-3.60, a1:-3.80, z0:SOLE, z1:ZP }, zMid:q3((SOLE+ZP)/2), cutLo:'cockpit', cutHi:'cockpit', poly:rect(-0.20,-3.88,0.40,-3.40), note:'one step up to the platform' },{ id:'foredeck', cut:'deck', z:q3(ZD(2.6)), poly:[[-0.55,2.28],[0.55,2.28],[0.46,3.2],[0.2,3.6],[-0.2,3.6],[-0.46,3.2]], note:'the foredeck: reached from a wharf or a yacht’s deck, not from the cabin' });
  ACTS.push({ id:'board_platform', action:'board', label:'Stern platform', prompt:'Step across', at:[0,-4.4,ZP] },{ id:'board_bow', action:'board', label:'Bow', prompt:'Step ashore', at:[0,4.0,1.35] });
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
