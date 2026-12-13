/* harbourTugIsoRig.js — HARBOUR TUG, 22 m, in the hull layout (ADR 0048 §8 A)
   (procedural, zero dependencies, ¾ top-down, 8 directions). Spec: docs/art/hull-layout-spec.md.

   A single-screw harbour tug of the old North Atlantic kind: short, deep and very beamy (22.0 m by 8.0 m,
   3.0 m draught). A raised fo'c'sle with the windlass and a pair of bollards; a heavy rope PUDDING round the
   stem and TYRE FENDERS hung along the sheer; the deckhouse forward of amidships with the tall WHEELHOUSE on
   it, glazed all round, and the FUNNEL behind the wheelhouse on the boat deck; a long clear TOWING DECK aft
   with the towing winch, the TOWING HOOK on its post, the TOWING BOW arched over the deck from rail to rail,
   bollards on the quarters and amidships, a capstan right aft; a FIRE MONITOR on the wheelhouse top.

   She carries no name, lettering or number: one band round the funnel, nothing else.

   Built on sideDraggerIsoRig.js (the hull layout's working-ship template): its paint mixer, hull loft,
   solids, tags, leaves, rasterizer, cut renderer and walk helpers are copied value for value. The lines, the
   house, the three ROOMS and the head, the arrangement, the gear and the walk are hers. Two things differ from
   the template on purpose: every paint's dith is 0 (flat stepped tones, no dither), and the painter ends with
   tidy(): no single isolated pixel is left in a picture this file paints (see tidy; it does not reach a mesh
   baked from faceList).

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.

   API (global HarbourTugIso; the hull is byId('harbour_tug') and the same names stand on the global):
     faceList(state), partFaces(id, state), interiorFaces(), doorFaces(t), geometry(), matsFor(scheme),
     walk(), fitCheck(tol), render(dir, opts), renderCut(dir, key, opts), schemeIds, defaultScheme,
     GAIN, BIAS, LN, BAYER, PX, W, H, pivot, defaultElev, DWL, cockpitZ, loa.
   State keys (geometry().states): tow 0..1 (the tow line: on the winch -> over the towing bow and streamed astern),
     hook -1..1 (the towing hook's swing on its post: port .. starboard),
     doorOpen 0..1 (render option; the leaves are doorFaces(t)). */
