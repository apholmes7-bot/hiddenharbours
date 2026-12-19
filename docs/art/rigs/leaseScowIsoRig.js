/* Parametric ISO lease work scow, on the hull layout (docs/art/hull-layout-spec.md): one rig for the hull, her
   gear and the walk.
   A shellfish lease's work scow, 8.0 m x 3.0 m: a flat-bottomed, wall-sided, square-ended scow of welded
   plate, painted. Her bottom rakes up at the bow to a tall square apron with two push knees and a roller on
   it, and a little at the stern to a low plumb transom. A flat plate working deck inside a low coaming, the
   full length of her. An outboard on the transom, a helm box and a fuel tank in the stern; a small slewing
   davit at the starboard rail forward and a capstan beside it for the moorings; and the deck loaded for a
   day on the lease: concrete mooring anchors, two bundles of lease buoys, coils of rope, two reels of sock
   netting on their stand. The anchors, the buoys and the sock netting leave the deck as they are laid.
   Cell 340x234, pivot (170,132), 8 dirs, 45deg steps, 40deg camera, upper-left key, flat stepped tones (no
   paint dithers), no outline ring (ADR 0031: KEYLINE_DEFAULT false; render(dir,{outline:true}) is the A/B),
   depth-edge darkening kept, NO AA. 32 px = 1 m.

   THE HULL (hull id 'lease_scow', through byId): an OPEN boat.
     levels  main_deck  the working deck and everything standing on it
             hull       shell, bulwark, rail cap, bitts, the bow roller, the outboard
             rigging    the davit's arm and fall (the part that moves with the work)
     cut     'deck'     nothing lifts: an open boat with nothing over her
     state   davit      0..1: the davit's arm from inboard over the deck to out over the starboard side
             anchorsLaid, buoysLaid, socksLaid   0..1 each: the share of that cargo already laid on the lease.
                        0 is the loaded deck (four anchors, two bundles, two full reels), 1 is none left
             tilt       0..1: the outboard from down to tilted clear
     paint   SCHEMES / matsFor(scheme): topsides, rail cap and sheer strake, bottom, the bulwark's inside
     wear    opts.wear {grime,finish,paint} (docs/art/boat-wear-and-upkeep.md): opt-in and additive. Three mark
             materials (dmud on the deck; hscum, scuff on the topsides) follow the twelve hull slots: 12
             become 15. WEAR, wearFaces(), wearMats(scheme, wear) publish the model.
   The walk is written to her walk file by the hull-walk writer, never by hand. */
