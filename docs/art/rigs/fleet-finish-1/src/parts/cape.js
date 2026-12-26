/* Parametric ISO Cape boat, 12.8 m, on the hull layout (docs/art/hull-layout-spec.md): hull id 'cape_islander'.
   The boat a player saves for: a wooden inshore boat, low aft and high at the bow, a tall house set forward with its
   old brow leaning out over the foredeck, a mast and boom over the working deck. Her offsets, house, windows, helm,
   hauler, lamps and mooring points are those of docs/art/rigs/capeIslanderIsoRig.js. New: long planks on a rounded
   bilge, brown washboards you can walk with steps up to them, a hinged wheelhouse door, a furnished room, two berths
   in the cuddy, lamps in real fittings, wear.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 456x420, pivot (228,258), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 456, H = 420, cx = 228, cy = 258;
  const ROCK = { frames: 8, rollA: 2.6, pitchA: 1.5, heaveA: 1.1, period: 3.4 };
//@@CORE@@
//@@PAINT@@
  const rockMotion = rockOf(ROCK), painter = painterOf(W, H, cx, cy, KEY);
//@@TABLES@@
//@@CABIN@@
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  const hullOf = (o) => { const M = palette(o).mats; return { hull:M.hull, boot:M.boot, cream:M.cream, wood:M.wood, glas:M.glas, gold:M.gold, iron:M.iron, steel:flatM(STEEL), rope:flatM(HEMP), safe:flatM(['#4a100e','#7a1c16','#a82c20','#cf4531','#e2573c']), grn:flatM(GRN) }; };
  const roomMats = (id) => { const h = palette({ scheme:id }).ramps.hull; return { sole:flatM(['#4a3a2b','#5f4b37','#786247','#917a5a','#a9926f','#c0aa86']), lining:flatM(['#8f8974','#a9a28a','#c2bca1','#d5cfb7','#e3ddcb','#efe9d7','#f6f1e3']),
    joinery:flatM(['#3f2a1b','#583c26','#735032','#906a45','#ad865c','#c6a27a']), cushion:flatM([h[0],h[1],h[2],h[3],h[4]]), console:flatM(['#0f1317','#1a2026','#272f36','#38424a','#4b565e']) }; };
  const TABLES = tablesOf({ ids:Object.keys(SCHEMES), def:DEFAULT_SCHEME, hull:(id)=>hullOf({ scheme:id }), custom:(p)=>hullOf({ paint:p }), room:roomMats, own:{ hull:['finish','paint'], gold:['finish','metal'], cream:['finish','paint'], wood:['finish','wood'], glas:['grime','salt'] },
    over:{ sole:'wood', hull:'hull' }, wood:true, W, H, pivot:{ x:cx, y:cy }, KEY });

  // ---- today's numbers ----
  const L = 12.8, TH = 0.05, DECK = 0.72, NSEG = 24, HX = 1.32, HY0 = 0.5, HZ1 = 2.98, ROOFZ = 3.02, ROOF_AFT = 0.26, FYb = 2.54, FYt = 3.10, WB = 0.42;
  const T = [[1.55,1.02,1.34,0.05],[1.86,1.30,1.36,0.01],[2.02,1.44,1.42,0.00],[2.10,1.48,1.50,0.00],[2.10,1.44,1.62,0.00],[2.00,1.28,1.80,0.02],[1.74,0.96,2.06,0.09],[1.18,0.52,2.42,0.24],[0.10,0.05,2.86,0.50]];
  function station(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, A=T[i], B=T[i+1]; return { ws:lerp(A[0],B[0],t), wb:lerp(A[1],B[1],t), dep:lerp(A[2],B[2],t), kz:lerp(A[3],B[3],t), y:-L/2+u*L }; }
  const HELM = { x:0, y:1.35, z:DECK+0.02 }, HAULER = (()=>{ const st=station(0.30); return { x:1.30, y:st.y, z:st.kz+st.dep+0.14 }; })();
  const TUBS = [{x:-0.78,y:-1.9,z:DECK},{x:0.78,y:-1.9,z:DECK},{x:-0.78,y:-3.4,z:DECK},{x:0.78,y:-3.4,z:DECK},{x:0,y:-4.8,z:DECK}];
  const LIFERING = { x:-0.83, z:1.72, r0:0.17, r1:0.30, n:16 };

  // her dash: a cork board in a dark wood frame, red breakers, brass dials, the lever beside the wheel
  function corkConsole(pen, c, hub, zt, DECK){ const w=c.x1-c.x0, y0=c.y0;
    pen.span(c.x0,c.x1,y0,c.y1,DECK+0.012,zt-0.03,'joinery',0.2,0); pen.span(c.x0-0.02,c.x1+0.02,y0-0.02,c.y1+0.01,zt-0.03,zt,'joinery',1.4,0);
    const za=DECK+0.52, zb=zt-0.07, q=(xa,xb,z0,z1,mat,b,p)=>pen.face([[xa,y0-p,z0],[xb,y0-p,z0],[xb,y0-p,z1],[xa,y0-p,z1]],mat,b,0.01+p,[0,-1,0]);
    q(c.x0+0.04,c.x1-0.04,za,zb,'joinery',-1.2,0.003); q(c.x0+0.08,c.x1-0.08,za+0.04,zb-0.04,'sole',1.2,0.006);                // the frame, the cork in it
    q(c.x0+0.13,c.x0+0.29,zb-0.26,zb-0.10,'console',0,0.010); q(c.x1-0.29,c.x1-0.13,zb-0.26,zb-0.10,'console',0,0.010); q(c.x0+0.12,c.x0+0.30,za+0.08,za+0.16,'safe',0.6,0.010);
    pen.block([c.x1-0.22,lerp(y0,c.y1,0.55),zt+0.06],[0.13,0.09,0.06],'console',0.6,0); pen.face([[c.x1-0.31,lerp(y0,c.y1,0.55)-0.092,zt+0.02],[c.x1-0.13,lerp(y0,c.y1,0.55)-0.092,zt+0.02],[c.x1-0.13,lerp(y0,c.y1,0.55)-0.092,zt+0.10],[c.x1-0.31,lerp(y0,c.y1,0.55)-0.092,zt+0.10]],'glas',1.6,0.01,[0,-1,0]);
    const xl=c.x1-0.14; pen.bar([xl,y0-0.02,zt-0.24],[xl,y0-0.10,zt-0.02],0.02,'steel',0.6,0.01); pen.block([xl,y0-0.10,zt],[0.035,0.035,0.035],'joinery',1.4,0.01);
    pen.bar([0,hub[1]+0.02,hub[2]-0.01],[0,y0+0.02,hub[2]+0.03],0.03,'steel',0,0); }

  // the engine casing on the working deck: its lid (what a thing stands on) and how far the lid hangs over the sides
  const ENGINE_CASING={ x0:-0.66, x1:0.66, y0:-2.01, y1:-0.49, h:0.45, lid:0.05, over:0.04 };
  function gear(pen, K){ const t=ROOFZ+0.105, tube=(A,B,r,m,b,db)=>pen.bar(A,B,r,m,b,db||0);
    pen.at('main_deck','fit');                                                             // the engine casing, its lid, two hinges
    const E=ENGINE_CASING; pen.span(E.x0+E.over,E.x1-E.over,E.y0+E.over,E.y1-E.over,DECK,DECK+E.h-E.lid,'cream',-0.2,0); pen.span(E.x0,E.x1,E.y0,E.y1,DECK+E.h-E.lid,DECK+E.h,'wood',0.6,0);
    pen.face([[-0.016,-2.01,DECK+0.453],[0.016,-2.01,DECK+0.453],[0.016,-0.49,DECK+0.453],[-0.016,-0.49,DECK+0.453]],'wood',-1,0.01,[0,0,1]);
    for(const y of [-1.65,-0.85]) pen.block([-0.67,y,DECK+0.41],[0.02,0.06,0.03],'iron',1.2,0.01);
    pen.face([[-0.40,-1.975,DECK+0.12],[0.40,-1.975,DECK+0.12],[0.40,-1.975,DECK+0.28],[-0.40,-1.975,DECK+0.28]],'iron',0.2,0.01,[0,-1,0]);    // its louvre
    pen.at('rigging','rig');                                                               // the exhaust: it stands before the open house, so it lifts with the mast
    pen.prism([0.86,0.32,DECK],[0.86,0.32,2.40],0.085,8,'steel',-1.0,0); pen.prism([0.86,0.32,1.0],[0.86,0.32,1.9],0.115,8,'iron',0.8,0); pen.block([0.86,0.32,2.44],[0.11,0.11,0.03],'iron',1.0,0); tube([0.86,0.32,1.6],[0.86,0.50,1.6],0.02,'iron',0);
    pen.at('house','fit');                                                                 // the life ring on its bracket
    for(let i=0;i<LIFERING.n;i++){ const a0=2*Math.PI*i/16, a1=2*Math.PI*(i+1)/16, R=LIFERING, y=HY0-0.075, P=(r,a,yy)=>[R.x+r*Math.cos(a),yy,R.z+r*Math.sin(a)], m=(i%4===1)?'cream':'safe', am=(a0+a1)/2;
      pen.face([P(R.r0,a0,y),P(R.r1,a0,y),P(R.r1,a1,y),P(R.r0,a1,y)],m,1.2,0.02,[0,-1,0]); pen.face([P(R.r1,a0,y),P(R.r1,a1,y),P(R.r1,a1,HY0),P(R.r1,a0,HY0)],m,0,0.02,[Math.cos(am),0,Math.sin(am)]); }
    pen.block([LIFERING.x,HY0-0.05,LIFERING.z+LIFERING.r1+0.03],[0.05,0.05,0.025],'iron',1.0,0.02);
    pen.at('rigging','rig');                                                               // a two-legged mast, the searchlight standing between its legs
    for(const s of [-1,1]){ pen.block([s*0.40,2.46,t+0.015],[0.08,0.08,0.015],'iron',1,0); tube([s*0.40,2.46,t],[0,2.39,3.86],0.045,'wood',0.6); }
    tube([0,2.40,3.74],[0,2.36,4.375],0.05,'wood',0.6); tube([-0.42,2.42,3.94],[0.42,2.42,3.94],0.035,'wood',0.2); for(const s of [-1,1]) tube([s*0.40,2.42,3.94],[0,2.37,4.30],0.016,'iron',1);
    tube([0,2.40,3.86],[0,0.10,3.08+0.30],0.045,'wood',0.8); tube([0,2.37,4.32],[0,0.14,3.42],0.016,'iron',1);
    pen.block([0,0.14,3.27],[0.05,0.06,0.075],'iron',0.8,0); tube([0,0.14,3.20],[0,0.14,2.96],0.018,'rope',0.6); pen.block([0,0.14,2.93],[0.035,0.035,0.05],'iron',1.2,0);
    tube([0,2.36,4.34],[0,5.42,K.fdZ(5.42)+0.06],0.016,'iron',1); }

  const V = { id:'cape_islander', label:'Cape boat', rig:'capeIslanderIsoRig.js', sym:'CapeIslanderIso', L, TH, DECK, DWL:0.53, T, ROCK, WB, station, bK:1.12, lK:1.05, dK:1,
    mat:{ cove:'gold', rail:'wood', cap:'wood', wash:'wood', margin:'wood', sole:'wood', hatch:'wood', lid:'wood', fore:'wood', nonskid:null, step:'wood', hand:'wood', casing:'wood', leaf:'cream' },
    // the stem keeps its height and reach; only the forefoot is cut back under the water
    hullTone:0.9, bowRake:(u,f)=>{ const t=clamp01((u-0.66)/0.34), s=t*t*(3-2*t); return -0.24*s*Math.pow(1-clamp01(f),1.8); },
    fdDrop:0.05, HYaft:HY0, yFront:(z)=>FYb+(FYt-FYb)*(z-DECK)/(HZ1-DECK), HX, HXf:HX, HXat:()=>HX, noseY:null, HZ1, ROOFZ, FYb, FYt, extAft:null,
    washIn:(y)=>{ const s=station(clamp01((y+L/2)/L)); return y>HY0-0.05 ? Math.max(s.ws-TH-WB,HX+0.02) : s.ws-TH-WB; }, yTip:station(0.985).y,
    solePlanks:true, seams:2, lineH:0, cove:[0.215,0.145], railTone:-2.6, capTone:-3.2, washTone:-3.0, marginTone:-0.4, soleTone:-0.4, lidTone:0.2, foreTone:0.3, stepTone:-1.2, handTone:-1.5, casingTone:-1.4, leafTone:0,
    wheelMat:'steel', knob:true, pullMat:'gold', doorDeg:96, davit:false, potLen:0.95,
    win:{ side:[{ y0:0.76, y1:1.42 },{ y0:1.62, y1:2.36 }], sill:1.98, head:2.44, front:{ panes:[[-1.04,-0.50],[-0.34,0.34],[0.50,1.04]], z0:1.98, z1:2.58 }, aft:{ x0:0.62, x1:1.18, z0:2.36, z1:2.68 } }, door:{ x0:-0.34, x1:0.40, z1:2.34 },
    roof:{ hx:HX+0.11, y0:HY0-ROOF_AFT, y1:FYt+0.11, bot:ROOFZ-0.005, top:ROOFZ+0.105, cove:false },
    hatches:[{ x:0, y:-3.35, w:0.55, l:0.45 },{ x:0, y:-5.35, w:0.42, l:0.36 }],
    P:{ bow:[0,5.55,station(0.965).kz+station(0.965).dep-0.05+0.05], stern:[[-(1.55-0.22),-6.05,1.42],[1.55-0.22,-6.05,1.42]], nav:{ port:[-0.3024,5.752,3.224], stern:[0,-6.35,1.49], mast:[0,2.36,4.46] }, search:[0,2.4,3.206],
      hauler:[HAULER.x,HAULER.y,HAULER.z], glow:[0,1.52,2.21], cabin:[0,1.52,2.72], helm:[0,1.35,DECK], tubs:TUBS.map((p)=>[p.x,p.y,p.z]), bait:[-1.05,-5.0,DECK], pots:[-0.25,-5.9,DECK] },
    seat:[0,1.18,DECK+0.51], hub:[0,1.60,DECK+0.79], seatHalf:0.21, mastMount:'the head of the mast on the wheelhouse roof',
    solids:[[ENGINE_CASING.x0,ENGINE_CASING.y0,ENGINE_CASING.x1,ENGINE_CASING.y1],[0.74,0.20,0.98,0.44]],
    fit:(inner)=>{ const w=(a,b)=>Math.min(inner(a,DECK+0.02),inner(b,DECK+0.02))-0.012, wn=w(1.58,2.40);
      return { console:{ x0:-0.50, x1:0.50, y0:1.70, y1:2.06, h:1.10 }, stove:{ x0:-w(0.60,1.18), x1:-w(0.60,1.18)+0.40, y0:0.60, y1:1.18 }, locker:{ x0:w(0.7,1.48)-0.40, x1:w(0.7,1.48), y0:0.70, y1:1.48, h:1.14 }, cooler:{ x0:wn-0.32, x1:wn, y0:1.56, y1:2.02 }, bunk:null }; },
    /* the way below is clear of the console, ahead of the port aisle: a man coming up meets the stove if he walks straight aft, and passes it walking aft and to starboard */ cuddy:{ x0:-1.20, x1:-0.60, z1:1.80, y0:FYb, y1:5.55, soleZ:0.30, single:false, b0:3.40, b1:5.30 },
    drawConsole:corkConsole, gear };

  const BOAT = cabinBoat(V, painter, TABLES), walkOf=BOAT.walk, mm=(v)=>Math.round(v*1000)/1000;
  // what stands on the working deck and nothing may be stowed through; the lid must be free wherever the engine is ever opened
  BOAT.walk=()=>Object.assign(walkOf(),{ casings:[{ id:'engine_casing', kind:'engine', min:[ENGINE_CASING.x0,ENGINE_CASING.y0,DECK], max:[ENGINE_CASING.x1,ENGINE_CASING.y1,mm(DECK+ENGINE_CASING.h)], note:'the engine under its lid: pots may stand on it, and it must be free if the engine is ever opened there' }] });
  const byId = (id)=>id===V.id?BOAT:null, _o=(o)=>(typeof o==='number'?{elev:o}:(o||{})), at=(P,dir,o)=>painter.at(P,dir,o), DOOR=BOAT.geometry().door;
  root.CapeIslanderIso = Object.assign({}, BOAT, { DIRS:8, order:ORDER.slice(), HULL, BOOT, CREAM, WOOD, GLAS, GOLD, IRON, MOTO, KEY, SCHEMES, palette, rampFrom, chipWall, C_CAP,
    byId, hullIds:[V.id], defaultHull:V.id, rock:rockMotion, HELM, HAULER, TUBS, DOOR,
    helmSeat:(dir,o)=>at([HELM.x,HELM.y,HELM.z],dir,o), haulerMount:(dir,o)=>at([HAULER.x,HAULER.y,HAULER.z],dir,o), tubMounts:(dir,o)=>TUBS.map((p)=>at([p.x,p.y,p.z],dir,o)),
    navMounts:(dir,o)=>{ const N=V.P.nav; return { port:at(N.port,dir,o), star:at([-N.port[0],N.port[1],N.port[2]],dir,o), stern:at(N.stern,dir,o), mast:at(N.mast,dir,o) }; },
    doorMount:(dir,o)=>{ const op=_o(o), t=clamp01(+(op.doorOpen!=null?op.doorOpen:0)), a=t*DOOR.maxDeg*DEG, w=DOOR.x1-DOOR.x0; return Object.assign(at([(DOOR.x0+DOOR.x1)/2,DOOR.y-0.03,DECK],dir,o),{ lead:at([DOOR.x0+w*Math.cos(a),DOOR.y-w*Math.sin(a),DOOR.z0],dir,o), open:t, clear:t>=DOOR.clearAt }); },
    faces:(o)=>BOAT.faceList(o) });
})(typeof globalThis!=='undefined'?globalThis:window);
