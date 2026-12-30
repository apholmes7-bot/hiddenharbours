  // ---- outboard motor (separate pivoting layer; own wider cell, pivot-aligned to the hull) ----
  const MG = { W:212, H:168, cx:106, cy:94 };   // motor cell geometry
  const MOTOR = { steerFrames:9, maxSteer:32, tiltMax:40, behind:[3,4,5], parts:['upper','lower'], variants:['basic','upgraded'],
    colourVariant:'upgraded', schemes:MOTOR_SCHEMES, schemeIds:Object.keys(MOTOR_SCHEMES), defaultScheme:DEFAULT_MOTOR_SCHEME,
    W:MG.W, H:MG.H, pivot:{x:MG.cx, y:MG.cy},
    angle:(f)=>-32 + (64*f)/8 };                // sheet col f (0..8) -> steer degrees
  const YA = -L/2 - 0.06, ZT = MOUNT.z;         // swivel axis (just aft of transom) / clamp height
  // motor-local frame: origin on the swivel axis at keel height; +y forward (inboard), z absolute.
  // steer: rotation about the vertical axis (+steer = tiller to port, prop to starboard -> boat turns starboard).
  // tilt: rotation about the lateral axis at clamp height (leg swings aft-up, tiller drops inboard).
  function mxform(opts){
    const sd = opts.steerDeg!=null ? opts.steerDeg : Math.max(-1,Math.min(1,opts.steer||0))*MOTOR.maxSteer;
    const sa=sd*DEG, ta=Math.max(0,Math.min(MOTOR.tiltMax,opts.tilt||0))*DEG;
    const cs=Math.cos(sa), ss=Math.sin(sa), ct2=Math.cos(ta), st2=Math.sin(ta);
    return (p)=>{
      let [x,y,z]=p;
      const y1 = y*ct2 + (z-ZT)*st2, z1 = ZT - y*st2 + (z-ZT)*ct2;   // tilt
      const x2 = x*cs - y1*ss, y2 = x*ss + y1*cs;                      // steer
      return [x2, YA+y2, z1];
    };
  }
  function box(c,h,mat,b,db,xf){
    const P=(sx,sy,sz)=>xf([c[0]+sx*h[0], c[1]+sy*h[1], c[2]+sz*h[2]]);
    const f=(v)=>({v,mat,b:b||0,db:db||0});
    return [
      f([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)]),
      f([P(-1,1,-1),P(1,1,-1),P(1,-1,-1),P(-1,-1,-1)]),
      f([P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1)]),
      f([P(1,-1,1),P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1)]),
      f([P(1,1,1),P(1,-1,1),P(1,-1,-1),P(1,1,-1)]),
      f([P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1)]),
    ];
  }
  function tube(A,B2,rad,mat,b,xf){
    const P0=xf(A), P1=xf(B2);
    const ax=v_norm(v_sub(P1,P0)); let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax);
    const ring=(P)=>[ v_add(v_add(P,v_mul(r,rad)),v_mul(u,rad)), v_add(v_add(P,v_mul(r,-rad)),v_mul(u,rad)),
                      v_add(v_add(P,v_mul(r,-rad)),v_mul(u,-rad)), v_add(v_add(P,v_mul(r,rad)),v_mul(u,-rad)) ];
    const r0=ring(P0), r1=ring(P1), out=[];
    for(let k=0;k<4;k++){ const k2=(k+1)%4; out.push({v:[r0[k],r0[k2],r1[k2],r1[k]],mat,b:b||0,db:-0.15}); }
    return out;
  }
  const GRIP_L = [0, 0.685, 0.627];   // tiller grip centre, motor-local
  // parts: 'upper' = bracket/cowl/tiller (above the sheer — ALWAYS composites over the hull);
  //        'lower' = leg/plate/skeg/prop (goes UNDER the hull for stern-away headings, MOTOR.behind)
  // ---- cowling: lofted 8-sided shell (chamfered cross-section, domed crown, aft-leaned) ----
  // profile slices [z, halfWidth, halfLength, yCentre]; two builds off one recipe:
  // 'basic'    — weathered grey/black starter (scuffs + pan rust);
  // 'upgraded' — ~15% larger, gloss-black pan, white top, red wrap stripe + side flash decals.
  function ringOf(s, SZ, ycS){
    const z=s[0], hx=s[1]*SZ, hy=s[2]*SZ, yc=s[3]*ycS, kx=0.55, ky=0.60;
    return [[hx,-hy*ky],[hx,hy*ky],[hx*kx,hy],[-hx*kx,hy],[-hx,hy*ky],[-hx,-hy*ky],[-hx*kx,-hy],[hx*kx,-hy]]
      .map(([x,y])=>[x, y+yc, z]);
  }
  function cowlFaces(X, up_){
    const SZ=up_?1.16:1, ycS=up_?1.06:1, zb=0.665, ZS=up_?1.22:1, Z=(z)=>zb+(z-zb)*ZS;
    const prof = [ [zb,.150,.175,-.130],[Z(.705),.158,.183,-.130],[Z(.735),.150,.172,-.135] ]
      .concat(up_?[[Z(.795),.147,.167,-.138]]:[])          // extra slice bounds the red stripe band
      .concat([[Z(.860),.143,.160,-.145],[Z(.925),.112,.126,-.155],[Z(.958),.062,.072,-.163]]);
    const bands = up_
      ? [['blk',-.3],['blk',-.12],['red',.18],['cowl',.12],['cowl',.28],['cowl',.42]]
      : [['moto',-.5],['moto',-.3],['moto',.02],['moto',.14],['moto',.26]];
    const cap = up_?['cowl',.5]:['moto',.34];
    const rings = prof.map(s=>ringOf(s,SZ,ycS).map(X));
    const fs=[];
    for(let i=0;i<rings.length-1;i++){
      const lo=rings[i], hi=rings[i+1], [mat,b]=bands[i];
      for(let k=0;k<8;k++){ const k2=(k+1)%8; fs.push({v:[lo[k],lo[k2],hi[k2],hi[k]],mat,b,db:0}); }
    }
    fs.push({v:rings[rings.length-1].slice(),mat:cap[0],b:cap[1],db:0});                 // crown cap
    fs.push({v:rings[0].slice().reverse(),mat:bands[0][0],b:bands[0][1]-0.3,db:0});      // pan underside
    const topZ = prof[prof.length-1][0];
    return fs.concat(box([0,-0.14,topZ+0.013],[0.05,0.04,0.013], up_?'blk':'moto', up_?0.2:-0.15, -0.02, X)); // lift handle
  }
  function cowlDecals(X, up_){
    const fs=[], q=(x0,y0,z0,y1,z1,mat,b)=>{   // proud side quad at constant x, outward-facing
      const v = x0<0 ? [[x0,y1,z0],[x0,y0,z0],[x0,y0,z1],[x0,y1,z1]] : [[x0,y0,z0],[x0,y1,z0],[x0,y1,z1],[x0,y0,z1]];
      fs.push({v:v.map(X),mat,b,db:-0.02});
    };
    if(up_){
      q( 0.172,-0.240,0.835,-0.070,0.895,'red',.3);    // side flash decals in the white band
      q(-0.172,-0.240,0.835,-0.070,0.895,'red',.3);
    } else {
      q( 0.154,-0.205,0.762,-0.115,0.792,'moto',1.5);  // worn-paint scuffs
      q(-0.154,-0.095,0.748,-0.030,0.775,'moto',1.3);
      q( 0.1605,-0.200,0.672,-0.150,0.700,'iron',0.4); // pan rust
      q(-0.1605,-0.115,0.668,-0.060,0.695,'iron',0.3);
    }
    return fs;
  }
  function motorFaces(opts){
    const X=mxform(opts), I=(p)=>[p[0], YA+p[1], p[2]];
    const up_ = opts.variant==='upgraded';
    const part=opts.part||'all', up=part!=='lower', lo=part!=='upper';
    const legS = up_?1.12:1, legM = up_?'blk':'moto';
    let fs=[];
    if(up){
      fs=fs.concat(box([0,0.05,0.545],[0.085,0.095,0.06],'moto',-0.45,0,I));   // clamp bracket (fixed to transom)
      fs=fs.concat(cowlFaces(X,up_)).concat(cowlDecals(X,up_));
      fs=fs.concat(tube([0,0.02,0.76],[0,0.60,0.645],0.030, up_?'moto':'iron', up_?0.3:0.15, X));  // tiller arm
      fs=fs.concat(tube([0,0.58,0.648],[0,0.79,0.606],0.044, up_?'blk':'wood', up_?0.05:0.35, X)); // tiller grip
    }
    if(lo){
      fs=fs.concat(box([0,-0.14,0.36],[0.05*legS,0.06*legS,0.33],legM,-0.3,0,X));        // mid leg
      fs=fs.concat(box([0,-0.14,0.085],[0.095*legS,0.11*legS,0.014],legM,-0.15,0,X));    // cavitation plate
      fs=fs.concat(box([0,-0.17*legS,0.02],[0.018,0.08*legS,0.05],legM,-0.4,0,X));       // skeg
      fs=fs.concat(box([0,-0.235*legS,0.085],[0.013,0.045*legS,0.048],'moto', up_?0.6:-0.55,0,X)); // prop
      if(!up_) fs=fs.concat(box([0,-0.203,0.30],[0.014,0.004,0.035],'iron',0.35,-0.02,X)); // rust streak on leg
    }
    return fs;
  }
  function renderMotor(dir, opts){
    opts = (typeof opts==='number') ? {elev:opts} : (opts||{});
    return _toRGBA(_paint(motorFaces(opts), Object.assign({}, opts, {dir}), false, MG), MG.W, MG.H);
  }
  function tillerGrip(dir, opts){   // grip centre in MOTOR-cell coords, for the operator's aft hand
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const g=mxform(opts)(GRIP_L), p=projVert(g[0],g[1],g[2],camBasis(opts),MG);
    return { x:p.sx, y:p.sy };
  }

  // ---- oars (third overlay layer — HULL cell + pivot, so it stacks straight onto either build) ----
  const OAR = { rowFrames:8, states:['row','shipped','trailing'], W, H, pivot:{x:cx,y:cy} };
  const O_LOUT=1.62, O_LIN=0.80, O_TS=0.032, O_BLEN=0.54, O_BW=0.115, O_BT=0.011;
  function oarlockPt(side){ const st=station(OARLOCK_U); return [ side*(st.ws-TH*0.2), st.y, st.kz+st.dep+0.078 ]; }
  function oarDir(side, sweepDeg, dipDeg){ const f=sweepDeg*DEG, p=dipDeg*DEG;
    return [ side*Math.cos(f)*Math.cos(p), -Math.sin(f)*Math.cos(p), -Math.sin(p) ]; }
  function oarPose(state, t){
    // shipped: not in the locks — slid aft along their own axis and canted inboard, lying across the thwarts
    if(state==='shipped'||state==='resting') return { sweep:-86, dip:-3, slide:-0.62, dx:-0.30, dz:-0.10 };
    if(state==='trailing') return { sweep: 74, dip: 13 };                    // dragging aft in the water
    const tt=(((t||0)%1)+1)%1, a=2*Math.PI*tt;                               // pulling: blade traces an ellipse
    return { sweep: 32*Math.sin(a), dip: 9 + 13*Math.cos(a) };   // catch 22deg down .. recovery 4deg clear of the water
  }
  function slab(quad, n, t, mat, b){       // flat board from 4 corners + thickness along n
    const o=v_mul(n,t), A=quad.map(p=>v_add(p,o)), Bq=quad.map(p=>v_sub(p,o)), fs=[];
    fs.push({v:A,mat,b:b||0,db:0});
    fs.push({v:[Bq[3],Bq[2],Bq[1],Bq[0]],mat,b:(b||0)-1.0,db:0});
    for(let k=0;k<4;k++){ const k2=(k+1)%4; fs.push({v:[A[k],A[k2],Bq[k2],Bq[k]],mat,b:(b||0)-0.5,db:0}); }
    return fs;
  }
  function oarSeat(side, pose){            // where the loom sits: the lock when pulling, shifted when shipped
    const O=oarlockPt(side), d=oarDir(side,pose.sweep,pose.dip);
    const P=[ O[0]+(pose.dx||0)*side, O[1], O[2]+(pose.dz||0) ];
    return { P: v_add(P, v_mul(d, pose.slide||0)), d };
  }
  function buildOar(side, pose){
    const seat=oarSeat(side,pose), P=seat.P, d=seat.d;
    const hand=v_sub(P, v_mul(d,O_LIN));                    // inboard end (the grip)
    const thr=v_add(P, v_mul(d,O_LOUT-O_BLEN));             // blade throat
    const tip=v_add(P, v_mul(d,O_LOUT));
    let lat=v_cross(d,[0,0,1]); if(Math.hypot(lat[0],lat[1],lat[2])<1e-4) lat=[1,0,0];
    lat=v_norm(lat); const nrm=v_norm(v_cross(lat,d));
    const fs=[];
    fs.push(...tube(hand, thr, O_TS, 'oar', 0.15, ID));                                     // loom
    fs.push(...tube(hand, v_add(hand, v_mul(d,0.17)), O_TS*1.22, 'oar', -0.35, ID));        // grip
    fs.push(...tube(v_sub(P,v_mul(d,0.055)), v_add(P,v_mul(d,0.055)), O_TS*1.4, 'iron', 0.05, ID)); // leather collar at the lock
    const w0=O_BW*0.42, w1=O_BW;
    fs.push(...slab([ v_add(thr,v_mul(lat,w0)), v_add(tip,v_mul(lat,w1)),
                      v_sub(tip,v_mul(lat,w1)), v_sub(thr,v_mul(lat,w0)) ], nrm, O_BT, 'oar', 0.45));
    return fs;
  }
  function sidePose(opts, side){ const o=(side<0?opts.port:opts.star)||{};
    return oarPose(o.state||opts.state||'row', (o.t!==undefined?o.t:opts.t)||0); }
  function oarFaces(opts){ const ss = opts.side==='port'?[-1]:opts.side==='star'?[1]:[-1,1];
    return ss.reduce((f,s)=>f.concat(buildOar(s,sidePose(opts,s))),[]); }
  function renderOars(dir, opts){
    opts = (typeof opts==='number') ? {elev:opts} : (opts||{});
    return _toRGBA(_paint(oarFaces(opts), Object.assign({}, opts, {dir}), false));
  }
  function oarHandles(dir, opts){          // per-side grip position (hull-cell px) for a rower's hands
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), res=[];
    for(const side of [-1,1]){
      const pose=sidePose(opts,side), seat=oarSeat(side,pose);
      const Hp=v_sub(seat.P, v_mul(seat.d,O_LIN)), p=projVert(Hp[0],Hp[1],Hp[2],B);
      res.push({ side:side<0?'port':'star', x:p.sx, y:p.sy });
    }
    return res;
  }

  // ---- anchors (hull-cell px; pass rock(i) so they ride the wave) ----
  function _anchor(P){ return function(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const p=projVert(P.x, P.y, P.z, camBasis(opts)); return { x:p.sx, y:p.sy };
  }; }
  const rowSeat=_anchor(ROW_SEAT), helmSeat=_anchor(HELM), painter=_anchor(PAINTER), sternEye=_anchor(STERN_EYE);

  // pilot foot-contact on the floor just forward of the stern bench (works the tiller) — rides the wave
  function pilotStand(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const st=station((PILOT.y+L/2)/L), B=camBasis(opts), p=projVert(PILOT.x, PILOT.y, st.kz+FLOOR, B);
    return { x:p.sx, y:p.sy };
  }
  // running lights, hull-cell px: red and green on the bow topsides, the all-about white on its quarter pole
  function navMounts(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), pt=(v)=>{ const p=projVert(v[0],v[1],v[2],B); return {x:p.sx,y:p.sy}; };
    return { port: pt(sidelightAt(-1)), star: pt(sidelightAt(1)), mast: pt(lanternLens()) };
  }