(function (root) {
  const PX = 32, S = 32;
  const W = 864, H = 720, cx = 432, cy = 440;   // cell + pivot (projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                          // ADR 0031: the fleet draws no keyline
  const ID=(p)=>p;
  const ROCK = { frames: 8, rollA: 2.2, pitchA: 1.0, heaveA: 1.0, period: 3.6 };  // 22 m, deep and beamy: a slow, easy roll
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }

  // ---- fixed ramps: the fleet's (sideDraggerIsoRig.js, value for value) and the master palette's ----
  const BOOT  = ['#0e1114','#16191e','#20242a','#2b3338','#3a4450'];                       // near-black boot / bottom, the rubbing strake, the tyres
  const DECKF = ['#3a3630','#46443a','#5a5248','#645c52','#7e756a','#8a8175','#9c937f'];  // taupe non-skid deck
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];                       // window glass (sea-grey)
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'];                       // bare steel: rails, drums, fittings
  const IRON  = ['#0e1114','#171b21','#232a32','#333c46'];                                 // dark fittings
  const SAFE  = ['#7a2a14','#a63a18','#cf5320','#e8722e','#f39a52'];                       // signal orange: the liferings, the fire monitor, the port light
  const ROPE  = ['#241a14','#5a4632','#8a6f4e','#b49a74','#d8c39a'];                       // the tow line, the bow pudding, the lanyards: the master palette's wood / rope ramp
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

  // ---- colourways. Slots: hull (topsides), house (the deckhouse and the wheelhouse), band (the funnel's band and
  //      the rail cap), gear (the funnel, the mast, the bollards and the towing gear), bottom. Every base colour is
  //      one the fleet's working ships already carry (sideDraggerIsoRig.js, sternTrawlerIsoRig.js) ----
  const SCHEMES = {
    'harbour-red':  { name:'Harbour Red',  hull:'#8a3a2b', house:'#dcd8cc', band:'#dcd8cc', gear:'#c9a03a', bottom:'#2b3338',
                      ramps:{ bottom:BOOT },
                      note:'oxide-red topsides, a pale house, a buff funnel with a pale band and a black top, a black boot' },
    'coal-black':   { name:'Coal Black',   hull:'#2a2e31', house:'#d6cfba', band:'#b9482e', gear:'#b9482e', bottom:'#6e2f25',
                      note:'black topsides, a cream house, a red funnel and gear, red oxide below' },
    'moss-green':   { name:'Moss Green',   hull:'#35543f', house:'#e0dccb', band:'#e0dccb', gear:'#c9a03a', bottom:'#6e2f25',
                      note:'dark green topsides, a pale house, a buff funnel, red oxide below' },
    'gulf-blue':    { name:'Gulf Blue',    hull:'#23486b', house:'#e4e4dc', band:'#e4e4dc', gear:'#d8b548', bottom:'#2b3338',
                      ramps:{ bottom:BOOT },
                      note:'deep blue topsides, a white house, a yellow funnel and gear, a black boot' },
  };
  const DEFAULT_SCHEME = 'harbour-red';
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
                   safe:{ramp:SAFE,off:0,dith:0},      tyre:{ramp:STEEL,off:-1,dith:0} };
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
  const L = 21.2, TH = 0.08, DECK = 2.50;
  const NSEG = 24;
  const RAKE = 0.80;   // a raked stem: the stem head stands 0.80 m forward of the forefoot's station
  const LOA = 22.0;                                       // counter to stem head
  const DWL = 1.60;                                       // the waterline she floats at: 1.6 m of her is drawn under it amidships, less at both ends
  // ---- offsets table: stern(0) -> bow(8). [sheerHalf, bottomHalf, depth, keelZ] (m) ----
  // short and beamy (8.0 m) on a round bilge: full under the house, where the crew's cabin is, and narrowing fast
  // toward both ends. The run rises aft from amidships to a counter that tucks up to the waterline over the screw;
  // the forefoot is cut away and rounds up into the stem. The bow stands high.
  // The fleet draws a shallow underbody (the 25 m side dragger: 1.10 m under her waterline); she is drawn to
  // 1.60 m, not to a tug's true 3 m, so she does not sit under the fleet like a box.
  // sheerZ = kz+depth: 3.45, 3.40, 3.35, 3.35, 3.35, 3.45, 3.85, 4.65, 5.30
  const T = [
    [2.60,0.90,1.95,1.50],   // 0 the counter: its tuck is 0.10 m under the waterline
    [3.55,1.90,2.48,0.92],   // 1
    [3.90,2.60,2.95,0.40],   // 2 the run
    [4.00,2.90,3.25,0.10],   // 3
    [4.00,3.00,3.35,0.00],   // 4 amidships (max beam 8.0 m)
    [3.95,2.90,3.45,0.00],   // 5
    [3.65,2.30,3.77,0.08],   // 6
    [2.70,1.00,4.05,0.60],   // 7 bow shoulder: the forefoot rising
    [0.20,0.08,3.95,1.35],   // 8 stem: it meets the water 0.25 m over its foot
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
  const SOLE_U = 0.72, U0 = 0.012, BRK = yOf(SOLE_U);     // the main deck runs from the counter to the break of the fo'c'sle (y 4.66)
  // HER OWN HOUSE. A low deckhouse (level house) fills the forward part of the main deck: 4.6 m of the 7.0 m between her bulwarks there,
  // from 1.6 m abaft amidships to the break, its front standing on the break itself. A high wheelhouse (level
  // bridge) stands on its forward part, 3.7 m wide and glazed all round; the boat deck abaft it carries the funnel.
  // The crew's cabin (level below) is in the hull under the house.
  const HXl = 2.30, HYa = -1.60, HYf = +BRK.toFixed(3), HZ1l = +(DECK+2.20).toFixed(2);
  const HXw = 1.85, WYa = 0.50, FYb = +(HYf-0.45).toFixed(3), FYt = +(FYb-0.22).toFixed(3);
  const WRISE = 0.70;                                     // the wheelhouse is RAISED: its sole stands this far over the boat deck, four steps up outside its door
  const WZ0 = +(DECK+2.26).toFixed(2), WZ1 = +(WZ0+WRISE+2.40).toFixed(2), ROOFZ = +(WZ1+0.06).toFixed(2);
  const xwz=(z)=> HXw;                                    // the wheelhouse's half breadth at height z: its sides are plumb
  const yFront=(z)=> FYb + (FYt-FYb)*(z-WZ0)/(WZ1-WZ0);
  const BL = { sole:+(DECK-2.05).toFixed(2), ceil:+(DECK-0.10).toFixed(2), hx:2.30, y0:-1.30, y1:3.60 };   // the crew's cabin under the house
  // the doors: hinged weather-tight steel, both in aft walls, both swinging aft
  const DOOR  = { id:'house_door', kind:'hinge', face:'aft', y:HYa, x0:-0.45, x1:0.45, z0:+(DECK+0.05).toFixed(2), z1:+(DECK+1.98).toFixed(2),
                  hinge:'port', swingDeg:110, maxDeg:110, clearAt:0.60, sillZ:DECK, lv:'house' };
  const WDOOR = { id:'wheelhouse_door', kind:'hinge', face:'aft', y:WYa, x0:0.95, x1:1.65, z0:+(WZ0+WRISE+0.05).toFixed(2), z1:+(WZ0+WRISE+1.92).toFixed(2),
                  hinge:'starboard', swingDeg:105, maxDeg:105, clearAt:0.60, sillZ:+(WZ0+WRISE).toFixed(2), lv:'bridge' };
  const WSTEP = { y0:+(WYa-1.06).toFixed(2), y1:+(WYa-0.36).toFixed(2), n:4 };   // the steps from the boat deck up to the wheelhouse door's landing
  const LEAVES = [DOOR, WDOOR];
  // the stairs inside: mess -> wheelhouse to port, mess -> crew's cabin to starboard, both climbing or falling forward
  const ST_UP = { x0:-1.72, x1:-0.96, y0:0.60, y1:2.90, z0:DECK, z1:WZ0+WRISE, n:15 };
  const ST_DN = { x0:1.20, x1:1.96, y0:0.60, y1:2.40, z0:DECK, z1:BL.sole, n:10 };
  // the mess's fittings: the galley along the forward wall and round the port forward corner, the table to starboard
  const GALLEY = { y:3.98, r0:-1.15, r1:-0.30, x1:-0.20, sx:-1.62, sy:2.95 };   // the counters' fronts; r0..r1 is the range
  const MESS = { x0:0.82, x1:1.52, y0:3.05, y1:3.85, sx:1.78, sy:4.10 };        // the table; sx, sy the settee's fronts
  // the head: a room in the crew's cabin's starboard after corner, a doorway (no leaf) in its port partition
  const HEAD = { x0:0.95, x1:BL.hx, y0:BL.y0, y1:0.35, d0:-0.60, d1:0.20, wt:0.04, h:1.25, wcX:1.80 };
  // the steps outside: up each side deck to the fo'c'sle head at the break, from the house's side to the bulwark
  const ST_FD = { y0:+(BRK-1.50).toFixed(3), y1:BRK, n:6, xa:+(HXl+0.05).toFixed(2) };
  // the towing deck's gear, from the house aft
  const WINCH = { y:-3.90, hx:0.95, hy:0.55, z:DECK+0.72, r0:0.46, r1:0.30 };   // the towing winch: one drum athwartships between two frames
  const HOOK  = { y:-5.80, z:DECK+0.86, arm:1.10, swing:50 };                  // the towing hook, on its post: it swings port and starboard
  const ARCH  = { y:-7.40, z:DECK+2.05, hx:1.70 };                             // the towing bow: an arch over the deck from rail to rail
  const STERN_LEAD = { x:0, y:-L/2+0.10, z:sheerU(0)+0.12 };
  const TOW_END = { x:0, y:-L/2-2.20, z:DWL-0.10 };       // where the streamed line meets the water
  const HATCHES = [ { x0:-1.75, x1:-0.75 }, { x0:0.75, x1:1.75 } ].map(h=>Object.assign(h,{ y0:-8.90, y1:-8.00 }));   // the engine room's two flush hatches
  const CAPSTAN = { y:-9.10, r:0.26, h:0.62 };
  const QBOLL = { y:-9.45, in:0.62 }, MBOLL = { y:-2.90, in:0.50 };            // double bollards: on the quarters, and abreast the winch
  const VENT_X = +(dwY(MBOLL.y)-MBOLL.in+0.01).toFixed(3);
  const VENTS = [ { x:-VENT_X, y:-3.60 }, { x:VENT_X, y:-3.60 } ];             // the engine room's cowl vents: at the bulwarks, hard abaft the midship bollards
  const TYRE_U = [0.16,0.26,0.36,0.46,0.56,0.66];                              // the tyre fenders' stations along the sheer
  const FUNNEL = { y:-0.62, r:0.86, zt:WZ0+5.10, rake:0.36 };                  // the funnel, on the boat deck abaft the wheelhouse
  const MAST = { y:+(WYa+1.30).toFixed(3), zt:ROOFZ+3.10, tree:ROOFZ+2.00 };
  const MONITOR = { x:-1.00, y:+(FYt-0.60).toFixed(3), z:ROOFZ+0.95 };          // the fire monitor, on the wheelhouse top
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
  const WINDLASS_Y = 7.40, BOWBOLL = { x:1.20, y:6.10 };
  const BOW_LEAD = { x:0, y:FD[FD.length-1].y-0.20, z:FD[FD.length-1].z+0.10 };   // the stem fairlead
  // the helm, a hand's breadth to starboard of the centreline (the stair's well is to port): the cruiser's seated fit (30 of 30 on character rig 10.3), carried to the wheelhouse's sole
  const HS_F = +(DECK+0.02).toFixed(2), BR_F = +(WZ0+WRISE+0.02).toFixed(2);   // the rooms' soles: the mess's on the deck plate, the wheelhouse's 0.70 m over the boat deck
  const CONSOLE_Y = 3.45;                                                // the console's after face
  const WHEEL_HUB = { x:0.20, y:+(CONSOLE_Y-0.18).toFixed(3), z:BR_F+0.79 };
  const WHEEL_GEO = { rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };
  const HELM  = { x:0.20, y:+(CONSOLE_Y-0.60).toFixed(3), z:BR_F+0.51 };
  const PILOT = { x:0.20, y:+(CONSOLE_Y-0.16).toFixed(3), z:BR_F };
  const CHART = { x0:1.15, y0:1.90, y1:2.70 };                           // the chart table, on the wheelhouse's starboard side
  // glass and ports: the wheelhouse is glazed all round in tall panes (five ahead, three a side, three aft beside the door)
  const GZ0 = +(BR_F+0.93).toFixed(2), GZ1 = +(BR_F+1.95).toFixed(2);
  const W_FRONT = [[-1.69,-1.07],[-1.00,-0.38],[-0.31,0.31],[0.38,1.00],[1.07,1.69]];
  const W_SIDE  = [[0.70,1.70],[1.82,2.82],[2.94,3.84]];
  const W_AFT   = [[-1.70,-0.98],[-0.88,-0.16],[-0.06,0.66]];
  const HPORT_Y = [-0.90,0.40,1.70,2.90], HPORT_Z = DECK+1.45, HPORT_R = 0.22;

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
      fo(rrect(ua-0.035,ub+0.035,va-0.09,vb+0.09,cut+0.03).map(([u,v])=>mk(0.03)(u,v)),'iron',-0.15,0.05,want);
      fo(rrect(ua,ub,va,vb,cut).map(([u,v])=>mk(0.065)(u,v)),'glas',gb,0.05,want); };
    const portX=(side,x,y,z,r)=>{ fo(ngon(8,r+0.07,(a,b)=>[x+side*0.03,y+a,z+b]),'steel',-0.2,0.05,[side,0,0]);
      fo(ngon(8,r,(a,b)=>[x+side*0.06,y+a,z+b]),'glas',-0.3,0.05,[side,0,0]); };
    // a rail: stanchions at pts (their feet) and one top rail h up, both two pixels thick at 1x. No mid rail: at
    // this scale it broke into single pixels.
    const rail=(pts,h,mat,skip)=>{
      for(let i=0;i<pts.length;i++){ const p=pts[i]; tubeF(p,[p[0],p[1],p[2]+h],0.035,mat,-0.1);
        if(i+1<pts.length && !(skip&&skip(i))){ const q=pts[i+1]; tubeF([p[0],p[1],p[2]+h],[q[0],q[1],q[2]+h],0.04,mat,0.15); } } };
    // a double bollard: two capped posts on a foot, fore and aft
    const bollard=(x,y,z,h)=>{ boxF([x,y,z+0.04],[0.20,0.44,0.04],'iron',0.2,-0.02);
      for(const s of [-1,1]){ cylF([x,y+s*0.25,z+0.06],[x,y+s*0.25,z+h],0.12,8,'buff',0.2,0,0);
        cylF([x,y+s*0.25,z+h],[x,y+s*0.25,z+h+0.07],0.16,8,'iron',0.6,0,1); } };

    // ================= THE HULL =======================================================================
    TAG('hull','shell');
    // ---- shell: the bottom paint to 0.14 m over the waterline, the topsides to the sheer ---------------------
    const zBoot=DWL+0.14;
    const fB=(u)=>{ const st=station(u); return fracAt(st, Math.max(st.kz+0.05, zBoot)); };
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG;
        fo([skin(side,u0,0),skin(side,u1,0),skin(side,u1,fB(u1)),skin(side,u0,fB(u0))],'boot',0.3,0,[side,0,0]);
        fo([skin(side,u0,fB(u0)),skin(side,u1,fB(u1)),skin(side,u1,1),skin(side,u0,1)],'hull',1.0,0,[side,0,0]);
        // the rail cap along the sheer, in the band's paint
        const oa=skin(side,u0,1), ob=skin(side,u1,1), w=0.20;
        fo([oa,ob,[ob[0]-side*Math.min(w,Math.abs(ob[0])),ob[1],ob[2]-0.004],[oa[0]-side*Math.min(w,Math.abs(oa[0])),oa[1],oa[2]-0.004]],'cove',-0.5,0.03,[0,0,1]);
      }
    }
    // (no bottom plate: the view is from above, it is never seen, and its edge speckled the silhouette)
    for(const [u,dy,db] of [[1,1,0.25],[0,-1,-0.5]]){      // the stem bar, and the counter's end
      fo([skin(-1,u,0),skin(1,u,0),skin(1,u,fB(u)),skin(-1,u,fB(u))],'boot',0.3+db,0,[0,dy,0]);
      fo([skin(-1,u,fB(u)),skin(1,u,fB(u)),skin(1,u,1),skin(-1,u,1)],'hull',1.0+db,0,[0,dy,0]); }
    // ---- the taffrail: the covering board across the stern and its inner face -----------------------------
    { const st0=station(0), ya=-L/2, yb=yOf(U0), zt=st0.kz+st0.dep;
      fo([[-(st0.ws-0.02),ya,zt],[st0.ws-0.02,ya,zt],[dw(U0),yb,zt-0.004],[-dw(U0),yb,zt-0.004]],'cove',-0.5,0.03,[0,0,1]);
      fo([[-dw(U0),yb,DECK],[dw(U0),yb,DECK],[dw(U0),yb,zt-0.004],[-dw(U0),yb,zt-0.004]],'deck',-0.9,0,[0,1,0]); }
    // ---- the break of the fo'c'sle: the bulkhead across each side deck, outboard of the house ------------------------
    for(const s of [-1,1]){ const a=s*HXl, b=s*dw(SOLE_U), c=s*FD[0].half;
      fo(s<0?[[b,BRK,DECK],[a,BRK,DECK],[a,BRK,FD_Z0],[c,BRK,FD_Z0]]:[[a,BRK,DECK],[b,BRK,DECK],[c,BRK,FD_Z0],[a,BRK,FD_Z0]],'cream',-0.5,0,[0,-1,0]); }

    TAG('hull','trim');
    // ---- the rubbing strake: a heavy black belt under the sheer, right round her ------------------------------
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){
      const u0=i/NSEG, u1=(i+1)/NSEG, o=0.16, a=(u)=>sheerU(u)-0.40, b=(u)=>sheerU(u)-0.004;
      const a0=onHull(side,u0,a(u0),o), a1=onHull(side,u1,a(u1),o), b0=onHull(side,u0,b(u0),o), b1=onHull(side,u1,b(u1),o);
      fo([a0,a1,b1,b0],'blk',1.6,0.02,[side,0,0]);
      fo([b0,b1,onHull(side,u1,b(u1),0),onHull(side,u0,b(u0),0)],'blk',2.6,0.02,[0,0,1]);
    }
    { const st0=station(0), zc=st0.kz+st0.dep-0.22; boxF([0,-L/2-0.05,zc],[st0.ws-0.02,0.06,0.14],'blk',1.6,0.02); }
    for(const side of [-1,1]){
      // ---- the tyre fenders, hung on lanyards along the sheer: worn grey rubber (the steel ramp's low end), so
      //      they stand off a black hull as well as a red one; lit above, shaded below, no finer banding
      for(const u of TYRE_U){ const zc=sheerU(u)-0.92, c=onHull(side,u,zc,0.17), top=onHull(side,u,sheerU(u)-0.02,0.05);
        const P=(r,a)=>[c[0],c[1]+r*Math.cos(a),c[2]+r*Math.sin(a)];
        for(let k=0;k<8;k++){ const a0=2*Math.PI*k/8, a1=2*Math.PI*(k+1)/8; fo([P(0.20,a0),P(0.46,a0),P(0.46,a1),P(0.20,a1)],'tyre',k<4?0.9:-0.3,0.05,[side,0,0]); }
        for(const dy of [-0.16,0.16]) tubeF([c[0],c[1]+dy,c[2]+0.38],[top[0],top[1]+dy*0.4,top[2]],0.04,'rope',0.3); }
      // ---- the bow pudding: a fat rope fender slung round the stem under the sheer, three strands laid fore and
      //      aft, seized with a dark turn every third of its length, its fringe of rope tails hanging under it
      { const n=9, uA=0.865, o=0.30, zs=[-0.78,-0.56,-0.34,-0.12], tone=[0.1,0.9,1.7];
        for(let k=0;k<n;k++){ const u0=uA+(1-uA)*k/n, u1=uA+(1-uA)*(k+1)/n, seize=k%3===1;
          for(let j=0;j<3;j++){ const za=(u)=>sheerU(u)+zs[j], zb=(u)=>sheerU(u)+zs[j+1], oo=o;
            fo([onHull(side,u0,za(u0),oo),onHull(side,u1,za(u1),oo),onHull(side,u1,zb(u1),oo),onHull(side,u0,zb(u0),oo)],'rope',seize?-0.7:tone[j],0.04,[side,0.4,0]); }
          fo([onHull(side,u0,sheerU(u0)+zs[3],o),onHull(side,u1,sheerU(u1)+zs[3],o),onHull(side,u1,sheerU(u1)+zs[3],0),onHull(side,u0,sheerU(u0)+zs[3],0)],'rope',seize?0.2:2.2,0.04,[0,0,1]);
          if(!seize) fo([onHull(side,u0,sheerU(u0)+zs[0]-0.30,0.10),onHull(side,u1,sheerU(u1)+zs[0]-0.30,0.10),onHull(side,u1,sheerU(u1)+zs[0],o),onHull(side,u0,sheerU(u0)+zs[0],o)],'rope',-0.3,0.04,[side,0.4,0]);
          if(k===0) fo([onHull(side,u0,sheerU(u0)+zs[0],o),onHull(side,u0,sheerU(u0)+zs[3],o),onHull(side,u0,sheerU(u0)+zs[3],0),onHull(side,u0,sheerU(u0)+zs[0],0)],'rope',-0.4,0.04,[0,-1,0]); } }
      // freeing ports through the bulwark
      for(const uc of [0.12,0.24,0.36,0.48,0.60]){ const du=0.36/L, z0=DECK+0.03, z1=DECK+0.25;
        fo([onHull(side,uc-du,z0,0.014),onHull(side,uc+du,z0,0.014),onHull(side,uc+du,z1,0.014),onHull(side,uc-du,z1,0.014)],'dark',-0.4,0.03,[side,0,0]); }
    }
    // the pudding's nose, across the stem head: the same three strands, and the fringe under them
    { const p=skin(1,1,1), zt=p[2]; for(const [j,dz] of [[0,-0.67],[1,-0.45],[2,-0.23]]) boxF([0,p[1]+0.12,zt+dz],[j===1?0.50:0.44,j===1?0.30:0.25,0.11],'rope',[0.1,0.9,1.7][j],0.04);
      boxF([0,p[1]+0.08,zt-0.93],[0.36,0.16,0.15],'rope',-0.3,0.04); }

    // ================= THE MAIN DECK ==================================================================
    TAG('main_deck','floor');
    { const N=16; for(let i=0;i<N;i++){ const y0=yOf(U0+(SOLE_U-U0)*i/N), y1=yOf(U0+(SOLE_U-U0)*(i+1)/N), aft=y1<HYa;
        fo([[-dwY(y0),y0,DECK],[dwY(y0),y0,DECK],[dwY(y1),y1,DECK],[-dwY(y1),y1,DECK]],'deck',aft?-0.35:-0.6,0,[0,0,1]); } }
    TAG('main_deck','wall');
    // ---- the bulwark's inner face -------------------------------------------------------------------------
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=Math.min(SOLE_U,(i+1)/NSEG); if(u1<=u0) break;
        const sa=station(u0), sb=station(u1), fa=dfrac(sa), fb=dfrac(sb), LT=0.985;
        fo([skin(side,u1,fb,1),skin(side,u0,fa,1),skin(side,u0,LT,1),skin(side,u1,LT,1)],'deck',-0.9,-0.03,[-side,0,0]);
      }
    }

    TAG('main_deck','fit');
    // ---- the towing winch: a bed, two frames, the drum between them (the line is a part: state tow), the brake
    //      wheel on its starboard frame
    { const Wn=WINCH;
      boxF([0,Wn.y,DECK+0.05],[Wn.hx+0.30,Wn.hy,0.05],'iron',0.2,-0.02);
      for(const s of [-1,1]){ boxF([s*(Wn.hx+0.12),Wn.y,DECK+0.52],[0.09,Wn.hy-0.12,0.44],'buff',0.3);
        cylF([s*(Wn.hx-0.04),Wn.y,Wn.z],[s*(Wn.hx+0.03),Wn.y,Wn.z],0.56,10,'steel',-0.2,0,2,null,0.5); }
      cylF([Wn.hx+0.21,Wn.y,Wn.z+0.10],[Wn.hx+0.27,Wn.y,Wn.z+0.10],0.24,8,'iron',0.4,0,2,null,0.9);
      boxF([-(Wn.hx+0.42),Wn.y,DECK+0.36],[0.20,0.30,0.28],'buff',0.5); }                                       // its motor
    // ---- the towing hook's post (the hook is a part: state hook) ----------------------------------------------
    boxF([0,HOOK.y,DECK+0.04],[0.34,0.34,0.04],'iron',0.2,-0.02);
    cylF([0,HOOK.y,DECK+0.06],[0,HOOK.y,HOOK.z],0.21,8,'buff',0.2,0,1);
    // ---- the capstan right aft, the engine room's hatches, the cowl vents abaft the house --------------------------
    { const C=CAPSTAN; boxF([0,C.y,DECK+0.03],[0.36,0.36,0.03],'iron',0.2,-0.02);
      cylF([0,C.y,DECK+0.05],[0,C.y,DECK+C.h],C.r,8,'buff',0.2,0,1,C.r*0.72); cylF([0,C.y,DECK+C.h],[0,C.y,DECK+C.h+0.08],C.r*1.12,8,'iron',0.6,0,1); }
    for(const Hh of HATCHES){ F.push.apply(F, slab([(Hh.x0+Hh.x1)/2,(Hh.y0+Hh.y1)/2,DECK+0.03],[(Hh.x1-Hh.x0)/2,(Hh.y1-Hh.y0)/2,0.03],'steel',-1.2,-1.6));
      boxF([(Hh.x0+Hh.x1)/2,Hh.y0+0.16,DECK+0.075],[0.18,0.05,0.015],'iron',0.6); }
    for(const V of VENTS){ cylF([V.x,V.y,DECK],[V.x,V.y,DECK+1.25],0.13,8,'cream',0,0,0);
      boxF([V.x,V.y-0.10,DECK+1.38],[0.21,0.24,0.17],'cream',0.4); fo(ngon(8,0.17,(a,b)=>[V.x+a,V.y-0.345,DECK+1.38+b]),'cove',-1.2,0.03,[0,-1,0]); }
    // ---- bollards: on the quarters, and amidships abreast the winch ---------------------------------------------
    for(const s of [-1,1]){ bollard(s*(dwY(QBOLL.y)-QBOLL.in),QBOLL.y,DECK,0.50); bollard(s*(dwY(MBOLL.y)-MBOLL.in),MBOLL.y,DECK,0.50); }
    // ---- the stern lead on the taffrail: a roller between two cheeks ----------------------------------------------
    boxF([STERN_LEAD.x,STERN_LEAD.y,STERN_LEAD.z-0.05],[0.30,0.10,0.07],'steel',0.3);
    for(const s of [-1,1]) boxF([s*0.36,STERN_LEAD.y,STERN_LEAD.z+0.03],[0.06,0.10,0.13],'iron',0.4);
    // ---- the steps up each side deck to the fo'c'sle head at the break ---------------------------------------------
    { const A=ST_FD, run=(A.y1-A.y0)/A.n, rise=(FD_Z0-DECK)/A.n;
      for(const s of [-1,1]) for(let k=1;k<A.n;k++){ const ya=A.y0+k*run, zt=DECK+k*rise, xb=dwY((ya+A.y1)/2)-0.06, xm=(A.xa+xb)/2;
        F.push.apply(F, slab([s*xm,(ya+A.y1)/2,(DECK+zt)/2],[(xb-A.xa)/2,(A.y1-ya)/2,(zt-DECK)/2],'deck',k%2?0.5:0.1,-0.7)); } }

    // ================= THE GEAR ALOFT (level rigging: no cut lifts it) ====================================
    TAG('rigging','rig');
    // ---- the towing bow: a tube arched over the towing deck from bulwark to bulwark; the tow rides over it ---------
    { const A=ARCH, r=railAt(A.y), xr=r.x-0.12, zr=r.z-0.02;
      const P=[[-xr,A.y,zr],[-(xr-0.25),A.y,A.z-0.55],[-A.hx,A.y,A.z],[A.hx,A.y,A.z],[xr-0.25,A.y,A.z-0.55],[xr,A.y,zr]];
      for(let i=0;i+1<P.length;i++) tubeF(P[i],P[i+1],0.09,'buff',i===2?0.5:0.1);
      for(const s of [-1,1]) boxF([s*xr,A.y,zr],[0.14,0.20,0.05],'iron',0.3); }
    // ---- the mast on the wheelhouse top: the crosstree, the towing lights, the whip aerials ------------------------
    { const M=MAST, z0=ROOFZ;
      cylF([0,M.y,z0],[0,M.y-0.10,M.zt],0.09,8,'buff',0,0,1,0.06);
      boxF([0,M.y,z0+0.05],[0.18,0.18,0.05],'iron',0.3,-0.02);
      tubeF([-0.85,M.y-0.06,M.tree],[0.85,M.y-0.06,M.tree],0.04,'buff',0.1);
      for(const s of [-1,1]) tubeF([s*0.82,M.y-0.06,M.tree],[s*0.82,M.y-0.16,M.tree+1.25],0.03,'steel',0.2);
      for(const dz of [0.45,0.85]) boxF([0,M.y-0.07+0.12,M.tree+dz],[0.08,0.08,0.08],'cream',1.0);                // the two towing lights
      boxF([0,M.y-0.10,M.zt+0.08],[0.08,0.08,0.08],'cream',1.0); }                                                // the masthead light

    // ================= THE DECKHOUSE (level house) =========================================================
    TAG('house','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit', dark:'trim' });
    (function(){ const D=DOOR;
      pY(F,-1,HYa,-HXl,D.x0,DECK,HZ1l,'cream',-0.3); pY(F,-1,HYa,D.x1,HXl,DECK,HZ1l,'cream',-0.3); pY(F,-1,HYa,D.x0,D.x1,D.z1,HZ1l,'cream',-0.3);
      pX(F,-1,-HXl,HYa,HYf,DECK,HZ1l,'cream',-0.1); pX(F,1,HXl,HYa,HYf,DECK,HZ1l,'cream',-0.1);
      pY(F,1,HYf,-HXl,HXl,FD_Z0,HZ1l,'cream',0.2);                                                            // the front, over the fo'c'sle head
      // the door's frame and sill
      for(const [xa,xb,za,zb] of [[D.x0-0.08,D.x0,DECK,D.z1+0.08],[D.x1,D.x1+0.08,DECK,D.z1+0.08],[D.x0,D.x1,D.z1,D.z1+0.08],[D.x0,D.x1,DECK,D.z0]])
        pY(F,-1,HYa-0.012,xa,xb,za,zb,'steel',-0.4,0.03);
      for(const x of [-1.40,1.40]) fo(ngon(8,HPORT_R,(a,b)=>[x+a,HYa-0.05,HPORT_Z+b]),'glas',-0.3,0.05,[0,-1,0]);   // a port either side of the door
      for(const side of [-1,1]){ for(const y of HPORT_Y) portX(side,side*HXl,y,HPORT_Z,HPORT_R);             // four ports a side
        // a lifering on each side, between the two after ports
        const P=(r,a)=>[side*(HXl+0.06),(HPORT_Y[0]+HPORT_Y[1])/2+r*Math.cos(a),DECK+1.30+r*Math.sin(a)];
        fo(ngon(8,0.36,(a,b)=>P(Math.hypot(a,b),Math.atan2(b,a))),'safe',0.6,0.05,[side,0,0]);
        fo(ngon(8,0.15,(a,b)=>[side*(HXl+0.07),(HPORT_Y[0]+HPORT_Y[1])/2+a,DECK+1.30+b]),'cream',-0.1,0.06,[side,0,0]); }
    })();
    // ---- the boat deck: the house's top (level bridge, role floor: it lifts with the wheelhouse when the mess shows)
    TAG('bridge','floor');
    { const x=HXl+0.10, ya=HYa-0.10, yf=HYf+0.10;
      pZ(F,1,WZ0,-x,x,ya,yf,'deck',0.6);
      pY(F,-1,ya,-x,x,HZ1l-0.10,WZ0,'cove',0.3); pY(F,1,yf,-x,x,HZ1l-0.10,WZ0,'cove',0.6);
      pX(F,-1,-x,ya,yf,HZ1l-0.10,WZ0,'cove',0.3); pX(F,1,x,ya,yf,HZ1l-0.10,WZ0,'cove',0.3);
      }   // (no underside: never seen from above)
    TAG('bridge','fit');
    { const x=HXl, z=WZ0, ya=HYa-0.02;
      // rails round the boat deck: down both sides, across its after end
      rail([[-x,HYf,z],[-x,WYa+2.0,z],[-x,WYa,z],[-x,ya,z],[0,ya,z],[x,ya,z],[x,WYa,z],[x,WYa+2.0,z],[x,HYf,z]],0.95,'steel'); }
    // ---- the landing at the raised wheelhouse's door and the four steps down to the boat deck, running aft
    { const D=WDOOR, S=WSTEP, xa=D.x0-0.06, xb=D.x1+0.06, xm=(xa+xb)/2, hw=(xb-xa)/2, run=(S.y1-S.y0)/S.n, rise=WRISE/S.n;
      F.push.apply(F, slab([xm,(S.y1+WYa)/2,WZ0+WRISE/2],[hw,(WYa-S.y1)/2,WRISE/2],'deck',0.5,-0.7));
      for(let k=1;k<S.n;k++){ const ya=S.y0+k*run, zt=WZ0+k*rise;
        F.push.apply(F, slab([xm,(ya+S.y1)/2,(WZ0+zt)/2],[hw,(S.y1-ya)/2,(zt-WZ0)/2],'deck',k%2?0.5:0.1,-0.7)); }
      rail([[xa,S.y0+run,WZ0+rise],[xa,S.y1,D.sillZ],[xa,WYa-0.04,D.sillZ]],0.90,'steel'); }
    // ---- the funnel on the boat deck, behind the wheelhouse: buff, the band, a black top -----------------------------
    TAG('bridge','tall');
    { const Fn=FUNNEL, z0=WZ0, at=(z)=>Fn.y-Fn.rake*(z-z0)/(Fn.zt-z0), zb0=z0+2.90, zb1=z0+3.70, zk=z0+4.25;
      cylF([0,Fn.y,z0],[0,at(zb0),zb0],Fn.r,10,'buff',0,0,0,Fn.r-0.02);
      cylF([0,at(zb0),zb0],[0,at(zb1),zb1],Fn.r-0.01,10,'cove',0.2,0,0,Fn.r-0.02);
      cylF([0,at(zb1),zb1],[0,at(zk),zk],Fn.r-0.02,10,'buff',0,0,0,Fn.r-0.03);
      cylF([0,at(zk),zk],[0,at(Fn.zt),Fn.zt],Fn.r-0.02,10,'blk',1.0,0,1,Fn.r-0.04,-1.5);
      boxF([0,Fn.y,z0+0.04],[Fn.r+0.10,Fn.r+0.10,0.04],'iron',0.3,-0.02);
      tubeF([0.34,at(zb1)+0.66,zb1+0.10],[0.34,at(zb1)+0.66,Fn.zt-0.20],0.05,'steel',0.2); }                       // the whistle's pipe

    // ================= THE WHEELHOUSE (level bridge) =========================================================
    TAG('bridge','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit' });
    (function(){ const D=WDOOR;
      // plumb sides; the front rakes AFT as it rises (FYb at the sole, FYt at the head)
      fo([[-HXw,WYa,WZ0],[-HXw,WYa,WZ1],[-HXw,FYt,WZ1],[-HXw,FYb,WZ0]],'cream',-0.1,0,[-1,0,0]);
      fo([[HXw,WYa,WZ0],[HXw,FYb,WZ0],[HXw,FYt,WZ1],[HXw,WYa,WZ1]],'cream',-0.1,0,[1,0,0]);
      fo([[-HXw,FYt,WZ1],[HXw,FYt,WZ1],[HXw,FYb,WZ0],[-HXw,FYb,WZ0]],'cream',0.2,0,[0,1,0.17]);
      pY(F,-1,WYa,-HXw,D.x0,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x1,HXw,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x0,D.x1,D.z1,WZ1,'cream',-0.3);
      pY(F,-1,WYa,D.x0,D.x1,WZ0,D.sillZ,'cream',-0.3);
      for(const [xa,xb,za,zb] of [[D.x0-0.06,D.x0,D.sillZ,D.z1+0.06],[D.x1,D.x1+0.06,D.sillZ,D.z1+0.06],[D.x0,D.x1,D.z1,D.z1+0.06],[D.x0,D.x1,D.sillZ,D.z0]])
        pY(F,-1,WYa-0.012,xa,xb,za,zb,'steel',-0.4,0.03);
      const ry=(WZ1-WZ0), rz=(FYb-FYt), rn=Math.hypot(ry,rz), nY=ry/rn, nZ=rz/rn;
      for(const [xa,xb] of W_FRONT)                                                                          // the three-pane windscreen
        glaze((pr)=>((x,z)=>[x, yFront(z)+nY*pr, z+nZ*pr]), [0,nY,nZ], xa,xb, GZ0,GZ1, 0.3, 0.07);
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE)                                                 // three windows a side
        glaze((pr)=>((y,z)=>[side*(HXw+pr),y,z]), [side,0,0], ya,yb, GZ0,GZ1, -0.3);
      for(const [xa,xb] of W_AFT) glaze((pr)=>((x,z)=>[x,WYa-pr,z]), [0,-1,0], xa,xb, GZ0,GZ1, -0.5);        // two windows aft
      // sidelights on their screens: red to port, green to starboard (no green ramp: the glass's)
      for(const side of [-1,1]){ const y=W_SIDE[1][0]+0.40;
        boxF([side*(HXw+0.16),y,GZ1+0.12],[0.14,0.26,0.02],'iron',0.3); pX(F,side,side*(HXw+0.04),y-0.26,y+0.26,GZ1+0.12,GZ1+0.38,'iron',0.6,0.03);
        boxF([side*(HXw+0.16),y,GZ1+0.22],[0.08,0.09,0.08],side<0?'safe':'glas',side<0?0.6:1.5); }
    })();
    // ---- the wheelhouse top (level top): a visor forward; the fire monitor, the searchlight, the radar, the horn -----
    TAG('top','roof');
    { const x=HXw+0.14, ya=WYa-0.14, yf=FYt+0.42;
      pZ(F,1,ROOFZ,-x,x,ya,yf,'deck',0.6);
      pY(F,-1,ya,-x,x,WZ1-0.12,ROOFZ,'cream',0.3); pY(F,1,yf,-x,x,WZ1-0.12,ROOFZ,'cream',0.6);
      pX(F,-1,-x,ya,yf,WZ1-0.12,ROOFZ,'cream',0.3); pX(F,1,x,ya,yf,WZ1-0.12,ROOFZ,'cream',0.3);
      }   // (no underside)
    TAG('top','fit');
    { const z=ROOFZ, Mo=MONITOR;
      // the fire monitor: a pedestal, the barrel raised and trained ahead, its hand wheel
      cylF([Mo.x,Mo.y,z],[Mo.x,Mo.y,Mo.z-0.10],0.09,8,'safe',-0.2,0,0);
      boxF([Mo.x,Mo.y,Mo.z],[0.13,0.13,0.12],'safe',0.4);
      tubeF([Mo.x,Mo.y,Mo.z+0.04],[Mo.x,Mo.y+0.80,Mo.z+0.44],0.075,'safe',0.8);
      cylF([Mo.x,Mo.y+0.78,Mo.z+0.43],[Mo.x,Mo.y+0.90,Mo.z+0.49],0.10,6,'iron',0.4,0,2);
      // the searchlight to starboard, the radar's scanner on its pedestal amidships, the horn
      cylF([0.80,Mo.y,z],[0.80,Mo.y,z+0.55],0.05,6,'steel',0,0,0);
      cylF([0.80,Mo.y-0.20,z+0.72],[0.80,Mo.y+0.22,z+0.72],0.17,8,'iron',0.3,0,2,null,1.8);
      cylF([0,Mo.y-0.35,z],[0,Mo.y-0.35,z+0.42],0.12,6,'steel',0,0,1);
      boxF([0,Mo.y-0.35,z+0.50],[0.72,0.09,0.07],'cream',0.6);
      cylF([-0.30,WYa+0.45,z+0.16],[-0.30,WYa+0.95,z+0.16],0.07,6,'steel',0.1,0,1,0.13); }

    // ================= THE FO'C'SLE HEAD (level foredeck) ====================================================
    TAG('foredeck','floor');
    for(let i=0;i+1<FD.length;i++){ const A=FD[i], B=FD[i+1];
      fo([[-A.half,A.y,A.z],[A.half,A.y,A.z],[B.half,B.y,B.z],[-B.half,B.y,B.z]],'deck',-0.35,0,[0,0,1]); }
    TAG('foredeck','fit',{ deck:'trim' });
    (function(){ const zAt=(y)=>fdAt(y).z;
      // the windlass: a bed, the gearbox, a warping drum either side, the cable running to the stem
      { const y=WINDLASS_Y, z=zAt(y);
        boxF([0,y,z+0.05],[0.80,0.38,0.05],'iron',0.2,-0.02); boxF([0,y,z+0.38],[0.30,0.30,0.28],'buff',0.3);
        for(const s of [-1,1]){ cylF([s*0.30,y,z+0.42],[s*0.74,y,z+0.42],0.24,8,'steel',-0.2,0,2,null,0.5);
          cylF([s*0.74,y,z+0.42],[s*0.80,y,z+0.42],0.31,8,'iron',0.2,0,2,null,0.6); }
        tubeF([0.30,y+0.34,z+0.30],[0.26,9.30,zAt(9.30)+0.06],0.05,'iron',0.3); }
      for(const s of [-1,1]) bollard(s*BOWBOLL.x,BOWBOLL.y,zAt(BOWBOLL.y),0.50);
      // the stem fairlead: a roller between two cheeks
      { const B=BOW_LEAD; boxF([B.x,B.y,B.z-0.05],[0.22,0.12,0.06],'steel',0.3); for(const s of [-1,1]) boxF([s*0.27,B.y,B.z+0.03],[0.05,0.12,0.13],'iron',0.4); }
      // rails round the fo'c'sle head, from the break to the stem
      for(const s of [-1,1]){ const P=[]; for(let i=0;i<FD.length;i+=3){ const A=FD[i]; if(A.half<0.40) break; P.push([s*(A.half-0.10),A.y+(i?0:0.04),A.z]); }
        rail(P,0.95,'steel'); }
    })();
    TAG();
  })();

  // ================= THE PARTS THAT MOVE =================================================================
  const r3=(v)=>Math.round(v*1000)/1000;
  // ---- the tow line (tag 2; state tow 0..1): 0 wound on the winch's drum; 1 run off the drum, aft over the towing
  //      bow, through the stern lead and streamed astern to the water
  function towFaces(t, out){
    const from=out.length, push=(a)=>{ for(const f of a) out.push(f); }, Wn=WINCH, rad=lerp(Wn.r0,Wn.r1,t);
    push(cyl([-Wn.hx+0.05,Wn.y,Wn.z],[Wn.hx-0.05,Wn.y,Wn.z],rad,10,'rope',-0.2,0,2,null,0.3));                    // the line on the drum
    if(t>0.02){
      const A=[0,Wn.y-rad*0.7,Wn.z+rad*0.7], B=[0,ARCH.y,ARCH.z+0.13], C=[STERN_LEAD.x,STERN_LEAD.y,STERN_LEAD.z+0.08];
      const E=[lerp(C[0],TOW_END.x,t), lerp(C[1],TOW_END.y,t), lerp(C[2],TOW_END.z,t)];
      push(tube(A,B,0.045,'rope',0.3)); push(tube(B,C,0.045,'rope',0.3)); push(tube(C,E,0.045,'rope',0.1));
    }
    stampTags(out, from, out.length, 'main_deck', 'fit');
    for(let i=from;i<out.length;i++) out[i].tag=2;
  }
  // ---- the towing hook (tag 3; state hook -1..1): it swings on its post, -1 to port, 0 dead aft, +1 to starboard
  function hookFaces(sw, out){
    const from=out.length, a=(sw||0)*HOOK.swing*DEG, d=[Math.sin(a),-Math.cos(a),0], c=[0,HOOK.y,HOOK.z], n=[d[1],-d[0],0];
    const at=(r,dz)=>[c[0]+d[0]*r, c[1]+d[1]*r, c[2]+(dz||0)];
    for(const f of tube(at(0,0.02),at(HOOK.arm,0.02),0.13,'steel',0.4)) out.push(f);                              // the arm
    for(const f of cyl(at(-0.02,-0.10),at(-0.02,0.18),0.27,8,'iron',0.2,0,2,null,0.9)) out.push(f);               // the swivel on the post's head
    for(const f of tube(at(HOOK.arm,0.02),at(HOOK.arm+0.34,0.34),0.11,'steel',0.9)) out.push(f);                 // the hook's bill, turned up
    for(const f of tube([at(HOOK.arm,0.02)[0]+n[0]*0.22,at(HOOK.arm,0.02)[1]+n[1]*0.22,c[2]+0.02],[at(HOOK.arm,0.02)[0]-n[0]*0.22,at(HOOK.arm,0.02)[1]-n[1]*0.22,c[2]+0.02],0.10,'steel',0.5)) out.push(f);
    stampTags(out, from, out.length, 'main_deck', 'fit');
    for(let i=from;i<out.length;i++) out[i].tag=3;
  }
  // ---- the leaves: weather-tight doors, hinged on a jamb, swinging aft ----------------------------------------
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
    return { tow:clamp01(+o.tow||0), hook:Math.max(-1,Math.min(1,+o.hook||0)), door:clamp01(+(o.doorOpen!=null?o.doorOpen:o.door)||0) };
  }
  const _asm=new Map();
  function assemble(s){
    const key=[r3(s.tow),r3(s.hook)].join('|');
    if(_asm.has(key)) return _asm.get(key);
    const dyn=[], SH=[];
    towFaces(s.tow, dyn);
    hookFaces(s.hook, dyn);
    // cast shade along the key: the boat deck's and the wheelhouse top's on the deck round the house
    { const x=HXl+0.08, clip=[-4.0,4.0,-L/2,BRK];
      SH.push({ v:[[-x,HYa-0.08,WZ0],[x,HYa-0.08,WZ0],[x,HYf+0.08,WZ0],[-x,HYf+0.08,WZ0]], z0:DECK, steps:1, near:0.30, clip });
      const xr=HXw+0.10;
      SH.push({ v:[[-xr,WYa,ROOFZ],[xr,WYa,ROOFZ],[xr,FYt+0.42,ROOFZ],[-xr,FYt+0.42,ROOFZ]], z0:DECK, steps:1, near:0.30, clip }); }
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
  // layers: painted WITH the hull, then masked to their own pixels (2 the tow line, 3 the towing hook)
  function layer(tagN){ return function(dir, opts){
    opts=norm(opts);
    const s=stateOf(opts), A=assemble(s);
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir, onlyTag:tagN, tidy:false}), true));
  }; }
  const renderTowLine=layer(2), renderHook=layer(3);

  // ---- screen anchors (cell pixels at a heading; pass the hull's rock pose in opts) --------------------------
  const _scr=(dir,opts,pts)=>{ const B=camBasis(Object.assign({}, norm(opts), {dir})); return pts.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return { x:p.sx, y:p.sy }; }); };
  function helmSeat(dir, opts){ return _scr(dir,opts,[HELM])[0]; }
  // nav lights: sidelights on the wheelhouse's sides, the stern light on the taffrail, the masthead light, the towing lights under it
  const NAV = { port:{ x:-(HXw+0.16), y:W_SIDE[1][0]+0.40, z:GZ1+0.22 }, star:{ x:HXw+0.16, y:W_SIDE[1][0]+0.40, z:GZ1+0.22 }, stern:{ x:0, y:-L/2+0.10, z:sheerU(0)+0.30 },
                mast:{ x:0, y:MAST.y-0.10, z:MAST.zt+0.08 }, towing:{ x:0, y:MAST.y+0.05, z:MAST.tree+0.85 } };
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
  // THE ROOMS: three and the head, in one dir-free mesh (interiorFaces), hers: laid out for this house. Every
  // face is turned to the side it is seen from, tagged with its level, it:true.
  //   house   the mess and the galley, behind the towing-deck door: a lobby between two oilskin lockers; the stair up
  //           to the wheelhouse to port, the stair down to the crew's cabin to starboard; forward of them the range
  //           and its counters, the mess table and its settee
  //   bridge  the wheelhouse: the console across the front, the wheel and the helm chair on the centreline, the
  //           chart table to starboard, the stair's well to port, the door aft to starboard
  //   below   the crew's cabin under the house: four berths athwartships down the port side, heads outboard; the
  //           head, a room in the starboard after corner behind an open doorway
  // ==================================================================================================
  const RM_RAMPS = {                                       // the fleet's room ramps (sideDraggerIsoRig.js), value for value
    join:   ['#2e2016','#4a3423','#6a4c30','#8a6840','#a98656','#c4a474'],     // varnished joinery
    lino:   ['#22302c','#30423c','#42574f','#577067','#6f887e'],               // green deck lino
    linen:  ['#7f7c72','#a09c90','#bfbbad','#d9d5c6','#eeebe0'],               // sheets, pillows, charts
    blanket:['#3f1a1c','#5e2626','#7f3430','#9c4a3e','#b96a58'],               // grey-red wool blankets, cushions
    stone:  ['#33373a','#4d5356','#6b7275','#8d9496','#b0b6b7'],               // galley tops, the stove's plate
    cavity: ['#07090a','#0d1012','#14181b','#1b2024'],                         // wells, kneeholes
  };
  const RM_MATS = ['rm_join','rm_lino','rm_linen','rm_blanket','rm_stone','rm_cavity'];
  const _rmMats = { rm_join:{ ramp:RM_RAMPS.join, off:0, dith:0 },       rm_lino:{ ramp:RM_RAMPS.lino, off:0, dith:0 },
                    rm_linen:{ ramp:RM_RAMPS.linen, off:0, dith:0 },     rm_blanket:{ ramp:RM_RAMPS.blanket, off:0, dith:0 },
                    rm_stone:{ ramp:RM_RAMPS.stone, off:0, dith:0 },     rm_cavity:{ ramp:RM_RAMPS.cavity, off:0, dith:0 } };
  const RM_WT = 0.08;                                     // lining thickness: the rooms stand this far inside the plating
  const HS = { x:HXl-RM_WT, y0:+(HYa+RM_WT).toFixed(3), y1:+(HYf-RM_WT).toFixed(3), z0:HS_F, zt:+(HZ1l-0.06).toFixed(2) };
  const BR = { x:xwz(BR_F)-RM_WT, xAt:(z)=>xwz(z)-RM_WT, y0:+(WYa+RM_WT).toFixed(3), z0:BR_F, zt:+(WZ1-0.06).toFixed(2), yF:(z)=>yFront(z)-RM_WT, sill:BR_F+0.85 };
  const BW = { x:BL.hx, y0:BL.y0, y1:BL.y1, z0:BL.sole, zt:BL.ceil };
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
  let _room=null, _wheel=null;
  function buildRooms(){
    const all=[], put=(arr,lv,ro)=>{ stampTags(arr,0,arr.length,lv,ro,null,true); for(const f of arr){ if(f.db==null) f.db=0; all.push(f); } };
    const disc=(o,c,r,nrm,mat,b,db)=>faceO(o,ngon(8,r,(a,b2)=>nrm[2]?[c[0]+a,c[1]+b2,c[2]]:nrm[0]?[c[0],c[1]+a,c[2]+b2]:[c[0]+a,c[1],c[2]+b2]),mat,b,db,nrm);

    // ---------------- house: the mess and the galley -------------------------------------------------------
    (function(){ const R=HS, D=DOOR, fl=[], wl=[], ft=[], z0=R.z0, zt=R.zt, zd=z0+1.0, U=ST_UP, Dn=ST_DN, Gy=GALLEY, Tb=MESS;
      // the sole, cut round the well to starboard
      pZ(fl,1,z0,-R.x,Dn.x0,R.y0,R.y1,'rm_lino',0); pZ(fl,1,z0,Dn.x0,Dn.x1,R.y0,Dn.y0,'rm_lino',0);
      pZ(fl,1,z0,Dn.x0,Dn.x1,Dn.y1,R.y1,'rm_lino',0); pZ(fl,1,z0,Dn.x1,R.x,R.y0,R.y1,'rm_lino',0);
      wallX(wl,1,-R.x,R.y0,R.y1,z0,zt,zd); wallX(wl,-1,R.x,R.y0,R.y1,z0,zt,zd); wallY(wl,-1,R.y1,-R.x,R.x,z0,zt,zd);
      wallY(wl,1,R.y0,-R.x,D.x0,z0,zt,zd); wallY(wl,1,R.y0,D.x1,R.x,z0,zt,zd); wallY(wl,1,R.y0,D.x0,D.x1,D.z1,zt,zd);
      for(const side of [-1,1]) for(const y of HPORT_Y){                                                      // the ports, from inside
        disc(wl,[side*(R.x-0.006),y,HPORT_Z],HPORT_R+0.06,[-side,0,0],'steel',-0.2,0.01);
        disc(wl,[side*(R.x-0.012),y,HPORT_Z],HPORT_R-0.02,[-side,0,0],'glas',1.2,0.02); }
      // the well and the stair down to the crew's cabin (its upper treads; the lower ones are the cabin's)
      const zw=DECK-1.05;
      pZ(ft,1,zw,Dn.x0,Dn.x1,Dn.y0,Dn.y1,'rm_cavity',-0.5);
      pY(ft,1,Dn.y0,Dn.x0,Dn.x1,zw,z0,'rm_cavity',0.4); pY(ft,-1,Dn.y1,Dn.x0,Dn.x1,zw,z0,'rm_cavity',0.2);
      pX(ft,1,Dn.x0,Dn.y0,Dn.y1,zw,z0,'rm_cavity',0.6); pX(ft,-1,Dn.x1,Dn.y0,Dn.y1,zw,z0,'rm_cavity',0.1);
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,Dn.z1,Dn.n,zw+0.2,Dn.z0,null);
      rbox(ft,Dn.x0-0.06,Dn.x0,Dn.y0,Dn.y1+0.30,z0,z0+0.95,'rm_join',0.5,0.1);                                 // the well's screen, inboard and forward
      rbox(ft,Dn.x0-0.06,Dn.x1,Dn.y1+0.24,Dn.y1+0.30,z0,z0+0.95,'rm_join',0.5,0.1);
      rbox(ft,Dn.x1,R.x,Dn.y0,Dn.y1+0.30,z0,z0+0.95,'rm_join',0.5,0.1);                                        // the boot locker outboard of it
      pZ(ft,1,z0+0.956,Dn.x1+0.08,R.x-0.06,Dn.y0+0.20,Dn.y0+0.90,'rm_linen',0.3);
      // the stair up to the wheelhouse, to port; a locker between it and the side
      rmStair(ft,U.x0,U.x1,U.y0,U.z0,U.y1,BR_F,U.n,U.z0,WZ0,U.x1-0.02);
      faceO(ft,[[U.x1,U.y0+0.16,z0],[U.x1,U.y1,z0],[U.x1,U.y1,BR_F-0.24]],'rm_join',-0.4,0,[1,0,0]);            // the stringer, panelled in under the flight
      pY(ft,1,U.y1,U.x0,U.x1,z0,zt,'rm_join',-0.2);
      rbox(ft,-R.x,U.x0,U.y0,U.y1,z0,z0+0.95,'rm_join',0.5,0.1);
      // the oilskin lockers in the after corners: the gear hanging in the starboard one
      rbox(ft,-R.x,-1.30,R.y0,-0.80,z0,z0+1.90,'cream',0.3,-0.1);
      pX(ft,1,-1.296,-1.18,-1.12,z0+0.10,z0+1.85,'cream',-1.6);
      rbox(ft,1.30,R.x,R.y0,-0.80,z0,z0+1.90,'cream',0.3,-0.1);
      pX(ft,-1,1.296,R.y0+0.08,-0.88,z0+0.12,z0+1.85,'rm_cavity',0.6);
      for(const [y,m] of [[-1.30,'safe'],[-1.04,'buff']]) pX(ft,-1,1.29,y-0.10,y+0.10,z0+0.55,z0+1.70,m,-0.3);
      // the mess: a settee down the starboard side and across the forward wall, the table in its corner
      const zs=z0+0.45;
      rbox(ft,Tb.sx,R.x,Tb.y0-0.25,R.y1,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,Tb.sx+0.04,R.x-0.04,Tb.y0-0.21,Tb.sy,'rm_blanket',0.3);
      rbox(ft,0.45,Tb.sx,Tb.sy,R.y1,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,0.49,R.x-0.04,Tb.sy+0.04,R.y1-0.04,'rm_blanket',0.3);
      pX(ft,-1,R.x-0.04,Tb.y0-0.21,R.y1-0.04,zs,zs+0.44,'rm_blanket',-0.3); pY(ft,-1,R.y1-0.04,0.49,R.x-0.04,zs,zs+0.44,'rm_blanket',-0.5);
      rbox(ft,Tb.x0,Tb.x1,Tb.y0,Tb.y1,z0+0.70,z0+0.76,'rm_join',0.9,0.2);
      rbox(ft,(Tb.x0+Tb.x1)/2-0.07,(Tb.x0+Tb.x1)/2+0.07,(Tb.y0+Tb.y1)/2-0.07,(Tb.y0+Tb.y1)/2+0.07,z0,z0+0.70,'steel',0,-0.2);
      for(const [x,y,m] of [[Tb.x0+0.16,Tb.y0+0.18,'cream'],[Tb.x1-0.18,Tb.y1-0.20,'safe']]) rbox(ft,x-0.06,x+0.06,y-0.06,y+0.06,z0+0.76,z0+0.88,m,0.6,0);   // mugs
      pZ(ft,1,z0+0.766,Tb.x0+0.26,Tb.x0+0.62,Tb.y0+0.36,Tb.y0+0.62,'rm_linen',0.3);                              // the tide tables, left open
      // the galley: the range on the forward wall, counters either side of it and down the port side to the stair
      rbox(ft,Gy.r0,Gy.r1,Gy.y,R.y1,z0,z0+0.90,'iron',0.6,0.4);
      pZ(ft,1,z0+0.905,Gy.r0+0.05,Gy.r1-0.05,Gy.y+0.05,R.y1-0.04,'rm_stone',-0.2);
      for(const x of [Gy.r0+0.24,Gy.r1-0.24]) disc(ft,[x,Gy.y+0.28,z0+0.91],0.12,[0,0,1],'iron',-0.3,0.01);
      rbox(ft,Gy.r0+0.16,Gy.r0+0.34,Gy.y+0.19,Gy.y+0.37,z0+0.91,z0+1.09,'steel',0.9,0.2);                      // the kettle
      rbox(ft,Gy.r1-0.20,Gy.r1-0.06,R.y1-0.16,R.y1-0.02,z0+0.90,zt,'iron',0,0.3);                              // the flue
      pY(ft,-1,Gy.y-0.004,Gy.r0+0.10,Gy.r1-0.10,z0+0.22,z0+0.62,'rm_cavity',0.8);                              // the oven door
      rbox(ft,-R.x,Gy.r0,Gy.y,R.y1,z0,z0+0.92,'rm_join',0,0); pZ(ft,1,z0+0.925,-R.x,Gy.r0,Gy.y,R.y1,'rm_stone',0.5);
      rbox(ft,Gy.r1,Gy.x1,Gy.y,R.y1,z0,z0+0.92,'rm_join',0,0); pZ(ft,1,z0+0.925,Gy.r1,Gy.x1,Gy.y,R.y1,'rm_stone',0.5);
      rbox(ft,-R.x,Gy.sx,Gy.sy,Gy.y,z0,z0+0.92,'rm_join',0,0); pZ(ft,1,z0+0.925,-R.x,Gy.sx,Gy.sy,Gy.y,'rm_stone',0.5);
      pZ(ft,1,z0+0.93,-R.x+0.10,Gy.sx-0.08,Gy.sy+0.20,Gy.sy+0.72,'steel',-0.8); pZ(ft,1,z0+0.932,-R.x+0.15,Gy.sx-0.13,Gy.sy+0.25,Gy.sy+0.67,'iron',0.6);   // the sink
      rtube(ft,[-R.x+0.07,Gy.sy+0.46,z0+0.93],[-R.x+0.18,Gy.sy+0.46,z0+1.16],0.03,'steel',0.4);
      pY(ft,-1,R.y1-0.32,-R.x,Gy.r0-0.10,z0+1.62,zt,'rm_join',-0.2); pZ(ft,-1,z0+1.62,-R.x,Gy.r0-0.10,R.y1-0.32,R.y1,'rm_join',-1.2);   // the lockers over the counter
      // on the aft wall: the clock, the extinguisher by the door
      disc(ft,[-0.90,R.y0+0.012,z0+1.70],0.15,[0,1,0],'steel',0.6,0.02); disc(ft,[-0.90,R.y0+0.016,z0+1.70],0.10,[0,1,0],'rm_linen',0.6,0.03);
      rbox(ft,0.66,0.84,R.y0,R.y0+0.16,z0+0.95,z0+1.47,'safe',0.6,0.2);
      put(fl,'house','floor'); put(wl,'house','lining'); put(ft,'house','fit');
    })();

    // ---------------- bridge: the wheelhouse -----------------------------------------------------------------
    (function(){ const R=BR, D=WDOOR, fl=[], wl=[], ft=[], wh=[], z0=R.z0, zt=R.zt, zs=R.sill, U=ST_UP, yf0=R.yF(z0), C=CHART;
      pZ(fl,1,z0,-R.x,U.x0,R.y0,yf0,'rm_lino',0.1); pZ(fl,1,z0,U.x0,U.x1,R.y0,U.y0,'rm_lino',0.1);
      pZ(fl,1,z0,U.x0,U.x1,U.y1,yf0,'rm_lino',0.1); pZ(fl,1,z0,U.x1,R.x,R.y0,yf0,'rm_lino',0.1);
      // the walls: joinery to the sill, painted over it; plumb sides, the front raking aft with the glass
      for(const [za,zb,m,b] of [[z0,zs,'rm_join',-0.2],[zs,zt,'cream',0]]){
        for(const side of [-1,1]) faceO(wl,[[side*R.x,R.y0,za],[side*R.x,R.yF(za),za],[side*R.x,R.yF(zb),zb],[side*R.x,R.y0,zb]],m,b,0,[-side,0,0]);
        faceO(wl,[[-R.x,R.yF(za),za],[R.x,R.yF(za),za],[R.x,R.yF(zb),zb],[-R.x,R.yF(zb),zb]],m,b-0.1,0,[0,-1,-0.1]);
        pY(wl,1,R.y0,-R.x,D.x0,za,zb,m,b-0.1); pY(wl,1,R.y0,D.x1,R.x,za,zb,m,b-0.1); }
      pY(wl,1,R.y0,D.x0,D.x1,D.z1,zt,'cream',-0.1);
      // the glass, from inside
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE) pX(wl,-side,side*(R.x-0.012),ya,yb,GZ0,GZ1,'glas',1.4,0.02);
      for(const [xa,xb] of W_FRONT)
        faceO(wl,[[xa,R.yF(GZ0)-0.012,GZ0],[xb,R.yF(GZ0)-0.012,GZ0],[xb,R.yF(GZ1)-0.012,GZ1],[xa,R.yF(GZ1)-0.012,GZ1]],'glas',1.6,0.02,[0,-1,-0.1]);
      for(const [xa,xb] of W_AFT) pY(wl,1,R.y0+0.012,xa,xb,GZ0,GZ1,'glas',1.0,0.02);
      // the stair well from the mess: its top treads, a rail along its inboard side and across its after end
      const zw=z0-1.45;
      pZ(ft,1,zw,U.x0,U.x1,U.y0,U.y1,'rm_cavity',-0.5);
      pY(ft,1,U.y0,U.x0,U.x1,zw,z0,'rm_cavity',0.4); pX(ft,1,U.x0,U.y0,U.y1,zw,z0,'rm_cavity',0.6); pX(ft,-1,U.x1,U.y0,U.y1,zw,z0,'rm_cavity',0.1);
      rmStair(ft,U.x0+0.03,U.x1-0.03,U.y0,U.z0,U.y1,z0,U.n,zw+0.15,z0,null);
      for(const [A,B] of [[[U.x1,U.y0,z0],[U.x1,U.y1-0.05,z0]],[[U.x0,U.y0,z0],[U.x1,U.y0,z0]]]){
        rtube(ft,[A[0],A[1],z0+0.95],[B[0],B[1],z0+0.95],0.035,'steel',0.3);
        rtube(ft,A,[A[0],A[1],z0+0.95],0.03,'steel',-0.1); rtube(ft,B,[B[0],B[1],z0+0.95],0.03,'steel',-0.1); }
      // the console across the front: the helmsman's bay amidships with his knees under it, the radar to port of
      // him, the engine controls and the winch's to starboard. It stands plumb; the glass rakes aft over its top
      const zc=z0+0.95, yc=CONSOLE_Y, yb=R.yF(zc)-0.02, hx=WHEEL_HUB.x;
      rbox(ft,-R.x+0.04,hx-0.36,yc,yb,z0,zc,'rm_join',0.2,0); rbox(ft,hx+0.36,R.x-0.04,yc,yb,z0,zc,'rm_join',0.2,0);
      rbox(ft,hx-0.36,hx+0.36,yc+0.14,yb,z0,zc,'rm_join',0.2,0); pY(ft,-1,yc+0.138,hx-0.32,hx+0.32,z0+0.04,z0+0.62,'rm_cavity',0.6);
      pZ(ft,1,zc+0.004,-R.x+0.06,R.x-0.06,yc+0.16,yb-0.01,'iron',0.9);                                          // the instrument top
      rbox(ft,-1.40,-0.76,yc+0.18,yc+0.44,zc,zc+0.32,'iron',0.6,0.5); pY(ft,-1,yc+0.176,-1.34,-0.82,zc+0.05,zc+0.28,'glas',2.2,0.01);   // the radar
      rbox(ft,-0.62,-0.30,yc+0.20,yc+0.42,zc,zc+0.20,'iron',0.6,0.5); pY(ft,-1,yc+0.196,-0.58,-0.34,zc+0.04,zc+0.17,'glas',1.2,0.01);   // the sounder
      for(const f of cyl([hx,yc+0.34,zc],[hx,yc+0.34,zc+0.15],0.11,8,'steel',0.2,0,1,0.08,1.2)) ft.push(f);     // the compass
      rbox(ft,0.66,1.00,yc+0.20,yc+0.42,zc,zc+0.08,'steel',0.4,0);                                              // the engine levers
      for(const x of [0.75,0.91]){ rtube(ft,[x,yc+0.31,zc+0.08],[x,yc+0.22,zc+0.28],0.025,'steel',0.3); rbox(ft,x-0.04,x+0.04,yc+0.17,yc+0.25,zc+0.25,zc+0.33,'safe',0.6,0); }
      rbox(ft,1.12,1.66,yc+0.20,yc+0.44,zc,zc+0.16,'iron',0.6,0.5); pZ(ft,1,zc+0.164,1.18,1.60,yc+0.25,yc+0.39,'buff',0.2);   // the winch's and the hook's controls
      rmWheel(wh);
      // the helm chair on its pedestal
      const hs=HELM;
      rbox(ft,hs.x-0.06,hs.x+0.06,hs.y-0.02,hs.y+0.10,z0,hs.z-0.08,'steel',0,-0.2);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.22,hs.y+0.22,hs.z-0.09,hs.z,'rm_blanket',0.5,0);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.30,hs.y-0.22,hs.z-0.09,hs.z+0.55,'rm_blanket',0.5,0.2);
      // the chart table on the starboard side: the chart, its lamp, drawers under
      rbox(ft,C.x0,R.x,C.y0,C.y1,z0,zc,'rm_join',0.5,0);
      pZ(ft,1,zc+0.004,C.x0+0.05,R.x-0.05,C.y0+0.06,C.y1-0.06,'rm_linen',0.4); pZ(ft,1,zc+0.008,C.x0+0.10,C.x0+0.30,C.y0+0.14,C.y1-0.14,'glas',2.2);
      for(const z of [0.32,0.62]) pX(ft,-1,C.x0-0.004,C.y0+0.05,C.y1-0.05,z0+z-0.02,z0+z+0.02,'rm_join',-1.6);
      // on the aft wall, between the well's rail and the door: the radio, the flag locker under it
      rbox(ft,-0.70,-0.06,R.y0,R.y0+0.18,z0+1.02,z0+1.36,'iron',0.6,0.4); pY(ft,1,R.y0+0.184,-0.64,-0.12,z0+1.07,z0+1.31,'steel',-0.4,0.01);
      rbox(ft,-0.70,0.56,R.y0,R.y0+0.26,z0,z0+0.60,'rm_join',0.5,0.1);
      rbox(ft,0.66,0.82,R.y0,R.y0+0.14,z0+0.20,z0+0.72,'safe',0.6,0.2);
      put(fl,'bridge','floor'); put(wl,'bridge','lining'); put(ft,'bridge','fit'); put(wh,'bridge','fit'); _wheel=wh;
    })();

    // ---------------- below: the crew's cabin and the head -------------------------------------------------------
    (function(){ const R=BW, fl=[], wl=[], ft=[], z0=R.z0, zt=R.zt, zd=z0+0.90, Dn=ST_DN, Hd=HEAD;
      pZ(fl,1,z0,-R.x,R.x,R.y0,R.y1,'rm_lino',-0.2);
      pZ(fl,1,z0+0.004,Hd.x0+Hd.wt,R.x,R.y0,Hd.y1-Hd.wt,'rm_stone',-0.3);                                       // the head's tiled sole
      wallX(wl,1,-R.x,R.y0,R.y1,z0,zt,zd); wallX(wl,-1,R.x,R.y0,R.y1,z0,zt,zd); wallY(wl,1,R.y0,-R.x,R.x,z0,zt,zd); wallY(wl,-1,R.y1,-R.x,R.x,z0,zt,zd);
      // four berths athwartships down the port side, heads outboard: a joinery box, a mattress, a pillow, a blanket
      // turned down, a bunk board on its forward side
      for(const B of BERTHS){ const x0=B.x0, x1=B.x1, y0=B.y0, y1=B.y1, zb=B.top-0.10;
        rbox(ft,x0,x1,y0,y1,z0,zb,'rm_join',0,-0.1);
        rbox(ft,x0+0.03,x1-0.03,y0+0.03,y1-0.03,zb,B.top,'rm_linen',0.3,-0.4);
        rbox(ft,x0+0.10,x0+0.50,y0+0.12,y1-0.12,B.top,B.top+0.06,'rm_linen',1.0,-0.2);                          // the pillow
        pZ(ft,1,B.top+0.012,x0+0.76,x1-0.05,y0+0.05,y1-0.05,'rm_blanket',0.3);
        rbox(ft,x0,x1-0.34,y1,y1+0.05,zb,B.top+0.18,'rm_join',0.6,0.2);                                         // the bunk board
      }
      // lockers across the forward end of the berths' side; the cabin's table and a bench before the stair's foot
      rbox(ft,-R.x,BERTHS[0].x1,BERTHS[3].y1+0.12,R.y1,z0,zt-0.02,'cream',0.3,-0.1);
      for(const x of [-1.70,-1.05]) pY(ft,-1,BERTHS[3].y1+0.116,x-0.025,x+0.025,z0+0.10,zt-0.10,'cream',-1.6);
      // the stair from the mess: every tread, the handrail inboard
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,z0,Dn.n,z0,Dn.z0,Dn.x0+0.02);
      faceO(ft,[[Dn.x0,Dn.y0,DECK-0.04],[Dn.x0,Dn.y1-0.20,z0],[Dn.x0,Dn.y0,z0]],'rm_join',-0.4,0,[-1,0,0]);
      // on the starboard side forward of the stair: a shelf of books, sea boots under it
      pX(ft,-1,R.x-0.004,Dn.y1+0.35,Dn.y1+1.05,z0+1.00,z0+1.32,'rm_join',0.4,0.02); pX(ft,-1,R.x-0.008,Dn.y1+0.43,Dn.y1+0.97,z0+1.06,z0+1.27,'rm_linen',0.2,0.03);
      rbox(ft,R.x-0.34,R.x-0.04,Dn.y1+0.45,Dn.y1+0.95,z0,z0+0.34,'iron',0.4,0.2);
      // the head, in the starboard after corner: partitions to shoulder height (drawn cut down, so the room is seen
      // into), a doorway in the port one; the pan against the side aft, the basin and its mirror forward, a towel
      rbox(ft,Hd.x0,Hd.x0+Hd.wt,R.y0,Hd.d0,z0,z0+Hd.h,'cream',0.3,-0.1); rbox(ft,Hd.x0,Hd.x0+Hd.wt,Hd.d1,Hd.y1,z0,z0+Hd.h,'cream',0.3,-0.1);
      rbox(ft,Hd.x0,R.x,Hd.y1-Hd.wt,Hd.y1,z0,z0+Hd.h,'cream',0.3,-0.1);
      rbox(ft,Hd.wcX,R.x-0.04,R.y0+0.06,R.y0+0.56,z0,z0+0.42,'rm_linen',0.6,-0.2);                               // the pan
      rbox(ft,R.x-0.20,R.x-0.02,R.y0+0.06,R.y0+0.56,z0+0.42,z0+0.86,'rm_linen',0.3,-0.4);                         // its cistern
      rbox(ft,R.x-0.42,R.x-0.02,Hd.y1-0.62,Hd.y1-0.10,z0+0.72,z0+0.88,'rm_linen',0.8,-0.2);                       // the basin
      pZ(ft,1,z0+0.884,R.x-0.36,R.x-0.10,Hd.y1-0.54,Hd.y1-0.18,'steel',-0.6);
      rbox(ft,R.x-0.26,R.x-0.10,Hd.y1-0.44,Hd.y1-0.28,z0,z0+0.72,'steel',0,-0.2);
      pX(ft,-1,R.x-0.008,Hd.y1-0.58,Hd.y1-0.14,z0+1.10,z0+1.56,'glas',2.0,0.03);                                  // the mirror
      pX(ft,-1,R.x-0.008,R.y0+0.72,R.y0+1.00,z0+0.80,z0+1.36,'rm_blanket',0.4,0.03);                              // the towel
      put(fl,'below','floor'); put(wl,'below','lining'); put(ft,'below','fit');
    })();
    return all;
  }
  // the berths: lower and only, athwartships down the port side; x0 is the head (outboard, to port)
  const BERTHS = ['berth_aft','berth_mid_aft','berth_mid_fwd','berth_fwd'].map((id,i)=>{ const y0=+(BL.y0+0.03+i*0.92).toFixed(2);
    return { id, x0:+(-BL.hx+0.03).toFixed(2), x1:-0.10, y0, y1:+(y0+0.82).toFixed(2), top:BL.sole+0.55 }; });
  function interiorFaces(){ if(!_room) _room=buildRooms(); return _room; }

  // ---- the new layout's reads ----------------------------------------------------------------------------
  function faceList(state){ const o=state && typeof state==='object' ? state : {}; return assemble(stateOf(o)).F; }
  const PART_TAGS = { tow_line:2, hook:3 };
  function partFaces(id, state){
    if(id==='door' || id==='doors') return doorFaces(state);
    if(id==='wheel'){ interiorFaces(); return _wheel; }
    const tag=PART_TAGS[id]; return tag ? faceList(state).filter(f=>f.tag===tag) : [];
  }
  // the leaves: both doors', shut at t 0, swung aft through maxDeg at t 1. t is a number, or a state with doorOpen (or door).
  function doorFaces(t){
    if(t && typeof t==='object') t=t.doorOpen!=null ? t.doorOpen : t.door;
    const out=[]; for(const D of LEAVES) leafFaces(D, clamp01(+t||0), out);
    return out;
  }
  function matsFor(id){
    const pal=palette(id && typeof id==='object' ? id : { scheme:id });
    return nlMatsTable(pal.id, Object.assign({}, pal.mats, _rmMats), RM_MATS);
  }
  // how far a room's vertex stands outside the ship: the hull under the deck plate (inside the plating), the
  // deckhouse and the boat deck's slab over it, the wheelhouse under its raked front. 0 inside any of them.
  function rmExcess(p){
    const x=Math.abs(p[0]), y=p[1], z=p[2], st=station(uAt(y,z));
    const hull=Math.max(x-halfAt(y,z,1), z-DECK, st.kz-z, -L/2-y);
    const house=Math.max(x-HXl, HYa-y, y-HYf, DECK-z, z-WZ0);
    const wheel=Math.max(x-xwz(z), WYa-y, y-yFront(z), WZ0-z, z-WZ1);
    return Math.max(0, Math.min(hull, house, wheel));
  }
  function fitCheck(tol){
    tol=tol==null?0.01:tol; let worst=0, at=null, outside=0, nv=0; const faces=interiorFaces();
    for(const f of faces) for(const p of f.v){ nv++; const e=rmExcess(p); if(e>tol) outside++; if(e>worst){ worst=e; at=[q3(p[0]),q3(p[1]),q3(p[2])]; } }
    return { tol, faces:faces.length, vertices:nv, outside, worst:q3(worst), worstAt:at };
  }

  const RIG_FILE='harbourTugIsoRig.js', EXPORT_SYMBOL='HarbourTugIso', HULL_ID='harbour_tug', HULL_LABEL='Harbour Tug · 22 m';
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
    doorSpec(DOOR, 'the deckhouse door, in its aft wall on the towing deck: weather-tight steel, hinged on its port jamb, swinging aft. '+
      'Shut until opened; E opens it. A '+q3(DOOR.z0-DOOR.sillZ)+' m coaming under it. keepClear is the swept arc: the leaf’s collider. doorFaces(t) swings both of the ship’s leaves.'),
    doorSpec(WDOOR, 'the wheelhouse door, in its aft wall on the boat deck to starboard: hinged on its starboard jamb, swinging aft over its landing. '+
      'The wheelhouse is raised: four steps lead down from the landing to the boat deck, which is reached by this door only; there is no ladder up the house.'),
  ];
  DOOR.clearAt = DOOR_SPECS[0].clearAt;

  function geometry(){
    const W_=WHEEL_GEO, r=W_.rake*DEG;
    return {
      schema:'hidden-harbours/hull-geometry@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, units:'metres', frame:NL_FRAME,
      ids:Object.assign({}, LV), roles:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:[
        { id:'main_deck', deck:'deck', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the main deck, from the counter to the break of the fo’c’sle at y '+q3(BRK)+': the towing deck aft, the side decks past the house: sky. The towing bow and the mast (level rigging) stand over it and never lift.' } },
        { id:'house', deck:'house', sole:HS.z0, ceil:q3(HS.zt), kind:'hard', soleZ:HS.z0, ceilingZ:q3(HS.zt),
          ceiling:{ kind:'hard', lid:'bridge, top', z:q3(HS.zt), of:'the boat deck (level bridge, role floor): '+q3(HS.zt-HS.z0)+' m clear over the mess. It lifts, with the wheelhouse and the funnel on it and the wheelhouse top, under cut key house.' } },
        { id:'bridge', deck:'bridge', sole:BR.z0, ceil:q3(BR.zt), kind:'hard', soleZ:BR.z0, ceilingZ:q3(BR.zt),
          ceiling:{ kind:'hard', lid:'top', z:q3(BR.zt), of:'the wheelhouse top (level top): '+q3(BR.zt-BR.z0)+' m clear. It lifts under cut key bridge.' } },
        { id:'below', deck:'below', sole:BW.z0, ceil:q3(BW.zt), kind:'hard', soleZ:BW.z0, ceilingZ:q3(BW.zt),
          ceiling:{ kind:'hard', lid:'house, bridge, top', z:q3(BW.zt), of:'the deck plate under the deckhouse: '+q3(BW.zt-BW.z0)+' m clear over the crew’s cabin (the sole is 2.05 m under the deck). The house, the wheelhouse and its top lift under cut key below.' } },
        { id:'foredeck', deck:'focsle_head', sole:q3(FD_Z0), ceil:null, kind:'open', soleZ:q3(FD_Z0), ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the fo’c’sle head: it follows the sheer from '+q3(FD_Z0)+' at the break to '+q3(FD[FD.length-1].z)+' at the stem head. soleZ is its height at the break.' } },
        { id:'top', deck:'wheelhouse_top', sole:ROOFZ, ceil:null, kind:'open', soleZ:ROOFZ, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the wheelhouse top: the fire monitor, the searchlight, the radar, the horn, the mast’s foot. Not a standing surface (see _excluded wheelhouse_top)' } },
      ],
      cutaway:{
        ghost:{ deck:[], house:['bridge','top'], bridge:['top'], below:['house','bridge','top'] },
        gate:{ deck:[], house:['bridge','top'], bridge:['top'], below:['house','bridge','top'] },
        shows:{ deck:null, house:'house', bridge:'bridge', below:'below' },
        note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). Under house the boat deck, the wheelhouse, the funnel and the wheelhouse top lift and the mess is drawn; under bridge the wheelhouse top lifts and the wheelhouse is drawn; '+
          'under below the house, the wheelhouse and its top lift and the crew’s cabin is drawn through the deck. The hull, the decks and their gear, the towing bow and the mast (level rigging) never lift.',
      },
      door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
      parts:[
        { id:'wheel', group:'room', lv:'bridge', ro:'fit', hub:nlV([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]),
          axis:nlV([0,-Math.cos(r),Math.sin(r)]), rake_deg:W_.rake, radius:W_.rad,
          note:'the wheel stands in the wheelhouse, which is a room: partFaces(\'wheel\') returns its faces from interiorFaces(). It is drawn amidships; there is no steer state.' },
        { id:'tow_line', group:'tag', tag:2, state:'tow', lv:'main_deck', ro:'fit',
          winch:nlV([0,WINCH.y,WINCH.z]), bow:nlV([0,ARCH.y,ARCH.z+0.13]), lead:nlV([STERN_LEAD.x,STERN_LEAD.y,STERN_LEAD.z]), end:nlV([TOW_END.x,TOW_END.y,TOW_END.z]),
          note:'tow 0..1: 0 the line is wound on the winch’s drum; 1 it runs off the drum, aft over the towing bow, through the stern lead and astern to the water at end. Between, the streamed end runs out from the lead toward end.' },
        { id:'hook', group:'tag', tag:3, state:'hook', lv:'main_deck', ro:'fit', at:nlV([0,HOOK.y,HOOK.z]), axis:[0,0,1], swing_deg:HOOK.swing,
          note:'hook -1..1 swings the towing hook about its post: -1 '+HOOK.swing+'° to port, 0 dead aft, +1 '+HOOK.swing+'° to starboard' },
        { id:'door', group:'doorFaces', lv:'house', ro:'wall', kind:'hinge', maxDeg:DOOR.maxDeg, opensTo:'aft', note:'doorFaces(t): both leaves, the deckhouse door’s and the wheelhouse door’s: see doors' },
      ],
      states:{ tow:'0..1 (the tow line: on the winch .. streamed astern)', hook:'-1..1 (the towing hook’s swing: port .. starboard)',
        doorOpen:'0..1 (render option; the leaves are doorFaces(t))' },
    };
  }

  // ---- the walk (hull-walk@1) ---------------------------------------------------------------------------------
  function walk(){
    const R=NL_WALK.radius, G=geometry(), areas=[];
    const half=(y)=>dwY(y)-0.10-R;                         // the deck's edge for the walker's centre: clear of the bulwark
    const mirror=(poly)=>poly.map(p=>[-p[0],p[1]]).reverse();
    const qx=dwY(QBOLL.y)-QBOLL.in, mx=dwY(MBOLL.y)-MBOLL.in;
    const boll=(x,y)=>nlGrow(x-0.20,y-0.44,x+0.20,y+0.44,R);
    // -- the towing deck: from the taffrail to the house's aft wall, bulwark to bulwark --
    const yS=q3(yOf(U0)+R+0.05), yAd=q3(HYa-R-0.08);
    { const Rr=[], Ll=[]; for(let i=0;i<=12;i++){ const y=yS+(yAd-yS)*i/12; Rr.push([q3(half(y)),q3(y)]); Ll.unshift([q3(-half(y)),q3(y)]); }
      areas.push({ id:'towing_deck', cut:'deck', z:DECK, poly:nlSimplify(Rr.concat(Ll)),
        holes:[ nlGrow(-(WINCH.hx+0.62),WINCH.y-WINCH.hy,WINCH.hx+0.30,WINCH.y+WINCH.hy,R), nlGrow(-1.20,HOOK.y-1.45,1.20,HOOK.y+0.34,R),
                nlGrow(-0.36,CAPSTAN.y-0.36,0.36,CAPSTAN.y+0.36,R), boll(qx,QBOLL.y), mirror(boll(qx,QBOLL.y)), boll(mx,MBOLL.y), mirror(boll(mx,MBOLL.y)),
                nlGrow(VENTS[1].x-0.21,VENTS[1].y-0.34,VENTS[1].x+0.21,VENTS[1].y+0.14,R), mirror(nlGrow(VENTS[1].x-0.21,VENTS[1].y-0.34,VENTS[1].x+0.21,VENTS[1].y+0.14,R)) ],
        note:'the towing deck, from the taffrail to the deckhouse’s aft wall: the house door opens onto it and a side deck runs forward from each of its corners. Holes: the towing winch and its motor, the towing hook’s post and its swing, '+
          'the capstan, the four double bollards, the two cowl vents (each stands at the bulwark hard abaft a midship bollard, so the two holes make one block against the deck’s edge and the deck abaft the house’s corners is clear). The engine room’s hatches are flush: walked over. The towing bow arches over it at '+q3(ARCH.z-DECK)+' m, its feet on the bulwarks: walked under.' }); }
    // -- the side decks past the house: BOTH sides, wide; each runs on inboard of its stair to the break --
    // -- the side decks past the house: BOTH sides; each ends at the foot of its stair to the fo'c'sle head --
    const inL=HXl+0.03+R, yA=HYa-0.45, yB=ST_FD.y0+0.06;
    { const P=[[q3(inL),q3(yA)]]; for(let i=0;i<=12;i++){ const y=yA+(yB-yA)*i/12; P.push([q3(half(y)),q3(y)]); }
      P.push([q3(inL),q3(yB)]);
      const Ps=nlSimplify(P);
      areas.push({ id:'side_deck_star', cut:'deck', z:DECK, poly:Ps, holes:[], note:'the starboard side deck, between the house and the bulwark: '+q3(dwY(HYa)-HXl)+' m wide at the house’s aft wall. It ends at the foot of the stair to the fo’c’sle head; the house’s front stands on the break, so there is no way across before it.' });
      areas.push({ id:'side_deck_port', cut:'deck', z:DECK, poly:mirror(Ps), holes:[], note:'the port side deck, the same' }); }
    // -- the stairs up each side deck to the fo'c'sle head --
    { const A=ST_FD, ramp={ axis:'y', a0:A.y0, a1:q3(BRK), z0:DECK, z1:q3(FD_Z0) }, yTop=BRK+R+0.09;
      const xo=Math.min(half(A.y0),half(BRK),fdAt(yTop).half-0.34-0.02)+0.02;
      const P=nlRect(A.xa+R, A.y0-0.05, xo, yTop);
      areas.push({ id:'fore_stair_star', cut:'deck', kind:'stair', ramp, zMid:q3((DECK+FD_Z0)/2), cutHi:'deck', cutLo:'deck', poly:P, holes:[],
        note:'six steps up the starboard side deck to the fo’c’sle head at the break: the ramp carries the walker' });
      areas.push({ id:'fore_stair_port', cut:'deck', kind:'stair', ramp:Object.assign({}, ramp), zMid:q3((DECK+FD_Z0)/2), cutHi:'deck', cutLo:'deck', poly:mirror(P), holes:[],
        note:'the port side’s, the same' }); }
    // -- the fo'c'sle head: it follows the sheer, so it is ramps fore and aft --
    let yFdEnd=BRK+R+0.06; for(let y=yFdEnd; y<L/2+RAKE; y+=0.01){ if(fdAt(y).half-0.36<0.30) break; yFdEnd=y; }
    const fd=nlSurfaceAreas('focsle_deck', 'deck', (x,y)=>fdAt(y).z, (y)=>fdAt(y).half-0.36, BRK+R+0.06, yFdEnd, 0.02);
    { const bb=boll(BOWBOLL.x,BOWBOLL.y);
      const hs=[ nlGrow(-0.82,WINDLASS_Y-0.38,0.82,WINDLASS_Y+0.38,R), nlGrow(0.10,WINDLASS_Y+0.30,0.46,9.40,R), bb, mirror(bb) ];
      for(const a of fd.areas){ let ya=Infinity, yb=-Infinity; for(const p of a.poly){ ya=Math.min(ya,p[1]); yb=Math.max(yb,p[1]); }
        a.holes=hs.filter(h=>Math.min.apply(null,h.map(p=>p[1]))<yb && Math.max.apply(null,h.map(p=>p[1]))>ya).map(h=>h.map(p=>p.slice()));
        a.note='the fo’c’sle head inside its rails; holes: the windlass and its cable, the two bow bollards'; areas.push(a); } }
    // -- the deckhouse: the door, the mess, the two stairs --
    areas.push({ id:'house_doorway', cut:'deck', z:DECK, poly:nlRect(DOOR.x0+R, HYa-R-0.12, DOOR.x1-R, HS.y0+R+0.02), holes:[], door:'house_door',
      note:'through the deckhouse door: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[0].clearAt+' (interact house_door). Over a '+q3(DOOR.z0-DOOR.sillZ)+' m coaming.' });
    const hx=q3(HS.x-R), hy0=q3(HS.y0+R), U=ST_UP, Dn=ST_DN;
    { const xl=q3(1.30-R), yl=q3(-0.80+R), yu=q3(U.y0-R), yd=q3(Dn.y0-R), xa=q3(U.x1+R), xb=q3(Dn.x0-0.06-R), xt=q3(MESS.x0-R), yt=q3(MESS.y0-R),
            yg=q3(GALLEY.y-R), xg=q3(GALLEY.sx+R), ys=q3(U.y1+R);
      areas.push({ id:'house_sole', cut:'house', z:HS.z0, headroom:q3(HS.zt-HS.z0),
        poly:[[-xl,hy0],[xl,hy0],[xl,yl],[hx,yl],[hx,yd],[xb,yd],[xb,yt],[xt,yt],[xt,yg],[xg,yg],[xg,ys],[xa,ys],[xa,yu],[-hx,yu],[-hx,yl],[-xl,yl]], holes:[],
        note:'the mess: in at the door between the two oilskin lockers, across the lobby to the feet of the two stairs (up to port, down to starboard), forward between them to the galley: the range and its counters on the forward wall and down the port side, the mess table and its settee to starboard.' }); }
    areas.push({ id:'stair_bridge', cut:'house', kind:'stair', ramp:{ axis:'y', a0:U.y0, a1:U.y1, z0:HS.z0, z1:BR.z0 }, zMid:q3((HS.z0+BR.z0)/2), cutHi:'bridge', cutLo:'house',
      poly:nlRect(U.x0+R, U.y0-0.30, U.x1-R, U.y1+0.05), holes:[], note:'fifteen treads up to the raised wheelhouse, to port, climbing forward: steep, a ship’s stair; the ramp carries the walker; the cut changes at zMid' });
    areas.push({ id:'stair_below', cut:'house', kind:'stair', ramp:{ axis:'y', a0:Dn.y0, a1:Dn.y1, z0:HS.z0, z1:BW.z0 }, zMid:q3((HS.z0+BW.z0)/2), cutHi:'house', cutLo:'below',
      poly:nlRect(Dn.x0+R, Dn.y0-0.30, Dn.x1-R, Dn.y1+0.30), holes:[], note:'ten treads down to the crew’s cabin, to starboard, descending forward: steep, a ship’s stair; the cut changes at zMid' });
    // -- the wheelhouse and the boat deck behind it --
    const bx=q3(BR.x-R), by0=q3(BR.y0+0.26+R), ch=nlGrow(HELM.x-0.25,HELM.y-0.30,HELM.x+0.25,HELM.y+0.20,R);
    { const xw=q3(U.x1+R), yc=q3(CONSOLE_Y-R), xc=q3(CHART.x0-R), yd=q3(BR.y0+R), xd=q3(0.56+R);
      areas.push({ id:'wheelhouse', cut:'bridge', z:BR.z0, headroom:q3(BR.zt-BR.z0),
        poly:[[xw,by0],[xd,by0],[xd,yd],[bx,yd],[bx,q3(CHART.y0-R)],[xc,q3(CHART.y0-R)],[xc,ch[0][1]],[ch[0][0],ch[0][1]],[ch[0][0],yc],[-bx,yc],[-bx,q3(U.y1)],[xw,q3(U.y1)]], holes:[],
        note:'the wheelhouse: abaft the helm chair and the chart table, from the door past the flag locker, then forward between the chair and the stair well’s rail to the console; the stair’s head is at its port forward end' }); }
    areas.push({ id:'wheelhouse_doorway', cut:'deck', z:BR.z0, poly:nlRect(WDOOR.x0+R, WYa-R-0.12, WDOOR.x1-R, BR.y0+R+0.02), holes:[], door:'wheelhouse_door',
      note:'through the raised wheelhouse’s door onto the landing at the head of its steps: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[1].clearAt+' (interact wheelhouse_door)' });
    { const S=WSTEP;
      areas.push({ id:'wheelhouse_steps', cut:'deck', kind:'stair', ramp:{ axis:'y', a0:S.y0, a1:S.y1, z0:WZ0, z1:BR.z0 }, zMid:q3((WZ0+BR.z0)/2), cutHi:'deck', cutLo:'deck',
        poly:nlRect(WDOOR.x0+R, S.y0-0.06, WDOOR.x1-R, S.y1+0.06), holes:[], note:'four steps from the boat deck up to the landing at the raised wheelhouse’s door, '+q3(BR.z0-WZ0)+' m: the ramp carries the walker' });
      const x=q3(HXl-0.03-R), ya=q3(HYa+0.01+R), yb=q3(S.y0+0.02), fx=q3(Math.max(FUNNEL.r+0.12+R, WDOOR.x0+R-0.02));
      areas.push({ id:'boat_deck', cut:'deck', z:WZ0, poly:nlRect(fx, ya, x, yb), holes:[],
        note:'the boat deck abaft the wheelhouse, to starboard of the funnel, inside its rails: the foot of the wheelhouse’s steps. Reached by the wheelhouse door only.' }); }
    // -- the crew's cabin: the aisle at the berths' feet, past the head's doorway and the stair; the head itself --
    { const xw=q3(BERTHS[0].x1+R), xe=q3(BW.x-R), ya=q3(BW.y0+R), yb=q3(BW.y1-R), xs=q3(HEAD.x0-R), Hd=HEAD;
      areas.push({ id:'below_sole', cut:'below', z:BW.z0, headroom:q3(BW.zt-BW.z0),
        poly:[[xw,ya],[xs,ya],[xs,Dn.y1],[xe,Dn.y1],[xe,yb],[xw,yb]], holes:[],
        note:'the crew’s cabin: the aisle down the berths’ feet, past the head’s doorway and the stair; the stair’s foot is at its forward end to starboard. '+q3(BW.zt-BW.z0)+' m under the deck plate.' });
      areas.push({ id:'head_doorway', cut:'below', z:BW.z0, headroom:q3(BW.zt-BW.z0), poly:nlRect(Hd.x0-R-0.08, Hd.d0+R, Hd.x0+Hd.wt+R+0.08, Hd.d1-R), holes:[],
        note:'the head’s doorway in its port partition: '+q3(Hd.d1-Hd.d0)+' m wide, no leaf (a curtain is not drawn)' });
      areas.push({ id:'head', cut:'below', z:BW.z0, headroom:q3(BW.zt-BW.z0), poly:nlRect(Hd.x0+Hd.wt+R, BW.y0+R, Hd.wcX-R, Hd.y1-Hd.wt-R), holes:[],
        note:'the head: a room in the cabin’s starboard after corner, the pan against the side aft, the basin forward' }); }
    const aAt=(id)=>areas.find(a=>a.id===id);
    const fdPiece=(x,y)=>fd.areas.find(a=>nlPip([x,y],a.poly) && !a.holes.some(h=>nlPip([x,y],h)));
    const wl=[0,q3(WINDLASS_Y-0.38-R-0.20)], wlA=fdPiece(wl[0],wl[1]);

    const berths=BERTHS.map(B=>({ id:B.id, interact:B.id, kind:'midberth', topZ:q3(B.top), head:'port', deckheadZ:q3(BW.zt),
      poly:nlRect(B.x0+0.03, B.y0+0.03, B.x1-0.03, B.y1-0.03) }));
    const interact=[
      { id:'helm', action:'helm', label:'Helm', prompt:'Take the wheel', at:nlPt(HELM), reach:{ x:q3(HELM.x-0.62), y:q3(HELM.y), z:BR.z0 }, area:'wheelhouse',
        note:'seated in the helm chair: anchors.helm is the seat, anchors.wheel the hub, anchors.pilot the feet' },
      { id:'house_door', action:'open_close', label:'Deckhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[0].clearAt,
        at:nlPt({ x:(DOOR.x0+DOOR.x1)/2, y:HYa, z:(DOOR.z0+DOOR.z1)/2 }), reach:{ x:q3((DOOR.x0+DOOR.x1)/2), y:q3(HYa-R-0.20), z:DECK }, area:'towing_deck' },
      { id:'wheelhouse_door', action:'open_close', label:'Wheelhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[1].clearAt,
        at:nlPt({ x:(WDOOR.x0+WDOOR.x1)/2, y:WYa, z:(WDOOR.z0+WDOOR.z1)/2 }), reach:{ x:q3((WDOOR.x0+WDOOR.x1)/2), y:q3(BR.y0+R+0.20), z:BR.z0 }, area:'wheelhouse' },
          { id:'galley', action:'cook', label:'Galley range', prompt:'Put the kettle on', at:{ x:q3((GALLEY.r0+GALLEY.r1)/2), y:q3(GALLEY.y+0.28), z:q3(HS.z0+0.90) },
        reach:{ x:q3((GALLEY.r0+GALLEY.r1)/2), y:q3(GALLEY.y-R-0.05), z:HS.z0 }, area:'house_sole' },
    ].concat(BERTHS.map(B=>({ id:B.id, action:'sleep', label:'Berth', prompt:'Turn in', at:{ x:q3((B.x0+B.x1)/2), y:q3((B.y0+B.y1)/2), z:q3(B.top) },
        reach:{ x:q3(B.x1+R+0.02), y:q3((B.y0+B.y1)/2), z:BW.z0 }, area:'below_sole' })), [
      { id:'tow_winch', action:'tow', label:'Towing winch', prompt:'Pay out · heave in the tow', state:'tow', at:nlPt({ x:0, y:WINCH.y, z:WINCH.z }), reach:{ x:0, y:q3(WINCH.y+WINCH.hy+R+0.14), z:DECK }, area:'towing_deck',
        note:'worked from before the winch, facing aft: the hook, the towing bow and the tow all in sight' },
      { id:'tow_hook', action:'hook', label:'Towing hook', prompt:'Take · slip a hawser', state:'hook', at:nlPt({ x:0, y:HOOK.y, z:HOOK.z }), reach:{ x:0, y:q3(HOOK.y+0.34+R+0.10), z:DECK }, area:'towing_deck',
        note:'from before the hook’s post, between it and the winch: clear of the hook’s swing' },
      { id:'capstan', action:'capstan', label:'Capstan', prompt:'Heave · slack', at:nlPt({ x:0, y:CAPSTAN.y, z:DECK+CAPSTAN.h }), reach:{ x:0, y:q3(CAPSTAN.y+0.36+R+0.12), z:DECK }, area:'towing_deck' },
      { id:'windlass', action:'anchor', label:'Windlass', prompt:'Let go · weigh', at:nlPt({ x:0, y:WINDLASS_Y, z:fdAt(WINDLASS_Y).z+0.42 }),
        reach:{ x:wl[0], y:wl[1], z:wlA ? q3(nlAreaZ(wlA,wl[0],wl[1])) : q3(fdAt(wl[1]).z) }, area:wlA ? wlA.id : null },
    ]);
    const cleats=[
      { id:'bow_port', type:'bollard', pos:nlV([-BOWBOLL.x,BOWBOLL.y,fdAt(BOWBOLL.y).z+0.50]) }, { id:'bow_star', type:'bollard', pos:nlV([BOWBOLL.x,BOWBOLL.y,fdAt(BOWBOLL.y).z+0.50]) },
      { id:'mid_port', type:'bollard', pos:nlV([-mx,MBOLL.y,DECK+0.50]) }, { id:'mid_star', type:'bollard', pos:nlV([mx,MBOLL.y,DECK+0.50]) },
      { id:'quarter_port', type:'bollard', pos:nlV([-qx,QBOLL.y,DECK+0.50]) }, { id:'quarter_star', type:'bollard', pos:nlV([qx,QBOLL.y,DECK+0.50]) },
      { id:'capstan', type:'capstan', pos:nlV([0,CAPSTAN.y,DECK+CAPSTAN.h]), note:'the capstan right aft: a line is hove on it, not left on it' },
    ];
    const wbEdge=(s)=>{ const P=[]; for(let i=0;i<=6;i++){ const y=HYa+(ST_FD.y0-HYa)*i/6; P.push(nlV([s*dwY(y),y,DECK])); } return P; };
    const wbW=q3(Math.min(dwY(HYa)-HXl, dwY(ST_FD.y0)-HXl)), wbP=wbW;
    const washboards=[
      { side:'port', width_m:wbW, pinch_m:Math.min(wbW,wbP), outer_edge:wbEdge(-1), note:'the port side deck past the house, inside the bulwark; it ends at the foot of the stair to the fo’c’sle head' },
      { side:'starboard', width_m:wbW, pinch_m:Math.min(wbW,wbP), outer_edge:wbEdge(1), note:'the starboard side deck, the same' },
    ];
    const _excluded=[
      { id:'wheelhouse_top', of:'area', z:ROOFZ, reason:'the wheelhouse top: the fire monitor, the searchlight, the radar and the mast’s foot fill it, and nothing climbs to it. The monitor is trained from the wheelhouse (no interact yet).' },
      { id:'boat_deck_port', of:'area', z:WZ0, reason:'the boat deck to port of the funnel (the wheelhouse door is to starboard), the strips either side of the wheelhouse and the ledge before it: too narrow to walk inside the rails.' },
      { id:'stern_strip', of:'area', z:DECK, reason:'the deck within '+q3(R+0.05)+' m of the taffrail: the walker’s centre stops there.' },
      { id:'over_the_bulwark', of:'note', z:DECK, waitsOn:['ladderOn'], reason:'coming aboard from the water: the towing deck is '+q3(DECK-DWL)+' m over the waterline behind a bulwark, and no ladder is drawn; a swimmer waits on a climb-aboard clip.' },
      { id:'engine_room', of:'note', reason:'the engine room, under the towing deck and its two flush hatches: not drawn, no way down.' },
      { id:'focsle_store', of:'note', reason:'the store under the fo’c’sle head, forward of the house: not drawn.' },
      { id:'seat_helm', of:'seat', at:nlPt(HELM), reason:'the helm chair: taken by the helm interact (drive).' },
      { id:'mess_settee', of:'seat', at:{ x:q3(MESS.sx+0.22), y:q3((MESS.y0+MESS.y1)/2), z:q3(HS.z0+0.45) }, waitsOn:['sit'], reason:'the mess’s settee, down the starboard side and across the forward wall: sitting waits on a sit clip.' },
      { id:'tow_gear', of:'cleat', reason:'the towing winch, the towing hook, the towing bow and the stern lead are the tow’s gear (anchors.tow), not tie-offs: mooring lines go to the six double bollards (cleats[]).' },
    ];
    return {
      schema:'hidden-harbours/hull-walk@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, label:HULL_LABEL,
      kind:'ship', units:'metres', frame:NL_FRAME, loa_m:LOA, loh_m:L, beam_m:8.0, DWL, cockpitZ:DECK,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] },
      tags:{ lv:Object.assign({}, LV), ro:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:NL_WALK.stepTol, rule:NL_RULE, spawn:{ x:2.0, y:-3.9, area:aAt('towing_deck')?'towing_deck':null, note:'on the towing deck, abreast the winch to starboard' }, areas },
      house:Object.assign({ door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
        rooms:[ { level:'house', name:'the mess and the galley', soleZ:HS.z0, ceilingZ:q3(HS.zt) }, { level:'bridge', name:'the wheelhouse', soleZ:BR.z0, ceilingZ:q3(BR.zt) },
                { level:'below', name:'the crew’s cabin and the head', soleZ:BW.z0, ceilingZ:q3(BW.zt) } ], fitCheck:'qa.fitCheck' }, nlHouseDecks(G.levels)),
      anchors:{ helm:nlPt(HELM), wheel:nlPt(WHEEL_HUB), pilot:nlPt(PILOT), berths,
        // ---- the tow's working points (gameplay reads these by name)
        tow:{ winch:nlPt({ x:0, y:WINCH.y, z:WINCH.z }), hook:nlPt({ x:0, y:HOOK.y, z:HOOK.z }), bow:nlPt({ x:0, y:ARCH.y, z:ARCH.z+0.13 }), sternLead:nlPt(STERN_LEAD), streamEnd:nlPt(TOW_END),
          bowLead:nlPt(BOW_LEAD), pudding:nlPt({ x:0, y:L/2+RAKE, z:sheerU(1)-0.55 }),
          note:'TOWING ASTERN: the line pays off winch (or a ship’s hawser is dropped on hook, which swings '+HOOK.swing+'° either way), rides over bow (the towing bow’s crown) and leads aft through sternLead on the taffrail; streamEnd is where the rig’s streamed line meets the water. '+
            'PUSHING or lying ALONGSIDE: she lands on pudding (the rope fender round the stem) or on the tyre fenders along either side (anchors.fenders), and makes fast to her bollards (cleats[]). BEING TOWED: a line leads forward through bowLead to the windlass.' },
        fenders:{ tyres:[-1,1].flatMap(s=>TYRE_U.map(u=>nlV([s*(skin(1,u,1)[0]+0.17),yOf(u),sheerU(u)-0.92]))), puddingFrom:q3(yOf(0.865)), z0:q3(sheerU(0.9)-1.05), z1:q3(sheerU(0.9)-0.06) },
        towingBow:{ y:ARCH.y, z:q3(ARCH.z), halfSpan:ARCH.hx, clear:q3(ARCH.z-DECK) },
        funnel:{ x:0, y:FUNNEL.y, z0:WZ0, z1:q3(FUNNEL.zt), r:FUNNEL.r },
        fireMonitor:nlPt(MONITOR), capstan:nlPt({ x:0, y:CAPSTAN.y, z:DECK+CAPSTAN.h }), windlass:nlPt({ x:0, y:WINDLASS_Y, z:fdAt(WINDLASS_Y).z+0.42 }),
        head:{ x0:HEAD.x0, x1:HEAD.x1, y0:HEAD.y0, y1:HEAD.y1, z:BW.z0 },
        mast:{ x:0, y:MAST.y, z0:ROOFZ, z1:q3(MAST.zt) },
        nav:{ port:nlPt(NAV.port), star:nlPt(NAV.star), stern:nlPt(NAV.stern), mast:nlPt(NAV.mast), towing:nlPt(NAV.towing) } },
      interact, cleats, washboards, _excluded,
      rock:{ frames:ROCK.frames, rollA:ROCK.rollA, pitchA:ROCK.pitchA, heaveA:ROCK.heaveA, period:ROCK.period },
      qa:{ fitCheck:fitCheck(), surfaceFit:{ foredeck:fd.worst, tol:0.02 } },
    };
  }

  // ---- the house block, for the lamp join and the old readers: the same shape as the fleet's -------------------
  const HOUSE = {
    kind:'ship', soleZ:DECK, door:DOOR,
    decks:{
      house:{ soleZ:DECK, ceilZ:HZ1l, hx:HXl, hxAt:()=>HXl, y0:HYa, y1:HYf, portholes:{ ys:HPORT_Y.slice(), z0:HPORT_Z-HPORT_R, z1:HPORT_Z+HPORT_R }, aftPorts:{ xs:[], z0:HPORT_Z-HPORT_R, z1:HPORT_Z+HPORT_R } },
      bridge:{ soleZ:+(WZ0+WRISE).toFixed(2), ceilZ:WZ1, hx:HXw, hxAt:xwz, y0:WYa, front:{ yBot:FYb, yTop:FYt },
               frontGlass:{ z0:GZ0, z1:GZ1, panes:W_FRONT.map(p=>p.slice()) },
               sideGlass:{ z0:GZ0, z1:GZ1, runs:W_SIDE.map(p=>p.slice()) },
               aftGlass:{ z0:GZ0, z1:GZ1, panes:W_AFT.map(p=>p.slice()) } },
      below:{ soleZ:BL.sole, ceilZ:BL.ceil, y0:BL.y0, y1:BL.y1 },
    },
  };
  function faces(){ return F; }                           // the static tagged mesh; the leaves are doorFaces(t)

  const HULL_OBJ={ id:HULL_ID, label:HULL_LABEL, kind:'ship', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEY, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV },
    schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, DWL, cockpitZ:DECK, loa:LOA,
    DIRS:8, navMounts, HOUSE, station };
  const HULLS={ harbour_tug:HULL_OBJ };
  function byId(id){ return HULLS[id]||null; }

  root.HarbourTugIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT,
    order:['N','NE','E','SE','S','SW','W','NW'],
    BOOT, DECKF, GLAS, STEEL, IRON, SAFE, ROPE, KEY,
    render, renderCut, renderTowLine, renderHook,
    allFaces:(o)=>{ const s=stateOf(o||{}); return assemble(s).F.concat(doorFaces(s.door)); },
    ROCK, rock:rockMotion, helmSeat, HELM, navMounts, doorMount, DOOR, HOUSE, geometry, faces, doorFaces, LEVEL_IDS:LV,
    WHEEL_GEO, WHEEL_HUB, PILOT,
    loft:{ station, skin, dfrac, bowRake, halfAtZ, sheerZ, L, TH, DECK, SOLE_U, NSEG,
           house:HOUSE, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } },
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, SLOTS,
    // the hull layout (ADR 0048 §8 A): one hull, through byId('harbour_tug'); the same names for the default hull
    byId, HULLS, hullIds:Object.keys(HULLS), defaultHull:HULL_ID, id:HULL_ID, label:HULL_LABEL, LV, RO, GHOST_ROLES, kind:'ship',
    faceList, partFaces, interiorFaces, matsFor, walk, fitCheck, DWL, cockpitZ:DECK, loa:LOA,
    GAIN, BIAS, LN, BAYER, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV } };
})(typeof window !== 'undefined' ? window : globalThis);
