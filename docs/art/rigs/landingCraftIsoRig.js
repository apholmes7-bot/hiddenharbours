/* landingCraftIsoRig.js — ISLAND SUPPLY LANDING CRAFT, 18 m, in the hull layout (ADR 0048 §8 A)
   (procedural, zero dependencies, ¾ top-down, 8 directions). Spec: docs/art/hull-layout-spec.md.

   A bow-ramp landing craft of the kind that supplies Atlantic islands and fish farms and beaches at high water.
   An open cargo WELL runs from the break of the poop to the bow between two buoyant side boxes whose tops are the
   side decks; a DROP BOW RAMP, hinged at the well deck's forward edge between two ramp posts, closes the bow. The
   whole house is AFT on a raised poop: a wheelhouse high enough to see over a load, and under the poop, in the
   hull, the mess with its galley corner, two berths and the head. A knuckle crane stands on the poop's forward
   starboard corner and plumbs the after half of the well; the stair from the well to the poop is to port.

   Built from sideDraggerIsoRig.js (a working ship in the hull layout with her house aft): the paint mixer, the
   solids, the tags, the painter, the walk builders, the room builders, the leaf and the door spec are hers, text
   for text; the hull's lines, the arrangement, the parts that move, the rooms and the walk are this boat's own.
   The wear block is the dory's (docs/art/boat-wear-and-upkeep.md).

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.

   API (global LandingCraftIso; the hull is byId('island_landing_craft') and the same names stand on the global):
     faceList(state), partFaces(id, state), interiorFaces(), doorFaces(t), geometry(), matsFor(scheme),
     walk(), fitCheck(tol), render(dir, opts), renderCut(dir, key, opts), schemeIds, defaultScheme,
     GAIN, BIAS, LN, BAYER, PX, W, H, pivot, defaultElev, DWL, cockpitZ, loa.
   State keys (geometry().states): ramp 0..1 (the bow ramp: up and dogged -> down on the beach), crane 0..1
     (stowed along the starboard side -> slewed out over the well, its hook down), load 0..1 (the sample load:
     drawn from 0.5), doorOpen 0..1 (render option; the leaf is doorFaces(t)).
   Wear (opt-in): render(dir, { wear:{ grime, finish, paint } }), WEAR, wearFaces(), wearMats(scheme, wear). */
