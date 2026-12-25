/* TENDER, COVERED LAUNCH, 8.8 M: the 78 m yacht's own. A small soft sister of her: a long dark hull with a clean bow, facing seats for ten, the wheel
   ahead, a low swept screen that dies away along her sides, and a thin roof on four slim posts with the air let in under it. For the garage the
   roof sinks 0.60 m on its posts and the screen folds down.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keel's bottom. */
(function (root) {
  'use strict';
  const L=8.8, UL=8.30, BEAM=2.76, DWL=0.50, ZT=1.56, PX=32, W=400, H=360, cx=200, cy=206;
  const TAB=[[0,0.62,1.06,1.18,1.14,0.10],[0.22,0.66,1.20,1.33,1.36,0.03],[0.5,0.62,1.19,1.34,1.38,0],[0.70,0.42,0.98,1.20,1.31,0.02],[0.86,0.18,0.56,0.84,1.03,0.08],[0.95,0.06,0.22,0.42,0.62,0.18],[1,0.015,0.03,0.05,0.09,0.30]];
  const KNUCK=[[0,0.80],[0.5,0.86],[1,1.10]];
  const HULL={ stem:(z)=>0.50*Math.pow(clamp01((z-0.15)/1.40),0.9), stemFrom:0.62, b:0.35, p1:1.2, rows:[], col:0.8, bow:9, boot:0.05, line:0.05, hdb:0.15 };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-4.4,1.04],[-2.5,1.12],[0,1.24],[2,1.36],[4.4,1.50]];
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'];
  const WEARS={
    'midnight-pearl':{ name:'Midnight and Pearl', hull:'#22365c', boot:'#7c2f28', line:PEARL, shell:PEARL, accent:'#c9b07a', crown:PEARL, teak:TEAKS, cush:'#d9d2c2', cush2:'#3f6480', padg:'#4a5a66', note:'her mother’s own colours' },
    'spruce-cream':{ name:'Spruce and Cream', hull:'#1f4a40', boot:'#5a3428', line:'#d6c5a3', shell:'#d6c5a3', accent:'#b88f45', crown:'#d6c5a3', teak:TEAKS, cush:'#e4dcc8', cush2:'#8a5a34', padg:'#55605a', note:'spruce, cream and leather' },
    'oxblood-ivory':{ name:'Oxblood and Ivory', hull:'#5e2430', boot:'#23303f', line:PEARL, shell:'#cbc6ba', accent:'#c9b07a', crown:'#cbc6ba', teak:TEAKS, cush:'#dcd5c6', cush2:'#7c3b42', padg:'#565a60', note:'oxblood and ivory' },
    'fog-copper':{ name:'Fog and Copper', hull:'#93a5a9', boot:'#33424a', line:'#a9603a', shell:PEARL, accent:'#a9603a', crown:PEARL, teak:TEAKS, cush:'#cfd3cf', cush2:'#a9603a', padg:'#46545c', note:'fog grey with a copper line' },
    'white-seaglass':{ name:'White and Sea Glass', hull:'#dfe5e0', boot:'#2f7f80', line:'#5fa8a2', shell:PEARL, accent:'#5fa8a2', crown:PEARL, teak:TEAKS, cush:'#e2ddd0', cush2:'#5fa8a2', padg:'#4a6268', note:'white and sea glass' },
  };
  const EXTRA_MATS={}, ROCK_={ frames:8, rollA:3.0, pitchA:1.6, heaveA:1.4, period:2.8 };
  const META={ rig:'tenderLaunchIsoRig', sym:'TenderLaunchIso', hull:'tender_launch_88', label:'Covered launch, 8.8 m', kind:'open', sole:0.52, spawn:[0,-3.0,0.52], helm:{ x:0.52, y:0.62, z:1.03 }, rock:ROCK_,
    spec:{ loa:8.8, beam:2.76, draught:0.50, heightRaised:2.89, heightStowed:1.97, seats:12, belongsTo:'superyacht_78' },
    cuts:[['cockpit','the open well aft',[]],['deck','the foredeck',[]],['cabin','under the roof: it lifts off',['top']]],
    craft:{ stow:{ roof:1 }, height:{ up:2.89, stowed:1.97 }, floatsAt:0.50 } };
  //@@BOAT
  const _sheer=curve(sheerTab), S2=[-1,1], ZD=(y)=>SHEER(y)-0.05, SOLE=META.sole, Q={ x:1.02, y0:-3.70, y1:1.30 };
  buildHull({ sternTop:0.74, floor:(y)=>y<-3.72?0.74:ZD(y), cap:'teak', capB:0.7, capW:0.10, inMat:'shell', lines:[[(y)=>SHEER(y)-0.16,-4.2,3.6,1.6]], butts:[] });
  // the deck: a pale shell, teak underfoot aft; the well let down into it
  const HD=planOf((y)=>Math.max(0,half(y,ZD(y))-0.03),-3.70,4.37,20); at('hull','floor'); add(plate(HD,ZD,{ mat:(y)=>['shell',0.3], holes:[[-Q.x,Q.x,Q.y0,Q.y1]] })); add(pZ([],1,0.74,-1.02,1.02,-4.37,Q.y0,'teak',0.2)); for(let i=-3;i<=3;i++) add(pZ([],1,0.745,i*0.26-0.012,i*0.26+0.012,-4.36,Q.y0,'teak',-1.0,0.02));
  add(pZ([],1,SOLE,-Q.x,Q.x,Q.y0,Q.y1,'teak',-0.1)); for(let i=-4;i<=4;i++) add(pZ([],1,SOLE+0.004,i*0.22-0.011,i*0.22+0.011,Q.y0,Q.y1,'teak',-1.1,0.01));
  at('hull','lining'); for(const s of S2) for(let i=0;i<5;i++){ const a=lerp(Q.y0,Q.y1,i/5), b=lerp(Q.y0,Q.y1,(i+1)/5); add(fc([],[[s*Q.x,a,SOLE],[s*Q.x,b,SOLE],[s*Q.x,b,ZD(b)],[s*Q.x,a,ZD(a)]],'shell',-0.6,0,[-s,0,0])); } add(pY([],1,Q.y0,-Q.x,Q.x,SOLE,0.74,'shell',-0.6)); add(pY([],-1,Q.y0,-1.10,1.10,0.74,0.75,'shell',0)); add(pY([],-1,Q.y1,-Q.x,Q.x,SOLE,ZD(Q.y1),'shell',-0.6));
  at('hull','fit'); add(box(-0.45,0.45,Q.y0,Q.y0+0.30,SOLE,SOLE+0.11,'teak',{ bs:-0.7, bt:0.4 }));            // the step down from the platform
  // two long benches that face each other, a table that folds between, the crew's two chairs ahead
  add(bench({ id:'port', x0:-1.0, x1:-0.52, y0:-2.75, y1:0.05, z:SOLE, back:'w', c:'cush2', seats:5, bh:0.34, bt:0.10 })); add(bench({ id:'star', x0:0.52, x1:1.0, y0:-2.75, y1:0.05, z:SOLE, back:'e', c:'cush2', seats:5, bh:0.34, bt:0.10 }));
  add(chair({ id:'helm', x:0.52, y:0.62, z:SOLE, w:0.48, d:0.44, c:'cush', bh:0.42 })); add(chair({ id:'mate', x:-0.52, y:0.62, z:SOLE, w:0.48, d:0.44, c:'cush', bh:0.42 })); add(dash({ x0:0.14, x1:0.96, y:1.02+0.06, z:SOLE, d:0.22, h:0.80, lean:0.16, n:2 })); setWheel({ x:0.52, y:1.04, z:SOLE+0.80 });
  // the foredeck: a sunk seat, a hatch, a low rail, the anchor in its slot
  at('hull','fit'); add(cbox(-0.24,0.24,2.55,2.98,ZD(2.7)-0.03,ZD(2.7)+0.045,0.08,'glas',{ bs:-0.4, bt:0.6 })); at('hull','trim'); for(const s of S2){ const r=[]; for(let i=0;i<=5;i++){ const y=lerp(2.05,3.95,i/5); r.push([s*Math.max(0.05,half(y,ZD(y))-0.13),y,ZD(y)]); } add(rail(r,{ h:0.26, step:0.8, wires:0 })); }
  cleat('bow',0,3.86,ZD(3.86)); for(const s of S2){ cleat('spring_'+(s<0?'port':'star'),s*1.19,-0.9,ZD(-0.9)); cleat('quarter_'+(s<0?'port':'star'),s*1.02,-3.98,0.75); }
  for(const s of S2){ add(onSkin(s,-4.2,3.3,(y)=>SHEER(y)-0.12,(y)=>SHEER(y)-0.05,0.035,'accent',0.4,-0.10)); add(port(s,2.0,2.7,0.94,1.10,'win',0,{ k:0.05, g:0.03 })); }
  // ==== the coaming: a low wall round the well, on the deck; it stays when the roof is lifted off ====
  const CO=0.24, HC=plan({ y0:-2.95, y1:2.02, w:1.13, ra:0.05, rf:1.75, B:arc(7,2.0) }).filter(p=>p[0]>0.001||p[1]>0), CP=HC.filter(p=>p[1]>-2.96&&p[0]>=0).map(p=>[Math.min(p[0],half(p[1],ZD(p[1]))-0.10),p[1]]);
  const inw=(p,d)=>{ const f=sm(0.3,2.0,p[1]); return [Math.max(0,p[0]-d*(1-f*0.6)),p[1]-d*f*1.1]; }, zc=(p)=>ZD(Math.min(p[1],2.0))+CO*sm(-3.0,-2.3,p[1]);
  at('hull','fit'); for(const s of S2) for(let i=1;i<CP.length;i++){ const a=CP[i-1], b=CP[i]; if(Math.abs(a[0]-b[0])+Math.abs(a[1]-b[1])<1e-6) continue; const A1=inw(a,0.03), B1=inw(b,0.03), A2=inw(a,0.10), B2=inw(b,0.10), q=(p,z)=>[s*p[0],p[1],z], w=[s*(b[1]-a[1]),a[0]-b[0],0.15]; add(fc([],[q(a,ZD(a[1])),q(b,ZD(b[1])),q(B1,zc(b)),q(A1,zc(a))],'shell',0,0.01,w)); add(fc([],[q(A1,zc(a)),q(B1,zc(b)),q(B2,zc(b)),q(A2,zc(a))],'shell',0.9,0.01,[0,0,1])); add(fc([],[q(A2,ZD(a[1])-0.02),q(B2,ZD(b[1])-0.02),q(B2,zc(b)),q(A2,zc(a))],'shell',-0.8,0,[-w[0],-w[1],0])); }
  // ==== the screen and the roof: t 1 sinks the one and folds the other for the garage ====
  const DROP=0.60, HR=plan({ y0:-2.72, y1:1.02, w0:0.98, w1:0.90, ra:0.5, rf:0.9, A:flatArc(0.4,4,2.4), B:arc(5,2.4) }), hs=(y)=>0.50*sm(-1.5,1.0,y);
  part({ id:'roof', lv:'top', ro:'roof', pivot:[0,-0.7,2.42], axis:[0,0,1], range:[0,-DROP], note:'the roof and the screen: 0 up, 1 the roof sunk on its posts and the screen folded, for the garage', build:(t)=>{ const d=-DROP*t, zr=2.42+d, f=[], up=1-0.85*t;
      // the screen: low, swept back, and gone by the after seats
      const top=(p)=>{ const h=hs(p[1]), g=sm(-0.2,2.0,p[1]), q=inw(p,0.06); return [Math.max(0,q[0]-0.10*h*(1-g)-0.34*h*g*(p[0]/1.13)),q[1]-g*h*(1.15+t*0.6),zc(p)+h*up]; };
      for(const s of S2) for(let i=1;i<CP.length;i++){ const a=CP[i-1], b=CP[i], n=Math.max(1,Math.ceil(Math.hypot(a[0]-b[0],a[1]-b[1])/0.75)); for(let k=0;k<n;k++){ const P=[lerp(a[0],b[0],k/n),lerp(a[1],b[1],k/n)], Q_=[lerp(a[0],b[0],(k+1)/n),lerp(a[1],b[1],(k+1)/n)]; if(hs(Q_[1])<0.04||(Math.abs(P[0]-Q_[0])+Math.abs(P[1]-Q_[1])<1e-6)) continue; const A=inw(P,0.06), B=inw(Q_,0.06), C=top(Q_), D=top(P), m=(v)=>[s*v[0],v[1],v[2]], a0=[A[0],A[1],zc(P)-0.01], b0=[B[0],B[1],zc(Q_)-0.01]; fc(f,[a0,b0,C,D].map(m),'glas',-1.6,0.02,[s*(Q_[1]-P[1]),P[0]-Q_[0],0.5]); f.push(...tube(m(D),m(C),0.020,'steel',0.9,0.04)); if(k===0&&P[1]>0.9&&P[1]<1.9&&i%2) f.push(...tube(m(a0),m(D),0.016,'steel',0.4,0.04)); } }
      f.push(...tube([0,2.02-0.066,zc([0,2.02])],top([0,2.02]),0.018,'steel',0.4,0.04));
      // four slim posts, raked the way she goes
      const pq=(s,y,yt,x,xt)=>f.push(...beam([s*x,y,zc([1,y])-0.04],[s*xt,lerp(yt,y,0.45*t),zr+0.01],0.045,0.13,'iron',0.6,{ caps:0 })); for(const s of S2){ pq(s,1.02,0.42,1.0,0.86); pq(s,-2.66,-2.18,1.03,0.90); }
      f.push(...loft([[-0.12,0],[0,0.015],[0.015,0.045],[-0.05,0.085]].map(([o,u])=>ringOf(offs(HR,o),zr+u)),[['shell',-0.9],['shell',-0.3],['shell',0.3]])); f.push(...lid(offs(HR,-0.05),zr+0.085,'shell',0.6,{ rise:0.0 })); f.push(...lid(offs(HR,-0.12),zr,'shell',-1.2)); { const HI=offs(HR,-0.20), a=ringOf(offs(HR,-0.17),zr+0.088), b=ringOf(HI,zr+0.090); fc(f,a,'shell',-0.9,0.02,[0,0,1]); fc(f,b,'shell',0.2,0.04,[0,0,1]); }
      const L_=(x,y,z,m,b)=>f.push(...cbox(x-0.05,x+0.05,y-0.05,y+0.05,z,z+0.09,0.015,m,{ bs:b, bt:b })); L_(-0.86,0.55,zr+0.06,'glowN',-9); L_(0.86,0.55,zr+0.06,'glowN',9); f.push(...tube([0,-2.2,zr+0.08],[0,-2.2,zr+0.08+(1-t)*0.30],0.02,'steel',0.4)); if(t<0.5) L_(0,-2.2,zr+0.08+(1-t)*0.30,'glow',1); return f; } });
  // lamps: the roof carries the running lights, so their places are those of the roof raised
  for(const [id,k,p,d] of [['nav_port','port',[-0.86,0.55,2.525],[-1,0,0]],['nav_star','star',[0.86,0.55,2.525],[1,0,0]],['nav_mast','mast',[0,-2.2,2.845],[0,1,0]]]) LAMPS.push({ id, kind:k, x:p[0], y:p[1], z:p[2], dir:d, lv:'top', colour:LAMP_COL[k], reach:LAMP_R[k], part:'roof' });
  lamp('nav_stern','stern',[0,-3.72,0.90],{ lv:'hull', dir:[0,-1,0] }); for(const s of S2) for(const y of [-2.2,-0.5]) lamp('foot_'+(s<0?'port':'star')+(y<-1?1:2),'step',[s*0.515,y,SOLE+0.16],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.4], reach:1.0 });
  // where one walks
  AREAS.push({ id:'cockpit', cut:'cockpit', z:SOLE, poly:rect(-0.74,-3.12,0.74,-2.90), note:'the open well aft' },{ id:'aisle', cut:'cabin', z:SOLE, headroom:1.9, poly:rect(-0.27,-3.0,0.27,0.80), note:'between the benches, up to the wheel' },{ id:'platform', cut:'cockpit', z:0.74, poly:rect(-0.80,-4.14,0.80,-3.66), note:'the stern platform' },{ id:'stern_step', cut:'cockpit', kind:'stair', ramp:{ axis:'y', a0:-3.40, a1:-3.72, z0:SOLE, z1:0.74 }, zMid:q3((SOLE+0.74)/2), cutLo:'cockpit', cutHi:'cockpit', poly:rect(-0.40,-3.86,0.40,-3.04), note:'one step up to the platform' },{ id:'foredeck', cut:'deck', z:q3(ZD(2.6)), poly:[[-0.55,2.28],[0.55,2.28],[0.46,3.2],[0.2,3.6],[-0.2,3.6],[-0.46,3.2]], note:'the foredeck: reached from a wharf or a yacht’s deck, not from the cabin' });
  ACTS.push({ id:'board_platform', action:'board', label:'Stern platform', prompt:'Step across', at:[0,-4.4,0.74] },{ id:'board_bow', action:'board', label:'Bow', prompt:'Step ashore', at:[0,4.0,1.35] });
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
