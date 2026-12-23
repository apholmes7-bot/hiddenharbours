/* lobsterCarrierIsoRig.js — LOBSTER COLLECTOR BOAT, 14 m, in the hull layout (ADR 0048 §8 A)
   (procedural, zero dependencies, ¾ top-down, 8 directions). Spec: docs/art/hull-layout-spec.md.

   A buyer's boat: she goes round the islands and the outports, takes the catch off the fishing boats alongside and
   carries it live to the pound. Cape Island lines (a high flared bow, the sheer sweeping down to a low, broad
   after deck, a square transom), the wheelhouse FORWARD on its washboards, a cuddy under the foredeck. What makes
   her a collector and not a lobster boat is all on the after deck: two live seawater TANK CHESTS under hinged
   lids, the circulating pump and its hoses, stacks of lobster CRATES, a WEIGHING STATION with a hanging scale,
   a small DERRICK on the house top to swing a crate over the side, and a row of ball fenders down each side for
   the boats that lie to her. No traps, no hauler.

   Built from sideDraggerIsoRig.js as the kit's landing craft is: the paint mixer, the solids, the tags, the
   painter, the walk builders, the room builders, the leaf and the door spec are hers, text for text; the hull's
   lines, the arrangement, the parts that move, the rooms and the walk are this boat's own. No wear block.

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.

   API (global LobsterCarrierIso; the hull is byId('lobster_carrier') and the same names stand on the global):
     faceList(state), partFaces(id, state), interiorFaces(), doorFaces(t), geometry(), matsFor(scheme),
     walk(), fitCheck(tol), render(dir, opts), renderCut(dir, key, opts), schemeIds, defaultScheme,
     GAIN, BIAS, LN, BAYER, PX, W, H, pivot, defaultElev, DWL, cockpitZ, loa.
   State keys (geometry().states): lids 0..1 (the tank chests' lids: shut -> thrown open), derrick 0..1 (the boom
     along the centreline over the deck -> swung out abeam to port), hook 0..1 (a crate on the derrick's hook:
     drawn from 0.5), load 0..1 (the crate stacks aft: drawn from 0.5), doorOpen 0..1 (render option; the leaf is
     doorFaces(t)). */
