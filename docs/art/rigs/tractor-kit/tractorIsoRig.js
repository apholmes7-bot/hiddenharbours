/* Hidden Harbours — parametric ISO compact tractor rig. A yard and shore machine, not a road truck.
   Same turntable, camera, ramps and export contract as suv-kit/suvIsoRig.js (SuvIso): 45deg steps,
   elev 40deg, flat-facet shading from the fixed key, z-buffered, 32 px = 1 m, NO AA, ringless (ADR 0031).
   First body: COMPACT TRACTOR, a 1980s-2000s utility tractor of the working coast: an open operator
   station (no cab) behind a narrow hood, big lugged rear tyres under flat-topped fenders, small ribbed
   front tyres on a swinging axle, a two-post roll bar behind the seat, a vertical exhaust stack and a
   swinging drawbar. Front pallet forks hang on a mount ahead of the grille. Nothing branded: no badges,
   no decals, no lettering.

   Reference size: 2.98 m long without the forks (drawbar pin to the fork mount), 1.52 m wide over the
   rear tyres, 2.02 m high over the roll bar, 1.80 m wheelbase. Rear tyres 1.12 m, fronts 0.66 m.

   A sibling file and not a second body in another rig, for the reason the sedan gives: one module-level
   G per body, so adding a body never re-bakes another.

   FLAT TONES: the house rule for every vehicle is flat stepped tones (no ordered dither) and no outline.
   FLAT_TONES.on is the default; {flat:false} is the A/B and draws the dithered picture. No procedural
   textures: every detail is geometry (the tyre lugs too), so the mesh bake and this render agree.

   SEAMS: panels that meet OVERLAP (one runs on under the next by a centimetre, or stands proud of it)
   instead of sharing an edge. A shared edge rasterises with pixel cracks that show the dark interior
   through as dots; the van had them on its windshield and the SUV on its hood.

   TWO WHEEL RADII. The rear axle carries G.rearR and the front G.frontR, and `roll` is REVOLUTIONS OF
   THE REAR (DRIVEN) WHEEL: the front wheels turn roll * rearR / frontR so both axles stay on the same
   ground. The per-wheel offsets wFL..wRR are each in that wheel's own revolutions.

   ARTICULATION — every moving part is a pose param on render(dir,opts), 0..1 unless noted:
     roll              master roll, REAR-wheel revolutions (cyclic); fronts follow at rearR/frontR
     wFL wFR wRL wRR   per-wheel roll offsets, revolutions of that wheel
     steer             front-wheel steering, -1..1, Ackermann-split, +1 = full LEFT
     susF susR         axle travel, -1..1 (the body moves, the wheels stay down)
     forks             1 shows the front pallet forks (default), 0 hides the whole fork group
     lift              fork carriage lift, 0 (lowered, tines at the ground) .. 1 (G.forks.travel up), along +z
     yaw               heading off the 45deg facing grid, DEGREES (-45..45)

   ORIGIN / PIVOT: ground-centre of the wheelbase footprint. +x curb side, +y nose, +z up.
   The operator mounts from the street side (-x) over the step.

   Exposes globalThis.TractorIso = { W,H,PX,DIRS,pivot,order,defaultElev, BODY,TRIM,IRON,RUBBER,
     SEAT,KEY, BODIES,PRESETS,CUES,G,travel,steer,FLAT_TONES, list(), dims(opts), resolve(opts),
     render(dir,opts), frames(dir,n,opts,cue), anchors(dir,opts), project(dir,p,elev) }. */