(function (root) {
  const PX = 32, S = 32;                 // px per metre / projection scale
  const W = 340, H = 234, cx = 170, cy = 132;   // cell + pivot (= projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;               // camera elevation, degrees above the horizon
  const KEYLINE_DEFAULT = false;         // ADR 0031: no outline ring
  const KEY = '#0d1418';                 // the retired ring's colour, kept for the A/B
  const ROCK = { frames: 8, rollA: 2.4, pitchA: 1.2, heaveA: 1.0, period: 2.8 };   // a flat raft of a hull: she barely rolls
  function rockMotion(i, frames){        // one frame of the rock cycle -> {roll,pitch,heave}
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }

  // ---- ramps, dark -> light. Every one is a fleet ramp, copied value for value (the source rig is named) ----
  const HULLW = ['#7c848a','#9aa2a6','#b7bfbf','#d0d7d4','#e4e9e3','#f0f3ed','#f9fbf5'];   // lobsterBoatIsoRig HULL: white paint, sock netting
  const DECKF = ['#5f655f','#767c73','#8d9289','#a2a79d','#b6bbb0','#c8ccc2'];             // lobsterBoatIsoRig DECKF: grey paint inside
  const BLUE  = ['#0f2f57','#194d84','#2668a9','#3a81c6','#579ad9'];                       // lobsterBoatIsoRig BLUE
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];             // lobsterBoatIsoRig STEEL: davit, capstan, roller
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];   // doryMotorRig MOTO: the outboard, bitts, iron
  const OXIDE = ['#3e1610','#5a2218','#7a3022','#96402c','#a8452f','#bd5d45','#d07c63'];   // doryIsoRig harbour-white trim: red oxide
  const OCHRE = ['#5c4a1e','#7a6228','#987c34','#b59644','#cdae5a','#dec274','#ead492'];   // doryIsoRig tar-black trim: machinery yellow
  const GREEN = ['#12261a','#183524','#20472f','#2b5b3c','#39714c','#4c8760','#659c78'];   // doryIsoRig dory-buff trim
  const GREY  = ['#33393f','#444c53','#586169','#6d777f','#848e95','#9ca5aa','#b5bcbf'];   // doryIsoRig squall-grey paint: workboat grey, concrete
  const TAR   = ['#0b0c0e','#121417','#1a1d21','#24282d','#2f353b','#3d444b','#4f575e'];   // doryIsoRig tar-black paint
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // doryIsoRig ROPE
  const RUST  = ['#4a100e','#7c1a15','#a8241b','#cf3626','#e2573c'];                       // fishToteRig RUST: the fuel tank
  const ORNG  = ['#6a2610','#903414','#b8461a','#d75e26','#ee7c3e'];                       // skiffMotorRig ORNG: lease buoys

  // ---- the paint axis (hull-layout spec §5). A scheme sets four ramps: the topsides (hull), the rail cap and
  // sheer strake (stripe), the bottom and boot (bottom), and the inside (inner). A five-step ramp sits one step
  // down (off -1). Every paint is flat: dith 0.
  const SCHEMES = [
    { id: 'lease-grey', label: 'LEASE GREY', note: 'Workboat grey topsides and coaming, a bare alloy rail cap, a black bottom: the plain working scow.',
      hull: GREY, stripe: STEEL, bottom: TAR, inner: GREY },
    { id: 'bare-alloy', label: 'BARE ALLOY', note: 'Unpainted welded alloy all over, a black bottom.',
      hull: STEEL, stripe: STEEL, bottom: TAR, inner: STEEL },
    { id: 'oxide-red', label: 'OXIDE RED', note: 'Red oxide topsides, a grey rail cap and coaming, a black bottom.',
      hull: OXIDE, stripe: GREY, bottom: TAR, inner: GREY },
    { id: 'spruce-green', label: 'SPRUCE GREEN', note: 'Dark green topsides, a grey rail cap, red oxide bottom, grey-green inside.',
      hull: GREEN, stripe: GREY, bottom: OXIDE, inner: DECKF },
    { id: 'safety-yellow', label: 'SAFETY YELLOW', note: 'Machinery yellow topsides, a black rail cap, a black bottom, grey inside.',
      hull: OCHRE, stripe: TAR, bottom: TAR, inner: GREY },
  ];
  const DEFAULT_SCHEME = 'lease-grey';
  const SCHEME_BY = {}; SCHEMES.forEach(p => { SCHEME_BY[p.id] = p; });
  const HULL_MATS = ['hull','stripe','bottom','inner','plate','steel','dark','rope','buoy','block','sock','tank'];
  const offOf = (r) => (r.length < 7 ? -1 : 0);
  const slot = (r, off) => ({ ramp: r, off: off == null ? offOf(r) : off, dith: 0 });
  function hullMatsOf(key){ const P = SCHEME_BY[key];
    return { hull: slot(P.hull), stripe: slot(P.stripe), bottom: slot(P.bottom), inner: slot(P.inner, P.inner.length < 7 ? 0 : 0), plate: slot(STEEL, -2), steel: slot(STEEL, 0),
      dark: slot(MOTO, 0), rope: slot(ROPE, -1), buoy: slot(ORNG, -1), block: slot(GREY, 0), sock: slot(HULLW, 0), tank: slot(RUST, -1) }; }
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
  // her wear. A lease scow carries the bottom about on her deck: every anchor and line comes aboard muddy. Her
  // finish is her paint (topsides, rail, the bulwark's inside: dull, then chalky); her grime is drawn where the work
  // is: mud on the deck in the lane the gear is dragged along (dmud), a scum line along the topsides over the boot
  // (hscum); her paint wear is scuffs on the topsides where she lies alongside the lease's lines and the wharf
  // (scuff). No grime slot owns a whole surface: dirt is a shape, never a shade over everything.
  function skiffWearSpec(key){
    return { own: { hull:['finish','paint'], stripe:['finish','paint'], inner:['finish','paint'] }, marks: SKIFF_MARKS }; }
  const SKIFF_MARKS = [
    { mat:'dmud', track:'grime', from:1, over:'plate', note:'mud on the deck: in the lane between the gear, where the anchors and lines are dragged to the davit',
      stain:(s,O)=>wTint(O.plate.ramp, skiffPool(), 'muck', WEAR_RULE.film.muck[s-1]) },
    { mat:'hscum', track:'grime', from:2, over:'hull', note:'the scum line along the topsides over the boot',
      stain:(s,O)=>wTint(O.hull.ramp, skiffPool(), 'scum', WEAR_RULE.film.scum[s-1]) },
    { mat:'scuff', track:'paint', from:1, over:'hull', note:'scuffs on the topsides: the starboard side under the davit, the port side where she lies alongside',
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
  // A flat bottom: the chine is the bottom's edge. Wall-sided and square; the bottom rakes up to the bow apron and
  // a little to the transom.
  const L = 8.0, HALF = L/2, TH = 0.05;
  const DWL = 0.30, DECK = 0.55, FLOOR = DECK;          // the working deck: watertight, 0.25 m over the waterline
  const NSEG = 32, U_FD = 1;
  const RAKE = 0.45;                                    // the apron's head stands this far ahead of its foot
  const T = [
    [1.46,1.40,0.85,0.22],
    [1.50,1.44,0.85,0.03],
    [1.50,1.45,0.85,0.00],
    [1.50,1.45,0.85,0.00],
    [1.50,1.45,0.85,0.00],
    [1.50,1.45,0.85,0.00],
    [1.50,1.45,0.88,0.00],
    [1.48,1.42,0.96,0.12],
    [1.42,1.34,1.10,0.50],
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
  const rake = (u) => u<=0.8 ? 0 : RAKE*Math.pow((u-0.8)/0.2,1.6);
  // a point of the topsides: side +/-1, g 0 (chine) -> 1 (sheer); inset draws it in toward the centreline
  function skin(side,u,g,inset){ const st=station(u);
    return [ side*Math.max(0,lerp(st.wc,st.ws,g)-(inset||0)), st.y-rake(u)*(1-g), lerp(st.cz,st.sz,g) ]; }
  function skinZ(side,u,z,inset){ const st=station(u); return skin(side,u,(z-st.cz)/(st.sz-st.cz),inset); }
  const halfAt = (u,z) => { const st=station(u); return lerp(st.wc,st.ws,clamp01((z-st.cz)/(st.sz-st.cz))); };
  const sheerZ = (u) => station(u).sz;
  const CAP = 0.012, CAP_W = 0.14;                      // the rail cap: this far over the sheer, this wide
  const capZ = (u) => sheerZ(u)+CAP;
  const floorZ = (u) => DECK;
  // the topsides' bands at a station, by height: the boot (the bottom's paint, to 0.03 m over the waterline), the
  // topsides, the sheer strake
  function bandsAt(u){ const st=station(u), zb=Math.max(st.cz, Math.min(DWL+0.03, st.sz-0.20));
    return [st.cz, zb, st.sz-0.08, st.sz]; }
  const BAND_MAT = ['bottom','hull','stripe'], BAND_B = [-0.4, 0, 0.3];

  // ---- the gear ----
  const MOTOR = { y: -HALF-0.05, maxDeg: 62 };                        // the tilt hinge, on the transom's top
  const HELMBOX = { x: 0.62, y: -3.50, hx: 0.30, hy: 0.22, h: 0.45 }; // the helm box: a locker, and the seat of whoever has the tiller
  const TANK = { x: -0.62, y: -3.55, hx: 0.16, hy: 0.22, h: 0.26 };
  const BLOCK = { h: 0.25, hz: 0.34 };                                // a concrete mooring anchor: 0.50 m square, 0.34 m high, an iron eye cast in
  const BLOCKS = [ [-1.08,-2.70], [-0.52,-2.70], [-1.08,-2.08], [-0.52,-2.08] ];
  const BUOY = { r: 0.17, h: 0.36, pitch: 0.37 };
  const BUNDLES = [ { x: 1.02, y: -2.55, nx: 2, ny: 2 }, { x: -1.02, y: -0.45, nx: 2, ny: 2 } ];
  const COILS = [ { x: 1.02, y: -1.45, ro: 0.32, ri: 0.13, n: 2 }, { x: 1.02, y: -0.62, ro: 0.28, ri: 0.11, n: 1 } ];
  const REEL = { x: -0.98, hx: 0.24, r: 0.27, rf: 0.33, z: DECK+0.48 };
  const REELS = [ 1.05, 1.85 ];                                       // the two reels' axles (y), on one stand along the port bulwark
  const DAVIT = { x: 1.18, y: 1.45, base: 0.14, post: 1.75, arm: 1.05, tube: 0.045, fall: 0.80 };
  const CAPSTAN = { x: 0.55, y: 2.55, r: 0.15, h: 0.46 };
  const ROLLER = { hw: 0.22, r: 0.07 };
  const BITTS = [ { id:'bow_port', s:-1, y:3.35 }, { id:'bow_star', s:1, y:3.35 }, { id:'stern_port', s:-1, y:-3.55 }, { id:'stern_star', s:1, y:-3.55 } ];
  const HELM_SEAT = { x: HELMBOX.x, y: HELMBOX.y, z: DECK+HELMBOX.h };
  // running lights: red and green bolted flush on her topsides forward, under the sheer where the apron's rise starts
  // (the lamp kit's flush fittings, placed by the bake from these points); the all-round white is the kit's lantern on a
  // steel pole stepped on her deck aft, between the tank and the outboard's well, clear of the tiller's sweep to the helm
  // box. top = the pole's top over her deck.
  const NAV = { side: { u: 0.80, inset: 0.08, rise: 0.05 }, white: { x: -0.30, y: -3.78 }, top: 2.05, poleHalf: 0.022, foot: 0.18 };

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

  (function build(){
    // ---- the shell: the flat bottom, the topsides in three bands, the bulwark's inside, the rail cap ----
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG; SEC='hull';
      face([skin(-1,u0,0,0.03),skin(-1,u1,0,0.03),skin(1,u1,0,0.03),skin(1,u0,0,0.03)],'bottom',-1.0,0,[0,0,-1]); }   // drawn in 3 cm under the chine: its edge does not peek past the boot
    for(const side of [-1,1]){
      const out=[side,0.05,-0.1];
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG, z0=bandsAt(u0), z1=bandsAt(u1);
        SEC='hull';
        for(let k=0;k<3;k++){ if(z0[k+1]-z0[k]<1e-6 && z1[k+1]-z1[k]<1e-6) continue;
          face([skinZ(side,u0,z0[k]),skinZ(side,u1,z1[k]),skinZ(side,u1,z1[k+1]),skinZ(side,u0,z0[k+1])],BAND_MAT[k],BAND_B[k],0,out); }
        SEC='lining';
        face([skinZ(side,u0,DECK,TH),skinZ(side,u1,DECK,TH),skin(side,u1,1,TH),skin(side,u0,1,TH)],'inner',-0.4,0,[-side,0,0.2]);
        SEC='cap';
        const a=skin(side,u0,1), b=skin(side,u1,1), zc0=capZ(u0), zc1=capZ(u1);
        face([[a[0]+side*0.015,a[1],zc0],[b[0]+side*0.015,b[1],zc1],[b[0]-side*CAP_W,b[1],zc1],[a[0]-side*CAP_W,a[1],zc0]],'stripe',0.3,0.02,[0,0,1]);
      }
    }
    // ---- the transom: plumb, banded as the sides; its inside; its cap; the motor board ----
    SEC='transom';
    { const zt=bandsAt(0);
      for(let k=0;k<3;k++) face([skinZ(-1,0,zt[k]),skinZ(1,0,zt[k]),skinZ(1,0,zt[k+1]),skinZ(-1,0,zt[k+1])],BAND_MAT[k],BAND_B[k]-0.2,0,[0,-1,0]);
      SEC='lining';
      const a=skinZ(1,0,DECK,TH)[0], b=skin(1,0,1,TH)[0];
      face([[-a,-HALF+TH,DECK],[a,-HALF+TH,DECK],[b,-HALF+TH,sheerZ(0)],[-b,-HALF+TH,sheerZ(0)]],'inner',-0.2,0,[0,1,0.2]);
      SEC='cap';
      const hw=station(0).ws+0.015, zc=capZ(0);
      face([[-hw,-HALF-0.015,zc],[hw,-HALF-0.015,zc],[hw,-HALF+TH+0.09,zc],[-hw,-HALF+TH+0.09,zc]],'stripe',0.3,0.025,[0,0,1]);
      SEC='rail_fit';
      box([0,-HALF-0.02,sheerZ(0)-0.16],[0.24,0.02,0.17],'plate',0.2,0.01); }
    // ---- the bow apron: square across, raked; its inside; its cap; the roller on it ----
    SEC='stem';
    { const zs=bandsAt(1);
      for(let k=0;k<3;k++){ if(zs[k+1]-zs[k]<1e-6) continue;
        face([skinZ(-1,1,zs[k]),skinZ(1,1,zs[k]),skinZ(1,1,zs[k+1]),skinZ(-1,1,zs[k+1])],BAND_MAT[k],BAND_B[k],0.005,[0,1,-0.3]); }
      SEC='lining';
      const a=skinZ(1,1,DECK,TH), b=skin(1,1,1,TH);
      face([[-a[0],a[1]-TH,DECK],[a[0],a[1]-TH,DECK],[b[0],b[1]-TH,sheerZ(1)],[-b[0],b[1]-TH,sheerZ(1)]],'inner',-1.2,0,[0,-1,0.2]);
      SEC='cap';
      const t=skin(1,1,1), zc=capZ(1);
      face([[-t[0]-0.015,t[1]+0.015,zc],[t[0]+0.015,t[1]+0.015,zc],[t[0]+0.015,t[1]-TH-0.10,zc],[-t[0]-0.015,t[1]-TH-0.10,zc]],'stripe',0.3,0.025,[0,0,1]);
      SEC='rail_fit';
      for(const sx of [-1,1]){ const a=skinZ(1,1,station(1).cz+0.04), b=skin(1,1,1);   // the push knees: two rubber-faced posts down the apron
        tube([sx*0.72,a[1]+0.05,a[2]],[sx*0.72,b[1]+0.05,b[2]-0.02],0.075,'dark',0.2,0); }
      for(const sx of [-1,1]) box([sx*(ROLLER.hw+0.03),t[1]-0.04,zc+0.07],[0.025,0.07,0.07],'dark',0.2,0);
      prism([-ROLLER.hw,t[1]-0.04,zc+0.09],[ROLLER.hw,t[1]-0.04,zc+0.09],ROLLER.r,6,'steel',0.4,0); }
    // ---- the deck: flat plate, one tone ----
    SEC='deck';
    { const XS=[-9,-0.90,-0.30,0.30,0.90,9];
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, p0=skinZ(1,u0,DECK,TH), p1=skinZ(1,u1,DECK,TH);
        const y0=i===0?-HALF+TH:p0[1], y1=i===NSEG-1?p1[1]-TH:p1[1], h0=p0[0], h1=p1[0];
        for(let k=0;k<5;k++){ const a0=Math.max(-h0,XS[k]), b0=Math.min(h0,XS[k+1]), a1=Math.max(-h1,XS[k]), b1=Math.min(h1,XS[k+1]);
          if(b0-a0<1e-6 && b1-a1<1e-6) continue;
          face([[a0,y0,DECK],[Math.max(a0,b0),y0,DECK],[Math.max(a1,b1),y1,DECK],[a1,y1,DECK]],'plate',0,0,[0,0,1]); } } }
    // ---- the bitts: a pair of posts and a cross pin at each corner ----
    SEC='rail_fit';
    for(const c of BITTS){ const u=uOf(c.y), x=c.s*(station(u).ws-TH-0.12);
      box([x,c.y,DECK+0.17],[0.05,0.05,0.17],'dark',0.2,0);
      box([x,c.y,DECK+0.27],[0.05,0.14,0.03],'dark',0.8,0.005); }
    // ---- the all-round white's pole, stepped on her deck aft ----
    tube([NAV.white.x,NAV.white.y,DECK],[NAV.white.x,NAV.white.y,DECK+NAV.top],NAV.poleHalf,'steel',0.3,0);
    // ---- the helm box and the fuel tank ----
    SEC='helm';
    box([HELMBOX.x,HELMBOX.y,DECK+HELMBOX.h/2],[HELMBOX.hx,HELMBOX.hy,HELMBOX.h/2],'inner',0.2,0);
    box([HELMBOX.x,HELMBOX.y,DECK+HELMBOX.h+0.015],[HELMBOX.hx+0.02,HELMBOX.hy+0.02,0.015],'plate',0.6,0);
    SEC='tank';
    box([TANK.x,TANK.y,DECK+TANK.h/2],[TANK.hx,TANK.hy,TANK.h/2],'tank',0,0);
    box([TANK.x-0.05,TANK.y+0.08,DECK+TANK.h+0.015],[0.04,0.04,0.015],'dark',0.5,0);
    // ---- the rope coils ----
    SEC='coil';
    for(const c of COILS) for(let k=0;k<c.n;k++){ const z0=DECK+k*0.09;
      for(let i=0;i<10;i++){ const a=2*Math.PI*i/10, a2=2*Math.PI*(i+1)/10, P=(r,t,z)=>[c.x+r*Math.cos(t),c.y+r*Math.sin(t),z];
        face([P(c.ro,a,z0),P(c.ro,a2,z0),P(c.ro,a2,z0+0.09),P(c.ro,a,z0+0.09)],'rope',-0.6,0,[Math.cos((a+a2)/2),Math.sin((a+a2)/2),0]); }
      if(k===c.n-1) ring([c.x,c.y,z0+0.09],[1,0,0],[0,1,0],c.ri,c.ro,10,'rope',0.4,0,[0,0,1]); }
    // ---- the sock-netting reels: two on one stand, their axles athwartships ----
    SEC='reel';
    { const y0=REELS[0]-0.40, y1=REELS[REELS.length-1]+0.40;
      for(const sx of [-1,1]){ const x=REEL.x+sx*(REEL.hx+0.07);
        box([x,(y0+y1)/2,DECK+0.03],[0.03,(y1-y0)/2,0.03],'dark',0.2,0);                                   // the stand's foot
        for(const y of REELS){ tube([x,y-0.24,DECK+0.05],[x,y,REEL.z],0.025,'dark',0.2,0); tube([x,y+0.24,DECK+0.05],[x,y,REEL.z],0.025,'dark',-0.4,0); } }
      for(const y of REELS){
        prism([REEL.x-REEL.hx,y,REEL.z],[REEL.x+REEL.hx,y,REEL.z],0.09,6,'steel',-0.8,0);                   // the bare drum
        for(const sx of [-1,1]) prism([REEL.x+sx*REEL.hx,y,REEL.z],[REEL.x+sx*(REEL.hx+0.03),y,REEL.z],REEL.rf,8,'steel',-0.4,0); } }
    // ---- the capstan: a waisted drum on a base ----
    SEC='capstan';
    { const C=CAPSTAN, z=DECK;
      prism([C.x,C.y,z],[C.x,C.y,z+0.08],C.r+0.06,8,'dark',0.2,0);
      prism([C.x,C.y,z+0.08],[C.x,C.y,z+C.h-0.07],C.r-0.03,8,'steel',-0.2,0);
      prism([C.x,C.y,z+C.h-0.07],[C.x,C.y,z+C.h],C.r+0.04,8,'steel',0.6,0); }
    // ---- the davit's foot and post (the arm slews: davitFaces) ----
    SEC='davit_post';
    box([DAVIT.x,DAVIT.y,DECK+0.04],[DAVIT.base,DAVIT.base,0.04],'dark',0.2,0);
    tube([DAVIT.x,DAVIT.y,DECK+0.08],[DAVIT.x,DAVIT.y,DECK+DAVIT.post],DAVIT.tube,'steel',-0.2,0);
  })();

  // ---- the parts that move ----
  // the outboard: built hanging plumb on its hinge, then tilted about the hinge (a beam axis) by tilt * maxDeg
  function motorFaces(t, out){ const save=[OUT,SEC]; const tmp=[]; OUT=tmp; SEC='motor';
    const a=clamp01(t)*MOTOR.maxDeg*DEG, ca=Math.cos(a), sa=Math.sin(a), hy=MOTOR.y, hz=capZ(0)+0.02;
    box([0,0.035,-0.12],[0.13,0.035,0.15],'dark',-0.6,0);                    // the clamp bracket, over the transom
    box([0,-0.07,-0.38],[0.06,0.07,0.42],'dark',0,0);                        // the leg
    box([0,-0.12,-0.78],[0.04,0.19,0.04],'dark',0.4,0);                      // the cavitation plate and gearcase
    box([0,-0.12,-0.91],[0.02,0.08,0.09],'dark',-0.4,0);                     // the skeg
    box([0,-0.12,0.21],[0.16,0.23,0.16],'dark',1.2,0);                       // the cowl
    box([0,-0.12,0.08],[0.165,0.235,0.035],'steel',-0.4,0);                  // the cowl's band
    tube([0,0.07,0.12],[0.06,0.66,0.19],0.025,'dark',0.4,0);                 // the tiller arm
    tube([0.06,0.66,0.19],[0.075,0.82,0.21],0.033,'dark',-0.6,0);            // its grip
    for(const f of tmp){ f.v=f.v.map(([x,y,z])=>[x, hy+y*ca+z*sa, hz-y*sa+z*ca]); out.push(f); }
    OUT=save[0]; SEC=save[1]; return out; }
  // the cargo that is laid on the lease: what is left of it on deck. A share laid of 0 is the loaded deck.
  const leftOf = (laid, n) => Math.round((1-clamp01(laid))*n);
  function cargoFaces(st, out){ const save=[OUT,SEC]; OUT=out;
    SEC='anchor';                                                             // concrete blocks, an iron eye cast in each
    for(const [x,y] of BLOCKS.slice(0,leftOf(st.anchorsLaid,BLOCKS.length))){
      box([x,y,DECK+BLOCK.hz/2],[BLOCK.h,BLOCK.h,BLOCK.hz/2],'block',-1.4,0);
      box([x,y,DECK+BLOCK.hz+0.045],[0.04,0.11,0.045],'dark',0.2,0.004); }
    SEC='buoy';                                                               // lease buoys stood on end and lashed together
    for(const B of BUNDLES.slice(0,leftOf(st.buoysLaid,BUNDLES.length))){
      for(let i=0;i<B.nx;i++) for(let j=0;j<B.ny;j++){ const x=B.x+(i-(B.nx-1)/2)*BUOY.pitch, y=B.y+(j-(B.ny-1)/2)*BUOY.pitch;
        prism([x,y,DECK],[x,y,DECK+BUOY.h*0.72],BUOY.r,8,'buoy',0,0);
        prism([x,y,DECK+BUOY.h*0.72],[x,y,DECK+BUOY.h],BUOY.r,8,'buoy',0.6,0,BUOY.r*0.45); }
      const hx=(B.nx*BUOY.pitch)/2+0.012, hy=(B.ny*BUOY.pitch)/2+0.012;
      box([B.x,B.y,DECK+BUOY.h*0.42],[hx,hy,0.03],'rope',-0.4,0); }
    SEC='sock';                                                               // the netting on each drum
    for(const y of REELS.slice(0,leftOf(st.socksLaid,REELS.length)))
      prism([REEL.x-REEL.hx+0.005,y,REEL.z],[REEL.x+REEL.hx-0.005,y,REEL.z],REEL.r,8,'sock',-0.4,0);
    OUT=save[0]; SEC=save[1]; return out; }
  // the davit: the arm slews about the post from inboard (over the deck, toward the centreline) to out over the side
  function davitGeo(t){ const D=DAVIT, a=lerp(180,0,clamp01(t))*DEG, top=[D.x,D.y,DECK+D.post], dir=[Math.cos(a),-Math.sin(a),0];
    const tip=v_add(top,v_add(v_mul(dir,D.arm),[0,0,0.18])), knee=v_add(top,[0,0,-0.45]), mid=v_add(top,v_add(v_mul(dir,D.arm*0.55),[0,0,0.10]));
    return { top, tip, knee, mid, hook:[tip[0],tip[1],tip[2]-D.fall], dir }; }
  function davitFaces(t, out){ const save=[OUT,SEC]; OUT=out; SEC='davit'; const D=DAVIT, g=davitGeo(t);
    tube(g.top,g.tip,D.tube,'steel',0.2,0);                                   // the arm
    tube(g.knee,g.mid,0.03,'steel',-0.6,0);                                   // its brace
    box(g.tip,[0.05,0.05,0.05],'dark',0.2,0.004);                             // the sheave
    tube([g.tip[0],g.tip[1],g.tip[2]-0.05],[g.hook[0],g.hook[1],g.hook[2]+0.10],0.016,'rope',0,0);   // the fall
    box([g.hook[0],g.hook[1],g.hook[2]+0.05],[0.045,0.045,0.06],'dark',0.2,0);                       // the hook block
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
    for(const st of [{davit:0,tilt:0},{davit:1,tilt:1},{davit:0.5,tilt:0},{davit:0.25},{davit:0.75}]) for(const f of faceList(st)) for(const p of f.v){
      const q=projVert(p[0],p[1],p[2],B); if(q.sx<x0)x0=q.sx; if(q.sx>x1)x1=q.sx; if(q.sy<y0)y0=q.sy; if(q.sy>y1)y1=q.sy; }
    return { x0, y0, x1, y1 };
  }

  // ==================================================================================================
  // THE HULL LAYOUT (docs/art/hull-layout-spec.md). faceList() gives the faces in build order with the spec's
  // tags, from the section each was drawn in.
  // ==================================================================================================
  const HULL_ID = 'lease_scow', RIG_FILE = 'leaseScowIsoRig.js', EXPORT_SYMBOL = 'LeaseScowIso', LABEL = 'Lease scow 26';
  const LV = { hull: 0, main_deck: 1, house: 2, bridge: 3, below: 4, rigging: 5, foredeck: 6, top: 7 };
  const RO = { shell: 0, wall: 1, roof: 2, lining: 3, part: 4, floor: 5, fit: 6, tall: 7, trim: 8, rig: 9 };
  const GHOST_ROLES = ['shell', 'wall', 'roof', 'lining', 'part', 'tall', 'trim'];
  // section -> [level, role]
  const SECTIONS = { hull: ['hull', 'shell'], transom: ['hull', 'shell'], stem: ['hull', 'shell'], lining: ['hull', 'lining'], cap: ['hull', 'trim'], rail_fit: ['hull', 'fit'],
    motor: ['hull', 'fit'], deck: ['main_deck', 'floor'], helm: ['main_deck', 'fit'], tank: ['main_deck', 'fit'], anchor: ['main_deck', 'fit'], buoy: ['main_deck', 'fit'], sock: ['main_deck', 'fit'],
    coil: ['main_deck', 'fit'], reel: ['main_deck', 'fit'], capstan: ['main_deck', 'fit'], davit_post: ['main_deck', 'tall'], davit: ['rigging', 'rig'] };
  const ORDER = ['N','NE','E','SE','S','SW','W','NW'];
  const FRAME = 'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  // the walker: radius = the largest collider of character rig 10.3's cast (0.23 m), stepTol = v3's, as on every layout hull
  const WALK = { radius: 0.23, stepTol: 0.34 };
  const RULE = 'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. ' +
    'Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; ' +
    'cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';
  const COCKPIT_Z = DECK, LOA = L;

  // ---- WEAR MARKS (docs/art/boat-wear-and-upkeep.md). The deck's marks lie on the deck's own plane, each a flat
  // shape with slanted ends, proud of it by WEAR_LIFT in depth only. The topsides' marks lie on the twisted quads
  // of the topsides band (wMark), lifted toward the sea.
  (function buildWear(){
    const put = (f, sec) => { f.sec = sec; WF.push(f); };
    const dk = (mat, poly, b) => put({ v: facing(poly.map((p) => [p[0], p[1], DECK]), [0,0,1]), mat, b: b || 0, db: WEAR_LIFT }, 'deck');
    dk('dmud', [[-0.20,-1.72],[0.28,-1.80],[0.28,-0.28],[-0.20,-0.20]], 0);
    // the topsides band: per segment, a patch from share t0 to t1 of the band's height, from y0 to y1
    function hpiece(side, mat, y0, y1, t0, t1){ const out=[side,0.05,-0.1];
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, a=Math.max(uOf(y0),u0), b=Math.min(uOf(y1),u1); if(b-a<1e-6) continue;
        const z0=bandsAt(u0), z1=bandsAt(u1);
        const raw=[skinZ(side,u0,z0[1]),skinZ(side,u1,z1[1]),skinZ(side,u1,z1[2]),skinZ(side,u0,z0[2])], v=facing(raw,out), rev=v!==raw;
        const sa=(a-u0)/(u1-u0), sb=(b-u0)/(u1-u0), st=[[sa,t0],[sb,t0],[sb,t1],[sa,t1]].map(([s,t])=>[s, rev ? 1-t : t]);
        put(wMark({ v, b: BAND_B[1], db: 0 }, st, mat, out), 'hull'); } }
    hpiece( 1,'hscum',-2.60,-1.20,0.04,0.62); hpiece(-1,'hscum',-0.20, 1.40,0.04,0.62);
    hpiece( 1,'scuff', 0.60, 2.20,0.36,0.96); hpiece(-1,'scuff',-2.60,-1.00,0.36,0.96);
  })();

  function stateOf(o) { o = (o && typeof o === 'object') ? o : {};
    return { davit: clamp01(+o.davit || 0), anchorsLaid: clamp01(+o.anchorsLaid || 0), buoysLaid: clamp01(+o.buoysLaid || 0), socksLaid: clamp01(+o.socksLaid || 0), tilt: clamp01(+o.tilt || 0), wear: o.wear != null && o.wear !== false }; }
  function tagged(f, it) { const t = SECTIONS[f.sec]; const o = { v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, lv: LV[t[0]], ro: RO[t[1]], it: !!it };
    if (f.tag) o.tag = f.tag; return o; }
  const _pc = {};
  function faceList(state) { const s = stateOf(state), out = [];
    for (const f of F) out.push(tagged(f));
    const mk = 'm' + s.tilt; if (!_pc[mk]) _pc[mk] = motorFaces(s.tilt, []);
    for (const f of _pc[mk]) out.push(tagged(f));
    const ck = 'c' + [s.anchorsLaid, s.buoysLaid, s.socksLaid].map((v, i) => leftOf(v, [BLOCKS, BUNDLES, REELS][i].length)).join(''); if (!_pc[ck]) _pc[ck] = cargoFaces(s, []);
    for (const f of _pc[ck]) out.push(tagged(f));
    const tk = 'd' + s.davit; if (!_pc[tk]) _pc[tk] = davitFaces(s.davit, []);
    for (const f of _pc[tk]) out.push(tagged(f));
    if (s.wear) for (const f of WF) out.push(tagged(f));                                          // the wear marks, last
    return out; }
  function partFaces(id, state) { const s = stateOf(state);
    if (id === 'outboard') return motorFaces(s.tilt, []).map((f) => tagged(f));
    if (id === 'davit') return davitFaces(s.davit, []).map((f) => tagged(f));
    if (id === 'cargo') return cargoFaces(s, []).map((f) => tagged(f));
    return []; }
  function interiorFaces() { return []; }
  function doorFaces() { return []; }
  function fitCheck(tol) { return { tol: tol == null ? 0.01 : tol, faces: 0, outside: 0, worst: 0, note: 'an open boat: no room faces to check' }; }
  const CUTAWAY = { ghost: { deck: [] }, gate: { deck: [] }, shows: { deck: null },
    note: 'gate lists are complete lift sets in ghost’s vocabulary (whole levels, or level:role). deck lifts nothing: an open boat with nothing over her.' };
  function geometry() { const g0 = davitGeo(0), g1 = davitGeo(1);
    return {
      schema: 'hidden-harbours/hull-geometry@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, units: 'metres', frame: FRAME,
      ids: Object.assign({}, LV), roles: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice(), dwlZ: DWL,
      levels: [
        { id: 'main_deck', deck: 'working_deck', sole: COCKPIT_Z, ceil: null, kind: 'open', soleZ: COCKPIT_Z, ceilingZ: null,
          ceiling: { kind: 'open', lid: null, note: 'an open scow: the deck is under the sky' } },
      ],
      cutaway: JSON.parse(JSON.stringify(CUTAWAY)),
      parts: [
        { id: 'outboard', group: 'state', state: 'tilt', lv: 'hull', ro: 'fit', hinge: v3([0, MOTOR.y, capZ(0) + 0.02]), axis: [1, 0, 0], maxDeg: MOTOR.maxDeg,
          note: 'the tiller outboard on the transom: tilt 0..1 swings it about hinge through maxDeg, the leg aft and up clear of the bottom. partFaces(\'outboard\', state) gives it alone' },
        { id: 'davit', group: 'state', state: 'davit', lv: 'rigging', ro: 'rig', post: v3(g0.top), slewAxis: [0, 0, 1], slewDeg: [180, 0], hookInboard: v3(g0.hook), hookOut: v3(g1.hook),
          note: 'the davit’s arm, brace, sheave, fall and hook: davit 0..1 slews it about the post from inboard over the deck, round by the bow, to out over the starboard side. partFaces(\'davit\', state); the post and foot stay (main_deck, tall)' },
        { id: 'cargo', group: 'state', state: 'anchorsLaid, buoysLaid, socksLaid', lv: 'main_deck', ro: 'fit', anchors: BLOCKS.length, bundles: BUNDLES.length, reels: REELS.length,
          note: 'the cargo that is laid on the lease: the mooring anchors, the buoy bundles, the netting on the two reels. Each share laid (0..1) takes them off the deck from the last listed to the first: the count left is round((1 - laid) x n). partFaces(\'cargo\', state) gives what is left. The coils of rope, the reel stand and its bare drums stay' },
      ],
      states: { davit: '0..1 (0 the arm inboard over the deck, 1 out over the starboard side)', anchorsLaid: '0..1 (the share of the four mooring anchors laid; 0 all four on deck)',
        buoysLaid: '0..1 (the share of the two buoy bundles laid)', socksLaid: '0..1 (the share of the two reels of sock netting run off)', tilt: '0..1 (the outboard from down to tilted clear)' },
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
  // the deck's edge in plan: the bulwark's inside at the deck's height, transom to apron, both sides (CCW)
  const FLOOR_EDGE = (() => { const rt = [], lt = [], n = 64;
    for (let i = 0; i <= n; i++) { const u = i / n, p = skinZ(1, u, DECK, TH); rt.push([p[0], p[1]]); lt.unshift([-p[0], p[1]]); }
    rt[0][1] = lt[lt.length - 1][1] = -HALF + TH; rt[n][1] -= TH; lt[0][1] -= TH;
    return rt.concat(lt); })();
  const discFits = (x, y, edge) => wPip([x, y], edge) && wEdgeD([x, y], edge) >= WALK.radius - 1e-9;
  function halfFit(edge, y) { if (!discFits(0, y, edge)) return 0; let h = 0; while (h < 4000 && discFits((h + 1) / 1000, y, edge)) h++; return h / 1000; }
  const rect = (x0, y0, x1, y1) => [[q3(x0), q3(y0)], [q3(x1), q3(y0)], [q3(x1), q3(y1)], [q3(x0), q3(y1)]];
  const grow = (x0, y0, x1, y1) => rect(x0 - WALK.radius, y0 - WALK.radius, x1 + WALK.radius, y1 + WALK.radius);   // a fitting's footprint, grown by the walker
  function walk() {
    const R = WALK.radius;
    const yA = q3(-HALF + TH + R), yB = q3(FLOOR_EDGE[64][1] - R), rows = [];
    for (let y = yA; y < yB - 1e-6; y += 0.25) rows.push(q3(y)); rows.push(yB);
    const hd = (y) => Math.floor((halfFit(FLOOR_EDGE, y) - 0.002) * 1000) / 1000;
    const star = rows.map((y) => [hd(y), y]);
    const poly = star.concat(star.slice().reverse().map((p) => [-p[0], p[1]]));
    const XW = 1.46, bun = (B) => [B.x - B.nx * BUOY.pitch / 2, B.y - B.ny * BUOY.pitch / 2, B.x + B.nx * BUOY.pitch / 2, B.y + B.ny * BUOY.pitch / 2];
    const b0 = bun(BUNDLES[0]), b1 = bun(BUNDLES[1]);
    const holes = [
      grow(HELMBOX.x - HELMBOX.hx, -HALF, XW, HELMBOX.y + HELMBOX.hy),                                           // the helm box
      grow(-XW, -HALF, TANK.x + TANK.hx, TANK.y + TANK.hy),                                                      // the fuel tank
      grow(-XW, BLOCKS[0][1] - BLOCK.h, BLOCKS[1][0] + BLOCK.h, BLOCKS[2][1] + BLOCK.h),                         // the four mooring anchors
      grow(b0[0], b0[1], XW, COILS[1].y + COILS[1].ro),                                                          // the buoy bundle and the coils to starboard
      grow(-XW, b1[1], b1[2], b1[3]),                                                                            // the buoy bundle to port
      grow(-XW, REELS[0] - 0.40, REEL.x + REEL.hx + 0.10, REELS[1] + 0.40),                                      // the sock-netting reels
      grow(DAVIT.x - DAVIT.base, DAVIT.y - DAVIT.base, XW, DAVIT.y + DAVIT.base),                                // the davit's foot
      grow(CAPSTAN.x - CAPSTAN.r - 0.06, CAPSTAN.y - CAPSTAN.r - 0.06, CAPSTAN.x + CAPSTAN.r + 0.06, CAPSTAN.y + CAPSTAN.r + 0.06),   // the capstan
    ];
    const floor = { id: 'deck', cut: 'deck', z: COCKPIT_Z, poly, holes,
      note: 'the working deck, transom to bow apron: ' + q3(yB - yA) + ' m long, flat, inside a ' + q3(sheerZ(0.5) - DECK) + ' m bulwark. Holes: the helm box, the fuel tank, the four mooring anchors, ' +
        'the buoy bundle and coils to starboard, the buoy bundle to port, the sock-netting reels, the davit’s foot, the capstan (each grown by the walker’s radius).' };
    const areas = [floor];
    const onA = (a, x, y) => wPip([x, y], a.poly) && !a.holes.some((h) => wPip([x, y], h));
    const on = (x, y) => { if (!onA(floor, x, y)) throw new Error(RIG_FILE + ': walk: ' + q3(x) + ', ' + q3(y) + ' is not on the deck'); return { x: q3(x), y: q3(y), z: floor.z }; };
    const spawn = { x: 0.2, y: 0.3, area: 'deck' }; on(spawn.x, spawn.y);
    const g0 = davitGeo(0), g1 = davitGeo(1);
    const PILOT = [0.0, HELMBOX.y, COCKPIT_Z];
    const bittPos = (c) => { const u = uOf(c.y); return [q4(c.s * (station(u).ws - TH - 0.12)), q4(c.y), q4(DECK + 0.30)]; };
    const tillerGrip = [0.075, MOTOR.y + 0.82, capZ(0) + 0.02 + 0.21];
    const apron = skin(1, 1, 1), sheer = sheerZ(0.5);
    const ROLL = [0, apron[1] - 0.04, capZ(1) + 0.16];
    const _excluded = [
      { id: 'rail', of: 'area', z: q3(capZ(0.5)), reason: 'the bulwark’s rail cap: ' + CAP_W + ' m wide, ' + q3(sheer - COCKPIT_Z) + ' m over the deck and ' + q3(sheer - DWL) +
        ' m over the water. Stepped over to board and worked over, not walked. She has no ladder: a swimmer comes aboard over it (ladderOn).', waitsOn: ['ladderOn'] },
      { id: 'helm_box', of: 'seat', at: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), reason: 'the helm box in the starboard quarter (anchors.helm): a locker, and the seat of whoever has the tiller, ' + HELMBOX.h + ' m over the deck. A seat, not a standing surface.' },
      { id: 'deck_cargo', of: 'area', z: COCKPIT_Z, reason: 'the deck under the mooring anchors and the buoy bundles: the walk’s holes are cut for the loaded deck (every cargo state at 0). As the anchors and bundles are laid their deck is clear in the picture but stays a hole here: one walk a hull. A walk that follows the cargo waits on the game (cargoWalk).', waitsOn: ['cargoWalk'] },
      { id: 'washboards', of: 'washboards', reason: 'a decked scow inside a low bulwark: the whole deck is the walk; there is no side deck outside it.' },
      { id: 'house', of: 'room', reason: 'an open boat: no house, no room, no door.' },
    ];
    const interact = [
      { id: 'helm', action: 'enter_helm', label: 'Tiller', prompt: 'Take the tiller', at: xyz(tillerGrip), reach: on(PILOT[0], PILOT[1]), area: 'deck',
        seat: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), stand: xyz(PILOT),
        note: 'she is steered by the outboard’s tiller, standing in the stern or sitting on the helm box to starboard of it.' },
      { id: 'davit', action: 'davit', label: 'Davit', prompt: 'Swing out · in', state: 'davit', at: xyz([DAVIT.x, DAVIT.y, DECK + 1.0]), reach: on(0.62, DAVIT.y), area: 'deck',
        note: 'the slewing davit at the starboard rail: it lifts a mooring anchor off the deck and lowers it over the side' },
      { id: 'capstan', action: 'heave', label: 'Capstan', prompt: 'Heave · veer', at: xyz([CAPSTAN.x, CAPSTAN.y, DECK + CAPSTAN.h]), reach: on(0.0, CAPSTAN.y), area: 'deck',
        note: 'the capstan: it takes the davit’s fall and the mooring lines led over the bow roller' },
      { id: 'bow_roller', action: 'haul_line', label: 'Bow roller', prompt: 'Lift the line', at: xyz(ROLL), reach: on(0.0, yB - 0.03), area: 'deck',
        note: 'the roller on the bow apron: a lease line is lifted over it and worked along the deck' },
      { id: 'anchors', action: 'take_anchor', label: 'Mooring anchors', prompt: 'Sling an anchor', at: xyz([BLOCKS[1][0] + BLOCK.h, (BLOCKS[1][1] + BLOCKS[3][1]) / 2, DECK + BLOCK.hz]), reach: on(0.25, (BLOCKS[1][1] + BLOCKS[3][1]) / 2), area: 'deck' },
      { id: 'buoys', action: 'take_buoys', label: 'Lease buoys', prompt: 'Take a bundle', at: xyz([b1[2], BUNDLES[1].y, DECK + BUOY.h]), reach: on(b1[2] + R + 0.05, BUNDLES[1].y), area: 'deck' },
      { id: 'sock_reels', action: 'take_sock', label: 'Sock netting', prompt: 'Draw off sock', at: xyz([REEL.x + REEL.hx, (REELS[0] + REELS[1]) / 2, REEL.z]), reach: on(REEL.x + REEL.hx + 0.10 + R + 0.05, (REELS[0] + REELS[1]) / 2), area: 'deck' },
      { id: 'outboard', action: 'tilt', label: 'Outboard', prompt: 'Tilt · lower', state: 'tilt', at: xyz([0, MOTOR.y + 0.07, capZ(0) + 0.16]), reach: on(0.0, yA + 0.03), area: 'deck',
        note: 'tilted clear before she takes the ground on the lease at low water' },
    ];
    const cleats = BITTS.map((c) => ({ id: c.id, type: 'bitt', pos: bittPos(c), note: 'a pair of posts and a cross pin inside the bulwark at the ' + c.id.replace('_', ' ').replace('star', 'starboard') + ' corner' }));
    return {
      schema: 'hidden-harbours/hull-walk@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, label: LABEL, kind: 'open',
      units: 'metres', frame: FRAME,
      loa_m: q3(LOA), beam_m: q3(2 * Math.max.apply(null, T.map((t) => t[0]))), bottom_m: q3(2 * Math.max.apply(null, T.map((t) => t[1]))), DWL, cockpitZ: COCKPIT_Z,
      cell: { W, H, pivot: { x: cx, y: cy }, pxPerM: PX, defaultElev: DEFAULT_ELEV, order: ORDER.slice() },
      tags: { lv: Object.assign({}, LV), ro: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice() },
      walk: { radius: R, stepTol: WALK.stepTol, rule: RULE, spawn, areas },
      house: null,
      anchors: { helm: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), pilot: xyz(PILOT),
        seats: [Object.assign({ id: 'helm_box' }, xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]))],
        tiller: xyz(tillerGrip), driveMounts: [xyz([0, MOTOR.y, capZ(0) + 0.02])],
        davit: { post: xyz(g0.top), hookInboard: xyz(g0.hook), hookOut: xyz(g1.hook) },
        capstan: xyz([CAPSTAN.x, CAPSTAN.y, DECK + CAPSTAN.h]), bowRoller: xyz(ROLL),
        mooringAnchors: BLOCKS.map((b, i) => Object.assign({ id: 'block_' + (i + 1) }, xyz([b[0], b[1], DECK]))),
        buoyBundles: BUNDLES.map((b, i) => Object.assign({ id: i ? 'port' : 'star', count: b.nx * b.ny }, xyz([b.x, b.y, DECK]))),
        ropeCoils: COILS.map((c, i) => Object.assign({ id: 'coil_' + (i + 1), count: c.n }, xyz([c.x, c.y, DECK]))),
        sockReels: REELS.map((y, i) => Object.assign({ id: i ? 'forward' : 'aft' }, xyz([REEL.x, y, REEL.z]))),
        fuelTank: xyz([TANK.x, TANK.y, DECK]),
        painter: xyz(bittPos(BITTS[1])), sternEyes: [xyz(bittPos(BITTS[2])), xyz(bittPos(BITTS[3]))] },
      interact, cleats, washboards: [], _excluded,
      rock: Object.assign({}, ROCK),
      qa: { fitCheck: fitCheck() },
    };
  }

  const _at=(P,dir,opts)=>{ const o=Object.assign({}, norm(opts), {dir}); const p=projVert(P.x,P.y,P.z,camBasis(o)); return { x:p.sx, y:p.sy }; };
  function helmSeat(dir, opts){ return _at(HELM_SEAT,dir,opts); }
  // the running lights' lens points (rig metres) and where they project, for the lamp rows
  function navLens(kind, side){
    if(kind==='white') return [NAV.white.x, NAV.white.y, DECK+NAV.top+NAV.foot];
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
  root.LeaseScowIso = Object.assign({ hullIds: [HULL_ID], defaultHull: HULL_ID }, HULL_OBJ);
  root.LeaseScowIso.byId = (id) => (id === HULL_ID ? root.LeaseScowIso : null);
})(typeof globalThis!=='undefined'?globalThis:window);
