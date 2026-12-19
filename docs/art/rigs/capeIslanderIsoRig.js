/* Hidden Harbours — parametric ISO Cape Islander (M2 bake recipe, ADR-0006 — same pipeline as
   consoleIsoRig.js / puntIsoRig.js / doryIsoRig.js). PASS 1: full hull + forward wheelhouse + mast.
   Tier 2, the hub workboat: ~12.8 m LOA displacement lobster boat. The classic Nova-Scotia lines —
   high flared "Cape Island" bow, a sweeping sheer dropping to low freeboard aft, a plumb wide-ish
   transom, and a forward-raked WHEELHOUSE (the dated house — windscreen top overhangs the bow) set forward of
   amidships over a whaleback foredeck, leaving a long open working cockpit aft. Inboard diesel (no outboard layer): a wet-exhaust stack by the house and a
   short signal mast with a hauling boom over the cockpit. Sage-green topsides + dark-green boot,
   gold cove line, cream house, wood cockpit sole — palette-clamped (KTC) to the slice CapeIslander art.
   Fixed 3/4 turntable camera (elev 40deg default, adjustable), 45deg steps, flat-facet shading from a
   fixed upper-left key, z-buffered, ordered dither, 1px keyline post-pass, NO AA. 32 px = 1 m.

   Single cell 456x420, pivot (228,258) = boat origin (amidships, keel bottom, centreline), pinned
   every heading so a direction swap never shifts placement. No outboard (inboard engine). Deck anchors
   are baked from day one: helmSeat(dir,opts) -> wheelhouse operator; haulerMount(dir,opts) -> starboard
   hauling block; tubMounts(dir,opts) -> cockpit tote anchors; navMounts(dir,opts) -> {port,star,stern,
   mast} nav-light points for the night bake. Pass the hull's rock(i) values so overlays ride the wave.

   PASS 2 — COLOURWAYS. Paint is data, not baked pixels, exactly as on the punt and the console skiff.
   render(dir,{scheme:'…'}) picks a named preset; render(dir,{paint:{hull,boot,house,cove}}) mixes any
   base colours. rampFrom(hex,n) derives the ramp in OKLCH (locked lightness curve, chroma capped at
   C_CAP, shadows rotated cool / highlights warm) so a free colour choice cannot go off-model;
   chipWall() is the legal swatch grid a picker offers. FOUR painted roles and no more — hull, boot,
   house, cove — everything else (sole, washboards, glass, iron, mast metal) is shared by every scheme.
   The DEFAULT scheme 'sage-green' carries the pass-1 ramps as literals, so an unset colourway is the
   shipped boat byte for byte; that is the A/B control the whole kit rests on.

   PASS 3 — THE DOOR AND THE PUBLISHED LOFT. The aft doorway is now a REAL opening (wall built as
   bands around it, dim vestibule inside) closed by a SLIDING leaf on an exterior track —
   opts.doorOpen 0..1 poses it (0 = closed, the fleet default; travel +x, parks over the stbd aft
   wall; no swept arc — a slider's virtue). doorMount(dir,opts) -> threshold + leading-edge anchors
   with open/clear state. The loft is PUBLISHED (camperIsoRig precedent) so boatInteriorRig.js
   measures the room from these exact functions rather than re-deriving the hull.

   Exposes globalThis.CapeIslanderIso = { W,H,PX,DIRS,pivot,order,ROCK,rock(i),render(dir,opts),
   helmSeat,HELM, haulerMount,HAULER, tubMounts,TUBS, navMounts, doorMount,DOOR,HOUSE,loft,
   SCHEMES,schemeIds,defaultScheme,palette,rampFrom,chipWall,C_CAP,
   HULL,BOOT,CREAM,WOOD,GLAS,GOLD,IRON,MOTO,KEY,
   geometry,faces,doorFaces,LEVEL_IDS }.

   PASS 4 — CUTAWAY DATA (upstream ask 2026-08-28; lobsterBoatIsoRig pass-3 conventions — the
   eighth hull to carry the pass). ASK B: every face DECLARES its level in `lv` — an authoring
   cursor set at each build section, nothing derived from geometry; bake via geometry().ids
   (TexCoord1.x). ASK A: geometry() publishes soleZ + ceilingZ (or an EXPLICIT open-above — an
   absent field and an open sky must never look the same) per walkable level, plus a
   machine-readable ceiling.lid — the level a cut takes with it; lid:null is an explicit veto.
   faces() hands the tagged static mesh to the extractor; doorFaces(opts) is the posed leaf
   (lv:'house'); render(dir,{cullLevels:['house']}) is the reference cut. Outside the new fields
   the mesh, ramps and pixels are byte-identical to the adopted rig (60d127c3…). */