(function (root) {
  const PX = 32, S = 32;
  const W = 256, H = 224, cx = 128, groundY = 146;
  const DEG = Math.PI / 180, DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                    // ADR 0031
  const FLAT_TONES = { on: true };                  // owner ruling 2026-12-05: no dots on any art

  // ---- ramps (harbour master ramps, shared with the houses & fleet) ----
  const BODY = {
    red:     ['#40100b','#601810','#842216','#a62d1b','#c43e25','#da5a39'],
    blue:    ['#0d1a33','#142849','#1e3a63','#2a4f80','#3f689c','#5c86b5'],
    green:   ['#14260f','#1c3615','#26491c','#325f24','#45782f','#5f9440'],
    orange:  ['#4a2410','#683417','#8a4a20','#a8622c','#c27d42','#d69a62'],
  };
  const TRIM   = ['#7c7462','#978e79','#b1a891','#c8bfa7','#dbd3bb','#ebe4cd'];   // cream wheels
  const IRON   = ['#111216','#1c1e23','#2a2d33','#3a3e46','#4d525a','#636970'];
  const RUBBER = ['#121417','#191c20','#22262b','#2c3137','#383e45','#464d55'];
  const PLASTIC= ['#1c1f23','#24282d','#2e3338','#3a4046','#474e55','#565e66'];
  const CHROME = ['#4a5157','#5f696f','#7b858c','#98a2a8','#b6bec2','#d6dbdd'];
  const SEAT   = ['#1e1c1a','#292623','#35312d','#433e38','#524c45','#635c54'];
  const SHADE  = ['#0b0e11','#0f1418','#141a1f','#1a2128','#212a31','#28323a'];
  const GLASSD = ['#1b262b','#243238','#2f4149','#3d545c','#5d7b82','#96b6ba'];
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
  // a box given by a centre on x: x0..x1 always ordered, whichever side sx is
  const xs=(sx,a,b)=>[Math.min(sx*a,sx*b), Math.max(sx*a,sx*b)];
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

  // ================= GEOMETRY — COMPACT TRACTOR =================
  const TF=0.03, TR=0.0;                           // axle travel: a swinging front axle, a rigid rear
  const G = {
    axF:0.95, axR:-0.85,
    frontR:0.33, frontW:0.17, frontWX:0.52,
    rearR:0.56, rearW:0.30, rearWX:0.60, rearCarcass:0.52, lugH:0.045, lugs:16,
    noseY:1.36, cowlY:0.24, hwHood:0.27, hoodZ:1.10, hoodZ0:0.70,
    mountY:[1.44,1.53], hwMount:0.34,
    transY:[-0.95,0.26], hwTrans:0.25, transZ:[0.36,0.80],
    platY:[-0.30,0.22], platX:[0.24,0.66], platZ:0.62,
    step:{ x:[0.60,0.70], y:[-0.10,0.10], z:0.37 },
    fender:{ r:0.66, x0:0.43, x1:0.76, wall:0.434, a0:30, a1:150, seg:8 },
    seat:{ y:[-0.72,-0.30], hw:0.22, z:[0.92,1.00], back:[-0.76,-0.70], backTop:1.32 },
    seatRef:[0,-0.50,1.00],
    rops:{ x:[0.38,0.43], y:[-0.98,-0.92], z0:0.62, top:2.02, bar:0.08 },
    wheel:{ c:[0,-0.01,1.265], r:0.19 },
    drawbar:{ y:[-1.50,-0.95], z:[0.34,0.40], pin:[0,-1.44,0.40] },
    stack:{ x:0.16, y:1.00, z0:1.08, z1:1.60 },
    // the front pallet forks: a frame (the short mast) on the mount, two tines; slides along +z
    forks:{ hw:0.42, y:[1.53,1.59], z:[0.08,1.00], tineX:0.30, tineW:0.10, shankY:[1.59,1.63],
            tineLen:1.07, tineZ:[0.06,0.10], travel:1.20, loadCentre:0.50 },
  };
  G.forks.heel = [0, G.forks.shankY[1], G.forks.tineZ[1]];   // the carriage heel: shank face meets the tine top

  const BODIES = {
    compactTractor: { key:'compactTractor', label:'Compact Tractor', kind:'compact_tractor',
      loa:+(G.mountY[1]-G.drawbar.y[0]).toFixed(2),
      loaWithForks:+(G.forks.shankY[1]+G.forks.tineLen-G.drawbar.y[0]).toFixed(2),
      width:+((G.rearWX+G.rearW/2)*2).toFixed(2), height:+G.rops.top.toFixed(2),
      wheelbase:+(G.axF-G.axR).toFixed(2), wheels:4 },
  };

  // ---- steering: the front pair yaw about their own vertical kingpins, Ackermann-split ----
  const STEER_MAX = 50;                                   // inner wheel, degrees, at full lock
  function steerAngles(v){
    if(!v) return { L:0, R:0 };
    const inner = Math.abs(v)*STEER_MAX*DEG;
    const outer = Math.atan(1/(1/Math.tan(inner) + (G.frontWX*2)/(G.axF-G.axR)));
    const i=inner/DEG, o=outer/DEG;
    return v>0 ? { L:+i, R:+o } : { L:-o, R:-i };
  }

  const PRESETS = {
    red:         { paint:'red',    weather:0.22 },
    blue:        { paint:'blue',   weather:0.22 },
    green:       { paint:'green',  weather:0.22 },
    fadedOrange: { paint:'orange', weather:0.50 },
    noForks:     { paint:'red',    weather:0.22, forks:0 },
    forksUp:     { paint:'red',    weather:0.22, lift:1 },
  };
  const CUES = {
    lift:  (t)=>({ lift:t }),
    roll:  (t)=>({ roll:t }),
    steer: (t)=>({ steer:t*2-1 }),
    turn:  (t)=>({ steer:Math.sin(t*Math.PI*2), yaw:Math.sin(t*Math.PI*2)*14, roll:t }),
    bounce:(t)=>({ susF:Math.sin(t*Math.PI*2)*0.7, roll:t }),
  };

  function resolve(opts){
    opts=opts||{};
    const g=(k,d)=> opts[k]!=null?opts[k]:d;
    const c01=(v)=>Math.max(0,Math.min(1,v)), c11=(v)=>Math.max(-1,Math.min(1,v));
    return {
      body:'compactTractor', B:BODIES.compactTractor,
      paint: opts.paint||'red', weather:g('weather',0.22),
      forks: g('forks',1) ? 1 : 0, lift:c01(g('lift',0)),
      roll:g('roll',0), wFL:g('wFL',0), wFR:g('wFR',0), wRL:g('wRL',0), wRR:g('wRR',0),
      susF:c11(g('susF',0)), susR:c11(g('susR',0)),
      steer:c11(g('steer',0)), yaw:Math.max(-45,Math.min(45,g('yaw',0))),
      flat: opts.flat!=null?!!opts.flat:FLAT_TONES.on,
      night:!!opts.night, outline: opts.outline!=null?!!opts.outline:KEYLINE_DEFAULT };
  }
  function dims(opts){ const s=resolve(opts); return Object.assign({ travelF:TF, travelR:TR }, s.B); }

  const hingeZ=(p,hx,hy,ca,sa)=>{ const dx=p[0]-hx, dy=p[1]-hy; return [hx+dx*ca-dy*sa, hy+dx*sa+dy*ca, p[2]]; };
  function part(out, fn, xf){
    const T=[]; fn(T);
    if(xf) for(const f of T) f.v=f.v.map(xf);
    for(const f of T) out.push(f);
  }

  // ---- chassis: the front bolster and mount, the axle beam, the engine, the transmission ----
  function buildChassis(out,s){
    const m=G.mountY;
    boxAt(out, -0.18,0.18, 1.18, m[0]+0.02, 0.30, 0.62, 'iron', -0.25);                 // front bolster (runs into the plate)
    boxAt(out, -0.30,0.30, m[0], m[0]+0.06, 0.28, 0.66, 'iron', -0.15);                 // front weight plate
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,G.hwMount-0.06,G.hwMount);
      boxAt(out, a,b, m[0]+0.02, m[1], 0.28, 0.98, 'iron', -0.10);                       // the fork mount uprights
    }
    // front axle beam on its centre pivot (the axle swings; the beam itself does not steer)
    boxAt(out, -0.40,0.40, G.axF-0.05, G.axF+0.05, G.frontR-0.05, G.frontR+0.05, 'iron', -0.25);
    boxAt(out, -0.10,0.10, G.axF-0.10, G.axF+0.10, G.frontR+0.03, 0.34, 'iron', -0.35);
    // engine block, seen below the hood sides
    boxAt(out, -0.22,0.22, 0.30, 1.30, 0.40, 0.73, 'iron', -0.30);
    // transmission and rear axle housing, painted like the hood
    const T=G.transY, hw=G.hwTrans;
    boxAt(out, -hw,hw, T[0], T[1], G.transZ[0], G.transZ[1], 'paint', -0.10);
    for(const sx of [-1,1]){
      tube(out,[sx*hw*0.96,G.axR,G.rearR],[sx*(G.rearWX-G.rearW/2-0.02),G.axR,G.rearR], 0.07, 10, 'iron', -0.2);
    }
    // rear PTO shield and the swinging drawbar with its pin (the tow point is the pin, not a ball)
    boxAt(out, -0.12,0.12, T[0]-0.06, T[0]+0.01, 0.48, 0.62, 'paint', -0.2);
    const D=G.drawbar;
    boxAt(out, -0.05,0.05, D.y[0], D.y[1]+0.02, D.z[0], D.z[1], 'iron', -0.2);
    tube(out,[D.pin[0],D.pin[1],D.z[0]-0.06],[D.pin[0],D.pin[1],D.z[1]+0.06],0.022,8,'alloy',0.1);
  }

  // ---- hood, grille, lamps, stack, intake ----
  function buildHood(out,s){
    const y0=G.cowlY, y1=G.noseY, hw=G.hwHood, zt=G.hoodZ, z0=G.hoodZ0;
    slab(out, [[-hw,y0],[hw,y0],[hw,y1],[-hw,y1]], zt, 'paint', 0.34);                         // top
    for(const sx of [-1,1]){
      wallX(out, sx*hw, y0, y1, z0, zt, 'paint', sx>0?0.18:-0.42, sx);                           // sides
      // a louvred side panel, standing proud of the side by 4 mm so its edges never share the side's
      wallX(out, sx*(hw+0.004), 0.78, 1.20, 0.84, 0.97, 'grille', sx>0?-0.2:-0.6, sx);
    }
    // nose: a full paint face, the grille proud of it, the lamps proud of the grille
    wallY(out, y1, -hw, hw, z0, zt, 'paint', 0.05, +1);
    wallY(out, y1+0.004, -0.21, 0.21, 0.74, 0.95, 'grille', -0.4, +1);
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,0.11,0.21);
      wallY(out, y1+0.008, a, b, 0.97, 1.05, s.night?'glow':'head', 0.25, +1);
    }
    // the dash/console behind the hood, overlapping its rear edge by 2 cm
    boxAt(out, -0.20,0.20, 0.10, y0+0.02, 0.72, 1.04, 'paint', -0.05);
    wallY(out, 0.096, -0.15, 0.15, 0.84, 1.00, 'plastic', -0.3, -1);                           // instrument face
    // steering column and wheel
    tube(out,[0,0.17,1.02],[0,0.0,1.25],0.03,8,'iron',-0.2);
    const w=G.wheel; tube(out,[w.c[0],w.c[1]+0.012,w.c[2]-0.015],[w.c[0],w.c[1]-0.012,w.c[2]+0.015], w.r, 12, 'plastic', -0.1, true);
    // vertical exhaust stack with its muffler, and the air pre-cleaner
    const k=G.stack;
    tube(out,[k.x,k.y,k.z0],[k.x,k.y,k.z1],0.035,8,'iron',-0.1);
    tube(out,[k.x,k.y,k.z0+0.03],[k.x,k.y,k.z0+0.28],0.058,10,'iron',0.0);
    tube(out,[-0.14,1.02,k.z0],[-0.14,1.02,1.30],0.05,10,'plastic',-0.1);
  }

  // ---- operator station: platform, step, seat, rear fenders, roll bar, rear lamps ----
  function fenderAt(out, sx){
    const f=G.fender, yc=G.axR, zc=G.rearR;
    const P=(x,deg,r)=>[x, yc+r*Math.cos(deg*DEG), zc+r*Math.sin(deg*DEG)];
    const x0=Math.min(sx*f.x0,sx*f.x1), x1=Math.max(sx*f.x0,sx*f.x1);
    for(let i=0;i<f.seg;i++){
      // each segment runs 0.6 deg past its neighbours (not at the arc's ends), so the band and the lip
      // OVERLAP at every joint rather than share an edge the raster can crack along
      const ov=0.6, aa=f.a0+(f.a1-f.a0)*i/f.seg-(i>0?ov:0), ab=f.a0+(f.a1-f.a0)*(i+1)/f.seg+(i<f.seg-1?ov:0);
      // the top band, wound outward (away from the axle)
      quad(out, P(x0,ab,f.r),P(x1,ab,f.r),P(x1,aa,f.r),P(x0,aa,f.r), 'paint', sx>0?0.20:0.05);
      // its underside, inset 2 cm below and 12 mm in from both edges, so it never peeks past the band's
      // edge as a dark sliver (the inner wall stands 4 mm inside the band's inner edge to close that side)
      const u0=x0+0.012, u1=x1-0.012;
      quad(out, P(u0,aa,f.r-0.02),P(u1,aa,f.r-0.02),P(u1,ab,f.r-0.02),P(u0,ab,f.r-0.02), 'shade', -0.9);
      // the outer lip, inset 2 mm under the band's edge so the two overlap
      const xl=sx*(f.x1-0.002), la=P(xl,aa,f.r+0.004), lb=P(xl,ab,f.r+0.004);
      const da=[la[0],la[1],la[2]-0.07], db=[lb[0],lb[1],lb[2]-0.07];
      if(sx>0) quad(out, da,db,lb,la, 'paint', 0.15); else quad(out, db,da,la,lb, 'paint', -0.45);
      // the inner wall down to the platform, running 5 mm up under the band
      const xw=sx*f.wall, wa=P(xw,aa,f.r+0.005), wb=P(xw,ab,f.r+0.005), zl=G.platZ-0.02;
      const lo=wa[1]<wb[1]?wa:wb, hi=wa[1]<wb[1]?wb:wa;
      const pts=[[xw,lo[1],zl],[xw,hi[1],zl],[xw,hi[1],hi[2]],[xw,lo[1],lo[2]]];
      out.push(F(sx>0?pts.slice().reverse():pts, 'paint', sx>0?-0.30:0.0, 0));          // faces the seat
    }
    // a red lamp on the fender's back end, standing proud of the band
    const back=P(sx*0.67,f.a1-6,f.r+0.01), [a,b]=xs(sx,0.62,0.72);
    boxAt(out, a,b, back[1]-0.03, back[1]+0.02, back[2]-0.05, back[2]+0.02, 'lensR', 0.2);
  }
  function buildStation(out,s){
    const P=G.platY, X=G.platX;
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,X[0]-0.02,X[1]);                                                       // runs 2 cm in under the housing wall
      boxAt(out, a,b, P[0], P[1], G.platZ-0.04, G.platZ, 'iron', -0.05);
      fenderAt(out, sx);
      // roll bar post, inside the fender wall, from the axle housing to the bar
      const R=G.rops, [ra,rb]=xs(sx,R.x[0],R.x[1]);
      boxAt(out, ra,rb, R.y[0], R.y[1], R.z0, R.top-R.bar+0.01, 'iron', -0.1, true);
    }
    const R=G.rops;
    boxAt(out, -R.x[1], R.x[1], R.y[0], R.y[1], R.top-R.bar, R.top, 'iron', 0.0);
    // the step on the street side, on two hangers
    const st=G.step, [sa,sb]=xs(-1,st.x[0],st.x[1]);
    boxAt(out, sa,sb, st.y[0], st.y[1], st.z-0.03, st.z, 'iron', 0.0);
    for(const y of [st.y[0], st.y[1]-0.03]) boxAt(out, -0.645,-0.615, y, y+0.03, st.z, G.platZ-0.02, 'iron', -0.2, true);
    // the seat on its post: pan, cushion top, backrest
    const se=G.seat;
    boxAt(out, -0.05,0.05, -0.56,-0.46, G.transZ[1]-0.02, se.z[0]+0.01, 'iron', -0.3, true);
    boxAt(out, -se.hw, se.hw, se.y[0], se.y[1], se.z[0], se.z[1], 'seat', 0.0);
    boxAt(out, -se.hw, se.hw, se.back[0], se.back[1], se.z[1]-0.01, se.backTop, 'seat', -0.1);
  }

  // ---- the front pallet forks: the frame (short mast) and two tines, ONE rigid group on `lift` ----
  function buildForks(out,s){
    if(!s.forks) return;
    const k=G.forks, dz=s.lift*k.travel;
    part(out,(T)=>{
      for(const sx of [-1,1]){
        const [a,b]=xs(sx,k.hw-0.06,k.hw);
        boxAt(T, a,b, k.y[0], k.y[1], k.z[0], k.z[1], 'paint', 0.0);                            // uprights
      }
      boxAt(T, -k.hw+0.01, k.hw-0.01, k.y[0]+0.005, k.y[1]-0.005, k.z[1]-0.07, k.z[1]-0.005, 'paint', 0.05);   // top bar
      boxAt(T, -k.hw+0.01, k.hw-0.01, k.y[0]+0.005, k.y[1]-0.005, 0.46, 0.53, 'paint', 0.0);    // backrest bar
      boxAt(T, -k.hw+0.01, k.hw-0.01, k.y[0]+0.005, k.y[1]-0.005, k.z[0], k.z[0]+0.10, 'paint', -0.05);       // carriage bar
      for(const sx of [-1,1]){
        const xa=sx*k.tineX-k.tineW/2, xb=sx*k.tineX+k.tineW/2;
        boxAt(T, xa,xb, k.y[1]-0.01, k.shankY[1], k.tineZ[0], 0.56, 'iron', -0.1);            // shank, hung on the bars
        boxAt(T, xa,xb, k.shankY[1]-0.01, k.shankY[1]+k.tineLen, k.tineZ[0], k.tineZ[1], 'iron', 0.0);   // blade
      }
    }, (p)=>[p[0],p[1],p[2]+dz]);
  }

  // ---- wheels (the rolling group — untouched by suspension) ----
  // a rear tyre: a carcass and lugs, half-width bars offset half a pitch side to side (a chevron read
  // at 32 px/m). Each lug's base sits 1 cm INSIDE the carcass, so it never shares an edge with it.
  function rearWheel(out, xc, yc, sxOut, roll){
    const r=G.rearR, w=G.rearW, rc=G.rearCarcass, ph=roll*2*Math.PI, n=G.lugs, dth=0.085;
    tube(out,[xc-w/2,yc,r],[xc+w/2,yc,r], rc, 20, 'rubber', -0.05, true, ph);
    const P=(x,th,rr)=>[x, yc+Math.cos(th)*rr, r+Math.sin(th)*rr];
    for(let k=0;k<n;k++){
      for(const half of [0,1]){
        const th=ph+(k+half*0.5)*2*Math.PI/n, xa=half?xc-w/2+0.01:xc, xb=half?xc:xc+w/2-0.01;
        const x0=Math.min(xa,xb), x1=Math.max(xa,xb), r0=rc-0.01, r1=r, t0=th-dth, t1=th+dth;
        quad(out, P(x0,t0,r1),P(x1,t0,r1),P(x1,t1,r1),P(x0,t1,r1), 'rubber', 0.05);          // tread face, outward
        quad(out, P(x0,t0,r0),P(x1,t0,r0),P(x1,t0,r1),P(x0,t0,r1), 'rubber', -0.15);         // trailing wall
        quad(out, P(x0,t1,r1),P(x1,t1,r1),P(x1,t1,r0),P(x0,t1,r0), 'rubber', -0.15);         // leading wall
        quad(out, P(x1,t0,r0),P(x1,t1,r0),P(x1,t1,r1),P(x1,t0,r1), 'rubber', 0.0);           // +x end
        quad(out, P(x0,t1,r0),P(x0,t0,r0),P(x0,t0,r1),P(x0,t1,r1), 'rubber', -0.3);          // -x end
      }
    }
    // cream rim, a centre disc and the hub with six studs; all of it turns with roll. The rim face stands
    // 6 mm PROUD of the carcass's side (as the front rims do), or the tyre's end cap hides it
    const xf=xc+sxOut*(w/2+0.006);
    tube(out,[xc+sxOut*(w/2-0.04),yc,r],[xf,yc,r], 0.35, 16, 'trim', 0.25, true, ph);
    tube(out,[xf,yc,r],[xf+sxOut*0.012,yc,r], 0.16, 12, 'trim', 0.35, true, ph);
    tube(out,[xf,yc,r],[xf+sxOut*0.05,yc,r], 0.07, 10, 'iron', 0.1, true, ph);
    for(let k=0;k<6;k++){ const th=ph+k*Math.PI/3, py=yc+Math.cos(th)*0.11, pz=r+Math.sin(th)*0.11;
      tube(out,[xf+sxOut*0.01,py,pz],[xf+sxOut*0.03,py,pz],0.018,5,'iron',-0.2,true,ph); }
  }
  function frontWheel(out, xc, yc, sxOut, roll, yawDeg){
    if(yawDeg){ const a=yawDeg*DEG, ca=Math.cos(a), sa=Math.sin(a);
      part(out,(T)=>frontWheel(T,xc,yc,sxOut,roll,0),(p)=>hingeZ(p,xc,yc,ca,sa)); return; }
    const r=G.frontR, w=G.frontW, ph=roll*2*Math.PI;
    // the kingpin housing and spindle arm: they STEER with the wheel but never roll (the knuckle)
    const xb=xc-sxOut*(w/2+0.035);
    boxAt(out, Math.min(xb,xb-sxOut*0.05), Math.max(xb,xb-sxOut*0.05), yc-0.05, yc+0.05, r-0.06, r+0.20, 'iron', -0.2);
    // ribbed tyre on a cream rim; all of it turns with roll
    tube(out,[xc-w/2,yc,r],[xc+w/2,yc,r], r, 16, 'rubber', -0.05, true, ph);
    const xf=xc+sxOut*(w/2+0.006);
    tube(out,[xc+sxOut*(w/2-0.03),yc,r],[xf,yc,r], 0.20, 12, 'trim', 0.30, true, ph);
    tube(out,[xf,yc,r],[xf+sxOut*0.04,yc,r], 0.06, 10, 'iron', 0.1, true, ph);
    for(let k=0;k<5;k++){ const th=ph+k*Math.PI*2/5, py=yc+Math.cos(th)*0.10, pz=r+Math.sin(th)*0.10;
      tube(out,[xf,py,pz],[xf+sxOut*0.012,py,pz],0.016,5,'iron',-0.2,true,ph); }
  }
  function buildWheels(out,s){
    const st=steerAngles(s.steer), fr=G.rearR/G.frontR;
    frontWheel(out,  G.frontWX, G.axF, +1, s.roll*fr+s.wFR, st.R);
    frontWheel(out, -G.frontWX, G.axF, -1, s.roll*fr+s.wFL, st.L);
    rearWheel(out,  G.rearWX,  G.axR, +1, s.roll+s.wRR);
    rearWheel(out, -G.rearWX,  G.axR, -1, s.roll+s.wRL);
  }

  function build(s){
    const body=[], rolling=[];
    buildChassis(body,s); buildHood(body,s); buildStation(body,s); buildForks(body,s);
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
    const paintRamp=BODY[s.paint]||BODY.red;
    return {
      paint  :{ ramp:t(paintRamp), polish:0.12 },
      trim   :{ ramp:t(TRIM) },
      iron   :{ ramp:tm(IRON) },
      plastic:{ ramp:t(PLASTIC) },
      seat   :{ ramp:cool(SEAT) }, shade:{ ramp:cool(SHADE) },
      alloy  :{ ramp:t(CHROME.map(c=>desat(c,0.15))) },
      rubber :{ ramp:t(RUBBER) }, grille:{ ramp:t(IRON) },
      lensR  :{ ramp:night?LENSR.slice(2):LENSR }, lensA:{ ramp:night?LENSA.slice(2):LENSA },
      head   :{ ramp:GLASSD.map(c=>mix(c,'#dfe6e2',0.35)) },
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
  function frames(dir, n, opts, cue){ n=n||8; const fn=CUES[cue||'lift']||CUES.lift, out=[];
    const cyclic = (cue==='roll'||cue==='bounce'||cue==='turn');
    for(let i=0;i<n;i++){ const t = cyclic ? i/n : i/(n-1);
      out.push(render(dir, Object.assign({}, opts, fn(t)))); }
    return out;
  }
  function project(dir, p, elev, yaw){ const v=projVert(p[0],p[1],p[2],camBasis({dir,elev,yaw})); return {x:v.sx,y:v.sy}; }
  function anchors(dir, opts){ opts=opts||{}; const s=resolve(opts), e=opts.elev;
    const P=(p)=>{ const q=project(dir,p,e,s.yaw); return { x:q.x, y:q.y, m:p }; };
    const k=G.forks, dz=s.lift*k.travel;
    return {
      tailCentre:P([0,G.transY[0],0.60]), hoodLatch:P([0,G.noseY-0.04,G.hoodZ]),
      driverSeat:P(G.seatRef), steeringWheel:P(G.wheel.c),
      step:P([-(G.step.x[0]+G.step.x[1])/2,0,G.step.z]),
      drawbarPin:P(G.drawbar.pin), exhaust:P([G.stack.x,G.stack.y,G.stack.z1]),
      fork_heel:P([k.heel[0],k.heel[1],k.heel[2]+dz]),
      forkLoadCentre:P([0,k.heel[1]+k.loadCentre,k.heel[2]+dz]),
      wheelFL:P([-G.frontWX,G.axF,G.frontR]), wheelFR:P([G.frontWX,G.axF,G.frontR]),
      wheelRL:P([-G.rearWX,G.axR,G.rearR]), wheelRR:P([G.rearWX,G.axR,G.rearR]),
      loa:s.B.loa, width:s.B.width, height:s.B.height, wheelbase:s.B.wheelbase,
    };
  }
  function list(){ return Object.keys(BODIES); }

  root.TractorIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:groundY}, defaultElev:DEFAULT_ELEV,
    order:['N','NE','E','SE','S','SW','W','NW'],
    BODY, TRIM, IRON, RUBBER, SEAT, KEY,
    BODIES, PRESETS, CUES, G, travel:{F:TF,R:TR}, FLAT_TONES,
    steer:{ maxInnerDeg:STEER_MAX, maxOuterDeg:+(steerAngles(1).R.toFixed(2)), angles:steerAngles },
    list, dims, resolve, render, frames, anchors, project };
})(typeof globalThis!=='undefined'?globalThis:window);
