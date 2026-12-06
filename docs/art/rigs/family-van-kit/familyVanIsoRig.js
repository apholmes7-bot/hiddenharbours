/* Hidden Harbours — parametric ISO FAMILY VAN rig. The second ordinary car of the road fleet.
   Same turntable, camera, ramps and export contract as sedan-kit/sedanIsoRig.js (SedanIso): 45deg
   steps, elev 40deg, flat-facet shading from the fixed key, z-buffered, 32 px = 1 m, NO AA, ringless
   (ADR 0031). First body: FAMILY VAN, a plain 1990s one-box minivan of the North Atlantic small towns:
   a short sloped nose, a curb-side sliding door, a top-hinged liftgate and three rows of windows.
   Nothing branded: no badges, no lettering, a blank plate panel.

   Reference size: 4.80 m long, 1.80 m wide, 1.70 m high, 2.90 m wheelbase, 0.62 m wheels.

   A sibling file and not a second body in the sedan rig, for the reason the sedan gives: one module-level
   G per body, so adding a body never re-bakes another.

   FLAT TONES: the house rule for every vehicle is flat stepped tones (no ordered dither) and no
   outline. FLAT_TONES.on is the default; {flat:false} is the A/B and draws the dithered picture.
   No procedural textures: every detail is geometry, so the mesh bake and this render agree.

   ARTICULATION — every moving part is a pose param on render(dir,opts), 0..1 unless noted:
     dFL dFR           two front doors, hinged on their FORWARD edge, 0 -> 64deg
     slide             curb-side sliding door: pops out 0.085 m, then runs 1.16 m AFT on its track
                       (the pop over slide 0..1/6, the run over 0.1..1: the fleet's van slide law)
     gate              liftgate, hinged at the roof's rear edge, 0 -> 80deg up and back
     hood              hinged at the cowl, 0 -> 50deg
     roll              master wheel roll, in REVOLUTIONS (cyclic)
     wFL wFR wRL wRR   per-wheel roll offsets, revolutions
     susF susR         suspension travel per axle, -1..1 (the body moves, the wheels stay down)
     steer             front-wheel steering, -1..1, Ackermann-split, +1 = full LEFT
     yaw               heading off the 45deg facing grid, DEGREES (-45..45)

   ORIGIN / PIVOT: ground-centre of the body footprint. +x curb side, +y nose, +z up.
   Doors: FL street side (-x, the driver's: left-hand drive), FR and the slider curb side (+x).

   Exposes globalThis.FamilyVanIso = { W,H,PX,DIRS,pivot,order,defaultElev, BODY,TRIM,IRON,RUBBER,
     CHROME,CLOTH,GLASSD,GLASSN,KEY, BODIES,PRESETS,CUES,G,travel,steer,FLAT_TONES, list(), dims(opts),
     resolve(opts), render(dir,opts), frames(dir,n,opts,cue), anchors(dir,opts), project(dir,p,elev) }. */
