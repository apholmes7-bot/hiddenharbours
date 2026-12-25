/* Hidden Harbours — parametric ISO SUV rig. The third ordinary car of the road fleet.
   Same turntable, camera, ramps and export contract as sedan-kit/sedanIsoRig.js (SedanIso): 45deg
   steps, elev 40deg, flat-facet shading from the fixed key, z-buffered, 32 px = 1 m, NO AA, ringless
   (ADR 0031). First body: SUV 4-DOOR, a boxy 1990s sport utility of the North Atlantic small towns:
   an upright two-box shape on a high ride, a side-hinged rear gate carrying the spare, roof rails and
   dark lower cladding. Nothing branded: no badges, no lettering, a blank plate panel on the bumper.

   Reference size: 4.60 m long over the spare, 1.80 m wide, 1.75 m high over the rails, 2.70 m
   wheelbase, 0.72 m wheels.

   A sibling file and not a second body in the sedan rig, for the reason the sedan gives: one module-level
   G per body, so adding a body never re-bakes another.

   FLAT TONES: the house rule for every vehicle is flat stepped tones (no ordered dither) and no
   outline. FLAT_TONES.on is the default; {flat:false} is the A/B and draws the dithered picture.
   No procedural textures: every detail is geometry, so the mesh bake and this render agree.

   ARTICULATION — every moving part is a pose param on render(dir,opts), 0..1 unless noted:
     dFL dFR dRL dRR   four doors, hinged on their FORWARD edge, 0 -> 64deg
     gate              rear gate, hinged on its CURB edge (+x), swings out 0 -> 90deg; the spare rides it
     hood              hinged at the cowl, 0 -> 50deg
     roll              master wheel roll, in REVOLUTIONS (cyclic)
     wFL wFR wRL wRR   per-wheel roll offsets, revolutions
     susF susR         suspension travel per axle, -1..1 (the body moves, the wheels stay down)
     steer             front-wheel steering, -1..1, Ackermann-split, +1 = full LEFT
     yaw               heading off the 45deg facing grid, DEGREES (-45..45)

   ORIGIN / PIVOT: ground-centre of the body footprint. +x curb side, +y nose, +z up.
   Doors: FL/RL street side (-x, the driver's: left-hand drive), FR/RR curb side (+x).

   Exposes globalThis.SuvIso = { W,H,PX,DIRS,pivot,order,defaultElev, BODY,TRIM,IRON,RUBBER,CHROME,
     CLOTH,GLASSD,GLASSN,KEY, BODIES,PRESETS,CUES,G,travel,steer,FLAT_TONES, list(), dims(opts),
     resolve(opts), render(dir,opts), frames(dir,n,opts,cue), anchors(dir,opts), project(dir,p,elev) }. */