(function (root) {
  const PX = 32, S = 32;
  const W = 512, H = 448, cx = 256, cy = 284;            // cell + pivot (projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                          // ADR 0031: the fleet draws no keyline
  const ROCK = { frames: 8, rollA: 3.4, pitchA: 2.0, heaveA: 1.4, period: 2.9 };  // 14 m, light and beamy: livelier than the landing craft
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
  const KEY   = '#140f0c';


  // ---- colourways: fleet paints (the Cape Islander's and the stern trawler's hexes), so every tone is the fleet's ----
  // (slot cove is the stripe under the rail and the rail's cap; slot gear is the derrick, its mast, the pump's motor and the tank chests' sides)
  const SCHEMES = {
    'buyer-red':    { name:'Buyer Red',    hull:'#a8452f', house:'#e6ddc6', cove:'#eef0ea', gear:'#d8b548', bottom:'#2b3338',
                      note:'the buyer’s own colours: a red hull with a white stripe and cap, a cream house, yellow tank chests and derrick, a black boot. Nothing else in the harbour is painted like her' },
    'buyer-white':  { name:'Buyer White',  hull:'#eef0ea', house:'#e6ddc6', cove:'#a8452f', gear:'#d8b548', bottom:'#6e2f25',
                      note:'a white hull with a red stripe and cap, a cream house, a yellow derrick, red oxide below: the buyer’s boat, seen a mile off' },
    'harbour-blue': { name:'Harbour Blue', hull:'#27456b', house:'#e2e3dc', cove:'#e2e3dc', gear:'#c9552f', bottom:'#6e2f25',
                      note:'deep blue topsides, a white stripe, cap and house, a red lead derrick, red oxide below' },
    'bottle-green': { name:'Bottle Green', hull:'#31694c', house:'#efe9d7', cove:'#e0b13a', gear:'#e0b13a', bottom:'#2b3338',
                      note:'bottle green topsides, a yellow stripe, cap and derrick, a cream house, a black boot' },
    'herring-gull': { name:'Herring Gull', hull:'#c8ccc6', house:'#f6f1e3', cove:'#a8452f', gear:'#cf7a35', bottom:'#2b3338',
                      note:'gull grey topsides, a red stripe and cap, a white house, an ochre derrick, a black boot' },
  };
  const DEFAULT_SCHEME = 'buyer-red';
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
    // Buyer yellow uses the mussel boat's warm machinery shadows. The generated
    // ramp turns green on the shaded ends of the tanks and the underside of the boom.
    const gearR=fixed.gear || (hex('gear')==='#d8b548' ?
      ['#5c4a1e','#7a6228','#987c34','#d0b359','#dec374','#e9d18d'] : hex('gear')===hex('cove') ? coveR : rampFrom(hex('gear'),6,{anchor:0.62}));
    const botR=fixed.bottom || (hex('bottom')==='#2b3338' ? BOOT : rampFrom(hex('bottom'),7,{anchor:0.86, floor:0.50}));
    const mats = { hull:{ramp:hullR,off:0,dith:0},     boot:{ramp:botR,off:0,dith:0},
                   cream:{ramp:houseR,off:0,dith:0},   cove:{ramp:coveR,off:0,dith:0},
                   deck:{ramp:DECKF,off:0,dith:0},     wood:{ramp:WOOD,off:0,dith:0},
                   glas:{ramp:GLAS,off:0,dith:0},      buff:{ramp:gearR,off:0,dith:0},
                   steel:{ramp:STEEL,off:0,dith:0},    iron:{ramp:IRON,off:0,dith:0},
                   blk:{ramp:BOOT,off:-1,dith:0},      dark:{ramp:BOOT,off:-2,dith:0},
                   safe:{ramp:SAFE,off:0,dith:0} };
    const rindex={};
    [hullR,botR,houseR,coveR,DECKF,WOOD,GLAS,gearR,STEEL,IRON,BOOT,SAFE].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id, name:base.name||'Custom', base:{ hull:hex('hull'), house:hex('house'), cove:hex('cove'), gear:hex('gear'), bottom:hex('bottom') },
                note:base.note||'', ramps:{ hull:hullR, house:houseR, cove:coveR, gear:gearR, bottom:botR }, mats, rindex };
    _pal[key]=out;
    return out;
  }

  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));


  // ---- the hull: Cape Island lines, hard-chined as the fleet's working boats are drawn ------------------
  const L = 13.7, TH = 0.06, DECK = 1.25, FD = 2.45;      // L between the transom and the stem's foot; the working deck; the foredeck
  const NSEG = 24;
  const RAKE = 0.30;                                      // the stem leans forward 0.30 m at the sheer: LOA 14.0
  const LOA = L + RAKE;
  const DWL = 0.80;                                       // the waterline she floats at, her tanks full (no flotation row yet: this becomes it)
  // ---- offsets table: stern(0) -> bow(8). [sheerHalf, bottomHalf, depth, keelZ] (m); sheerZ = kz+depth ----
  // the beam carried right aft (5.0 m), a low sheer aft of amidships sweeping up to a high flared bow
  const T = [
    [2.35,2.05,1.75,0.30],   // 0 transom              sheer 2.05
    [2.45,2.15,1.90,0.15],   // 1                      2.05
    [2.50,2.20,2.00,0.05],   // 2 max beam             2.05
    [2.50,2.20,2.07,0.00],   // 3                      2.07
    [2.48,2.10,2.15,0.00],   // 4 amidships            2.15
    [2.38,1.85,2.30,0.00],   // 5                      2.30
    [2.10,1.35,2.50,0.02],   // 6                      2.52
    [1.45,0.70,2.70,0.08],   // 7 the flare            2.78
    [0.12,0.06,2.80,0.25],   // 8 the stem             3.05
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
  const YS = -L/2;                                        // the transom
  const ZBOOT = 0.92;                                     // the boot-top
  const BMAT = [['boot',0.3,0],['hull',1.0,0],['cove',0.9,0.01],['hull',1.0,0]];
  // the shell's bands: the boot to ZBOOT, the topsides, the stripe 0.30 .. 0.18 under the sheer, the sheer strake
  const bandFr=(u,k)=>{ const st=station(u), sh=st.kz+st.dep; return k===0 ? 0 : k===4 ? 1 : fracAt(st, k===1 ? Math.min(ZBOOT, sh-0.50) : k===2 ? sh-0.30 : sh-0.18); };
  const shellQuad=(side,i,k)=>{ const u0=i/NSEG, u1=(i+1)/NSEG;
    return [skin(side,u0,bandFr(u0,k)),skin(side,u1,bandFr(u1,k)),skin(side,u1,bandFr(u1,k+1)),skin(side,u0,bandFr(u0,k+1))]; };
  const hsIn=(y)=>{ const u=uOf(y); return Math.abs(skin(1,u,1,true)[0]); };   // the bulwark's inner face at the sheer, at world y
  const shY=(y)=>sheerU(uOf(y));                          // the sheer's height at world y
  // the wheelhouse (level bridge), forward, standing on the working deck between the washboards; under the
  // foredeck ahead of it, the cuddy (level below)
  const HXw = 1.70, WYa = 0.20, FYb = 2.90, FYt = 2.66;
  const WZ0 = DECK, WZ1 = 3.55, ROOFZ = 3.61;
  const xwz=(z)=> HXw;                                    // plumb sides
  const yFront=(z)=> FYb + (FYt-FYb)*(z-WZ0)/(WZ1-WZ0);   // the front rakes aft as it rises
  const WDOOR = { id:'wheelhouse_door', kind:'hinge', face:'aft', y:WYa, x0:-0.10, x1:0.60, z0:WZ0+0.05, z1:3.20,
                  hinge:'starboard', swingDeg:105, maxDeg:105, clearAt:0.60, sillZ:WZ0, lv:'bridge' };
  const DOOR = WDOOR, LEAVES = [WDOOR];
  const BR_F = +(WZ0+0.02).toFixed(2);                    // the wheelhouse's sole
  // the cuddy: under the foredeck, from the wheelhouse's front to the stem's flare. Its sides stand plumb in two
  // tiers: the lower as wide as the hull is at the sole, the upper (from the berths' flat up) as wide as it is there
  const CU = { y0:2.98, y1:6.15, z0:0.75, zb:1.25, zt:+(FD-0.06).toFixed(2) };
  const cuAt=(y,z)=>halfAt(y,z,1)-0.04;
  const CUX = { lo0:+cuAt(CU.y0,CU.z0).toFixed(3), lo1:+cuAt(CU.y1,CU.z0).toFixed(3), hi0:+cuAt(CU.y0,CU.zb).toFixed(3), hi1:+cuAt(CU.y1,CU.zb).toFixed(3) };
  const cuT=(y)=>(y-CU.y0)/(CU.y1-CU.y0);
  const xLo=(y)=>lerp(CUX.lo0,CUX.lo1,cuT(y)), xHi=(y)=>lerp(CUX.hi0,CUX.hi1,cuT(y));
  const BL = { sole:CU.z0, ceil:CU.zt };
  // the companion: three steps down forward from the wheelhouse, under its front, to the cuddy's sole
  const ST_DN = { x0:0.80, x1:1.48, y0:1.95, y1:3.15, z0:BR_F, z1:CU.z0, n:3 };
  // the helm: the cruiser's seated fit (30 of 30 on character rig 10.3), as the side dragger carries it
  const CONSOLE_Y = 2.20;
  const WHEEL_HUB = { x:-0.35, y:CONSOLE_Y-0.18, z:BR_F+0.79 };
  const WHEEL_GEO = { rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };
  const HELM  = { x:-0.35, y:CONSOLE_Y-0.60, z:BR_F+0.51 };
  const PILOT = { x:-0.35, y:CONSOLE_Y-0.16, z:BR_F };
  // Leave a path between the table and the chair after both get foot clearance.
  const CHART = { x1:-1.21, y0:0.36, y1:1.00 };           // the slip table, in the wheelhouse's port after corner
  const GZ0 = WZ0+1.15, GZ1 = WZ0+1.95;
  const W_FRONT = [[-1.55,-0.60],[-0.45,0.45],[0.60,1.55]];
  const W_SIDE  = [[0.50,1.20],[1.40,2.10]];
  const W_AFT   = [[-1.50,-0.40],[0.90,1.50]];
  // the berths: one athwartships across the cuddy's after end, head to port; the V-berth filling the bow, heads aft
  const BERTH_A = (()=>{ const y0=3.04, y1=3.84, x0=+(-(xHi(y1)-0.03)).toFixed(2); return { id:'berth_aft', x0, x1:+(x0+2.18).toFixed(2), y0, y1, top:CU.z0+0.55 }; })();
  const BERTH_V = { id:'berth_v', y0:3.95, y1:6.12, top:CU.z0+0.55 };
  const BERTHS = [BERTH_A];                               // (the room builders' own name for the athwartships ones)
  // the gear
  const MAST = { x:0, y:0.55, zt:ROOFZ+2.60, goose:ROOFZ+0.50 };
  const BOOM = { len:5.60, slew:[0,90], elev:[16,22], hook:[DECK+1.90, 2.75] };   // 5.19 m of outreach abeam: the hook plumbs 2.69 m outside the rail, over a boat lying on the fenders
  const CRATE_MATS = ['steel','safe','steel','buff','steel','steel','safe','steel','buff'];
  const KEPT = { 0:2, 3:2, 1:1 };                         // the empties she always carries: stack index -> crates kept aboard at load 0
  const TANKS = [ { id:'tank_port', x0:-2.02, x1:-0.92 }, { id:'tank_star', x0:0.92, x1:2.02 } ];
  const TANK = { y0:-4.40, y1:-1.50, h:0.85, lidDeg:100 };
  const PUMP = { x0:-1.95, x1:-1.25, y0:-0.75, y1:-0.15, h:0.50 };
  const SCALE = { x0:0.95, x1:1.55, y0:-0.80, y1:-0.10, post:{ x:1.95, y:-0.45 }, arm:1.25, top:DECK+2.10 };
  const CRATE = { hw:0.405, hl:0.255, h:0.38 };           // an IPL-style lobster crate, 0.81 x 0.51 x 0.38 m, lying athwartships
  // the crate stacks aft: [x, y, how many high]
  const STACKS = [[-1.55,-6.35,4],[-0.70,-6.35,4],[0.70,-6.35,3],[1.55,-6.35,4],[-1.55,-5.80,3],[-0.70,-5.80,2],[1.55,-5.80,3],[-1.55,-5.25,2],[1.55,-5.25,1]];
  const FENDERS = [-5.60,-3.40,-1.20,1.00,3.00];
  const CLEATS = [ ['quarter',-6.30], ['mid',-0.60] ];
  const SAMSON = { y:5.55 };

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
    // a rail: stanchions at pts (their feet), a top rail h up and a mid rail half way
    const rail=(pts,h,mat,skip)=>{
      for(let i=0;i<pts.length;i++){ const p=pts[i]; tubeF(p,[p[0],p[1],p[2]+h],0.022,mat,-0.1);
        if(i+1<pts.length && !(skip&&skip(i))){ const q=pts[i+1];
          tubeF([p[0],p[1],p[2]+h],[q[0],q[1],q[2]+h],0.028,mat,0.15); tubeF([p[0],p[1],p[2]+h*0.5],[q[0],q[1],q[2]+h*0.5],0.018,mat,-0.1); } } };
    const UF = uOf(FYb), UA = uOf(WYa);
    const cleatF=(x,y,z)=>{ boxF([x,y,z+0.03],[0.05,0.07,0.03],'iron',0.3); boxF([x,y,z+0.085],[0.045,0.20,0.025],'iron',0.8); };

    // ================= THE HULL =======================================================================
    TAG('hull','shell');
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++) for(let k=0;k<BMAT.length;k++)
      fo(shellQuad(side,i,k),BMAT[k][0],BMAT[k][1],BMAT[k][2],[side,0,0]);
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG;
      fo([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'boot',-1.0,0,[0,0,-1]); }
    for(let k=0;k<BMAT.length;k++)                         // the transom
      fo([skin(-1,0,bandFr(0,k)),skin(1,0,bandFr(0,k)),skin(1,0,bandFr(0,k+1)),skin(-1,0,bandFr(0,k+1))],BMAT[k][0],BMAT[k][1]-0.5,BMAT[k][2],[0,-1,0]);
    for(let k=0;k<BMAT.length;k++)                         // the stem's face
      fo([skin(-1,1,bandFr(1,k)),skin(1,1,bandFr(1,k)),skin(1,1,bandFr(1,k+1)),skin(-1,1,bandFr(1,k+1))],BMAT[k][0],BMAT[k][1]+0.3,BMAT[k][2],[0,1,0.1]);
    // the bulwarks' inner faces: from the working deck up abaft the foredeck, from the foredeck up ahead of it
    { const N=30;
      for(const side of [-1,1]) for(let i=0;i<N;i++){ const u0=i/N, u1=(i+1)/N, ym=yOf((u0+u1)/2);
        const f0=(u)=>fracAt(station(u), ym<FYb ? DECK : FD);
        if(ym>=FYb && sheerU(u0)-FD<0.03 && sheerU(u1)-FD<0.03) continue;
        fo([skin(side,u0,f0(u0),true),skin(side,u1,f0(u1),true),skin(side,u1,1,true),skin(side,u0,1,true)],'cream',-0.7,0,[-side,0,0]);
      }
      // the rail's cap, stem to stern
      for(const side of [-1,1]) for(let i=0;i<N;i++){ const u0=i/N, u1=(i+1)/N, up=0.012;
        const a=skin(side,u0,1), b=skin(side,u1,1), c=skin(side,u1,1,true), d=skin(side,u0,1,true);
        fo([[a[0]+side*0.04,a[1],a[2]+up],[b[0]+side*0.04,b[1],b[2]+up],[c[0]-side*0.04,c[1],c[2]+up],[d[0]-side*0.04,d[1],d[2]+up]],'cove',1.4,0,[0,0,1]); }
      const t0=skin(1,0,1,true), zs=sheerU(0);
      pY(F,1,YS+TH,-t0[0],t0[0],DECK,zs,'cream',-0.2);                                   // the transom, inside
      fo([[-T[0][0]-0.04,YS-0.02,zs+0.012],[T[0][0]+0.04,YS-0.02,zs+0.012],[t0[0],YS+TH+0.04,zs+0.012],[-t0[0],YS+TH+0.04,zs+0.012]],'cove',1.4,0,[0,0,1]); }

    TAG('hull','trim');
    // ---- the guard: black belting under the sheer, stem to stern -----------------------------------------
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){
      const u0=i/NSEG, u1=(i+1)/NSEG, o=0.05, s0=sheerU(u0), s1=sheerU(u1);
      const a0=onHull(side,u0,s0-0.16,o), a1=onHull(side,u1,s1-0.16,o), b0=onHull(side,u0,s0-0.04,o), b1=onHull(side,u1,s1-0.04,o);
      fo([a0,a1,b1,b0],'blk',1.6,0.02,[side,0,0]);
      fo([b0,b1,onHull(side,u1,s1-0.04,0),onHull(side,u0,s0-0.04,0)],'blk',2.4,0.02,[0,0,1]);
    }
    for(const side of [-1,1]){
      // the ball fenders down each side, hung from the rail on their lanyards: the boats that sell to her lie on these
      for(const y of FENDERS){ const u=uOf(y), zc=shY(y)-0.66;
        fo(ngon(8,0.27,(a,b)=>onHull(side,u+a/L,zc+b,0.14)),'safe',0.2,0.04,[side,0,0]);
        fo(ngon(8,0.13,(a,b)=>onHull(side,u+(a-0.05)/L,zc+b+0.07,0.15)),'safe',1.4,0.05,[side,0,0]);
        fo([onHull(side,u-0.07/L,zc+0.24,0.14),onHull(side,u+0.07/L,zc+0.24,0.14),onHull(side,u+0.07/L,zc+0.34,0.14),onHull(side,u-0.07/L,zc+0.34,0.14)],'iron',0.6,0.04,[side,0,0]);
        fo([onHull(side,u-0.025/L,zc+0.34,0.12),onHull(side,u+0.025/L,zc+0.34,0.12),onHull(side,u+0.025/L,shY(y)-0.16,0.12),onHull(side,u-0.025/L,shY(y)-0.16,0.12)],'iron',1.2,0.04,[side,0,0]); }
      // draft marks at the stern; her number on the bow, in blocks
      for(let k=0;k<3;k++){ const z0=1.02+k*0.22, uc=0.04, du=0.10/L;
        fo([onHull(side,uc-du,z0,0.012),onHull(side,uc+du,z0,0.012),onHull(side,uc+du,z0+0.10,0.012),onHull(side,uc-du,z0+0.10,0.012)],'iron',0.6,0.03,[side,0,0]); }
      [0.800,0.822,0.844].forEach((uc)=>{ const du=0.12/L, z=1.95;
        fo([onHull(side,uc-du,z-0.17,0.012),onHull(side,uc+du,z-0.17,0.012),onHull(side,uc+du,z+0.17,0.012),onHull(side,uc-du,z+0.17,0.012)],'iron',0.6,0.03,[side,0,0]); });
      // the deck's scuppers, and the tanks' overflow
      for(const y of [-6.0,-4.9,-0.6]){ const u=uOf(y), du=0.22/L;
        fo([onHull(side,u-du,DECK+0.03,0.012),onHull(side,u+du,DECK+0.03,0.012),onHull(side,u+du,DECK+0.15,0.012),onHull(side,u-du,DECK+0.15,0.012)],'blk',-0.4,0.03,[side,0,0]); }
    }

    // ================= THE WORKING DECK: stern to the wheelhouse's front ==================================
    TAG('main_deck','floor',{ blk:'fit' });
    // Take the plate to the inner skin, just under the liner. The walk's
    // narrower clearance leaves a slit of red hull along the crate aisle.
    { const N=14, y0=YS+TH, y1=FYb, edge=y=>halfAt(y,DECK,true)+0.02;
      for(let i=0;i<N;i++){ const ya=lerp(y0,y1,i/N), yb=lerp(y0,y1,(i+1)/N), xa=edge(ya), xb=edge(yb);
        for(const [fa,fb,b] of [[-1,-0.38,0.15],[-0.38,0.38,-0.15],[0.38,1,0.15]])
          fo([[fa*xa,ya,DECK],[fb*xa,ya,DECK],[fb*xb,yb,DECK],[fa*xb,yb,DECK]],'deck',b,0,[0,0,1]); } }
    // the washboards: the side decks at the sheer, from the wheelhouse's after end forward to the foredeck
    { const N=5;
      for(const side of [-1,1]){
        for(let i=0;i<N;i++){ const ya=lerp(WYa,FYb,i/N), yb=lerp(WYa,FYb,(i+1)/N), za=shY(ya)-0.02, zb=shY(yb)-0.02;
          fo([[side*HXw,ya,za],[side*hsIn(ya),ya,za],[side*hsIn(yb),yb,zb],[side*HXw,yb,zb]],'deck',0.5,0,[0,0,1]); }
        pY(F,-1,WYa,Math.min(side*HXw,side*hsIn(WYa)),Math.max(side*HXw,side*hsIn(WYa)),DECK,shY(WYa)-0.02,'cream',-0.5);
        pX(F,-side,side*HXw,WYa,FYb,DECK,shY(WYa)-0.02,'cream',-0.9); } }
    TAG('main_deck','fit',{ deck:'trim' });
    for(const s of [-1,1]) for(const [id,y] of CLEATS) cleatF(s*(hsIn(y)+0.03),y,shY(y)+0.012);
    // ---- the empties she never lands: a few crates kept aboard, so she reads as a collector with her deck clear ----
    STACKS.forEach(([x,y],i)=>{ for(let k=0;k<(KEPT[i]||0);k++) crate(F, x, y, DECK+k*CRATE.h, CRATE_MATS[(i*2+k)%CRATE_MATS.length], k%2?0.5:0.2); });
    // ---- the tank chests: two insulated seawater tanks, their rims; the water and what floats in it shows when the lids are thrown back ----
    for(const Tk of TANKS){ const z1=DECK+TANK.h, xm=(Tk.x0+Tk.x1)/2;
      pY(F,-1,TANK.y0,Tk.x0,Tk.x1,DECK,z1,'buff',-0.2); pY(F,1,TANK.y1,Tk.x0,Tk.x1,DECK,z1,'buff',0.4);
      pX(F,-1,Tk.x0,TANK.y0,TANK.y1,DECK,z1,'buff',0.1); pX(F,1,Tk.x1,TANK.y0,TANK.y1,DECK,z1,'buff',-0.4);
      for(const [xa,xb,ya,yb] of [[Tk.x0,Tk.x1,TANK.y0,TANK.y0+0.08],[Tk.x0,Tk.x1,TANK.y1-0.08,TANK.y1],[Tk.x0,Tk.x0+0.08,TANK.y0,TANK.y1],[Tk.x1-0.08,Tk.x1,TANK.y0,TANK.y1],[Tk.x0,Tk.x1,(TANK.y0+TANK.y1)/2-0.05,(TANK.y0+TANK.y1)/2+0.05]])
        pZ(F,1,z1,xa,xb,ya,yb,'steel',1.2);                                              // the rim and the bar between the two lids
      pZ(F,1,z1-0.14,Tk.x0+0.08,Tk.x1-0.08,TANK.y0+0.08,TANK.y1-0.08,'glas',2.4);         // the water
      for(const [dy,m] of [[-1.05,'safe'],[-0.35,'steel'],[0.50,'buff'],[1.10,'steel']])  // crates afloat in it, awash
        pZ(F,1,z1-0.13,xm-0.38,xm+0.38,(TANK.y0+TANK.y1)/2+dy-0.22,(TANK.y0+TANK.y1)/2+dy+0.22,m,-0.8,0.01);
      for(const y of [TANK.y0+0.55,TANK.y1-0.55]) boxF([xm,y,DECK+0.05],[0.57,0.06,0.05],'wood',-0.4);   // the chocks it stands on
      const band=DECK+0.30; pX(F,Tk.x0<0?1:-1,Tk.x0<0?Tk.x1+0.004:Tk.x0-0.004,TANK.y0+0.10,TANK.y1-0.10,band,band+0.10,'iron',0.9,0.01); }
    // ---- the circulating pump, to port under the wheelhouse's after windows: a pump on its bed, the motor, the hoses ----
    { const P=PUMP, xm=(P.x0+P.x1)/2, ym=(P.y0+P.y1)/2, zt=DECK+P.h;
      boxF([xm,ym,DECK+0.06],[(P.x1-P.x0)/2,(P.y1-P.y0)/2,0.06],'iron',0.2);
      boxF([xm-0.10,ym,DECK+0.30],[0.20,0.22,0.18],'steel',0.3);
      cylF([xm+0.08,ym,DECK+0.32],[xm+0.34,ym,DECK+0.32],0.16,8,'buff',0,0,2,null,0.5);
      // the suction over the port rail; a hose to each tank
      const zr=shY(ym)+0.10, xo=hsIn(ym)+0.16;
      tubeF([P.x0+0.10,ym,zt-0.10],[P.x0+0.10,ym,zr],0.045,'steel',0.2); tubeF([P.x0+0.10,ym,zr],[-xo,ym,zr],0.045,'steel',0.5); tubeF([-xo,ym,zr],[-xo,ym,zr-0.55],0.045,'steel',-0.1);
      const zh=DECK+TANK.h+0.04, tp=TANKS[0], ts=TANKS[1];
      tubeF([xm-0.10,P.y0,DECK+0.30],[xm-0.10,TANK.y1+0.04,DECK+0.30],0.05,'blk',1.8); tubeF([xm-0.10,TANK.y1+0.04,DECK+0.30],[xm-0.10,TANK.y1-0.10,zh],0.05,'blk',1.8);
      tubeF([P.x1,ym-0.12,DECK+0.06],[ts.x0+0.50,TANK.y1+0.34,DECK+0.06],0.05,'blk',2.2); tubeF([ts.x0+0.50,TANK.y1+0.34,DECK+0.06],[ts.x0+0.50,TANK.y1-0.10,zh],0.05,'blk',1.8); }
    // ---- the weighing station, to starboard: a bench, a gallows over it, the hanging scale and its pan ----
    { const Sc=SCALE, xm=(Sc.x0+Sc.x1)/2, ym=(Sc.y0+Sc.y1)/2, Pp=Sc.post;
      boxF([xm,ym,DECK+0.18],[(Sc.x1-Sc.x0)/2,(Sc.y1-Sc.y0)/2,0.18],'wood',0.4,-0.2);
      cylF([Pp.x,Pp.y,DECK],[Pp.x,Pp.y,Sc.top],0.05,6,'steel',0,0,0); boxF([Pp.x,Pp.y,DECK+0.04],[0.12,0.12,0.04],'iron',0.3);
      tubeF([Pp.x,Pp.y,Sc.top],[Sc.arm-0.10,Pp.y,Sc.top],0.045,'steel',0.4); tubeF([Pp.x,Pp.y,Sc.top-0.55],[Pp.x-0.50,Pp.y,Sc.top],0.03,'steel',-0.2);
      const zd=Sc.top-0.42;                                                              // the dial: a white face in a dark case, its needle
      tubeF([Sc.arm,Pp.y,Sc.top],[Sc.arm,Pp.y,zd+0.20],0.02,'iron',0.4);
      boxF([Sc.arm,Pp.y,zd],[0.24,0.06,0.24],'iron',0.5);
      for(const [yy,dir] of [[Pp.y-0.064,-1],[Pp.y+0.064,1]]){ fo(ngon(8,0.20,(a,b)=>[Sc.arm+a,yy,zd+b]),'cream',1.2,0.03,[0,dir,0]);
        fo([[Sc.arm-0.02,yy+dir*0.004,zd],[Sc.arm+0.02,yy+dir*0.004,zd],[Sc.arm+0.10,yy+dir*0.004,zd+0.15],[Sc.arm+0.06,yy+dir*0.004,zd+0.17]],'safe',0.2,0.04,[0,dir,0]); }
      tubeF([Sc.arm,Pp.y,zd-0.24],[Sc.arm,Pp.y,zd-0.42],0.02,'iron',0.4);
      const zp=DECK+0.62;                                                                // the pan on its four chains, a crate's size
      for(const [dx,dy] of [[-0.36,-0.22],[0.36,-0.22],[-0.36,0.22],[0.36,0.22]]) tubeF([Sc.arm,Pp.y,zd-0.42],[Sc.arm+dx,Pp.y+dy,zp+0.03],0.014,'steel',-0.2);
      F.push.apply(F, slab([Sc.arm,Pp.y,zp],[0.42,0.27,0.03],'steel',0.6,-0.3)); }

    // ================= THE FOREDECK (level foredeck: it lifts over the cuddy) ============================
    TAG('foredeck','floor');
    { const N=10, y1=yAtU(1,FD)-0.04;
      for(let i=0;i<N;i++){ const ya=lerp(FYb,y1,i/N), yb=lerp(FYb,y1,(i+1)/N), xa=halfAt(ya,FD,1), xb=halfAt(yb,FD,1);
        fo([[-xa,ya,FD],[xa,ya,FD],[xb,yb,FD],[-xb,yb,FD]],'deck',0.45,0,[0,0,1]); } }
    TAG('foredeck','fit',{ cream:'tall' });
    { boxF([0,SAMSON.y,FD+0.25],[0.09,0.09,0.25],'wood',0.4); tubeF([-0.24,SAMSON.y,FD+0.34],[0.24,SAMSON.y,FD+0.34],0.035,'iron',0.6);   // the samson post and its norman pin
      boxF([0,4.05,FD+0.07],[0.36,0.36,0.07],'cream',0.6); boxF([0,4.05,FD+0.15],[0.30,0.30,0.01],'cove',0.4);                              // the cuddy's hatch
      // the anchor, lashed on the foredeck to port, its chain to the post
      tubeF([-0.62,4.55,FD+0.05],[-0.50,5.25,FD+0.05],0.035,'iron',0.6); tubeF([-0.86,4.62,FD+0.05],[-0.40,4.52,FD+0.05],0.035,'iron',0.3);
      tubeF([-0.50,5.25,FD+0.05],[-0.10,SAMSON.y-0.06,FD+0.06],0.022,'steel',-0.4);
      // a grab rail along the foredeck's after end, each side of the house
      for(const s of [-1,1]) rail([[s*1.25,FYb+0.34,FD],[s*0.30,FYb+0.34,FD]],0.42,'steel'); }

    // ================= THE WHEELHOUSE (level bridge) =======================================================
    TAG('bridge','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit' });
    (function(){ const D=WDOOR;
      fo([[-HXw,WYa,WZ0],[-HXw,WYa,WZ1],[-HXw,FYt,WZ1],[-HXw,FYb,WZ0]],'cream',-0.1,0,[-1,0,0]);
      fo([[HXw,WYa,WZ0],[HXw,FYb,WZ0],[HXw,FYt,WZ1],[HXw,WYa,WZ1]],'cream',-0.1,0,[1,0,0]);
      fo([[-HXw,FYt,WZ1],[HXw,FYt,WZ1],[HXw,FYb,WZ0],[-HXw,FYb,WZ0]],'cream',0.2,0,[0,1,0.1]);
      pY(F,-1,WYa,-HXw,D.x0,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x1,HXw,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x0,D.x1,D.z1,WZ1,'cream',-0.3);
      for(const [xa,xb,za,zb] of [[D.x0-0.06,D.x0,WZ0,D.z1+0.06],[D.x1,D.x1+0.06,WZ0,D.z1+0.06],[D.x0,D.x1,D.z1,D.z1+0.06],[D.x0,D.x1,WZ0,D.z0]])
        pY(F,-1,WYa-0.012,xa,xb,za,zb,'steel',-0.4,0.03);
      const ry=(WZ1-WZ0), rz=(FYb-FYt), rn=Math.hypot(ry,rz), nY=ry/rn, nZ=rz/rn;
      for(const [xa,xb] of W_FRONT)
        glaze((pr)=>((x,z)=>[x, yFront(z)+nY*pr, z+nZ*pr]), [0,nY,nZ], xa,xb, GZ0,GZ1, 0.3, 0.06);
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE)
        glaze((pr)=>((y,z)=>[side*(HXw+pr),y,z]), [side,0,0], ya,yb, GZ0,GZ1, -0.3);
      for(const [xa,xb] of W_AFT)
        glaze((pr)=>((x,z)=>[x,WYa-pr,z]), [0,-1,0], xa,xb, GZ0,GZ1, -0.3);
      // a lifering on the after wall, to port under the window; the buyer's tally board beside the door
      { const P=(r,a)=>[-0.95+r*Math.cos(a),WYa-0.06,1.82+r*Math.sin(a)];
        for(let k=0;k<8;k++){ const a0=2*Math.PI*k/8, a1=2*Math.PI*(k+1)/8; fo([P(0.16,a0),P(0.34,a0),P(0.34,a1),P(0.16,a1)],k%2?'safe':'cream',k%2?0.3:0.6,0.05,[0,-1,0]); } }
      pY(F,-1,WYa-0.02,0.86,1.46,1.55,2.25,'iron',0.9,0.04); for(const z of [1.70,1.88,2.06]) pY(F,-1,WYa-0.03,0.94,1.38,z,z+0.07,'cream',0.2,0.05);
    })();
    // ---- the wheelhouse top (level top): the roof, its brow over the windscreen and its visor aft, then what stands on it ----
    TAG('top','roof');
    { const x=HXw+0.14, ya=WYa-0.34, yf=FYb+0.30;
      pZ(F,1,ROOFZ,-x,x,ya,yf,'cream',0.45);
      pY(F,-1,ya,-x,x,WZ1,ROOFZ,'cream',0.3); pY(F,1,yf,-x,x,WZ1,ROOFZ,'cream',0.6);
      pX(F,-1,-x,ya,yf,WZ1,ROOFZ,'cream',0.3); pX(F,1,x,ya,yf,WZ1,ROOFZ,'cream',0.3);
      pZ(F,-1,WZ1,-x,x,ya,yf,'cream',-1.8); }
    TAG('top','fit',{ buff:'rig' });
    (function(){ const z=ROOFZ, M=MAST;
      // sidelights on their screens at the roof's edges: red to port, green to starboard (no green ramp: the glass's)
      for(const side of [-1,1]){ boxF([side*(HXw+0.02),1.60,z+0.02],[0.14,0.28,0.02],'iron',0.3); pX(F,-side,side*(HXw-0.10),1.32,1.88,z+0.02,z+0.26,'iron',0.6,0.03);
        boxF([side*(HXw+0.02),1.60,z+0.12],[0.07,0.08,0.07],side<0?'safe':'glas',side<0?0.6:1.5); }
      // the deck floods under the visor aft (she works at night alongside), the searchlight, the horn, a whip aerial, the dry exhaust
      for(const xx of [-1.05,1.05]) boxF([xx,WYa-0.26,z+0.09],[0.16,0.07,0.09],'steel',0.6);
      cylF([0.95,2.45,z],[0.95,2.45,z+0.28],0.05,5,'steel',0,0,0); cylF([0.95,2.32,z+0.40],[0.95,2.62,z+0.40],0.14,8,'steel',-0.1,0,2,null,0.2);
      cylF([-0.95,2.20,z+0.15],[-0.95,2.70,z+0.15],0.055,6,'steel',0.1,0,1,0.10);
      tubeF([-(HXw-0.12),0.40,z],[-(HXw-0.12),0.30,z+2.0],0.018,'steel',0.2); boxF([-(HXw-0.12),0.40,z+0.06],[0.05,0.05,0.06],'iron',0.3);
      cylF([1.30,0.75,z],[1.30,0.75,z+0.85],0.12,8,'iron',0.8,0,0); cylF([1.30,0.75,z+0.85],[1.30,0.65,z+1.08],0.10,8,'blk',1.6,0,1,null,0.4);
      // the derrick's mast: a stout pole stepped on the house top's after end, stayed to the roof, the radar on a bracket, the masthead and stern lights
      cylF([M.x,M.y,z],[M.x,M.y,M.zt],0.085,6,'buff',0,0,1,0.055);
      boxF([M.x,M.y,z+0.05],[0.16,0.16,0.05],'iron',0.3);
      boxF([0,M.y+0.30,z+1.36],[0.07,0.30,0.03],'steel',0.2); cylF([0,M.y+0.50,z+1.39],[0,M.y+0.50,z+1.53],0.10,6,'steel',0,0,1);
      boxF([0,M.y+0.50,z+1.60],[0.60,0.07,0.06],'cream',0.6);                                                // the scanner
      boxF([0,M.y+0.13,M.zt-0.02],[0.07,0.07,0.08],'cream',1.0);
      boxF([0,WYa-0.30,z+0.07],[0.06,0.05,0.07],'cream',1.2);                                                // the stern light on the visor
      for(const s of [-1,1]) tubeF([M.x,M.y,M.zt-0.60],[s*(HXw-0.05),M.y+1.30,z],0.014,'steel',-0.3);
      tubeF([M.x,M.y,M.zt-0.30],[0,FYb+0.10,z],0.014,'steel',-0.3);
    })();
    TAG();
  })();

  // ================= THE PARTS THAT MOVE =================================================================
  const r3=(v)=>Math.round(v*1000)/1000;
  function pushAll(out,a){ for(const f of a) out.push(f); }
  // one lobster crate at (x, y), its foot at z: a vented plastic crate, a dark band of slots round it, two lid flaps
  function crate(out, x, y, z, mat, b){
    const C=CRATE;
    pushAll(out, slab([x,y,z+C.h/2],[C.hw,C.hl,C.h/2],mat,b==null?0.3:b,-0.2));
    for(const [yy,dir] of [[y-C.hl-0.004,-1],[y+C.hl+0.004,1]]) faceO(out,[[x-C.hw+0.07,yy,z+0.12],[x+C.hw-0.07,yy,z+0.12],[x+C.hw-0.07,yy,z+0.25],[x-C.hw+0.07,yy,z+0.25]],'iron',1.2,0.01,[0,dir,0]);
    for(const [xx,dir] of [[x-C.hw-0.004,-1],[x+C.hw+0.004,1]]) faceO(out,[[xx,y-C.hl+0.07,z+0.12],[xx,y+C.hl-0.07,z+0.12],[xx,y+C.hl-0.07,z+0.25],[xx,y-C.hl+0.07,z+0.25]],'iron',0.8,0.01,[dir,0,0]);
    faceO(out,[[x-0.035,y-C.hl+0.03,z+C.h+0.004],[x+0.035,y-C.hl+0.03,z+C.h+0.004],[x+0.035,y+C.hl-0.03,z+C.h+0.004],[x-0.035,y+C.hl-0.03,z+C.h+0.004]],'iron',1.4,0.01,[0,0,1]);
  }
  // ---- the tank lids (tag 2; state lids 0..1): two to a chest, each hinged on the chest's outboard edge ----
  function lidFaces(t, out){
    const from=out.length, a=t*TANK.lidDeg*DEG, c=Math.cos(a), sn=Math.sin(a), z1=DECK+TANK.h+0.01, ym=(TANK.y0+TANK.y1)/2;
    for(const Tk of TANKS){ const s=Tk.x0<0?-1:1, xh=s<0?Tk.x0:Tk.x1, wd=Tk.x1-Tk.x0;      // the hinge line; the lid runs inboard from it
      const P=(u,o,y)=>[xh-s*(u*c-o*sn), y, z1+u*sn+o*c];                                   // u across the lid from its hinge, o off its under face
      for(const [ya,yb] of [[TANK.y0,ym-0.02],[ym+0.02,TANK.y1]]){
        faceO(out,[P(0,0.05,ya),P(wd,0.05,ya),P(wd,0.05,yb),P(0,0.05,yb)],'cream',0.7,0,[s*sn,0,c]);                       // the top
        faceO(out,[P(0,0,ya),P(wd,0,ya),P(wd,0,yb),P(0,0,yb)],'cream',-1.2,0,[-s*sn,0,-c]);                                // the under side
        faceO(out,[P(wd,0,ya),P(wd,0.05,ya),P(wd,0.05,yb),P(wd,0,yb)],'cream',-0.4,0,[-s*c,0,sn]);                         // the free edge
        faceO(out,[P(0,0,ya),P(wd,0,ya),P(wd,0.05,ya),P(0,0.05,ya)],'cream',-0.6,0,[0,-1,0]);
        faceO(out,[P(0,0,yb),P(wd,0,yb),P(wd,0.05,yb),P(0,0.05,yb)],'cream',0.1,0,[0,1,0]);
        const yc=(ya+yb)/2;                                                                                               // the handle, and the hinges' straps
        faceO(out,[P(wd-0.20,0.056,yc-0.18),P(wd-0.10,0.056,yc-0.18),P(wd-0.10,0.056,yc+0.18),P(wd-0.20,0.056,yc+0.18)],'iron',0.8,0.01,[s*sn,0,c]);
        for(const yy of [ya+0.22,yb-0.22]) faceO(out,[P(0,0.056,yy-0.05),P(0.26,0.056,yy-0.05),P(0.26,0.056,yy+0.05),P(0,0.056,yy+0.05)],'iron',0.5,0.01,[s*sn,0,c]); } }
    stampTags(out, from, out.length, 'main_deck', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=2;
  }
  // ---- the derrick (tag 3; state derrick 0..1): a boom on a gooseneck on the mast. 0 along the centreline over
  //      the after deck, its hook two-blocked over the aisle; 1 topped up and swung out abeam to port, the hook
  //      over the boat alongside. The crate on its hook is tag 6 (state hook, drawn from 0.5).
  function derrickPose(t){
    const B=BOOM, ps=lerp(B.slew[0],B.slew[1],t)*DEG, e=lerp(B.elev[0],B.elev[1],t)*DEG, d=[-Math.sin(ps),-Math.cos(ps)];
    const A=[MAST.x,MAST.y-0.10,MAST.goose], tip=[A[0]+B.len*Math.cos(e)*d[0], A[1]+B.len*Math.cos(e)*d[1], A[2]+B.len*Math.sin(e)];
    return { A, tip, hook:[tip[0],tip[1],lerp(B.hook[0],B.hook[1],t)], d };
  }
  function derrickFaces(t, hookOn, out){
    const from=out.length, Q=derrickPose(t);
    pushAll(out, box(Q.A,[0.11,0.11,0.10],'iron',0.4));                                                        // the gooseneck
    pushAll(out, cyl(Q.A,Q.tip,0.075,6,'buff',-0.1,0,1,0.055));                                                // the boom
    pushAll(out, tube([MAST.x,MAST.y,MAST.zt-0.20],[Q.tip[0],Q.tip[1],Q.tip[2]+0.06],0.016,'steel',-0.3));     // the topping lift
    pushAll(out, box([Q.tip[0],Q.tip[1],Q.tip[2]-0.10],[0.07,0.07,0.10],'iron',0.5));                          // the head block
    pushAll(out, tube([Q.tip[0],Q.tip[1],Q.tip[2]-0.18],[Q.hook[0],Q.hook[1],Q.hook[2]+0.10],0.016,'steel',-0.3));   // the fall
    pushAll(out, box(Q.hook,[0.06,0.06,0.10],'iron',0.5));                                                     // the hook
    { const m=[lerp(Q.A[0],Q.tip[0],0.55),lerp(Q.A[1],Q.tip[1],0.55),lerp(Q.A[2],Q.tip[2],0.55)-0.08];         // the fall's lead back to the winch on the mast
      pushAll(out, tube(m,[MAST.x,MAST.y-0.12,ROOFZ+0.30],0.014,'steel',-0.3)); pushAll(out, cyl([MAST.x-0.16,MAST.y-0.16,ROOFZ+0.30],[MAST.x+0.16,MAST.y-0.16,ROOFZ+0.30],0.10,6,'iron',0.4,0,2)); }
    stampTags(out, from, out.length, 'rigging', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=3;
    if(hookOn>=0.5){ const g=out.length, zc=Q.hook[2]-0.10-0.62;
      crate(out, Q.hook[0], Q.hook[1], zc, 'safe', 0.4);
      for(const [dx,dy] of [[-0.34,-0.20],[0.34,-0.20],[-0.34,0.20],[0.34,0.20]]) pushAll(out, tube([Q.hook[0],Q.hook[1],Q.hook[2]-0.10],[Q.hook[0]+dx,Q.hook[1]+dy,zc+CRATE.h],0.014,'steel',-0.2));
      stampTags(out, g, out.length, 'rigging', 'part');
      for(let i=g;i<out.length;i++) out[i].tag=6; }
  }
  // ---- the crate stacks aft (tag 4; state load, drawn from 0.5): empties going out, or the day's buying coming home ----
  function loadFaces(on, out){
    if(on<0.5) return;
    const from=out.length;
    STACKS.forEach(([x,y,high],i)=>{ for(let k=KEPT[i]||0;k<high;k++) crate(out, x, y, DECK+k*CRATE.h, CRATE_MATS[(i*2+k)%CRATE_MATS.length], k%2?0.5:0.2); });
    stampTags(out, from, out.length, 'main_deck', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=4;
  }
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

  function stateOf(o){
    o=o||{};
    return { lids:clamp01(+o.lids||0), derrick:clamp01(+o.derrick||0), hook:clamp01(+o.hook||0), load:clamp01(+o.load||0),
             door:clamp01(+(o.doorOpen!=null?o.doorOpen:o.door)||0) };
  }
  const _asm=new Map();
  function assemble(s){
    const key=[r3(s.lids),r3(s.derrick),s.hook>=0.5?1:0,s.load>=0.5?1:0].join('|');
    if(_asm.has(key)) return _asm.get(key);
    const dyn=[], SH=[];
    lidFaces(s.lids, dyn);
    derrickFaces(s.derrick, s.hook, dyn);
    loadFaces(s.load, dyn);
    // cast shade along the key: the wheelhouse top's visor on the working deck abaft the house
    { const xr=HXw+0.14, yra=WYa-0.34, yrf=WYa+0.4;
      SH.push({ v:[[-xr,yra,ROOFZ],[xr,yra,ROOFZ],[xr,yrf,ROOFZ],[-xr,yrf,ROOFZ]], z0:DECK, steps:1, near:0.30, clip:[-2.2,2.2,YS+0.1,WYa] }); }
    const A={ F:F.concat(dyn), SH };
    _asm.set(key,A); if(_asm.size>64) _asm.delete(_asm.keys().next().value);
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
  // layers: painted WITH the hull, then masked to their own pixels (2 the lids, 3 the derrick, 4 the stacks, 6 the crate on the hook)
  function layer(tagN){ return function(dir, opts){
    opts=norm(opts);
    const s=stateOf(opts), A=assemble(s);
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir, onlyTag:tagN}), true));
  }; }
  const renderLids=layer(2), renderDerrick=layer(3), renderLoad=layer(4), renderHook=layer(6);
  const _scr=(dir,opts,pts)=>{ const B=camBasis(Object.assign({}, norm(opts), {dir})); return pts.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return { x:p.sx, y:p.sy }; }); };
  // nav lights: sidelights on the roof's edges, the stern light on the visor, the masthead light
  // One lit wheelhouse. The flat window probe takes a single aft strip:
  // use the wider port pane, never a strip spanning the door between panes.
  const HOUSE = {
    soleZ:WZ0, door:WDOOR, hx:HXw, yAft:WYa, yFwd:FYb, roofZ:ROOFZ, eaveZ:WZ1,
    front:{ yBot:FYb, yTop:FYt, zBot:WZ0, glass:{ z0:GZ0, z1:GZ1, panes:W_FRONT } },
    sideGlass:{ z0:GZ0, z1:GZ1, runs:W_SIDE },
    aftGlass:{ x0:W_AFT[0][0], x1:W_AFT[0][1], z0:GZ0, z1:GZ1, panes:W_AFT }
  };
  const NAV = { port:{ x:-(HXw+0.02), y:1.60, z:ROOFZ+0.12 }, star:{ x:HXw+0.02, y:1.60, z:ROOFZ+0.12 }, stern:{ x:0, y:WYa-0.30, z:ROOFZ+0.07 }, mast:{ x:0, y:MAST.y+0.13, z:MAST.zt } };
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
  // THE ROOMS: two levels, in one dir-free mesh (interiorFaces). Every face is turned to the side it is seen
  // from, tagged with its level, it:true.
  //   bridge  the wheelhouse: the console and the wheel, the helm chair, the slip table, the companion's well
  //   below   the cuddy under the foredeck: a berth athwartships across its after end, the V-berth in the bow,
  //           the companion's foot between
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

  const BR = { x:xwz(BR_F)-RM_WT, xAt:(z)=>xwz(z)-RM_WT, y0:WYa+RM_WT, z0:BR_F, zt:WZ1-0.06, yF:(z)=>yFront(z)-RM_WT, sill:BR_F+0.95 };
  const BW = { x:CUX.hi0, y0:CU.y0, y1:CU.y1, z0:CU.z0, zt:CU.zt };
  let _room=null, _wheel=null;
  function buildRooms(){
    const all=[], put=(arr,lv,ro)=>{ stampTags(arr,0,arr.length,lv,ro,null,true); for(const f of arr){ if(f.db==null) f.db=0; all.push(f); } };

    // ---------------- bridge: the wheelhouse -------------------------------------------------------------
    (function(){ const R=BR, D=WDOOR, fl=[], wl=[], ft=[], wh=[], z0=R.z0, zt=R.zt, zs=R.sill, Dn=ST_DN, yf0=R.yF(z0);
      // the sole, cut round the companion's well
      pZ(fl,1,z0,-R.x,Dn.x0,R.y0,yf0,'rm_lino',0.1); pZ(fl,1,z0,Dn.x0,Dn.x1,R.y0,Dn.y0,'rm_lino',0.1); pZ(fl,1,z0,Dn.x1,R.x,R.y0,yf0,'rm_lino',0.1);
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
      // the companion: a well in the sole under the front, three steps down forward into the cuddy, a screen inboard
      const zw=Dn.z1;
      pZ(ft,1,zw,Dn.x0,Dn.x1,Dn.y0,yf0,'rm_cavity',-0.5);
      pY(ft,1,Dn.y0,Dn.x0,Dn.x1,zw,z0,'rm_cavity',0.4); pY(ft,-1,R.yF(z0+0.95)-0.004,Dn.x0,Dn.x1,zw,z0+0.95,'rm_cavity',0.2);
      pX(ft,1,Dn.x0,Dn.y0,yf0,zw,z0,'rm_cavity',0.6); pX(ft,-1,Dn.x1,Dn.y0,yf0,zw,z0,'rm_cavity',0.1);
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,Dn.z1,Dn.n,zw,Dn.z0,null);
      rbox(ft,Dn.x0-0.05,Dn.x0,Dn.y0,yf0-0.02,z0,z0+0.95,'rm_join',0.5,0.1);
      // the console across the front, to port of the companion: three bays, the helmsman's the middle one
      const zc=z0+0.95, yc=CONSOLE_Y, yb=R.yF(zc)-0.02, hx=WHEEL_HUB.x, xe=Dn.x0-0.12;
      rbox(ft,-R.x+0.04,hx-0.34,yc,yb,z0,zc,'rm_join',0.2,0); rbox(ft,hx+0.34,xe,yc,yb,z0,zc,'rm_join',0.2,0);
      rbox(ft,hx-0.34,hx+0.34,yc+0.14,yb,z0,zc,'rm_join',0.2,0); pY(ft,-1,yc+0.138,hx-0.30,hx+0.30,z0+0.04,z0+0.62,'rm_cavity',0.6);
      pZ(ft,1,zc+0.004,-R.x+0.06,xe-0.02,yc+0.16,yb-0.01,'iron',0.9);                                          // the instrument top
      rbox(ft,-1.52,-0.98,yc+0.18,yc+0.44,zc,zc+0.28,'iron',0.6,0.5); pY(ft,-1,yc+0.176,-1.47,-1.03,zc+0.04,zc+0.25,'glas',1.8,0.01);   // the radar
      rbox(ft,0.12,0.54,yc+0.20,yc+0.44,zc,zc+0.22,'iron',0.6,0.5); pY(ft,-1,yc+0.196,0.16,0.50,zc+0.04,zc+0.19,'glas',1.2,0.01);       // the sounder
      for(const f of cyl([hx,yc+0.36,zc],[hx,yc+0.36,zc+0.15],0.11,8,'steel',0.2,0,1,0.08,1.2)) ft.push(f);     // the compass
      rbox(ft,-0.94,-0.70,yc+0.20,yc+0.40,zc,zc+0.07,'steel',0.4,0);                                           // the engine levers
      for(const x of [-0.88,-0.76]){ rtube(ft,[x,yc+0.30,zc+0.07],[x,yc+0.22,zc+0.26],0.015,'steel',0.3); rbox(ft,x-0.03,x+0.03,yc+0.18,yc+0.24,zc+0.24,zc+0.30,'safe',0.6,0); }
      rmWheel(wh);
      // the helm chair on its pedestal
      const hs=HELM;
      rbox(ft,hs.x-0.06,hs.x+0.06,hs.y-0.02,hs.y+0.10,z0,hs.z-0.08,'steel',0,-0.2);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.22,hs.y+0.22,hs.z-0.09,hs.z,'rm_blanket',0.5,0);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.30,hs.y-0.22,hs.z-0.09,hs.z+0.55,'rm_blanket',0.5,0.2);
      for(const s of [-1,1]) rbox(ft,hs.x+s*0.27-0.03,hs.x+s*0.27+0.03,hs.y-0.26,hs.y+0.14,hs.z+0.16,hs.z+0.21,'iron',0.6,0);
      // the slip table in the port after corner: the day's slips on their spike, the tally book, the cash box, drawers under
      const zc2=z0+0.95, C=CHART;
      rbox(ft,-R.x,C.x1,C.y0,C.y1,z0,zc2,'rm_join',0.5,0);
      pZ(ft,1,zc2+0.004,-R.x+0.02,-R.x+0.15,C.y0+0.08,C.y1-0.14,'rm_linen',0.6); pZ(ft,1,zc2+0.008,-R.x+0.04,-R.x+0.13,C.y0+0.20,C.y0+0.24,'iron',0.6);   // the tally book, a pencil across it
      rbox(ft,C.x1-0.23,C.x1-0.03,C.y0+0.08,C.y0+0.30,zc2,zc2+0.12,'steel',0.4,0);                              // the cash box
      rbox(ft,C.x1-0.23,C.x1-0.07,C.y1-0.24,C.y1-0.08,zc2,zc2+0.04,'rm_linen',1.0,0); rtube(ft,[C.x1-0.15,C.y1-0.16,zc2+0.04],[C.x1-0.15,C.y1-0.16,zc2+0.22],0.015,'steel',0.4);   // the slips on their spike
      for(const z of [0.30,0.60]) pX(ft,1,C.x1+0.004,C.y0+0.05,C.y1-0.05,z0+z-0.012,z0+z+0.012,'rm_join',-1.6);
      // the radio on the aft wall to port of the door, the extinguisher by the door
      rbox(ft,-0.90,-0.35,R.y0,R.y0+0.16,z0+1.25,z0+1.55,'iron',0.6,0.4); pY(ft,1,R.y0+0.164,-0.85,-0.40,z0+1.29,z0+1.51,'steel',-0.4,0.01);
      rbox(ft,0.66,0.78,R.y0,R.y0+0.12,z0+0.20,z0+0.68,'safe',0.6,0.2);
      put(fl,'bridge','floor'); put(wl,'bridge','lining'); put(ft,'bridge','fit'); put(wh,'bridge','fit'); _wheel=wh;
    })();

    // ---------------- below: the cuddy ---------------------------------------------------------------------
    (function(){ const C=CU, fl=[], wl=[], ft=[], z0=C.z0, zb=C.zb, zt=C.zt, Dn=ST_DN, A=BERTH_A, V=BERTH_V;
      const q=(x,y,z)=>[x,y,z];
      faceO(fl,[q(-CUX.lo0,C.y0,z0),q(CUX.lo0,C.y0,z0),q(CUX.lo1,C.y1,z0),q(-CUX.lo1,C.y1,z0)],'rm_lino',-0.2,0,[0,0,1]);
      for(const s of [-1,1]){
        faceO(wl,[q(s*CUX.lo0,C.y0,z0),q(s*CUX.lo1,C.y1,z0),q(s*CUX.lo1,C.y1,zb),q(s*CUX.lo0,C.y0,zb)],'rm_join',-0.2,0,[-s,0,0]);      // the lower tier: joinery
        faceO(wl,[q(s*CUX.lo0,C.y0,zb),q(s*CUX.lo1,C.y1,zb),q(s*CUX.hi1,C.y1,zb),q(s*CUX.hi0,C.y0,zb)],'rm_join',0.6,0,[0,0,1]);        // the flat the berths lie on
        faceO(wl,[q(s*CUX.hi0,C.y0,zb),q(s*CUX.hi1,C.y1,zb),q(s*CUX.hi1,C.y1,zt),q(s*CUX.hi0,C.y0,zt)],'cream',0,0,[-s,0,0]); }         // the upper tier: painted ceiling
      pY(wl,1,C.y0,-CUX.lo0,CUX.lo0,z0,zb,'rm_join',-0.3); pY(wl,1,C.y0,-CUX.hi0,CUX.hi0,zb,zt,'cream',-0.1);
      pY(wl,-1,C.y1,-CUX.lo1,CUX.lo1,z0,zb,'rm_join',-0.3); pY(wl,-1,C.y1,-CUX.hi1,CUX.hi1,zb,zt,'cream',-0.3);
      // the companion's foot: the opening in the after bulkhead, the last step
      pY(ft,1,C.y0+0.004,Dn.x0,Dn.x1,z0,z0+1.50,'rm_cavity',1.0,0.01);
      rbox(ft,Dn.x0+0.04,Dn.x1-0.04,C.y0,Dn.y1-0.16,z0,z0+0.17,'rm_join',0.5,0);
      // the after berth, athwartships, head to port: its front, the mattress on the flat, the pillow, the blanket, a bunk board
      rbox(ft,-(xLo(A.y1)-0.01),A.x1,A.y0,A.y1,z0,A.top-0.10,'rm_join',0,-0.1);
      rbox(ft,A.x0+0.03,A.x1-0.03,A.y0+0.03,A.y1-0.03,A.top-0.10,A.top,'rm_linen',0.3,-0.4);
      rbox(ft,A.x0+0.10,A.x0+0.50,A.y0+0.12,A.y1-0.12,A.top,A.top+0.05,'rm_linen',1.0,-0.2);
      pZ(ft,1,A.top+0.012,A.x0+0.78,A.x1-0.05,A.y0+0.04,A.y1-0.04,'rm_blanket',0.3); pZ(ft,1,A.top+0.016,A.x0+0.66,A.x0+0.80,A.y0+0.04,A.y1-0.04,'rm_linen',0.6);
      rbox(ft,A.x0+0.30,A.x1-0.30,A.y1,A.y1+0.03,A.top-0.10,A.top+0.14,'rm_join',0.6,0.2);
      // the V-berth: its front across the cuddy, the mattress filling the bow, two pillows at its after end, the blanket
      const va=V.y0, vb=V.y1, xa=xHi(va)-0.04, xb=xHi(vb)-0.04, ztp=V.top;
      pY(ft,-1,va,-xLo(va),xLo(va),z0,zb,'rm_join',0.1);
      faceO(ft,[q(-xa,va,zb),q(xa,va,zb),q(xa,va,ztp),q(-xa,va,ztp)],'rm_linen',-0.4,0,[0,-1,0]);
      faceO(ft,[q(-xa,va,ztp),q(xa,va,ztp),q(xb,vb,ztp),q(-xb,vb,ztp)],'rm_linen',0.3,0,[0,0,1]);
      for(const s of [-1,1]) rbox(ft,Math.min(s*0.12,s*0.62),Math.max(s*0.12,s*0.62),va+0.08,va+0.36,ztp,ztp+0.05,'rm_linen',1.0,-0.2);
      { const yk=va+0.62, xk=xHi(yk)-0.07, xe=xHi(vb-0.04)-0.07;
        faceO(ft,[q(-xk,yk,ztp+0.012),q(xk,yk,ztp+0.012),q(xe,vb-0.04,ztp+0.012),q(-xe,vb-0.04,ztp+0.012)],'rm_blanket',0.3,0,[0,0,1]);
        faceO(ft,[q(-xk,yk-0.13,ztp+0.016),q(xk,yk-0.13,ztp+0.016),q(xk,yk+0.01,ztp+0.016),q(-xk,yk+0.01,ztp+0.016)],'rm_linen',0.6,0,[0,0,1]); }
      // oilskins on their hooks on the after bulkhead, to port; a lamp on the forward one
      for(const [x,m] of [[-1.20,'safe'],[-0.85,'buff']]) pY(ft,1,C.y0+0.03,x-0.13,x+0.13,zb+0.30,zb+0.95,m,-0.4,0.01);
      rbox(ft,-0.07,0.07,C.y1-0.10,C.y1,zb+0.55,zb+0.75,'buff',1.4,0.4);
      put(fl,'below','floor'); put(wl,'below','lining'); put(ft,'below','fit');
    })();
    return all;
  }
  function interiorFaces(){ if(!_room) _room=buildRooms(); return _room; }

  // ---- the hull layout's reads ----------------------------------------------------------------------------
  function faceList(state){ const o=state && typeof state==='object' ? state : {}; return assemble(stateOf(o)).F; }
  const PART_TAGS = { lids:2, derrick:3, load:4, hook:6 };
  function partFaces(id, state){
    if(id==='door' || id==='doors') return doorFaces(state);
    if(id==='wheel'){ interiorFaces(); return _wheel; }
    const tag=PART_TAGS[id]; return tag ? faceList(state).filter(f=>f.tag===tag) : [];
  }
  // the leaf: the wheelhouse door's, shut at t 0, swung aft through maxDeg at t 1. t is a number, or a state with doorOpen (or door).
  function doorFaces(t){
    if(t && typeof t==='object') t=t.doorOpen!=null ? t.doorOpen : t.door;
    const out=[]; for(const D of LEAVES) leafFaces(D, clamp01(+t||0), out);
    return out;
  }
  function matsFor(id){
    const pal=palette(id && typeof id==='object' ? id : { scheme:id });
    return nlMatsTable(pal.id, Object.assign({}, pal.mats, _rmMats), RM_MATS);
  }
  // how far a room's vertex stands outside the boat: the hull under the foredeck (inside the plating), the hull under
  // the working deck abaft it (the companion's well), or the wheelhouse under its raked front. 0 inside any.
  function rmExcess(p){
    const x=Math.abs(p[0]), y=p[1], z=p[2], st=station(uAt(y,z)), skinX=x-halfAt(y,z,1);
    const fore=Math.max(skinX, z-FD, st.kz-z, (FYb-0.02)-y);
    const under=Math.max(skinX, z-(DECK+0.03), st.kz-z, YS-y, y-FYb);
    const wheel=Math.max(x-xwz(z), WYa-y, y-yFront(z), WZ0-z, z-WZ1);
    return Math.max(0, Math.min(fore, under, wheel));
  }
  function fitCheck(tol){
    tol=tol==null?0.01:tol; let worst=0, at=null, outside=0, nv=0; const faces=interiorFaces();
    for(const f of faces) for(const p of f.v){ nv++; const e=rmExcess(p); if(e>tol) outside++; if(e>worst){ worst=e; at=[q3(p[0]),q3(p[1]),q3(p[2])]; } }
    return { tol, faces:faces.length, vertices:nv, outside, worst:q3(worst), worstAt:at };
  }

  const RIG_FILE='lobsterCarrierIsoRig.js', EXPORT_SYMBOL='LobsterCarrierIso', HULL_ID='lobster_carrier', HULL_LABEL='Lobster collector boat · 14 m';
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
    doorSpec(WDOOR, 'the wheelhouse door, in its aft wall on the working deck: hinged on its starboard jamb, swinging aft. '+
      'Shut until opened; E opens it. A '+q3(WDOOR.z0-WDOOR.sillZ)+' m sill under it. keepClear is the swept arc: the leaf’s collider. The cuddy is reached by the companion inside.'),
  ];
  WDOOR.clearAt = DOOR_SPECS[0].clearAt;

  // the crate stacks as the after deck carries them (the game's crates are its own props: these are where they stand)
  function cargoStacks(){
    return STACKS.map(([x,y,high],i)=>({ id:'crates_'+(i+1), kind:'lobster_crate', x, y, z:DECK, w:q3(2*CRATE.hw), l:q3(2*CRATE.hl), h:q3(high*CRATE.h), high, kept:KEPT[i]||0 }));
  }
  const tankSpec=(Tk)=>({ id:Tk.id, x0:Tk.x0, x1:Tk.x1, y0:TANK.y0, y1:TANK.y1, z0:DECK, z1:q3(DECK+TANK.h), waterZ:q3(DECK+TANK.h-0.14),
    inside_m:[q3(Tk.x1-Tk.x0-0.16), q3(TANK.y1-TANK.y0-0.16), q3(TANK.h-0.20)], volume_m3:q3((Tk.x1-Tk.x0-0.16)*(TANK.y1-TANK.y0-0.16)*(TANK.h-0.20)),
    hinge:Tk.x0<0?'port edge':'starboard edge', lids:2 });

  function geometry(){
    const W_=WHEEL_GEO, r=W_.rake*DEG, Q0=derrickPose(0), Q1=derrickPose(1);
    return {
      schema:'hidden-harbours/hull-geometry@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, units:'m', frame:NL_FRAME,
      ids:Object.assign({}, LV), roles:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:[
        { id:'main_deck', deck:'working_deck', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the working deck, from the transom to the wheelhouse: sky. The derrick (level rigging) never lifts.' } },
        { id:'foredeck', deck:'foredeck', sole:FD, ceil:null, kind:'open', soleZ:FD, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the foredeck, the cuddy’s lid. It is a level of its own so that it lifts, with its fittings, under cut key below.' } },
        { id:'bridge', deck:'bridge', sole:BR.z0, ceil:q3(BR.zt), kind:'hard', soleZ:BR.z0, ceilingZ:q3(BR.zt),
          ceiling:{ kind:'hard', lid:'top', z:q3(BR.zt), of:'the wheelhouse top (level top): '+q3(BR.zt-BR.z0)+' m clear. It lifts under cut key bridge.' } },
        { id:'below', deck:'below', sole:CU.z0, ceil:CU.zt, kind:'hard', soleZ:CU.z0, ceilingZ:CU.zt,
          ceiling:{ kind:'hard', lid:'foredeck, bridge, top', z:CU.zt, of:'the foredeck: '+q3(CU.zt-CU.z0)+' m clear over the cuddy’s sole, stooping room. The foredeck lifts under cut key below, and the wheelhouse and its top with it so that the cuddy is seen from astern.' } },
        { id:'top', deck:'wheelhouse_top', sole:ROOFZ, ceil:null, kind:'open', soleZ:ROOFZ, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the wheelhouse top: the derrick’s mast and the radar, the searchlight, the horn, the exhaust. Not a standing surface (see _excluded wheelhouse_top)' } },
      ],
      cutaway:{
        ghost:{ deck:[], bridge:['top'], below:['foredeck','bridge','top'] },
        gate:{ deck:[], bridge:['top'], below:['foredeck','bridge','top'] },
        shows:{ deck:null, bridge:'bridge', below:'below' },
        note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). Under bridge the wheelhouse top lifts and the wheelhouse is drawn. Under below the foredeck, the wheelhouse and its top lift, '+
          'and the cuddy is drawn in the bow under them. The hull, the working deck, the tanks, the crates and the derrick (level rigging) never lift.',
      },
      door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
      parts:[
        { id:'wheel', group:'room', lv:'bridge', ro:'fit', hub:nlV([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]),
          axis:nlV([0,-Math.cos(r),Math.sin(r)]), rake_deg:W_.rake, radius:W_.rad,
          note:'the wheel stands in the wheelhouse, which is a room: partFaces(\'wheel\') returns its faces from interiorFaces(). It is drawn amidships; there is no steer state (as on the side dragger).' },
        { id:'lids', group:'tag', tag:2, state:'lids', lv:'main_deck', ro:'part', maxDeg:TANK.lidDeg, axis:[0,1,0],
          hinges:TANKS.map(Tk=>nlV([Tk.x0<0?Tk.x0:Tk.x1,(TANK.y0+TANK.y1)/2,DECK+TANK.h])),
          note:'lids 0..1: the four tank lids, two to a chest, shut at 0 and thrown back '+TANK.lidDeg+' deg at 1 about each chest’s outboard edge (they lean on the rail). One state drives all four: split it per lid in the game if wanted (the hinge lines are here).' },
        { id:'derrick', group:'tag', tag:3, state:'derrick', lv:'rigging', ro:'part', pivot:nlV(Q0.A), boom:BOOM.len, slewDeg:BOOM.slew.slice(), elevDeg:BOOM.elev.slice(),
          headIn:nlV(Q0.tip), headOut:nlV(Q1.tip), hookIn:nlV(Q0.hook), hookOut:nlV(Q1.hook),
          note:'derrick 0..1: 0 the boom lies aft along the centreline over the working deck, the hook two-blocked; 1 topped up and swung '+BOOM.slew[1]+' deg out to port, the hook '+q3(Math.abs(Q1.hook[0])-2.5)+' m outside the rail over the boat alongside. One state drives slew, topping and the fall together.' },
        { id:'hook', group:'tag', tag:6, state:'hook', lv:'rigging', ro:'part',
          note:'hook 0..1: a crate in its sling on the derrick’s hook, drawn from 0.5; it rides the hook wherever derrick puts it.' },
        { id:'load', group:'tag', tag:4, state:'load', lv:'main_deck', ro:'part',
          note:'load 0..1: the crate stacks on the after deck, drawn from 0.5 ('+STACKS.reduce((n,s)=>n+s[2],0)+' crates in '+STACKS.length+' stacks). A picture of a load for scale: the game’s crates are its own props, on the stack bases the walk’s anchors.cargo gives.' },
        { id:'door', group:'doorFaces', lv:'bridge', ro:'wall', kind:'hinge', maxDeg:WDOOR.maxDeg, opensTo:'aft', note:'doorFaces(t): the wheelhouse door’s leaf: see door' },
      ],
      states:{ lids:'0..1 (the tank lids: shut .. thrown open)', derrick:'0..1 (the boom along the centreline .. swung out abeam to port)', hook:'0..1 (the hook bare .. a crate on it; drawn from 0.5)',
        load:'0..1 (the after deck clear .. the crate stacks; drawn from 0.5)', doorOpen:'0..1 (render option; the leaf is doorFaces(t))' },
    };
  }

  // ---- the walk (hull-walk@1) ---------------------------------------------------------------------------------
  function walk(){
    const R=NL_WALK.radius, G=geometry(), areas=[];
    const half=(y)=>dwY(y)-0.06-R;                         // the deck's edge for the walker's centre: inside the bulwark
    const mirror=(poly)=>poly.map(p=>[-p[0],p[1]]).reverse();
    const grow=(x0,y0,x1,y1)=>nlGrow(x0,y0,x1,y1,R);
    // -- the working deck: stern to the wheelhouse's after wall --
    const yS=q3(YS+TH+0.06+R), yF=q3(WYa-R-0.02);
    const tankHoles=TANKS.map(Tk=>grow(Tk.x0,TANK.y0,Tk.x1,TANK.y1));
    // Only the empty crates permanently drawn into the hull block the walk.
    const crateHoles=STACKS.flatMap(([x,y],i)=>KEPT[i] ? [grow(x-CRATE.hw,y-CRATE.hl,x+CRATE.hw,y+CRATE.hl)] : []);
    areas.push({ id:'working_deck', cut:'deck', z:DECK, poly:nlSimplify(nlSide(half, yS, yF, 12)),
      holes:tankHoles.concat(crateHoles, [ grow(PUMP.x0,PUMP.y0,PUMP.x1,PUMP.y1), grow(SCALE.x0,SCALE.y0,SCALE.post.x+0.07,SCALE.y1) ]),
      note:'the working deck inside its bulwarks, from the transom to the wheelhouse: the aisle between the tank chests ('+q3(TANKS[1].x0-TANKS[0].x1)+' m of deck, '+q3(TANKS[1].x0-TANKS[0].x1-2*R)+' m for the walker’s centre), the crates’ ground abaft them, '+
        'the pump and the weighing station under the wheelhouse’s after windows. The holes are the two chests, the pump and the weighing bench with its gallows, grown by the walker’s radius. The crate stacks are the game’s own props and colliders (anchors.cargo.stacks).' });
    // -- the wheelhouse --
    areas.push({ id:'wheelhouse_doorway', cut:'deck', z:WZ0, poly:nlRect(WDOOR.x0+R, WYa-R-0.12, WDOOR.x1-R, BR.y0+R+0.02), holes:[], door:'wheelhouse_door',
      note:'through the wheelhouse door: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[0].clearAt+' (interact wheelhouse_door). Over a '+q3(WDOOR.z0-WDOOR.sillZ)+' m sill.' });
    const Dn=ST_DN, bx=q3(BR.x-R), by0=q3(BR.y0+R), ch=nlGrow(HELM.x-0.25,HELM.y-0.30,HELM.x+0.25,HELM.y+0.20,R);
    { const yc=q3(CONSOLE_Y-R), xt=q3(CHART.x1+R), yt=q3(CHART.y1+R), xd=q3(Dn.x0-0.05-R), yd=q3(Dn.y0-0.02);
      areas.push({ id:'wheelhouse', cut:'bridge', z:BR.z0, headroom:q3(BR.zt-BR.z0),
        poly:[[xt,by0],[bx,by0],[bx,yd],[xd,yd],[xd,yc],[ch[1][0],yc],[ch[1][0],ch[0][1]],[ch[0][0],ch[0][1]],[ch[0][0],yc],[-bx,yc],[-bx,yt],[xt,yt]], holes:[],
        note:'the wheelhouse: in at the door, the slip table to port, the companion’s head forward to starboard; forward past the helm chair on either side to the console' }); }
    areas.push({ id:'companion', cut:'bridge', kind:'stair', ramp:{ axis:'y', a0:Dn.y0, a1:Dn.y1, z0:BR.z0, z1:CU.z0 }, zMid:q3((BR.z0+CU.z0)/2), cutHi:'bridge', cutLo:'below',
      poly:nlRect(Dn.x0+R, Dn.y0-0.30, Dn.x1-R, Dn.y1+0.30), holes:[], headroomMin:q3(CU.zt-CU.z0),
      note:'three steps down forward, under the wheelhouse’s front, into the cuddy: '+q3(BR.z0-CU.z0)+' m of drop; the cut changes at zMid. Stooping room at its foot.' });
    // -- the cuddy: the standing room at the companion's foot, between the after berth's end and the hull --
    const A=BERTH_A, V=BERTH_V;
    { const xa=q3(A.x1+R), y0=q3(CU.y0+R), y1=q3(V.y0-R), xw=(y)=>q3(xLo(y)-R);
      areas.push({ id:'cuddy_sole', cut:'below', z:CU.z0, headroom:q3(CU.zt-CU.z0),
        poly:[[xa,y0],[xw(y0),y0],[xw(y1),y1],[xa,y1]], holes:[],
        note:'the cuddy’s standing room: the companion’s foot, between the after berth’s end and the starboard side, the V-berth’s front ahead. '+q3(CU.zt-CU.z0)+' m under the foredeck: a place to turn in, not to stand about.' }); }
    const aAt=(id)=>areas.find(a=>a.id===id), cs=aAt('cuddy_sole').poly;

    const vx=(y)=>q3(xHi(y)-0.07);
    // Take the after berth from the wide end of the companion foot.
    // Leave the narrow forward end for the V-berth.
    const berths=[
      { id:A.id, interact:A.id, kind:'midberth', topZ:q3(A.top), head:'port', deckheadZ:q3(CU.zt), poly:nlRect(A.x0+0.03, A.y0+0.03, A.x1-0.03, A.y1-0.03) },
      { id:V.id, interact:V.id, kind:'vberth', topZ:q3(V.top), head:'aft', deckheadZ:q3(CU.zt), poly:[[-vx(V.y0),q3(V.y0+0.02)],[vx(V.y0),q3(V.y0+0.02)],[vx(V.y1),q3(V.y1-0.02)],[-vx(V.y1),q3(V.y1-0.02)]] },
    ];
    const Q0=derrickPose(0), Q1=derrickPose(1), stacks=cargoStacks(), Tp=TANKS[0], Ts=TANKS[1], tm=(TANK.y0+TANK.y1)/2;
    const interact=[
      { id:'helm', action:'helm', label:'Helm', prompt:'Take the wheel', at:nlPt(HELM), reach:{ x:q3(ch[1][0]+0.10), y:q3(HELM.y), z:BR.z0 }, area:'wheelhouse',
        note:'seated in the helm chair: anchors.helm is the standing reach, anchors.helmSeat is the seat, anchors.wheel the hub, anchors.pilot the feet' },
      { id:'wheelhouse_door', action:'open_close', label:'Wheelhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[0].clearAt,
        at:nlPt({ x:(WDOOR.x0+WDOOR.x1)/2, y:WYa, z:(WDOOR.z0+WDOOR.z1)/2 }), reach:{ x:q3((WDOOR.x0+WDOOR.x1)/2), y:q3(WYa-R-0.20), z:DECK }, area:'working_deck' },
      { id:A.id, action:'sleep', mattress:true, label:'Berth', prompt:'Turn in', at:{ x:q3((A.x0+A.x1)/2), y:q3((A.y0+A.y1)/2), z:q3(A.top) }, reach:{ x:q3((cs[0][0]+cs[1][0])/2), y:q3(cs[0][1]+0.03), z:CU.z0 }, area:'cuddy_sole' },
      { id:V.id, action:'sleep', mattress:true, label:'V-berth', prompt:'Turn in', at:{ x:0, y:q3((V.y0+V.y1)/2), z:q3(V.top) }, reach:{ x:q3(cs[0][0]+0.03), y:q3(cs[3][1]-0.03), z:CU.z0 }, area:'cuddy_sole' },
      { id:'tank_port', action:'open_close', label:'Port tank', prompt:'Open · shut the lids', state:'lids', at:nlPt({ x:(Tp.x0+Tp.x1)/2, y:tm, z:DECK+TANK.h }), reach:{ x:q3(Tp.x1+R+0.05), y:q3(tm), z:DECK }, area:'working_deck',
        note:'the lids are thrown back outboard from the aisle; lobsters go in and come out in their crates' },
      { id:'tank_star', action:'open_close', label:'Starboard tank', prompt:'Open · shut the lids', state:'lids', at:nlPt({ x:(Ts.x0+Ts.x1)/2, y:tm, z:DECK+TANK.h }), reach:{ x:q3(Ts.x0-R-0.05), y:q3(tm), z:DECK }, area:'working_deck' },
      { id:'pump', action:'toggle', label:'Circulating pump', prompt:'Start · stop the pump', at:nlPt({ x:(PUMP.x0+PUMP.x1)/2, y:(PUMP.y0+PUMP.y1)/2, z:DECK+0.35 }), reach:{ x:q3((PUMP.x0+PUMP.x1)/2), y:q3((PUMP.y0-R+TANK.y1+R)/2), z:DECK }, area:'working_deck',
        note:'the pump that keeps seawater moving through both chests: stood to between it and the port chest' },
      { id:'scale', action:'weigh', label:'Hanging scale', prompt:'Weigh a crate', at:nlPt({ x:SCALE.arm, y:SCALE.post.y, z:SCALE.top-0.42 }), reach:{ x:q3(SCALE.arm), y:q3((SCALE.y0-R+TANK.y1+R)/2), z:DECK }, area:'working_deck',
        note:'the buyer weighs each crate on the pan and writes the slip: stood to abaft the bench, the dial at eye height' },
      { id:'derrick', action:'operate', label:'Derrick', prompt:'Swing out · in', state:'derrick', at:nlPt({ x:MAST.x, y:MAST.y-0.16, z:ROOFZ+0.30 }), reach:{ x:-0.45, y:q3(WYa-R-0.20), z:DECK }, area:'working_deck',
        note:'the fall’s winch is on the mast at the house top’s after end: its control hangs under the visor by the door' },
      { id:'derrick_hook', action:'sling', label:'Derrick hook', prompt:'Hook on · cast off a crate', state:'hook', at:nlPt({ x:Q0.hook[0], y:Q0.hook[1], z:Q0.hook[2] }), reach:{ x:0, y:q3(Q0.hook[1]), z:DECK }, area:'working_deck' },
      { id:'crates', action:'load_unload', label:'Crate stacks', prompt:'Stack · shift crates', state:'load', at:nlPt({ x:0, y:-5.9, z:DECK }), reach:{ x:0, y:STACKS[4][1], z:DECK }, area:'working_deck' },
      { id:'slip_table', action:'use', label:'Slip table', prompt:'Write the slip', at:{ x:q3((-BR.x+CHART.x1)/2), y:q3((CHART.y0+CHART.y1)/2), z:q3(BR.z0+0.95) }, reach:{ x:q3(CHART.x1+R+0.05), y:q3((CHART.y0+CHART.y1)/2), z:BR.z0 }, area:'wheelhouse' },
    ];
    const cleats=[{ id:'bow', type:'samson_post', pos:nlV([0,SAMSON.y,FD+0.34]) }];
    for(const [id,y] of CLEATS) for(const s of [-1,1]) cleats.push({ id:id+(s<0?'_port':'_star'), type:'cleat', pos:nlV([s*(hsIn(y)+0.03),y,shY(y)+0.10]) });
    const sideEdge=(s)=>{ const P=[]; for(let i=0;i<=5;i++){ const y=WYa+(FYb-WYa)*i/5; P.push(nlV([s*station(uOf(y)).ws,y,shY(y)])); } return P; };
    const washboards=[1,-1].map(s=>({ side:s>0?'starboard':'port', width_m:q3(hsIn(WYa)-HXw), pinch_m:q3(hsIn(FYb)-HXw), outer_edge:sideEdge(s),
      note:'the washboard beside the wheelhouse, at the sheer, from its after end to the foredeck: '+q3(hsIn(WYa)-HXw)+' m wide aft, '+q3(hsIn(FYb)-HXw)+' m at the foredeck, no rail; not walked (see _excluded washboards)' }));
    const _excluded=[
      { id:'wheelhouse_top', of:'area', z:ROOFZ, reason:'the wheelhouse top: the derrick’s mast, the radar, the searchlight, the horn and the exhaust; no way up, not a standing surface.' },
      { id:'foredeck', of:'area', z:FD, reason:'the foredeck, '+q3(FD-DECK)+' m above the working deck and reached only along the washboards: the samson post, the anchor and the cuddy’s hatch. No way up is drawn, so it is not walked; the bow line is made up from the wheelhouse’s side.' },
      { id:'washboards', of:'area', z:q3(shY(WYa)-0.02), reason:'the washboards beside the wheelhouse: '+q3(hsIn(FYb)-HXw)+' to '+q3(hsIn(WYa)-HXw)+' m wide at the sheer with no rail, under the walker’s radius twice over at the forward end.' },
      { id:'engine_room', of:'room', reason:'the engine, under the wheelhouse’s sole and the working deck’s forward end: not drawn.' },
      { id:'tank_chests', of:'room', reason:'the tank chests are not entered: their lids open (state lids) and crates are lowered in.' },
      { id:'seat_helm', of:'seat', at:nlPt(HELM), reason:'the helm chair: taken by the helm interact (drive).' },
      { id:'working_gear', of:'cleat', reason:'the derrick’s gooseneck, the scale’s gallows and the tank lids’ handles are working gear, not tie-offs: mooring lines go to the samson post and the four rail cleats (cleats[]). A boat coming alongside to sell makes fast to the mid and quarter cleats.' },
    ];
    return {
      schema:'hidden-harbours/hull-walk@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, label:HULL_LABEL,
      kind:'cabin', units:'metres', frame:NL_FRAME, loa_m:LOA, loh_m:L, beam_m:5.0, DWL, cockpitZ:DECK,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] },
      tags:{ lv:Object.assign({}, LV), ro:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:NL_WALK.stepTol, rule:NL_RULE, spawn:{ x:0, y:q3(WYa-R-0.60), area:'working_deck', note:'on the working deck, abaft the wheelhouse door' }, areas },
      house:Object.assign({ door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
        rooms:[ { level:'bridge', name:'the wheelhouse', soleZ:BR.z0, ceilingZ:q3(BR.zt) }, { level:'below', name:'the cuddy: two berths', soleZ:CU.z0, ceilingZ:CU.zt } ], fitCheck:'qa.fitCheck' }, nlHouseDecks(G.levels)),
      anchors:{ helm:interact.find(i=>i.id==='helm').reach, helmSeat:nlPt(HELM), wheel:nlPt(WHEEL_HUB), pilot:nlPt(PILOT), berths,
        nav:{ port:nlPt(NAV.port), star:nlPt(NAV.star), stern:nlPt(NAV.stern), mast:nlPt(NAV.mast) },
        lamps:{ deckFloods:[-1.05,1.05].map(x=>nlPt({ x, y:WYa-0.26, z:ROOFZ+0.09 })), searchlight:nlPt({ x:0.95, y:2.45, z:ROOFZ+0.40 }), cabin:nlPt({ x:0, y:1.4, z:BR.zt-0.05 }), cuddy:nlPt({ x:0, y:CU.y1-0.10, z:CU.zb+0.65 }) },
        tanks:TANKS.map(tankSpec), pump:nlPt({ x:(PUMP.x0+PUMP.x1)/2, y:(PUMP.y0+PUMP.y1)/2, z:DECK+0.35 }),
        scale:{ dial:nlPt({ x:SCALE.arm, y:SCALE.post.y, z:SCALE.top-0.42 }), pan:nlPt({ x:SCALE.arm, y:SCALE.post.y, z:DECK+0.65 }), bench:{ x0:SCALE.x0, x1:SCALE.x1, y0:SCALE.y0, y1:SCALE.y1, z:q3(DECK+0.36) } },
        derrick:{ mast:{ x:MAST.x, y:MAST.y, z0:ROOFZ, z1:MAST.zt }, pivot:nlV(Q0.A), headIn:nlV(Q0.tip), headOut:nlV(Q1.tip), hookIn:nlV(Q0.hook), hookOut:nlV(Q1.hook), outreach_m:q3(Math.abs(Q1.tip[0])-2.5), hookOutStarboard:nlV([-Q1.hook[0],Q1.hook[1],Q1.hook[2]]), sides:'either: the boom slews 90 deg to port or to starboard; state derrick draws it to port' },
        cargo:{ deck:{ x0:-2.0, x1:2.0, y0:q3(YS+TH), y1:q3(TANK.y0), z:DECK }, stacks, crate:{ w:q3(2*CRATE.hw), l:q3(2*CRATE.hl), h:CRATE.h },
          note:'stacks are the sample stacks’ footprints (centre x, y; w across, l fore and aft, h high; high = crates in the stack): a lobster_crate is 0.81 x 0.51 x 0.38 m lying athwartships' },
        fenders:[-1,1].flatMap(s=>FENDERS.map(y=>nlV([s*(station(uOf(y)).ws+0.14),y,shY(y)-0.66]))),
        alongside:{ side:'port', y0:-5.6, y1:1.0, note:'a fishing boat selling to her lies along the port side on the fenders, under the derrick’s outreach' } },
      interact, cleats, washboards, _excluded,
      rock:{ frames:ROCK.frames, rollA:ROCK.rollA, pitchA:ROCK.pitchA, heaveA:ROCK.heaveA, period:ROCK.period },
      qa:{ fitCheck:fitCheck() },
    };
  }

  const HULL_OBJ={ id:HULL_ID, label:HULL_LABEL, kind:'cabin', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEY, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV },
    schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, DWL, cockpitZ:DECK, loa:LOA,
    DIRS:8, navMounts, HOUSE, station };
  const HULLS={ lobster_carrier:HULL_OBJ };
  function byId(id){ return HULLS[id]||null; }

  root.LobsterCarrierIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT,
    order:['N','NE','E','SE','S','SW','W','NW'],
    HULL, BOOT, CREAM, DECKF, WOOD, GLAS, BUFF, STEEL, IRON, SAFE, KEY,
    render, renderCut, renderLids, renderDerrick, renderLoad, renderHook,
    allFaces:(o)=>{ const s=stateOf(o||{}); return assemble(s).F.concat(doorFaces(s.door)); },
    ROCK, rock:rockMotion, HELM, navMounts, HOUSE, DOOR:WDOOR, WDOOR, geometry, doorFaces, LEVEL_IDS:LV,
    WHEEL_GEO, WHEEL_HUB, PILOT, derrickPose,
    loft:{ station, skin, dfrac, bowRake, L, TH, DECK, FD, NSEG, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } },
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, SLOTS,
    PAINTS:Object.keys(SCHEMES).map(id=>({ id, name:SCHEMES[id].name })),
    // the hull layout (ADR 0048 §8 A): one hull, through byId('lobster_carrier'); the same names for the default hull
    byId, HULLS, hullIds:Object.keys(HULLS), defaultHull:HULL_ID, id:HULL_ID, label:HULL_LABEL, LV, RO, GHOST_ROLES, kind:'cabin',
    faceList, partFaces, interiorFaces, matsFor, walk, fitCheck, DWL, cockpitZ:DECK, loa:LOA,
    GAIN, BIAS, LN, BAYER, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV } };
})(typeof window !== 'undefined' ? window : globalThis);
