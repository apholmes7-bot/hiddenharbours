/* Parametric ISO oyster tonging skiff, on the hull layout (docs/art/hull-layout-spec.md): one rig for the hull,
   her gear and the walk.
   An island oyster tonging skiff, 5.5 m x 2.0 m: a flat-bottomed, wall-sided plank skiff with a flat sheer
   and a wide flat floor, her full beam carried from the transom to well forward of amidships, then closed in
   a blunt, wide V to a flat stem two-thirds of a metre across. She is worked standing on her bottom boards.
   A wide flat rail cap; a culling board raised on chocks across the gunwales forward, lipped all round, with
   the morning's oysters on it; a pair of long-shafted oyster tongs racked along the port side, or at work
   over the starboard side: the shafts crossed, leaning outboard from the tonger's hands, the heads in the
   water; wooden oyster crates stacked to port, a full one to starboard; a bucket; a stern thwart for whoever
   has the tiller; a fuel tank in the stern; a small tiller outboard on the transom that tilts clear.
   Cell 250x176, pivot (125,96), 8 dirs, 45deg steps, 40deg camera, upper-left key, flat stepped tones (no
   paint dithers), no outline ring (ADR 0031: KEYLINE_DEFAULT false; render(dir,{outline:true}) is the A/B),
   depth-edge darkening kept, NO AA. 32 px = 1 m.

   THE HULL (hull id 'oyster_skiff', through byId): an OPEN boat.
     levels  main_deck  the bottom boards, the thwart, the culling board, the crates, bucket and tank
             foredeck   the short bow deck (not a standing surface)
             hull       shell, rail cap, the outboard
             rigging    the tongs (the part that moves with the work)
     cut     'deck'     nothing lifts: an open boat with nothing over her
     state   tongs      0..1: under 0.5 the tongs lie racked along the port side; from 0.5 they are at work over the
                        starboard side, crossed and leaning outboard, their heads in the water
             tilt       0..1: the outboard from down to tilted clear
     paint   SCHEMES / matsFor(scheme): topsides, rail and sheer strake, bottom, the inside
     wear    opts.wear {grime,finish,paint} (docs/art/boat-wear-and-upkeep.md): opt-in and additive. Three mark
             materials (bmud on the boards; hscum, scuff on the topsides) follow the twelve hull slots: 12
             become 15. WEAR, wearFaces(), wearMats(scheme, wear) publish the model.
   The walk is written to her walk file by the hull-walk writer, never by hand. */
