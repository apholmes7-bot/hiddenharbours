/* Parametric ISO centre-console skiff, 7.0 m, on the hull layout (docs/art/hull-layout-spec.md): hull id
   'console_iso', an OPEN boat. A workboat's open hull: a long strake line, a painted sheer and a cove line, a planked
   sole and foredeck, a plain console standing on the boards with a hinged locker door, a low framed screen and one lever,
   a pedestal seat, a bench across the stern, a canvas awning on four legs. Her offsets, tubs, motor clamp, mooring
   points and sidelights are those of docs/art/rigs/consoleIsoRig.js; the seat is 0.10 m nearer the wheel, so that hands
   reach the rim, and the wheel, on the same hub, is tipped the other way; the awning is 0.38 m higher, so that everybody
   stands under it, and the lantern on it has gone up with it; the wheel is a layer in the same cell.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 244x216, pivot (122,120), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 244, H = 216, cx = 122, cy = 120;
  const ROCK = { frames: 8, rollA: 3.4, pitchA: 1.9, heaveA: 1.3, period: 2.8 };
//@@CORE@@
//@@PAINT@@
  const rockMotion = rockOf(ROCK), P2 = painterOf(W, H, cx, cy, KEY);
//@@TABLES@@
//@@OPEN@@
  const hullOf = (o) => { const M = palette(o).mats; return { paint:M.paint, trim:M.trim, gold:M.gold, bottom:M.bottom, liner:M.liner, sole:M.sole, cons:M.cons, canv:M.canv, wood:M.wood, glas:M.glas, moto:M.moto, blk:M.blk, iron:M.iron, red:flatM(RED,-1), grn:flatM(GRN) }; };
  const TABLES = tablesOf({ ids:Object.keys(SCHEMES), def:DEFAULT_SCHEME, hull:(id)=>hullOf({ scheme:id }), custom:(p)=>hullOf({ paint:p }), room:()=>({}), own:{ paint:['finish','paint'], trim:['finish','paint'], liner:['finish','paint'], cons:['finish','paint'], canv:['finish','paint'], sole:['finish','wood'], wood:['finish','wood'] },
    over:{ sole:'sole', hull:'paint' }, wood:false, skip:['dweed'], W, H, pivot:{ x:cx, y:cy }, KEY,
    notes:{ dmuck:'bait and muck trodden into the boards: where the tubs stand and behind the seat', hscum:'the scum line along her side at the waterline', scuff:'the paint rubbed off where she lies against the wharf' } });

  // ---- today's numbers ----
  const L = 7.0, TH = 0.045, DECK = 0.28, DWL = 0.21, FORE_U = 0.80, NSEG = 28;
  const T = [[0.92,0.74,0.66,0.06],[1.05,0.84,0.64,0.01],[1.12,0.90,0.63,0.00],[1.15,0.92,0.62,0.00],[1.13,0.89,0.62,0.00],[1.06,0.80,0.64,0.02],[0.90,0.62,0.68,0.07],[0.62,0.34,0.74,0.16],[0.07,0.03,0.82,0.30]];
  function station(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, A=T[i], B=T[i+1]; return { ws:lerp(A[0],B[0],t), wb:lerp(A[1],B[1],t), dep:lerp(A[2],B[2],t), kz:lerp(A[3],B[3],t), y:-L/2+u*L }; }
  // the same offsets, faired
  function fair(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)], q=(k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t);
    return { ws:Math.min(1.15,q(0)), wb:Math.min(0.92,q(1)), dep:q(2), kz:Math.max(0,q(3)), y:-L/2+u*L }; }
  const uY=(y)=>clamp01((y+L/2)/L), sheer=(u)=>{ const s=fair(u); return s.kz+s.dep; };
  const skin=(side,u,f,o)=>{ const s=fair(u); return [side*Math.max(0.012,lerp(s.wb,s.ws,f)+(o||0)), s.y, s.kz+s.dep*f]; };
  const inAt=(u,z)=>{ const s=fair(u); return lerp(s.wb-TH*0.6,s.ws-TH,clamp01((z-s.kz)/(s.dep-0.02))); }, half=(y)=>inAt(uY(y),DECK);
  const HULL_ID='console_iso', Y0=-L/2;
  const MOUNT={ x:0, y:-L/2-0.03, z:T[0][3]+T[0][2] }, HELM={ x:0, y:-0.76, z:0.68 }, WHEEL_HUB={ x:0, y:-0.31, z:0.95 }, PILOT={ x:0, y:-0.55, z:DECK };
  const PAINTER=(()=>{ const s=station(0.988); return { x:0, y:s.y-0.05, z:s.kz+s.dep*0.42 }; })(), STERN_EYE={ x:0, y:-L/2+0.02, z:T[0][3]+T[0][2]*0.35 };
  const TUBS=[{x:-0.48,y:-1.95,z:DECK},{x:0.48,y:-1.95,z:DECK},{x:0,y:1.30,z:DECK}];
  const NAV={ sideU:0.80, inset:0.08, rise:0.05, white:{ x:0, y:-1.02 }, ridgeZ:2.415, pole:0.22, poleHalf:0.018, foot:0.18 };
  const navLens=(kind,side)=>{ if(kind==='white') return [NAV.white.x,NAV.white.y,NAV.ridgeZ+NAV.pole+NAV.foot]; const s=station(NAV.sideU); return [side*(s.ws-NAV.inset),s.y,s.kz+s.dep+NAV.rise]; };
  const BOW_CLEAT=[0,3.10,station(0.94).kz+station(0.94).dep+0.033], QUARTER=(()=>{ const s=station(0.11); return [s.ws-TH*1.5,s.y,s.kz+s.dep+0.035]; })();
  const SEAT_Y=-0.76, BENCH_Y=-3.10, COOL={ y:0.82, hx:0.32, hy:0.18, h:0.42 };

  const pen=penOf(), F=pen.F, WF=[], LAMPS=[], seam=seamOf(pen);
  (function build(){
    // ---- her side: bottom paint to a level line, white topsides with a strake line, the cove line, the painted sheer ----
    const lv=(u)=>clamp01((0.15-fair(u).kz)/fair(u).dep), hT=0.7;
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, out=[side,0.1,-0.1], q=(f0,f1,o0,o1,m,b,db)=>pen.face([skin(side,u0,f0,o0),skin(side,u1,f0,o0),skin(side,u1,f1,o1),skin(side,u0,f1,o1)],m,b,db||0,out);
      pen.at('hull','shell'); q(0,0.79,0,0,'paint',hT);
      if(lv(u0)+lv(u1)>0.01) pen.face([skin(side,u0,0,0.003),skin(side,u1,0,0.003),skin(side,u1,lv(u1),0.003),skin(side,u0,lv(u0),0.003)],'bottom',0.2,0.004,out);
      q(0.50,0.61,0.006,0.006,'paint',hT-0.98,0.006);
      q(0.79,0.86,0.002,0.002,'gold',0.3,0.004); pen.at('hull','trim'); q(0.86,1,0.002,0.002,'trim',0.3,0.004);
      { const a=(u,o,z)=>{ const p=skin(side,u,0.95,o); return [p[0],p[1],p[2]+z]; }; pen.face([a(u0,0.030,-0.028),a(u1,0.030,-0.028),a(u1,0.030,0.020),a(u0,0.030,0.020)],'moto',-1.2,0.012,out); }   // the rubbing strake
      pen.at('hull','shell'); pen.face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'bottom',-1.0,0,[0,0,-1]);
      // inside: the painted liner, a stringer line along it
      pen.at('hull','lining'); const I=(u,z,o)=>[side*Math.max(0.01,inAt(u,z)-(o||0)),Math.max(fair(u).y,Y0+0.010),z], zt=(u)=>sheer(u)-0.02, inn=[-side,0,0.2];
      if(u1<=FORE_U+0.02){ const zm=(u)=>lerp(DECK,zt(u),0.52); pen.face([I(u0,DECK),I(u1,DECK),I(u1,zt(u1)),I(u0,zt(u0))],'liner',-0.9,0,inn); pen.face([I(u0,zm(u0)-0.016,0.006),I(u1,zm(u1)-0.016,0.006),I(u1,zm(u1)+0.016,0.006),I(u0,zm(u0)+0.016,0.006)],'liner',-2,0.006,inn); }
      // the rail
      pen.at('hull','trim'); const cp=(u,a)=>{ const p=skin(side,u,1); return [side*Math.max(0,Math.abs(p[0])+a),p[1],p[2]+0.012]; };
      pen.face([cp(u0,0.030),cp(u1,0.030),cp(u1,-0.075),cp(u0,-0.075)],'trim',0.7,0.02,[0,0,1]); }
    // ---- the sole: long boards, a margin board against the liner, darker under the awning ----
    pen.at('main_deck','floor'); const yF=station(FORE_U).y, N=18, ys=[]; for(let i=0;i<=N;i++) ys.push(lerp(Y0+0.010,yF,i/N));
    const strip=(ya,yb,ia,ib,mat,b,z,db)=>pen.face([[-ia,ya,z],[ia,ya,z],[ib,yb,z],[-ib,yb,z]],mat,b,db,[0,0,1]);
    for(let i=0;i<N;i++) strip(ys[i],ys[i+1],half(ys[i])+0.003,half(ys[i+1])+0.003,'sole',0,DECK,0);
    const SH=[-0.68,0.36,-1.18,0.62];                                                          // the awning's shade, thrown down the light
    { let y=SH[2]; while(y<SH[3]-1e-6){ const y1=Math.min(SH[3],y+0.3), m=(v)=>Math.max(SH[0],-half(v)+0.01); pen.face([[m(y),y,DECK+0.002],[SH[1],y,DECK+0.002],[SH[1],y1,DECK+0.002],[m(y1),y1,DECK+0.002]],'sole',-0.98,0.003,[0,0,1]); y=y1; } }
    for(let x=-0.90;x<=0.91;x+=0.18) for(let i=0;i<N;i++) if(Math.min(half(ys[i]),half(ys[i+1]))>Math.abs(x)+0.05) seam(x,ys[i],x,ys[i+1],DECK+0.003,0.034,'sole',-1.6,0.006);
    lidOf(pen,seam,-0.27,0.27,-2.18,-1.56,DECK,'sole',0.6,-2.4,'moto');
    // ---- the transom, its motor board and its inner panel; the stem ----
    pen.at('hull','shell'); const tp=(s,f)=>skin(s,0,f), sf=lv(0);
    for(const [f0,f1,m,b] of [[0,0.79,'paint',-0.1],[0.79,0.86,'gold',0],[0.86,1,'trim',-0.1]]) pen.face([tp(-1,f0),tp(1,f0),tp(1,f1),tp(-1,f1)],m,b,0.005,[0,-1,0]);
    pen.face([tp(-1,0),tp(1,0),tp(1,sf),tp(-1,sf)],'bottom',-0.3,0.008,[0,-1,0]);
    { const z=(f)=>fair(0).kz+fair(0).dep*f; for(const f of [0.56]) pen.face([[-tp(1,f)[0]+0.02,Y0-0.004,z(f)-0.014],[tp(1,f)[0]-0.02,Y0-0.004,z(f)-0.014],[tp(1,f)[0]-0.02,Y0-0.004,z(f)+0.016],[-tp(1,f)[0]+0.02,Y0-0.004,z(f)+0.016]],'paint',-1.1,0.008,[0,-1,0]); }
    pen.at('hull','lining'); { const y=Y0+0.010, z1=sheer(0)-0.02, a=inAt(0,DECK)-0.004, b=inAt(0,z1)-0.004; pen.face([[-a,y,DECK],[a,y,DECK],[b,y,z1],[-b,y,z1]],'liner',-0.8,0,[0,1,0]); }
    pen.at('hull','trim'); pen.span(-tp(1,1)[0]+0.01,tp(1,1)[0]-0.01,Y0-0.012,Y0+0.06,sheer(0),sheer(0)+0.014,'trim',0.6,0.022);
    pen.at('hull','fit'); { const zt=sheer(0); pen.span(-0.18,0.18,Y0-0.045,Y0,zt-0.38,zt+0.018,'wood',0.2,0.02); pen.span(-0.18,0.18,Y0+0.010,Y0+0.075,zt-0.02,zt+0.020,'wood',0.6,0.024); for(const x of [-0.12,0.12]) pen.block([x,Y0-0.05,zt-0.28],[0.02,0.01,0.02],'moto',-1.6,0.03); }
    pen.block([0,PAINTER.y+0.055,PAINTER.z],[0.034,0.022,0.030],'moto',-0.8,0.04);                              // the towing eye on her stem
    pen.block([STERN_EYE.x,Y0-0.018,STERN_EYE.z],[0.040,0.018,0.026],'moto',-0.6,0.03);
    // ---- the foredeck: planked, flush at the rail, its bulkhead with a locker door, the hatch to the anchor ----
    const fz=(u)=>sheer(u)-0.012, fw=(u)=>Math.max(0.02,fair(u).ws-0.075), FN=8, fu=(i)=>FORE_U+0.188*i/FN;
    pen.at('foredeck','floor'); for(let i=0;i<FN;i++){ const a=fu(i), b=fu(i+1); pen.face([[-fw(a),fair(a).y,fz(a)],[fw(a),fair(a).y,fz(a)],[fw(b),fair(b).y,fz(b)],[-fw(b),fair(b).y,fz(b)]],'wood',0.4,0,[0,0,1]);
      for(const x of [-0.54,-0.36,-0.18,0.18,0.36,0.54]) if(fw(b)>Math.abs(x)+0.04) seam(x,fair(a).y,x,fair(b).y,fz(a)+0.003,0.034,'wood',-1.0,0.006,fz(b)+0.003);
      }
    pen.at('foredeck','fit'); { const y0=yF+0.17, y1=yF+0.60, hx=0.24, u0=uY(y0), u1=uY(y1), z=(u)=>fz(u)+0.012; pen.face([[-hx,y0,z(u0)],[hx,y0,z(u0)],[hx,y1,z(u1)],[-hx,y1,z(u1)]],'wood',1.0,0.02,[0,0,1]);
      for(const [a,b,c,d] of [[-hx,y0,hx,y0],[hx,y0,hx,y1],[hx,y1,-hx,y1],[-hx,y1,-hx,y0]]) seam(a,b,c,d,z(uY(b))+0.003,0.034,'wood',-2.4,0.026,z(uY(d))+0.003); pen.block([0,y0+0.10,z(u0)+0.012],[0.05,0.024,0.012],'moto',-0.6,0.03); }
    pen.at('main_deck','wall'); { const y=yF, zt=fz(FORE_U), xt=fw(FORE_U), xb=half(y); pen.face([[-xb,y,DECK],[xb,y,DECK],[xt,y,zt],[-xt,y,zt]],'liner',-1.2,0,[0,-1,0]);
      const D=(x0,x1,z0,z1,b,db)=>pen.face([[x0,y-0.006,z0],[x1,y-0.006,z0],[x1,y-0.006,z1],[x0,y-0.006,z1]],'liner',b,db,[0,-1,0]); D(-0.21,0.21,DECK+0.07,zt-0.10,-2.6,0.01); D(-0.18,0.18,DECK+0.10,zt-0.13,-0.6,0.016);
      for(const z of [DECK+0.17,zt-0.20]) pen.block([-0.19,y-0.018,z],[0.030,0.012,0.022],'moto',-0.6,0.03); pen.block([0.14,y-0.018,(DECK+zt)/2],[0.020,0.012,0.028],'moto',0.2,0.03);
      pen.at('hull','trim'); pen.span(-xt,xt,y-0.012,y+0.055,zt-0.035,zt+0.012,'trim',0.6,0.02); }
    // cleats: one on the foredeck, one on each quarter
    const cleat=(x,y,z,ax)=>{ pen.block([x,y,z-0.018],ax?[0.022,0.045,0.022]:[0.045,0.022,0.022],'moto',-1.2,0.03); pen.block([x,y,z+0.012],ax?[0.022,0.100,0.014]:[0.100,0.022,0.014],'moto',0.4,0.035); };
    pen.at('foredeck','fit'); cleat(...BOW_CLEAT,1); pen.at('hull','fit'); for(const s of [-1,1]) cleat(s*QUARTER[0],QUARTER[1],QUARTER[2],1);
    // rod holders let into the rail, two a side
    for(const s of [-1,1]) for(const u of [0.17,0.25]){ const st=fair(u), x=s*(st.ws-TH*0.7), z=st.kz+st.dep; pen.block([x,st.y,z+0.018],[0.050,0.050,0.010],'moto',0.8,0.04); pen.block([x,st.y,z+0.030],[0.026,0.026,0.004],'moto',-3,0.05); }

    // ---- the console: a plain box on the boards, its corners square to the wheel ----
    pen.at('main_deck','fit');
    { const X0=0.34, XT=0.30, A0=-0.25, B0=0.55, BT=0.40, ZF=1.16, ZA=1.20, C=(x,y,z)=>[x,y,z], c='cons', k=(z)=>(z-DECK)/(ZA-DECK), xs=(z)=>lerp(X0,XT,k(z)), yb=(z)=>lerp(B0,BT,k(z)*1.05);
      pen.face([C(-X0,B0,DECK),C(X0,B0,DECK),C(XT,BT,ZF),C(-XT,BT,ZF)],c,0.2,0,[0,1,0.2]); pen.face([C(-X0,A0,DECK),C(X0,A0,DECK),C(XT,A0,ZA),C(-XT,A0,ZA)],c,0,0,[0,-1,0]);
      for(const s of [-1,1]){ pen.face([C(s*X0,A0,DECK),C(s*X0,B0,DECK),C(s*XT,BT,ZF),C(s*XT,A0,ZA)],c,0,0,[s,0,0]);
        const st=(z0,z1,m,b)=>pen.face([C(s*(xs(z0)+0.004),A0+0.004,z0),C(s*(xs(z0)+0.004),yb(z0)-0.004,z0),C(s*(xs(z1)+0.004),yb(z1)-0.004,z1),C(s*(xs(z1)+0.004),A0+0.004,z1)],m,b,0.012,[s,0,0]); st(0.84,0.91,'trim',0.2); st(DECK,DECK+0.05,c,-1.4); }
      pen.face([C(-xs(0.84),yb(0.84)+0.004,0.84),C(xs(0.84),yb(0.84)+0.004,0.84),C(xs(0.91),yb(0.91)+0.004,0.91),C(-xs(0.91),yb(0.91)+0.004,0.91)],'trim',0.2,0.012,[0,1,0.2]);
      pen.face([C(-XT,A0,ZA),C(XT,A0,ZA),C(XT,BT,ZF),C(-XT,BT,ZF)],c,0.6,0,[0,0,1]);
      // the dash: a dark panel let into the top, two round gauges and a row of switches
      pen.face([C(-0.25,A0+0.05,ZA+0.003),C(0.17,A0+0.05,ZA+0.003),C(0.17,0.14,ZA-0.012),C(-0.25,0.14,ZA-0.012)],'moto',-1.2,0.012,[0,0,1]);
      for(const x of [-0.17,0.0]) pen.ring([x,0.03,ZA+0.006],[1,0,0],[0,1,0],0,0.052,8,'glas',2.4,0.02,[0,0,1]); pen.face([C(-0.20,A0+0.08,ZA+0.006),C(0.10,A0+0.08,ZA+0.006),C(0.10,A0+0.115,ZA+0.006),C(-0.20,A0+0.115,ZA+0.006)],'moto',2.4,0.02,[0,0,1]);
      // the locker door in the after face, on two hinges, shut with a turn-button
      const D=(x0,x1,z0,z1,b,db)=>pen.face([C(x0,A0-0.006,z0),C(x1,A0-0.006,z0),C(x1,A0-0.006,z1),C(x0,A0-0.006,z1)],c,b,db,[0,-1,0]); D(-0.23,0.23,0.36,0.80,-2.0,0.012); D(-0.20,0.20,0.39,0.77,-0.1,0.018);
      for(const z of [0.46,0.70]) pen.block([-0.21,A0-0.016,z],[0.030,0.012,0.022],'moto',-0.4,0.03); pen.block([0.155,A0-0.016,0.58],[0.022,0.012,0.022],'moto',0.6,0.03);
      // the low screen in its frame, a grab rail across its head
      const G=(x,t)=>[x*lerp(0.27,0.225,t)/0.27,lerp(BT+0.005,0.26,t),lerp(ZF+0.005,1.44,t)]; pen.face([G(-0.27,0),G(0.27,0),G(0.27,1),G(-0.27,1)],'glas',0.9,0.012,[0,1,0.3]); pen.face([G(-0.27,0),G(0.27,0),G(0.27,1),G(-0.27,1)].map((p)=>[p[0],p[1]-0.02,p[2]]),'glas',0.9,0.012,[0,-1,-0.3]);
      for(const s of [-1,1]) pen.bar(G(s*0.27,0),G(s*0.27,1),0.017,'moto',0,0.02); pen.bar(G(-0.29,1.03),G(0.29,1.03),0.024,'moto',0.8,0.02);
      // the column the wheel hangs on, and the one lever on the starboard side
      pen.block([0,A0-0.028,0.90],[0.050,0.028,0.090],'moto',-0.6,0.01);
      pen.block([0.245,0.06,1.215],[0.052,0.095,0.045],'moto',-1.4,0.02); pen.bar([0.245,0.05,1.25],[0.245,-0.055,1.40],0.022,'moto',0.8,0.03); pen.block([0.245,-0.066,1.412],[0.034,0.030,0.030],'moto',-2,0.04);
      pen.bar([-X0-0.012,-0.12,0.99],[-X0-0.012,0.30,0.99],0.020,'moto',0.8,0.02); }
    // ---- the helm seat on its box (its back 0.10 m nearer the wheel than today, its front edge where it was), the cooler seat before the console, the bench across the stern ----
    const seat=(y,hx,hy,z0,z1,bx,back)=>{ pen.span(-bx,bx,y-hy+0.03,y+hy-0.03,z0,z1-0.05,'cons',-0.2,0); pen.span(-hx,hx,y-hy,y+hy,z1-0.05,z1,'wood',0.6,0); seam(-hx+0.02,y,hx-0.02,y,z1+0.003,0.030,'wood',-1.0,0.008); if(back){ for(const s of [-1,1]) pen.bar([s*(hx-0.07),y-hy+0.02,z1-0.02],[s*(hx-0.07),y-hy-0.02,z1+0.26],0.022,'moto',0,0); pen.span(-hx+0.01,hx-0.01,y-hy-0.045,y-hy+0.005,z1+0.10,z1+0.28,'wood',0.2,0.01); } };
    seat(SEAT_Y-0.05,0.30,0.135,DECK,0.68,0.24,true); seat(BENCH_Y,0.70,0.155,DECK,0.607,0.62,false);
    { const C=COOL, t=DECK+C.h; pen.span(-C.hx,C.hx,C.y-C.hy,C.y+C.hy,DECK,t-0.045,'canv',-0.2,0); pen.span(-C.hx-0.014,C.hx+0.014,C.y-C.hy-0.014,C.y+C.hy+0.014,t-0.045,t,'liner',0.4,0); for(const s of [-1,1]) pen.block([s*C.hx*0.55,C.y+C.hy+0.018,t-0.07],[0.026,0.010,0.028],'moto',0.6,0.02); for(const s of [-1,1]) pen.bar([s*(C.hx+0.018),C.y-0.08,t-0.13],[s*(C.hx+0.018),C.y+0.08,t-0.13],0.018,'moto',0.6,0.02); }
    // ---- the awning: four legs, two hoops, canvas with its seams and a short valance ----
    pen.at('rigging','fit');
    for(const s of [-1,1]) for(const [ya,yt] of [[-0.88,-0.94],[0.50,0.56]]){ pen.bar([s*0.44,ya,DECK],[s*0.385,yt,2.28],0.026,'moto',0.8,0); pen.block([s*0.44,ya,DECK+0.012],[0.055,0.055,0.012],'moto',-0.6,0.01); }
    pen.at('rigging','roof');
    { const Ya=-1.12, Yf=0.70, X=0.52, XM=0.29, ZE=2.26, ZM=2.365, ZR=2.415, ZS=ZE-0.045, c='canv', up=[0,0,1];
      for(const [xa,za,xb,zb,b] of [[-X,ZE,-XM,ZM,0.3],[-XM,ZM,0,ZR,0.5],[0,ZR,XM,ZM,0.3],[XM,ZM,X,ZE,0.1]]){ pen.face([[xa,Ya,za],[xb,Ya,zb],[xb,Yf,zb],[xa,Yf,za]],c,b,0,up); pen.face([[xa,Ya,za-0.02],[xb,Ya,zb-0.02],[xb,Yf,zb-0.02],[xa,Yf,za-0.02]],c,-1.4,0,[0,0,-1]);
        for(const y of [Ya+0.10,-0.52,0.10,Yf-0.10]) pen.face([[xa,y-0.017,za+0.003],[xb,y-0.017,zb+0.003],[xb,y+0.017,zb+0.003],[xa,y+0.017,za+0.003]],c,b-1,0.01,up); }
      for(const [y,n] of [[Ya,-1],[Yf,1]]) pen.face([[-X,y,ZS],[X,y,ZS],[X,y,ZE],[XM,y,ZM],[0,y,ZR],[-XM,y,ZM],[-X,y,ZE]],c,-0.5,0.004,[0,n,0]);
      for(const s of [-1,1]) pen.face([[s*X,Ya,ZS],[s*X,Yf,ZS],[s*X,Yf,ZE],[s*X,Ya,ZE]],c,-0.4,0.004,[s,0,0]); }
    // ---- her lamps ----
    pen.at('hull','fit'); for(const s of [-1,1]) sidelight(pen,LAMPS,s,navLens('side',s),sheer(NAV.sideU),'wood','moto','a dark hood on a wooden block screwed to the inside of the rail');
    pen.at('rigging','fit'); lantern(pen,LAMPS,navLens('white'),NAV.ridgeZ,'moto','moto','paint','a pole stepped in a plate on the ridge of the awning, over its after hoop');
  })();
  (function wear(){ const dirt=dirtOf(WF,(y)=>half(y)-0.03), mark=markOf(WF,skin,NSEG), z=DECK+0.004;
    dirt('dmuck',-0.90,-0.36,-2.45,-1.42,0.18,z,0,0.005); dirt('dmuck',0.36,0.90,-2.30,-1.45,0.18,z,0,0.005); dirt('dmuck',-0.36,0.18,1.02,1.75,0.18,z,0,0.005); dirt('dmuck',0.54,0.90,-0.65,0.20,0.18,z,0,0.005);
    for(const s of [-1,1]){ mark(s,'hscum',s<0?0.06:0.16,s<0?0.44:0.60,0,0.40,0.7,0.005,scumAt(0.52,0.94)); for(let k=0;k<3;k++){ mark(s,'scuff',s<0?0.30:0.36,s<0?0.46:0.50,0.60,0.79,0.7,0,rubAt(k)); mark(s,'scuff',s<0?0.62:0.70,s<0?0.76:0.84,0.34,0.53,0.7,0,rubAt(k)); } }
    mark(-1,'hscum',0.52,0.70,0,0.40,0.7,0.005,scumAt(0.52,0.94)); })();

  // ==== the hull layout: an open boat ====
  function faceList(state){ const w=state && state.wear!=null && state.wear!==false; return w ? F.concat(WF) : F.slice(); }
  const interiorFaces=()=>[], doorFaces=()=>[], partFaces=(id)=>id==='lamps'?F.filter((f)=>f.lamp):id==='awning'?F.filter((f)=>f.lv===LV.rigging):[], COCKPIT_Z=DECK;
  const fitCheck=(tol)=>({ tol:tol==null?0.01:tol, faces:0, outside:0, worst:0, note:'an open boat: no room faces to check' });
  const CUTAWAY={ ghost:{ deck:[], cockpit:['rigging'] }, gate:{ deck:[], cockpit:['rigging'] }, shows:{ deck:null, cockpit:null }, note:'gate lists are complete lift sets in the ghost’s vocabulary (whole levels). cockpit lifts the awning, its legs and the lantern on it; deck lifts nothing.' };
  const { render, renderCut }=layoutOf({ painter:P2, CUTAWAY, faceList, doorFaces, interiorFaces, matsFor:TABLES.matsFor });
  const lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.on }));
  function geometry(){ return { schema:'hidden-harbours/hull-geometry@1', rig:'consoleIsoRig.js', exportSymbol:'ConsoleIso', hull:HULL_ID, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
    levels:[{ id:'main_deck', deck:'sole', sole:COCKPIT_Z, ceil:null, kind:'open', soleZ:COCKPIT_Z, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'an open boat; the awning over the console is canvas, its valance '+q3(2.215-DECK)+' m over the sole' } }],
    cutaway:JSON.parse(JSON.stringify(CUTAWAY)), lamps:lampRows(),
    parts:[{ id:'wheel', group:'layer', mount:v3([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), note:'the wheel is its own layer in her cell (renderWheel, wheelFaces), on the console’s after face' },{ id:'motor', group:'layer', mount:v3([MOUNT.x,MOUNT.y,MOUNT.z]), note:'the outboard is another rig’s layer, clamped to the motor board' },{ id:'awning', group:'level', note:'the awning and its legs are the level rigging: cut key cockpit lifts them' }], states:{} }; }
  function walk(){ const R=WALK.radius, Z=COCKPIT_Z, on=(x,y)=>({ x:q3(x), y:q3(y), z:Z }), sh=sheer(0.5), ys=[-2.71,-2.4,-2.0,-1.5,-1.0,-0.5,0,0.5,1.0,1.4,1.72];
    const holes=[rect(-0.44-0.05-R,-1.10-R,0.44+0.05+R,-0.82+R),rect(-0.352-R,-0.25-R,0.352+R,1.014+R)].map((h)=>h); holes[0]=grow(-0.30,-0.99,0.30,-0.675); holes[1]=grow(-0.358,-0.25,0.358,0.55); holes.push(grow(-0.338,0.55,0.338,1.014));
    const legs=[]; for(const s of [-1,1]) for(const y of [-0.89,0.51]) legs.push(grow(s*0.44-0.026,y-0.03,s*0.44+0.026,y+0.03));
    const all=holes.concat(legs), sole={ id:'cockpit', cut:'cockpit', z:Z, poly:solePoly(half,ys), holes:all, note:'the sole from the stern bench to the foredeck, one floor all round the console. The boots’ centre point is held 0.15 m inside the liner; the shoulders pass over the rail, '+q3(sh-Z)+' m up. Beside the console and its awning legs a man goes through with little to spare.' };
    const helmX={ id:'helm_stand', of:'area', z:Z, reason:'the standing room at the wheel, '+q3(-0.25-(-0.675))+' m between the seat and the console: narrower than the walker’s 0.46 m. The helm is taken from beside the seat (interact helm); the pilot stands here (anchors.pilot).' };
    return { schema:'hidden-harbours/hull-walk@1', rig:'consoleIsoRig.js', exportSymbol:'ConsoleIso', hull:HULL_ID, label:'Console skiff', kind:'open', units:'metres', frame:FRAME, loa_m:L, beam_m:2.3, draught_m:DWL, DWL, cockpitZ:Z,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(on(0,-1.75),{ area:'cockpit' }), areas:[sole] }, house:null,
      anchors:{ helm:xyz([PILOT.x,PILOT.y,PILOT.z]), helmSeat:xyz([HELM.x,HELM.y,HELM.z]), wheel:xyz([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), pilot:xyz([PILOT.x,PILOT.y,PILOT.z]), seats:[Object.assign({ id:'helm_seat' },xyz([0,SEAT_Y,0.68])),Object.assign({ id:'cooler_seat' },xyz([0,COOL.y,DECK+COOL.h])),Object.assign({ id:'stern_bench' },xyz([0,BENCH_Y,0.607]))],
        tubs:TUBS.map((t)=>xyz([t.x,t.y,t.z])), painter:xyz([PAINTER.x,PAINTER.y,PAINTER.z]), sternEye:xyz([STERN_EYE.x,STERN_EYE.y,STERN_EYE.z]), driveMounts:[xyz([MOUNT.x,MOUNT.y,MOUNT.z])], nav:{ port:xyz(navLens('side',-1)), star:xyz(navLens('side',1)), mast:xyz(navLens('white')) } },
      interact:[{ id:'helm', action:'enter_helm', label:'Helm', prompt:'Take the wheel', at:xyz([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), reach:on(0,-1.36), area:'cockpit', seat:xyz([HELM.x,HELM.y,HELM.z]), stand:xyz([PILOT.x,PILOT.y,PILOT.z]) },
        { id:'console_locker', action:'open_locker', label:'Locker', prompt:'Open the locker', at:xyz([0,-0.26,0.58]), reach:on(0,-1.36), area:'cockpit', note:'the hinged door in the console’s after face' },
        { id:'seat_cooler', action:'enter_ride', label:'Cooler seat', prompt:'Ride', at:xyz([0,COOL.y,DECK+COOL.h]), reach:on(0,1.28), area:'cockpit', waitsOn:['sit'] },
        { id:'seat_stern_bench', action:'enter_ride', label:'Stern bench', prompt:'Ride', at:xyz([0,BENCH_Y,0.607]), reach:on(0,-2.69), area:'cockpit', waitsOn:['sit'] },
        { id:'bow_line', action:'work_line', label:'Bow line', prompt:'Take the bow line', at:xyz(BOW_CLEAT), reach:on(0,1.70), area:'cockpit' }],
      cleats:[{ id:'bow_1', type:'cleat', pos:v3(BOW_CLEAT), note:'on the foredeck, centreline' },{ id:'quarter_port', type:'cleat', pos:v3([-QUARTER[0],QUARTER[1],QUARTER[2]]) },{ id:'quarter_star', type:'cleat', pos:v3(QUARTER) }], washboards:[],
      _excluded:[helmX,{ id:'foredeck', of:'area', z:q3(sheer(FORE_U)-0.012), reason:'the foredeck, '+q3(sheer(FORE_U)-0.012-Z)+' m over the sole, over the walker’s step: mooring is a cast line and nobody stands at the bow cleat, as today.' },
        { id:'gunwales', of:'area', z:q3(sh), reason:'the rail, '+q3(sh-Z)+' m over the sole and '+q3(sh-DWL)+' m over the water: stepped over to board, not walked. She has no ladder (ladderOn).', waitsOn:['ladderOn'] },
        { id:'motor_well', of:'area', z:Z, reason:'behind the stern bench: 0.2 m, for the outboard’s cables and tank.' },
        { id:'helm_seat', of:'seat', at:xyz([0,SEAT_Y,0.68]), reason:'the seat at the wheel.' },{ id:'cooler_seat', of:'seat', at:xyz([0,COOL.y,DECK+COOL.h]), reason:'the cooler before the console: a seat, not a step.', waitsOn:['sit'] },{ id:'stern_bench', of:'seat', at:xyz([0,BENCH_Y,0.607]), reason:'the bench across the stern.', waitsOn:['sit'] },
        { id:'washboards', of:'washboards', reason:'an open boat: no side deck.' }],
      rock:Object.assign({},ROCK), qa:{ fitCheck:fitCheck() } }; }

  // ---- the wheel: its own layer in her cell, as today ----
//@@WHEEL@@
  function renderWheel(dir,opts){ const o=Object.assign({},normOpts(opts),{ dir }); return layerOf(P2,W,H,faceList(o),wheelFaces(wheelDeg(o)),o,TABLES.matsFor(o)); }
  const at3=(P)=>(dir,o)=>P2.at([P.x,P.y,P.z],dir,o), tubMounts=(dir,o)=>TUBS.map((m)=>P2.at([m.x,m.y,m.z],dir,o));
  const navMounts=(dir,o)=>({ port:P2.at(navLens('side',-1),dir,o), star:P2.at(navLens('side',1),dir,o), mast:P2.at(navLens('white'),dir,o) });
  const BOAT={ W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, order:ORDER.slice(), GAIN, BIAS, LN, BAYER, PAINT, TRIM, GOLD, CANV, GLAS, WOOD, IRON, MOTO, KEY,
    id:HULL_ID, label:'Console skiff', kind:'open', hullIds:[HULL_ID], defaultHull:HULL_ID, LV, RO, GHOST_ROLES, render, renderCut, faceList, partFaces, interiorFaces, doorFaces, geometry, walk, fitCheck, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>TABLES.matsFor({ scheme:id, wear:wear||{} }), LAMPS:lampRows(),
    DWL, cockpitZ:COCKPIT_Z, loa:L, beam:2.3, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV }, ROCK, rock:rockMotion, motorMount:at3(MOUNT), MOUNT, helmSeat:at3(HELM), HELM, wheelHub:at3(WHEEL_HUB), WHEEL_HUB, painter:at3(PAINTER), PAINTER, sternEye:at3(STERN_EYE), STERN_EYE,
    renderWheel, wheelFaces, WHEEL_GEO, WHEEL_LOCK, TUBS, tubMounts, PILOT, pilotStand:at3(PILOT), NAV, navMounts, SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, palette, rampFrom, chipWall, C_CAP };
  BOAT.byId=(id)=>id===HULL_ID?BOAT:null; root.ConsoleIso=BOAT;
})(typeof globalThis!=='undefined'?globalThis:window);