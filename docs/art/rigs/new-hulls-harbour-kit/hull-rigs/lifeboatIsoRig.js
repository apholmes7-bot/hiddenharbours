/* lifeboatIsoRig.js — RESCUE LIFEBOAT, 14.6 m, in the hull layout (ADR 0048 §8 A)
   (procedural, zero dependencies, ¾ top-down, 8 directions). Spec: docs/art/hull-layout-spec.md.

   A 47-foot self-righting motor lifeboat of the kind North Atlantic coast guards run from small harbours:
   aluminium, compact and tall for her length. A short raised foredeck with a towing bitt and a stem fairlead;
   the ENCLOSED BRIDGE amidships, glazed on three sides, and the SURVIVORS' CABIN behind it under a lower roof;
   an OPEN UPPER STEERING STATION on the bridge roof behind a dodger and a windscreen, a grab rail round it;
   the mast on the cabin roof with the radar, the lights and the aerials; a low RECOVERY WELL let into the
   starboard side of the after deck, open to the sea, so a person can be pulled from the water; the TOWING POST
   aft with the tow line on its reel; rails and grab handles everywhere; a liferaft canister on the cabin roof.

   She carries no name, crest, lettering or number: one white band raked across each bow and a narrow signal
   stripe behind it, nothing else.

   Built from sideDraggerIsoRig.js (the hull layout's working-ship template): its paint mixer, hull loft,
   solids, tags, leaves, rasterizer, cut renderer and walk helpers are copied value for value; the lines, the
   arrangement, the gear, the rooms and the walk are hers. Two things differ from the template on purpose:
   every paint's dith is 0 (flat stepped tones, no dither), and the painter ends with tidy(): no single
   isolated pixel is left in a picture (see tidy).

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.

   API (global LifeboatIso; the hull is byId('coast_guard_lifeboat') and the same names stand on the global):
     faceList(state), partFaces(id, state), interiorFaces(), doorFaces(t), geometry(), matsFor(scheme),
     walk(), fitCheck(tol), render(dir, opts), renderCut(dir, key, opts), schemeIds, defaultScheme,
     GAIN, BIAS, LN, BAYER, PX, W, H, pivot, defaultElev, DWL, cockpitZ, loa.
   State keys (geometry().states): tow 0..1 (the tow line: on its reel -> streamed astern over the stern lead),
     searchlight (deg: the searchlight's aim, 0 dead ahead, positive to starboard),
     doorOpen 0..1 (render option; the leaf is doorFaces(t)). */
