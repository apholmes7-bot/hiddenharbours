/* Hidden Harbours — parametric ISO SEDAN rig. The first ordinary CAR of the road fleet.
   Same turntable, camera, ramps and export contract as dually-iso-kit/vehicleIsoRig.js (VehicleIso):
   45deg steps, elev 40deg, flat-facet shading from the fixed key, z-buffered, 32 px = 1 m, NO AA,
   ringless (ADR 0031). First body: SEDAN 4-DOOR, a plain late-1980s/1990s three-box family car of the
   North Atlantic small towns. Nothing branded: no badges, no lettering, a blank plate panel.

   Reference size: 4.50 m long, 1.70 m wide, 1.40 m high, 2.60 m wheelbase, 0.60 m wheels.

   Why a sibling file and not a second BODIES row in vehicleIsoRig.js: that rig's geometry is one
   module-level table (its G) that every builder reads directly, so a second body would mean
   rewriting the Dually's builders and re-baking her. The modern pickups set the precedent of one rig
   per body with the shared export contract; this follows it and leaves the Dually byte-identical.

   FLAT TONES: the house rule for every vehicle is flat stepped tones (no ordered dither) and no
   outline. FLAT_TONES.on is the default; {flat:false} is the A/B and draws the old dithered picture.
   No procedural textures (no wear speckle, no tread pattern): every detail is geometry, so the mesh
   bake and this reference render show the same thing.

   ARTICULATION — every moving part is a pose param on render(dir,opts), 0..1 unless noted:
     dFL dFR dRL dRR   four doors, hinged on their FORWARD edge, 0 -> 64deg
     hood              hinged at the cowl, 0 -> 50deg (engine bay modelled underneath)
     roll              master wheel roll, in REVOLUTIONS (cyclic)
     wFL wFR wRL wRR   per-wheel roll offsets, revolutions
     susF susR         suspension travel per axle, -1..1 (the body moves, the wheels stay down)
     steer             front-wheel steering, -1..1, Ackermann-split, +1 = full LEFT
     yaw               heading off the 45deg facing grid, DEGREES (-45..45)

   ORIGIN / PIVOT: ground-centre of the body footprint. +x curb side, +y nose, +z up.
   Doors: FL/RL street side (-x, the driver's: left-hand drive), FR/RR curb side (+x).

   Exposes globalThis.SedanIso = { W,H,PX,DIRS,pivot,order,defaultElev, BODY,TRIM,IRON,RUBBER,CHROME,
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
    blue:        ['#33454a','#43585d','#556d72','#6a848a','#849ea3','#a3b9bd'],
    maroon:      ['#3a1517','#4e1c1f','#652528','#7c3033','#923f41','#a65253'],
    cream:       ['#8a6f3c','#a6884b','#c2a35f','#d8bd7c','#e9d59d','#f5e7c1'],
    silver:      ['#5a6064','#6f767a','#878e92','#a0a7aa','#b9bfc1','#d0d5d6'],
    white:       ['#8c928c','#a6aaa2','#bfc2b9','#d5d8cf','#e7e9e0','#f3f4ec'],
    red:         ['#4a130f','#671b14','#88271c','#a33124','#bd4230','#d25a42'],
    sage:        ['#3a4636','#4a5843','#5c6b52','#718063','#889777','#a1ae90'],
    teal:        ['#123a3a','#1b4d4b','#26635e','#357b73','#4d968b','#6cb1a4'],
    greyShingle: ['#4c463f','#5d564c','#6f665a','#82786a','#968b7b','#a99d8c'],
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

  // ---- shading (identical recipe to vehicleIsoRig / the fleet) ----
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
  const bar = (out,p0,p1,r,mat,b)=> tube(out,p0,p1,r,4,mat,b);

  // ================= GEOMETRY — SEDAN 4-DOOR =================
  const TF=0.07, TR=0.08;                          // suspension travel per axle, metres
  const G = {
    noseY:2.12, bumpF:[2.06,2.25], tailY:-2.12, bumpR:[-2.25,-2.06],
    cowlY:0.70, axF:1.33, axR:-1.27, wheelR:0.30, tireW:0.19, frontWX:0.72, rearWX:0.72,
    hwSide:0.85, hwRocker:0.82, beltZ:0.88, glassTop:1.34, roofZ:1.40, hwRoof:0.68,
    hoodZc:0.88, hoodZn:0.84, hwHood:0.80, fenderZ:0.84,
    deckY:-1.58, deckZf:0.92, deckZr:0.90,
    wsBase:{y:0.66,z:0.90}, wsTop:{y:0.04,z:1.36},
    rwTop:{y:-1.08,z:1.36}, rwBase:{y:-1.58,z:0.92},
    doorF:[-0.42,0.62], doorR:[-1.12,-0.46], doorZ0:0.24, sillZ:0.20,
    archF:{r:0.36, zc:0.30}, archR:{r:0.36, zc:0.30},
  };
  // tumblehome: the side plane's half-width at height z (belt -> glass top)
  const gx=(z)=> 0.82 - (0.14/(G.glassTop-G.beltZ))*(z-G.beltZ);
  const ARCHES=[{yc:G.axF, r:G.archF.r, zc:G.archF.zc},{yc:G.axR, r:G.archR.r, zc:G.archR.zc}];

  const BODIES = {
    sedan4door: { key:'sedan4door', label:'Sedan', kind:'sedan',
      loa:+(G.bumpF[1]-G.bumpR[0]).toFixed(2), bodyL:+(G.noseY-G.tailY).toFixed(2),
      width:+(G.hwSide*2).toFixed(2), bodyW:+(G.hwSide*2).toFixed(2),
      height:G.roofZ, wheelbase:+(G.axF-G.axR).toFixed(2), wheels:4 },
  };

  // ---- steering: the front pair yaw about their own vertical axes, Ackermann-split ----
  const STEER_MAX = 34;                                   // inner wheel, degrees, at full lock
  function steerAngles(v){
    if(!v) return { L:0, R:0 };
    const inner = Math.abs(v)*STEER_MAX*DEG;
    const outer = Math.atan(1/(1/Math.tan(inner) + (G.frontWX*2)/(G.axF-G.axR)));
    const i=inner/DEG, o=outer/DEG;
    return v>0 ? { L:+i, R:+o } : { L:-o, R:-i };
  }

  const PRESETS = {
    harbourBlue: { paint:'blue',   weather:0.18 },
    maroon:      { paint:'maroon', weather:0.20 },
    beige:       { paint:'cream',  weather:0.22 },
    silverGrey:  { paint:'silver', weather:0.16 },
    doorsOpen:   { paint:'blue',   weather:0.18, dFL:1, dRL:1 },
    hoodUp:      { paint:'maroon', weather:0.20, hood:1 },
  };
  const CUES = {
    doors: (t)=>({ dFL:t, dFR:t, dRL:t, dRR:t }),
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
      body:'sedan4door', B:BODIES.sedan4door,
      paint: opts.paint||'blue', weather:g('weather',0.18),
      hood:c01(g('hood',0)),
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
  // a quad on the canted side plane x = sx*gx(z); pts are [y,z] pairs, listed in +x winding order
  function sideQuad(out, sx, pts, mat, b, off){
    off=off||0;
    const P=pts.map(([y,z])=>[sx*(gx(z)+off), y, z]);
    if(sx>0) quad(out,P[0],P[1],P[2],P[3],mat,b); else quad(out,P[1],P[0],P[3],P[2],mat,b);
  }

  // ---- floor pan, axles, bumpers, exhaust ----
  function buildUnder(out,s){
    slab(out, [[-0.80,-2.04],[0.80,-2.04],[0.80,2.02],[-0.80,2.02]], G.sillZ, 'iron', -0.6);
    for(const sx of [-1,1]) wallX(out, sx*G.hwRocker, G.doorR[0], G.doorF[1], G.sillZ, G.doorZ0, 'plastic', sx>0?0.05:-0.45, sx);
    // bumpers: moulded dark plastic with a rubber rub strip (period, not chrome)
    boxAt(out, -0.86,0.86, G.bumpF[0], G.bumpF[1], 0.24, 0.46, 'plastic', 0.05);
    boxAt(out, -0.86,0.86, G.bumpR[0], G.bumpR[1], 0.24, 0.46, 'plastic', 0.05);
    // the rub strip runs down to the bumper's bottom edge: a thin plastic band under it stepped
    // against the rubber into a near-checker at 4x, so the lower edge is one flat tone
    wallY(out, G.bumpF[1]+0.006, -0.84, 0.84, 0.24, 0.37, 'rubber', -0.2, +1);
    wallY(out, G.bumpR[0]-0.006, -0.84, 0.84, 0.24, 0.37, 'rubber', -0.2, -1);
    for(const sx of [-1,1]){
      wallX(out, sx*0.866, G.bumpF[0], G.bumpF[1]-0.02, 0.24, 0.37, 'rubber', -0.2, sx);
      wallX(out, sx*0.866, G.bumpR[0]+0.02, G.bumpR[1], 0.24, 0.37, 'rubber', -0.2, sx);
    }
    tube(out,[-0.50,-2.06,0.20],[-0.50,-2.30,0.20],0.03,8,'iron',0.1);     // exhaust tip, street side
  }

  // ---- front clip: fenders, nose, grille, lamps, engine bay ----
  function buildFront(out,s){
    for(const sx of [-1,1]){
      archPanel(out, sx*G.hwSide, G.doorF[1], G.noseY, G.doorZ0, G.fenderZ, 'paint', sx>0?0.18:-0.42, sx, ARCHES);
      // fender top strip beside the hood
      if(sx>0) quad(out,[G.hwHood,G.cowlY,G.hoodZc],[G.hwSide,G.cowlY,G.fenderZ],[G.hwSide,G.noseY,G.fenderZ],[G.hwHood,G.noseY,G.hoodZn],'paint',0.30);
      else     quad(out,[-G.hwSide,G.cowlY,G.fenderZ],[-G.hwHood,G.cowlY,G.hoodZc],[-G.hwHood,G.noseY,G.hoodZn],[-G.hwSide,G.noseY,G.fenderZ],'paint',0.30);
      // fender skin between the door's front edge and the cowl, up to the belt
      wallX(out, sx*G.hwSide, G.doorF[1], G.cowlY, G.fenderZ, G.beltZ, 'paint', sx>0?0.18:-0.42, sx);
      // arch liners: an inner wall behind the tyre and a roof over it — never in front of the wheel
      wallX(out, sx*0.60, G.axF-G.archF.r, G.axF+G.archF.r, 0.30, G.archF.zc+G.archF.r, 'shade', -0.85, sx);
      wallX(out, sx*0.60, G.axR-G.archR.r, G.axR+G.archR.r, 0.30, G.archR.zc+G.archR.r, 'shade', -0.85, sx);
      // side marker / wrap-round indicator at the front corner
      boxAt(out, Math.min(sx*0.78,sx*0.852), Math.max(sx*0.78,sx*0.852), G.noseY-0.10, G.noseY+0.005, 0.58, 0.70, 'lensA', 0.3, true);
    }
    const yN=G.noseY;
    // grille: dark recess with three horizontal slats (geometry, not texture)
    wallY(out, yN-0.01, -0.38, 0.38, 0.56, 0.70, 'grille', -0.4, +1);
    for(const z of [0.585,0.625,0.665]) boxAt(out,-0.38,0.38,yN-0.01,yN+0.012,z,z+0.014,'trim',0.1);
    wallY(out, yN+0.004, -0.40, 0.40, 0.70, 0.715, 'trim', 0.2, +1);           // thin surround top
    // flush rectangular headlamps
    for(const sx of [-1,1]){
      wallY(out, yN+0.004, Math.min(sx*0.40,sx*0.78), Math.max(sx*0.40,sx*0.78), 0.57, 0.70, s.night?'glow':'head', 0.25, +1);
    }
    wallY(out, yN, -G.hwSide, G.hwSide, 0.70, G.fenderZ, 'paint', 0.05, +1);    // header panel
    wallY(out, yN, -G.hwSide, G.hwSide, 0.46, 0.56, 'paint', -0.25, +1);        // valance
    for(const sx of [-1,1]) wallY(out, yN, Math.min(sx*0.78,sx*G.hwSide), Math.max(sx*0.78,sx*G.hwSide), 0.56, 0.70, 'paint', -0.05, +1);
    wallY(out, yN, -0.40, 0.40, 0.555, 0.56, 'paint', -0.05, +1);
    // engine bay walls (seen when the hood is up)
    wallX(out, 0.78, G.cowlY, yN-0.05, 0.40, G.hoodZn, 'shade', -0.8, -1);
    wallX(out,-0.78, G.cowlY, yN-0.05, 0.40, G.hoodZn, 'shade', -0.8, +1);
    wallY(out, yN-0.06, -0.78, 0.78, 0.40, 0.80, 'shade', -0.8, -1);
    wallY(out, G.cowlY+0.02, -0.78, 0.78, 0.40, G.hoodZc, 'shade', -0.8, +1);
    boxAt(out, -0.42,0.30, 1.10, 1.80, 0.42, 0.74, 'iron', -0.3);              // transverse engine
    boxAt(out, -0.70,-0.48, 1.70, 1.96, 0.50, 0.70, 'plastic', -0.2);          // battery
    // cowl panel between the hood hinge and the windshield
    slab(out, [[-0.82,G.wsBase.y-0.04],[0.82,G.wsBase.y-0.04],[0.82,G.cowlY+0.02],[-0.82,G.cowlY+0.02]], G.hoodZc, 'plastic', 0.0);
  }

  function buildHood(out,s){
    const a=s.hood*50*DEG, ca=Math.cos(a), sa=Math.sin(a);
    part(out,(T)=>{
      const zc=G.hoodZc, zn=G.hoodZn, y0=G.cowlY+0.02, y1=G.noseY-0.02;
      quad(T, [0,y0,zc+0.02],[G.hwHood,y0,zc],[G.hwHood,y1,zn],[0,y1,zn+0.02], 'paint', 0.34);
      quad(T, [-G.hwHood,y0,zc],[0,y0,zc+0.02],[0,y1,zn+0.02],[-G.hwHood,y1,zn], 'paint', 0.34);
      wallY(T, y1, -G.hwHood, G.hwHood, zn-0.04, zn, 'paint', 0.0, +1);
      quad(T, [G.hwHood,y0,zc-0.01],[0,y0,zc+0.01],[0,y1,zn+0.01],[G.hwHood,y1,zn-0.01], 'leaf', -0.9);
      quad(T, [0,y0,zc+0.01],[-G.hwHood,y0,zc-0.01],[-G.hwHood,y1,zn-0.01],[0,y1,zn+0.01], 'leaf', -0.9);
    }, (p)=>rotX(p, G.cowlY+0.02, G.hoodZc, ca, sa));
  }

  // ---- greenhouse: windshield, pillars, roof, rear window, sail panels ----
  function buildCabin(out,s){
    const wb=G.wsBase, wt=G.wsTop, rt=G.rwTop, rb=G.rwBase;
    const wsQ=(x0b,x1b,x0t,x1t,mat,b)=> quad(out,[x1b,wb.y,wb.z],[x0b,wb.y,wb.z],[x0t,wt.y,wt.z],[x1t,wt.y,wt.z],mat,b);
    wsQ(-0.74,0.74,-0.60,0.60,'glass',-1.00);
    wsQ(0.74,gx(wb.z),0.60,gx(wt.z),'paint',0.10); wsQ(-gx(wb.z),-0.74,-gx(wt.z),-0.60,'paint',0.10);
    // rear window (faces aft and up)
    const rwQ=(x0b,x1b,x0t,x1t,mat,b)=> quad(out,[x0b,rb.y,rb.z],[x1b,rb.y,rb.z],[x1t,rt.y,rt.z],[x0t,rt.y,rt.z],mat,b);
    rwQ(-0.72,0.72,-0.60,0.60,'glass',-1.40);
    rwQ(0.72,gx(rb.z),0.60,gx(rt.z),'paint',-0.10); rwQ(-gx(rb.z),-0.72,-gx(rt.z),-0.60,'paint',-0.10);
    // roof
    boxAt(out, -G.hwRoof, G.hwRoof, rt.y, wt.y, G.glassTop, G.roofZ, 'paint', 0.05);
    for(const sx of [-1,1]){
      // B pillar: blacked-out above the belt, body colour below it
      sideQuad(out, sx, [[G.doorR[1],G.beltZ],[G.doorF[0],G.beltZ],[G.doorF[0],G.glassTop],[G.doorR[1],G.glassTop]], 'plastic', sx>0?-0.1:-0.5, 0.004);
      wallX(out, sx*G.hwSide, G.doorR[1], G.doorF[0], G.doorZ0, G.beltZ, 'paint', sx>0?0.18:-0.42, sx);
      // C pillar (sail) between the rear door and the rear window
      sideQuad(out, sx, [[rb.y-0.02,G.beltZ],[G.doorR[0],G.beltZ],[-1.02,G.glassTop],[rt.y,G.glassTop]], 'paint', sx>0?0.12:-0.46);
      // rear quarter + its top strip to the trunk deck
      archPanel(out, sx*G.hwSide, G.tailY, G.doorR[0], G.doorZ0, G.beltZ, 'paint', sx>0?0.18:-0.42, sx, ARCHES);
      if(sx>0) quad(out,[0.82,G.tailY,G.deckZr],[G.hwSide,G.tailY,G.beltZ],[G.hwSide,G.deckY,G.beltZ],[0.82,G.deckY,G.deckZf],'paint',0.28);
      else     quad(out,[-G.hwSide,G.tailY,G.beltZ],[-0.82,G.tailY,G.deckZr],[-0.82,G.deckY,G.deckZf],[-G.hwSide,G.deckY,G.beltZ],'paint',0.28);
      // belt ledges where the canted glass plane steps in from the body side
      slab(out, sx>0?[[0.82,G.deckY],[G.hwSide,G.deckY],[G.hwSide,G.doorR[0]],[0.82,G.doorR[0]]]
                    :[[-G.hwSide,G.deckY],[-0.82,G.deckY],[-0.82,G.doorR[0]],[-G.hwSide,G.doorR[0]]], G.beltZ, 'paint', 0.30);
      slab(out, sx>0?[[0.82,G.doorR[1]],[G.hwSide,G.doorR[1]],[G.hwSide,G.doorF[0]],[0.82,G.doorF[0]]]
                    :[[-G.hwSide,G.doorR[1]],[-0.82,G.doorR[1]],[-0.82,G.doorF[0]],[-G.hwSide,G.doorF[0]]], G.beltZ, 'paint', 0.30);
    }
    // trunk deck (static: the lid does not open in this body) with its shut line as a step
    quad(out,[-0.82,G.tailY,G.deckZr],[0.82,G.tailY,G.deckZr],[0.82,G.deckY,G.deckZf],[-0.82,G.deckY,G.deckZf],'paint',0.30);
    // tail: panel, wide horizontal lamps, a blank plate panel
    const yT=G.tailY;
    wallY(out, yT, -G.hwSide, G.hwSide, 0.46, 0.62, 'paint', -0.30, -1);
    wallY(out, yT, -G.hwSide, G.hwSide, 0.80, G.deckZr, 'paint', -0.30, -1);
    wallY(out, yT, -0.30, 0.30, 0.62, 0.80, 'paint', -0.30, -1);
    for(const sx of [-1,1]){
      wallY(out, yT-0.004, Math.min(sx*0.30,sx*0.82), Math.max(sx*0.30,sx*0.82), 0.64, 0.79, 'lensR', 0.20, -1);
      wallY(out, yT-0.006, Math.min(sx*0.30,sx*0.42), Math.max(sx*0.30,sx*0.42), 0.64, 0.79, 'lensA', 0.20, -1);
      wallY(out, yT, Math.min(sx*0.82,sx*G.hwSide), Math.max(sx*0.82,sx*G.hwSide), 0.62, 0.80, 'paint', -0.30, -1);
      wallY(out, yT, Math.min(sx*0.30,sx*0.82), Math.max(sx*0.30,sx*0.82), 0.62, 0.64, 'paint', -0.30, -1);
      wallY(out, yT, Math.min(sx*0.30,sx*0.82), Math.max(sx*0.30,sx*0.82), 0.79, 0.80, 'paint', -0.30, -1);
    }
    wallY(out, yT-0.004, -0.20, 0.20, 0.52, 0.61, 'trim', -0.1, -1);           // blank plate panel
    // interior liners & floor (what an open door reveals)
    wallX(out, 0.76, G.doorR[0]-0.04, G.cowlY-0.04, 0.30, G.beltZ, 'shade', -0.9, -1);
    wallX(out,-0.76, G.doorR[0]-0.04, G.cowlY-0.04, 0.30, G.beltZ, 'shade', -0.9, +1);
    wallY(out, G.doorR[0]-0.04, -0.76, 0.76, 0.30, G.beltZ, 'shade', -0.9, +1);
    slab(out, [[-0.78,G.doorR[0]-0.04],[0.78,G.doorR[0]-0.04],[0.78,G.cowlY-0.04],[-0.78,G.cowlY-0.04]], 0.30, 'shade', -0.6);
  }

  function buildInterior(out,s){
    boxAt(out, -0.76,0.76, 0.30, 0.62, 0.62, 0.86, 'dash', -0.4);               // dash
    tube(out, [-0.36,0.30,0.84],[-0.36,0.25,0.88], 0.16, 10, 'dash', -0.2);      // wheel, left-hand drive
    for(const sx of [-1,1]){
      boxAt(out, sx*0.12, sx*0.66, -0.36, 0.10, 0.34, 0.52, 'cloth', -0.45);     // front buckets
      boxAt(out, sx*0.12, sx*0.66, -0.46, -0.32, 0.52, 1.06, 'cloth', -0.55);
    }
    boxAt(out, -0.72,0.72, -1.06,-0.62, 0.34, 0.50, 'cloth', -0.5);              // rear bench
    boxAt(out, -0.72,0.72, -1.14,-1.00, 0.50, 0.98, 'cloth', -0.6);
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
      wallY(out, y1, Math.min(sx*0.76,sx*0.84), Math.max(sx*0.76,sx*0.84), G.doorZ0, G.beltZ, 'leaf', -0.5, -1);
      wallY(out, y0, Math.min(sx*0.76,sx*0.84), Math.max(sx*0.76,sx*0.84), G.doorZ0, G.beltZ, 'leaf', -0.6, +1);
      slab(out, sx>0?[[0.76,y0],[0.84,y0],[0.84,y1],[0.76,y1]]:[[-0.84,y0],[-0.76,y0],[-0.76,y1],[-0.84,y1]], G.doorZ0-0.01, 'leaf', -0.55);
      part(out,(T)=>{
        // lower skin (the rear doors are cut round the rear arch)
        if(d.front) wallX(T, sx*G.hwSide, y0, y1, G.doorZ0, G.beltZ, 'paint', sx>0?0.18:-0.42, sx);
        else archPanel(T, sx*G.hwSide, y0, y1, G.doorZ0, G.beltZ, 'paint', sx>0?0.18:-0.42, sx, ARCHES);
        slab(T, sx>0?[[0.82,y0],[G.hwSide,y0],[G.hwSide,y1],[0.82,y1]]:[[-G.hwSide,y0],[-0.82,y0],[-0.82,y1],[-G.hwSide,y1]], G.beltZ, 'paint', 0.30);
        // a single body-side rub strip, door to door
        wallX(T, sx*(G.hwSide+0.008), y0+0.02, y1-0.02, 0.50, 0.54, 'plastic', -0.2, sx);
        // upper frame and glass on the canted side plane
        const yFT = d.front ? G.wsTop.y+0.04 : y1;        // the front door's glass follows the A pillar
        const yRT = d.front ? y0 : -1.02;                 // the rear door's follows the C pillar
        const yFB = d.front ? y1-0.02 : y1;
        sideQuad(T, sx, [[y0,G.beltZ],[yFB,G.beltZ],[yFT,G.glassTop],[yRT,G.glassTop]], 'paint', sx>0?0.10:-0.48);
        const g0=G.beltZ+0.04, g1=G.glassTop-0.04;
        const lerpY=(ya,yb,z)=> ya+(yb-ya)*((z-G.beltZ)/(G.glassTop-G.beltZ));
        sideQuad(T, sx, [[lerpY(y0,yRT,g0)+0.04,g0],[lerpY(yFB,yFT,g0)-0.05,g0],[lerpY(yFB,yFT,g1)-0.05,g1],[lerpY(y0,yRT,g1)+0.04,g1]],
          'glass', sx>0?-0.9:-1.1, 0.010);
        // inner panel
        wallX(T, sx*0.78, y0+0.02, y1-0.02, G.doorZ0+0.04, G.beltZ, 'leaf', -0.7, -sx);
        // pull handle, flush at the rear edge
        boxAt(T, Math.min(sx*0.85,sx*0.868), Math.max(sx*0.85,sx*0.868), y0+0.06, y0+0.20, 0.78, 0.81, 'plastic', 0.1);
        // small door mirror on the front doors
        if(d.front && s.mirrors){
          boxAt(T, Math.min(sx*0.84,sx*0.98), Math.max(sx*0.84,sx*0.98), y1-0.20, y1-0.06, 0.92, 1.03, 'plastic', -0.05);
          wallY(T, y1-0.205, Math.min(sx*0.86,sx*0.97), Math.max(sx*0.86,sx*0.97), 0.93, 1.02, 'glass', -0.2, -1);
        }
      }, (p)=>hingeZ(p, hx, hy, ca, sa));
    }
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
    tube(out,[-0.60,G.axF,G.wheelR],[0.60,G.axF,G.wheelR],0.035,8,'iron',-0.25);
    tube(out,[-0.60,G.axR,G.wheelR],[0.60,G.axR,G.wheelR],0.040,8,'iron',-0.25);
    wheelAt(out,  G.frontWX, G.axF, +1, s.roll+s.wFR, st.R);
    wheelAt(out, -G.frontWX, G.axF, -1, s.roll+s.wFL, st.L);
    wheelAt(out,  G.rearWX,  G.axR, +1, s.roll+s.wRR, 0);
    wheelAt(out, -G.rearWX,  G.axR, -1, s.roll+s.wRL, 0);
  }

  function build(s){
    const body=[], rolling=[];
    buildUnder(body,s); buildFront(body,s); buildHood(body,s);
    buildCabin(body,s); buildInterior(body,s); buildDoors(body,s);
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
    const paintRamp=BODY[s.paint]||BODY.blue;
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
      trunkLatch:P([0,G.tailY,G.deckZr]), hoodLatch:P([0,G.noseY-0.08,G.hoodZn]),
      driverSeat:P([-0.39,-0.12,0.52]),
      doorFL:P([-G.hwSide,G.doorF[0]+0.13,0.80]), doorFR:P([G.hwSide,G.doorF[0]+0.13,0.80]),
      doorRL:P([-G.hwSide,G.doorR[0]+0.13,0.80]), doorRR:P([G.hwSide,G.doorR[0]+0.13,0.80]),
      wheelFL:P([-G.frontWX,G.axF,G.wheelR]), wheelFR:P([G.frontWX,G.axF,G.wheelR]),
      wheelRL:P([-G.rearWX,G.axR,G.wheelR]), wheelRR:P([G.rearWX,G.axR,G.wheelR]),
      exhaust:P([-0.50,-2.30,0.20]),
      bodyL:s.B.bodyL, loa:s.B.loa, width:s.B.width, height:s.B.height, wheelbase:s.B.wheelbase,
    };
  }
  function list(){ return Object.keys(BODIES); }

  root.SedanIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:groundY}, defaultElev:DEFAULT_ELEV,
    order:['N','NE','E','SE','S','SW','W','NW'],
    BODY, TRIM, IRON, RUBBER, CHROME, CLOTH, GLASSD, GLASSN, KEY,
    BODIES, PRESETS, CUES, G, travel:{F:TF,R:TR}, FLAT_TONES,
    steer:{ maxInnerDeg:STEER_MAX, maxOuterDeg:+(steerAngles(1).R.toFixed(2)), angles:steerAngles },
    list, dims, resolve, render, frames, anchors, project };
})(typeof globalThis!=='undefined'?globalThis:window);