(function (root) {
  const PX = 32, S = 32;                 // px per metre / projection scale
  const W = 250, H = 176, cx = 125, cy = 96;   // cell + pivot (= projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;               // camera elevation, degrees above the horizon
  const KEYLINE_DEFAULT = false;         // ADR 0031: no outline ring
  const KEY = '#0d1418';                 // the retired ring's colour, kept for the A/B
  const ROCK = { frames: 8, rollA: 4.0, pitchA: 1.8, heaveA: 1.2, period: 2.2 };   // flat and stiff: a quick, small roll
  function rockMotion(i, frames){        // one frame of the rock cycle -> {roll,pitch,heave}
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }

  // ---- ramps, dark -> light. Every one is a fleet ramp, copied value for value (the source rig is named) ----
  const HULLW = ['#7c848a','#9aa2a6','#b7bfbf','#d0d7d4','#e4e9e3','#f0f3ed','#f9fbf5'];   // lobsterBoatIsoRig HULL: white paint
  const DECKF = ['#5f655f','#767c73','#8d9289','#a2a79d','#b6bbb0','#c8ccc2'];             // lobsterBoatIsoRig DECKF: grey paint inside
  const BLUE  = ['#0f2f57','#194d84','#2668a9','#3a81c6','#579ad9'];                       // lobsterBoatIsoRig BLUE
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];             // lobsterBoatIsoRig STEEL: tong heads, the bucket
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];   // doryMotorRig MOTO: the outboard
  const OXIDE = ['#3e1610','#5a2218','#7a3022','#96402c','#a8452f','#bd5d45','#d07c63'];   // doryIsoRig harbour-white trim: red oxide
  const GREEN = ['#12261a','#183524','#20472f','#2b5b3c','#39714c','#4c8760','#659c78'];   // doryIsoRig dory-buff trim
  const BUFF  = ['#5f4b22','#7e652c','#9d8038','#ba9b48','#d0b35e','#e0c779','#ebd897'];   // doryIsoRig dory-buff paint
  const GREY  = ['#33393f','#444c53','#586169','#6d777f','#848e95','#9ca5aa','#b5bcbf'];   // doryIsoRig squall-grey paint
  const TAR   = ['#0b0c0e','#121417','#1a1d21','#24282d','#2f353b','#3d444b','#4f575e'];   // doryIsoRig tar-black paint
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // doryIsoRig ROPE
  const WOOD  = ['#33271b','#473627','#5e4630','#6b4f35','#8a6a48','#9a7853','#a98352'];   // doryIsoRig RAMP: bare plank
  const RUST  = ['#4a100e','#7c1a15','#a8241b','#cf3626','#e2573c'];                       // fishToteRig RUST: the fuel tank
  const TEAL  = ['#0d3f3c','#14554e','#1c7367','#2ba39a','#49b8aa'];                       // fishToteRig TEAL
  const PINE  = ['#4f4130','#665540','#7d6950','#937d60','#a89172','#b9a384','#c8b496'];   // doryIsoRig PINE: scrubbed boards: the crates, the culling board
  const SHELL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2'];                       // bucketRig STEEL: oyster shell, grey and rough

  // ---- the paint axis (hull-layout spec §5). A scheme sets four ramps: the topsides (hull), the rail cap and
  // sheer strake (stripe), the bottom and boot (bottom), and the inside (inner). A five-step ramp sits one step
  // down (off -1). Every paint is flat: dith 0.
  const SCHEMES = [
    { id: 'shore-white', label: 'SHORE WHITE', note: 'White topsides, a green rail and sheer strake, red oxide bottom, grey inside: the plain working skiff.',
      hull: HULLW, stripe: GREEN, bottom: OXIDE, inner: DECKF },
    { id: 'oyster-grey', label: 'OYSTER GREY', note: 'Grey topsides, a white rail, a black bottom, grey inside.',
      hull: GREY, stripe: HULLW, bottom: TAR, inner: DECKF },
    { id: 'bay-green', label: 'BAY GREEN', note: 'Dark green topsides, a buff rail, red oxide bottom, buff inside.',
      hull: GREEN, stripe: BUFF, bottom: OXIDE, inner: BUFF },
    { id: 'river-blue', label: 'RIVER BLUE', note: 'Blue topsides, a white rail, red oxide bottom, grey inside.',
      hull: BLUE, stripe: HULLW, bottom: OXIDE, inner: DECKF },
    { id: 'barn-red', label: 'BARN RED', note: 'Red oxide topsides, a white rail, a black bottom, grey inside.',
      hull: OXIDE, stripe: HULLW, bottom: TAR, inner: DECKF },
  ];
  const DEFAULT_SCHEME = 'shore-white';
  const SCHEME_BY = {}; SCHEMES.forEach(p => { SCHEME_BY[p.id] = p; });
  const HULL_MATS = ['hull','stripe','bottom','inner','wood','steel','dark','rope','crate','shell','tank','shaft'];
  const offOf = (r) => (r.length < 7 ? -1 : 0);
  const slot = (r, off) => ({ ramp: r, off: off == null ? offOf(r) : off, dith: 0 });
  function hullMatsOf(key){ const P = SCHEME_BY[key];
    return { hull: slot(P.hull), stripe: slot(P.stripe), bottom: slot(P.bottom), inner: slot(P.inner, P.inner.length < 7 ? 0 : 0), wood: slot(WOOD, 0), steel: slot(STEEL, 0),
      dark: slot(MOTO, 0), rope: slot(ROPE, -1), crate: slot(PINE, 0), shell: slot(SHELL, -1), tank: slot(RUST, -1), shaft: slot(BUFF, 0) }; }
  function tableOf(MATS) {
    const RINDEX = {}; for (const k in MATS) MATS[k].ramp.forEach((c, i) => { if (!RINDEX[c]) RINDEX[c] = { r: MATS[k].ramp, i }; });
    const ramps = [], at = {}, M = {};
    for (const k in MATS) { const r = MATS[k].ramp, s = r.join(','); if (at[s] == null) { at[s] = ramps.length; ramps.push(r.slice()); }
      M[k] = { ramp: at[s], off: MATS[k].off, dith: MATS[k].dith }; }
    return { MATS, RINDEX, ramps, M, roomMats: [] };
  }
  const _mc = {};
  // matsFor(id) is matsFor({ scheme: id }); an unknown id paints the default
  function matsFor(id) {
    let wear = null;
    if (id && typeof id === 'object') { if (id.wear != null && id.wear !== false) wear = id.wear === true ? {} : id.wear; id = id.scheme != null ? id.scheme : id.paint; }
    const key = SCHEME_BY[id] ? id : DEFAULT_SCHEME;
    if (wear) return wearMatsFor(key, wear);
    if (_mc[key]) return _mc[key];
    const T = tableOf(hullMatsOf(key)); T.scheme = key; return (_mc[key] = T);
  }
  // ---- WEAR (docs/art/boat-wear-and-upkeep.md) ----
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
  // her wear. An oyster skiff is a mud boat: every lick of the tongs brings bottom aboard. Her finish is her paint
  // (topsides, rail, the inside: dull, then chalky); her grime is drawn where the work is: mud on the bottom
  // boards under the tonger's feet and abaft the culling board (bmud), a scum line along the topsides over the
  // boot (hscum); her paint wear is scuffs on the topsides where the tongs come up and where she lies alongside
  // (scuff). No grime slot owns a whole surface: dirt is a shape, never a shade over everything.
  function skiffWearSpec(key){
    return { own: { hull:['finish','paint'], stripe:['finish','paint'], inner:['finish','paint'] }, marks: SKIFF_MARKS }; }
  const SKIFF_MARKS = [
    { mat:'bmud', track:'grime', from:1, over:'wood', note:'mud and shell grit on the bottom boards: where the tonger stands and abaft the culling board',
      stain:(s,O)=>wTint(O.wood.ramp, skiffPool(), 'muck', WEAR_RULE.film.muck[s-1]) },
    { mat:'hscum', track:'grime', from:2, over:'hull', note:'the scum line along the topsides over the boot',
      stain:(s,O)=>wTint(O.hull.ramp, skiffPool(), 'scum', WEAR_RULE.film.scum[s-1]) },
    { mat:'scuff', track:'paint', from:1, over:'hull', note:'scuffs on the topsides: the starboard side where the tongs come up, the port side where she lies alongside',
      stain:(s,O)=>wScuff(O.hull.ramp, skiffPool(), s, false) },
  ];
  let _sPool = null;
  function skiffPool(){ if (_sPool) return _sPool;
    const rs = []; for (const sc of SCHEMES) { const M = hullMatsOf(sc.id); for (const k of Object.keys(M)) rs.push(M[k].ramp); }   // every tone she paints with, in any scheme
    return (_sPool = wPool(rs)); }
  const _wc = {};
  function wearMatsFor(id, wear){ const key = SCHEME_BY[id] ? id : DEFAULT_SCHEME, ck = key + '|' + wearKey(wear);
    if (_wc[ck]) return _wc[ck];
    const T = tableOf(wearTable(hullMatsOf(key), wear, skiffWearSpec(key), skiffPool()));
    T.scheme = key; T.wear = wearKey(wear); return (_wc[ck] = T); }
  const GAIN = 3.0, BIAS = 2.7;
  // light (screen basis: right, up, toward-camera): upper-left key, a touch frontal
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));   // exported for the contract; no paint dithers

  // ---- the hull. Offsets, stern (0) -> bow (8): [sheer half-breadth, chine half-breadth, sheer z, bottom z] (m).
  // A flat bottom: the chine is the bottom's edge. Flat sheer, wall sides, the beam carried forward; the bow closes
  // in a blunt wide V to a flat stem. A little rocker at the ends.
  const L = 5.5, HALF = L/2, TH = 0.04;
  const DWL = 0.15, FLOOR = 0.05;                       // the bottom boards lie this far over the bottom's underside
  const NSEG = 22, U_FD = 18/22;                        // the bow deck's after edge: y = 1.75
  const RAKE = 0.22;                                    // the stem head stands this far ahead of the forefoot
  const T = [
    [0.90,0.84,0.54,0.03],
    [0.96,0.90,0.54,0.00],
    [1.00,0.94,0.54,0.00],
    [1.00,0.94,0.54,0.00],
    [1.00,0.94,0.54,0.00],
    [1.00,0.94,0.54,0.00],
    [0.98,0.91,0.54,0.01],
    [0.86,0.75,0.55,0.05],
    [0.34,0.24,0.57,0.14],
  ];
  const lerp = (a,b,t)=>a+(b-a)*t, clamp01 = (v)=>Math.max(0,Math.min(1,v));
  const q3 = (v) => Math.round(v * 1000) / 1000, q4 = (v) => Math.round(v * 10000) / 10000, v3 = (p) => [q3(p[0]), q3(p[1]), q3(p[2])];
  const xyz = (p) => ({ x: q4(p[0]), y: q4(p[1]), z: q4(p[2]) });
  function station(u){   // Catmull-Rom through the offsets
    const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i;
    const P0=T[Math.max(0,i-1)], P1=T[i], P2=T[i+1], P3=T[Math.min(8,i+2)];
    const cr=(k)=>{ const a=P0[k],b=P1[k],c=P2[k],d=P3[k]; return 0.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t); };
    return { ws:cr(0), wc:Math.min(cr(0)-0.02,cr(1)), sz:cr(2), cz:Math.max(0,cr(3)), y:-HALF+u*L };
  }
  const uOf = (y) => (y+HALF)/L;
  const rake = (u) => u<=0.7 ? 0 : RAKE*Math.pow((u-0.7)/0.3,1.6);
  // a point of the topsides: side +/-1, g 0 (chine) -> 1 (sheer); inset draws it in toward the centreline
  function skin(side,u,g,inset){ const st=station(u);
    return [ side*Math.max(0,lerp(st.wc,st.ws,g)-(inset||0)), st.y-rake(u)*(1-g), lerp(st.cz,st.sz,g) ]; }
  function skinZ(side,u,z,inset){ const st=station(u); return skin(side,u,(z-st.cz)/(st.sz-st.cz),inset); }
  const halfAt = (u,z) => { const st=station(u); return lerp(st.wc,st.ws,clamp01((z-st.cz)/(st.sz-st.cz))); };
  const sheerZ = (u) => station(u).sz;
  const CAP = 0.012, CAP_W = 0.13;                      // the rail cap: this far over the sheer, this wide
  const capZ = (u) => sheerZ(u)+CAP;
  const floorZ = (u) => station(u).cz+FLOOR;
  // the topsides' bands at a station, by height: the boot (the bottom's paint, to 0.03 m over the waterline), the
  // topsides, the sheer strake
  function bandsAt(u){ const st=station(u), zb=Math.max(st.cz, Math.min(DWL+0.03, st.sz-0.20));
    return [st.cz, zb, st.sz-0.08, st.sz]; }
  const BAND_MAT = ['bottom','hull','stripe'], BAND_B = [-0.4, 0, 0.3];

  // ---- the gear ----
  const THWART = { y0: -2.05, y1: -1.77, z: 0.38, t: 0.04 };
  const BOARD = { y0: 0.82, y1: 1.40, t: 0.03, lip: 0.09, rise: 0.10 };   // the culling board: raised on chocks across the gunwales, lipped all round
  const CRATE = { hx: 0.26, hy: 0.19, h: 0.27 };                      // an oyster crate: 0.52 x 0.38 x 0.27 m
  const CRATES = [ { x:-0.50, y:-0.45, n:2, full:false }, { x:-0.50, y:-0.02, n:1, full:false }, { x:0.52, y:0.42, n:1, full:true } ];
  const BUCKET = { x: -0.58, y: -1.42, r0: 0.12, r1: 0.15, h: 0.27 };
  const TANK = { x: -0.42, y: -2.38, hx: 0.15, hy: 0.21, h: 0.25 };
  const MOTOR = { y: -HALF-0.05, maxDeg: 62 };                        // the tilt hinge, on the transom's top
  const TONGS = { len: 3.60, head: 0.85, gap: 0.05, shaft: 0.028, rake: 0.20,
    rack: { a: [-0.80,-1.95], b: [-0.62,1.62], lift: 0.05 },          // racked: lying on the port rail cap and the culling board, heads forward
    work: { y: -0.55, pin: [1.24, 0.24], hands: [0.60, 1.38], open: 0.34 } };   // at work: the pin just over the water outboard of the starboard rail [x, z]; the tonger's hands [x, z]; the handles this far apart either side
  const BITT = { y: 2.42, h: 0.14 };
  const COIL = { y: 2.02, ro: 0.17, ri: 0.07 };
  const CLEATS = [ { id:'stern_port', s:-1, y:-2.45 }, { id:'stern_star', s:1, y:-2.45 } ];
  const HELM_SEAT = { x: 0.30, y: (THWART.y0+THWART.y1)/2, z: THWART.z };
  // running lights: red and green bolted flush on her bow topsides under the sheer (the lamp kit's flush fittings, placed
  // by the bake from these points); the all-round white is the kit's lantern on a steel pole stepped on her bottom boards
  // in the starboard quarter, clear of the tank, the tiller and the helmsman's back. top = the pole's top over the rail cap.
  const NAV = { side: { u: 0.86, inset: 0.08, rise: 0.05 }, white: { x: 0.40, y: -2.50 }, top: 1.00, poleHalf: 0.018, foot: 0.18 };

  // ---- face builders (boat space). Each face carries the section it was drawn in (its level and role) ----
  const F = [];    // the static exterior
  const RF = [];   // the room (interiorFaces)
  const WF = [];   // wear marks (opts.wear)
  let SEC = 'hull', OUT = F;
  const v_sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], v_add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]];
  const v_mul=(a,s)=>[a[0]*s,a[1]*s,a[2]*s], v_norm=(a)=>{const m=Math.hypot(a[0],a[1],a[2])||1;return [a[0]/m,a[1]/m,a[2]/m];};
  const v_cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  // the corners in the order that turns the face's normal along n (the painter lights a face by its winding)
  function facing(v,n){
    const a=v[0],b=v[1],c=v[2], ux=b[0]-a[0],uy=b[1]-a[1],uz=b[2]-a[2], vx=c[0]-a[0],vy=c[1]-a[1],vz=c[2]-a[2];
    const nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
    return (nx*n[0]+ny*n[1]+nz*n[2])<0 ? v.slice().reverse() : v;
  }
  const face=(v,mat,b,db,n,tag)=>{ const f={v:n?facing(v,n):v,mat:mat||'hull',b:b||0,db:db||0,sec:SEC}; if(tag) f.tag=tag; OUT.push(f); return f; };
  function box(c,h,mat,b,db){            // axis-aligned block, outward winding
    const P=(sx,sy,sz)=>[c[0]+sx*h[0], c[1]+sy*h[1], c[2]+sz*h[2]];
    const f=(v)=>OUT.push({v,mat,b:b||0,db:db||0,sec:SEC});
    f([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)]);
    f([P(-1,1,-1),P(1,1,-1),P(1,-1,-1),P(-1,-1,-1)]);
    f([P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1)]);
    f([P(1,-1,1),P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1)]);
    f([P(1,1,1),P(1,-1,1),P(1,-1,-1),P(1,1,-1)]);
    f([P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1)]);
  }
  // an n-sided prism from A to B (radius to its corners; r1 tapers the far end), capped at both ends
  function prism(A,B,r,n,mat,b,db,r1,tag){
    const ax=v_norm(v_sub(B,A)), up=Math.abs(ax[2])>0.9?[0,1,0]:[0,0,1], e1=v_norm(v_cross(ax,up)), e2=v_cross(e1,ax);
    const ring=(P,rad)=>{ const o=[]; for(let k=0;k<n;k++){ const a=2*Math.PI*(k+0.5)/n; o.push(v_add(P,v_add(v_mul(e1,rad*Math.cos(a)),v_mul(e2,rad*Math.sin(a))))); } return o; };
    const r0=ring(A,r), r2=ring(B,r1==null?r:r1);
    for(let k=0;k<n;k++){ const k2=(k+1)%n, mid=v_mul(v_add(r0[k],r0[k2]),0.5); face([r0[k],r0[k2],r2[k2],r2[k]],mat,b,db,v_sub(mid,A),tag); }
    face(r2.slice(),mat,b,db,ax,tag); face(r0.slice(),mat,b,db,v_mul(ax,-1),tag);
  }
  // a square bar, hw its half-width. A bar under 2.3 px across (hw <= THIN) is painted ONE tone, the ramp's top or its
  // bottom by the sign of b - 0.5: its four sides would otherwise take four tones a pixel wide each, and scatter
  // single pixels along it at every heading.
  const THIN = 0.036;
  const tube=(A,B,hw,mat,b,db,tag)=>prism(A,B,hw*Math.SQRT2,4,mat,hw<=THIN?((b||0)>=0.5?9:-9):b,db,null,tag);
  // a flat ring lying in a plane: centre c, unit axes e1 and e2, radii ri..ro, n pieces
  function ring(c,e1,e2,ri,ro,n,mat,b,db,nrm,tag){
    for(let i=0;i<n;i++){ const a=2*Math.PI*i/n, a2=2*Math.PI*(i+1)/n, P=(r,t)=>v_add(c,v_add(v_mul(e1,r*Math.cos(t)),v_mul(e2,r*Math.sin(t))));
      face([P(ri,a),P(ro,a),P(ro,a2),P(ri,a2)],mat,b,db,nrm,tag); } }

  const LINING_GAP = 0.006;                                            // m: the inside planking's after edge off the transom's plane
  const deckZ = (u) => sheerZ(u)-0.015;                               // the bow deck lies just under the rail cap
  (function build(){
    // ---- the shell: the flat bottom, the topsides in three bands, the inside, the rail cap ----
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG; SEC='hull';
      face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'bottom',-1.0,0,[0,0,-1]); }   // out to the chine, no slot: through a slot beside it the sea is seen from below on the inside planking
    for(const side of [-1,1]){
      const out=[side,0.15,-0.2];
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG, z0=bandsAt(u0), z1=bandsAt(u1);
        SEC='hull';
        for(let k=0;k<3;k++){ if(z0[k+1]-z0[k]<1e-6 && z1[k+1]-z1[k]<1e-6) continue;
          face([skinZ(side,u0,z0[k]),skinZ(side,u1,z1[k]),skinZ(side,u1,z1[k+1]),skinZ(side,u0,z0[k+1])],BAND_MAT[k],BAND_B[k],0,out); }
        // THE INSIDE PLANKING. It stops at the bow deck's bulkhead (nothing under that deck is ever seen), and its after
        // edge stands LINING_GAP off the transom's plane: an edge lying ON an outside plane is seen from outside the hull,
        // and the bake then takes the face for outside surface and lets the sea draw on it inside the boat.
        if(i<Math.round(U_FD*NSEG)){ SEC='lining';
          const off=(p)=>i===0?[p[0],p[1]+LINING_GAP,p[2]]:p;
          face([off(skinZ(side,u0,floorZ(u0),TH)),skinZ(side,u1,floorZ(u1),TH),skin(side,u1,1,TH),off(skin(side,u0,1,TH))],'inner',-0.4,0,[-side,0,0.2]); }
        SEC='cap';
        const s0=station(u0), s1=station(u1), zc0=capZ(u0), zc1=capZ(u1);
        const xo0=side*(s0.ws+0.015), xo1=side*(s1.ws+0.015), xi0=side*Math.max(0,s0.ws-CAP_W), xi1=side*Math.max(0,s1.ws-CAP_W);
        face([[xo0,s0.y,zc0],[xo1,s1.y,zc1],[xi1,s1.y,zc1],[xi0,s0.y,zc0]],'stripe',0.3,0.02,[0,0,1]);
      }
    }
    // ---- the transom: plumb, banded as the sides; its inside; its cap ----
    SEC='transom';
    { const zt=bandsAt(0);
      for(let k=0;k<3;k++) face([skinZ(-1,0,zt[k]),skinZ(1,0,zt[k]),skinZ(1,0,zt[k+1]),skinZ(-1,0,zt[k+1])],BAND_MAT[k],BAND_B[k]-0.2,0,[0,-1,0]);
      SEC='lining';
      const a=skinZ(1,0,floorZ(0),TH)[0], b=skin(1,0,1,TH)[0];
      face([[-a,-HALF+TH,floorZ(0)],[a,-HALF+TH,floorZ(0)],[b,-HALF+TH,sheerZ(0)],[-b,-HALF+TH,sheerZ(0)]],'inner',-0.2,0,[0,1,0.2]);
      SEC='cap';
      const hw=station(0).ws+0.015, zc=capZ(0);
      face([[-hw,-HALF-0.015,zc],[hw,-HALF-0.015,zc],[hw,-HALF+TH+0.07,zc],[-hw,-HALF+TH+0.07,zc]],'stripe',0.3,0.025,[0,0,1]);
      // the motor board: a doubler on the transom's face where the clamp bites
      SEC='rail_fit';
      box([0,-HALF-0.02,sheerZ(0)-0.14],[0.20,0.02,0.15],'wood',0.2,0.01); }
    // ---- the stem: a flat stem face between the two sides ----
    SEC='stem';
    { const zs=bandsAt(1);
      for(let k=0;k<3;k++){ if(zs[k+1]-zs[k]<1e-6) continue;
        face([skinZ(-1,1,zs[k]),skinZ(1,1,zs[k]),skinZ(1,1,zs[k+1]),skinZ(-1,1,zs[k+1])],BAND_MAT[k],BAND_B[k],0.005,[0,1,-0.3]); } }
    // ---- the bottom boards: five planks fore and aft, every other one a step darker ----
    SEC='deck';
    { const XS=[-9,-0.54,-0.18,0.18,0.54,9], uA=0, uB=U_FD;
      const hw=(u)=>Math.max(0,halfAt(u,floorZ(u))-TH);
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG; if(u0>=uB-1e-9) break;
        const y0=i===0?-HALF+TH:station(u0).y-rake(u0), y1=station(u1).y-rake(u1), h0=hw(u0), h1=hw(u1), z0=floorZ(u0), z1=floorZ(u1);
        for(let k=0;k<5;k++){ const a0=Math.max(-h0,XS[k]), b0=Math.min(h0,XS[k+1]), a1=Math.max(-h1,XS[k]), b1=Math.min(h1,XS[k+1]);
          if(b0-a0<1e-6 && b1-a1<1e-6) continue;
          face([[a0,y0,z0],[Math.max(a0,b0),y0,z0],[Math.max(a1,b1),y1,z1],[a1,y1,z1]],'wood',k%2?-1.1:0,0,[0,0,1]); } } }
    // ---- the bow deck and the bulkhead under its after edge ----
    SEC='fdeck';
    for(let i=Math.round(U_FD*NSEG);i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, a=skin(1,u0,1,TH), b=skin(1,u1,1,TH);
      face([[-a[0],a[1],deckZ(u0)],[a[0],a[1],deckZ(u0)],[b[0],b[1],deckZ(u1)],[-b[0],b[1],deckZ(u1)]],'inner',0.3,0,[0,0,1]); }
    { const u=U_FD, y=station(u).y, hb=halfAt(u,floorZ(u))-TH, ht=station(u).ws-TH;
      face([[-hb,y,floorZ(u)],[hb,y,floorZ(u)],[ht,y,deckZ(u)],[-ht,y,deckZ(u)]],'inner',-0.9,0,[0,-1,0]);
      // the deck's after edge: a king plank
      SEC='fdeck_fit';
      box([0,y+0.035,deckZ(u)+0.012],[ht-0.02,0.035,0.012],'stripe',0.2,0.01); }
    // the bitt and a coil of rope on the bow deck
    SEC='fdeck_fit';
    box([0,BITT.y,deckZ(uOf(BITT.y))+BITT.h/2],[0.045,0.045,BITT.h/2],'wood',0.2,0);
    box([0,BITT.y,deckZ(uOf(BITT.y))+BITT.h-0.03],[0.13,0.03,0.025],'wood',0.6,0.005);
    ring([0,COIL.y,deckZ(uOf(COIL.y))+0.035],[1,0,0],[0,1,0],COIL.ri,COIL.ro,8,'rope',0.2,0.03,[0,0,1]);
    // ---- the stern thwart, on a riser each side ----
    SEC='thwart';
    { const ym=(THWART.y0+THWART.y1)/2, hw=halfAt(uOf(ym),THWART.z)-TH-0.005;
      box([0,ym,THWART.z-THWART.t/2],[hw,(THWART.y1-THWART.y0)/2,THWART.t/2],'wood',0.5,0);
      box([0,THWART.y1-0.02,(THWART.z-THWART.t+floorZ(uOf(ym)))/2],[0.03,0.02,(THWART.z-THWART.t-floorZ(uOf(ym)))/2],'wood',-0.6,0); }
    // ---- the culling board: a plank tray across the gunwales, a lip on three sides, the oysters heaped to port ----
    SEC='board';
    { const ym=(BOARD.y0+BOARD.y1)/2, um=uOf(ym), hw=station(um).ws+0.04, zb=capZ(um)+BOARD.rise, zt=zb+BOARD.t, hy=(BOARD.y1-BOARD.y0)/2;
      for(const sx of [-1,1]) box([sx*(station(um).ws-CAP_W/2),ym,capZ(um)+BOARD.rise/2],[CAP_W/2,hy-0.06,BOARD.rise/2],'wood',-0.8,0);   // the chocks on the rail caps
      box([0,ym,zb+BOARD.t/2],[hw,hy,BOARD.t/2],'crate',0.6,0);
      box([0,BOARD.y1-0.02,zt+BOARD.lip/2],[hw,0.02,BOARD.lip/2],'crate',-0.8,0);
      box([0,BOARD.y0+0.02,zt+BOARD.lip/2],[hw,0.02,BOARD.lip/2],'crate',-0.8,0);
      for(const sx of [-1,1]) box([sx*(hw-0.02),ym,zt+BOARD.lip/2],[0.02,hy,BOARD.lip/2],'crate',-0.8,0);
      SEC='catch';
      // the heap: flat-topped steps of shell, lowest at its edge
      box([-0.42,ym,zt+0.035],[0.40,0.19,0.035],'shell',-1.8,0);
      box([-0.50,ym+0.01,zt+0.085],[0.25,0.12,0.02],'shell',-0.8,0);
      box([0.28,ym-0.05,zt+0.02],[0.14,0.10,0.02],'shell',-1.4,0); }
    // ---- the oyster crates: stacked to port, a full one to starboard ----
    for(const c of CRATES){ const zf=floorZ(uOf(c.y));
      for(let k=0;k<c.n;k++){ const z=zf+k*CRATE.h; SEC='crate';
        box([c.x,c.y,z+CRATE.h/2],[CRATE.hx,CRATE.hy,CRATE.h/2],'crate',(k%2)?-1.0:0,0);   // one plain block a crate, every other one a step darker
        if(k===c.n-1){ const top=z+CRATE.h+0.002;
          face([[c.x-CRATE.hx+0.04,c.y-CRATE.hy+0.04,top],[c.x+CRATE.hx-0.04,c.y-CRATE.hy+0.04,top],[c.x+CRATE.hx-0.04,c.y+CRATE.hy-0.04,top],[c.x-CRATE.hx+0.04,c.y+CRATE.hy-0.04,top]],
            c.full?'shell':'crate',c.full?-1.2:-2.2,0.004,[0,0,1]); } } }
    // ---- the bucket: galvanised, tapered, its mouth dark ----
    SEC='bucket';
    { const zf=floorZ(uOf(BUCKET.y)), A=[BUCKET.x,BUCKET.y,zf], B=[BUCKET.x,BUCKET.y,zf+BUCKET.h];
      prism(B,A,BUCKET.r1,8,'steel',0,0,BUCKET.r0);
      prism([BUCKET.x,BUCKET.y,zf+BUCKET.h-0.01],[BUCKET.x,BUCKET.y,zf+BUCKET.h+0.003],BUCKET.r1-0.035,8,'dark',-0.5,0.004); }
    // ---- the fuel tank in the stern, its cap ----
    SEC='tank';
    { const zf=floorZ(uOf(TANK.y));
      box([TANK.x,TANK.y,zf+TANK.h/2],[TANK.hx,TANK.hy,TANK.h/2],'tank',0,0);
      box([TANK.x-0.05,TANK.y+0.08,zf+TANK.h+0.015],[0.04,0.04,0.015],'dark',0.5,0); }
    // ---- the stern cleats, on the rail cap ----
    SEC='rail_fit';
    for(const c of CLEATS){ const u=uOf(c.y), x=c.s*(station(u).ws-CAP_W/2+0.01);
      box([x,c.y,capZ(u)+0.03],[0.035,0.09,0.03],'dark',0.6,0); }
    // ---- the all-round white's pole, stepped on the bottom boards in the starboard quarter ----
    { const u=uOf(NAV.white.y); tube([NAV.white.x,NAV.white.y,floorZ(u)],[NAV.white.x,NAV.white.y,capZ(u)+NAV.top],NAV.poleHalf,'steel',0.3,0); }
  })();

  // ---- the parts that move ----
  // the outboard: built hanging plumb on its hinge, then tilted about the hinge (a beam axis) by tilt * maxDeg
  function motorFaces(t, out){ const save=[OUT,SEC]; const tmp=[]; OUT=tmp; SEC='motor';
    const a=clamp01(t)*MOTOR.maxDeg*DEG, ca=Math.cos(a), sa=Math.sin(a), hy=MOTOR.y, hz=capZ(0)+0.02;
    box([0,0.035,-0.10],[0.11,0.035,0.13],'dark',-0.6,0);                    // the clamp bracket, over the transom
    box([0,-0.06,-0.32],[0.05,0.06,0.36],'dark',0,0);                        // the leg
    box([0,-0.10,-0.66],[0.035,0.16,0.035],'dark',0.4,0);                    // the cavitation plate and gearcase
    box([0,-0.10,-0.78],[0.02,0.07,0.09],'dark',-0.4,0);                     // the skeg
    box([0,-0.10,0.17],[0.13,0.19,0.13],'dark',1.2,0);                       // the cowl
    box([0,-0.10,0.065],[0.135,0.195,0.03],'steel',-0.4,0);                  // the cowl's band
    tube([0,0.06,0.10],[0.05,0.56,0.16],0.022,'dark',0.4,0);                 // the tiller arm
    tube([0.05,0.56,0.16],[0.06,0.70,0.175],0.03,'dark',-0.6,0);             // its grip
    for(const f of tmp){ f.v=f.v.map(([x,y,z])=>[x, hy+y*ca+z*sa, hz-y*sa+z*ca]); out.push(f); }
    OUT=save[0]; SEC=save[1]; return out; }
  // the tongs: two shafts crossed at a pin, a toothed rake head on each
  function tongsGeo(t){ const G=TONGS;
    if(clamp01(t)<0.5){ const r=G.rack, ua=uOf(r.a[1]), za=capZ(ua)+r.lift+0.03, zb=capZ(uOf(BOARD.y1))+BOARD.rise+BOARD.t+BOARD.lip+r.lift+0.03;
      const A=[r.a[0],r.a[1],za], B=[r.b[0],r.b[1],zb], d=v_norm(v_sub(B,A)), side=v_norm(v_cross(d,[0,0,1]));
      const pin=v_add(A,v_mul(d,G.len-G.head));
      return { racked:true, pin, shafts:[-1,1].map((s)=>{ const o=v_mul(side,s*G.gap*0.5); return { handle:v_add(A,v_mul(side,s*G.gap*1.6)), head:v_add(v_add(A,v_mul(d,G.len)),v_mul(side,-s*G.gap*1.6)), o }; }), across:side, cutZ:null }; }
    const w=G.work, pin=[w.pin[0],w.y,w.pin[1]];
    // each shaft runs from a hand, down and outboard over the rail, through the pin, and on to the keel's depth: the two cross at the pin
    return { racked:false, pin, shafts:[-1,1].map((s)=>{ const handle=[w.hands[0],w.y+s*w.open,w.hands[1]], d=v_sub(pin,handle), k=(handle[2])/(handle[2]-pin[2]);
      return { handle, head:v_add(handle,v_mul(d,k)) }; }), across:[1,0,0], cutZ:null }; }
  function tongsFaces(t, out){ const save=[OUT,SEC]; OUT=out; SEC='tongs'; const G=TONGS, g=tongsGeo(t);
    for(const s of g.shafts){ let lo=s.head;
      if(g.cutZ!=null){ const k=(g.cutZ-s.head[2])/(s.handle[2]-s.head[2]); lo=v_add(s.head,v_mul(v_sub(s.handle,s.head),k)); }   // unused at work: the shafts already end at her keel's depth, the heads below that in the water and out of the picture
      tube(lo,s.handle,G.shaft,'shaft',1,0); }
    if(g.racked) for(const s of g.shafts){ const a=v_add(s.head,v_mul(g.across,-G.rake)), b=v_add(s.head,v_mul(g.across,G.rake));
      tube(a,b,0.022,'steel',0.2,0);
      box([s.head[0],s.head[1],s.head[2]-0.045],[G.rake,0.02,0.03],'steel',-0.9,0); }                                          // the teeth
    box(g.pin,[0.04,0.04,0.04],'steel',0.4,0.005);
    OUT=save[0]; SEC=save[1]; return out; }

  // ---- shared rasterizer ----
  function normal(a,b,c){
    const ux=b.xr-a.xr,uy=b.yr-a.yr,uz=b.zr-a.zr, vx=c.xr-a.xr,vy=c.yr-a.yr,vz=c.zr-a.zr;
    let nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
    const m=Math.hypot(nx,ny,nz)||1; return [nx/m,ny/m,nz/m];
  }
  function shadeOf(n, se, ce){ return n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2]; }
  function camBasis(opts){
    const dir=opts.dir||0, th=dir*Math.PI/4;
    const e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG;
    const roll=(opts.roll||0)*DEG, pitch=(opts.pitch||0)*DEG;
    return { ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e),
      cr:Math.cos(roll), sr:Math.sin(roll), cq:Math.cos(pitch), sq:Math.sin(pitch), heave:(opts.heave||0) };
  }
  function projVert(x,y,z,B){
    const x1=x*B.cr+z*B.sr, z1=-x*B.sr+z*B.cr;      // roll about fore-aft (Y)
    const y2=y*B.cq - z1*B.sq, z2=y*B.sq + z1*B.cq;  // pitch about beam (X)
    const xr=x1*B.ct - y2*B.stt, yr=x1*B.stt + y2*B.ct, zr=z2;
    return { xr,yr,zr, sx:cx+xr*S, sy:cy-(yr*B.se+zr*B.ce)*S - B.heave, d:(yr*B.ce-zr*B.se) };
  }
  // _paint(faces, opts, MAT, doEdge): MAT is a paint table (matsFor). Every paint is flat (dith 0): a clean band edge
  // at the half step. The depth-edge darkening stays (ADR 0031 §2); the outline ring is off unless asked for.
  function _paint(faces, opts, MAT, doEdge){
    const MATS=MAT.MATS, RINDEX=MAT.RINDEX, DFLT=MATS.hull;
    const B=camBasis(opts);
    const zbuf=new Float32Array(W*H).fill(Infinity);
    const col=new Array(W*H).fill(null);
    const dep=new Float32Array(W*H);
    for(const f of faces){
      const rv=f.v.map(([x,y,z])=>projVert(x,y,z,B));
      let n=normal(rv[0],rv[1],rv[2]);
      let sh=shadeOf(n, B.se, B.ce); if(sh<0 && ((f.b||0)<=-1)) sh=shadeOf([-n[0],-n[1],-n[2]], B.se, B.ce)*0.9; // interior two-sided
      const fidx = sh*GAIN + BIAS + (f.b||0);
      const M = MATS[f.mat] || DFLT, dith = M.dith==null ? 1 : M.dith, ramp = M.ramp, rl = ramp.length-1;
      const base=Math.floor(fidx), fr=fidx-base;
      for(let t=1;t+1<rv.length;t++) fillTri(rv[0],rv[t],rv[t+1]);
      function fillTri(a,b,c){
        const minX=Math.max(0,Math.floor(Math.min(a.sx,b.sx,c.sx)));
        const maxX=Math.min(W-1,Math.ceil(Math.max(a.sx,b.sx,c.sx)));
        const minY=Math.max(0,Math.floor(Math.min(a.sy,b.sy,c.sy)));
        const maxY=Math.min(H-1,Math.ceil(Math.max(a.sy,b.sy,c.sy)));
        const area=(b.sx-a.sx)*(c.sy-a.sy)-(c.sx-a.sx)*(b.sy-a.sy);
        if(Math.abs(area)<1e-6) return;
        for(let y=minY;y<=maxY;y++) for(let x=minX;x<=maxX;x++){
          const px=x+0.5, py=y+0.5;
          let w0=((b.sx-px)*(c.sy-py)-(c.sx-px)*(b.sy-py))/area;
          let w1=((c.sx-px)*(a.sy-py)-(a.sx-px)*(c.sy-py))/area;
          let w2=1-w0-w1;
          if(w0<-0.001||w1<-0.001||w2<-0.001) continue;
          const d=w0*a.d+w1*b.d+w2*c.d, deff=d-(f.db||0);
          const i=y*W+x;
          if(deff<zbuf[i]){
            zbuf[i]=deff; dep[i]=d;
            const thr = (opts.flat || dith<=0) ? 0.5 : 0.5+(BAYER[x&3][y&3]-0.5)*dith;
            const idx=base+(fr>thr?1:0)+M.off;
            col[i]=ramp[idx<0?0:idx>rl?rl:idx];
          }
        }
      }
    }
    if(opts.zbuf) opts.zbuf.set(zbuf);   // opt-in, for the wear checks (each pixel's effective depth)
    const out=new Array(W*H).fill(null);
    for(let i=0;i<W*H;i++) out[i]=col[i];
    if(doEdge && opts.edge!==false){   // render(dir,{edge:false}) is the A/B: the faces alone
      // inner depth-edge separation: darken the farther side of a big depth step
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
    // THE TIDY PASS (the art rule: no single isolated pixels). A pixel none of whose eight neighbours has its tone takes
    // the tone most of them have (first met wins a tie, in a fixed order); one with no opaque neighbour at all is
    // cleared. Repeated until nothing moves, at most six times. render(dir,{tidy:false}) is the A/B.
    if(opts.tidy!==false){ const NB=[[0,-1],[-1,0],[1,0],[0,1],[-1,-1],[1,-1],[-1,1],[1,1]];
      for(let pass=0;pass<6;pass++){ const src=out.slice(); let moved=0;
        for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x, c=src[i]; if(!c) continue;
          let lone=true, best=null, bn=0; const cnt={};
          for(const [dx,dy] of NB){ const nx=x+dx, ny=y+dy; if(nx<0||ny<0||nx>=W||ny>=H) continue; const q=src[ny*W+nx]; if(!q) continue;
            if(q===c){ lone=false; break; } const k=(cnt[q]=(cnt[q]||0)+1); if(k>bn){ bn=k; best=q; } }
          if(lone){ out[i]=best; moved++; } }
        if(!moved) break; } }
    // the retired outline ring, kept as the A/B (ADR 0031)
    if(opts.outline===true || (opts.outline==null && KEYLINE_DEFAULT)) for(let y=0;y<H;y++) for(let x=0;x<W;x++){
      const i=y*W+x; if(out[i]) continue;
      let touch=false;
      for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){
        const nx=x+dx, ny=y+dy;
        if(nx>=0&&nx<W&&ny>=0&&ny<H&&col[ny*W+nx]){ touch=true; break; }
      }
      if(touch) out[i]=KEY;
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
    return _toRGBA(_paint(faceList(opts), Object.assign({}, opts, {dir}), matsFor(opts), true));
  }
  // the screen box of everything she can draw (every state at both ends), at a facing and a rock frame
  function bounds(dir, opts){
    opts=Object.assign({}, norm(opts), {dir}); const B=camBasis(opts);
    let x0=1e9,y0=1e9,x1=-1e9,y1=-1e9;
    for(const st of [{tongs:0,tilt:0},{tongs:1,tilt:1}]) for(const f of faceList(st)) for(const p of f.v){
      const q=projVert(p[0],p[1],p[2],B); if(q.sx<x0)x0=q.sx; if(q.sx>x1)x1=q.sx; if(q.sy<y0)y0=q.sy; if(q.sy>y1)y1=q.sy; }
    return { x0, y0, x1, y1 };
  }

  // ==================================================================================================
  // THE HULL LAYOUT (docs/art/hull-layout-spec.md). faceList() gives the faces in build order with the spec's
  // tags, from the section each was drawn in.
  // ==================================================================================================
  const HULL_ID = 'oyster_skiff', RIG_FILE = 'oysterSkiffIsoRig.js', EXPORT_SYMBOL = 'OysterSkiffIso', LABEL = 'Oyster skiff 18';
  const LV = { hull: 0, main_deck: 1, house: 2, bridge: 3, below: 4, rigging: 5, foredeck: 6, top: 7 };
  const RO = { shell: 0, wall: 1, roof: 2, lining: 3, part: 4, floor: 5, fit: 6, tall: 7, trim: 8, rig: 9 };
  const GHOST_ROLES = ['shell', 'wall', 'roof', 'lining', 'part', 'tall', 'trim'];
  // section -> [level, role]
  const SECTIONS = { hull: ['hull', 'shell'], transom: ['hull', 'shell'], stem: ['hull', 'shell'], lining: ['hull', 'lining'], cap: ['hull', 'trim'], rail_fit: ['hull', 'fit'],
    motor: ['hull', 'fit'], deck: ['main_deck', 'floor'], thwart: ['main_deck', 'fit'], board: ['main_deck', 'fit'], catch: ['main_deck', 'fit'], crate: ['main_deck', 'fit'],
    bucket: ['main_deck', 'fit'], tank: ['main_deck', 'fit'], fdeck: ['foredeck', 'floor'], fdeck_fit: ['foredeck', 'fit'], tongs: ['rigging', 'rig'] };
  const ORDER = ['N','NE','E','SE','S','SW','W','NW'];
  const FRAME = 'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  // the walker: radius = the largest collider of character rig 10.3's cast (0.23 m), stepTol = v3's, as on every layout hull
  const WALK = { radius: 0.23, stepTol: 0.34 };
  const RULE = 'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. ' +
    'Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; ' +
    'cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';
  const COCKPIT_Z = FLOOR, LOA = L;

  // ---- WEAR MARKS (docs/art/boat-wear-and-upkeep.md). The boards' marks lie on the boards' own plane, each a flat
  // shape with slanted ends, proud of it by WEAR_LIFT in depth only. The topsides' marks lie on the twisted quads
  // of the topsides band (wMark), lifted toward the sea.
  (function buildWear(){
    const put = (f, sec) => { f.sec = sec; WF.push(f); };
    const dk = (mat, poly, b) => put({ v: facing(poly.map((p) => [p[0], p[1], FLOOR]), [0,0,1]), mat, b: b || 0, db: WEAR_LIFT }, 'deck');
    // one patch under the tonger's feet, in two pieces: each lies on its own plank and takes that plank's tone step
    dk('bmud', [[0.00,-1.12],[0.18,-1.15],[0.18,-0.13],[0.00,-0.10]], 0);
    dk('bmud', [[0.18,-1.15],[0.50,-1.20],[0.50,-0.18],[0.18,-0.13]], -1.1);
    // the topsides band: per segment, a patch from share t0 to t1 of the band's height, from y0 to y1
    function hpiece(side, mat, y0, y1, t0, t1){ const out=[side,0.15,-0.2];
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, a=Math.max(uOf(y0),u0), b=Math.min(uOf(y1),u1); if(b-a<1e-6) continue;
        const z0=bandsAt(u0), z1=bandsAt(u1);
        const raw=[skinZ(side,u0,z0[1]),skinZ(side,u1,z1[1]),skinZ(side,u1,z1[2]),skinZ(side,u0,z0[2])], v=facing(raw,out), rev=v!==raw;
        const sa=(a-u0)/(u1-u0), sb=(b-u0)/(u1-u0), st=[[sa,t0],[sb,t0],[sb,t1],[sa,t1]].map(([s,t])=>[s, rev ? 1-t : t]);
        put(wMark({ v, b: BAND_B[1], db: 0 }, st, mat, out), 'hull'); } }
    hpiece( 1,'hscum', 0.30, 1.20,0.04,0.62); hpiece(-1,'hscum',-1.40,-0.20,0.04,0.62);
    hpiece( 1,'scuff',-1.00, 0.20,0.36,0.96); hpiece(-1,'scuff', 0.20, 1.20,0.36,0.96);
  })();

  function stateOf(o) { o = (o && typeof o === 'object') ? o : {};
    return { tongs: clamp01(+o.tongs || 0) < 0.5 ? 0 : 1, tilt: clamp01(+o.tilt || 0), wear: o.wear != null && o.wear !== false }; }
  function tagged(f, it) { const t = SECTIONS[f.sec]; const o = { v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, lv: LV[t[0]], ro: RO[t[1]], it: !!it };
    if (f.tag) o.tag = f.tag; return o; }
  const _pc = {};
  function faceList(state) { const s = stateOf(state), out = [];
    for (const f of F) out.push(tagged(f));
    const mk = 'm' + s.tilt; if (!_pc[mk]) _pc[mk] = motorFaces(s.tilt, []);
    for (const f of _pc[mk]) out.push(tagged(f));
    const tk = 't' + s.tongs; if (!_pc[tk]) _pc[tk] = tongsFaces(s.tongs, []);
    for (const f of _pc[tk]) out.push(tagged(f));
    if (s.wear) for (const f of WF) out.push(tagged(f));                                          // the wear marks, last
    return out; }
  function partFaces(id, state) { const s = stateOf(state);
    if (id === 'outboard') return motorFaces(s.tilt, []).map((f) => tagged(f));
    if (id === 'tongs') return tongsFaces(s.tongs, []).map((f) => tagged(f));
    return []; }
  function interiorFaces() { return []; }
  function doorFaces() { return []; }
  function fitCheck(tol) { return { tol: tol == null ? 0.01 : tol, faces: 0, outside: 0, worst: 0, note: 'an open boat: no room faces to check' }; }
  const CUTAWAY = { ghost: { deck: [] }, gate: { deck: [] }, shows: { deck: null },
    note: 'gate lists are complete lift sets in ghost’s vocabulary (whole levels, or level:role). deck lifts nothing: an open boat with nothing over her.' };
  function geometry() { const g0 = tongsGeo(0), g1 = tongsGeo(1);
    return {
      schema: 'hidden-harbours/hull-geometry@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, units: 'metres', frame: FRAME,
      ids: Object.assign({}, LV), roles: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice(), dwlZ: DWL,
      levels: [
        { id: 'main_deck', deck: 'bottom_boards', sole: COCKPIT_Z, ceil: null, kind: 'open', soleZ: COCKPIT_Z, ceilingZ: null,
          ceiling: { kind: 'open', lid: null, note: 'an open boat: the boards are under the sky' } },
        { id: 'foredeck', deck: 'bow_deck', sole: q3(deckZ(0.9)), ceil: null, kind: 'open', soleZ: q3(deckZ(0.9)), ceilingZ: null,
          ceiling: { kind: 'open', lid: null, note: 'the short bow deck: not a standing surface (see _excluded bow_deck)' } },
      ],
      cutaway: JSON.parse(JSON.stringify(CUTAWAY)),
      parts: [
        { id: 'outboard', group: 'state', state: 'tilt', lv: 'hull', ro: 'fit', hinge: v3([0, MOTOR.y, capZ(0) + 0.02]), axis: [1, 0, 0], maxDeg: MOTOR.maxDeg,
          note: 'the tiller outboard on the transom: tilt 0..1 swings it about hinge through maxDeg, the leg aft and up clear of the bottom. partFaces(\'outboard\', state) gives it alone' },
        { id: 'tongs', group: 'state', state: 'tongs', lv: 'rigging', ro: 'rig', pinRacked: v3(g0.pin), pinWorking: v3(g1.pin), length: TONGS.len,
          note: 'the oyster tongs: under 0.5 racked along the port rail and the culling board, heads forward; from 0.5 at work over the starboard side: the shafts crossed at the pin just over the water, leaning outboard from the tonger’s hands, drawn to the keel’s depth; the heads are below that in the water. partFaces(\'tongs\', state)' },
      ],
      states: { tongs: '0..1 (under 0.5 racked along the port side, from 0.5 at work over the starboard side, crossed and leaning outboard)', tilt: '0..1 (the outboard from down to tilted clear)' },
    };
  }
  // renderCut(dir, key, opts): the gate's lift set dropped (whole levels, or level:role), painted as render paints
  function renderCut(dir, key, opts) { opts = norm(opts);
    if (!Object.prototype.hasOwnProperty.call(CUTAWAY.gate, key)) throw new Error('renderCut: no cut key ' + key);
    const whole = new Set(), roles = new Map();
    for (const e of CUTAWAY.gate[key]) { const k = e.indexOf(':'); if (k < 0) { whole.add(LV[e]); continue; }
      const l = LV[e.slice(0, k)]; if (!roles.has(l)) roles.set(l, new Set()); roles.get(l).add(RO[e.slice(k + 1)]); }
    const FL = faceList(opts).filter((f) => !(whole.has(f.lv) || (roles.has(f.lv) && roles.get(f.lv).has(f.ro))));
    return _toRGBA(_paint(FL, Object.assign({}, opts, { dir }), matsFor(opts), true)); }

  // ---- the walk: written to her walk file by the hull-walk writer, never by hand ----
  function wPip(p, poly) { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const a = poly[i], b = poly[j];
      if ((a[1] > p[1]) !== (b[1] > p[1]) && p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]) c = !c; } return c; }
  function wEdgeD(p, poly) { let d = Infinity; for (let i = 0; i < poly.length; i++) { const a = poly[i], b = poly[(i + 1) % poly.length], dx = b[0] - a[0], dy = b[1] - a[1], L2 = dx * dx + dy * dy;
      const t = L2 ? Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / L2)) : 0; d = Math.min(d, Math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy)); } return d; }
  // the boards' edge in plan: the planking's inside at the boards' height, thwart to culling board, both sides (CCW)
  const FLOOR_EDGE = (() => { const rt = [], lt = [], n = 48, uA = 0.02, uB = U_FD;
    for (let i = 0; i <= n; i++) { const u = uA + (uB - uA) * i / n, h = Math.max(0, halfAt(u, floorZ(u)) - TH), y = station(u).y - rake(u); rt.push([h, y]); lt.unshift([-h, y]); }
    return rt.concat(lt); })();
  const discFits = (x, y, edge) => wPip([x, y], edge) && wEdgeD([x, y], edge) >= WALK.radius - 1e-9;
  function halfFit(edge, y) { if (!discFits(0, y, edge)) return 0; let h = 0; while (h < 4000 && discFits((h + 1) / 1000, y, edge)) h++; return h / 1000; }
  const rect = (x0, y0, x1, y1) => [[q3(x0), q3(y0)], [q3(x1), q3(y0)], [q3(x1), q3(y1)], [q3(x0), q3(y1)]];
  const grow = (x0, y0, x1, y1) => rect(x0 - WALK.radius, y0 - WALK.radius, x1 + WALK.radius, y1 + WALK.radius);   // a fitting's footprint, grown by the walker
  function walk() {
    const R = WALK.radius;
    // ---- the bottom boards, from the stern thwart to the culling board
    const yA = q3(THWART.y1 + R), yB = q3(BOARD.y0 - R), rows = [];
    for (let y = yA; y < yB - 1e-6; y += 0.25) rows.push(q3(y)); rows.push(yB);
    const hd = (y) => Math.floor((halfFit(FLOOR_EDGE, y) - 0.002) * 1000) / 1000;
    const star = rows.map((y) => [hd(y), y]);
    const poly = star.concat(star.slice().reverse().map((p) => [-p[0], p[1]]));
    const cr = CRATES, holes = [
      grow(-0.80, cr[0].y - CRATE.hy, cr[0].x + CRATE.hx, cr[1].y + CRATE.hy),                                   // the crates stacked to port
      grow(cr[2].x - CRATE.hx, cr[2].y - CRATE.hy, 0.80, cr[2].y + CRATE.hy),                                    // the full crate to starboard
      grow(-0.80, BUCKET.y - BUCKET.r1, BUCKET.x + BUCKET.r1, BUCKET.y + BUCKET.r1),                              // the bucket
    ];
    const floor = { id: 'floor', cut: 'deck', z: COCKPIT_Z, poly, holes,
      note: 'the bottom boards, from the stern thwart to the culling board: ' + q3(yB - yA) + ' m long, flat. Holes: the crates stacked to port, the full crate to starboard, the bucket (each grown by the walker’s radius).' };
    const areas = [floor];
    const onA = (a, x, y) => wPip([x, y], a.poly) && !a.holes.some((h) => wPip([x, y], h));
    const on = (x, y) => { if (!onA(floor, x, y)) throw new Error(RIG_FILE + ': walk: ' + q3(x) + ', ' + q3(y) + ' is not on the floor'); return { x: q3(x), y: q3(y), z: floor.z }; };
    const spawn = { x: 0.1, y: -0.9, area: 'floor' }; on(spawn.x, spawn.y);
    const g0 = tongsGeo(0), g1 = tongsGeo(1), um = uOf(TONGS.work.y);
    const RAIL = [station(um).ws - CAP_W / 2, TONGS.work.y, capZ(um)];
    const PILOT = [HELM_SEAT.x, yA + 0.03, COCKPIT_Z];
    const ymB = (BOARD.y0 + BOARD.y1) / 2, zB = capZ(uOf(ymB)) + BOARD.rise + BOARD.t;
    const cleatPos = (c) => { const u = uOf(c.y); return [q4(c.s * (station(u).ws - CAP_W / 2 + 0.01)), q4(c.y), q4(capZ(u) + 0.06)]; };
    const bitt = [0, BITT.y, q4(deckZ(uOf(BITT.y)) + BITT.h)];
    const tillerGrip = [0.06, MOTOR.y + 0.70, capZ(0) + 0.02 + 0.175];
    const sheer = sheerZ(0.5);
    const _excluded = [
      { id: 'gunwales', of: 'area', z: q3(capZ(0.5)), reason: 'the rail cap: ' + CAP_W + ' m wide, ' + q3(sheer - COCKPIT_Z) + ' m over the boards and ' + q3(sheer - DWL) +
        ' m over the water. Stepped over to board and worked over, not walked. She has no ladder: a swimmer comes aboard over it (ladderOn).', waitsOn: ['ladderOn'] },
      { id: 'bow_deck', of: 'area', z: q3(deckZ(0.9)), reason: 'the bow deck forward of y ' + q3(station(U_FD).y) + ': ' + q3(HALF - station(U_FD).y) + ' m long, drawing in to the stem, the bitt and a coil of rope on it. Reached over, not stood on.' },
      { id: 'under_the_board', of: 'area', z: COCKPIT_Z, reason: 'the boards from the culling board forward to the bow deck’s bulkhead (y ' + BOARD.y0 + ' .. ' + q3(station(U_FD).y) + '): the board crosses the gunwales ' +
        q3(zB - BOARD.t - COCKPIT_Z) + ' m over them. Stowage, not a floor.' },
      { id: 'stern', of: 'area', z: COCKPIT_Z, reason: 'abaft the stern thwart (y ' + q3(-HALF + TH) + ' .. ' + THWART.y0 + '): the fuel tank and the tiller’s swing fill it.' },
      { id: 'stern_thwart', of: 'seat', at: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), reason: 'the stern thwart (anchors.helm): the seat of whoever has the tiller, ' + q3(THWART.z - COCKPIT_Z) + ' m over the boards. A seat, not a standing surface.' },
      { id: 'washboards', of: 'washboards', reason: 'an open skiff: no side deck. The rail cap is ' + CAP_W + ' m wide and is stepped over, not walked (gunwales).' },
      { id: 'house', of: 'room', reason: 'an open boat: no house, no room, no door.' },
    ];
    const interact = [
      { id: 'helm', action: 'enter_helm', label: 'Tiller', prompt: 'Take the tiller', at: xyz(tillerGrip), reach: on(HELM_SEAT.x, yA + 0.03), area: 'floor',
        seat: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), stand: xyz(PILOT),
        note: 'she is steered from the stern thwart by the outboard’s tiller, the helmsman sitting to starboard of it. Taken from the boards forward of the thwart.' },
      { id: 'tongs', action: 'tong', label: 'Oyster tongs', prompt: 'Tong the bed', state: 'tongs', at: xyz(RAIL), reach: on(0.30, TONGS.work.y), area: 'floor',
        note: 'the starboard rail amidships: where the tongs are worked. The tonger stands on the boards and works them hand over hand over the rail' },
      { id: 'culling_board', action: 'cull', label: 'Culling board', prompt: 'Cull the catch', at: xyz([0.10, BOARD.y0, zB]), reach: on(-0.12, yB - 0.03), area: 'floor',
        note: 'the culling board across the gunwales: the lick is dumped on it, the oysters knocked apart and measured, the shell pushed back over the side' },
      { id: 'crates', action: 'stow', label: 'Oyster crates', prompt: 'Stow · take a crate', at: xyz([cr[0].x + CRATE.hx, cr[0].y, COCKPIT_Z + CRATE.h * 2]), reach: on(0.05, cr[0].y), area: 'floor' },
      { id: 'bucket', action: 'bail', label: 'Bucket', prompt: 'Bail · wash down', at: xyz([BUCKET.x, BUCKET.y, COCKPIT_Z + BUCKET.h]), reach: on(0.0, BUCKET.y), area: 'floor' },
      { id: 'outboard', action: 'tilt', label: 'Outboard', prompt: 'Tilt · lower', state: 'tilt', at: xyz([0, MOTOR.y + 0.06, capZ(0) + 0.14]), reach: on(0.0, yA + 0.03), area: 'floor',
        note: 'reached over the stern thwart: tilted clear before she takes the ground on the beds at low water' },
    ];
    const cleats = [
      { id: 'bow_1', type: 'bitt', pos: [0, q4(BITT.y), bitt[2]], note: 'the bitt on the bow deck: the painter and the anchor rode live on it' },
      { id: 'stern_port', type: 'cleat', pos: cleatPos(CLEATS[0]), note: 'the port quarter’s cleat, on the rail cap' },
      { id: 'stern_star', type: 'cleat', pos: cleatPos(CLEATS[1]), note: 'the starboard quarter’s cleat, on the rail cap' },
    ];
    return {
      schema: 'hidden-harbours/hull-walk@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, label: LABEL, kind: 'open',
      units: 'metres', frame: FRAME,
      loa_m: q3(LOA), beam_m: q3(2 * Math.max.apply(null, T.map((t) => t[0]))), bottom_m: q3(2 * Math.max.apply(null, T.map((t) => t[1]))), DWL, cockpitZ: COCKPIT_Z,
      cell: { W, H, pivot: { x: cx, y: cy }, pxPerM: PX, defaultElev: DEFAULT_ELEV, order: ORDER.slice() },
      tags: { lv: Object.assign({}, LV), ro: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice() },
      walk: { radius: R, stepTol: WALK.stepTol, rule: RULE, spawn, areas },
      house: null,
      anchors: { helm: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), pilot: xyz(PILOT),
        seats: [Object.assign({ id: 'stern_thwart' }, xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]))],
        tiller: xyz(tillerGrip), driveMounts: [xyz([0, MOTOR.y, capZ(0) + 0.02])],
        tongs: { rail: xyz(RAIL), pinRacked: xyz(g0.pin), pinWorking: xyz(g1.pin), handles: g1.shafts.map((s) => xyz(s.handle)) },
        cullingBoard: xyz([0, ymB, zB]),
        crates: CRATES.map((c, i) => Object.assign({ id: 'stack_' + (i + 1), count: c.n, full: c.full }, xyz([c.x, c.y, COCKPIT_Z]))),
        bucket: xyz([BUCKET.x, BUCKET.y, COCKPIT_Z]), fuelTank: xyz([TANK.x, TANK.y, COCKPIT_Z]),
        painter: xyz(bitt), sternEyes: [xyz(cleatPos(CLEATS[0])), xyz(cleatPos(CLEATS[1]))] },
      interact, cleats, washboards: [], _excluded,
      rock: Object.assign({}, ROCK),
      qa: { fitCheck: fitCheck() },
    };
  }

  const _at=(P,dir,opts)=>{ const o=Object.assign({}, norm(opts), {dir}); const p=projVert(P.x,P.y,P.z,camBasis(o)); return { x:p.sx, y:p.sy }; };
  function helmSeat(dir, opts){ return _at(HELM_SEAT,dir,opts); }
  // the running lights' lens points (rig metres) and where they project, for the lamp rows
  function navLens(kind, side){
    if(kind==='white'){ const u=uOf(NAV.white.y); return [NAV.white.x, NAV.white.y, capZ(u)+NAV.top+NAV.foot]; }
    const st=station(NAV.side.u); return [side*(st.ws-NAV.side.inset), st.y, st.sz+NAV.side.rise]; }
  function navMounts(dir, opts){ const pt=(v)=>_at({x:v[0],y:v[1],z:v[2]},dir,opts);
    return { port: pt(navLens('side',-1)), star: pt(navLens('side',1)), mast: pt(navLens('white')) }; }

  const HULL_OBJ = { id: HULL_ID, label: LABEL, kind: 'open', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut, bounds,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot: { x: cx, y: cy }, defaultElev: DEFAULT_ELEV, KEYLINE_DEFAULT, KEY,
    cell: { W, H, pivot: { x: cx, y: cy }, PX, defaultElev: DEFAULT_ELEV },
    schemeIds: SCHEMES.map((p) => p.id), defaultScheme: DEFAULT_SCHEME, DWL, cockpitZ: COCKPIT_Z, loa: LOA,
    DIRS: 8, order: ORDER.slice(), ROCK, rock: rockMotion, helmSeat, HELM: HELM_SEAT, station, NAV, navLens, navMounts,
    PAINTS: SCHEMES, SCHEMES, LV, RO, GHOST_ROLES,
    WEAR: wearModel(hullMatsOf(DEFAULT_SCHEME), skiffWearSpec(DEFAULT_SCHEME)), wearFaces: () => WF.map((f) => tagged(f)),
    wearMats: (id, wear) => wearMatsFor(id, wear || {}) };
  // the global carries the default hull's members under the same names
  root.OysterSkiffIso = Object.assign({ hullIds: [HULL_ID], defaultHull: HULL_ID }, HULL_OBJ);
  root.OysterSkiffIso.byId = (id) => (id === HULL_ID ? root.OysterSkiffIso : null);
})(typeof globalThis!=='undefined'?globalThis:window);
