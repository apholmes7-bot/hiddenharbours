/* islandFerryIsoRig.js — ISLAND CAR FERRY, double-ended, 58 m between her ramp hinges (64.3 m over the lowered
   ramps), in the hull layout (ADR 0048 §8 A) (procedural, zero dependencies, ¾ top-down, 8 directions).
   Spec: docs/art/hull-layout-spec.md.

   A double-ender for a linkspan berth: she never turns round. The CAR DECK runs open from end to end between two
   side casings, a RAMP at each end; over its middle the PASSENGER DECK bridges from side to side, carrying the
   lounge (benches, a canteen counter, big windows) with a promenade right round it; on the lounge's top, the
   bridge deck, a WHEELHOUSE at each end, the funnels either side amidships, the mast between. The crew's mess
   and berths are in the hull under the car deck, to starboard; the port casing's stair climbs to the passenger
   deck, the starboard one goes down to the crew.

   Built from sideDraggerIsoRig.js as the kit's other two hulls are: the paint mixer, the solids, the tags, the
   painter, the walk builders, the room builders, the leaf and the door spec are hers, text for text; the hull,
   the arrangement, the parts that move, the rooms and the walk are this ship's own. No wear block.
   She is the same either way: "bow" here is only the +y end (north in the cell at heading N).

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.

   API (global IslandFerryIso; the hull is byId('island_ferry') and the same names stand on the global):
     faceList(state), partFaces(id, state), interiorFaces(), doorFaces(t), geometry(), matsFor(scheme),
     walk(), fitCheck(tol), render(dir, opts), renderCut(dir, key, opts), schemeIds, defaultScheme,
     GAIN, BIAS, LN, BAYER, PX, W, H, pivot, defaultElev, DWL, cockpitZ, loa.
   State keys (geometry().states): rampBow 0..1 and rampStern 0..1 (each end's ramp: up and dogged -> down on the
     linkspan), vehicles 0..1 (the sample cars and truck: drawn from 0.5), doorOpen 0..1 (render option; the
     leaves are doorFaces(t)). */
/* HARBOUR MOUTH'S OWN COPY, finished: made from docs/art/rigs/new-hulls-cargo-kit/hull-rigs/islandFerryIsoRig.js at commit
   962ff14cdcc8e05bfbdb4819b83d8566e331ae6b (LF sha256 88cd6bc3b418...). Unchanged: hull, decks, lanes, ramps, doors, wheelhouses, berths,
   walk and ids. New: a livery on the funnels, wear in two ages, rails on both casing stairs, bulwarks raised at the ends, winter and
   December. Gone: the vehicles (pieces of their own now, ferry/loads.json) and the boxes that stood for lamps (the lamp kit's bodies stand
   on the same points, ferry/lamps.json).
   TWO SHIPS stand here: byId('island_ferry') and her sister byId('island_ferry_2'), one hull, one walk, told apart above the car deck and by paint.
   New state keys: ship 'a' | 'b'; age 'kept' (default) | 'light' (the sister's) | 'tired' | 'new'; season 'none' (default) | 'winter' | 'december'. festive() gives the lights' points. */
