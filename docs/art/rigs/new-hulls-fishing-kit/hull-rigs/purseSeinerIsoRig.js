/* purseSeinerIsoRig.js: PURSE SEINER, 27 m, in the hull layout (ADR 0048 §8 A)
   (procedural, zero dependencies, three-quarter top-down, 8 directions). Spec: docs/art/hull-layout-spec.md.

   A Bay of Fundy / south-west Nova Scotia herring and mackerel purse seiner, steel, 27 m by 8 m. A high flared
   bow with a whaleback fo'c'sle; the house FORWARD (the mess and galley on the deck, a glassy wheelhouse on it);
   a tall mast stepped on the deck against the house's aft wall, with a lookout platform, searchlights and deck
   work lights; then a long low working deck: the purse winch abaft the mast, the purse davit at the starboard
   rail, the fish pump and its dewatering box at the rail, the four hatches of the refrigerated seawater tanks,
   and at the stern THE SEINE: a heaped mound of net, its cork line down the port shoulder and its purse rings
   down the starboard one, the power block hanging over it from a long boom heeled on the mast, and the seine
   skiff riding on top of the pile.

   Built from sideDraggerIsoRig.js (the 25 m side dragger): its paint mixer, solids, tags, rasterizer, room
   helpers and walk builder are copied value for value; the lines, the arrangement, the gear, the moving parts,
   the rooms and the walk are this hull's own. Every paint has dith 0 (flat stepped tones); no keyline.

   Frame: +x starboard, +y bow, +z up, metres; origin amidships at the keel bottom on the centreline.

   API (global PurseSeinerIso; the hull is byId('purse_seiner') and the same names stand on the global):
     faceList(state), partFaces(id, state), interiorFaces(), doorFaces(t), geometry(), matsFor(scheme),
     walk(), fitCheck(tol), render(dir, opts), renderCut(dir, key, opts), schemeIds, defaultScheme,
     GAIN, BIAS, LN, BAYER, PX, W, H, pivot, defaultElev, DWL, cockpitZ, loa.
   State keys (geometry().states): skiff 0..1 (aboard on the net .. launched: gone from the ship), net 0..1 (the
     seine stacked .. paid out over the stern), boom 0..1 (the power-block boom lowered .. topped up), winch (deg,
     the purse winch's drums), hatch 0..1 (the four tank hatches' lids), doorOpen 0..1 (render option; the
     leaves are doorFaces(t)). */
