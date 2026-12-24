/* Parametric ISO punt, 5.2 m, on the hull layout (docs/art/hull-layout-spec.md): hull id 'punt_iso', an OPEN boat.
   The player's first boat of his own: lapped planks, ribs, a square painted transom with a motor board, three
   thwarts on square knees, a grating of floorboards, oarlocks, her painter coiled forward. Her offsets, thwarts,
   oarlocks, motor clamp, mooring rings and lamp points are those of docs/art/rigs/puntIsoRig.js; the outboard and
   the oars are the same moving parts, laid over her in the same cells.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 184x168, pivot (92,94), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 184, H = 168, cx = 92, cy = 94;
  const ROCK = { frames: 8, rollA: 4.2, pitchA: 2.4, heaveA: 1.5, period: 2.6 };
//@@CORE@@
//@@PAINT@@
  const rockMotion = rockOf(ROCK), painter2 = painterOf(W, H, cx, cy, KEY);
//@@TABLES@@
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  const hullOf = (o) => { const M = palette(o).mats; return { paint:M.paint, trim:M.trim, gold:M.gold, bottom:M.bottom, wood:M.wood, iron:M.iron, moto:M.moto, rope:M.rope, tin:M.tin, red:flatM(RED,-1), grn:flatM(GRN) }; };
  const TABLES = tablesOf({ ids:Object.keys(SCHEMES), def:DEFAULT_SCHEME, hull:(id)=>hullOf({ scheme:id }), custom:(p)=>hullOf({ paint:p }), room:()=>({}), own:{ paint:['finish','paint'], trim:['finish','paint'], wood:['finish','wood'] },
    over:{ sole:'wood', hull:'paint' }, wood:true, W, H, pivot:{ x:cx, y:cy }, KEY,
    notes:{ dmuck:'bait and muck on the floorboards between the thwarts', dweed:'weed and bilge scum on the boards aft and forward', hscum:'the scum line along her side at the waterline', scuff:'the paint knocked off where the oars and the wharf rub her' } });

  // ---- today's numbers ----
  const L = 5.2, TH = 0.035, FLOOR = 0.06, SEAT = 0.30, DWL = 0.19, OARLOCK_U = 0.42, NSEG = 24;
  const T = [[0.62,0.46,0.48,0.08],[0.72,0.52,0.46,0.02],[0.77,0.55,0.45,0.00],[0.79,0.56,0.44,0.00],[0.78,0.55,0.44,0.00],[0.74,0.51,0.45,0.01],[0.64,0.42,0.47,0.05],[0.45,0.26,0.51,0.12],[0.06,0.03,0.56,0.24]];
  function station(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, A=T[i], B=T[i+1]; return { ws:lerp(A[0],B[0],t), wb:lerp(A[1],B[1],t), dep:lerp(A[2],B[2],t), kz:lerp(A[3],B[3],t), y:-L/2+u*L }; }
  // the same offsets, faired
  function fair(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)], q=(k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t);
    return { ws:Math.min(0.79,q(0)), wb:Math.min(0.56,q(1)), dep:q(2), kz:Math.max(0,q(3)), y:-L/2+u*L }; }
  const uY=(y)=>clamp01((y+L/2)/L), sheer=(u)=>{ const s=fair(u); return s.kz+s.dep; }, bow=(f)=>0.84;
  const skin=(side,u,f,o)=>{ const s=fair(u); return [side*Math.max(0.01,s.wb+(s.ws-s.wb)*Math.pow(clamp01(f),bow(f))+(o||0)), s.y, s.kz+s.dep*f]; };
  const FT = FLOOR+0.028, inHalf=(u,f)=>skin(1,u,f)[0]-TH, inAt=(u,h)=>inHalf(u,h/fair(u).dep);          // the inner skin; by height over the keel
  const HULL_ID='punt_iso', HELM=(()=>{ const s=station(0.15); return { x:0, y:s.y, z:s.kz+SEAT }; })(), ROW_SEAT=(()=>{ const s=station(0.48); return { x:0, y:s.y, z:s.kz+SEAT }; })(), BOW_SEAT=(()=>{ const s=station(0.74); return { x:0, y:s.y, z:s.kz+SEAT }; })();
  const PAINTER=(()=>{ const s=station(0.962); return { x:0, y:s.y, z:s.kz+s.dep+0.05 }; })(), STERN_EYE={ x:-0.42, y:-L/2+0.20, z:T[0][3]+T[0][2]+0.028 }, MOUNT={ x:0, y:-L/2, z:T[0][3]+T[0][2] };
  const PILOT={ x:0, y:-1.25 }, TUBS=[{x:0,y:-1.00},{x:0,y:0.60}].map((m)=>({ x:m.x, y:m.y, z:station(uY(m.y)).kz+FLOOR }));
  const SIDELIGHT={ u:0.80, inset:0.08, rise:0.05 }, LANTERN={ x:0.50, y:-2.48, step:[0.035,0.035,0.026], stepRise:0.04, pole:0.62, poleHalf:0.018, foot:0.18 };
  const sidelightAt=(side)=>{ const s=station(SIDELIGHT.u); return [side*(s.ws-SIDELIGHT.inset), s.y, s.kz+s.dep+SIDELIGHT.rise]; }, lanternLens=()=>[LANTERN.x, LANTERN.y, T[0][3]+T[0][2]+LANTERN.stepRise+LANTERN.pole+LANTERN.foot];
  const THWARTS=[['stern_bench',0.15,0.34],['rowing_thwart',0.48,0.20],['forward_thwart',0.74,0.20]];

  const pen=penOf(), F=pen.F, WF=[], LAMPS=[], LIT={ port:'#ff6a52', star:'#57f0a0', white:'#fff2c8' };
  // three lapped strakes a side, then the cove line and the painted sheer strake: [f0, f1, material, tone, lap]
  const LAPS=[[0,1/3,'paint',1.1],[1/3,0.60,'paint',1.1],[0.60,0.79,'paint',1.1]], LAP=0.016;
  (function build(){
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, out=[side,0.1,-0.1], q=(f0,f1,o0,o1,mat,b,db)=>pen.face([skin(side,u0,f0,o0),skin(side,u1,f0,o0),skin(side,u1,f1,o1),skin(side,u0,f1,o1)],mat,b,db||0,out);
      pen.at('hull','shell');
      LAPS.forEach(([f0,f1,m,b],k)=>{ q(f0,f1,k?LAP:0,0,m,b,0); if(k) q(f0-0.075,f0+0.005,0.004,0.004,m,b-0.98,0.006); });   // the shadow under each lap
      q(0.79,0.86,LAP*0.6,LAP*0.5,'gold',0.3,0); pen.at('hull','trim'); q(0.86,1,LAP*1.4,LAP*1.4,'trim',0.2,0);
      pen.at('hull','shell'); pen.face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'bottom',-1.0,0,[0,0,-1]);
      const h0=skin(side,u0,DWL*0.62/fair(u0).dep), h1=skin(side,u1,DWL*0.62/fair(u1).dep);                                   // her bottom paint, carried up to a level line
      const lv=(u)=>clamp01((0.115-fair(u).kz)/fair(u).dep); if(lv(u0)+lv(u1)>0.01) q(0,0,0,0,'bottom',0,0), pen.face([skin(side,u0,0,0.003),skin(side,u1,0,0.003),skin(side,u1,lv(u1),0.003),skin(side,u0,lv(u0),0.003)],'bottom',0,0.004,out);
      // inside: the lining in three strakes, foot on the floorboards
      pen.at('hull','lining'); const I=(u,f)=>{ const p=skin(side,u,f); return [side*Math.max(0.005,Math.abs(p[0])-TH),Math.max(p[1],-L/2+0.012),p[2]-(f>0.98?0.01:0)]; }, inn=[-side,0,0.2], foot=(u)=>0.050/fair(u).dep;
      const G=[0,0.40,0.70,1]; for(let k=0;k<3;k++){ const a=(u)=>k?G[k]:foot(u); pen.face([I(u0,a(u0)),I(u1,a(u1)),I(u1,G[k+1]),I(u0,G[k+1])],'wood',-0.7,0,inn); if(k) pen.face([I(u0,G[k]-0.075),I(u1,G[k]-0.075),I(u1,G[k]),I(u0,G[k])],'wood',-0.99,0.012,inn); }
      // the rail: a painted cap with the inwale inside it
      pen.at('hull','trim'); const cp=(u,a)=>{ const p=skin(side,u,1); return [side*Math.max(0,Math.abs(p[0])+a),p[1],p[2]+0.012]; };
      pen.face([cp(u0,LAP*1.6),cp(u1,LAP*1.6),cp(u1,-0.050),cp(u0,-0.050)],'trim',0.7,0.02,[0,0,1]); pen.face([cp(u0,-0.048),cp(u1,-0.048),cp(u1,-0.085),cp(u0,-0.085)],'wood',0.5,0.02,[0,0,1]); }
    // the ribs
    pen.at('hull','fit');
    for(const u of [0.07,0.26,0.36,0.58,0.67,0.84]) for(const side of [-1,1]){ const s=fair(u), w=0.022, P=(f,dy,o)=>{ const p=skin(side,u,f); return [side*(Math.abs(p[0])-TH-o),p[1]+dy,p[2]]; }, f0=0.07/s.dep, fs=[f0,0.4,0.7,0.97];
      for(let k=0;k<3;k++) pen.face([P(fs[k],-w,0.022),P(fs[k],w,0.022),P(fs[k+1],w,0.022),P(fs[k+1],-w,0.022)],'wood',0.5,0.014,[-side,0,0.2]); }
    // the transom: the planks' bands carried across it, square, painted; the motor board on it, a doubler inside
    pen.at('hull','shell'); const tp=(s,f)=>skin(s,0,f), y0=-L/2;
    for(const [f0,f1,m,b] of [[0,0.79,'paint',0.5],[0.79,0.86,'gold',0],[0.86,1,'trim',-0.1]]) pen.face([tp(-1,f0),tp(1,f0),tp(1,f1),tp(-1,f1)],m,b,0.005,[0,-1,0]);
    pen.face([tp(-1,0),tp(1,0),tp(1,0.075),tp(-1,0.075)],'bottom',-0.3,0.008,[0,-1,0]);
    { const z=(f)=>fair(0).kz+fair(0).dep*f, h=(f)=>tp(1,f)[0]; pen.face([[-h(0.42),y0-0.004,z(0.40)],[h(0.42),y0-0.004,z(0.40)],[h(0.42),y0-0.004,z(0.47)],[-h(0.42),y0-0.004,z(0.47)]],'paint',-0.5,0.008,[0,-1,0]); }
    pen.at('hull','lining'); { const y=y0+0.012, a=inAt(0,0.05), b=inHalf(0,1), zb=fair(0).kz+0.05, zt=sheer(0)-0.01; pen.face([[-a,y,zb],[a,y,zb],[b,y,zt],[-b,y,zt]],'wood',-0.5,0,[0,1,0]); }
    pen.at('hull','trim'); pen.span(-0.60,0.60,y0-0.012,y0+0.045,sheer(0),sheer(0)+0.022,'trim',0.7,0.022);
    pen.at('hull','fit'); { const zt=sheer(0); pen.span(-0.16,0.16,y0-0.045,y0,zt-0.30,zt+0.024,'wood',0.4,0.02); pen.span(-0.16,0.16,y0+0.012,y0+0.05,zt-0.26,zt+0.024,'wood',0.2,0.02); for(const x of [-0.11,0.11]) pen.block([x,y0-0.048,zt-0.22],[0.018,0.01,0.018],'iron',2,0.03); }
    // the stem
    pen.at('hull','shell'); for(const [f0,f1,m] of [[0,0.79,'paint'],[0.79,0.86,'gold'],[0.86,1.03,'trim']]) pen.face([[-0.075,L/2+0.005,fair(1).kz+0.56*f0],[0.075,L/2+0.005,fair(1).kz+0.56*f0],[0.075,L/2+0.005,fair(1).kz+0.56*f1],[-0.075,L/2+0.005,fair(1).kz+0.56*f1]],m,0,0.005,[0,1,0]);
    // the floorboards: five wide boards with the gaps between them, run fore and aft
    pen.at('main_deck','floor'); const N=16, row=(i)=>{ const u=lerp(0.004,0.92,i/N), s=fair(u); return { y:Math.max(s.y,y0+0.012), z:s.kz+FT, w:Math.max(0.02,inAt(u,FT)+0.004) }; };
    for(let i=0;i<N;i++){ const a=row(i), b=row(i+1); pen.face([[-a.w,a.y,a.z],[a.w,a.y,a.z],[b.w,b.y,b.z],[-b.w,b.y,b.z]],'wood',0,0,[0,0,1]);
      for(const x of [-0.36,-0.12,0.12,0.36]) if(Math.min(a.w,b.w)>Math.abs(x)+0.05) pen.face([[x-0.018,a.y,a.z+0.002],[x+0.018,a.y,a.z+0.002],[x+0.018,b.y,b.z+0.002],[x-0.018,b.y,b.z+0.002]],'wood',-1.6,0.008,[0,0,1]); }
    // the thwarts, a stringer under their ends, a square knee each side
    pen.at('main_deck','fit');
    for(const [id,u,bd] of THWARTS){ const s=station(u), zt=s.kz+SEAT, y=s.y, ya=y-bd/2, yb=y+bd/2, h=Math.min(inAt(uY(ya),SEAT-0.05),inAt(uY(yb),SEAT-0.05))-0.004;
      pen.span(-h,h,ya,yb,zt-0.045,zt,'wood',1.0,0); if(bd>0.3) pen.face([[-h,y-0.016,zt+0.002],[h,y-0.016,zt+0.002],[h,y+0.016,zt+0.002],[-h,y+0.016,zt+0.002]],'wood',-0.4,0.008,[0,0,1]);
      for(const sx of [-1,1]) pen.span(sx*(h-0.075),sx*h,y-Math.min(0.075,bd/2-0.02),y+Math.min(0.075,bd/2-0.02),zt,zt+0.085,'wood',0.2,0); }
    { const y=fair(0.918).y, z0=fair(0.918).kz+0.05, a=inAt(0.918,0.06)+0.01, b=inHalf(0.918,1)+0.01; pen.at('hull','lining'); pen.face([[-a,y,z0],[a,y,z0],[b,y,sheer(0.918)],[-b,y,sheer(0.918)]],'wood',-0.9,0.02,[0,-1,0]); }
    // breasthook, quarter knees, the two mooring rings
    pen.at('hull','fit');
    { const a=skin(1,0.92,1), z=sheer(0.95)+0.016; pen.face([[-a[0]+0.03,a[1],z],[a[0]-0.03,a[1],z],[0.05,L/2-0.02,sheer(1)+0.014],[-0.05,L/2-0.02,sheer(1)+0.014]],'wood',1.0,0.03,[0,0,1]); }
    for(const side of [-1,1]){ const c=skin(1,0,1)[0]-0.04, z=sheer(0)+0.024; pen.face([[side*c,y0+0.03,z],[side*c,y0+0.40,sheer(0.077)+0.018],[side*0.30,y0+0.03,z]],'wood',1.0,0.03,[0,0,1]); }
    const ring=(x,y,z,r)=>{ pen.block([x,y,z-0.012],[r,r,0.010],'iron',0.4,0.03); pen.ring([x,y,z+0.004],[1,0,0],[0,1,0],r*0.42,r,8,'tin',1.4,0.035,[0,0,1]); };
    ring(0,PAINTER.y,PAINTER.z,0.052); ring(STERN_EYE.x,STERN_EYE.y,STERN_EYE.z+0.01,0.046);
    // oarlocks on their chocks
    for(const side of [-1,1]){ const s=station(OARLOCK_U), x=side*(s.ws-TH*0.6), z=s.kz+s.dep; pen.span(x-0.03,x+0.03,s.y-0.09,s.y+0.09,z,z+0.03,'wood',0.6,0.03); for(const d of [-1,1]) pen.span(x-0.018,x+0.018,s.y+d*0.036-0.014,s.y+d*0.036+0.014,z+0.03,z+0.12,'tin',0.6,0.04); }
    // the painter, from the ring down to its coil; the bailer; the outboard's tank
    pen.at('main_deck','fit');
    { const cu=0.835, c=fair(cu), cz=c.kz+FT+0.02, w=0.024, run=[[PAINTER.y-0.05,PAINTER.z+0.004],[fair(0.93).y,sheer(0.93)+0.02],[fair(0.90).y,fair(0.90).kz+FT+0.02],[c.y+0.17,cz]];
      for(let i=0;i<3;i++) pen.face([[-w,run[i][0],run[i][1]],[w,run[i][0],run[i][1]],[w,run[i+1][0],run[i+1][1]],[-w,run[i+1][0],run[i+1][1]]],'rope',1.2,0.04,[0,0.2,1]);
      pen.ring([0,c.y,cz],[1,0,0],[0,1,0],0.065,0.19,10,'rope',1.0,0.02,[0,0,1]); pen.ring([0,c.y,cz+0.03],[1,0,0],[0,1,0],0.065,0.13,10,'rope',1.9,0.02,[0,0,1]); }
    { const z=station(uY(-0.36)).kz+FT; pen.span(0.24,0.36,-0.445,-0.275,z,z+0.085,'tin',0.9,0.01); pen.span(0.285,0.315,-0.54,-0.44,z+0.05,z+0.07,'tin',0.4,0.01); pen.face([[0.262,-0.42,z+0.087],[0.338,-0.42,z+0.087],[0.338,-0.30,z+0.087],[0.262,-0.30,z+0.087]],'tin',-2,0.015,[0,0,1]); }
    { const z=station(uY(-1.40)).kz+FT; pen.span(0.21,0.43,-1.55,-1.25,z,z+0.18,'red',0,0.01); pen.span(0.29,0.35,-1.35,-1.29,z+0.18,z+0.21,'iron',2,0.01); pen.bar([0.25,-1.47,z+0.20],[0.39,-1.47,z+0.20],0.02,'iron',2,0.01); }
    // her lamps: red and green on brackets off the rail, the all-about white on its pole at the quarter
    pen.at('hull','fit');
    for(const side of [-1,1]){ const p=sidelightAt(side), nm=side<0?'port':'star', x=p[0], zc=sheer(SIDELIGHT.u); LAMPS.push({ id:nm, kind:'sidelight', pos:p, on:'a dark hood on a wooden block screwed to the inside of the rail' });
      pen.span(x-side*0.05,x+side*0.055,p[1]-0.075,p[1]+0.075,zc-0.045,zc+0.012,'wood',0.6,0.02); pen.block([x-side*0.045,p[1],p[2]+0.012],[0.014,0.07,0.05],'iron',1.4,0.03); pen.block([x,p[1]-0.06,p[2]+0.012],[0.045,0.014,0.05],'iron',1.4,0.03); pen.block([x,p[1],p[2]+0.062],[0.055,0.07,0.012],'iron',2,0.03);
      pen.block(p,[0.035,0.048,0.046],side<0?'red':'grn',1.2,0.04,{ lit:LIT[nm], lamp:nm }); }
    { const p=lanternLens(), z0=sheer(0)+0.02; LAMPS.push({ id:'mast', kind:'masthead', pos:p, on:'an aluminium pole stepped in a block on the starboard quarter knee' });
      pen.span(p[0]-0.05,p[0]+0.05,p[1]-0.05,p[1]+0.05,z0,z0+0.06,'wood',0.6,0.03); pen.bar([p[0],p[1],z0+0.04],[p[0],p[1],p[2]-0.07],0.022,'moto',1,0.03);
      pen.block([p[0],p[1],p[2]-0.06],[0.045,0.045,0.018],'iron',2,0.03); pen.block(p,[0.038,0.038,0.045],'paint',9,0.04,{ lit:LIT.white, lamp:'mast' }); pen.block([p[0],p[1],p[2]+0.058],[0.045,0.045,0.015],'iron',2,0.03); }
  })();

  // ---- wear: muck and weed on the boards, scum and scuffs on her side ----
  (function wear(){
    const put=(f,lv,ro)=>WF.push(Object.assign(f,{ lv:LV[lv], ro:RO[ro], it:false }));
    let seed=3; const zB=(y)=>{ const f=clamp01((uY(y)-0.004)/0.916)*16, k=Math.min(15,Math.floor(f)), Z=(j)=>fair(lerp(0.004,0.92,j/16)).kz+FT; return lerp(Z(k),Z(k+1),f-k); }, wB=(y)=>inAt(uY(y),FT)-0.02;
    // half a board wide each, edge to edge with the boards
    const boards=(mat,x0,x1,ya,yb)=>{ for(const [p,q,a0,b0,heart] of stainStrips(x0,x1,ya,yb,0.12,seed++)){ const n=Math.max(1,Math.round((b0-a0)/0.3)); for(let i=0;i<n;i++){ const a=lerp(a0,b0,i/n), b=lerp(a0,b0,(i+1)/n), m=Math.min(wB(a),wB(b)); if(Math.abs((p+q)/2)+0.02>m) continue; const X=(x)=>Math.max(-m,Math.min(m,x));
        put({ v:facing([[X(p),a,zB(a)],[X(q),a,zB(a)],[X(q),b,zB(b)],[X(p),b,zB(b)]],[0,0,1]), mat, b:heart?-0.75:0, db:heart?0.006:0.004 },'main_deck','floor'); } } };
    boards('dmuck',-0.36,0.12,-1.00,-0.42); boards('dmuck',0,0.36,0.14,0.68); boards('dweed',-0.48,-0.12,-1.72,-1.10); boards('dweed',0.12,0.48,-0.98,-0.55); boards('dweed',-0.36,0,0.55,1.08);
    const side=(s,mat,ua,ub,k,at)=>{ const [f0,f1]=LAPS[k], out=[s,0.1,-0.1], C=alongCuts(ua,ub,12,NSEG); for(let j=0;j+1<C.length;j++){ const a=C[j], b=C[j+1], qa=at((a-ua)/(ub-ua)), qb=at((b-ua)/(ub-ua)); if(!qa||!qb) continue; const i=Math.min(NSEG-1,Math.floor((a+b)/2*NSEG)), u0=i/NSEG, u1=(i+1)/NSEG;
        const raw=[skin(s,u0,f0,k?LAP:0),skin(s,u1,f0,k?LAP:0),skin(s,u1,f1),skin(s,u0,f1)], v=facing(raw,out), rev=v!==raw, sa=clamp01((a-u0)*NSEG), sb=clamp01((b-u0)*NSEG);
        put(wMark({ v, b:0.6, db:0 },[[sa,qa[0]],[sb,qb[0]],[sb,qb[1]],[sa,qa[1]]].map(([p,t])=>[p,rev?1-t:t]),mat,out),'hull','shell'); } };
    const wide=(k)=>(q)=>{ const r=rubAt(k)(q); return r&&[r[0]-0.10,r[1]+0.10]; };   // her strakes are narrow: the rubs are drawn a little fatter
    for(const s of [-1,1]){ side(s,'hscum',s<0?0.10:0.20,s<0?0.46:0.60,0,scumAt(0.36,0.98)); for(let k=0;k<3;k++){ side(s,'scuff',0.31,0.47,2,wide(k)); side(s,'scuff',s<0?0.58:0.68,s<0?0.72:0.84,1,wide(k)); } }
    side(-1,'hscum',0.62,0.76,0,scumAt(0.36,0.98));
  })();

  // ==== the hull layout: an open boat ====
  function faceList(state){ const w=state && state.wear!=null && state.wear!==false; return w ? F.concat(WF) : F.slice(); }
  const interiorFaces=()=>[], doorFaces=()=>[], partFaces=(id)=>id==='lamps'?F.filter((f)=>f.lamp):[], COCKPIT_Z=q3(FT);
  const fitCheck=(tol)=>({ tol:tol==null?0.01:tol, faces:0, outside:0, worst:0, note:'an open boat: no room faces to check' });
  const CUTAWAY={ ghost:{ deck:[] }, gate:{ deck:[] }, shows:{ deck:null }, note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). deck lifts nothing: an open boat with nothing over her.' };
  const { render, renderCut }=layoutOf({ painter:painter2, CUTAWAY, faceList, doorFaces, interiorFaces, matsFor:TABLES.matsFor });
  const lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.on }));
  function geometry(){ return { schema:'hidden-harbours/hull-geometry@1', rig:'puntIsoRig.js', exportSymbol:'PuntIso', hull:HULL_ID, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
    levels:[{ id:'main_deck', deck:'floorboards', sole:COCKPIT_Z, ceil:null, kind:'open', soleZ:COCKPIT_Z, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'an open boat: the floorboards are under the sky' } }],
    cutaway:JSON.parse(JSON.stringify(CUTAWAY)), lamps:lampRows(),
    parts:[{ id:'motor', group:'layer', mount:v3([MOUNT.x,MOUNT.y,MOUNT.z]), note:'the outboard is its own layer (renderMotor, motorFaces), clamped to the motor board; it steers and tilts about MOUNT' },{ id:'oars', group:'layer', note:'the oars are their own layer (renderOars, oarFaces), in the locks at OARLOCK_U' }], states:{} }; }
  function walk(){ const R=WALK.radius, ys=[-2.05,-1.65,-1.25,-0.85,-0.35,0.10,0.55,0.95,1.35], rows=ys.map((y)=>[q3(Math.max(0.03,Math.floor((inAt(uY(y),FT)-0.045)*1000)/1000-0.15)),y]);
    // the shoulders pass over the rail, 0.38 m up: it is the boots, 0.15 m either side of the centre, that must stay on the boards
    const floor={ id:'floor', cut:'deck', z:COCKPIT_Z, poly:rows.concat(rows.slice().reverse().map((r)=>[-r[0],r[1]])), holes:[], note:'the floorboards, stern bench to bow thwart. Whole: the three thwarts cross it '+q3(SEAT-FT)+' m up and are stepped over. The boots’ centre point is held 0.15 m inside the planking; the shoulders pass over the rail. z is the boards amidships; they rise with her rocker, '+q3(station(0.106).kz)+' m aft and '+q3(station(0.76).kz)+' m forward.' };
    const on=(x,y)=>({ x:q3(x), y:q3(y), z:COCKPIT_Z }), sh=sheer(0.5), seats=[HELM,ROW_SEAT,BOW_SEAT];
    const lock=(side)=>{ const s=station(OARLOCK_U); return xyz([side*(s.ws-TH*0.2),s.y,s.kz+s.dep+0.078]); };
    return { schema:'hidden-harbours/hull-walk@1', rig:'puntIsoRig.js', exportSymbol:'PuntIso', hull:HULL_ID, label:'Punt', kind:'open', units:'metres', frame:FRAME, loa_m:L, beam_m:1.58, draught_m:DWL, DWL, cockpitZ:COCKPIT_Z,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(on(PILOT.x,PILOT.y),{ area:'floor' }), areas:[floor] }, house:null,
      anchors:{ helm:xyz([HELM.x,HELM.y,HELM.z]), pilot:xyz([PILOT.x,PILOT.y,station(uY(PILOT.y)).kz+FT]), rowSeat:xyz([ROW_SEAT.x,ROW_SEAT.y,ROW_SEAT.z]), seats:THWARTS.map((t,i)=>Object.assign({ id:t[0] },xyz([seats[i].x,seats[i].y,seats[i].z]))), oarlocks:[lock(-1),lock(1)], tubs:TUBS.map((t)=>xyz([t.x,t.y,t.z])), painter:xyz([PAINTER.x,PAINTER.y,PAINTER.z]), sternEye:xyz([STERN_EYE.x,STERN_EYE.y,STERN_EYE.z]), driveMounts:[xyz([MOUNT.x,MOUNT.y,MOUNT.z])],
        nav:{ port:xyz(sidelightAt(-1)), star:xyz(sidelightAt(1)), mast:xyz(lanternLens()) }, bailer:xyz([0.30,-0.36,COCKPIT_Z]) },
      interact:[{ id:'helm', action:'enter_helm', label:'Outboard', prompt:'Take the tiller', at:xyz([HELM.x,HELM.y,HELM.z]), reach:on(PILOT.x,PILOT.y), area:'floor', seat:xyz([HELM.x,HELM.y,HELM.z]) },
        { id:'row_seat', action:'row', label:'Oars', prompt:'Take the oars', at:xyz([ROW_SEAT.x,ROW_SEAT.y,ROW_SEAT.z]), reach:on(0,0.32), area:'floor' },
        { id:'seat_forward_thwart', action:'enter_ride', label:'Forward thwart', prompt:'Ride', at:xyz([BOW_SEAT.x,BOW_SEAT.y,BOW_SEAT.z]), reach:on(0,0.90), area:'floor', waitsOn:['sit'] }],
      cleats:[{ id:'bow_1', type:'ring_bolt', pos:v3([PAINTER.x,PAINTER.y,PAINTER.z]), note:'the ring through the breasthook: the painter lives on it' },{ id:'stern_port', type:'ring_bolt', pos:v3([STERN_EYE.x,STERN_EYE.y,STERN_EYE.z]), note:'the ring on the port quarter knee' }], washboards:[],
      _excluded:[{ id:'gunwales', of:'area', z:q3(sh), reason:'the rail, '+q3(sh-FT)+' m over the boards and '+q3(sh-DWL)+' m over the water: stepped over to board, not walked. She has no ladder (ladderOn).', waitsOn:['ladderOn'] },
        { id:'bow', of:'area', z:COCKPIT_Z, reason:'forward of the bow thwart the planking draws in: no centre point fits. The painter is worked from the thwart.' },
        { id:'stern_bench', of:'seat', at:xyz([HELM.x,HELM.y,HELM.z]), reason:'the bench at the tiller; stepped over, not stood on.' },{ id:'rowing_thwart', of:'seat', at:xyz([ROW_SEAT.x,ROW_SEAT.y,ROW_SEAT.z]), reason:'the rowing place.' },{ id:'forward_thwart', of:'seat', at:xyz([BOW_SEAT.x,BOW_SEAT.y,BOW_SEAT.z]), reason:'a passenger’s place.', waitsOn:['sit'] },
        { id:'washboards', of:'washboards', reason:'an open boat: no side deck.' },{ id:'oarlocks', of:'cleat', reason:'they hold the oars, not a mooring line.' }],
      rock:Object.assign({},ROCK), qa:{ fitCheck:fitCheck() } }; }

  // ---- the moving parts, as today: the outboard and the oars, each its own layer ----
  const ID=(p)=>p, painterM=painterOf(212, 168, 106, 94, KEY), P_OF=(G)=>G?painterM:painter2;
  const _paint=(faces,o,edge,G)=>{ const p=palette(o); return P_OF(G).paint(faces,Object.assign({ edge },o),{ MATS:p.mats, RINDEX:p.rindex }); }, _toRGBA=(out,PW)=>(PW===212?painterM:painter2).toRGBA(out), projVert=(x,y,z,B,G)=>P_OF(G).projVert(x,y,z,B);
  const tubMounts=(dir,o)=>TUBS.map((m)=>painter2.at([m.x,m.y,m.z],dir,o)), motorMount=(dir,o)=>painter2.at([MOUNT.x,MOUNT.y-0.03,MOUNT.z],dir,o);
//@@LAYERS@@
  const BOAT={ W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, order:ORDER.slice(), GAIN, BIAS, LN, BAYER, PAINT, TRIM, GOLD, WOOD, IRON, MOTO, RED, KEY,
    id:HULL_ID, label:'Punt', kind:'open', hullIds:[HULL_ID], defaultHull:HULL_ID, LV, RO, GHOST_ROLES, render, renderCut, faceList, partFaces, interiorFaces, doorFaces, geometry, walk, fitCheck, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>TABLES.matsFor({ scheme:id, wear:wear||{} }), LAMPS:lampRows(),
    DWL, cockpitZ:COCKPIT_Z, loa:L, beam:1.58, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV }, ROCK, rock:rockMotion, MOTOR, renderMotor, motorFaces, tillerGrip, motorMount, MOUNT, TUBS, tubMounts, PILOT, pilotStand,
    MOTOR_SCHEMES, motorSchemeIds:Object.keys(MOTOR_SCHEMES), defaultMotorScheme:DEFAULT_MOTOR_SCHEME, OAR, OARLOCK_U, renderOars, oarFaces, oarHandles, oarPose, ROW_SEAT, rowSeat, HELM, helmSeat, PAINTER, painter, STERN_EYE, sternEye, LANTERN, SIDELIGHT, navMounts,
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, palette, rampFrom, chipWall, C_CAP };
  BOAT.byId=(id)=>id===HULL_ID?BOAT:null; root.PuntIso=BOAT;
})(typeof globalThis!=='undefined'?globalThis:window);
