/* Parametric ISO sport skiff, the second of her line, 7.0 m, on the hull layout (docs/art/hull-layout-spec.md): hull id
   'sport_skiff_mk2', an OPEN boat. A moulded hull: chine with its spray rail, a knuckle along the topside, cove and sheer
   band; a moulded sole with a drawn margin and three lids; a console with a wrap-round screen, twin chairs on a leaning
   post, a cushioned bow with its low rail, a hard top on four legs with the dome, the pod and a rack for four rods.
   Her offsets, chairs, tubs, motor clamps, mooring points and sidelights are those of docs/art/rigs/sportSkiffMk2IsoRig.js;
   the hard top is 0.31 m higher, so that everybody stands under it, and all that is bolted on it has gone up with it;
   the wheel, a layer in the same cell, is 0.12 m nearer the chairs and 0.15 m higher, so that hands reach the rim, and the cushions are 0.12 m shorter in front. Written by checks/build.cjs from src/parts; change the parts, then build.
   Cell 244x216, pivot (122,120), 8 headings, 45 degree steps, 40 degree camera, light from the upper left, flat stepped
   tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 244, H = 216, cx = 122, cy = 120;
  const ROCK = { frames: 8, rollA: 3.8, pitchA: 2.2, heaveA: 1.5, period: 2.4 };
//@@CORE@@
//@@PAINT@@
  const rockMotion = rockOf(ROCK), P2 = painterOf(W, H, cx, cy, KEY);
//@@TABLES@@
//@@OPEN@@
  const hullOf = (o) => { const M = palette(o).mats; return { paint:M.paint, stripe:M.stripe, cove:M.cove, bottom:M.bottom, deck:M.deck, cons:M.cons, top:M.top, uph:M.uph, steel:M.steel, glas:M.glas, moto:M.moto, blk:M.blk, red:flatM(RED,-1), grn:flatM(GRN) }; };
  const TABLES = tablesOf({ ids:Object.keys(SCHEMES), def:DEFAULT_SCHEME, hull:(id)=>hullOf({ scheme:id }), custom:(p)=>hullOf({ paint:p }), room:()=>({}), own:{ paint:['finish','paint'], stripe:['finish','paint'], cons:['finish','paint'], top:['finish','paint'], deck:['finish','paint'], uph:['finish','paint'] },
    over:{ sole:'deck', hull:'paint' }, wood:false, skip:['dweed'], W, H, pivot:{ x:cx, y:cy }, KEY,
    notes:{ dmuck:'bait and muck trodden into the sole: round the tubs and beside the console', hscum:'the scum line along her side at the chine', scuff:'the topside rubbed where she lies against the wharf' } });

  // ---- today's numbers ----
  const L = 7.0, TH = 0.05, DECK = 0.46, DWL = 0.36, FORE_U = 0.72, TOE = 0.018, COAM0 = 0.30, NSEG = 28, HULL_ID = 'sport_skiff_mk2', Y0 = -L/2;
  const T = [[1.16,1.09,0.05,0.34,0.98,0.02],[1.22,1.13,0.05,0.37,0.99,0.01],[1.26,1.14,0.04,0.41,1.01,0.00],[1.27,1.11,0.04,0.46,1.05,0.00],[1.25,1.03,0.04,0.52,1.10,0.00],[1.18,0.89,0.03,0.58,1.16,0.02],[1.06,0.69,0.03,0.62,1.21,0.07],[0.80,0.42,0.045,0.56,1.12,0.26],[0.155,0.10,0.030,0.30,0.84,0.58]];
  const FC = 0.34, FK = 0.62, KB = 0.075, KB_MAX = 0.11, RAKE = 0.21;
  const stOf=(r,u)=>({ ws:r[0], ch:r[1], kw:r[2], cd:r[3], dep:r[4], kz:r[5], y:-L/2+u*L });
  function station(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i; return stOf(T[i].map((a,k)=>lerp(a,T[i+1][k],t)),u); }
  // the same offsets, faired
  function fair(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)];
    const r=b.map((_,k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t)); r[0]=Math.min(1.27,r[0]); r[1]=Math.min(1.14,r[1]); r[2]=Math.max(0.02,r[2]); r[5]=Math.max(0,r[5]); return stOf(r,u); }
  const rakeAt=(u,frac)=>-RAKE*Math.pow(Math.max(0,(u-0.74)/0.26),1.5)*(1-frac);
  function skinOf(st,side,u,frac,inset,o){ const t=inset?1:0, ws=st.ws-(t?TH:0), chh=st.ch-(t?TH:0), kw=Math.max(0.004,st.kw-(t?TH*0.5:0)), kz=st.kz+(t?TH*0.7:0), cz=st.kz+st.cd+(t?TH*0.3:0), sz=st.kz+st.dep-(t?0.012:0); let x,z;
    if(frac<=FC){ const q=frac/FC; x=lerp(kw,chh,q); z=lerp(kz,cz,q); }
    else { const K=(FK-FC)/(1-FC), kn=Math.min(KB_MAX,KB*Math.max(0,(st.ws/Math.max(1e-6,st.ch))-1)), xk=lerp(chh,ws,K)+kn, zk=lerp(cz,sz,K); if(frac<=FK){ const q=(frac-FC)/(FK-FC); x=lerp(chh,xk,q); z=lerp(cz,zk,q); } else { const q=(frac-FK)/(1-FK); x=lerp(xk,ws,q); z=lerp(zk,sz,q); } }
    return [side*Math.max(0.004,x+(o||0)), st.y+rakeAt(u,(z-st.kz)/Math.max(1e-6,st.dep)), z]; }
  const skin=(side,u,f,o)=>skinOf(fair(u),side,u,f,0,o);
  function fracAtZ(st,z){ const cz=st.kz+st.cd, sz=st.kz+st.dep; if(z<=cz) return FC*Math.max(0.02,Math.min(1,(z-st.kz)/Math.max(1e-6,st.cd))); return FC+(1-FC)*clamp01((z-cz)/Math.max(1e-6,sz-cz)); }
  const inAt=(u,z)=>skinOf(fair(u),1,u,fracAtZ(fair(u),z),1)[0], sheer=(u)=>{ const s=fair(u); return s.kz+s.dep; }, sheerT=(u)=>{ const s=station(u); return s.kz+s.dep; };
  const uY=(y)=>clamp01((y+L/2)/L), half=(y)=>inAt(uY(y),DECK)*0.985;
  const bowOf=(sh,u)=>sh-(COAM0+(TOE-COAM0)*Math.pow(clamp01((u-FORE_U)/(1-FORE_U)),0.45)), bowZ=(u)=>bowOf(sheer(u),u), ZBOW=bowOf(sheerT(FORE_U),FORE_U);
  const bw=(u)=>Math.max(0.02,inAt(u,bowZ(u))-0.004), bdy=(u)=>{ const s=fair(u); return s.y+rakeAt(u,fracAtZ(s,bowZ(u))); };
  const TT={ hx:0.68, ya:-1.30, yf:0.86, z:2.53, th:0.055, ch:0.20, tilt:0.06 }, ttZ=(y)=>TT.z-TT.tilt*((y-TT.ya)/(TT.yf-TT.ya));
  const TRANSOM_Z=T[0][5]+T[0][4], MOUNT={ x:0, y:-L/2-0.035, z:TRANSOM_Z }, MOUNTS=[{x:-0.34,y:-L/2-0.055,z:TRANSOM_Z-0.10},{x:0.34,y:-L/2-0.055,z:TRANSOM_Z-0.10}], HELM={ x:0, y:-0.92, z:DECK+0.56 }, PILOT={ x:0, y:-0.74, z:DECK };
  const PAINTER=(()=>{ const u=0.962, s=station(u), z=s.kz+s.dep*0.58; return { x:0, y:s.y+rakeAt(u,fracAtZ(s,z))+0.025, z }; })(), STERN_EYE={ x:0, y:-L/2+0.02, z:T[0][5]+T[0][3]*0.5 };
  const TUBS=[{x:-0.56,y:-2.10,z:DECK},{x:0.56,y:-2.10,z:DECK},{x:0,y:1.28,z:DECK}];
  const NAV={ sideU:0.78, inset:0.08, rise:0.05, white:{ x:0, y:-0.80 }, pole:0.22, poleHalf:0.018, foot:0.18 };
  const navLens=(kind,side)=>{ if(kind==='white') return [NAV.white.x,NAV.white.y,ttZ(NAV.white.y)+NAV.pole+NAV.foot]; const s=station(NAV.sideU); return [side*(s.ws-NAV.inset),s.y,s.kz+s.dep+NAV.rise]; };
  const DECKLAMP=[0,TT.ya+0.10,ttZ(TT.ya+0.10)-TT.th-0.05], BOW_CLEAT=[0,bdy(0.942)-0.045,bowZ(0.942)+0.05], CLEATS=[['quarter',0.94,-3.00,sheer(0.0714)],['mid',1.06,1.30,sheer(0.686)]];
//@@WHEEL@@

  const pen=penOf(), F=pen.F, WF=[], LAMPS=[], seam=seamOf(pen);
  // her bands, keel to sheer: heights below the sheer in metres, so the lines run true with it
  const fB=(d,u)=>{ const s=fair(u); return Math.min(0.996,Math.max(FK+0.03,fracAtZ(s,s.kz+s.dep-d))); }, fwd=(u)=>Math.pow(clamp01((u-0.62)/0.38),1.2), hT=0.25;
  const BOT=(u)=>-0.15+0.30*Math.pow(clamp01((u-0.74)/0.26),1.3), F_COVE=(u)=>fB(0.180+0.050*fwd(u),u), F_SHEER=(u)=>fB(0.125,u), K=(v)=>()=>v;
  const OB=[[K(0),K(FC-0.03),'bottom',BOT,0],[K(FC-0.03),K(FC+0.03),'stripe',K(0.35),0.005],[K(FC+0.03),K(FK),'paint',K(hT-0.2),0],[K(FK),F_COVE,'paint',K(hT+0.5),0],[F_COVE,F_SHEER,'cove',(u)=>0.5+0.95*fwd(u),0.006],[F_SHEER,K(1),'stripe',(u)=>0.35+1.05*fwd(u),0.004]];
  (function build(){
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, um=(u0+u1)/2, out=[side,0.1,-0.1];
      pen.at('hull','shell'); for(const [f0,f1,m,b,db] of OB) pen.face([skin(side,u0,f0(u0)),skin(side,u1,f0(u1)),skin(side,u1,f1(u1)),skin(side,u0,f1(u0))],m,b(um),db,out);
      pen.face([skin(side,u0,FK-0.022,0.004),skin(side,u1,FK-0.022,0.004),skin(side,u1,FK+0.012,0.004),skin(side,u0,FK+0.012,0.004)],'paint',hT-1.0,0.006,out);                // the knuckle's shadow, one long line
      pen.face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'bottom',-1.0,0,[0,0,-1]);
      pen.at('hull','trim'); { const w=(u)=>0.055*(1-Math.pow(clamp01((u-0.76)/0.20),1.3)), a=skin(side,u0,FC), b=skin(side,u1,FC), oa=[a[0]+side*w(u0),a[1],a[2]+0.014], ob=[b[0]+side*w(u1),b[1],b[2]+0.014], dn=(p)=>[p[0],p[1],p[2]-0.052]; if(w(u0)>0.004){ pen.face([a,b,ob,oa],'stripe',0.1,0.03,[0,0,1]); pen.face([oa,ob,dn(ob),dn(oa)],'stripe',-0.8,0.03,out); } }
      { const a=skin(side,u0,1), b=skin(side,u1,1), inb=(p)=>[p[0]-side*Math.min(TH*1.3,Math.abs(p[0])),p[1],p[2]+0.004], up=(p)=>[p[0],p[1],p[2]+0.004], dn=(p)=>[p[0]+side*0.004,p[1],p[2]-0.034]; pen.face([up(a),up(b),inb(b),inb(a)],'steel',0.7,0.04,[0,0,1]); pen.face([up(a),up(b),dn(b),dn(a)],'moto',-1.6,0.03,out); }
      // the liner and, along the cockpit, a padded bolster under the rail
      pen.at('hull','lining'); const inn=[-side,0,0.2], za=(u)=>u<FORE_U?DECK:bowZ(u), I=(u,z)=>{ const s=fair(u), f=fracAtZ(s,z); const p=skinOf(s,side,u,f,1); return [p[0],Math.max(Y0+0.010,p[1]),z]; }, zt=(u)=>sheer(u)-0.012, fo=um>=FORE_U;
      if(u1<=0.99){ const b=fo?-0.4:-1.0; pen.face([I(u0,za(fo?Math.max(u0,FORE_U):u0)),I(u1,za(fo?u1:Math.min(u1,FORE_U-1e-6))),I(u1,zt(u1)),I(u0,zt(u0))],'paint',b,0,inn); }
      if(u1<=FORE_U-0.01 && u0>=0.05){ pen.at('hull','fit'); const p=(u,d,o)=>{ const q=I(u,zt(u)-d); return [q[0]-side*o,q[1],q[2]]; }; pen.face([p(u0,0.02,0.045),p(u1,0.02,0.045),p(u1,0.15,0.055),p(u0,0.15,0.055)],'uph',-0.4,0.01,inn); pen.face([p(u0,0.02,0.045),p(u1,0.02,0.045),p(u1,0.012,0),p(u0,0.012,0)],'uph',0.5,0.01,[0,0,1]); } }
    // ---- the sole: one moulded floor, its margin drawn, the hard top's shade on it, three lids ----
    pen.at('main_deck','floor'); const yF=station(FORE_U).y, N=20, ys=[]; for(let i=0;i<=N;i++) ys.push(lerp(Y0+0.010,yF,i/N));
    for(let i=0;i<N;i++){ const a=ys[i], b=ys[i+1], p=half(a)+0.02, q=half(b)+0.02; pen.face([[-p,a,DECK],[p,a,DECK],[q,b,DECK],[-q,b,DECK]],'deck',-1.1,0,[0,0,1]); for(const s of [-1,1]) if(i>0&&i<N-1) seam(s*(p-0.13),a,s*(q-0.13),b,DECK+0.003,0.034,'deck',-2.5,0.006); }
    seam(-half(ys[1])+0.11,ys[1],half(ys[1])-0.11,ys[1],DECK+0.003,0.034,'deck',-2.5,0.006); seam(-half(ys[N-1])+0.11,ys[N-1],half(ys[N-1])-0.11,ys[N-1],DECK+0.003,0.034,'deck',-2.5,0.006);
    { const ya=-1.50, yb=0.60; for(let i=0;i<8;i++){ const a=lerp(ya,yb,i/8), b=lerp(ya,yb,(i+1)/8), c=(i===0||i===7)?0.10:0, lo=(y)=>-half(y)+0.14; pen.face([[Math.max(lo(a),-0.90+c),a,DECK+0.002],[0.44-c,a,DECK+0.002],[0.44-c,b,DECK+0.002],[Math.max(lo(b),-0.90+c),b,DECK+0.002]],'deck',-2.0,0.003,[0,0,1]); } }
    lidOf(pen,seam,-0.82,-0.16,-2.84,-2.12,DECK,'deck',-0.3,-3.0,'steel'); lidOf(pen,seam,0.16,0.82,-2.84,-2.12,DECK,'deck',-0.3,-3.0,'steel'); lidOf(pen,seam,-0.34,0.34,-1.86,-1.34,DECK,'deck',-0.3,-3.0,'steel');
    // ---- the transom: its bands, the bracket for the motors, trim tabs, the well inside ----
    pen.at('hull','shell'); const tp=(s,f)=>skin(s,0,f); for(const [f0,f1,m,b] of OB) pen.face([tp(-1,f0(0)),tp(1,f0(0)),tp(1,f1(0)),tp(-1,f1(0))],m,b(0)-0.3,0.005,[0,-1,0]);
    pen.at('hull','lining'); { const y=Y0+0.010, z1=sheer(0)-0.02, a=inAt(0,DECK)-0.004, b=inAt(0,z1)-0.004; pen.face([[-a,y,DECK],[a,y,DECK],[b,y,z1],[-b,y,z1]],'paint',-0.8,0,[0,1,0]); }
    pen.at('hull','fit'); { const zt=sheer(0), zb=zt-0.47; pen.span(-0.52,0.52,Y0-0.035,Y0,zb,zt-0.002,'cons',-0.2,0.02); pen.span(-0.50,0.50,Y0+0.004,Y0+0.13,zt-0.04,zt+0.006,'cons',0.4,0.024); for(const s of [-1,1]){ pen.span(s*0.34-0.10,s*0.34+0.10,Y0-0.052,Y0-0.030,zt-0.30,zt-0.04,'moto',-1.0,0.03); pen.span(s*0.72-0.16,s*0.72+0.16,Y0-0.09,Y0,0.225,0.255,'moto',-0.4,0.03); }
      pen.span(-0.46,0.46,Y0+0.13,Y0+0.18,DECK,DECK+0.30,'cons',-0.4,0); pen.span(-0.50,0.50,Y0+0.010,Y0+0.20,DECK+0.30,DECK+0.335,'cons',0.5,0.002); seam(-0.42,Y0+0.105,0.42,Y0+0.105,DECK+0.338,0.03,'cons',-1.2,0.01); }
    // ---- the step up to the bow, two rungs on it ----
    pen.at('main_deck','wall'); { const y=yF, xb=half(y), xt=inAt(FORE_U,ZBOW)-0.004; pen.face([[-xb,y,DECK],[xb,y,DECK],[xt,y,ZBOW],[-xt,y,ZBOW]],'cons',-0.7,0,[0,-1,0]); pen.at('foredeck','trim'); pen.span(-xt,xt,y-0.016,y+0.06,ZBOW-0.03,ZBOW+0.006,'cons',0.6,0.012);
      pen.at('main_deck','fit'); for(const z of [DECK+0.15,DECK+0.33]) pen.span(-0.18,0.18,y-0.075,y,z-0.018,z+0.018,'steel',0.4,0.01);
      for(const s of [-1,1]){ const D=(a,b,c,d,t,e)=>pen.face([[s*a,y-0.006,c],[s*b,y-0.006,c],[s*b,y-0.006,d],[s*a,y-0.006,d]],'cons',t,e,[0,-1,0]); D(0.30,0.74,DECK+0.08,ZBOW-0.09,-2.4,0.01); D(0.33,0.71,DECK+0.11,ZBOW-0.12,-0.5,0.016); pen.block([s*0.37,y-0.018,DECK+0.25],[0.022,0.012,0.03],'steel',0.6,0.02); } }
    // ---- the bow: a moulded deck sweeping up to the stem, cushions down both sides, the anchor lid, a low rail ----
    pen.at('foredeck','floor'); const BN=14, bu=(i)=>FORE_U+0.272*i/BN; for(let i=0;i<BN;i++){ const a=bu(i), b=bu(i+1), hi=a>0.955; pen.face([[-bw(a),bdy(a),bowZ(a)],[bw(a),bdy(a),bowZ(a)],[bw(b),bdy(b),bowZ(b)],[-bw(b),bdy(b),bowZ(b)]],hi?'paint':'deck',hi?0:-0.4,0,[0,0,1]); }
    pen.at('foredeck','fit'); { const uA=0.745, uB=0.875, n=7, TP=0.065, wd=(u)=>Math.max(0.10,bw(u)-0.085-0.24); for(const s of [-1,1]) for(let i=0;i<n;i++){ const a=lerp(uA,uB,i/n), b=lerp(uA,uB,(i+1)/n), P=(u,x,h)=>[s*x,bdy(u),bowZ(u)+h], oa=bw(a)-0.075, ob=bw(b)-0.075;
        pen.face([P(a,wd(a),TP),P(a,oa,TP),P(b,ob,TP),P(b,wd(b),TP)],'uph',0.6,0,[0,0,1]); pen.face([P(a,wd(a),0),P(b,wd(b),0),P(b,wd(b),TP),P(a,wd(a),TP)],'uph',-0.6,0,[-s,0,0.1]); pen.face([P(a,oa,0),P(b,ob,0),P(b,ob,TP),P(a,oa,TP)],'uph',-0.6,0,[s,0,0.1]);
        if(i===0) pen.face([P(a,wd(a),0),P(a,oa,0),P(a,oa,TP),P(a,wd(a),TP)],'uph',-0.5,0,[0,-1,0]); if(i===n-1) pen.face([P(b,wd(b),0),P(b,ob,0),P(b,ob,TP),P(b,wd(b),TP)],'uph',-0.5,0,[0,1,0]);
        if(i===3) seam(s*wd(a),bdy(a),s*oa,bdy(a),bowZ(a)+TP+0.003,0.03,'uph',-1.2,0.01); }
      const ua=0.888, ub=0.932, wa=bw(ua)-0.08, wb=bw(ub)-0.06, z=(u)=>bowZ(u)+0.03; pen.face([[-wa,bdy(ua),z(ua)],[wa,bdy(ua),z(ua)],[wb,bdy(ub),z(ub)],[-wb,bdy(ub),z(ub)]],'deck',0.9,0.01,[0,0,1]); for(const [a,u,c,v] of [[-wa,ua,wa,ua],[wa,ua,wb,ub],[wb,ub,-wb,ub],[-wb,ub,-wa,ua]]) seam(a,bdy(u),c,bdy(v),z(u)+0.003,0.032,'deck',-2.4,0.016,z(v)+0.003); }
    const cleat=(x,y,z)=>{ pen.block([x,y,z-0.022],[0.022,0.045,0.026],'moto',-1.0,0.03); pen.block([x,y,z+0.012],[0.024,0.100,0.014],'steel',0.5,0.035); }; cleat(...BOW_CLEAT); pen.at('hull','fit'); for(const s of [-1,1]) for(const [,x,y,z] of CLEATS) cleat(s*x,y,z+0.030);
    pen.block([0,PAINTER.y+0.030,PAINTER.z],[0.030,0.040,0.030],'moto',-0.4,0.04); pen.block([STERN_EYE.x,Y0-0.018,STERN_EYE.z],[0.040,0.018,0.026],'steel',0.2,0.03);
    pen.at('foredeck','rig'); { const fx=(u)=>Math.max(0.05,bw(u)-0.045), RH=0.30, us=[0.735,0.775,0.815,0.855,0.895,0.930,0.955], top=(s,u,k)=>{ const c=clamp01((k-4)/2); return [s*fx(u)*(1-0.55*c),bdy(u)-0.01,bowZ(u)+RH*(1-0.22*c)]; };
      for(const s of [-1,1]){ for(let k=0;k+1<us.length;k++) pen.bar(top(s,us[k],k),top(s,us[k+1],k+1),0.024,'steel',0.7,0.01); pen.bar([s*fx(0.728),bdy(0.728),bowZ(0.728)],top(s,us[0],0),0.024,'steel',2,0.01); for(const k of [2,4]) pen.bar([s*fx(us[k]),bdy(us[k]),bowZ(us[k])],top(s,us[k],k),0.022,'steel',2,0); } pen.bar(top(-1,us[6],6),top(1,us[6],6),0.024,'steel',0.7,0.01); }
    // ---- the console: a white shell, a black panel, its two glass wings ----
    pen.at('main_deck','fit');
    { const X0=0.42, XT=0.36, A0=-0.34, B0=0.72, BT=0.54, ZA=1.34, ZF=1.26, c='cons', k=(z)=>(z-DECK)/(ZA-DECK), xs=(z)=>lerp(X0,XT,k(z)), yb=(z)=>lerp(B0,BT,Math.min(1,k(z)*1.09));
      pen.face([[-X0,B0,DECK],[X0,B0,DECK],[XT,BT,ZF],[-XT,BT,ZF]],c,0.2,0,[0,1,0.2]); pen.face([[-X0,A0,DECK],[X0,A0,DECK],[XT,A0,ZA],[-XT,A0,ZA]],c,0,0,[0,-1,0]); pen.face([[-XT,A0,ZA],[XT,A0,ZA],[XT,BT,ZF],[-XT,BT,ZF]],c,0.6,0,[0,0,1]);
      for(const s of [-1,1]){ const S=(ya,yb1,z0,z1,m,b,db)=>pen.face([[s*(xs(z0)+0.004),ya(z0),z0],[s*(xs(z0)+0.004),yb1(z0),z0],[s*(xs(z1)+0.004),yb1(z1),z1],[s*(xs(z1)+0.004),ya(z1),z1]],m,b,db,[s,0,0]); pen.face([[s*X0,A0,DECK],[s*X0,B0,DECK],[s*XT,BT,ZF],[s*XT,A0,ZA]],c,0,0,[s,0,0]); S(()=>A0+0.004,(z)=>yb(z)-0.004,DECK+0.09,DECK+0.19,'stripe',0.2,0.012);
        if(s<0){ S(()=>0.08,()=>0.50,DECK+0.25,ZF-0.14,c,-2.2,0.012); S(()=>0.11,()=>0.47,DECK+0.28,ZF-0.17,c,-0.2,0.018); pen.block([-xs(0.95)-0.012,0.16,0.95],[0.012,0.024,0.03],'steel',0.6,0.03); } }
      pen.face([[-0.30,A0+0.14,ZA+0.004],[0.30,A0+0.14,ZA+0.004],[0.30,BT-0.10,ZF+0.012],[-0.30,BT-0.10,ZF+0.012]],'moto',-1.4,0.014,[0,0,1]); pen.face([[-0.21,A0+0.22,ZA+0.006],[0.21,A0+0.22,ZA+0.006],[0.21,BT-0.18,ZF+0.024],[-0.21,BT-0.18,ZF+0.024]],'glas',1.2,0.022,[0,0,1]);
      pen.span(-0.060,0.060,WHEEL_HUB.y+0.015,A0,WHEEL_HUB.z-0.06,WHEEL_HUB.z+0.05,'cons',-0.6,0.01); pen.span(-0.085,0.085,A0-0.030,A0,WHEEL_HUB.z-0.14,WHEEL_HUB.z+0.07,'cons',-0.8,0.008);      // the column, carried aft to the chairs
      pen.span(0.245,0.355,-0.42,-0.20,0.98,1.16,'moto',-1.0,0.02); pen.bar([0.30,-0.34,1.16],[0.30,-0.43,1.34],0.022,'steel',0.7,0.03); pen.block([0.30,-0.44,1.35],[0.036,0.030,0.030],'moto',-2,0.04);
      const ZS=1.66, g=(v,o)=>{ pen.face(v,'glas',0.9,0.012,o); pen.face(v.map((p)=>[p[0]-o[0]*0.02,p[1]-o[1]*0.02,p[2]]),'glas',0.6,0.012,o.map((q)=>-q)); }; g([[-0.27,BT-0.02,ZF+0.01],[0.27,BT-0.02,ZF+0.01],[0.23,BT-0.20,ZS],[-0.23,BT-0.20,ZS]],[0,1,0.4]);
      for(const s of [-1,1]){ g([[s*0.27,BT-0.02,ZF+0.01],[s*0.345,0.13,ZA+0.01],[s*0.33,0.10,ZS-0.08],[s*0.23,BT-0.20,ZS]],[s,0.3,0.2]); pen.bar([s*0.23,BT-0.20,ZS+0.01],[s*0.33,0.09,ZS-0.07],0.020,'steel',0.6,0.02); pen.bar([s*0.33,0.09,ZS-0.07],[s*0.345,0.12,ZA],0.018,'steel',0.2,0.02); } pen.bar([-0.23,BT-0.20,ZS+0.01],[0.23,BT-0.20,ZS+0.01],0.022,'steel',0.7,0.02); }
    // the seat before the console; the leaning post with its two chairs
    pen.span(-0.36,0.36,0.74,1.14,DECK,DECK+0.37,'cons',-0.2,0); pen.span(-0.39,0.39,0.71,1.17,DECK+0.37,DECK+0.47,'uph',0.5,0); pen.span(-0.36,0.36,0.70,0.79,DECK+0.47,DECK+0.78,'uph',0.2,0); seam(0,0.79,0,1.17,DECK+0.473,0.03,'uph',-1.0,0.01);
    { const Y=-0.92; pen.span(-0.44,0.44,Y-0.19,Y+0.07,DECK,DECK+0.445,'cons',-0.2,0); { const D=(a,b,c,d,t,e)=>pen.face([[a,Y-0.196,c],[b,Y-0.196,c],[b,Y-0.196,d],[a,Y-0.196,d]],'cons',t,e,[0,-1,0]); for(const s of [-1,1]){ const a=s<0?-0.40:0.03, b=s<0?-0.03:0.40; D(a,b,DECK+0.08,DECK+0.38,-2.2,0.01); D(a+0.03,b-0.03,DECK+0.11,DECK+0.35,-0.2,0.016); pen.block([(a+b)/2,Y-0.21,DECK+0.33],[0.06,0.012,0.014],'steel',0.5,0.02); } }
      for(const s of [-1,1]){ pen.span(s*0.23-0.20,s*0.23+0.20,Y-0.22,Y+0.10,DECK+0.445,DECK+0.555,'uph',0.5,0); pen.span(s*0.23-0.19,s*0.23+0.19,Y-0.245,Y-0.155,DECK+0.555,DECK+0.92,'uph',0.2,0); pen.span(s*0.23-0.19,s*0.23+0.19,Y-0.255,Y-0.145,DECK+0.92,DECK+0.955,'steel',0.5,0); } pen.bar([-0.34,Y+0.08,DECK+0.12],[0.34,Y+0.08,DECK+0.12],0.020,'steel',0.3,0.01); }
    // ---- the hard top: legs, a rail each side, the moulded roof with its raised rim, what is bolted on it ----
    pen.at('rigging','fit'); for(const s of [-1,1]){ for(const [ly,ty] of [[-1.06,-1.18],[0.66,0.76]]){ pen.bar([s*0.54,ly,DECK],[s*0.626,ty,ttZ(ty)-TT.th],0.030,'steel',2.2,0); pen.block([s*0.54,ly,DECK+0.012],[0.055,0.055,0.012],'steel',-0.4,0.01); } pen.bar([s*0.60,-1.12,1.60],[s*0.60,0.72,1.60],0.022,'steel',1.8,0.01); }
    pen.at('rigging','roof'); { const plan=(dz,k)=>{ const hx=TT.hx-k, ya=TT.ya+k, yf=TT.yf-k, c=TT.ch*(1-k), P=(x,y)=>[x,y,ttZ(y)+dz]; return [P(-hx+c,yf),P(hx-c,yf),P(hx,yf-c),P(hx,ya+c),P(hx-c,ya),P(-hx+c,ya),P(-hx,ya+c),P(-hx,yf-c)]; }, A=plan(0,0), B=plan(-TT.th,0.012), C=plan(0.003,0.075), D=plan(0.003,0.110);
      pen.face(A,'top',0.55,0,[0,0,1]); for(let k=0;k<8;k++){ const j=(k+1)%8, m=[(A[k][0]+A[j][0])/2,(A[k][1]+A[j][1])/2+0.22,0]; pen.face([A[k],A[j],B[j],B[k]],'top',0.1,0,m); pen.face([C[k],C[j],D[j],D[k]],'top',-0.6,0.008,[0,0,1]); } pen.face(B,'top',-1.6,0,[0,0,-1]); }
    pen.at('rigging','fit'); { const up=[0,0,1]; pen.span(-0.19,0.19,-0.58,-0.32,ttZ(-0.44),ttZ(-0.44)+0.10,'moto',-0.2,0.01);                                                                  // the pod
      const dz=ttZ(0.28); pen.prism([0,0.28,dz],[0,0.28,dz+0.035],0.205,12,'moto',2.2,0.01); pen.prism([0,0.28,dz+0.04],[0,0.28,dz+0.14],0.165,12,'top',-1.6,0.01,0.135); pen.ring([0,0.28,dz+0.143],[1,0,0],[0,1,0],0,0.10,12,'top',0.9,0.02,up);     // the dome
      const ry=TT.ya+0.16, rz=ttZ(ry); pen.bar([-0.50,ry,rz+0.035],[0.50,ry,rz+0.035],0.026,'moto',2.2,0.01); for(const x of [-0.42,-0.14,0.14,0.42]) pen.bar([x,ry,rz+0.02],[x,ry-0.07,rz+0.24],0.034,'moto',2.4,0.01);     // four rods stand here
      pen.block([-0.56,-0.70,ttZ(-0.70)+0.04],[0.04,0.04,0.04],'moto',-0.6,0.01); pen.bar([-0.56,-0.70,ttZ(-0.70)+0.06],[-0.56,-0.70,ttZ(-0.70)+0.86],0.022,'steel',0.8,0.01); }                         // the aerial, upright
    // ---- her lamps ----
    pen.at('hull','fit'); for(const s of [-1,1]) sidelight(pen,LAMPS,s,navLens('side',s),sheerT(NAV.sideU),'cons','moto','a dark hood on a moulded foot screwed to the inside of the rail');
    pen.at('rigging','fit'); lantern(pen,LAMPS,navLens('white'),ttZ(NAV.white.y),'steel','moto','paint','a pole stepped in a plate on the hard top, behind the pod');
    { const p=DECKLAMP; LAMPS.push({ id:'deck', kind:'deck', pos:p, on:'a bracket under the hard top’s after edge, turned down on the sole' }); pen.span(-0.03,0.03,p[1]-0.03,p[1]+0.03,p[2]+0.03,p[2]+0.058,'steel',-0.4,0.01); pen.block([0,p[1],p[2]+0.015],[0.10,0.05,0.03],'moto',-0.8,0.01); pen.block([0,p[1]-0.045,p[2]-0.012],[0.08,0.014,0.030],'paint',6,0.03,{ lit:LIT.white, lamp:'deck' }); }
  })();
  (function wear(){ const dirt=dirtOf(WF,(y)=>half(y)-0.15), mark=markOf(WF,skin,NSEG), z=DECK+0.005;
    dirt('dmuck',-0.96,-0.36,-2.52,-1.40,0.12,z,-1.1,0.012); dirt('dmuck',0.36,0.96,-2.40,-1.55,0.12,z,-1.1,0.012); dirt('dmuck',-0.96,-0.48,0.20,1.05,0.12,z,-1.1,0.012); dirt('dmuck',0.48,0.96,-0.60,0.35,0.12,z,-1.1,0.012);
    for(const s of [-1,1]){ mark(s,'hscum',s<0?0.06:0.16,s<0?0.44:0.60,FC+0.03,FK,hT-0.2,0,scumAt(0,0.55)); for(let k=0;k<3;k++){ mark(s,'scuff',s<0?0.30:0.36,s<0?0.48:0.52,FK,0.80,hT+0.5,0,rubAt(k)); mark(s,'scuff',s<0?0.64:0.70,s<0?0.78:0.86,FK,0.80,hT+0.5,0,rubAt(k)); } }
    mark(-1,'hscum',0.52,0.70,FC+0.03,FK,hT-0.2,0,scumAt(0,0.55)); })();

  // ==== the hull layout: an open boat ====
  function faceList(state){ const w=state && state.wear!=null && state.wear!==false; return w ? F.concat(WF) : F.slice(); }
  const interiorFaces=()=>[], doorFaces=()=>[], partFaces=(id)=>id==='lamps'?F.filter((f)=>f.lamp):id==='hard_top'?F.filter((f)=>f.lv===LV.rigging):[], COCKPIT_Z=DECK;
  const fitCheck=(tol)=>({ tol:tol==null?0.01:tol, faces:0, outside:0, worst:0, note:'an open boat: no room faces to check' });
  const CUTAWAY={ ghost:{ deck:[], cockpit:['rigging'] }, gate:{ deck:[], cockpit:['rigging'] }, shows:{ deck:null, cockpit:null }, note:'gate lists are complete lift sets in the ghost’s vocabulary (whole levels). cockpit lifts the hard top, its legs and all that is bolted on it; deck lifts nothing.' };
  const { render, renderCut }=layoutOf({ painter:P2, CUTAWAY, faceList, doorFaces, interiorFaces, matsFor:TABLES.matsFor });
  const lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.on }));
  function geometry(){ return { schema:'hidden-harbours/hull-geometry@1', rig:'sportSkiffMk2IsoRig.js', exportSymbol:'SportSkiffMk2Iso', hull:HULL_ID, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
    levels:[{ id:'main_deck', deck:'sole', sole:COCKPIT_Z, ceil:null, kind:'open', soleZ:COCKPIT_Z, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'an open boat; the hard top over the console is '+q3(TT.z-TT.tilt-TT.th-DECK)+' m up at its lower edge' } }],
    cutaway:JSON.parse(JSON.stringify(CUTAWAY)), lamps:lampRows(),
    parts:[{ id:'wheel', group:'layer', mount:v3([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), note:'the wheel is its own layer in her cell (renderWheel, wheelFaces), on the console’s after face' },{ id:'motor', group:'layer', mount:v3([MOUNT.x,MOUNT.y,MOUNT.z]), note:'the outboards are another rig’s layer: one on the centreline, or a pair at MOUNTS' },{ id:'hard_top', group:'level', note:'the hard top and its legs are the level rigging: cut key cockpit lifts them' }], states:{} }; }
  function walk(){ const R=WALK.radius, Z=COCKPIT_Z, on=(x,y)=>({ x:q3(x), y:q3(y), z:Z }), sh=sheer(0.5), ys=[-3.09,-2.7,-2.2,-1.7,-1.2,-0.7,-0.45,-0.2,0.10];
    const holes=[grow(-0.46,-1.18,0.46,-0.68),grow(-0.424,-0.34,0.424,0.72),grow(-0.39,0.70,0.39,1.17)]; for(const s of [-1,1]) for(const y of [-1.07,0.67]) holes.push(grow(s*0.545-0.03,y-0.03,s*0.545+0.03,y+0.03));
    const sole={ id:'cockpit', cut:'cockpit', z:Z, poly:solePoly(half,ys), holes, note:'the sole from the transom well to the console, and a way up each side of it. The boots’ centre point is held 0.15 m inside the liner; the shoulders pass over the rail, '+q3(sh-Z)+' m up. Past the legs of the hard top a man goes through with little to spare.' };
    return { schema:'hidden-harbours/hull-walk@1', rig:'sportSkiffMk2IsoRig.js', exportSymbol:'SportSkiffMk2Iso', hull:HULL_ID, label:'Sport skiff II', kind:'open', units:'metres', frame:FRAME, loa_m:L, beam_m:2.54, draught_m:DWL, DWL, cockpitZ:Z,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(on(0,-1.60),{ area:'cockpit' }), areas:[sole] }, house:null,
      anchors:{ helm:xyz([HELM.x,HELM.y,HELM.z]), helmSeat:xyz([HELM.x,HELM.y,HELM.z]), wheel:xyz([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), pilot:xyz([PILOT.x,PILOT.y,PILOT.z]), seats:[Object.assign({ id:'chair_port' },xyz([-0.23,-0.92,DECK+0.555])),Object.assign({ id:'chair_star' },xyz([0.23,-0.92,DECK+0.555])),Object.assign({ id:'console_seat' },xyz([0,0.96,DECK+0.47]))],
        tubs:TUBS.map((t)=>xyz([t.x,t.y,t.z])), painter:xyz([PAINTER.x,PAINTER.y,PAINTER.z]), sternEye:xyz([STERN_EYE.x,STERN_EYE.y,STERN_EYE.z]), driveMounts:[MOUNT].concat(MOUNTS).map((m)=>xyz([m.x,m.y,m.z])), nav:{ port:xyz(navLens('side',-1)), star:xyz(navLens('side',1)), mast:xyz(navLens('white')) } },
      interact:[{ id:'helm', action:'enter_helm', label:'Helm', prompt:'Take the wheel', at:xyz([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), reach:on(0,-1.43), area:'cockpit', seat:xyz([HELM.x,HELM.y,HELM.z]), stand:xyz([PILOT.x,PILOT.y,PILOT.z]) },
        { id:'console_locker', action:'open_locker', label:'Locker', prompt:'Open the locker', at:xyz([-0.41,0.29,0.95]), reach:on(-0.68,-0.05), area:'cockpit', note:'the hinged door in the console’s port side' },
        { id:'live_well', action:'open_hold', label:'Live well', prompt:'Open the lid', at:xyz([-0.49,-2.48,DECK]), reach:on(-0.49,-2.00), area:'cockpit' }],
      cleats:[{ id:'bow_1', type:'cleat', pos:v3(BOW_CLEAT), note:'on the foredeck, centreline' }].concat(CLEATS.flatMap(([n,x,y,z])=>[{ id:n+'_port', type:'cleat', pos:v3([-x,y,z+0.030]) },{ id:n+'_star', type:'cleat', pos:v3([x,y,z+0.030]) }])), washboards:[],
      _excluded:[{ id:'helm_stand', of:'area', z:Z, reason:'the standing room at the wheel, 0.51 m between the leaning post and the console, with the wheel hanging over it: too narrow for the walker’s 0.46 m. The helm is taken from behind the post (interact helm); the pilot stands here (anchors.pilot).' },
        { id:'fore_sole', of:'area', z:Z, reason:'the sole before the console: the vee narrows it to 0.78 m a side at the forward legs of the hard top, and the console and its legs take 0.57 m of that. A walker 0.46 m wide does not pass; the third tub and the console seat are worked from the bow or by a hand over the console.' },
        { id:'bow_lounge', of:'area', z:q3(ZBOW), reason:'the cushioned bow, '+q3(ZBOW-Z)+' m over the sole, over the walker’s step: a place to sit, not to walk, as today.', waitsOn:['sit'] },
        { id:'gunwales', of:'area', z:q3(sh), reason:'the rail, '+q3(sh-Z)+' m over the sole and '+q3(sh-DWL)+' m over the water: stepped over to board, not walked. She has no ladder (ladderOn).', waitsOn:['ladderOn'] },
        { id:'chairs', of:'seat', at:xyz([HELM.x,HELM.y,HELM.z]), reason:'the two chairs on the leaning post, at the wheel.' },{ id:'console_seat', of:'seat', at:xyz([0,0.96,DECK+0.47]), reason:'the cushion before the console: a seat, not a step.', waitsOn:['sit'] },
        { id:'washboards', of:'washboards', reason:'an open boat: no side deck.' }],
      rock:Object.assign({},ROCK), qa:{ fitCheck:fitCheck() } }; }

  // ---- the wheel, as today: its own layer in her cell ----
  function renderWheel(dir,opts){ const o=Object.assign({},normOpts(opts),{ dir }); return layerOf(P2,W,H,faceList(o),wheelFaces(wheelDeg(o)),o,TABLES.matsFor(o)); }
  const at3=(P)=>(dir,o)=>P2.at([P.x,P.y,P.z],dir,o), tubMounts=(dir,o)=>TUBS.map((m)=>P2.at([m.x,m.y,m.z],dir,o)), motorMounts=(dir,o)=>MOUNTS.map((m)=>P2.at([m.x,m.y,m.z],dir,o));
  const navMounts=(dir,o)=>({ port:P2.at(navLens('side',-1),dir,o), star:P2.at(navLens('side',1),dir,o), mast:P2.at(navLens('white'),dir,o) });
  const BOAT={ W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, order:ORDER.slice(), GAIN, BIAS, LN, BAYER, PAINT, TRIM, STEEL, DECKF, CANV, GLAS, MOTO, KEY,
    id:HULL_ID, label:'Sport skiff II', kind:'open', hullIds:[HULL_ID], defaultHull:HULL_ID, LV, RO, GHOST_ROLES, render, renderCut, faceList, partFaces, interiorFaces, doorFaces, geometry, walk, fitCheck, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>TABLES.matsFor({ scheme:id, wear:wear||{} }), LAMPS:lampRows(),
    DWL, cockpitZ:COCKPIT_Z, loa:L, beam:2.54, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV }, ROCK, rock:rockMotion, renderWheel, wheelFaces, WHEEL_GEO, WHEEL_LOCK, motorMount:at3(MOUNT), MOUNT, motorMounts, MOUNTS, helmSeat:at3(HELM), HELM, wheelHub:at3(WHEEL_HUB), WHEEL_HUB, painter:at3(PAINTER), PAINTER, sternEye:at3(STERN_EYE), STERN_EYE,
    TUBS, tubMounts, PILOT, pilotStand:at3(PILOT), NAV, navLens, navMounts, L, DECK, ZBOW, FC, SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, SLOTS, palette, rampFrom, chipWall, C_CAP };
  BOAT.byId=(id)=>id===HULL_ID?BOAT:null; root.SportSkiffMk2Iso=BOAT;
})(typeof globalThis!=='undefined'?globalThis:window);