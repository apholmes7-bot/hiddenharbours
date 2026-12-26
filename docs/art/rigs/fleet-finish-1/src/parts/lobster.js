/* Parametric ISO lobster boats, eighteen hulls from one family: three lengths (8.6, 12.0 and 14.6 m), two tops
   (open, hardtop) and three regions, each a hull id through byId, on the hull layout (docs/art/hull-layout-spec.md).
   Every offset, window and point comes from the same axes as docs/art/rigs/lobsterBoatVariantsIsoRig.js, so the
   length, beam, draught, helm, hauler, lamps and mooring points are the ones the game has today. New: long planks on
   a rounded bilge, a washboard way forward with steps to it, a hinged wheelhouse door, a furnished room and a berth
   forward, lamps in real fittings, wear.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 480x420, pivot (240,232), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 480, H = 420, cx = 240, cy = 232;
  const ROCK = { frames: 8, rollA: 2.8, pitchA: 1.6, heaveA: 1.2, period: 3.2 };
//@@CORE@@
  const rockMotion = rockOf(ROCK), KEY_OF = '#0d1418', painter = painterOf(W, H, cx, cy, KEY_OF);
//@@AXES@@
//@@TABLES@@
//@@CABIN@@
//@@TODAY@@
  const DRAUGHT = { inshore: 0.44, standard: 0.50, offshore: 0.55 };      // resting draught, as the game has it
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  const hullMats = (id) => { const p = paintRamps(id); return { hull:flatM(p.top), boot:flatM(p.boot), cream:flatM(p.house), deck:flatM(DECKF), grip:flatM(GRIP), glas:flatM(GLAS),
    blue:flatM(p.stripe), steel:flatM(STEEL), iron:flatM(IRON), rope:flatM(HEMP), safe:flatM(['#4a100e','#7a1c16','#a82c20','#cf4531','#e2573c']), grn:flatM(GRN) }; };
  const roomMats = (id) => { const p = paintRamps(id); return { sole:flatM(['#3d4346','#4d5458','#5f676a','#727a7c','#868e8f']), lining:flatM(['#9a9b92','#b3b4aa','#c9cabf','#dadbd1','#e7e8df','#f1f2ea','#f8f8f2']),
    joinery:flatM(['#4b3423','#67492f','#85623f','#a37d52','#bf9a6c','#d5b88b']), cushion:flatM([p.stripe[0],p.stripe[1],p.stripe[2],p.stripe[3],p.stripe[4]]), console:flatM(['#0b0d10','#14181c','#1f252b','#2d353c','#3e484f']) }; };
  const TABLES = tablesOf({ ids:PAINTS.map((p)=>p.id), def:'gelcoat', hull:hullMats, room:roomMats, own:{ hull:['finish','paint'], blue:['finish','paint'], cream:['finish','paint'], glas:['grime','salt'] },
    over:{ sole:'grip', hull:'hull' }, wood:false, W, H, pivot:{ x:cx, y:cy }, KEY:KEY_OF });

  // the lobster boat's console: one white moulding, its dials sunk in dark squares, a plotter, rockers, the lever
  function whiteConsole(pen, c, hub, zt, DECK){ const w = c.x1-c.x0, y0 = c.y0, ys = lerp(c.y0,c.y1,0.45);
    pen.span(c.x0,c.x1,y0,c.y1,DECK+0.012,zt-0.22,'lining',0.2,0);
    const P=(x,t,p)=>[x,lerp(y0,ys,t)-(p||0)*0.8,lerp(zt-0.22,zt,t)+(p||0)*0.6], q=(xa,xb,ta,tb,mat,b,p)=>pen.face([P(xa,ta,p),P(xb,ta,p),P(xb,tb,p),P(xa,tb,p)],mat,b,0.01+p,[0,-0.8,0.6]);
    q(c.x0,c.x1,0,1,'lining',0.5,0); pen.face([[c.x0,ys,zt],[c.x1,ys,zt],[c.x1,c.y1,zt],[c.x0,c.y1,zt]],'lining',0.9,0,[0,0,1]);
    pen.span(c.x0,c.x1,ys,c.y1,zt-0.22,zt-0.001,'lining',0,0); for(const x of [c.x0,c.x1]) pen.face([[x,y0,zt-0.22],[x,ys,zt-0.22],[x,ys,zt]],'lining',0,0,[x<0?-1:1,0,0]);
    q(c.x0+0.05*w,c.x0+0.30*w,0.22,0.86,'console',0.6,0.004); q(c.x0+0.36*w,c.x0+0.64*w,0.22,0.86,'console',0.2,0.004); q(c.x0+0.70*w,c.x0+0.95*w,0.22,0.86,'console',0.6,0.004);
    q(c.x0+0.40*w,c.x0+0.60*w,0.34,0.76,'glas',1.2,0.008);
    const xl=c.x1-0.10; pen.bar([xl,hub[1]+0.10,zt-0.20],[xl,hub[1]+0.02,zt-0.02],0.02,'steel',0.6,0.01); pen.block([xl,hub[1]+0.02,zt],[0.035,0.035,0.035],'safe',0.8,0.01);
    pen.bar([0,hub[1]+0.02,hub[2]-0.01],[0,y0+0.02,zt-0.14],0.03,'steel',0,0); }

  // what stands on her roof and rails: each region its own signature, each size its own fit-out, as today
  function gearOf(V, P){ return function(pen, K){
    const { dK, gK, lK, bK, HX, HYaft, ROOFZ } = V, Z = V.size, t = V.roof.top, hy = V.hy, cyf = V.cy, tube=(A,B,r,m,b)=>pen.bar(A,B,r,m,b,0);
    pen.at('rigging','rig');
    if (V.region.sig==='roofrail') { const rx=V.roof.hx-0.16, y0=hy(0.06), y1=hy(0.60), rz=ROOFZ+0.30*dK;
      for (const s of [-1,1]) { for (const y of [y0,y1]) tube([s*rx,y,t],[s*rx,y,rz],0.026,'steel',0.6); tube([s*rx,y0,rz],[s*rx,y1,rz],0.026,'steel',1); tube([s*rx,y0,rz],[s*(rx+0.10),y0-0.16*lK,ROOFZ+1.75*dK],0.022,'steel',0.6); }
      tube([-rx,y0,rz],[rx,y0,rz],0.026,'steel',1);
      if (!V.style.arch) tube([0,P.nav.mast[1]+0.02,t],[0,P.nav.mast[1],P.nav.mast[2]-0.085],0.04,'steel',0.4); }
    if (V.region.sig==='mastboom') { const A=[0,HYaft+0.24*lK,t-0.01], M=[0,P.nav.mast[1],P.nav.mast[2]-0.085], zg=ROOFZ+0.52*dK, k=(zg-A[2])/(M[2]-A[2]), G=[0,lerp(A[1],M[1],k),zg], T=[0,cyf(0.34),ROOFZ+1.10*dK];
      pen.block([A[0],A[1],t+0.03],[0.14,0.14,0.03],'iron',0.8,0); tube(A,M,0.065*gK,'steel',0.4); tube(G,T,0.046*gK,'steel',0.7);
      tube(M,T,0.018,'iron',1); tube(M,[0,V.fy(0.90),V.fz(0.90)+0.06],0.018,'iron',1);
      pen.block([T[0],T[1],T[2]-0.08],[0.05,0.06,0.08],'iron',0.8,0); tube([0,T[1],T[2]-0.15],[0,T[1],T[2]-0.42*dK],0.02,'rope',0.6); pen.block([0,T[1],T[2]-0.45*dK],[0.035,0.035,0.05],'iron',1.2,0);
      pen.block([0,V.fy(0.90),V.fz(0.90)+0.04],[0.04,0.06,0.04],'iron',0.8,0.01); }
    if (V.region.sig==='stack') { const x=0.52*HX, y=HYaft+0.30*lK, zs=ROOFZ+(Z.id==='inshore'?0.68:0.95)*dK; pen.at('top','fit');
      pen.block([x,y,t+0.02],[0.15*gK,0.15*gK,0.02],'iron',0.8,0); pen.prism([x,y,t],[x,y,zs],0.10*gK,8,'iron',0.6,0); pen.prism([x,y,zs-0.16],[x,y,zs-0.08],0.112*gK,8,'blue',0.6,0.01); pen.prism([x,y,zs+0.05],[x,y,zs+0.09],0.15*gK,8,'iron',1.2,0); tube([x,y,zs],[x,y,zs+0.05],0.03,'iron',0.4);
      if (!V.style.arch) { pen.at('rigging','rig'); tube([P.nav.mast[0],P.nav.mast[1]+0.03,t],[P.nav.mast[0],P.nav.mast[1],P.nav.mast[2]-0.085],0.04,'steel',0.4); } }
    if (V.style.arch) { const az=ROOFZ+0.96*dK, ay=hy(V.region.sig==='mastboom'?0.58:0.45), xl=HX-0.06, xt=0.68*HX, a2=ay+0.55*lK; pen.at('rigging','rig');
      for (const s of [-1,1]) { tube([s*xl,ay,t-0.01],[s*xt,ay-0.05,az],0.052*gK,'steel',0.5); tube([s*(xl-0.02),a2,t-0.01],[s*(xt-0.04),ay-0.03,az-0.03],0.036,'steel',0.6); pen.block([s*xl,ay,t+0.015],[0.08,0.08,0.015],'iron',1,0); }
      tube([-xt-0.03,ay-0.05,az],[xt+0.03,ay-0.05,az],0.052*gK,'steel',1);
      if (Z.floods) { tube([-0.94*gK,ay-0.13,az-0.02],[0.94*gK,ay-0.13,az-0.02],0.03,'iron',0.6); for (const x of [-0.6,-0.2,0.2,0.6]) { pen.block([x*gK,ay-0.18,az-0.03],[0.08,0.04,0.055],'iron',0.6,0); pen.face([[x*gK-0.06,ay-0.225,az-0.07],[x*gK+0.06,ay-0.225,az-0.07],[x*gK+0.06,ay-0.225,az+0.01],[x*gK-0.06,ay-0.225,az+0.01]],'steel',2.4,0.01,[0,-1,0]); } }
      const my=V.mastOnArch?ay+0.16:ay-0.05;
      if (Z.radar) { const dy=ay+0.20, dz=az+0.04; pen.block([0,dy,dz-0.05],[0.10,0.24,0.02],'steel',0.2,0); pen.prism([0,dy,dz],[0,dy,dz+0.16],0.29*gK,10,'cream',0.2,0); pen.prism([0,dy,dz+0.16],[0,dy,dz+0.22],0.29*gK,10,'cream',0.6,0,0.17*gK); }
      if (Z.pods) for (const x of [-0.66,0.66]) pen.prism([x*gK,ay-0.05,az+0.03],[x*gK,ay-0.05,az+0.20],0.11*gK,8,'cream',0.4,0,0.07*gK);
      for (const s of [-1,1]) tube([s*0.80*gK,ay-0.05,az],[s*1.00*gK,ay-0.34,az+(Z.pods?1.72:2.03)*dK],0.022,'steel',0.6);
      if (Z.pods) for (const s of [-1,1]) tube([s*0.52*gK,ay-0.05,az],[s*0.60*gK,ay-0.50,az+1.55*dK],0.022,'steel',0.6);
      if (Z.raft) { const y=hy(0.24); pen.at('top','fit'); for (const s of [-1,1]) pen.block([s*0.30*gK,y,t+0.03],[0.03,0.17,0.03],'iron',0.6,0); pen.prism([-0.46*gK,y,t+0.21],[0.46*gK,y,t+0.21],0.17*gK,10,'cream',0.3,0); for (const s of [-1,1]) pen.prism([s*0.30*gK-0.03,y,t+0.21],[s*0.30*gK+0.03,y,t+0.21],0.18*gK,10,'iron',0.8,0.01); } }
    pen.at('hull','trim');
    if (Z.rails) for (const s of [-1,1]) { const ya=HYaft-0.95*lK, yb=V.station(0.06).y, n=Math.max(3,Math.round((ya-yb)/1.35)); let p=null;
      for (let i=0;i<=n;i++) { const y=ya+(yb-ya)*i/n, x=s*(K.half(y,K.sheer(y))-0.07), z=K.sheer(y); if (s>0 && Math.abs(y-P.hauler[1]+0.3)<0.9) { p=null; continue; } tube([x,y,z],[x,y,z+0.50*dK],0.024,'steel',0.6); const q=[x,y,z+0.50*dK]; if(p) tube(p,q,0.026,'steel',1); p=q; } }
    if (Z.exhaust && V.region.sig!=='stack') { pen.at('house','fit'); const y=HYaft+0.22*lK, z=Math.max(V.DECK+0.6*dK, K.wbZ(y)+0.12); pen.prism([HX-0.01,y,z],[HX+0.12,y,z],0.075,8,'iron',0.8,0.01); }
  }; }

  function makeV(v){
    const V = resolve(v), id = ['lobster',V.size.id,V.style.id,V.region.id].join('_'), D = TODAY[id.slice(8)], PL = windowPlan(V), { dK, lK, bK, L, DECK, HX, HYaft } = V;
    const st = (y)=>V.station(V.uOf(y)), s0 = V.station(0), yh = V.cy(0.313), sh = st(yh), stack = V.region.sig==='stack';
    V.id = id; V.label = V.size.label[0]+V.size.label.slice(1).toLowerCase()+' lobster boat, '+V.style.label.toLowerCase()+', '+({ northumberland:'the Strait', fundy:'Fundy', newfoundland:'Newfoundland' })[V.region.id]; V.rig = 'lobsterBoatVariantsIsoRig.js'; V.sym = 'LobsterBoatVariantsIso';
    V.TH = TH; V.DWL = DRAUGHT[V.size.id]; V.ROCK = ROCK; V.solePlanks = false; V.seams = V.size.id==='inshore'?1:2; V.lineH = 0.05; V.cove = [0.20,0.13]; V.fdDrop = 0.05*dK; V.yTip = V.fy(0.985); V.noseY = V.noseY;
    V.mat = { cove:'blue', rail:'iron', cap:'deck', wash:'hull', margin:'cream', sole:'grip', hatch:'deck', lid:'deck', fore:'hull', nonskid:'deck', step:'deck', hand:'steel', casing:'cream', leaf:'cream' };
    V.railTone = 0.2; V.capTone = -0.8; V.washTone = -0.5; V.marginTone = -0.9; V.soleTone = -0.2; V.lidTone = -1.5; V.foreTone = 0.2; V.stepTone = 0; V.handTone = 0.6; V.casingTone = -1.0; V.leafTone = -0.4;
    V.wheelMat = 'steel'; V.knob = false; V.pullMat = 'steel'; V.doorDeg = 96; V.davit = true; V.potLen = 0.92*Math.min(1.05,lK+0.10);
    V.washIn = (y)=>{ const s=st(y); return y>HYaft-0.05 ? Math.min(s.ws-TH-0.10, V.HXat(y)) : s.ws-TH-V.WB; };
    const w = Math.max(0.33, 0.247*HX), dc = -0.02*HX; V.door = { x0:dc-w, x1:dc+w, z1:PL.aft.doorTop };
    V.win = { side:PL.side, sill:PL.sill, head:PL.head, front:PL.front, aft:{ x0:Math.max(PL.aft.x[0]*HX, V.door.x1+0.13), x1:PL.aft.x[1]*HX, z0:PL.aft.z0, z1:PL.aft.z1 } };
    V.roof = { hx:V.extAft==null?HX+0.10:HX+0.14*bK, y0:V.extAft==null?HYaft-0.26:V.extAft, y1:V.FYt+V.region.house.visor*lK, bot:stack?V.ROOFZ-0.004:V.ROOFZ-0.005, top:stack?V.ROOFZ+0.113:V.ROOFZ+0.095, cove:stack };
    V.hatches = []; const hf=[0.26,0.47,0.69]; for (let i=0;i<V.size.hatches;i++) V.hatches.push({ x:0, y:V.cy(hf[i]), w:0.50*bK*(i===2?0.89:1), l:0.42*lK*(i===2?0.95:1) });
    if (V.size.hatches>=3) V.hatches.push({ x:-1.02*bK, y:V.cy(0.52), w:0.24*bK, l:0.30*lK });
    // where the skipper stands to take the wheel, given to a boat when she comes into play: just abaft the chair. Halfway to the
    // door, where it was, the wheel was the nearer thing to work from every spot at the shut door and she could not be let out.
    const STEP_OFF={ lobster_inshore_hardtop_northumberland:0.98, lobster_inshore_open_northumberland:0.98 };
    const S=0.79, seatY=(D.helm_seat[2]+D.helm_seat[3])/2; V.seat=[0,seatY,DECK+0.51]; V.hub=[0,seatY+0.42,DECK+S]; V.seatHalf=V.size.id==='inshore'?0.17:0.21;
    V.P = { bow:[0,V.fy(0.93),V.fz(0.93)+0.09], stern:[[-(s0.ws-0.22*bK),s0.y+0.28*lK,s0.kz+s0.dep+0.03],[s0.ws-0.22*bK,s0.y+0.28*lK,s0.kz+s0.dep+0.03]], nav:{ port:D.port, stern:D.stern, mast:D.mast }, search:[0,D.search[1],V.roof.top+0.08],
      hauler:[0.60*sh.ws,yh,sh.kz+sh.dep+0.14], glow:D.glow, cabin:[0,D.glow[1],V.HZ1-0.26], helm:[0,STEP_OFF[id]||V.hy(0.16),DECK], tubs:[[-0.38,0.450],[0.38,0.450],[-0.38,0.649],[0.38,0.649],[0,0.847]].map(([a,b])=>{ const y=V.cy(b); return [a*st(y).ws,y,DECK]; }),
      bait:[0.42*s0.ws,-L/2+0.62*Math.max(1,lK),DECK], pots:[-0.42*st(V.cy(0.60)).ws,V.cy(0.60),DECK] };
    V.mastOnArch = V.style.arch && V.region.sig!=='mastboom';
    V.mastMount = V.style.arch && V.region.sig!=='mastboom' ? 'the crossbar of the arch over the roof' : V.region.sig==='mastboom' ? 'the head of the hauling mast' : 'the head of the light pole on the roof';
    V.jumpSeat = V.seat[1]-V.HYaft < 0.56; V.solids = [];
    // every boat one can sleep on has two berths apart. She has no forward cabin, so the second lies across the house ahead of
    // the console, where nobody walks; none where that space is under half a metre deep (her fit must find another place)
    const berthOf=(y0)=>{ const y1=Math.min(V.yFront(DECK+0.70)-0.06,y0+0.70); return V.size.id==='offshore'||y1-y0<0.5 ? null : { y0, y1, h:0.56 }; };
    const BUNK={ w:0.45, l:1.62 };
    V.fit = (inner)=>{ const wall=(a,b)=>Math.min(inner(a,DECK+0.02),inner(b,DECK+0.02))-0.012, dMax=(a,b)=>wall(a,b)-(V.seatHalf+2*WALK.radius+0.04);
      const s=D.stove_counter, k=D.locker, n=D.bench, c=D.helm_console, ws=wall(s[2],s[3]), sd=Math.min(s[1]-s[0],Math.max(0.24,dMax(s[2],s[3]))), kd=Math.min(0.42,Math.max(0.27,dMax(k[2],k[3]))), wk=wall(k[2],k[3]);
      const ny1=Math.max(n[3], Math.min(n[2]+1.86, V.FYb-0.85)), wn=wall(n[2],ny1), nd=Math.min(n[1]-n[0],Math.max(0.36,dMax(n[2],ny1)));
      const cl=Math.min(k[2]-0.06,HYaft+LIN+0.02+0.36); const cooler = k[2]-HYaft>0.42 ? { x0:wk-Math.min(0.40,kd), x1:wk, y0:HYaft+LIN+0.02, y1:cl } : null;
      const sy1=V.size.id==='offshore'?Math.min(s[3],Math.min(c[2],V.hub[1]+0.12)-2*WALK.radius-0.08):s[3]; const bh=berthOf(Math.max(c[3]+0.04,ny1+0.02));
        // a one-room boat with a berth across her: the other bed is a full length bunk along the starboard side, the locker drawers under it
        const by=HYaft+LIN+0.06, bx=wall(by,by+BUNK.l), bk=bh&&V.size.id==='inshore'?{ x0:bx-BUNK.w, x1:bx, y0:by, y1:by+BUNK.l, drawers:true }:null;
        return { console:{ x0:c[0], x1:c[1], y0:Math.min(c[2],V.hub[1]+0.12), y1:c[3], h:1.06 }, stove:{ x0:-ws, x1:-ws+sd, y0:s[2], y1:sy1 }, locker:bk?{ x0:bk.x0, x1:bk.x1, y0:k[2], y1:k[3], h:0.36, under:true }:{ x0:wk-kd, x1:wk, y0:k[2], y1:k[3], h:Math.min(1.6,PL.sill-DECK-0.10) },
        cooler: bk ? { x0:bk.x0-0.02, x1:bk.x0+0.22, y0:bk.y1-0.42, y1:bk.y1-0.02 } : cooler || { x0:wn-nd-0.02, x1:wn-nd+0.22, y0:n[2]+0.06, y1:n[2]+0.46 }, bunk:bk||{ x0:wn-nd, x1:wn, y0:n[2], y1:ny1 }, berth:bh }; };
    { const small=V.size.id==='inshore', y0=V.FYb, soleZ=DECK-0.30*dK; if(V.size.id==='offshore') V.cuddy = { x0:-0.36, x1:0.36, z1:DECK+1.42*dK, y0, soleZ, single:true, h:0.98, b0:y0+0.64, b1:L/2-0.42*lK-0.05, y1:L/2-0.42*lK }; }
    V.drawConsole = whiteConsole; V.gear = gearOf(V, V.P);
    return V;
  }

  const BOATS = {}, HULL_IDS = [];
  for (const s of SIZES) for (const y of STYLES) for (const r of REGIONS) HULL_IDS.push(['lobster',s.id,y.id,r.id].join('_'));
  function byIdHull(id){ if (HULL_IDS.indexOf(id)<0) return null; if (!BOATS[id]) { const p=id.split('_'); BOATS[id]=cabinBoat(makeV({ size:p[1], style:p[2], region:p[3] }), painter, TABLES); } return BOATS[id]; }
  // the family's own calls, as today: a boat picked by { size, style, region, paint }
  const _opt=(o)=>(typeof o==='number'?{elev:o}:(o||{})), boatOf=(o)=>{ const V=resolve(_opt(o)); return byIdHull(['lobster',V.size.id,V.style.id,V.region.id].join('_')); };
  const paintOpt=(o)=>{ o=Object.assign({},_opt(o)); if(o.scheme==null && typeof o.paint==='string') o.scheme=o.paint; return o; };
  const at=(P,dir,o)=>painter.at(P,dir,o);
  const xy=(P)=>({ x:+P[0].toFixed(3), y:+P[1].toFixed(3), z:+P[2].toFixed(3) });
  const DEF = 'lobster_inshore_hardtop_northumberland';
  root.LobsterBoatVariantsIso = { W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, order:ORDER.slice(), GAIN, BIAS, LN, BAYER, KEY:KEY_OF, LV, RO, GHOST_ROLES, WHEEL_GEO,
    SIZES, STYLES, REGIONS, PAINTS, resolve, hullMeta, paintRamps, windowPlan, glazingCheck, glazingReport, DECKF, GRIP, GLAS, STEEL, IRON,
    byId:byIdHull, hullIds:HULL_IDS.slice(), defaultHull:DEF, ROCK, rock:rockMotion, schemeIds:TABLES.schemeIds.slice(), defaultScheme:TABLES.defaultScheme, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR,
    render:(dir,o)=>boatOf(o).render(dir,paintOpt(o)), renderCut:(dir,key,o)=>boatOf(o).renderCut(dir,key,paintOpt(o)), geometry:(o)=>boatOf(o).geometry(), faces:(o)=>boatOf(o).faceList(o), doorFaces:(o)=>boatOf(o).doorFaces(_opt(o)),
    anchors:(o)=>{ const P=boatOf(o).V.P; return { helm:xy([P.helm[0],P.helm[1],P.helm[2]+0.02]), hauler:xy(P.hauler), tubs:P.tubs.map(xy), mast:xy(P.nav.mast) }; },
    helmSeat:(dir,o)=>{ const p=boatOf(o).V.P.helm; return at([p[0],p[1],p[2]+0.02],dir,o); }, haulerMount:(dir,o)=>at(boatOf(o).V.P.hauler,dir,o), tubMounts:(dir,o)=>boatOf(o).V.P.tubs.map((p)=>at(p,dir,o)),
    navMounts:(dir,o)=>{ const N=boatOf(o).V.P.nav; return { port:at(N.port,dir,o), star:at([-N.port[0],N.port[1],N.port[2]],dir,o), stern:at(N.stern,dir,o), mast:at(N.mast,dir,o) }; },
    doorMount:(dir,o)=>{ const b=boatOf(o), d=b.geometry().door, op=_opt(o), t=clamp01(+(op.doorOpen!=null?op.doorOpen:0)), a=t*d.maxDeg*DEG, w=d.x1-d.x0; return Object.assign(at([(d.x0+d.x1)/2,d.y,d.z0],dir,o),{ lead:at([d.x0+w*Math.cos(a),d.y-w*Math.sin(a),d.z0],dir,o), open:t, clear:t>=d.clearAt }); } };
})(typeof globalThis!=='undefined'?globalThis:window);