(function (root) {
  const PX = 32, S = 32;
  const W = 2112, H = 1760, cx = 1056, cy = 1000;        // the coastal packet's cell; pivot (projection of ship origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                          // ADR 0031: the fleet draws no keyline
  const ROCK = { frames: 8, rollA: 1.0, pitchA: 0.35, heaveA: 0.9, period: 6.5 };  // 58 m and 15 m of beam: slow and stiff
  const ID=(p)=>p;
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }
  // ---- the fleet's OKLCH ramp mixer (sideDraggerIsoRig.js, verbatim) ----------------------------------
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

  // ---- fixed ramps: the side dragger's, value for value (her trawl net's ramp is left out: nothing here wears it) ----
  const HULL  = ['#3a1a14','#582a20','#7a382c','#9c4a3c','#b5604e','#c97a62','#d99678'];  // rust-red oxide topsides
  const BOOT  = ['#0e1114','#16191e','#20242a','#2b3338','#3a4450'];                       // near-black boot / bottom
  const CREAM = ['#8f8672','#a89c80','#c2b79c','#d8cdb4','#eae0c8','#f4ecd8'];             // house + cove line
  const DECKF = ['#3a3630','#46443a','#5a5248','#645c52','#7e756a','#8a8175','#9c937f'];  // taupe steel deck / bulwark liner
  const WOOD  = ['#3a2c20','#5a4634','#6f5840','#8c6a45','#a5825a'];                       // posts, benches, pallets, the samson post
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];                       // window glass (sea-grey); tank water
  const BUFF  = ['#6b4a22','#8c5e2c','#b06f32','#cf7a35','#e29a55','#f0b878'];             // ochre mast / derrick / funnel
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'];                       // winch drums, rails, aerials
  const IRON  = ['#0e1114','#171b21','#232a32','#333c46'];                                 // dark fittings
  const SAFE  = ['#7a2a14','#a63a18','#cf5320','#e8722e','#f39a52'];                       // lifering, liferaft, crates, drums
  const RUST  = ['#3f1f12','#5a2b16','#74391c','#8d4a24','#a55f31'];                       // rust
  const SNOW  = ['#8fa3b0','#a9bbc6','#c3d1d9','#dbe5ea','#edf3f5','#f8fbfb'];
  const ICE   = ['#6f97a6','#8bb0bd','#a8c8d2','#c4dde4','#dcedf0'];
  const GREEN = ['#16301f','#1e4229','#2a5735','#386d43','#4b8455'];
  const KEY   = '#140f0c';


  // ---- colourways: fleet paints (the side dragger's and the stern trawler's hexes), so every tone is the fleet's ----
  // (slot cove is the band under the rail; slot gear is the funnels, the mast and the ramp posts' heads)
  const SCHEMES = {
    'coal-black':   { name:'Coal Black',   hull:'#2a2e31', house:'#d6cfba', cove:'#b9482e', gear:'#b9482e', bottom:'#6e2f25',
                      note:'a black hull, cream upperworks, a red band and red funnels, red oxide below: the packet company’s ferry' },
    'harbour-blue': { name:'Harbour Blue', hull:'#27456b', house:'#e2e3dc', cove:'#e2e3dc', gear:'#c9552f', bottom:'#6e2f25',
                      note:'deep blue hull, white upperworks and band, red lead funnels, red oxide below' },
    'bank-green':   { name:'Bank Green',   hull:'#2f5a45', house:'#d9d6c8', cove:'#d8b548', gear:'#d8b548', bottom:'#6e2f25',
                      note:'dark green hull, off-white upperworks, a yellow band and yellow funnels, red oxide below' },
    'north-grey':   { name:'North Grey',   hull:'#565c5f', house:'#cdc7b6', cove:'#cdc7b6', gear:'#cf7a35', bottom:'#2b3338',
                      note:'a grey hull, stone upperworks and band, ochre funnels, a black boot' },
  };
  SCHEMES['shell-white'] = { name:'Shell White', hull:'#cfcabb', house:'#e4decd', cove:'#27424c', gear:'#d29a34', bottom:'#2b3338',
                      note:'the sister: a pale hull under a dark slate band, ochre funnels, a black boot. Light where the first ship is dark, so no colour has to be told from another' };
  const DEFAULT_SCHEME = 'coal-black';
  // ---- the paint table (sideDraggerIsoRig.js's palette(), its dither set to 0 on every paint: flat stepped tones) ----
  const SLOTS = ['hull','house','cove','gear','bottom'];
  const _pal={};
  function palette(o){
    o=o||{};
    const id=o.paint ? 'custom' : (SCHEMES[o.scheme] ? o.scheme : DEFAULT_SCHEME), DF=SCHEMES[DEFAULT_SCHEME];
    const base=o.paint || SCHEMES[id], fixed=base.ramps || {};
    const hex=(k)=>base[k] || DF[k];
    const key=SLOTS.map(hex).join('|')+(base.ramps?'|fixed':'');
    if(_pal[key]) return _pal[key];
    const hullR=fixed.hull || rampFrom(hex('hull'),7), houseR=fixed.house || rampFrom(hex('house'),6,{anchor:0.70});
    const coveR=fixed.cove || (hex('cove')===hex('house') ? houseR : rampFrom(hex('cove'),6,{anchor:0.70}));
    const gearR=fixed.gear || (hex('gear')===hex('cove') ? coveR : rampFrom(hex('gear'),6,{anchor:0.62}));
    const botR=fixed.bottom || (hex('bottom')==='#2b3338' ? BOOT : rampFrom(hex('bottom'),7,{anchor:0.86, floor:0.50}));
    const mats = { hull:{ramp:hullR,off:0,dith:0},     boot:{ramp:botR,off:0,dith:0},
                   cream:{ramp:houseR,off:0,dith:0},   cove:{ramp:coveR,off:0,dith:0},
                   deck:{ramp:DECKF,off:0,dith:0},     wood:{ramp:WOOD,off:0,dith:0},
                   glas:{ramp:GLAS,off:0,dith:0},      buff:{ramp:gearR,off:0,dith:0},
                   steel:{ramp:STEEL,off:0,dith:0},    iron:{ramp:IRON,off:0,dith:0},
                   blk:{ramp:BOOT,off:-1,dith:0},      dark:{ramp:BOOT,off:-2,dith:0},
                   safe:{ramp:SAFE,off:0,dith:0},      rust:{ramp:RUST,off:0,dith:0},
                   snow:{ramp:SNOW,off:0,dith:0},      ice:{ramp:ICE,off:0,dith:0},      green:{ramp:GREEN,off:0,dith:0} };
    const rindex={};
    [hullR,botR,houseR,coveR,DECKF,WOOD,GLAS,gearR,STEEL,IRON,BOOT,SAFE,RUST,SNOW,ICE,GREEN].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id, name:base.name||'Custom', base:{ hull:hex('hull'), house:hex('house'), cove:hex('cove'), gear:hex('gear'), bottom:hex('bottom') },
                note:base.note||'', ramps:{ hull:hullR, house:houseR, cove:coveR, gear:gearR, bottom:botR }, mats, rindex };
    _pal[key]=out;
    return out;
  }

  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));


  // ---- the hull: a double-ended box, the same each way --------------------------------------------------
  const L = 58.0, TH = 0.10, DECK = 4.00, SD = 6.10;      // L between the ramp hinges; the car deck; the bulwark's top
  const NSEG = 32;
  const RAKE = 0;                                         // plumb ends
  const RAMP = { hw:3.40, len:3.20, th:0.16, upDeg:70, downDeg:-8 };
  const LOA = +(L + 2*RAMP.len*Math.cos(RAMP.downDeg*DEG)).toFixed(2);   // over the lowered ramps: 64.34
  const DWL = 2.50;                                       // the waterline she floats at, laden (no flotation row yet: this becomes it)
  // ---- offsets table: one end(0) -> the other(8), symmetric. [sheerHalf, bottomHalf, depth, keelZ] (m); sheerZ = 6.10 all along ----
  const T = [
    [5.20,4.20,5.20,0.90],   // 0 the stern ramp's end
    [6.90,6.00,5.80,0.30],   // 1
    [7.50,6.80,6.10,0.00],   // 2
    [7.50,7.00,6.10,0.00],   // 3
    [7.50,7.00,6.10,0.00],   // 4 amidships: 15.0 m
    [7.50,7.00,6.10,0.00],   // 5
    [7.50,6.80,6.10,0.00],   // 6
    [6.90,6.00,5.80,0.30],   // 7
    [5.20,4.20,5.20,0.90],   // 8 the bow ramp's end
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
  const skZ=(side,u,z)=>{ const st=station(u); return skin(side,u,fracAt(st,z)); };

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
  const YE = L/2, YS = -L/2;                              // the ends (the ramps' hinge lines)
  const RW = 3.50, PZ = 7.40;                             // the ramp opening's half breadth; the ramp posts' heads
  const ZB = [0, 2.70, 5.45, 5.62, SD];                   // the shell's bands by height: boot to 2.70, topsides, the band, the rail strake
  const BMAT = [['boot',0.3,0],['hull',1.0,0],['cove',0.9,0.01],['hull',1.0,0]];
  const bandFr=(u,k)=> k===0 ? 0 : k===4 ? 1 : fracAt(station(u),ZB[k]);
  const shellQuad=(side,i,k)=>{ const u0=i/NSEG, u1=(i+1)/NSEG;
    return [skin(side,u0,bandFr(u0,k)),skin(side,u1,bandFr(u1,k)),skin(side,u1,bandFr(u1,k+1)),skin(side,u0,bandFr(u0,k+1))]; };
  // the side casings, the passenger deck over the car deck, the lounge on it, the bridge deck on the lounge
  const CAS = { x0:5.70, x1:7.40, y:13.0 };               // each casing, |x| x0..x1, y -13..13
  const PD = 9.00;                                        // the passenger deck (5.0 m clear over the car deck)
  const LX = 5.80, LY = 9.00, LZ1 = 11.60, RZ = 11.70;    // the lounge's half breadth, half length and top; the bridge deck
  const RDX = 6.00, RDY = 9.20;                           // the bridge deck's edge
  // the casing stairs: port, from the car deck up to the passenger deck; starboard, from the car deck down to the crew
  const ST_UP = { x0:-6.85, x1:-5.85, y0:-8.0, y1:-1.0, z0:DECK, z1:PD, n:25 };
  const ST_C  = { x0:5.85, x1:6.85, y0:8.0, y1:4.0, z0:DECK, z1:1.30, n:12 };
  const LOBBY = { ya:8.20, yb:9.40 };                     // each casing's doorway from the car deck (port: mirrored in y)
  // the stairs from the promenade's ends up to the bridge deck, athwartships: [end, x at the foot, x at the head]
  const ST_B = { xf:3.60, xh:0.90, y0:9.10, y1:10.00, n:14, tab:-0.30 };
  // the wheelhouses (level bridge): the +y one is the room that is walked and steered from; the -y one is its mirror
  const HXw = 2.60, WYa = 5.40, FYb = 8.40, FYt = 8.15;
  const WZ0 = RZ, WZ1 = 14.10, ROOFZ = 14.16;
  const xwz=(z)=> HXw;
  const yFront=(z)=> FYb + (FYt-FYb)*(z-WZ0)/(WZ1-WZ0);
  const WDOOR = { id:'wheelhouse_door', kind:'hinge', face:'aft', y:WYa, x0:-0.10, x1:0.60, z0:WZ0+0.05, z1:13.70,
                  hinge:'starboard', swingDeg:105, maxDeg:105, clearAt:0.60, sillZ:WZ0, lv:'bridge' };
  const LDOOR = { id:'lounge_door', kind:'hinge', face:'aft', y:-LY, x0:-0.45, x1:0.45, z0:PD+0.05, z1:11.00,
                  hinge:'starboard', swingDeg:105, maxDeg:105, clearAt:0.60, sillZ:PD, lv:'house' };
  const DOOR = LDOOR, LEAVES = [LDOOR, WDOOR];
  const BR_F = +(WZ0+0.02).toFixed(2);
  const CONSOLE_Y = 7.60;
  const WHEEL_HUB = { x:0, y:CONSOLE_Y-0.18, z:BR_F+0.79 };
  const WHEEL_GEO = { rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };
  const HELM  = { x:0, y:CONSOLE_Y-0.60, z:BR_F+0.51 };
  const PILOT = { x:0, y:CONSOLE_Y-0.16, z:BR_F };
  const CHART = { x1:-1.60, y0:5.55, y1:6.40 };
  const GZ0 = WZ0+1.05, GZ1 = WZ0+1.90;
  const W_FRONT = [[-2.40,-1.35],[-1.15,-0.10],[0.10,1.15],[1.35,2.40]];
  const W_SIDE  = [[5.75,6.55],[6.75,7.55],[7.70,8.12]];
  const W_AFT   = [[-2.40,-0.50],[1.00,2.40]];
  // the lounge (level house) and the crew's quarters (level below)
  const LR = { x:LX-0.08, y0:-LY+0.08, y1:LY-0.08, z0:+(PD+0.02).toFixed(2), zt:LZ1-0.10 };
  const BENCH = { xa:1.20, xb:5.50, rows:[-7.0,-5.5,-4.0,-2.5,-1.0,0.5,2.0,3.5,5.0], d:0.45 };
  const UPTAKE = { x0:4.40, y:0.90 };                     // the funnels' uptakes through the lounge, each side amidships
  const COUNTER = { x:3.00, y0:7.00, y1:7.60 };
  const CR = { x0:1.00, x1:6.85, y0:-3.00, y1:7.60, z0:1.30, zt:3.85 };
  const BL = { sole:CR.z0, ceil:CR.zt };
  const BERTHS = [0,1,2,3].map(i=>{ const y0=+(3.20+i*0.90).toFixed(2); return { id:'berth_'+(i+1), x0:CR.x0+0.03, x1:CR.x0+2.21, y0, y1:+(y0+0.80).toFixed(2), top:CR.z0+0.55 }; });
  const MESS = { tx0:1.60, tx1:2.60, ty0:-2.20, ty1:-0.80 };
  const GALLEY = { x0:6.25, y1:1.50 };
  // the gear
  const FUNNEL = { x:5.00, y:0, r:0.70, zt:RZ+3.10 };
  const MAST = { y:0, zt:RZ+5.20, xtree:RZ+3.90 };
  const RAFTS = [[-5.5,-12.1],[5.5,-12.1],[-5.5,12.1],[5.5,12.1]];
  const BOLL = [ ['bow',27.3,4.25], ['fore_quarter',16.0,6.05], ['aft_quarter',-16.0,6.05], ['stern',-27.3,4.25] ];
  // the sample vehicles: four lanes, cars nose to tail, one truck
  const LANES = [-4.05,-1.35,1.35,4.05];
  const CAR = { hw:0.88, hl:2.15, pitch:5.2 };
  // slots a lane: the two centre lanes run to the stop lines and lead straight onto the 6.8 m ramps; the outer lanes
  // stop where the deck begins to narrow and merge into the centre pair over the last 8.5 m. 8 + 9 + 9 + 8 = 34 cars.
  const LANE_N = [8,9,9,8];
  const slotY=(li,k)=>(k-(LANE_N[li]-1)/2)*CAR.pitch;
  const laneEnd=(li)=>+(LANE_N[li]*CAR.pitch/2).toFixed(2);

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

  // what the two sisters do not share carries a group name (f.grp); SIS holds the second ship's own faces for those groups
  const SIS=[], GR=(name,from)=>{ for(let i=from;i<F.length;i++) F[i].grp=name; };
  (function build(){
    const glaze=(mk,want,ua,ub,va,vb,gb,cut)=>{ cut=cut||0.08;
      fo(rrect(ua-0.06,ub+0.06,va-0.055,vb+0.055,cut+0.03).map(([u,v])=>mk(0.03)(u,v)),'iron',-0.15,0.05,want);
      fo(rrect(ua,ub,va,vb,cut).map(([u,v])=>mk(0.065)(u,v)),'glas',gb,0.05,want); };
    const portX=(side,x,y,z,r)=>{ fo(ngon(8,r+0.07,(a,b)=>[x+side*0.03,y+a,z+b]),'steel',-0.2,0.05,[side,0,0]);
      fo(ngon(8,r,(a,b)=>[x+side*0.06,y+a,z+b]),'glas',-0.3,0.05,[side,0,0]); };
    // a rail: stanchions at pts (their feet), a top rail h up and a mid rail half way
    const rail=(pts,h,mat,skip)=>{
      for(let i=0;i<pts.length;i++){ const p=pts[i]; tubeF(p,[p[0],p[1],p[2]+h],0.022,mat,-0.1);
        if(i+1<pts.length && !(skip&&skip(i))){ const q=pts[i+1];
          tubeF([p[0],p[1],p[2]+h],[q[0],q[1],q[2]+h],0.028,mat,0.15); tubeF([p[0],p[1],p[2]+h*0.5],[q[0],q[1],q[2]+h*0.5],0.018,mat,-0.1); } } };
    const bollard=(x,y,z,mat)=>{ boxF([x,y,z+0.03],[0.14,0.30,0.03],mat||'iron',0.1,-0.02);
      for(const dy of [-0.16,0.16]) cylF([x,y+dy,z+0.05],[x,y+dy,z+0.42],0.075,6,mat||'iron',0.3,0,1,0.09); };
    // a name plate's board, 3.2 x 0.62 m, laid to the plating
    const namePlate=(side,y,edge,board,b)=>{ for(const [hw,z0,z1,m,bb,off,db] of [[1.66,4.24,4.98,edge,1.2,0.016,0.03],[1.60,4.30,4.92,board,b,0.024,0.045]]){ const n=4; for(let k=0;k<n;k++){ const a=y-hw+2*hw*k/n, c=y-hw+2*hw*(k+1)/n; fo([onHull(side,uOf(a),z0,off),onHull(side,uOf(c),z0,off),onHull(side,uOf(c),z1,off),onHull(side,uOf(a),z1,off)],m,bb,db,[side,0,0]); } } };
    // everything pushed since `from`, again at the other end (y -> -y)
    const mirY=(from)=>{ const n=F.length; for(let i=from;i<n;i++){ const f=F[i]; F.push(Object.assign({}, f, { v:f.v.map(p=>[p[0],-p[1],p[2]]).reverse() })); } };

    // ================= THE HULL =======================================================================
    TAG('hull','shell');
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++) for(let k=0;k<BMAT.length;k++)
      fo(shellQuad(side,i,k),BMAT[k][0],BMAT[k][1],BMAT[k][2],[side,0,0]);
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG;
      fo([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'boot',-1.0,0,[0,0,-1]); }
    { const g=F.length, f1=bandFr(1,1), fD=fracAt(station(1),DECK);      // the +y end: the flat under the ramp, and the bulwark's end each side of the opening
      fo([skin(-1,1,0),skin(1,1,0),skin(1,1,f1),skin(-1,1,f1)],'boot',0.55,0,[0,1,0]);
      fo([skin(-1,1,f1),skin(1,1,f1),skin(1,1,fD),skin(-1,1,fD)],'hull',1.25,0,[0,1,0]);
      for(const s of [-1,1]){
        fo([[s*RW,YE,DECK],skZ(s,1,DECK),skZ(s,1,SD),[s*RW,YE,SD]],'hull',1.25,0,[0,1,0]);
        boxF([s*(RW+0.55),YE-0.45,(SD+PZ)/2],[0.50,0.40,(PZ-SD)/2],'hull',0.4);                      // the ramp post
        boxF([s*(RW+0.55),YE-0.45,PZ+0.08],[0.56,0.46,0.08],'buff',0.6); }
      mirY(g); }
    // the bulwarks' inner faces and the rail's cap
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, fd=(u)=>fracAt(station(u),DECK);
      fo([skin(side,u0,fd(u0),true),skin(side,u1,fd(u1),true),skin(side,u1,1,true),skin(side,u0,1,true)],'cream',-0.7,0,[-side,0,0]);
      const a=skin(side,u0,1), b=skin(side,u1,1), c=skin(side,u1,1,true), d=skin(side,u0,1,true), up=0.012;
      fo([[a[0],a[1],a[2]+up],[b[0],b[1],b[2]+up],[c[0],c[1],c[2]+up],[d[0],d[1],d[2]+up]],'cream',1.0,0,[0,0,1]); }

    // ---- raised bulwarks at the ends: from the old rail at |y| 19 up 0.85 m by |y| 25, stopping clear of the ramp posts ----
    { const up=(y)=>{ const t=clamp01((Math.abs(y)-19)/6); return 0.85*t*t*(3-2*t); }, Y=[19,20.5,22,23.5,25,26.5,27.9];
      for(const side of [-1,1]) for(const e of [-1,1]) for(let i=0;i+1<Y.length;i++){ const a=e*Y[i], b=e*Y[i+1], ua=uOf(a), ub=uOf(b), za=SD+up(a), zb=SD+up(b), A=skin(side,ua,1), B=skin(side,ub,1), C=skin(side,ub,1,true), D=skin(side,ua,1,true);
        const R=(p,z)=>[p[0],p[1],z];
        fo([R(A,SD),R(B,SD),R(B,zb),R(A,za)],'hull',1.0,0.05,[side,0,0]); fo([R(D,SD-0.02),R(C,SD-0.02),R(C,zb),R(D,za)],'cream',-0.7,0.05,[-side,0,0]);
        fo([R(A,za+0.012),R(B,zb+0.012),R(C,zb+0.012),R(D,za+0.012)],'cream',1.0,0.05,[0,0,1]);
        if(i===Y.length-2) fo([R(B,SD),R(C,SD),R(C,zb),R(B,zb)],'cream',0.2,0,[0,e,0]);
        if(i>1){ const xd=side*halfAt(a,DECK+0.01,true)-side*0.03; fo([[xd,a,DECK],[xd-side*0.30,a,DECK],[D[0]-side*0.03,a,za-0.1]],'cream',-0.2,0,[0,-e,0]); } } }       // the stays

    TAG('hull','trim');
    // ---- the belting: a heavy black rubber under the rail, end to end; she lies on it in the berth -----------
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){
      const u0=i/NSEG, u1=(i+1)/NSEG, za=SD-0.36, zb=SD-0.06, o=0.10;
      const a0=onHull(side,u0,za,o), a1=onHull(side,u1,za,o), b0=onHull(side,u0,zb,o), b1=onHull(side,u1,zb,o);
      fo([a0,a1,b1,b0],'blk',1.6,0.02,[side,0,0]);
      fo([b0,b1,onHull(side,u1,zb,0),onHull(side,u0,zb,0)],'blk',2.4,0.02,[0,0,1]);
    }
    for(const side of [-1,1]){
      // draft marks at each end; her name in blocks at each end; the hull's portlights along the crew's quarters; freeing ports
      for(const uc of [0.035,0.965]) for(let k=0;k<4;k++){ const z0=2.95+k*0.42, du=0.16/L;
        fo([onHull(side,uc-du,z0,0.012),onHull(side,uc+du,z0,0.012),onHull(side,uc+du,z0+0.20,0.012),onHull(side,uc-du,z0+0.20,0.012)],'cove',0.2,0.03,[side,0,0]); }
      { const g0=F.length; for(const y of [-21.5,21.5]) namePlate(side,y,'blk','cream',0.4); GR('plate',g0); }                       // a blank plate each end, each side: ferry/plates.json
      for(let y=-10; y<=10+1e-6; y+=2.5){ const u=uOf(y);
        fo(ngon(8,0.24,(a,b)=>onHull(side,u+a/L,3.25+b,0.012)),'steel',-0.2,0.03,[side,0,0]);
        fo(ngon(8,0.16,(a,b)=>onHull(side,u+a/L,3.25+b,0.02)),'glas',-0.3,0.04,[side,0,0]); }
      for(const y of [-24,-19,-15,15,19,24]){ const u=uOf(y), du=0.45/L;
        fo([onHull(side,u-du,DECK+0.05,0.012),onHull(side,u+du,DECK+0.05,0.012),onHull(side,u+du,DECK+0.30,0.012),onHull(side,u-du,DECK+0.30,0.012)],'blk',-0.4,0.03,[side,0,0]); }
    }

    // ================= THE CAR DECK (level main_deck) ==================================================
    TAG('main_deck','floor',{ blk:'fit', cream:'trim' });
    { const N=24;
      for(let i=0;i<N;i++){ const ya=lerp(YS,YE,i/N), yb=lerp(YS,YE,(i+1)/N), xa=dwY(ya)+0.05, xb=dwY(yb)+0.05;
        for(const [fa,fb,b] of [[-1,-0.5,-0.3],[-0.5,0,-0.5],[0,0.5,-0.5],[0.5,1,-0.3]])
          fo([[fa*xa,ya,DECK],[fb*xa,ya,DECK],[fb*xb,yb,DECK],[fa*xb,yb,DECK]],'deck',b,0,[0,0,1]); }
      pZ(F,1,DECK+0.004,-0.07,0.07,YS+3.0,YE-3.0,'cream',-0.6,0.01);                                       // the lane lines: the centre one end to end
      { const ye=laneEnd(0), ym=YE-3.0;                                                                    // the pair either side of it: 2.7 m off the centreline along the lanes, opening to the ramp's 3.4 m at each end
        for(const sx of [-1,1]){ pZ(F,1,DECK+0.004,Math.min(sx*2.63,sx*2.77),Math.max(sx*2.63,sx*2.77),-ye,ye,'cream',-0.6,0.01);
          for(const e of [-1,1]){ const q=[[sx*2.63,e*ye,DECK+0.004],[sx*2.77,e*ye,DECK+0.004],[sx*3.47,e*ym,DECK+0.004],[sx*3.33,e*ym,DECK+0.004]];
            fo(sx*e>0?q:q.slice().reverse(),'cream',-0.6,0.01,[0,0,1]); } } }
      for(const e of [-1,1]) pZ(F,1,DECK+0.004,-RW,RW,Math.min(e*(YE-2.2),e*(YE-1.9)),Math.max(e*(YE-2.2),e*(YE-1.9)),'cream',-0.6,0.01); }   // the stop lines
    TAG('main_deck','fit');
    for(const [id,y,x] of BOLL) for(const s of [-1,1]) bollard(s*x,y,DECK);
    // ---- the side casings: the passenger deck's legs, the stairs and the uptakes inside them ----------------
    TAG('main_deck','wall',{ glas:'trim', steel:'trim', dark:'trim', deck:'fit', iron:'fit' });
    for(const s of [-1,1]){ const C=CAS, e=s<0?-1:1, la=e*LOBBY.ya, lb=e*LOBBY.yb, l0=Math.min(la,lb), l1=Math.max(la,lb);
      pX(F,-s,s*C.x0,-C.y,l0,DECK,PD-0.20,'cream',-0.9); pX(F,-s,s*C.x0,l1,C.y,DECK,PD-0.20,'cream',-0.9);   // the inboard wall, either side of its doorway
      pX(F,-s,s*C.x0,l0,l1,DECK+2.10,PD-0.20,'cream',-0.9);
      pX(F,-s,s*(C.x0+0.02),l0,l1,DECK,DECK+2.10,'dark',0.4);                                               // the doorway
      for(const yy of [-C.y,C.y]) pY(F,yy<0?-1:1,yy,Math.min(s*C.x0,s*C.x1),Math.max(s*C.x0,s*C.x1),DECK,PD-0.20,'cream',yy<0?-0.3:0.2);
      pX(F,s,s*C.x1,-C.y,C.y,SD,PD-0.20,'cream',0);                                                         // the outboard wall, over the bulwark
      const gP=F.length; for(let y=-11.5; y<=11.5+1e-6; y+=2.3){                                                              // its portlights
        fo(ngon(8,0.30,(a,b)=>[s*(C.x1+0.03),y+a,7.55+b]),'steel',-0.2,0.05,[s,0,0]);
        fo(ngon(8,0.21,(a,b)=>[s*(C.x1+0.06),y+a,7.55+b]),'glas',-0.3,0.05,[s,0,0]); } GR('ports',gP);
      pZ(F,1,SD+0.01,Math.min(s*C.x1,s*7.42),Math.max(s*C.x1,s*7.42),-C.y,C.y,'cream',0.8); }
    // the port casing's stair up to the passenger deck; the starboard's well down to the crew
    { const A=ST_UP, run=(A.y1-A.y0)/A.n, rise=(A.z1-A.z0)/A.n, xm=(A.x0+A.x1)/2, hx=(A.x1-A.x0)/2;
      for(let k=1;k<=A.n;k++) F.push.apply(F, slab([xm,A.y0+(k-0.5)*run,A.z0+k*rise-0.03],[hx,Math.abs(run)/2,0.03],'deck',0.9,-0.6));
      const B=ST_C; pZ(F,1,DECK+0.006,B.x0,B.x1,B.y1,B.y0,'dark',-0.4,0.01);
      // the handrails, inside the casings: up the port flight, and the starboard one's top from the car deck down to where the well takes it
      rail([0,0.25,0.5,0.75,1].map(t=>[A.x1-0.05,lerp(A.y0,A.y1,t),lerp(A.z0,A.z1,t)]),0.90,'steel');
      const m=(B.z0-0.90-B.z1)/(B.z0-B.z1), P=(t)=>[B.x0+0.06,lerp(B.y1,B.y0,t),lerp(B.z1,B.z0,t)+0.90];
      tubeF(P(m),P(1),0.028,'steel',0.15); tubeF([B.x0+0.06,B.y0,DECK],P(1),0.022,'steel',-0.1); }

    // ================= THE PASSENGER DECK (level house) ==================================================
    TAG('house','floor',{ cream:'trim', dark:'trim' });
    { const X=CAS.x1, Y=CAS.y, A=ST_UP;
      pZ(F,1,PD,-X,A.x0,-Y,Y,'deck',0.35); pZ(F,1,PD,A.x0,A.x1,-Y,A.y0,'deck',0.35); pZ(F,1,PD,A.x0,A.x1,A.y1+0.30,Y,'deck',0.35); pZ(F,1,PD,A.x1,X,-Y,Y,'deck',0.35);
      pZ(F,-1,PD-0.20,-X,A.x0,-Y,Y,'dark',-0.5,-0.08); pZ(F,-1,PD-0.20,A.x0,A.x1,-Y,A.y0,'dark',-0.5,-0.08); pZ(F,-1,PD-0.20,A.x0,A.x1,A.y1+0.30,Y,'dark',-0.5,-0.08); pZ(F,-1,PD-0.20,A.x1,X,-Y,Y,'dark',-0.5,-0.08);
      pX(F,1,A.x0,A.y0,A.y1+0.30,PD-1.60,PD,'cream',-0.5); pX(F,-1,A.x1,A.y0,A.y1+0.30,PD-1.60,PD,'cream',0.1); pY(F,-1,A.y1+0.30,A.x0,A.x1,PD-1.60,PD,'cream',-0.2);   // the stairwell's trunk, so the treads show and not the dark under it                                                               // its under side, over the cars
      pY(F,-1,-Y,-X,X,PD-0.20,PD,'cream',-0.3); pY(F,1,Y,-X,X,PD-0.20,PD,'cream',0.5);
      pX(F,-1,-X,-Y,Y,PD-0.20,PD,'cream',0.2); pX(F,1,X,-Y,Y,PD-0.20,PD,'cream',0.2); }
    TAG('house','fit',{ cream:'tall', wood:'fit' });
    { const X=CAS.x1-0.10, Y=CAS.y-0.10, P=[];                                                              // the promenade's rail, right round
      for(let y=-Y; y<Y-0.5; y+=2.14) P.push([X,y,PD]);
      for(let x=X; x>-X+0.5; x-=2.08) P.push([x,Y,PD]);
      for(let y=Y; y>-Y+0.5; y-=2.14) P.push([-X,y,PD]);
      for(let x=-X; x<X-0.5; x+=2.08) P.push([x,-Y,PD]);
      P.push([X,-Y,PD]); rail(P,1.05,'steel');
      const A=ST_UP; rail([[A.x1+0.02,A.y0,PD],[A.x1+0.02,-6.2,PD],[A.x1+0.02,-4.4,PD],[A.x1+0.02,-2.6,PD],[A.x1+0.02,A.y1,PD]],1.0,'steel');   // (inside the lounge's wall line: drawn for the cut)
      rail([[A.x0,A.y0,PD],[A.x1,A.y0,PD]],1.0,'steel');
      const gR=F.length; for(const [x,y] of RAFTS){ for(const dx of [-0.30,0.30]) boxF([x+dx,y,PD+0.10],[0.05,0.26,0.10],'iron',0.3);    // the liferaft canisters in their cradles
        cylF([x-0.62,y,PD+0.50],[x+0.62,y,PD+0.50],0.32,8,'cream',0.2,0,2,null,0.5); cylF([x-0.08,y,PD+0.50],[x+0.08,y,PD+0.50],0.335,8,'safe',0,0,0); }
      GR('rafts',gR); for(const e of [-1,1]) for(const x of [-3.6,-6.0]){ F.push.apply(F, slab([x+1.0,e*11.3,PD+0.42],[0.9,0.22,0.04],'wood',0.6,-0.3));   // benches on the end decks, to port of the stairs
        for(const dx of [0.3,1.7]) boxF([x+dx,e*11.3,PD+0.19],[0.05,0.20,0.19],'iron',0.3); } }
    // ---- the lounge's walls: big windows down each side, a door in each end ----------------------------------
    TAG('house','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit' });
    { const z0=PD, z1=LZ1, gz0=PD+0.95, gz1=PD+2.05;
      for(const s of [-1,1]){ pX(F,s,s*LX,-LY,LY,z0,z1,'cream',-0.1);
        const g0=F.length; for(let y=-8.0; y<7.9; y+=2.0) glaze((pr)=>((yy,z)=>[s*(LX+pr),yy,z]), [s,0,0], y+0.15,y+1.85, gz0,gz1, -0.3, 0.10); GR('lounge',g0); }
      for(const e of [-1,1]){ const D=LDOOR, y=e*LY;
        pY(F,e,y,-LX,D.x0,z0,z1,'cream',e<0?-0.3:0.2); pY(F,e,y,D.x1,LX,z0,z1,'cream',e<0?-0.3:0.2); pY(F,e,y,D.x0,D.x1,D.z1,z1,'cream',e<0?-0.3:0.2);
        for(const [xa,xb,za,zb] of [[D.x0-0.06,D.x0,z0,D.z1+0.06],[D.x1,D.x1+0.06,z0,D.z1+0.06],[D.x0,D.x1,D.z1,D.z1+0.06],[D.x0,D.x1,z0,D.z0]])
          pY(F,e,y+e*0.012,xa,xb,za,zb,'steel',-0.4,0.03);
        for(const [xa,xb] of [[-5.2,-3.4],[-3.0,-1.2],[1.2,3.0],[3.4,5.2]])
          glaze((pr)=>((x,z)=>[x,y+e*pr,z]), [0,e,0], xa,xb, gz0,gz1, -0.3, 0.10);
        if(e>0){ pY(F,1,y+0.03,D.x0,D.x1,D.z0,D.z1,'cream',-0.5,0.03);                                       // the +y end's door, drawn shut
          fo(ngon(8,0.19,(a,b)=>[a,y+0.05,lerp(D.z0,D.z1,0.70)+b]),'steel',-0.2,0.04,[0,1,0]); fo(ngon(8,0.13,(a,b)=>[a,y+0.06,lerp(D.z0,D.z1,0.70)+b]),'glas',-0.3,0.05,[0,1,0]); }
        // a lifering each side of each end door
        for(const xc of [-0.95,0.95]){ const P=(r,a)=>[xc+r*Math.cos(a),y+e*0.06,PD+0.55+r*Math.sin(a)];
          for(let k=0;k<8;k++){ const a0=2*Math.PI*k/8, a1=2*Math.PI*(k+1)/8; fo([P(0.16,a0),P(0.34,a0),P(0.34,a1),P(0.16,a1)],k%2?'safe':'cream',k%2?0.3:0.6,0.05,[0,e,0]); } } } }

    // ================= THE BRIDGE DECK: the lounge's top (level foredeck) ================================
    TAG('foredeck','roof');
    { const X=RDX, Y=RDY, B=ST_B;
      pZ(F,1,RZ,-X,X,-Y,Y,'deck',0.55);
      pY(F,-1,-Y,-X,X,LZ1,RZ,'cream',0.3); pY(F,1,Y,-X,X,LZ1,RZ,'cream',0.6); pX(F,-1,-X,-Y,Y,LZ1,RZ,'cream',0.3); pX(F,1,X,-Y,Y,LZ1,RZ,'cream',0.3);
      pZ(F,-1,LZ1,-X,X,-Y,Y,'cream',-1.8);
      const g=F.length;                                                                                     // the stair head's landing at the +y end, and the stair
      pZ(F,1,RZ,B.tab,B.xh,Y,B.y1,'deck',0.55); pY(F,1,B.y1,B.tab,B.xh,RZ-0.08,RZ,'cream',0.6); pX(F,-1,B.tab,Y,B.y1,RZ-0.08,RZ,'cream',0.3);
      { const run=(B.xh-B.xf)/B.n, rise=(RZ-PD)/B.n, ym=(B.y0+B.y1)/2, hy=(B.y1-B.y0)/2;
        for(let k=1;k<B.n;k++) F.push.apply(F, slab([B.xf+(k-0.5)*run,ym,PD+k*rise-0.03],[Math.abs(run)/2,hy,0.03],'deck',0.9,-0.6));
        rail([[B.xf,B.y1,PD],[(B.xf+B.xh)/2,B.y1,(PD+RZ)/2],[B.xh,B.y1,RZ]],0.95,'steel'); }
      mirY(g); }
    TAG('foredeck','fit',{ buff:'tall', blk:'tall', cove:'tall', cream:'tall' });
    { const X=RDX-0.10, Y=RDY-0.10, B=ST_B, P=[];                                                           // the bridge deck's rail, open at each stair's head
      const Q=[]; for(let x=B.tab-0.05; x>-X+0.5; x-=1.95) Q.push([x,Y,RZ]); for(let y=Y; y>-Y+0.5; y-=2.02) Q.push([-X,y,RZ]); for(let x=-X; x<B.tab-1.0; x+=1.95) Q.push([x,-Y,RZ]);
      Q.push([-B.xh-0.05,-Y,RZ]); rail(Q,1.0,'steel');
      for(let x=B.xh+0.05; x<X-0.5; x+=1.95) P.push([x,Y,RZ]); for(let y=Y; y>-Y+0.5; y-=2.02) P.push([X,y,RZ]); for(let x=X; x>-B.tab+1.0; x-=1.95) P.push([x,-Y,RZ]);
      P.push([-B.tab+0.05,-Y,RZ]); rail(P,1.0,'steel');
      // the funnels, one each side amidships: the paint, a black top, the band
      const gF=F.length; for(const s of [-1,1]){ const Fn=FUNNEL, x=s*Fn.x;
        cylF([x,Fn.y,RZ],[x,Fn.y,Fn.zt-0.55],Fn.r,10,'buff',0,0,0); cylF([x,Fn.y,Fn.zt-0.55],[x,Fn.y,Fn.zt],Fn.r+0.02,10,'blk',1.4,0,1,null,0.2);
        cylF([x,Fn.y,RZ+1.05],[x,Fn.y,RZ+2.05],Fn.r+0.015,10,'cream',0.2,0,0);
        for(let k=0;k<4;k++){ const a=k*Math.PI/2, c=Math.cos(a), q=Math.sin(a), R=Fn.r+0.045, P=(u,z)=>[x+c*R-q*u,Fn.y+q*R+c*u,RZ+1.55+z];   // the livery: one white band, one diamond in the funnel's own paint
          fo([P(0,-0.42),P(0.36,0),P(0,0.42),P(-0.36,0)],'buff',-0.3,0.12,[c,q,0]); }
        cylF([x,Fn.y,Fn.zt],[x,Fn.y-0.10,Fn.zt+0.35],0.22,8,'iron',0.6,0,1,null,0.2); boxF([x,Fn.y,RZ+0.06],[Fn.r+0.12,Fn.r+0.12,0.06],'iron',0.3); }
      // the mast amidships: a pole, its crosstree, the radar, the masthead lights; a searchlight and a horn by each wheelhouse
      GR('funnel',gF); const gM=F.length; cylF([0,MAST.y,RZ],[0,MAST.y,MAST.zt],0.11,6,'buff',0,0,1,0.07);
      tubeF([-1.4,MAST.y,MAST.xtree],[1.4,MAST.y,MAST.xtree],0.045,'buff',0.1);
      for(const s of [-1,1]) tubeF([s*1.4,MAST.y,MAST.xtree],[s*2.6,MAST.y,RZ],0.018,'steel',-0.3);
      for(const e of [-1,1]){ boxF([0,e*0.36,RZ+2.80],[0.08,0.36,0.04],'steel',0.2); cylF([0,e*0.62,RZ+2.84],[0,e*0.62,RZ+3.00],0.12,6,'steel',0,0,1);
        boxF([0,e*0.62,RZ+3.08],[0.80,0.08,0.07],'cream',0.6); boxF([0,e*0.14,MAST.zt-0.46],[0.06,0.10,0.02],'steel',0.4); } GR('mast',gM);
      for(const s of [-1,1]) boxF([s*4.2,0,RZ+0.30],[0.45,0.60,0.30],'cream',0.5);                           // ventilators
    }

    // ================= THE WHEELHOUSES (level bridge), one each end ========================================
    TAG('bridge','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit' });
    { const g=F.length, D=WDOOR;
      fo([[-HXw,WYa,WZ0],[-HXw,WYa,WZ1],[-HXw,FYt,WZ1],[-HXw,FYb,WZ0]],'cream',-0.1,0,[-1,0,0]);
      fo([[HXw,WYa,WZ0],[HXw,FYb,WZ0],[HXw,FYt,WZ1],[HXw,WYa,WZ1]],'cream',-0.1,0,[1,0,0]);
      fo([[-HXw,FYt,WZ1],[HXw,FYt,WZ1],[HXw,FYb,WZ0],[-HXw,FYb,WZ0]],'cream',0.2,0,[0,1,0.1]);
      pY(F,-1,WYa,-HXw,D.x0,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x1,HXw,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x0,D.x1,D.z1,WZ1,'cream',-0.3);
      for(const [xa,xb,za,zb] of [[D.x0-0.06,D.x0,WZ0,D.z1+0.06],[D.x1,D.x1+0.06,WZ0,D.z1+0.06],[D.x0,D.x1,D.z1,D.z1+0.06],[D.x0,D.x1,WZ0,D.z0]])
        pY(F,-1,WYa-0.012,xa,xb,za,zb,'steel',-0.4,0.03);
      const ry=(WZ1-WZ0), rz=(FYb-FYt), rn=Math.hypot(ry,rz), nY=ry/rn, nZ=rz/rn;
      const gW=F.length; for(const [xa,xb] of W_FRONT)
        glaze((pr)=>((x,z)=>[x, yFront(z)+nY*pr, z+nZ*pr]), [0,nY,nZ], xa,xb, GZ0,GZ1, 0.3, 0.06);
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE)
        glaze((pr)=>((y,z)=>[side*(HXw+pr),y,z]), [side,0,0], ya,yb, GZ0,GZ1, -0.3);
      GR('house',gW);
      for(const [xa,xb] of W_AFT)
        glaze((pr)=>((x,z)=>[x,WYa-pr,z]), [0,-1,0], xa,xb, GZ0,GZ1, -0.3);
      mirY(g);
      // the -y wheelhouse's door, drawn shut (the +y one's leaf is doorFaces)
      pY(F,1,-WYa+0.03,D.x0,D.x1,D.z0,D.z1,'cream',-0.5,0.03);
      fo(ngon(8,0.19,(a,b)=>[(D.x0+D.x1)/2+a,-WYa+0.05,lerp(D.z0,D.z1,0.70)+b]),'steel',-0.2,0.04,[0,1,0]); fo(ngon(8,0.13,(a,b)=>[(D.x0+D.x1)/2+a,-WYa+0.06,lerp(D.z0,D.z1,0.70)+b]),'glas',-0.3,0.05,[0,1,0]); }
    TAG('top','roof');
    { const g=F.length, x=HXw+0.16, ya=WYa-0.16, yf=FYb+0.36;
      pZ(F,1,ROOFZ,-x,x,ya,yf,'cream',0.45);
      pY(F,-1,ya,-x,x,WZ1,ROOFZ,'cream',0.3); pY(F,1,yf,-x,x,WZ1,ROOFZ,'cream',0.6);
      pX(F,-1,-x,ya,yf,WZ1,ROOFZ,'cream',0.3); pX(F,1,x,ya,yf,WZ1,ROOFZ,'cream',0.3);
      pZ(F,-1,WZ1,-x,x,ya,yf,'cream',-1.8);
      mirY(g); }
    TAG('top','fit');
    { const g=F.length, z=ROOFZ;
      cylF([1.5,6.9,z],[1.5,6.9,z+0.28],0.06,5,'steel',0,0,1);                                                // the searchlight's post
      cylF([-1.5,6.6,z+0.17],[-1.5,7.2,z+0.17],0.065,6,'steel',0.1,0,1,0.12);                                 // the horn
      tubeF([-2.2,5.7,z],[-2.2,5.6,z+2.2],0.02,'steel',0.2); boxF([-2.2,5.7,z+0.07],[0.06,0.06,0.07],'iron',0.3);
      // sidelights on their screens at the roof's edges, the same each end: red to port, green to starboard as she goes +y
      for(const side of [-1,1]){ boxF([side*(HXw+0.02),7.0,z+0.02],[0.16,0.32,0.02],'iron',0.3); pX(F,-side,side*(HXw-0.12),6.68,7.32,z+0.02,z+0.30,'iron',0.6,0.03); }
      mirY(g); }
    TAG();

    // ================= THE SECOND SHIP'S OWN: all of it over the car deck, inside the first ship's walk ======
    const at=F.length, both=(fn)=>{ const g=F.length; fn(); mirY(g); };
    TAG('hull','trim');
    for(const side of [-1,1]) for(const y of [-21.5,21.5]) namePlate(side,y,'cream','cove',-0.2);
    TAG('house','wall',{ glas:'trim', iron:'trim' });                                                         // the lounge: three long windows and a square one between, each side
    for(const s of [-1,1]) for(const [a,b] of [[-7.9,-4.1],[-3.3,-2.1],[-1.6,1.6],[2.1,3.3],[4.1,7.9]]) glaze((pr)=>((y,z)=>[s*(LX+pr),y,z]), [s,0,0], a,b, PD+0.95,PD+2.05, -0.3, 0.10);
    for(let i=at;i<F.length;i++) if(F[i].mat==='glas') F[i].lit=1;                                            // the lounge's glass: what shines at night
    TAG('house','fit',{ cream:'tall', cove:'tall', steel:'tall' });
    for(const [x,y] of RAFTS){ boxF([x,y,PD+0.40],[0.60,0.30,0.40],'wood',0); boxF([x,y,PD+0.80],[0.64,0.34,0.03],'wood',1.2); boxF([x,y-0.31,PD+0.5],[0.10,0.02,0.05],'iron',0.8,0.03); }   // deck lockers where the first has raft canisters
    both(()=>{ const x0=-7.15, x1=-2.35, ya=9.12, yb=12.86, za=PD+2.45, zb=PD+2.15, n=8;                      // a striped awning over the benches, on the port side of each end deck
      for(let k=0;k<n;k++){ const a=lerp(x0,x1,k/n), b=lerp(x0,x1,(k+1)/n), m=k%2?'cream':'cove'; fo([[a,ya,za],[b,ya,za],[b,yb,zb],[a,yb,zb]],m,k%2?0:0.2,0,[0,0.1,1]); fo([[a,yb,zb-0.22],[b,yb,zb-0.22],[b,yb,zb],[a,yb,zb]],m,0.2,0.01,[0,1,0]); fo([[a,ya,za-0.02],[b,ya,za-0.02],[b,yb,zb-0.02],[a,yb,zb-0.02]],'dark',-0.2,0,[0,0,-1]); }
      for(const x of [x0,x1]){ fo([[x,ya,za],[x,yb,zb],[x,yb,zb-0.22],[x,ya,za-0.22]],'cove',0.2,0,[x<-5?-1:1,0,0]); tubeF([x,yb,PD],[x,yb,zb],0.035,'steel',0.2); } });
    TAG('foredeck','fit',{ buff:'tall', blk:'tall', cove:'tall', cream:'tall', safe:'tall', steel:'tall' });
    for(const s of [-1,1]){ const x=s*5.02, z0=RZ, z1=RZ+2.35, hx=0.62, hy=0.78, wing=1.95;                   // the funnels: square, short, under a broad smoke wing that starts above head height
      boxF([x,0,RZ+0.05],[0.74,0.81,0.05],'iron',0.3); boxF([x,0,(z0+z1)/2],[hx,hy,(z1-z0)/2],'buff',0); boxF([x,0,RZ+1.35],[hx+0.015,hy+0.015,0.42],'cream',0.2,0.02);
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const P=(u,z)=>[x+dx*(hx+0.05)-dy*u,dy*(hy+0.05)+dx*u,RZ+1.35+z]; fo([P(0,-0.36),P(0.31,0),P(0,0.36),P(-0.31,0)],'buff',-0.3,0.12,[dx,dy,0]); }
      boxF([x,0,z1+0.12],[hx+0.08,wing,0.12],'blk',1.6); for(const e of [-1,1]) fo([[x-hx,e*hy,z1-0.55],[x+hx,e*hy,z1-0.55],[x+hx,e*wing,z1],[x-hx,e*wing,z1]],'blk',1.0,0,[0,e,-0.6]);
      for(const e of [-1,1]) cylF([x,e*0.36,z1+0.24],[x,e*0.36,z1+0.62],0.17,8,'iron',0.7,0,1,null,0.4); }
    cylF([0,0,RZ],[0,0,MAST.zt],0.09,6,'steel',0.2,0,1,0.07);                                                // the mast: four long legs off the wheelhouse roofs, a double yard, the radars high
    for(const e of [-1,1]) for(const sx of [-1,1]) tubeF([sx*1.95,e*5.55,ROOFZ],[sx*0.12,e*0.20,MAST.zt-0.75],0.075,'buff',0.1);
    for(const e of [-1,1]){ tubeF([-1.28,e*3.56,ROOFZ+0.70],[1.28,e*3.56,ROOFZ+0.70],0.045,'buff',0.2); boxF([0,e*3.56,ROOFZ+0.84],[0.62,0.07,0.07],'cream',0.6); boxF([0,e*0.14,MAST.zt-0.46],[0.06,0.10,0.02],'steel',0.4); }
    for(const z of [MAST.zt-0.95,MAST.zt-1.45]) tubeF([-0.9,0,z],[0.9,0,z],0.035,'steel',0.2);
    for(const s of [-1,1]){ const yc=s*4.35, xc=s*7.56, L2=2.65, Z=RZ+0.42;                                   // a lifeboat a side in its davits, swung out 0.7 m past her side, 8 m over the water, so she shows from dead ahead too: to starboard toward the bow, to port toward the stern
      const R=[[-1,0.10,0.30],[-0.80,0.48,0.08],[-0.4,0.64,0],[0.4,0.64,0],[0.80,0.48,0.08],[1,0.10,0.30]];
      for(let k=0;k+1<R.length;k++){ const [a,wa,ka]=R[k], [b,wb,kb]=R[k+1], ya=yc+a*L2, yb=yc+b*L2;
        for(const t of [-1,1]){ fo([[xc+t*wa,ya,Z+0.62],[xc+t*wb,yb,Z+0.62],[xc+t*wb*0.45,yb,Z+kb],[xc+t*wa*0.45,ya,Z+ka]],'cream',0.4,0,[t,0,-0.3]); fo([[xc+t*wa,ya,Z+0.50],[xc+t*wb,yb,Z+0.50],[xc+t*wb,yb,Z+0.62],[xc+t*wa,ya,Z+0.62]],'cove',0.4,0.02,[t,0,0]); }
        fo([[xc-wa,ya,Z+0.62],[xc+wa,ya,Z+0.62],[xc,ya,Z+1.02-0.5*ka],[xc,ya,Z+1.02-0.5*ka]].slice(0,3),'safe',0,0,[0,a<0?-1:1,0.2]);
        for(const t of [-1,1]) fo([[xc+t*wa,ya,Z+0.62],[xc+t*wb,yb,Z+0.62],[xc,yb,Z+1.02-0.5*kb],[xc,ya,Z+1.02-0.5*ka]],'safe',t<0?0.6:0.2,0,[t,0,1]); }
      for(const e of [-1,1]){ const y=yc+e*1.95, xi=s*5.94; tubeF([xi,y,RZ],[xi,y,RZ+1.65],0.075,'steel',0.4); tubeF([xi,y,RZ+1.65],[xc,y,RZ+2.05],0.07,'steel',0.5); tubeF([xc,y,RZ+2.05],[xc,y,Z+0.95],0.02,'iron',0.6); } }
    TAG('bridge','wall',{ glas:'trim', iron:'trim' });                                                        // three wide windows ahead, two long ones a side
    both(()=>{ const ry=WZ1-WZ0, rz=FYb-FYt, rn=Math.hypot(ry,rz), nY=ry/rn, nZ=rz/rn;
      for(const [xa,xb] of [[-2.40,-1.0],[-0.80,0.80],[1.0,2.40]]) glaze((pr)=>((x,z)=>[x,yFront(z)+nY*pr,z+nZ*pr]), [0,nY,nZ], xa,xb, GZ0,GZ1, 0.3, 0.06);
      for(const side of [-1,1]) for(const [ya,yb] of [[5.65,6.75],[6.95,8.12]]) glaze((pr)=>((y,z)=>[side*(HXw+pr),y,z]), [side,0,0], ya,yb, GZ0,GZ1, -0.3); });
    TAG('top','fit',{ cream:'tall', cove:'tall', glas:'trim' });
    both(()=>{ boxF([0,6.95,ROOFZ+0.30],[0.85,0.95,0.30],'cream',0.2); boxF([0,6.95,ROOFZ+0.63],[0.95,1.05,0.04],'cove',0.6); pY(F,1,7.905,-0.65,0.65,ROOFZ+0.16,ROOFZ+0.46,'glas',0.2,0.03); for(const s of [-1,1]) pX(F,s,s*0.855,6.3,7.6,ROOFZ+0.16,ROOFZ+0.46,'glas',-0.2,0.03); });   // a lookout's box on each roof
    TAG();
    for(let i=at;i<F.length;i++) if(!F[i].grp) F[i].grp='sister';
    SIS.push.apply(SIS, F.splice(at));
  })();

  // ================= THE PARTS THAT MOVE =================================================================
  const r3=(v)=>Math.round(v*1000)/1000;
  const pushAll=(out,a)=>{ for(const f of a) out.push(f); };
  // ---- the ramps (tag 2 the +y one, state rampBow; tag 3 the -y one, state rampStern): each hinged on the car deck's
  //      end between its posts; up and dogged it leans 20 deg outboard of plumb, down it lies 8 deg below the deck on the linkspan
  const rampAngle=(t)=>lerp(RAMP.upDeg,RAMP.downDeg,t)*DEG;
  const rampTip=(t,e)=>{ const a=rampAngle(t); return { x:0, y:(e||1)*(YE+RAMP.len*Math.cos(a)), z:DECK+RAMP.len*Math.sin(a) }; };
  function rampFaces(t, e, tagN, out){
    const from=out.length, a=rampAngle(t), c=Math.cos(a), sn=Math.sin(a), R=RAMP, hw=R.hw, len=R.len;
    const P=(x,s,o)=>[x, e*(YE+s*c-o*sn), DECK+s*sn+o*c];  // s along the ramp from its hinge, o off its inner (upper) face
    const up=[0,-e*sn,c], fw=[0,e*c,sn];
    faceO(out,[P(-hw,0,0),P(hw,0,0),P(hw,len,0),P(-hw,len,0)],'deck',-0.2,0,up);                              // the road
    faceO(out,[P(-hw,0,-R.th),P(hw,0,-R.th),P(hw,len,-R.th),P(-hw,len,-R.th)],'hull',0.9,0,[0,e*sn,-c]);      // the outside: the hull's paint
    for(const s of [-1,1]) faceO(out,[P(s*hw,0,-R.th),P(s*hw,len,-R.th),P(s*hw,len,0.30),P(s*hw,0,0.30)],'hull',0.2,0,[s,0,0]);
    faceO(out,[P(-hw,len,-R.th),P(hw,len,-R.th),P(hw,len,0),P(-hw,len,0)],'iron',0.5,0,fw);                   // the toe
    for(let s=0.35; s<len-0.3; s+=0.55)                                                                       // the tread bars
      faceO(out,[P(-hw+0.40,s,0.02),P(hw-0.40,s,0.02),P(hw-0.40,s+0.16,0.02),P(-hw+0.40,s+0.16,0.02)],'deck',1.3,0.02,up);
    for(const s of [-1,1]){                                                                                   // the side girders, the hinge lugs, the wires to the posts
      faceO(out,[P(s*(hw-0.22),0.05,0.30),P(s*hw,0.05,0.30),P(s*hw,len,0.30),P(s*(hw-0.22),len,0.30)],'hull',1.2,0,up);
      faceO(out,[P(s*(hw-0.22),0.05,0),P(s*(hw-0.22),len,0),P(s*(hw-0.22),len,0.30),P(s*(hw-0.22),0.05,0.30)],'hull',-0.4,0,[-s,0,0]);
      faceO(out,[P(s*(hw-0.22),len,0),P(s*hw,len,0),P(s*hw,len,0.30),P(s*(hw-0.22),len,0.30)],'hull',0.6,0,fw);
      pushAll(out, box([s*2.0,e*(YE-0.04),DECK+0.03],[0.25,0.14,0.09],'iron',0.3,0.02));
      pushAll(out, tube(P(s*(hw-0.11),len*0.82,0.32),[s*(RW+0.35),e*(YE-0.45),PZ+0.16],0.03,'steel',-0.3)); }
    stampTags(out, from, out.length, 'main_deck', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=tagN;
  }
  // the vehicles are pieces of their own (ferry/loads.json): she carries none in her own faces
  const SLOTS_V=[];
  function vehicleFaces(){}
  // ---- the leaf: a weather-tight door, hinged on a jamb, swinging aft (the side dragger's, verbatim) ----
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

  // ================= WEAR: flat marks laid on her plates, in two ages =====================================
  // a small even spread from whole numbers: no clock, no hidden seed
  const h01=(a,b)=>{ let h=(Math.imul(a|0,374761393)+Math.imul(b|0,668265263))|0; h=Math.imul(h^(h>>>13),1274126177); return ((h^(h>>>16))>>>0&0xffff)/65536; };
  function wearFaces(age, out){
    const tired=age==='tired', light=age==='light', O=[], put=(lv,ro,fn)=>{ const at=out.length; fn(); stampTags(out,at,out.length,lv,ro); };
    // a mark on her side between two y and two z, its lower edge narrowed by `taper`
    const side=(sd,y0,y1,z0,z1,mat,b,off,db,taper)=>{ const m=(y0+y1)/2, t=taper==null?1:taper, a=m+(y0-m)*t, c=m+(y1-m)*t, H=(y,z)=>onHull(sd,uOf(y),z,off);
      faceO(out,[H(a,z0),H(c,z0),H(y1,z1),H(y0,z1)],mat,b,db,[sd,0,0]); };
    const flat=(x0,x1,y0,y1,z,mat,b,db)=>faceO(out,[[x0,y0,z],[x1,y0,z],[x1,y1,z],[x0,y1,z]],mat,b,db||0.01,[0,0,1]);
    put('hull','trim',()=>{
      for(const sd of [-1,1]){
        // plate seams: two long ones, and butts staggered strake by strake
        for(const z of [3.62,4.56]) for(let y=-28; y<28; y+=4) side(sd,y,y+4,z-0.025,z+0.025,'hull',-0.4,0.006,0.012);
        [[2.72,3.60],[3.64,4.54],[4.58,5.43]].forEach(([a,b],k)=>{ for(let y=-26+k*1.4; y<27; y+=4.2) side(sd,y-0.025,y+0.025,a,b,'hull',-0.4,0.006,0.012); });
        // plates painted at different times: a step lighter or darker, whole plates only
        for(const [k,i,b] of [[0,2,0.1],[1,4,1.9],[2,9,0.1],[1,10,0.1],[0,7,1.9],[2,1,1.9]]){ const y=-26+k*1.4+i*4.2, z=[[2.72,3.60],[3.64,4.54],[4.58,5.43]][k]; if((sd>0)===(i%2===0)) side(sd,y+0.03,y+4.17,z[0],z[1],'hull',b,0.004,0.006); }
        // the mended plate: new steel, fresh paint, its weld showing
        if(!light){ const y=sd>0?8.9:-19.4; side(sd,y-0.05,y+2.65,3.52,4.68,'hull',-0.5,0.008,0.014); side(sd,y,y+2.6,3.58,4.62,'hull',2.0,0.012,0.018); }
        // rust from the freeing ports, longest at the ends where the water leaves her
        for(const y of [-24,-19,-15,15,19,24]) for(let k=0;k<(tired?3:light?1:2);k++){ const o=(h01(y,k+sd)-0.5)*0.6, w=0.07+0.09*h01(k,y+sd), l=(tired?0.9:0.45)+0.7*h01(y+k,sd+7); side(sd,y+o-w,y+o+w,DECK+0.04-l,DECK+0.05,'rust',0.9,0.014,0.02,0.35); }
        // the scuffed strake under the rubber: long bare streaks where she lies on the dolphins
        for(let k=0;k<(tired?22:light?7:13);k++){ const y=-21+42*h01(k,sd+3), l=0.7+3.4*h01(k,sd+5), z=4.72+0.62*h01(k,sd+9); side(sd,y,y+l,z,z+0.05,'steel',-1.7,0.014,0.02); }
        for(let k=0;k<(tired?9:light?1:4);k++){ const y=-20+40*h01(k,sd+13), z=4.9; side(sd,y,y+0.5,z,z+0.22,'rust',0.4,0.016,0.024,0.6); }
        // the waterline: a green rim over the boot
        for(let y=-28; y<28; y+=2) side(sd,y,y+2,2.50,2.56+0.10*h01(y,sd+21),'green',0.2,0.010,0.015);
        if(tired){ for(let k=0;k<12;k++){ const y=-25+50*h01(k,sd+31), l=0.5+1.4*h01(k,sd+33); side(sd,y-0.12,y+0.12,3.0,3.0+l,'rust',0.3,0.013,0.018,0.4); } }
        // rust weeps from the casing's portlights and scupper lips
        for(let y=-11.5; y<=11.5; y+=2.3) if(tired||h01(y*10,sd+41)<(light?0.12:0.4)) faceO(out,[[sd*7.42,y-0.05,6.30],[sd*7.42,y+0.03,6.30],[sd*7.42,y+0.10,7.22],[sd*7.42,y-0.12,7.22]],'rust',tired?1.2:2.0,0.02,[sd,0,0]);
        // the casing's plates
        for(let y=-10.35; y<11; y+=2.3) faceO(out,[[sd*7.41,y-0.02,6.14],[sd*7.41,y+0.02,6.14],[sd*7.41,y+0.02,8.78],[sd*7.41,y-0.02,8.78]],'cream',-1.0,0.012,[sd,0,0]);
        for(const y of [-10.33,3.47]) faceO(out,[[sd*7.408,y,6.14],[sd*7.408,y+2.26,6.14],[sd*7.408,y+2.26,8.78],[sd*7.408,y,8.78]],'cream',-1.0,0.008,[sd,0,0]);
      } });
    put('main_deck','trim',()=>{
      // the car deck: plates, the paths the wheels keep to, bare steel at the ramps, oil under where engines stand
      const z=DECK+0.002; for(let y=-26; y<=26; y+=3.25){ const x=dwY(y)-0.05; flat(-x,x,y-0.02,y+0.02,z,'deck',-1.5); }
      for(const x of [-5.3,-2.7,2.7,5.3]) for(let y=-19.5; y<19; y+=6.5) flat(x-0.02,x+0.02,y,y+6.5,z,'deck',-1.5);
      for(const [a,b,c,d,t] of [[-5.28,-2.72,-19.48,-16.27,0.7],[2.72,5.28,13.02,16.23,0.7],[-2.68,2.68,16.27,19.48,-1.3],[0.1,2.68,-22.7,-19.52,0.7]]) flat(a,b,c,d,z-0.0005,'deck',t,0.006);
      for(const [li,x] of LANES.entries()) for(const s of [-0.72,0.72]){ const inner=li===1||li===2, w=inner?0.20:0.14, ye=inner?26:18.5, m=(x+s);
        for(let y=-ye; y<ye; y+=6.5) flat(m-w,m+w,y,Math.min(ye,y+6.5),z+0.0005,'deck',inner?-1.4:-1.2,0.012);
        if(!inner) for(const e of [-1,1]){ const tx=Math.sign(x)*(1.5)+s, q=[[m-w,e*ye,z+0.0005],[m+w,e*ye,z+0.0005],[tx+w,e*26,z+0.0005],[tx-w,e*26,z+0.0005]]; faceO(out,q,'deck',-1.2,0.012,[0,0,1]); } }
      for(const e of [-1,1]) for(const x of [-1.9,-0.7,0.9,2.1]) flat(x-0.22,x+0.22,Math.min(e*26.2,e*28.9),Math.max(e*26.2,e*28.9),z+0.001,'deck',1.4,0.014);
      for(let k=0;k<(tired?16:light?4:9);k++){ const li=k%4, x=LANES[li]+(h01(k,51)-0.5)*0.4, y=-17+34*h01(k,53), r=0.14+0.16*h01(k,55); faceO(out,ngon(7,r,(a,b)=>[x+a,y+b*1.3,z+0.0015]),'iron',0.2,0.015,[0,0,1]); }
      if(tired) for(let k=0;k<10;k++){ const x=-6+12*h01(k,61), y=-24+48*h01(k,63); if(Math.abs(x)<dwY(y)-0.5) flat(x-0.3,x+0.3,y-0.2,y+0.25,z+0.001,'rust',-0.2,0.014); }
    });
    put('house','trim',()=>{
      // the promenade: plates, and the way people walk it, from stair head to lounge door to the rail
      const z=PD+0.002; for(let y=-12; y<=12; y+=3) for(const s of [-1,1]) flat(Math.min(s*5.82,s*7.36),Math.max(s*5.82,s*7.36),y-0.02,y+0.02,z,'deck',-1.0);
      for(const e of [-1,1]){ for(const x of [-4.9,-2.45,0,2.45,4.9]) flat(x-0.02,x+0.02,Math.min(e*9.05,e*12.95),Math.max(e*9.05,e*12.95),z,'deck',-1.0); flat(-7.3,7.3,Math.min(e*11,e*11.04),Math.max(e*11,e*11.04),z,'deck',-1.0);
        flat(-1.1,1.1,Math.min(e*9.05,e*10.96),Math.max(e*9.05,e*10.96),z+0.0005,'deck',1.4,0.012); flat(2.47,4.88,Math.min(e*11.06,e*12.9),Math.max(e*11.06,e*12.9),z-0.0005,'deck',-0.7,0.006); }
      for(const s of [-1,1]) for(const y of [-6.9,-0.9,5.1]) faceO(out,[[s*(LX+0.01),y-0.10,PD+0.2],[s*(LX+0.01),y+0.02,PD+0.2],[s*(LX+0.01),y+0.06,PD+0.92],[s*(LX+0.01),y-0.10,PD+0.92]],'rust',tired?0.8:1.6,0.02,[s,0,0]);
    });
    put('foredeck','trim',()=>{
      // the bridge deck: laid in sheets, two of them newer; soot where the funnels' smoke comes down; the watch's path between the houses
      const z=RZ+0.002, X=[-5.98,-3.6,-1.2,1.2,3.6,5.98], Y=[-9.18,-6.12,-3.06,0,3.06,6.12,9.18];
      for(let i=0;i<5;i++) for(let j=0;j<6;j++){ const b=[0,0,1.35,0,-0.55,0,0,1.35,-0.55][(i*4+j*7)%9]; if(b) flat(X[i],X[i+1],Y[j],Y[j+1],z-0.0005,'deck',b,0.006); }
      for(const x of X.slice(1,-1)) flat(x-0.02,x+0.02,-9.18,9.18,z,'deck',-1.0,0.008); for(const y of Y.slice(1,-1)) flat(-5.98,5.98,y-0.02,y+0.02,z,'deck',-1.0,0.008);
      for(const s of [-1,1]) for(const [a,b,c,d] of [[-0.9,-0.2,1.0,1.5],[-1.1,0.5,1.5,2.2],[-0.5,0.9,2.2,2.7]]) flat(s*5+a,s*5+b,c,d,z+0.001,'deck',-0.6,0.010);
      flat(0.0,0.62,-5.2,5.2,z+0.001,'deck',1.35,0.011);
      for(const s of [-1,1]) for(const y of [-8.2,-2.6,4.1]) faceO(out,[[s*(RDX+0.01),y-0.08,LZ1+0.01],[s*(RDX+0.01),y+0.08,LZ1+0.01],[s*(RDX+0.01),y+0.08,RZ],[s*(RDX+0.01),y-0.08,RZ]],'rust',1.0,0.02,[s,0,0]);
    });
    put('top','trim',()=>{
      for(const e of [-1,1]){ const z=ROOFZ+0.002, P=(y0,y1)=>[Math.min(e*y0,e*y1),Math.max(e*y0,e*y1)];
        for(const x of [-0.92,0.92]) flat(x-0.02,x+0.02,...P(5.26,8.74),z,'cream',-1.1); { const q=P(6.98,7.02); flat(-2.74,2.74,q[0],q[1],z,'cream',-1.1); }
        { const q=P(5.26,6.98); flat(e>0?-2.74:0.94,e>0?-0.94:2.74,q[0],q[1],z-0.0005,'cream',-0.7,0.006); } { const q=P(7.02,8.74); flat(-0.9,0.9,q[0],q[1],z-0.0005,'cream',-0.7,0.006); }
        for(const x of [-2.1,1.9]) faceO(out,[[x-0.06,e*8.77,WZ1-0.0],[x+0.06,e*8.77,WZ1-0.0],[x+0.08,e*8.77,ROOFZ],[x-0.08,e*8.77,ROOFZ]],'rust',1.0,0.02,[0,e,0]); }
    });
  }
  // ================= WINTER AND DECEMBER ==================================================================
  // snow lies on what nobody walks: house tops, rails, the rail caps, the rafts; the car deck is swept, its snow lies along the bulwarks
  function winterFaces(s, out){
    const put=(lv,ro,fn)=>{ const at=out.length; fn(); stampTags(out,at,out.length,lv,ro); };
    const drift=(x0,x1,y0,y1,z,h,b)=>pushAll(out,slab([(x0+x1)/2,(y0+y1)/2,z+h/2],[(x1-x0)/2,(y1-y0)/2,h/2],'snow',b==null?-1.6:b-2.0,-1.3));
    const heap=(pts,z,b)=>faceO(out,pts.map(p=>[p[0],p[1],z]),'snow',b,0.02,[0,0,1]);
    put('top','trim',()=>{ for(const e of [-1,1]){ const y0=Math.min(e*5.3,e*8.55), y1=Math.max(e*5.3,e*8.55); drift(-2.7,2.7,y0,y1,ROOFZ,0.10); heap([[-2.3,y0+0.3],[1.2,y0+0.2],[2.2,y0+1.1],[0.4,y0+1.7],[-1.9,y0+1.4]],ROOFZ+0.105,0.5); heap([[-1.2,y0+2.1],[1.9,y0+1.9],[2.5,y0+2.8],[-0.6,y0+3.0]],ROOFZ+0.105,-1.6); heap([[-2.6,y0+2.0],[-1.6,y0+2.2],[-1.9,y0+3.0],[-2.6,y0+3.1]],ROOFZ+0.106,0.5); } });
    put('foredeck','trim',()=>{ for(const e of [-1,1]) for(const [a,b,c,d] of [[-5.85,-3.0,2.2,9.0],[3.0,5.85,2.2,9.0],[-5.85,-1.0,1.0,2.2],[1.3,4.1,1.0,2.2]]) drift(a,b,Math.min(e*c,e*d),Math.max(e*c,e*d),RZ,0.08);
      for(const e of [-1,1]) for(const [x,y,w,h,b] of [[-5.2,3.4,1.7,1.9,0.5],[-4.6,6.4,1.3,1.5,-1.6],[3.4,2.8,1.4,1.6,-1.6],[4.1,5.6,1.5,2.4,0.5],[-3.6,1.2,1.8,0.7,0.5]]) heap([[x,e*y],[x+w*0.8,e*(y+0.15)],[x+w,e*(y+h*0.7)],[x+w*0.5,e*(y+h)],[x-0.2,e*(y+h*0.6)]],RZ+0.085,b);
      for(const x of [-5.92,5.92]) for(let y=-9; y<9; y+=2) drift(x-0.05,x+0.05,y+0.1,y+1.9,RZ+1.0,0.07,0.6); for(const s2 of [-1,1]) drift(s2*4.2-0.42,s2*4.2+0.42,-0.55,0.55,RZ+0.6,0.09); });
    put('house','trim',()=>{ for(const x of [-7.3,7.3]) for(let y=-12.8; y<12; y+=2.14) drift(x-0.05,x+0.05,y+0.1,y+2.0,PD+1.05,0.07,0.6); for(const y of [-12.9,12.9]) for(let x=-7.2; x<6; x+=2.08) drift(x+0.1,x+1.9,y-0.05,y+0.05,PD+1.05,0.07,0.6);
      for(const [x,y] of RAFTS) drift(x-0.55,x+0.55,y-0.18,y+0.18,PD+0.82,0.09); for(const e of [-1,1]) for(const x of [-3.6,-6.0]) drift(x+0.15,x+1.85,e*11.3-0.2,e*11.3+0.2,PD+0.46,0.07);
      for(const e of [-1,1]) for(const [a,b] of [[5.0,7.1],[-2.3,-1.4]]) heap([[a,e*9.4],[b,e*9.3],[b,e*12.2],[a+0.4,e*12.6]],PD+0.01,0.2); });
    put('main_deck','trim',()=>{ for(const sd of [-1,1]) for(const e of [-1,1]) for(let y=13.4; y<27.4; y+=2){ const a=e*y, b=e*(y+2), xa=dwY(a), xb=dwY(b), w=0.25+0.35*h01(y*3,sd+e*5), v=0.25+0.35*h01(y*3+6,sd+e*5);
        faceO(out,[[sd*xa,a,DECK+0.34],[sd*xb,b,DECK+0.34],[sd*(xb-v),b,DECK+0.03],[sd*(xa-w),a,DECK+0.03]],'snow',0.2,0.02,[-sd*0.4,0,1]); } });
    put('hull','trim',()=>{ const up=(y)=>{ const t=clamp01((Math.abs(y)-19)/6); return 0.85*t*t*(3-2*t); }; for(const sd of [-1,1]) for(let y=-27.8; y<27; y+=1.6){ if(Math.abs(y+0.8)<13) continue; const A=skin(sd,uOf(y),1), B=skin(sd,uOf(y+1.5),1), za=SD+up(y)+0.02, zb=SD+up(y+1.5)+0.02;
        faceO(out,[[A[0],y,za+0.05],[B[0],y+1.5,zb+0.05],[B[0]-sd*0.16,y+1.5,zb+0.05],[A[0]-sd*0.16,y,za+0.05]],'snow',0.8,0.02,[0,0,1]); faceO(out,[[A[0]+sd*0.02,y,za-0.03],[B[0]+sd*0.02,y+1.5,zb-0.03],[B[0]+sd*0.02,y+1.5,zb+0.05],[A[0]+sd*0.02,y,za+0.05]],'snow',0,0.02,[sd,0,0]); }
      for(const sd of [-1,1]) for(const e of [-1,1]) drift(sd*(RW+0.55)-0.5,sd*(RW+0.55)+0.5,e*(YE-0.45)-0.4,e*(YE-0.45)+0.4,PZ+0.16,0.10); });
    // ice along the ramps' edges and under the promenade
    put('main_deck','part',()=>{ for(const [t,e] of [[s.rampBow,1],[s.rampStern,-1]]){ const at=out.length, a=rampAngle(t), c=Math.cos(a), sn=Math.sin(a), P=(x,q,o)=>[x,e*(YE+q*c-o*sn),DECK+q*sn+o*c];
        for(const sd of [-1,1]) for(let k=0;k<5;k++){ const q0=0.2+k*0.58, w=0.14+0.22*h01(k,sd+e*3); faceO(out,[P(sd*3.17,q0,0.025),P(sd*(3.17-w),q0+0.1,0.025),P(sd*(3.17-w*0.6),q0+0.5,0.025),P(sd*3.17,q0+0.56,0.025)],'ice',1.0,0.03,[0,-e*sn,c]); }
        if((e>0?s.rampBow:s.rampStern)>0.5) for(let k=0;k<7;k++) faceO(out,[P(-3.1+k*0.9,RAMP.len,-0.02),P(-2.9+k*0.9,RAMP.len,-0.02),P(-3.0+k*0.9,RAMP.len+0.01,-0.2-0.25*h01(k,e+9))],'ice',1.0,0.03,[0,e*c,sn]);
        for(let i=at;i<out.length;i++) out[i].tag=e>0?2:3; } });
    put('house','trim',()=>{ for(const sd of [-1,1]) for(let k=0;k<16;k++){ const y=-12.6+k*1.64+0.5*h01(k,sd+71), l=0.18+0.4*h01(k,sd+73); faceO(out,[[sd*7.43,y-0.06,PD-0.2],[sd*7.43,y+0.06,PD-0.2],[sd*7.43,y,PD-0.2-l]],'ice',1.4,0.03,[sd,0,0]); } });
    if(s.season==='december') put('bridge','trim',()=>{ for(const e of [-1,1]){ const R=0.42, cz=WZ0+0.52, P=(r,a)=>[r*Math.cos(a),e*(FYb+0.10),cz+r*Math.sin(a)];            // a wreath under each wheelhouse's windows
        for(let k=0;k<10;k++){ const a0=2*Math.PI*k/10, a1=2*Math.PI*(k+1)/10; faceO(out,[P(0.21,a0),P(R+(k%2)*0.05,a0),P(R+((k+1)%2)*0.05,a1),P(0.21,a1)],'green',k%2?0.5:1.4,0.06,[0,e,0]); }
        faceO(out,[[-0.20,e*(FYb+0.12),cz-0.30],[0.20,e*(FYb+0.12),cz-0.30],[0.13,e*(FYb+0.12),cz-0.52],[0,e*(FYb+0.12),cz-0.40],[-0.13,e*(FYb+0.12),cz-0.52]],'cove',1.2,0.08,[0,e,0]); }
      // the wire the bulbs hang on, from the mast to each house's brow
      for(const e of [-1,1]) pushAll(out,tube([0,e*0.05,MAST.xtree-0.1],[0,e*7.9,ROOFZ+0.75],0.014,'iron',0.4)); });
  }
  // December's lights as points: mast to houses, and along the promenade's rail. The game lights them; nothing glows in her paint
  function festive(){ const P=[], C=['warm','red','warm','green','warm','amber'], add=(x,y,z)=>P.push({ x:r3(x), y:r3(y), z:r3(z), colour:C[P.length%6], reach:1.2 });
    for(const e of [-1,1]) for(let k=1;k<=11;k++){ const t=k/12; add(0,e*lerp(0.05,7.9,t),lerp(MAST.xtree-0.1,ROOFZ+0.75,t)-0.10); }
    for(const x of [-7.3,7.3]) for(let y=-12.4; y<=12.41; y+=1.55) add(x,y,PD+0.98);
    return P; }

  function stateOf(o){
    o=o||{};
    return { ship:o.ship==='b'?'b':'a', age:o.age||(o.ship==='b'?'light':'kept'), season:o.season||'none', rampBow:clamp01(+o.rampBow||0), rampStern:clamp01(+o.rampStern||0), vehicles:clamp01(+o.vehicles||0),
             door:clamp01(+(o.doorOpen!=null?o.doorOpen:o.door)||0) };
  }
  const _asm=new Map();
  function assemble(s){
    const key=[r3(s.rampBow),r3(s.rampStern),s.age,s.season,s.ship].join('|');
    if(_asm.has(key)) return _asm.get(key);
    const dyn=[], SH=[];
    rampFaces(s.rampBow, 1, 2, dyn);
    rampFaces(s.rampStern, -1, 3, dyn);
    if(s.age!=='new') wearFaces(s.age, dyn);
    if(s.season!=='none') winterFaces(s, dyn);
    const own=new Set(['plate','rafts','lounge','funnel','mast','house']), A={ F:(s.ship==='b' ? F.filter(f=>!own.has(f.grp)).concat(SIS) : F).concat(dyn), SH };
    _asm.set(key,A); if(_asm.size>16) _asm.delete(_asm.keys().next().value);
    return A;
  }
  // ---- rasterizer (the side dragger's, verbatim, with the lobster boat's opt-in depth read) ---------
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
    if(opts.zbuf) opts.zbuf.set(zbuf);   // opt-in, for the wear checks (each pixel's effective depth), as the lobster boat's painter has it
    if(!opts.onlyTag && !opts.raw) _tidy(out);   // this kit's one addition to the fleet painter: no lone pixel leaves it
    return out;
  }
  // NO LONE PIXEL. A pixel whose tone none of its eight neighbours shares is a dot at 1x: it takes the tone most of its
  // neighbours wear (in reading order, so two lone neighbours settle together). A tone only ever comes from a
  // neighbour, so nothing new is mixed, and the silhouette never moves: only a pixel with no neighbour at all goes.
  // { raw:true } paints without it.
  function _tidy(out){
    const NB=[-W-1,-W,-W+1,-1,1,W-1,W,W+1], DX=[-1,0,1,-1,1,-1,0,1];
    for(let i=0;i<W*H;i++){ const c=out[i]; if(!c) continue;
      const x=i%W, n={}; let lone=true, best=null, bn=0;
      for(let k=0;k<8;k++){ const xx=x+DX[k], j=i+NB[k]; if(xx<0||xx>=W||j<0||j>=W*H) continue; const q=out[j]; if(!q) continue;
        if(q===c){ lone=false; break; } n[q]=(n[q]||0)+1; if(n[q]>bn){ bn=n[q]; best=q; } }
      if(lone) out[i]=best; }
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
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir}), true, A.SH));
  }
  // layers: painted WITH the hull, then masked to their own pixels (2 the +y ramp, 3 the -y ramp, 4 the vehicles)
  function layer(tagN){ return function(dir, opts){
    opts=norm(opts);
    const s=stateOf(opts), A=assemble(s);
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir, onlyTag:tagN}), true));
  }; }
  const renderRampBow=layer(2), renderRampStern=layer(3), renderVehicles=layer(4);
  const _scr=(dir,opts,pts)=>{ const B=camBasis(Object.assign({}, norm(opts), {dir})); return pts.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return { x:p.sx, y:p.sy }; }); };
  // nav lights as she goes +y: sidelights on the +y wheelhouse's roof, the stern light on the -y wheelhouse's brow, the masthead light.
  // Going -y the mirrored set (NAV_REV) serves.
  const NAV = { port:{ x:-(HXw+0.02), y:7.0, z:ROOFZ+0.14 }, star:{ x:HXw+0.02, y:7.0, z:ROOFZ+0.14 }, stern:{ x:0, y:-(FYb+0.28), z:ROOFZ+0.10 }, mast:{ x:0, y:0.16, z:MAST.zt-0.30 } };
  const NAV_REV = { port:{ x:HXw+0.02, y:-7.0, z:ROOFZ+0.14 }, star:{ x:-(HXw+0.02), y:-7.0, z:ROOFZ+0.14 }, stern:{ x:0, y:FYb+0.28, z:ROOFZ+0.10 }, mast:{ x:0, y:-0.16, z:MAST.zt-0.30 } };
  function navMounts(dir, opts){ const p=_scr(dir,opts,[NAV.port,NAV.star,NAV.stern,NAV.mast]); return { port:p[0], star:p[1], stern:p[2], mast:p[3] }; }

  // ---- the hull layout's shared helpers (the side dragger's, verbatim) --------------------------------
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
  // THE ROOMS: three levels, in one dir-free mesh (interiorFaces). Every face is turned to the side it is seen
  // from, tagged with its level, it:true.
  //   bridge  the two wheelhouses: the +y one (the console and the wheel, the helm chair, the chart table) and its mirror
  //   house   the passenger lounge: rows of benches either side of the aisle, the canteen counter at the +y end
  //   below   the crew's quarters in the hull to starboard: four berths, the mess table, the galley, the stair from the casing
  // ==================================================================================================
  // ---- the rooms' paints (the side dragger's ramps, value for value; dither 0) and builders (verbatim) -----
  const RM_RAMPS = {
    join:   ['#2e2016','#4a3423','#6a4c30','#8a6840','#a98656','#c4a474'],     // varnished joinery
    lino:   ['#22302c','#30423c','#42574f','#577067','#6f887e'],               // green deck lino
    linen:  ['#7f7c72','#a09c90','#bfbbad','#d9d5c6','#eeebe0'],               // sheets, pillows, charts
    blanket:['#3f1a1c','#5e2626','#7f3430','#9c4a3e','#b96a58'],               // grey-red wool blankets, cushions
    stone:  ['#33373a','#4d5356','#6b7275','#8d9496','#b0b6b7'],               // galley tops, the stove's plate
    cavity: ['#07090a','#0d1012','#14181b','#1b2024'],                         // wells, kneeholes
  };
  const RM_MATS = ['rm_join','rm_lino','rm_linen','rm_blanket','rm_stone','rm_cavity'];
  const _rmMats = { rm_join:{ ramp:RM_RAMPS.join, off:0, dith:0 },     rm_lino:{ ramp:RM_RAMPS.lino, off:0, dith:0 },
                    rm_linen:{ ramp:RM_RAMPS.linen, off:0, dith:0 },   rm_blanket:{ ramp:RM_RAMPS.blanket, off:0, dith:0 },
                    rm_stone:{ ramp:RM_RAMPS.stone, off:0, dith:0 },   rm_cavity:{ ramp:RM_RAMPS.cavity, off:0, dith:0 } };
  const RM_WT = 0.08;                                     // lining thickness: the rooms stand this far inside the plating
  // a five-faced box (no underside), every face turned out
  const rbox=(o,x0,x1,y0,y1,z0,z1,mat,bT,bS)=>{ const s=bS==null?0:bS;
    pZ(o,1,z1,x0,x1,y0,y1,mat,bT==null?0.4:bT); pY(o,-1,y0,x0,x1,z0,z1,mat,s-0.3); pY(o,1,y1,x0,x1,z0,z1,mat,s+0.1);
    pX(o,-1,x0,y0,y1,z0,z1,mat,s-0.1); pX(o,1,x1,y0,y1,z0,z1,mat,s-0.5); };
  const rtube=(o,A,B,rad,mat,b)=>{ for(const f of tube(A,B,rad,mat,b)) o.push(f); };
  // a wall in two bands: a joinery dado, painted lining over it
  const wallX=(o,side,x,ya,yb,z0,zt,zd)=>{ pX(o,side,x,ya,yb,z0,zd,'rm_join',-0.2); pX(o,side,x,ya,yb,zd,zt,'cream',0); };
  const wallY=(o,dir,y,xa,xb,z0,zt,zd)=>{ if(zd>z0) pY(o,dir,y,xa,xb,z0,Math.min(zd,zt),'rm_join',-0.3); if(zt>zd) pY(o,dir,y,xa,xb,Math.max(zd,z0),zt,'cream',-0.1); };
  // a flight of treads from (ya, za) to (yb, zb) between x0 and x1; only the treads between zLo and zHi
  function rmStair(o, x0, x1, ya, za, yb, zb, n, zLo, zHi, railX){
    const run=(yb-ya)/n, rise=(zb-za)/n, up=zb>za;
    for(let k=1;k<n;k++){ const z=za+rise*k; if(z<zLo-1e-6 || z>zHi+1e-6) continue;
      const y0=ya+run*(k-0.5), y1=y0+run;
      pZ(o,1,z,x0,x1,Math.min(y0,y1),Math.max(y0,y1),'rm_join',k%2?0.5:0.2);
      pY(o,up?-1:1,up?y0:y1,x0,x1,z-Math.abs(rise),z,'rm_join',-0.6); }
    const a=Math.max(0,Math.min(1,(zLo-za)/(zb-za))), b=Math.max(0,Math.min(1,(zHi-za)/(zb-za))), t0=Math.min(a,b), t1=Math.max(a,b);
    if(railX!=null && t1>t0+0.05){ const P=(t,h)=>[railX, ya+(yb-ya)*t, za+(zb-za)*t+h];
      rtube(o,P(t0,0.90),P(t1,0.90),0.025,'steel',0.2); rtube(o,P(t0,0),P(t0,0.90),0.02,'steel',-0.1); rtube(o,P(t1,0),P(t1,0.90),0.02,'steel',-0.1); }
  }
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

  const BR = { x:xwz(BR_F)-RM_WT, xAt:(z)=>xwz(z)-RM_WT, y0:WYa+RM_WT, z0:BR_F, zt:WZ1-0.06, yF:(z)=>yFront(z)-RM_WT, sill:BR_F+0.85 };
  const BW = { x:CR.x1, y0:CR.y0, y1:CR.y1, z0:CR.z0, zt:CR.zt };
  let _room=null, _wheel=null;
  function buildRooms(){
    const all=[], put=(arr,lv,ro)=>{ stampTags(arr,0,arr.length,lv,ro,null,true); for(const f of arr){ if(f.db==null) f.db=0; all.push(f); } };
    const mir=(arr)=>arr.map(f=>Object.assign({}, f, { v:f.v.map(p=>[p[0],-p[1],p[2]]).reverse() }));

    // ---------------- bridge: the wheelhouse (and its mirror at the other end) -------------------------------
    (function(){ const R=BR, D=WDOOR, fl=[], wl=[], ft=[], wh=[], z0=R.z0, zt=R.zt, zs=R.sill, yf0=R.yF(z0);
      pZ(fl,1,z0,-R.x,R.x,R.y0,yf0,'rm_lino',0.1);
      // the walls: joinery to the sill, painted over it; plumb sides, the front raking aft with the glass
      for(const side of [-1,1]) for(const [za,zb,m,b] of [[z0,zs,'rm_join',-0.2],[zs,zt,'cream',0]])
        faceO(wl,[[side*R.x,R.y0,za],[side*R.x,R.yF(za),za],[side*R.x,R.yF(zb),zb],[side*R.x,R.y0,zb]],m,b,0,[-side,0,0]);
      for(const [za,zb,m,b] of [[z0,zs,'rm_join',-0.3],[zs,zt,'cream',-0.1]])
        faceO(wl,[[-R.x,R.yF(za),za],[R.x,R.yF(za),za],[R.x,R.yF(zb),zb],[-R.x,R.yF(zb),zb]],m,b,0,[0,-1,-0.17]);
      for(const [za,zb,m,b] of [[z0,zs,'rm_join',-0.3],[zs,zt,'cream',-0.1]]){                              // the aft wall, either side of the door and over it
        pY(wl,1,R.y0,-R.x,D.x0,za,zb,m,b); pY(wl,1,R.y0,D.x1,R.x,za,zb,m,b); }
      pY(wl,1,R.y0,D.x0,D.x1,D.z1,zt,'cream',-0.1);
      // the glass, from inside
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE) pX(wl,-side,side*(R.x-0.012),ya,yb,GZ0,GZ1,'glas',1.4,0.02);
      for(const [xa,xb] of W_FRONT)
        faceO(wl,[[xa,R.yF(GZ0)-0.012,GZ0],[xb,R.yF(GZ0)-0.012,GZ0],[xb,R.yF(GZ1)-0.012,GZ1],[xa,R.yF(GZ1)-0.012,GZ1]],'glas',1.6,0.02,[0,-1,-0.17]);
      for(const [xa,xb] of W_AFT) pY(wl,1,R.y0+0.012,xa,xb,GZ0,GZ1,'glas',1.0,0.02);
      // the console across the front: five bays, the helmsman's the middle one
      const zc=z0+0.95, yc=CONSOLE_Y, yb=R.yF(zc)-0.02, hx=WHEEL_HUB.x;
      rbox(ft,-R.x+0.04,hx-0.34,yc,yb,z0,zc,'rm_join',0.2,0); rbox(ft,hx+0.34,R.x-0.04,yc,yb,z0,zc,'rm_join',0.2,0);
      rbox(ft,hx-0.34,hx+0.34,yc+0.14,yb,z0,zc,'rm_join',0.2,0); pY(ft,-1,yc+0.138,hx-0.30,hx+0.30,z0+0.04,z0+0.62,'rm_cavity',0.6);
      pZ(ft,1,zc+0.004,-R.x+0.06,R.x-0.06,yc+0.16,yb-0.01,'iron',0.9);                                          // the instrument top
      for(const xr of [-1.95,1.20]){ rbox(ft,xr,xr+0.60,yc+0.18,yc+0.44,zc,zc+0.30,'iron',0.6,0.5); pY(ft,-1,yc+0.176,xr+0.05,xr+0.55,zc+0.04,zc+0.27,'glas',1.8,0.01); }   // the radars
      rbox(ft,0.50,0.92,yc+0.20,yc+0.44,zc,zc+0.22,'iron',0.6,0.5); pY(ft,-1,yc+0.196,0.54,0.88,zc+0.04,zc+0.19,'glas',1.2,0.01);        // the sounder
      for(const f of cyl([hx,yc+0.36,zc],[hx,yc+0.36,zc+0.15],0.11,8,'steel',0.2,0,1,0.08,1.2)) ft.push(f);     // the compass
      rbox(ft,-0.95,-0.55,yc+0.20,yc+0.40,zc,zc+0.07,'steel',0.4,0);                                           // the engine levers, one to each end's screws
      for(const x of [-0.88,-0.76,-0.64]){ rtube(ft,[x,yc+0.30,zc+0.07],[x,yc+0.22,zc+0.26],0.015,'steel',0.3); rbox(ft,x-0.03,x+0.03,yc+0.18,yc+0.24,zc+0.24,zc+0.30,'safe',0.6,0); }
      rmWheel(wh);
      // the helm chair on its pedestal
      const hs=HELM;
      rbox(ft,hs.x-0.06,hs.x+0.06,hs.y-0.02,hs.y+0.10,z0,hs.z-0.08,'steel',0,-0.2);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.22,hs.y+0.22,hs.z-0.09,hs.z,'rm_blanket',0.5,0);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.30,hs.y-0.22,hs.z-0.09,hs.z+0.55,'rm_blanket',0.5,0.2);
      for(const s of [-1,1]) rbox(ft,hs.x+s*0.27-0.03,hs.x+s*0.27+0.03,hs.y-0.26,hs.y+0.14,hs.z+0.16,hs.z+0.21,'iron',0.6,0);
      // the chart table in the port after corner: the chart, drawers under; a settee across the starboard after corner
      const zc2=z0+0.95, C=CHART;
      rbox(ft,-R.x,C.x1,C.y0,C.y1,z0,zc2,'rm_join',0.5,0);
      pZ(ft,1,zc2+0.004,-R.x+0.04,C.x1-0.04,C.y0+0.05,C.y1-0.05,'rm_linen',0.4); pZ(ft,1,zc2+0.008,C.x1-0.27,C.x1-0.09,C.y0+0.12,C.y1-0.12,'glas',2.2);
      for(const z of [0.30,0.60]) pX(ft,1,C.x1+0.004,C.y0+0.05,C.y1-0.05,z0+z-0.012,z0+z+0.012,'rm_join',-1.6);
      rbox(ft,1.10,R.x,R.y0,R.y0+0.50,z0,z0+0.45,'rm_join',0,-0.1); pZ(ft,1,z0+0.456,1.13,R.x-0.03,R.y0+0.03,R.y0+0.47,'rm_blanket',0.3);
      rbox(ft,-0.95,-0.35,R.y0,R.y0+0.16,z0+1.05,z0+1.35,'iron',0.6,0.4); pY(ft,1,R.y0+0.164,-0.90,-0.40,z0+1.09,z0+1.31,'steel',-0.4,0.01);   // the radio
      rbox(ft,0.66,0.78,R.y0,R.y0+0.12,z0+0.20,z0+0.68,'safe',0.6,0.2);
      put(fl,'bridge','floor'); put(wl,'bridge','lining'); put(ft,'bridge','fit'); put(wh,'bridge','fit'); _wheel=wh;
      put(mir(fl),'bridge','floor'); put(mir(wl),'bridge','lining'); put(mir(ft),'bridge','fit'); put(mir(wh),'bridge','fit');
    })();

    // ---------------- house: the passenger lounge -------------------------------------------------------------
    (function(){ const R=LR, D=LDOOR, fl=[], wl=[], ft=[], tl=[], z0=R.z0, zt=R.zt, zd=z0+0.90, B=BENCH, U=UPTAKE, Cn=COUNTER;
      pZ(fl,1,z0,-R.x,R.x,R.y0,R.y1,'rm_lino',0.1);
      pZ(fl,1,z0+0.004,-B.xa+0.10,B.xa-0.10,R.y0+0.3,Cn.y0-0.3,'rm_lino',-0.9);                                 // the aisle's runner
      wallX(wl,1,-R.x,R.y0,R.y1,z0,zt,zd); wallX(wl,-1,R.x,R.y0,R.y1,z0,zt,zd);
      wallY(wl,1,R.y0,-R.x,D.x0,z0,zt,zd); wallY(wl,1,R.y0,D.x1,R.x,z0,zt,zd); pY(wl,1,R.y0,D.x0,D.x1,D.z1,zt,'cream',-0.1);
      wallY(wl,-1,R.y1,-R.x,R.x,z0,zt,zd);
      for(const s of [-1,1]) for(let y=-8.0; y<7.9; y+=2.0) pX(wl,-s,s*(R.x-0.012),y+0.15,y+1.85,PD+0.95,PD+2.05,'glas',1.4,0.02);   // the glass, from inside
      for(const [xa,xb] of [[-5.2,-3.4],[-3.0,-1.2],[1.2,3.0],[3.4,5.2]]){ pY(wl,1,R.y0+0.012,xa,xb,PD+0.95,PD+2.05,'glas',1.0,0.02); pY(wl,-1,R.y1-0.012,xa,xb,PD+0.95,PD+2.05,'glas',1.6,0.02); }
      // the benches: nine rows each side of the aisle, all facing +y, a back to each
      for(const s of [-1,1]) for(const y of B.rows){ const near=Math.abs(y+B.d/2)<U.y+0.35, xo=near?U.x0-0.12:B.xb, xa=Math.min(s*B.xa,s*xo), xb=Math.max(s*B.xa,s*xo);
        rbox(ft,xa,xb,y,y+B.d,z0,z0+0.42,'rm_join',0,-0.1); pZ(ft,1,z0+0.426,xa+0.03,xb-0.03,y+0.03,y+B.d-0.03,'rm_blanket',0.4);
        rbox(ft,xa,xb,y-0.08,y,z0,z0+0.92,'rm_join',0.6,0.1); pY(ft,1,y+0.004,xa+0.03,xb-0.03,z0+0.46,z0+0.88,'rm_blanket',-0.2); }
      // the funnels' uptakes, cased in each side amidships
      for(const s of [-1,1]) rbox(tl,Math.min(s*U.x0,s*R.x),Math.max(s*U.x0,s*R.x),-U.y,U.y,z0,zt-0.02,'cream',0.3,-0.1);
      // the canteen at the +y end: the counter, an urn, the glass case, the till; the shelves behind against the end wall
      rbox(ft,-Cn.x,Cn.x,Cn.y0,Cn.y1,z0,z0+1.00,'rm_join',0,0); pZ(ft,1,z0+1.006,-Cn.x,Cn.x,Cn.y0,Cn.y1,'rm_stone',0.5);
      for(const x of [-2.0,-1.0,0,1.0,2.0]) pY(ft,-1,Cn.y0-0.004,x-0.012,x+0.012,z0+0.08,z0+0.94,'rm_join',-1.6);
      for(const f of cyl([-2.2,Cn.y0+0.30,z0+1.01],[-2.2,Cn.y0+0.30,z0+1.50],0.17,8,'steel',0.2,0,1,null,1.0)) ft.push(f);
      rbox(ft,-1.3,0.6,Cn.y0+0.08,Cn.y0+0.52,z0+1.01,z0+1.36,'glas',2.2,1.2);
      rbox(ft,1.7,2.2,Cn.y0+0.12,Cn.y0+0.48,z0+1.01,z0+1.24,'iron',0.6,0.4);
      rbox(tl,-Cn.x,Cn.x,R.y1-0.34,R.y1,z0,z0+1.90,'rm_join',0.3,-0.1);
      for(const z of [0.95,1.40]) pY(tl,-1,R.y1-0.344,-Cn.x+0.06,Cn.x-0.06,z0+z-0.012,z0+z+0.012,'rm_join',-1.6);
      for(const [x,m] of [[-2.4,'safe'],[-1.6,'cream'],[-0.6,'buff'],[0.5,'steel'],[1.5,'safe'],[2.3,'cream']]) pY(tl,-1,R.y1-0.346,x-0.22,x+0.22,z0+1.04,z0+1.34,m,0.2,0.01);
      // a notice board by the door, a lifejacket locker each side of it
      for(const s of [-1,1]) rbox(tl,Math.min(s*3.2,s*5.2),Math.max(s*3.2,s*5.2),R.y0,R.y0+0.40,z0,z0+0.85,'safe',0.2,-0.1);
      put(fl,'house','floor'); put(wl,'house','lining'); put(ft,'house','fit'); put(tl,'house','tall');
    })();

    // ---------------- below: the crew's quarters ----------------------------------------------------------------
    (function(){ const R=CR, fl=[], wl=[], ft=[], tl=[], z0=R.z0, zt=R.zt, zd=z0+0.90, Dn=ST_C, M=MESS, G=GALLEY;
      pZ(fl,1,z0,R.x0,R.x1,R.y0,R.y1,'rm_lino',-0.2);
      for(const x of [2.9,4.6]) pZ(fl,1,z0+0.004,x-0.012,x+0.012,R.y0,R.y1,'rm_lino',-1.4);
      wallX(wl,1,R.x0,R.y0,R.y1,z0,zt,zd); wallX(wl,-1,R.x1,R.y0,R.y1,z0,zt,zd); wallY(wl,1,R.y0,R.x0,R.x1,z0,zt,zd); wallY(wl,-1,R.y1,R.x0,R.x1,z0,zt,zd);
      // four berths athwartships along the inboard bulkhead, heads to port
      for(const B of BERTHS){ const x0=B.x0, x1=B.x1, y0=B.y0, y1=B.y1, zb=B.top-0.10;
        rbox(ft,x0,x1,y0,y1,z0,zb,'rm_join',0,-0.1);
        rbox(ft,x0+0.03,x1-0.03,y0+0.03,y1-0.03,zb,B.top,'rm_linen',0.3,-0.4);
        rbox(ft,x0+0.10,x0+0.50,y0+0.12,y1-0.12,B.top,B.top+0.05,'rm_linen',1.0,-0.2);                          // the pillow
        pZ(ft,1,B.top+0.012,x0+0.78,x1-0.05,y0+0.04,y1-0.04,'rm_blanket',0.3); pZ(ft,1,B.top+0.016,x0+0.66,x0+0.80,y0+0.04,y1-0.04,'rm_linen',0.6);
        rbox(ft,x0,x1-0.30,y1,y1+0.03,zb,B.top+0.16,'rm_join',0.6,0.2);                                         // the bunk board
      }
      // lockers abaft the berths; the mess: a settee in the corner, the table
      rbox(tl,R.x0,R.x0+0.50,0.60,3.00,z0,zt-0.02,'cream',0.3,-0.1);
      for(const y of [1.20,1.80,2.40]) pX(tl,1,R.x0+0.504,y-0.012,y+0.012,z0+0.10,zt-0.12,'cream',-1.6,0.01);
      const zs=z0+0.45;
      rbox(ft,R.x0,R.x0+0.45,R.y0,0.20,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,R.x0+0.03,R.x0+0.42,R.y0+0.03,0.17,'rm_blanket',0.3);
      rbox(ft,R.x0+0.45,3.20,R.y0,R.y0+0.45,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,R.x0+0.45,3.17,R.y0+0.03,R.y0+0.42,'rm_blanket',0.3);
      pX(ft,1,R.x0+0.03,R.y0+0.03,0.17,zs,zs+0.42,'rm_blanket',-0.3); pY(ft,1,R.y0+0.03,R.x0+0.03,3.17,zs,zs+0.42,'rm_blanket',-0.1);
      rbox(ft,M.tx0,M.tx1,M.ty0,M.ty1,z0+0.70,z0+0.76,'rm_join',0.9,0.2);
      for(const y of [M.ty0+0.25,M.ty1-0.25]) rbox(ft,(M.tx0+M.tx1)/2-0.07,(M.tx0+M.tx1)/2+0.07,y-0.07,y+0.07,z0,z0+0.70,'steel',0,-0.2);
      for(const [x,y,m] of [[1.85,-1.90,'cream'],[2.35,-1.20,'safe'],[1.90,-1.05,'steel']]) rbox(ft,x-0.05,x+0.05,y-0.05,y+0.05,z0+0.76,z0+0.86,m,0.6,0);
      // the galley down the starboard side: the range, the counter and the sink, lockers over
      rbox(ft,G.x0,R.x1,R.y0,-2.10,z0,z0+0.90,'iron',0.6,0.4); pZ(ft,1,z0+0.905,G.x0+0.05,R.x1-0.04,R.y0+0.05,-2.15,'rm_stone',-0.2);
      for(const y of [-2.75,-2.38]) faceO(ft,ngon(8,0.11,(a,b)=>[G.x0+0.30+a,y+b,z0+0.91]),'iron',-0.3,0.01,[0,0,1]);
      pX(ft,-1,G.x0-0.004,R.y0+0.12,-2.22,z0+0.22,z0+0.62,'rm_cavity',0.8);
      rbox(ft,G.x0,R.x1,-2.10,G.y1,z0,z0+0.92,'rm_join',0,0); pZ(ft,1,z0+0.925,G.x0,R.x1,-2.10,G.y1,'rm_stone',0.5);
      pZ(ft,1,z0+0.93,G.x0+0.12,R.x1-0.12,-0.60,0.10,'steel',-0.8); pZ(ft,1,z0+0.932,G.x0+0.17,R.x1-0.17,-0.54,0.04,'iron',0.6);
      for(const y of [-1.40,-0.70,0.70]) pX(ft,-1,G.x0-0.004,y-0.012,y+0.012,z0+0.08,z0+0.88,'rm_join',-1.6);
      pX(ft,-1,R.x1-0.30,R.y0,G.y1,z0+1.55,zt,'rm_join',-0.2); pZ(ft,-1,z0+1.55,R.x1-0.30,R.x1,R.y0,G.y1,'rm_join',-1.2);
      // the stair from the starboard casing: every tread under the car deck (no handrail drawn: it would stand in the casing, above the deck)
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,z0,Dn.n,z0,DECK,null);
      { const m=(Dn.z0-0.90-z0)/(Dn.z0-z0), P=(t,h)=>[Dn.x0+0.09,lerp(Dn.y1,Dn.y0,t),lerp(z0,Dn.z0,t)+h];                  // its handrail, up to the car deck's plate
        rtube(ft,P(0.02,0.90),P(m,0.90),0.025,'steel',0.2); for(const t of [0.02,m*0.5,m]) rtube(ft,P(t,0),P(t,0.90),0.02,'steel',-0.1); }
      faceO(ft,[[Dn.x0,Dn.y0-0.3,zt-0.04],[Dn.x0,Dn.y1+0.3,z0],[Dn.x0,Dn.y0-0.3,z0]],'rm_join',-0.4,0,[-1,0,0]);
      // ---- the rest of the hull under the car deck: the tank top from end to end, the bulkheads as stubs, an engine room
      //      and a propulsion room at each end, tanks and voids amidships. Drawn, not walked (see _excluded engine_room).
      { const zf=z0-0.03, hx=(y)=>halfAt(y,zf+0.05,1)-0.30, zb=z0+0.90;
        for(let y=-25;y<25-1e-6;y+=1){ const ya=y, yb=y+1;
          faceO(fl,[[-hx(ya),ya,zf],[hx(ya),ya,zf],[hx(yb),yb,zf],[-hx(yb),yb,zf]],'steel',(Math.abs(y+0.5)>12?-0.9:-0.5),0,[0,0,1]); }
        for(const y of [-25,-21.5,-12,12,21.5,25]){ const h=hx(y); pY(ft,-1,y-0.04,-h,h,zf,zb,'steel',-0.2); pY(ft,1,y+0.04,-h,h,zf,zb,'steel',0.3); pZ(ft,1,zb,-h,h,y-0.04,y+0.04,'steel',0.9); }
        for(const e of [-1,1]){
          for(const x of [-2.6,2.6]){                                                                   // the main engines, a pair each end
            rbox(ft,x-0.55,x+0.55,Math.min(e*13.4,e*17.6),Math.max(e*13.4,e*17.6),zf,z0+1.15,'iron',0.5,0);
            rbox(ft,x-0.30,x+0.30,Math.min(e*13.9,e*17.1),Math.max(e*13.9,e*17.1),z0+1.15,z0+1.40,'buff',0.6,0);
            rbox(ft,x-0.35,x+0.35,Math.min(e*17.6,e*19.4),Math.max(e*17.6,e*19.4),zf,z0+0.80,'steel',0.4,0); }      // their gearboxes
          rbox(ft,-0.45,0.45,Math.min(e*19.6,e*21.0),Math.max(e*19.6,e*21.0),zf,z0+0.95,'iron',0.4,0);              // a generator
          rbox(ft,-5.2,-4.2,Math.min(e*12.6,e*14.6),Math.max(e*12.6,e*14.6),zf,z0+1.30,'cream',0.5,0);               // the switchboard
          faceO(ft,ngon(10,1.15,(a,b)=>[a,e*23.3+b,z0+0.55]),'steel',0.7,0,[0,0,1]);                                 // the propulsion unit's well, in the room at the end
          for(let k=0;k<10;k++){ const a0=k/10*2*Math.PI, a1=(k+1)/10*2*Math.PI, P=(a,z)=>[1.15*Math.cos(a),e*23.3+1.15*Math.sin(a),z];
            faceO(ft,[P(a0,zf),P(a1,zf),P(a1,z0+0.55),P(a0,z0+0.55)],'iron',0.2+0.5*Math.cos((a0+a1)/2-0.8),0,[Math.cos((a0+a1)/2),Math.sin((a0+a1)/2),0]); }
          rbox(ft,-0.40,0.40,e*23.3-0.40,e*23.3+0.40,z0+0.55,z0+1.25,'buff',0.6,0); }
        // amidships: the fuel and fresh water tanks to port, the ballast tanks' tops either end of the crew's quarters
        for(const [x0,x1,y0,y1,h,m] of [[-6.2,-3.4,-10.5,-5.5,1.1,'cream'],[-6.2,-3.4,-4.5,0.5,1.1,'cream'],[-6.2,-3.4,1.5,6.5,1.1,'cream'],[-2.6,-0.4,-10.5,-6.5,0.8,'steel'],[-2.6,-0.4,7.0,11.0,0.8,'steel'],[1.6,6.0,-10.8,-4.2,0.5,'iron'],[1.6,6.0,8.6,11.2,0.5,'iron']])
          rbox(ft,x0,x1,y0,y1,zf,z0+h,m,0.5,0); }
      put(fl,'below','floor'); put(wl,'below','lining'); put(ft,'below','fit'); put(tl,'below','tall');
    })();
    return all;
  }
  function interiorFaces(){ if(!_room) _room=buildRooms(); return _room; }

  // ---- the hull layout's reads ----------------------------------------------------------------------------
  function faceList(state){ const o=state && typeof state==='object' ? state : {}; return assemble(stateOf(o)).F; }
  const PART_TAGS = { rampBow:2, rampStern:3, vehicles:4 };
  function partFaces(id, state){
    if(id==='door' || id==='doors') return doorFaces(state);
    if(id==='wheel'){ interiorFaces(); return _wheel; }
    const tag=PART_TAGS[id]; return tag ? faceList(state).filter(f=>f.tag===tag) : [];
  }
  // the leaves: the lounge door's and the +y wheelhouse door's, shut at t 0, swung through maxDeg at t 1. t is a number, or a state with doorOpen (or door).
  function doorFaces(t){
    if(t && typeof t==='object') t=t.doorOpen!=null ? t.doorOpen : t.door;
    const out=[]; for(const D of LEAVES) leafFaces(D, clamp01(+t||0), out);
    return out;
  }
  function matsFor(id){
    const pal=palette(id && typeof id==='object' ? id : { scheme:id });
    return nlMatsTable(pal.id, Object.assign({}, pal.mats, _rmMats), RM_MATS);
  }
  // how far a room's vertex stands outside the ship: the hull under the car deck (inside the plating), the lounge,
  // or either wheelhouse under its raked front. 0 inside any.
  function rmExcess(p){
    const x=Math.abs(p[0]), y=p[1], ay=Math.abs(y), z=p[2], st=station(uAt(y,z));
    const hull=Math.max(x-halfAt(y,z,1), z-(DECK+0.03), st.kz-z, ay-YE);
    const lounge=Math.max(x-LX, ay-LY, PD-z, z-LZ1);
    const wheel=Math.max(x-xwz(z), WYa-ay, ay-yFront(z), WZ0-z, z-WZ1);
    return Math.max(0, Math.min(hull, lounge, wheel));
  }
  function fitCheck(tol){
    tol=tol==null?0.01:tol; let worst=0, at=null, outside=0, nv=0; const faces=interiorFaces();
    for(const f of faces) for(const p of f.v){ nv++; const e=rmExcess(p); if(e>tol) outside++; if(e>worst){ worst=e; at=[q3(p[0]),q3(p[1]),q3(p[2])]; } }
    return { tol, faces:faces.length, vertices:nv, outside, worst:q3(worst), worstAt:at };
  }

  const RIG_FILE='islandFerryIsoRig.js', EXPORT_SYMBOL='IslandFerryIso', HULL_ID='island_ferry', HULL_LABEL='Island car ferry · 58 m';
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
    doorSpec(LDOOR, 'the lounge’s -y end door, on the promenade: hinged on its starboard jamb, swinging out onto the end deck. Shut until opened; E opens it. keepClear is the swept arc: the leaf’s collider. The +y end’s door is drawn shut (see _excluded lounge_door_north).'),
    doorSpec(WDOOR, 'the +y wheelhouse’s door, in its inner wall on the bridge deck: hinged on its starboard jamb, swinging out. Shut until opened; E opens it.'),
  ];
  LDOOR.clearAt = DOOR_SPECS[0].clearAt; WDOOR.clearAt = DOOR_SPECS[1].clearAt;

  // the sample vehicles as the car deck carries them (the game's vehicles are its own props: these are where they stand)
  function cargoStacks(){
    return [];
  }

  function geometry(){
    const W_=WHEEL_GEO, r=W_.rake*DEG, tipB=rampTip(1,1), tipS=rampTip(1,-1);
    const ALL=['house','foredeck','bridge','top'];
    return {
      schema:'hidden-harbours/hull-geometry@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, units:'m', frame:NL_FRAME,
      ids:Object.assign({}, LV), roles:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:[
        { id:'main_deck', deck:'car_deck', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the car deck, open to the sky at each end and bridged for '+(2*CAS.y)+' m amidships by the passenger deck (level house), '+q3(PD-0.20-DECK)+' m clear under it. Cut key car lifts everything over it.' } },
        { id:'house', deck:'passenger_deck', sole:LR.z0, ceil:q3(LR.zt), kind:'hard', soleZ:LR.z0, ceilingZ:q3(LR.zt),
          ceiling:{ kind:'hard', lid:'foredeck, bridge, top', z:q3(LR.zt), of:'the bridge deck (level foredeck): '+q3(LR.zt-LR.z0)+' m clear in the lounge. The level is the passenger deck’s plate, its promenade (open) and the lounge on it; the bridge deck and what stands on it lift under cut key lounge.' } },
        { id:'foredeck', deck:'bridge_deck', sole:RZ, ceil:null, kind:'open', soleZ:RZ, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the bridge deck: the lounge’s top, with the two wheelhouses, the funnels and the mast. The fleet’s level id foredeck is used for it so that it lifts as one under cut key lounge.' } },
        { id:'bridge', deck:'bridge', sole:BR.z0, ceil:q3(BR.zt), kind:'hard', soleZ:BR.z0, ceilingZ:q3(BR.zt),
          ceiling:{ kind:'hard', lid:'top', z:q3(BR.zt), of:'the wheelhouse tops (level top): '+q3(BR.zt-BR.z0)+' m clear. They lift under cut key bridge.' } },
        { id:'below', deck:'below', sole:CR.z0, ceil:CR.zt, kind:'hard', soleZ:CR.z0, ceilingZ:CR.zt,
          ceiling:{ kind:'hard', lid:'main_deck, house, foredeck, bridge, top', z:CR.zt, of:'the car deck: '+q3(CR.zt-CR.z0)+' m clear in the crew’s quarters. Everything from the car deck up lifts under cut key below.' } },
        { id:'top', deck:'wheelhouse_tops', sole:ROOFZ, ceil:null, kind:'open', soleZ:ROOFZ, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the wheelhouse tops: floods, a searchlight, a horn, the sidelights. Not standing surfaces (see _excluded wheelhouse_tops)' } },
      ],
      cutaway:{
        ghost:{ deck:[], car:ALL.slice(), lounge:['foredeck','bridge','top'], bridge:['top'], below:['main_deck'].concat(ALL) },
        gate:{ deck:[], car:ALL.slice(), lounge:['foredeck','bridge','top'], bridge:['top'], below:['main_deck'].concat(ALL) },
        shows:{ deck:null, car:null, lounge:'house', bridge:'bridge', below:'below' },
        note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). deck: nothing lifts (the promenade, the bridge deck, the car deck’s open ends). car: the passenger deck and all on it lift, and the whole car deck is seen. '+
          'lounge: the bridge deck, the wheelhouses and their tops lift and the lounge is drawn. bridge: the wheelhouse tops lift and both wheelhouses are drawn. below: everything from the car deck up lifts and the crew’s quarters are drawn in the hull.',
      },
      door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
      parts:[
        { id:'wheel', group:'room', lv:'bridge', ro:'fit', hub:nlV([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]),
          axis:nlV([0,-Math.cos(r),Math.sin(r)]), rake_deg:W_.rake, radius:W_.rad,
          note:'the +y wheelhouse’s wheel: partFaces(\'wheel\') returns its faces from interiorFaces(). The -y wheelhouse has its mirror, in the room mesh only. No steer state.' },
        { id:'rampBow', group:'tag', tag:2, state:'rampBow', lv:'main_deck', ro:'part', hinge:nlV([0,YE,DECK]), axis:[1,0,0], length:RAMP.len, width:q3(2*RAMP.hw),
          upDeg:RAMP.upDeg, downDeg:RAMP.downDeg, tipDown:nlV([tipB.x,tipB.y,tipB.z]),
          note:'rampBow 0..1: the +y ramp. 0 up and dogged, '+(90-RAMP.upDeg)+' deg outboard of plumb; 1 down, '+(-RAMP.downDeg)+' deg below the car deck, its toe at z '+q3(tipB.z)+' ('+q3(tipB.z-DWL)+' m over the waterline she floats at) for the linkspan to meet.' },
        { id:'rampStern', group:'tag', tag:3, state:'rampStern', lv:'main_deck', ro:'part', hinge:nlV([0,YS,DECK]), axis:[-1,0,0], length:RAMP.len, width:q3(2*RAMP.hw),
          upDeg:RAMP.upDeg, downDeg:RAMP.downDeg, tipDown:nlV([tipS.x,tipS.y,tipS.z]), note:'rampStern 0..1: the -y ramp, the same.' },
        { id:'vehicles', group:'tag', tag:4, state:'vehicles', lv:'main_deck', ro:'part',
          note:'vehicles 0..1: the sample vehicles, drawn from 0.5 ('+(SLOTS_V.length-1)+' cars and a truck in four lanes, all heading +y). A picture of a load for scale: the game’s vehicles are its own props, in the lanes and slots the walk’s anchors.cargo gives.' },
        { id:'door', group:'doorFaces', lv:'house', ro:'wall', kind:'hinge', maxDeg:LDOOR.maxDeg, opensTo:'aft', note:'doorFaces(t): both leaves (the lounge door’s, level house; the +y wheelhouse door’s, level bridge): see doors' },
      ],
      states:{ rampBow:'0..1 (the +y ramp: up and dogged .. down on the linkspan)', rampStern:'0..1 (the -y ramp: up and dogged .. down on the linkspan)',
        vehicles:'0..1 (the car deck empty .. the sample vehicles; drawn from 0.5)', doorOpen:'0..1 (render option; the leaves are doorFaces(t))' },
    };
  }

  // ---- the walk (hull-walk@1) ---------------------------------------------------------------------------------
  function walk(){
    const R=NL_WALK.radius, G=geometry(), areas=[];
    const mirror=(poly)=>poly.map(p=>[-p[0],p[1]]).reverse();
    const flipY=(poly)=>poly.map(p=>[p[0],-p[1]]).reverse();
    const grow=(x0,y0,x1,y1)=>nlGrow(x0,y0,x1,y1,R);
    // -- the car deck: end to end between the casings --
    const xc=q3(CAS.x0-R), half=(y)=>Math.min(xc, dwY(y)-0.12-R), yE=q3(YE-0.25-R);
    areas.push({ id:'car_deck', cut:'car', z:DECK, poly:nlSimplify(nlSide(half, -yE, yE, 24)),
      holes:[].concat(...BOLL.map(([id,y,x])=>[grow(x-0.14,y-0.30,x+0.14,y+0.30), mirror(grow(x-0.14,y-0.30,x+0.14,y+0.30))])),
      note:'the car deck, '+q3(2*CAS.x0)+' m clear between the casings and '+L+' m from hinge to hinge, '+q3(PD-0.20-DECK)+' m clear under the passenger deck for '+(2*CAS.y)+' m amidships. Four lanes of '+q3(LANES[1]-LANES[0])+' m (anchors.cargo.lanes). '+
        'The vehicles are the game’s own props and colliders: the area is the empty deck. The holes are the eight bollards.' });
    // -- the casings' doorways and stairs --
    { const yl0=q3(LOBBY.ya+R), yl1=q3(LOBBY.yb-R), U=ST_UP, C=ST_C;
      areas.push({ id:'casing_door_star', cut:'car', z:DECK, poly:nlRect(5.30, yl0, q3(C.x1-R), yl1), holes:[], note:'the starboard casing’s doorway from the car deck: the head of the stair down to the crew' });
      areas.push({ id:'crew_stair', cut:'car', kind:'stair', ramp:{ axis:'y', a0:C.y0, a1:C.y1, z0:DECK, z1:CR.z0 }, zMid:q3((DECK+CR.z0)/2), cutHi:'car', cutLo:'below',
        poly:nlRect(C.x0+R, C.y1-0.30, C.x1-R, yl0+0.10), holes:[], note:'twelve treads down inside the starboard casing to the crew’s quarters, descending toward -y; the cut changes at zMid' });
      areas.push({ id:'casing_door_port', cut:'car', z:DECK, poly:nlRect(q3(U.x0+R), -yl1, -5.30, -yl0), holes:[], note:'the port casing’s doorway from the car deck: the foot of the stair up to the passenger deck' });
      areas.push({ id:'passenger_stair', cut:'car', kind:'stair', ramp:{ axis:'y', a0:U.y0, a1:U.y1, z0:DECK, z1:PD }, zMid:q3((DECK+PD)/2), cutHi:'deck', cutLo:'car',
        poly:nlRect(U.x0+R, -yl0-0.10, U.x1-R, U.y1+0.30+R+0.10), holes:[], note:'twenty-five treads up inside the port casing to the promenade, climbing toward +y: '+q3(PD-DECK)+' m of rise; the cut changes at zMid' }); }
    // -- the promenade: right round the lounge --
    { const X=q3(CAS.x1-0.10-0.14-R), Y=q3(CAS.y-0.10-0.14-R), U=ST_UP, B=ST_B;
      const under=grow(B.xh, B.y0, B.xf-0.75, B.y1);
      areas.push({ id:'promenade', cut:'deck', z:PD, poly:nlRect(-X,-Y,X,Y),
        holes:[ grow(-LX,-LY,LX,LY), grow(U.x0,U.y0,U.x1,U.y1+0.30), under, flipY(under) ].concat(RAFTS.map(([x,y])=>grow(x-0.62,y-0.32,x+0.62,y+0.32))),
        note:'the promenade, right round the lounge inside its rail: an end deck '+q3(CAS.y-LY)+' m deep at each end, a side deck '+q3(CAS.x1-LX)+' m wide each side. The holes are the lounge, the port stair’s opening (the port side deck is shut between y '+U.y0+' and '+q3(U.y1+0.30)+'), '+
          'the low ends of the two bridge-deck stairs and the four liferaft canisters.' });
      // -- the stairs up to the bridge deck, athwartships, one at each end --
      for(const e of [1,-1]){ const p=nlRect(B.xh-0.30, B.y0+R, B.xf+0.30, B.y1-R);
        areas.push({ id:'bridge_stair_'+(e>0?'bow':'stern'), cut:'deck', kind:'stair', ramp:{ axis:'x', a0:B.xf, a1:B.xh, z0:PD, z1:RZ }, zMid:q3((PD+RZ)/2), cutHi:'deck', cutLo:'deck',
          poly:e>0?p:flipY(p), holes:[], note:'fourteen treads from the '+(e>0?'+y':'-y')+' end deck up to the bridge deck, athwartships, climbing toward the centreline' }); }
      // -- the bridge deck: round the wheelhouses, the funnels and the mast, inside its rail --
      const bx=q3(RDX-0.10-0.14-R), by=q3(RDY-0.10-0.14-R), ty=q3(B.y1-R), tx0=q3(B.tab+R), tx1=q3(B.xh+0.30);
      const whl=grow(-HXw-0.16,WYa-0.16,HXw+0.16,FYb+0.02), fn=grow(FUNNEL.x-FUNNEL.r-0.12,-FUNNEL.r-0.12,FUNNEL.x+FUNNEL.r+0.12,FUNNEL.r+0.12), vt=grow(4.2-0.45,-0.60,4.2+0.45,0.60);
      areas.push({ id:'bridge_deck', cut:'deck', z:RZ,
        poly:[[-bx,-by],[q3(-tx1),-by],[q3(-tx1),-ty],[q3(-tx0),-ty],[q3(-tx0),-by],[bx,-by],[bx,by],[tx1,by],[tx1,ty],[tx0,ty],[tx0,by],[-bx,by]],
        holes:[ whl, flipY(whl), nlRect(q3(FUNNEL.x-FUNNEL.r-0.12-R), q3(-FUNNEL.r-0.12-R), q3(bx+0.5), q3(FUNNEL.r+0.12+R)), nlRect(q3(-bx-0.5), q3(-FUNNEL.r-0.12-R), q3(-(FUNNEL.x-FUNNEL.r-0.12-R)), q3(FUNNEL.r+0.12+R)),
                grow(-0.20,-0.20,0.20,0.20) ],
        note:'the bridge deck, the lounge’s top inside its rail: crew only. The holes are the two wheelhouses, the funnels with the ventilators outboard of them, and the mast. The tabs at each end are the stair heads’ landings.' }); }
    // -- the lounge --
    { const D=LDOOR, B=BENCH, Cn=COUNTER, xa=q3(B.xa-R), xw=q3(LR.x-R), y0=q3(LR.y0+R), ys=q3(B.rows[0]-0.08-R), yn=q3(B.rows[B.rows.length-1]+B.d+R), yc=q3(Cn.y0-R);
      areas.push({ id:'lounge_doorway', cut:'deck', z:PD, poly:nlRect(D.x0+R, -LY-R-0.12, D.x1-R, LR.y0+R+0.02), holes:[], door:'lounge_door',
        note:'through the lounge’s -y door: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[0].clearAt+' (interact lounge_door).' });
      areas.push({ id:'lounge', cut:'lounge', z:LR.z0, headroom:q3(LR.zt-LR.z0),
        poly:[[-xw,y0],[xw,y0],[xw,ys],[xa,ys],[xa,yn],[xw,yn],[xw,yc],[-xw,yc],[-xw,yn],[-xa,yn],[-xa,ys],[-xw,ys]], holes:[],
        note:'the lounge: in at the -y door, the cross aisle inside it, the centre aisle between the bench blocks ('+q3(2*B.xa)+' m), the cross aisle in front of the canteen counter. The benches are seats (see _excluded lounge_benches).' }); }
    // -- the +y wheelhouse --
    areas.push({ id:'wheelhouse_doorway', cut:'deck', z:WZ0, poly:nlRect(WDOOR.x0+R, WYa-R-0.12, WDOOR.x1-R, BR.y0+R+0.02), holes:[], door:'wheelhouse_door',
      note:'through the +y wheelhouse’s door: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[1].clearAt+' (interact wheelhouse_door).' });
    const bxw=q3(BR.x-R), by0=q3(BR.y0+R), ch=nlGrow(HELM.x-0.25,HELM.y-0.30,HELM.x+0.25,HELM.y+0.20,R);
    { const yc=q3(CONSOLE_Y-R), xt=q3(CHART.x1+R), yt=q3(CHART.y1+R), xs=q3(1.10-R), ysf=q3(BR.y0+0.50+R);
      areas.push({ id:'wheelhouse', cut:'bridge', z:BR.z0, headroom:q3(BR.zt-BR.z0),
        poly:[[xt,by0],[xs,by0],[xs,ysf],[bxw,ysf],[bxw,yc],[ch[1][0],yc],[ch[1][0],ch[0][1]],[ch[0][0],ch[0][1]],[ch[0][0],yc],[-bxw,yc],[-bxw,yt],[xt,yt]], holes:[],
        note:'the +y wheelhouse: in at the door, the chart table to port, a settee to starboard; forward past the helm chair on either side to the console' }); }
    // -- the crew's quarters --
    { const C=ST_C, xb=q3(BERTHS[0].x1+R), xm=q3(MESS.tx1+R), xg=q3(GALLEY.x0-R), xe=q3(C.x1-R), xs=q3(C.x0-R-0.08), ya=q3(CR.y0+0.45+R), yg=q3(GALLEY.y1+R), yf=q3(C.y1-0.05), yn=q3(CR.y1-R);
      areas.push({ id:'crew_quarters', cut:'below', z:CR.z0, headroom:q3(CR.zt-CR.z0),
        poly:[[xm,ya],[xg,ya],[xg,yg],[xe,yg],[xe,yf],[xs,yf],[xs,yn],[xb,yn],[xb,0.20],[xm,0.20]], holes:[],
        note:'the crew’s quarters: the mess and the galley at the -y end, the aisle past the lockers and the four berths’ feet, the stair’s foot to starboard. '+q3(CR.zt-CR.z0)+' m under the car deck.' }); }
    const aAt=(id)=>areas.find(a=>a.id===id);

    const berths=BERTHS.map(B=>({ id:B.id, interact:B.id, kind:'midberth', topZ:q3(B.top), head:'port', deckheadZ:q3(CR.zt), poly:nlRect(B.x0+0.03, B.y0+0.03, B.x1-0.03, B.y1-0.03) }));
    const tipB=rampTip(1,1), tipS=rampTip(1,-1), stacks=cargoStacks(), cq=aAt('crew_quarters').poly, lg=aAt('lounge').poly;
    const rampAnchor=(e,tip)=>({ hinge:nlV([0,e*YE,DECK]), width:q3(2*RAMP.hw), length:RAMP.len, upDeg:RAMP.upDeg, downDeg:RAMP.downDeg, tipUp:nlPt(rampTip(0,e)), tipDown:nlPt(tip),
      posts:[-1,1].map(s=>nlV([s*(RW+0.35),e*(YE-0.45),PZ+0.16])), toeOverDwl:q3(tip.z-DWL) });
    const interact=[
      { id:'helm', action:'helm', label:'Helm', prompt:'Take the wheel', at:nlPt(HELM), reach:{ x:q3(ch[1][0]+0.10), y:q3(HELM.y), z:BR.z0 }, area:'wheelhouse',
        note:'seated in the +y wheelhouse’s helm chair: anchors.helm is the seat, anchors.wheel the hub, anchors.pilot the feet. The -y wheelhouse is its mirror (see _excluded wheelhouse_stern).' },
      { id:'lounge_door', action:'open_close', label:'Lounge door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[0].clearAt,
        at:nlPt({ x:0, y:-LY, z:(LDOOR.z0+LDOOR.z1)/2 }), reach:{ x:0, y:q3(-LY-R-0.20), z:PD }, area:'promenade' },
      { id:'wheelhouse_door', action:'open_close', label:'Wheelhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[1].clearAt,
        at:nlPt({ x:(WDOOR.x0+WDOOR.x1)/2, y:WYa, z:(WDOOR.z0+WDOOR.z1)/2 }), reach:{ x:q3((WDOOR.x0+WDOOR.x1)/2), y:q3(WYa-0.16-R-0.06), z:RZ }, area:'bridge_deck' },
    ].concat(BERTHS.map(B=>({ id:B.id, action:'sleep', label:'Berth', prompt:'Turn in', at:{ x:q3((B.x0+B.x1)/2), y:q3((B.y0+B.y1)/2), z:q3(B.top) },
        reach:{ x:q3(B.x1+R+0.09), y:q3(Math.min((B.y0+B.y1)/2, cq[6][1]-0.02)), z:CR.z0 }, area:'crew_quarters' })), [
      { id:'ramp_bow', action:'raise_lower', label:'Bow ramp', prompt:'Lower · raise the ramp', state:'rampBow', at:nlPt({ x:RW+0.55, y:YE-0.45, z:DECK+1.2 }), reach:{ x:q3(RW-0.30), y:q3(YE-0.25-R-0.10), z:DECK }, area:'car_deck',
        note:'each ramp’s control is on its starboard post: worked from the car deck just inside it' },
      { id:'ramp_stern', action:'raise_lower', label:'Stern ramp', prompt:'Lower · raise the ramp', state:'rampStern', at:nlPt({ x:RW+0.55, y:-(YE-0.45), z:DECK+1.2 }), reach:{ x:q3(RW-0.30), y:q3(-(YE-0.25-R-0.10)), z:DECK }, area:'car_deck' },
      { id:'car_deck', action:'load_unload', label:'Car deck', prompt:'Load · discharge', state:'vehicles', at:nlPt({ x:0, y:0, z:DECK }), reach:{ x:0, y:q3(YE-4.0), z:DECK }, area:'car_deck' },
      { id:'canteen', action:'use', label:'Canteen', prompt:'Buy a tea', at:{ x:0, y:q3((COUNTER.y0+COUNTER.y1)/2), z:q3(LR.z0+1.0) }, reach:{ x:0, y:q3(COUNTER.y0-R-0.02), z:LR.z0 }, area:'lounge' },
      { id:'mess_table', action:'use', label:'Mess table', prompt:'Sit in', at:{ x:q3((MESS.tx0+MESS.tx1)/2), y:q3((MESS.ty0+MESS.ty1)/2), z:q3(CR.z0+0.76) }, reach:{ x:q3(MESS.tx1+R+0.02), y:q3((MESS.ty0+MESS.ty1)/2), z:CR.z0 }, area:'crew_quarters', waitsOn:['sit'] },
      { id:'galley', action:'cook', label:'Galley range', prompt:'Put the kettle on', at:{ x:q3(GALLEY.x0+0.30), y:-2.56, z:q3(CR.z0+0.90) }, reach:{ x:q3(GALLEY.x0-R-0.02), y:q3(Math.max(-2.56, cq[0][1]+0.02)), z:CR.z0 }, area:'crew_quarters' },
      { id:'galley_sink', action:'wash', label:'Galley sink', prompt:'Wash up', at:{ x:q3(GALLEY.x0+0.30), y:-0.25, z:q3(CR.z0+0.93) }, reach:{ x:q3(GALLEY.x0-R-0.02), y:-0.25, z:CR.z0 }, area:'crew_quarters' },
      { id:'chart_table', action:'use', label:'Chart table', prompt:'Read the chart', at:{ x:q3((-BR.x+CHART.x1)/2), y:q3((CHART.y0+CHART.y1)/2), z:q3(BR.z0+0.95) }, reach:{ x:q3(CHART.x1+R+0.05), y:q3((CHART.y0+CHART.y1)/2), z:BR.z0 }, area:'wheelhouse' },
    ]);
    const cleats=[];
    for(const [id,y,x] of BOLL) for(const s of [-1,1]) cleats.push({ id:id+(s<0?'_port':'_star'), type:'bollard', pos:nlV([s*x,y,DECK+0.42]) });
    const _excluded=[
      { id:'washboards', of:'washboards', reason:'she has none: her sides are plated bulwarks and casings, and the car deck runs wall to wall between them. Nobody walks outboard of the casings.' },
      { id:'wheelhouse_tops', of:'area', z:ROOFZ, reason:'the two wheelhouse tops: floods, a searchlight, a horn, the sidelights; no way up, not standing surfaces.' },
      { id:'wheelhouse_stern', of:'room', reason:'the -y wheelhouse: the +y one’s mirror, drawn outside and in (cut key bridge shows both), its door drawn shut. It is not walked or steered from: the layout carries one helm and one aft-facing leaf per wall, and this room needs a second helm and a door in a wall that faces +y. '+
        'Its helm would stand at x 0, y '+q3(-HELM.y)+', z '+q3(HELM.z)+' (anchors.helmReverse), facing -y.' },
      { id:'lounge_door_north', of:'room', reason:'the lounge’s +y end door: drawn shut, for the same reason (a leaf in a wall that faces +y). The +y end deck is reached round the promenade.' },
      { id:'casings', of:'room', reason:'the side casings’ other spaces (the uptakes, the lockers, the engine room’s escapes): not drawn. Their two stairs are walk areas.' },
      { id:'engine_room', of:'room', reason:'the engine rooms and the propulsion rooms at each end, and the tanks and voids amidships: drawn under cut key below (the tank top, the bulkheads as stubs, four engines, two propulsion units, the tanks), not walked. No stair or hatch to them is drawn.' },
      { id:'seat_helm', of:'seat', at:nlPt(HELM), reason:'the helm chair: taken by the helm interact (drive).' },
      { id:'lounge_benches', of:'seat', at:{ x:q3((BENCH.xa+BENCH.xb)/2), y:q3(BENCH.rows[4]+BENCH.d/2), z:q3(LR.z0+0.42) }, waitsOn:['sit'], reason:'the lounge’s eighteen benches (nine rows each side of the aisle, about 110 seats) and the four on the end decks: sitting on them waits on a sit clip. anchors.benches gives each one’s seat line.' },
      { id:'mess_settee', of:'seat', at:{ x:q3(CR.x0+0.22), y:-1.50, z:q3(CR.z0+0.45) }, waitsOn:['sit'], reason:'the crew mess’s settee, round the table: sitting at it waits on a sit clip.' },
      { id:'working_gear', of:'cleat', reason:'the ramp posts and their wires are working gear, not tie-offs: mooring lines go to the eight bollards on the car deck (cleats[]). In her berth she is held in the linkspan’s dolphins on her belting.' },
    ];
    const benches=[]; for(const s of [-1,1]) for(const y of BENCH.rows) benches.push({ side:s<0?'port':'starboard', x0:q3(s*BENCH.xa), x1:q3(s*BENCH.xb), y:q3(y+BENCH.d/2), z:q3(LR.z0+0.42), faces:'+y' });
    return {
      schema:'hidden-harbours/hull-walk@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, label:HULL_LABEL,
      kind:'ship', units:'metres', frame:NL_FRAME, loa_m:L, loh_m:L, lengthOverRamps_m:LOA, beam_m:15.0, DWL, cockpitZ:DECK,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] },
      tags:{ lv:Object.assign({}, LV), ro:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:NL_WALK.stepTol, rule:NL_RULE, spawn:{ x:0, y:q3(-LY-R-0.60), area:'promenade', note:'on the -y end deck, outside the lounge door' }, areas },
      house:Object.assign({ door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
        rooms:[ { level:'bridge', name:'the +y wheelhouse (and its mirror at -y)', soleZ:BR.z0, ceilingZ:q3(BR.zt) }, { level:'house', name:'the passenger lounge and its canteen', soleZ:LR.z0, ceilingZ:q3(LR.zt) },
                { level:'below', name:'the crew’s mess, galley and four berths', soleZ:CR.z0, ceilingZ:CR.zt } ], fitCheck:'qa.fitCheck' }, nlHouseDecks(G.levels)),
      anchors:{ helm:nlPt(HELM), wheel:nlPt(WHEEL_HUB), pilot:nlPt(PILOT), helmReverse:{ x:0, y:q3(-HELM.y), z:q3(HELM.z), faces:'-y' }, berths,
        nav:{ port:nlPt(NAV.port), star:nlPt(NAV.star), stern:nlPt(NAV.stern), mast:nlPt(NAV.mast) },
        navReverse:{ port:nlPt(NAV_REV.port), star:nlPt(NAV_REV.star), stern:nlPt(NAV_REV.stern), mast:nlPt(NAV_REV.mast) },
        lamps:{ rampFloods:[1,-1].flatMap(e=>[-1.6,1.6].map(x=>nlPt({ x, y:e*(FYb+0.28), z:ROOFZ+0.10 }))), searchlights:[1,-1].map(e=>nlPt({ x:1.5, y:e*6.9, z:ROOFZ+0.44 })),
          lounge:[-6,-2,2,6].map(y=>nlPt({ x:0, y, z:LR.zt-0.05 })), wheelhouse:nlPt({ x:0, y:6.6, z:BR.zt-0.05 }), mess:nlPt({ x:3.5, y:-1.5, z:CR.zt-0.05 }), carDeck:[-9,-3,3,9].map(y=>nlPt({ x:0, y, z:PD-0.25 })) },
        ramps:{ bow:rampAnchor(1,tipB), stern:rampAnchor(-1,tipS),
          note:'each ramp’s toe, down, lies '+q3(tipB.z-DWL)+' m over the waterline she floats at and '+q3(tipB.y-YE)+' m outside its hinge: the linkspan’s lip meets it there. She cannot beach: her keel is '+DWL+' m under the waterline.' },
        cargo:{ deck:{ x0:-CAS.x0, x1:CAS.x0, y0:YS, y1:YE, z:DECK, clearHeight:q3(PD-0.20-DECK), rampWidth:q3(2*RAMP.hw) },
          lanes:LANES.map((x,i)=>({ id:'lane_'+(i+1), x, width:q3(LANES[1]-LANES[0]), y0:-laneEnd(i), y1:laneEnd(i), slots:LANE_N[i], pitch:CAR.pitch, slotY:Array.from({length:LANE_N[i]},(_,k)=>q3(slotY(i,k))), leadsTo:(i===1||i===2)?'the ramp, straight':'the ramp, by merging into the centre pair past the lane’s end' })), carSpaces:LANE_N.reduce((a,b)=>a+b,0), stacks,
          note:'four lanes at a 5.2 m pitch: 9 slots in each centre lane and 8 in each outer one, 34 car spaces; a truck takes two slots, in the centre lanes only (they alone lead straight onto the 6.8 m ramps). the slots are marks for small cars; what really fits, by true lengths, stands in ferry/loads.json, and stacks is empty here' },
        counter:{ x0:-COUNTER.x, x1:COUNTER.x, y0:COUNTER.y0, y1:COUNTER.y1, z:q3(LR.z0+1.0) }, benches,
        galley:{ range:{ x:q3(GALLEY.x0+0.30), y:-2.56, z:q3(CR.z0+0.90) }, sink:{ x:q3(GALLEY.x0+0.30), y:-0.25, z:q3(CR.z0+0.93) }, table:{ x:q3((MESS.tx0+MESS.tx1)/2), y:q3((MESS.ty0+MESS.ty1)/2), z:q3(CR.z0+0.76) } },
        funnels:[-1,1].map(s=>({ x:s*FUNNEL.x, y:FUNNEL.y, z0:RZ, z1:q3(FUNNEL.zt), r:FUNNEL.r })), mast:{ x:0, y:MAST.y, z0:RZ, z1:MAST.zt },
        liferafts:RAFTS.map(([x,y])=>nlPt({ x, y, z:PD+0.50 })) },
      interact, cleats, washboards:[], _excluded,
      rock:{ frames:ROCK.frames, rollA:ROCK.rollA, pitchA:ROCK.pitchA, heaveA:ROCK.heaveA, period:ROCK.period },
      qa:{ fitCheck:fitCheck() },
    };
  }

  const HULL_OBJ={ id:HULL_ID, label:HULL_LABEL, kind:'ship', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEY, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV },
    schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, DWL, cockpitZ:DECK, loa:L, lengthOverRamps:LOA,
    DIRS:8, navMounts, station };
  // the sister: the same hull, decks, lanes, ramps, doors, rooms and walk; her own funnels, mast, boats, windows, plates and paint
  const SISTER_ID='island_ferry_2', SISTER_LABEL='Island car ferry · 58 m, the second ship', asB=(o)=>Object.assign({}, o&&typeof o==='object'?o:{}, { ship:'b' }), P2=(o)=>Object.assign({ scheme:'shell-white' }, asB(o));
  function walkB(){ const w=walk(); w.hull=SISTER_ID; w.label=SISTER_LABEL; w.anchors.funnels=[-1,1].map(s=>({ x:q3(s*5.02), y:0, z0:RZ, z1:q3(RZ+2.59), hx:0.62, hy:0.78, wing:1.95 })); w.anchors.liferafts=[]; w.anchors.lifeboats=[-1,1].map(s=>({ x:q3(s*7.56), y:q3(s*4.35), z:q3(RZ+0.42), l:5.3, w:1.28 })); return w; }
  const SISTER_OBJ=Object.assign({}, HULL_OBJ, { id:SISTER_ID, label:SISTER_LABEL, faceList:(s)=>faceList(asB(s)), geometry:()=>Object.assign({}, geometry(), { hull:SISTER_ID }), matsFor:(id)=>matsFor(id||'shell-white'), walk:walkB, render:(d,o)=>render(d,P2(o)), renderCut:(d,k,o)=>renderCut(d,k,P2(o)), defaultScheme:'shell-white' });
  const HULLS={ island_ferry:HULL_OBJ, island_ferry_2:SISTER_OBJ };
  function byId(id){ return HULLS[id]||null; }

  root.IslandFerryIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT,
    order:['N','NE','E','SE','S','SW','W','NW'],
    HULL, BOOT, CREAM, DECKF, WOOD, GLAS, BUFF, STEEL, IRON, SAFE, KEY,
    render, renderCut, renderRampBow, renderRampStern, renderVehicles,
    allFaces:(o)=>{ const s=stateOf(o||{}); return assemble(s).F.concat(doorFaces(s.door)); },
    ROCK, rock:rockMotion, HELM, navMounts, DOOR:LDOOR, LDOOR, WDOOR, geometry, doorFaces, LEVEL_IDS:LV,
    WHEEL_GEO, WHEEL_HUB, PILOT, rampTip,
    loft:{ station, skin, dfrac, bowRake, L, TH, DECK, SD, NSEG, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } },
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, SLOTS,
    PAINTS:Object.keys(SCHEMES).map(id=>({ id, name:SCHEMES[id].name })),
    // the hull layout (ADR 0048 §8 A): one hull, through byId('island_ferry'); the same names for the default hull
    festive, AGES:['kept','light','tired','new'], SHIPS:['a','b'], SEASONS:['none','winter','december'],
    byId, HULLS, hullIds:Object.keys(HULLS), defaultHull:HULL_ID, id:HULL_ID, label:HULL_LABEL, LV, RO, GHOST_ROLES, kind:'ship',
    faceList, partFaces, interiorFaces, matsFor, walk, fitCheck, DWL, cockpitZ:DECK, loa:L, lengthOverRamps:LOA,
    GAIN, BIAS, LN, BAYER, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV } };
})(typeof window !== 'undefined' ? window : globalThis);