(function (root) {
  const PX = 32, S = 32;
  const W = 320, H = 256, cx = 160, groundY = 168;
  const DEG = Math.PI / 180, DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                    // ADR 0031
  const FLAT_TONES = { on: true };                  // owner ruling 2026-12-05: no dots on any art

  // ---- ramps (harbour master ramps, shared with the houses & fleet) ----
  const BODY = {
    teal:        ['#123a3a','#1b4d4b','#26635e','#357b73','#4d968b','#6cb1a4'],
    maroon:      ['#3a1517','#4e1c1f','#652528','#7c3033','#923f41','#a65253'],
    champagne:   ['#6b604c','#83775f','#9c8f75','#b4a78c','#cabea4','#ddd3bd'],
    white:       ['#8c928c','#a6aaa2','#bfc2b9','#d5d8cf','#e7e9e0','#f3f4ec'],
    blue:        ['#33454a','#43585d','#556d72','#6a848a','#849ea3','#a3b9bd'],
    silver:      ['#5a6064','#6f767a','#878e92','#a0a7aa','#b9bfc1','#d0d5d6'],
    red:         ['#4a130f','#671b14','#88271c','#a33124','#bd4230','#d25a42'],
  };
  const TRIM   = ['#8c928c','#a6aaa2','#bfc2b9','#d5d8cf','#e7e9e0','#f3f4ec'];
  const IRON   = ['#111216','#1c1e23','#2a2d33','#3a3e46','#4d525a','#636970'];
  const RUBBER = ['#121417','#191c20','#22262b','#2c3137','#383e45','#464d55'];
  const PLASTIC= ['#1c1f23','#24282d','#2e3338','#3a4046','#474e55','#565e66'];
  const CHROME = ['#4a5157','#5f696f','#7b858c','#98a2a8','#b6bec2','#d6dbdd'];
  const CLOTH  = ['#23262b','#2e3238','#3a3f46','#484e56','#575e67','#686f79'];
  const SHADE  = ['#0b0e11','#0f1418','#141a1f','#1a2128','#212a31','#28323a'];
  const GLASSD = ['#1b262b','#243238','#2f4149','#3d545c','#5d7b82','#96b6ba'];
  const GLASSN = ['#141d2b','#1d2a3d','#2a3c53','#3d5570','#6b7f9c','#95a8c0'];
  const GLOW   = ['#7a5a18','#c09a2c','#efd06a','#fdf0b6'];
  const LENSR  = ['#3a0c0a','#5a120e','#7d1c14','#a52a1d','#c93c2a','#e4573f'];
  const LENSA  = ['#4a2c07','#6d420b','#8f5a12','#b0771f','#cc9633','#e5b455'];
  const KEY    = '#1a1c22';

  // ---- shading (identical recipe to the sedan / the fleet) ----
  const GAIN = 3.1, BIAS = 2.55, EDGE = 0.16;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));
  function hex2rgb(h){ return [parseInt(h.slice(1,3),16),parseInt(h.slice(3,5),16),parseInt(h.slice(5,7),16)]; }
  function rgb2hex(r,g,b){ const h=(n)=>Math.max(0,Math.min(255,Math.round(n))).toString(16).padStart(2,'0'); return '#'+h(r)+h(g)+h(b); }
  function mix(a,b,t){ const A=hex2rgb(a),B=hex2rgb(b); return rgb2hex(A[0]+(B[0]-A[0])*t,A[1]+(B[1]-A[1])*t,A[2]+(B[2]-A[2])*t); }
  function desat(hex,t){ const [r,g,b]=hex2rgb(hex); const l=0.3*r+0.59*g+0.11*b; return rgb2hex(r+(l-r)*t,g+(l-g)*t,b+(l-b)*t); }

  function camBasis(opts){ const dir=opts.dir||0, th=dir*Math.PI/4 + (opts.yaw||0)*DEG, e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG;
    return { th, ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e) }; }
  function projVert(x,y,z,B){ const xr=x*B.ct - y*B.stt, yr=x*B.stt + y*B.ct, zr=z;
    return { xr,yr,zr, sx:cx+xr*S, sy:groundY-(yr*B.se+zr*B.ce)*S, d:(yr*B.ce-zr*B.se) }; }
  function normal(a,b,c){ const ux=b.xr-a.xr,uy=b.yr-a.yr,uz=b.zr-a.zr, vx=c.xr-a.xr,vy=c.yr-a.yr,vz=c.zr-a.zr;
    let nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx; const m=Math.hypot(nx,ny,nz)||1; return [nx/m,ny/m,nz/m]; }
  function shadeOf(n, se, ce){ return n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2]; }

  // ---- face builders (outward-normal winding, the fleet's conventions) ----
  function F(v,mat,b,db){ return { v, mat, b:b||0, db:db||0, uv:null, tex:null, flat:false }; }
  function quad(out,a,b,c,d,mat,bi,db){ out.push(F([a,b,c,d],mat,bi,db)); }
  function slab(out, pts, z, mat, b){ out.push(F(pts.map(p=>[p[0],p[1],z]), mat, b||0, 0)); }
  // wall at constant x; sgn=+1 faces +x
  function wallX(out,x,y0,y1,z0,z1,mat,b,sgn){
    if(sgn>0) quad(out,[x,y0,z0],[x,y1,z0],[x,y1,z1],[x,y0,z1],mat,b,0);
    else      quad(out,[x,y1,z0],[x,y0,z0],[x,y0,z1],[x,y1,z1],mat,b,0);
  }
  // wall at constant y; sgn=+1 faces +y
  function wallY(out,y,x0,x1,z0,z1,mat,b,sgn){
    if(sgn>0) quad(out,[x1,y,z0],[x0,y,z0],[x0,y,z1],[x1,y,z1],mat,b,0);
    else      quad(out,[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1],mat,b,0);
  }
  function boxAt(out, x0,x1,y0,y1,z0,z1, mat, b, noTop){
    b=b||0;
    wallY(out,y0,x0,x1,z0,z1,mat,b-0.30,-1);
    wallY(out,y1,x0,x1,z0,z1,mat,b+0.10,+1);
    wallX(out,x1,y0,y1,z0,z1,mat,b+0.18,+1);
    wallX(out,x0,y0,y1,z0,z1,mat,b-0.42,-1);
    if(!noTop) slab(out,[[x0,y0],[x1,y0],[x1,y1],[x0,y1]], z1, mat, b+0.34);
  }
  const sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]];
  const crs=(a,b)=>[a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]];
  const nrm=(v)=>{ const m=Math.hypot(v[0],v[1],v[2])||1; return [v[0]/m,v[1]/m,v[2]/m]; };
  // a lathed tube; `phase` (radians) turns the ring about its own axis, so a rolling wheel's
  // vertices really move with roll rather than only a texture.
  function tube(out, p0, p1, r, n, mat, b, caps, phase){
    const u=nrm(sub(p1,p0)); const a=Math.abs(u[2])>0.9?[1,0,0]:[0,0,1];
    const e1=nrm(crs(a,u)), e2=nrm(crs(u,e1)); n=n||12; b=b||0; phase=phase||0;
    const P=(i,end)=>{ const th=(i/n)*Math.PI*2+phase, c=Math.cos(th)*r, s=Math.sin(th)*r, q=end?p1:p0;
      return [q[0]+e1[0]*c+e2[0]*s, q[1]+e1[1]*c+e2[1]*s, q[2]+e1[2]*c+e2[2]*s]; };
    for(let i=0;i<n;i++){ const j=(i+1)%n; out.push(F([P(i,0),P(j,0),P(j,1),P(i,1)], mat, b, 0)); }
    if(caps!==false){ const top=[],bot=[];
      for(let i=0;i<n;i++){ top.push(P(i,1)); bot.push(P(n-1-i,0)); }
      out.push(F(top, mat, b+0.26)); out.push(F(bot, mat, b-0.5)); }
  }

  // ================= GEOMETRY — FAMILY VAN =================
  const TF=0.08, TR=0.09;                          // suspension travel per axle, metres (softer than the sedan)
  const G = {
    noseY:2.30, bumpF:[2.24,2.40], tailY:-2.30, bumpR:[-2.40,-2.24],
    cowlY:1.32, axF:1.45, axR:-1.45, wheelR:0.31, tireW:0.20, frontWX:0.76, rearWX:0.76,
    hwSide:0.90, hwRocker:0.87, beltZ:1.00, glassTop:1.62, roofZ:1.70, hwRoof:0.74,
    hoodZc:1.02, hoodZn:0.86, hwHood:0.82, fenderZc:1.00, fenderZn:0.84,
    wsBase:{y:1.30,z:1.02}, wsTop:{y:0.50,z:1.62},
    gateTop:{y:-2.16,z:1.62}, gateBelt:{y:-2.27,z:1.00}, gateFoot:{y:-2.30,z:0.50},
    gateHinge:{y:-2.16,z:1.66}, hwGate:0.76,
    doorF:[0.10,1.05], slideY:[-1.05,0.00], cPillar:-1.13, doorZ0:0.28, sillZ:0.22, floorZ:0.36,
    archF:{r:0.38, zc:0.31}, archR:{r:0.38, zc:0.31},
  };
  // tumblehome: the side plane's half-width at height z (belt -> glass top)
  const gx=(z)=> 0.86 - (0.12/(G.glassTop-G.beltZ))*(z-G.beltZ);
  // the A pillar / front door frame line on the side plane, y at height z (belt -> glass top)
  const frontEdgeY=(z)=> G.doorF[1] + (G.wsTop.y-G.doorF[1])*((z-G.beltZ)/(G.glassTop-G.beltZ));
  // the liftgate's rear edge on the side plane, y at height z
  const rearEdgeY=(z)=> G.gateBelt.y + (G.gateTop.y-G.gateBelt.y)*((z-G.beltZ)/(G.glassTop-G.beltZ));
  const ARCHES=[{yc:G.axF, r:G.archF.r, zc:G.archF.zc},{yc:G.axR, r:G.archR.r, zc:G.archR.zc}];

  const BODIES = {
    familyVan: { key:'familyVan', label:'Family Van', kind:'minivan',
      loa:+(G.bumpF[1]-G.bumpR[0]).toFixed(2), bodyL:+(G.noseY-G.tailY).toFixed(2),
      width:+(G.hwSide*2).toFixed(2), bodyW:+(G.hwSide*2).toFixed(2),
      height:G.roofZ, wheelbase:+(G.axF-G.axR).toFixed(2), wheels:4 },
  };

  // ---- steering: the front pair yaw about their own vertical axes, Ackermann-split ----
  const STEER_MAX = 32.8;                                 // inner wheel, degrees, at full lock
  function steerAngles(v){
    if(!v) return { L:0, R:0 };
    const inner = Math.abs(v)*STEER_MAX*DEG;
    const outer = Math.atan(1/(1/Math.tan(inner) + (G.frontWX*2)/(G.axF-G.axR)));
    const i=inner/DEG, o=outer/DEG;
    return v>0 ? { L:+i, R:+o } : { L:-o, R:-i };
  }

  const PRESETS = {
    harbourTeal: { paint:'teal',      weather:0.18 },
    maroon:      { paint:'maroon',    weather:0.20 },
    champagne:   { paint:'champagne', weather:0.20 },
    plainWhite:  { paint:'white',     weather:0.16 },
    slideOpen:   { paint:'teal',      weather:0.18, slide:1 },
    gateUp:      { paint:'maroon',    weather:0.20, gate:1 },
  };
  const CUES = {
    doors: (t)=>({ dFL:t, dFR:t, slide:t }),
    slide: (t)=>({ slide:t }),
    gate:  (t)=>({ gate:t }),
    hood:  (t)=>({ hood:t }),
    roll:  (t)=>({ roll:t }),
    steer: (t)=>({ steer:t*2-1 }),
    turn:  (t)=>({ steer:Math.sin(t*Math.PI*2), yaw:Math.sin(t*Math.PI*2)*14, roll:t }),
    bounce:(t)=>({ susF:Math.sin(t*Math.PI*2)*0.7, susR:Math.sin(t*Math.PI*2+1.3)*0.7, roll:t }),
  };

  function resolve(opts){
    opts=opts||{};
    const g=(k,d)=> opts[k]!=null?opts[k]:d;
    const c01=(v)=>Math.max(0,Math.min(1,v)), c11=(v)=>Math.max(-1,Math.min(1,v));
    return {
      body:'familyVan', B:BODIES.familyVan,
      paint: opts.paint||'teal', weather:g('weather',0.18),
      hood:c01(g('hood',0)), gate:c01(g('gate',0)), slide:c01(g('slide',0)),
      dFL:c01(g('dFL',0)), dFR:c01(g('dFR',0)),
      roll:g('roll',0), wFL:g('wFL',0), wFR:g('wFR',0), wRL:g('wRL',0), wRR:g('wRR',0),
      susF:c11(g('susF',0)), susR:c11(g('susR',0)),
      steer:c11(g('steer',0)), yaw:Math.max(-45,Math.min(45,g('yaw',0))),
      mirrors:g('mirrors',true),
      flat: opts.flat!=null?!!opts.flat:FLAT_TONES.on,
      night:!!opts.night, outline: opts.outline!=null?!!opts.outline:KEYLINE_DEFAULT };
  }
  function dims(opts){ const s=resolve(opts); return Object.assign({ travelF:TF, travelR:TR }, s.B); }

  const hingeZ=(p,hx,hy,ca,sa)=>{ const dx=p[0]-hx, dy=p[1]-hy; return [hx+dx*ca-dy*sa, hy+dx*sa+dy*ca, p[2]]; };
  const rotX=(p,hy,hz,ca,sa)=>{ const dy=p[1]-hy, dz=p[2]-hz; return [p[0], hy+dy*ca-dz*sa, hz+dy*sa+dz*ca]; };
  function part(out, fn, xf){
    const T=[]; fn(T);
    if(xf) for(const f of T) f.v=f.v.map(xf);
    for(const f of T) out.push(f);
  }

  // vertical side panel with wheel-arch openings cut out (strips along y)
  function archPanel(out, x, y0,y1, z0,z1, mat, b, sgn, arches){
    const step=0.06;
    for(let ya=y0; ya<y1-1e-6; ya+=step){
      const yb=Math.min(y1, ya+step);
      const top=(y)=>{ let zb=z0;
        for(const A of arches){ const d=Math.abs(y-A.yc); if(d<A.r){ zb=Math.max(zb, A.zc+Math.sqrt(A.r*A.r-d*d)); } }
        return Math.min(zb, z1); };
      const za=top(ya), zb2=top(yb);
      if(za>=z1-1e-4 && zb2>=z1-1e-4) continue;
      if(sgn>0) out.push(F([[x,ya,za],[x,yb,zb2],[x,yb,z1],[x,ya,z1]],mat,b,0));
      else      out.push(F([[x,yb,zb2],[x,ya,za],[x,ya,z1],[x,yb,z1]],mat,b,0));
    }
  }
  // a polygon on the canted side plane x = sx*gx(z); pts are [y,z] pairs, listed in +x winding order
  function sidePoly(out, sx, pts, mat, b, off){
    off=off||0;
    const P=pts.map(([y,z])=>[sx*(gx(z)+off), y, z]);
    out.push(F(sx>0?P:P.slice().reverse(), mat, b||0, 0));
  }
  // a window on the side plane: a body-colour frame and the glass inset on it. Edges are y(z) lines.
  function sideWindow(out, sx, yLo, yHi, frameMat, bFrame, bGlass, inset){
    inset=inset||0.04;
    const z0=G.beltZ, z1=G.glassTop, g0=z0+0.05, g1=z1-0.04;
    sidePoly(out, sx, [[yLo(z0),z0],[yHi(z0),z0],[yHi(z1),z1],[yLo(z1),z1]], frameMat, bFrame);
    sidePoly(out, sx, [[yLo(g0)+inset,g0],[yHi(g0)-inset,g0],[yHi(g1)-inset,g1],[yLo(g1)+inset,g1]], 'glass', bGlass, 0.010);
  }
  const K=(v)=>()=>v;                               // a vertical window edge

  // ---- floor pan, axles, bumpers, exhaust ----
  function buildUnder(out,s){
    slab(out, [[-0.84,-2.24],[0.84,-2.24],[0.84,2.22],[-0.84,2.22]], G.sillZ, 'iron', -0.6);
    for(const sx of [-1,1]) wallX(out, sx*G.hwRocker, G.cPillar+0.06, G.doorF[1], G.sillZ, G.doorZ0, 'plastic', sx>0?0.05:-0.45, sx);
    // bumpers: moulded dark plastic; the rubber rub strip runs to the bottom edge, so the lower
    // edge is one flat tone (the sedan's lesson: a thin band under the strip stepped into a checker)
    boxAt(out, -0.90,0.90, G.bumpF[0], G.bumpF[1], 0.24, 0.48, 'plastic', 0.05);
    boxAt(out, -0.90,0.90, G.bumpR[0], G.bumpR[1], 0.24, 0.48, 'plastic', 0.05);
    wallY(out, G.bumpF[1]+0.006, -0.88, 0.88, 0.24, 0.38, 'rubber', -0.2, +1);
    wallY(out, G.bumpR[0]-0.006, -0.88, 0.88, 0.24, 0.38, 'rubber', -0.2, -1);
    for(const sx of [-1,1]){
      wallX(out, sx*0.906, G.bumpF[0], G.bumpF[1]-0.02, 0.24, 0.38, 'rubber', -0.2, sx);
      wallX(out, sx*0.906, G.bumpR[0]+0.02, G.bumpR[1], 0.24, 0.38, 'rubber', -0.2, sx);
    }
    tube(out,[-0.52,-2.24,0.20],[-0.52,-2.44,0.20],0.03,8,'iron',0.1);     // exhaust tip, street side
  }

  // ---- front clip: fenders, sloped nose, grille, lamps, engine bay ----
  function buildFront(out,s){
    const yN=G.noseY;
    for(const sx of [-1,1]){
      archPanel(out, sx*G.hwSide, G.doorF[1], yN, G.doorZ0, G.fenderZn, 'paint', sx>0?0.18:-0.42, sx, ARCHES);
      // the upper fender: belt-high at the door, then falling with the hood line to the nose
      const up=[[G.doorF[1],G.fenderZn],[yN,G.fenderZn],[G.cowlY,G.fenderZc],[G.doorF[1],G.fenderZc]];
      const P=up.map(([y,z])=>[sx*G.hwSide,y,z]);
      out.push(F(sx>0?P:P.slice().reverse(),'paint',sx>0?0.18:-0.42,0));
      // fender top strip beside the hood, following the slope
      if(sx>0) quad(out,[G.hwHood,G.cowlY,G.hoodZc],[G.hwSide,G.cowlY,G.fenderZc],[G.hwSide,yN,G.fenderZn],[G.hwHood,yN,G.hoodZn],'paint',0.30);
      else     quad(out,[-G.hwSide,G.cowlY,G.fenderZc],[-G.hwHood,G.cowlY,G.hoodZc],[-G.hwHood,yN,G.hoodZn],[-G.hwSide,yN,G.fenderZn],'paint',0.30);
      // arch liners: an inner wall behind the tyre and a roof over it — never in front of the wheel
      wallX(out, sx*0.62, G.axF-G.archF.r, G.axF+G.archF.r, 0.31, G.archF.zc+G.archF.r, 'shade', -0.85, sx);
      wallX(out, sx*0.62, G.axR-G.archR.r, G.axR+G.archR.r, 0.31, G.archR.zc+G.archR.r, 'shade', -0.85, sx);
      // wrap-round indicator at the front corner
      boxAt(out, Math.min(sx*0.82,sx*0.902), Math.max(sx*0.82,sx*0.902), yN-0.10, yN+0.005, 0.64, 0.76, 'lensA', 0.3, true);
    }
    // grille: one slim dark slot between the lamps (a slat would be thinner than a pixel and flicker)
    wallY(out, yN-0.01, -0.34, 0.34, 0.65, 0.75, 'grille', -0.4, +1);
    // wide flush headlamps
    for(const sx of [-1,1])
      wallY(out, yN+0.004, Math.min(sx*0.36,sx*0.82), Math.max(sx*0.36,sx*0.82), 0.64, 0.76, s.night?'glow':'head', 0.25, +1);
    wallY(out, yN, -G.hwSide, G.hwSide, 0.75, G.hoodZn, 'paint', 0.05, +1);      // header panel, up to the hood line
    // (header and valance overlap the lamps by a centimetre: the lamps stand proud, and an exact
    //  shared edge left pixel gaps that let the dark engine bay show through as dots)
    wallY(out, yN, -G.hwSide, G.hwSide, 0.48, 0.65, 'paint', -0.25, +1);        // valance
    for(const sx of [-1,1]) wallY(out, yN, Math.min(sx*0.82,sx*G.hwSide), Math.max(sx*0.82,sx*G.hwSide), 0.64, 0.76, 'paint', -0.05, +1);
    for(const sx of [-1,1]) wallY(out, yN, Math.min(sx*0.34,sx*0.36), Math.max(sx*0.34,sx*0.36), 0.64, 0.76, 'paint', -0.05, +1);
    // engine bay walls (seen when the hood is up)
    wallX(out, 0.80, G.cowlY, yN-0.05, 0.44, G.hoodZn, 'shade', -0.8, -1);
    wallX(out,-0.80, G.cowlY, yN-0.05, 0.44, G.hoodZn, 'shade', -0.8, +1);
    wallY(out, yN-0.06, -0.80, 0.80, 0.44, 0.82, 'shade', -0.8, -1);
    wallY(out, G.cowlY+0.02, -0.80, 0.80, 0.44, G.hoodZc-0.12, 'paint', 0.30, +1);   // the bulkhead, painted like the cowl and kept under the hood's rear edge, so a seam pixel reads as body colour
    boxAt(out, -0.44,0.30, 1.50, 2.02, 0.46, 0.80, 'iron', -0.3);              // transverse engine
    boxAt(out, -0.72,-0.50, 1.92, 2.16, 0.52, 0.72, 'plastic', -0.2);          // battery
    // cowl panel between the hood hinge and the windshield, in body colour: a dark strip this thin breaks into dots.
    // It runs on 6 cm under the hood's rear edge and sits 2 cm below it: a shared edge there left pixel cracks that
    // showed the engine bay through as dots along the windshield seam from the rear corners.
    slab(out, [[-0.84,G.wsBase.y-0.04],[0.84,G.wsBase.y-0.04],[0.84,G.cowlY+0.08],[-0.84,G.cowlY+0.08]], G.hoodZc-0.02, 'paint', 0.30);
  }

  function buildHood(out,s){
    const a=s.hood*50*DEG, ca=Math.cos(a), sa=Math.sin(a);
    part(out,(T)=>{
      const zc=G.hoodZc, zn=G.hoodZn, y0=G.cowlY+0.02, y1=G.noseY-0.02;
      quad(T, [0,y0,zc+0.02],[G.hwHood,y0,zc],[G.hwHood,y1,zn],[0,y1,zn+0.02], 'paint', 0.34);
      quad(T, [-G.hwHood,y0,zc],[0,y0,zc+0.02],[0,y1,zn+0.02],[-G.hwHood,y1,zn], 'paint', 0.34);
      wallY(T, y1, -G.hwHood, G.hwHood, zn-0.04, zn, 'paint', 0.0, +1);
      // the underside starts clear of the rear edge and sits 4 cm down, so nothing of it reaches the windshield seam
      const yu=y0+0.08, zu=zc-0.04-(zc-zn)*0.08/(y1-y0);
      quad(T, [G.hwHood-0.04,yu,zu-0.02],[0,yu,zu],[0,y1-0.04,zn-0.03],[G.hwHood-0.04,y1-0.04,zn-0.05], 'leaf', -0.9);
      quad(T, [0,yu,zu],[-G.hwHood+0.04,yu,zu-0.02],[-G.hwHood+0.04,y1-0.04,zn-0.05],[0,y1-0.04,zn-0.03], 'leaf', -0.9);
    }, (p)=>rotX(p, G.cowlY+0.02, G.hoodZc, ca, sa));
  }

  // ---- greenhouse: windshield, pillars, roof, the fixed side windows, the tail ----
  function buildCabin(out,s){
    const wb=G.wsBase, wt=G.wsTop;
    const wsQ=(x0b,x1b,x0t,x1t,mat,b)=> quad(out,[x1b,wb.y,wb.z],[x0b,wb.y,wb.z],[x0t,wt.y,wt.z],[x1t,wt.y,wt.z],mat,b);
    wsQ(-0.78,0.78,-0.64,0.64,'glass',-1.00);
    wsQ(0.78,gx(wb.z),0.64,gx(wt.z),'paint',0.10); wsQ(-gx(wb.z),-0.78,-gx(wt.z),-0.64,'paint',0.10);
    // roof, eave to eave, windshield top to the liftgate header
    boxAt(out, -G.hwRoof, G.hwRoof, G.gateTop.y, wt.y, G.glassTop, G.roofZ, 'paint', 0.05);
    for(const sx of [-1,1]){
      // front quarter: a small fixed vent glass between the door frame and the A pillar
      const vent=[[G.doorF[1],G.beltZ],[wb.y,G.beltZ],[wt.y,G.glassTop]];
      sidePoly(out, sx, vent, 'paint', sx>0?0.10:-0.48);
      const cy=(vent[0][0]+vent[1][0]+vent[2][0])/3, cz=(vent[0][1]+vent[1][1]+vent[2][1])/3;
      sidePoly(out, sx, vent.map(([y,z])=>[cy+(y-cy)*0.62, cz+(z-cz)*0.62]), 'glass', sx>0?-0.9:-1.1, 0.010);
      // the belt ledge between the front door and the cowl
      slab(out, sx>0?[[gx(G.beltZ),G.doorF[1]],[G.hwSide,G.doorF[1]],[G.hwSide,G.cowlY],[gx(G.beltZ),G.cowlY]]
                    :[[-G.hwSide,G.doorF[1]],[-gx(G.beltZ),G.doorF[1]],[-gx(G.beltZ),G.cowlY],[-G.hwSide,G.cowlY]], G.beltZ, 'paint', 0.30);
      // B pillar: blacked out above the belt, body colour below it
      sidePoly(out, sx, [[G.slideY[1],G.beltZ],[G.doorF[0],G.beltZ],[G.doorF[0],G.glassTop],[G.slideY[1],G.glassTop]], 'plastic', sx>0?-0.1:-0.5, 0.004);
      wallX(out, sx*G.hwSide, G.slideY[1], G.doorF[0], G.doorZ0, G.beltZ, 'paint', sx>0?0.18:-0.42, sx);
      // rear quarter (row three), with the C pillar in body colour ahead of it and the liftgate behind
      sideWindow(out, sx, rearEdgeY, K(G.slideY[0]), 'paint', sx>0?0.12:-0.46, sx>0?-0.9:-1.1, 0.08);
      archPanel(out, sx*G.hwSide, G.tailY, G.slideY[0], G.doorZ0, G.beltZ, 'paint', sx>0?0.18:-0.42, sx, ARCHES);
      slab(out, sx>0?[[gx(G.beltZ),G.tailY],[G.hwSide,G.tailY],[G.hwSide,G.slideY[0]],[gx(G.beltZ),G.slideY[0]]]
                    :[[-G.hwSide,G.tailY],[-gx(G.beltZ),G.tailY],[-gx(G.beltZ),G.slideY[0]],[-G.hwSide,G.slideY[0]]], G.beltZ, 'paint', 0.30);
      slab(out, sx>0?[[gx(G.beltZ),G.slideY[1]],[G.hwSide,G.slideY[1]],[G.hwSide,G.doorF[0]],[gx(G.beltZ),G.doorF[0]]]
                    :[[-G.hwSide,G.slideY[1]],[-gx(G.beltZ),G.slideY[1]],[-gx(G.beltZ),G.doorF[0]],[-G.hwSide,G.doorF[0]]], G.beltZ, 'paint', 0.30);
    }
    // street side: no slider, so the middle row is a fixed panel and window
    sideWindow(out, -1, K(G.slideY[0]), K(G.slideY[1]), 'paint', -0.48, -1.1, 0.06);
    wallX(out, -G.hwSide, G.slideY[0], G.slideY[1], G.doorZ0, G.beltZ, 'paint', -0.42, -1);
    slab(out, [[-G.hwSide,G.slideY[0]],[-gx(G.beltZ),G.slideY[0]],[-gx(G.beltZ),G.slideY[1]],[-G.hwSide,G.slideY[1]]], G.beltZ, 'paint', 0.30);
    wallX(out, -(G.hwSide+0.008), G.slideY[0]+0.02, G.slideY[1]-0.02, 0.48, 0.56, 'plastic', -0.2, -1);
    // curb side: the slider's track, a thin dark rail under the rear quarter glass
    boxAt(out, G.hwSide-0.004, G.hwSide+0.012, -2.06, G.slideY[0], G.beltZ-0.06, G.beltZ-0.03, 'plastic', -0.1);

    // tail: the D pillars either side of the liftgate carry tall lamps; a body-colour sill under the gate
    const yT=G.tailY, hg=G.hwGate;
    for(const sx of [-1,1]){
      const a=Math.min(sx*hg,sx*G.hwSide), b=Math.max(sx*hg,sx*G.hwSide);
      wallY(out, yT, a, b, 0.48, G.beltZ, 'paint', -0.30, -1);
      wallY(out, yT-0.004, Math.min(sx*(hg+0.01),sx*(G.hwSide-0.02)), Math.max(sx*(hg+0.01),sx*(G.hwSide-0.02)), 0.60, 0.96, 'lensR', 0.20, -1);
      wallY(out, yT-0.006, Math.min(sx*(hg+0.01),sx*(G.hwSide-0.02)), Math.max(sx*(hg+0.01),sx*(G.hwSide-0.02)), 0.60, 0.68, 'lensA', 0.20, -1);
      // upper D pillar: on the gate's slope, from the gate edge to the side plane
      const ub=G.gateBelt, ut=G.gateTop;
      if(sx>0) quad(out,[gx(G.beltZ),ub.y,ub.z],[hg,ub.y,ub.z],[hg,ut.y,ut.z],[gx(G.glassTop),ut.y,ut.z],'paint',-0.30);
      else     quad(out,[-hg,ub.y,ub.z],[-gx(G.beltZ),ub.y,ub.z],[-gx(G.glassTop),ut.y,ut.z],[-hg,ut.y,ut.z],'paint',-0.30);
    }
    wallY(out, yT, -hg, hg, 0.46, G.gateFoot.z, 'paint', -0.30, -1);              // sill under the gate
    // interior liners & floor (what an open door, the slider or the liftgate reveals)
    wallX(out, 0.82, -2.20, G.cowlY-0.14, G.floorZ, G.beltZ, 'shade', -0.9, -1);   // stops short of the windshield's base corners
    wallX(out,-0.82, -2.20, G.cowlY-0.14, G.floorZ, G.beltZ, 'shade', -0.9, +1);
    slab(out, [[-0.84,-2.24],[0.84,-2.24],[0.84,G.cowlY-0.04],[-0.84,G.cowlY-0.04]], G.floorZ, 'shade', -0.6);
    wallY(out, -2.22, -0.84, 0.84, G.floorZ, G.gateFoot.z, 'shade', -0.9, +1);
  }

  function buildInterior(out,s){
    boxAt(out, -0.74,0.74, 0.90, 1.16, 0.80, 0.96, 'dash', -0.4);               // dash, kept well under the glass and the cowl
    tube(out, [-0.38,0.98,0.98],[-0.38,0.92,1.04], 0.17, 10, 'dash', -0.2);      // wheel, left-hand drive
    for(const sx of [-1,1]){
      boxAt(out, sx*0.14, sx*0.68, 0.18, 0.62, 0.40, 0.58, 'cloth', -0.45);      // front buckets
      boxAt(out, sx*0.14, sx*0.68, 0.08, 0.22, 0.58, 1.16, 'cloth', -0.55);
    }
    boxAt(out, -0.74,0.74, -0.80,-0.40, 0.40, 0.58, 'cloth', -0.5);              // middle bench
    boxAt(out, -0.74,0.74, -0.92,-0.78, 0.58, 1.12, 'cloth', -0.6);
    boxAt(out, -0.78,0.78, -1.86,-1.46, 0.40, 0.58, 'cloth', -0.5);              // rear bench
    boxAt(out, -0.78,0.78, -1.98,-1.84, 0.58, 1.12, 'cloth', -0.6);
  }

  // ---- front doors (each hinged on its forward edge; mirrors ride them) ----
  function buildDoors(out,s){
    const defs=[ { side:+1, pose:s.dFR }, { side:-1, pose:s.dFL } ];
    const y0=G.doorF[0], y1=G.doorF[1];
    for(const d of defs){
      const sx=d.side;
      const a=sx*d.pose*64*DEG, ca=Math.cos(a), sa=Math.sin(a);
      const hx=sx*G.hwSide, hy=y1;
      // jambs + sill (static, seen when open)
      wallY(out, y1, Math.min(sx*0.82,sx*0.88), Math.max(sx*0.82,sx*0.88), G.doorZ0, G.beltZ, 'leaf', -0.5, -1);
      wallY(out, y0, Math.min(sx*0.82,sx*0.88), Math.max(sx*0.82,sx*0.88), G.doorZ0, G.beltZ, 'leaf', -0.6, +1);
      slab(out, sx>0?[[0.82,y0],[0.88,y0],[0.88,y1],[0.82,y1]]:[[-0.88,y0],[-0.82,y0],[-0.82,y1],[-0.88,y1]], G.doorZ0-0.01, 'leaf', -0.55);
      part(out,(T)=>{
        wallX(T, sx*G.hwSide, y0, y1, G.doorZ0, G.beltZ, 'paint', sx>0?0.18:-0.42, sx);
        slab(T, sx>0?[[gx(G.beltZ),y0],[G.hwSide,y0],[G.hwSide,y1],[gx(G.beltZ),y1]]:[[-G.hwSide,y0],[-gx(G.beltZ),y0],[-gx(G.beltZ),y1],[-G.hwSide,y1]], G.beltZ, 'paint', 0.30);
        wallX(T, sx*(G.hwSide+0.008), y0+0.02, y1-0.02, 0.48, 0.56, 'plastic', -0.2, sx);   // body-side rub strip
        // upper frame and glass on the canted side plane; the front edge follows the A pillar
        sideWindow(T, sx, K(y0), frontEdgeY, 'paint', sx>0?0.10:-0.48, sx>0?-0.9:-1.1, 0.045);
        wallX(T, sx*0.84, y0+0.02, y1-0.02, G.doorZ0+0.04, G.beltZ, 'leaf', -0.7, -sx);       // inner panel
        boxAt(T, Math.min(sx*0.90,sx*0.918), Math.max(sx*0.90,sx*0.918), y0+0.06, y0+0.20, 0.86, 0.89, 'plastic', 0.1);
        if(s.mirrors){
          boxAt(T, Math.min(sx*0.88,sx*1.03), Math.max(sx*0.88,sx*1.03), y1-0.22, y1-0.06, 1.04, 1.18, 'plastic', -0.05);
          wallY(T, y1-0.225, Math.min(sx*0.90,sx*1.02), Math.max(sx*0.90,sx*1.02), 1.05, 1.17, 'glass', -0.2, -1);
        }
      }, (p)=>hingeZ(p, hx, hy, ca, sa));
    }
  }

  // ---- curb-side sliding door (the fleet's van slide law: pop out, then run aft) ----
  function buildSlide(out,s){
    const y0=G.slideY[0], y1=G.slideY[1];
    // jambs + sill + opening reveal
    wallY(out, y1, 0.82, 0.88, G.doorZ0, G.beltZ, 'leaf', -0.5, -1);
    wallY(out, y0, 0.82, 0.88, G.doorZ0, G.beltZ, 'leaf', -0.6, +1);
    slab(out, [[0.82,y0],[0.88,y0],[0.88,y1],[0.82,y1]], G.doorZ0-0.01, 'leaf', -0.55);
    const outT = 0.085*Math.min(1, s.slide*6), aft = 1.16*Math.max(0, (s.slide-0.10)/0.90);
    part(out,(T)=>{
      wallX(T, G.hwSide, y0, y1, G.doorZ0, G.beltZ, 'paint', 0.18, +1);
      slab(T, [[gx(G.beltZ),y0],[G.hwSide,y0],[G.hwSide,y1],[gx(G.beltZ),y1]], G.beltZ, 'paint', 0.30);
      wallX(T, G.hwSide+0.008, y0+0.02, y1-0.02, 0.48, 0.56, 'plastic', -0.2, +1);          // rub strip
      sideWindow(T, +1, K(y0), K(y1), 'paint', 0.10, -0.9, 0.06);                            // row two
      wallX(T, 0.84, y0+0.02, y1-0.02, G.doorZ0+0.04, G.beltZ, 'leaf', -0.7, -1);           // inner panel
      boxAt(T, 0.90, 0.918, y1-0.22, y1-0.08, 0.86, 0.89, 'plastic', 0.1);                   // pull handle, front edge
    }, (p)=>[p[0]+outT, p[1]-aft, p[2]]);
  }

  // ---- liftgate (hinged at the roof's rear edge; swings up and back) ----
  function buildGate(out,s){
    const a=-s.gate*80*DEG, ca=Math.cos(a), sa=Math.sin(a);
    const hg=G.hwGate, ut=G.gateTop, ub=G.gateBelt, uf=G.gateFoot;
    part(out,(T)=>{
      // upper: a body-colour frame with the big rear glass inset
      quad(T,[-hg,ub.y,ub.z],[hg,ub.y,ub.z],[hg,ut.y,ut.z],[-hg,ut.y,ut.z],'paint',-0.30);
      const lerp=(t)=>({ y:ub.y+(ut.y-ub.y)*t, z:ub.z+(ut.z-ub.z)*t });
      const g0=lerp(0.10), g1=lerp(0.92);
      quad(T,[-(hg-0.07),g0.y-0.006,g0.z],[hg-0.07,g0.y-0.006,g0.z],[hg-0.09,g1.y-0.006,g1.z],[-(hg-0.09),g1.y-0.006,g1.z],'glass',-1.40);
      // lower: body-colour panel down to the foot, with a dark pull strip and a blank plate panel
      quad(T,[-hg,uf.y,uf.z],[hg,uf.y,uf.z],[hg,ub.y,ub.z],[-hg,ub.y,ub.z],'paint',-0.30);
      const lf=(z)=> uf.y+(ub.y-uf.y)*((z-uf.z)/(ub.z-uf.z));
      quad(T,[-0.30,lf(0.86)-0.008,0.86],[0.30,lf(0.86)-0.008,0.86],[0.30,lf(0.90)-0.008,0.90],[-0.30,lf(0.90)-0.008,0.90],'plastic',-0.1);
      quad(T,[-0.20,lf(0.60)-0.008,0.60],[0.20,lf(0.60)-0.008,0.60],[0.20,lf(0.70)-0.008,0.70],[-0.20,lf(0.70)-0.008,0.70],'trim',-0.1);
      // the inside skin, seen when it is up
      quad(T,[hg,ub.y+0.03,ub.z],[-hg,ub.y+0.03,ub.z],[-hg,ut.y+0.03,ut.z],[hg,ut.y+0.03,ut.z],'leaf',-0.9);
      quad(T,[hg,uf.y+0.03,uf.z],[-hg,uf.y+0.03,uf.z],[-hg,ub.y+0.03,ub.z],[hg,ub.y+0.03,ub.z],'leaf',-0.9);
    }, (p)=>rotX(p, G.gateHinge.y, G.gateHinge.z, ca, sa));
  }

  // ---- wheels (the rolling group — untouched by suspension) ----
  function wheelAt(out, xc, yc, sxOut, roll, yawDeg){
    if(yawDeg){ const a=yawDeg*DEG, ca=Math.cos(a), sa=Math.sin(a);
      part(out,(T)=>wheelAt(T,xc,yc,sxOut,roll,0),(p)=>hingeZ(p,xc,yc,ca,sa)); return; }
    const r=G.wheelR, w=G.tireW, ph=roll*2*Math.PI;
    // brake backing plate + caliper: they STEER with the corner but never roll (the knuckle)
    const xb=xc-sxOut*(w/2+0.02);
    tube(out,[xb,yc,r],[xb-sxOut*0.03,yc,r], 0.17, 10, 'iron', -0.3);
    boxAt(out, Math.min(xb,xb-sxOut*0.05), Math.max(xb,xb-sxOut*0.05), yc+0.08, yc+0.18, r+0.02, r+0.14, 'iron', -0.2);
    // tyre and steel wheel with a plain plastic cover; all of it turns with roll
    tube(out,[xc-w/2,yc,r],[xc+w/2,yc,r], r, 14, 'rubber', -0.05, true, ph);
    const xf=xc+sxOut*(w/2+0.008);
    tube(out,[xc+sxOut*(w/2-0.02),yc,r],[xf,yc,r], r*0.70, 14, 'alloy', 0.30, true, ph);
    for(let k=0;k<6;k++){ const th=ph+k*Math.PI/3, py=yc+Math.cos(th)*0.13, pz=r+Math.sin(th)*0.13;
      tube(out,[xf,py,pz],[xf+sxOut*0.008,py,pz],0.035,5,'shade',-0.6,true,ph); }
    { const th=ph+Math.PI/6, py=yc+Math.cos(th)*0.17, pz=r+Math.sin(th)*0.17;
      tube(out,[xf,py,pz],[xf+sxOut*0.01,py,pz],0.016,5,'iron',-0.4,true,ph); }
    tube(out,[xf,yc,r],[xf+sxOut*0.02,yc,r],0.05,10,'alloy',0.45,true,ph);       // centre cap
  }
  function buildWheels(out,s){
    const st=steerAngles(s.steer);
    tube(out,[-0.62,G.axF,G.wheelR],[0.62,G.axF,G.wheelR],0.035,8,'iron',-0.25);
    tube(out,[-0.62,G.axR,G.wheelR],[0.62,G.axR,G.wheelR],0.040,8,'iron',-0.25);
    wheelAt(out,  G.frontWX, G.axF, +1, s.roll+s.wFR, st.R);
    wheelAt(out, -G.frontWX, G.axF, -1, s.roll+s.wFL, st.L);
    wheelAt(out,  G.rearWX,  G.axR, +1, s.roll+s.wRR, 0);
    wheelAt(out, -G.rearWX,  G.axR, -1, s.roll+s.wRL, 0);
  }

  function build(s){
    const body=[], rolling=[];
    buildUnder(body,s); buildFront(body,s); buildHood(body,s);
    buildCabin(body,s); buildInterior(body,s); buildDoors(body,s); buildSlide(body,s); buildGate(body,s);
    buildWheels(rolling,s);
    const dz=(y)=>{ const t=(y-G.axR)/(G.axF-G.axR); return -(s.susF*TF)*t - (s.susR*TR)*(1-t); };
    for(const f of body) f.v=f.v.map(p=>[p[0],p[1],p[2]+dz(p[1])]);
    return body.concat(rolling);
  }

  // ---- materials (paint FIRST: the packer's default index) ----
  function makeMats(s){
    const wx=s.weather, night=s.night;
    const grime=r=>r.map(c=>mix(desat(c,wx*0.24),'#3a3128',wx*0.12));
    const rust =r=>r.map(c=>mix(c,'#6d3417',wx*0.26));
    const cool =r=>night?r.map(c=>mix(desat(c,0.30),'#1b2740',0.40)):r;
    const t=r=>cool(grime(r)), tm=r=>cool(rust(grime(r)));
    const paintRamp=BODY[s.paint]||BODY.teal;
    return {
      paint  :{ ramp:t(paintRamp), polish:0.22 },
      trim   :{ ramp:t(TRIM) },
      leaf   :{ ramp:cool(TRIM.map(c=>mix(desat(c,0.34),'#4a4f52',0.40))) },
      dash   :{ ramp:cool(RUBBER.map(c=>mix(c,'#4a4f52',0.20))) },
      cloth  :{ ramp:cool(CLOTH) }, shade:{ ramp:cool(SHADE) },
      iron   :{ ramp:tm(IRON) },
      plastic:{ ramp:t(PLASTIC) },
      alloy  :{ ramp:t(CHROME.map(c=>desat(c,0.15))) },
      rubber :{ ramp:t(RUBBER) }, grille:{ ramp:t(IRON) },
      lensR  :{ ramp:night?LENSR.slice(2):LENSR }, lensA:{ ramp:night?LENSA.slice(2):LENSA },
      head   :{ ramp:GLASSD.map(c=>mix(c,'#dfe6e2',0.35)) },
      glass  :{ ramp:night?GLASSN:GLASSD },
      glow   :{ ramp:night?GLOW:['#5f6a5e','#8d9a8b','#b6c2b0','#d3ddcb'] },
    };
  }

  // ---- rasteriser (fleet recipe; flat tones by default, no weather speckle) ----
  function paint(faces, B, MATS, s){
    const N=W*H, zbuf=new Float32Array(N).fill(Infinity), dep=new Float32Array(N);
    const rbuf=new Array(N).fill(null), ibuf=new Int16Array(N), nbuf=new Array(N).fill(null);
    for(const f of faces){
      const rv=f.v.map(([x,y,z])=>projVert(x,y,z,B));
      let n=normal(rv[0],rv[1],rv[2]); let sh=shadeOf(n, B.se, B.ce);
      if(sh<0 && f.b<=-0.8) sh=shadeOf([-n[0],-n[1],-n[2]], B.se, B.ce)*0.9;
      const M=MATS[f.mat]||MATS.paint, ramp=M.ramp, flat=f.flat||s.flat;
      let fi=sh*GAIN+BIAS+f.b;
      if(M.polish) fi += M.polish*(1.55*n[2] + 0.50*Math.max(0,1-Math.abs(n[2])/0.30)*Math.max(0,Math.min(1,sh*2)));
      for(let t=1;t+1<rv.length;t++) fillTri(rv[0],rv[t],rv[t+1]);
      function fillTri(a,b,c){
        const minX=Math.max(0,Math.floor(Math.min(a.sx,b.sx,c.sx))), maxX=Math.min(W-1,Math.ceil(Math.max(a.sx,b.sx,c.sx)));
        const minY=Math.max(0,Math.floor(Math.min(a.sy,b.sy,c.sy))), maxY=Math.min(H-1,Math.ceil(Math.max(a.sy,b.sy,c.sy)));
        const area=(b.sx-a.sx)*(c.sy-a.sy)-(c.sx-a.sx)*(b.sy-a.sy); if(Math.abs(area)<1e-6) return;
        for(let y=minY;y<=maxY;y++) for(let x=minX;x<=maxX;x++){ const px=x+0.5, py=y+0.5;
          const w0=((b.sx-px)*(c.sy-py)-(c.sx-px)*(b.sy-py))/area, w1=((c.sx-px)*(a.sy-py)-(a.sx-px)*(c.sy-py))/area, w2=1-w0-w1;
          if(w0<-0.001||w1<-0.001||w2<-0.001) continue;
          const d=w0*a.d+w1*b.d+w2*c.d, deff=d-f.db, i=y*W+x;
          if(deff<zbuf[i]){ zbuf[i]=deff; dep[i]=d; nbuf[i]=f.mat;
            let idx; if(flat){ idx=Math.round(fi); } else { const base=Math.floor(fi); idx=base+((fi-base)>BAYER[x&3][y&3]?1:0); }
            idx=Math.max(0,Math.min(ramp.length-1,idx)); rbuf[i]=ramp; ibuf[i]=idx; } }
      }
    }
    return { rbuf, ibuf, nbuf, dep };
  }
  function post(bufs, s){
    const { rbuf, ibuf, nbuf, dep }=bufs, N=W*H, out=new Array(N).fill(null);
    for(let i=0;i<N;i++){ if(rbuf[i]) out[i]=rbuf[i][ibuf[i]]; }
    for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x; if(!rbuf[i]) continue;
      for(const [dx,dy] of [[1,0],[0,1]]){ const nx=x+dx,ny=y+dy; if(nx>=W||ny>=H) continue; const j=ny*W+nx; if(!rbuf[j]) continue;
        if(Math.abs(dep[i]-dep[j])>EDGE){ const far=dep[i]>dep[j]?i:j; out[far]=rbuf[far][Math.max(0,ibuf[far]-2)]; } } }
    for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x; if(!out[i]) continue; let n=0;
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const nx=x+dx,ny=y+dy; if(nx>=0&&nx<W&&ny>=0&&ny<H&&out[ny*W+nx]) n++; }
      if(n===0){ out[i]=null; rbuf[i]=null; } }
    if(s.outline){ for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x; if(out[i]) continue; let touch=false;
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const nx=x+dx,ny=y+dy; if(nx>=0&&nx<W&&ny>=0&&ny<H&&rbuf[ny*W+nx]){ touch=true; break; } }
      if(touch) out[i]=KEY; } }
    return out;
  }
  function toRGBA(cols){ const rgba=new Uint8ClampedArray(W*H*4);
    for(let i=0;i<W*H;i++){ const c=cols[i]; if(!c){ rgba[i*4+3]=0; continue; }
      const [r,g,b]=hex2rgb(c); rgba[i*4]=r;rgba[i*4+1]=g;rgba[i*4+2]=b;rgba[i*4+3]=255; }
    return rgba;
  }

  function render(dir, opts){ opts=(typeof opts==='number')?{elev:opts}:(opts||{});
    const s=resolve(opts), B=camBasis({dir,elev:opts.elev,yaw:s.yaw});
    return toRGBA(post(paint(build(s), B, makeMats(s), s), s));
  }
  function frames(dir, n, opts, cue){ n=n||8; const fn=CUES[cue||'doors']||CUES.doors, out=[];
    const cyclic = (cue==='roll'||cue==='bounce'||cue==='turn');
    for(let i=0;i<n;i++){ const t = cyclic ? i/n : i/(n-1);
      out.push(render(dir, Object.assign({}, opts, fn(t)))); }
    return out;
  }
  function project(dir, p, elev, yaw){ const v=projVert(p[0],p[1],p[2],camBasis({dir,elev,yaw})); return {x:v.sx,y:v.sy}; }
  function anchors(dir, opts){ opts=opts||{}; const s=resolve(opts), e=opts.elev;
    const P=(p)=>{ const q=project(dir,p,e,s.yaw); return { x:q.x, y:q.y, m:p }; };
    return {
      gateLatch:P([0,G.gateFoot.y,0.62]), hoodLatch:P([0,G.noseY-0.08,G.hoodZn]),
      driverSeat:P([-0.41,0.40,0.58]),
      doorFL:P([-G.hwSide,G.doorF[0]+0.13,0.90]), doorFR:P([G.hwSide,G.doorF[0]+0.13,0.90]),
      slide:P([G.hwSide,G.slideY[1]-0.15,0.90]),
      wheelFL:P([-G.frontWX,G.axF,G.wheelR]), wheelFR:P([G.frontWX,G.axF,G.wheelR]),
      wheelRL:P([-G.rearWX,G.axR,G.wheelR]), wheelRR:P([G.rearWX,G.axR,G.wheelR]),
      exhaust:P([-0.52,-2.44,0.20]),
      bodyL:s.B.bodyL, loa:s.B.loa, width:s.B.width, height:s.B.height, wheelbase:s.B.wheelbase,
    };
  }
  function list(){ return Object.keys(BODIES); }

  root.FamilyVanIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:groundY}, defaultElev:DEFAULT_ELEV,
    order:['N','NE','E','SE','S','SW','W','NW'],
    BODY, TRIM, IRON, RUBBER, CHROME, CLOTH, GLASSD, GLASSN, KEY,
    BODIES, PRESETS, CUES, G, travel:{F:TF,R:TR}, FLAT_TONES,
    steer:{ maxInnerDeg:STEER_MAX, maxOuterDeg:+(steerAngles(1).R.toFixed(2)), angles:steerAngles },
    list, dims, resolve, render, frames, anchors, project };
})(typeof globalThis!=='undefined'?globalThis:window);