(function (root) {
  const PX = 32, S = 32;
  const W = 1024, H = 880, cx = 512, cy = 546;   // cell + pivot (projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false;                          // ADR 0031: the fleet draws no keyline
  const ID=(p)=>p;
  const ROCK = { frames: 8, rollA: 1.9, pitchA: 1.0, heaveA: 1.0, period: 4.4 };  // 27 m of steel: a slow, stiff roll
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }

  // ---- fixed ramps: the side dragger's, value for value ----
  const HULL  = ['#3a1a14','#582a20','#7a382c','#9c4a3c','#b5604e','#c97a62','#d99678'];  // rust-red oxide topsides (scheme oxide-red)
  const BOOT  = ['#0e1114','#16191e','#20242a','#2b3338','#3a4450'];                       // near-black boot / bottom, rubber
  const CREAM = ['#8f8672','#a89c80','#c2b79c','#d8cdb4','#eae0c8','#f4ecd8'];             // cream house (scheme oxide-red)
  const DECKF = ['#3a3630','#46443a','#5a5248','#645c52','#7e756a','#8a8175','#9c937f'];  // taupe steel deck / bulwark liner
  const WOOD  = ['#3a2c20','#5a4634','#6f5840','#8c6a45','#a5825a'];                       // the skiff's thwart, the cap rail's chafing boards
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];                       // window glass (sea-grey)
  const BUFF  = ['#6b4a22','#8c5e2c','#b06f32','#cf7a35','#e29a55','#f0b878'];             // ochre gear (scheme oxide-red)
  const NET   = ['#16241d','#22362b','#2c4438','#3f5e4f','#5c7d6b'];                       // the seine
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'];                       // winch drums, rails, aerials, the skiff
  const IRON  = ['#0e1114','#171b21','#232a32','#333c46'];                                 // dark fittings
  const SAFE  = ['#7a2a14','#a63a18','#cf5320','#e8722e','#f39a52'];                       // liferings, the liferaft, floats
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

  // ---- colourways: five working boats. Every base colour is one the side dragger's schemes already mix, through the
  //      same mixer with the same arguments, so every ramp here is a ramp the fleet already paints with ----
  // (slot cove is her cove line and the rail cap; slot gear is the mast, the boom, the davit and the stack)
  const SCHEMES = {
    'spruce-green': { name:'Spruce Green', hull:'#35543f', house:'#e4e4dc', cove:'#e4e4dc', gear:'#c9a03a', bottom:'#6e2f25',
                      note:'dark green topsides, a white cove line and house, yellow mast, boom and davit, red oxide below' },
    'fundy-blue':   { name:'Fundy Blue',   hull:'#23486b', house:'#e4e4dc', cove:'#e4e4dc', gear:'#d8b548', bottom:'#2b3338',
                      note:'deep blue topsides, a white cove line and house, yellow gear, a black boot' },
    'tar-black':    { name:'Tar Black',    hull:'#2a2e31', house:'#d6cfba', cove:'#b9482e', gear:'#b9482e', bottom:'#6e2f25',
                      note:'black topsides, a red lead cove line and gear, a cream house, red oxide below' },
    'black-buff':   { name:'Black and Buff', hull:'#2a2e31', house:'#e0dccb', cove:'#e0dccb', gear:'#c9a03a', bottom:'#2b3338',
                      note:'black topsides, a cream cove line and house, yellow gear, a black boot' },
    'oxide-red':    { name:'Oxide Red',    hull:'#9c4a3c', house:'#d8cdb4', cove:'#d8cdb4', gear:'#cf7a35', bottom:'#2b3338',
                      ramps:{ hull:HULL, house:CREAM, cove:CREAM, gear:BUFF, bottom:BOOT },
                      note:'the side dragger’s own paint, ramp for ramp: rust-red oxide topsides, a cream cove line and house, ochre gear, a black boot' },
  };
  const DEFAULT_SCHEME = 'spruce-green';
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
    // every paint is flat: dith 0 (no dither, no speckle); light and shade come from the faces
    const mats = { hull:{ramp:hullR,off:0,dith:0},     boot:{ramp:botR,off:0,dith:0},
                   cream:{ramp:houseR,off:0,dith:0},   cove:{ramp:coveR,off:0,dith:0},
                   deck:{ramp:DECKF,off:0,dith:0},     wood:{ramp:WOOD,off:0,dith:0},
                   glas:{ramp:GLAS,off:0,dith:0},      buff:{ramp:gearR,off:0,dith:0},
                   net:{ramp:NET,off:0,dith:0},        steel:{ramp:STEEL,off:0,dith:0},
                   iron:{ramp:IRON,off:0,dith:0},      blk:{ramp:BOOT,off:-1,dith:0},
                   dark:{ramp:BOOT,off:-2,dith:0},     safe:{ramp:SAFE,off:0,dith:0} };
    const rindex={};
    [hullR,botR,houseR,coveR,DECKF,WOOD,GLAS,gearR,NET,STEEL,IRON,BOOT,SAFE].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id, name:base.name||'Custom', base:{ hull:hex('hull'), house:hex('house'), cove:hex('cove'), gear:hex('gear'), bottom:hex('bottom') },
                note:base.note||'', ramps:{ hull:hullR, house:houseR, cove:coveR, gear:gearR, bottom:botR }, mats, rindex };
    _pal[key]=out;
    return out;
  }
  // ---- WEAR. Which slots each track owns, and the two marks, appended after `safe` in this order: 14 slots and
  // ---- 2 marks are the shader's 16. Opt-in: without opts.wear nothing here is read. ----
  const SEINER_WEAR = {
    own: { hull:['finish','paint'], cream:['finish','paint'], cove:['finish','paint'], buff:['finish','paint'], steel:['finish','metal'],
           deck:['grime','dirt'], glas:['grime','salt'] },   // the bottom, wood, net, iron, the safety orange and the blk/dark aliases never change
    marks: [
      { mat:'scuff', track:'paint', from:1, over:'hull', note:'bare patches high on the topsides: under the purse davit where the rings come aboard to starboard, where she lies to the wharf to port, the shoulders under the anchors',
        stain:(s,O)=>wScuff(O.hull.ramp, seinerPool(), s, false) },
      { mat:'grime', track:'grime', from:1, over:'hull', note:'green-brown scum from the boot top up the topsides, in flat steps a hull segment long, both sides',
        stain:(s,O)=>wTint(O.hull.ramp, seinerPool(), 'scum', WEAR_RULE.film.scum[s-1]) },
    ],
  };
  let _sPool=null;
  function seinerPool(){ if(_sPool) return _sPool;
    const rs=[DECKF,WOOD,GLAS,NET,STEEL,IRON,BOOT,SAFE];
    for(const id of Object.keys(SCHEMES)){ const r=palette({scheme:id}).ramps; rs.push(r.hull,r.house,r.cove,r.gear,r.bottom); }
    return (_sPool=wPool(rs)); }
  const _wearCache={};
  function wearMatsFor(scheme, wear){
    const pal=palette({scheme}), ck=pal.id+'|'+wearKey(wear);
    if(_wearCache[ck]) return _wearCache[ck];
    return (_wearCache[ck]={ scheme:pal.id, MATS:wearTable(pal.mats, wear, SEINER_WEAR, seinerPool()) });
  }

  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));

  // ---- the hull: a full-bodied steel seiner, a broad square stern to carry the net and the skiff ---------
  const L = 27.0, TH = 0.08, DECK = 2.45, BEAM = 8.0;
  const NSEG = 24;
  const RAKE = 1.00;   // raked stem
  // the waterline: the fleet's draft / LOA band for the 12 to 38 m working hulls (0.041 to 0.044, docs/design/
  // fleet-flotation.md §2 and §6): 27 m x 0.0426. The side dragger floats at 1.10 on 25 m, the stern trawler at 1.60 on 38 m.
  const DWL = 1.15;
  // ---- offsets table: stern(0) -> bow(8). [sheerHalf, bottomHalf, depth, keelZ] (m) ----
  // sheerZ = kz+depth: 3.65, 3.52, 3.40, 3.30, 3.30, 3.45, 3.92, 4.75, 5.70
  const T = [
    [3.35,2.50,3.25,0.40],   // 0 the broad stern
    [3.75,3.00,3.40,0.12],   // 1
    [3.95,3.30,3.38,0.02],   // 2
    [4.00,3.45,3.30,0.00],   // 3
    [4.00,3.45,3.30,0.00],   // 4 amidships (max beam 8 m)
    [3.92,3.30,3.45,0.00],   // 5
    [3.60,2.85,3.90,0.02],   // 6
    [2.70,1.35,4.60,0.15],   // 7 bow shoulder (flare)
    [0.16,0.07,5.30,0.40],   // 8 stem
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
  /* ---- WEAR MARKS: opt-in. render(dir,{wear}) draws them, wearFaces() hands them to a mesh bake. Each lies on one
     face of the topsides (the band from the boot top to the cove line), inside it, WEAR_LIFT proud on the outside,
     with that face's own b and db; at its track's clean step it copies the hull's ramp, so it is not there. No two
     overlap: the scum keeps to the foot of the band (to 0.54 m over the boot top), the scuffs above it (from 0.62 m)
     and under the rubbing strake, so the strake never cuts one into slivers.
     Every piece is a flat four-sided patch a hull segment long, so none is under 3 x 3 px on a side that shows. */
  const WF=[];
  (function buildWear(){
    const zb=(u)=>{ const st=station(u), sh=st.kz+st.dep; return [Math.max(st.kz+0.05,DWL+0.15), sh-0.50]; };
    const pt=(side,u,z)=>{ const st=station(u); return skin(side,u,fracAt(st,z)); };
    // one patch on segment i: along the segment s0..s1, from height z0 to z1 (world z, so it keeps level along the
    // sheer's rise and clear of the strake, which is level too)
    function patch(side, i, s0, s1, z0, z1, mat){
      const u0=i/NSEG, u1=(i+1)/NSEG, a=zb(u0), b=zb(u1);
      let v=[pt(side,u0,a[0]),pt(side,u1,b[0]),pt(side,u1,b[1]),pt(side,u0,a[1])], rev=false;
      const n=nrm(v); if(n[0]*side<0){ v=v.slice().reverse(); rev=true; }       // the shell face's own winding (faceO)
      const q=(sx,z)=>{ const f0=lerp(a[0],b[0],sx), f1=lerp(a[1],b[1],sx), t=(z-f0)/(f1-f0); return rev ? [sx,1-t] : [sx,t]; };
      const f=wMark({ v, b:1.0, db:0 }, [q(s0,z0),q(s1,z0),q(s1,z1),q(s0,z1)], mat, [side,0,0]);
      f.lv='hull'; f.ro='shell'; WF.push(f);
    }
    const FOOT=DWL+0.15, SCUM=[0.27,0.39,0.30,0.48,0.36,0.27,0.42,0.54,0.39,0.30,0.45,0.33];   // the scum's height on each segment (m), in turn
    for(const side of [-1,1]) for(let i=1;i<=17;i++){ if(i%7===3) continue;      // a clean gap now and then
      patch(side, i, 0, 1, FOOT+0.03, FOOT+SCUM[(i+(side>0?5:0))%SCUM.length], 'grime'); }   // 0.03: a pixel clear of the boot top's edge
    for(const [side,i,z0,z1] of [[1,10,2.00,2.30],[1,11,1.92,2.30],[1,12,2.04,2.30],      // under the purse davit
                                 [-1,8,2.00,2.30],[-1,9,1.92,2.30],[-1,12,1.95,2.30],[-1,13,2.04,2.30],   // the wharf side, between the tyres
                                 [-1,17,1.95,2.30],[1,17,1.95,2.30]])                                      // the shoulders
      patch(side, i, 0.08, 0.92, z0, z1, 'scuff');
  })();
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
  const SOLE_U = 0.80, U0 = 0.012, BRK = yOf(SOLE_U);     // the main deck runs from the stern to the break of the fo'c'sle (y 8.1)
  // the deckhouse (level house) FORWARD, its front 1.5 m abaft the break, and the wheelhouse on its forward end
  // (level bridge). A side deck either side wide enough to walk; the boat deck abaft the wheelhouse is the house's top.
  // The wheelhouse's front rakes AFT as it rises, flush with the house's front at its foot.
  const HXl = 1.90, HYa = 0.60, HYf = 6.60, HZ1l = 4.90;
  const HXw = 1.60, WYa = 3.00, FYb = 6.60, FYt = 6.25;
  const WZ0 = 4.96, WZ1 = 7.00, ROOFZ = 7.06;
  const xwz=(z)=> HXw;                                    // the wheelhouse's half breadth at height z: its sides are plumb
  const yFront=(z)=> FYb + (FYt-FYb)*(z-WZ0)/(WZ1-WZ0);
  const BL = { sole:0.35, ceil:DECK-0.10, hx:2.60, y0:-0.50, y1:6.40 };   // the crew's deck under the house: seven berths, the head, the dry stores
  // the doors: hinged weather-tight steel, both in aft walls, both swinging aft. The house door is to port of the mast.
  const DOOR  = { id:'house_door', kind:'hinge', face:'aft', y:HYa, x0:-1.35, x1:-0.45, z0:DECK+0.05, z1:4.45,
                  hinge:'port', swingDeg:110, maxDeg:110, clearAt:0.60, sillZ:DECK, lv:'house' };
  const WDOOR = { id:'wheelhouse_door', kind:'hinge', face:'aft', y:WYa, x0:0.55, x1:1.20, z0:WZ0+0.05, z1:6.85,
                  hinge:'starboard', swingDeg:105, maxDeg:105, clearAt:0.60, sillZ:WZ0, lv:'bridge' };
  const LEAVES = [DOOR, WDOOR];
  // the stairs inside, both climbing forward: house -> bridge to port; below -> house to starboard (its foot is aft)
  const ST_UP = { x0:-1.50, x1:-0.74, y0:3.30, y1:5.30, z0:DECK, z1:WZ0, n:13 };
  const ST_DN = { x0:0.78, x1:1.54, y0:3.20, y1:5.00, z0:BL.sole, z1:DECK, n:10 };
  // the stair outside: from the port side of the deck up to the whaleback at the break
  const ST_FD = { xa:1.75, xb:2.35, y0:7.00, y1:BRK, n:6 };
  // ---- the seine gear, bow to stern down the working deck ----
  const MAST = { y:0.26, r:0.17, top:12.40, xtree:8.40, plat:10.00 };                 // stepped on the deck against the house's aft wall
  const BOOM = { heel:{ x:0, y:MAST.y-0.22, z:6.30 }, len:11.40, lo:9, hi:38, rest:0.30 };   // the power-block boom: heeled on the mast, topped between lo and hi degrees
  const PBLOCK = { r:0.44, w:0.30, drop:1.15 };                                         // the power block: a rubber-faced sheave hung from the boom's head
  const WINCH = { y:-1.25, hx:1.30, hy:0.50, drumX:0.62, drumHx:0.42, z:DECK+0.74 };   // the purse winch, athwartships abaft the mast
  const DAVIT = { y:-0.90, in:0.30, zt:DECK+2.70, out:0.55, hy:0.60 };                  // the purse davit at the starboard rail: the rings come aboard under it
  const PUMP  = { y:-3.80, in:0.95, hy:0.55 };                                          // the fish pump and its dewatering box at the starboard rail
  const HATCHES = [ { id:'rsw_hatch_port_fwd', x:-0.95, y:-2.80 }, { id:'rsw_hatch_star_fwd', x:0.95, y:-2.80 },
                    { id:'rsw_hatch_port_aft', x:-0.95, y:-4.80 }, { id:'rsw_hatch_star_aft', x:0.95, y:-4.80 } ]
    .map(h=>Object.assign(h, { hw:0.70, hl:0.68, h:0.22, maxDeg:95 }));                 // the refrigerated seawater tanks' hatches, each hinged on its forward edge
  const NETS  = { y0:-11.90, y1:-6.50, hx:2.05, h:2.05 };                               // the seine, stacked on the stern
  const SKIFF = { len:6.00, hb:1.15, dep:0.95, y0:-12.00, pitch:5 };                    // the seine skiff, on the pile
  const QUARTER = { y:-12.90 };
  const TOTES = { x:-+(dwY(-3.2)-0.48).toFixed(2), y0:-3.65, y1:-2.75 };                          // fish totes stacked at the port bulwark
  const COIL  = { x:+(dwY(PUMP.y-1.40)-0.80).toFixed(2), y:PUMP.y-1.40, r:0.52 };                  // the suction hose, coiled on the deck abaft the pump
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
  const WINDLASS_Y = 10.40, BOWBOLL = { x:0.95, y:9.30 };
  // the helm: the cruiser's seated fit (30 of 30 on character rig 10.3), as the side dragger carries it
  const HS_F = DECK+0.02, BR_F = +(WZ0+0.02).toFixed(2);                 // the rooms' soles: the house's on the deck plate, the wheelhouse's on the boat deck
  const CONSOLE_Y = 5.80;                                                // the console's after face
  const WHEEL_HUB = { x:0.30, y:CONSOLE_Y-0.18, z:BR_F+0.79 };
  const WHEEL_GEO = { rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };
  const HELM  = { x:0.30, y:CONSOLE_Y-0.60, z:BR_F+0.51 };
  const PILOT = { x:0.30, y:CONSOLE_Y-0.16, z:BR_F };
  const CHART = { x0:1.02, y0:3.90, y1:4.44 };                           // the chart table, on the wheelhouse's starboard side
  const SAMSON = { x:0, y:12.70, z:fdAt(12.70).z+0.22 };  // the samson post on the stem head
  // glass and ports
  const GZ0 = 5.95, GZ1 = 6.75;
  const W_FRONT = [[-1.46,-0.54],[-0.42,0.42],[0.54,1.46]];
  const W_SIDE  = [[3.30,4.10],[4.40,5.20],[5.45,6.05]];
  const W_AFT   = [[-1.46,-0.80],[-0.58,0.36]];
  const HPORT_Y = [1.40,2.60,3.80,5.00,5.95], HPORT_Z = DECK+1.55, HPORT_R = 0.22;
  // the lamps: sidelights on the wheelhouse sides, the stern light on the taffrail, the masthead light; two searchlights
  // (the wheelhouse top's and the lookout's) and two deck work lights on the mast's crosstree, turned aft over the deck
  const NAV = { port:{ x:-(HXw+0.16), y:4.80, z:6.70 }, star:{ x:HXw+0.16, y:4.80, z:6.70 }, stern:{ x:0, y:-13.42, z:3.85 }, mast:{ x:0, y:MAST.y+0.20, z:MAST.top } };
  const SEARCH = [ { id:'searchlight_wheelhouse', x:1.10, y:6.15, z:ROOFZ+0.42 }, { id:'searchlight_lookout', x:0, y:MAST.y+0.40, z:MAST.plat+0.55 } ];
  const WORKLIGHTS = [ { id:'worklight_port', x:-0.80, y:MAST.y-0.16, z:MAST.xtree-0.16 }, { id:'worklight_star', x:0.80, y:MAST.y-0.16, z:MAST.xtree-0.16 } ];
  const r3=(v)=>Math.round(v*1000)/1000;
  // the boom at state boom 0..1: its head, and the power block's hub under it
  const boomElev=(t)=>lerp(BOOM.lo,BOOM.hi,t)*DEG;
  const boomHead=(t)=>{ const e=boomElev(t), A=BOOM.heel; return { x:A.x, y:A.y-BOOM.len*Math.cos(e), z:A.z+BOOM.len*Math.sin(e) }; };
  const blockAt=(t)=>{ const B=boomHead(t); return { x:B.x, y:B.y, z:B.z-PBLOCK.drop }; };
  // the pile's height over the deck at (x, y) with `net` paid out: a hump, steep at its forward face, falling to the taffrail
  const NET_T=[0,0.07,0.30,0.55,0.80,0.93,1], NET_HY=[0.72,0.95,1.00,0.93,0.97,0.78,0.34];
  const NET_S=[-1,-0.74,-0.30,0.22,0.70,1],   NET_HX=[0.30,0.86,1.00,0.94,0.88,0.30];
  const pw=(xs,ys,v)=>{ if(v<=xs[0]) return ys[0]; for(let i=0;i+1<xs.length;i++) if(v<=xs[i+1]) return lerp(ys[i],ys[i+1],(v-xs[i])/(xs[i+1]-xs[i])); return ys[ys.length-1]; };
  const netHalf=(y)=>Math.min(NETS.hx, dwY(y)-0.55);
  const netK=(net)=>1-0.90*net;
  const netH=(x,y,net)=>NETS.h*netK(net)*pw(NET_T,NET_HY,(y-NETS.y0)/(NETS.y1-NETS.y0))*pw(NET_S,NET_HX,x/netHalf(y));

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
    // a rail: stanchions at pts (their feet), a top rail h up and a mid rail half way. Pipe of 0.035 m radius: two pixels
    const rail=(pts,h,mat,skip)=>{
      for(let i=0;i<pts.length;i++){ const p=pts[i]; tubeF(p,[p[0],p[1],p[2]+h],0.032,mat,-0.1);
        if(i+1<pts.length && !(skip&&skip(i))){ const q=pts[i+1];
          tubeF([p[0],p[1],p[2]+h],[q[0],q[1],q[2]+h],0.035,mat,0.15); tubeF([p[0],p[1],p[2]+h*0.5],[q[0],q[1],q[2]+h*0.5],0.032,mat,-0.1); } } };
    // a point on the skin at station u and height z (the bands are cut at heights, so the boot top is level)
    const sz=(side,u,z)=>{ const st=station(u); return skin(side,u,fracAt(st,z)); };

    // ================= THE HULL =======================================================================
    TAG('hull','shell');
    // ---- shell: the boot to 0.15 over the waterline, the topsides, a cove line 0.50 to 0.38 under the sheer, the topsides to the sheer
    const ZB=(u)=>{ const st=station(u), sh=st.kz+st.dep; return [st.kz, Math.max(st.kz+0.05,DWL+0.15), sh-0.50, sh-0.38, sh]; };
    const BMAT=[['boot',0.3,0],['hull',1.0,0],['cove',0.9,0.01],['hull',1.0,0]];
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG, z0=ZB(u0), z1=ZB(u1);
        for(let k=0;k<BMAT.length;k++)
          fo([sz(side,u0,z0[k]),sz(side,u1,z1[k]),sz(side,u1,z1[k+1]),sz(side,u0,z0[k+1])],BMAT[k][0],BMAT[k][1],BMAT[k][2],[side,0,0]);
        // the rail cap along the whole sheer, in the cove line's paint
        const oa=skin(side,u0,1), ob=skin(side,u1,1), w=0.24;
        fo([oa,ob,[ob[0]-side*Math.min(w,Math.abs(ob[0])),ob[1],ob[2]-0.004],[oa[0]-side*Math.min(w,Math.abs(oa[0])),oa[1],oa[2]-0.004]],'cove',-0.5,0.03,[0,0,1]);
      }
    }
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG;
      fo([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'boot',-1.0,0,[0,0,-1]); }
    { const zs=ZB(1), za=ZB(0);                           // the stem bar, and the stern's flat
      for(let k=0;k<BMAT.length;k++){
        fo([sz(-1,1,zs[k]),sz(1,1,zs[k]),sz(1,1,zs[k+1]),sz(-1,1,zs[k+1])],BMAT[k][0],BMAT[k][1]+0.25,BMAT[k][2],[0,1,0]);
        fo([sz(-1,0,za[k]),sz(1,0,za[k]),sz(1,0,za[k+1]),sz(-1,0,za[k+1])],BMAT[k][0],BMAT[k][1]-0.5,BMAT[k][2],[0,-1,0]); } }
    // ---- the taffrail: the covering board across the stern and its inner face -----------------------------
    { const st0=station(0), ya=-L/2, yb=yOf(U0), zt=st0.kz+st0.dep;
      fo([[-(st0.ws-0.02),ya,zt],[st0.ws-0.02,ya,zt],[dw(U0),yb,zt-0.004],[-dw(U0),yb,zt-0.004]],'cove',-0.5,0.03,[0,0,1]);
      fo([[-dw(U0),yb,DECK],[dw(U0),yb,DECK],[dw(U0),yb,zt-0.004],[-dw(U0),yb,zt-0.004]],'deck',-0.9,0,[0,1,0]); }
    // ---- the break of the fo'c'sle: the bulkhead across the deck under the whaleback, a store door in it ----
    fo([[-dw(SOLE_U),BRK,DECK],[dw(SOLE_U),BRK,DECK],[FD[0].half,BRK,FD_Z0],[-FD[0].half,BRK,FD_Z0]],'cream',-0.5,0,[0,-1,0]);
    pY(F,-1,BRK-0.012,0.35,1.05,DECK+0.08,FD_Z0-0.14,'steel',-0.6,0.03);

    TAG('hull','trim');
    // ---- the rubbing strake: a proud belt at the deck line, stern quarter to the break ------------------
    for(const side of [-1,1]) for(let i=0;i<19;i++){
      const u0=i/NSEG, u1=(i+1)/NSEG, za=DECK-0.10, zb=DECK+0.10, o=0.07;
      const a0=onHull(side,u0,za,o), a1=onHull(side,u1,za,o), b0=onHull(side,u0,zb,o), b1=onHull(side,u1,zb,o);
      fo([a0,a1,b1,b0],'hull',0.2,0.02,[side,0,0]);
      fo([b0,b1,onHull(side,u1,zb,0),onHull(side,u0,zb,0)],'hull',1.2,0.02,[0,0,1]);
    }
    for(const side of [-1,1]){
      // freeing ports through the bulwark, over the strake
      for(const uc of [0.10,0.19,0.28,0.37,0.46,0.55,0.64,0.73]){ const du=0.40/L, z0=DECK+0.13, z1=DECK+0.31;
        fo([onHull(side,uc-du,z0,0.012),onHull(side,uc+du,z0,0.012),onHull(side,uc+du,z1,0.012),onHull(side,uc-du,z1,0.012)],'blk',-0.4,0.03,[side,0,0]); }
      // the name board on the bow, under the cove line: a board in the cove's paint, the name three black blocks
      { const ua=0.838, ub=0.922, zc=(u)=>sheerU(u)-1.00;
        fo([onHull(side,ua,zc(ua)-0.26,0.014),onHull(side,ub,zc(ub)-0.26,0.014),onHull(side,ub,zc(ub)+0.26,0.014),onHull(side,ua,zc(ua)+0.26,0.014)],'cove',0.6,0.03,[side,0,0]);
        for(const uc of [0.856,0.880,0.904]){ const du=0.24/L;
          fo([onHull(side,uc-du,zc(uc)-0.14,0.022),onHull(side,uc+du,zc(uc)-0.14,0.022),onHull(side,uc+du,zc(uc)+0.14,0.022),onHull(side,uc-du,zc(uc)+0.14,0.022)],'blk',1.4,0.04,[side,0,0]); } }
      // the hawse pipe and the anchor housed in it
      { const uc=0.945, z=sheerU(uc)-1.15;
        fo(ngon(8,0.22,(a,b)=>onHull(side,uc+a/L,z+b,0.015)),'blk',-0.6,0.03,[side,0,0]);
        fo([onHull(side,uc-0.09/L,z-0.66,0.05),onHull(side,uc+0.09/L,z-0.66,0.05),onHull(side,uc+0.09/L,z+0.04,0.05),onHull(side,uc-0.09/L,z+0.04,0.05)],'iron',0.5,0.05,[side,0,0]);
        fo([onHull(side,uc-0.38/L,z-0.84,0.06),onHull(side,uc+0.38/L,z-0.84,0.06),onHull(side,uc+0.24/L,z-0.62,0.06),onHull(side,uc-0.24/L,z-0.62,0.06)],'iron',0.2,0.05,[side,0,0]); }
    }
    // ---- tyre fenders hung at the rub band down the port side (the starboard side is the net's: kept clean) ----
    for(const uc of [0.30,0.46,0.62]){ const zc=DECK+0.10, p=onHull(-1,uc,zc,0.09);
      for(const f of cyl([p[0],p[1],p[2]],[p[0]-0.20,p[1],p[2]],0.36,8,'blk',0.6,0.02,1,null,1.0)) F.push(f);
      fo(ngon(8,0.17,(a,b)=>[p[0]-0.215,p[1]+a,p[2]+b]),'dark',-0.5,0.04,[-1,0,0]);
      tubeF([p[0]-0.10,p[1],p[2]+0.30],onHull(-1,uc,sheerU(uc)-0.03,0.03),0.03,'iron',0.2); }

    // ================= THE MAIN DECK ==================================================================
    TAG('main_deck','floor');
    { const N=20;
      for(let i=0;i<N;i++){ const u0=U0+(SOLE_U-U0)*i/N, u1=U0+(SOLE_U-U0)*(i+1)/N, y0=yOf(u0), y1=yOf(u1);
        const worn=y1<WINCH.y && y0>NETS.y1-0.6;          // the working deck between the winch and the pile, worn darker
        fo([[-dw(u0),y0,DECK],[dw(u0),y0,DECK],[dw(u1),y1,DECK],[-dw(u1),y1,DECK]],'deck',worn?-0.6:-0.35,0,[0,0,1]); } }
    TAG('main_deck','wall');
    // ---- the bulwark's inner face and its stanchions ---------------------------------------------------
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=Math.min(SOLE_U,(i+1)/NSEG); if(u1<=u0) break;
        const sa=station(u0), sb=station(u1), fa=dfrac(sa), fb=dfrac(sb), LT=0.985;
        fo([skin(side,u1,fb,1),skin(side,u0,fa,1),skin(side,u0,LT,1),skin(side,u1,LT,1)],'deck',-0.9,-0.03,[-side,0,0]);
      }
      for(let y=-12.2; y<7.6; y+=1.6){ const x=dwY(y)+0.01, zt=sheerU(uOf(y))-0.06;
        fo([[side*x,y-0.05,DECK],[side*(x-0.20),y-0.05,DECK],[side*x,y-0.05,zt]],'deck',-0.3,0,[0,-1,0]);
        fo([[side*x,y+0.05,DECK],[side*(x-0.20),y+0.05,DECK],[side*x,y+0.05,zt]],'deck',0.2,0,[0,1,0]);
        fo([[side*(x-0.20),y-0.05,DECK],[side*(x-0.20),y+0.05,DECK],[side*x,y+0.05,zt],[side*x,y-0.05,zt]],'deck',0.5,0,[-side,0,0.3]); }
    }

    TAG('main_deck','fit');
    // ---- the stern quarters: bollards (twin posts on a foot), outboard of the pile ------------------------
    for(const s of [-1,1]){ const x=s*(dwY(QUARTER.y)-0.27);
      boxF([x,QUARTER.y,DECK+0.04],[0.12,0.26,0.04],'iron',0.1,-0.02);
      for(const dy of [-0.14,0.14]) cylF([x,QUARTER.y+dy,DECK+0.06],[x,QUARTER.y+dy,DECK+0.40],0.07,6,'iron',0.3,0,1,0.09); }
    // ---- the four tank hatches: a low steel coaming, the dark tank in it (the lids are a part: state hatch) ---
    for(const Hh of HATCHES){ const zt=DECK+Hh.h, t=0.09, xa=Hh.x-Hh.hw, xb=Hh.x+Hh.hw, ya=Hh.y-Hh.hl, yb=Hh.y+Hh.hl;
      pY(F,-1,ya,xa,xb,DECK,zt,'steel',-0.9); pY(F,1,yb,xa,xb,DECK,zt,'steel',-0.9);
      pX(F,-1,xa,ya,yb,DECK,zt,'steel',-0.9); pX(F,1,xb,ya,yb,DECK,zt,'steel',-0.9);
      for(const [x0,x1,y0,y1] of [[xa,xb,ya,ya+t],[xa,xb,yb-t,yb],[xa,xa+t,ya,yb],[xb-t,xb,ya,yb]]) pZ(F,1,zt,x0,x1,y0,y1,'steel',-0.4);
      // inside: the tank's walls and the chilled brine, seen only while the lid is up
      pY(F,1,ya+t,xa+t,xb-t,DECK-0.30,zt,'dark',-0.2); pY(F,-1,yb-t,xa+t,xb-t,DECK-0.30,zt,'dark',-0.6);
      pX(F,1,xa+t,ya+t,yb-t,DECK-0.30,zt,'dark',-0.4); pX(F,-1,xb-t,ya+t,yb-t,DECK-0.30,zt,'dark',-0.4);
      pZ(F,1,DECK-0.30,xa+t,xb-t,ya+t,yb-t,'glas',-0.6);
      pZ(F,1,DECK-0.296,Hh.x-0.36,Hh.x+0.30,Hh.y-0.30,Hh.y+0.22,'glas',0.9,0.01);                              // the light on the brine
    }
    // ---- the purse winch's bed, pedestals, gearbox and brakes (its drums are a part: state winch) ---------
    { const Wn=WINCH, zc=Wn.z;
      boxF([0,Wn.y,DECK+0.09],[Wn.hx,Wn.hy,0.09],'iron',0.2,-0.02);                                           // the bed
      for(const s of [-1,1]){
        for(const x of [s*(Wn.drumX-Wn.drumHx-0.10),s*(Wn.drumX+Wn.drumHx+0.10)]) boxF([x,Wn.y,DECK+0.46],[0.08,0.34,0.30],'iron',0.5);   // the bearing pedestals
        cylF([s*(Wn.drumX+Wn.drumHx+0.18),Wn.y,zc],[s*(Wn.drumX+Wn.drumHx+0.42),Wn.y,zc],0.17,8,'steel',0.1,0,1);   // the warping head
        boxF([s*0.30,Wn.y-0.38,DECK+0.42],[0.06,0.06,0.42],'iron',0.4); boxF([s*0.30,Wn.y-0.44,DECK+0.98],[0.04,0.10,0.14],'safe',0.3);   // the brake lever, on the after side
      }
      boxF([0,Wn.y+0.04,DECK+0.52],[0.10,0.34,0.34],'iron',0.3,-0.02);                                        // the gearbox
    }
    // ---- the fish pump at the starboard rail: the pump on its skid, the dewatering box on legs over it, the chute
    //      inboard to the hatches, the suction hose coiled on the deck forward of it ----
    { const P=PUMP, xo=dwY(P.y)-0.28, xi=xo-P.in, zb=DECK+1.05;
      boxF([(xo+xi)/2,P.y,DECK+0.05],[(xo-xi)/2,P.hy,0.05],'iron',0.2,-0.02);                                 // the skid
      cylF([xo-0.36,P.y-0.42,DECK+0.42],[xo-0.36,P.y+0.10,DECK+0.42],0.30,8,'safe',0.2,0,2,null,0.6);        // the pump's casing
      boxF([xo-0.36,P.y+0.32,DECK+0.36],[0.20,0.20,0.26],'iron',0.5);                                         // its hydraulic motor
      for(const [dx,dy] of [[-0.10,-0.48],[-0.10,0.48],[-P.in+0.10,-0.48],[-P.in+0.10,0.48]]) boxF([xo+dx,P.y+dy,DECK+0.52],[0.05,0.05,0.52],'steel',-0.2);   // the box's legs
      F.push.apply(F, slab([(xo+xi)/2,P.y,zb+0.22],[(xo-xi)/2,P.hy,0.22],'steel',0.5,0.0));                   // the dewatering box
      pZ(F,1,zb+0.445,xi+0.10,xo-0.10,P.y-P.hy+0.10,P.y+P.hy-0.10,'dark',0.2,0.01);                           // its grating
      fo([[xi,P.y-0.30,zb+0.20],[xi,P.y+0.30,zb+0.20],[xi-1.05,P.y+0.30,DECK+0.50],[xi-1.05,P.y-0.30,DECK+0.50]],'steel',0.2,0,[-0.5,0,1]);   // the chute
      for(const dy of [-0.30,0.30]) fo([[xi,P.y+dy,zb+0.34],[xi,P.y+dy,zb+0.20],[xi-1.05,P.y+dy,DECK+0.50],[xi-1.05,P.y+dy,DECK+0.64]],'steel',dy<0?-0.6:0.6,0,[0,dy,0]);
      // the suction hose: three flat turns on the deck, abaft the pump
      for(let k=0;k<3;k++) F.push.apply(F, cyl([COIL.x,COIL.y,DECK+0.02+k*0.15],[COIL.x,COIL.y,DECK+0.17+k*0.15],COIL.r-k*0.04,10,'blk',k%2?0.9:0.4,0,1,null,k===2?1.4:0.2));
      fo(ngon(10,0.26,(a,b)=>[COIL.x+a,COIL.y+b,DECK+0.476]),'dark',-0.4,0.02,[0,0,1]);
    }
    // ---- fish totes by the hatches, a stack to port -----------------------------------------------------
    for(const [x,y,n] of [[TOTES.x,TOTES.y0,3],[TOTES.x,TOTES.y1,2]]) for(let k=0;k<n;k++){
      F.push.apply(F, slab([x,y,DECK+0.15+k*0.31],[0.31,0.38,0.15],'safe',0.4,-0.3));
      if(k===n-1) pZ(F,1,DECK+0.302+k*0.31,x-0.22,x+0.22,y-0.29,y+0.29,'safe',-1.5,0.01); }
    // ---- the stair to the fo'c'sle head, on the port side: treads on two stringers, a handrail outboard ----
    { const s=-1, A=ST_FD, run=(A.y1-A.y0)/A.n, rise=(FD_Z0-DECK)/A.n, xm=s*(A.xa+A.xb)/2, hx=(A.xb-A.xa)/2;
      for(let k=1;k<A.n;k++) F.push.apply(F, slab([xm,A.y0+(k+0.5)*run,DECK+k*rise-0.03],[hx,run/2,0.03],'deck',0.4,-0.6));
      for(const x of [s*A.xa,s*A.xb]) fo([[x,A.y0+run,DECK],[x,A.y1,FD_Z0-0.02],[x,A.y1,FD_Z0-0.30],[x,A.y0+run*1.9,DECK]],'iron',0.5,0,[x*s>(A.xa+A.xb)/2?s:-s,0,0]);
      rail([[s*(A.xb-0.03),A.y0+run,DECK+rise],[s*(A.xb-0.03),A.y1,FD_Z0]],0.95,'steel'); }

    // ================= THE GEAR ALOFT (level rigging: no cut lifts it) ====================================
    TAG('rigging','rig');
    // ---- the mast: stepped on the deck against the house's aft wall; a crosstree with the two deck work lights,
    //      the lookout platform with its rail and searchlight, the masthead light, a whip aerial ----
    { const M=MAST;
      cylF([0,M.y,DECK],[0,M.y,M.top],M.r,8,'buff',0,0,1,0.09);
      boxF([0,M.y,DECK+0.10],[0.26,0.26,0.10],'iron',0.3,-0.02);
      boxF([0,M.y+0.20,HZ1l-0.20],[0.20,0.14,0.08],'iron',0.2);                                               // the clamp to the house
      boxF([0,M.y,M.xtree],[1.00,0.06,0.05],'buff',0.1);                                                      // the crosstree
      for(const Wl of WORKLIGHTS){ boxF([Wl.x,Wl.y,Wl.z],[0.16,0.10,0.12],'iron',0.4); pY(F,-1,Wl.y-0.104,Wl.x-0.12,Wl.x+0.12,Wl.z-0.08,Wl.z+0.08,'cream',1.6,0.02); }
      // the lookout: a round platform, a rail round it
      for(const f of cyl([0,M.y,M.plat-0.08],[0,M.y,M.plat],0.62,8,'buff',0.3,0,2,null,0.8)) F.push(f);
      { const P=[]; for(let k=0;k<=8;k++){ const a=2*Math.PI*(k+0.5)/8; P.push([0.58*Math.cos(a),M.y+0.58*Math.sin(a),M.plat]); }
        rail(P,0.85,'steel'); }
      { const Sl=SEARCH[1]; cylF([Sl.x,Sl.y-0.16,Sl.z],[Sl.x,Sl.y+0.16,Sl.z],0.16,8,'steel',-0.1,0,2,null,0.2); pY(F,1,Sl.y+0.165,Sl.x-0.12,Sl.x+0.12,Sl.z-0.12,Sl.z+0.12,'cream',1.4,0.02);
        boxF([Sl.x,Sl.y,Sl.z-0.26],[0.04,0.04,0.12],'iron',0.3); }
      boxF([0,M.y+0.20,M.top-0.02],[0.08,0.08,0.09],'cream',1.0);                                             // the masthead light
      tubeF([0,M.y,M.top],[0,M.y-0.10,M.top+1.60],0.04,'steel',0.2);                                          // the whip
      for(const s of [-1,1]){                               // the shrouds, to the rail abaft the mast
        const ys=M.y-1.3, r=railAt(ys);
        tubeF([s*1.00,M.y,M.xtree],[s*(r.x-0.12),ys,r.z],0.04,'steel',-0.3); tubeF([s*0.12,M.y,M.top-0.7],[s*1.00,M.y,M.xtree],0.04,'steel',-0.3); }
      tubeF([0,M.y,M.top-0.5],[0,FD[FD.length-1].y-0.25,FD[FD.length-1].z+1.20],0.04,'steel',-0.2);          // the forestay to the jackstaff
    }
    // ---- the purse davit at the starboard rail: a post leaning outboard, a head bar fore and aft, a purse block
    //      hanging from each end over the rail ----
    { const D=DAVIT, xf=dwY(D.y)-D.in, xh=railAt(D.y).x+D.out;
      for(const sy of [-1,1]){
        cylF([xf,D.y+sy*D.hy,DECK],[xh,D.y+sy*D.hy*0.75,D.zt],0.085,6,'buff',sy<0?-0.2:0.1,0,0);
        boxF([xf,D.y+sy*D.hy,DECK+0.04],[0.15,0.15,0.04],'iron',0.2,-0.02);
        boxF([xh,D.y+sy*D.hy*0.75,D.zt-0.30],[0.07,0.12,0.15],'iron',0.5,-0.02);                              // the purse blocks
        tubeF([xh,D.y+sy*D.hy*0.75,D.zt-0.02],[xh,D.y+sy*D.hy*0.75,D.zt-0.16],0.03,'steel',0.2); }
      cylF([xh,D.y-D.hy*0.75-0.10,D.zt],[xh,D.y+D.hy*0.75+0.10,D.zt],0.095,6,'buff',0.3,0,2);                 // the head bar
      tubeF([xf-0.60,D.y,DECK],[lerp(xf,xh,0.5),D.y,lerp(DECK,D.zt,0.5)],0.045,'buff',-0.3);                  // the inboard strut
      // the purse lines: off the winch's drums, out to the davit's blocks
      for(const sy of [-1,1]) tubeF([WINCH.drumX,WINCH.y+sy*0.10,WINCH.z+0.12],[xh,D.y+sy*D.hy*0.75,D.zt-0.34],0.04,'steel',-0.4);
    }

    // ================= THE DECKHOUSE (level house) =========================================================
    TAG('house','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit', dark:'trim' });
    (function(){ const D=DOOR;
      pY(F,1,HYf,-HXl,HXl,DECK,HZ1l,'cream',0.1);
      pY(F,-1,HYa,-HXl,D.x0,DECK,HZ1l,'cream',-0.3); pY(F,-1,HYa,D.x1,HXl,DECK,HZ1l,'cream',-0.3); pY(F,-1,HYa,D.x0,D.x1,D.z1,HZ1l,'cream',-0.3);
      pX(F,-1,-HXl,HYa,HYf,DECK,HZ1l,'cream',-0.1); pX(F,1,HXl,HYa,HYf,DECK,HZ1l,'cream',-0.1);
      // the door's frame and sill
      for(const [xa,xb,za,zb] of [[D.x0-0.07,D.x0,DECK,D.z1+0.07],[D.x1,D.x1+0.07,DECK,D.z1+0.07],[D.x0,D.x1,D.z1,D.z1+0.07],[D.x0,D.x1,DECK,D.z0]])
        pY(F,-1,HYa-0.012,xa,xb,za,zb,'steel',-0.4,0.03);
      for(const side of [-1,1]) for(const y of HPORT_Y) portX(side,side*HXl,y,HPORT_Z,HPORT_R);              // five ports a side
      for(const x of [-0.95,0.95]){ fo(ngon(8,HPORT_R+0.07,(a,b)=>[x+a,HYf+0.03,HPORT_Z+b]),'steel',-0.2,0.05,[0,1,0]);   // two ports in the front, over the well deck
        fo(ngon(8,HPORT_R,(a,b)=>[x+a,HYf+0.06,HPORT_Z+b]),'glas',-0.3,0.05,[0,1,0]); }
      // a lifering in its cradle on each side wall, abaft the ports
      for(const side of [-1,1]){ const P=(r,a)=>[side*(HXl+0.06),0.98+r*Math.cos(a),3.45+r*Math.sin(a)];
        for(let k=0;k<8;k++){ const a0=2*Math.PI*k/8, a1=2*Math.PI*(k+1)/8; fo([P(0.17,a0),P(0.36,a0),P(0.36,a1),P(0.17,a1)],k%2?'safe':'cream',k%2?0.3:0.6,0.05,[side,0,0]); } }
      // the ladder up the aft wall to the boat deck, to starboard of the mast: two stringers, rungs
      for(const x of [0.92,1.36]) boxF([x,HYa-0.10,(DECK+WZ0+0.9)/2],[0.035,0.035,(WZ0+0.9-DECK)/2],'steel',0.1);
      for(let z=DECK+0.32; z<WZ0+0.1; z+=0.32) boxF([1.14,HYa-0.10,z],[0.22,0.035,0.035],'steel',-0.3);
    })();
    // ---- the boat deck: the house's top, the wheelhouse's sole (level bridge: it lifts with the wheelhouse)
    TAG('bridge','floor',{ cream:'trim' });
    { const x=HXl+0.10, ya=HYa-0.08, yf=HYf+0.08;
      pZ(F,1,WZ0,-x,x,ya,yf,'deck',0.25);
      pY(F,-1,ya,-x,x,HZ1l,WZ0,'cream',0.5); pY(F,1,yf,-x,x,HZ1l,WZ0,'cream',0.5);
      pX(F,-1,-x,ya,yf,HZ1l,WZ0,'cream',0.5); pX(F,1,x,ya,yf,HZ1l,WZ0,'cream',0.5);
      pZ(F,-1,HZ1l,-x,x,ya,yf,'cream',-1.6); }
    TAG('bridge','fit',{ buff:'tall', blk:'tall' });
    { const x=HXl+0.05, ya=HYa-0.03, z=WZ0, P=[];
      // rails round the boat deck: down each side from abreast the wheelhouse's front and across the after end, open at
      // the ladder's head to starboard and round the mast
      for(const y of [6.2,5.0,3.8,2.6,1.6]) P.push([-x,y,z]);
      P.push([-x,ya,z]); P.push([-0.95,ya,z]); P.push([-0.36,ya,z]);
      rail(P,0.95,'steel');
      const Q=[[0.36,ya,z],[0.82,ya,z]]; rail(Q,0.95,'steel');
      const Rr=[[1.46,ya,z],[x,ya,z]]; for(const y of [1.6,2.6,3.8,5.0,6.2]) Rr.push([x,y,z]); rail(Rr,0.95,'steel');
      // the liferaft canister in its cradle, on the port side abaft the wheelhouse
      { const xr=-1.35;
        for(const y of [1.15,1.65]) boxF([xr,y,z+0.07],[0.18,0.04,0.07],'iron',0.3);
        cylF([xr,0.95,z+0.34],[xr,1.85,z+0.34],0.24,8,'cream',0.2,0,2,null,0.5);
        for(const y of [1.20,1.60]) cylF([xr,y-0.04,z+0.34],[xr,y+0.04,z+0.34],0.255,8,'safe',0.4,0,0); }
      // the exhaust stack to port abaft the wheelhouse: a slim casing in the gear's paint, a black cap, the pipe out of it
      { const sx=-0.95, sy=2.45;
        boxF([sx,sy,z+0.80],[0.26,0.30,0.80],'buff',0); boxF([sx,sy,z+1.72],[0.28,0.32,0.12],'blk',1.6);
        cylF([sx,sy-0.05,z+1.80],[sx,sy-0.16,z+2.30],0.09,6,'iron',0.6,0,1,null,-0.5); }
    }

    // ================= THE WHEELHOUSE (level bridge) =======================================================
    TAG('bridge','wall',{ glas:'trim', iron:'trim', steel:'trim', safe:'fit' });
    (function(){ const D=WDOOR;
      // plumb sides; the front rakes AFT as it rises (FYb at the sole, FYt at the head)
      fo([[-HXw,WYa,WZ0],[-HXw,WYa,WZ1],[-HXw,FYt,WZ1],[-HXw,FYb,WZ0]],'cream',-0.1,0,[-1,0,0]);
      fo([[HXw,WYa,WZ0],[HXw,FYb,WZ0],[HXw,FYt,WZ1],[HXw,WYa,WZ1]],'cream',-0.1,0,[1,0,0]);
      fo([[-HXw,FYt,WZ1],[HXw,FYt,WZ1],[HXw,FYb,WZ0],[-HXw,FYb,WZ0]],'cream',0.2,0,[0,1,0.17]);
      pY(F,-1,WYa,-HXw,D.x0,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x1,HXw,WZ0,WZ1,'cream',-0.3); pY(F,-1,WYa,D.x0,D.x1,D.z1,WZ1,'cream',-0.3);
      for(const [xa,xb,za,zb] of [[D.x0-0.06,D.x0,WZ0,D.z1+0.06],[D.x1,D.x1+0.06,WZ0,D.z1+0.06],[D.x0,D.x1,D.z1,D.z1+0.06],[D.x0,D.x1,WZ0,D.z0]])
        pY(F,-1,WYa-0.012,xa,xb,za,zb,'steel',-0.4,0.03);
      const ry=(WZ1-WZ0), rz=(FYb-FYt), rn=Math.hypot(ry,rz), nY=ry/rn, nZ=rz/rn;
      for(const [xa,xb] of W_FRONT)                                                                          // the three-pane windscreen
        glaze((pr)=>((x,z)=>[x, yFront(z)+nY*pr, z+nZ*pr]), [0,nY,nZ], xa,xb, GZ0,GZ1, 0.3, 0.06);
      for(const side of [-1,1]) for(const [ya,yb] of W_SIDE)                                                 // three windows a side
        glaze((pr)=>((y,z)=>[side*(HXw+pr),y,z]), [side,0,0], ya,yb, GZ0,GZ1, -0.3);
      for(const [xa,xb] of W_AFT)                                                                            // the windows aft, beside the door
        glaze((pr)=>((x,z)=>[x,WYa-pr,z]), [0,-1,0], xa,xb, GZ0,GZ1, -0.3);
      // sidelights on their screens: red to port, green to starboard (no green ramp: the glass's)
      for(const side of [-1,1]){ const N=side<0?NAV.port:NAV.star;
        boxF([N.x,N.y,N.z-0.10],[0.14,0.28,0.03],'iron',0.3); pX(F,side,side*(HXw+0.04),N.y-0.28,N.y+0.28,N.z-0.10,N.z+0.16,'iron',0.6,0.03);
        boxF([N.x,N.y,N.z],[0.08,0.10,0.08],side<0?'safe':'glas',side<0?0.6:1.5); }
    })();
    // ---- the wheelhouse top (level top): the roof and its brow, then what stands on it ---------------------
    TAG('top','roof');
    { const x=HXw+0.14, ya=WYa-0.14, yf=FYb+0.02;
      pZ(F,1,ROOFZ,-x,x,ya,yf,'cream',0.45);
      pY(F,-1,ya,-x,x,WZ1,ROOFZ,'cream',0.3); pY(F,1,yf,-x,x,WZ1,ROOFZ,'cream',0.6);
      pX(F,-1,-x,ya,yf,WZ1,ROOFZ,'cream',0.3); pX(F,1,x,ya,yf,WZ1,ROOFZ,'cream',0.3);
      pZ(F,-1,WZ1,-x,x,ya,yf,'cream',-1.8); }
    TAG('top','fit',{ buff:'rig' });
    (function(){ const z=ROOFZ, Sl=SEARCH[0];
      // the searchlight, the horn, the radar on its post, the sonar's and the radio's aerials
      cylF([Sl.x,Sl.y,z],[Sl.x,Sl.y,z+0.28],0.06,5,'steel',0,0,0); cylF([Sl.x,Sl.y-0.14,Sl.z],[Sl.x,Sl.y+0.18,Sl.z],0.16,8,'steel',-0.1,0,2,null,0.2);
      pY(F,1,Sl.y+0.185,Sl.x-0.12,Sl.x+0.12,Sl.z-0.12,Sl.z+0.12,'cream',1.2,0.02);
      cylF([-1.05,5.85,z+0.16],[-1.05,6.35,z+0.16],0.06,6,'steel',0.1,0,1,0.12);                              // the horn
      tubeF([-(HXw-0.12),3.30,z],[-(HXw-0.12),3.20,z+2.6],0.03,'steel',0.2); boxF([-(HXw-0.12),3.30,z+0.06],[0.06,0.06,0.06],'iron',0.3);
      cylF([0,4.60,z],[0,4.60,z+0.90],0.08,6,'buff',0,0,0);
      boxF([0,4.60,z+0.93],[0.30,0.30,0.035],'steel',0.2); cylF([0,4.60,z+0.965],[0,4.60,z+1.13],0.11,6,'steel',0,0,1);
      boxF([0,4.60,z+1.20],[0.80,0.08,0.07],'cream',0.6);                                                    // the scanner
      for(const f of cyl([0.95,3.60,z],[0.95,3.60,z+0.42],0.26,8,'cream',0.2,0,1,0.20,0.7)) F.push(f);       // the satellite dome
    })();

    // ================= THE FO'C'SLE HEAD (level foredeck) ==================================================
    TAG('foredeck','floor');
    for(let i=0;i+1<FD.length;i++){ const A=FD[i], B=FD[i+1];
      fo([[-A.half,A.y,A.z],[A.half,A.y,A.z],[B.half,B.y,B.z],[-B.half,B.y,B.z]],'deck',-0.35,0,[0,0,1]); }
    TAG('foredeck','fit',{ deck:'trim' });
    (function(){ const zAt=(y)=>fdAt(y).z;
      // the anchor windlass: a bed, two gypsies, the warping ends, the motor; the cables run forward to the hawse
      const wy=WINDLASS_Y, wz=zAt(wy);
      boxF([0,wy,wz+0.07],[0.62,0.34,0.07],'iron',0.3,-0.02);
      for(const s of [-1,1]){ boxF([s*0.22,wy,wz+0.30],[0.05,0.24,0.18],'iron',0.5);
        cylF([s*0.27,wy,wz+0.40],[s*0.50,wy,wz+0.40],0.22,8,'steel',-0.6,0,2,null,0.0);
        cylF([s*0.50,wy,wz+0.40],[s*0.74,wy,wz+0.40],0.12,8,'steel',0.2,0,1,0.16);
        tubeF([s*0.38,wy+0.20,wz+0.44],[s*0.42,11.90,zAt(11.90)+0.09],0.04,'iron',0.6);
        boxF([s*0.42,11.95,zAt(11.95)+0.07],[0.11,0.14,0.07],'iron',0.4,-0.02); }
      boxF([0,wy-0.04,wz+0.30],[0.17,0.22,0.17],'steel',-0.1);
      // the bow bollards and the samson post (the cleats' places)
      for(const s of [-1,1]){ const bz=zAt(BOWBOLL.y); boxF([s*BOWBOLL.x,BOWBOLL.y,bz+0.03],[0.12,0.26,0.03],'iron',0.1,-0.02);
        for(const dy of [-0.14,0.14]) cylF([s*BOWBOLL.x,BOWBOLL.y+dy,bz+0.05],[s*BOWBOLL.x,BOWBOLL.y+dy,bz+0.38],0.07,6,'iron',0.3,0,1,0.09); }
      const sp=SAMSON; boxF([sp.x,sp.y,sp.z-0.02],[0.09,0.09,0.22],'iron',0.3); tubeF([-0.24,sp.y,sp.z+0.06],[0.24,sp.y,sp.z+0.06],0.04,'iron',0.6);
      // the jackstaff at the stem head
      const Z=FD[FD.length-1]; tubeF([0,Z.y-0.25,Z.z],[0,Z.y-0.25,Z.z+1.20],0.03,'steel',0.2);
      // rails round the fo'c'sle head, from the break to the stem (the port rail starts forward of the stair's head)
      for(const s of [-1,1]){ const P=[]; for(let i=0;i<FD.length;i+=3){ const A=FD[i]; if(A.half<0.25) break; P.push([s*(A.half-0.08),A.y+(i?0:0.04),A.z]); }
        rail(P,0.95,'steel'); }
    })();
    TAG();
  })();

  // ================= THE PARTS THAT MOVE =================================================================
  const pushAll=(out,a)=>{ for(const f of a) out.push(f); };
  // ---- the seine (tag 4; state net 0..1): 0 stacked on the stern in a heaped mound, its cork line down the port
  //      shoulder and its purse rings down the starboard one; 1 paid out over the stern: a low remnant on the deck
  //      and the net's tail running over the taffrail to the water
  function netFaces(net, out){
    const N=NETS, from=out.length;
    // a slumped heap, not a smooth mound: the same hump, cut finer, every point lifted or dropped by a fixed table so
    // no two folds stand alike; the web lies flaked in athwartships folds, alternately lit and shaded
    const TT=[0,0.05,0.16,0.27,0.38,0.49,0.60,0.71,0.82,0.92,1], SS=[-1,-0.80,-0.52,-0.22,0.10,0.42,0.72,0.90,1], nT=TT.length, nS=SS.length;
    const hsh=(i,j)=>{ const v=Math.sin(i*12.9898+j*78.233)*43758.5453; return v-Math.floor(v); };
    const P=(i,j)=>{ const y=lerp(N.y0,N.y1,TT[i]), x=SS[j]*netHalf(y), edge=(i===0||i===nT-1||j===0||j===nS-1);
      const k=edge ? 0.80+0.30*hsh(i,j) : 0.78+0.34*hsh(i,j);
      return [x+(edge?0:(hsh(j,i)-0.5)*0.16), y+(edge?0:(hsh(i+7,j)-0.5)*0.18), DECK+netH(x,y,net)*k]; };
    for(let i=0;i+1<nT;i++) for(let j=0;j+1<nS;j++){
      const a=P(i,j), b=P(i,j+1), c=P(i+1,j+1), d=P(i+1,j);
      faceO(out,[a,b,c,d],'net',(i%2?-1.5:-0.5)+(hsh(i+3,j+5)<0.3?0.5:0),0,[0,0,1]); }
    for(let j=0;j+1<nS;j++){ const a=P(0,j), b=P(0,j+1);                                                       // the pile's after face
      faceO(out,[[a[0],a[1],DECK],[b[0],b[1],DECK],b,a],'net',j%2?-0.9:-0.4,0,[0,-1,0]); }
    for(let j=0;j+1<nS;j++){ const a=P(nT-1,j), b=P(nT-1,j+1);                                                 // its forward face
      faceO(out,[[a[0],a[1],DECK],[b[0],b[1],DECK],b,a],'net',j%2?-0.9:-0.4,0,[0,1,0]); }
    for(const j of [0,nS-1]) for(let i=0;i+1<nT;i++){ const a=P(i,j), b=P(i+1,j), s=j?1:-1;                    // its toes, port and starboard
      faceO(out,[[a[0],a[1],DECK],[b[0],b[1],DECK],b,a],'net',(i%2?-0.3:-0.8),0,[s,0,0]); }
    // the cork line: a string of floats thrown down the port shoulder; it wanders in and out over the folds and sags
    // down the heap's side where it wanders out, each float sitting on the web under it; every fourth one orange
    { const n=18;
      for(let k=0;k<n;k++){ const u=(k+0.5)/n, t=lerp(0.07,0.93,u), y=lerp(N.y0,N.y1,t)+(hsh(k,11)-0.5)*0.08;
        const fx=0.79+0.14*Math.sin(u*Math.PI*3.2+0.6)+(hsh(k,5)-0.5)*0.06, x=-fx*netHalf(y), z=DECK+netH(x,y,net)*(1.00+0.14*hsh(k,2));
        pushAll(out, box([x,y,z+0.09],[0.15,0.135,0.11],k%4===3?'safe':'cream',k%2?0.7:0.1)); } }
    // the purse rings: steel rings on their ring bar along the starboard shoulder
    { const ya=lerp(N.y0,N.y1,0.08), yb=lerp(N.y0,N.y1,0.92), at=(y)=>{ const x=0.80*netHalf(y); return [x+0.06,y,DECK+netH(x,y,net)*1.12+0.20]; };
      for(let k=0;k<4;k++) pushAll(out, tube(at(lerp(ya,yb,k/4)),at(lerp(ya,yb,(k+1)/4)),0.045,'iron',0.4));
      for(let k=0;k<11;k++){ const p=at(lerp(ya,yb,(k+0.5)/11)); pushAll(out, box([p[0],p[1],p[2]-0.04],[0.17,0.06,0.17],'steel',k%2?0.9:0.3)); } }
    if(net>0.02){                                           // the tail: up the pile's after face, over the taffrail, down to the water
      const hw=1.30, zt=sheerU(0)+0.05, zEnd=lerp(zt-0.3, DWL-0.50, net), ya=N.y0+0.30, yr=-L/2+0.10;
      faceO(out,[[-hw,ya,DECK+0.10],[hw,ya,DECK+0.10],[hw,yr,zt],[-hw,yr,zt]],'net',0.2,0.02,[0,-0.5,1]);
      faceO(out,[[-hw,yr,zt],[hw,yr,zt],[hw,-L/2-0.12,zt],[-hw,-L/2-0.12,zt]],'net',0.6,0.02,[0,0,1]);
      faceO(out,[[-hw,-L/2-0.12,zt],[hw,-L/2-0.12,zt],[hw,-L/2-0.22,zEnd],[-hw,-L/2-0.22,zEnd]],'net',-0.4,0.02,[0,-1,0.1]);
    }
    stampTags(out, from, out.length, 'main_deck', 'fit');
    for(let i=from;i<out.length;i++) out[i].tag=4;
  }
  // ---- the seine skiff (tag 2; state skiff 0..1): 0 aboard, riding on the pile with her bow forward and up; at 0.5
  //      and over she is launched: gone from the ship (the game puts her in the water as her own boat). A stubby
  //      6 m aluminium skiff: a blunt bow with two push knees, an engine box amidships, a tow post abaft it.
  //      Her local frame: x athwartships, y forward from her transom, z up from her bottom.
  const skiffSeat=(net)=>{ const Sk=SKIFF, a=Sk.pitch*DEG*netK(net), za=DECK+netH(0,Sk.y0+0.9,net), zb=DECK+netH(0,Sk.y0+Sk.len*0.78,net);
    return { a, z0:Math.max(za,zb-Sk.len*0.55*Math.sin(a))+0.02 }; };
  function skiffFaces(sk, net, out){
    if(sk>=0.5 || net>=0.5) return;                       // launched; and she takes the net's end with her, so a paid-out net means she is away
    const Sk=SKIFF, from=out.length, St=skiffSeat(net), c=Math.cos(St.a), sn=Math.sin(St.a);
    const xf=(p)=>[p[0], Sk.y0+p[1]*c-p[2]*sn, St.z0+p[1]*sn+p[2]*c];
    // stations: [y, sheer half, bottom half, keel rise]
    const ST=[[0,0.95,0.80,0.10],[1.2,1.12,0.92,0],[3.4,Sk.hb,0.95,0],[5.0,1.02,0.78,0.10],[Sk.len,0.72,0.50,0.38]];
    const sh=(i,s)=>[s*ST[i][1],ST[i][0],Sk.dep], bt=(i,s)=>[s*ST[i][2],ST[i][0],ST[i][3]];
    for(let i=0;i+1<ST.length;i++){
      for(const s of [-1,1]){
        faceO(out,[bt(i,s),bt(i+1,s),sh(i+1,s),sh(i,s)].map(xf),'steel',0.3,0,[s,0,0.2]);                      // the sides
        faceO(out,[sh(i,s),sh(i+1,s),[s*(ST[i+1][1]-0.14),ST[i+1][0],Sk.dep],[s*(ST[i][1]-0.14),ST[i][0],Sk.dep]].map(xf),'blk',1.2,0.01,[0,0,1]);   // the rubber gunwale
        faceO(out,[[s*(ST[i][1]-0.14),ST[i][0],Sk.dep-0.01],[s*(ST[i+1][1]-0.14),ST[i+1][0],Sk.dep-0.01],[s*ST[i+1][2],ST[i+1][0],ST[i+1][3]+0.16],[s*ST[i][2],ST[i][0],ST[i][3]+0.16]].map(xf),'steel',-0.9,0,[-s,0,0.3]); }   // inside
      faceO(out,[bt(i,-1),bt(i+1,-1),bt(i+1,1),bt(i,1)].map(xf),'steel',-1.2,0,[0,0,-1]);                      // the bottom
      faceO(out,[[-ST[i][2],ST[i][0],ST[i][3]+0.16],[ST[i][2],ST[i][0],ST[i][3]+0.16],[ST[i+1][2],ST[i+1][0],ST[i+1][3]+0.16],[-ST[i+1][2],ST[i+1][0],ST[i+1][3]+0.16]].map(xf),'deck',-0.2,0,[0,0,1]); }   // the sole
    const n=ST.length-1;
    faceO(out,[bt(0,-1),bt(0,1),sh(0,1),sh(0,-1)].map(xf),'steel',-0.2,0,[0,-1,0]);                            // the transom
    faceO(out,[bt(n,-1),bt(n,1),sh(n,1),sh(n,-1)].map(xf),'steel',0.5,0,[0,1,0.3]);                            // the blunt bow
    for(const s of [-1,1]) pushAll(out, box([s*0.36,Sk.len+0.05,Sk.dep-0.20],[0.13,0.10,0.42],'blk',0.6,0,xf));   // the push knees
    pushAll(out, box([0,2.55,0.52],[0.48,0.62,0.36],'safe',0.3,0,xf));                                         // the engine box
    pushAll(out, box([0,2.55,0.905],[0.34,0.44,0.025],'iron',0.5,0,xf));
    pushAll(out, box([0,1.55,0.74],[0.07,0.07,0.56],'iron',0.4,0,xf));                                         // the tow post
    pushAll(out, box([0,1.55,1.27],[0.30,0.06,0.05],'iron',0.8,0,xf));
    pushAll(out, box([0.52,3.75,0.62],[0.20,0.16,0.46],'steel',0.2,0,xf));                                     // the steering stand
    pushAll(out, box([0,0.42,0.36],[0.86,0.16,0.04],'wood',0.5,0,xf));                                         // the stern thwart
    stampTags(out, from, out.length, 'rigging', 'part');
    for(let i=from;i<out.length;i++) out[i].tag=2;
  }
  // ---- the power-block boom (tag 6; state boom 0..1): heeled on the mast, topped between BOOM.lo and BOOM.hi
  //      degrees; the topping lift from the masthead, the power block hanging from its head over the pile
  function boomFaces(t, out){
    const from=out.length, A=BOOM.heel, B=boomHead(t), K=blockAt(t), R=PBLOCK.r, hw=PBLOCK.w/2;
    pushAll(out, cyl([A.x,A.y,A.z],[B.x,B.y,B.z],0.12,6,'buff',-0.1,0,1,0.08));
    pushAll(out, box([A.x,A.y+0.06,A.z],[0.14,0.12,0.14],'iron',0.3));                                         // the gooseneck
    pushAll(out, tube([0,MAST.y-0.06,MAST.top-0.35],[B.x,B.y,B.z+0.06],0.04,'steel',-0.3));                   // the topping lift
    pushAll(out, box([B.x,B.y,B.z-0.12],[0.07,0.07,0.12],'iron',0.2));                                         // the head fitting
    pushAll(out, tube([B.x,B.y,B.z-0.20],[K.x,K.y,K.z+R+0.10],0.045,'steel',-0.3));                             // the pendant
    // the block: a yoke over a rubber-faced sheave, its axle athwartships; the hydraulic motor on its port cheek
    pushAll(out, box([K.x,K.y,K.z+R+0.05],[hw+0.10,0.09,0.07],'iron',0.4));
    for(const s of [-1,1]) pushAll(out, box([s*(hw+0.07),K.y,K.z+R*0.5],[0.035,0.08,R*0.55],'iron',0.2));
    pushAll(out, cyl([-hw,K.y,K.z],[hw,K.y,K.z],R,10,'blk',1.2,0,0));
    for(const s of [-1,1]) pushAll(out, cyl([s*hw,K.y,K.z],[s*(hw+0.04),K.y,K.z],R+0.05,10,'buff',0.2,0,1,null,0.5));   // the cheeks
    pushAll(out, cyl([-(hw+0.04),K.y,K.z],[-(hw+0.24),K.y,K.z],0.14,6,'iron',0.6,0,1));
    // the hydraulic hoses: along the boom and down to the block
    pushAll(out, tube([A.x-0.10,A.y-0.40,A.z+0.10],[B.x-0.10,B.y+0.50,B.z-0.02],0.04,'blk',1.0));
    pushAll(out, tube([B.x-0.10,B.y+0.50,B.z-0.02],[-(hw+0.14),K.y,K.z+0.16],0.04,'blk',1.0));
    stampTags(out, from, out.length, 'rigging', 'rig');
    for(let i=from;i<out.length;i++) out[i].tag=6;
  }
  // ---- the purse winch's two drums (tag 3; state winch, deg): each a barrel wound with wire between two flanges ----
  function winchFaces(deg, out){
    const Wn=WINCH, rot=(deg||0)*DEG, from=out.length, push=(a)=>{ for(const f of a) out.push(f); };
    for(const s of [-1,1]){ const xi=s*(Wn.drumX-Wn.drumHx), xo=s*(Wn.drumX+Wn.drumHx);
      push(cyl([xi,Wn.y,Wn.z],[xo,Wn.y,Wn.z],0.28,10,'steel',-0.9,0,0,null,null,rot));                        // the barrel, wound with wire
      for(const [xa,xb,sg] of [[xi,xi+s*0.07,-s],[xo-s*0.07,xo,s]]){
        push(cyl([xa,Wn.y,Wn.z],[xb,Wn.y,Wn.z],0.48,10,'iron',0.9,0,2,null,0.5,rot));                         // the flanges
        for(let k=0;k<4;k++){ const a=rot+k*Math.PI/2+0.4, c=Math.cos(a), sn=Math.sin(a), r0=0.28, r1=0.43, w=0.12;   // their lightening holes turn with them
          const Q=(r,d)=>[(sg>0?Math.max(xa,xb):Math.min(xa,xb))+sg*0.012, Wn.y+r*c-d*sn, Wn.z+r*sn+d*c];
          faceO(out,[Q(r0,-w*0.7),Q(r1,-w),Q(r1,w),Q(r0,w*0.7)],'steel',-0.6,0.03,[sg,0,0]); } }
    }
    stampTags(out, from, out.length, 'main_deck', 'fit');
    for(let i=from;i<out.length;i++) out[i].tag=3;
  }
  // ---- the tank hatches' lids (tag 5; state hatch 0..1): four flush steel lids, each hinged on its coaming's
  //      forward edge, a wheel dog in the middle of each
  function hatchFaces(t, out){
    const from=out.length;
    for(const Hh of HATCHES){
      const a=t*Hh.maxDeg*DEG, c=Math.cos(a), sn=Math.sin(a), yh=Hh.y+Hh.hl+0.04, zh=DECK+Hh.h+0.012;
      const xf=(p)=>[Hh.x+p[0], yh+p[1]*c+p[2]*sn, zh-p[1]*sn+p[2]*c];
      const len=2*Hh.hl+0.10, hw=Hh.hw+0.06;
      for(const f of slab([0,-len/2,0.03],[hw,len/2,0.03],'steel',-0.3,-0.6,xf)) out.push(f);
      faceO(out,[[-hw,0,0],[hw,0,0],[hw,-len,0],[-hw,-len,0]].map(xf),'iron',-0.6,0,xf([0,-len/2,-1]).map((v,i)=>v-xf([0,-len/2,0])[i]));   // its underside
      for(const f of slab([0,-len/2,0.08],[0.20,0.20,0.02],'safe',0.2,-0.2,xf)) out.push(f);                    // the wheel dog
      for(const dx of [-hw+0.12,hw-0.12]) for(const f of slab([dx,-0.05,0.075],[0.07,0.09,0.015],'iron',0.3,0,xf)) out.push(f);   // the hinges
    }
    stampTags(out, from, out.length, 'main_deck', 'fit');
    for(let i=from;i<out.length;i++) out[i].tag=5;
  }
  // ---- the leaves: weather-tight steel doors, hinged on a jamb, swinging aft ----------------------------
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
    return { skiff:clamp01(+o.skiff||0), net:clamp01(+o.net||0), boom:clamp01(o.boom!=null?+o.boom:BOOM.rest), winch:+o.winch||0, hatch:clamp01(+o.hatch||0),
             door:clamp01(+(o.doorOpen!=null?o.doorOpen:o.door)||0) };
  }
  const _asm=new Map();
  function assemble(s){
    const key=[(s.skiff>=0.5||s.net>=0.5)?1:0,r3(s.net),r3(s.boom),Math.round(((s.winch%360)+360)%360*10)/10,r3(s.hatch)].join('|');
    if(_asm.has(key)) return _asm.get(key);
    const dyn=[], SH=[];
    netFaces(s.net, dyn);
    skiffFaces(s.skiff, s.net, dyn);
    boomFaces(s.boom, dyn);
    winchFaces(s.winch, dyn);
    hatchFaces(s.hatch, dyn);
    // cast shade along the key: the boat deck's on the deck round the house, the wheelhouse top's on the boat deck
    { const x=HXl+0.10, ya=HYa-0.08, yf=HYf+0.08;
      SH.push({ v:[[-x,ya,WZ0],[x,ya,WZ0],[x,yf,WZ0],[-x,yf,WZ0]], z0:DECK, steps:1, near:0.30, clip:[-3.6,3.6,-L/2+0.2,BRK] });
      const xr=HXw+0.14, yra=WYa-0.14, yrf=FYb+0.02;
      SH.push({ v:[[-xr,yra,ROOFZ],[xr,yra,ROOFZ],[xr,yrf,ROOFZ],[-xr,yrf,ROOFZ]], z0:WZ0, steps:1, near:0.30, clip:[-x,x,ya,yf] }); }
    const A={ F:F.concat(dyn), SH };
    _asm.set(key,A); if(_asm.size>64) _asm.delete(_asm.keys().next().value);
    return A;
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
    if(opts.zbuf) opts.zbuf.set(zbuf);   // opt-in, for the wear checker: each pixel's effective depth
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
    return opts.despeckle===false ? out : _despeckle(out);   // despeckle:false is for counting what the pass removes
  }
  // No single isolated pixels (the art rule): a pixel with no neighbour of its own tone among the eight round it
  // takes the tone most of its neighbours have (the first of them, on a tie), or goes clear if it stands alone; a
  // one-pixel hole ringed by eight painted pixels is filled the same way. One pass, in scan order, in place: a pixel
  // that takes a neighbour's tone gives that neighbour a companion, so none is left and none is made. It adds no
  // tone: every pixel it writes is a tone already beside it.
  function _despeckle(out){
    const nb=[-W-1,-W,-W+1,-1,1,W-1,W,W+1];
    for(let y=1;y<H-1;y++) for(let x=1;x<W-1;x++){
      const i=y*W+x, c=out[i]; let n=0, same=false;
      for(let k=0;k<8;k++){ const d=out[i+nb[k]]; if(d){ n++; if(d===c){ same=true; break; } } }
      if(c ? same : n<8) continue;
      let best=null, bn=0;
      for(let k=0;k<8;k++){ const d=out[i+nb[k]]; if(!d) continue; let m=0; for(let j=0;j<8;j++) if(out[i+nb[j]]===d) m++; if(m>bn){ bn=m; best=d; } }
      out[i]=best;
    }
    return out;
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
    const wear=(opts.wear!=null && opts.wear!==false) ? (opts.wear===true ? {} : opts.wear) : null;   // absent: the picture it always was
    if(wear) return _toRGBA(_paint(A.F.concat(doorFaces(s.door), WF), Object.assign({}, opts, {dir, mats:wearMatsFor(opts.scheme, wear).MATS}), true, A.SH));
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir}), true, A.SH));   // the leaves: doorFaces(t)
  }
  // layers: painted WITH the hull, then masked to their own pixels (2 skiff, 3 winch drums, 4 net, 5 hatch lids, 6 boom)
  function layer(tagN){ return function(dir, opts){
    opts=norm(opts);
    const s=stateOf(opts), A=assemble(s);
    return _toRGBA(_paint(A.F.concat(doorFaces(s.door)), Object.assign({}, opts, {dir, onlyTag:tagN}), true));
  }; }
  const renderSkiff=layer(2), renderWinch=layer(3), renderNet=layer(4), renderHatch=layer(5), renderBoom=layer(6);

  // ---- screen anchors (cell pixels at a heading; pass the hull's rock pose in opts) ----
  const _scr=(dir,opts,pts)=>{ const B=camBasis(Object.assign({}, norm(opts), {dir})); return pts.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return { x:p.sx, y:p.sy }; }); };
  function helmSeat(dir, opts){ return _scr(dir,opts,[HELM])[0]; }
  function navMounts(dir, opts){ const p=_scr(dir,opts,[NAV.port,NAV.star,NAV.stern,NAV.mast]); return { port:p[0], star:p[1], stern:p[2], mast:p[3] }; }
  function doorMount(dir, opts){
    opts=norm(opts); const t=clamp01(opts.doorOpen!=null?+opts.doorOpen:0), A=t*DOOR.maxDeg*DEG, w=DOOR.x1-DOOR.x0;
    const p=_scr(dir,opts,[{ x:(DOOR.x0+DOOR.x1)/2, y:HYa, z:DECK }, { x:DOOR.x0+w*Math.cos(A), y:HYa-w*Math.sin(A), z:DECK }]);
    return { x:p[0].x, y:p[0].y, lead:p[1], open:t, clear:t>=DOOR.clearAt };
  }
  // hull half-width at (y, z) and sheer height at y (by station: no rake)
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
  // THE ROOMS: three, in one dir-free mesh (interiorFaces). Every face is turned to the side it is seen
  // from (the engine culls back faces and draws a room front-facing only), tagged with its level, it:true.
  //   house   the mess and the galley, behind the after-deck door; the stair up to the wheelhouse to port,
  //           the stair down to the crew's cabin to starboard
  //   bridge  the wheelhouse: the console and the wheel, the helm chair, the chart table
  //   below   the crew's cabin under the house: four berths athwartships down the port side, heads outboard
  // ==================================================================================================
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
                    rm_linen:{ ramp:RM_RAMPS.linen, off:0, dith:0 },      rm_blanket:{ ramp:RM_RAMPS.blanket, off:0, dith:0 },
                    rm_stone:{ ramp:RM_RAMPS.stone, off:0, dith:0 },      rm_cavity:{ ramp:RM_RAMPS.cavity, off:0, dith:0 } };
  const RM_WT = 0.08;                                     // lining thickness: the rooms stand this far inside the plating
  const HS = { x:HXl-RM_WT, y0:HYa+RM_WT, y1:HYf-RM_WT, z0:HS_F, zt:HZ1l-0.06 };
  // the wheelhouse's lining leans with its sides: x is its half breadth at the sole, xAt(z) at height z
  const BR = { x:xwz(BR_F)-RM_WT, xAt:(z)=>xwz(z)-RM_WT, y0:WYa+RM_WT, z0:BR_F, zt:WZ1-0.06, yF:(z)=>yFront(z)-RM_WT, sill:BR_F+0.85 };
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
      rtube(o,P(t0,0.90),P(t1,0.90),0.04,'steel',0.2); rtube(o,P(t0,0),P(t0,0.90),0.02,'steel',-0.1); rtube(o,P(t1,0),P(t1,0.90),0.02,'steel',-0.1); }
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
  // the berths: seven lower berths athwartships, four down the port side (heads outboard) and three down the
  // starboard side (heads inboard, at the aisle); x0 is always the head's end (the lower x)
  const BERTHS = [0,1,2,3].map(i=>{ const y0=+(BL.y0+0.02+i*0.90).toFixed(2);
      return { id:'berth_port_'+(i+1), side:-1, x0:-BL.hx+0.03, x1:-0.39, y0, y1:+(y0+0.80).toFixed(2), top:BL.sole+0.55, head:'port (outboard)' }; })
    .concat([0,1,2].map(i=>{ const y0=+(BL.y0+0.02+i*0.90).toFixed(2);
      return { id:'berth_star_'+(i+1), side:1, x0:0.39, x1:BL.hx-0.03, y0, y1:+(y0+0.80).toFixed(2), top:BL.sole+0.55, head:'port (inboard, at the aisle)' }; }));
  // the head, on the port side forward of the berths: a toilet, a basin, a shower, behind dado-height partitions
  const HEAD = { x0:-BL.hx, x1:-0.55, y0:3.40, y1:BL.y1, doorY0:3.55, doorY1:4.35, ph:1.10,
                 shower:{ x0:-BL.hx, x1:-1.85, y0:3.44, y1:4.19 }, toilet:{ x:-2.20, y:5.95 }, basin:{ x:-1.25, y:6.22 }, washer:{ x0:-BL.hx, x1:-2.00, y0:4.45, y1:5.05 } };
  const STORES = { x0:1.62, x1:BL.hx, y0:3.30, y1:BL.y1 };                // the dry stores locker, outboard of the stair
  // the mess: a table fore and aft on the starboard side, a settee outboard and across the aft wall, a bench inboard
  const MESS = { table:{ x0:0.84, x1:1.42, y0:1.12, y1:2.60 }, bench:{ x0:0.42, x1:0.72, y0:1.12, y1:2.60 }, setteeX:1.45, aftY:0.98,
    seats:[ [1.64,1.30],[1.64,1.86],[1.64,2.42],[1.20,0.83],[0.70,0.83],[0.57,1.50],[0.57,2.22] ] };
  const GALLEY = { y:5.92, range:[-0.45,0.40], fridge:{ x0:1.14, x1:1.82 }, pantry:{ x0:0.44, x1:1.10 } };
  function buildRooms(){
    const all=[], put=(arr,lv,ro)=>{ stampTags(arr,0,arr.length,lv,ro,null,true); for(const f of arr){ if(f.db==null) f.db=0; all.push(f); } };

    // ---------------- house: the mess and the galley ---------------------------------------------------
    (function(){ const R=HS, D=DOOR, fl=[], wl=[], ft=[], zd=R.z0+1.0, U=ST_UP, Dn=ST_DN, z0=R.z0, M=MESS, G=GALLEY;
      // the sole, cut round the stair well to starboard
      pZ(fl,1,z0,-R.x,Dn.x0,R.y0,R.y1,'rm_lino',0); pZ(fl,1,z0,Dn.x0,Dn.x1,R.y0,Dn.y0,'rm_lino',0);
      pZ(fl,1,z0,Dn.x0,Dn.x1,Dn.y1,R.y1,'rm_lino',0); pZ(fl,1,z0,Dn.x1,R.x,R.y0,R.y1,'rm_lino',0);
      for(const x of [-0.60,0.10]) pZ(fl,1,z0+0.004,x-0.015,x+0.015,R.y0,R.y1,'rm_lino',-1.2);                 // the lino's seams
      wallX(wl,1,-R.x,R.y0,R.y1,z0,R.zt,zd); wallX(wl,-1,R.x,R.y0,R.y1,z0,R.zt,zd); wallY(wl,-1,R.y1,-R.x,R.x,z0,R.zt,zd);
      wallY(wl,1,R.y0,-R.x,D.x0,z0,R.zt,zd); wallY(wl,1,R.y0,D.x1,R.x,z0,R.zt,zd); wallY(wl,1,R.y0,D.x0,D.x1,D.z1,R.zt,zd);
      for(const side of [-1,1]) for(const y of HPORT_Y){                                                      // the ports, from inside
        faceO(wl,ngon(8,HPORT_R+0.06,(a,b)=>[side*(R.x-0.006),y+a,HPORT_Z+b]),'steel',-0.2,0.01,[-side,0,0]);
        faceO(wl,ngon(8,HPORT_R-0.02,(a,b)=>[side*(R.x-0.012),y+a,HPORT_Z+b]),'glas',1.2,0.02,[-side,0,0]); }
      // the well and the stair down (its upper treads; the lower ones are the crew deck's). The flight climbs forward:
      // its head is at the well's forward end, its foot under the after end
      const zw=DECK-1.05;
      pZ(ft,1,zw,Dn.x0,Dn.x1,Dn.y0,Dn.y1,'rm_cavity',-0.5);
      pY(ft,1,Dn.y0,Dn.x0,Dn.x1,zw,z0,'rm_cavity',0.4); pY(ft,-1,Dn.y1,Dn.x0,Dn.x1,zw,z0,'rm_cavity',0.2);
      pX(ft,1,Dn.x0,Dn.y0,Dn.y1,zw,z0,'rm_cavity',0.6); pX(ft,-1,Dn.x1,Dn.y0,Dn.y1,zw,z0,'rm_cavity',0.1);
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,Dn.z1,Dn.n,zw+0.2,Dn.z1,null);
      rbox(ft,Dn.x0-0.05,Dn.x0,Dn.y0-0.30,Dn.y1,z0,z0+0.95,'rm_join',0.5,0.1);                                 // the well's half-height screen
      rbox(ft,Dn.x0-0.05,Dn.x1,Dn.y0-0.30,Dn.y0-0.25,z0,z0+0.95,'rm_join',0.5,0.1);
      // the stair up to the wheelhouse
      rmStair(ft,U.x0,U.x1,U.y0,U.z0,U.y1,BR_F,U.n,U.z0,BR_F,U.x1-0.02);
      faceO(ft,[[U.x1,U.y0+0.18,z0],[U.x1,U.y1,z0],[U.x1,U.y1,BR_F-0.24]],'rm_join',-0.4,0,[1,0,0]);            // the stringer, panelled in under the flight
      pY(ft,1,U.y1,U.x0,U.x1,z0,R.zt,'rm_join',-0.2);
      // the oilskin rack on the port wall, between the door and the stair: the gear hanging on it
      rbox(ft,-R.x,-R.x+0.20,1.20,3.00,z0+1.78,z0+1.86,'rm_join',0.5,0);
      for(const [y,m] of [[1.45,'safe'],[1.85,'buff'],[2.25,'safe'],[2.65,'buff']]) pX(ft,1,-R.x+0.10,y-0.15,y+0.15,z0+0.62,z0+1.76,m,-0.3);
      for(const y of [1.50,2.10,2.70]) rbox(ft,-R.x,-R.x+0.20,y-0.13,y+0.13,z0,z0+0.34,'blk',1.6,0.6);          // sea boots under it
      // the mess: a table for seven: a settee outboard and across the aft wall, a bench inboard
      const zs=z0+0.45, T=M.table, Bn=M.bench;
      rbox(ft,M.setteeX,R.x,R.y0,2.78,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,M.setteeX+0.03,R.x-0.03,R.y0+0.03,2.75,'rm_blanket',0.3);
      rbox(ft,0.42,M.setteeX,R.y0,M.aftY,z0,zs,'rm_join',0,-0.1); pZ(ft,1,zs+0.006,0.45,M.setteeX,R.y0+0.03,M.aftY-0.03,'rm_blanket',0.3);
      pX(ft,-1,R.x-0.03,R.y0+0.03,2.75,zs,zs+0.42,'rm_blanket',-0.3); pY(ft,1,R.y0+0.03,0.45,R.x-0.03,zs,zs+0.42,'rm_blanket',-0.5);
      rbox(ft,Bn.x0,Bn.x1,Bn.y0,Bn.y1,z0,zs,'rm_join',0.6,-0.1);
      rbox(ft,T.x0,T.x1,T.y0,T.y1,z0+0.70,z0+0.76,'rm_join',0.9,0.2);
      for(const y of [T.y0+0.30,T.y1-0.30]) rbox(ft,(T.x0+T.x1)/2-0.07,(T.x0+T.x1)/2+0.07,y-0.07,y+0.07,z0,z0+0.70,'steel',0,-0.2);
      for(const [x,y,m] of [[1.05,1.40,'cream'],[1.24,1.95,'safe'],[1.04,2.36,'cream']]) rbox(ft,x-0.06,x+0.06,y-0.06,y+0.06,z0+0.76,z0+0.87,m,0.6,0);   // mugs
      pZ(ft,1,z0+0.765,1.02,1.30,1.60,1.82,'rm_linen',0.3);                                                   // the tide tables, left open
      // the galley across the forward wall: the range amidships, the counter and sink to port of it, the pantry
      // locker and the upright fridge to starboard, lockers over the counter, the microwave on its shelf
      const yg=G.y;
      rbox(ft,G.range[0],G.range[1],yg,R.y1,z0,z0+0.90,'iron',0.6,0.4);
      pZ(ft,1,z0+0.905,G.range[0]+0.05,G.range[1]-0.05,yg+0.05,R.y1-0.04,'rm_stone',-0.2);
      for(const x of [-0.22,0.16]) faceO(ft,ngon(8,0.12,(a,b)=>[x+a,yg+0.26+b,z0+0.91]),'iron',-0.3,0.01,[0,0,1]);
      rbox(ft,-0.31,-0.13,yg+0.17,yg+0.35,z0+0.91,z0+1.08,'steel',0.9,0.2);                                    // the kettle
      rbox(ft,0.24,0.38,R.y1-0.16,R.y1-0.02,z0+0.90,R.zt,'iron',0,0.3);                                        // the flue
      pY(ft,-1,yg-0.004,-0.36,0.30,z0+0.22,z0+0.62,'rm_cavity',0.8);                                           // the oven door
      rbox(ft,-R.x,G.range[0],yg,R.y1,z0,z0+0.92,'rm_join',0,0); pZ(ft,1,z0+0.925,-R.x,G.range[0],yg,R.y1,'rm_stone',0.5);
      pZ(ft,1,z0+0.93,-1.34,-0.80,yg+0.12,yg+0.44,'steel',-0.8); pZ(ft,1,z0+0.932,-1.28,-0.86,yg+0.17,yg+0.39,'iron',0.6);   // the sink
      rtube(ft,[-1.07,R.y1-0.06,z0+0.93],[-1.07,R.y1-0.18,z0+1.16],0.03,'steel',0.4);
      for(const x of [-1.37,-0.91]) pY(ft,-1,yg-0.004,x-0.015,x+0.015,z0+0.08,z0+0.88,'rm_join',-1.6);
      pY(ft,-1,R.y1-0.30,-R.x,G.range[0]-0.05,z0+1.75,R.zt,'rm_join',-0.2); pZ(ft,-1,z0+1.75,-R.x,G.range[0]-0.05,R.y1-0.30,R.y1,'rm_join',-1.2);   // the lockers over the counter
      rbox(ft,-1.78,-1.36,R.y1-0.34,R.y1-0.02,z0+1.22,z0+1.50,'steel',0.4,0.2); pY(ft,-1,R.y1-0.344,-1.74,-1.50,z0+1.26,z0+1.46,'glas',0.4,0.01);   // the microwave
      { const P=G.pantry, Fr=G.fridge;
        rbox(ft,P.x0,P.x1,yg,R.y1,z0,z0+0.92,'rm_join',0.3,0); pZ(ft,1,z0+0.925,P.x0,P.x1,yg,R.y1,'rm_stone',0.5);
        pY(ft,-1,yg-0.004,(P.x0+P.x1)/2-0.015,(P.x0+P.x1)/2+0.015,z0+0.08,z0+0.88,'rm_join',-1.6);
        rbox(ft,Fr.x0,Fr.x1,yg-0.06,R.y1,z0,z0+1.85,'cream',0.4,0.3);
        pY(ft,-1,yg-0.064,Fr.x0+0.04,Fr.x1-0.04,z0+1.26,z0+1.30,'steel',-0.6,0.01); pY(ft,-1,yg-0.066,Fr.x0+0.06,Fr.x0+0.11,z0+0.70,z0+1.20,'steel',0.2,0.02); }
      // on the aft wall: the clock, the extinguisher by the door
      faceO(ft,ngon(8,0.15,(a,b)=>[-0.10+a,R.y0+0.012,4.15+b]),'steel',0.6,0.02,[0,1,0]); faceO(ft,ngon(8,0.11,(a,b)=>[-0.10+a,R.y0+0.016,4.15+b]),'rm_linen',0.6,0.03,[0,1,0]);
      rbox(ft,-0.30,-0.14,R.y0,R.y0+0.14,z0+0.95,z0+1.45,'safe',0.6,0.2);
      put(fl,'house','floor'); put(wl,'house','lining'); put(ft,'house','fit');
    })();

    // ---------------- bridge: the wheelhouse (the side dragger's, on this ship's numbers) ------------------
    (function(){ const R=BR, D=WDOOR, fl=[], wl=[], ft=[], wh=[], z0=R.z0, zt=R.zt, zs=R.sill, U=ST_UP, yf0=R.yF(z0);
      pZ(fl,1,z0,-R.x,U.x0,R.y0,yf0,'rm_lino',0.1); pZ(fl,1,z0,U.x0,U.x1,R.y0,U.y0,'rm_lino',0.1);
      pZ(fl,1,z0,U.x0,U.x1,U.y1,yf0,'rm_lino',0.1); pZ(fl,1,z0,U.x1,R.x,R.y0,yf0,'rm_lino',0.1);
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
      // the stair well from the mess: its top treads, a rail round it
      const zw=z0-1.25;
      pZ(ft,1,zw,U.x0,U.x1,U.y0,U.y1,'rm_cavity',-0.5);
      pY(ft,1,U.y0,U.x0,U.x1,zw,z0,'rm_cavity',0.4); pX(ft,1,U.x0,U.y0,U.y1,zw,z0,'rm_cavity',0.6); pX(ft,-1,U.x1,U.y0,U.y1,zw,z0,'rm_cavity',0.1);
      rmStair(ft,U.x0+0.03,U.x1-0.03,U.y0,U.z0,U.y1,z0,U.n,zw+0.15,z0,null);
      for(const [A,B] of [[[U.x1,U.y0,z0],[U.x1,U.y1-0.05,z0]],[[U.x0,U.y0,z0],[U.x1,U.y0,z0]]]){
        rtube(ft,[A[0],A[1],z0+0.95],[B[0],B[1],z0+0.95],0.03,'steel',0.3); rtube(ft,[A[0],A[1],z0+0.50],[B[0],B[1],z0+0.50],0.03,'steel',-0.1);
        rtube(ft,A,[A[0],A[1],z0+0.95],0.03,'steel',-0.1); rtube(ft,B,[B[0],B[1],z0+0.95],0.03,'steel',-0.1); }
      // the console across the front: three bays, the helmsman's the middle one with his knees under it. It stands
      // plumb; the raking glass comes aft over its top
      const zc=z0+0.95, yc=CONSOLE_Y, yb=R.yF(zc)-0.02, hx=WHEEL_HUB.x;
      rbox(ft,-R.x+0.04,hx-0.34,yc,yb,z0,zc,'rm_join',0.2,0); rbox(ft,hx+0.34,R.x-0.04,yc,yb,z0,zc,'rm_join',0.2,0);
      rbox(ft,hx-0.34,hx+0.34,yc+0.14,yb,z0,zc,'rm_join',0.2,0); pY(ft,-1,yc+0.138,hx-0.30,hx+0.30,z0+0.04,z0+0.62,'rm_cavity',0.6);
      pZ(ft,1,zc+0.004,-R.x+0.06,R.x-0.06,yc+0.16,yb-0.01,'iron',0.9);                                          // the instrument top
      rbox(ft,-1.20,-0.66,yc+0.18,yc+0.44,zc,zc+0.28,'iron',0.6,0.5); pY(ft,-1,yc+0.176,-1.15,-0.71,zc+0.04,zc+0.25,'glas',1.8,0.01);   // the radar
      faceO(ft,ngon(8,0.15,(a,b)=>[-0.93+a*0.9,yc+0.172,zc+0.145+b*0.6]),'glas',2.6,0.02,[0,-1,0]);
      rbox(ft,-0.56,-0.14,yc+0.20,yc+0.44,zc,zc+0.26,'iron',0.6,0.5); pY(ft,-1,yc+0.196,-0.52,-0.18,zc+0.04,zc+0.23,'glas',1.2,0.01);   // the sounder: the school shows on it
      pY(ft,-1,yc+0.192,-0.48,-0.22,zc+0.07,zc+0.13,'safe',0.8,0.02);
      for(const f of cyl([hx,yc+0.36,zc],[hx,yc+0.36,zc+0.15],0.11,8,'steel',0.2,0,1,0.08,1.2)) ft.push(f);     // the compass
      rbox(ft,0.80,1.06,yc+0.20,yc+0.40,zc,zc+0.07,'steel',0.4,0); for(const x of [0.87,0.99]){ rbox(ft,x-0.03,x+0.03,yc+0.24,yc+0.30,zc+0.07,zc+0.26,'steel',0.3,0); rbox(ft,x-0.04,x+0.04,yc+0.22,yc+0.30,zc+0.24,zc+0.32,'safe',0.6,0); }   // the engine levers
      rbox(ft,1.12,1.46,yc+0.18,yc+0.44,zc,zc+0.26,'iron',0.6,0.5); pY(ft,-1,yc+0.176,1.16,1.42,zc+0.04,zc+0.23,'glas',2.2,0.01);     // the sonar
      rmWheel(wh);
      // the helm chair on its pedestal
      const hs=HELM;
      rbox(ft,hs.x-0.06,hs.x+0.06,hs.y-0.02,hs.y+0.10,z0,hs.z-0.08,'steel',0,-0.2);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.22,hs.y+0.22,hs.z-0.09,hs.z,'rm_blanket',0.5,0);
      rbox(ft,hs.x-0.24,hs.x+0.24,hs.y-0.30,hs.y-0.22,hs.z-0.09,hs.z+0.55,'rm_blanket',0.5,0.2);
      for(const s of [-1,1]) rbox(ft,hs.x+s*0.27-0.03,hs.x+s*0.27+0.03,hs.y-0.26,hs.y+0.14,hs.z+0.16,hs.z+0.21,'iron',0.6,0);
      // the chart table on the starboard side: the chart, its lamp, drawers under
      const zc2=z0+0.95, C=CHART;
      rbox(ft,C.x0,R.x,C.y0,C.y1,z0,zc2,'rm_join',0.5,0);
      pZ(ft,1,zc2+0.004,C.x0+0.04,R.x-0.04,C.y0+0.05,C.y1-0.05,'rm_linen',0.4); pZ(ft,1,zc2+0.008,C.x0+0.09,C.x0+0.27,C.y0+0.12,C.y1-0.12,'glas',2.2);
      for(const z of [0.30,0.60]) pX(ft,-1,C.x0-0.004,C.y0+0.05,C.y1-0.05,z0+z-0.015,z0+z+0.015,'rm_join',-1.6);
      // the radio on the aft wall, the extinguisher under it
      rbox(ft,-0.30,0.30,R.y0,R.y0+0.16,z0+1.05,z0+1.35,'iron',0.6,0.4); pY(ft,1,R.y0+0.164,-0.25,0.25,z0+1.09,z0+1.31,'steel',-0.4,0.01);
      rbox(ft,0.36,0.48,R.y0,R.y0+0.12,z0+0.20,z0+0.68,'safe',0.6,0.2);
      put(fl,'bridge','floor'); put(wl,'bridge','lining'); put(ft,'bridge','fit'); put(wh,'bridge','fit'); _wheel=wh;
    })();

    // ---------------- below: the crew's deck ---------------------------------------------------------------
    (function(){ const R=BW, fl=[], wl=[], ft=[], tl=[], z0=R.z0, zt=R.zt, zd=z0+0.90, Dn=ST_DN, Hd=HEAD, Sx=STORES;
      pZ(fl,1,z0,-R.x,R.x,R.y0,R.y1,'rm_lino',-0.2);
      for(const x of [-0.40,0.40]) pZ(fl,1,z0+0.004,x-0.015,x+0.015,R.y0,R.y1,'rm_lino',-1.4);
      pZ(fl,1,z0+0.006,Hd.x0,Hd.x1,Hd.y0,Hd.y1,'rm_stone',0.2);                                                // the head's tiled sole
      wallX(wl,1,-R.x,R.y0,R.y1,z0,zt,zd); wallX(wl,-1,R.x,R.y0,R.y1,z0,zt,zd); wallY(wl,1,R.y0,-R.x,R.x,z0,zt,zd); wallY(wl,-1,R.y1,-R.x,R.x,z0,zt,zd);
      // seven berths athwartships: a joinery box, a mattress, a pillow at the head, a blanket turned down, a bunk board
      // on its forward side that stops short at the aisle
      for(const B of BERTHS){ const x0=B.x0, x1=B.x1, y0=B.y0, y1=B.y1, zb=B.top-0.10;
        rbox(ft,x0,x1,y0,y1,z0,zb,'rm_join',0,-0.1);
        rbox(ft,x0+0.03,x1-0.03,y0+0.03,y1-0.03,zb,B.top,'rm_linen',0.3,-0.4);
        rbox(ft,x0+0.10,x0+0.50,y0+0.12,y1-0.12,B.top,B.top+0.06,'rm_linen',1.0,-0.2);                          // the pillow
        pZ(ft,1,B.top+0.012,x0+0.78,x1-0.05,y0+0.04,y1-0.04,'rm_blanket',0.3); pZ(ft,1,B.top+0.016,x0+0.64,x0+0.80,y0+0.04,y1-0.04,'rm_linen',0.6);
        if(B.side<0) rbox(ft,x0,x1-0.30,y1,y1+0.04,zb,B.top+0.16,'rm_join',0.6,0.2);                            // the bunk board
        else rbox(ft,x0+0.30,x1,y1,y1+0.04,zb,B.top+0.16,'rm_join',0.6,0.2);
      }
      // the stair from the mess: every tread, the handrail inboard; panelled in under the flight
      rmStair(ft,Dn.x0+0.04,Dn.x1-0.04,Dn.y0,Dn.z0,Dn.y1,Dn.z1,Dn.n,z0,Dn.z1,Dn.x0+0.02);
      faceO(ft,[[Dn.x0,Dn.y0+0.20,z0],[Dn.x0,Dn.y1,z0],[Dn.x0,Dn.y1,DECK-0.04]],'rm_join',-0.4,0,[-1,0,0]);
      pY(ft,1,Dn.y1,Dn.x0,Dn.x1,z0,zt,'rm_join',-0.2);
      // the dry stores locker outboard of the stair, its doors facing aft: shelves of tins and sacks behind them
      rbox(ft,Sx.x0,Sx.x1,Sx.y0,Sx.y1,z0,zt-0.02,'cream',0.3,-0.1);
      pY(ft,-1,Sx.y0-0.004,(Sx.x0+Sx.x1)/2-0.015,(Sx.x0+Sx.x1)/2+0.015,z0+0.10,zt-0.10,'cream',-1.6);
      for(const x of [(Sx.x0+Sx.x1)/2-0.12,(Sx.x0+Sx.x1)/2+0.07]) pY(ft,-1,Sx.y0-0.006,x,x+0.05,z0+0.85,z0+1.05,'steel',0.2,0.01);
      // a bookshelf on the forward wall at the head of the aisle, sea boots under it
      rbox(ft,-0.40,0.60,R.y1-0.22,R.y1,z0+0.95,z0+1.45,'rm_join',0.4,0); pY(ft,-1,R.y1-0.224,-0.34,0.54,z0+1.02,z0+1.38,'rm_linen',0.2,0.01);
      // the head: dado-height partitions (cut for the view), the shower in the after outboard corner, the washer-dryer
      // on the ship's side, the toilet forward outboard, the basin on the forward wall
      const zp=z0+Hd.ph, Sh=Hd.shower, To=Hd.toilet, Ba=Hd.basin, Wd=Hd.washer;
      for(const [xa,xb,ya,yb] of [[Hd.x0,Hd.x1,Hd.y0-0.04,Hd.y0],[Hd.x1-0.04,Hd.x1,Hd.y0,Hd.doorY0],[Hd.x1-0.04,Hd.x1,Hd.doorY1,Hd.y1]])
        rbox(tl,xa,xb,ya,yb,z0,zp,'cream',0.6,0.2);
      rbox(ft,Sh.x0,Sh.x1,Sh.y0,Sh.y1,z0,z0+0.10,'rm_stone',1.2,0.2); pZ(ft,1,z0+0.104,Sh.x0+0.07,Sh.x1-0.07,Sh.y0+0.07,Sh.y1-0.07,'rm_stone',-0.8);   // the shower tray
      pZ(ft,1,z0+0.108,(Sh.x0+Sh.x1)/2-0.06,(Sh.x0+Sh.x1)/2+0.06,(Sh.y0+Sh.y1)/2-0.06,(Sh.y0+Sh.y1)/2+0.06,'iron',0.2);
      rtube(ft,[Sh.x0+0.06,Sh.y0+0.10,z0+0.10],[Sh.x0+0.06,Sh.y0+0.10,z0+1.80],0.03,'steel',0.3); rbox(ft,Sh.x0+0.03,Sh.x0+0.20,Sh.y0+0.04,Sh.y0+0.18,z0+1.76,z0+1.84,'steel',0.6,0.2);   // the riser and its rose
      rbox(ft,Wd.x0,Wd.x1,Wd.y0,Wd.y1,z0,z0+0.86,'cream',0.5,0.2); faceO(ft,ngon(8,0.19,(a,b)=>[Wd.x1+0.004,(Wd.y0+Wd.y1)/2+a,z0+0.44+b]),'glas',0.4,0.01,[1,0,0]);   // the washer-dryer
      rbox(ft,To.x-0.21,To.x+0.21,To.y-0.30,To.y+0.14,z0,z0+0.42,'rm_linen',0.8,0.2);                           // the toilet: the pan, the seat's ring, the cistern
      pZ(ft,1,z0+0.424,To.x-0.13,To.x+0.13,To.y-0.22,To.y+0.06,'rm_stone',-0.6,0.01);
      rbox(ft,To.x-0.24,To.x+0.24,To.y+0.14,R.y1,z0+0.30,z0+0.84,'rm_linen',0.6,0.1);
      rbox(ft,Ba.x-0.28,Ba.x+0.28,Ba.y-0.20,R.y1,z0+0.72,z0+0.86,'rm_linen',0.8,0.2); pZ(ft,1,z0+0.864,Ba.x-0.20,Ba.x+0.20,Ba.y-0.13,Ba.y+0.11,'rm_stone',-0.4,0.01);   // the basin
      rbox(ft,Ba.x-0.06,Ba.x+0.06,Ba.y-0.02,R.y1,z0,z0+0.72,'rm_linen',0.2,0);
      pY(ft,-1,R.y1-0.006,Ba.x-0.24,Ba.x+0.24,z0+1.20,z0+1.74,'glas',1.6,0.01);                                // the mirror
      put(fl,'below','floor'); put(wl,'below','lining'); put(ft,'below','fit'); put(tl,'below','tall');
    })();
    return all;
  }
  function interiorFaces(){ if(!_room) _room=buildRooms(); return _room; }

  // ---- the new layout's reads ----------------------------------------------------------------------------
  function faceList(state){ const o=state && typeof state==='object' ? state : {}; return assemble(stateOf(o)).F; }
  const PART_TAGS = { skiff:2, winch:3, net:4, hatch:5, boom:6 };
  function partFaces(id, state){
    if(id==='door' || id==='doors') return doorFaces(state);
    if(id==='wheel'){ interiorFaces(); return _wheel; }
    const tag=PART_TAGS[id]; return tag ? faceList(state).filter(f=>f.tag===tag) : [];
  }
  // the leaves: both doors' (the deckhouse's and the wheelhouse's), shut at t 0, swung aft through maxDeg at t 1.
  // t is a number, or a state with doorOpen (or door).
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

  const RIG_FILE='purseSeinerIsoRig.js', EXPORT_SYMBOL='PurseSeinerIso', HULL_ID='purse_seiner', HULL_LABEL='Purse Seiner · 27 m';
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
    doorSpec(DOOR, 'the deckhouse door, in its aft wall on the working deck, to port of the mast: weather-tight steel, hinged on its port jamb, swinging aft. '+
      'Shut until opened; E opens it. A '+q3(DOOR.z0-DOOR.sillZ)+' m coaming under it. keepClear is the swept arc: the leaf’s collider. doorFaces(t) swings both of the ship’s leaves.'),
    doorSpec(WDOOR, 'the wheelhouse door, in its aft wall on the boat deck to starboard: hinged on its starboard jamb, swinging aft. '+
      'The boat deck is reached from the wheelhouse by this door; the ladder up the house’s aft wall is drawn but not walked (see _excluded house_ladder).'),
  ];
  DOOR.clearAt = DOOR_SPECS[0].clearAt;

  function geometry(){
    const W_=WHEEL_GEO, r=W_.rake*DEG;
    return {
      schema:'hidden-harbours/hull-geometry@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, units:'m', frame:NL_FRAME,
      ids:Object.assign({}, LV), roles:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:[
        { id:'main_deck', deck:'deck', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the main deck, from the stern to the break of the fo’c’sle at y '+q3(BRK)+': the working deck abaft the house, the side decks past it and the well deck before it: sky. The mast, the boom and its power block, the purse davit and the skiff (level rigging) stand over it and never lift.' } },
        { id:'house', deck:'house', sole:HS.z0, ceil:q3(HS.zt), kind:'hard', soleZ:HS.z0, ceilingZ:q3(HS.zt),
          ceiling:{ kind:'hard', lid:'bridge, top', z:q3(HS.zt), of:'the boat deck (level bridge, role floor): '+q3(HS.zt-HS.z0)+' m clear over the mess. It lifts, with the wheelhouse on it and the wheelhouse top, under cut key house.' } },
        { id:'bridge', deck:'bridge', sole:BR.z0, ceil:q3(BR.zt), kind:'hard', soleZ:BR.z0, ceilingZ:q3(BR.zt),
          ceiling:{ kind:'hard', lid:'top', z:q3(BR.zt), of:'the wheelhouse top (level top): '+q3(BR.zt-BR.z0)+' m clear. It lifts under cut key bridge.' } },
        { id:'below', deck:'below', sole:BW.z0, ceil:q3(BW.zt), kind:'hard', soleZ:BW.z0, ceilingZ:q3(BW.zt),
          ceiling:{ kind:'hard', lid:'house, bridge, top', z:q3(BW.zt), of:'the deck plate: '+q3(BW.zt-BW.z0)+' m clear over the crew’s deck. The house, the wheelhouse and its top lift under cut key below. The room runs '+q3(HYa-BW.y0)+' m further aft than the house, under the working deck.' } },
        { id:'foredeck', deck:'focsle_head', sole:q3(FD_Z0), ceil:null, kind:'open', soleZ:q3(FD_Z0), ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the whaleback: it follows the sheer from '+q3(FD_Z0)+' at the break to '+q3(FD[FD.length-1].z)+' at the stem head. soleZ is its height at the break.' } },
        { id:'top', deck:'wheelhouse_top', sole:ROOFZ, ceil:null, kind:'open', soleZ:ROOFZ, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, note:'the wheelhouse top: the radar, the searchlight, the horn, the dome. Not a standing surface (see _excluded wheelhouse_top)' } },
      ],
      cutaway:{
        ghost:{ deck:[], house:['bridge','top'], bridge:['top'], below:['house','bridge','top'] },
        gate:{ deck:[], house:['bridge','top'], bridge:['top'], below:['house','bridge','top'] },
        shows:{ deck:null, house:'house', bridge:'bridge', below:'below' },
        note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). Under house the wheelhouse, the boat deck it stands on, the stack, the liferaft and the wheelhouse top lift, '+
          'and the mess is drawn in the deckhouse. Under bridge the wheelhouse top lifts. Under below the deckhouse lifts too and the crew’s deck is drawn under it. '+
          'The hull, the main deck and its gear, the fo’c’sle head and the gear aloft (level rigging: the mast, the boom and its power block, the purse davit, the skiff) never lift.',
      },
      door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
      parts:[
        { id:'wheel', group:'room', lv:'bridge', ro:'fit', hub:nlV([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]),
          axis:nlV([0,-Math.cos(r),Math.sin(r)]), rake_deg:W_.rake, radius:W_.rad,
          note:'the wheel stands in the wheelhouse, which is a room: partFaces(\'wheel\') returns its faces from interiorFaces(). It is drawn amidships; there is no steer state.' },
        { id:'skiff', group:'tag', tag:2, state:'skiff', lv:'rigging', ro:'part', length:SKIFF.len, beam:q3(2*SKIFF.hb), depth:SKIFF.dep,
          seat:nlV([0,SKIFF.y0,skiffSeat(0).z0]), pitch_deg:SKIFF.pitch,
          note:'skiff 0..1: under 0.5 the seine skiff rides on the pile, her transom at seat, her bow forward and up by pitch_deg; from 0.5 she is launched and her faces are gone; she takes the net’s end with her, so she is also gone while state net is 0.5 or more '+
            '(the game puts her in the water as her own boat). She settles with the pile: as state net pays out she comes down to the deck.' },
        { id:'net', group:'tag', tag:4, state:'net', lv:'main_deck', ro:'fit', stack:{ y0:NETS.y0, y1:NETS.y1, halfW:NETS.hx, height:NETS.h },
          note:'net 0..1: 0 the seine is stacked on the stern, '+NETS.h+' m high, the cork line down its port shoulder and the purse rings down its starboard one; 1 the pile is down to a tenth and the net’s tail runs over the taffrail to the water' },
        { id:'boom', group:'tag', tag:6, state:'boom', lv:'rigging', ro:'rig', heel:nlV([BOOM.heel.x,BOOM.heel.y,BOOM.heel.z]), axis:[1,0,0], length:BOOM.len,
          loDeg:BOOM.lo, hiDeg:BOOM.hi, rest:BOOM.rest, head:[0,BOOM.rest,1].map(t=>nlPt(boomHead(t))), block:[0,BOOM.rest,1].map(t=>nlPt(blockAt(t))),
          note:'boom 0..1 tops the power-block boom about its heel on the mast, from loDeg to hiDeg above the deck; the topping lift, the pendant, the power block and its hoses follow. head and block are given at 0, at rest and at 1. With no state given the boom stands at rest.' },
        { id:'winch', group:'tag', tag:3, state:'winch', lv:'main_deck', ro:'fit', axis:[1,0,0], at:nlV([0,WINCH.y,WINCH.z]),
          drums:[-1,1].map(s=>nlV([s*WINCH.drumX,WINCH.y,WINCH.z])), note:'winch (degrees) turns the purse winch’s two drums about their athwartships shaft' },
        { id:'hatch', group:'tag', tag:5, state:'hatch', lv:'main_deck', ro:'fit', hinge:nlV([HATCHES[0].x,HATCHES[0].y+HATCHES[0].hl+0.04,DECK+HATCHES[0].h]), maxDeg:HATCHES[0].maxDeg,
          hinges:HATCHES.map(Hh=>nlV([Hh.x,Hh.y+Hh.hl+0.04,DECK+Hh.h])),
          note:'hatch 0..1 lifts the four tank hatches’ lids together, each about its coaming’s forward edge (hinges, in HATCHES order); the dark tank and the brine in it are static, under the lids' },
        { id:'door', group:'doorFaces', lv:'house', ro:'wall', kind:'hinge', maxDeg:DOOR.maxDeg, opensTo:'aft', note:'doorFaces(t): both leaves, the deckhouse door (level house) and the wheelhouse door (level bridge): see door, doors' },
      ],
      states:{ skiff:'0..1 (the seine skiff: aboard on the pile .. launched)', net:'0..1 (the seine: stacked .. paid out)', boom:'0..1 (the power-block boom: lowered .. topped up; rest '+BOOM.rest+')',
        winch:'deg (the purse winch’s drums)', hatch:'0..1 (the four tank hatches’ lids)', doorOpen:'0..1 (render option; the leaves are doorFaces(t))' },
    };
  }

  // ---- the walk (hull-walk@1) ---------------------------------------------------------------------------------
  function walk(){
    const R=NL_WALK.radius, G=geometry(), areas=[];
    const half=(y)=>dwY(y)-0.23-R;                         // the deck's edge for the walker's centre: clear of the bulwark stanchions' knees
    const sidePoly=(inner, y0, y1, n, outer)=>{ const P=[[q3(inner(y0)),q3(y0)]];
      for(let i=0;i<=n;i++){ const y=y0+(y1-y0)*i/n; P.push([q3(outer(y)),q3(y)]); }
      P.push([q3(inner(y1)),q3(y1)]); return P; };
    const mirror=(poly)=>poly.map(p=>[-p[0],p[1]]).reverse();
    // -- the working deck: from the pile's forward face to the house's aft wall --
    const yPf=q3(NETS.y1+R+0.05), yS=q3(yOf(U0)+0.30+R), yAd=q3(HYa-R-0.08);   // the pile's forward face; the taffrail; the house
    const Wn=WINCH, pumpXo=dwY(PUMP.y)-0.28, pumpXi=pumpXo-PUMP.in, davX=dwY(DAVIT.y)-DAVIT.in;
    const rowHole=(y)=>nlGrow(-(0.95+0.70+0.06), y-0.68-0.06, 0.95+0.70+0.06, y+0.68+0.06, R);
    const toteX=TOTES.x, coil=COIL;
    areas.push({ id:'work_deck', cut:'deck', z:DECK, poly:nlSimplify(nlSide(half, yS, yAd, 14)),
      holes:[ nlGrow(-NETS.hx,NETS.y0,NETS.hx,NETS.y1,R),
              nlGrow(-(Wn.drumX+Wn.drumHx+0.42),Wn.y-Wn.hy,Wn.drumX+Wn.drumHx+0.42,Wn.y+Wn.hy,R),
              nlGrow(-0.26,MAST.y-0.26,0.26,MAST.y+0.26,R),
              rowHole(HATCHES[0].y), rowHole(HATCHES[2].y),
              nlGrow(pumpXi-1.05,PUMP.y-PUMP.hy,pumpXo,PUMP.y+PUMP.hy,R),
              nlGrow(coil.x-coil.r,coil.y-coil.r,coil.x+coil.r,coil.y+coil.r,R),
              nlGrow(davX-0.75,DAVIT.y-DAVIT.hy-0.15,davX+0.15,DAVIT.y+DAVIT.hy+0.15,R),
              nlGrow(toteX-0.31,TOTES.y0-0.38,toteX+0.31,TOTES.y1+0.38,R) ],
      note:'the working deck from the taffrail to the house: a walkway either side of the seine’s pile and a strip across the stern abaft it (the pile is a hole), then the mast and the purse winch abaft the house, the purse davit at the starboard rail, the four tank hatches (a hole for each pair), '+
        'the fish pump with its dewatering box and chute to starboard, the suction hose’s coil abaft it, the totes at the port bulwark. The holes are those, grown by the walker’s radius.' });
    // -- the side decks past the house: BOTH sides --
    { const inner=()=>HXl+0.08+R, yA=HYa-0.40, yB=HYf+0.60, P=nlSimplify(sidePoly(inner, yA, yB, 12, half));
      areas.push({ id:'house_alley_star', cut:'deck', z:DECK, poly:P, holes:[], note:'the starboard side deck, between the house and the bulwark: '+q3(dwY(HYa)-HXl)+' m wide at the house’s aft wall, '+q3(dwY(HYf)-HXl)+' m at its front' });
      areas.push({ id:'house_alley_port', cut:'deck', z:DECK, poly:mirror(P), holes:[], note:'the port side deck, the same' }); }
    // -- the well deck, between the house's front and the break --
    const yT0=q3(HYf+R+0.08), yT1=q3(BRK-R-0.03), stairY=ST_FD.y0+0.02;
    const outerP=(y)=> y>stairY ? Math.min(half(y), ST_FD.xa-R) : half(y);                       // inboard of the fo'c'sle stair, to port
    { const ys=[]; for(let i=0;i<=8;i++) ys.push(yT0+(yT1-yT0)*i/8);
      ys.push(stairY-0.001, stairY+0.001); ys.sort((a,b)=>a-b);
      const Rr=[], Ll=[]; for(const y of ys){ Rr.push([q3(half(y)),q3(y)]); Ll.unshift([q3(-outerP(y)),q3(y)]); }
      areas.push({ id:'well_deck', cut:'deck', z:DECK, poly:nlSimplify(Rr.concat(Ll)), holes:[],
        note:'the well deck between the house’s front and the break of the fo’c’sle; to port its edge steps inboard of the fo’c’sle stair' }); }
    // -- the stair up the port side to the fo'c'sle head --
    { const A=ST_FD, ramp={ axis:'y', a0:A.y0, a1:q3(BRK), z0:DECK, z1:q3(FD_Z0) };
      areas.push({ id:'fore_stair_port', cut:'deck', kind:'stair', ramp, zMid:q3((DECK+FD_Z0)/2), cutHi:'deck', cutLo:'deck',
        poly:nlRect(-(A.xb-R), A.y0-0.05, -(A.xa+R), BRK+R+0.03), holes:[],
        note:'six treads up the port side of the deck to the fo’c’sle head at the break: the ramp carries the walker' }); }
    // -- the fo'c'sle head: the whaleback follows the sheer, so it is ramps fore and aft --
    let yFdEnd=BRK+R; for(let y=BRK+R; y<L/2+RAKE; y+=0.01){ if(fdAt(y).half-0.34<0.30) break; yFdEnd=y; }
    const fd=nlSurfaceAreas('focsle_deck', 'deck', (x,y)=>fdAt(y).z, (y)=>fdAt(y).half-0.34, BRK+R, yFdEnd, 0.02);
    { const hs=[ nlGrow(-0.76,WINDLASS_Y-0.36,0.76,WINDLASS_Y+0.36,R), nlGrow(-0.55,WINDLASS_Y+0.36,0.55,12.10,R),
        nlGrow(BOWBOLL.x-0.13,BOWBOLL.y-0.28,BOWBOLL.x+0.13,BOWBOLL.y+0.28,R), mirror(nlGrow(BOWBOLL.x-0.13,BOWBOLL.y-0.28,BOWBOLL.x+0.13,BOWBOLL.y+0.28,R)) ];
      for(const a of fd.areas){ let ya=Infinity, yb=-Infinity; for(const p of a.poly){ ya=Math.min(ya,p[1]); yb=Math.max(yb,p[1]); }
        a.holes=hs.filter(h=>Math.min.apply(null,h.map(p=>p[1]))<yb && Math.max.apply(null,h.map(p=>p[1]))>ya).map(h=>h.map(p=>p.slice()));
        a.note='the fo’c’sle head inside its rails; holes: the windlass and its cables, the bow bollards'; areas.push(a); } }
    // -- the deckhouse: the door, the mess and galley, the two stairs --
    areas.push({ id:'house_doorway', cut:'deck', z:DECK, poly:nlRect(DOOR.x0+R, HYa-R-0.12, DOOR.x1-R, HS.y0+R+0.02), holes:[], door:'house_door',
      note:'through the deckhouse door: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[0].clearAt+' (interact house_door). Over a '+q3(DOOR.z0-DOOR.sillZ)+' m coaming.' });
    const hx=q3(HS.x-R), hy0=q3(HS.y0+R), U=ST_UP, Dn=ST_DN;
    { const xw=q3(-HS.x+0.20+R), xe=q3(MESS.bench.x0-R), yb=q3(MESS.bench.y1+R), xs=q3(Dn.x0-0.05-R), yh=q3(Dn.y1+R), yg=q3(GALLEY.y-R), xu=q3(U.x1+R), yu=q3(U.y0-R);
      areas.push({ id:'house_sole', cut:'house', z:HS.z0, headroom:q3(HS.zt-HS.z0),
        poly:[[xw,hy0],[xe,hy0],[xe,yb],[xs,yb],[xs,yh],[hx,yh],[hx,yg],[xu,yg],[xu,yu],[xw,yu]], holes:[],
        note:'the mess and galley: in at the door to port, the oilskin rack on the port wall, the mess table with its settee and bench to starboard, then forward between the two stairs to the galley across the forward wall. '+
          'The stair up to the wheelhouse starts to port; the head of the stair down to the crew’s deck is to starboard, at the well’s forward end.' }); }
    areas.push({ id:'stair_bridge', cut:'house', kind:'stair', ramp:{ axis:'y', a0:U.y0, a1:U.y1, z0:HS.z0, z1:BR.z0 }, zMid:q3((HS.z0+BR.z0)/2), cutHi:'bridge', cutLo:'house',
      poly:nlRect(U.x0+R, U.y0-0.30, U.x1-R, U.y1+0.05), holes:[], note:'thirteen treads up to the wheelhouse, to port, climbing forward: the ramp carries the walker; the cut changes at zMid' });
    areas.push({ id:'stair_below', cut:'house', kind:'stair', ramp:{ axis:'y', a0:Dn.y0, a1:Dn.y1, z0:BW.z0, z1:HS.z0 }, zMid:q3((HS.z0+BW.z0)/2), cutHi:'house', cutLo:'below',
      poly:nlRect(Dn.x0+R, Dn.y0-0.30, Dn.x1-R, Dn.y1+0.30), holes:[], note:'ten treads down to the crew’s deck, to starboard: its head is forward in the mess, its foot aft below; steep, a ship’s stair; the cut changes at zMid' });
    // -- the wheelhouse and the boat deck behind it --
    const bx=q3(BR.x-R), by0=q3(BR.y0+R), ch=nlGrow(HELM.x-0.25,HELM.y-0.30,HELM.x+0.25,HELM.y+0.20,R);
    { const xw=q3(U.x1+R), yc=q3(CONSOLE_Y-R), xc=q3(CHART.x0-R);
      areas.push({ id:'wheelhouse', cut:'bridge', z:BR.z0, headroom:q3(BR.zt-BR.z0),
        poly:[[xw,by0],[bx,by0],[bx,q3(CHART.y0-R)],[xc,q3(CHART.y0-R)],[xc,ch[0][1]],[ch[0][0],ch[0][1]],[ch[0][0],yc],[-bx,yc],[-bx,q3(U.y1)],[xw,q3(U.y1)]], holes:[],
        note:'the wheelhouse: abaft the helm chair and the chart table, then forward between the chair and the stair well’s rail to the console; the stair’s head is at its port forward end' }); }
    areas.push({ id:'wheelhouse_doorway', cut:'deck', z:WZ0, poly:nlRect(WDOOR.x0+R, WYa-R-0.12, WDOOR.x1-R, BR.y0+R+0.02), holes:[], door:'wheelhouse_door',
      note:'through the wheelhouse door onto the boat deck: a wall while the leaf is shut, passable from doorOpen '+DOOR_SPECS[1].clearAt+' (interact wheelhouse_door)' });
    { const x=q3(HXl+0.05-R), ya=q3(HYa-0.03+R), yb=q3(WYa-R-0.03), fx=q3(-0.95+0.28+R);
      areas.push({ id:'boat_deck', cut:'deck', z:WZ0, poly:nlRect(fx, ya, x, yb), holes:[],
        note:'the boat deck abaft the wheelhouse, to starboard of the stack, inside its rails. Reached by the wheelhouse door.' }); }
    // -- the crew's deck: the aisle between the berths, the lobby at the stair's foot, the head --
    { const xa=q3(-BERTHS[0].x1-R), yl=q3(BERTHS[6].y1+0.04+R), xo=q3(BW.x-R), ys=q3(Dn.y0-R), xs=q3(Dn.x0-0.04-R), ya=q3(BW.y0+R), yb=q3(BW.y1-R-0.02);
      areas.push({ id:'below_sole', cut:'below', z:BW.z0, headroom:q3(BW.zt-BW.z0),
        poly:[[-xa,ya],[xa,ya],[xa,yl],[xo,yl],[xo,ys],[xs,ys],[xs,yb],[-xa,yb]], holes:[],
        note:'the crew’s deck: the aisle between the berths’ ends (four to port, three to starboard), the lobby at the stair’s foot with the dry stores’ doors, then forward past the head’s door to the bookshelf. '+q3(BW.zt-BW.z0)+' m under the deck plate.' });
      const Hd=HEAD, x0=q3(Hd.shower.x1+R), x1=q3(Hd.x1-0.04-R), y0=q3(Hd.y0+R), y1=q3(Hd.basin.y-0.20-R-0.01), d0=q3(Hd.doorY0+R), d1=q3(Hd.doorY1-R);
      areas.push({ id:'head_sole', cut:'below', z:BW.z0, headroom:q3(BW.zt-BW.z0),
        poly:[[x0,y0],[x1,y0],[x1,d0],[-0.15,d0],[-0.15,d1],[x1,d1],[x1,y1],[x0,y1]], holes:[],
        note:'the head, through its doorway in the inboard partition (no leaf: an open doorway, '+q3(Hd.doorY1-Hd.doorY0)+' m): the shower aft, the washer-dryer and the toilet on the ship’s side, the basin forward' }); }
    const aAt=(id)=>areas.find(a=>a.id===id);
    const spawnAt=[-2.30, q3(yPf+0.12)];
    const fdPiece=(x,y)=>fd.areas.find(a=>nlPip([x,y],a.poly) && !a.holes.some(h=>nlPip([x,y],h)));
    const wl=[0,q3(WINDLASS_Y-0.36-R-0.20)], wlA=fdPiece(wl[0],wl[1]);
    const hatchX=q3(0.95+0.70+0.06+R+0.14);

    const berths=BERTHS.map(B=>({ id:B.id, interact:B.id, kind:'midberth', topZ:q3(B.top), head:B.head, deckheadZ:q3(BW.zt),
      poly:nlRect(B.x0+0.03, B.y0+0.03, B.x1-0.03, B.y1-0.03) }));
    const blk=blockAt(BOOM.rest), HdI=HEAD, zh=BW.z0, hxr=q3(HdI.shower.x1+R+0.02);
    const interact=[
      { id:'helm', action:'helm', label:'Helm', prompt:'Take the wheel', at:nlPt(HELM), reach:{ x:-0.30, y:q3(HELM.y), z:BR.z0 }, area:'wheelhouse',
        note:'seated in the helm chair: anchors.helm is the seat, anchors.wheel the hub, anchors.pilot the feet' },
      { id:'house_door', action:'open_close', label:'Deckhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[0].clearAt,
        at:nlPt({ x:(DOOR.x0+DOOR.x1)/2, y:HYa, z:(DOOR.z0+DOOR.z1)/2 }), reach:{ x:q3((DOOR.x0+DOOR.x1)/2), y:q3(HYa-R-0.20), z:DECK }, area:'work_deck' },
      { id:'wheelhouse_door', action:'open_close', label:'Wheelhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:DOOR_SPECS[1].clearAt,
        at:nlPt({ x:(WDOOR.x0+WDOOR.x1)/2, y:WYa, z:(WDOOR.z0+WDOOR.z1)/2 }), reach:{ x:q3((WDOOR.x0+WDOOR.x1)/2), y:q3(BR.y0+R+0.20), z:BR.z0 }, area:'wheelhouse' },
    ].concat(BERTHS.map(B=>({ id:B.id, action:'sleep', label:'Berth', prompt:'Turn in', at:{ x:q3((B.x0+B.x1)/2), y:q3((B.y0+B.y1)/2), z:q3(B.top) },
        reach:{ x:q3(B.side<0 ? B.x1+R : B.x0-R), y:q3((B.y0+B.y1)/2+B.side*0.18), z:BW.z0 }, area:'below_sole',
        note:'each facing pair of reach points is staggered along the aisle (port 0.18 aft of its berth\u2019s middle, starboard 0.18 forward), so no two are under 0.45 m apart' })), [
      { id:'purse_winch', action:'haul', label:'Purse winch', prompt:'Purse · slack away', state:'winch', at:nlPt({ x:0, y:WINCH.y, z:WINCH.z }), reach:{ x:q3(-(WINCH.hx+R+0.28)), y:q3(WINCH.y), z:DECK }, area:'work_deck',
        note:'the brake levers are at the winch’s port end: the winchman stands at that end, facing inboard, the purse lines leading out to the davit on his right' },
      { id:'purse_davit', action:'haul', label:'Purse davit', prompt:'Take the rings aboard', state:'winch', at:nlPt({ x:railAt(DAVIT.y).x+DAVIT.out, y:DAVIT.y, z:DAVIT.zt-0.34 }), reach:{ x:q3(davX-0.75-R-0.12), y:DAVIT.y, z:DECK }, area:'work_deck',
        note:'the rings come up to the davit’s two blocks at the starboard rail; the ring hand stands inboard of its strut' },
      { id:'seine', action:'shoot_haul', label:'Seine net', prompt:'Let go · dry up the net', state:'net', at:nlPt({ x:0, y:NETS.y1-0.6, z:DECK+NETS.h*0.8 }), reach:{ x:0, y:q3(yPf+0.10), z:DECK }, area:'work_deck',
        note:'from the deck at the pile’s forward face, under the power block: the stackers’ place' },
      { id:'power_block', action:'use', label:'Power block', prompt:'Top · lower the boom', state:'boom', at:nlPt(blk), reach:{ x:-1.20, y:q3(yPf+0.10), z:DECK }, area:'work_deck',
        note:'the boom’s and the block’s hydraulic controls: worked from the deck to port of the pile’s face' },
      { id:'skiff', action:'use', label:'Seine skiff', prompt:'Let the skiff go · take her aboard', state:'skiff', at:nlPt({ x:0, y:SKIFF.y0+SKIFF.len*0.5, z:skiffSeat(0).z0+SKIFF.dep }), reach:{ x:1.20, y:q3(yPf+0.10), z:DECK }, area:'work_deck',
        note:'the skiff’s pelican hook is let go from the deck at the pile’s face; she slides off the stern with the net’s end (anchors.skiff.launch is where she takes the water)' },
      { id:'fish_pump', action:'use', label:'Fish pump', prompt:'Pump the fish aboard', at:nlPt({ x:pumpXo-0.36, y:PUMP.y, z:DECK+0.72 }), reach:{ x:q3(pumpXo-0.55), y:q3(PUMP.y+PUMP.hy+R+0.10), z:DECK }, area:'work_deck',
        note:'the pump’s valve chest is on its forward side; the fish run from the dewatering box down the chute to the open tank hatches' },
    ], HATCHES.map(Hh=>({ id:Hh.id, action:'open_close', label:'Seawater tank hatch', prompt:'Open · shut the tank hatches', state:'hatch', at:nlPt({ x:Hh.x, y:Hh.y, z:DECK+Hh.h }),
        reach:(Hh.y<-4 ? { x:Hh.x, y:q3(Hh.y-Hh.hl-0.42), z:DECK } : { x:Hh.x<0?-hatchX:hatchX, y:Hh.y, z:DECK }), area:'work_deck', note:'one state lifts all four lids; the tanks are not walked (see _excluded rsw_tanks)' })), [
      { id:'galley', action:'cook', label:'Galley range', prompt:'Put the kettle on', at:{ x:-0.03, y:q3(GALLEY.y+0.26), z:q3(HS.z0+0.90) }, reach:{ x:-0.03, y:q3(GALLEY.y-R-0.08), z:HS.z0 }, area:'house_sole' },
      { id:'galley_sink', action:'wash_dishes', label:'Galley sink', prompt:'Wash up', at:{ x:-1.07, y:q3(GALLEY.y+0.28), z:q3(HS.z0+0.93) }, reach:{ x:-0.45, y:q3(GALLEY.y-R-0.08), z:HS.z0 }, area:'house_sole',
        note:'the sink is in the counter to port of the range, over the head of the wheelhouse stair’s flight: it is reached across the counter’s end' },
      { id:'fridge', action:'storage', label:'Fridge', prompt:'Open the fridge', store:'fridge', at:{ x:q3((GALLEY.fridge.x0+GALLEY.fridge.x1)/2), y:q3(GALLEY.y-0.06), z:q3(HS.z0+1.0) }, reach:{ x:q3((GALLEY.fridge.x0+GALLEY.fridge.x1)/2-0.10), y:q3(GALLEY.y-R-0.08), z:HS.z0 }, area:'house_sole' },
      { id:'pantry', action:'storage', label:'Pantry locker', prompt:'Open the pantry', store:'pantry_locker', at:{ x:q3((GALLEY.pantry.x0+GALLEY.pantry.x1)/2), y:GALLEY.y, z:q3(HS.z0+0.5) }, reach:{ x:q3((GALLEY.pantry.x0+GALLEY.pantry.x1)/2), y:q3(GALLEY.y-R-0.08), z:HS.z0 }, area:'house_sole' },
      { id:'mess_table', action:'use', label:'Mess table', prompt:'Sit in', at:{ x:q3((MESS.table.x0+MESS.table.x1)/2), y:q3((MESS.table.y0+MESS.table.y1)/2), z:q3(HS.z0+0.76) }, reach:{ x:q3(MESS.bench.x0-R-0.02), y:q3((MESS.table.y0+MESS.table.y1)/2), z:HS.z0 }, area:'house_sole', waitsOn:['sit'],
        note:'seven places: anchors.seats' },
      { id:'chart_table', action:'use', label:'Chart table', prompt:'Read the chart', at:{ x:1.22, y:q3((CHART.y0+CHART.y1)/2), z:q3(BR.z0+0.95) }, reach:{ x:q3(CHART.x0-R-0.05), y:q3((CHART.y0+CHART.y1)/2), z:BR.z0 }, area:'wheelhouse' },
      { id:'sounder', action:'use', label:'Sounder', prompt:'Read the sounder', at:{ x:-0.35, y:q3(CONSOLE_Y+0.20), z:q3(BR.z0+1.08) }, reach:{ x:-0.35, y:q3(CONSOLE_Y-R-0.03), z:BR.z0 }, area:'wheelhouse',
        note:'the sounder and the sonar on the console: where the school is found' },
      { id:'windlass', action:'anchor', label:'Windlass', prompt:'Let go · weigh', at:nlPt({ x:0, y:WINDLASS_Y, z:fdAt(WINDLASS_Y).z+0.40 }), reach:{ x:wl[0], y:wl[1], z:wlA ? q3(nlAreaZ(wlA,wl[0],wl[1])) : q3(fdAt(wl[1]).z) }, area:wlA ? wlA.id : null },
      { id:'dry_stores', action:'storage', label:'Dry stores', prompt:'Open the stores', store:'dry_stores', at:{ x:q3((STORES.x0+STORES.x1)/2), y:STORES.y0, z:q3(zh+1.0) }, reach:{ x:q3((STORES.x0+STORES.x1)/2), y:q3(Dn.y0-R-0.07), z:zh }, area:'below_sole' },
      { id:'toilet', action:'toilet', label:'Toilet', prompt:'Use the head', at:{ x:HdI.toilet.x, y:q3(HdI.toilet.y-0.08), z:q3(zh+0.42) }, reach:{ x:hxr, y:q3(HdI.toilet.y-0.25), z:zh }, area:'head_sole' },
      { id:'basin', action:'wash', label:'Basin', prompt:'Wash', station:'sink', at:{ x:HdI.basin.x, y:HdI.basin.y, z:q3(zh+0.86) }, reach:{ x:HdI.basin.x, y:q3(HdI.basin.y-0.20-R-0.03), z:zh }, area:'head_sole',
        note:'action wash with station sink is provisional: no wash-station anchor shape is on main yet (RIG-EDIT-LISTS §2.4)' },
      { id:'shower', action:'wash', label:'Shower', prompt:'Shower', station:'shower', at:{ x:q3((HdI.shower.x0+HdI.shower.x1)/2), y:q3((HdI.shower.y0+HdI.shower.y1)/2), z:q3(zh+0.10) }, reach:{ x:hxr, y:q3((HdI.shower.y0+HdI.shower.y1)/2+0.05), z:zh }, area:'head_sole',
        note:'provisional, as basin' },
      { id:'washer_dryer', action:'use', label:'Washer-dryer', prompt:'Do the laundry', at:{ x:HdI.washer.x1, y:q3((HdI.washer.y0+HdI.washer.y1)/2), z:q3(zh+0.44) }, reach:{ x:hxr, y:q3((HdI.washer.y0+HdI.washer.y1)/2), z:zh }, area:'head_sole',
        note:'no consumer yet (RIG-EDIT-LISTS §2.4): drawn so the rig is not reopened' },
    ]);
    const qx=dwY(QUARTER.y)-0.27;
    const cleats=[
      { id:'bow_1', type:'samson_post', pos:nlV([SAMSON.x,SAMSON.y,SAMSON.z+0.06]) },
      { id:'bow_port', type:'bollard', pos:nlV([-BOWBOLL.x,BOWBOLL.y,fdAt(BOWBOLL.y).z+0.38]) }, { id:'bow_star', type:'bollard', pos:nlV([BOWBOLL.x,BOWBOLL.y,fdAt(BOWBOLL.y).z+0.38]) },
      { id:'quarter_port', type:'bollard', pos:nlV([-qx,QUARTER.y,DECK+0.40]) }, { id:'quarter_star', type:'bollard', pos:nlV([qx,QUARTER.y,DECK+0.40]) },
    ];
    const dav=railAt(DAVIT.y);
    const _excluded=[
      { id:'wheelhouse_top', of:'area', z:ROOFZ, reason:'the wheelhouse top: the radar, the searchlight, the horn, the dome and the aerial; no way up, not a standing surface.' },
      { id:'net_stow', of:'area', z:DECK, reason:'the deck under the seine’s pile, y '+NETS.y0+' .. '+NETS.y1+', '+NETS.hx+' m either side of the centreline: '+NETS.h+' m of net, the skiff on it. A hole in work_deck whether the net is aboard or paid out (the walk does not change with state net); the walkways beside it and the strip abaft it are walked.' },
      { id:'skiff_sole', of:'area', reason:'the seine skiff’s sole: she is a part of this hull while aboard (partFaces(\'skiff\')), not a deck; nobody stands in her on the pile.' },
      { id:'lookout', of:'area', reason:'the lookout platform on the mast at '+MAST.plat+' m: drawn with its rail and searchlight; no climb to it is walked (it waits on a ladder clip).', waitsOn:['ladderOn'] },
      { id:'house_ladder', of:'climb', kind:'ladder', reason:'the ladder up the house’s aft wall to the boat deck, to starboard of the mast (x 0.92 .. 1.36): drawn, not walked; the boat deck is reached through the wheelhouse.', waitsOn:['ladderOn'] },
      { id:'boat_deck_port', of:'area', z:WZ0, reason:'the boat deck to port of the stack: the stack’s casing and the liferaft’s cradle fill it.' },
      { id:'boat_deck_wings', of:'area', z:WZ0, reason:'the boat deck beside the wheelhouse: '+q3(HXl+0.10-HXw)+' m, under the sidelights’ screens.' },
      { id:'focsle_stair_pocket', of:'area', z:DECK, reason:'the deck outboard of the fo’c’sle stair, to port forward of y '+ST_FD.y0+': under the stair’s treads and behind its stringer.' },
      { id:'rsw_tanks', of:'room', reason:'the refrigerated seawater tanks under the working deck (four hatches at y '+HATCHES[0].y+' and y '+HATCHES[2].y+'): drawn as a dark well with brine in it under each lid; no room.' },
      { id:'engine_room', of:'room', reason:'the engine room, under the working deck abaft the tanks: not drawn.' },
      { id:'focsle_store', of:'room', reason:'the fo’c’sle store under the whaleback, behind the door in the bulkhead at the break: not drawn.' },
      { id:'seat_helm', of:'seat', at:nlPt(HELM), reason:'the helm chair: taken by the helm interact (drive).' },
      { id:'mess_seats', of:'seat', at:{ x:MESS.seats[1][0], y:MESS.seats[1][1], z:q3(HS.z0+0.45) }, waitsOn:['sit'], reason:'the mess’s seven places (anchors.seats): the settee outboard and aft of the table, the bench inboard. Sitting waits on a sit clip.' },
      { id:'washboards', of:'washboards', reason:'none: she has steel bulwarks to the rail all round the deck and a side deck either side of the house wide enough to walk (areas house_alley_port / _star); nobody walks her rail.' },
      { id:'working_gear', of:'cleat', reason:'the purse davit, the winch’s warping heads and the skiff’s tow post are working gear, not tie-offs: mooring lines go to the samson post, the bow bollards and the quarter bollards (cleats[]).' },
    ];
    const spawn=aAt('work_deck');
    return {
      schema:'hidden-harbours/hull-walk@1', rig:RIG_FILE, exportSymbol:EXPORT_SYMBOL, hull:HULL_ID, label:HULL_LABEL,
      kind:'ship', units:'metres', frame:NL_FRAME, loa_m:L, beam_m:BEAM, DWL, cockpitZ:DECK,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] },
      tags:{ lv:Object.assign({}, LV), ro:Object.assign({}, RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:NL_WALK.stepTol, rule:NL_RULE, spawn:{ x:spawnAt[0], y:spawnAt[1], area:spawn?spawn.id:null, note:'on the working deck to port, at the pile’s forward face' }, areas },
      house:Object.assign({ door:DOOR_SPECS[0], doors:DOOR_SPECS.slice(),
        rooms:[ { level:'house', name:'the mess and the galley', soleZ:HS.z0, ceilingZ:q3(HS.zt) }, { level:'bridge', name:'the wheelhouse', soleZ:BR.z0, ceilingZ:q3(BR.zt) },
                { level:'below', name:'the crew’s deck: seven berths, the head, the dry stores', soleZ:BW.z0, ceilingZ:q3(BW.zt) } ], fitCheck:'qa.fitCheck' }, nlHouseDecks(G.levels)),
      anchors:{ helm:nlPt(HELM), wheel:nlPt(WHEEL_HUB), pilot:nlPt(PILOT), berths,
        nav:{ port:nlPt(NAV.port), star:nlPt(NAV.star), stern:nlPt(NAV.stern), mast:nlPt(NAV.mast) },
        searchlights:SEARCH.map(s=>Object.assign({ id:s.id }, nlPt(s))), workLights:WORKLIGHTS.map(s=>Object.assign({ id:s.id, aims:'aft, down over the working deck' }, nlPt(s))),
        mast:{ x:0, y:MAST.y, z0:DECK, z1:MAST.top, lookoutZ:MAST.plat, crosstreeZ:MAST.xtree },
        boom:{ heel:nlPt(BOOM.heel), head:nlPt(boomHead(BOOM.rest)), length:BOOM.len, loDeg:BOOM.lo, hiDeg:BOOM.hi, rest:BOOM.rest },
        powerBlock:Object.assign({ radius:PBLOCK.r }, nlPt(blk)),
        purseWinch:[-1,1].map(s=>({ side:s<0?'port':'starboard', x:s*WINCH.drumX, y:WINCH.y, z:q3(WINCH.z) })),
        purseDavit:{ side:'starboard', foot:{ x:q3(davX), y:DAVIT.y, z:DECK }, blocks:[-1,1].map(s=>({ x:q3(dav.x+DAVIT.out), y:q3(DAVIT.y+s*DAVIT.hy*0.75), z:q3(DAVIT.zt-0.34) })),
          rail:{ x:q3(dav.x), y:DAVIT.y, z:q3(dav.z) }, note:'the purse rings come aboard over the starboard rail at rail, hauled to the two blocks' },
        fishPump:{ side:'starboard', pump:{ x:q3(pumpXo-0.36), y:PUMP.y, z:q3(DECK+0.42) }, box:{ x:q3((pumpXo+pumpXi)/2), y:PUMP.y, z:q3(DECK+1.49) }, chuteFoot:{ x:q3(pumpXi-1.05), y:PUMP.y, z:q3(DECK+0.50) },
          overRail:{ x:q3(railAt(PUMP.y).x), y:PUMP.y, z:q3(railAt(PUMP.y).z) }, hoseCoil:{ x:q3(COIL.x), y:q3(COIL.y), z:DECK } },
        tankHatches:HATCHES.map(Hh=>({ id:Hh.id, x:Hh.x, y:Hh.y, z:q3(DECK+Hh.h), halfW:Hh.hw, halfL:Hh.hl, hinge:nlV([Hh.x,Hh.y+Hh.hl+0.04,DECK+Hh.h]) })),
        netStack:{ y0:NETS.y0, y1:NETS.y1, halfW:NETS.hx, z:DECK, height:NETS.h, corkLine:'port', purseRings:'starboard', over:{ x:0, y:-L/2, z:q3(sheerU(0)) } },
        skiff:{ seat:nlPt({ x:0, y:SKIFF.y0, z:skiffSeat(0).z0 }), bow:'forward', length:SKIFF.len, beam:q3(2*SKIFF.hb), launch:{ x:0, y:q3(-L/2-SKIFF.len*0.75), z:DWL },
          note:'launch is where she takes the water astern, bow to the ship: a later drivable skiff starts there' },
        seats:MESS.seats.map((p,i)=>({ id:'mess_seat_'+(i+1), x:p[0], y:p[1], z:q3(HS.z0+0.45) })),
        table:{ x:q3((MESS.table.x0+MESS.table.x1)/2), y:q3((MESS.table.y0+MESS.table.y1)/2), z:q3(HS.z0+0.76), halfW:q3((MESS.table.x1-MESS.table.x0)/2), halfL:q3((MESS.table.y1-MESS.table.y0)/2) },
        microwave:{ x:-1.57, y:q3(HS.y1-0.34), z:q3(HS.z0+1.36) }, rodRack:{ x:0, y:q3(BR.y0+0.9), z:q3(BR.zt-0.10), note:'a place on the wheelhouse deckhead for a rod rack; not drawn (no consumer on main)' },
        windlass:nlPt({ x:0, y:WINDLASS_Y, z:fdAt(WINDLASS_Y).z+0.40 }),
        crew:[ { id:'skipper', at:'helm' }, { id:'skiff_man', at:'skiff' }, { id:'winchman', at:'purse_winch' }, { id:'ring_hand', at:'purse_davit' },
               { id:'cork_stacker', at:'power_block' }, { id:'web_stacker', at:'seine' }, { id:'pump_hand', at:'fish_pump' } ] },
      interact, cleats, washboards:[], _excluded,
      rock:{ frames:ROCK.frames, rollA:ROCK.rollA, pitchA:ROCK.pitchA, heaveA:ROCK.heaveA, period:ROCK.period },
      qa:{ fitCheck:fitCheck(), surfaceFit:{ foredeck:fd.worst, tol:0.02 } },
    };
  }

  // ---- the house block the lamp join reads: the same shape as the side dragger's, this rig's numbers -----------
  const HOUSE = {
    kind:'ship', soleZ:DECK, door:DOOR,
    decks:{
      house:{ soleZ:DECK, ceilZ:HZ1l, hx:HXl, hxAt:()=>HXl, y0:HYa, y1:HYf, portholes:{ ys:HPORT_Y.slice(), z0:HPORT_Z-HPORT_R, z1:HPORT_Z+HPORT_R }, aftPorts:{ xs:[], z0:HPORT_Z-HPORT_R, z1:HPORT_Z+HPORT_R } },
      bridge:{ soleZ:WZ0, ceilZ:WZ1, hx:HXw, hxAt:xwz, y0:WYa, front:{ yBot:FYb, yTop:FYt },
               frontGlass:{ z0:GZ0, z1:GZ1, panes:W_FRONT.map(p=>p.slice()) },
               sideGlass:{ z0:GZ0, z1:GZ1, runs:W_SIDE.map(p=>p.slice()) },
               aftGlass:{ z0:GZ0, z1:GZ1, panes:W_AFT.map(p=>p.slice()) } },
      below:{ soleZ:BL.sole, ceilZ:BL.ceil, y0:BL.y0, y1:BL.y1 },
    },
  };
  function faces(){ return F; }                           // the static tagged mesh; the leaves are doorFaces(t)

  const HULL_OBJ={ id:HULL_ID, label:HULL_LABEL, kind:'ship', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEY, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV },
    schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, DWL, cockpitZ:DECK, loa:L,
    // the lamp join reads the hull's own scope: where her nav lamps are drawn, the house they light, and her stem station
    DIRS:8, navMounts, HOUSE, station };
  const HULLS={}; HULLS[HULL_ID]=HULL_OBJ;
  function byId(id){ return HULLS[id]||null; }

  root[EXPORT_SYMBOL] = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT,
    order:['N','NE','E','SE','S','SW','W','NW'],
    HULL, BOOT, CREAM, DECKF, WOOD, GLAS, BUFF, NET, STEEL, IRON, SAFE, KEY,
    render, renderCut, renderSkiff, renderWinch, renderNet, renderHatch, renderBoom,
    allFaces:(o)=>{ const s=stateOf(o||{}); return assemble(s).F.concat(doorFaces(s.door)); },
    ROCK, rock:rockMotion, helmSeat, HELM, navMounts, NAV, doorMount, DOOR, WDOOR, HOUSE, geometry, faces, doorFaces, LEVEL_IDS:LV,
    WHEEL_GEO, WHEEL_HUB, PILOT,
    loft:{ station, skin, dfrac, bowRake, halfAtZ, sheerZ, L, TH, DECK, SOLE_U, NSEG,
           house:HOUSE, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } },
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, SLOTS,
    PAINTS:Object.keys(SCHEMES).map((id)=>({ id, name:SCHEMES[id].name })),
    WEAR:wearModel(palette({}).mats, SEINER_WEAR), wearFaces:()=>WF, wearMats:(scheme, wear)=>wearMatsFor(scheme, wear||{}),
    // the hull layout (ADR 0048 §8 A): one hull, through byId; the same names for the default hull
    byId, HULLS, hullIds:Object.keys(HULLS), defaultHull:HULL_ID, id:HULL_ID, label:HULL_LABEL, LV, RO, GHOST_ROLES, kind:'ship',
    faceList, partFaces, interiorFaces, matsFor, walk, fitCheck, DWL, cockpitZ:DECK, loa:L,
    GAIN, BIAS, LN, BAYER, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV } };
})(typeof window !== 'undefined' ? window : globalThis);
