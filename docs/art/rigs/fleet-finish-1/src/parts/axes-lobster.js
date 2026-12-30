  // ============================ OKLCH ramp generation (unchanged, pass 1) ============================
  function oklchHex(Lp, C, h){
    const hr = h*DEG, a = C*Math.cos(hr), b = C*Math.sin(hr);
    const l_ = Lp + 0.3963377774*a + 0.2158037573*b;
    const m_ = Lp - 0.1055613458*a - 0.0638541728*b;
    const s_ = Lp - 0.0894841775*a - 1.2914855480*b;
    const l = l_*l_*l_, m = m_*m_*m_, s = s_*s_*s_;
    const r =  4.0767416621*l - 3.3077115913*m + 0.2309699292*s;
    const g = -1.2684380046*l + 2.6097574011*m - 0.3413193965*s;
    const bb = -0.0041960863*l - 0.7034186147*m + 1.7076147010*s;
    const enc = (u)=>{ u = u<=0.0031308 ? 12.92*u : 1.055*Math.pow(Math.max(u,0),1/2.4)-0.055;
      const n = Math.round(Math.max(0,Math.min(1,u))*255); return (n<16?'0':'')+n.toString(16); };
    return '#'+enc(r)+enc(g)+enc(bb);
  }
  function mkRamp(n, L0, L1, C, h){
    const out = [];
    for(let i=0;i<n;i++){ const t = n===1?0:i/(n-1);
      out.push(oklchHex(L0+(L1-L0)*t, C*(1-0.12*t), h)); }
    return out;
  }

  // shared, paint-independent ramps (sampled, KTC)
  const DECKF = ['#5f655f','#767c73','#8d9289','#a2a79d','#b6bbb0','#c8ccc2'];
  const GRIP  = ['#33372f','#3f4339','#4b4f44','#575b4f','#63675a','#6f7365'];
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];
  const IRON  = ['#0e1114','#171b21','#232a32','#333c46'];
  const KEY   = '#0d1418';

  // the original sampled Knuckles & Claws slice, kept literal so `gelcoat` matches the canonical bake
  const KTC_TOP  = ['#7c848a','#9aa2a6','#b7bfbf','#d0d7d4','#e4e9e3','#f0f3ed','#f9fbf5'];
  const KTC_BOOT = ['#0a0d12','#10141b','#171d27','#212836','#2c3444'];
  const KTC_HOUS = ['#868e93','#a2aaae','#bfc6c6','#d6dbd7','#e8ebe5','#f2f4ee','#fbfcf6'];
  const KTC_STRP = ['#0f2f57','#194d84','#2668a9','#3a81c6','#579ad9'];

  /* 12 paint identities (unchanged from pass 1 — the paint kit is signed off). spec = [Ldark, Llight,
     chroma, hue]; topsides/house 7 steps, boot/stripe 5. Flat-facet shading (GAIN 3.0 / BIAS 2.7) lands
     most lit hull faces on steps 3-5, so dark paints keep a compressed low L range. */
  const PAINTS = [
    { id:'gelcoat',  label:'WHITE GELCOAT',  note:'The canonical Knuckles & Claws slice — white topsides, near-black boot, twin blue stripes.',
      literal:{ top:KTC_TOP, boot:KTC_BOOT, stripe:KTC_STRP, house:KTC_HOUS } },
    { id:'harbour',  label:'HARBOUR NAVY',   note:'Deep navy topsides, white house, a red waterline and cove.',
      top:[0.24,0.52,0.080,262], boot:[0.16,0.29,0.050,262], stripe:[0.38,0.64,0.150,30],  house:[0.60,0.96,0.008,250] },
    { id:'spruce',   label:'SPRUCE GREEN',   note:'Dark spruce topsides over a black bottom, cream cove — the old wooden-boat scheme.',
      top:[0.26,0.52,0.062,152], boot:[0.15,0.28,0.016,150], stripe:[0.58,0.84,0.050,92],  house:[0.60,0.95,0.020,96] },
    { id:'ochre',    label:'OCHRE',          note:'Mustard-ochre topsides, dark green boot — the loudest hull in the harbour.',
      top:[0.44,0.74,0.100,82],  boot:[0.17,0.30,0.040,150], stripe:[0.26,0.48,0.055,150], house:[0.62,0.96,0.014,88] },
    { id:'oxblood',  label:'OXBLOOD',        note:'Deep oxblood topsides with a cream cove stripe.',
      top:[0.30,0.58,0.105,26],  boot:[0.16,0.28,0.040,20],  stripe:[0.60,0.86,0.045,88],  house:[0.62,0.95,0.014,60] },
    { id:'fog',      label:'FOG GREY',       note:'Pale cool grey topsides, white house, oxblood boot.',
      top:[0.50,0.86,0.014,232], boot:[0.22,0.38,0.085,24],  stripe:[0.34,0.58,0.095,24],  house:[0.64,0.97,0.006,240] },
    { id:'capelin',  label:'CAPELIN',        note:'Seafoam blue-green topsides, blue cove — the inshore favourite.',
      top:[0.52,0.86,0.042,178], boot:[0.16,0.28,0.025,200], stripe:[0.40,0.64,0.095,235], house:[0.64,0.96,0.008,190] },
    { id:'buff',     label:'DORY BUFF',      note:'Buff-tan topsides over an oxblood bottom, straight off a dory.',
      top:[0.54,0.87,0.052,74],  boot:[0.22,0.38,0.085,24],  stripe:[0.34,0.58,0.090,26],  house:[0.64,0.96,0.016,72] },
    { id:'tarblack', label:'TAR BLACK',      note:'Black topsides, white cove, red boot — the hard-used workhorse.',
      top:[0.19,0.44,0.010,250], boot:[0.26,0.42,0.120,28],  stripe:[0.64,0.90,0.006,250], house:[0.58,0.94,0.006,250] },
    { id:'bluefin',  label:'BLUEFIN',        note:'Mid cerulean topsides, white house, white cove.',
      top:[0.38,0.68,0.100,250], boot:[0.16,0.28,0.040,250], stripe:[0.66,0.92,0.008,240], house:[0.64,0.97,0.006,240] },
    { id:'rust',     label:'RED LEAD',       note:'Red-lead primer topsides — never finished, always working.',
      top:[0.40,0.70,0.110,45],  boot:[0.18,0.31,0.035,40],  stripe:[0.26,0.50,0.034,46],  house:[0.60,0.92,0.022,62] },
    { id:'pearl',    label:'PEARL & GOLD',   note:'Off-white pearl topsides, blue-grey boot, a gold cove line.',
      top:[0.56,0.92,0.018,88],  boot:[0.22,0.36,0.028,250], stripe:[0.52,0.76,0.090,78],  house:[0.64,0.98,0.008,88] },
  ];
  const PAINT_BY = {}; PAINTS.forEach(p=>{ PAINT_BY[p.id]=p; });
  const _rampCache = {};
  function paintRamps(id){
    const p = PAINT_BY[id] || PAINT_BY.gelcoat;
    if(_rampCache[p.id]) return _rampCache[p.id];
    const r = p.literal ? p.literal : {
      top:    mkRamp(7, p.top[0],    p.top[1],    p.top[2],    p.top[3]),
      boot:   mkRamp(5, p.boot[0],   p.boot[1],   p.boot[2],   p.boot[3]),
      stripe: mkRamp(5, p.stripe[0], p.stripe[1], p.stripe[2], p.stripe[3]),
      house:  mkRamp(7, p.house[0],  p.house[1],  p.house[2],  p.house[3]),
    };
    return (_rampCache[p.id] = r);
  }
  // ============================ variant axes ============================
  /* SIZE: scalars + the GEAR LEVEL. houseK scales the house-height floor; glassK the window-band depth.
     lightStep/paneStep add/drop side lights and screen panes. Booleans are the fit-out: dome, pods,
     washboard rails, roof liferaft, flood bar, side exhaust, hatch count. */
  const SIZES = [
    { id:'inshore',  label:'INSHORE',  loa:8.6,  beam:0.80, dep:0.88, gear:0.85, houseK:0.96, glassK:0.94,
      lightStep:-1, paneStep:-1, radar:false, pods:false, rails:false, raft:false, floods:false, exhaust:false, hatches:2,
      note:'Small day boat — beamier for her length, shallow. One light fewer a side, one screen pane fewer, no dome, no stack of electronics: harbour gear for short strings.' },
    { id:'standard', label:'STANDARD', loa:12.0, beam:1.00, dep:1.00, gear:1.00, houseK:1.00, glassK:1.00,
      lightStep:0,  paneStep:0,  radar:true,  pods:false, rails:false, raft:false, floods:false, exhaust:true,  hatches:3,
      note:'The Tier-3 hull. The 12 m boat the fleet is measured against.' },
    { id:'offshore', label:'OFFSHORE', loa:14.6, beam:1.14, dep:1.10, gear:1.06, houseK:1.10, glassK:1.12,
      lightStep:1,  paneStep:0,  radar:true,  pods:true,  rails:true,  raft:true,  floods:true,  exhaust:true,  hatches:3,
      note:'Big boat for the outside grounds: taller house with deeper glass and an extra light a side, stanchion rails down both washboards, pods and a flood bar on the arch, a liferaft canister on the roof.' },
  ];
  /* STYLE: the aft arrangement ONLY. ext = how far the roof cantilevers aft of the house, metres at
     12 m (null = roof stops at the house). No support posts anywhere — the extension is a cantilever.
     arch = stainless radar arch over the cabin roof. */
  const STYLES = [
    { id:'open',    label:'OPEN BOAT', ext:null, posts:0, arch:false,
      note:'Roof stops at the house and the deck is open to the sky — the cheap arrangement, and the one the older boats keep. The masthead is whatever the region ships: rail and light pole, mast and boom, or the stack.' },
    { id:'hardtop', label:'HARDTOP',   ext:1.15, posts:0, arch:true,
      note:'A short roof extension carried aft off the house — a clean cantilever, no posts — sheltering the helm and the hauling station, with a stainless arch over the cabin for the radar and aerials (the inshore boat goes without the dome).' },
  ];
  /* REGION: hull offsets table (stern(0)->bow(8), [sheerHalf, bottomHalf, depth, keelZ] at 12 m, scaled
     by size) + the complete wheelhouse DNA + a rig signature.
       house: hfA/hfF house span as fractions of L (aft wall fwd of amidships -> front wall)
              hx     house half-width as a fraction of the sheer half-width (capped inside the hull)
              minH   house-height floor in metres (the glazing can only grow it)
              glassH window-band depth · cut corner cut radius · round bezier segs (1 = hard chamfer)
              frame  trim-frame width · srake windscreen top-vs-bottom y offset (+fwd brow / -recline)
              panes  windscreen panes · lights side lights (at standard) · mull mullion width (m at 12 m)
              nose   windowless tapered nose length · post solid corner post between glass and nose
              visor  roof lip forward of the screen top · doorH door height off the sole
       sig: 'roofrail' | 'mastboom' | 'stack' */
  const REGIONS = [
    { id:'northumberland', label:'NORTHUMBERLAND STRAIT', rake:0.50, wb:0.44, sig:'roofrail',
      house:{ hfA:0.020, hfF:0.355, hx:0.76, minH:2.20, glassH:0.56, cut:0.055, round:1, frame:0.048,
              srake:-0.34, panes:3, lights:4, mull:0.15, nose:0.60, post:0.16, visor:0.16, doorH:2.00, runA:0.14 },
      note:'The Strait sedan: a long full-width house wearing a band of lights down each side, a low rail around the cabin top and flag whips aft — tuna blood. Beamy hull, raked stem, springy sheer, a broad near-flat run aft.',
      T:[[1.80,1.48,1.14,0.05],[2.06,1.62,1.13,0.01],[2.18,1.66,1.19,0.00],[2.22,1.62,1.30,0.00],
         [2.20,1.50,1.45,0.00],[2.04,1.24,1.66,0.01],[1.74,0.88,1.95,0.06],[1.20,0.44,2.24,0.18],[0.12,0.05,2.44,0.40]] },
    { id:'fundy', label:'BAY OF FUNDY', rake:0.24, wb:0.47, sig:'mastboom',
      house:{ hfA:0.130, hfF:0.320, hx:0.64, minH:2.26, glassH:0.44, cut:0.020, round:1, frame:0.075,
              srake:+0.14, panes:2, lights:2, mull:0.24, nose:0.60, post:0.14, visor:0.22, doorH:1.95, runA:0.12 },
      note:'Cape-Islander lineage for the big tides: a tall flared stem, high freeboard, a narrow tucked transom — and a short house set forward wearing a proper hauling mast and boom over the working deck. Small punched lights on heavy frames, and the old forward brow.',
      T:[[1.58,1.26,1.36,0.06],[1.90,1.46,1.32,0.02],[2.08,1.56,1.36,0.00],[2.16,1.56,1.46,0.00],
         [2.16,1.44,1.62,0.00],[2.04,1.18,1.86,0.01],[1.80,0.84,2.18,0.07],[1.34,0.42,2.30,0.18],[0.14,0.05,2.56,0.40]] },
    { id:'newfoundland', label:'NEWFOUNDLAND', rake:0.08, wb:0.53, sig:'stack',
      house:{ hfA:0.065, hfF:0.340, hx:0.78, minH:2.62, glassH:0.74, cut:0.150, round:2, frame:0.034,
              srake:-0.12, panes:3, lights:2, mull:0.30, nose:0.50, post:0.18, visor:0.26, doorH:2.05, runA:0.12 },
      note:'Longliner blood: a tall house full of deep glass on a straight-sheered, plumb-stemmed hull with a wide square transom and heavy bulwarks. A near-plumb screen under a heavy visor, a dry stack aft of the house, and the roof edge picked out in the cove colour.',
      T:[[2.00,1.70,1.26,0.04],[2.16,1.78,1.26,0.01],[2.24,1.78,1.30,0.00],[2.26,1.72,1.38,0.00],
         [2.24,1.58,1.48,0.00],[2.12,1.34,1.64,0.01],[1.88,1.00,1.86,0.05],[1.36,0.52,2.10,0.16],[0.14,0.06,2.30,0.36]] },
  ];
  const byId = (arr,id,def)=>arr.find(o=>o.id===id) || arr.find(o=>o.id===def);
  const NSEG = 24, TH = 0.05;

  // ============================ resolve a variant descriptor ============================
  const SILL_CLEAR = 0.19, EAVE_CLEAR = 0.24;   // above MIN_CLEAR + the widest frame, by construction
  function resolve(v){
    v = v || {};
    const Z = byId(SIZES, v.size, 'standard'), Y = byId(STYLES, v.style, 'hardtop'),
          R = byId(REGIONS, v.region, 'northumberland');
    const paint = PAINT_BY[v.paint] ? v.paint : 'gelcoat';
    const L = Z.loa, bK = Z.beam, dK = Z.dep, gK = Z.gear, lK = L/12;
    const T = R.T.map(([ws,wb,dep,kz])=>[ws*bK, wb*bK, dep*dK, kz*dK]);
    const RAKE = R.rake*lK;
    const DECK = 0.50*dK;
    const HS = R.house;
    const HYaft = HS.hfA*L, HYfwd = HS.hfF*L, houseLen = HYfwd-HYaft;
    const cockLen = HYaft + L/2;
    const extAft = Y.ext==null ? null : HYaft - Y.ext*lK;
    const station = (u)=>{
      const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), fr=f-i, A=T[i], B=T[i+1];
      return { ws:lerp(A[0],B[0],fr), wb:lerp(A[1],B[1],fr), dep:lerp(A[2],B[2],fr),
               kz:lerp(A[3],B[3],fr), y:-L/2+u*L };
    };
    const uOf = (y)=>Math.max(0,Math.min(1,(y+L/2)/L));
    const sheerAt = (y)=>{ const st=station(uOf(y)); return st.kz+st.dep; };
    /* House plan — PARALLEL side walls over the whole glazed run (the skew fix), then a short windowless
       tapered nose to the windscreen. HX is capped inside the hull along the full run. */
    const noseLen = HS.nose*lK, noseY = HYfwd - noseLen;
    const wsIn = (y)=>station(uOf(y)).ws - TH - 0.10*bK;
    let HX = HS.hx * station(uOf(HYaft + 0.30*houseLen)).ws;
    for(let k=0;k<=8;k++) HX = Math.min(HX, wsIn(HYaft + (noseY-HYaft)*k/8));
    const HXf = Math.min(HX*0.90, wsIn(HYfwd)+0.04);
    /* Level glazing band. The side/aft sill clears the highest deck under the GLAZED RUN (not under the
       whole house — the run stops at the corner post, before the sheer sweeps up). The windscreen keeps
       the same head but may take a higher sill on a high-foredeck hull; the house grows for whichever
       band needs more. */
    const deckUnderWall = (y)=> (y <= HYaft+1e-4) ? DECK : sheerAt(y) - 0.05*dK;
    const yGlassF = noseY - HS.post*lK;
    const GLASS_H = HS.glassH*Z.glassK;
    const CAP = (EAVE_CLEAR + HS.frame)*dK;
    const sillZ = deckUnderWall(yGlassF) + SILL_CLEAR*dK;
    const scrSill0 = Math.max(sillZ, deckUnderWall(HYfwd) + (0.10 + HS.frame + 0.05)*dK);
    const houseH = Math.max( HS.minH*dK*Z.houseK,
                             sillZ + GLASS_H*dK + CAP - DECK,
                             scrSill0 + 0.42*dK + CAP - DECK );
    const HZ0 = DECK, HZ1 = DECK+houseH;
    const headZ = Math.min(HZ1 - CAP, sillZ + GLASS_H*dK);
    const scrSill = scrSill0, scrHead = Math.min(HZ1 - CAP, Math.max(headZ, scrSill + 0.42*dK));
    const ROOFZ = HZ1+0.06;
    const FYb = HYfwd, FYt = HYfwd + HS.srake*lK;
    const V = { size:Z, style:Y, region:R, paint, L, bK, dK, gK, lK, T, RAKE, DECK,
                HYaft, HYfwd, houseLen, cockLen, houseH, HZ0, HZ1, ROOFZ, extAft, WB:R.wb*bK,
                HX, HXf, noseY, noseLen, FYb, FYt, sillZ, headZ, scrSill, scrHead,
                GLASS_H, CAP, deckUnderWall,
                key:[Z.id,Y.id,R.id,paint].join('|') };
    V.station = station;
    V.uOf = uOf;
    V.sheerAt = sheerAt;
    V.yFront = (z)=>FYb + (FYt-FYb)*(z-HZ0)/(HZ1-HZ0);
    // raked stem: the shift pivots at frac 0.75, so the stemhead leans out while LOA stays in the cell
    V.bowRake = (u,frac)=>{ const t=Math.max(0,(u-0.60)/0.40), s=t*t*(3-2*t); return RAKE*s*(frac-0.75); };
    V.skin = (side,u,frac,inset)=>{
      const st=V.station(u);
      const ws=st.ws-(inset?TH:0), wb=st.wb-(inset?TH*0.6:0), dep=st.dep-(inset?0.02:0);
      return [ side*lerp(wb,ws,frac), st.y+V.bowRake(u,frac), st.kz+lerp(0,dep,frac) ];
    };
    V.dfrac = (st)=>Math.max(0.04, Math.min(0.98, (DECK-st.kz)/st.dep));
    V.HXat = (y)=> y<=noseY ? HX : lerp(HX, HXf, Math.max(0,Math.min(1,(y-noseY)/noseLen)));
    V.hy = (f)=>HYaft + f*houseLen;
    V.cy = (f)=>HYaft - f*cockLen;
    V.SOLE_U = uOf(HYfwd);
    V.dw = (u)=>{ const st=V.station(u); return (lerp(st.wb,st.ws,V.dfrac(st))-TH)*0.96; };
    V.fz = (u)=>{ const st=V.station(u); return st.kz+st.dep-0.05*dK; };
    V.fw = (u)=>{ const st=V.station(u); return Math.max(0.02, st.ws-0.30*bK); };
    V.fy = (u)=>V.station(u).y + V.bowRake(u,1);
    return V;
  }

  /* ============================ glazing plan ============================
     Rectangles only. n equal lights on equal PLUMB mullions across the run [runA .. corner post], one
     level sill, one level head. n = region lights + size step, and a light is never narrower than
     0.55 m. The windscreen band lives between the corner posts on the raked plane. */
  function windowPlan(V){
    const HS=V.region.house;
    const yA = V.HYaft + HS.runA*V.lK;
    const yF = V.noseY - HS.post*V.lK;
    const span = Math.max(0.30, yF - yA);
    const gap = HS.mull*V.lK;
    let n = Math.max(1, HS.lights + V.size.lightStep), w = (span - gap*(n-1))/n;
    while(n>1 && w < 0.50*V.lK){ n--; w = (span - gap*(n-1))/n; }
    let y00 = yA;
    if(n===1 && w > 1.25*V.lK){ y00 = yA + (w - 1.25*V.lK)/2; w = 1.25*V.lK; }   // a lone light stays a window, not a slot
    const side=[];
    for(let i=0;i<n;i++){ const y0=y00+i*(w+gap); side.push({ y0, y1:y0+w }); }
    const sp = Math.max(2, HS.panes + V.size.paneStep);
    const X = 0.92*V.HXf, mg = 0.12*V.lK, pw = (2*X - mg*(sp-1))/sp, panes=[];
    for(let i=0;i<sp;i++){ const a=-X+i*(pw+mg); panes.push([a, a+pw]); }
    const aftX = V.region.id==='fundy' ? [0.44,0.88] : [0.37,0.90];
    return {
      side, lightW:w, mullion:gap, sill:V.sillZ, head:V.headZ,
      cut:HS.cut*V.dK, round:HS.round, frame:HS.frame*V.dK,
      front:{ panes, z0:V.scrSill, z1:V.scrHead },
      aft:{ x:aftX, z0:V.sillZ, z1:V.headZ,
            doorTop:Math.min(V.HZ0 + HS.doorH*V.dK, V.HZ1 - EAVE_CLEAR*V.dK) }
    };
  }

  /* Acceptance check: NOTHING CLIPS. Every glazed edge — trim frame included — sits at least MIN_CLEAR
     clear of the deck directly beneath it and of the eave above it, across all 27 hulls. */
  const MIN_CLEAR = 0.10;
  function glazingCheck(v){
    const V=resolve(v), P=windowPlan(V), fails=[], fr=P.frame;
    let worst=Infinity, worstAt='';
    const test=(id,c)=>{ if(c<worst){ worst=c; worstAt=id; }
      if(c<MIN_CLEAR) fails.push({id, clear:+c.toFixed(3)}); };
    const deck=(id,y,z)=>test(id+'/deck', (z-fr-V.deckUnderWall(y))/V.dK);
    const roof=(id,z)=>test(id+'/roof', (V.HZ1-(z+fr))/V.dK);
    P.side.forEach((wd,i)=>{ [wd.y0,wd.y1].forEach(y=>deck('side_'+(i+1),y,P.sill)); roof('side_'+(i+1),P.head); });
    deck('windscreen', V.yFront(P.front.z0), P.front.z0); roof('windscreen', P.front.z1);
    deck('aft_light', V.HYaft-0.03, P.aft.z0);            roof('aft_light', P.aft.z1);
    roof('door', P.aft.doorTop);
    return { key:V.size.id+'/'+V.style.id+'/'+V.region.id, ok:fails.length===0,
             worst:+worst.toFixed(3), worstAt, min:MIN_CLEAR, fails };
  }
  function glazingReport(){
    const rows=[];
    for(const s of SIZES) for(const y of STYLES) for(const r of REGIONS)
      rows.push(glazingCheck({size:s.id, style:y.id, region:r.id}));
    const fails=rows.filter(r=>!r.ok);
    const worst=rows.reduce((a,b)=>b.worst<a.worst?b:a, rows[0]);
    return { hulls:rows.length, ok:fails.length===0, min:MIN_CLEAR,
             worst:worst.worst, worstHull:worst.key, worstAt:worst.worstAt, fails, rows };
  }

  function hullMeta(v){
    const V = resolve(v), P = windowPlan(V);
    const amid = V.station(0.5), st0 = V.station(0), stB = V.station(0.98);
    const HS = V.region.house;
    const sigName = { roofrail:'cabin-top rail + flag whips', mastboom:'hauling mast & boom', stack:'dry stack, cove-striped roof' };
    let top = V.style.arch ? (V.size.radar ? 'stainless arch + radar' : 'stainless arch, no dome') : 'light pole';
    if(V.region.sig==='mastboom') top = V.style.arch ? 'arch + mast & boom' : 'mast & boom';
    return { loa:V.L, beam:+(amid.ws*2).toFixed(2), depth:+(amid.dep).toFixed(2),
      freeboardAft:+(st0.kz+st0.dep-V.DECK).toFixed(2),
      freeboardAmid:+(amid.kz+amid.dep-V.DECK).toFixed(2),
      bowHeight:+(stB.kz+stB.dep).toFixed(2), transomBeam:+(st0.ws*2).toFixed(2),
      rake:+V.RAKE.toFixed(2), washboard:+V.WB.toFixed(2), sole:+V.DECK.toFixed(2),
      houseSpan:[+V.HYaft.toFixed(2), +V.HYfwd.toFixed(2)], houseH:+V.houseH.toFixed(2),
      houseHmin:+(HS.minH*V.dK*V.size.houseK).toFixed(2), houseRake:+(V.FYt-V.FYb).toFixed(2),
      houseHalfW:+V.HX.toFixed(2), roofZ:+V.ROOFZ.toFixed(2),
      extAft:V.extAft==null?null:+V.extAft.toFixed(2),
      glazing:{ sillClear:+(SILL_CLEAR*V.dK).toFixed(2), glassH:+(V.headZ-V.sillZ).toFixed(2),
                eaveClear:+(EAVE_CLEAR*V.dK).toFixed(2),
                band:[+V.sillZ.toFixed(2), +V.headZ.toFixed(2)],
                screenBand:[+V.scrSill.toFixed(2), +V.scrHead.toFixed(2)],
                deckClear:+((V.sillZ-P.frame-V.deckUnderWall(V.noseY-HS.post*V.lK))/1).toFixed(2),
                roofClear:+((V.HZ1-(V.headZ+P.frame))/1).toFixed(2),
                lightW:+P.lightW.toFixed(2), mullion:+P.mullion.toFixed(2),
                sideLights:P.side.length, screenPanes:P.front.panes.length,
                corner:+HS.cut.toFixed(3), frame:+HS.frame.toFixed(3),
                post:+(HS.post*V.lK).toFixed(2), nose:+V.noseLen.toFixed(2) },
      sig:V.region.sig, sigName:sigName[V.region.sig],
      rails:!!V.size.rails, raft:!!(V.size.raft && V.style.arch),
      posts:V.style.posts, top, key:V.key };
  }