(function (root) {
  const PX = 32, S = 32;
  const W = 800, H = 640, cx = 400, cy = 368;            // cell + pivot (projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                          // ADR 0031: the fleet draws no keyline
  const ROCK = { frames: 8, rollA: 2.4, pitchA: 1.4, heaveA: 1.0, period: 3.4 };  // 18 m, flat-floored and beamy: a quick, stiff roll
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


  // ---- colourways: four working boats, the side dragger's own four paints (so every tone is the fleet's) ----
  // (slot cove is the stripe under the rub rail; slot gear is the crane, the mast and the ramp posts' heads)
  const SCHEMES = {
    'gulf-blue':  { name:'Gulf Blue',  hull:'#23486b', house:'#e4e4dc', cove:'#e4e4dc', gear:'#d8b548', bottom:'#2b3338',
                    note:'deep working blue topsides, a white stripe and house, a yellow crane and mast, a black boot' },
    'moss-green': { name:'Moss Green', hull:'#35543f', house:'#e0dccb', cove:'#e0dccb', gear:'#c9a03a', bottom:'#6e2f25',
                    note:'dark green topsides, a cream stripe and house, a yellow crane and mast, red oxide below' },
    'coal-black': { name:'Coal Black', hull:'#2a2e31', house:'#d6cfba', cove:'#b9482e', gear:'#b9482e', bottom:'#6e2f25',
                    note:'black topsides, a red lead stripe, crane and mast, a cream house, red oxide below' },
    'rust-red':   { name:'Rust Red',   hull:'#9c4a3c', house:'#d8cdb4', cove:'#d8cdb4', gear:'#cf7a35', bottom:'#2b3338',
                    ramps:{ hull:HULL, house:CREAM, cove:CREAM, gear:BUFF, bottom:BOOT },
                    note:'the side dragger’s paint, ramp for ramp: rust-red oxide topsides, a cream stripe and house, an ochre crane and mast, a black boot' },
  };
  const DEFAULT_SCHEME = 'gulf-blue';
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


  // ---- the hull: a hard-chined box with a spoon bow --------------------------------------------------
  const L = 17.7, TH = 0.07, DECK = 1.40, SD = 2.60;      // L between the transom and the stem's foot; the well deck; the sheer (side decks and poop)
  const NSEG = 24;
  const RAKE = 0.30;                                      // the bow leans forward 0.30 m at the sheer: LOA 18.0
  const LOA = L + RAKE;
  const DWL = 0.95;                                       // the waterline she floats at, loaded for the island (no flotation row yet: this becomes it). Light, about 0.65 (an estimate)
  // ---- offsets table: stern(0) -> bow(8). [sheerHalf, bottomHalf, depth, keelZ] (m); sheerZ = kz+depth = 2.60 all along ----
  // a full box amidships (max beam 6.2 m), a flat floor, the bottom rising to the bow so she takes the beach
  const T = [
    [2.95,2.50,2.40,0.20],   // 0 transom
    [3.10,2.80,2.55,0.05],   // 1
    [3.10,2.85,2.60,0.00],   // 2
    [3.10,2.85,2.60,0.00],   // 3
    [3.10,2.85,2.60,0.00],   // 4 amidships
    [3.10,2.85,2.60,0.00],   // 5
    [3.10,2.80,2.55,0.05],   // 6
    [3.02,2.55,2.25,0.35],   // 7 the bottom rises
    [2.80,2.30,1.75,0.85],   // 8 the bow, its foot just under the waterline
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
  const YS = -L/2, YW0 = -3.40;                           // the transom; the break of the poop (the well runs forward of it)
  const WX = 2.15, RW = 1.85, YP = 8.45;                  // the well's half breadth; the ramp opening's; where the ramp posts begin
  const YH = +yAtU(1,DECK).toFixed(3), PZ = 3.05;         // the ramp's hinge line (the bow at the well deck); the ramp posts' heads
  const ZB = [0, 1.08, 2.28, 2.40, SD];                   // the shell's bands by height: boot to 1.08, topsides, the stripe, the sheer strake
  const BMAT = [['boot',0.3,0],['hull',1.0,0],['cove',0.9,0.01],['hull',1.0,0]];
  const bandFr=(u,k)=> k===0 ? 0 : k===4 ? 1 : fracAt(station(u),ZB[k]);
  const shellQuad=(side,i,k)=>{ const u0=i/NSEG, u1=(i+1)/NSEG;
    return [skin(side,u0,bandFr(u0,k)),skin(side,u1,bandFr(u1,k)),skin(side,u1,bandFr(u1,k+1)),skin(side,u0,bandFr(u0,k+1))]; };
  const hs=(y)=>halfAt(y,SD-0.002);                       // the sheer's half breadth at world y
  // the wheelhouse (level bridge) on the poop; under the poop, in the hull, the mess (level below)
  const HXw = 1.70, WYa = -7.40, FYb = -4.30, FYt = -4.55;
  const WZ0 = SD, WZ1 = 4.80, ROOFZ = 4.86;
  const xwz=(z)=> HXw;                                    // plumb sides
  const yFront=(z)=> FYb + (FYt-FYb)*(z-WZ0)/(WZ1-WZ0);   // the front rakes aft as it rises
  const BL = { sole:0.50, ceil:SD-0.10, hx:2.30, y0:-7.60, y1:-3.60 };
  const WDOOR = { id:'wheelhouse_door', kind:'hinge', face:'aft', y:WYa, x0:-0.10, x1:0.60, z0:WZ0+0.05, z1:4.55,
                  hinge:'starboard', swingDeg:105, maxDeg:105, clearAt:0.60, sillZ:WZ0, lv:'bridge' };
  const DOOR = WDOOR, LEAVES = [WDOOR];
  const BR_F = +(WZ0+0.02).toFixed(2);                    // the wheelhouse's sole, on the poop plate
  // the stair inside, from the wheelhouse down to the mess, descending forward along the starboard side
  const ST_DN = { x0:0.80, x1:1.55, y0:-6.70, y1:-4.80, z0:BR_F, z1:BL.sole, n:10 };
  // the stair outside, from the well up to the poop, on the port side at the break, climbing aft
  const ST_W = { x0:-WX, x1:-1.45, y0:-1.60, y1:YW0, n:6 };
  // the helm: the cruiser's seated fit (30 of 30 on character rig 10.3), as the side dragger carries it
  const CONSOLE_Y = -5.05;
  const WHEEL_HUB = { x:-0.30, y:CONSOLE_Y-0.18, z:BR_F+0.79 };
  const WHEEL_GEO = { rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };
  const HELM  = { x:-0.30, y:CONSOLE_Y-0.60, z:BR_F+0.51 };
  const PILOT = { x:-0.30, y:CONSOLE_Y-0.16, z:BR_F };
  const CHART = { x1:-1.02, y0:-7.25, y1:-6.65 };         // the chart table, in the wheelhouse's port after corner
  const GZ0 = WZ0+1.05, GZ1 = WZ0+1.90;
  const W_FRONT = [[-1.55,-0.60],[-0.45,0.45],[0.60,1.55]];
  const W_SIDE  = [[-7.05,-6.25],[-6.05,-5.25],[-5.05,-4.66]];
  const W_AFT   = [[-1.50,-0.40],[0.90,1.50]];
  const MAST = { y:-6.90, zt:ROOFZ+2.30, xtree:ROOFZ+1.50 };
  // the gear
  const RAMP = { hw:RW-0.04, len:3.00, th:0.12, upDeg:78, downDeg:-12 };   // -12 deg is as low as it hangs; on a beach its toe rests on the sand near the waterline, about 9 deg (1 in 6.5)
  const CRANE = { x:1.95, y:-3.72, zc:SD+1.45, boom:3.30, jib:[0.50,2.30], slew:[0,40], elev:[6,30], knuckle:[0,40], hookZ:DECK+1.60 };
  const KEDGE = { y:-8.50 };                              // the kedge winch on the taffrail: she hauls herself off the beach by it
  const RAFT = { x:1.60, y:-8.50 };
  const BOLL = [ ['bow',7.60], ['mid',1.50], ['quarter',-8.30] ].map(([id,y])=>({ id, y, x:+(hs(y)-0.30).toFixed(3) }));
  const TYRES = [-6.60,-2.40,1.80,5.20];
  // the sample load, forward from the break: a fuel tank on its skid, drums, six pallets, a tractor at the ramp
  const TANK = { x:0.80, y:-1.55, r:0.60, hl:1.20, z:DECK+0.26 };
  const DRUMS = [[-0.95,-0.35],[-0.33,-0.35],[-0.95,0.27],[-0.33,0.27],[-1.55,0.55],[-1.55,-0.10]];
  const DRUM = { r:0.29, h:0.88 };
  const PALLETS = [[-0.80,1.90,1.00,'cream'],[0.80,1.90,1.20,'wood'],[-0.80,3.30,1.20,'buff'],[0.80,3.30,0.90,'cream'],[-0.80,4.70,0.80,'wood'],[0.80,4.70,1.10,'cream']];
  const PAL = { hw:0.50, hl:0.60, base:0.15 };            // a GMA pallet lying fore and aft: 1.0 m across by 1.2 m
  const TRAC = { y0:5.95, y1:8.20, rearY:6.50, frontY:7.85, rearR:0.62, frontR:0.36 };
  const TIES = { xs:[-1.75,-0.60,0.60,1.75], y0:-2.6, y1:8.0, step:1.325 };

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
    const bollard=(x,y,z,mat)=>{ boxF([x,y,z+0.03],[0.12,0.26,0.03],mat||'iron',0.1,-0.02);
      for(const dy of [-0.14,0.14]) cylF([x,y+dy,z+0.05],[x,y+dy,z+0.36],0.065,6,mat||'iron',0.3,0,1,0.08); };

    // ================= THE HULL =======================================================================
    TAG('hull','shell');
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++) for(let k=0;k<BMAT.length;k++)
      fo(shellQuad(side,i,k),BMAT[k][0],BMAT[k][1],BMAT[k][2],[side,0,0]);
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG;
      fo([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'boot',-1.0,0,[0,0,-1]); }
    for(let k=0;k<BMAT.length;k++)                         // the transom
      fo([skin(-1,0,bandFr(0,k)),skin(1,0,bandFr(0,k)),skin(1,0,bandFr(0,k+1)),skin(-1,0,bandFr(0,k+1))],BMAT[k][0],BMAT[k][1]-0.5,BMAT[k][2],[0,-1,0]);
    { const fD=fracAt(station(1),DECK), f1=bandFr(1,1);   // the bow's flat, from its foot to the well deck, under the ramp
      fo([skin(-1,1,0),skin(1,1,0),skin(1,1,f1),skin(-1,1,f1)],'boot',0.55,0,[0,1,0]);
      fo([skin(-1,1,f1),skin(1,1,f1),skin(1,1,fD),skin(-1,1,fD)],'hull',1.25,0,[0,1,0]); }
    for(const s of [-1,1]){                               // the ramp posts: the side boxes' forward ends, carried up to the wires' sheaves
      fo([[s*RW,yAtU(1,DECK),DECK],skZ(s,1,DECK),skZ(s,1,SD),[s*RW,yAtU(1,SD),SD]],'hull',1.25,0,[0,1,0]);
      boxF([s*(RW+0.45),8.78,(SD+PZ)/2],[0.45,0.33,(PZ-SD)/2],'hull',0.4);
      cylF([s*(RW+0.25),8.60,PZ+0.10],[s*(RW+0.25),8.96,PZ+0.10],0.13,8,'steel',-0.2,0,2,null,0.4); }

    TAG('hull','trim');
    // ---- the rub rail: heavy black belting under the sheer, quarter to bow ------------------------------
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){
      const u0=i/NSEG, u1=(i+1)/NSEG, za=SD-0.24, zb=SD-0.04, o=0.07;
      const a0=onHull(side,u0,za,o), a1=onHull(side,u1,za,o), b0=onHull(side,u0,zb,o), b1=onHull(side,u1,zb,o);
      fo([a0,a1,b1,b0],'blk',1.6,0.02,[side,0,0]);
      fo([b0,b1,onHull(side,u1,zb,0),onHull(side,u0,zb,0)],'blk',2.4,0.02,[0,0,1]);
    }
    for(const side of [-1,1]){
      // tyre fenders hung along the topsides on their lanyards
      for(const y of TYRES){ const u=uOf(y), zc=1.78;
        fo(ngon(8,0.36,(a,b)=>onHull(side,u+a/L,zc+b,0.10)),'blk',1.2,0.04,[side,0,0]);
        fo(ngon(8,0.15,(a,b)=>onHull(side,u+a/L,zc+b,0.11)),'dark',0.4,0.05,[side,0,0]);
        fo([onHull(side,u-0.025/L,zc+0.34,0.10),onHull(side,u+0.025/L,zc+0.34,0.10),onHull(side,u+0.025/L,SD-0.24,0.10),onHull(side,u-0.025/L,SD-0.24,0.10)],'cove',-0.6,0.04,[side,0,0]); }
      // draft marks at the stern and the bow; her number on the bow, in blocks
      for(const uc of [0.045,0.955]) for(let k=0;k<3;k++){ const z0=1.20+k*0.26, du=0.12/L;
        fo([onHull(side,uc-du,z0,0.012),onHull(side,uc+du,z0,0.012),onHull(side,uc+du,z0+0.12,0.012),onHull(side,uc-du,z0+0.12,0.012)],'cove',0.2,0.03,[side,0,0]); }
      [0.868,0.888,0.908].forEach((uc)=>{ const du=0.13/L, z=1.86;
        fo([onHull(side,uc-du,z-0.20,0.012),onHull(side,uc+du,z-0.20,0.012),onHull(side,uc+du,z+0.20,0.012),onHull(side,uc-du,z+0.20,0.012)],'cove',0.4,0.03,[side,0,0]); });
      // the well's freeing ports through the side boxes, just over the well deck
      for(const y of [-0.6,2.9,6.2]){ const u=uOf(y), du=0.30/L;
        fo([onHull(side,u-du,DECK+0.04,0.012),onHull(side,u+du,DECK+0.04,0.012),onHull(side,u+du,DECK+0.20,0.012),onHull(side,u-du,DECK+0.20,0.012)],'blk',-0.4,0.03,[side,0,0]); }
    }
    // the kedge anchor housed on the transom
    fo([[-0.09,YS-0.03,1.55],[0.09,YS-0.03,1.55],[0.09,YS-0.03,2.50],[-0.09,YS-0.03,2.50]],'iron',0.6,0.04,[0,-1,0]);
    fo([[-0.50,YS-0.04,1.42],[0.50,YS-0.04,1.42],[0.32,YS-0.04,1.66],[-0.32,YS-0.04,1.66]],'iron',0.3,0.05,[0,-1,0]);

    // ================= THE SIDE DECKS: the side boxes' tops, from the break to the ramp posts ==========
    TAG('main_deck','floor',{ blk:'fit' });
    { const N=16;
      for(const side of [-1,1]) for(let i=0;i<N;i++){ const y0=lerp(YW0,YP,i/N), y1=lerp(YW0,YP,(i+1)/N);
        fo([[side*WX,y0,SD],[side*hs(y0),y0,SD],[side*hs(y1),y1,SD],[side*WX,y1,SD]],'deck',0.15,0,[0,0,1]); } }
    // ---- the well deck: plate from the break to the hinge, a worn road down its middle, tie-down points ----
    for(const [xa,xb,b] of [[-WX,-1.15,-0.35],[-1.15,1.15,-0.65],[1.15,WX,-0.35]]) pZ(F,1,DECK,xa,xb,YW0,YP,'deck',b);
    pZ(F,1,DECK,-RW,RW,YP,YH+0.02,'deck',-0.65);
    for(const s of [-1,1]) pZ(F,1,DECK,s*RW,s*WX,YP-0.001,YP,'deck',-0.35);
    for(const x of TIES.xs) for(let y=TIES.y0; y<=TIES.y1+1e-6; y+=TIES.step) pZ(F,1,DECK+0.004,x-0.08,x+0.08,y-0.08,y+0.08,'blk',1.0,0.01);
    TAG('main_deck','wall',{ wood:'trim' });
    for(const side of [-1,1]){
      pX(F,-side,side*WX,YW0,YP,DECK,SD,'deck',-0.9);                                   // the well's side
      pY(F,-1,YP,Math.min(side*RW,side*WX),Math.max(side*RW,side*WX),DECK,SD,'deck',-0.7);
      pX(F,-side,side*RW,YP,YH+0.02,DECK,SD,'deck',-0.9);
      for(const z of [DECK+0.45,DECK+0.90]) F.push.apply(F, slab([side*(WX-0.04),(YW0+YP)/2,z],[0.04,(YP-YW0)/2-0.15,0.07],'wood',0.6,-0.2));   // timber rubbing bands down the well
      pZ(F,1,SD+0.10,Math.min(side*WX,side*(WX+0.07)),Math.max(side*WX,side*(WX+0.07)),YW0,YP,'deck',0.9);   // the coaming along the well's edge
      pX(F,side,side*(WX+0.07),YW0,YP,SD,SD+0.10,'deck',0.2); pX(F,-side,side*WX,YW0,YP,SD,SD+0.10,'deck',-0.9);
    }
    pY(F,1,YW0,-WX,WX,DECK,SD,'cream',-0.3);                                            // the break: the poop's front
    TAG('main_deck','fit',{ deck:'trim' });
    for(const s of [-1,1]){
      for(const B of BOLL) if(B.y>YW0) bollard(s*B.x,B.y,SD);
      const P=[]; for(let y=YW0+0.05; y<YP-0.2; y+=1.46) P.push([s*(hs(y)-0.10),y,SD]);                    // the side decks' outboard rails
      rail(P,0.95,'steel',(i)=>Math.abs(P[i][1]+P[i+1][1]-2*BOLL[1].y)<1.5 || Math.abs(P[i][1]+P[i+1][1]-2*BOLL[0].y)<1.5);
      for(const y of [-1.2,4.4]) boxF([s*(WX+0.42),y,SD+0.05],[0.24,0.30,0.05],'deck',0.9);               // the side boxes' flush hatches
      cylF([s*(WX+0.40),6.6,SD],[s*(WX+0.40),6.6,SD+0.42],0.09,6,'cream',0.2,0,1,0.13);                    // a vent
    }
    // ---- the stair from the well to the poop, on the port side at the break ------------------------------
    { const A=ST_W, run=(A.y1-A.y0)/A.n, rise=(SD-DECK)/A.n, xm=(A.x0+A.x1)/2, hx=(A.x1-A.x0)/2;
      for(let k=1;k<=A.n;k++) F.push.apply(F, slab([xm,A.y0+(k-0.5)*run,DECK+k*rise-0.02],[hx,Math.abs(run)/2,0.02],'deck',0.9,-0.6));
      fo([[A.x1,A.y0,DECK],[A.x1,A.y1,SD-0.02],[A.x1,A.y1,DECK]],'iron',0.5,0,[1,0,0]);
      rail([[A.x1-0.03,A.y0,DECK],[A.x1-0.03,(A.y0+A.y1)/2,(DECK+SD)/2],[A.x1-0.03,A.y1,SD]],0.95,'steel'); }

    // ================= THE POOP (level house: it lifts over the mess) ====================================
    TAG('house','floor');
    { const N=8;
      for(let i=0;i<N;i++){ const y0=lerp(YS,YW0,i/N), y1=lerp(YS,YW0,(i+1)/N);
        fo([[-hs(y0),y0,SD],[hs(y0),y0,SD],[hs(y1),y1,SD],[-hs(y1),y1,SD]],'deck',0.15,0,[0,0,1]); } }
    TAG('house','fit',{ cream:'tall' });
    { const P=[];                                                                        // rails: down each side, across the stern, along the break
      for(const y of [YW0+0.05,-4.9,-6.4,-7.8]) P.push([-(hs(y)-0.10),y,SD]);
      for(const x of [-2.75,-1.40,0,1.40,2.75]) P.push([x,YS+0.10,SD]);
      for(const y of [-7.8,-6.4,-4.9,YW0+0.05]) P.push([hs(y)-0.10,y,SD]);
      rail(P,0.95,'steel',(i)=>i===3||i===8);                                            // open at the quarters: the mooring lines' leads
      rail([[ST_W.x1+0.10,YW0-0.06,SD],[-0.2,YW0-0.06,SD],[1.2,YW0-0.06,SD],[WX,YW0-0.06,SD]],0.95,'steel');   // along the break, open at the stair's head
      for(const s of [-1,1]) bollard(s*BOLL[2].x,BOLL[2].y,SD);
      // the kedge winch on the taffrail: a drum between two cheeks, its wire over the stern
      boxF([0,KEDGE.y,SD+0.05],[0.36,0.22,0.05],'iron',0.2,-0.02);
      for(const s of [-1,1]) boxF([s*0.27,KEDGE.y,SD+0.26],[0.04,0.18,0.18],'iron',0.5);
      cylF([-0.23,KEDGE.y,SD+0.30],[0.23,KEDGE.y,SD+0.30],0.15,8,'steel',-0.6,0,0);
      // the liferaft canister in its cradle on the starboard quarter
      for(const x of [RAFT.x-0.22,RAFT.x+0.22]) boxF([x,RAFT.y,SD+0.07],[0.04,0.18,0.07],'iron',0.3);
      cylF([RAFT.x-0.45,RAFT.y,SD+0.34],[RAFT.x+0.45,RAFT.y,SD+0.34],0.22,8,'cream',0.2,0,2,null,0.5);
      // the stern light on its post at the taffrail
      tubeF([-0.70,YS+0.10,SD],[-0.70,YS+0.10,SD+1.00],0.022,'steel',0.1); boxF([-0.70,YS+0.07,SD+1.04],[0.06,0.05,0.07],'cream',1.2);
    }

    // ================= THE WHEELHOUSE (level bridge) =======================================================
    TAG('bridge','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit' });
    (function(){ const D=WDOOR;
      fo([[-HXw,WYa,WZ0],[-HXw,WYa,WZ1],[-HXw,FYt,WZ1],[-HXw,FYb,WZ0]],'cream',-0.1,0,[-1,0,0]);
      fo([[HXw,WYa,WZ0],[HXw,FYb,WZ0],[HXw,FYt,WZ1],[HXw,WYa,WZ1]],'cream',-0.1,0,[1,0,0]);
      fo([[-HXw,FYt,WZ1],[HXw,FYt,WZ1],[HXw,FYb,WZ0],[-HXw,FYb,WZ0]],'cream',0.2,0,[0,1,0.17]);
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
      // sidelights on their screens: red to port, green to starboard (no green ramp: the glass's)
      for(const side of [-1,1]){ boxF([side*(HXw+0.16),-5.60,4.52],[0.14,0.28,0.02],'iron',0.3); pX(F,side,side*(HXw+0.04),-5.88,-5.32,4.52,4.76,'iron',0.6,0.03);
        boxF([side*(HXw+0.16),-5.60,4.62],[0.07,0.08,0.07],side<0?'safe':'glas',side<0?0.6:1.5); }
      // a lifering in its cradle on each side wall, under the windows
      for(const side of [-1,1]){ const P=(r,a)=>[side*(HXw+0.06),-6.65+r*Math.cos(a),3.20+r*Math.sin(a)];
        for(let k=0;k<8;k++){ const a0=2*Math.PI*k/8, a1=2*Math.PI*(k+1)/8; fo([P(0.16,a0),P(0.34,a0),P(0.34,a1),P(0.16,a1)],k%2?'safe':'cream',k%2?0.3:0.6,0.05,[side,0,0]); } }
    })();
    // ---- the wheelhouse top (level top): the roof and its brow over the windscreen, then what stands on it ----
    TAG('top','roof');
    { const x=HXw+0.14, ya=WYa-0.14, yf=FYb+0.30;
      pZ(F,1,ROOFZ,-x,x,ya,yf,'cream',0.45);
      pY(F,-1,ya,-x,x,WZ1,ROOFZ,'cream',0.3); pY(F,1,yf,-x,x,WZ1,ROOFZ,'cream',0.6);
      pX(F,-1,-x,ya,yf,WZ1,ROOFZ,'cream',0.3); pX(F,1,x,ya,yf,WZ1,ROOFZ,'cream',0.3);
      pZ(F,-1,WZ1,-x,x,ya,yf,'cream',-1.8); }
    TAG('top','fit',{ buff:'rig' });
    (function(){ const z=ROOFZ;
      // the deck floods under the brow, the searchlight, the horn, a whip aerial, the exhaust, the radar on the mast
      for(const xx of [-1.05,1.05]) boxF([xx,FYb+0.24,z+0.09],[0.16,0.07,0.09],'steel',0.6);
      cylF([0.95,-4.85,z],[0.95,-4.85,z+0.28],0.05,5,'steel',0,0,0); cylF([0.95,-4.98,z+0.40],[0.95,-4.68,z+0.40],0.14,8,'steel',-0.1,0,2,null,0.2);
      cylF([-0.95,-5.15,z+0.15],[-0.95,-4.65,z+0.15],0.055,6,'steel',0.1,0,1,0.10);
      tubeF([-(HXw-0.12),-7.20,z],[-(HXw-0.12),-7.30,z+2.2],0.018,'steel',0.2); boxF([-(HXw-0.12),-7.20,z+0.06],[0.05,0.05,0.06],'iron',0.3);
      cylF([1.25,-7.05,z],[1.25,-7.05,z+0.95],0.13,8,'iron',0.8,0,0); cylF([1.25,-7.05,z+0.95],[1.25,-7.15,z+1.20],0.11,8,'blk',1.6,0,1,null,0.4);
      // the mast: a yellow pole, its crosstree, the radar on a bracket, the masthead light
      cylF([0,MAST.y,z],[0,MAST.y,MAST.zt],0.08,6,'buff',0,0,1,0.05);
      tubeF([-0.80,MAST.y,MAST.xtree],[0.80,MAST.y,MAST.xtree],0.035,'buff',0.1);
      boxF([0,MAST.y+0.30,z+0.86],[0.07,0.30,0.03],'steel',0.2); cylF([0,MAST.y+0.50,z+0.89],[0,MAST.y+0.50,z+1.03],0.10,6,'steel',0,0,1);
      boxF([0,MAST.y+0.50,z+1.10],[0.66,0.07,0.06],'cream',0.6);                                             // the scanner
      boxF([0,MAST.y-0.14,MAST.zt-0.02],[0.07,0.07,0.08],'cream',1.0);
      for(const s of [-1,1]) tubeF([s*0.80,MAST.y,MAST.xtree],[s*(HXw-0.05),MAST.y-0.45,z],0.014,'steel',-0.3);
    })();
    TAG();
  })();

  // ================= THE PARTS THAT MOVE =================================================================
  const r3=(v)=>Math.round(v*1000)/1000;
  const pushAll=(out,a)=>{ for(const f of a) out.push(f); };
  // ---- the bow ramp (tag 2; state ramp 0..1): hinged on the well deck's forward edge between the ramp posts; up and
  //      dogged it leans 12 deg forward of plumb and closes the bow, down it lies 16 deg below the deck on the beach
  const rampAngle=(t)=>lerp(RAMP.upDeg,RAMP.downDeg,t)*DEG;
  const rampTip=(t)=>{ const a=rampAngle(t); return { x:0, y:YH+RAMP.len*Math.cos(a), z:DECK+RAMP.len*Math.sin(a) }; };
  function rampFaces(t, out){
    const from=out.length, a=rampAngle(t), c=Math.cos(a), sn=Math.sin(a), R=RAMP, hw=R.hw, len=R.len;
    const P=(x,s,o)=>[x, YH+s*c-o*sn, DECK+s*sn+o*c];     // s along the ramp from its hinge, o off its inner (upper) face
    const up=[0,-sn,c], fw=[0,c,sn];
    faceO(out,[P(-hw,0,0),P(hw,0,0),P(hw,len,0),P(-hw,len,0)],'deck',-0.2,0,up);                              // the road
    faceO(out,[P(-hw,0,-R.th),P(hw,0,-R.th),P(hw,len,-R.th),P(-hw,len,-R.th)],'hull',0.9,0,[0,sn,-c]);        // the outside: the bow's paint
    for(const s of [-1,1]) faceO(out,[P(s*hw,0,-R.th),P(s*hw,len,-R.th),P(s*hw,len,0.16),P(s*hw,0,0.16)],'hull',0.2,0,[s,0,0]);
    faceO(out,[P(-hw,len,-R.th),P(hw,len,-R.th),P(hw,len,0),P(-hw,len,0)],'iron',0.5,0,fw);                   // the toe
    { const o=-R.th-0.05, n=[0,sn,-c];                                                                         // the outside's stiffeners: three girders and two cross webs, and the toe's wearing plate
      for(const x of [-hw*0.62,0,hw*0.62]) faceO(out,[P(x-0.09,0.10,o),P(x+0.09,0.10,o),P(x+0.09,len-0.34,o),P(x-0.09,len-0.34,o)],'hull',-0.6,0.01,n);
      for(const sv of [len*0.34,len*0.66]) faceO(out,[P(-hw+0.06,sv-0.07,o),P(hw-0.06,sv-0.07,o),P(hw-0.06,sv+0.07,o),P(-hw+0.06,sv+0.07,o)],'hull',-0.6,0.01,n);
      faceO(out,[P(-hw,len-0.30,o),P(hw,len-0.30,o),P(hw,len,o),P(-hw,len,o)],'iron',0.6,0.01,n); }
    for(let s=0.30; s<len-0.2; s+=0.42)                                                                       // the tread bars
      faceO(out,[P(-hw+0.26,s,0.02),P(hw-0.26,s,0.02),P(hw-0.26,s+0.12,0.02),P(-hw+0.26,s+0.12,0.02)],'deck',1.3,0.02,up);
    for(const s of [-1,1]){                                                                                   // the side girders, the hinge lugs, the wires to the posts
      faceO(out,[P(s*(hw-0.14),0.05,0.16),P(s*hw,0.05,0.16),P(s*hw,len,0.16),P(s*(hw-0.14),len,0.16)],'hull',1.2,0,up);
      faceO(out,[P(s*(hw-0.14),0.05,0),P(s*(hw-0.14),len,0),P(s*(hw-0.14),len,0.16),P(s*(hw-0.14),0.05,0.16)],'hull',-0.4,0,[-s,0,0]);
      faceO(out,[P(s*(hw-0.14),len,0),P(s*hw,len,0),P(s*hw,len,0.16),P(s*(hw-0.14),len,0.16)],'hull',0.6,0,fw);
      pushAll(out, box([s*1.05,YH-0.02,DECK+0.02],[0.16,0.10,0.07],'iron',0.3,0.02));
      pushAll(out, tube(P(s*(hw-0.07),len*0.80,0.18),[s*(RW+0.25),8.78,PZ+0.12],0.022,'steel',-0.3)); }
    stampTags(out, from, out.length, 'main_deck', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=2;
  }
  // ---- the crane (tag 3; state crane 0..1): a knuckle-boom on a column at the poop's forward starboard corner.
  //      0 stowed, its boom lying forward along the starboard side over the well's edge; 1 slewed out over the well,
  //      topped up, the jib run out and the hook down over the load
  function cranePose(t){
    const C=CRANE, ps=lerp(C.slew[0],C.slew[1],t)*DEG, e=lerp(C.elev[0],C.elev[1],t)*DEG, k=e-lerp(C.knuckle[0],C.knuckle[1],t)*DEG, jl=lerp(C.jib[0],C.jib[1],t);
    const d=[-Math.sin(ps),Math.cos(ps)], A=[C.x,C.y,C.zc];
    const B=[A[0]+C.boom*Math.cos(e)*d[0], A[1]+C.boom*Math.cos(e)*d[1], A[2]+C.boom*Math.sin(e)];
    const Tp=[B[0]+jl*Math.cos(k)*d[0], B[1]+jl*Math.cos(k)*d[1], B[2]+jl*Math.sin(k)];
    return { A, B, tip:Tp, hook:[Tp[0],Tp[1],lerp(Tp[2]-0.45,C.hookZ,t)], d };
  }
  function craneFaces(t, out){
    const from=out.length, C=CRANE, Q=cranePose(t);
    pushAll(out, cyl([C.x,C.y,SD],[C.x,C.y,SD+0.10],0.30,8,'iron',0.2,0,1));                                  // the foot
    pushAll(out, cyl([C.x,C.y,SD+0.10],[C.x,C.y,C.zc-0.10],0.16,8,'buff',0,0,0));                             // the column
    pushAll(out, box([C.x,C.y,C.zc],[0.20,0.20,0.14],'buff',0.4));                                            // the slew head
    pushAll(out, cyl(Q.A,Q.B,0.11,6,'buff',-0.1,0,1,0.09));                                                   // the boom
    { const f=[C.x+Q.d[0]*0.20,C.y+Q.d[1]*0.20,SD+0.75], g=[lerp(Q.A[0],Q.B[0],0.42),lerp(Q.A[1],Q.B[1],0.42),lerp(Q.A[2],Q.B[2],0.42)-0.10];
      pushAll(out, cyl(f,g,0.06,6,'steel',0.3,0,0)); }                                                        // the topping ram
    pushAll(out, cyl(Q.B,Q.tip,0.08,6,'buff',0.2,0,1,0.065));                                                 // the jib
    pushAll(out, box(Q.B,[0.12,0.12,0.12],'iron',0.4));                                                       // the knuckle
    pushAll(out, tube([Q.tip[0],Q.tip[1],Q.tip[2]-0.05],[Q.hook[0],Q.hook[1],Q.hook[2]+0.12],0.016,'steel',-0.3));   // the whip
    pushAll(out, box(Q.hook,[0.07,0.07,0.12],'iron',0.5));                                                    // the hook block
    stampTags(out, from, out.length, 'rigging', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=3;
  }
  // ---- the sample load (tag 4; state load, drawn from 0.5): what she lands on the island in one tide ----
  function loadFaces(on, out){
    if(on<0.5) return;
    const from=out.length, z0=DECK;
    // the fuel tank on its skid: a white tank lying fore and aft, a red band, the filler on top
    { const Tk=TANK, zc=Tk.z+Tk.r;
      for(const s of [-1,1]) pushAll(out, box([Tk.x+s*0.42,Tk.y,z0+0.07],[0.07,Tk.hl+0.12,0.07],'iron',0.4));
      for(const dy of [-0.75,0.75]) pushAll(out, box([Tk.x,Tk.y+dy,z0+0.24],[0.50,0.08,0.11],'iron',0.2));
      pushAll(out, cyl([Tk.x,Tk.y-Tk.hl,zc],[Tk.x,Tk.y+Tk.hl,zc],Tk.r,10,'cream',0,0,2,null,0.6));
      pushAll(out, cyl([Tk.x,Tk.y-0.22,zc],[Tk.x,Tk.y+0.22,zc],Tk.r+0.012,10,'safe',0,0,0));
      pushAll(out, cyl([Tk.x,Tk.y+0.70,zc+Tk.r-0.04],[Tk.x,Tk.y+0.70,zc+Tk.r+0.12],0.11,6,'iron',0.6,0,1)); }
    // 205 L drums: four on a pallet, two loose beside it
    pushAll(out, slab([-0.64,-0.04,z0+0.075],[0.62,0.62,0.075],'wood',0.3,-0.4));
    DRUMS.forEach(([x,y],i)=>{ const zb=z0+(i<4?0.15:0), m=i===1||i===4?'safe':'steel';
      pushAll(out, cyl([x,y,zb],[x,y,zb+DRUM.h],DRUM.r,8,m,i%2?-0.2:-0.6,0,1,null,0.6));
      pushAll(out, cyl([x+0.12,y,zb+DRUM.h],[x+0.12,y,zb+DRUM.h+0.02],0.07,6,'iron',0.4,0.01,1)); });
    // six pallets of goods: a pallet, a wrapped stack on it, a strap over
    for(const [x,y,h,m] of PALLETS){
      pushAll(out, slab([x,y,z0+PAL.base/2],[PAL.hw,PAL.hl,PAL.base/2],'wood',-0.2,-0.9));
      pushAll(out, slab([x,y,z0+PAL.base+h/2],[PAL.hw-0.04,PAL.hl-0.04,h/2],m,0.5,0));
      faceO(out,[[x-0.06,y-PAL.hl+0.04,z0+PAL.base+h+0.004],[x+0.06,y-PAL.hl+0.04,z0+PAL.base+h+0.004],[x+0.06,y+PAL.hl-0.04,z0+PAL.base+h+0.004],[x-0.06,y+PAL.hl-0.04,z0+PAL.base+h+0.004]],'iron',0.6,0.01,[0,0,1]); }
    // a small tractor at the ramp, facing forward, first off: big wheels aft, a red hood, a roll bar
    { const Tr=TRAC, zr=z0+Tr.rearR, zf=z0+Tr.frontR;
      for(const s of [-1,1]){
        pushAll(out, cyl([s*0.52,Tr.rearY,zr],[s*0.92,Tr.rearY,zr],Tr.rearR,10,'blk',0.6,0,2,null,1.0));
        pushAll(out, cyl([s*0.925,Tr.rearY,zr],[s*0.94,Tr.rearY,zr],0.26,8,'buff',0.2,0.01,1));
        pushAll(out, cyl([s*0.50,Tr.frontY,zf],[s*0.76,Tr.frontY,zf],Tr.frontR,8,'blk',0.6,0,2,null,1.0));
        pushAll(out, slab([s*0.72,Tr.rearY,zr+Tr.rearR+0.05],[0.24,0.50,0.03],'safe',0.4,-0.2));              // the mudguards
        pushAll(out, tube([s*0.44,Tr.rearY-0.30,z0+1.20],[s*0.44,Tr.rearY-0.30,z0+2.30],0.035,'iron',0.3)); }
      pushAll(out, tube([-0.44,Tr.rearY-0.30,z0+2.30],[0.44,Tr.rearY-0.30,z0+2.30],0.035,'iron',0.6));         // the roll bar
      pushAll(out, box([0,6.55,z0+0.85],[0.40,0.55,0.25],'safe',0.2));                                        // the frame and the seat's plinth
      pushAll(out, box([0,6.35,z0+1.22],[0.26,0.22,0.12],'blk',1.6));                                         // the seat
      pushAll(out, box([0,7.55,z0+1.02],[0.34,0.62,0.36],'safe',0.5));                                        // the hood
      pushAll(out, box([0,8.18,z0+0.98],[0.30,0.03,0.26],'iron',0.8));                                        // the grille
      pushAll(out, tube([0.22,7.30,z0+1.38],[0.22,7.30,z0+2.05],0.03,'iron',0.5));                            // the exhaust
      pushAll(out, tube([0,6.95,z0+1.10],[0,6.78,z0+1.55],0.025,'iron',0.3)); pushAll(out, box([0,6.76,z0+1.57],[0.17,0.03,0.03],'blk',1.8)); }
    stampTags(out, from, out.length, 'main_deck', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=4;
  }
  // ---- the leaf: a weather-tight steel door, hinged on a jamb, swinging aft (the side dragger's, verbatim) ----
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
    return { ramp:clamp01(+o.ramp||0), crane:clamp01(+o.crane||0), load:clamp01(+o.load||0),
             door:clamp01(+(o.doorOpen!=null?o.doorOpen:o.door)||0) };
  }
  const _asm=new Map();
  function assemble(s){
    const key=[r3(s.ramp),r3(s.crane),s.load>=0.5?1:0].join('|');
    if(_asm.has(key)) return _asm.get(key);
    const dyn=[], SH=[];
    rampFaces(s.ramp, dyn);
    craneFaces(s.crane, dyn);
    loadFaces(s.load, dyn);
    // cast shade along the key: the wheelhouse top's on the poop round the house
    { const xr=HXw+0.14, yra=WYa-0.14, yrf=FYb+0.30;
      SH.push({ v:[[-xr,yra,ROOFZ],[xr,yra,ROOFZ],[xr,yrf,ROOFZ],[-xr,yrf,ROOFZ]], z0:SD, steps:1, near:0.30, clip:[-2.9,2.9,YS+0.1,YW0] }); }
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
    const wear=(opts.wear!=null && opts.wear!==false) ? (opts.wear===true ? {} : opts.wear) : null;   // opt-in: absent, nothing moves
    let fl=A.F.concat(doorFaces(s.door)); if(wear) fl=fl.concat(wearFaces());
    return _toRGBA(_paint(fl, Object.assign({}, opts, wear ? { dir, mats:matsFor(opts, wear).MATS } : { dir }), true, A.SH));
  }
  // layers: painted WITH the hull, then masked to their own pixels (2 the ramp, 3 the crane, 4 the load)
  function layer(tagN){ return function(dir, opts){
    opts=norm(opts);
    const s=stateOf(opts), A=assemble(s);
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir, onlyTag:tagN}), true));
  }; }
  const renderRamp=layer(2), renderCrane=layer(3), renderLoad=layer(4);
  const _scr=(dir,opts,pts)=>{ const B=camBasis(Object.assign({}, norm(opts), {dir})); return pts.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return { x:p.sx, y:p.sy }; }); };
  // nav lights: sidelights on the wheelhouse sides, the stern light on its post at the taffrail, the masthead light
  // One lit wheelhouse. The flat window probe takes a single aft strip:
  // use the wider port pane, never a strip spanning the door between panes.
  const HOUSE = {
    soleZ:WZ0, door:WDOOR, hx:HXw, yAft:WYa, yFwd:FYb, roofZ:ROOFZ, eaveZ:WZ1,
    front:{ yBot:FYb, yTop:FYt, zBot:WZ0, glass:{ z0:GZ0, z1:GZ1, panes:W_FRONT } },
    sideGlass:{ z0:GZ0, z1:GZ1, runs:W_SIDE },
    aftGlass:{ x0:W_AFT[0][0], x1:W_AFT[0][1], z0:GZ0, z1:GZ1, panes:W_AFT }
  };
  const NAV = { port:{ x:-(HXw+0.16), y:-5.60, z:4.62 }, star:{ x:HXw+0.16, y:-5.60, z:4.62 }, stern:{ x:-0.70, y:YS+0.07, z:SD+1.04 }, mast:{ x:0, y:MAST.y-0.14, z:MAST.zt } };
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
  //   bridge  the wheelhouse: the console and the wheel, the helm chair, the chart table, the stair's well
  //   below   under the poop, in the hull: two berths athwartships to port, the mess table and its settee
  //           forward of them, the galley across the forward bulkhead to starboard, the head in the starboard
  //           after corner, the stair from the wheelhouse between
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
  const BW = { x:BL.hx, y0:BL.y0, y1:BL.y1, z0:BL.sole, zt:BL.ceil };
  const HEAD = { x0:1.60, y1:-6.10 };                     // the head: a compartment in the starboard after corner, its door on its forward side
  const GALLEY = { x0:0.30, y0:-4.15 };                   // the galley: the counter across the forward bulkhead, to starboard
  const MESS = { tx0:-1.60, tx1:-0.90, ty0:-4.90, ty1:-4.30, sx:-1.85, sy:-4.05 };   // the mess table; the settee's inboard and after edges
  // the berths: two, athwartships to port, heads outboard; x0 is the head
  const BERTHS = ['berth_aft','berth_fwd'].map((id,i)=>{ const y0=+(BL.y0+0.02+i*0.90).toFixed(2);
    return { id, x0:-BL.hx+0.03, x1:-0.10, y0, y1:+(y0+0.80).toFixed(2), top:BL.sole+0.55 }; });
  let _room=null, _wheel=null;
  function buildRooms(){
    const all=[], put=(arr,lv,ro)=>{ stampTags(arr,0,arr.length,lv,ro,null,true); for(const f of arr){ if(f.db==null) f.db=0; all.push(f); } };

    // ---------------- bridge: the wheelhouse -------------------------------------------------------------
    (function(){ const R=BR, D=WDOOR, fl=[], wl=[], ft=[], wh=[], z0=R.z0, zt=R.zt, zs=R.sill, Dn=ST_DN, yf0=R.yF(z0);
      // the sole, cut round the stair's well
      pZ(fl,1,z0,-R.x,Dn.x0,R.y0,yf0,'rm_lino',0.1); pZ(fl,1,z0,Dn.x0,Dn.x1,R.y0,Dn.y0,'rm_lino',0.1);
      pZ(fl,1,z0,Dn.x0,Dn.x1,Dn.y1,yf0,'rm_lino',0.1); pZ(fl,1,z0,Dn.x1,R.x,R.y0,yf0,'rm_lino',0.1);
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
      // the well and the stair down to the mess (its upper treads; the lower ones are the mess's), a screen inboard
      const zw=z0-1.05;
      pZ(ft,1,zw,Dn.x0,Dn.x1,Dn.y0,Dn.y1,'rm_cavity',-0.5);
      pY(ft,1,Dn.y0,Dn.x0,Dn.x1,zw,z0,'rm_cavity',0.4); pY(ft,-1,Dn.y1,Dn.x0,Dn.x1,zw,z0,'rm_cavity',0.2);
      pX(ft,1,Dn.x0,Dn.y0,Dn.y1,zw,z0,'rm_cavity',0.6); pX(ft,-1,Dn.x1,Dn.y0,Dn.y1,zw,z0,'rm_cavity',0.1);
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,Dn.z1,Dn.n,zw+0.2,Dn.z0,null);
      rbox(ft,Dn.x0-0.05,Dn.x0,Dn.y0,Dn.y1,z0,z0+0.95,'rm_join',0.5,0.1);
      // the console across the front, to port of the well: three bays, the helmsman's the middle one
      const zc=z0+0.95, yc=CONSOLE_Y, yb=R.yF(zc)-0.02, hx=WHEEL_HUB.x, xe=Dn.x0-0.12;
      rbox(ft,-R.x+0.04,hx-0.34,yc,yb,z0,zc,'rm_join',0.2,0); rbox(ft,hx+0.34,xe,yc,yb,z0,zc,'rm_join',0.2,0);
      rbox(ft,hx-0.34,hx+0.34,yc+0.14,yb,z0,zc,'rm_join',0.2,0); pY(ft,-1,yc+0.138,hx-0.30,hx+0.30,z0+0.04,z0+0.62,'rm_cavity',0.6);
      pZ(ft,1,zc+0.004,-R.x+0.06,xe-0.02,yc+0.16,yb-0.01,'iron',0.9);                                          // the instrument top
      rbox(ft,-1.48,-0.94,yc+0.18,yc+0.44,zc,zc+0.28,'iron',0.6,0.5); pY(ft,-1,yc+0.176,-1.43,-0.99,zc+0.04,zc+0.25,'glas',1.8,0.01);   // the radar
      rbox(ft,0.10,0.52,yc+0.20,yc+0.44,zc,zc+0.22,'iron',0.6,0.5); pY(ft,-1,yc+0.196,0.14,0.48,zc+0.04,zc+0.19,'glas',1.2,0.01);       // the sounder
      for(const f of cyl([hx,yc+0.36,zc],[hx,yc+0.36,zc+0.15],0.11,8,'steel',0.2,0,1,0.08,1.2)) ft.push(f);     // the compass
      rbox(ft,-0.90,-0.66,yc+0.20,yc+0.40,zc,zc+0.07,'steel',0.4,0);                                           // the engine levers
      for(const x of [-0.84,-0.72]){ rtube(ft,[x,yc+0.30,zc+0.07],[x,yc+0.22,zc+0.26],0.015,'steel',0.3); rbox(ft,x-0.03,x+0.03,yc+0.18,yc+0.24,zc+0.24,zc+0.30,'safe',0.6,0); }
      rmWheel(wh);
      // the helm chair on its pedestal
      const hs=HELM;
      rbox(ft,hs.x-0.06,hs.x+0.06,hs.y-0.02,hs.y+0.10,z0,hs.z-0.08,'steel',0,-0.2);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.22,hs.y+0.22,hs.z-0.09,hs.z,'rm_blanket',0.5,0);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.30,hs.y-0.22,hs.z-0.09,hs.z+0.55,'rm_blanket',0.5,0.2);
      for(const s of [-1,1]) rbox(ft,hs.x+s*0.27-0.03,hs.x+s*0.27+0.03,hs.y-0.26,hs.y+0.14,hs.z+0.16,hs.z+0.21,'iron',0.6,0);
      // the chart table in the port after corner: the chart, drawers under
      const zc2=z0+0.95, C=CHART;
      rbox(ft,-R.x,C.x1,C.y0,C.y1,z0,zc2,'rm_join',0.5,0);
      pZ(ft,1,zc2+0.004,-R.x+0.04,C.x1-0.04,C.y0+0.05,C.y1-0.05,'rm_linen',0.4); pZ(ft,1,zc2+0.008,C.x1-0.27,C.x1-0.09,C.y0+0.12,C.y1-0.12,'glas',2.2);
      for(const z of [0.30,0.60]) pX(ft,1,C.x1+0.004,C.y0+0.05,C.y1-0.05,z0+z-0.012,z0+z+0.012,'rm_join',-1.6);
      // the radio on the aft wall to port of the door, the extinguisher by the door
      rbox(ft,-0.95,-0.35,R.y0,R.y0+0.16,z0+1.05,z0+1.35,'iron',0.6,0.4); pY(ft,1,R.y0+0.164,-0.90,-0.40,z0+1.09,z0+1.31,'steel',-0.4,0.01);
      rbox(ft,0.66,0.78,R.y0,R.y0+0.12,z0+0.20,z0+0.68,'safe',0.6,0.2);
      put(fl,'bridge','floor'); put(wl,'bridge','lining'); put(ft,'bridge','fit'); put(wh,'bridge','fit'); _wheel=wh;
    })();

    // ---------------- below: the mess, the berths, the galley corner, the head ----------------------------------
    (function(){ const R=BW, fl=[], wl=[], ft=[], tl=[], z0=R.z0, zt=R.zt, zd=z0+0.90, Dn=ST_DN, Hd=HEAD, G=GALLEY, M=MESS;
      pZ(fl,1,z0,-R.x,R.x,R.y0,R.y1,'rm_lino',-0.2);
      for(const x of [-0.9,0.7,1.7]) pZ(fl,1,z0+0.004,x-0.012,x+0.012,R.y0,R.y1,'rm_lino',-1.4);              // the lino's seams
      wallX(wl,1,-R.x,R.y0,R.y1,z0,zt,zd); wallX(wl,-1,R.x,R.y0,R.y1,z0,zt,zd); wallY(wl,1,R.y0,-R.x,R.x,z0,zt,zd); wallY(wl,-1,R.y1,-R.x,R.x,z0,zt,zd);
      // two berths athwartships down the port side, heads outboard
      for(const B of BERTHS){ const x0=B.x0, x1=B.x1, y0=B.y0, y1=B.y1, zb=B.top-0.10;
        rbox(ft,x0,x1,y0,y1,z0,zb,'rm_join',0,-0.1);
        rbox(ft,x0+0.03,x1-0.03,y0+0.03,y1-0.03,zb,B.top,'rm_linen',0.3,-0.4);
        rbox(ft,x0+0.10,x0+0.50,y0+0.12,y1-0.12,B.top,B.top+0.05,'rm_linen',1.0,-0.2);                          // the pillow
        pZ(ft,1,B.top+0.012,x0+0.78,x1-0.05,y0+0.04,y1-0.04,'rm_blanket',0.3); pZ(ft,1,B.top+0.016,x0+0.66,x0+0.80,y0+0.04,y1-0.04,'rm_linen',0.6);
        rbox(ft,x0,x1-0.30,y1,y1+0.03,zb,B.top+0.16,'rm_join',0.6,0.2);                                         // the bunk board
      }
      // the mess: a settee down the port side and across the forward bulkhead, the table in its corner
      const zs=z0+0.45;
      rbox(ft,-R.x,M.sx,BERTHS[1].y1+0.14,R.y1,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,-R.x+0.03,M.sx-0.03,BERTHS[1].y1+0.18,R.y1-0.03,'rm_blanket',0.3);
      rbox(ft,M.sx,-0.55,M.sy,R.y1,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,M.sx,-0.59,M.sy+0.04,R.y1-0.03,'rm_blanket',0.3);
      pX(ft,1,-R.x+0.03,BERTHS[1].y1+0.18,R.y1-0.03,zs,zs+0.42,'rm_blanket',-0.3); pY(ft,-1,R.y1-0.03,-R.x+0.03,-0.59,zs,zs+0.42,'rm_blanket',-0.5);
      rbox(ft,M.tx0,M.tx1,M.ty0,M.ty1,z0+0.70,z0+0.76,'rm_join',0.9,0.2);
      rbox(ft,(M.tx0+M.tx1)/2-0.07,(M.tx0+M.tx1)/2+0.07,(M.ty0+M.ty1)/2-0.07,(M.ty0+M.ty1)/2+0.07,z0,z0+0.70,'steel',0,-0.2);
      for(const [x,y,m] of [[-1.42,-4.74,'cream'],[-1.10,-4.46,'safe']]) rbox(ft,x-0.05,x+0.05,y-0.05,y+0.05,z0+0.76,z0+0.86,m,0.6,0);   // mugs
      // the galley corner: the range against the forward bulkhead, the counter and the sink to starboard of it, lockers over
      rbox(ft,G.x0,G.x0+0.80,G.y0,R.y1,z0,z0+0.90,'iron',0.6,0.4);
      pZ(ft,1,z0+0.905,G.x0+0.05,G.x0+0.75,G.y0+0.05,R.y1-0.04,'rm_stone',-0.2);
      for(const x of [G.x0+0.24,G.x0+0.58]) faceO(ft,ngon(8,0.11,(a,b)=>[x+a,-3.88+b,z0+0.91]),'iron',-0.3,0.01,[0,0,1]);
      rbox(ft,G.x0+0.16,G.x0+0.32,-3.96,-3.80,z0+0.91,z0+1.07,'steel',0.9,0.2);                                // the kettle
      pY(ft,-1,G.y0-0.004,G.x0+0.10,G.x0+0.70,z0+0.22,z0+0.62,'rm_cavity',0.8);                                // the oven door
      rbox(ft,G.x0+0.80,R.x,G.y0,R.y1,z0,z0+0.92,'rm_join',0,0); pZ(ft,1,z0+0.925,G.x0+0.80,R.x,G.y0,R.y1,'rm_stone',0.5);
      pZ(ft,1,z0+0.93,1.45,1.95,-4.03,-3.73,'steel',-0.8); pZ(ft,1,z0+0.932,1.50,1.90,-3.99,-3.77,'iron',0.6); // the sink
      rtube(ft,[1.70,-3.70,z0+0.93],[1.70,-3.80,z0+1.14],0.02,'steel',0.4);
      for(const x of [1.45,1.90]) pY(ft,-1,G.y0-0.004,x-0.012,x+0.012,z0+0.08,z0+0.88,'rm_join',-1.6);
      pY(ft,-1,R.y1-0.30,G.x0,R.x,z0+1.55,zt,'rm_join',-0.2); pZ(ft,-1,z0+1.55,G.x0,R.x,R.y1-0.30,R.y1,'rm_join',-1.2);   // the lockers over the counter
      // the stair from the wheelhouse: every tread, the handrail inboard
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,z0,Dn.n,z0,Dn.z0,Dn.x0+0.02);
      faceO(ft,[[Dn.x0,Dn.y0,zt-0.04],[Dn.x0,Dn.y1-0.20,z0],[Dn.x0,Dn.y0,z0]],'rm_join',-0.4,0,[-1,0,0]);
      faceO(ft,[[Dn.x1,Dn.y0,zt-0.04],[Dn.x1,Dn.y0,z0],[Dn.x1,Dn.y1-0.20,z0]],'rm_join',-0.6,0,[1,0,0]);
      pY(ft,-1,Dn.y0,Dn.x0,Dn.x1,z0,zt,'rm_join',-0.3);
      // the head: a painted compartment to the deckhead, its door on its forward side, a vent in the door
      rbox(tl,Hd.x0,R.x,R.y0,Hd.y1,z0,zt-0.02,'cream',0.3,-0.1);
      for(const x of [Hd.x0+0.06,R.x-0.08]) pY(tl,1,Hd.y1+0.004,x-0.012,x+0.012,z0+0.06,z0+1.84,'cream',-1.6,0.01);
      pY(tl,1,Hd.y1+0.004,Hd.x0+0.06,R.x-0.08,z0+1.84,z0+1.865,'cream',-1.6,0.01);
      pY(tl,1,Hd.y1+0.006,Hd.x0+0.20,R.x-0.22,z0+1.35,z0+1.55,'rm_cavity',1.2,0.01);
      pY(tl,1,Hd.y1+0.006,R.x-0.20,R.x-0.13,z0+0.90,z0+1.02,'steel',0.6,0.01);
      // an oilskin locker abaft the berths' feet, on the after bulkhead
      rbox(tl,0.02,0.60,R.y0,R.y0+0.34,z0,zt-0.02,'cream',0.3,-0.1);
      pY(tl,1,R.y0+0.344,0.30,0.324,z0+0.10,zt-0.12,'cream',-1.6,0.01);
      put(fl,'below','floor'); put(wl,'below','lining'); put(ft,'below','fit'); put(tl,'below','tall');
    })();
    return all;
  }
  function interiorFaces(){ if(!_room) _room=buildRooms(); return _room; }


  // ---- the hull layout's reads ----------------------------------------------------------------------------
  function faceList(state){ const o=state && typeof state==='object' ? state : {}; return assemble(stateOf(o)).F; }
  const PART_TAGS = { ramp:2, crane:3, load:4 };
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
  function matsFor(id, wear){
    const pal=palette(id && typeof id==='object' ? id : { scheme:id });
    if(wear!=null && wear!==false) return wearMatsFor(pal, wear===true ? {} : wear);   // the wear axis (absent: the table it always was)
    return nlMatsTable(pal.id, Object.assign({}, pal.mats, _rmMats), RM_MATS);
  }
  // how far a room's vertex stands outside the boat: the hull under the poop plate (inside the plating), or the
  // wheelhouse under its raked front. 0 inside either.
  function rmExcess(p){
    const x=Math.abs(p[0]), y=p[1], z=p[2], st=station(uAt(y,z));
    const hull=Math.max(x-halfAt(y,z,1), z-SD, st.kz-z, YS-y, y-YW0);
    const wheel=Math.max(x-xwz(z), WYa-y, y-yFront(z), WZ0-z, z-WZ1);
    return Math.max(0, Math.min(hull, wheel));
  }
  function fitCheck(tol){
    tol=tol==null?0.01:tol; let worst=0, at=null, outside=0, nv=0; const faces=interiorFaces();
    for(const f of faces) for(const p of f.v){ nv++; const e=rmExcess(p); if(e>tol) outside++; if(e>worst){ worst=e; at=[q3(p[0]),q3(p[1]),q3(p[2])]; } }
    return { tol, faces:faces.length, vertices:nv, outside, worst:q3(worst), worstAt:at };
  }

  const RIG_FILE='landingCraftIsoRig.js', EXPORT_SYMBOL='LandingCraftIso', HULL_ID='island_landing_craft', HULL_LABEL='Island landing craft · 18 m';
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
    doorSpec(WDOOR, 'the wheelhouse door, in its aft wall on the poop: weather-tight steel, hinged on its starboard jamb, swinging aft. '+
      'Shut until opened; E opens it. A '+q3(WDOOR.z0-WDOOR.sillZ)+' m coaming under it. keepClear is the swept arc: the leaf’s collider. The mess below is reached by the stair inside.'),
  ];
  WDOOR.clearAt = DOOR_SPECS[0].clearAt;

  // the sample load's stacks, as the well carries them (the game's cargo is its own props: these are where they stand)
  function cargoStacks(){
    const out=[{ id:'fuel_tank', kind:'tank_skid', x:TANK.x, y:TANK.y, z:DECK, w:q3(2*TANK.r), l:q3(2*TANK.hl+0.24), h:q3(TANK.z-DECK+2*TANK.r) },
      { id:'drum_pallet', kind:'pallet_gma', x:-0.64, y:-0.04, z:DECK, w:1.24, l:1.24, h:q3(0.15+DRUM.h), holds:'4 x 205 L drum' }];
    DRUMS.slice(4).forEach(([x,y],i)=>out.push({ id:'drum_loose_'+(i+1), kind:'drum_205l', x, y, z:DECK, w:q3(2*DRUM.r), l:q3(2*DRUM.r), h:DRUM.h }));
    PALLETS.forEach(([x,y,h],i)=>out.push({ id:'pallet_'+(i+1), kind:'pallet_gma', x, y, z:DECK, w:q3(2*PAL.hw), l:q3(2*PAL.hl), h:q3(PAL.base+h) }));
    out.push({ id:'tractor', kind:'vehicle', x:0, y:q3((TRAC.y0+TRAC.y1)/2), z:DECK, w:1.88, l:q3(TRAC.y1-TRAC.y0), h:2.30 });
    return out;
  }

  function geometry(){
    const W_=WHEEL_GEO, r=W_.rake*DEG, tip=rampTip(1);
    return {
      schema:'hidden-harbours/hull-geometry@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, units:'m', frame:NL_FRAME,
      ids:Object.assign({}, LV), roles:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:[
        { id:'main_deck', deck:'well_deck', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the cargo well, from the break of the poop at y '+YW0+' to the ramp’s hinge at y '+YH+', and the side decks either side of it at '+SD+': sky. The crane (level rigging) never lifts.' } },
        { id:'house', deck:'poop_deck', sole:SD, ceil:null, kind:'open', soleZ:SD, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the poop: the raised after deck round the wheelhouse, the mess’s lid. It is a level of its own so that it lifts, with its rails and fittings, under cut key below.' } },
        { id:'bridge', deck:'bridge', sole:BR.z0, ceil:q3(BR.zt), kind:'hard', soleZ:BR.z0, ceilingZ:q3(BR.zt),
          ceiling:{ kind:'hard', lid:'top', z:q3(BR.zt), of:'the wheelhouse top (level top): '+q3(BR.zt-BR.z0)+' m clear. It lifts under cut key bridge.' } },
        { id:'below', deck:'below', sole:BW.z0, ceil:q3(BW.zt), kind:'hard', soleZ:BW.z0, ceilingZ:q3(BW.zt),
          ceiling:{ kind:'hard', lid:'house, bridge, top', z:q3(BW.zt), of:'the poop plate: '+q3(BW.zt-BW.z0)+' m clear over the mess. The poop, the wheelhouse and its top lift under cut key below.' } },
        { id:'top', deck:'wheelhouse_top', sole:ROOFZ, ceil:null, kind:'open', soleZ:ROOFZ, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the wheelhouse top: the mast and the radar, the searchlight, the horn, the exhaust. Not a standing surface (see _excluded wheelhouse_top)' } },
      ],
      cutaway:{
        ghost:{ deck:[], bridge:['top'], below:['house','bridge','top'] },
        gate:{ deck:[], bridge:['top'], below:['house','bridge','top'] },
        shows:{ deck:null, bridge:'bridge', below:'below' },
        note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). Under bridge the wheelhouse top lifts and the wheelhouse is drawn. Under below the poop plate, the wheelhouse on it and its top lift, '+
          'and the mess is drawn in the hull under them. The hull, the well, the side decks, the ramp, the load and the crane (level rigging) never lift.',
      },
      door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
      parts:[
        { id:'wheel', group:'room', lv:'bridge', ro:'fit', hub:nlV([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]),
          axis:nlV([0,-Math.cos(r),Math.sin(r)]), rake_deg:W_.rake, radius:W_.rad,
          note:'the wheel stands in the wheelhouse, which is a room: partFaces(\'wheel\') returns its faces from interiorFaces(). It is drawn amidships; there is no steer state (as on the side dragger).' },
        { id:'ramp', group:'tag', tag:2, state:'ramp', lv:'main_deck', ro:'part', hinge:nlV([0,YH,DECK]), axis:[1,0,0], length:RAMP.len, width:q3(2*RAMP.hw),
          upDeg:RAMP.upDeg, downDeg:RAMP.downDeg, tipDown:nlV([tip.x,tip.y,tip.z]),
          note:'ramp 0..1: 0 the bow ramp is up and dogged, '+(90-RAMP.upDeg)+' deg forward of plumb; 1 it is down, '+(-RAMP.downDeg)+' deg below the well deck, its toe '+q3(DWL-tip.z)+' m under the waterline she floats at. It turns about its hinge line across the well deck’s forward edge.' },
        { id:'crane', group:'tag', tag:3, state:'crane', lv:'rigging', ro:'part', base:nlV([CRANE.x,CRANE.y,SD]), pivot:nlV([CRANE.x,CRANE.y,CRANE.zc]),
          boom:CRANE.boom, jib:CRANE.jib.slice(), slewDeg:CRANE.slew.slice(), elevDeg:CRANE.elev.slice(), hookStowed:nlV(cranePose(0).hook), hookOut:nlV(cranePose(1).hook),
          note:'crane 0..1: 0 stowed, the boom lying forward along the starboard side; 1 slewed '+CRANE.slew[1]+' deg to port over the well, topped up, the jib run out, the hook down at hookOut. One state drives slew, topping, jib and whip together.' },
        { id:'load', group:'tag', tag:4, state:'load', lv:'main_deck', ro:'part',
          note:'load 0..1: the sample load is drawn from 0.5 (a fuel tank on its skid, six 205 L drums, six pallets of goods, a small tractor). It is a picture of a load for scale: the game’s cargo is its own props, on the stack bases the walk’s anchors.cargo gives.' },
        { id:'door', group:'doorFaces', lv:'bridge', ro:'wall', kind:'hinge', maxDeg:WDOOR.maxDeg, opensTo:'aft', note:'doorFaces(t): the wheelhouse door’s leaf: see door' },
      ],
      states:{ ramp:'0..1 (the bow ramp: up and dogged .. down on the beach)', crane:'0..1 (stowed along the side .. out over the well, the hook down)', load:'0..1 (empty .. loaded; the sample load is drawn from 0.5)',
        doorOpen:'0..1 (render option; the leaf is doorFaces(t))' },
    };
  }

  // ---- the walk (hull-walk@1) ---------------------------------------------------------------------------------
  function walk(){
    const R=NL_WALK.radius, G=geometry(), areas=[];
    const half=(y)=>hs(y)-0.14-R;                          // the deck's edge for the walker's centre: inside the rails
    const mirror=(poly)=>poly.map(p=>[-p[0],p[1]]).reverse();
    // -- the poop: round the wheelhouse, inside its rails --
    const yS=q3(YS+0.14+R), yF=q3(YW0-0.06-R);
    const grow=(x0,y0,x1,y1)=>nlGrow(x0,y0,x1,y1,R);
    areas.push({ id:'poop_deck', cut:'deck', z:SD, poly:nlSimplify(nlSide(half, yS, yF, 10)),
      holes:[ grow(-HXw,WYa,HXw,FYb+0.02), grow(CRANE.x-0.30,CRANE.y-0.30,CRANE.x+0.30,CRANE.y+0.30), grow(-0.36,KEDGE.y-0.22,0.36,KEDGE.y+0.22),
              grow(RAFT.x-0.45,RAFT.y-0.22,RAFT.x+0.45,RAFT.y+0.22), grow(BOLL[2].x-0.12,BOLL[2].y-0.26,BOLL[2].x+0.12,BOLL[2].y+0.26),
              mirror(grow(BOLL[2].x-0.12,BOLL[2].y-0.26,BOLL[2].x+0.12,BOLL[2].y+0.26)) ],
      note:'the poop, right round the wheelhouse inside its rails: the after deck with the wheelhouse door, a side deck each side, the walk across the house’s front at the break. '+
        'The holes are the wheelhouse, the crane’s foot, the kedge winch, the liferaft and the quarter bollards, grown by the walker’s radius.' });
    // -- the side decks along the well, both sides, from the break forward --
    const ySd=6.40;
    { const xi=q3(WX+0.10+R), P=[[xi,yF]]; for(let i=0;i<=10;i++){ const y=yF+(ySd-yF)*i/10; P.push([q3(half(y)),q3(y)]); } P.push([xi,q3(ySd)]);
      const S=nlSimplify(P);
      areas.push({ id:'side_deck_star', cut:'deck', z:SD, poly:S, holes:[], note:'the starboard side deck, the side box’s top between the well’s coaming and the outboard rail: '+q3(hs(0)-WX)+' m of plate, '+q3(half(0)-xi)+' m for the walker’s centre. No rail inboard: the well is '+q3(SD-DECK)+' m down.' });
      areas.push({ id:'side_deck_port', cut:'deck', z:SD, poly:mirror(S), holes:[], note:'the port side deck, the same' }); }
    // -- the stair from the well up to the poop, to port at the break --
    { const A=ST_W;
      areas.push({ id:'well_stair', cut:'deck', kind:'stair', ramp:{ axis:'y', a0:A.y1, a1:A.y0, z0:SD, z1:DECK }, zMid:q3((DECK+SD)/2), cutHi:'deck', cutLo:'deck',
        poly:nlRect(A.x0+R, yF-0.05, A.x1-R, A.y0+0.05), holes:[],
        note:'six treads up the port side of the well to the poop at the break: the ramp carries the walker' }); }
    // -- the well deck --
    { const xw=q3(WX-0.08-R), xr=q3(RW-R), ya=q3(YW0+R+0.02), yp=q3(YP-R), yh=q3(YH-0.10), xs=q3(ST_W.x1+R), ys=q3(ST_W.y0+0.03);
      areas.push({ id:'well_deck', cut:'deck', z:DECK,
        poly:[[xs,ya],[xw,ya],[xw,yp],[xr,yp],[xr,yh],[-xr,yh],[-xr,yp],[-xw,yp],[-xw,ys],[xs,ys]], holes:[],
        note:'the cargo well, '+q3(2*WX)+' m wide between the side boxes and '+q3(YH-YW0)+' m from the break to the ramp’s hinge, narrowing to '+q3(2*RW)+' m between the ramp posts. '+
          'The notch aft to port is the stair. The load’s stacks (anchors.cargo.stacks) are the game’s own props and colliders: the area is the empty well.' }); }
    // -- the wheelhouse --
    areas.push({ id:'wheelhouse_doorway', cut:'deck', z:WZ0, poly:nlRect(WDOOR.x0+R, WYa-R-0.12, WDOOR.x1-R, BR.y0+R+0.02), holes:[], door:'wheelhouse_door',
      note:'through the wheelhouse door: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[0].clearAt+' (interact wheelhouse_door). Over a '+q3(WDOOR.z0-WDOOR.sillZ)+' m coaming.' });
    const Dn=ST_DN, bx=q3(BR.x-R), by0=q3(BR.y0+R), ch=nlGrow(HELM.x-0.25,HELM.y-0.30,HELM.x+0.25,HELM.y+0.20,R);
    { const yc=q3(CONSOLE_Y-R), xt=q3(CHART.x1+R), yt=q3(CHART.y1+R), xd=q3(Dn.x0-0.05-R), yd=q3(Dn.y0-0.02);
      areas.push({ id:'wheelhouse', cut:'bridge', z:BR.z0, headroom:q3(BR.zt-BR.z0),
        poly:[[xt,by0],[bx,by0],[bx,yd],[xd,yd],[xd,yc],[ch[1][0],yc],[ch[1][0],ch[0][1]],[ch[0][0],ch[0][1]],[ch[0][0],yc],[-bx,yc],[-bx,yt],[xt,yt]], holes:[],
        note:'the wheelhouse: in at the door, the chart table to port, the stair’s head to starboard; forward past the helm chair on either side to the console' }); }
    areas.push({ id:'stair_below', cut:'bridge', kind:'stair', ramp:{ axis:'y', a0:Dn.y0, a1:Dn.y1, z0:BR.z0, z1:BW.z0 }, zMid:q3((BR.z0+BW.z0)/2), cutHi:'bridge', cutLo:'below',
      poly:nlRect(Dn.x0+R, Dn.y0-0.30, Dn.x1-R, Dn.y1+0.30), holes:[], note:'ten treads down to the mess, along the wheelhouse’s starboard side, descending forward: steep, a boat’s stair; the cut changes at zMid' });
    // -- the mess --
    { const xa=q3(BERTHS[0].x1+R), xb=q3(Dn.x0-R), y0=q3(BW.y0+0.34+R+0.02), yf=q3(Dn.y1+R), xs=q3(Dn.x1+R), xe=q3(BW.x-R), yh=q3(HEAD.y1+R), yg=q3(GALLEY.y0-R),
        xm=q3(MESS.tx1+R), ym=q3(MESS.ty0-R), xp=q3(MESS.sx+R), yb=q3(BERTHS[1].y1+0.14+0.03+R);
      areas.push({ id:'below_sole', cut:'below', z:BW.z0, headroom:q3(BW.zt-BW.z0),
        poly:[[xa,y0],[xb,y0],[xb,yf],[xs,yf],[xs,yh],[xe,yh],[xe,yg],[xm,yg],[xm,ym],[xp,ym],[xp,yb],[xa,yb]], holes:[],
        note:'the mess: the aisle between the berths’ feet and the stair, the stair’s foot at its forward end; the galley’s counter across the forward bulkhead to starboard, the mess table to port, '+
          'the passage down the stair’s starboard side to the head’s door. '+q3(BW.zt-BW.z0)+' m under the poop plate.' }); }
    const aAt=(id)=>areas.find(a=>a.id===id);

    const berths=BERTHS.map(B=>({ id:B.id, interact:B.id, kind:'midberth', topZ:q3(B.top), head:'port', deckheadZ:q3(BW.zt),
      poly:nlRect(B.x0+0.03, B.y0+0.03, B.x1-0.03, B.y1-0.03) }));
    const tip=rampTip(1), Q0=cranePose(0), Q1=cranePose(1), stacks=cargoStacks();
    const interact=[
      { id:'helm', action:'helm', label:'Helm', prompt:'Take the wheel', at:nlPt(HELM), reach:{ x:q3(ch[1][0]+0.10), y:q3(HELM.y), z:BR.z0 }, area:'wheelhouse',
        note:'seated in the helm chair: anchors.helm is the seat, anchors.wheel the hub, anchors.pilot the feet' },
      { id:'wheelhouse_door', action:'open_close', label:'Wheelhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[0].clearAt,
        at:nlPt({ x:(WDOOR.x0+WDOOR.x1)/2, y:WYa, z:(WDOOR.z0+WDOOR.z1)/2 }), reach:{ x:q3((WDOOR.x0+WDOOR.x1)/2), y:q3(WYa-R-0.20), z:SD }, area:'poop_deck' },
    ].concat(BERTHS.map((B,i)=>({ id:B.id, action:'sleep', label:'Berth', prompt:'Turn in', at:{ x:q3((B.x0+B.x1)/2), y:q3((B.y0+B.y1)/2), z:q3(B.top) },
        reach:{ x:q3(B.x1+R+0.09), y:q3(i ? (B.y0+B.y1)/2 : aAt('below_sole').poly[0][1]+0.02), z:BW.z0 }, area:'below_sole' })), [
      { id:'bow_ramp', action:'raise_lower', label:'Bow ramp', prompt:'Lower · raise the ramp', state:'ramp', at:nlPt({ x:RW+0.25, y:8.78, z:PZ }), reach:{ x:q3(RW-R-0.04), y:q3(YP+0.10), z:DECK }, area:'well_deck',
        note:'the ramp winch’s control is on the starboard ramp post: worked from the well just inside it' },
      { id:'crane', action:'operate', label:'Deck crane', prompt:'Swing out · stow', state:'crane', at:nlPt({ x:CRANE.x, y:CRANE.y, z:SD+1.0 }), reach:{ x:q3(CRANE.x+0.30+R+0.06), y:q3(CRANE.y-0.20), z:SD }, area:'poop_deck',
        note:'the crane’s levers are on its column: worked from the poop outboard of it, the whole well in sight' },
      { id:'cargo', action:'load_unload', label:'Cargo well', prompt:'Load · land the cargo', state:'load', at:nlPt({ x:0, y:2.5, z:DECK }), reach:{ x:0, y:q3(YW0+R+0.30), z:DECK }, area:'well_deck' },
      { id:'kedge', action:'anchor', label:'Kedge winch', prompt:'Let go · heave off', at:nlPt({ x:0, y:KEDGE.y, z:SD+0.30 }), reach:{ x:-0.45, y:q3(KEDGE.y+0.22+R+0.08), z:SD }, area:'poop_deck',
        note:'the kedge is let go astern on the way in to the beach and hove on to haul her off' },
      { id:'galley', action:'cook', label:'Galley range', prompt:'Put the kettle on', at:{ x:q3(GALLEY.x0+0.40), y:-3.88, z:q3(BW.z0+0.90) }, reach:{ x:q3(GALLEY.x0+0.40), y:q3(GALLEY.y0-R-0.02), z:BW.z0 }, area:'below_sole' },
      { id:'galley_sink', action:'wash', label:'Galley sink', prompt:'Wash up', at:{ x:1.70, y:-3.88, z:q3(BW.z0+0.93) }, reach:{ x:1.70, y:q3(GALLEY.y0-R-0.02), z:BW.z0 }, area:'below_sole' },
      { id:'mess_table', action:'use', label:'Mess table', prompt:'Sit in', at:{ x:q3((MESS.tx0+MESS.tx1)/2), y:q3((MESS.ty0+MESS.ty1)/2), z:q3(BW.z0+0.76) }, reach:{ x:q3(MESS.tx1+R+0.02), y:q3((MESS.ty0+MESS.ty1)/2), z:BW.z0 }, area:'below_sole', waitsOn:['sit'] },
      { id:'head', action:'toilet', label:'Head', prompt:'Use the head', at:{ x:q3((HEAD.x0+BW.x)/2), y:q3(HEAD.y1-0.50), z:q3(BW.z0+0.42) }, reach:{ x:q3((Dn.x1+R+BW.x-R)/2), y:q3(HEAD.y1+R+0.04), z:BW.z0 }, area:'below_sole',
        note:'the head is a shut compartment (a toilet and a basin behind its door): the figure goes to its door; inside is not drawn or walked (see _excluded head)' },
      { id:'chart_table', action:'use', label:'Chart table', prompt:'Read the chart', at:{ x:q3((-BR.x+CHART.x1)/2), y:q3((CHART.y0+CHART.y1)/2), z:q3(BR.z0+0.95) }, reach:{ x:q3(CHART.x1+R+0.05), y:q3((CHART.y0+CHART.y1)/2), z:BR.z0 }, area:'wheelhouse' },
    ]);
    const cleats=[];
    for(const B of BOLL) for(const s of [-1,1]) cleats.push({ id:B.id+(s<0?'_port':'_star'), type:'bollard', pos:nlV([s*B.x,B.y,SD+0.36]) });
    const sideEdge=(s)=>{ const P=[]; for(let i=0;i<=6;i++){ const y=YW0+(YP-YW0)*i/6; P.push(nlV([s*hs(y),y,SD])); } return P; };
    const washboards=[1,-1].map(s=>({ side:s>0?'starboard':'port', width_m:q3(hs(0)-WX), pinch_m:q3(hs(ySd)-0.14-WX-0.10), outer_edge:sideEdge(s),
      note:'the side box’s top from the break to the ramp post: the side deck a hand works along with the mooring lines and the load’s lashings; walked as area side_deck_'+(s>0?'star':'port')+' as far as y '+ySd }));
    const _excluded=[
      { id:'wheelhouse_top', of:'area', z:ROOFZ, reason:'the wheelhouse top: the mast, the radar, the searchlight, the horn and the exhaust; no way up, not a standing surface.' },
      { id:'bow_ramp_down', of:'area', z:DECK, onlyWhen:{ ramp:1 }, poly:nlRect(-(RAMP.hw-R), YH, RAMP.hw-R, q3(tip.y)),
        ramp:{ axis:'y', a0:YH, a1:q3(tip.y), z0:DECK, z1:q3(tip.z) },
        reason:'the bow ramp, down: the road ashore, '+q3(2*RAMP.hw)+' m wide and '+RAMP.len+' m long, falling '+q3(DECK-tip.z)+' m from the well deck to its toe. It lies outside the hull’s plan with the ramp up (the checker holds every walk area inside it) '+
          'and only exists at ramp 1, so it is published here with its outline and its slope for the game to join to the beach, not as a walk area.' },
      { id:'ramp_posts', of:'area', z:SD, reason:'the side decks forward of y '+ySd+' and the ramp posts: under '+q3(half(ySd)-(WX+0.10+R))+' m left for the walker’s centre between the coaming and the rail, then the posts’ heads at '+PZ+'.' },
      { id:'engine_room', of:'room', reason:'the engine room, under the well deck abaft amidships and under the poop’s after end: not drawn.' },
      { id:'head', of:'room', reason:'the head, in the mess’s starboard after corner (x '+HEAD.x0+' .. '+BW.x+', y '+BW.y0+' .. '+HEAD.y1+'): drawn shut, a compartment '+q3(BW.x-HEAD.x0)+' m wide, too narrow for the walker’s radius to turn in; interact head stands at its door.' },
      { id:'seat_helm', of:'seat', at:nlPt(HELM), reason:'the helm chair: taken by the helm interact (drive).' },
      { id:'mess_settee', of:'seat', at:{ x:q3(MESS.sx-0.22), y:-4.60, z:q3(BW.z0+0.45) }, waitsOn:['sit'], reason:'the mess’s settee, round the table: sitting at it waits on a sit clip.' },
      { id:'working_gear', of:'cleat', reason:'the ramp posts’ sheaves, the crane and the kedge winch are working gear, not tie-offs: mooring lines go to the six bollards (cleats[]); the well’s sixteen tie-down points are for lashing cargo (anchors.cargo.tiedowns).' },
    ];
    const tiedowns=[]; for(const x of TIES.xs) for(let y=TIES.y0; y<=TIES.y1+1e-6; y+=TIES.step) tiedowns.push(nlV([x,y,DECK]));
    return {
      schema:'hidden-harbours/hull-walk@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, label:HULL_LABEL,
      kind:'cabin', units:'metres', frame:NL_FRAME, loa_m:LOA, loh_m:L, beam_m:6.2, DWL, cockpitZ:DECK,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] },
      tags:{ lv:Object.assign({}, LV), ro:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:NL_WALK.stepTol, rule:NL_RULE, spawn:{ x:0, y:q3(YW0+R+0.30), area:'well_deck', note:'in the well, at the foot of the poop' }, areas },
      house:Object.assign({ door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
        rooms:[ { level:'bridge', name:'the wheelhouse', soleZ:BR.z0, ceilingZ:q3(BR.zt) }, { level:'below', name:'the mess, the berths, the galley corner and the head', soleZ:BW.z0, ceilingZ:q3(BW.zt) } ], fitCheck:'qa.fitCheck' }, nlHouseDecks(G.levels)),
      anchors:{ helm:nlPt(HELM), wheel:nlPt(WHEEL_HUB), pilot:nlPt(PILOT), berths,
        nav:{ port:nlPt(NAV.port), star:nlPt(NAV.star), stern:nlPt(NAV.stern), mast:nlPt(NAV.mast) },
        lamps:{ deckFloods:[-1.05,1.05].map(x=>nlPt({ x, y:FYb+0.24, z:ROOFZ+0.09 })), searchlight:nlPt({ x:0.95, y:-4.85, z:ROOFZ+0.40 }), cabin:nlPt({ x:0, y:-5.9, z:BR.zt-0.05 }), mess:nlPt({ x:0.3, y:-5.4, z:BW.zt-0.05 }) },
        galley:{ range:{ x:q3(GALLEY.x0+0.40), y:-3.88, z:q3(BW.z0+0.90) }, sink:{ x:1.70, y:-3.88, z:q3(BW.z0+0.93) }, table:{ x:q3((MESS.tx0+MESS.tx1)/2), y:q3((MESS.ty0+MESS.ty1)/2), z:q3(BW.z0+0.76) } },
        head:{ door:{ x:q3((HEAD.x0+BW.x)/2), y:HEAD.y1, z:BW.z0 }, toilet:{ x:q3((HEAD.x0+BW.x)/2), y:q3(HEAD.y1-0.50), z:q3(BW.z0+0.42) }, basin:{ x:q3(BW.x-0.18), y:q3(BW.y0+0.25), z:q3(BW.z0+0.85) } },
        ramp:{ hinge:nlV([0,YH,DECK]), width:q3(2*RAMP.hw), length:RAMP.len, upDeg:RAMP.upDeg, downDeg:RAMP.downDeg, tipUp:nlPt(rampTip(0)), tipDown:nlPt(tip),
          posts:[-1,1].map(s=>nlV([s*(RW+0.25),8.78,PZ+0.12])), forefootZ:T[8][3], keelZAmidships:0,
          note:'beaching: the toe lies '+q3(DWL-tip.z)+' m under the waterline she floats at and '+q3(tip.y-YH)+' m ahead of the hinge; the bow’s foot is '+q3(T[8][3])+' above the keel line, so she grounds on her flat floor abaft the bow and the ramp bridges to the sand.' },
        crane:{ base:nlV([CRANE.x,CRANE.y,SD]), pivot:nlV([CRANE.x,CRANE.y,CRANE.zc]), headStowed:nlV(Q0.tip), headOut:nlV(Q1.tip), hookStowed:nlV(Q0.hook), hookOut:nlV(Q1.hook), reach_m:q3(Math.hypot(Q1.tip[0]-CRANE.x,Q1.tip[1]-CRANE.y)) },
        cargo:{ well:{ x0:-WX, x1:WX, y0:YW0, y1:YP, z:DECK, clearWidth:q3(2*(WX-0.08)), rampWidth:q3(2*RW) }, stacks, tiedowns,
          note:'stacks are the sample load’s footprints (centre x, y; w across, l fore and aft, h high): a pallet_gma is 1.0 x 1.2 m lying fore and aft' },
        kedge:nlPt({ x:0, y:KEDGE.y, z:SD+0.30 }), liferaft:nlPt({ x:RAFT.x, y:RAFT.y, z:SD+0.34 }), mast:{ x:0, y:MAST.y, z0:ROOFZ, z1:MAST.zt },
        wellStair:{ foot:nlV([(ST_W.x0+ST_W.x1)/2,ST_W.y0,DECK]), head:nlV([(ST_W.x0+ST_W.x1)/2,ST_W.y1,SD]) } },
      interact, cleats, washboards, _excluded,
      rock:{ frames:ROCK.frames, rollA:ROCK.rollA, pitchA:ROCK.pitchA, heaveA:ROCK.heaveA, period:ROCK.period },
      qa:{ fitCheck:fitCheck() },
    };
  }

  // ==== BOAT WEAR — shared block, v2. The same text sits in doryIsoRig.js and lobsterBoatIsoRig.js between this line
  // ==== and its END line; tools/rig-recipes/boat-wear.mjs fails if the copies part. Design: docs/art/boat-wear-and-upkeep.md
  /* Three independent tracks, each put right by one upkeep action. A WEAR TABLE is the rig's own paint table with
     (1) every slot a track OWNS swapped for a ramp derived BY RULE from that slot's own ramp, and (2) the MARK
     materials appended after every existing slot, in a fixed order. A mark below its first step is a COPY of the slot
     it lies over (ramp, offset and dither), so its faces vanish into that surface; from its first step it takes its
     stain ramp. A mark lies WEAR_LIFT proud of its parent face, inside its outline, on the side it is seen from, so
     the silhouette cannot change and the face behind a mark hides it from the inside of the hull.
     Every derived tone is SNAPPED to the rig's palette pool (every tone the rig already paints with, plus the master
     palette), so no tone is invented; every ramp keeps its length and stays dark->light flat steps. */
  const WEAR_TRACKS = {
    grime:  { steps:['clean','used','dirty','filthy'], resetBy:'clean',    note:'scum, dry salt and weed at the waterline, runs down the topsides, deck dirt: builds with days afloat and catch handled' },
    finish: { steps:['polished','dull','chalked'],     resetBy:'buff',     note:'the shine of paint, gelcoat, oil and brightwork: fades with days at sea and sun' },
    paint:  { steps:['fresh','worn','peeling'],        resetBy:'repaint',  note:'scuffs and bare patches: wears with seasons, groundings and hard landings' },
  };
  const WEAR_ORDER = ['grime','finish','paint'];
  const WEAR_CLEAN = { grime:'clean', finish:'polished', paint:'fresh' };
  const WEAR_WORST = { grime:'filthy', finish:'chalked', paint:'peeling' };
  const WEAR_MASTER = ['#16242e','#1e3a4c','#2f6079','#4a8aa6','#a9c7d4','#3a4248','#6e7a80','#a7b0b3','#e8eef0',
                       '#241a14','#5a4632','#8a6f4e','#b49a74','#d8c39a','#243a2e','#4f8a6b','#7fa87e',
                       '#c0392b','#e07b27','#e8b23a','#2ba39a','#f4d58d'];   // docs/design/art-and-audio-bible.md §4.1
  // a track's step from a condition: a step name or index; anything else is the track's clean step
  function wearStep(cond, track){ const v = cond && cond[track], S = WEAR_TRACKS[track].steps;
    if (typeof v === 'number' && isFinite(v)) return Math.max(0, Math.min(S.length-1, Math.floor(v)));
    const i = S.indexOf(v); return i < 0 ? 0 : i; }
  function wearKey(cond){ return WEAR_ORDER.map((t)=>wearStep(cond,t)).join(''); }
  function wLab(h){ const c=[1,3,5].map((i)=>{ const u=parseInt(h.slice(i,i+2),16)/255; return u<=0.04045?u/12.92:Math.pow((u+0.055)/1.055,2.4); });
    const l=Math.cbrt(0.4122214708*c[0]+0.5363325363*c[1]+0.0514459929*c[2]), m=Math.cbrt(0.2119034982*c[0]+0.6806995451*c[1]+0.1073969566*c[2]),
          s=Math.cbrt(0.0883024619*c[0]+0.2817188376*c[1]+0.6299787005*c[2]);
    return [0.2104542553*l+0.7936177850*m-0.0040720468*s, 1.9779984951*l-2.4285922050*m+0.4505937099*s, 0.0259040371*l+0.7827717662*m-0.8086757660*s]; }
  // the palette pool: every tone of the given ramps, then the master palette; lower-case hex, first seen first
  function wPool(ramps){ const seen={}, out=[]; for(const r of ramps.concat([WEAR_MASTER])) for(const c of r){ const k=c.toLowerCase();
      if(!seen[k]){ seen[k]=1; out.push({ hex:k, lab:wLab(k) }); } } return out; }
  /* snap a whole ramp: each target to its nearest pool tone (OKLab distance). A ramp with a hue (the mean of its targets
     has at least WEAR_RULE.snap[0] chroma) takes only tones within snap[1] degrees of that hue, or tones greyer than
     snap[2]: a warm stain must not zigzag through the palette's blue- and green-greys */
  function wSnapRamp(labs, pool){ const S=WEAR_RULE.snap; let ma=0, mb=0; for(const q of labs){ ma+=q[1]/labs.length; mb+=q[2]/labs.length; }
    const hued=Math.hypot(ma,mb)>=S[0], h=Math.atan2(mb,ma), win=S[1]*Math.PI/180;
    const near=(p)=>{ if(!hued || Math.hypot(p.lab[1],p.lab[2])<S[2]) return true; let dh=Math.abs(Math.atan2(p.lab[2],p.lab[1])-h); if(dh>Math.PI) dh=2*Math.PI-dh; return dh<=win; };
    const cand=pool.filter(near), use=cand.length ? cand : pool;
    return labs.map((q)=>{ let best=null, bd=Infinity; for(const p of use){ const d=(p.lab[0]-q[0])*(p.lab[0]-q[0])+(p.lab[1]-q[1])*(p.lab[1]-q[1])+(p.lab[2]-q[2])*(p.lab[2]-q[2]);
      if(d<bd){ bd=d; best=p.hex; } } return best; }); }
  // dark->light: a step that would land darker than the one below it repeats that one
  function wMono(r){ const o=r.slice(); for(let i=1;i<o.length;i++) if(wLab(o[i])[0] < wLab(o[i-1])[0]) o[i]=o[i-1]; return o; }
  function wShift(r, pool, f){ return wMono(wSnapRamp(r.map((c,i)=>f(wLab(c), i, r.length)), pool)); }
  /* THE RULES — every number the derivation uses, in one place.
     dull   [toward L, by, keep chroma], then the top highlight step goes (it repeats the step below): the gloss off
     chalk  per surface kind [toward L, by, keep chroma], then dull: paint and gelcoat go pale and flat, tar goes a dull
            dark grey-brown, oiled wood
            goes toward silver-grey, metal goes toward a dull grey
     dirt   per grime step [L down, mix toward the DIRT hue]
     salt   per grime step [toward L, by, chroma lost] — a salt film on glass
     snap   [a ramp is hued from this mean chroma, keeps within this many degrees of its hue, greyer than this is neutral]
     tone   the grime colours a film steps TOWARD, [L, chroma, hue] (OKLCH): dry salt, green-brown scum, dark weed,
            and the muck of a working floor. A film is never one of these: it is the surface it lies on, moved toward one.
            On a surface darker than `dark` (its middle step's L) a film with a <name>Dark tone steps toward that one
            instead: scum and weed show on a black or navy hull as a lighter film, not a darker one
     film   how far a film moves its surface toward its tone, per grime step [used, dirty, filthy] */
  const WEAR_RULE = {
    dull:  [0.62, 0.12, 0.80],
    chalk: { paint:[0.80,0.30,0.65], wood:[0.62,0.42,0.40], tar:[0.40,0.30,0.60], metal:[0.56,0.32,0.45] },
    dirt:  [0.035, 0.10],
    salt:  [0.74, 0.16, 0.24],
    snap:  [0.008, 35, 0.006],
    tone:  { salt:[0.74,0.030,85], scum:[0.42,0.050,105], scumDark:[0.56,0.045,100], weed:[0.32,0.050,125], weedDark:[0.46,0.060,130],
             muck:[0.36,0.040,70], deep:[0.24,0.030,65] },
    dark:  0.45,
    film:  { scum:[0.40,0.54,0.68], salt:[0.60,0.60,0.60], weed:[0.75,0.75,0.75], muck:[0.36,0.50,0.64], deep:[0.70,0.70,0.70] },
  };
  const WEAR_DIRT = '#5a4632';   // weathered wood, master palette: the hue dirt pulls toward
  function wDull(r){ const o=r.slice(), n=o.length; if(n>1) o[n-1]=o[n-2]; return o; }
  function wChalk(r, pool, kind){ const k3=WEAR_RULE.chalk[kind]||WEAR_RULE.chalk.paint, Lt=k3[0], k=k3[1], c=k3[2];
    return wDull(wShift(r, pool, (q)=>[q[0]+(Lt-q[0])*k, q[1]*c, q[2]*c])); }
  // finish kinds: 'paint' (paint and gelcoat), 'wood' (oiled or bare), 'tar', 'metal'
  function wFinish(r, pool, kind, step){ const d=WEAR_RULE.dull;
    return step<=0 ? r : step===1 ? wDull(wShift(r, pool, (q)=>[q[0]+(d[0]-q[0])*d[1], q[1]*d[2], q[2]*d[2]])) : wChalk(r, pool, kind); }
  function wDirt(r, pool, step){ if(step<=0) return r; const D=wLab(WEAR_DIRT), dl=WEAR_RULE.dirt[0]*step, t=Math.min(1,WEAR_RULE.dirt[1]*step);
    return wShift(r, pool, (q)=>[q[0]-dl, q[1]+(D[1]-q[1])*t, q[2]+(D[2]-q[2])*t]); }
  function wSalt(r, pool, step){ if(step<=0) return r; const Lt=WEAR_RULE.salt[0], k=Math.min(1,WEAR_RULE.salt[1]*step), c=Math.max(0,1-WEAR_RULE.salt[2]*step);
    return wShift(r, pool, (q)=>[q[0]+(Lt-q[0])*k, q[1]*c, q[2]*c]); }
  /* FILMS — grime that lies on a surface as patches and runs takes that surface's OWN ramp moved toward a grime tone,
     so scum on white gelcoat, on a red bottom and on bare wood are three colours. wTint keeps the ramp's steps (the
     film shades with the face under it); wTone is one flat tone from the middle of the ramp, for a film that must
     cross from one slot to another without a seam (the boot-top stripe and the hull share no shading) */
  function wToward(q, tone, f){ const T=WEAR_RULE.tone[tone], hr=T[2]*Math.PI/180, t=[T[0], T[1]*Math.cos(hr), T[1]*Math.sin(hr)];
    return [q[0]+(t[0]-q[0])*f, q[1]+(t[1]-q[1])*f, q[2]+(t[2]-q[2])*f]; }
  function wToneFor(r, tone){ return wLab(r[r.length>>1])[0] < WEAR_RULE.dark && WEAR_RULE.tone[tone+'Dark'] ? tone+'Dark' : tone; }
  function wTint(r, pool, tone, f){ const k=wToneFor(r, tone); return wShift(r, pool, (q)=>wToward(q, k, f)); }
  function wTone(r, pool, tone, f){ return wSnapRamp([wToward(wLab(r[r.length>>1]), wToneFor(r, tone), f)], pool)[0]; }
  function wFlat(hex, n){ const o=[]; for(let i=0;i<n;i++) o.push(hex); return o; }
  /* THE STAINS — a stain is n steps at a fixed hue [L dark, L light, chroma, hue] (OKLCH), each snapped to the pool */
  const WEAR_STAINS = {
    bareDark:[0.46,0.66,0.020,95], barePale:[0.64,0.86,0.016,80], bareWood:[0.50,0.74,0.024,72],
  };
  function wStain(name, n, pool){ const sp=WEAR_STAINS[name], out=[];
    for(let i=0;i<n;i++){ const t=n===1?0:i/(n-1), L=sp[0]+(sp[1]-sp[0])*t, hr=sp[3]*Math.PI/180; out.push([L, sp[2]*Math.cos(hr), sp[2]*Math.sin(hr)]); }
    return wMono(wSnapRamp(out, pool)); }
  /* what a scuff shows. worn: the paint scuffed — a step off its own value (darker on a light paint, lighter on a dark
     one) and greyed. peeling: the substrate — pale primer under a dark paint, the grey-green laminate under a light
     gelcoat, grey weathered wood under a wooden boat's paint */
  function wScuff(top, pool, step, wood){ const L=wLab(top[Math.min(top.length-1,4)])[0];
    if(step<=1) return wShift(top, pool, (q)=>[q[0]+(L>0.62?-0.10:0.10), q[1]*0.4, q[2]*0.4]);
    return wStain(wood ? 'bareWood' : L>0.62 ? 'bareDark' : 'barePale', top.length, pool); }
  /* wearTable(MATS, cond, spec, pool) -> MATS in its own key order with owned slots derived, then spec.marks appended.
     spec.own   { mat: [track, kind] }   finish kinds 'paint' | 'wood' | 'tar' | 'metal'; grime kinds 'dirt' | 'salt'
     spec.marks [{ mat, track, from, over, stain(step, MATS) -> ramp, group }]  stain reads the scheme's OWN table, never the
                derived one, so a mark's colour belongs to its own track alone; marks of one group are one film laid
                over two slots, and carry one identical flat tone */
  function wearTable(MATS, cond, spec, pool){
    const M = {};
    for (const k in MATS){ const m=MATS[k], o=spec.own[k]; let ramp=m.ramp;
      if (o){ const s=wearStep(cond,o[0]);
        ramp = o[0]==='finish' ? wFinish(m.ramp,pool,o[1],s) : o[1]==='salt' ? wSalt(m.ramp,pool,s) : wDirt(m.ramp,pool,s); }
      M[k] = Object.assign({}, m, { ramp }); }
    for (const mk of spec.marks){ const s=wearStep(cond, mk.track), base=M[mk.over];
      M[mk.mat] = s < mk.from ? Object.assign({}, base) : { ramp: mk.stain(s, MATS), off: base.off||0, dith: 0 }; }
    return M;
  }
  // the published model: what the game needs to assemble a table slot by slot (docs/art/boat-wear-and-upkeep.md §5)
  function wearModel(MATS, spec){ const keys=Object.keys(MATS), own={};
    for (const k of keys) own[k] = spec.own[k] ? spec.own[k][0] : null;
    return { schema:'hidden-harbours/boat-wear@1', tracks:JSON.parse(JSON.stringify(WEAR_TRACKS)), order:WEAR_ORDER.slice(),
      clean:Object.assign({},WEAR_CLEAN), worst:Object.assign({},WEAR_WORST), slotsBefore:keys.length, slotsAfter:keys.length+spec.marks.length,
      slots:keys.concat(spec.marks.map((m)=>m.mat)), own,
      marks:spec.marks.map((m)=>({ mat:m.mat, track:m.track, from:WEAR_TRACKS[m.track].steps[m.from], over:m.over, group:m.group||null, note:m.note||'' })),
      palette:WEAR_MASTER.slice(), lift:WEAR_LIFT,
      rule:'slot n of a wear table: a base slot takes the ramp its owning track derives at that track’s step (unowned slots never change); a mark slot below its first step copies the slot it lies over, from its first step it takes its stain for that step' }; }
  /* geometry: a mark lies ON its parent face, exactly. The painter (and the mesh builder, which copies it) draws a face
     as a fan from its first corner, shaded by ONE normal, that of its first three corners — and a hull quad is TWISTED
     (its second triangle leaves the plane of its first by up to 12 cm at the lobster's bow). So a mark is written in
     the parent's own (s,t) square — s along corner 0->1, t along corner 0->3, the diagonal 0->2 at s=t — and mapped
     piecewise: the part with t<=s onto the parent's first triangle, the rest onto its second, and its corner list
     STARTS at the point where its outline crosses that diagonal into the first triangle. Every fan triangle then lies
     on the parent triangle under it, and the first three corners give the parent's own normal: same shade.
     A piece wholly inside a twisted parent's second triangle has no corner on the first. It is written as a fan from a
     HINGE: a corner a hair (WEAR_HINGE of the face) inside its outline, then the outline itself, closed. The hinge and
     the next-but-one corner are stepped off the first corner along the first triangle's own plane, so the first three
     corners are a tiny triangle parallel to the parent's first triangle (the parent's normal, so the parent's shade),
     while every other corner lies on the second triangle where it really is (same depth). The step is too small to move
     a pixel.
     Then it stands WEAR_LIFT off the parent along that normal, toward `toward` (a direction on the side it is seen
     from). A view-space depth bias would let a mark win through any gap in the faces between: the far side's topsides
     show through the gap between the cockpit sole and the liner at the far headings. Lifted, it is a real surface
     0.3 mm proud of its parent, so from the inside the hull the parent hides it.
     A lift also moves the mark's outline on screen by up to 0.3 mm, which tips a pixel centre that lies that close to
     the parent's edge into the mark: where the parent holds a db over its neighbour (a lap shadow, a bottom board), the
     mark then wins that pixel from the neighbour by the parent's db. So a mark whose parent is never seen from behind
     (a face-up board, the inner skin of a two-skinned hull) may take mode 'bias' instead: no lift, its outline the
     parent's own to the pixel, and the standoff as depth bias (db + WEAR_LIFT). */
  const WEAR_LIFT = 0.0003;   // m a mark stands off its parent: ~50 steps of a 32-bit depth buffer over 100 m, and short of
                              // every face the rigs hold apart on purpose (their own db steps are 5 mm and up)
  const WEAR_HINGE = 0.002;   // of the face (~1 mm on a hull segment): how far a hinge corner steps off the first corner
  function wMark(par, st, mat, toward, mode){ const v=par.v;
    if(!toward) throw new Error('wear mark '+mat+': no visible side given');
    let ar=0; for(let i=0;i<st.length;i++){ const a=st[i], b=st[(i+1)%st.length]; ar+=a[0]*b[1]-b[0]*a[1]; }
    if(ar<0) st=st.slice().reverse();   // the outline turns the parent's way (s->t counter-clockwise), so its normal is the parent's
    const T1=(p)=>[0,1,2].map((j)=>v[0][j]+p[0]*(v[1][j]-v[0][j])+p[1]*(v[2][j]-v[1][j]));
    const T2=(p)=>[0,1,2].map((j)=>v[0][j]+p[0]*(v[2][j]-v[3][j])+p[1]*(v[3][j]-v[0][j]));
    const E=1e-12, side=(p)=>{ const d=p[0]-p[1]; return d>E?1:d<-E?-1:0; }, seq=[];
    for(let i=0;i<st.length;i++){ const a=st[i], b=st[(i+1)%st.length], sa=side(a), sb=side(b); seq.push([a,sa]);
      if(sa*sb<0){ const da=a[0]-a[1], db=b[0]-b[1], k=da/(da-db); seq.push([[a[0]+(b[0]-a[0])*k, a[1]+(b[1]-a[1])*k],0]); } }
    const in1=seq.some((q)=>q[1]>0), in2=seq.some((q)=>q[1]<0);
    const a=v[0], u=[v[1][0]-a[0],v[1][1]-a[1],v[1][2]-a[2]], w=[v[2][0]-a[0],v[2][1]-a[1],v[2][2]-a[2]];
    const n=[u[1]*w[2]-u[2]*w[1], u[2]*w[0]-u[0]*w[2], u[0]*w[1]-u[1]*w[0]], nm=Math.hypot(n[0],n[1],n[2])||1;
    const twist=Math.abs((v[3][0]-a[0])*n[0]+(v[3][1]-a[1])*n[1]+(v[3][2]-a[2])*n[2])/nm;
    let out;
    if(!in2) out=seq.map((q)=>T1(q[0]));
    else if(!in1){ const P=seq.map((q)=>q[0]); out=P.map(T2);
      if(twist>1e-9){ const L1=(d)=>[0,1,2].map((j)=>d[0]*(v[1][j]-v[0][j])+d[1]*(v[2][j]-v[1][j]));   // a step along the first triangle's plane
        let cs=0, ct=0; for(const q of P){ cs+=q[0]/P.length; ct+=q[1]/P.length; }
        const at=(d)=>{ const e=L1(d); return [out[0][0]+e[0], out[0][1]+e[1], out[0][2]+e[2]]; };
        const hinge=at([(cs-P[0][0])*WEAR_HINGE, (ct-P[0][1])*WEAR_HINGE]), step=at([(P[1][0]-P[0][0])*WEAR_HINGE, (P[1][1]-P[0][1])*WEAR_HINGE]);
        out=[hinge, out[0], step].concat(out.slice(1), [out[0]]); } }
    else { let k0=-1; for(let i=0;i<seq.length;i++) if(seq[i][1]===0 && seq[(i+1)%seq.length][1]>0){ k0=i; break; }
      if(k0<0) throw new Error('wear mark '+mat+': no diagonal crossing into the first triangle');
      out=seq.slice(k0).concat(seq.slice(0,k0)).map((q)=>q[1]>=0 ? T1(q[0]) : T2(q[0])); }
    if(mode==='bias') return { v:out, mat, b:par.b||0, db:(par.db||0)+WEAR_LIFT };
    const sg=(n[0]*toward[0]+n[1]*toward[1]+n[2]*toward[2])<0 ? -WEAR_LIFT/nm : WEAR_LIFT/nm;
    out=out.map((p)=>[p[0]+n[0]*sg, p[1]+n[1]*sg, p[2]+n[2]*sg]);
    return { v:out, mat, b:par.b||0, db:par.db||0 }; }
  // ==== END BOAT WEAR
  // ---- WEAR on this boat (she may become a player's hull). Which slots each track owns, and three marks, appended
  //      after `safe` in this order: 13 slots + 3 = the shader's 16 ----
  const LANDING_WEAR = {
    own: { hull:['finish','paint'], cream:['finish','paint'], cove:['finish','paint'], buff:['finish','paint'], steel:['finish','metal'],
           deck:['grime','dirt'], glas:['grime','salt'] },   // the boot, the wood, iron, the safety orange and the blk/dark aliases never change
    marks: [
      { mat:'scuff', track:'paint', from:1, over:'hull', note:'scuffs and bare patches high on the topsides between the tyre fenders, where she lies to the wharf, and on the transom’s starboard quarter',
        stain:(s,O)=>wScuff(O.hull.ramp, landingPool(), s, false) },
      { mat:'grime', track:'grime', from:1, over:'hull', note:'green-brown scum from the boot-top up: ragged patches along the flat of the side',
        stain:(s,O)=>wTint(O.hull.ramp, landingPool(), 'scum', WEAR_RULE.film.scum[s-1]) },
      { mat:'crust', track:'grime', from:2, over:'hull', note:'the dry salt: tongues standing on two of the scum patches',
        stain:(s,O)=>wTint(O.hull.ramp, landingPool(), 'salt', WEAR_RULE.film.salt[s-1]) },
    ],
  };
  let _lPool=null;
  function landingPool(){ if(_lPool) return _lPool;
    const rs=[HULL,BOOT,CREAM,DECKF,WOOD,GLAS,BUFF,STEEL,IRON,SAFE];
    for(const id of Object.keys(SCHEMES)){ const r=palette({ scheme:id }).ramps; rs.push(r.hull, r.house, r.cove, r.gear, r.bottom); }
    return (_lPool=wPool(rs)); }
  const _wearCache={};
  function wearMatsFor(pal, wear){
    const ck=pal.key+'|'+wearKey(wear);
    return _wearCache[ck] || (_wearCache[ck]={ scheme:pal.id, MATS:wearTable(pal.mats, wear, LANDING_WEAR, landingPool()) });
  }
  /* THE MARKS — opt-in: render(dir,{wear}) draws them, wearFaces() hands them to a mesh bake. Each lies on its parent
     face (a topsides quad of the shell, or the transom's), inside it, WEAR_LIFT proud on the outside, with the
     parent's own b and db; at its track's clean step it copies the parent's ramp, so it is not there. All of them
     are on the flat of the side between stations 1 and 6 (plumb in plan, so they are edge-on and unseen from ahead
     and astern) and clear of the tyres, the freeing ports and the draft marks. Marks never overlap; a film on a
     film shares its edge. The same both sides. */
  let _WF=null;
  function wearFaces(){
    if(_WF) return _WF;
    const WF=[], SL=L/NSEG, K=1, B=BMAT[K];
    const oriented=(v,want)=>{ const n=nrm(v); return (n[0]*want[0]+n[1]*want[1]+n[2]*want[2]<0) ? { v:v.slice().reverse(), rev:true } : { v, rev:false }; };
    const put=(par,rev,st,mat,toward)=>{ const f=wMark(par, rev ? st.map(p=>[p[0],1-p[1]]) : st, mat, toward); f.lv=LV.hull; f.ro=RO.shell; f.it=false; WF.push(f); };
    // one convex piece on the topsides from yA to yB, its foot t bA->bB and its top t tA->tB (t: 0 the boot-top, 1 the stripe), cut at every hull segment
    function piece(side, yA, yB, bA, bB, tA, tB, mat){
      const at=(y,p,q)=>p+(q-p)*((y-yA)/(yB-yA));
      for(let i=0;i<NSEG;i++){ const y0=YS+i*SL, y1=y0+SL; if(y1<=yA+1e-9||y0>=yB-1e-9) continue;
        const a=Math.max(yA,y0), c=Math.min(yB,y1), sa=(a-y0)/SL, sc=(c-y0)/SL, O=oriented(shellQuad(side,i,K),[side,0,0]);
        put({ v:O.v, b:B[1], db:B[2] }, O.rev, [[sa,at(a,bA,bB)],[sc,at(c,bA,bB)],[sc,at(c,tA,tB)],[sa,at(a,tA,tB)]], mat, [side,0,0]); } }
    for(const side of [-1,1]){
      // PAINT: chafe between the fenders, each a wedge
      piece(side,-4.30,-3.60, 0.58,0.62, 0.80,0.76, 'scuff');
      piece(side,-1.45,-0.75, 0.62,0.56, 0.76,0.80, 'scuff');
      piece(side, 0.20, 0.90, 0.56,0.60, 0.80,0.74, 'scuff');
      piece(side, 3.40, 4.10, 0.60,0.56, 0.74,0.80, 'scuff');
      // GRIME: scum from the boot-top up, ragged; salt standing on two of the patches
      piece(side,-5.80,-4.90, 0.04,0.04, 0.18,0.26, 'grime');
      piece(side,-4.90,-4.10, 0.04,0.04, 0.26,0.16, 'grime');
      piece(side,-3.90,-2.90, 0.04,0.04, 0.16,0.24, 'grime');
      piece(side,-1.90,-1.00, 0.04,0.04, 0.24,0.17, 'grime');
      piece(side, 0.50, 1.30, 0.04,0.04, 0.16,0.26, 'grime');
      piece(side, 3.40, 4.60, 0.04,0.04, 0.22,0.16, 'grime');
      piece(side,-4.90,-4.10, 0.26,0.16, 0.44,0.34, 'crust');
      piece(side, 0.50, 1.30, 0.16,0.26, 0.34,0.44, 'crust');
    }
    // the transom's starboard quarter: backing in to the wharf
    { const k=1, O=oriented([skin(-1,0,bandFr(0,k)),skin(1,0,bandFr(0,k)),skin(1,0,bandFr(0,k+1)),skin(-1,0,bandFr(0,k+1))],[0,-1,0]);
      put({ v:O.v, b:BMAT[k][1]-0.5, db:BMAT[k][2] }, false, O.rev ? [[0.20,0.14],[0.38,0.18],[0.38,0.50],[0.20,0.46]] : [[0.62,0.50],[0.80,0.54],[0.80,0.86],[0.62,0.82]], 'scuff', [0,-1,0]); }
    return (_WF=WF);
  }


  const HULL_OBJ={ id:HULL_ID, label:HULL_LABEL, kind:'cabin', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEY, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV },
    schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, DWL, cockpitZ:DECK, loa:LOA,
    DIRS:8, navMounts, HOUSE, station };
  const HULLS={ island_landing_craft:HULL_OBJ };
  function byId(id){ return HULLS[id]||null; }

  root.LandingCraftIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT,
    order:['N','NE','E','SE','S','SW','W','NW'],
    HULL, BOOT, CREAM, DECKF, WOOD, GLAS, BUFF, STEEL, IRON, SAFE, KEY,
    render, renderCut, renderRamp, renderCrane, renderLoad,
    allFaces:(o)=>{ const s=stateOf(o||{}); return assemble(s).F.concat(doorFaces(s.door)); },
    ROCK, rock:rockMotion, HELM, navMounts, HOUSE, DOOR:WDOOR, WDOOR, geometry, doorFaces, LEVEL_IDS:LV,
    WHEEL_GEO, WHEEL_HUB, PILOT, rampTip, cranePose,
    loft:{ station, skin, dfrac, bowRake, L, TH, DECK, SD, NSEG, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } },
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, SLOTS,
    PAINTS:Object.keys(SCHEMES).map(id=>({ id, name:SCHEMES[id].name })),
    WEAR:wearModel(palette({ scheme:DEFAULT_SCHEME }).mats, LANDING_WEAR), wearFaces, wearMats:(id, wear)=>matsFor(id, wear||{}),
    // the hull layout (ADR 0048 §8 A): one hull, through byId('island_landing_craft'); the same names for the default hull
    byId, HULLS, hullIds:Object.keys(HULLS), defaultHull:HULL_ID, id:HULL_ID, label:HULL_LABEL, LV, RO, GHOST_ROLES, kind:'cabin',
    faceList, partFaces, interiorFaces, matsFor, walk, fitCheck, DWL, cockpitZ:DECK, loa:LOA,
    GAIN, BIAS, LN, BAYER, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV } };
})(typeof window !== 'undefined' ? window : globalThis);