(function (root) {
  const PX = 32, S = 32;
  const W = 456, H = 420, cx = 228, cy = 258;   // cell + pivot (projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const ROCK = { frames: 8, rollA: 2.6, pitchA: 1.5, heaveA: 1.1, period: 3.4 };  // big displacement hull — slow, stiff roll
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }
  const L = 12.8, TH = 0.05, DECK = 0.72;
  const NSEG = 24;

  // ---- palette ramps dark->light (KTC: sampled from Art/UI/Roster/CapeIslander.png + Art/Boats/CapeIslander.png) ----
  const HULL  = ['#1e2a24','#2e453a','#3f5e4f','#5c7d6b','#7fa08c','#98b8a3','#b3ccbb'];  // sage-green topsides
  const BOOT  = ['#111b16','#18271f','#22362b','#2d4738','#3a5a48'];                       // dark-green bottom / boot
  const CREAM = ['#8f8974','#a9a28a','#c2bca1','#d5cfb7','#e3ddcb','#efe9d7','#f6f1e3'];  // wheelhouse + buff bulwark liner
  const WOOD  = ['#4a3a2b','#5a4634','#6f6450','#80734f','#94865f','#b3a787','#cdc2a4'];  // cockpit sole / foredeck planking
  const GLAS  = ['#141d22','#22303a','#33424d','#46647a','#6a90a0'];                       // window glass (sea-grey)
  const GOLD  = ['#6f5119','#a8842a','#d9a838','#e7c14a'];                                 // cove line / brass
  const IRON  = ['#141a17','#20291f','#2f3d32','#43554a'];                                 // dark green-black fittings
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];  // mast, stack, metal
  const SAFE  = ['#7a2a14','#a63a18','#cf5320','#e8722e','#f39a52'];                       // signal orange: the lifering
  const KEY   = '#0f1712';
  // ---- paint mixer (OKLCH): any base colour -> a fleet-legal ramp -------------------------------
  // The envelope is puntIsoRig.js / consoleIsoRig.js's, unchanged — same lightness curve, same chroma
  // ceiling, same hue rotations. That is not a copy for its own sake: she shares their rasteriser
  // constants EXACTLY (GAIN 3.0, BIAS 2.7, the same LN key vector, the same 4x4 Bayer), so a ramp
  // that is fleet-legal on the skiff is fleet-legal on her, and a harbour of mixed boats stays one
  // harbour. The rig owns the ramp SHAPE; the caller only picks base colours.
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
  function oklch2hex(L2,C,h){                 // gamut-fit by walking chroma down, so hue/value survive
    let c=C;
    for(let i=0;i<14;i++){ const v=_lin(L2,c,h); if(v.every(x=>x>=-0.002&&x<=1.002)) break; c*=0.9; }
    const v=_lin(L2,c,h).map(x=>('0'+Math.round(clamp01(l2s(x))*255).toString(16)).slice(-2));
    return '#'+v.join('');
  }
  const HUE_WARM=92, HUE_COOL=258;           // key light / sky fill — every ramp in the fleet leans these ways
  const C_CAP=0.115;                         // saturation ceiling: no neon paint in this harbour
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
  // the legal swatch grid a picker offers: chroma peaks midtone, neutral column first
  const CHIP_HUES=[null,22,48,84,132,172,196,232,268,318];
  const CHIP_L=[0.30,0.44,0.57,0.70,0.83,0.94];
  function chipWall(){
    return CHIP_L.map(Lv=>CHIP_HUES.map(h=>{
      if(h==null) return oklch2hex(Lv,0.006,236);
      const env=Math.sin(Math.PI*clamp01((Lv-0.10)/0.88));
      return oklch2hex(Lv, Math.min(C_CAP, 0.018+0.098*env), h);
    }));
  }

  // ---- colourways: presets are just base colours; the mixer derives the ramps -------------------
  // FOUR painted roles on this hull and no more:
  //   hull  = topsides (7 steps)          boot  = boot-top + bottom (5)
  //   house = wheelhouse + bulwark liner (7)   cove = the cove line / brass (4)
  // Everything else — the wood sole, washboards and covering board, the glass, the iron fittings,
  // the mast/stack metal, and the two MOTO-derived darks (blk, dark) — is paint-INDEPENDENT and
  // shared by every scheme. That is what keeps eight repaints reading as one boat in eight colours
  // rather than as eight boats, and it is the same split the lobster kit and the small craft use.
  //
  // ⚠️ The default carries its ramps as LITERALS. 'sage-green' IS the pass-1 KTC bake — the same four
  // arrays that were the MATS const before paint existed — so an unset colourway resolves to the
  // shipped boat exactly, not to the mixer's nearest guess at it. Its `hull`/`boot`/`house`/`cove`
  // hexes below are the step each ramp's own anchor (t=0.78) lands on, quoted so `palette().base`
  // reports something honest; they are never used to derive anything while `ramps` is present.
  const SCHEMES = {
    'sage-green':    { name:'Sage Green', hull:'#98b8a3', boot:'#2d4738', house:'#efe9d7', cove:'#d9a838',
                       ramps:{ hull:HULL, boot:BOOT, house:CREAM, cove:GOLD },   // pass-1 KTC bake, kept exact
                       note:'the boat off the slice — sage topsides, dark-green boot, gold cove, cream house' },
    'banks-white':   { name:'Banks White',    hull:'#eef0ea', boot:'#2d4738', house:'#e6ddc6', cove:'#e0b13a',
                       note:'white topsides over her own green boot — half a Cape Island wharf in one scheme' },
    'bottle-green':  { name:'Bottle Green',   hull:'#31694c', boot:'#16281d', house:'#efe9d7', cove:'#e0b13a',
                       note:'deep bottle topsides, cream house, gold cove — a boat with money kept in her' },
    'wharf-teal':    { name:'Wharf Teal',     hull:'#2ba39a', boot:'#22354a', house:'#eef0ea', cove:'#e0b13a',
                       note:'the fleet teal carried up onto a big hull, white house standing over it' },
    'salt-cod':      { name:'Salt Cod',       hull:'#e3d1a4', boot:'#8f3527', house:'#f6f1e3', cove:'#3b3a33',
                       note:'buff topsides over an oxblood bottom, dark cove — a dory scheme grown up' },
    'slipway-black': { name:'Slipway Black',  hull:'#2a2f33', boot:'#8c3f2c', house:'#eef0ea', cove:'#e6ddc6',
                       note:'tarred topsides, red bottom, white cove — the hard-used one' },
    'mackerel':      { name:'Mackerel',       hull:'#42848c', boot:'#1b2c33', house:'#d5cfb7', cove:'#e0b13a',
                       note:'blue-green topsides the colour of a mackerel’s back, buff house' },
    'herring-gull':  { name:'Herring Gull',   hull:'#c8ccc6', boot:'#1e2124', house:'#f6f1e3', cove:'#a8452f',
                       note:'gull-grey topsides, near-black bottom, a red cove line' },
  };
  const DEFAULT_SCHEME='sage-green';

  const _pal={}; let _palOrder=[];
  function palette(o){
    o=o||{};
    const DF=SCHEMES[DEFAULT_SCHEME];
    const base = o.paint || SCHEMES[o.scheme] || DF;
    const hull=base.hull||DF.hull, boot=base.boot||DF.boot,
          house=base.house||DF.house, cove=base.cove||DF.cove;
    const key=[hull,boot,house,cove,base.ramps?'baked':'mix'].join('|');
    if(_pal[key]) return _pal[key];
    const R=base.ramps||{};
    const hullR=R.hull||rampFrom(hull,7), bootR=R.boot||rampFrom(boot,5,{anchor:0.75}),
          houseR=R.house||rampFrom(house,7), coveR=R.cove||rampFrom(cove,4,{anchor:0.85});
    // ⚠️ KEY ORDER IS LOAD-BEARING and this is the pre-paint MATS order, entry for entry: the face
    // packer resolves an unknown material name to index 0, and the baked scheme tables are matched to
    // the hull mesh's materials POSITIONALLY. Reordering this line repaints the glass with the boot.
    const mats = { hull:{ramp:hullR,off:0}, boot:{ramp:bootR,off:0}, cream:{ramp:houseR,off:0},
                   wood:{ramp:WOOD,off:0}, glas:{ramp:GLAS,off:0}, gold:{ramp:coveR,off:-1},
                   iron:{ramp:IRON,off:0}, moto:{ramp:MOTO,off:0}, blk:{ramp:MOTO,off:-2}, dark:{ramp:MOTO,off:-3},
                   safe:{ramp:SAFE,off:0} };   // appended: the lifering's signal orange (the fleet's SAFE ramp)
    // ⚠️ LAST write wins, and the ramp order is the pre-paint RINDEX's, unchanged. This table is only
    // read by the keyline edge pass (it darkens the far side of a depth step by two ramp steps), so a
    // first-wins rule or a reordered list would move pixels wherever two ramps share a colour.
    const rindex={};
    [hullR,bootR,houseR,WOOD,GLAS,coveR,IRON,MOTO,SAFE].forEach(r=>r.forEach((c,i)=>{ rindex[c]={r,i}; }));
    const out={ key, id:o.paint?'custom':(SCHEMES[o.scheme]?o.scheme:DEFAULT_SCHEME), name:base.name||'Custom',
                base:{hull,boot,house,cove}, note:base.note||'',
                ramps:{hull:hullR,boot:bootR,house:houseR,cove:coveR}, mats, rindex };
    _pal[key]=out; _palOrder.push(key);
    if(_palOrder.length>24){ delete _pal[_palOrder.shift()]; }
    return out;
  }

  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));

  // ---- offsets table: stern(0) -> bow(8). [sheerHalf, bottomHalf, depth, keelZ] (m) ----
  // sweeping sheer: low aft (freeboard for hauling), rising to a high flared bow. Fine forward entry.
  const T = [
    [1.55,1.02,1.34,0.05],   // 0 transom
    [1.86,1.30,1.36,0.01],   // 1
    [2.02,1.44,1.42,0.00],   // 2
    [2.10,1.48,1.50,0.00],   // 3
    [2.10,1.44,1.62,0.00],   // 4 amidships
    [2.00,1.28,1.80,0.02],   // 5
    [1.74,0.96,2.06,0.09],   // 6
    [1.18,0.52,2.42,0.24],   // 7 flared bow
    [0.10,0.05,2.86,0.50],   // 8 high stem
  ];
  const lerp = (a,b,t)=>a+(b-a)*t;
  function station(u){
    const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), fr=f-i;
    const A=T[i], B=T[i+1];
    return { ws:lerp(A[0],B[0],fr), wb:lerp(A[1],B[1],fr), dep:lerp(A[2],B[2],fr),
             kz:lerp(A[3],B[3],fr), y:-L/2+u*L };
  }
  function skin(side,u,frac,inset){
    const st=station(u);
    const ws=st.ws-(inset?TH:0), wb=st.wb-(inset?TH*0.6:0), dep=st.dep-(inset?0.02:0);
    return [ side*lerp(wb,ws,frac), st.y, st.kz+lerp(0,dep,frac) ];
  }
  function dfrac(st){ return Math.max(0.04, Math.min(0.98, (DECK - st.kz)/st.dep)); }

  // ---- generic solids ----
  const ID=(p)=>p;
  const v_sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], v_add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]];
  const v_mul=(a,s)=>[a[0]*s,a[1]*s,a[2]*s], v_norm=(a)=>{const m=Math.hypot(a[0],a[1],a[2])||1;return [a[0]/m,a[1]/m,a[2]/m];};
  const v_cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  function box(c,h,mat,b,db,xf){
    xf=xf||ID;
    const P=(sx,sy,sz)=>xf([c[0]+sx*h[0], c[1]+sy*h[1], c[2]+sz*h[2]]);
    const f=(v)=>({v,mat,b:b||0,db:db||0});
    return [
      f([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)]),      // +z top
      f([P(-1,1,-1),P(1,1,-1),P(1,-1,-1),P(-1,-1,-1)]),  // -z bottom
      f([P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1)]),      // +y front
      f([P(1,-1,1),P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1)]),  // -y back
      f([P(1,1,1),P(1,-1,1),P(1,-1,-1),P(1,1,-1)]),      // +x right
      f([P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1)]),  // -x left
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
  // proud axis-aligned panels (outward normal along the named axis) for house glazing/joinery
  const DBP = 0.05;
  const frontPanel=(y,xa,xb,za,zb,mat,b)=>({v:[[xa,y,zb],[xb,y,zb],[xb,y,za],[xa,y,za]],mat,b:b||0,db:DBP});
  const backPanel =(y,xa,xb,za,zb,mat,b)=>({v:[[xb,y,zb],[xa,y,zb],[xa,y,za],[xb,y,za]],mat,b:b||0,db:DBP});
  const rightPanel=(x,ya,yb,za,zb,mat,b)=>({v:[[x,yb,zb],[x,ya,zb],[x,ya,za],[x,yb,za]],mat,b:b||0,db:DBP});
  const leftPanel =(x,ya,yb,za,zb,mat,b)=>({v:[[x,ya,zb],[x,yb,zb],[x,yb,za],[x,ya,za]],mat,b:b||0,db:DBP});

  // ---- face list ----
  const F = [];
  /* PASS 4 — ASK B: every face declares its level. `lv(id)` is an authoring cursor; whatever
     helper runs next (face / boxF / tubeF / glaze / direct push) carries it. `hull` = the exterior
     silhouette, never culled; `rigging` = a DEDICATED class for mast/boom/aerials so a cut can
     never take them with a room; the rest are walkable level ids (geometry().ids is the bake table). */
  let LV='hull';
  const lv=(id)=>{ LV=id; };
  F.push=function(){ for(let i=0;i<arguments.length;i++) arguments[i].lv=LV; return Array.prototype.push.apply(this,arguments); };
  const face=(v,mat,b,db)=>F.push({v,mat:mat||'hull',b:b||0,db:db||0});
  const boxF=(c,h,mat,b,db)=>{ F.push.apply(F, box(c,h,mat,b,db)); };
  const tubeF=(A,B2,rad,mat,b)=>{ F.push.apply(F, tube(A,B2,rad,mat,b)); };
  // ---- rounded-corner glazing: octagon glass + dark trim frame, auto-oriented to any face ----
  function objNormal(a,b,c){ const ux=b[0]-a[0],uy=b[1]-a[1],uz=b[2]-a[2], vx=c[0]-a[0],vy=c[1]-a[1],vz=c[2]-a[2];
    return [uy*vz-uz*vy, uz*vx-ux*vz, ux*vy-uy*vx]; }
  function faceO(v, outward, mat, b, db){ const n=objNormal(v[0],v[1],v[2]);
    if(n[0]*outward[0]+n[1]*outward[1]+n[2]*outward[2] < 0) v=v.slice().reverse();
    return {v, mat, b:b||0, db:(db==null?DBP:db)}; }
  function rrect(ua,ub,va,vb,c){ return [[ua+c,va],[ub-c,va],[ub,va+c],[ub,vb-c],[ub-c,vb],[ua+c,vb],[ua,vb-c],[ua,va+c]]; }
  function winRR(mapUV, outward, ua,ub,va,vb, cut, mat, b){
    return faceO(rrect(ua,ub,va,vb,cut).map(([u,v])=>mapUV(u,v)), outward, mat, b); }
  function glaze(mk, outward, ua,ub,va,vb, glassB, cut){ cut=cut||0.10;
    F.push(winRR(mk(0.03),  outward, ua-0.06,ub+0.06, va-0.055,vb+0.055, cut+0.03, 'iron', -0.15));  // dark trim frame
    F.push(winRR(mk(0.065), outward, ua,ub, va,vb, cut, 'glas', glassB));                            // rounded glass
  }
  // outer paint scheme, frac 0(keel)->1(sheer): dark-green boot, sage topsides, gold cove, sheer strake
  const OB = [ [0,0.32,'boot',-0.2,0], [0.32,0.87,'hull',0,0], [0.87,0.92,'gold',0.3,0.01], [0.92,1,'hull',0.18,0] ];

  // wheelhouse envelope (boat coords): forward of amidships, over the whaleback foredeck
  const HX = 1.32, HY0 = 0.5, HY1 = 2.9, HZ0 = DECK, HZ1 = 2.98;   // half-width, aft y, fwd y, floor, eaves
  const ROOFZ = 3.02;
