/* Hidden Harbours — parametric ISO counterbalance forklift rig. A warehouse and yard machine.
   Same turntable, camera, ramps and export contract as tractor-kit/tractorIsoRig.js (TractorIso): 45deg
   steps, elev 40deg, flat-facet shading from the fixed key, z-buffered, 32 px = 1 m, NO AA, ringless
   (ADR 0031).
   First body: a 1980s-2000s sit-down counterbalance forklift of the wharf and store yard: an open
   operator station under a slatted overhead guard, the seat on the engine cover, a heavy cast
   counterweight behind with an LPG bottle on top, small solid tyres (big drive wheels under the mast,
   small steer wheels tucked under the counterweight), a two-stage mast and a carriage with two tines.
   Nothing branded: no badges, no decals, no lettering.

   Reference size: 2.40 m long without the tines (counterweight back to the tine shank face), 1.15 m
   wide over the body, 2.10 m to the top of the overhead guard, 1.60 m wheelbase. Drive tyres 0.58 m,
   steer tyres 0.46 m.

   A sibling file and not a second body in another rig, for the reason the sedan gives: one module-level
   G per body, so adding a body never re-bakes another.

   FLAT TONES: the house rule for every vehicle is flat stepped tones (no ordered dither) and no outline.
   FLAT_TONES.on is the default; {flat:false} is the A/B and draws the dithered picture. No procedural
   textures: every detail is geometry, so the mesh bake and this render agree.

   SEAMS: panels that meet OVERLAP (one runs on under the next by a centimetre, or stands proud of it)
   instead of sharing an edge. A shared edge rasterises with pixel cracks that show the dark interior
   through as dots. No face here is an underside: boxes draw no bottom, so nothing dark can peek past an
   edge at the camera's 40 degrees.

   REAR-WHEEL STEER. The FRONT (drive) axle is fixed in yaw; the REAR pair steer about their own vertical
   kingpins, Ackermann-split on the rear track. For a LEFT turn (steer +1) the rear wheels swing their
   leading edge to the RIGHT, so their yaw is NEGATIVE; the machine pivots about the front axle line and
   the tail swings out. steer.axle === 'rear' says so to the tools.

   TWO WHEEL RADII. The front (driven) axle carries G.frontR and the rear G.rearR, and `roll` is
   REVOLUTIONS OF THE FRONT (DRIVEN) WHEEL: the rear wheels turn roll * frontR / rearR so both axles stay
   on the same ground. The per-wheel offsets wFL..wRR are each in that wheel's own revolutions.

   MAST AND FORKS — a separate group. The OUTER rails stand on the body and do not move (no tilt is
   modelled: absent, not a phantom control). The INNER rails slide up by half the lift; the CARRIAGE,
   load backrest and both tines slide up by the full lift. One axis, +z, named z_up.
     lift 0 = lowered (tine undersides 0.04 m off the ground) .. 1 = G.forks.travel (3.00 m) up.

   ARTICULATION — every moving part is a pose param on render(dir,opts), 0..1 unless noted:
     roll              master roll, FRONT-wheel revolutions (cyclic); rears follow at frontR/rearR
     wFL wFR wRL wRR   per-wheel roll offsets, revolutions of that wheel
     steer             REAR-wheel steering, -1..1, Ackermann-split, +1 = full LEFT turn
     lift              mast lift, 0 (lowered) .. 1 (G.forks.travel up), along +z
     yaw               heading off the 45deg facing grid, DEGREES (-45..45)

   ORIGIN / PIVOT: ground-centre of the wheelbase footprint. +x curb side, +y toward the forks, +z up.
   The operator mounts from the street side (-x) over the step behind the front wheel.

   Exposes globalThis.ForkliftIso = { W,H,PX,DIRS,pivot,order,defaultElev, BODY,TRIM,IRON,RUBBER,
     SEAT,KEY, BODIES,PRESETS,CUES,G,travel,steer,FLAT_TONES, list(), dims(opts), resolve(opts),
     render(dir,opts), frames(dir,n,opts,cue), anchors(dir,opts), project(dir,p,elev) }. */