(function (root) {
  const PX = 32, S = 32;
  const W = 320, H = 256, cx = 160, groundY = 168;
  const DEG = Math.PI / 180, DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                    // ADR 0031
  const FLAT_TONES = { on: true };                  // owner ruling 2026-12-05: no dots on any art

  // ---- ramps (harbour master ramps, shared with the houses & fleet) ----
  const BODY = {
    forest:      ['#1c2e22','#24392b','#2f4836','#3c5944','#4f6e56','#68876c'],
    midnight:    ['#0c1420','#132235','#20344b','#304c64','#4d6d83','#7895a5'],
    silver:      ['#5a6064','#6f767a','#878e92','#a0a7aa','#b9bfc1','#d0d5d6'],
    red:         ['#4a130f','#671b14','#88271c','#a33124','#bd4230','#d25a42'],
    white:       ['#8c928c','#a6aaa2','#bfc2b9','#d5d8cf','#e7e9e0','#f3f4ec'],
    sage:        ['#3a4636','#4a5843','#5c6b52','#718063','#889777','#a1ae90'],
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

  // ================= GEOMETRY — SUV 4-DOOR =================
  const TF=0.07, TR=0.08;                          // suspension travel per axle, metres
  const G = {
    noseY:2.20, bumpF:[2.14,2.30], tailY:-2.06, bumpR:[-2.24,-2.06],
    cowlY:0.96, axF:1.40, axR:-1.30, wheelR:0.36, tireW:0.24, frontWX:0.76, rearWX:0.76,
    hwSide:0.90, hwRocker:0.87, beltZ:1.10, glassTop:1.62, roofZ:1.68, hwRoof:0.80,
    hoodZc:1.08, hoodZn:1.04, hwHood:0.84, fenderZ:1.06,
    wsBase:{y:0.94,z:1.10}, wsTop:{y:0.48,z:1.62},
    doorF:[0.04,0.94], doorR:[-0.92,-0.04], quarter:[-1.96,-1.00], doorZ0:0.44, sillZ:0.36, floorZ:0.52,
    cladZ:0.60, hwGate:0.74, gateZ0:0.62,
    spare:{y:-2.08, r:0.32, w:0.22, z:1.00},
    rails:{x:0.66, y0:-1.86, y1:0.30, z:1.68, h:0.07, w:0.06},
    archF:{r:0.44, zc:0.36}, archR:{r:0.44, zc:0.36},
  };
  // tumblehome: the side plane's half-width at height z (belt -> glass top); an upright greenhouse
  const gx=(z)=> 0.86 - (0.06/(G.glassTop-G.beltZ))*(z-G.beltZ);
  // the A pillar / front door frame line on the side plane, y at height z (belt -> glass top)
  const frontEdgeY=(z)=> G.wsBase.y + (G.wsTop.y-G.wsBase.y)*((z-G.beltZ)/(G.glassTop-G.beltZ));
  const ARCHES=[{yc:G.axF, r:G.archF.r, zc:G.archF.zc},{yc:G.axR, r:G.archR.r, zc:G.archR.zc}];

  const BODIES = {
    suv4door: { key:'suv4door', label:'SUV', kind:'suv',
      loa:+(G.bumpF[1]-(G.spare.y-G.spare.w)).toFixed(2), bodyL:+(G.noseY-G.tailY).toFixed(2),
      width:+(G.hwSide*2).toFixed(2), bodyW:+(G.hwSide*2).toFixed(2),
      height:+(G.rails.z+G.rails.h).toFixed(2), wheelbase:+(G.axF-G.axR).toFixed(2), wheels:4 },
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
    forestGreen: { paint:'forest',   weather:0.18 },
    midnightBlue:{ paint:'midnight', weather:0.18 },
    silver:      { paint:'silver',   weather:0.16 },
    fadedRed:    { paint:'red',      weather:0.50 },
    doorsOpen:   { paint:'forest',   weather:0.18, dFL:1, dRL:1 },
    gateOpen:    { paint:'midnight', weather:0.18, gate:1 },
  };
  const CUES = {
    doors: (t)=>({ dFL:t, dFR:t, dRL:t, dRR:t }),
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
      body:'suv4door', B:BODIES.suv4door,
      paint: opts.paint||'forest', weather:g('weather',0.18),
      hood:c01(g('hood',0)), gate:c01(g('gate',0)),
      dFL:c01(g('dFL',0)), dFR:c01(g('dFR',0)), dRL:c01(g('dRL',0)), dRR:c01(g('dRR',0)),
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
  // the lower body side at x: dark cladding up to G.cladZ, body colour above, both cut round the arches
  function sidePanel(out, sx, y0, y1, b){
    archPanel(out, sx*(G.hwSide+0.004), y0, y1, G.doorZ0, G.cladZ, 'plastic', b-0.1, sx, ARCHES);
    archPanel(out, sx*G.hwSide, y0, y1, G.cladZ, G.beltZ, 'paint', b, sx, ARCHES);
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
  const beltLedge=(out,sx,y0,y1)=> slab(out, sx>0?[[gx(G.beltZ),y0],[G.hwSide,y0],[G.hwSide,y1],[gx(G.beltZ),y1]]
                                                 :[[-G.hwSide,y0],[-gx(G.beltZ),y0],[-gx(G.beltZ),y1],[-G.hwSide,y1]], G.beltZ, 'paint', 0.30);

  // ---- floor pan, axles, bumpers, exhaust ----
  function buildUnder(out,s){
    slab(out, [[-0.84,-2.04],[0.84,-2.04],[0.84,2.12],[-0.84,2.12]], G.sillZ, 'iron', -0.6);
    for(const sx of [-1,1]) wallX(out, sx*G.hwRocker, G.doorR[0], G.doorF[1], G.sillZ, G.doorZ0, 'plastic', sx>0?0.05:-0.45, sx);
    // bumpers: plain dark steel-and-plastic bars, one flat tone top to bottom (no strip to step)
    boxAt(out, -0.90,0.90, G.bumpF[0], G.bumpF[1], 0.40, 0.62, 'plastic', 0.05);
    boxAt(out, -0.90,0.90, G.bumpR[0], G.bumpR[1], 0.40, 0.62, 'plastic', 0.05);
    wallY(out, G.bumpR[0]-0.006, -0.20, 0.20, 0.45, 0.57, 'trim', -0.1, -1);         // blank plate panel
    // a front skid plate and the rear axle's differential, seen under the high ride
    quad(out, [-0.56,2.14,0.40],[0.56,2.14,0.40],[0.56,1.80,0.30],[-0.56,1.80,0.30], 'iron', -0.3);
    boxAt(out, -0.16,0.16, G.axR-0.14, G.axR+0.14, 0.24, 0.48, 'iron', -0.3);
    tube(out,[-0.52,-2.04,0.32],[-0.52,-2.30,0.32],0.03,8,'iron',0.1);     // exhaust tip, street side
  }

  // ---- front clip: fenders, upright nose, grille, square lamps, engine bay ----
  function buildFront(out,s){
    const yN=G.noseY;
    for(const sx of [-1,1]){
      sidePanel(out, sx, G.doorF[1], yN, sx>0?0.18:-0.42);
      // the fender's upper strip from the belt down to the fender line ahead of the cowl
      wallX(out, sx*G.hwSide, G.doorF[1], G.cowlY, G.fenderZ, G.beltZ, 'paint', sx>0?0.18:-0.42, sx);
      // fender top beside the hood
      if(sx>0) quad(out,[G.hwHood,G.cowlY,G.hoodZc],[G.hwSide,G.cowlY,G.fenderZ],[G.hwSide,yN,G.fenderZ],[G.hwHood,yN,G.hoodZn],'paint',0.30);
      else     quad(out,[-G.hwSide,G.cowlY,G.fenderZ],[-G.hwHood,G.cowlY,G.hoodZc],[-G.hwHood,yN,G.hoodZn],[-G.hwSide,yN,G.fenderZ],'paint',0.30);
      beltLedge(out, sx, G.doorF[1], G.cowlY);
      // arch liners: an inner wall behind the tyre and a roof over it — never in front of the wheel
      wallX(out, sx*0.60, G.axF-G.archF.r, G.axF+G.archF.r, 0.36, G.archF.zc+G.archF.r, 'shade', -0.85, sx);
      wallX(out, sx*0.60, G.axR-G.archR.r, G.axR+G.archR.r, 0.36, G.archR.zc+G.archR.r, 'shade', -0.85, sx);
      // square headlamp, the indicator under it, and the wrap-round marker
      wallY(out, yN+0.004, Math.min(sx*0.50,sx*0.84), Math.max(sx*0.50,sx*0.84), 0.76, 0.96, s.night?'glow':'head', 0.25, +1);
      wallY(out, yN+0.004, Math.min(sx*0.52,sx*0.82), Math.max(sx*0.52,sx*0.82), 0.66, 0.73, 'lensA', 0.20, +1);
      boxAt(out, Math.min(sx*0.84,sx*0.902), Math.max(sx*0.84,sx*0.902), yN-0.12, yN+0.005, 0.66, 0.73, 'lensA', 0.3, true);
    }
    // grille: a broad dark recess with one body-colour bar across it (a bar thinner than a pixel flickers)
    wallY(out, yN-0.01, -0.46, 0.46, 0.72, 0.96, 'grille', -0.4, +1);
    boxAt(out, -0.46, 0.46, yN-0.01, yN+0.012, 0.82, 0.87, 'paint', 0.1);
    // nose panels round the lamps and grille; each overlaps its lamp by a centimetre (the lamps stand
    // proud), because an exact shared edge left pixel gaps that let the dark bay show through as dots
    wallY(out, yN, -G.hwSide, G.hwSide, 0.95, G.hoodZn, 'paint', 0.05, +1);          // header
    wallY(out, yN, -G.hwSide, G.hwSide, 0.62, 0.67, 'paint', -0.25, +1);             // valance
    for(const sx of [-1,1]){
      wallY(out, yN, Math.min(sx*0.84,sx*G.hwSide), Math.max(sx*0.84,sx*G.hwSide), 0.66, 0.96, 'paint', -0.05, +1);
      wallY(out, yN, Math.min(sx*0.45,sx*0.51), Math.max(sx*0.45,sx*0.51), 0.66, 0.96, 'paint', -0.05, +1);
      wallY(out, yN, Math.min(sx*0.45,sx*0.85), Math.max(sx*0.45,sx*0.85), 0.72, 0.77, 'paint', -0.05, +1);
    }
    wallY(out, yN, -0.47, 0.47, 0.66, 0.73, 'paint', -0.05, +1);
    // engine bay walls (seen when the hood is up)
    wallX(out, 0.80, G.cowlY, yN-0.05, 0.56, G.hoodZn, 'shade', -0.8, -1);
    wallX(out,-0.80, G.cowlY, yN-0.05, 0.56, G.hoodZn, 'shade', -0.8, +1);
    wallY(out, yN-0.06, -0.80, 0.80, 0.56, 1.00, 'shade', -0.8, -1);
    wallY(out, G.cowlY+0.02, -0.80, 0.80, 0.56, G.hoodZc-0.12, 'paint', 0.30, +1);   // the bulkhead, painted like the cowl and kept under the hood's rear edge, so a seam pixel reads as body colour
    boxAt(out, -0.36,0.36, 1.10, 1.90, 0.58, 0.96, 'iron', -0.3);              // inline engine, fore and aft
    boxAt(out, -0.72,-0.50, 1.80, 2.06, 0.66, 0.88, 'plastic', -0.2);          // battery
    // cowl panel between the hood hinge and the windshield, in body colour (a dark strip this thin breaks into dots)
    // It runs on 6 cm under the hood's rear edge and sits 2 cm below it: a shared edge there left pixel cracks that
    // showed the engine bay through as dots along the seam from the rear corners.
    slab(out, [[-0.84,G.wsBase.y-0.02],[0.84,G.wsBase.y-0.02],[0.84,G.cowlY+0.08],[-0.84,G.cowlY+0.08]], G.hoodZc-0.02, 'paint', 0.30);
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

  // ---- greenhouse: windshield, pillars, roof and rails, the rear quarters, the tail corners ----
  function buildCabin(out,s){
    const wb=G.wsBase, wt=G.wsTop, yT=G.tailY, hg=G.hwGate;
    const wsQ=(x0b,x1b,x0t,x1t,mat,b)=> quad(out,[x1b,wb.y,wb.z],[x0b,wb.y,wb.z],[x0t,wt.y,wt.z],[x1t,wt.y,wt.z],mat,b);
    wsQ(-0.78,0.78,-0.72,0.72,'glass',-1.00);
    wsQ(0.78,gx(wb.z),0.72,gx(wt.z),'paint',0.10); wsQ(-gx(wb.z),-0.78,-gx(wt.z),-0.72,'paint',0.10);
    boxAt(out, -G.hwRoof, G.hwRoof, yT, wt.y, G.glassTop, G.roofZ, 'paint', 0.05);
    // roof rails: two dark bars on three feet each
    const R=G.rails;
    for(const sx of [-1,1]){
      const x0=Math.min(sx*(R.x-R.w/2),sx*(R.x+R.w/2)), x1=Math.max(sx*(R.x-R.w/2),sx*(R.x+R.w/2));
      boxAt(out, x0, x1, R.y0, R.y1, R.z+R.h-0.035, R.z+R.h, 'plastic', 0.0);
      for(const y of [R.y0, (R.y0+R.y1)/2, R.y1-0.08]) boxAt(out, x0, x1, y, y+0.08, R.z, R.z+R.h-0.035, 'plastic', -0.1, true);
    }
    for(const sx of [-1,1]){
      // B pillar: blacked out above the belt, body colour below it
      sidePoly(out, sx, [[G.doorR[1],G.beltZ],[G.doorF[0],G.beltZ],[G.doorF[0],G.glassTop],[G.doorR[1],G.glassTop]], 'plastic', sx>0?-0.1:-0.5, 0.004);
      sidePanel(out, sx, G.doorR[1], G.doorF[0], sx>0?0.18:-0.42);
      // rear quarter: body side, belt ledge, and the third side window between a C and a D pillar
      sidePanel(out, sx, yT, G.doorR[0], sx>0?0.18:-0.42);
      beltLedge(out, sx, yT, G.doorR[0]);
      beltLedge(out, sx, G.doorR[1], G.doorF[0]);
      sidePoly(out, sx, [[yT,G.beltZ],[G.doorR[0],G.beltZ],[G.doorR[0],G.glassTop],[yT,G.glassTop]], 'paint', sx>0?0.12:-0.46);
      sidePoly(out, sx, [[G.quarter[0],G.beltZ+0.05],[G.quarter[1],G.beltZ+0.05],[G.quarter[1],G.glassTop-0.04],[G.quarter[0],G.glassTop-0.04]], 'glass', sx>0?-0.9:-1.1, 0.012);
      // tail corners beside the gate: tall lamps below the belt, body colour above
      const a=Math.min(sx*hg,sx*G.hwSide), b=Math.max(sx*hg,sx*G.hwSide);
      wallY(out, yT, a, b, G.gateZ0, G.beltZ, 'paint', -0.30, -1);
      wallY(out, yT-0.004, Math.min(sx*(hg+0.02),sx*(G.hwSide-0.02)), Math.max(sx*(hg+0.02),sx*(G.hwSide-0.02)), 0.72, 1.06, 'lensR', 0.20, -1);
      wallY(out, yT-0.006, Math.min(sx*(hg+0.02),sx*(G.hwSide-0.02)), Math.max(sx*(hg+0.02),sx*(G.hwSide-0.02)), 0.72, 0.80, 'lensA', 0.20, -1);
      wallY(out, yT, Math.min(sx*hg,sx*gx(G.glassTop)), Math.max(sx*hg,sx*gx(G.glassTop)), G.beltZ, G.glassTop, 'paint', -0.30, -1);
      wallY(out, yT, Math.min(sx*gx(G.glassTop),sx*G.hwSide), Math.max(sx*gx(G.glassTop),sx*G.hwSide), G.beltZ-0.001, G.beltZ, 'paint', -0.30, -1);
    }
    // interior liners & floor (what an open door or the gate reveals)
    wallX(out, 0.80, yT+0.06, G.cowlY-0.14, G.floorZ, G.beltZ, 'shade', -0.9, -1);   // stops short of the windshield's base corners
    wallX(out,-0.80, yT+0.06, G.cowlY-0.14, G.floorZ, G.beltZ, 'shade', -0.9, +1);
    slab(out, [[-0.82,yT+0.04],[0.82,yT+0.04],[0.82,G.cowlY-0.04],[-0.82,G.cowlY-0.04]], G.floorZ, 'shade', -0.6);
    wallY(out, yT+0.04, -0.82, 0.82, G.gateZ0-0.04, G.floorZ, 'shade', -0.9, +1);
  }

  function buildInterior(out,s){
    boxAt(out, -0.78,0.78, 0.58, 0.86, 0.92, 1.08, 'dash', -0.4);               // dash, kept under the glass
    tube(out, [-0.38,0.62,1.04],[-0.38,0.56,1.10], 0.17, 10, 'dash', -0.2);      // wheel, left-hand drive
    for(const sx of [-1,1]){
      boxAt(out, sx*0.12, sx*0.66, -0.16, 0.28, 0.56, 0.74, 'cloth', -0.45);     // front buckets
      boxAt(out, sx*0.12, sx*0.66, -0.26, -0.12, 0.74, 1.32, 'cloth', -0.55);
    }
    boxAt(out, -0.74,0.74, -1.14,-0.72, 0.56, 0.74, 'cloth', -0.5);              // rear bench
    boxAt(out, -0.74,0.74, -1.26,-1.12, 0.74, 1.28, 'cloth', -0.6);
  }

  // ---- doors (each hinged on its forward edge; mirrors ride the front doors) ----
  function buildDoors(out,s){
    const defs=[
      { y:G.doorF, side:+1, pose:s.dFR, front:true }, { y:G.doorF, side:-1, pose:s.dFL, front:true },
      { y:G.doorR, side:+1, pose:s.dRR, front:false }, { y:G.doorR, side:-1, pose:s.dRL, front:false },
    ];
    for(const d of defs){
      const sx=d.side, y0=d.y[0], y1=d.y[1];
      const a=sx*d.pose*64*DEG, ca=Math.cos(a), sa=Math.sin(a);
      const hx=sx*G.hwSide, hy=y1;
      // jambs + sill (static, seen when open)
      wallY(out, y1, Math.min(sx*0.80,sx*0.88), Math.max(sx*0.80,sx*0.88), G.doorZ0, G.beltZ, 'leaf', -0.5, -1);
      wallY(out, y0, Math.min(sx*0.80,sx*0.88), Math.max(sx*0.80,sx*0.88), G.doorZ0, G.beltZ, 'leaf', -0.6, +1);
      slab(out, sx>0?[[0.80,y0],[0.88,y0],[0.88,y1],[0.80,y1]]:[[-0.88,y0],[-0.80,y0],[-0.80,y1],[-0.88,y1]], G.doorZ0-0.01, 'leaf', -0.55);
      part(out,(T)=>{
        // lower skin, cladding and paint (the rear doors are cut round the rear arch)
        sidePanel(T, sx, y0, y1, sx>0?0.18:-0.42);
        slab(T, sx>0?[[gx(G.beltZ),y0],[G.hwSide,y0],[G.hwSide,y1],[gx(G.beltZ),y1]]:[[-G.hwSide,y0],[-gx(G.beltZ),y0],[-gx(G.beltZ),y1],[-G.hwSide,y1]], G.beltZ, 'paint', 0.30);
        // upper frame and glass: the front door's front edge follows the A pillar
        sideWindow(T, sx, K(y0), d.front ? frontEdgeY : K(y1), 'paint', sx>0?0.10:-0.48, sx>0?-0.9:-1.1, d.front?0.045:0.05);
        wallX(T, sx*0.82, y0+0.02, y1-0.02, G.doorZ0+0.04, G.beltZ, 'leaf', -0.7, -sx);         // inner panel
        boxAt(T, Math.min(sx*0.90,sx*0.918), Math.max(sx*0.90,sx*0.918), y0+0.06, y0+0.20, 0.94, 0.97, 'plastic', 0.1);
        if(d.front && s.mirrors){
          boxAt(T, Math.min(sx*0.88,sx*1.04), Math.max(sx*0.88,sx*1.04), y1-0.24, y1-0.06, 1.12, 1.28, 'plastic', -0.05);
          wallY(T, y1-0.245, Math.min(sx*0.90,sx*1.03), Math.max(sx*0.90,sx*1.03), 1.13, 1.27, 'glass', -0.2, -1);
        }
      }, (p)=>hingeZ(p, hx, hy, ca, sa));
    }
  }

  // ---- rear gate (hinged on its curb edge, swings out; it carries the rear glass and the spare) ----
  function buildGate(out,s){
    const hg=G.hwGate, yT=G.tailY, sp=G.spare;
    const a=s.gate*90*DEG, ca=Math.cos(a), sa=Math.sin(a);
    part(out,(T)=>{
      wallY(T, yT, -hg, hg, G.gateZ0, G.glassTop, 'paint', -0.30, -1);
      wallY(T, yT-0.006, -(hg-0.08), hg-0.08, G.beltZ+0.06, G.glassTop-0.06, 'glass', -1.40, -1);
      wallY(T, yT+0.03, -hg, hg, G.gateZ0, G.glassTop, 'leaf', -0.9, +1);                 // inside skin
      boxAt(T, -0.66, -0.52, yT-0.03, yT-0.004, 0.96, 1.00, 'plastic', 0.1);              // handle, latch side
      // the spare on its carrier: a full tyre under a plain dark cover
      tube(T, [0, sp.y, sp.z], [0, sp.y-sp.w, sp.z], sp.r, 14, 'rubber', -0.05, false);
      tube(T, [0, sp.y-sp.w, sp.z], [0, sp.y-sp.w-0.012, sp.z], sp.r*0.86, 14, 'plastic', -0.2, true);
    }, (p)=>hingeZ(p, hg, yT, ca, sa));
  }

  // ---- wheels (the rolling group — untouched by suspension) ----
  function wheelAt(out, xc, yc, sxOut, roll, yawDeg){
    if(yawDeg){ const a=yawDeg*DEG, ca=Math.cos(a), sa=Math.sin(a);
      part(out,(T)=>wheelAt(T,xc,yc,sxOut,roll,0),(p)=>hingeZ(p,xc,yc,ca,sa)); return; }
    const r=G.wheelR, w=G.tireW, ph=roll*2*Math.PI;
    // brake backing plate + caliper: they STEER with the corner but never roll (the knuckle)
    const xb=xc-sxOut*(w/2+0.02);
    tube(out,[xb,yc,r],[xb-sxOut*0.03,yc,r], 0.19, 10, 'iron', -0.3);
    boxAt(out, Math.min(xb,xb-sxOut*0.05), Math.max(xb,xb-sxOut*0.05), yc+0.09, yc+0.20, r+0.02, r+0.15, 'iron', -0.2);
    // tall tyre on a plain steel wheel; all of it turns with roll
    tube(out,[xc-w/2,yc,r],[xc+w/2,yc,r], r, 14, 'rubber', -0.05, true, ph);
    const xf=xc+sxOut*(w/2+0.008);
    tube(out,[xc+sxOut*(w/2-0.02),yc,r],[xf,yc,r], r*0.58, 14, 'alloy', 0.30, true, ph);
    // Four broad vents in the pressed cover. Keep the cap and rolled lip clear.
    for(let k=0;k<4;k++){
      const th=ph+Math.PI/8+k*Math.PI/2, py=yc+Math.cos(th)*0.132, pz=r+Math.sin(th)*0.132;
      tube(out,[xf,py,pz],[xf+sxOut*0.008,py,pz],0.061,8,'shade',-0.6,true,ph);
    }
    tube(out,[xf,yc,r],[xf+sxOut*0.02,yc,r],0.06,10,'alloy',0.45,true,ph);       // centre cap
  }
  function buildWheels(out,s){
    const st=steerAngles(s.steer);
    tube(out,[-0.60,G.axF,G.wheelR],[0.60,G.axF,G.wheelR],0.045,8,'iron',-0.25);
    tube(out,[-0.60,G.axR,G.wheelR],[0.60,G.axR,G.wheelR],0.050,8,'iron',-0.25);
    wheelAt(out,  G.frontWX, G.axF, +1, s.roll+s.wFR, st.R);
    wheelAt(out, -G.frontWX, G.axF, -1, s.roll+s.wFL, st.L);
    wheelAt(out,  G.rearWX,  G.axR, +1, s.roll+s.wRR, 0);
    wheelAt(out, -G.rearWX,  G.axR, -1, s.roll+s.wRL, 0);
  }

  function build(s){
    const body=[], rolling=[];
    buildUnder(body,s); buildFront(body,s); buildHood(body,s);
    buildCabin(body,s); buildInterior(body,s); buildDoors(body,s); buildGate(body,s);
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
    const paintRamp=BODY[s.paint]||BODY.forest;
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
      tailCentre:P([0,G.tailY,0.90]), hoodLatch:P([0,G.noseY-0.08,G.hoodZn]),
      gateLatch:P([-(G.hwGate-0.08),G.tailY,0.98]), spare:P([0,G.spare.y-G.spare.w,G.spare.z]),
      driverSeat:P([-0.39,0.06,0.74]),
      doorFL:P([-G.hwSide,G.doorF[0]+0.13,0.98]), doorFR:P([G.hwSide,G.doorF[0]+0.13,0.98]),
      doorRL:P([-G.hwSide,G.doorR[0]+0.13,0.98]), doorRR:P([G.hwSide,G.doorR[0]+0.13,0.98]),
      wheelFL:P([-G.frontWX,G.axF,G.wheelR]), wheelFR:P([G.frontWX,G.axF,G.wheelR]),
      wheelRL:P([-G.rearWX,G.axR,G.wheelR]), wheelRR:P([G.rearWX,G.axR,G.wheelR]),
      exhaust:P([-0.52,-2.30,0.32]),
      bodyL:s.B.bodyL, loa:s.B.loa, width:s.B.width, height:s.B.height, wheelbase:s.B.wheelbase,
    };
  }
  function list(){ return Object.keys(BODIES); }

  root.SuvIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:groundY}, defaultElev:DEFAULT_ELEV,
    order:['N','NE','E','SE','S','SW','W','NW'],
    BODY, TRIM, IRON, RUBBER, CHROME, CLOTH, GLASSD, GLASSN, KEY,
    BODIES, PRESETS, CUES, G, travel:{F:TF,R:TR}, FLAT_TONES,
    steer:{ maxInnerDeg:STEER_MAX, maxOuterDeg:+(steerAngles(1).R.toFixed(2)), angles:steerAngles },
    list, dims, resolve, render, frames, anchors, project };
})(typeof globalThis!=='undefined'?globalThis:window);