const ROOF_AFT = 0.26;                                // the roof's overhang aft of the house's after wall, metres
const LIFERING = { x: -0.83, z: 1.72, r0: 0.17, r1: 0.30, t: 0.07, n: 16, band: 4 };   // on the after wall, port of the door; n segments, every band-th one white (four clean bands)
  const FYb = 2.54, FYt = 3.10;   // raked front wall bottom/top y — module scope since pass 3 (HOUSE reads them)
  const AY = HY0-0.03;
  // the sliding wheelhouse door — aft face, slides to starboard on an exterior track.
  // clearAt: open fraction where the gap first reads 0.55 m (leaf x0 -0.40 + 0.80t vs opening x0+0.55)
  const DOOR = { kind:'slide', face:'aft', y:AY, x0:-0.34, x1:0.40, z0:DECK+0.02, z1:2.34,
                 leaf:{ x0:-0.40, x1:0.46, z1:2.40 }, travel:0.80, dir:+1, clearAt:0.76 };

  (function build(){
    lv('hull');                                   // hull shell + bulwark liner + bottom + covering boards
    // ---- hull shell ----
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG;
        for(const [f0,f1,mat,b,db] of OB)
          face([skin(side,u0,f0),skin(side,u1,f0),skin(side,u1,f1),skin(side,u0,f1)],mat,b,db);
        // inner bulwark liner (buff), deck line -> sheer, 2 bands.
        // Only in the open cockpit (aft of the house) — forward of it the liner is hidden by the
        // house + foredeck, and its inset collapses against the flare, z-fighting cream through the
        // green topside. A small negative db keeps the outer skin winning any residual tie.
        const sa=station(u0), sb=station(u1), fa=dfrac(sa), fb=dfrac(sb);
        if(sa.y <= HY0){
          const LT=0.96;   // stop the liner just below the sheer so it can't z-fight the outer skin / covering board at the rail
          for(let k=0;k<2;k++){
            const g0a=fa+(LT-fa)*k/2, g1a=fa+(LT-fa)*(k+1)/2;
            const g0b=fb+(LT-fb)*k/2, g1b=fb+(LT-fb)*(k+1)/2;
            face([skin(side,u1,g0b,1),skin(side,u0,g0a,1),skin(side,u0,g1a,1),skin(side,u1,g1b,1)],'cream',-1.5,-0.03);
          }
        }
        // bottom (boot)
        face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'boot',-1.0);
        // covering board — dark-brown wood rail cap, widened, runs the full sheer both sides
        const oa=skin(side,u0,1),ob=skin(side,u1,1),ia=skin(side,u0,1,1),ib=skin(side,u1,1,1);
        const inb=(p)=>[p[0]-side*0.32,p[1],p[2]-0.004];
        face([oa,ob,inb(ib),inb(ia)],'wood',-3.7,0.03);
      }
    }
    lv('cockpit');                                // the working deck and everything standing on it
    // ---- cockpit sole (wood), transom -> foredeck bulkhead ----
    const SOLE_U = 0.74;
    const DSEG=20;
    const dw=(u)=>{ const st=station(u); return (lerp(st.wb,st.ws,dfrac(st))-TH)*0.96; };
    for(let i=0;i<DSEG;i++){
      const u0=SOLE_U*i/DSEG, u1=SOLE_U*(i+1)/DSEG;
      face([[-dw(u0),station(u0).y,DECK],[dw(u0),station(u0).y,DECK],[dw(u1),station(u1).y,DECK],[-dw(u1),station(u1).y,DECK]],'wood',-0.35);
    }
    lv('hull');                                   // washboards + covering boards are hull structure
    // washboards (dark-brown side decks) along the FULL sheer, transom -> foredeck bulkhead (owner
    // 2026-07-22: "capes washboards go all the way to foredeck"). Winding forced up-facing per side (matches the covering board).
    const WB=0.42;
    for(const side of [-1,1]){
      for(let i=0;i<DSEG;i++){
        const u0=SOLE_U*i/DSEG, u1=SOLE_U*(i+1)/DSEG;
        const xin=(st)=>side*(st.y>HY0-0.05 ? Math.max(st.ws-TH-WB, HX+0.02) : st.ws-TH-WB);   // clamp clear of the house wall
        const sa=station(u0), sb=station(u1);
        const xo0=side*(sa.ws-TH), xi0=xin(sa), z0=sa.kz+sa.dep-0.02;
        const xo1=side*(sb.ws-TH), xi1=xin(sb), z1=sb.kz+sb.dep-0.02;
        const q = side>0 ? [[xi0,sa.y,z0],[xo0,sa.y,z0],[xo1,sb.y,z1],[xi1,sb.y,z1]]
                         : [[xo0,sa.y,z0],[xi0,sa.y,z0],[xi1,sb.y,z1],[xo1,sb.y,z1]];
        face(q,'wood',-3.6);
      }
    }
    // ---- transom: paint bands carried across ----
    const tp=(s,f)=>skin(s,0,f);
    for(const [f0,f1,mat,b] of OB)
      face([tp(-1,f1),tp(1,f1),tp(1,f0),tp(-1,f0)], mat, (b||0)-0.8, 0.005);
    (function(){ const s0=station(0), zt=s0.kz+s0.dep, wsx=s0.ws-TH;   // covering board across the transom top (closes the dark-brown rail aft)
      face([[-wsx,s0.y,zt],[wsx,s0.y,zt],[wsx,s0.y+0.26,zt-0.004],[-wsx,s0.y+0.26,zt-0.004]],'wood',-3.6,0.03); })();
    lv('foredeck');                               // the cuddy's lid — a walkable level of its own (bulkhead riser + bow bitt ride with it)
    // ---- whaleback foredeck (wood), following the sheer, forward of the house ----
    const FSEG=8, DROP=0.05, FCAP=0.985;
    const fz=(u)=>{ const st=station(u); return st.kz+st.dep-DROP; };
    const fw=(u)=>{ const st=station(u); return Math.max(0.02,(st.ws-TH)*0.92); };
    for(let i=0;i<FSEG;i++){
      const u0=SOLE_U+(FCAP-SOLE_U)*i/FSEG, u1=SOLE_U+(FCAP-SOLE_U)*(i+1)/FSEG;
      face([[-fw(u0),station(u0).y,fz(u0)],[fw(u0),station(u0).y,fz(u0)],[fw(u1),station(u1).y,fz(u1)],[-fw(u1),station(u1).y,fz(u1)]],'wood',0.5,-0.02);
    }
    (function(){ const u=SOLE_U, wv=fw(u)*0.80, z=fz(u), y=station(u).y;   // bulkhead riser under the foredeck lip (inset so its edges clear the hull sheer)
      face([[-wv,y,z],[wv,y,z],[wv,y,DECK],[-wv,y,DECK]],'cream',-1.6,-0.03);
    })();
    boxF([0,5.55,fz(0.965)+0.05],[0.05,0.13,0.05],'iron',0.2,-0.02);   // bow bitt
    lv('cockpit');
    // ---- engine box / hatch amidships in the cockpit ----
    boxF([0,-1.25,DECK+0.20],[0.62,0.72,0.20],'cream',-0.2);
    boxF([0,-1.25,DECK+0.41],[0.66,0.76,0.02],'wood',0.5);             // hatch lid
    lv('hull');
    // ---- stern cleats ----
    for(const s of [-1,1]) boxF([s*(station(0).ws-0.22),-6.05,station(0).kz+station(0).dep+0.03],[0.05,0.09,0.05],'iron',0.15,-0.02);

    lv('house');                                  // walls, glazing, vestibule, door furniture — cuts with the room
    // ---- WHEELHOUSE (forward-raked front — the dated house: front-window TOP overhangs toward the bow) ----
    const AL=[-HX,HY0,HZ0], AR=[HX,HY0,HZ0], ALt=[-HX,HY0,HZ1], ARt=[HX,HY0,HZ1];
    const FLb=[-HX,FYb,HZ0], FRb=[HX,FYb,HZ0], FLt=[-HX,FYt,HZ1], FRt=[HX,FYt,HZ1];
    face([AL,ALt,FLt,FLb],'cream',-0.1);                        // port wall (-x)
    face([AR,FRb,FRt,ARt],'cream',-1.0);                        // starboard wall (+x, shaded)
    face([FLt,FRt,FRb,FLb],'cream',0.35);                       // front wall (forward-raked)
    // aft wall (-y, into cockpit) — bands around a REAL door opening since pass 3
    face([AL,[DOOR.x0,HY0,HZ0],[DOOR.x0,HY0,HZ1],ALt],'cream',-0.7);                          // port of the doorway
    face([[DOOR.x1,HY0,HZ0],AR,ARt,[DOOR.x1,HY0,HZ1]],'cream',-0.7);                          // stbd of the doorway
    face([[DOOR.x0,HY0,DOOR.z1],[DOOR.x1,HY0,DOOR.z1],[DOOR.x1,HY0,HZ1],[DOOR.x0,HY0,HZ1]],'cream',-0.7);  // header
    // roof slab: overhangs the raked brow forward, and runs ROOF_AFT out over the cockpit aft so the deck flood
    // has a flat underside to bolt to clear of the door track
    { const ya=HY0-ROOF_AFT, yf=FYt+0.11;
      boxF([0,(ya+yf)/2,ROOFZ+0.05],[HX+0.11,(yf-ya)/2,0.055],'cream',0.6); }
    // raked-front proud panel helper (outward normal = forward + down, following the rake)
    const _rny=(HZ1-HZ0), _rnz=-(FYt-FYb), _rn=Math.hypot(_rny,_rnz), nY=_rny/_rn, nZ=_rnz/_rn;
    const yFront=(z)=> FYb + (FYt-FYb)*(z-HZ0)/(HZ1-HZ0);
    const frontRaked=(xa,xb,za,zb,mat,b,pr)=>{ pr=(pr==null?0.03:pr);
      const yt=yFront(zb)+nY*pr, yb2=yFront(za)+nY*pr, zt=zb+nZ*pr, zbo=za+nZ*pr;
      return {v:[[xa,yt,zt],[xb,yt,zt],[xb,yb2,zbo],[xa,yb2,zbo]],mat,b:b||0,db:DBP}; };
    // three-pane raked windscreen — rounded corners + dark trim, cream mullions between panes
    for(const [xa,xb] of [[-1.04,-0.50],[-0.34,0.34],[0.50,1.04]])
      glaze((pr)=>((x,z)=>[x, yFront(z)+nY*pr, z+nZ*pr]), [0,nY,nZ], xa,xb, 1.98,2.58, 0.5, 0.05);
    // side windows — two smaller, lightly-rounded, trimmed lights per side
    for(const side of [-1,1]){
      const b0=side<0?-0.15:-1.05, mk=(pr)=>((y,z)=>[side*(HX+pr),y,z]);
      glaze(mk, [side,0,0], HY0+0.26, 1.42, 1.98, 2.44, b0, 0.05);   // aft light
      glaze(mk, [side,0,0], 1.62, 2.36, 1.98, 2.44, b0, 0.05);       // fwd light
    }
    // through the opening: a dim vestibule (sole strip + far bulkhead) so an open door has depth
    face([[DOOR.x0,HY0,HZ0+0.012],[DOOR.x1,HY0,HZ0+0.012],[DOOR.x1,HY0+0.85,HZ0+0.012],[DOOR.x0,HY0+0.85,HZ0+0.012]],'wood',-2.6,-0.02);
    F.push(backPanel(HY0+0.88,DOOR.x0-0.05,DOOR.x1+0.05, HZ0,2.38,'dark',-0.9));
    glaze((pr)=>((x,z)=>[x, AY-pr, z]), [0,-1,0], 0.62,HX-0.14, 2.36,2.68, -0.25, 0.05);  // small aft light (rounded+trim)
    // sliding-door hardware: overhead track to the pocket side + low guide strip
    tubeF([DOOR.x0-0.10, AY-0.10, DOOR.z1+0.10],[Math.min(HX-0.04, DOOR.x1+DOOR.travel+0.14), AY-0.10, DOOR.z1+0.10],0.028,'moto',0.25);
    F.push(backPanel(AY-0.02, DOOR.x0-0.06, Math.min(HX-0.06, DOOR.x1+DOOR.travel+0.10), HZ0+0.015, HZ0+0.05,'iron',-0.6));
    lv('cockpit');                                // free-standing in the cockpit corner — rises from its level, not the house
    // ---- wet-exhaust stack by the house, starboard aft corner ----
    tubeF([0.86,0.34,DECK],[0.86,0.30,2.42],0.085,'moto',-0.1);
    boxF([0.86,0.30,2.46],[0.11,0.11,0.05],'blk',-0.3);                     // stack cap
    lv('rigging');                                // DEDICATED class — never welded to the cullable house
    // ---- signal mast on the house roof (slightly raked) + spreader + hauling boom over the cockpit ----
    tubeF([0,2.46,ROOFZ+0.04],[0,2.36,4.42],0.055,'moto',0.1);            // mast
    tubeF([-0.42,2.42,3.94],[0.42,2.42,3.94],0.035,'moto',0.0);           // spreader
    tubeF([0,2.40,3.86],[0,0.10,3.08],0.045,'wood',0.35);                 // hauling boom aft over cockpit
    boxF([0,2.36,4.46],[0.05,0.05,0.07],'iron',0.3,-0.02);                 // masthead
    lv('cockpit');                                // worked from the cockpit — rises from its level
    // ---- hauling block on the starboard washboard ----
    (function(){ const st=station(0.30), z=st.kz+st.dep; boxF([1.30,st.y,z+0.10],[0.10,0.12,0.10],'iron',0.2);
      tubeF([1.18,st.y,z+0.14],[1.42,st.y,z+0.14],0.05,'moto',0.3); })();  // roller
    lv('house');                                  // on the house's after wall: it cuts with the room
    // ---- lifering in its bracket, port of the door: orange ring, four taped bands, open middle (appended last so
    // every face before it keeps its index) ----
    (function(){ const L=LIFERING, yw=AY-0.005, yf=yw-L.t;
      const P=(r,a,y)=>[L.x+r*Math.cos(a), y, L.z+r*Math.sin(a)];
      for(let i=0;i<L.n;i++){ const a0=2*Math.PI*i/L.n, a1=2*Math.PI*(i+1)/L.n, am=(a0+a1)/2, m=(i%L.band===1)?'cream':'safe';
        F.push(faceO([P(L.r0,a0,yf),P(L.r1,a0,yf),P(L.r1,a1,yf),P(L.r0,a1,yf)],[0,-1,0],m,0.5,0.04));
        F.push(faceO([P(L.r1,a0,yf),P(L.r1,a1,yf),P(L.r1,a1,yw),P(L.r1,a0,yw)],[Math.cos(am),0,Math.sin(am)],m,-0.3,0.04));
        F.push(faceO([P(L.r0,a0,yf),P(L.r0,a1,yf),P(L.r0,a1,yw),P(L.r0,a0,yw)],[-Math.cos(am),0,-Math.sin(am)],m,-0.6,0.04)); }
      boxF([L.x,yw-0.03,L.z+L.r1+0.03],[0.05,0.03,0.025],'iron',0.2,-0.02);   // the bracket it hangs from
    })();
  })();

  // ---- rasterizer (shared recipe) ----
  function normal(a,b,c){
    const ux=b.xr-a.xr,uy=b.yr-a.yr,uz=b.zr-a.zr, vx=c.xr-a.xr,vy=c.yr-a.yr,vz=c.zr-a.zr;
    let nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
    const m=Math.hypot(nx,ny,nz)||1; return [nx/m,ny/m,nz/m];
  }
  function shadeOf(n, se, ce){
    return n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2];
  }
  function camBasis(opts){
    const dir=opts.dir||0, th=dir*Math.PI/4;
    const e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG;
    const roll=(opts.roll||0)*DEG, pitch=(opts.pitch||0)*DEG;
    return { ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e),
      cr:Math.cos(roll), sr:Math.sin(roll), cq:Math.cos(pitch), sq:Math.sin(pitch), heave:(opts.heave||0) };
  }
  function projVert(x,y,z,B,G){
    const gx=G?G.cx:cx, gy=G?G.cy:cy;
    const x1=x*B.cr+z*B.sr, z1=-x*B.sr+z*B.cr;
    const y2=y*B.cq - z1*B.sq, z2=y*B.sq + z1*B.cq;
    const xr=x1*B.ct - y2*B.stt, yr=x1*B.stt + y2*B.ct, zr=z2;
    return { xr,yr,zr, sx:gx+xr*S, sy:gy-(yr*B.se+zr*B.ce)*S - B.heave, d:(yr*B.ce-zr*B.se) };
  }
  function _paint(faces, opts, doEdge, G){
    const PW=G?G.W:W, PH=G?G.H:H;
    const pal=palette(opts), MATS=pal.mats, RINDEX=pal.rindex;   // colour resolves per render, not per rig
    const B=camBasis(opts);
    const zbuf=new Float32Array(PW*PH).fill(Infinity);
    const col=new Array(PW*PH).fill(null);
    const dep=new Float32Array(PW*PH);
    for(const f of faces){
      const rv=f.v.map(([x,y,z])=>projVert(x,y,z,B,G));
      let n=normal(rv[0],rv[1],rv[2]);
      let sh=shadeOf(n, B.se, B.ce); if(sh<0 && ((f.b||0)<=-1)) sh=shadeOf([-n[0],-n[1],-n[2]], B.se, B.ce)*0.9;
      const fidx = sh*GAIN + BIAS + (f.b||0);
      const M = MATS[f.mat] || MATS.hull;
      for(let t=1;t+1<rv.length;t++) fillTri(rv[0],rv[t],rv[t+1]);
      function fillTri(a,b,c){
        const minX=Math.max(0,Math.floor(Math.min(a.sx,b.sx,c.sx)));
        const maxX=Math.min(PW-1,Math.ceil(Math.max(a.sx,b.sx,c.sx)));
        const minY=Math.max(0,Math.floor(Math.min(a.sy,b.sy,c.sy)));
        const maxY=Math.min(PH-1,Math.ceil(Math.max(a.sy,b.sy,c.sy)));
        const area=(b.sx-a.sx)*(c.sy-a.sy)-(c.sx-a.sx)*(b.sy-a.sy);
        if(Math.abs(area)<1e-6) return;
        for(let y=minY;y<=maxY;y++) for(let x=minX;x<=maxX;x++){
          const px=x+0.5, py=y+0.5;
          let w0=((b.sx-px)*(c.sy-py)-(c.sx-px)*(b.sy-py))/area;
          let w1=((c.sx-px)*(a.sy-py)-(a.sx-px)*(c.sy-py))/area;
          let w2=1-w0-w1;
          if(w0<-0.001||w1<-0.001||w2<-0.001) continue;
          const d=w0*a.d+w1*b.d+w2*c.d, deff=d-(f.db||0);
          const i=y*PW+x;
          if(deff<zbuf[i]){
            zbuf[i]=deff; dep[i]=d;
            let base=Math.floor(fidx);
            let idx=base+((fidx-base)>BAYER[x&3][y&3]?1:0)+M.off;
            col[i]=M.ramp[Math.max(0,Math.min(M.ramp.length-1,idx))];
          }
        }
      }
    }
    const out=new Array(PW*PH).fill(null); out.dep=dep;   // depth rides along for the cutaway composite (boatCutawayRig.js)
    for(let i=0;i<PW*PH;i++) out[i]=col[i];
    if(doEdge){
      for(let y=0;y<PH;y++) for(let x=0;x<PW;x++){
        const i=y*PW+x; if(!col[i]) continue;
        for(const [dx,dy] of [[1,0],[0,1]]){
          const nx=x+dx, ny=y+dy; if(nx>=PW||ny>=PH) continue;
          const j=ny*PW+nx; if(!col[j]) continue;
          if(Math.abs(dep[i]-dep[j])>0.30){
            const far=dep[i]>dep[j]?i:j, e=RINDEX[col[far]];
            if(e && e.i>0) out[far]=e.r[Math.max(0,e.i-2)];
          }
        }
      }
    }
    for(let y=0;y<PH;y++) for(let x=0;x<PW;x++){
      const i=y*PW+x; if(out[i]) continue;
      let touch=false;
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){
        const nx=x+dx, ny=y+dy;
        if(nx>=0&&nx<PW&&ny>=0&&ny<PH&&col[ny*PW+nx]){ touch=true; break; }
      }
      if(touch){ out[i]=KEY; dep[i]=Infinity; }
    }
    return out;
  }
  function _toRGBA(out, PW, PH){
    PW=PW||W; PH=PH||H;
    const rgba=new Uint8ClampedArray(PW*PH*4); if(out.dep) rgba.dep=out.dep;
    for(let i=0;i<PW*PH;i++){
      const c=out[i]; if(!c){ rgba[i*4+3]=0; continue; }
      rgba[i*4]=parseInt(c.slice(1,3),16); rgba[i*4+1]=parseInt(c.slice(3,5),16);
      rgba[i*4+2]=parseInt(c.slice(5,7),16); rgba[i*4+3]=255;
    }
    return rgba;
  }
  // ---- the sliding leaf — built per render so opts.doorOpen (0..1) can pose it ----
  function doorFaces(opts){
    const t = Math.max(0, Math.min(1, opts && opts.doorOpen!=null ? +opts.doorOpen : 0));
    const s = t*DOOR.travel, Lf=DOOR.leaf, x0=Lf.x0+s, x1=Lf.x1+s, y=AY-0.085, z0=DOOR.z0, z1=Lf.z1;
    const out=[], mk=(pr)=>((x,z)=>[x, y-0.012-pr, z]);
    out.push({v:[[x1,y,z1],[x0,y,z1],[x0,y,z0],[x1,y,z0]],mat:'cream',b:0.15,db:DBP+0.02});                 // the leaf
    out.push({v:[[x1-0.06,y-0.012,z0+0.80],[x0+0.06,y-0.012,z0+0.80],[x0+0.06,y-0.012,z0+0.10],[x1-0.06,y-0.012,z0+0.10]],mat:'cream',b:-0.85,db:DBP+0.03});  // recessed lower panel
    out.push(winRR(mk(0.0),  [0,-1,0], x0+0.12,x1-0.16, 1.88,2.28, 0.12,'iron',-0.15));                     // window trim
    out.push(winRR(mk(0.012),[0,-1,0], x0+0.17,x1-0.21, 1.94,2.22, 0.09,'glas',-0.30));                     // leaf glass
    for(const hx of [x0+0.10, x1-0.10])                                                                     // top hangers
      out.push({v:[[hx+0.035,y-0.015,DOOR.z1+0.12],[hx-0.035,y-0.015,DOOR.z1+0.12],[hx-0.035,y-0.015,z1-0.03],[hx+0.035,y-0.015,z1-0.03]],mat:'moto',b:0.3,db:DBP+0.03});
    out.push.apply(out, tube([x0+0.07,y-0.045,1.02],[x0+0.07,y-0.045,1.44],0.021,'gold',0.5));              // brass pull, leading edge
    out.forEach(f=>{ f.lv='house'; });            // the posed leaf cuts with the room (pass 4)
    return out;
  }
  function render(dir, opts){
    opts = (typeof opts==='number') ? {elev:opts} : (opts||{});
    let fl = F.concat(doorFaces(opts));
    if(opts.cullLevels && opts.cullLevels.length){ const cut=new Set(opts.cullLevels); fl=fl.filter(f=>!cut.has(f.lv)); }   // pass-4 reference cut; absent → byte-identical
    if(opts.cutaway && root.BoatCutaway) fl=root.BoatCutaway.filter(fl, root.CapeIslanderIso, Object.assign({}, opts, {dir}));   // the depth-correct section — boatCutawayRig.js owns the rule set; absent → byte-identical
    return _toRGBA(_paint(fl, Object.assign({}, opts, {dir}), true));
  }

  // ---- deck anchors (cell coords; pass rock(i) so they ride the wave) ----
  const HELM = { x:0, y:1.35, z:DECK+0.02 };                  // skipper stands at the wheel, forward in the house
  function helmSeat(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), p=projVert(HELM.x, HELM.y, HELM.z, B);
    return { x:p.sx, y:p.sy };
  }
  const HAULER = (function(){ const st=station(0.30); return { x:1.30, y:st.y, z:st.kz+st.dep+0.14 }; })();
  function haulerMount(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), p=projVert(HAULER.x, HAULER.y, HAULER.z, B);
    return { x:p.sx, y:p.sy };
  }
  // cockpit tote anchors (boat-local; two rows aft of the house + one at the transom quarter)
  const TUBS = [ {x:-0.78,y:-1.9,z:DECK}, {x:0.78,y:-1.9,z:DECK},
                 {x:-0.78,y:-3.4,z:DECK}, {x:0.78,y:-3.4,z:DECK}, {x:0,y:-4.8,z:DECK} ];
  function tubMounts(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts);
    return TUBS.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return {x:p.sx, y:p.sy}; });
  }
  // nav-light points for the night bake: bow port/star sidelights, stern light, masthead
  function navMounts(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), s7=station(0.965), s0=station(0);
    const pt=(x,y,z)=>{ const p=projVert(x,y,z,B); return {x:p.sx,y:p.sy}; };
    return {
      port:  pt(-(s7.ws-0.10), s7.y-0.2, s7.kz+s7.dep+0.06),
      star:  pt( (s7.ws-0.10), s7.y-0.2, s7.kz+s7.dep+0.06),
      stern: pt(0, s0.y+0.05, s0.kz+s0.dep+0.10),
      mast:  pt(0, 2.36, 4.46),
    };
  }

  // door threshold anchor + open-state report for the enter cue
  function doorMount(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const t = Math.max(0, Math.min(1, opts.doorOpen!=null?+opts.doorOpen:0));
    const B=camBasis(opts), p=projVert((DOOR.x0+DOOR.x1)/2, AY, DECK, B);
    const le=projVert(DOOR.leaf.x0+t*DOOR.travel, AY-0.085, DECK, B);
    return { x:p.sx, y:p.sy, lead:{x:le.sx,y:le.sy}, open:t, clear:t>=DOOR.clearAt };
  }
  // hull half-width at (y, z) and sheer height at y — the two reads an interior shell needs
  function halfAtZ(y, z){ const st=station(Math.max(0,Math.min(1,(y+L/2)/L)));
    const fr=Math.max(0,Math.min(1,(z-st.kz)/st.dep)); return lerp(st.wb,st.ws,fr); }
  function sheerZ(y){ const st=station(Math.max(0,Math.min(1,(y+L/2)/L))); return st.kz+st.dep; }
  /* THE HOUSE, published. boatInteriorRig.js builds the room inside this shell and MUST measure
     against these exact numbers — nothing here is re-derived there. */
  const HOUSE = {
    kind:'wheelhouse', soleZ:DECK, eaveZ:HZ1, roofZ:ROOFZ,
    yAft:HY0, yFwd:FYb, hxAft:HX, hxFwd:HX, hxAt:(y)=>HX,
    front:{ kind:'rake', yBot:FYb, yTop:FYt, zBot:DECK,
            glass:{ z0:1.98, z1:2.58, panes:[[-1.04,-0.50],[-0.34,0.34],[0.50,1.04]] } },
    sideGlass:{ z0:1.98, z1:2.44, runs:[[HY0+0.26,1.42],[1.62,2.36]] },
    aftGlass:{ x0:0.62, x1:HX-0.14, z0:2.36, z1:2.68 },
    door:DOOR,
    cuddy:{ y0:FYb, y1:5.55, soleZ:0.30, opening:{ x0:-0.30, x1:0.30, z0:DECK, z1:1.80 },
            step:{ riser:0.42, treads:2 } },
  };
  /* PASS 4 — ASK A: geometry(). One record per WALKABLE level: soleZ + the ceiling, DECLARED from
     the same constants the mesh is built from (never re-measured off it). An open sky is an
     explicit {kind:'open'} — an absent field and an open sky must never look the same. ceiling.lid
     is machine-readable: the level a cut takes with it; lid:null is an explicit veto. `ids` is the
     TexCoord1.x bake table shared by the face tags and these level records. */
  const LEVEL_IDS = { hull:0, cockpit:1, foredeck:2, house:3, cuddy:4, rigging:5 };
  function geometry(){
    const C=HOUSE.cuddy;
    const cl=(y)=>+(sheerZ(y)-0.16).toFixed(3);   // cuddy ceiling law — the whaleback underside boatInteriorRig dresses (lobster law: 0.05 surface drop + 0.11 planking)
    const fs=(y)=>+(sheerZ(y)-0.05).toFixed(3);   // foredeck walking surface (fz: kz+dep-DROP)
    const yFA=+station(0.74).y.toFixed(3), yFF=+station(0.985).y.toFixed(3);   // foredeck aft bulkhead / forward cap (SOLE_U / FCAP)
    return {
      schema:'hidden-harbours/hull-geometry@1', hull:'capeIslanderIsoRig', units:'m',
      frame:'+x stbd, +y bow, +z up; origin amidships, keel bottom, centreline',
      ids:Object.assign({}, LEVEL_IDS),
      riggingClass:'rigging — mast, spreader, hauling boom, masthead: tagged by CLASS, never welded to a cullable room',
      levels:[
        { id:'house', deck:'house_sole', soleZ:DECK, ceilingZ:HZ1,
          ceiling:{ kind:'hard', lid:null, z:HZ1, of:'wheelhouse eave — the deckhead the interior dresses; the roof slab above is exterior cladding' } },
        { id:'cuddy', deck:'cuddy_sole', soleZ:C.soleZ, ceilingZ:cl(C.y0),
          ceiling:{ kind:'raked', lid:'foredeck', zAft:cl(C.y0), zFwd:cl(C.y1), y0:C.y0, y1:C.y1,
                    of:'whaleback foredeck underside = sheerZ(y)-0.16, rising toward the bow; ceilingZ is the honest minimum at the companionway (two steps down off the house sole)' } },
        { id:'cockpit', deck:'cockpit', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'open working cockpit — no hardtop on this hull; boom and mast overhead are rigging class' } },
        { id:'foredeck', deck:'foredeck', soleZ:fs(yFA), ceilingZ:null,
          sole:{ kind:'raked', zAft:fs(yFA), zFwd:fs(yFF), follows:'sheer - 0.05 over y '+yFA+'..'+yFF },
          ceiling:{ kind:'open', lid:null } },
      ],
    };
  }
  function faces(){ return F; }   // the static TAGGED mesh; the posed leaf is doorFaces(opts)
  root.CapeIslanderIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV,
    order:['N','NE','E','SE','S','SW','W','NW'], HULL, BOOT, CREAM, WOOD, GLAS, GOLD, IRON, MOTO, KEY,
    render, ROCK, rock:rockMotion, helmSeat, HELM, haulerMount, HAULER, tubMounts, TUBS, navMounts,
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, palette, rampFrom, chipWall, C_CAP,
    doorMount, DOOR, HOUSE, geometry, faces, doorFaces, LEVEL_IDS,
    loft:{ station, skin, dfrac, halfAtZ, sheerZ, L, TH, DECK, SOLE_U:0.74, NSEG,
           house:HOUSE, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } } };
})(typeof globalThis!=='undefined'?globalThis:window);