(function (root) {
  const PX = 32, S = 32;
  const W = 224, H = 224, cx = 112, groundY = 150;
  const DEG = Math.PI / 180, DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                    // ADR 0031
  const FLAT_TONES = { on: true };                  // owner ruling 2026-12-05: no dots on any art

  // ---- ramps (yard machine paints; the rest shared with the fleet) ----
  const BODY = {
    yellow:  ['#4a3608','#6e5010','#97701a','#bf9324','#ddb233','#efcd55'],
    orange:  ['#4d1f08','#72300e','#9a4414','#c05a1c','#db7429','#ec9447'],
    green:   ['#1c2a1c','#2a3c29','#3a5038','#4c6548','#62795b','#7d9172'],
    grey:    ['#22262a','#30353a','#41474d','#555c62','#6b7278','#868d92'],
  };
  const TRIM   = ['#6e7072','#8a8c8d','#a5a7a7','#bec0bf','#d3d4d2','#e4e5e2'];   // light grey rims
  const IRON   = ['#111216','#1c1e23','#2a2d33','#3a3e46','#4d525a','#636970'];
  const RUBBER = ['#121417','#191c20','#22262b','#2c3137','#383e45','#464d55'];
  const PLASTIC= ['#1c1f23','#24282d','#2e3338','#3a4046','#474e55','#565e66'];
  const TANK   = ['#5b6266','#767e82','#959da0','#b2b9bb','#cdd3d4','#e3e7e7'];   // the LPG bottle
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
  // a prism along x from a (y,z) profile; every face is wound outward from the profile's centroid,
  // and takes the box recipe's bias for the way it faces
  function prismX(out, prof, x0, x1, mat, b){
    b=b||0; const n=prof.length;
    let cy=0, cz=0; for(const p of prof){ cy+=p[0]; cz+=p[1]; } cy/=n; cz/=n;
    const inside=[(x0+x1)/2, cy, cz];
    const bias=(nv)=> nv[2]>0.7?0.34 : nv[0]>0.7?0.18 : nv[0]<-0.7?-0.42 : nv[1]>0.5?0.10 : nv[1]<-0.5?-0.30 : 0.05;
    const emit=(pts)=>{
      const nv=nrm(crs(sub(pts[1],pts[0]),sub(pts[2],pts[0])));
      let c=[0,0,0]; for(const p of pts){ c[0]+=p[0]/pts.length; c[1]+=p[1]/pts.length; c[2]+=p[2]/pts.length; }
      const d=sub(c,inside), dot=nv[0]*d[0]+nv[1]*d[1]+nv[2]*d[2];
      const P=dot<0?pts.slice().reverse():pts, N=dot<0?[-nv[0],-nv[1],-nv[2]]:nv;
      out.push(F(P, mat, b+bias(N), 0));
    };
    emit(prof.map(p=>[x1,p[0],p[1]]));
    emit(prof.map(p=>[x0,p[0],p[1]]));
    for(let i=0;i<n;i++){ const p=prof[i], q=prof[(i+1)%n];
      emit([[x0,p[0],p[1]],[x1,p[0],p[1]],[x1,q[0],q[1]],[x0,q[0],q[1]]]); }
  }

  // ================= GEOMETRY — COUNTERBALANCE FORKLIFT =================
  const TF=0.0, TR=0.0;                            // no suspension: solid tyres on rigid axles
  const G = {
    axF:0.80, axR:-0.80,
    frontR:0.29, frontW:0.21, frontWX:0.44,          // drive wheels under the mast
    rearR:0.23,  rearW:0.16,  rearWX:0.44,           // steer wheels under the counterweight
    hw:0.575,                                        // half the body width
    frame:{ hw:0.33, y:[-0.40,0.96], z:[0.14,0.48], rearHw:0.20, rearY:[-1.08,-0.38] },
    sill:{ hw:0.55, y:[-0.10,0.50], z:[0.28,0.47] },
    mat:{ hw:0.48, y:[-0.08,0.48], hwFwd:0.29, yFwd:[0.46,0.62], z:[0.465,0.485] },
    skirt:{ x:[0.44,0.495], y:[-0.54,-0.04], z:[0.30,0.50] },
    fender:{ x:[0.31,0.575], y:[0.50,1.04], z:[0.62,0.66], lipZ:0.56 },
    cowl:{ hw:0.30, y:[0.60,1.02], z:[0.46,1.00] },
    hood:{ hw:0.50, y:[-0.80,-0.06], z:[0.48,0.95] },
    cwt:{ hw:0.575, y:[-1.16,-0.78], z:[0.50,1.02], chamfer:[0.08,0.12], bumper:{ y:-1.06, z:[0.12,0.52] } },
    seat:{ hw:0.24, y:[-0.50,-0.08], z:[0.95,1.05], back:[-0.56,-0.48], backTop:1.42 },
    seatRef:[0,-0.28,1.05],
    wheel:{ c:[0,0.42,1.24], r:0.17, axis:[0,-0.6,0.8] },
    step:{ x:[0.50,0.575], y:[0.04,0.32], z:0.30 },
    guard:{ postX:[0.48,0.53], frontY:[0.70,0.76], rearY:[-0.86,-0.80], frontZ0:0.65, rearZ0:1.01,
            top:2.10, rail:0.07, y:[-0.90,0.80], hw:0.555, slats:6 },
    mast:{ outerX:[0.27,0.33], outerY:[1.05,1.13], z0:0.10, outerTop:2.05,
           innerX:[0.21,0.265], innerY:[1.065,1.145], innerZ:[0.12,2.02], cylY:1.10 },
    // the carriage, backrest and tines: ONE rigid group on `lift`, sliding along +z
    forks:{ hw:0.42, y:[1.15,1.20], z:[0.10,0.52], backTop:1.22, tineX:0.30, tineW:0.10,
            shankY:[1.20,1.24], tineLen:1.07, tineZ:[0.04,0.08], travel:3.00, innerTravel:1.50,
            loadCentre:0.50 },
    lpg:{ y:-0.97, z:1.21, r:0.16, hx:0.36 },
    beacon:{ x:0.42, y:-0.86, z:[2.10,2.20], r:0.05 },
  };
  G.forks.heel = [0, G.forks.shankY[1], G.forks.tineZ[1]];   // the carriage heel: shank face meets the tine top

  const BODIES = {
    forklift: { key:'forklift', label:'Forklift', kind:'counterbalance_forklift',
      loa:+(G.forks.shankY[1]-G.cwt.y[0]).toFixed(2),
      loaWithForks:+(G.forks.shankY[1]+G.forks.tineLen-0.01-G.cwt.y[0]).toFixed(2),
      width:+(G.hw*2).toFixed(2), height:+G.guard.top.toFixed(2),
      wheelbase:+(G.axF-G.axR).toFixed(2), wheels:4 },
  };

  // ---- steering: the REAR pair yaw about their own vertical kingpins, Ackermann-split. A LEFT turn
  // swings their leading edges RIGHT, so both angles are NEGATIVE for steer > 0. ----
  const STEER_MAX = 78;                                   // inner wheel, degrees, at full lock
  function steerAngles(v){
    if(!v) return { L:0, R:0 };
    const inner = Math.abs(v)*STEER_MAX*DEG;
    const outer = Math.atan(1/(1/Math.tan(inner) + (G.rearWX*2)/(G.axF-G.axR)));
    const i=inner/DEG, o=outer/DEG;
    return v>0 ? { L:-i, R:-o } : { L:+o, R:+i };
  }

  const PRESETS = {
    yellow:     { paint:'yellow', weather:0.22 },
    orange:     { paint:'orange', weather:0.25 },
    fadedGreen: { paint:'green',  weather:0.55 },
    fleetGrey:  { paint:'grey',   weather:0.30 },
    forksUp:    { paint:'yellow', weather:0.22, lift:1 },
    steerLeft:  { paint:'yellow', weather:0.22, steer:1 },
  };
  const CUES = {
    lift:  (t)=>({ lift:t }),
    roll:  (t)=>({ roll:t }),
    steer: (t)=>({ steer:t*2-1 }),
    turn:  (t)=>({ steer:Math.sin(t*Math.PI*2), yaw:Math.sin(t*Math.PI*2)*14, roll:t }),
  };

  function resolve(opts){
    opts=opts||{};
    const g=(k,d)=> opts[k]!=null?opts[k]:d;
    const c01=(v)=>Math.max(0,Math.min(1,v)), c11=(v)=>Math.max(-1,Math.min(1,v));
    return {
      body:'forklift', B:BODIES.forklift,
      paint: opts.paint||'yellow', weather:g('weather',0.22),
      lift:c01(g('lift',0)),
      roll:g('roll',0), wFL:g('wFL',0), wFR:g('wFR',0), wRL:g('wRL',0), wRR:g('wRR',0),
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

  // ---- chassis: the frame, the drive axle, the steer axle beam, the side sills ----
  function buildChassis(out,s){
    const fr=G.frame;
    boxAt(out, -fr.hw,fr.hw, fr.y[0], fr.y[1], fr.z[0], fr.z[1], 'paint', -0.25);              // front frame between the drive wheels
    boxAt(out, -fr.rearHw,fr.rearHw, fr.rearY[0], fr.rearY[1], fr.z[0], fr.z[1], 'paint', -0.30); // rear frame between the steer wheels
    // the drive axle housing, mostly hidden inboard of the tyres
    boxAt(out, -0.33,0.33, G.axF-0.06, G.axF+0.06, G.frontR-0.07, G.frontR+0.07, 'iron', -0.25);
    // the steer axle beam on its centre pivot (the beam does not steer; the knuckles do)
    boxAt(out, -0.21,0.21, G.axR-0.05, G.axR+0.05, 0.16, 0.26, 'iron', -0.3);
    // the side sills under the floor, and the skirts between the floor and the rear wheel pocket
    const si=G.sill;
    boxAt(out, -si.hw,si.hw, si.y[0], si.y[1], si.z[0], si.z[1], 'paint', -0.05);
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,G.skirt.x[0],G.skirt.x[1]);
      boxAt(out, a,b, G.skirt.y[0], G.skirt.y[1], G.skirt.z[0], G.skirt.z[1], 'paint', -0.05, true);
    }
    // the rubber floor mat: wide over the sills, narrow forward between the fenders
    const m=G.mat;
    boxAt(out, -m.hw,m.hw, m.y[0], m.y[1], m.z[0], m.z[1], 'plastic', 0.0);
    boxAt(out, -m.hwFwd,m.hwFwd, m.yFwd[0], m.yFwd[1], m.z[0], m.z[1], 'plastic', 0.0);
    // the step on the street side, standing on the sill
    const st=G.step, [sa,sb]=xs(-1,st.x[0],st.x[1]);
    boxAt(out, sa,sb, st.y[0], st.y[1], st.z-0.03, st.z, 'iron', 0.05);
  }

  // ---- the front: fenders over the drive wheels, the cowl, the column and wheel, the levers ----
  function buildFront(out,s){
    const f=G.fender;
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,f.x[0],f.x[1]);
      boxAt(out, a,b, f.y[0], f.y[1], f.z[0], f.z[1], 'paint', 0.0);
      // the outer lip, standing 1 mm proud of the fender's side and running up under its top
      wallX(out, sx*(f.x[1]+0.001), f.y[0]+0.01, f.y[1]-0.01, f.lipZ, f.z[1]-0.005, 'paint', sx>0?0.12:-0.48, sx);
      // the inner wall down to the floor, facing the operator
      wallX(out, sx*(f.x[0]+0.002), f.y[0], f.y[1], G.mat.z[0], f.z[0]+0.005, 'paint', sx>0?-0.30:0.0, -sx);
    }
    const c=G.cowl;
    boxAt(out, -c.hw,c.hw, c.y[0], c.y[1], c.z[0], c.z[1], 'paint', -0.05);
    wallY(out, c.y[0]-0.004, -0.20, 0.20, 0.80, 0.96, 'plastic', -0.3, -1);                      // instrument face, proud of the cowl back
    // the tilt cylinders from the cowl sides up to the outer mast
    for(const sx of [-1,1])
      tube(out,[sx*0.30,0.86,0.66],[sx*0.30,G.mast.outerY[0]+0.01,0.96],0.035,8,'iron',-0.1);
    // steering column and wheel (with its spinner knob), tilted back toward the seat
    tube(out,[0,0.62,1.00],[0,0.44,1.22],0.03,8,'iron',-0.2);
    const w=G.wheel, u=nrm(w.axis);
    tube(out,[w.c[0]-u[0]*0.012,w.c[1]-u[1]*0.012,w.c[2]-u[2]*0.012],[w.c[0]+u[0]*0.012,w.c[1]+u[1]*0.012,w.c[2]+u[2]*0.012], w.r, 14, 'plastic', -0.1, true);
    tube(out,[w.c[0]-0.13,w.c[1]-0.01,w.c[2]+0.02],[w.c[0]-0.13,w.c[1]-0.04,w.c[2]+0.08],0.018,6,'plastic',0.1);
    // the hydraulic levers on the curb side of the column: lift, tilt
    for(const lx of [0.13,0.19]){
      tube(out,[lx,0.66,0.99],[lx,0.58,1.16],0.010,5,'iron',-0.1);
      boxAt(out, lx-0.02,lx+0.02, 0.56,0.60, 1.15,1.20, 'plastic', 0.1);
    }
  }

  // ---- the engine cover the seat sits on, the counterweight, the LPG bottle ----
  function buildRear(out,s){
    const h=G.hood;
    boxAt(out, -h.hw,h.hw, h.y[0], h.y[1], h.z[0], h.z[1], 'paint', 0.0);
    // the cover's hinge line, a strip standing 2 mm proud of its top
    slab(out, [[-h.hw+0.04,h.y[1]-0.06],[h.hw-0.04,h.y[1]-0.06],[h.hw-0.04,h.y[1]-0.03],[-h.hw+0.04,h.y[1]-0.03]], h.z[1]+0.002, 'iron', 0.2);
    // counterweight: the upper block over the steer wheels, chamfered along its top back edge
    const c=G.cwt, ch=c.chamfer;
    prismX(out, [[c.y[1],c.z[0]],[c.y[1],c.z[1]],[c.y[0]+ch[0],c.z[1]],[c.y[0],c.z[1]-ch[1]],[c.y[0],c.z[0]]], -c.hw, c.hw, 'paint', 0.0);
    // the bumper below it, behind the wheel pocket: 5 mm proud at the back, 5 mm in at the sides,
    // running 2 cm up into the block above
    boxAt(out, -c.hw+0.005, c.hw-0.005, c.y[0]-0.005, c.bumper.y, c.bumper.z[0], c.bumper.z[1], 'paint', -0.05, true);
    // the tow slot in the bumper and the two rear lamps on the block
    boxAt(out, -0.07,0.07, c.y[0]-0.012, c.y[0]+0.01, 0.32, 0.40, 'shade', -0.2);
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,0.40,0.50);
      boxAt(out, a,b, c.y[0]-0.008, c.y[0]+0.01, 0.84, 0.92, 'lensR', 0.2);
    }
    // the LPG bottle lying across the counterweight in its cradle, two straps, the valve
    const L=G.lpg;
    boxAt(out, -0.30,0.30, L.y-0.12, L.y+0.12, c.z[1]-0.01, c.z[1]+0.04, 'iron', -0.1);
    tube(out,[-L.hx,L.y,L.z],[L.hx,L.y,L.z], L.r, 16, 'tank', 0.0, true);
    for(const sx of [-1,1]) tube(out,[sx*L.hx,L.y,L.z],[sx*(L.hx+0.03),L.y,L.z], L.r*0.78, 14, 'tank', 0.05, true);
    for(const sx of [-1,1]) tube(out,[sx*0.20,L.y,L.z],[sx*0.24,L.y,L.z], L.r+0.006, 16, 'iron', -0.1, false);
    tube(out,[L.hx+0.03,L.y,L.z],[L.hx+0.08,L.y,L.z],0.025,8,'iron',0.1);
  }

  // ---- the operator: seat, and the overhead guard on its four posts ----
  function buildStation(out,s){
    const se=G.seat;
    boxAt(out, -se.hw, se.hw, se.y[0], se.y[1], se.z[0], se.z[1], 'seat', 0.0);
    boxAt(out, -se.hw, se.hw, se.back[0], se.back[1], se.z[1]-0.01, se.backTop, 'seat', -0.1);
    const g=G.guard, top=g.top, r=g.rail;
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,g.postX[0],g.postX[1]);
      boxAt(out, a,b, g.frontY[0], g.frontY[1], g.frontZ0, top-r+0.01, 'iron', -0.1, true);
      boxAt(out, a,b, g.rearY[0], g.rearY[1], g.rearZ0, top-r+0.01, 'iron', -0.1, true);
      // the side rail of the canopy
      const [ra,rb]=xs(sx,g.hw-0.07,g.hw);
      boxAt(out, ra,rb, g.y[0], g.y[1], top-r, top, 'iron', 0.0);
    }
    // front and rear cross rails, 3 mm under the side rails' tops and 5 mm inside their ends
    boxAt(out, -g.hw+0.005, g.hw-0.005, g.y[1]-0.08, g.y[1]-0.005, top-r+0.003, top-0.003, 'iron', 0.0);
    boxAt(out, -g.hw+0.005, g.hw-0.005, g.y[0]+0.005, g.y[0]+0.08, top-r+0.003, top-0.003, 'iron', 0.0);
    // the slats across, with the gaps that let the operator be seen
    const y0=g.y[0]+0.08, y1=g.y[1]-0.08;
    for(let i=1;i<=g.slats;i++){
      const yc=y0+(y1-y0)*i/(g.slats+1);
      boxAt(out, -g.hw+0.06, g.hw-0.06, yc-0.025, yc+0.025, top-r+0.012, top-0.012, 'iron', 0.0);
    }
    // a work lamp on each front post, facing the forks, and the amber beacon on the rear rail
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,0.43,0.50);
      boxAt(out, a,b, g.frontY[1]-0.01, g.frontY[1]+0.04, 1.86, 1.95, 'iron', -0.1);
      wallY(out, g.frontY[1]+0.044, a+0.01, b-0.01, 1.87, 1.94, s.night?'glow':'head', 0.25, +1);
    }
    const bc=G.beacon;
    tube(out,[bc.x,bc.y,bc.z[0]-0.01],[bc.x,bc.y,bc.z[1]],bc.r,10,'lensA',0.1);
  }

  // ---- the mast: the outer rails on the body; the inner rails ride up half the lift ----
  function buildMast(out,s){
    const m=G.mast, dzIn=s.lift*G.forks.innerTravel;
    for(const sx of [-1,1]){
      const [a,b]=xs(sx,m.outerX[0],m.outerX[1]);
      boxAt(out, a,b, m.outerY[0], m.outerY[1], m.z0, m.outerTop, 'iron', -0.05);
    }
    boxAt(out, -m.outerX[1]+0.005, m.outerX[1]-0.005, m.outerY[0]+0.005, m.outerY[1]-0.005, m.outerTop-0.08, m.outerTop-0.003, 'iron', 0.0);   // top tie
    // the lift cylinder between the rails (its barrel does not move at rest)
    tube(out,[0,m.cylY,m.z0+0.02],[0,m.cylY,1.98],0.045,10,'iron',-0.05);
    part(out,(T)=>{
      for(const sx of [-1,1]){
        const [a,b]=xs(sx,m.innerX[0],m.innerX[1]);
        boxAt(T, a,b, m.innerY[0], m.innerY[1], m.innerZ[0], m.innerZ[1], 'mast', 0.05);
      }
      boxAt(T, -m.innerX[1]+0.005, m.innerX[1]-0.005, m.innerY[0]+0.005, m.innerY[1]-0.005, m.innerZ[1]-0.07, m.innerZ[1]-0.003, 'mast', 0.1);
    }, (p)=>[p[0],p[1],p[2]+dzIn]);
  }

  // ---- the carriage, its load backrest and the two tines: ONE rigid group on `lift` ----
  function buildForks(out,s){
    const k=G.forks, dz=s.lift*k.travel;
    part(out,(T)=>{
      boxAt(T, -k.hw, k.hw, k.y[0], k.y[1], k.z[1]-0.10, k.z[1], 'iron', 0.0);                    // upper carriage bar
      boxAt(T, -k.hw, k.hw, k.y[0], k.y[1], k.z[0], k.z[0]+0.10, 'iron', -0.05);                  // lower carriage bar
      boxAt(T, -k.hw+0.04, k.hw-0.04, k.y[0]+0.01, k.y[1]-0.01, k.z[0]+0.09, k.z[1]-0.09, 'iron', -0.2);   // plate between
      // the load backrest: two outer posts, a top bar, three uprights between
      for(const sx of [-1,1]){
        const [a,b]=xs(sx,k.hw-0.04,k.hw);
        boxAt(T, a,b, k.y[0]+0.01, k.y[1]-0.02, k.z[1]-0.01, k.backTop, 'iron', -0.05, true);
      }
      boxAt(T, -k.hw, k.hw, k.y[0]+0.005, k.y[1]-0.015, k.backTop-0.06, k.backTop, 'iron', 0.0);
      for(const bx of [-0.14,0,0.14])
        boxAt(T, bx-0.02,bx+0.02, k.y[0]+0.015, k.y[1]-0.025, k.z[1]-0.01, k.backTop-0.05, 'iron', -0.1, true);
      for(const sx of [-1,1]){
        const xa=sx*k.tineX-k.tineW/2, xb=sx*k.tineX+k.tineW/2;
        boxAt(T, xa,xb, k.y[0]-0.04, k.shankY[1], k.z[1]-0.06, k.z[1]+0.02, 'iron', 0.05);         // hook over the upper bar
        boxAt(T, xa,xb, k.y[1]-0.01, k.shankY[1], k.tineZ[0], k.z[1]+0.01, 'iron', -0.1);          // shank down the carriage face
        boxAt(T, xa,xb, k.shankY[1]-0.01, k.shankY[1]+k.tineLen-0.01, k.tineZ[0], k.tineZ[1], 'iron', 0.0);   // blade
      }
    }, (p)=>[p[0],p[1],p[2]+dz]);
  }

  // ---- wheels (the rolling group): solid tyres on light rims ----
  // a drive wheel: smooth solid tyre, a light rim standing 6 mm proud of the tyre's side, a dark hub
  function driveWheel(out, xc, yc, sxOut, roll){
    const r=G.frontR, w=G.frontW, ph=roll*2*Math.PI;
    tube(out,[xc-w/2,yc,r],[xc+w/2,yc,r], r, 18, 'rubber', -0.05, true, ph);
    const xf=xc+sxOut*(w/2+0.006);
    tube(out,[xc+sxOut*(w/2-0.03),yc,r],[xf,yc,r], 0.16, 14, 'trim', 0.30, true, ph);
    tube(out,[xf,yc,r],[xf+sxOut*0.02,yc,r], 0.065, 10, 'iron', 0.1, true, ph);
    for(let k=0;k<6;k++){ const th=ph+k*Math.PI/3, py=yc+Math.cos(th)*0.11, pz=r+Math.sin(th)*0.11;
      tube(out,[xf,py,pz],[xf+sxOut*0.014,py,pz],0.016,5,'iron',-0.2,true,ph); }
  }
  // a steer wheel: its kingpin bracket STEERS with it but never rolls (the knuckle)
  function steerWheel(out, xc, yc, sxOut, roll, yawDeg){
    if(yawDeg){ const a=yawDeg*DEG, ca=Math.cos(a), sa=Math.sin(a);
      part(out,(T)=>steerWheel(T,xc,yc,sxOut,roll,0),(p)=>hingeZ(p,xc,yc,ca,sa)); return; }
    const r=G.rearR, w=G.rearW, ph=roll*2*Math.PI;
    const xb=xc-sxOut*(w/2+0.03);
    boxAt(out, Math.min(xb,xb-sxOut*0.05), Math.max(xb,xb-sxOut*0.05), yc-0.05, yc+0.05, r-0.05, r+0.20, 'iron', -0.2);
    tube(out,[xc-w/2,yc,r],[xc+w/2,yc,r], r, 16, 'rubber', -0.05, true, ph);
    const xf=xc+sxOut*(w/2+0.006);
    tube(out,[xc+sxOut*(w/2-0.03),yc,r],[xf,yc,r], 0.125, 12, 'trim', 0.30, true, ph);
    tube(out,[xf,yc,r],[xf+sxOut*0.02,yc,r], 0.05, 10, 'iron', 0.1, true, ph);
    for(let k=0;k<5;k++){ const th=ph+k*Math.PI*2/5, py=yc+Math.cos(th)*0.085, pz=r+Math.sin(th)*0.085;
      tube(out,[xf,py,pz],[xf+sxOut*0.012,py,pz],0.014,5,'iron',-0.2,true,ph); }
  }
  function buildWheels(out,s){
    const st=steerAngles(s.steer), rr=G.frontR/G.rearR;
    driveWheel(out,  G.frontWX, G.axF, +1, s.roll+s.wFR);
    driveWheel(out, -G.frontWX, G.axF, -1, s.roll+s.wFL);
    steerWheel(out,  G.rearWX,  G.axR, +1, s.roll*rr+s.wRR, st.R);
    steerWheel(out, -G.rearWX,  G.axR, -1, s.roll*rr+s.wRL, st.L);
  }

  function build(s){
    const body=[], rolling=[];
    buildChassis(body,s); buildFront(body,s); buildRear(body,s); buildStation(body,s);
    buildMast(body,s); buildForks(body,s);
    buildWheels(rolling,s);
    return body.concat(rolling);
  }

  // ---- materials (paint FIRST: the packer's default index) ----
  function makeMats(s){
    const wx=s.weather, night=s.night;
    const grime=r=>r.map(c=>mix(desat(c,wx*0.24),'#3a3128',wx*0.12));
    const rust =r=>r.map(c=>mix(c,'#6d3417',wx*0.20));
    const cool =r=>night?r.map(c=>mix(desat(c,0.30),'#1b2740',0.40)):r;
    const t=r=>cool(grime(r)), tm=r=>cool(rust(grime(r)));
    const paintRamp=BODY[s.paint]||BODY.yellow;
    return {
      paint  :{ ramp:t(paintRamp), polish:0.10 },
      trim   :{ ramp:t(TRIM) },
      iron   :{ ramp:tm(IRON) },
      mast   :{ ramp:tm(IRON) },
      plastic:{ ramp:t(PLASTIC) },
      tank   :{ ramp:t(TANK) },
      seat   :{ ramp:cool(SEAT) }, shade:{ ramp:cool(SHADE) },
      rubber :{ ramp:t(RUBBER) },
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
    const cyclic = (cue==='roll'||cue==='turn');
    for(let i=0;i<n;i++){ const t = cyclic ? i/n : i/(n-1);
      out.push(render(dir, Object.assign({}, opts, fn(t)))); }
    return out;
  }
  function project(dir, p, elev, yaw){ const v=projVert(p[0],p[1],p[2],camBasis({dir,elev,yaw})); return {x:v.sx,y:v.sy}; }
  function anchors(dir, opts){ opts=opts||{}; const s=resolve(opts), e=opts.elev;
    const P=(p)=>{ const q=project(dir,p,e,s.yaw); return { x:q.x, y:q.y, m:p }; };
    const k=G.forks, dz=s.lift*k.travel, m=G.mast;
    return {
      tailCentre:P([0,G.cwt.y[0],0.70]), cowlTop:P([0,G.cowl.y[1]-0.04,G.cowl.z[1]]),
      driverSeat:P(G.seatRef), steeringWheel:P(G.wheel.c),
      step:P([-(G.step.x[0]+G.step.x[1])/2,(G.step.y[0]+G.step.y[1])/2,G.step.z]),
      mastFoot:P([0,(m.outerY[0]+m.outerY[1])/2,m.z0]),
      fork_heel:P([k.heel[0],k.heel[1],k.heel[2]+dz]),
      forkLoadCentre:P([0,k.heel[1]+k.loadCentre,k.heel[2]+dz]),
      lpgValve:P([G.lpg.hx+0.08,G.lpg.y,G.lpg.z]), beacon:P([G.beacon.x,G.beacon.y,G.beacon.z[1]]),
      wheelFL:P([-G.frontWX,G.axF,G.frontR]), wheelFR:P([G.frontWX,G.axF,G.frontR]),
      wheelRL:P([-G.rearWX,G.axR,G.rearR]), wheelRR:P([G.rearWX,G.axR,G.rearR]),
      loa:s.B.loa, width:s.B.width, height:s.B.height, wheelbase:s.B.wheelbase,
    };
  }
  function list(){ return Object.keys(BODIES); }

  root.ForkliftIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:groundY}, defaultElev:DEFAULT_ELEV,
    order:['N','NE','E','SE','S','SW','W','NW'],
    BODY, TRIM, IRON, RUBBER, SEAT, KEY,
    BODIES, PRESETS, CUES, G, travel:{F:TF,R:TR}, FLAT_TONES,
    steer:{ axle:'rear', maxInnerDeg:STEER_MAX, maxOuterDeg:+(Math.abs(steerAngles(1).R).toFixed(2)), angles:steerAngles },
    list, dims, resolve, render, frames, anchors, project };
})(typeof globalThis!=='undefined'?globalThis:window);