(function (root) {
  const PX = 32, S = 32;
  const W = 592, H = 496, cx = 296, cy = 290;   // cell + pivot (projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                          // ADR 0031: the fleet draws no keyline
  const ID=(p)=>p;
  const ROCK = { frames: 8, rollA: 3.0, pitchA: 1.6, heaveA: 1.0, period: 3.0 };  // 14.6 m of aluminium: a quick, stiff roll
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }

  // ---- fixed ramps: the fleet's (sideDraggerIsoRig.js, value for value) and the master palette's ----
  const BOOT  = ['#0e1114','#16191e','#20242a','#2b3338','#3a4450'];                       // near-black boot / bottom, rubber fenders
  const DECKF = ['#3a3630','#46443a','#5a5248','#645c52','#7e756a','#8a8175','#9c937f'];  // taupe non-skid deck
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];                       // window glass (sea-grey)
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'];                       // bare aluminium: rails, mast, posts
  const IRON  = ['#0e1114','#171b21','#232a32','#333c46'];                                 // dark fittings
  const SAFE  = ['#7a2a14','#a63a18','#cf5320','#e8722e','#f39a52'];                       // signal orange: lifering, liferaft, the stripe
  const ROPE  = ['#241a14','#5a4632','#8a6f4e','#b49a74','#d8c39a'];                       // the tow line: the master palette's wood / rope ramp
  const KEY   = '#140f0c';
  // ---- the fleet's OKLCH ramp mixer (cruiserIsoRig.js, verbatim) -------------------------------------
  // ---- paint mixer (OKLCH) — the fleet's shared envelope, value for value -------------------------
  const clamp01=(v)=>v<0?0:v>1?1:v;
  const s2l=(c)=>c<=0.04045?c/12.92:Math.pow((c+0.055)/1.055,2.4);
  const l2s=(c)=>c<=0.0031308?c*12.92:1.055*Math.pow(c,1/2.4)-0.055;
  function hex2oklch(hex){
    const R=s2l(parseInt(hex.slice(1,3),16)/255), G=s2l(parseInt(hex.slice(3,5),16)/255), B=s2l(parseInt(hex.slice(5,7),16)/255);
    const l=Math.cbrt(0.4122214708*R+0.5363325363*G+0.0514459929*B);
    const m=Math.cbrt(0.2119034982*R+0.6806995451*G+0.1073969566*B);
    const s=Math.cbrt(0.0883024619*R+0.2817188376*G+0.6299787005*B);
    const Lo=0.2104542553*l+0.7936177850*m-0.0040720468*s;
    const A=1.9779984951*l-2.4285922050*m+0.4505937099*s;
    const Bb=0.0259040371*l+0.7827717662*m-0.8086757660*s;
    return { L:Lo, C:Math.hypot(A,Bb), h:(Math.atan2(Bb,A)*180/Math.PI+360)%360 };
  }
  function _lin(L2,C,h){
    const a=C*Math.cos(h*DEG), b=C*Math.sin(h*DEG);
    const l_=L2+0.3963377774*a+0.2158037573*b, m_=L2-0.1055613458*a-0.0638541728*b, s_=L2-0.0894841775*a-1.2914855480*b;
    const l=l_*l_*l_, m=m_*m_*m_, s=s_*s_*s_;
    return [ 4.0767416621*l-3.3077115913*m+0.2309699292*s,
            -1.2684380046*l+2.6097574011*m-0.3413193965*s,
            -0.0041960863*l-0.7034186147*m+1.7076147010*s ];
  }
  function oklch2hex(L2,C,h){
    let c=C;
    for(let i=0;i<14;i++){ const v=_lin(L2,c,h); if(v.every(x=>x>=-0.002&&x<=1.002)) break; c*=0.9; }
    const v=_lin(L2,c,h).map(x=>('0'+Math.round(clamp01(l2s(x))*255).toString(16)).slice(-2));
    return '#'+v.join('');
  }
  const HUE_WARM=92, HUE_COOL=258;
  const C_CAP=0.115;
  function rotToward(h,t,amt){ const d=((t-h+540)%360)-180; return (h+d*amt+360)%360; }
  function rampFrom(hex, n, o){
    o=o||{};
    const anchor=o.anchor!=null?o.anchor:0.78, g=o.gamma||0.88, b=hex2oklch(hex);
    const C0=Math.min(b.C, o.cap!=null?o.cap:C_CAP);
    const Ldk=Math.max(0.24, b.L*(o.floor!=null?o.floor:0.60));
    const Lhi=Math.min(0.985, b.L+(1-b.L)*(o.ceil!=null?o.ceil:0.38));
    const out=[];
    for(let i=0;i<n;i++){
      const t=i/(n-1), k=t-anchor;
      let Lv = t<anchor ? Ldk+(b.L-Ldk)*Math.pow(t/anchor,g) : b.L+(Lhi-b.L)*((t-anchor)/(1-anchor));
      const C = Math.max(0.003, C0*(k<0 ? 1+0.10*(-k) : 1-0.55*k));
      const h = rotToward(b.h, k<0?HUE_COOL:HUE_WARM, Math.min(0.14, Math.abs(k)*0.20));
      let hx = oklch2hex(Lv,C,h);
      for(let s=0; s<6 && out.length && hx===out[out.length-1]; s++){ Lv=Math.min(0.99,Lv+0.022); hx=oklch2hex(Lv,C,h); }
      out.push(hx);
    }
    return out;
  }

  // ---- colourways. Slots: hull (topsides), house (the cabin, the bridge and the dodger), band (the raked bow
  //      band and the rail cap), gear (the mast, the towing post and bitt), bottom ----
  const SCHEMES = {
    'rescue-red':    { name:'Rescue Red',    hull:'#c0392b', house:'#e4e4dc', band:'#e4e4dc', gear:'#9fabb1', bottom:'#2b3338',
                       ramps:{ gear:STEEL, bottom:BOOT },
                       note:'red topsides (the master palette’s buoy red through the fleet’s mixer, its chroma capped), a white raked band, a white house, bare aluminium gear, a black boot' },
    'harbour-white': { name:'Harbour White', hull:'#e4e4dc', house:'#e4e4dc', band:'#c0392b', gear:'#9fabb1', bottom:'#6e2f25',
                       ramps:{ gear:STEEL },
                       note:'white topsides and house, a red raked band and rail cap, bare aluminium gear, red oxide below' },
    'pilot-black':   { name:'Pilot Black',   hull:'#2a2e31', house:'#d6cfba', band:'#e8b23a', gear:'#e8b23a', bottom:'#6e2f25',
                       note:'black topsides, a yellow raked band, mast and posts, a cream house, red oxide below' },
    'gulf-blue':     { name:'Gulf Blue',     hull:'#23486b', house:'#e4e4dc', band:'#e4e4dc', gear:'#d8b548', bottom:'#2b3338',
                       ramps:{ bottom:BOOT },
                       note:'deep blue topsides, a white raked band and house, yellow mast and posts, a black boot' },
    'fog-grey':      { name:'Fog Grey',      hull:'#6e7a80', house:'#e4e4dc', band:'#e07b27', gear:'#9fabb1', bottom:'#2b3338',
                       ramps:{ gear:STEEL, bottom:BOOT },
                       note:'fog-grey topsides, an orange raked band, a white house, bare aluminium gear, a black boot' },
  };
  const DEFAULT_SCHEME = 'rescue-red';
  const SLOTS = ['hull','house','band','gear','bottom'];
  const _pal={};
  function palette(o){
    o=o||{};
    const id=o.paint ? 'custom' : (SCHEMES[o.scheme] ? o.scheme : DEFAULT_SCHEME), DF=SCHEMES[DEFAULT_SCHEME];
    const base=o.paint || SCHEMES[id], fixed=base.ramps || {};
    const hex=(k)=>base[k] || DF[k];
    const key=SLOTS.map(hex).join('|')+(base.ramps?'|'+Object.keys(base.ramps).join(','):'');
    if(_pal[key]) return _pal[key];
    const houseR=fixed.house || rampFrom(hex('house'),6,{anchor:0.70});
    const hullR=fixed.hull || (hex('hull')===hex('house') ? houseR : rampFrom(hex('hull'),7));
    const bandR=fixed.band || (hex('band')===hex('house') ? houseR : rampFrom(hex('band'),6,{anchor:0.70}));
    const gearR=fixed.gear || (hex('gear')===hex('band') ? bandR : rampFrom(hex('gear'),6,{anchor:0.62}));
    const botR=fixed.bottom || rampFrom(hex('bottom'),7,{anchor:0.86, floor:0.50});
    // every paint is flat: dith 0 (no dither, no speckle); BAYER is still exported, as the contract asks
    const mats = { hull:{ramp:hullR,off:0,dith:0},     boot:{ramp:botR,off:0,dith:0},
                   cream:{ramp:houseR,off:0,dith:0},   cove:{ramp:bandR,off:0,dith:0},
                   deck:{ramp:DECKF,off:0,dith:0},     rope:{ramp:ROPE,off:0,dith:0},
                   glas:{ramp:GLAS,off:0,dith:0},      buff:{ramp:gearR,off:0,dith:0},
                   steel:{ramp:STEEL,off:0,dith:0},    iron:{ramp:IRON,off:0,dith:0},
                   blk:{ramp:BOOT,off:-1,dith:0},      dark:{ramp:BOOT,off:-2,dith:0},
                   safe:{ramp:SAFE,off:0,dith:0} };
    const rindex={};
    [hullR,botR,houseR,bandR,DECKF,ROPE,GLAS,gearR,STEEL,IRON,BOOT,SAFE].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id, name:base.name||'Custom', base:{ hull:hex('hull'), house:hex('house'), band:hex('band'), gear:hex('gear'), bottom:hex('bottom') },
                note:base.note||'', ramps:{ hull:hullR, house:houseR, band:bandR, gear:gearR, bottom:botR }, mats, rindex };
    _pal[key]=out;
    return out;
  }

  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));

  // ---- the hull: her own lines ---------------------------------------------------------------------------
  const L = 14.0, TH = 0.06, DECK = 2.35;
  const NSEG = 24;
  const RAKE = 0.60;   // a raked stem: the stem head stands 0.60 m forward of the forefoot's station
  const LOA = L + RAKE;                                   // 14.6 m, transom to stem head
  const DWL = 1.40;                                       // the waterline she floats at: her draught (the brief's 1.4 m)
  // ---- offsets table: stern(0) -> bow(8). [sheerHalf, bottomHalf, depth, keelZ] (m) ----
  // a full, wall-sided midbody (beam 4.3 m), a transom stern, a sheer rising to a high full bow.
  // sheerZ = kz+depth: 2.60, 2.60, 2.61, 2.63, 2.70, 2.84, 3.02, 3.22, 3.42
  const T = [
    [1.95,1.55,1.80,0.80],   // 0 transom
    [2.10,1.62,2.10,0.50],   // 1
    [2.15,1.60,2.35,0.26],   // 2
    [2.15,1.52,2.53,0.10],   // 3
    [2.15,1.40,2.70,0.00],   // 4 amidships (max beam 4.3 m)
    [2.12,1.22,2.84,0.00],   // 5
    [1.95,0.92,2.94,0.08],   // 6
    [1.36,0.42,2.94,0.28],   // 7 bow shoulder
    [0.12,0.05,2.74,0.68],   // 8 stem
  ];
  const lerp = (a,b,t)=>a+(b-a)*t;
  function station(u){
    const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), fr=f-i;
    const A=T[i], B=T[i+1];
    return { ws:lerp(A[0],B[0],fr), wb:lerp(A[1],B[1],fr), dep:lerp(A[2],B[2],fr),
             kz:lerp(A[3],B[3],fr), y:-L/2+u*L };
  }
  function bowRake(u,frac){ const t=Math.max(0,(u-0.62)/0.38), s=t*t*(3-2*t); return RAKE*s*(0.30+0.70*frac); }
  function skin(side,u,frac,inset){
    const st=station(u);
    const ws=st.ws-(inset?TH:0), wb=st.wb-(inset?TH*0.6:0), dep=st.dep-(inset?0.02:0);
    return [ side*lerp(wb,ws,frac), st.y+bowRake(u,frac), st.kz+lerp(0,dep,frac) ];
  }
  function dfrac(st){ return Math.max(0.04, Math.min(0.98, (DECK - st.kz)/st.dep)); }
  const uOf=(y)=>(y+L/2)/L, yOf=(u)=>-L/2+u*L;
  const fracAt=(st,z)=>Math.max(0,Math.min(1,(z-st.kz)/st.dep));
  const sheerU=(u)=>{ const st=station(u); return st.kz+st.dep; };
  // the station whose skin passes through world (y, z): forward of u 0.62 the stem's rake carries the skin forward
  const yAtU=(u,z)=>{ const st=station(u); return st.y+bowRake(u,fracAt(st,z)); };
  function uAt(y,z){ if(yAtU(1,z)<=y) return 1; if(yAtU(0,z)>=y) return 0;
    let lo=0, hi=1; for(let i=0;i<40;i++){ const m=(lo+hi)/2; if(yAtU(m,z)<y) lo=m; else hi=m; } return (lo+hi)/2; }
  // the hull's half-breadth at world (y, z): outside (inset falsy) or the plating's inner face
  const halfAt=(y,z,inset)=>{ const u=uAt(y,z), st=station(u); return Math.abs(skin(1,u,fracAt(st,z),inset)[0]); };
  // a point on the outer skin at station u and height z, stood off by `off`
  const onHull=(side,u,z,off)=>{ const st=station(u), p=skin(side,u,fracAt(st,z)); return [p[0]+side*(off||0), p[1], z]; };
  // the working deck's half-breadth at station u (inside the bulwark plating)
  const dw=(u)=>{ const st=station(u); return (lerp(st.wb,st.ws,dfrac(st))-TH)*0.97; };
  const dwY=(y)=>dw(uOf(y));
  // the rail at world y: the sheer's half-breadth and its height (by station: the rake is slight where this is asked)
  const railAt=(y)=>{ const u=uOf(y); return { x:station(u).ws, z:sheerU(u) }; };

  // ---- generic solids (the fleet's) ---------------------------------------------------------------------
  const v_sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], v_add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]];
  const v_mul=(a,s)=>[a[0]*s,a[1]*s,a[2]*s], v_norm=(a)=>{const m=Math.hypot(a[0],a[1],a[2])||1;return [a[0]/m,a[1]/m,a[2]/m];};
  const v_cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  function box(c,h,mat,b,db,xf){
    xf=xf||ID;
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
    xf=xf||ID;
    const P0=xf(A), P1=xf(B2);
    const ax=v_norm(v_sub(P1,P0)); let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax);
    const ring=(P)=>[ v_add(v_add(P,v_mul(r,rad)),v_mul(u,rad)), v_add(v_add(P,v_mul(r,-rad)),v_mul(u,rad)),
                      v_add(v_add(P,v_mul(r,-rad)),v_mul(u,-rad)), v_add(v_add(P,v_mul(r,rad)),v_mul(u,-rad)) ];
    const r0=ring(P0), r1=ring(P1), out=[];
    for(let k=0;k<4;k++){ const k2=(k+1)%4; out.push({v:[r0[k],r0[k2],r1[k2],r1[k]],mat,b:b||0,db:-0.15}); }
    return out;
  }
  function prism(c,rad,h,n,mat,b,db){
    const top=[], bot=[], out=[];
    for(let k=0;k<n;k++){ const a=2*Math.PI*k/n+Math.PI/n;
      top.push([c[0]+rad*Math.cos(a), c[1]+rad*Math.sin(a), c[2]+h]);
      bot.push([c[0]+rad*Math.cos(a), c[1]+rad*Math.sin(a), c[2]]); }
    out.push({v:top,mat,b:b||0,db:db||0});
    for(let k=0;k<n;k++){ const k2=(k+1)%n; out.push({v:[top[k],top[k2],bot[k2],bot[k]],mat,b:b||0,db:db||0}); }
    return out;
  }
  function nrm(v){ let nx=0,ny=0,nz=0;
    for(let i=0;i<v.length;i++){ const a=v[i], b=v[(i+1)%v.length];
      nx+=(a[1]-b[1])*(a[2]+b[2]); ny+=(a[2]-b[2])*(a[0]+b[0]); nz+=(a[0]-b[0])*(a[1]+b[1]); }
    return [nx,ny,nz]; }
  function faceO(out, v, mat, b, db, want){
    const n=nrm(v); if(n[0]*want[0]+n[1]*want[1]+n[2]*want[2]<0) v=v.slice().reverse();
    out.push({v, mat, b:b||0, db:db||0});
  }
  function slab(c,h,mat,bTop,bSide,xf){
    xf=xf||ID;
    const P=(sx,sy,sz)=>xf([c[0]+sx*h[0], c[1]+sy*h[1], c[2]+sz*h[2]]);
    const f=(v,b)=>({v,mat,b,db:0});
    return [ f([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)],bTop),
             f([P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1)],bSide),
             f([P(1,-1,1),P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1)],bSide),
             f([P(1,1,1),P(1,-1,1),P(1,-1,-1),P(1,1,-1)],bSide),
             f([P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1)],bSide) ];
  }
  // an n-sided drum (or cone: rad2 at B) from A to B, turned by rot about its axis; caps 1: at B, 2: both ends
  function cyl(A,B,rad,n,mat,b,db,caps,rad2,capB,rot){
    const ax=v_norm(v_sub(B,A)); let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax), out=[], r0=[], r1=[], R2=rad2==null?rad:rad2;
    const dirAt=(a)=>[r[0]*Math.cos(a)+u[0]*Math.sin(a), r[1]*Math.cos(a)+u[1]*Math.sin(a), r[2]*Math.cos(a)+u[2]*Math.sin(a)];
    for(let k=0;k<n;k++){ const d=dirAt(2*Math.PI*(k+0.5)/n+(rot||0)); r0.push(v_add(A,v_mul(d,rad))); r1.push(v_add(B,v_mul(d,R2))); }
    for(let k=0;k<n;k++){ const k2=(k+1)%n; faceO(out,[r0[k],r0[k2],r1[k2],r1[k]],mat,b,db,dirAt(2*Math.PI*(k+1)/n+(rot||0))); }
    if(caps){ faceO(out,r1,mat,capB==null?b:capB,db,ax); if(caps>1) faceO(out,r0,mat,capB==null?b:capB,db,[-ax[0],-ax[1],-ax[2]]); }
    return out;
  }
  function rrect(ua,ub,va,vb,c){ return [[ua+c,va],[ub-c,va],[ub,va+c],[ub,vb-c],[ub-c,vb],[ua+c,vb],[ua,vb-c],[ua,va+c]]; }
  const ngon=(n,rad,map)=>{ const p=[]; for(let k=0;k<n;k++){ const a=2*Math.PI*(k+0.5)/n; p.push(map(rad*Math.cos(a), rad*Math.sin(a))); } return p; };

  // ---- the arrangement: every number the mesh, the rooms and the walk are built from --------------------
  const SOLE_U = 0.65, U0 = 0.012, BRK = yOf(SOLE_U);     // the main deck runs from the transom to the break of the foredeck (y 2.10)
  // the survivors' cabin (level house) and, forward of it and narrower, the enclosed bridge (level bridge): one
  // superstructure, the bridge's sole 0.18 m higher and its roof 0.30 m higher. The bridge's front stands on the break
  // and rakes aft as it rises.
  const HXl = 1.25, HYa = -3.40, HYm = -0.60, HZ1l = 4.52, HRZ = 4.58;     // the cabin: half breadth, aft wall, the bulkhead, wall top, roof top
  const HXw = 1.10, FYb = BRK, FYt = BRK-0.35, BZ0 = 2.53, WZ1 = 4.82, ROOFZ = 4.88;   // the bridge: half breadth, front foot / head, sole plate, wall top, roof top
  const yFront=(z)=> z<=BZ0 ? FYb : FYb + (FYt-FYb)*(z-BZ0)/(WZ1-BZ0);
  // the door: weather-tight aluminium, in the cabin's aft wall on the after deck, to port of the ladder; it swings aft
  const DOOR  = { id:'cabin_door', kind:'hinge', face:'aft', y:HYa, x0:-0.80, x1:0.00, z0:DECK+0.05, z1:DECK+1.92,
                  hinge:'port', swingDeg:105, maxDeg:105, clearAt:0.60, sillZ:DECK, lv:'house' };
  const LEAVES = [DOOR];
  const HS_F = DECK+0.02, BR_F = +(BZ0+0.02).toFixed(2);  // the rooms' soles
  const ARCH  = { x0:-0.45, x1:0.45, z1:4.45 };           // the open archway in the bulkhead between the cabin and the bridge (no leaf)
  const ST_UP = { x0:-0.45, x1:0.45, y0:-1.30, y1:-0.68, z0:HS_F, z1:BR_F, n:2, stepY:-1.10 };   // one step up through the archway
  // the steps outside: up each side deck to the foredeck at the break
  const ST_FD = { y0:1.30, y1:BRK, n:3, xa:HXw+0.04 };
  // the recovery well: let into the starboard side of the after deck over two hull segments, its floor 0.30 m under
  // the deck, open to the sea (no bulwark, no rail)
  const WELL = { i0:1, i1:3, z:DECK-0.30, x0:1.15 }; WELL.y0=yOf(WELL.i0/NSEG); WELL.y1=yOf(WELL.i1/NSEG);
  // the tow gear aft: the line on its reel, the towing post abaft it, the stern lead on the taffrail
  const REEL = { y:-4.55, hx:0.30, z:DECK+0.52, r0:0.30, r1:0.15 };
  const TOWPOST = { y:-5.15, hx:0.20, h:1.00 };
  const STERN_LEAD = { x:0, y:-L/2+0.06, z:sheerU(0)+0.12 };
  const TOW_END = { x:0, y:-L/2-1.30, z:DWL-0.10 };       // where the streamed line meets the water
  const HATCHES = [ { x0:-1.05, x1:-0.25 }, { x0:0.25, x1:1.05 } ].map(h=>Object.assign(h,{ y0:-6.45, y1:-5.62 }));   // the engine room's two flush hatches
  const DBOX = { x0:-1.72, x1:-1.16, y0:-5.45, y1:-4.55, h:0.50 };                     // the rescue gear locker on the port side of the after deck
  const VENT = { x:-1.05, y:-3.72, r:0.17 };
  const LADDER = { x:0.80, hw:0.22, y0:HYa-0.45, y1:HYa-0.05 };                       // the ladder up the cabin's aft wall to its roof
  const QUARTER = { y:-6.62 }, MIDCLEAT = { y:0.20 };
  // the whaleback: its stations from the break to the stem, 0.10 under the sheer, inside the plating
  const FD=(function(){ const a=[], N=19;
    for(let i=0;i<=N;i++){ const u=SOLE_U+(1-SOLE_U)*i/N, st=station(u), fr=1-0.10/st.dep, p=skin(1,u,fr,1); a.push({ u, y:p[1], z:p[2], half:p[0] }); }
    a.unshift({ u:SOLE_U, y:BRK, z:a[0].z, half:a[0].half }); return a; })();
  function fdAt(y){
    if(y<=FD[0].y) return { z:FD[0].z, half:FD[0].half };
    for(let i=0;i+1<FD.length;i++){ const A=FD[i], B=FD[i+1]; if(y<=B.y){ const t=(y-A.y)/Math.max(1e-9,B.y-A.y); return { z:lerp(A.z,B.z,t), half:lerp(A.half,B.half,t) }; } }
    const Z=FD[FD.length-1]; return { z:Z.z, half:Z.half };
  }
  const FD_Z0 = FD[0].z;                                  // the whaleback at the break
  const BITT = { y:5.00, hx:0.18, h:0.55 }, BOWCLEAT = { x:0.70, y:4.20 }, FHATCH = { y:3.30, hw:0.32, h:0.10 }, ANCHOR = { y0:5.70, y1:6.45 };
  const BOW_LEAD = { x:0, y:FD[FD.length-1].y-0.16, z:FD[FD.length-1].z+0.10 };   // the stem fairlead
  const MAST = { y:-1.60, rake:0.25, zt:7.60, plat:6.20, tree:6.90 };
  // the lower helm: the cruiser's seated fit (30 of 30 on character rig 10.3), carried to the bridge's sole
  const CONSOLE_Y = 1.02;                                                // the console's after face
  const WHEEL_HUB = { x:0.30, y:CONSOLE_Y-0.18, z:BR_F+0.79 };
  const WHEEL_GEO = { rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };
  const HELM  = { x:0.30, y:CONSOLE_Y-0.60, z:BR_F+0.51 };
  const PILOT = { x:0.30, y:CONSOLE_Y-0.16, z:BR_F };
  const BENCH = { x1:-0.60, y0:-0.25, y1:0.80 };                         // the bridge's two sitting places, a settee on the port side
  // the upper station on the bridge roof: the same fit, in the open
  const UCON_Y = 1.02;
  const UP = { helm:{ x:0.30, y:UCON_Y-0.60, z:ROOFZ+0.51 }, wheel:{ x:0.30, y:UCON_Y-0.18, z:ROOFZ+0.79 }, pilot:{ x:0.30, y:UCON_Y-0.16, z:ROOFZ },
               seat2:{ x:-0.50, y:UCON_Y-0.60, z:ROOFZ+0.51 }, dodgerY:1.55, dodgerZ:ROOFZ+0.80, glassZ:ROOFZ+1.22 };
  const SLIGHT = { x:-0.78, y:1.28, z:ROOFZ+1.52 };                      // the searchlight, on its post at the station's port forward corner
  // glass and ports
  const GZ0 = BR_F+1.05, GZ1 = BR_F+1.75;
  const W_FRONT = [[-0.98,-0.38],[-0.30,0.30],[0.38,0.98]];
  const W_SIDE  = [[-0.40,0.30],[0.45,1.05],[1.18,1.58]];
  const HPORT_Y = [-2.85,-2.00,-1.15], HPORT_Z = DECK+1.45, HPORT_R = 0.20;
  const RAILH = 0.72;                                                    // the deck rail over the bulwark's cap

  // ---- STATIC faces --------------------------------------------------------------------------------
  const F = [];
  const fo=(v,mat,b,db,want)=>faceO(F,v,mat,b,db,want);
  const boxF=(c,h,mat,b,db,xf)=>{ F.push.apply(F, box(c,h,mat,b,db,xf)); };
  const tubeF=(A,B2,rad,mat,b)=>{ F.push.apply(F, tube(A,B2,rad,mat,b)); };
  const cylF=(A,B,rad,n,mat,b,db,caps,rad2,capB)=>{ F.push.apply(F, cyl(A,B,rad,n,mat,b,db,caps,rad2,capB)); };
  // axis-aligned panels, turned to face `side` / `dir` / up
  const pX=(out,side,x,y0,y1,z0,z1,mat,b,db)=>faceO(out,[[x,y0,z0],[x,y1,z0],[x,y1,z1],[x,y0,z1]],mat,b,db,[side,0,0]);
  const pY=(out,dir,y,x0,x1,z0,z1,mat,b,db)=>faceO(out,[[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1]],mat,b,db,[0,dir,0]);
  const pZ=(out,dir,z,x0,x1,y0,y1,mat,b,db)=>faceO(out,[[x0,y0,z],[x1,y0,z],[x1,y1,z],[x0,y1,z]],mat,b,db,[0,0,dir]);
  // ---- level and role tags (the fleet's, verbatim) ---------------------------------------------------
  const LV = { hull:0, main_deck:1, house:2, bridge:3, below:4, rigging:5, foredeck:6, top:7 };
  const RO = { shell:0, wall:1, roof:2, lining:3, part:4, floor:5, fit:6, tall:7, trim:8, rig:9 };
  const GHOST_ROLES = ['shell','wall','roof','lining','part','tall','trim'];
  function stampTags(arr, from, to, lv, ro, byMat, it){
    for(let i=from;i<to;i++){
      const f=arr[i], m=(byMat&&byMat[f.mat])||ro, k=m.indexOf('/');
      const l=k<0?lv:m.slice(0,k), r=k<0?m:m.slice(k+1);
      if(!(l in LV) || !(r in RO)) throw new Error('stampTags: unknown tag '+l+'/'+r);
      f.lv=LV[l]; f.ro=RO[r]; f.it=!!it;
    }
    return arr;
  }
  let _tagAt=0, _tagCur=null;
  function TAG(lv, ro, byMat){
    if(_tagCur) stampTags(F, _tagAt, F.length, _tagCur[0], _tagCur[1], _tagCur[2], false);
    _tagAt=F.length; _tagCur=lv ? [lv, ro, byMat] : null;
  }

  (function build(){
    const glaze=(mk,want,ua,ub,va,vb,gb,cut)=>{ cut=cut||0.08;
      fo(rrect(ua-0.06,ub+0.06,va-0.055,vb+0.055,cut+0.03).map(([u,v])=>mk(0.03)(u,v)),'iron',-0.15,0.05,want);
      fo(rrect(ua,ub,va,vb,cut).map(([u,v])=>mk(0.065)(u,v)),'glas',gb,0.05,want); };
    const portX=(side,x,y,z,r)=>{ fo(ngon(8,r+0.07,(a,b)=>[x+side*0.03,y+a,z+b]),'steel',-0.2,0.05,[side,0,0]);
      fo(ngon(8,r,(a,b)=>[x+side*0.06,y+a,z+b]),'glas',-0.3,0.05,[side,0,0]); };
    // a rail: stanchions at pts (their feet), a top rail h up and a mid rail half way (two pixels thick at 1x)
    const rail=(pts,h,mat,skip)=>{
      for(let i=0;i<pts.length;i++){ const p=pts[i]; tubeF(p,[p[0],p[1],p[2]+h],0.03,mat,-0.1);
        if(i+1<pts.length && !(skip&&skip(i))){ const q=pts[i+1];
          tubeF([p[0],p[1],p[2]+h],[q[0],q[1],q[2]+h],0.034,mat,0.15); tubeF([p[0],p[1],p[2]+h*0.5],[q[0],q[1],q[2]+h*0.5],0.028,mat,-0.1); } } };
    // a mooring cleat: a foot, a post and two horns, fore and aft
    const cleat=(x,y,z)=>{ boxF([x,y,z+0.03],[0.07,0.14,0.03],'iron',0.1,-0.02); boxF([x,y,z+0.10],[0.045,0.06,0.05],'iron',0.3);
      boxF([x,y,z+0.16],[0.04,0.19,0.03],'iron',0.6); };
    // an H-bitt: two posts on a foot, a cross bar through them
    const bitt=(y,z,hx,h,mat)=>{ boxF([0,y,z+0.03],[hx+0.14,0.16,0.03],'iron',0.2,-0.02);
      for(const s of [-1,1]) cylF([s*hx,y,z+0.05],[s*hx,y,z+h],0.075,6,mat,0.2,0,1);
      cylF([-(hx+0.17),y,z+h*0.72],[hx+0.17,y,z+h*0.72],0.055,6,mat,0.4,0,2); };

    // ================= THE HULL =======================================================================
    TAG('hull','shell');
    // ---- shell: the bottom paint to 0.14 m over the waterline, the topsides to the sheer. Over the recovery well
    //      (starboard, segments WELL.i0 .. i1) the side stops at the well's floor
    const zBoot=DWL+0.14;
    const fB=(u)=>{ const st=station(u); return fracAt(st, Math.max(st.kz+0.05, zBoot)); };
    const inWell=(side,i)=>side>0 && i>=WELL.i0 && i<WELL.i1;
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG, wl=inWell(side,i);
        const t0=wl?fracAt(station(u0),WELL.z):1, t1=wl?fracAt(station(u1),WELL.z):1;
        fo([skin(side,u0,0),skin(side,u1,0),skin(side,u1,fB(u1)),skin(side,u0,fB(u0))],'boot',0.3,0,[side,0,0]);
        fo([skin(side,u0,fB(u0)),skin(side,u1,fB(u1)),skin(side,u1,t1),skin(side,u0,t0)],'hull',1.0,0,[side,0,0]);
        if(wl) continue;
        // the rail cap along the sheer, in the band's paint
        const oa=skin(side,u0,1), ob=skin(side,u1,1), w=0.16;
        fo([oa,ob,[ob[0]-side*Math.min(w,Math.abs(ob[0])),ob[1],ob[2]-0.004],[oa[0]-side*Math.min(w,Math.abs(oa[0])),oa[1],oa[2]-0.004]],'cove',-0.5,0.03,[0,0,1]);
      }
    }
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG;
      fo([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'boot',-1.0,0,[0,0,-1]); }
    for(const [u,dy,db] of [[1,1,0.25],[0,-1,-0.5]]){      // the stem bar, and the transom
      fo([skin(-1,u,0),skin(1,u,0),skin(1,u,fB(u)),skin(-1,u,fB(u))],'boot',0.3+db,0,[0,dy,0]);
      fo([skin(-1,u,fB(u)),skin(1,u,fB(u)),skin(1,u,1),skin(-1,u,1)],'hull',1.0+db,0,[0,dy,0]); }
    // ---- the taffrail: the covering board across the stern and its inner face -----------------------------
    { const st0=station(0), ya=-L/2, yb=yOf(U0), zt=st0.kz+st0.dep;
      fo([[-(st0.ws-0.02),ya,zt],[st0.ws-0.02,ya,zt],[dw(U0),yb,zt-0.004],[-dw(U0),yb,zt-0.004]],'cove',-0.5,0.03,[0,0,1]);
      fo([[-dw(U0),yb,DECK],[dw(U0),yb,DECK],[dw(U0),yb,zt-0.004],[-dw(U0),yb,zt-0.004]],'deck',-0.9,0,[0,1,0]); }
    // ---- the break of the foredeck: the bulkhead across the deck, either side of the bridge's front ---------
    fo([[-dw(SOLE_U),BRK,DECK],[dw(SOLE_U),BRK,DECK],[FD[0].half,BRK,FD_Z0],[-FD[0].half,BRK,FD_Z0]],'cream',-0.5,0,[0,-1,0]);

    TAG('hull','trim');
    // ---- the fender: a black rubber belt under the sheer, right round her (not across the well) ------------
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){ if(inWell(side,i)) continue;
      const u0=i/NSEG, u1=(i+1)/NSEG, o=0.08, a=(u)=>sheerU(u)-0.24, b=(u)=>sheerU(u)-0.04;
      const a0=onHull(side,u0,a(u0),o), a1=onHull(side,u1,a(u1),o), b0=onHull(side,u0,b(u0),o), b1=onHull(side,u1,b(u1),o);
      fo([a0,a1,b1,b0],'blk',1.6,0.02,[side,0,0]);
      fo([b0,b1,onHull(side,u1,b(u1),0),onHull(side,u0,b(u0),0)],'blk',2.4,0.02,[0,0,1]);
    }
    { const st0=station(0), zc=st0.kz+st0.dep-0.14; boxF([0,-L/2-0.04,zc],[st0.ws-0.02,0.04,0.10],'blk',1.6,0.02); }
    for(const side of [-1,1]){
      // the raked band across the bow and the narrow signal stripe behind it: her only markings
      const zz=(u,t)=>lerp(zBoot+0.03, sheerU(u)-0.27, t);
      const stripe=(uA,uB,mat,b)=>{ const n=4, lean=0.050; for(let k=0;k<n;k++){
        const P=(uu,t)=>{ const u=uu+lean*t; return onHull(side,u,zz(u,t),0.035); };
        fo([P(uA,k/n),P(uB,k/n),P(uB,(k+1)/n),P(uA,(k+1)/n)],mat,b,0.06,[side,0,0]); } };
      stripe(0.705,0.752,'cove',0.9); stripe(0.676,0.692,'safe',0.6);
      // the exhaust, in the quarter over the waterline
      fo(ngon(8,0.13,(a,b)=>onHull(side,0.10+a/L,DWL+0.42+b,0.014)),'blk',-0.4,0.03,[side,0,0]);
      // freeing ports through the low bulwark
      for(const uc of [0.30,0.42,0.54]){ const du=0.26/L, z0=DECK+0.03, z1=DECK+0.15;
        fo([onHull(side,uc-du,z0,0.014),onHull(side,uc+du,z0,0.014),onHull(side,uc+du,z1,0.014),onHull(side,uc-du,z1,0.014)],'blk',-0.4,0.03,[side,0,0]); }
    }

    // ================= THE MAIN DECK ==================================================================
    TAG('main_deck','floor');
    { const ys=[WELL.y0,WELL.y1], N=16; for(let i=0;i<=N;i++) ys.push(yOf(U0+(SOLE_U-U0)*i/N)); ys.sort((a,b)=>a-b);
      for(let i=0;i+1<ys.length;i++){ const y0=ys[i], y1=ys[i+1]; if(y1-y0<1e-6) continue;
        const wl=(y0+y1)/2>WELL.y0 && (y0+y1)/2<WELL.y1, aft=y1<HYa;
        fo([[-dwY(y0),y0,DECK],[wl?WELL.x0:dwY(y0),y0,DECK],[wl?WELL.x0:dwY(y1),y1,DECK],[-dwY(y1),y1,DECK]],'deck',aft?-0.35:-0.6,0,[0,0,1]); }
      // the well's floor
      for(let i=WELL.i0;i<WELL.i1;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, a=onHull(1,u0,WELL.z,0), b=onHull(1,u1,WELL.z,0);
        fo([[WELL.x0,a[1],WELL.z],[a[0],a[1],WELL.z],[b[0],b[1],WELL.z],[WELL.x0,b[1],WELL.z]],'deck',-1.0,0,[0,0,1]); } }
    TAG('main_deck','wall');
    // ---- the low bulwark's inner face ---------------------------------------------------------------------
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){ if(inWell(side,i)) continue;
        const u0=i/NSEG, u1=Math.min(SOLE_U,(i+1)/NSEG); if(u1<=u0) break;
        const sa=station(u0), sb=station(u1), fa=dfrac(sa), fb=dfrac(sb), LT=0.985;
        fo([skin(side,u1,fb,1),skin(side,u0,fa,1),skin(side,u0,LT,1),skin(side,u1,LT,1)],'deck',-0.9,-0.03,[-side,0,0]);
      }
    }
    // ---- the well's walls: its inboard step, and the bulwark's cut ends fore and aft of it ------------------
    pX(F,1,WELL.x0,WELL.y0,WELL.y1,WELL.z,DECK,'deck',-1.4);
    for(const [i,dir] of [[WELL.i0,1],[WELL.i1,-1]]){ const u=i/NSEG, y=yOf(u), lo=onHull(1,u,WELL.z,0)[0], dk=onHull(1,u,DECK,0)[0], top=sheerU(u), tp=onHull(1,u,top,0)[0];
      fo([[WELL.x0,y,WELL.z],[lo,y,WELL.z],[dk,y,DECK],[WELL.x0,y,DECK]],'deck',-1.2,0,[0,dir,0]);
      fo([[dwY(y),y,DECK],[dk,y,DECK],[tp,y,top],[tp-0.16,y,top]],'cove',-0.2,0,[0,dir,0]); }

    TAG('main_deck','fit');
    // ---- the deck rail on the bulwark's cap: round the stern and up both sides to the break; open at the well ----
    { const capPt=(side,y)=>{ const r=railAt(y); return [side*(r.x-0.08), y, r.z]; };
      const run=(side,ya,yb,n)=>{ const P=[]; for(let i=0;i<=n;i++) P.push(capPt(side,lerp(ya,yb,i/n))); return P; };
      const yQ=-L/2+0.14, zs=sheerU(0);
      rail(run(-1,BRK,yQ,8).concat([[-0.85,-L/2+0.08,zs],[0.85,-L/2+0.08,zs]], run(1,yQ,WELL.y0-0.03,1)),RAILH,'steel');
      rail(run(1,WELL.y1+0.03,BRK,6),RAILH,'steel');
      // a grab post at each end of the well's opening, on its floor at the ship's side
      for(const i of [WELL.i0,WELL.i1]){ const u=i/NSEG, p=onHull(1,u,WELL.z,0), dy=i===WELL.i0?0.07:-0.07;
        cylF([p[0]-0.09,p[1]+dy,WELL.z],[p[0]-0.09,p[1]+dy,WELL.z+1.30],0.04,6,'steel',0.1,0,1); } }
    // ---- cleats: on the quarters, and on the bulwark's cap amidships ----------------------------------------
    for(const s of [-1,1]){ cleat(s*(dwY(QUARTER.y)-0.26),QUARTER.y,DECK);
      const r=railAt(MIDCLEAT.y); cleat(s*(r.x-0.09),MIDCLEAT.y+0.55,r.z-0.01); }
    // ---- the tow gear: the reel's stand and flanges, the towing post, the stern lead (the line is a part: state tow)
    { const R=REEL;
      boxF([0,R.y,DECK+0.03],[R.hx+0.12,0.24,0.03],'iron',0.2,-0.02);
      for(const s of [-1,1]){ boxF([s*(R.hx+0.07),R.y,DECK+0.29],[0.035,0.16,0.26],'iron',0.4);
        cylF([s*(R.hx-0.03),R.y,R.z],[s*(R.hx+0.03),R.y,R.z],0.37,10,'steel',-0.2,0,2,null,0.5); }
      bitt(TOWPOST.y,DECK,TOWPOST.hx,TOWPOST.h,'buff');
      boxF([STERN_LEAD.x,STERN_LEAD.y,STERN_LEAD.z-0.05],[0.20,0.08,0.07],'steel',0.3);
      for(const s of [-1,1]) boxF([s*0.24,STERN_LEAD.y,STERN_LEAD.z+0.02],[0.04,0.08,0.11],'iron',0.4); }
    // ---- the engine room's hatches, flush in the after deck -------------------------------------------------
    for(const Hh of HATCHES){ F.push.apply(F, slab([(Hh.x0+Hh.x1)/2,(Hh.y0+Hh.y1)/2,DECK+0.02],[(Hh.x1-Hh.x0)/2,(Hh.y1-Hh.y0)/2,0.02],'steel',-1.2,-1.6));
      boxF([(Hh.x0+Hh.x1)/2,Hh.y0+0.14,DECK+0.055],[0.16,0.045,0.015],'iron',0.6); }
    // ---- the rescue gear locker, the engine room's vent --------------------------------------------------------
    { const B=DBOX, xm=(B.x0+B.x1)/2, ym=(B.y0+B.y1)/2;
      F.push.apply(F, slab([xm,ym,DECK+B.h/2],[(B.x1-B.x0)/2,(B.y1-B.y0)/2,B.h/2],'cream',0.4,-0.2));
      pZ(F,1,DECK+B.h+0.006,B.x0+0.08,B.x1-0.08,ym-0.16,ym+0.16,'safe',0.2,0.01); }
    cylF([VENT.x,VENT.y,DECK],[VENT.x,VENT.y,DECK+0.58],0.10,6,'cream',0,0,0);
    cylF([VENT.x,VENT.y,DECK+0.58],[VENT.x,VENT.y,DECK+0.76],VENT.r,8,'cream',0.3,0,1,0.10);
    // ---- the steps up each side deck to the foredeck at the break ----------------------------------------------
    { const A=ST_FD, run=(A.y1-A.y0)/A.n, rise=(FD_Z0-DECK)/A.n;
      for(const s of [-1,1]) for(let k=1;k<A.n;k++){ const ya=A.y0+k*run, zt=DECK+k*rise, xb=dwY((ya+A.y1)/2)-0.04, xm=(A.xa+xb)/2;
        F.push.apply(F, slab([s*xm,(ya+A.y1)/2,(DECK+zt)/2],[(xb-A.xa)/2,(A.y1-ya)/2,(zt-DECK)/2],'deck',k%2?0.5:0.1,-0.7)); } }
    // ---- the ladder up the cabin's aft wall to its roof: two stringers, six rungs, hand loops at its head ------
    { const A=LADDER, P=(sg,t)=>[A.x+sg*A.hw, lerp(A.y0,A.y1,t), lerp(DECK,HRZ,t)];
      for(const s of [-1,1]){ tubeF(P(s,0),P(s,1),0.032,'steel',0.1);
        tubeF(P(s,1),[A.x+s*A.hw,A.y1+0.02,HRZ+0.85],0.03,'steel',0.2); tubeF([A.x+s*A.hw,A.y1+0.02,HRZ+0.85],[A.x+s*A.hw,A.y1+0.42,HRZ+0.85],0.03,'steel',0.3);
        tubeF([A.x+s*A.hw,A.y1+0.42,HRZ+0.85],[A.x+s*A.hw,A.y1+0.42,HRZ],0.03,'steel',0); }
      for(let k=1;k<=6;k++) tubeF(P(-1,k/7),P(1,k/7),0.028,'steel',-0.2); }

    // ================= THE GEAR ALOFT (level rigging: no cut lifts it) ====================================
    TAG('rigging','rig');
    // ---- the mast, stepped on the cabin roof, raked aft: the radar on its platform, the crosstree and its aerials,
    //      the masthead light, the beacon
    { const M=MAST, z0=HRZ, at=(z)=>M.y-M.rake*(z-z0)/(M.zt-z0);
      cylF([0,M.y,z0],[0,at(M.zt),M.zt],0.10,8,'buff',0,0,1,0.065);
      boxF([0,M.y,z0+0.05],[0.19,0.19,0.05],'iron',0.3,-0.02);
      boxF([0,at(M.plat)+0.34,M.plat],[0.36,0.30,0.03],'steel',0.2);
      cylF([0,at(M.plat)+0.34,M.plat+0.03],[0,at(M.plat)+0.34,M.plat+0.22],0.13,6,'steel',0,0,1);
      boxF([0,at(M.plat)+0.34,M.plat+0.29],[0.66,0.08,0.06],'cream',0.6);                                     // the scanner
      tubeF([-0.80,at(M.tree),M.tree],[0.80,at(M.tree),M.tree],0.04,'buff',0.1);
      for(const s of [-1,1]) tubeF([s*0.78,at(M.tree),M.tree],[s*0.78,at(M.tree)-0.12,M.tree+1.30],0.03,'steel',0.2);   // the whip aerials
      boxF([0,at(M.zt),M.zt+0.08],[0.08,0.08,0.08],'cream',1.0);                                              // the masthead light
      boxF([-0.42,at(M.tree),M.tree+0.13],[0.09,0.09,0.09],'glas',1.8);                                       // the beacon
      boxF([0.42,at(M.tree)+0.06,M.tree+0.12],[0.10,0.13,0.08],'steel',0.5); }                                // the loud hailer

    // ================= THE SURVIVORS' CABIN (level house) ==================================================
    TAG('house','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit', dark:'trim' });
    (function(){ const D=DOOR;
      pY(F,-1,HYa,-HXl,D.x0,DECK,HZ1l,'cream',-0.3); pY(F,-1,HYa,D.x1,HXl,DECK,HZ1l,'cream',-0.3); pY(F,-1,HYa,D.x0,D.x1,D.z1,HZ1l,'cream',-0.3);
      pX(F,-1,-HXl,HYa,HYm,DECK,HZ1l,'cream',-0.1); pX(F,1,HXl,HYa,HYm,DECK,HZ1l,'cream',-0.1);
      for(const s of [-1,1]) pY(F,1,HYm,s*HXw,s*HXl,DECK,HZ1l,'cream',0.1);                                    // the shoulders, where the bridge is narrower
      // the door's frame and sill
      for(const [xa,xb,za,zb] of [[D.x0-0.07,D.x0,DECK,D.z1+0.07],[D.x1,D.x1+0.07,DECK,D.z1+0.07],[D.x0,D.x1,D.z1,D.z1+0.07],[D.x0,D.x1,DECK,D.z0]])
        pY(F,-1,HYa-0.012,xa,xb,za,zb,'steel',-0.4,0.03);
      for(const side of [-1,1]){ for(const y of HPORT_Y) portX(side,side*HXl,y,HPORT_Z,HPORT_R);             // three ports a side
        // a grab rail along each side, on stand-offs
        const z=DECK+1.00, x=side*(HXl+0.08);
        tubeF([x,HYa+0.25,z],[x,HYm-0.20,z],0.03,'steel',0.3);
        for(const y of [HYa+0.25,(HYa+HYm)/2,HYm-0.20]) boxF([side*(HXl+0.04),y,z],[0.04,0.03,0.03],'steel',-0.2); }
    })();
    // ---- the cabin roof (level top: it lifts when the cabin shows) and what stands on it ---------------------
    TAG('top','roof');
    { const x=HXl+0.06, ya=HYa-0.06, yf=HYm;
      pZ(F,1,HRZ,-x,x,ya,yf,'deck',0.6);
      pY(F,-1,ya,-x,x,HZ1l,HRZ,'cream',0.3); pX(F,-1,-x,ya,yf,HZ1l,HRZ,'cream',0.3); pX(F,1,x,ya,yf,HZ1l,HRZ,'cream',0.3);
      pZ(F,-1,HZ1l,-x,x,ya,yf,'cream',-1.8); }
    TAG('top','fit');
    { const x=HXl, z=HRZ, ya=HYa-0.01;
      // rails round the cabin roof: down the port side, across the aft end to the ladder's head, down the starboard side
      rail([[-x,HYm-0.12,z],[-x,-1.55,z],[-x,-2.50,z],[-x,ya,z],[-0.30,ya,z],[LADDER.x-LADDER.hw-0.10,ya,z]],0.85,'steel');
      rail([[LADDER.x+LADDER.hw+0.10,ya,z],[x,ya,z],[x,-2.50,z],[x,-1.55,z],[x,HYm-0.12,z]],0.85,'steel');
      // the liferaft canister in its cradle, on the port side
      { const xr=-0.72;
        for(const y of [-3.00,-2.40]) boxF([xr,y,z+0.07],[0.20,0.05,0.07],'iron',0.3);
        cylF([xr,-3.20,z+0.36],[xr,-2.20,z+0.36],0.24,8,'safe',0.2,0,2,null,0.5);
        for(const y of [-2.95,-2.45]) cylF([xr,y-0.04,z+0.36],[xr,y+0.04,z+0.36],0.252,8,'cream',0.4,0,0); }
    }

    // ================= THE ENCLOSED BRIDGE (level bridge) ====================================================
    TAG('bridge','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit' });
    (function(){
      // plumb sides; the front stands on the break and rakes AFT as it rises (FYb at the sole, FYt at the head)
      fo([[-HXw,HYm,DECK],[-HXw,HYm,WZ1],[-HXw,FYt,WZ1],[-HXw,FYb,BZ0],[-HXw,FYb,DECK]],'cream',-0.1,0,[-1,0,0]);
      fo([[HXw,HYm,DECK],[HXw,FYb,DECK],[HXw,FYb,BZ0],[HXw,FYt,WZ1],[HXw,HYm,WZ1]],'cream',-0.1,0,[1,0,0]);
      fo([[-HXw,FYt,WZ1],[HXw,FYt,WZ1],[HXw,FYb,BZ0],[-HXw,FYb,BZ0]],'cream',0.2,0,[0,1,0.17]);
      pY(F,1,FYb,-HXw,HXw,DECK,BZ0,'cream',0.2);
      pY(F,-1,HYm,-HXw,HXw,HZ1l,WZ1,'cream',-0.3);                                                            // its aft wall, over the cabin roof
      const ry=(WZ1-BZ0), rz=(FYb-FYt), rn=Math.hypot(ry,rz), nY=ry/rn, nZ=rz/rn;
      for(const [xa,xb] of W_FRONT)                                                                          // the three-pane windscreen
        glaze((pr)=>((x,z)=>[x, yFront(z)+nY*pr, z+nZ*pr]), [0,nY,nZ], xa,xb, GZ0,GZ1, 0.3, 0.06);
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE)                                                 // three windows a side
        glaze((pr)=>((y,z)=>[side*(HXw+pr),y,z]), [side,0,0], ya,yb, GZ0,GZ1, -0.3);
      // sidelights on their screens: red to port, green to starboard (no green ramp: the glass's)
      for(const side of [-1,1]){ boxF([side*(HXw+0.16),1.38,GZ1+0.10],[0.14,0.26,0.02],'iron',0.3); pX(F,side,side*(HXw+0.04),1.12,1.64,GZ1+0.10,GZ1+0.36,'iron',0.6,0.03);
        boxF([side*(HXw+0.16),1.38,GZ1+0.20],[0.08,0.09,0.08],side<0?'safe':'glas',side<0?0.6:1.5);
        // a lifering in its cradle under the after window, each side
        const P=(r,a)=>[side*(HXw+0.06),-0.05+r*Math.cos(a),3.30+r*Math.sin(a)];
        for(let k=0;k<8;k++){ const a0=2*Math.PI*k/8, a1=2*Math.PI*(k+1)/8; fo([P(0.16,a0),P(0.33,a0),P(0.33,a1),P(0.16,a1)],'safe',k%2?0.2:1.2,0.05,[side,0,0]); }
        // a grab rail under the windows
        tubeF([side*(HXw+0.08),0.45,3.55],[side*(HXw+0.08),1.70,3.55],0.03,'steel',0.3); }
    })();
    // ---- the bridge roof (level top): the upper station's sole, then the station ------------------------------
    TAG('top','roof');
    { const x=HXw+0.08, ya=HYm-0.08, yf=FYt+0.10;
      pZ(F,1,ROOFZ,-x,x,ya,yf,'deck',0.6);
      pY(F,-1,ya,-x,x,WZ1,ROOFZ,'cream',0.3); pY(F,1,yf,-x,x,WZ1,ROOFZ,'cream',0.6);
      pX(F,-1,-x,ya,yf,WZ1,ROOFZ,'cream',0.3); pX(F,1,x,ya,yf,WZ1,ROOFZ,'cream',0.3);
      pZ(F,-1,WZ1,-x,x,ya,yf,'cream',-1.8); }
    TAG('top','fit');
    (function(){ const z=ROOFZ, x=HXw+0.04, U=UP, yd=U.dodgerY, zd=U.dodgerZ;
      // the dodger: a breast-high screen across the front and a little way down each side, the windscreen on it
      for(const [f,b] of [[1,0.2],[-1,-0.6]]) pY(F,f,yd+(f>0?0.03:-0.03),-x,x,z,zd,'cream',b);
      pZ(F,1,zd,-x,x,yd-0.03,yd+0.03,'cream',0.6);
      for(const s of [-1,1]){ fo([[s*x,yd,z],[s*x,yd,zd],[s*x,0.95,zd-0.30],[s*x,0.95,z]],'cream',-0.1,0,[s,0,0]);
        fo([[s*(x-0.05),yd,z],[s*(x-0.05),yd,zd],[s*(x-0.05),0.95,zd-0.30],[s*(x-0.05),0.95,z]],'cream',-0.8,0,[-s,0,0]); }
      for(const [xa,xb] of [[-1.02,-0.06],[0.06,1.02]]) for(const [f,b] of [[1,0.6],[-1,1.0]]){
        pY(F,f,yd+(f>0?0.012:-0.012),xa,xb,zd,U.glassZ,'glas',b,0.01); }
      for(const xx of [-1.06,0,1.06]) tubeF([xx,yd,zd],[xx,yd,U.glassZ+0.03],0.03,'steel',0.2);
      tubeF([-1.06,yd,U.glassZ+0.03],[1.06,yd,U.glassZ+0.03],0.03,'steel',0.4);
      // the upper console: the wheel on its after face, the engine levers beside it, the compass on top
      boxF([0.30,UCON_Y+0.22,z+0.46],[0.50,0.22,0.46],'cream',0.3,0);
      pZ(F,1,z+0.925,-0.16,0.76,UCON_Y+0.04,UCON_Y+0.40,'iron',0.9,0.01);
      fo(ngon(8,0.19,(a,b)=>[U.wheel.x+a,UCON_Y-0.03,U.wheel.z+b]),'steel',0.6,0.02,[0,-1,0]);
      fo(ngon(8,0.11,(a,b)=>[U.wheel.x+a,UCON_Y-0.04,U.wheel.z+b]),'iron',0.4,0.03,[0,-1,0]);
      boxF([0.66,UCON_Y+0.16,z+1.00],[0.04,0.06,0.09],'safe',0.5);
      // two pedestal seats
      for(const hs of [U.helm,U.seat2]){ cylF([hs.x,hs.y,z],[hs.x,hs.y,hs.z-0.08],0.06,6,'steel',0,0,0);
        boxF([hs.x,hs.y,hs.z-0.04],[0.22,0.22,0.04],'dark',1.6); boxF([hs.x,hs.y-0.25,hs.z+0.22],[0.22,0.04,0.26],'dark',1.2); }
      // the grab rail round the station, from the dodger's ends aft and across; open to starboard aft, at the step from the cabin roof
      const ya=HYm-0.02;
      rail([[-x,0.95,z],[-x,0.20,z],[-x,ya,z],[-0.25,ya,z],[0.30,ya,z]],1.00,'steel');
      rail([[x,0.95,z],[x,0.20,z],[x,ya+0.50,z]],1.00,'steel');
      // the searchlight's post (its head is a part: state searchlight), the horn
      cylF([SLIGHT.x,SLIGHT.y,z],[SLIGHT.x,SLIGHT.y,SLIGHT.z-0.20],0.045,6,'steel',0,0,0);
      cylF([0.80,yd+0.05,zd+0.10],[0.80,yd+0.42,zd+0.10],0.06,6,'steel',0.1,0,1,0.12);
    })();

    // ================= THE FOREDECK (level foredeck) ========================================================
    TAG('foredeck','floor');
    for(let i=0;i+1<FD.length;i++){ const A=FD[i], B=FD[i+1];
      fo([[-A.half,A.y,A.z],[A.half,A.y,A.z],[B.half,B.y,B.z],[-B.half,B.y,B.z]],'deck',-0.35,0,[0,0,1]); }
    TAG('foredeck','fit',{ deck:'trim' });
    (function(){ const zAt=(y)=>fdAt(y).z;
      // the towing bitt, the bow cleats
      bitt(BITT.y,zAt(BITT.y),BITT.hx,BITT.h,'buff');
      for(const s of [-1,1]) cleat(s*BOWCLEAT.x,BOWCLEAT.y,zAt(BOWCLEAT.y));
      // the forepeak hatch
      { const Hh=FHATCH, zh=zAt(Hh.y); F.push.apply(F, slab([0,Hh.y,zh+Hh.h/2],[Hh.hw,Hh.hw,Hh.h/2],'cream',0.5,-0.2));
        boxF([0,Hh.y-0.18,zh+Hh.h+0.02],[0.12,0.035,0.02],'iron',0.6); }
      // the anchor, lashed flat on deck: its shank, its stock, its two flukes
      { const A=ANCHOR, za=zAt(A.y0)+0.05, zb=zAt(A.y1)+0.05;
        tubeF([0,A.y0,za],[0,A.y1,zb],0.04,'iron',0.4); tubeF([-0.26,A.y1-0.03,zb],[0.26,A.y1-0.03,zb],0.035,'iron',0.6);
        for(const s of [-1,1]) fo([[0,A.y0,za+0.01],[s*0.24,A.y0+0.08,za+0.01],[s*0.06,A.y0+0.38,za+0.03]],'iron',0.2,0.02,[0,0,1]); }
      // the stem fairlead: a roller between two cheeks
      { const B=BOW_LEAD; boxF([B.x,B.y,B.z-0.05],[0.16,0.10,0.06],'steel',0.3); for(const s of [-1,1]) boxF([s*0.20,B.y,B.z+0.02],[0.04,0.10,0.11],'iron',0.4); }
      // rails round the foredeck, from the break to the stem
      for(const s of [-1,1]){ const P=[]; for(let i=0;i<FD.length;i+=3){ const A=FD[i]; if(A.half<0.30) break; P.push([s*(A.half-0.08),A.y+(i?0:0.04),A.z]); }
        rail(P,0.95,'steel'); }
    })();
    TAG();
  })();

  // ================= THE PARTS THAT MOVE =================================================================
  const r3=(v)=>Math.round(v*1000)/1000;
  // ---- the tow line (tag 2; state tow 0..1): 0 wound on its reel, a hank made up on the towing post; 1 run off the
  //      reel, over the towing post, through the stern lead and streamed astern to the water
  function towFaces(t, out){
    const from=out.length, push=(a)=>{ for(const f of a) out.push(f); }, R=REEL, rad=lerp(R.r0,R.r1,t);
    push(cyl([-R.hx+0.03,R.y,R.z],[R.hx-0.03,R.y,R.z],rad,10,'rope',-0.2,0,2,null,0.3));                          // the line on the reel
    const zb=DECK+TOWPOST.h*0.72;
    if(t>0.02){
      const A=[0,R.y-rad*0.7,R.z+rad*0.7], B=[0,TOWPOST.y,zb+0.08], C=[STERN_LEAD.x,STERN_LEAD.y,STERN_LEAD.z+0.06];
      const E=[lerp(C[0],TOW_END.x,t), lerp(C[1],TOW_END.y,t), lerp(C[2],TOW_END.z,t)];
      push(tube(A,B,0.034,'rope',0.3)); push(tube(B,C,0.034,'rope',0.3)); push(tube(C,E,0.034,'rope',0.1));
    } else push(cyl([-0.13,TOWPOST.y,zb],[0.13,TOWPOST.y,zb],0.10,6,'rope',0.2,0,2));                             // the hank on the post
    stampTags(out, from, out.length, 'main_deck', 'fit');
    for(let i=from;i<out.length;i++) out[i].tag=2;
  }
  // ---- the searchlight's head (tag 3; state searchlight, deg): it turns on its post, 0 dead ahead, positive to starboard
  function searchlightFaces(deg, out){
    const from=out.length, a=(deg||0)*DEG, d=[Math.sin(a),Math.cos(a),0], c=[SLIGHT.x,SLIGHT.y,SLIGHT.z];
    for(const f of cyl([c[0]-d[0]*0.26,c[1]-d[1]*0.26,c[2]],[c[0]+d[0]*0.20,c[1]+d[1]*0.20,c[2]],0.15,8,'iron',0.3,0,2,null,0.2)) out.push(f);   // a dark barrel, so its aim reads
    faceO(out, ngon(8,0.15,(u,v)=>[c[0]+d[0]*0.206+d[1]*u, c[1]+d[1]*0.206-d[0]*u, c[2]+v]),'cream',1.6,0.02,d);   // the lens
    for(const f of box([c[0],c[1],c[2]-0.20],[0.05,0.05,0.05],'iron',0.2)) out.push(f);                           // the yoke
    stampTags(out, from, out.length, 'top', 'fit');
    for(let i=from;i<out.length;i++) out[i].tag=3;
  }
  // ---- the leaf: a weather-tight door, hinged on a jamb, swinging aft ----------------------------------------
  const leafHinge=(D)=>({ x:D.hinge==='port'?D.x0:D.x1, y:D.y-0.015, sg:D.hinge==='port'?1:-1 });
  function leafFaces(D, t, out){
    const Hn=leafHinge(D), a=t*D.maxDeg*DEG, dx=Hn.sg*Math.cos(a), dy=-Math.sin(a), nx=-Hn.sg*Math.sin(a), ny=-Math.cos(a);
    const w=D.x1-D.x0, z0=D.z0-0.03, z1=D.z1+0.04, from=out.length;
    const P=(s,z,o)=>[Hn.x+dx*s+nx*o, Hn.y+dy*s+ny*o, z];
    const N=[nx,ny,0], Dd=[dx,dy,0];
    faceO(out,[P(-0.04,z0,0.05),P(w+0.04,z0,0.05),P(w+0.04,z1,0.05),P(-0.04,z1,0.05)],'cream',-0.5,0.02,N);            // outside
    faceO(out,[P(-0.04,z0,0),P(w+0.04,z0,0),P(w+0.04,z1,0),P(-0.04,z1,0)],'cream',-1.2,0,[-nx,-ny,0]);                 // inside
    faceO(out,[P(w+0.04,z0,0),P(w+0.04,z0,0.05),P(w+0.04,z1,0.05),P(w+0.04,z1,0)],'steel',-0.2,0,Dd);                  // the free edge
    faceO(out,[P(-0.04,z1,0),P(w+0.04,z1,0),P(w+0.04,z1,0.05),P(-0.04,z1,0.05)],'steel',0.3,0,[0,0,1]);
    const zp=lerp(D.z0,D.z1,0.70);
    faceO(out,ngon(8,0.19,(u,v)=>P(w/2+u,zp+v,0.06)),'steel',-0.2,0.03,N);                                             // the port light
    faceO(out,ngon(8,0.13,(u,v)=>P(w/2+u,zp+v,0.07)),'glas',-0.3,0.04,N);
    for(const zz of [D.z0+0.25,D.z1-0.22]) faceO(out,[P(w-0.16,zz-0.03,0.065),P(w-0.02,zz-0.03,0.065),P(w-0.02,zz+0.03,0.065),P(w-0.16,zz+0.03,0.065)],'steel',0.3,0.03,N);   // the dogs
    faceO(out,[P(w-0.14,lerp(D.z0,D.z1,0.45)-0.10,0.065),P(w-0.09,lerp(D.z0,D.z1,0.45)-0.10,0.065),P(w-0.09,lerp(D.z0,D.z1,0.45)+0.10,0.065),P(w-0.14,lerp(D.z0,D.z1,0.45)+0.10,0.065)],'steel',0.6,0.03,N);   // the handle
    for(const zz of [D.z0+0.20,D.z1-0.20]) faceO(out,[P(-0.04,zz-0.07,0.065),P(0.10,zz-0.07,0.065),P(0.10,zz+0.07,0.065),P(-0.04,zz+0.07,0.065)],'iron',0.2,0.03,N);          // the hinges
    stampTags(out, from, out.length, D.lv, 'wall', { glas:'trim', steel:'trim', iron:'trim' }, false);
  }

  function stateOf(o){
    o=o||{};
    return { tow:clamp01(+o.tow||0), searchlight:+o.searchlight||0, door:clamp01(+(o.doorOpen!=null?o.doorOpen:o.door)||0) };
  }
  const _asm=new Map();
  function assemble(s){
    const key=[r3(s.tow),Math.round(((s.searchlight%360)+360)%360*10)/10].join('|');
    if(_asm.has(key)) return _asm.get(key);
    const dyn=[], SH=[];
    towFaces(s.tow, dyn);
    searchlightFaces(s.searchlight, dyn);
    // cast shade along the key: the cabin roof's and the bridge roof's on the deck round the house
    { const x=HXl+0.06, ya=HYa-0.06, clip=[-2.2,2.2,-L/2,BRK];
      SH.push({ v:[[-x,ya,HRZ],[x,ya,HRZ],[x,HYm,HRZ],[-x,HYm,HRZ]], z0:DECK, steps:1, near:0.30, clip });
      const xr=HXw+0.08;
      SH.push({ v:[[-xr,HYm,ROOFZ],[xr,HYm,ROOFZ],[xr,FYt+0.10,ROOFZ],[-xr,FYt+0.10,ROOFZ]], z0:DECK, steps:1, near:0.30, clip }); }
    const A={ F:F.concat(dyn), SH };
    _asm.set(key,A); if(_asm.size>64) _asm.delete(_asm.keys().next().value);
    return A;
  }
  // ---- no single pixels (the art rules): a painted pixel none of whose eight neighbours has its colour takes the
  //      colour most of its four neighbours share (left, right, up, down; the first wins a tie); one with no painted
  //      neighbour is dropped. Repeated until none is left (four passes at most). opts.tidy === false paints raw.
  function tidy(out){
    for(let pass=0; pass<12; pass++){
      const src=out; let n=0;   // in place: two lone neighbours must not trade colours for ever
      for(let y=0;y<H;y++) for(let x=0;x<W;x++){
        const i=y*W+x, c=src[i]; if(!c) continue;
        let alone=true;
        for(let dy=-1; dy<=1 && alone; dy++) for(let dx=-1; dx<=1; dx++){ if(!dx && !dy) continue;
          const xx=x+dx, yy=y+dy; if(xx<0||yy<0||xx>=W||yy>=H) continue; if(src[yy*W+xx]===c){ alone=false; break; } }
        if(!alone) continue;
        const nb=[]; if(x>0) nb.push(src[i-1]); if(x<W-1) nb.push(src[i+1]); if(y>0) nb.push(src[i-W]); if(y<H-1) nb.push(src[i+W]);
        let best=null, bn=0; for(const k of nb){ if(!k) continue; let m=0; for(const q of nb) if(q===k) m++; if(m>bn){ bn=m; best=k; } }
        out[i]=best; n++;
      }
      if(!n) break;
    }
    return out;
  }
  // ---- rasterizer (fleet recipe; yaw in the basis as on the RHIB) ----------------------------------
  function normal(a,b,c){
    const ux=b.xr-a.xr,uy=b.yr-a.yr,uz=b.zr-a.zr, vx=c.xr-a.xr,vy=c.yr-a.yr,vz=c.zr-a.zr;
    let nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
    const m=Math.hypot(nx,ny,nz)||1; return [nx/m,ny/m,nz/m];
  }
  function shadeOf(n, se, ce){ return n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2]; }
  function camBasis(opts){
    const dir=opts.dir||0, th=dir*Math.PI/4;
    const e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG;
    const roll=(opts.roll||0)*DEG, pitch=(opts.pitch||0)*DEG, yaw=(opts.yaw||0)*DEG;
    return { ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e),
      cr:Math.cos(roll), sr:Math.sin(roll), cq:Math.cos(pitch), sq:Math.sin(pitch),
      cw:Math.cos(yaw), sw:Math.sin(yaw), heave:(opts.heave||0) };
  }
  function projVert(x,y,z,B){
    const xw=x*B.cw - y*B.sw, yw=x*B.sw + y*B.cw;
    const x1=xw*B.cr+z*B.sr, z1=-xw*B.sr+z*B.cr;
    const y2=yw*B.cq - z1*B.sq, z2=yw*B.sq + z1*B.cq;
    const xr=x1*B.ct - y2*B.stt, yr=x1*B.stt + y2*B.ct, zr=z2;
    return { xr,yr,zr, sx:cx+xr*S, sy:cy-(yr*B.se+zr*B.ce)*S - B.heave, d:(yr*B.ce-zr*B.se) };
  }
  function _tris(rv, fn){
    for(let t=1;t+1<rv.length;t++){
      const a=rv[0], b=rv[t], c=rv[t+1];
      const minX=Math.max(0,Math.floor(Math.min(a.sx,b.sx,c.sx))), maxX=Math.min(W-1,Math.ceil(Math.max(a.sx,b.sx,c.sx)));
      const minY=Math.max(0,Math.floor(Math.min(a.sy,b.sy,c.sy))), maxY=Math.min(H-1,Math.ceil(Math.max(a.sy,b.sy,c.sy)));
      const area=(b.sx-a.sx)*(c.sy-a.sy)-(c.sx-a.sx)*(b.sy-a.sy);
      if(Math.abs(area)<1e-6) continue;
      for(let y=minY;y<=maxY;y++) for(let x=minX;x<=maxX;x++){
        const px=x+0.5, py=y+0.5;
        const w0=((b.sx-px)*(c.sy-py)-(c.sx-px)*(b.sy-py))/area;
        const w1=((c.sx-px)*(a.sy-py)-(a.sx-px)*(c.sy-py))/area;
        const w2=1-w0-w1;
        if(w0<-0.001||w1<-0.001||w2<-0.001) continue;
        fn(x, y, w0*a.d+w1*b.d+w2*c.d);
      }
    }
  }
  function _paint(faces, opts, doEdge, shadows){
    const B=camBasis(opts), N=W*H;
    const pal=palette(opts), MATS=opts.mats||pal.mats, RINDEX=opts.mats ? nlRindex(opts.mats, pal.rindex) : pal.rindex;
    const zbuf=new Float32Array(N).fill(Infinity), col=new Array(N).fill(null), dep=new Float32Array(N), tag=new Int8Array(N);
    for(const f of faces){
      const rv=f.v.map(p=>projVert(p[0],p[1],p[2],B));
      const n=normal(rv[0],rv[1],rv[2]);
      let sh=shadeOf(n,B.se,B.ce); if(sh<0 && ((f.b||0)<=-1)) sh=shadeOf([-n[0],-n[1],-n[2]],B.se,B.ce)*0.9;
      const fidx=sh*GAIN+BIAS+(f.b||0), M=MATS[f.mat]||MATS.deck;
      const base=Math.floor(fidx), frac=Math.max(0,Math.min(1,fidx-base)), dith=M.dith==null?1:M.dith;
      const db=f.db||0, ft=f.tag||0, ramp=M.ramp, rl=ramp.length-1, off=M.off;
      _tris(rv, (x,y,d)=>{
        const deff=d-db, i=y*W+x;
        if(deff<zbuf[i]){
          zbuf[i]=deff; dep[i]=d; tag[i]=ft;
          const thr = dith<=0 ? 0.5 : 0.5+(BAYER[x&3][y&3]-0.5)*dith;
          const idx=base+(frac>=thr?1:0)+off;
          col[i]=ramp[idx<0?0:idx>rl?rl:idx];
        }
      });
    }
    const out=col.slice();
    if(opts.onlyTag){ for(let i=0;i<N;i++) if(tag[i]!==opts.onlyTag){ out[i]=null; col[i]=null; } }
    if(doEdge){
      for(let y=0;y<H;y++) for(let x=0;x<W;x++){
        const i=y*W+x; if(!col[i]) continue;
        for(const [dx,dy] of [[1,0],[0,1]]){
          const nx=x+dx, ny=y+dy; if(nx>=W||ny>=H) continue;
          const j=ny*W+nx; if(!col[j]) continue;
          if(Math.abs(dep[i]-dep[j])>0.30){
            const far=dep[i]>dep[j]?i:j, e=RINDEX[col[far]];
            if(e && e.i>0) out[far]=e.r[Math.max(0,e.i-2)];
          }
        }
      }
    }
    // cast shade: the caster outline is dropped along the key onto its receiving plane (heading-aware,
    // poses ignored), clipped to a plan box; it darkens what lies at that plane or up to `near` above it
    const Lr=[LN[0], B.se*LN[1]-B.ce*LN[2], B.ce*LN[1]+B.se*LN[2]], kx=-Lr[0]/Lr[2], ky=-Lr[1]/Lr[2];
    for(const sq of (opts.onlyTag ? [] : (shadows||[]))){
      const cl=sq.clip, near=sq.near||0.06, steps=sq.steps||1;
      const rv=sq.v.map(p=>{ const h=p[2]-sq.z0, oxr=h*kx, oyr=h*ky;
        let x=p[0]+oxr*B.ct+oyr*B.stt, y=p[1]-oxr*B.stt+oyr*B.ct;
        if(cl){ x=Math.max(cl[0],Math.min(cl[1],x)); y=Math.max(cl[2],Math.min(cl[3],y)); }
        return projVert(x,y,sq.z0,B); });
      const hit=new Uint8Array(N);
      _tris(rv, (x,y,sd)=>{
        const i=y*W+x; if(hit[i] || !out[i] || tag[i]) return;
        if(dep[i] < sd-near || dep[i] > sd+0.45) return;
        hit[i]=1; const e=RINDEX[out[i]]; if(e && e.i>0) out[i]=e.r[Math.max(0,e.i-steps)];
      });
    }
    if(opts.outline===true || (opts.outline==null && KEYLINE_DEFAULT)){
      for(let y=0;y<H;y++) for(let x=0;x<W;x++){
        const i=y*W+x; if(out[i]) continue;
        for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){
          const nx=x+dx, ny=y+dy;
          if(nx>=0&&nx<W&&ny>=0&&ny<H&&col[ny*W+nx]){ out[i]=KEY; break; }
        }
      }
    }
    return opts.tidy===false ? out : tidy(out);
  }
  function _toRGBA(out){
    const rgba=new Uint8ClampedArray(W*H*4);
    for(let i=0;i<W*H;i++){
      const c=out[i]; if(!c){ rgba[i*4+3]=0; continue; }
      rgba[i*4]=parseInt(c.slice(1,3),16); rgba[i*4+1]=parseInt(c.slice(3,5),16);
      rgba[i*4+2]=parseInt(c.slice(5,7),16); rgba[i*4+3]=255;
    }
    return rgba;
  }
  const norm=(opts)=>(typeof opts==='number') ? {elev:opts} : (opts||{});
  function render(dir, opts){
    opts=norm(opts);
    const s=stateOf(opts), A=assemble(s);
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir}), true, A.SH));   // the leaves: doorFaces(t)
  }
  // layers: painted WITH the hull, then masked to their own pixels (2 the tow line, 3 the searchlight's head)
  function layer(tagN){ return function(dir, opts){
    opts=norm(opts);
    const s=stateOf(opts), A=assemble(s);
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir, onlyTag:tagN, tidy:false}), true));
  }; }
  const renderTowLine=layer(2), renderSearchlight=layer(3);

  // ---- screen anchors (cell pixels at a heading; pass the hull's rock pose in opts) --------------------------
  const _scr=(dir,opts,pts)=>{ const B=camBasis(Object.assign({}, norm(opts), {dir})); return pts.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return { x:p.sx, y:p.sy }; }); };
  function helmSeat(dir, opts){ return _scr(dir,opts,[HELM])[0]; }
  // nav lights: sidelights on the bridge's sides, the stern light on the taffrail, the masthead light, the beacon
  const NAV = { port:{ x:-(HXw+0.16), y:1.38, z:GZ1+0.20 }, star:{ x:HXw+0.16, y:1.38, z:GZ1+0.20 }, stern:{ x:0, y:-L/2+0.08, z:sheerU(0)+RAILH },
                mast:{ x:0, y:MAST.y-MAST.rake, z:MAST.zt+0.08 }, beacon:{ x:-0.42, y:MAST.y-MAST.rake*(MAST.tree-HRZ)/(MAST.zt-HRZ), z:MAST.tree+0.13 } };
  function navMounts(dir, opts){ const p=_scr(dir,opts,[NAV.port,NAV.star,NAV.stern,NAV.mast]); return { port:p[0], star:p[1], stern:p[2], mast:p[3] }; }
  function doorMount(dir, opts){
    opts=norm(opts); const t=clamp01(opts.doorOpen!=null?+opts.doorOpen:0), A=t*DOOR.maxDeg*DEG, w=DOOR.x1-DOOR.x0;
    const p=_scr(dir,opts,[{ x:(DOOR.x0+DOOR.x1)/2, y:HYa, z:DECK }, { x:DOOR.x0+w*Math.cos(A), y:HYa-w*Math.sin(A), z:DECK }]);
    return { x:p[0].x, y:p[0].y, lead:p[1], open:t, clear:t>=DOOR.clearAt };
  }
  function halfAtZ(y, z){ const u=Math.max(0,Math.min(1,(y+L/2)/L)), st=station(u); return lerp(st.wb,st.ws,fracAt(st,z)); }
  function sheerZ(y){ const st=station(Math.max(0,Math.min(1,(y+L/2)/L))); return st.kz+st.dep; }

  // ---- the hull layout's shared helpers (cruiserIsoRig.js, verbatim) --------------------------------
  const NL_FRAME = 'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  // the walker: radius = the largest collider of character rig 10.3's cast (deckboss, 0.23 m), so every
  // area fits every build; stepTol = v3's
  const NL_WALK = { radius:0.23, stepTol:0.34 };
  const NL_RULE = 'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. '+
    'Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; '+
    'cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';
  const q3=(v)=>Math.round(v*1000)/1000;
  const nlRect=(x0,y0,x1,y1)=>[[q3(x0),q3(y0)],[q3(x1),q3(y0)],[q3(x1),q3(y1)],[q3(x0),q3(y1)]];
  const nlGrow=(x0,y0,x1,y1,d)=>nlRect(x0-d,y0-d,x1+d,y1+d);
  const nlPt=(p)=>({ x:q3(p.x), y:q3(p.y), z:q3(p.z) });
  const nlV=(p)=>[q3(p[0]),q3(p[1]),q3(p[2])];
  function nlPip(pt, poly){ let c=false; for(let i=0,j=poly.length-1;i<poly.length;j=i++){ const a=poly[i], b=poly[j];
      if(((a[1]>pt[1])!==(b[1]>pt[1])) && (pt[0] < (b[0]-a[0])*(pt[1]-a[1])/((b[1]-a[1])||1e-12)+a[0])) c=!c; } return c; }
  function nlSegD(p,a,b){ const dx=b[0]-a[0], dy=b[1]-a[1], L2=dx*dx+dy*dy; let t=L2?((p[0]-a[0])*dx+(p[1]-a[1])*dy)/L2:0; t=Math.max(0,Math.min(1,t));
    return Math.hypot(p[0]-a[0]-t*dx, p[1]-a[1]-t*dy); }
  function nlPolyD(p, poly){ if(nlPip(p,poly)) return 0; let d=Infinity; for(let i=0;i<poly.length;i++) d=Math.min(d, nlSegD(p,poly[i],poly[(i+1)%poly.length])); return d; }
  // a symmetric area from a half-width profile: half(y) is the centre's largest |x| at y (already inset)
  function nlSide(half, y0, y1, n){ const R=[], Lt=[];
    for(let i=0;i<=n;i++){ const y=y0+(y1-y0)*i/n, w=Math.max(0.005, half(y)); R.push([q3(w),q3(y)]); Lt.unshift([q3(-w),q3(y)]); }
    return R.concat(Lt); }
  // the largest contiguous |x| from the centreline where ok(x, y) holds, in 5 mm steps (-1 if the centre fails)
  function nlHalfAt(ok, y){ if(!ok(0,y)) return -1; let x=0; while(x<4 && ok(x+0.005,y)) x+=0.005; return x; }
  // one scheme's paint table: MATS (name -> {ramp:[hex], off, dith}), its ramps deduplicated by content,
  // and M (name -> {ramp: index into ramps, off, dith}). roomMats names the room's materials.
  function nlMatsTable(scheme, MATS, roomMats){
    const ramps=[], at={}, M={};
    for(const k of Object.keys(MATS)){ const r=MATS[k].ramp, kk=r.join(',');
      if(at[kk]==null){ at[kk]=ramps.length; ramps.push(r.slice()); }
      M[k]={ ramp:at[kk], off:MATS[k].off||0 }; if(MATS[k].dith) M[k].dith=MATS[k].dith; }
    return { scheme, MATS, ramps, M, roomMats:(roomMats||[]).slice() };
  }
  const nlFaceCount=(faces)=>{ const o={}; for(const f of faces){ const k=Object.keys(LV).find(n=>LV[n]===f.lv)+'/'+Object.keys(RO).find(n=>RO[n]===f.ro); o[k]=(o[k]||0)+1; } return o; };
  // drop the vertices that lie within eps of the line through their neighbours (a straight run is one edge)
  function nlSimplify(poly, eps){ eps=eps==null?0.002:eps; const p=poly.slice(); let changed=true;
    while(changed && p.length>3){ changed=false;
      for(let i=0;i<p.length && p.length>3;i++){ const a=p[(i+p.length-1)%p.length], b=p[i], c=p[(i+1)%p.length];
        const dx=c[0]-a[0], dy=c[1]-a[1], l=Math.hypot(dx,dy);
        const d=l<1e-9 ? Math.hypot(b[0]-a[0],b[1]-a[1]) : Math.abs(dx*(b[1]-a[1])-dy*(b[0]-a[0]))/l;
        if(d<eps){ p.splice(i,1); changed=true; i--; } } }
    return p; }
  // a crowned or humped surface as walk areas of v3's two kinds: flat (z) or a ramp along x or y. The surface is cut
  // fore and aft into slices, and each slice athwartships into a centre cell and cells either side of it (mirrored to
  // port), each as wide as its best kind (flat, ramp x, ramp y) holds zAt within tol. A slice grows forward while it
  // needs no more than K cells a side; K from 1 to 4 is tried and the fewest pieces kept. zAt(x, y) is symmetric in x;
  // halfAt(y) is the centre's largest |x| at y (already inset by the walker). Ids <id>_<slice><c | s<k> | p<k>>.
  function nlSurfaceAreas(id, cut, zAt, halfAt, y0, y1, tol){
    tol=tol==null?0.02:tol;
    // zAt cached on a 0.01 m lattice over the surface's box (bilinear between its nodes)
    let W0=0; for(let y=y0; y<=y1+1e-9; y+=0.01) W0=Math.max(W0, halfAt(Math.min(y,y1)));
    const CX=Math.ceil(W0/0.01)+2, CY=Math.ceil((y1-y0)/0.01)+2, Zc=new Float64Array((CX+1)*(CY+1));
    for(let j=0;j<=CY;j++) for(let i=0;i<=CX;i++) Zc[j*(CX+1)+i]=zAt(i*0.01, Math.min(y1, y0+j*0.01));
    const Z=(x,y)=>{ const fx=Math.min(CX-1e-9,Math.abs(x)/0.01), fy=Math.max(0,Math.min(CY-1e-9,(y-y0)/0.01)), i=Math.floor(fx), j=Math.floor(fy), tx=fx-i, ty=fy-j, k=j*(CX+1)+i;
      return (Zc[k]*(1-tx)+Zc[k+1]*tx)*(1-ty)+(Zc[k+CX+1]*(1-tx)+Zc[k+CX+2]*tx)*ty; };
    // the best kind for the cell [xa, xb] x [ya, yb] clipped to |x| <= halfAt(y): { err, z } or { err, ramp }
    function fitCell(xa, xb, ya, yb){
      const ny=Math.max(2,Math.ceil((yb-ya)/0.04)+1), nx=Math.max(2,Math.ceil((xb-xa)/0.04)+1), P=[];
      for(let j=0;j<ny;j++){ const y=ya+(yb-ya)*j/(ny-1), h=halfAt(y), lo=Math.max(xa,-h), hi=Math.min(xb,h); if(hi<=lo+1e-6) continue;
        for(let i=0;i<nx;i++){ const x=lo+(hi-lo)*i/(nx-1); P.push([x,y,Z(x,y)]); } }
      if(!P.length) return null;
      let lo=Infinity, hi=-Infinity; for(const p of P){ lo=Math.min(lo,p[2]); hi=Math.max(hi,p[2]); }
      let best={ err:(hi-lo)/2, z:(hi+lo)/2 };
      for(const ax of [0,1]){ const a0=ax?ya:xa, a1=ax?yb:xb; if(a1-a0<1e-6) continue;
        let n=0, st=0, sz=0, stt=0, stz=0; for(const p of P){ const t=(p[ax]-a0)/(a1-a0); n++; st+=t; sz+=p[2]; stt+=t*t; stz+=t*p[2]; }
        const den=n*stt-st*st; if(Math.abs(den)<1e-12) continue;
        const q=(n*stz-st*sz)/den; let c=(sz-q*st)/n, rlo=Infinity, rhi=-Infinity;
        for(const p of P){ const r=p[2]-(c+q*(p[ax]-a0)/(a1-a0)); rlo=Math.min(rlo,r); rhi=Math.max(rhi,r); }
        c+=(rlo+rhi)/2; const err=(rhi-rlo)/2;
        if(err<best.err-1e-9) best={ err, ramp:{ axis:ax?'y':'x', a0, a1, z0:c, z1:c+q } }; }
      return best;
    }
    // the widest cell from xa (to at most xEnd) that fits, by bisection on 0.02 m steps (the narrowest is one step)
    function widest(xa, xEnd, ya, yb, centred){
      const fit=(xb)=>centred ? fitCell(-xb, xb, ya, yb) : fitCell(xa, xb, ya, yb);
      const ok=(xb)=>{ const f=fit(xb); return !!(f && f.err<=tol-0.0015); };   // 1.5 mm kept back for the rounding to mm
      const n=Math.max(1, Math.ceil((xEnd-xa)/0.02-1e-9)), at=(k)=>k>=n ? xEnd : xa+k*0.02;
      if(ok(at(n))) return { xb:xEnd, f:fit(xEnd) };
      let lo=0, hi=n; while(hi-lo>1){ const m=(lo+hi)>>1; if(ok(at(m))) lo=m; else hi=m; }
      const xb=at(Math.max(1,lo)); return { xb, f:fit(xb) };
    }
    function tileSlice(ya, yb){
      let wmax=0; for(let k=0;k<=8;k++) wmax=Math.max(wmax, halfAt(ya+(yb-ya)*k/8));
      const c=widest(0, wmax, ya, yb, true), cells=[{ xa:-c.xb, xb:c.xb, f:c.f, centre:true }];
      let xa=c.xb; while(xa<wmax-0.005){ const w=widest(xa, wmax, ya, yb, false); cells.push({ xa, xb:w.xb, f:w.f }); xa=w.xb; }
      return cells;
    }
    function plan(K){
      const slices=[]; let ya=y0;
      while(ya<y1-0.005){
        const n=Math.max(1, Math.ceil((y1-ya)/0.02-1e-9)), at=(k)=>k>=n ? y1 : ya+k*0.02;
        const fits=(k)=>{ const t=tileSlice(ya, at(k)); return t.length-1<=K ? t : null; };
        let t=fits(n), yb=y1;
        if(!t){ let lo=0, hi=n; while(hi-lo>1){ const m=(lo+hi)>>1; if(fits(m)) lo=m; else hi=m; } yb=at(Math.max(1,lo)); t=tileSlice(ya, yb); }
        slices.push({ ya, yb, cells:t }); ya=yb;
      }
      return slices;
    }
    let best=null; for(let K=1;K<=4;K++){ const p=plan(K), n=p.reduce((a,sl)=>a+2*sl.cells.length-1,0); if(!best || n<best.n) best={ p, n, K }; }
    // the pieces' outlines and kinds (each side cell mirrored to port)
    const areas=[];
    const kind=(f, mirror)=>{ if(f.z!=null) return { z:q3(f.z) }; const r=f.ramp;
      if(r.axis==='y' || !mirror) return { ramp:{ axis:r.axis, a0:q3(r.a0), a1:q3(r.a1), z0:q3(r.z0), z1:q3(r.z1) } };
      return { ramp:{ axis:'x', a0:q3(-r.a1), a1:q3(-r.a0), z0:q3(r.z1), z1:q3(r.z0) } }; };
    best.p.forEach((sl, si)=>{
      const m=Math.max(2, Math.round((sl.yb-sl.ya)/0.05)), ys=[]; for(let k=0;k<=m;k++) ys.push(sl.ya+(sl.yb-sl.ya)*k/m);
      sl.cells.forEach((c, k)=>{
        // the cell's outline: its outer edge follows halfAt where that is inside xb; rows where halfAt <= xa drop out
        const live=ys.filter(y=>Math.min(c.xb, halfAt(y))>(c.centre?0.005:c.xa+0.005)); if(live.length<2) return;
        const R=live.map(y=>[q3(Math.min(c.xb, halfAt(y))), q3(y)]);
        if(c.centre){ areas.push(Object.assign({ id:id+'_'+(si+1)+'c', cut }, kind(c.f,false), { poly:nlSimplify(R.concat(R.map(p=>[-p[0],p[1]]).reverse())), holes:[] })); return; }
        const poly=nlSimplify([[q3(c.xa), q3(live[live.length-1])],[q3(c.xa), q3(live[0])]].concat(R));
        areas.push(Object.assign({ id:id+'_'+(si+1)+'s'+k, cut }, kind(c.f,false), { poly, holes:[] }));
        areas.push(Object.assign({ id:id+'_'+(si+1)+'p'+k, cut }, kind(c.f,true), { poly:poly.map(p=>[-p[0],p[1]]).reverse(), holes:[] }));
      });
    });
    // the error measured again on the pieces as written (rounded), against zAt itself, every 0.02 m inside each
    let worst=0; for(const a of areas){ let x0=Infinity,x1=-Infinity,ya=Infinity,yb=-Infinity; for(const [x,y] of a.poly){ x0=Math.min(x0,x); x1=Math.max(x1,x); ya=Math.min(ya,y); yb=Math.max(yb,y); }
      for(let y=ya; y<=yb+1e-9; y+=0.02) for(let x=x0; x<=x1+1e-9; x+=0.02){ if(!nlPip([x,y],a.poly)) continue;
        worst=Math.max(worst, Math.abs(nlAreaZ(a,x,y)-zAt(x,y))); } }
    return { areas, worst:q3(worst), slices:best.p.length, K:best.K };
  }
  // the cut as the engine's gate draws it (ADR 0048 §6.4, the lift-set form), for review pictures: standing under cut
  // key `key`, the levels in gate[key] lift whole and its level:role entries lift that role (an untagged face counts
  // as every role); the room of the level cutaway.shows[key] names is drawn, its front faces only (the engine's lvl.z
  // test: near walls culled, far walls kept), moved forward by the hull's bounding diameter as the interior bake does
  // (BoatInteriorGeometryExtractor: her own db kept on top). Everything else is painted exactly as render() paints it;
  // the paints are matsFor's table (the hull's, and the room's appended), which the painter takes as opts.mats.
  function renderCut(dir, key, opts){
    opts=norm(opts);
    const C=geometry().cutaway;
    if(!C.gate || !Object.prototype.hasOwnProperty.call(C.gate, key)) throw new Error('renderCut: no cut key '+key);
    const whole=new Set(), roles=new Map();
    for(const e of C.gate[key]){ const k=e.indexOf(':');
      if(k<0){ whole.add(LV[e]); continue; }
      const l=LV[e.slice(0,k)]; if(!roles.has(l)) roles.set(l, new Set()); roles.get(l).add(RO[e.slice(k+1)]); }
    const lifted=(f)=>whole.has(f.lv) || (roles.has(f.lv) && (f.ro==null || roles.get(f.lv).has(f.ro)));
    const s=stateOf(opts), A=assemble(s, typeof graphicOf==='function' ? graphicOf(opts) : undefined);
    const ext=A.F.concat(doorFaces(s.door!=null ? s.door : (+opts.doorOpen||0))).filter(f=>!lifted(f)), room=[];
    const shown=C.shows && C.shows[key]!=null ? LV[C.shows[key]] : null;
    if(shown!=null){
      const B=camBasis(Object.assign({}, opts, { dir }));
      let x0=Infinity, y0=Infinity, z0=Infinity, x1=-Infinity, y1=-Infinity, z1=-Infinity;
      for(const f of A.F) for(const p of f.v){ if(p[0]<x0)x0=p[0]; if(p[0]>x1)x1=p[0]; if(p[1]<y0)y0=p[1]; if(p[1]>y1)y1=p[1]; if(p[2]<z0)z0=p[2]; if(p[2]>z1)z1=p[2]; }
      const shift=Math.hypot(x1-x0, y1-y0, z1-z0);
      for(const f of interiorFaces()){ if(f.lv!==shown) continue;
        const rv=f.v.map(p=>projVert(p[0],p[1],p[2],B)); let ny=0, nz=0;
        for(let i=0;i<rv.length;i++){ const a=rv[i], b=rv[(i+1)%rv.length]; ny+=(a.zr-b.zr)*(a.xr+b.xr); nz+=(a.xr-b.xr)*(a.yr+b.yr); }
        if(-ny*B.ce+nz*B.se<0) continue;   // turned away from the camera
        room.push(Object.assign({}, f, { db:(f.db||0)+shift })); }
    }
    return _toRGBA(_paint(ext.concat(room), Object.assign({}, opts, { dir, mats:matsFor(opts).MATS }), true, A.SH||[]));
  }
  // a colour -> { r, i } index over a mats table, the palette's own first (the painter's edge and shade steps read it)
  function nlRindex(mats, base){ const rx=Object.assign({}, base);
    for(const k of Object.keys(mats)) mats[k].ramp.forEach((c,i)=>{ if(!rx[c]) rx[c]={ r:mats[k].ramp, i }; });
    return rx; }
  // house.levels and house.decks (ADR 0048 §8 B) from geometry().levels: levels names the cabin's levels (kind hard),
  // as v3's walk does; decks gives every level's sole and ceiling as geometry() has them (ceilZ = its ceil; ceilLowZ
  // where the lid's lowest point over the sole differs from it; open: true where the level is sky)
  function nlHouseDecks(levels){
    const decks={};
    for(const l of levels){ const d={ deck:l.deck, kind:l.kind, soleZ:l.sole, ceilZ:l.ceil };
      if(l.kind==='open') d.open=true;
      if(l.ceil!=null && l.ceilingZ!=null && Math.abs(l.ceilingZ-l.ceil)>0.0005) d.ceilLowZ=l.ceilingZ;
      decks[l.id]=d; }
    return { levels:levels.filter(l=>l.kind==='hard').map(l=>l.id), decks };
  }
  // an area's z at (x, y): flat, or its ramp (held beyond a0 / a1)
  function nlAreaZ(a, x, y){ if(a.z!=null) return a.z; const r=a.ramp, v=r.axis==='x'?x:y, t=Math.max(0,Math.min(1,(v-r.a0)/(r.a1-r.a0))); return r.z0+(r.z1-r.z0)*t; }

  // ==================================================================================================
  // THE ROOMS: two, in one dir-free mesh (interiorFaces). Every face is turned to the side it is seen
  // from (the engine culls back faces and draws a room front-facing only), tagged with its level, it:true.
  //   house   the survivors' cabin, behind the after-deck door: a bench down each side, blankets, the
  //           first-aid locker, one step up through the archway to the bridge
  //   bridge  the enclosed bridge: the console and the wheel, the helm chair, a settee for two to port
  // ==================================================================================================
  const RM_RAMPS = {                                       // the fleet's room ramps (sideDraggerIsoRig.js), value for value
    join:   ['#2e2016','#4a3423','#6a4c30','#8a6840','#a98656','#c4a474'],     // varnished joinery
    lino:   ['#22302c','#30423c','#42574f','#577067','#6f887e'],               // green deck lino
    linen:  ['#7f7c72','#a09c90','#bfbbad','#d9d5c6','#eeebe0'],               // pillows, the stretcher, charts
    blanket:['#3f1a1c','#5e2626','#7f3430','#9c4a3e','#b96a58'],               // grey-red wool blankets, cushions
    stone:  ['#33373a','#4d5356','#6b7275','#8d9496','#b0b6b7'],               // instrument tops
    cavity: ['#07090a','#0d1012','#14181b','#1b2024'],                         // kneeholes
  };
  const RM_MATS = ['rm_join','rm_lino','rm_linen','rm_blanket','rm_stone','rm_cavity'];
  const _rmMats = { rm_join:{ ramp:RM_RAMPS.join, off:0, dith:0 },       rm_lino:{ ramp:RM_RAMPS.lino, off:0, dith:0 },
                    rm_linen:{ ramp:RM_RAMPS.linen, off:0, dith:0 },     rm_blanket:{ ramp:RM_RAMPS.blanket, off:0, dith:0 },
                    rm_stone:{ ramp:RM_RAMPS.stone, off:0, dith:0 },     rm_cavity:{ ramp:RM_RAMPS.cavity, off:0, dith:0 } };
  const RM_WT = 0.08;                                     // lining thickness: the rooms stand this far inside the plating
  const HS = { x:HXl-RM_WT, y0:HYa+RM_WT, y1:HYm-RM_WT, z0:HS_F, zt:HZ1l-0.06 };
  const BR = { x:HXw-RM_WT, y0:HYm+RM_WT, z0:BR_F, zt:WZ1-0.06, yF:(z)=>yFront(z)-RM_WT, sill:BR_F+0.90 };
  const CBENCH = { x:0.70, y0:-3.00, y1:-1.05, h:0.42 };  // the cabin's benches: one down each side
  // a five-faced box (no underside), every face turned out
  const rbox=(o,x0,x1,y0,y1,z0,z1,mat,bT,bS)=>{ const s=bS==null?0:bS;
    pZ(o,1,z1,x0,x1,y0,y1,mat,bT==null?0.4:bT); pY(o,-1,y0,x0,x1,z0,z1,mat,s-0.3); pY(o,1,y1,x0,x1,z0,z1,mat,s+0.1);
    pX(o,-1,x0,y0,y1,z0,z1,mat,s-0.1); pX(o,1,x1,y0,y1,z0,z1,mat,s-0.5); };
  const rtube=(o,A,B,rad,mat,b)=>{ for(const f of tube(A,B,rad,mat,b)) o.push(f); };
  // a wall in two bands: a joinery dado, painted lining over it
  const wallX=(o,side,x,ya,yb,z0,zt,zd)=>{ pX(o,side,x,ya,yb,z0,zd,'rm_join',-0.2); pX(o,side,x,ya,yb,zd,zt,'cream',0); };
  const wallY=(o,dir,y,xa,xb,z0,zt,zd)=>{ if(zd>z0) pY(o,dir,y,xa,xb,z0,Math.min(zd,zt),'rm_join',-0.3); if(zt>zd) pY(o,dir,y,xa,xb,Math.max(zd,z0),zt,'cream',-0.1); };
  // the wheel, standing in the console: a rim on three spokes, raked top-aft; drawn both sides
  function rmWheel(o){
    const Wg=WHEEL_GEO, r=Wg.rake*DEG, e2=[0,Math.sin(r),Math.cos(r)], ax=[0,-Math.cos(r),Math.sin(r)], Hc=[WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z];
    const P=(u,v,d)=>[Hc[0]+u+ax[0]*d, Hc[1]+e2[1]*v+ax[1]*d, Hc[2]+e2[2]*v+ax[2]*d], nA=ax, nF=[-ax[0],-ax[1],-ax[2]];
    for(let k=0;k<Wg.seg;k++){ const a0=2*Math.PI*k/Wg.seg, a1=2*Math.PI*(k+1)/Wg.seg, c0=Math.cos(a0), s0=Math.sin(a0), c1=Math.cos(a1), s1=Math.sin(a1);
      for(const [d,n] of [[0.015,nA],[-0.015,nF]])
        faceO(o,[P(Wg.rimIn*c0,Wg.rimIn*s0,d),P(Wg.rad*c0,Wg.rad*s0,d),P(Wg.rad*c1,Wg.rad*s1,d),P(Wg.rimIn*c1,Wg.rimIn*s1,d)],'rm_join',k%2?0.9:0.5,0.03,n); }
    for(const deg of Wg.spokes){ const a=deg*DEG, c=Math.cos(a), s=Math.sin(a), w=0.014;
      for(const [d,n] of [[0.012,nA],[-0.012,nF]])
        faceO(o,[P(Wg.hubR*c+w*s,Wg.hubR*s-w*c,d),P(Wg.rimIn*c+w*s,Wg.rimIn*s-w*c,d),P(Wg.rimIn*c-w*s,Wg.rimIn*s+w*c,d),P(Wg.hubR*c-w*s,Wg.hubR*s+w*c,d)],'steel',0.4,0.03,n); }
    for(const [d,n] of [[0.02,nA],[-0.02,nF]]) faceO(o,ngon(8,Wg.hubR,(u,v)=>P(u,v,d)),'steel',0.8,0.03,n);
    rtube(o,P(0,0,0),P(0,0,-0.36),0.03,'steel',-0.2);     // the column, forward into the console
  }
  let _room=null, _wheel=null;
  function buildRooms(){
    const all=[], put=(arr,lv,ro)=>{ stampTags(arr,0,arr.length,lv,ro,null,true); for(const f of arr){ if(f.db==null) f.db=0; all.push(f); } };

    // ---------------- house: the survivors' cabin ----------------------------------------------------------
    (function(){ const R=HS, D=DOOR, A=ARCH, U=ST_UP, B=CBENCH, fl=[], wl=[], ft=[], z0=R.z0, zd=z0+0.95;
      pZ(fl,1,z0,-R.x,R.x,R.y0,R.y1,'rm_lino',0);
      wallX(wl,1,-R.x,R.y0,R.y1,z0,R.zt,zd); wallX(wl,-1,R.x,R.y0,R.y1,z0,R.zt,zd);
      wallY(wl,1,R.y0,-R.x,D.x0,z0,R.zt,zd); wallY(wl,1,R.y0,D.x1,R.x,z0,R.zt,zd); wallY(wl,1,R.y0,D.x0,D.x1,D.z1,R.zt,zd);
      // the forward bulkhead, round the archway to the bridge; the riser under the bridge's sole
      wallY(wl,-1,R.y1,-R.x,A.x0,z0,R.zt,zd); wallY(wl,-1,R.y1,A.x1,R.x,z0,R.zt,zd); pY(wl,-1,R.y1,A.x0,A.x1,A.z1,R.zt,'cream',-0.1);
      pY(wl,-1,R.y1,A.x0,A.x1,z0,BR_F,'rm_join',-0.6);
      for(const side of [-1,1]) for(const y of HPORT_Y){                                                      // the ports, from inside
        faceO(wl,ngon(8,HPORT_R+0.06,(a,b)=>[side*(R.x-0.006),y+a,HPORT_Z+b]),'steel',-0.2,0.01,[-side,0,0]);
        faceO(wl,ngon(8,HPORT_R-0.02,(a,b)=>[side*(R.x-0.012),y+a,HPORT_Z+b]),'glas',1.2,0.02,[-side,0,0]); }
      // the step up to the bridge: one tread before the archway
      rbox(ft,U.x0,U.x1,U.stepY,R.y1,z0,z0+(BR_F-z0)/2,'rm_join',0.5,0);
      // a bench down each side: joinery, a cushion, a backrest; blankets folded on the port one, the stretcher on the starboard one
      for(const s of [-1,1]){ const xa=s>0?B.x:-R.x, xb=s>0?R.x:-B.x, zs=z0+B.h;
        rbox(ft,xa,xb,B.y0,B.y1,z0,zs,'rm_join',0,-0.1);
        pZ(ft,1,zs+0.006,xa+0.03,xb-0.03,B.y0+0.03,B.y1-0.03,'rm_blanket',0.3);
        pX(ft,-s,s*(R.x-0.03),B.y0+0.03,B.y1-0.03,zs,zs+0.42,'rm_blanket',-0.3); }
      for(const [y,m] of [[-2.70,'rm_blanket'],[-2.28,'rm_linen']]) rbox(ft,-R.x+0.08,-B.x-0.08,y-0.17,y+0.17,z0+B.h,z0+B.h+0.16,m,m==='rm_linen'?0.8:1.2,0.2);
      rbox(ft,B.x+0.07,R.x-0.07,-2.85,-1.25,z0+B.h,z0+B.h+0.07,'rm_linen',0.6,0);                              // the stretcher
      rbox(ft,B.x+0.07,R.x-0.07,-1.62,-1.25,z0+B.h+0.07,z0+B.h+0.13,'rm_blanket',1.0,0.2);
      // the first-aid locker on the aft wall to starboard, an extinguisher beside it; the overhead grab rail
      rbox(ft,0.42,1.00,R.y0,R.y0+0.24,z0,z0+1.75,'cream',0.3,-0.1);
      pY(ft,1,R.y0+0.244,0.56,0.86,z0+1.10,z0+1.50,'safe',0.2,0.01);
      rbox(ft,0.12,0.26,R.y0,R.y0+0.13,z0+0.90,z0+1.40,'safe',0.6,0.2);
      rtube(ft,[0,R.y0+0.35,R.zt-0.14],[0,R.y1-0.30,R.zt-0.14],0.03,'steel',0.3);
      put(fl,'house','floor'); put(wl,'house','lining'); put(ft,'house','fit');
    })();

    // ---------------- bridge: the enclosed bridge ----------------------------------------------------------
    (function(){ const R=BR, A=ARCH, fl=[], wl=[], ft=[], wh=[], z0=R.z0, zt=R.zt, zs=R.sill, yf0=R.yF(z0);
      pZ(fl,1,z0,-R.x,R.x,R.y0,yf0,'rm_lino',0.1);
      pZ(fl,1,z0,A.x0,A.x1,HS.y1,R.y0,'rm_lino',0.1);                                                          // the sill through the archway
      // the walls: joinery to the sill, painted over it; plumb sides, the front raking aft with the glass
      for(const side of [-1,1]) for(const [za,zb,m,b] of [[z0,zs,'rm_join',-0.2],[zs,zt,'cream',0]])
        faceO(wl,[[side*R.x,R.y0,za],[side*R.x,R.yF(za),za],[side*R.x,R.yF(zb),zb],[side*R.x,R.y0,zb]],m,b,0,[-side,0,0]);
      for(const [za,zb,m,b] of [[z0,zs,'rm_join',-0.3],[zs,zt,'cream',-0.1]])
        faceO(wl,[[-R.x,R.yF(za),za],[R.x,R.yF(za),za],[R.x,R.yF(zb),zb],[-R.x,R.yF(zb),zb]],m,b,0,[0,-1,-0.17]);
      for(const [za,zb,m,b] of [[z0,zs,'rm_join',-0.3],[zs,zt,'cream',-0.1]]){                              // the aft bulkhead, either side of the archway and over it
        pY(wl,1,R.y0,-R.x,A.x0,za,zb,m,b); pY(wl,1,R.y0,A.x1,R.x,za,zb,m,b); }
      pY(wl,1,R.y0,A.x0,A.x1,A.z1,zt,'cream',-0.1);
      pX(wl,1,A.x0,HS.y1,R.y0,z0,A.z1,'cream',-0.3); pX(wl,-1,A.x1,HS.y1,R.y0,z0,A.z1,'cream',-0.3); pZ(wl,-1,A.z1,A.x0,A.x1,HS.y1,R.y0,'cream',-1.2);   // the archway's reveals
      // the glass, from inside
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE) pX(wl,-side,side*(R.x-0.012),ya,yb,GZ0,GZ1,'glas',1.4,0.02);
      for(const [xa,xb] of W_FRONT)
        faceO(wl,[[xa,R.yF(GZ0)-0.012,GZ0],[xb,R.yF(GZ0)-0.012,GZ0],[xb,R.yF(GZ1)-0.012,GZ1],[xa,R.yF(GZ1)-0.012,GZ1]],'glas',1.6,0.02,[0,-1,-0.17]);
      // the console across the front: three bays, the helmsman's the middle one with his knees under it
      const zc=z0+0.95, yc=CONSOLE_Y, yb=R.yF(zc)-0.02, hx=WHEEL_HUB.x;
      rbox(ft,-R.x+0.04,hx-0.34,yc,yb,z0,zc,'rm_join',0.2,0); rbox(ft,hx+0.34,R.x-0.04,yc,yb,z0,zc,'rm_join',0.2,0);
      rbox(ft,hx-0.34,hx+0.34,yc+0.14,yb,z0,zc,'rm_join',0.2,0); pY(ft,-1,yc+0.138,hx-0.30,hx+0.30,z0+0.04,z0+0.62,'rm_cavity',0.6);
      pZ(ft,1,zc+0.004,-R.x+0.06,R.x-0.06,yc+0.16,yb-0.01,'rm_stone',-0.6);                                     // the instrument top
      rbox(ft,-0.92,-0.44,yc+0.18,yc+0.44,zc,zc+0.28,'iron',0.6,0.5); pY(ft,-1,yc+0.176,-0.87,-0.49,zc+0.04,zc+0.25,'glas',1.8,0.01);   // the radar
      faceO(ft,ngon(8,0.15,(a,b)=>[-0.68+a*0.9,yc+0.172,zc+0.145+b*0.6]),'glas',2.6,0.02,[0,-1,0]);
      for(const f of cyl([hx,yc+0.36,zc],[hx,yc+0.36,zc+0.15],0.11,8,'steel',0.2,0,1,0.08,1.2)) ft.push(f);     // the compass
      rbox(ft,0.72,0.96,yc+0.20,yc+0.40,zc,zc+0.07,'steel',0.4,0); for(const x of [0.78,0.90]){ rtube(ft,[x,yc+0.30,zc+0.07],[x,yc+0.22,zc+0.26],0.02,'steel',0.3); rbox(ft,x-0.035,x+0.035,yc+0.18,yc+0.25,zc+0.24,zc+0.31,'safe',0.6,0); }   // the engine levers
      rbox(ft,-0.36,-0.08,yc+0.22,yc+0.42,zc,zc+0.20,'iron',0.6,0.5); pY(ft,-1,yc+0.216,-0.33,-0.11,zc+0.04,zc+0.17,'safe',0.8,0.01);   // the radio
      rmWheel(wh);
      // the helm chair on its pedestal
      const hs=HELM;
      rbox(ft,hs.x-0.06,hs.x+0.06,hs.y-0.02,hs.y+0.10,z0,hs.z-0.08,'steel',0,-0.2);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.22,hs.y+0.22,hs.z-0.09,hs.z,'rm_blanket',0.5,0);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.30,hs.y-0.22,hs.z-0.09,hs.z+0.55,'rm_blanket',0.5,0.2);
      for(const s of [-1,1]) rbox(ft,hs.x+s*0.27-0.03,hs.x+s*0.27+0.03,hs.y-0.26,hs.y+0.14,hs.z+0.16,hs.z+0.21,'iron',0.6,0);
      // the two sitting places: a settee on the port side, the chart on a board over its forward end
      { const Bn=BENCH, zb=z0+0.45;
        rbox(ft,-R.x,Bn.x1,Bn.y0,Bn.y1,z0,zb,'rm_join',0,-0.1);
        for(const [ya,yb2] of [[Bn.y0+0.03,(Bn.y0+Bn.y1)/2-0.02],[(Bn.y0+Bn.y1)/2+0.02,Bn.y1-0.03]]) pZ(ft,1,zb+0.006,-R.x+0.03,Bn.x1-0.03,ya,yb2,'rm_blanket',0.3);
        pX(ft,1,-R.x+0.03,Bn.y0+0.03,Bn.y1-0.03,zb,zb+0.40,'rm_blanket',-0.3); }
      // on the aft bulkhead to starboard: the chart board, the extinguisher under it
      rbox(ft,0.52,0.98,R.y0,R.y0+0.06,z0+0.95,z0+1.45,'rm_join',0.5,0.2); pY(ft,1,R.y0+0.064,0.56,0.94,z0+1.00,z0+1.40,'rm_linen',0.4,0.01);
      rbox(ft,0.62,0.76,R.y0,R.y0+0.13,z0+0.20,z0+0.68,'safe',0.6,0.2);
      put(fl,'bridge','floor'); put(wl,'bridge','lining'); put(ft,'bridge','fit'); put(wh,'bridge','fit'); _wheel=wh;
    })();
    return all;
  }
  function interiorFaces(){ if(!_room) _room=buildRooms(); return _room; }

  // ---- the new layout's reads ----------------------------------------------------------------------------
  function faceList(state){ const o=state && typeof state==='object' ? state : {}; return assemble(stateOf(o)).F; }
  const PART_TAGS = { tow_line:2, searchlight:3 };
  function partFaces(id, state){
    if(id==='door' || id==='doors') return doorFaces(state);
    if(id==='wheel'){ interiorFaces(); return _wheel; }
    const tag=PART_TAGS[id]; return tag ? faceList(state).filter(f=>f.tag===tag) : [];
  }
  // the leaf: the cabin door's, shut at t 0, swung aft through maxDeg at t 1. t is a number, or a state with doorOpen (or door).
  function doorFaces(t){
    if(t && typeof t==='object') t=t.doorOpen!=null ? t.doorOpen : t.door;
    const out=[]; for(const D of LEAVES) leafFaces(D, clamp01(+t||0), out);
    return out;
  }
  function matsFor(id){
    const pal=palette(id && typeof id==='object' ? id : { scheme:id });
    return nlMatsTable(pal.id, Object.assign({}, pal.mats, _rmMats), RM_MATS);
  }
  // how far a room's vertex stands outside the superstructure: the cabin under its roof, the bridge under its raked
  // front and its roof. 0 inside either.
  function rmExcess(p){
    const x=Math.abs(p[0]), y=p[1], z=p[2];
    const house=Math.max(x-HXl, HYa-y, y-HYm, DECK-z, z-HRZ);
    const bridge=Math.max(x-HXw, HYm-y, y-yFront(z), DECK-z, z-ROOFZ);
    return Math.max(0, Math.min(house, bridge));
  }
  function fitCheck(tol){
    tol=tol==null?0.01:tol; let worst=0, at=null, outside=0, nv=0; const faces=interiorFaces();
    for(const f of faces) for(const p of f.v){ nv++; const e=rmExcess(p); if(e>tol) outside++; if(e>worst){ worst=e; at=[q3(p[0]),q3(p[1]),q3(p[2])]; } }
    return { tol, faces:faces.length, vertices:nv, outside, worst:q3(worst), worstAt:at };
  }

  const RIG_FILE='lifeboatIsoRig.js', EXPORT_SYMBOL='LifeboatIso', HULL_ID='coast_guard_lifeboat', HULL_LABEL='Rescue Lifeboat · 14.6 m';
  // a door as the walk publishes it: clear when the walker, at the doorway's far limit, passes the leaf's free edge
  function doorSpec(D, note){
    const R=NL_WALK.radius, Hn=leafHinge(D), w=D.x1-D.x0, sw=w+0.04;
    const clearAt=q3(Math.acos(Math.max(-1,Math.min(1,(w-2*R)/sw)))/DEG/D.maxDeg);
    const keepClear=[[q3(Hn.x),q3(Hn.y)]]; for(let k=0;k<=8;k++){ const a=k/8*D.maxDeg*DEG; keepClear.push([q3(Hn.x+Hn.sg*sw*Math.cos(a)), q3(Hn.y-sw*Math.sin(a))]); }
    return { id:D.id, kind:'hinge', face:'aft', y:D.y, x0:D.x0, x1:D.x1, z0:q3(D.z0), z1:D.z1, sillZ:D.sillZ,
      hinge:{ x:Hn.x, y:q3(Hn.y), z0:q3(D.z0), z1:D.z1, side:D.hinge }, maxDeg:D.maxDeg, swings:'aft', opensTo:'aft',
      clearAt, keepClear, leaf:'doorFaces(t)', lv:D.lv, ro:'wall', clear:{ width:q3(w), height:q3(D.z1-D.sillZ) }, note };
  }
  const DOOR_SPECS = [
    doorSpec(DOOR, 'the survivors’ cabin door, in its aft wall on the after deck, to port of the ladder: weather-tight aluminium, hinged on its port jamb, swinging aft. '+
      'Shut until opened; E opens it. A '+q3(DOOR.z0-DOOR.sillZ)+' m coaming under it. keepClear is the swept arc: the leaf’s collider. The bridge is reached through the cabin, by the open archway in the bulkhead (no leaf).'),
  ];
  DOOR.clearAt = DOOR_SPECS[0].clearAt;

  function geometry(){
    const W_=WHEEL_GEO, r=W_.rake*DEG;
    return {
      schema:'hidden-harbours/hull-geometry@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, units:'metres', frame:NL_FRAME,
      ids:Object.assign({}, LV), roles:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:[
        { id:'main_deck', deck:'deck', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the main deck, from the transom to the break of the foredeck at y '+q3(BRK)+': the after deck, the recovery well let into its starboard side ('+q3(DECK-WELL.z)+' m lower), the side decks past the house: sky. The mast (level rigging) never lifts.' } },
        { id:'house', deck:'house', sole:HS.z0, ceil:q3(HS.zt), kind:'hard', soleZ:HS.z0, ceilingZ:q3(HS.zt),
          ceiling:{ kind:'hard', lid:'top', z:q3(HS.zt), of:'the cabin roof (level top, role roof): '+q3(HS.zt-HS.z0)+' m clear over the survivors’ cabin. It lifts, with the upper station, under cut key house.' } },
        { id:'bridge', deck:'bridge', sole:BR.z0, ceil:q3(BR.zt), kind:'hard', soleZ:BR.z0, ceilingZ:q3(BR.zt),
          ceiling:{ kind:'hard', lid:'top', z:q3(BR.zt), of:'the bridge roof (level top): the upper station’s sole, '+q3(BR.zt-BR.z0)+' m clear over the bridge. It lifts under cut key bridge.' } },
        { id:'foredeck', deck:'foredeck', sole:q3(FD_Z0), ceil:null, kind:'open', soleZ:q3(FD_Z0), ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the raised foredeck: it follows the sheer from '+q3(FD_Z0)+' at the break to '+q3(FD[FD.length-1].z)+' at the stem head. soleZ is its height at the break.' } },
        { id:'top', deck:'upper_station', sole:ROOFZ, ceil:null, kind:'open', soleZ:ROOFZ, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the open upper steering station on the bridge roof, and the cabin roof '+q3(ROOFZ-HRZ)+' m under it (the liferaft, the mast’s foot, the ladder’s head): sky.' } },
      ],
      cutaway:{
        ghost:{ deck:[], house:['top'], bridge:['top'] },
        gate:{ deck:[], house:['top'], bridge:['top'] },
        shows:{ deck:null, house:'house', bridge:'bridge' },
        note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). Under house and under bridge level top lifts (the cabin roof and what stands on it, the bridge roof and the upper station), '+
          'and the room of that key is drawn: the survivors’ cabin, or the bridge. The hull, the decks and their gear, the tow gear and the mast (level rigging) never lift. '+
          'Standing on the cabin roof or at the upper station the key is deck: nothing lifts.',
      },
      door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
      parts:[
        { id:'wheel', group:'room', lv:'bridge', ro:'fit', hub:nlV([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]),
          axis:nlV([0,-Math.cos(r),Math.sin(r)]), rake_deg:W_.rake, radius:W_.rad,
          note:'the lower wheel stands in the bridge, which is a room: partFaces(\'wheel\') returns its faces from interiorFaces(). It is drawn amidships; there is no steer state. The upper station’s wheel is static, on its console.' },
        { id:'tow_line', group:'tag', tag:2, state:'tow', lv:'main_deck', ro:'fit',
          reel:nlV([0,REEL.y,REEL.z]), post:nlV([0,TOWPOST.y,DECK+TOWPOST.h*0.72]), lead:nlV([STERN_LEAD.x,STERN_LEAD.y,STERN_LEAD.z]), end:nlV([TOW_END.x,TOW_END.y,TOW_END.z]),
          note:'tow 0..1: 0 the line is wound on its reel and a hank is made up on the towing post; 1 it runs off the reel, over the post, through the stern lead and astern to the water at end. Between, the streamed end runs out from the lead toward end.' },
        { id:'searchlight', group:'tag', tag:3, state:'searchlight', lv:'top', ro:'fit', at:nlV([SLIGHT.x,SLIGHT.y,SLIGHT.z]), axis:[0,0,1],
          note:'searchlight (degrees) turns the searchlight’s head about its post: 0 dead ahead, positive to starboard' },
        { id:'door', group:'doorFaces', lv:'house', ro:'wall', kind:'hinge', maxDeg:DOOR.maxDeg, opensTo:'aft', note:'doorFaces(t): the cabin door’s leaf: see door' },
      ],
      states:{ tow:'0..1 (the tow line: on its reel .. streamed astern)', searchlight:'deg (the searchlight’s aim: 0 ahead, positive to starboard)',
        doorOpen:'0..1 (render option; the leaf is doorFaces(t))' },
    };
  }

  // ---- the walk (hull-walk@1) ---------------------------------------------------------------------------------
  function walk(){
    const R=NL_WALK.radius, G=geometry(), areas=[];
    const half=(y)=>dwY(y)-0.10-R;                         // the deck's edge for the walker's centre: clear of the bulwark and its rail
    const mirror=(poly)=>poly.map(p=>[-p[0],p[1]]).reverse();
    // -- the after deck: from the taffrail to the cabin's aft wall; its starboard edge steps in at the recovery well --
    const yS=q3(yOf(U0)+R+0.05), yAd=q3(HYa-R-0.08);
    { const ys=[]; for(let i=0;i<=10;i++) ys.push(yS+(yAd-yS)*i/10);
      for(const yy of [WELL.y0, WELL.y1]) ys.push(yy-0.001, yy+0.001);
      ys.sort((a,b)=>a-b);
      const outerS=(y)=> (y>WELL.y0 && y<WELL.y1) ? WELL.x0 : half(y);
      const Rr=[], Ll=[]; for(const y of ys){ if(y<yS-1e-9 || y>yAd+1e-9) continue; Rr.push([q3(outerS(y)),q3(y)]); Ll.unshift([q3(-half(y)),q3(y)]); }
      areas.push({ id:'aft_deck', cut:'deck', z:DECK, poly:nlSimplify(Rr.concat(Ll)),
        holes:[ nlGrow(-(REEL.hx+0.12),TOWPOST.y-0.16,REEL.hx+0.12,REEL.y+0.24,R), nlGrow(DBOX.x0,DBOX.y0,DBOX.x1,DBOX.y1,R),
                nlGrow(VENT.x-VENT.r,VENT.y-VENT.r,VENT.x+VENT.r,VENT.y+VENT.r,R) ],
        note:'the after deck, from the taffrail to the cabin’s aft wall: the cabin door and the ladder to the cabin roof open onto it, a side deck runs forward from each of its corners, and its starboard edge '+
          'steps down into the recovery well between y '+q3(WELL.y0)+' and '+q3(WELL.y1)+'. Holes: the tow reel and the towing post (one), the rescue gear locker, the vent. The engine room’s hatches are flush: walked over.' }); }
    // -- the recovery well: 0.30 m under the deck, open to the sea --
    { const xo=(y)=>onHull(1,uOf(y),WELL.z,0)[0]-0.30, ya=WELL.y0+0.06+R*0.5, yb=WELL.y1-0.06-R*0.5;
      areas.push({ id:'recovery_well', cut:'deck', z:q3(WELL.z), poly:[[q3(WELL.x0),q3(ya)],[q3(xo(ya)),q3(ya)],[q3(xo(yb)),q3(yb)],[q3(WELL.x0),q3(yb)]], holes:[],
        note:'the recovery well: one step ('+q3(DECK-WELL.z)+' m) down from the after deck on the starboard side, '+q3(WELL.z-DWL)+' m over the waterline, no bulwark and no rail outboard: a person in the water is pulled in here. '+
          'The walker’s centre stops 0.30 m inside the ship’s side.' }); }
    // -- the side decks past the cabin and the bridge: BOTH sides, narrow (a grab rail on the house, the deck rail outboard) --
    const ySh=HYm+R+0.03, inL=HXl+0.03+R, inW=HXw+0.03+R, yA=HYa-0.45, yB=ST_FD.y0+0.06;
    { const P=[[q3(inL),q3(yA)]]; for(let i=0;i<=12;i++){ const y=yA+(yB-yA)*i/12; P.push([q3(half(y)),q3(y)]); }
      P.push([q3(inW),q3(yB)],[q3(inW),q3(ySh)],[q3(inL),q3(ySh)]);
      const Ps=nlSimplify(P);
      areas.push({ id:'side_deck_star', cut:'deck', z:DECK, poly:Ps, holes:[], note:'the starboard side deck, between the house and the bulwark: '+q3(dwY(HYa)-HXl)+' m wide at the cabin’s aft wall, '+q3(dwY(0.5)-HXw)+' m abreast the bridge. A thin strip for the walker’s centre.' });
      areas.push({ id:'side_deck_port', cut:'deck', z:DECK, poly:mirror(Ps), holes:[], note:'the port side deck, the same' }); }
    // -- the steps up each side deck to the foredeck --
    { const A=ST_FD, ramp={ axis:'y', a0:A.y0, a1:q3(BRK), z0:DECK, z1:q3(FD_Z0) }, xo=Math.min(half(A.y0),half(BRK))+0.02;
      const P=nlRect(inW-0.02, A.y0-0.05, xo, BRK+R+0.09);
      areas.push({ id:'fore_steps_star', cut:'deck', kind:'stair', ramp, zMid:q3((DECK+FD_Z0)/2), cutHi:'deck', cutLo:'deck', poly:P, holes:[],
        note:'three steps up the starboard side deck to the foredeck at the break: the ramp carries the walker' });
      areas.push({ id:'fore_steps_port', cut:'deck', kind:'stair', ramp:Object.assign({}, ramp), zMid:q3((DECK+FD_Z0)/2), cutHi:'deck', cutLo:'deck', poly:mirror(P), holes:[],
        note:'the port side’s, the same' }); }
    // -- the foredeck: it follows the sheer, so it is ramps fore and aft --
    let yFdEnd=BRK+R+0.06; for(let y=yFdEnd; y<L/2+RAKE; y+=0.01){ if(fdAt(y).half-0.34<0.30) break; yFdEnd=y; }
    const fd=nlSurfaceAreas('fore_deck', 'deck', (x,y)=>fdAt(y).z, (y)=>fdAt(y).half-0.34, BRK+R+0.06, yFdEnd, 0.02);
    { const cl=nlGrow(BOWCLEAT.x-0.08,BOWCLEAT.y-0.20,BOWCLEAT.x+0.08,BOWCLEAT.y+0.20,R);
      const hs=[ nlGrow(-(BITT.hx+0.17),BITT.y-0.16,BITT.hx+0.17,BITT.y+0.16,R), nlGrow(-0.28,ANCHOR.y0-0.02,0.28,ANCHOR.y1+0.04,R), cl, mirror(cl) ];
      for(const a of fd.areas){ let ya=Infinity, yb=-Infinity; for(const p of a.poly){ ya=Math.min(ya,p[1]); yb=Math.max(yb,p[1]); }
        a.holes=hs.filter(h=>Math.min.apply(null,h.map(p=>p[1]))<yb && Math.max.apply(null,h.map(p=>p[1]))>ya).map(h=>h.map(p=>p.slice()));
        a.note='the foredeck inside its rails; holes: the towing bitt, the anchor, the bow cleats. The forepeak hatch is walked over.'; areas.push(a); } }
    // -- the survivors' cabin: the door, the aisle between the benches, the steps up through the archway --
    areas.push({ id:'cabin_doorway', cut:'deck', z:DECK, poly:nlRect(DOOR.x0+R, HYa-R-0.12, DOOR.x1-R, HS.y0+R+0.02), holes:[], door:'cabin_door',
      note:'through the cabin door: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[0].clearAt+' (interact cabin_door). Over a '+q3(DOOR.z0-DOOR.sillZ)+' m coaming.' });
    { const ax=q3(CBENCH.x-R), ya=q3(HS.y0+R), yb=q3(ST_UP.y0);
      areas.push({ id:'cabin_sole', cut:'house', z:HS.z0, headroom:q3(HS.zt-HS.z0),
        poly:[[-ax,ya],[q3(0.12-R),ya],[q3(0.12-R),q3(HS.y0+0.24+R)],[ax,q3(HS.y0+0.24+R)],[ax,yb],[-ax,yb]], holes:[],
        note:'the survivors’ cabin: from the door forward down the aisle between the two benches to the step at the archway; the first-aid locker stands in the starboard after corner' }); }
    areas.push({ id:'bridge_steps', cut:'house', kind:'stair', ramp:{ axis:'y', a0:ST_UP.y0, a1:ST_UP.y1, z0:HS.z0, z1:BR.z0 }, zMid:q3((HS.z0+BR.z0)/2), cutHi:'bridge', cutLo:'house',
      poly:nlRect(ARCH.x0+R, ST_UP.y0-0.20, ARCH.x1-R, BR.y0+R+0.03), holes:[], headroom:q3(ARCH.z1-BR.z0),
      note:'one step up from the cabin through the archway to the bridge ('+q3(BR.z0-HS.z0)+' m): the ramp carries the walker; the cut changes at zMid. The archway is '+q3(ARCH.x1-ARCH.x0)+' m wide and '+q3(ARCH.z1-BR.z0)+' m high over the bridge’s sole.' });
    // -- the bridge --
    { const bx=q3(BR.x-R), by0=q3(BR.y0+R), yc=q3(CONSOLE_Y-R), xb=q3(BENCH.x1+R);
      areas.push({ id:'bridge_sole', cut:'bridge', z:BR.z0, headroom:q3(BR.zt-BR.z0),
        poly:[[xb,by0],[bx,by0],[bx,yc],[xb,yc]], holes:[ nlGrow(HELM.x-0.25,HELM.y-0.30,HELM.x+0.25,HELM.y+0.20,R) ],
        note:'the bridge: from the archway forward between the settee (port) and the helm chair to the console; the hole is the helm chair' }); }
    // -- the ladder, the cabin roof and the upper station --
    { const A=LADDER;
      areas.push({ id:'roof_ladder', cut:'deck', kind:'ladder', ramp:{ axis:'y', a0:q3(A.y0), a1:q3(A.y1), z0:DECK, z1:HRZ }, zMid:q3((DECK+HRZ)/2), cutHi:'deck', cutLo:'deck',
        poly:nlRect(A.x-0.02, A.y0-0.10, A.x+0.02, HYa+R+0.10), holes:[],
        note:'the ladder up the cabin’s aft wall to its roof, '+q3(2*A.hw)+' m between its stringers: the ramp carries the walker from the after deck to the roof' });
      const xi=q3(0.19+R+0.02), xo=q3(HXl-0.06-R), ya=q3(HYa+R+0.06);
      areas.push({ id:'cabin_top', cut:'deck', z:HRZ, poly:nlRect(xi, ya, xo, HYm), holes:[],
        note:'the cabin roof, its starboard half: from the ladder’s head forward past the mast to the step up to the upper station. Inside the roof’s rail.' });
      const ux=q3(HXw+0.04-0.06-R), uya=HYm, uyb=q3(UCON_Y-R-0.02);
      areas.push({ id:'upper_station', cut:'deck', z:ROOFZ, poly:nlRect(-ux, uya, ux, uyb),
        holes:[ nlGrow(UP.helm.x-0.22,UP.helm.y-0.29,UP.helm.x+0.22,UP.helm.y+0.22,R), nlGrow(UP.seat2.x-0.22,UP.seat2.y-0.29,UP.seat2.x+0.22,UP.seat2.y+0.22,R) ],
        note:'the open upper station on the bridge roof, behind the dodger: one step ('+q3(ROOFZ-HRZ)+' m) up from the cabin roof at its starboard after corner. Holes: the two pedestal seats.' }); }
    const aAt=(id)=>areas.find(a=>a.id===id);
    const fdPiece=(x,y)=>fd.areas.find(a=>nlPip([x,y],a.poly) && !a.holes.some(h=>nlPip([x,y],h)));
    const bt=[0,q3(BITT.y-0.16-R-0.22)], btA=fdPiece(bt[0],bt[1]);
    const wellAt={ x:q3(WELL.x0+0.25), y:q3((WELL.y0+WELL.y1)/2) };

    const interact=[
      { id:'helm', action:'helm', label:'Helm', prompt:'Take the wheel', at:nlPt(HELM), reach:{ x:q3(HELM.x-0.25-R-0.02), y:q3(HELM.y), z:BR.z0 }, area:'bridge_sole',
        note:'the lower helm, seated in the helm chair: anchors.helm is the seat, anchors.wheel the hub, anchors.pilot the feet' },
      { id:'upper_helm', action:'helm', label:'Upper station', prompt:'Take the wheel', at:nlPt(UP.helm), reach:{ x:q3(UP.helm.x+0.22+R+0.03), y:q3(UP.helm.y), z:ROOFZ }, area:'upper_station',
        note:'the open upper station’s helm: anchors.upperStation is { helm, wheel, pilot }' },
      { id:'cabin_door', action:'open_close', label:'Cabin door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[0].clearAt,
        at:nlPt({ x:(DOOR.x0+DOOR.x1)/2, y:HYa, z:(DOOR.z0+DOOR.z1)/2 }), reach:{ x:q3((DOOR.x0+DOOR.x1)/2), y:q3(HYa-R-0.20), z:DECK }, area:'aft_deck' },
      { id:'tow_post', action:'tow', label:'Towing post', prompt:'Pass · recover the tow', state:'tow', at:nlPt({ x:0, y:TOWPOST.y, z:DECK+TOWPOST.h*0.72 }), reach:{ x:0, y:q3(TOWPOST.y-0.16-R-0.14), z:DECK }, area:'aft_deck',
        note:'worked from abaft the towing post, facing forward, the stern lead at the hand’s back' },
      { id:'recovery_well', action:'recover', label:'Recovery well', prompt:'Pull a person aboard', at:{ x:q3(onHull(1,uOf(wellAt.y),WELL.z,0)[0]), y:wellAt.y, z:q3(WELL.z) }, reach:{ x:wellAt.x, y:wellAt.y, z:q3(WELL.z) }, area:'recovery_well',
        note:'kneeling at the ship’s side in the well; at is the well’s outboard edge' },
      { id:'searchlight', action:'aim', label:'Searchlight', prompt:'Aim the light', state:'searchlight', at:nlPt(SLIGHT), reach:{ x:-0.60, y:q3(UP.seat2.y-0.29-R-0.08), z:ROOFZ }, area:'upper_station' },
      { id:'tow_bitt', action:'make_fast', label:'Towing bitt', prompt:'Make fast · cast off', at:nlPt({ x:0, y:BITT.y, z:fdAt(BITT.y).z+BITT.h*0.72 }),
        reach:{ x:bt[0], y:bt[1], z:btA ? q3(nlAreaZ(btA,bt[0],bt[1])) : q3(fdAt(bt[1]).z) }, area:btA ? btA.id : null,
        note:'the foredeck’s towing bitt: where she takes a line when she is the one towed, or moors by the head' },
    ];
    const qx=dwY(QUARTER.y)-0.26, mr=railAt(MIDCLEAT.y);
    const cleats=[
      { id:'bow_1', type:'samson_post', pos:nlV([0,BITT.y,fdAt(BITT.y).z+BITT.h*0.72]), note:'the towing bitt' },
      { id:'bow_port', type:'cleat', pos:nlV([-BOWCLEAT.x,BOWCLEAT.y,fdAt(BOWCLEAT.y).z+0.16]) }, { id:'bow_star', type:'cleat', pos:nlV([BOWCLEAT.x,BOWCLEAT.y,fdAt(BOWCLEAT.y).z+0.16]) },
      { id:'mid_port', type:'cleat', pos:nlV([-(mr.x-0.09),MIDCLEAT.y+0.55,mr.z+0.15]) }, { id:'mid_star', type:'cleat', pos:nlV([mr.x-0.09,MIDCLEAT.y+0.55,mr.z+0.15]) },
      { id:'quarter_port', type:'cleat', pos:nlV([-qx,QUARTER.y,DECK+0.16]) }, { id:'quarter_star', type:'cleat', pos:nlV([qx,QUARTER.y,DECK+0.16]) },
    ];
    const wbEdge=(s)=>{ const P=[]; for(let i=0;i<=6;i++){ const y=HYa+(ST_FD.y0-HYa)*i/6; P.push(nlV([s*dwY(y),y,DECK])); } return P; };
    const wbW=q3(Math.min(dwY(HYa)-HXl, dwY(HYm)-HXl)), wbP=q3(dwY(ST_FD.y0)-HXw);
    const washboards=[
      { side:'port', width_m:wbW, pinch_m:Math.min(wbW,wbP), outer_edge:wbEdge(-1), note:'the port side deck past the cabin and the bridge, inside the low bulwark and its rail; a grab rail runs along the house' },
      { side:'starboard', width_m:wbW, pinch_m:Math.min(wbW,wbP), outer_edge:wbEdge(1), note:'the starboard side deck, the same' },
    ];
    const _excluded=[
      { id:'cabin_top_port', of:'area', z:HRZ, reason:'the cabin roof’s port half and its centreline: the liferaft’s cradle and the mast’s foot fill it.' },
      { id:'stern_strip', of:'area', z:DECK, reason:'the deck within '+q3(R+0.05)+' m of the taffrail: the walker’s centre stops there.' },
      { id:'well_recovery', of:'note', z:q3(WELL.z), waitsOn:['ladderOn'], reason:'coming aboard from the water at the recovery well ('+q3(WELL.z-DWL)+' m over the waterline): no ladder is drawn; a swimmer waits on a climb-aboard clip, and a casualty is pulled in by the interact recovery_well.' },
      { id:'engine_room', of:'note', reason:'the engine room, under the after deck and its two flush hatches: not drawn, no way down.' },
      { id:'forepeak', of:'note', reason:'the forepeak under the foredeck’s hatch: not drawn.' },
      { id:'seat_helm', of:'seat', at:nlPt(HELM), reason:'the lower helm chair: taken by the helm interact (drive).' },
      { id:'seat_upper_helm', of:'seat', at:nlPt(UP.helm), reason:'the upper station’s helm seat: taken by the upper_helm interact (drive).' },
      { id:'seat_upper_crew', of:'seat', at:nlPt(UP.seat2), waitsOn:['sit'], reason:'the upper station’s second pedestal seat: sitting waits on a sit clip.' },
      { id:'bridge_settee', of:'seat', at:{ x:q3((-BR.x+BENCH.x1)/2), y:q3((BENCH.y0+BENCH.y1)/2), z:q3(BR.z0+0.45) }, waitsOn:['sit'], reason:'the bridge’s two sitting places, a settee on the port side: sitting waits on a sit clip.' },
      { id:'cabin_bench_port', of:'seat', at:{ x:q3(-(CBENCH.x+HS.x)/2), y:q3((CBENCH.y0+CBENCH.y1)/2), z:q3(HS.z0+CBENCH.h) }, waitsOn:['sit'], reason:'the survivors’ cabin’s port bench (blankets folded on its after end): sitting waits on a sit clip.' },
      { id:'cabin_bench_star', of:'seat', at:{ x:q3((CBENCH.x+HS.x)/2), y:q3((CBENCH.y0+CBENCH.y1)/2), z:q3(HS.z0+CBENCH.h) }, waitsOn:['sit'], reason:'the starboard bench, the stretcher laid on it: sitting or lying waits on a clip (no berth: she carries survivors home, nobody sleeps aboard).' },
      { id:'tow_gear', of:'cleat', reason:'the towing post, the tow reel and the stern lead are the tow’s gear (anchors.tow), not tie-offs: mooring lines go to the towing bitt forward, the bow cleats, the cleats on the bulwark amidships and the quarter cleats (cleats[]).' },
    ];
    return {
      schema:'hidden-harbours/hull-walk@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, label:HULL_LABEL,
      kind:'cabin', units:'metres', frame:NL_FRAME, loa_m:LOA, loh_m:L, beam_m:4.3, DWL, cockpitZ:DECK,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] },
      tags:{ lv:Object.assign({}, LV), ro:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:NL_WALK.stepTol, rule:NL_RULE, spawn:{ x:0.9, y:-4.3, area:aAt('aft_deck')?'aft_deck':null, note:'on the after deck, by the ladder’s foot' }, areas },
      house:Object.assign({ door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
        rooms:[ { level:'house', name:'the survivors’ cabin', soleZ:HS.z0, ceilingZ:q3(HS.zt) }, { level:'bridge', name:'the enclosed bridge', soleZ:BR.z0, ceilingZ:q3(BR.zt) } ],
        archway:{ between:['house','bridge'], y:HYm, x0:ARCH.x0, x1:ARCH.x1, z0:BR.z0, z1:ARCH.z1, leaf:null, open:true, note:'the opening in the bulkhead between the cabin and the bridge: no leaf, never shut; the walk runs through it (area bridge_steps)' },
        fitCheck:'qa.fitCheck' }, nlHouseDecks(G.levels)),
      anchors:{ helm:nlPt(HELM), wheel:nlPt(WHEEL_HUB), pilot:nlPt(PILOT),
        upperStation:{ helm:nlPt(UP.helm), wheel:nlPt(UP.wheel), pilot:nlPt(UP.pilot), seat:nlPt(UP.seat2), z:ROOFZ },
        seats:[ nlPt(UP.seat2), { x:q3((-BR.x+BENCH.x1)/2), y:q3(BENCH.y0+0.27), z:q3(BR.z0+0.45) }, { x:q3((-BR.x+BENCH.x1)/2), y:q3(BENCH.y1-0.27), z:q3(BR.z0+0.45) } ],
        // ---- the tow's working points (gameplay reads these by name)
        tow:{ post:nlPt({ x:0, y:TOWPOST.y, z:DECK+TOWPOST.h*0.72 }), reel:nlPt({ x:0, y:REEL.y, z:REEL.z }), sternLead:nlPt(STERN_LEAD), streamEnd:nlPt(TOW_END),
          bitt:nlPt({ x:0, y:BITT.y, z:fdAt(BITT.y).z+BITT.h*0.72 }), bowLead:nlPt(BOW_LEAD),
          note:'TOWING: the line is made fast on post (the towing post’s cross bar), pays off reel, and leads aft through sternLead on the taffrail; streamEnd is where the rig’s streamed line meets the water. '+
            'BEING TOWED or lying to a line by the head: made fast on bitt (the foredeck’s towing bitt), leading forward through bowLead at the stem head.' },
        recoveryWell:{ side:'starboard', x0:WELL.x0, y0:q3(WELL.y0), y1:q3(WELL.y1), z:q3(WELL.z), aboveDwl:q3(WELL.z-DWL) },
        searchlight:nlPt(SLIGHT), liferaft:{ x:-0.72, y:-2.70, z:q3(HRZ+0.36) },
        deckLadder:{ foot:nlPt({ x:LADDER.x, y:LADDER.y0, z:DECK }), head:nlPt({ x:LADDER.x, y:LADDER.y1, z:HRZ }) },
        mast:{ x:0, y:MAST.y, z0:HRZ, z1:MAST.zt },
        nav:{ port:nlPt(NAV.port), star:nlPt(NAV.star), stern:nlPt(NAV.stern), mast:nlPt(NAV.mast), beacon:nlPt(NAV.beacon) } },
      interact, cleats, washboards, _excluded,
      rock:{ frames:ROCK.frames, rollA:ROCK.rollA, pitchA:ROCK.pitchA, heaveA:ROCK.heaveA, period:ROCK.period },
      qa:{ fitCheck:fitCheck(), surfaceFit:{ foredeck:fd.worst, tol:0.02 } },
    };
  }

  // ---- the house block, for the lamp join and the old readers: the same shape as the fleet's -------------------
  const HOUSE = {
    kind:'cabin', soleZ:DECK, door:DOOR,
    decks:{
      house:{ soleZ:DECK, ceilZ:HZ1l, hx:HXl, hxAt:()=>HXl, y0:HYa, y1:HYm, portholes:{ ys:HPORT_Y.slice(), z0:HPORT_Z-HPORT_R, z1:HPORT_Z+HPORT_R }, aftPorts:{ xs:[], z0:HPORT_Z-HPORT_R, z1:HPORT_Z+HPORT_R } },
      bridge:{ soleZ:BZ0, ceilZ:WZ1, hx:HXw, hxAt:()=>HXw, y0:HYm, front:{ yBot:FYb, yTop:FYt },
               frontGlass:{ z0:GZ0, z1:GZ1, panes:W_FRONT.map(p=>p.slice()) },
               sideGlass:{ z0:GZ0, z1:GZ1, runs:W_SIDE.map(p=>p.slice()) },
               aftGlass:{ z0:GZ0, z1:GZ1, panes:[] } },
    },
  };
  function faces(){ return F; }                           // the static tagged mesh; the leaf is doorFaces(t)

  const HULL_OBJ={ id:HULL_ID, label:HULL_LABEL, kind:'cabin', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEY, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV },
    schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, DWL, cockpitZ:DECK, loa:LOA,
    DIRS:8, navMounts, HOUSE, station };
  const HULLS={ coast_guard_lifeboat:HULL_OBJ };
  function byId(id){ return HULLS[id]||null; }

  root.LifeboatIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT,
    order:['N','NE','E','SE','S','SW','W','NW'],
    BOOT, DECKF, GLAS, STEEL, IRON, SAFE, ROPE, KEY,
    render, renderCut, renderTowLine, renderSearchlight,
    allFaces:(o)=>{ const s=stateOf(o||{}); return assemble(s).F.concat(doorFaces(s.door)); },
    ROCK, rock:rockMotion, helmSeat, HELM, navMounts, doorMount, DOOR, HOUSE, geometry, faces, doorFaces, LEVEL_IDS:LV,
    WHEEL_GEO, WHEEL_HUB, PILOT,
    loft:{ station, skin, dfrac, bowRake, halfAtZ, sheerZ, L, TH, DECK, SOLE_U, NSEG,
           house:HOUSE, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } },
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, SLOTS,
    // the hull layout (ADR 0048 §8 A): one hull, through byId('coast_guard_lifeboat'); the same names for the default hull
    byId, HULLS, hullIds:Object.keys(HULLS), defaultHull:HULL_ID, id:HULL_ID, label:HULL_LABEL, LV, RO, GHOST_ROLES, kind:'cabin',
    faceList, partFaces, interiorFaces, matsFor, walk, fitCheck, DWL, cockpitZ:DECK, loa:LOA,
    GAIN, BIAS, LN, BAYER, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV } };
})(typeof window !== 'undefined' ? window : globalThis);
