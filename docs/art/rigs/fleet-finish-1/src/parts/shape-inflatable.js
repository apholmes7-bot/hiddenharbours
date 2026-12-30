  // ---- her shape and her moving lamps, as today (docs/art/rigs/zodiacIsoRig.js) ----
  function station(u, B){
    const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), fr=f-i;
    const A=T[i], C=T[i+1];
    return { ws:lerp(A[0],C[0],fr)*B.kb, wc:lerp(A[1],C[1],fr)*B.kb,
             zc:lerp(A[2],C[2],fr)*B.kz, zs:lerp(A[3],C[3],fr)*B.kz, kz:lerp(A[4],C[4],fr)*B.kz,
             y:(-0.5+u)*B.L };
  }
  // f: 0 = keel, 0.5 = chine, 1 = sheer — one parameter across the whole rigid section
  function skinPt(u, f, B, inset){
    const st=station(u,B), k=inset?0.972:1;
    if(f<=0.5){ const t=f/0.5; return [st.wc*t*k, st.y, st.kz+(st.zc-st.kz)*t]; }
    const t=(f-0.5)/0.5; return [(st.wc+(st.ws-st.wc)*t)*k, st.y, st.zc+(st.zs-st.zc)*t];
  }
  function hullHalf(u, z, B){
    const st=station(u,B);
    if(z<=st.zc) return st.wc*clamp01((z-st.kz)/Math.max(1e-4,st.zc-st.kz));
    return st.wc+(st.ws-st.wc)*clamp01((z-st.zc)/Math.max(1e-4,st.zs-st.zc));
  }
  const soleZ = (B)=>0.42*B.kz;
  const soleHalf = (u,B)=>Math.max(0.02, hullHalf(u, soleZ(B), B)-0.035);

  // ---- collar: the swept inflatable tube ---------------------------------------------------------
  // v = 0 at the aft cone tip, 1 at the bow tip. The path rides just outboard of the sheer, lifts
  // and converges to the stem forward, and overhangs the transom aft.
  const TUBE_R = 0.270, RING = 12;
  function tubePath(v, B){
    const u = -0.026 + v*1.032;
    const uu = clamp01(u), st = station(uu, B);
    const cvg = u>0.885 ? Math.pow((u-0.885)/0.147, 1.45) : 0;         // tubes close on the stem
    const x = (st.ws + 0.055) * (1 - Math.min(1, cvg)*0.965);
    const y = (-0.5 + u)*B.L;
    const lift = u>0.86 ? (u-0.86)*0.95 : 0;                            // the bow tube rides up
    const drop = u<0 ? u*0.22 : 0;                                      // aft cone tucks down a touch
    return [x, y, st.zs + 0.135*B.kz + lift + drop];
  }
  function tubeRad(v){
    if(v < 0.085) return TUBE_R*(0.26 + 0.74*(v/0.085));                // aft cone
    if(v < 0.735) return TUBE_R;
    return TUBE_R*(1 - 0.66*Math.pow((v-0.735)/0.265, 1.25));           // bow taper
  }
  function tubeFrame(v, B){
    const e=0.004, P=tubePath(v,B);
    const Tg=v_norm(v_sub(tubePath(Math.min(1,v+e),B), tubePath(Math.max(0,v-e),B)));
    const R=v_norm(v_cross(Tg,[0,0,1])), U=v_cross(R,Tg);
    return { P, R, U };
  }
  // th: 0 = straight outboard, +PI/2 = up, -PI/2 = down
  function tubePt(v, th, B, k){
    const fr=tubeFrame(v,B), r=tubeRad(v)*(k==null?1:k);
    return [ fr.P[0]+r*(Math.cos(th)*fr.R[0]+Math.sin(th)*fr.U[0]),
             fr.P[1]+r*(Math.cos(th)*fr.R[1]+Math.sin(th)*fr.U[1]),
             fr.P[2]+r*(Math.cos(th)*fr.R[2]+Math.sin(th)*fr.U[2]) ];
  }
  // Chamber seams are a whisper, not a division. One ramp step, one facet wide: any stronger and the
  // collar reads as a string of sausages instead of one inflated tube.
  function tubeOf(A,B2,rad,mat,b,sides){
    sides=sides||6;
    const P0=A, P1=B2, ax=v_norm(v_sub(P1,P0));
    let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax), out=[];
    const ring=(P)=>{ const o=[]; for(let k=0;k<sides;k++){ const a=2*Math.PI*k/sides;
      o.push(v_add(P, v_add(v_mul(r,rad*Math.cos(a)), v_mul(u,rad*Math.sin(a))))); } return o; };
    const r0=ring(P0), r1=ring(P1);
    for(let k=0;k<sides;k++){ const k2=(k+1)%sides; out.push({v:[r0[k],r0[k2],r1[k2],r1[k]],mat,b:b||0,db:-0.12}); }
    return out;
  }
  // mirror a face list across the centreline; reversing the winding keeps the outward normal
  const NAV = { y:0.10, z:1.12, board:[0.008,0.10,0.055], lens:[0.010,0.055,0.032], lensFwd:0.02,
                white:{ x:-0.30, seat:0.084 } };
  function navGeo(B){
    const S0=soleZ(B), wall=0.34-(0.34-0.30)*(NAV.z-S0)/(1.30-S0);
    return Object.assign({}, NAV, { wall, y:0.115*B.L+NAV.y });
  }
  function navLens(kind, side, B){
    if(kind==='white'){ const g=lampGeo(B); return [NAV.white.x, g.AY+0.10, g.AZ+0.042+NAV.white.seat]; }
    const N=navGeo(B); return [side*(N.wall+2*N.board[0]+2*N.lens[0]), N.y+N.lensFwd, N.z];
  }
  function lampGeo(B){
    const AZ=B.archZ, AY=0.115*B.L-1.95, ATOPX=0.60;
    return { beacon:[ATOPX-0.10, AY+0.10, AZ+0.105], light:[0, AY+0.44, AZ-0.02], AY, AZ, ATOPX };
  }
  const BEACON = { frames:6, pattern:[1,0,1,0,0,0], colours:['blue','amber'] };
  const beaconFrame=(i)=>({ on: !!BEACON.pattern[((i|0)%BEACON.frames+BEACON.frames)%BEACON.frames] });
  function beaconFaces(B, colour){
    const g=lampGeo(B), lit=colour==='amber'?'amblit':'blulit', dim=colour==='amber'?'amb':'blu';
    const P=g.beacon, out=[];
    const push=(fs,mat,b)=>fs.forEach(f=>out.push(Object.assign({},f,{mat,b:b==null?f.b:b,db:0.42,tag:2})));
    push(tubeOf(P,[P[0],P[1],P[2]+0.085],0.046,lit,0.9), lit, 0.9);
    push(tubeOf([P[0],P[1],P[2]+0.085],[P[0],P[1],P[2]+0.105],0.030,lit,1.2), lit, 1.2);
    // halo: a small camera-facing puff one ramp step down, so the flash blooms 2 px instead of 0
    push(tubeOf([P[0],P[1],P[2]+0.04],[P[0],P[1],P[2]+0.05],0.082,dim,0.6), lit, 0.35);
    return out;
  }
  const LIGHT = { panMax:170, tiltMin:-12, tiltMax:38, r:0.105, len:0.20 };
  function lightFaces(B, opts){
    const g=lampGeo(B), P=g.light;
    const pan=Math.max(-LIGHT.panMax,Math.min(LIGHT.panMax,opts.pan||0))*DEG;
    const tilt=Math.max(LIGHT.tiltMin,Math.min(LIGHT.tiltMax,opts.tilt==null?4:opts.tilt))*DEG;
    const ax=[Math.sin(pan)*Math.cos(tilt), Math.cos(pan)*Math.cos(tilt), Math.sin(tilt)];
    const back=[P[0]-ax[0]*LIGHT.len*0.45, P[1]-ax[1]*LIGHT.len*0.45, P[2]-ax[2]*LIGHT.len*0.45];
    const front=[P[0]+ax[0]*LIGHT.len*0.55, P[1]+ax[1]*LIGHT.len*0.55, P[2]+ax[2]*LIGHT.len*0.55];
    const on = opts.on!==false;
    const out=[];
    tubeOf(back,front,LIGHT.r,'white',0.2,10).forEach(f=>out.push(Object.assign({},f,{db:0.40,tag:3})));
    // lens face
    const fr=[]; for(let k=0;k<10;k++){
      const a=2*Math.PI*k/10;
      let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
      const r1=v_norm(v_cross(ax,up)), u1=v_cross(r1,ax);
      fr.push(v_add(front, v_add(v_mul(r1,LIGHT.r*0.92*Math.cos(a)), v_mul(u1,LIGHT.r*0.92*Math.sin(a)))));
    }
    for(let k=1;k+1<10;k++) out.push({v:[fr[0],fr[k],fr[k+1]], mat:on?'silv':'glas', b:on?1.4:0.2, db:0.46, tag:3});
    return out;
  }
  const MOUNT=(B)=>({ x:0, y:-B.L/2-0.07, z:station(0,B).zs });
  // the helmsman sits behind the wheel: the starboard jockey seat, or the middle of the bench
  const HELM =(B)=>B.seats ? ({ x:0.36, y:0.115*B.L-0.62, z:soleZ(B)+0.69 }) : ({ x:0, y:0.115*B.L-0.80, z:soleZ(B)+0.55 });
  const PILOT=(B)=>({ x:HELM(B).x, y:0.115*B.L-0.30, z:soleZ(B) });
  const PAINTER=(B)=>({ x:0, y:station(0.985,B).y+0.02, z:station(0.985,B).kz+(station(0.985,B).zs-station(0.985,B).kz)*0.55 });
  const STERN_EYE=(B)=>({ x:0, y:-B.L/2+0.04, z:station(0,B).zs-0.14 });
  const BRIDLE=(B)=>({ x:0, y:station(0.115,B).y, z:soleZ(B)+0.30 });
  function seatsOf(B){
    if(!B.seats) return [{x:0, y:0.115*B.L-0.80, z:soleZ(B)+0.55}];
    const out=[];
    for(const ry of [0.115*B.L-0.62, 0.115*B.L-1.42]) for(const sx of [0.36,-0.36]) out.push({x:sx,y:ry,z:soleZ(B)+0.69});
    return out;
  }
  const SKIFF_MOTOR = { axisY:-3.57, clampZ:0.72, cell:{W:272,H:216}, pivot:{x:136,y:120},
                        variant:'guard', mounts:{ single:[0], twin:[-0.34,0.34] } };
