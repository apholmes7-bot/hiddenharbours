/* Parametric ISO mussel boat, on the hull layout (docs/art/hull-layout-spec.md): one rig for the hull, her
   wheelhouse room, the door's leaf and the walk.
   An island mussel harvesting boat, 10.5 m x 4.5 m: shorter than the 12 m lobster boat, beamier, flatter and
   lower. A hard-chine hull drawing 0.45 m, the beam carried well forward to a full raked bow, little sheer,
   0.85 m of freeboard aft. A small wheelhouse well forward with an aft-raked windscreen and a hinged door in
   its aft wall; a short raised foredeck ahead of it; abaft it a long flat working deck inside a 0.5 m
   bulwark. On deck: a hydraulic knuckle boom on a pedestal at the starboard working rail, two rail rollers
   and a chafe plate where the backbone comes aboard, a declumper (hopper and drum) and a grading conveyor on
   the centreline feeding a one-tonne bulk bag, two full bulk bags in the quarters, stacked mussel totes,
   lease buoys and a coil of rope to port, a washdown hose reel on the house.
   Cell 380x300, pivot (190,180), 8 dirs, 45deg steps, 40deg camera, upper-left key, flat stepped tones (no
   paint dithers), no outline ring (ADR 0031: KEYLINE_DEFAULT false; render(dir,{outline:true}) is the A/B),
   depth-edge darkening kept, NO AA. 32 px = 1 m.

   THE HULL (hull id 'mussel_boat', through byId): a CABIN boat.
     levels  main_deck  the working deck, the side decks beside the house, the steps to the foredeck
             house      the wheelhouse: a hard level, its room is interiorFaces()
             foredeck   the raised deck ahead of the house
             top        the wheelhouse roof and what stands on it (not a standing surface)
             hull       shell, bulwark, rail cap, rub rail, fenders, cleats, rail rollers
             rigging    the boom and the backbone line (the parts that move)
     cut     'deck'     nothing lifts
             'house'    the roof and the house lift; the room shows
     state   boom       0..1: the knuckle boom from stowed (lying aft along the starboard side) to swung out
                        over the working rail
             backbone   true|false: the lease's backbone line over the starboard rail, its socks hanging; with
                        the boom out its bight hangs from the hook
             doorOpen   0..1 (render option): the leaf is doorFaces(t)
     paint   SCHEMES / matsFor(scheme): topsides, sheer stripe and rail cap, bottom, house
     wear    opts.wear {grime,finish,paint} (docs/art/boat-wear-and-upkeep.md): opt-in and additive. Four mark
             materials (dmud, dweed on the deck; hscum, scuff on the topsides) follow the twelve hull slots:
             12 become 16. WEAR, wearFaces(), wearMats(scheme, wear) publish the model.
   The walk is written to her walk file by the hull-walk writer, never by hand. */
(function (root) {
  const PX = 32, S = 32;                 // px per metre / projection scale
  const W = 380, H = 300, cx = 190, cy = 180;   // cell + pivot (= projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;               // camera elevation, degrees above the horizon
  const KEYLINE_DEFAULT = false;         // ADR 0031: no outline ring
  const KEY = '#0d1418';                 // the retired ring's colour, kept for the A/B
  const ROCK = { frames: 8, rollA: 2.6, pitchA: 1.4, heaveA: 1.2, period: 3.3 };   // beamy and flat: a slow, small roll
  function rockMotion(i, frames){        // one frame of the rock cycle -> {roll,pitch,heave}
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }

  // ---- ramps, dark -> light. Every one is a fleet ramp, copied value for value (the source rig is named) ----
  const HULLW = ['#7c848a','#9aa2a6','#b7bfbf','#d0d7d4','#e4e9e3','#f0f3ed','#f9fbf5'];   // lobsterBoatIsoRig HULL: white gelcoat
  const CREAM = ['#868e93','#a2aaae','#bfc6c6','#d6dbd7','#e8ebe5','#f2f4ee','#fbfcf6'];   // lobsterBoatIsoRig CREAM: house white
  const DECKF = ['#5f655f','#767c73','#8d9289','#a2a79d','#b6bbb0','#c8ccc2'];             // lobsterBoatIsoRig DECKF: grey non-skid
  const GRIP  = ['#33372f','#3f4339','#4b4f44','#575b4f','#63675a','#6f7365'];             // lobsterBoatIsoRig GRIP: the house sole
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];                       // lobsterBoatIsoRig GLAS
  const BLUE  = ['#0f2f57','#194d84','#2668a9','#3a81c6','#579ad9'];                       // lobsterBoatIsoRig BLUE
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];             // lobsterBoatIsoRig STEEL
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];   // doryMotorRig MOTO: black rubber, iron, mussel shell
  const OXIDE = ['#3e1610','#5a2218','#7a3022','#96402c','#a8452f','#bd5d45','#d07c63'];   // doryIsoRig harbour-white trim: red oxide bottom
  const OCHRE = ['#5c4a1e','#7a6228','#987c34','#b59644','#cdae5a','#dec274','#ead492'];   // doryIsoRig tar-black trim: machinery yellow
  const GREEN = ['#12261a','#183524','#20472f','#2b5b3c','#39714c','#4c8760','#659c78'];   // doryIsoRig dory-buff trim
  const BUFF  = ['#5f4b22','#7e652c','#9d8038','#ba9b48','#d0b35e','#e0c779','#ebd897'];   // doryIsoRig dory-buff paint
  const GREY  = ['#33393f','#444c53','#586169','#6d777f','#848e95','#9ca5aa','#b5bcbf'];   // doryIsoRig squall-grey paint
  const TAR   = ['#0b0c0e','#121417','#1a1d21','#24282d','#2f353b','#3d444b','#4f575e'];   // doryIsoRig tar-black paint
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // doryIsoRig ROPE: rope
  const WOOD  = ['#33271b','#473627','#5e4630','#6b4f35','#8a6a48','#9a7853','#a98352'];   // doryIsoRig RAMP: the house joinery
  const RUST  = ['#4a100e','#7c1a15','#a8241b','#cf3626','#e2573c'];                       // fishToteRig RUST: island red
  const TEAL  = ['#0d3f3c','#14554e','#1c7367','#2ba39a','#49b8aa'];                       // fishToteRig TEAL
  const NAVY  = ['#0e1526','#172644','#223764','#2f4c88','#4166ac'];                       // fishToteRig NAVY: the bench cushion
  const PLAST = ['#33474f','#476069','#5f7d8a','#86a3ad','#a9c2c9'];                       // fishToteRig PLAST: totes, hose
  const GRAPH = ['#101317','#1d2127','#2b323a','#3d454e','#525c63'];                       // fishToteRig GRAPH: the helm console
  const ORNG  = ['#6a2610','#903414','#b8461a','#d75e26','#ee7c3e'];                       // skiffMotorRig ORNG: buoys, fenders, life rings

  // ---- the paint axis (hull-layout spec §5). A scheme sets four ramps: the topsides (hull), the sheer stripe and
  // rail cap (stripe), the bottom and boot (bottom), and the house. A five-step ramp sits one step down (off -1) so
  // its lit faces land on its top step as a seven-step ramp's do. Every paint is flat: dith 0.
  const SCHEMES = [
    { id: 'island-white', label: 'ISLAND WHITE', note: 'White topsides, a blue sheer stripe and rail, red oxide bottom: the working white of the island fleet.',
      hull: HULLW, stripe: BLUE, bottom: OXIDE, house: CREAM },
    { id: 'strait-blue', label: 'STRAIT BLUE', note: 'Bright blue topsides, a white stripe and rail, red oxide bottom.',
      hull: BLUE, stripe: HULLW, bottom: OXIDE, house: CREAM },
    { id: 'island-red', label: 'ISLAND RED', note: 'Red topsides, a white stripe and rail, a black bottom.',
      hull: RUST, stripe: HULLW, bottom: TAR, house: CREAM },
    { id: 'spruce-green', label: 'SPRUCE GREEN', note: 'Dark green topsides, a buff stripe and rail, red oxide bottom.',
      hull: GREEN, stripe: BUFF, bottom: OXIDE, house: CREAM },
    { id: 'squall-grey', label: 'SQUALL GREY', note: 'Workboat grey topsides, a red stripe and rail, a black bottom.',
      hull: GREY, stripe: RUST, bottom: TAR, house: HULLW },
    { id: 'buoy-teal', label: 'BUOY TEAL', note: 'Teal topsides, a white stripe and rail, red oxide bottom.',
      hull: TEAL, stripe: HULLW, bottom: OXIDE, house: CREAM },
  ];
  const DEFAULT_SCHEME = 'island-white';
  const SCHEME_BY = {}; SCHEMES.forEach(p => { SCHEME_BY[p.id] = p; });
  const HULL_MATS = ['hull','stripe','bottom','deck','house','glass','steel','dark','gear','tote','rope','buoy'];
  const ROOM_MATS = ['lining','sole','joinery','cushion','console','screen'];
  const offOf = (r) => (r.length < 7 ? -1 : 0);
  const slot = (r, off) => ({ ramp: r, off: off == null ? offOf(r) : off, dith: 0 });
  function hullMatsOf(key){ const P = SCHEME_BY[key];
    return { hull: slot(P.hull), stripe: slot(P.stripe), bottom: slot(P.bottom), deck: slot(DECKF, 0), house: slot(P.house), glass: slot(GLAS, -1),
      steel: slot(STEEL, 0), dark: slot(MOTO, 0), gear: slot(OCHRE, 0), tote: slot(PLAST, -1), rope: slot(ROPE, -1), buoy: slot(ORNG, -1) }; }
  function roomMatsOf(key){ const P = SCHEME_BY[key];
    return { lining: slot(P.house, 0), sole: slot(GRIP, 0), joinery: slot(WOOD, 0), cushion: slot(NAVY, -1), console: slot(GRAPH, -1), screen: slot(TEAL, -1) }; }
  function tableOf(MATS) {
    const RINDEX = {}; for (const k in MATS) MATS[k].ramp.forEach((c, i) => { if (!RINDEX[c]) RINDEX[c] = { r: MATS[k].ramp, i }; });
    const ramps = [], at = {}, M = {};
    for (const k in MATS) { const r = MATS[k].ramp, s = r.join(','); if (at[s] == null) { at[s] = ramps.length; ramps.push(r.slice()); }
      M[k] = { ramp: at[s], off: MATS[k].off, dith: MATS[k].dith }; }
    return { MATS, RINDEX, ramps, M, roomMats: [] };
  }
  const _mc = {};
  // matsFor(id) is matsFor({ scheme: id }); an unknown id paints the default. The room's paints follow the hull's.
  function matsFor(id) {
    let wear = null;
    if (id && typeof id === 'object') { if (id.wear != null && id.wear !== false) wear = id.wear === true ? {} : id.wear; id = id.scheme != null ? id.scheme : id.paint; }
    const key = SCHEME_BY[id] ? id : DEFAULT_SCHEME;
    if (wear) { const T = tableOf(Object.assign({}, wearMatsFor(key, wear).MATS, roomMatsOf(key))); T.scheme = key; T.wear = wearKey(wear); T.roomMats = ROOM_MATS.slice(); return T; }
    if (_mc[key]) return _mc[key];
    const T = tableOf(Object.assign({}, hullMatsOf(key), roomMatsOf(key)));
    T.scheme = key; T.roomMats = ROOM_MATS.slice(); return (_mc[key] = T);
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
  // her wear. A mussel boat is a mud boat: the socks come over the rail full of silt, byssus and weed. Her finish is
  // the topsides, the stripe and rail and the house (paint goes dull, then chalky); salt films her glass; her grime
  // is drawn where the work is: mud on the working deck in the lanes either side of the declumper (dmud), byssus and
  // weed trodden in by the working rail and under the conveyor's head (dweed), a scum line along the topsides over
  // the boot (hscum); her paint wear is scuffs on the topsides where she lies alongside and where the socks come up
  // (scuff). No grime slot owns a whole surface: dirt is a shape, never a shade over everything.
  function musselWearSpec(key){
    return { own: { hull:['finish','paint'], stripe:['finish','paint'], house:['finish','paint'], glass:['grime','salt'] }, marks: MUSSEL_MARKS }; }
  const MUSSEL_MARKS = [
    { mat:'dmud', track:'grime', from:1, over:'deck', note:'mud and silt on the working deck: in the lanes either side of the declumper, where the socks are stripped and the totes are filled',
      stain:(s,O)=>wTint(O.deck.ramp, musselPool(), 'muck', WEAR_RULE.film.muck[s-1]) },
    { mat:'dweed', track:'grime', from:2, over:'deck', note:'byssus and weed trodden into the deck by the working rail and abaft the drum',
      stain:(s,O)=>wTint(O.deck.ramp, musselPool(), 'weed', WEAR_RULE.film.weed[s-1]) },
    { mat:'hscum', track:'grime', from:2, over:'hull', note:'the scum line along the topsides over the boot, heaviest amidships and under the working rail',
      stain:(s,O)=>wTint(O.hull.ramp, musselPool(), 'scum', WEAR_RULE.film.scum[s-1]) },
    { mat:'scuff', track:'paint', from:1, over:'hull', note:'scuffs on the topsides: the port side where she lies alongside the wharf, the starboard side where the socks come up, both bows',
      stain:(s,O)=>wScuff(O.hull.ramp, musselPool(), s, false) },
  ];
  let _mPool = null;
  function musselPool(){ if (_mPool) return _mPool;
    const rs = []; for (const sc of SCHEMES) { const M = hullMatsOf(sc.id); for (const k of Object.keys(M)) rs.push(M[k].ramp); }   // every tone she paints with, in any scheme
    return (_mPool = wPool(rs)); }
  const _wc = {};
  // the wear table: the twelve hull slots, then the four marks (the room's paints are not wear slots)
  function wearMatsFor(id, wear){ const key = SCHEME_BY[id] ? id : DEFAULT_SCHEME, ck = key + '|' + wearKey(wear);
    if (_wc[ck]) return _wc[ck];
    const T = tableOf(wearTable(hullMatsOf(key), wear, musselWearSpec(key), musselPool()));
    T.scheme = key; T.wear = wearKey(wear); return (_wc[ck] = T); }
  const GAIN = 3.0, BIAS = 2.7;
  // light (screen basis: right, up, toward-camera): upper-left key, a touch frontal
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));   // exported for the contract; no paint dithers

  // ---- the hull. Offsets, stern (0) -> bow (8): [sheer half-breadth, chine half-breadth, sheer z, chine z, keel z] (m)
  const L = 10.5, HALF = L/2, TH = 0.06, KW = 0.09;
  const DWL = 0.45, DECK = 0.80, FDZ = 1.45, STEPZ = 1.12;
  const NSEG = 42, SEG_FD = 32, U_FD = SEG_FD/NSEG;   // the foredeck's break: y = 2.75
  const RAKE = 0.80;                                  // the forefoot stands this far abaft the stem head
  const T = [
    [2.10,1.95,1.30,0.42,0.20],
    [2.20,2.05,1.30,0.38,0.09],
    [2.25,2.10,1.31,0.36,0.03],
    [2.25,2.10,1.33,0.36,0.00],
    [2.25,2.08,1.37,0.37,0.00],
    [2.20,1.98,1.45,0.42,0.02],
    [2.02,1.70,1.59,0.54,0.09],
    [1.50,1.05,1.79,0.78,0.32],
    [0.10,0.04,2.00,1.20,0.95],
  ];
  const lerp = (a,b,t)=>a+(b-a)*t, clamp01 = (v)=>Math.max(0,Math.min(1,v));
  const q3 = (v) => Math.round(v * 1000) / 1000, q4 = (v) => Math.round(v * 10000) / 10000, v3 = (p) => [q3(p[0]), q3(p[1]), q3(p[2])];
  const xyz = (p) => ({ x: q4(p[0]), y: q4(p[1]), z: q4(p[2]) });
  function station(u){   // Catmull-Rom through the offsets
    const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i;
    const P0=T[Math.max(0,i-1)], P1=T[i], P2=T[i+1], P3=T[Math.min(8,i+2)];
    const cr=(k)=>{ const a=P0[k],b=P1[k],c=P2[k],d=P3[k]; return 0.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t); };
    return { ws:cr(0), wc:Math.min(cr(0)-0.02,cr(1)), sz:cr(2), cz:cr(3), kz:Math.max(0,cr(4)), y:-HALF+u*L };
  }
  const uOf = (y) => (y+HALF)/L;
  const rake = (u) => u<=U_FD ? 0 : RAKE*Math.pow((u-U_FD)/(1-U_FD),1.6);
  // a point of the topsides: side +/-1, g 0 (chine) -> 1 (sheer); inset draws it in toward the centreline
  function skin(side,u,g,inset){ const st=station(u);
    return [ side*Math.max(0,lerp(st.wc,st.ws,g)-(inset||0)), st.y-rake(u)*(1-g), lerp(st.cz,st.sz,g) ]; }
  function skinZ(side,u,z,inset){ const st=station(u); return skin(side,u,(z-st.cz)/(st.sz-st.cz),inset); }
  function keelPt(side,u){ const st=station(u); return [ side*Math.min(KW,st.wc), st.y-rake(u)*1.1, st.kz ]; }
  const halfAt = (u,z) => { const st=station(u); return lerp(st.wc,st.ws,clamp01((z-st.cz)/(st.sz-st.cz))); };
  const sheerZ = (u) => station(u).sz;
  const CAP = 0.015;                                   // the rail cap stands this far over the sheer
  const capZ = (u) => sheerZ(u)+CAP;
  // the topsides' bands at a station, by height: boot (the bottom's paint, to 0.10 m over the waterline), topsides,
  // the sheer stripe, the top strake behind the rub rail
  function bandsAt(u){ const st=station(u), zb=Math.max(st.cz, Math.min(DWL+0.10, st.sz-0.31));
    return [st.cz, zb, st.sz-0.30, st.sz-0.16, st.sz]; }
  const BAND_MAT = ['bottom','hull','stripe','hull'], BAND_B = [-0.4, 0, 0, 0.3];

  // ---- the house, the gear ----
  const HW = 1.10, HY0 = 0.95, HY1 = 2.75, HT = 2.90, WS0 = 1.90, WS_RAKE = 0.28, ROOF_T = 0.08, LIN = 0.05;
  const W_SIDE = [[1.15,1.72],[1.84,2.40]], W_FRONT = [[-0.98,-0.38],[-0.30,0.30],[0.38,0.98]];
  // The fixed pane belongs above the hose reel, clear of the port door and its moving glass.
  const W_AFT = { x0:0.14, x1:0.90, z0:2.18, z1:2.78 };
  const aftPane = y => { const {x0,x1,z0,z1}=W_AFT; return [[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1]]; };
  const ROOF = { x: HW+0.12, y0: HY0-0.26, y1: HY1-WS_RAKE+0.36 };
  const DOOR = { x0: -0.92, x1: -0.22, z0: DECK, z1: DECK+1.98, t: 0.04, maxDeg: 170 };
  const frontY = (z) => z<=WS0 ? HY1 : HY1-WS_RAKE*(z-WS0)/(HT-WS0);   // the house front: plumb to the screen's foot, raked aft above it
  const STEP = { y0: 2.25, y1: HY1 };
  const CRANE = { x: 1.75, y: -0.55, base: 0.20, baseH: 0.90, colH: 1.60, col: 0.11, main: 2.40, jib: 1.80, beam: 0.07,
    slew: [-90, 0], mainDeg: [45, 65], jibDeg: [-75, -50] };   // [stowed, out]
  const ROLLERS = [0.55, -2.60];                       // the two rail rollers on the starboard cap (y)
  const DRUM = { y0: -2.75, y1: -1.35, z: DECK+0.75, r: 0.36 };
  const HOPPER = { x: 0.45, y0: -1.30, y1: -0.50, zt: DECK+1.30, xb: 0.25, yb0: -1.15, yb1: -0.70, zb: DECK+0.55 };
  const BELT = { x: 0.25, y0: -2.80, z0: DECK+0.42, y1: -4.25, z1: DECK+1.25 };
  const BAG = 0.42;                                    // a one-tonne bulk bag: 0.84 m a side
  const BAGS = [ { id:'filling', x:0, y:-4.62, fill:0.30 }, { id:'port_quarter', x:-1.45, y:-4.55, fill:0.05 }, { id:'star_quarter', x:1.45, y:-4.55, fill:0.05 } ];
  const TOTE = { hx: 0.20, hy: 0.30, h: 0.28 };        // a mussel tote: 0.40 x 0.60 x 0.28 m
  const TOTES = [ { x:-1.70, y:-1.50, n:3 }, { x:-1.70, y:-2.16, n:2 }, { x:-1.70, y:-2.82, n:3 } ];
  const BUOYS = [ [-1.72,-0.15], [-1.72,-0.62], [-1.36,-0.40] ];
  const COIL = { x: -1.62, y: 0.14, ro: 0.24, ri: 0.10 };
  const REEL = { x: 0.55, z: DECK+1.05, r: 0.26 };
  const HATCH = { x: 0.55, y0: -0.35, y1: 0.55 };      // the engine hatch, flush in the deck
  const FENDERS = [ [-1,-3.6], [-1,-0.9], [-1,1.6], [1,-4.2], [1,1.6] ];
  const CLEATS = [ { id:'stern_port', s:-1, y:-4.90 }, { id:'stern_star', s:1, y:-4.90 }, { id:'spring_port', s:-1, y:1.00 }, { id:'spring_star', s:1, y:1.00 } ];
  const POST = { y: 4.30, h: 0.40 };                   // the samson post on the foredeck
  const FHATCH = { y0: 3.00, y1: 3.70, x: 0.35 };      // the cuddy locker's hatch
  // the helm: the seat, the wheel's hub and the rim are the side dragger's seated set (drive: seat 0.51 m and hub
  // 0.79 m over the sole, the hub 0.40 m ahead of the seat's pivot, the rim raked -20 deg), which fits all 30 builds
  const HELM_SEAT = { x: 0.55, y: 1.62, z: DECK+0.51 };
  const WHEEL_HUB = { x: 0.55, y: HELM_SEAT.y+0.02+0.40, z: DECK+0.79 };
  const WHEEL_GEO = { rad: 0.19, rimIn: 0.13, rake: -20, seg: 12, hubR: 0.05 };
  const CONSOLE = { x0: 0.10, x1: 1.00, y0: WHEEL_HUB.y+0.06, y1: HY1-LIN-0.01, z: DECK+0.95 };
  const BENCH = { x0: -(HW-LIN-0.01), x1: -0.55, y0: 1.70, y1: 2.55, z: DECK+0.40, cush: 0.07 };
  const NAV = { port: { x:-(HW+0.06), y:2.20, z:2.72 }, star: { x:HW+0.06, y:2.20, z:2.72 }, stern: { x:0, y:ROOF.y0+0.04, z:HT+ROOF_T+0.10 }, mast: { x:0, y:1.15, z:HT+ROOF_T+1.50 } };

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
    // ---- the shell: bottom, topsides in four bands, the bulwark's inside, the rail cap, the rub rail ----
    for(const side of [-1,1]){
      const out=[side,0.15,-0.2];
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG, z0=bandsAt(u0), z1=bandsAt(u1);
        SEC='hull';
        face([keelPt(side,u0),keelPt(side,u1),skin(side,u1,0),skin(side,u0,0)],'bottom',-0.8,0,[side*0.2,0,-1]);   // close the chine against the boot so the sea cannot see the lining
        for(let k=0;k<4;k++){ if(z0[k+1]-z0[k]<1e-6 && z1[k+1]-z1[k]<1e-6) continue;
          face([skinZ(side,u0,z0[k]),skinZ(side,u1,z1[k]),skinZ(side,u1,z1[k+1]),skinZ(side,u0,z0[k+1])],BAND_MAT[k],BAND_B[k],0,out); }
        SEC='lining';
        const zd=i<SEG_FD?DECK:FDZ;
        // End the lining at the inside of the transom, clear of the outer skin.
        const foot=skinZ(side,u0,zd,TH), head=skin(side,u0,1,TH);
        if(i===0){ foot[1]+=TH; head[1]+=TH; }
        face([foot,skinZ(side,u1,zd,TH),skin(side,u1,1,TH),head],'deck',-0.4,0,[-side,0,0.2]);
        SEC='cap';
        const s0=station(u0), s1=station(u1), zc0=capZ(u0), zc1=capZ(u1);
        const xo0=side*(s0.ws+0.02), xo1=side*(s1.ws+0.02), xi0=side*Math.max(0,s0.ws-TH-0.05), xi1=side*Math.max(0,s1.ws-TH-0.05);
        face([[xo0,s0.y,zc0],[xo1,s1.y,zc1],[xi1,s1.y,zc1],[xi0,s0.y,zc0]],'stripe',0.3,0.02,[0,0,1]);
        SEC='rub';
        const R0=(u,z)=>{ const p=skinZ(side,u,z); return [p[0]+side*0.05,p[1],p[2]]; }, za0=s0.sz-0.17, zb0=s0.sz-0.07, za1=s1.sz-0.17, zb1=s1.sz-0.07;
        face([R0(u0,za0),R0(u1,za1),R0(u1,zb1),R0(u0,zb0)],'dark',0.8,0,out);
        face([skinZ(side,u0,zb0),skinZ(side,u1,zb1),R0(u1,zb1),R0(u0,zb0)],'dark',0.4,0.01,[0,0,1]);
        face([skinZ(side,u0,za0),skinZ(side,u1,za1),R0(u1,za1),R0(u0,za0)],'dark',-1.2,0,[0,0,-1]);
      }
    }
    SEC='hull';
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG;
      face([keelPt(-1,u0),keelPt(-1,u1),keelPt(1,u1),keelPt(1,u0)],'bottom',-1.0,0,[0,0,-1]); }
    // ---- the transom: plumb, banded as the sides; its inside, its cap, the rub rail across it ----
    SEC='transom';
    { const zt=bandsAt(0);
      face([keelPt(-1,0),keelPt(1,0),skin(1,0,0),skin(-1,0,0)],'bottom',-0.6,0,[0,-1,0]);
      for(let k=0;k<4;k++) face([skinZ(-1,0,zt[k]),skinZ(1,0,zt[k]),skinZ(1,0,zt[k+1]),skinZ(-1,0,zt[k+1])],BAND_MAT[k],BAND_B[k]-0.2,0,[0,-1,0]);
      SEC='lining';
      const a=skinZ(1,0,DECK,TH)[0], b=skin(1,0,1,TH)[0];
      face([[-a,-HALF+TH,DECK],[a,-HALF+TH,DECK],[b,-HALF+TH,sheerZ(0)],[-b,-HALF+TH,sheerZ(0)]],'deck',-0.2,0,[0,1,0.2]);
      SEC='cap';
      const hw=station(0).ws+0.02, zc=capZ(0);
      face([[-hw,-HALF-0.02,zc],[hw,-HALF-0.02,zc],[hw,-HALF+TH+0.05,zc],[-hw,-HALF+TH+0.05,zc]],'stripe',0.3,0.025,[0,0,1]);
      SEC='rub';
      const zr=sheerZ(0)-0.12, hr=halfAt(0,zr)+0.05;
      box([0,-HALF-0.025,zr],[hr,0.025,0.05],'dark',0.8,0); }
    // ---- the stem: the bands carried round between the two sides, the cap's point ----
    SEC='stem';
    { const zs=bandsAt(1);
      for(let k=0;k<4;k++){ if(zs[k+1]-zs[k]<1e-6) continue;
        face([skinZ(-1,1,zs[k]),skinZ(1,1,zs[k]),skinZ(1,1,zs[k+1]),skinZ(-1,1,zs[k+1])],BAND_MAT[k],BAND_B[k],0.005,[0,1,-0.4]); }
      face([keelPt(-1,1),keelPt(1,1),skin(1,1,0),skin(-1,1,0)],'bottom',-0.6,0.005,[0,1,-0.6]); }
    // ---- freeing ports: dark slots through the bulwark at deck level, the working deck's length ----
    SEC='scupper';
    for(const side of [-1,1]) for(const ya of [-4.6,-3.4,-2.2,-1.0,0.2]){
      const P=(y,z)=>{ const p=skinZ(side,uOf(y),z); return [p[0]+side*0.004,p[1],p[2]]; };
      face([P(ya,DECK+0.03),P(ya+0.4,DECK+0.03),P(ya+0.4,DECK+0.13),P(ya,DECK+0.13)],'dark',-3,0.02,[side,0,0]); }
    // ---- the decks: the working deck aft of the break, the raised foredeck ahead of it, the bulkhead between ----
    for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, zd=i<SEG_FD?DECK:FDZ; SEC=i<SEG_FD?'deck':'fdeck';
      face([skinZ(-1,u0,zd,TH),skinZ(1,u0,zd,TH),skinZ(1,u1,zd,TH),skinZ(-1,u1,zd,TH)],'deck',0,0,[0,0,1]); }
    SEC='bulkhead';
    { const a=skinZ(1,U_FD,DECK,TH)[0], b=skinZ(1,U_FD,FDZ,TH)[0];
      face([[-a,HY1,DECK],[a,HY1,DECK],[b,HY1,FDZ],[-b,HY1,FDZ]],'deck',-0.8,0,[0,-1,0]); }
    SEC='deck';
    face([[-HATCH.x,HATCH.y0,DECK+0.004],[HATCH.x,HATCH.y0,DECK+0.004],[HATCH.x,HATCH.y1,DECK+0.004],[-HATCH.x,HATCH.y1,DECK+0.004]],'deck',-1.2,0.02,[0,0,1]);
    // the steps to the foredeck, one a side between the house and the bulwark
    SEC='step';
    for(const side of [-1,1]){ const xo=Math.min(skinZ(1,uOf(STEP.y0),DECK,TH)[0],skinZ(1,uOf(STEP.y1),DECK,TH)[0])+0.02;
      box([side*(HW+xo)/2,(STEP.y0+STEP.y1)/2,(DECK+STEPZ)/2],[(xo-HW)/2,(STEP.y1-STEP.y0)/2,(STEPZ-DECK)/2],'deck',0.5,0); }
    // ---- the foredeck's fittings: the samson post, the cuddy locker's hatch, the anchor, a mooring coil ----
    SEC='fdeck_fit';
    box([0,POST.y,FDZ+POST.h/2],[0.07,0.07,POST.h/2],'dark',1.2,0);
    box([0,POST.y,FDZ+POST.h-0.09],[0.20,0.04,0.035],'dark',1.2,0);
    box([0,(FHATCH.y0+FHATCH.y1)/2,FDZ+0.04],[FHATCH.x,(FHATCH.y1-FHATCH.y0)/2,0.04],'house',-0.5,0);
    box([0.42,4.42,FDZ+0.04],[0.045,0.36,0.04],'dark',0.6,0);
    box([0.42,4.12,FDZ+0.04],[0.20,0.045,0.04],'dark',0.6,0);
    ring([-0.75,3.55,FDZ+0.03],[1,0,0],[0,1,0],0.09,0.22,8,'rope',0.2,0.03,[0,0,1]);
    // ---- the wheelhouse: sides, the front with its raked screen, the aft wall round the doorway, the glass ----
    SEC='house';
    for(const side of [-1,1]){ const x=side*HW;
      face([[x,HY0,DECK],[x,HY1,DECK],[x,HY1,WS0],[x,HY1-WS_RAKE,HT],[x,HY0,HT]],'house',0,0,[side,0,0]);
      SEC='glass';
      for(const [ya,yb] of W_SIDE) face([[x+side*0.006,ya,1.95],[x+side*0.006,yb,1.95],[x+side*0.006,yb,2.60],[x+side*0.006,ya,2.60]],'glass',0.6,0.02,[side,0,0]);
      SEC='house'; }
    face([[-HW,HY1,DECK],[HW,HY1,DECK],[HW,HY1,WS0],[-HW,HY1,WS0]],'house',0,0,[0,1,0]);
    face([[-HW,HY1,WS0],[HW,HY1,WS0],[HW,HY1-WS_RAKE,HT],[-HW,HY1-WS_RAKE,HT]],'house',0,0,[0,1,0.3]);
    SEC='glass';
    { const P=(x,t)=>[x,HY1-WS_RAKE*t+0.006,WS0+(HT-WS0)*t+0.002];
      for(const [xa,xb] of W_FRONT) face([P(xa,0.10),P(xb,0.10),P(xb,0.86),P(xa,0.86)],'glass',0.6,0.02,[0,1,0.3]); }
    SEC='house';
    { const y=HY0, n=[0,-1,0];
      face([[-HW,y,DECK],[DOOR.x0,y,DECK],[DOOR.x0,y,HT],[-HW,y,HT]],'house',0,0,n);            // port of the door
      face([[DOOR.x1,y,DECK],[HW,y,DECK],[HW,y,HT],[DOOR.x1,y,HT]],'house',0,0,n);              // starboard of it
      face([[DOOR.x0,y,DOOR.z1],[DOOR.x1,y,DOOR.z1],[DOOR.x1,y,HT],[DOOR.x0,y,HT]],'house',0,0,n);   // the header
      face([[DOOR.x0,y+0.30,DOOR.z0],[DOOR.x1,y+0.30,DOOR.z0],[DOOR.x1,y+0.30,DOOR.z1],[DOOR.x0,y+0.30,DOOR.z1]],'dark',-2,0,[0,-1,0]);   // the dark of the room, seen through the open doorway
      SEC='glass';
      face(aftPane(y-0.006),'glass',0.6,0.02,n); }
    // on the house: a life ring a side, the sidelights' boxes, the washdown hose on its reel
    SEC='house_fit';
    for(const side of [-1,1]){
      ring([side*(HW+0.03),1.45,DECK+0.72],[0,1,0],[0,0,1],0.11,0.25,8,'buoy',0.6,0.03,[side,0,0]);
      box([side*NAV.star.x,NAV.star.y,NAV.star.z],[0.05,0.10,0.07],'dark',0.5,0); }
    prism([REEL.x,HY0-0.13,REEL.z],[REEL.x,HY0-0.01,REEL.z],REEL.r,8,'tote',0.3,0);
    box([REEL.x,HY0-0.145,REEL.z],[0.07,0.012,0.07],'dark',0.5,0);
    box([REEL.x+0.30,HY0-0.07,DECK+0.42],[0.035,0.035,0.42],'tote',0.3,0);
    // ---- the roof and what stands on it: radar, mast and cross-tree, two deck floods, an aerial, the exhaust ----
    SEC='roof';
    box([0,(ROOF.y0+ROOF.y1)/2,HT+ROOF_T/2],[ROOF.x,(ROOF.y1-ROOF.y0)/2,ROOF_T/2],'house',0,0);
    SEC='roof_fit';
    { const zr=HT+ROOF_T;
      box([0,1.95,zr+0.05],[0.14,0.14,0.05],'steel',-0.5,0);
      prism([0,1.95,zr+0.10],[0,1.95,zr+0.30],0.30,8,'house',-0.6,0,0.24);
      tube([0,NAV.mast.y,zr],[0,NAV.mast.y,NAV.mast.z-0.06],0.04,'steel',1.5,0);
      box([0,NAV.mast.y,zr+1.05],[0.45,0.035,0.035],'steel',1.5,0);
      box([0,NAV.mast.y,NAV.mast.z],[0.07,0.07,0.06],'dark',1.0,0);
      for(const sx of [-1,1]){ box([sx*0.70,ROOF.y0+0.10,zr+0.07],[0.035,0.035,0.07],'dark',0.5,0); box([sx*0.70,ROOF.y0+0.08,zr+0.20],[0.10,0.07,0.07],'steel',1.0,0); }
      tube([0.80,2.15,zr],[0.80,2.15,zr+1.50],0.03,'dark',0.5,0);
      prism([-0.80,1.15,zr],[-0.80,1.15,zr+0.60],0.09,6,'dark',0.8,0);
      box([-0.80,1.15,zr+0.63],[0.10,0.10,0.03],'dark',2.0,0); }
    // ---- the rail's fittings: cleats on the cap, the two rollers and the chafe plate of the working rail, fenders ----
    SEC='rail_fit';
    for(const c of CLEATS){ const u=uOf(c.y), x=c.s*(station(u).ws-0.045); box([x,c.y,capZ(u)+0.035],[0.035,0.15,0.035],'dark',1.0,0); }
    for(const yr of ROLLERS){ const u=uOf(yr); box([station(u).ws-0.045,yr,capZ(u)+0.09],[0.10,0.15,0.09],'steel',0.5,0); }
    { const ya=ROLLERS[1]+0.15, yb=ROLLERS[0]-0.15, n=10;
      for(let i=0;i<n;i++){ const y0=lerp(ya,yb,i/n), y1=lerp(ya,yb,(i+1)/n), s0=station(uOf(y0)), s1=station(uOf(y1)), z0=capZ(uOf(y0))+0.004, z1=capZ(uOf(y1))+0.004;
        face([[s0.ws+0.02,y0,z0],[s1.ws+0.02,y1,z1],[s1.ws-TH-0.05,y1,z1],[s0.ws-TH-0.05,y0,z0]],'steel',0.5,0.03,[0,0,1]); } }
    SEC='fender';
    for(const [side,y] of FENDERS){ const u=uOf(y), st=station(u), zt=st.sz-0.22, x=side*(halfAt(u,zt-0.25)+0.05+0.125);
      prism([x,y,zt-0.52],[x,y,zt],0.14,6,'buoy',0.2,0);
      tube([x,y,zt],[side*(st.ws+0.03),y,capZ(u)+0.01],0.04,'dark',0.5,0); }
    // ---- the crane's pedestal (the boom itself moves: boomFaces) ----
    SEC='crane_base';
    box([CRANE.x,CRANE.y,DECK+CRANE.baseH/2],[CRANE.base,CRANE.base,CRANE.baseH/2],'gear',-0.6,0);
    box([CRANE.x,CRANE.y,DECK+CRANE.baseH+0.04],[CRANE.base+0.05,CRANE.base+0.05,0.04],'dark',0.8,0);
    box([CRANE.x-CRANE.base-0.06,CRANE.y,DECK+0.62],[0.06,0.12,0.14],'dark',1.2,0);     // the control bank, inboard
    // ---- the declumper: a hopper feeding a slotted drum on a skid, its drive ----
    SEC='declumper';
    box([0,(DRUM.y0+DRUM.y1)/2,DECK+0.06],[0.42,(DRUM.y1-DRUM.y0)/2+0.05,0.06],'dark',0.6,0);
    for(const sx of [-1,1]) for(const y of [DRUM.y0+0.06,DRUM.y1-0.06]) box([sx*0.36,y,DECK+0.27],[0.045,0.045,0.15],'dark',0.6,0);
    prism([0,DRUM.y0,DRUM.z],[0,DRUM.y1,DRUM.z],DRUM.r,8,'steel',-0.3,0);
    for(const y of [DRUM.y0+0.32,DRUM.y1-0.32]) prism([0,y-0.07,DRUM.z],[0,y+0.07,DRUM.z],DRUM.r+0.025,8,'dark',1.0,0);
    box([0.50,DRUM.y0+0.24,DECK+0.50],[0.12,0.17,0.16],'gear',-0.3,0);
    { const h=HOPPER, T4=[[-h.x,h.y0,h.zt],[h.x,h.y0,h.zt],[h.x,h.y1,h.zt],[-h.x,h.y1,h.zt]], B4=[[-h.xb,h.yb0,h.zb],[h.xb,h.yb0,h.zb],[h.xb,h.yb1,h.zb],[-h.xb,h.yb1,h.zb]];
      const N4=[[0,-1,-0.5],[1,0,-0.5],[0,1,-0.5],[-1,0,-0.5]];
      for(let k=0;k<4;k++){ const k2=(k+1)%4; face([B4[k],B4[k2],T4[k2],T4[k]],'steel',-0.2,0,N4[k]); }
      face(T4.map((p)=>[p[0]*0.90,(p[1]-(h.y0+h.y1)/2)*0.90+(h.y0+h.y1)/2,h.zt-0.05]),'dark',-2.5,0,[0,0,1]);    // the crop in it
      for(const sx of [-1,1]) for(const y of [h.yb0,h.yb1]) box([sx*0.24,y,(DECK+h.zb)/2],[0.04,0.04,(h.zb-DECK)/2],'dark',0.6,0); }
    // ---- the grading conveyor: an inclined belt from under the drum to a head over the bulk bag ----
    SEC='conveyor';
    { const b=BELT, n=[0,-0.5,1];
      face([[-b.x,b.y0,b.z0],[b.x,b.y0,b.z0],[b.x,b.y1,b.z1],[-b.x,b.y1,b.z1]],'dark',-0.5,0,n);
      for(const sx of [-1,1]){ tube([sx*(b.x+0.04),b.y0,b.z0+0.03],[sx*(b.x+0.04),b.y1,b.z1+0.03],0.045,'steel',0.3,0);
        box([sx*(b.x+0.04),b.y1+0.12,(DECK+b.z1-0.10)/2],[0.04,0.04,(b.z1-0.10-DECK)/2],'steel',0.3,0); }
      face([[-b.x*0.7,lerp(b.y0,b.y1,0.30),lerp(b.z0,b.z1,0.30)+0.02],[b.x*0.7,lerp(b.y0,b.y1,0.30),lerp(b.z0,b.z1,0.30)+0.02],
            [b.x*0.7,lerp(b.y0,b.y1,0.80),lerp(b.z0,b.z1,0.80)+0.02],[-b.x*0.7,lerp(b.y0,b.y1,0.80),lerp(b.z0,b.z1,0.80)+0.02]],'dark',-2.5,0.01,n); }   // mussels riding the belt
    // ---- bulk bags: soft white one-tonne bags with a lifting loop at each corner; one under the conveyor's head, filling; a full one in each quarter ----
    SEC='bag';
    for(const g of BAGS){ const zt=DECK+2*BAG;
      box([g.x,g.y,DECK+BAG*0.5],[BAG,BAG,BAG*0.5],'house',-1.0,0);                                 // a soft white woven bag: the full belly
      box([g.x,g.y,DECK+BAG*1.5],[BAG-0.03,BAG-0.03,BAG*0.5],'house',-0.2,0);                       // and the slacker top of it
      face([[g.x-BAG+0.06,g.y-BAG+0.06,zt-g.fill],[g.x+BAG-0.06,g.y-BAG+0.06,zt-g.fill],[g.x+BAG-0.06,g.y+BAG-0.06,zt-g.fill],[g.x-BAG+0.06,g.y+BAG-0.06,zt-g.fill]],'dark',-2.5,0.31,[0,0,1]);
      for(const sx of [-1,1]) for(const sy of [-1,1]) box([g.x+sx*(BAG-0.08),g.y+sy*(BAG-0.08),zt+0.08],[0.05,0.05,0.08],'stripe',0.4,0); }   // the four lifting loops, standing at the corners
    // ---- mussel totes in three stacks along the port bulwark, the top one of each full ----
    SEC='tote';
    for(const t of TOTES) for(let k=0;k<t.n;k++){ const z=DECK+k*TOTE.h;
      box([t.x,t.y,z+TOTE.h/2],[TOTE.hx,TOTE.hy,TOTE.h/2],'tote',(k%2)?-1.0:0,0);   // one plain block a tote, every other one a step darker: a rim 2 cm proud scattered single pixels
      if(k===t.n-1) face([[t.x-TOTE.hx+0.05,t.y-TOTE.hy+0.05,z+TOTE.h+0.002],[t.x+TOTE.hx-0.05,t.y-TOTE.hy+0.05,z+TOTE.h+0.002],[t.x+TOTE.hx-0.05,t.y+TOTE.hy-0.05,z+TOTE.h+0.002],[t.x-TOTE.hx+0.05,t.y+TOTE.hy-0.05,z+TOTE.h+0.002]],'dark',-2.5,0.01,[0,0,1]); }
    // ---- lease buoys and a coil of rope, port side forward of the totes ----
    SEC='buoy';
    for(const [x,y] of BUOYS){ prism([x,y,DECK],[x,y,DECK+0.30],0.20,8,'buoy',0.2,0); prism([x,y,DECK+0.30],[x,y,DECK+0.42],0.20,8,'buoy',0.6,0,0.09); box([x,y,DECK+0.47],[0.045,0.045,0.05],'dark',1.0,0); }
    SEC='coil';
    ring([COIL.x,COIL.y,DECK+0.03],[1,0,0],[0,1,0],COIL.ri,COIL.ro,8,'rope',0.2,0.03,[0,0,1]);
  })();

  // ---- the parts that move ----
  // the boom at t (0 stowed, 1 out): a slewing column on the pedestal, a main boom, a knuckle jib, a ram under each,
  // a hook on a wire. Returns the geometry the backbone and the anchors read.
  function boomGeo(t){ t=clamp01(t); const C=CRANE, sl=lerp(C.slew[0],C.slew[1],t)*DEG, am=lerp(C.mainDeg[0],C.mainDeg[1],t)*DEG, aj=lerp(C.jibDeg[0],C.jibDeg[1],t)*DEG;
    const d=[Math.cos(sl),Math.sin(sl),0], foot=[C.x,C.y,DECK+C.baseH+0.08], head=[C.x,C.y,DECK+C.colH];
    const along=(P,a,len)=>[P[0]+d[0]*Math.cos(a)*len,P[1]+d[1]*Math.cos(a)*len,P[2]+Math.sin(a)*len];
    const knuckle=along(head,am,C.main), tip=along(knuckle,aj,C.jib), hook=[tip[0],tip[1],Math.max(capZ(uOf(tip[1]))+0.35,tip[2]-1.10)];
    return { d, foot, head, knuckle, tip, hook, along, am, aj }; }
  function boomFaces(t, out){ const save=[OUT,SEC]; OUT=out; SEC='boom';
    const G=boomGeo(t), C=CRANE;
    tube(G.foot,G.head,C.col,'gear',0,0);
    tube(G.head,G.knuckle,C.beam,'gear',0.4,0);
    tube(G.knuckle,G.tip,C.beam*0.85,'gear',0.4,0);
    box(G.knuckle,[0.10,0.10,0.10],'dark',1.0,0);
    // the two hydraulic rams: a dark barrel and a bright rod each
    const ram=(A,B)=>{ const M=[0,1,2].map((k)=>A[k]+(B[k]-A[k])*0.58); tube(A,M,0.06,'dark',0.8,0); tube(M,B,0.035,'steel',1.6,0); };
    ram([G.foot[0]+G.d[0]*0.20,G.foot[1]+G.d[1]*0.20,G.foot[2]+0.15],G.along(G.head,G.am,1.00));                                // the main ram
    ram(G.along(G.head,G.am,C.main-1.05),G.along(G.knuckle,G.aj,0.65));                                                         // the jib ram
    tube(G.tip,[G.hook[0],G.hook[1],G.hook[2]+0.10],0.03,'dark',-1.0,0);                                                        // the wire
    box(G.hook,[0.07,0.07,0.10],'dark',1.5,0);                                                                                  // the hook block
    OUT=save[0]; SEC=save[1]; return out; }
  // the backbone: the lease's line led aboard over the two rail rollers, its ends running down into the water ahead
  // and astern, mussel socks hanging from it along the rail; with the boom out its bight is lifted on the hook
  function backboneLine(boomT){ const xr=(y)=>station(uOf(y)).ws-0.045, zr=(y)=>capZ(uOf(y))+0.20;
    const A=[2.95,ROLLERS[0]+3.30,DWL-0.10], R1=[xr(ROLLERS[0]),ROLLERS[0],zr(ROLLERS[0])], R2=[xr(ROLLERS[1]),ROLLERS[1],zr(ROLLERS[1])], B=[2.95,ROLLERS[1]-2.60,DWL-0.10];
    const pts=[A,R1];
    if(boomT>0.5){ const hk=boomGeo(boomT).hook; pts.push([hk[0],hk[1],hk[2]-0.12]); }
    else { const ym=(ROLLERS[0]+ROLLERS[1])/2; pts.push([xr(ym)+0.10,ym,zr(ym)-0.10]); }
    pts.push(R2,B); return pts; }
  function backboneFaces(boomT, out){ const save=[OUT,SEC]; OUT=out; SEC='backbone';
    const P=backboneLine(boomT);
    for(let i=0;i+1<P.length;i++) tube(P[i],P[i+1],0.035,'rope',0.6,0);
    // the socks: one every 0.42 m along the two lifted legs, hanging to just under the water
    for(const [a,b] of [[P[1],P[2]],[P[2],P[3]]]){ const len=Math.hypot(b[0]-a[0],b[1]-a[1],b[2]-a[2]), n=Math.max(2,Math.round(len/0.42));
      for(let k=1;k<n;k++){ const p=[lerp(a[0],b[0],k/n),lerp(a[1],b[1],k/n),lerp(a[2],b[2],k/n)], x=Math.max(p[0],station(uOf(p[1])).ws+0.16);
        prism([x,p[1],DWL-0.12],[x,p[1],p[2]],0.085,6,'dark',-1.0,0); } }
    // a float on each leg where it leaves the water
    for(const [a,b] of [[P[0],P[1]],[P[4],P[3]]]){ const k=0.16, c=[lerp(a[0],b[0],k),lerp(a[1],b[1],k),DWL+0.06]; prism([c[0],c[1],DWL-0.08],[c[0],c[1],DWL+0.16],0.17,8,'buoy',0.4,0); }
    OUT=save[0]; SEC=save[1]; return out; }
  // the door's leaf at t: a slab hinged on the doorway's port jamb, swinging aft over the deck and on round until it stands out past the house's port side; a light in it
  function leafFaces(t, out){ const save=[OUT,SEC]; OUT=out; SEC='leaf';
    const a=clamp01(t)*DOOR.maxDeg*DEG, w=DOOR.x1-DOOR.x0, hx=DOOR.x0, hy=HY0, d=[Math.cos(a),-Math.sin(a)], n=[-Math.sin(a),-Math.cos(a)];
    const P=(s,k,z)=>[hx+d[0]*w*s+n[0]*DOOR.t*k, hy+d[1]*w*s+n[1]*DOOR.t*k, z], z0=DOOR.z0, z1=DOOR.z1, n3=[n[0],n[1],0], d3=[d[0],d[1],0];
    face([P(0,1,z0),P(1,1,z0),P(1,1,z1),P(0,1,z1)],'stripe',0,0,n3);                      // the outer skin: painted the rail's colour
    face([P(0,0,z0),P(1,0,z0),P(1,0,z1),P(0,0,z1)],'stripe',-1.0,0,v_mul(n3,-1));         // the inner skin
    face([P(1,0,z0),P(1,1,z0),P(1,1,z1),P(1,0,z1)],'house',-0.3,0,d3);                    // the free edge
    face([P(0,0,z1),P(1,0,z1),P(1,1,z1),P(0,1,z1)],'house',0,0,[0,0,1]);                  // the top edge
    const G=(s,z)=>{ const p=P(s,1,z); return [p[0]+n[0]*0.006,p[1]+n[1]*0.006,p[2]]; };
    face([G(0.18,1.95),G(0.82,1.95),G(0.82,2.55),G(0.18,2.55)],'glass',0.6,0.02,n3);
    const K=(s,z)=>{ const p=P(s,1,z); return [p[0]+n[0]*0.03,p[1]+n[1]*0.03,p[2]]; };
    face([K(0.80,DECK+0.95),K(0.92,DECK+0.95),K(0.92,DECK+1.13),K(0.80,DECK+1.13)],'steel',1.0,0.03,n3);   // the handle
    OUT=save[0]; SEC=save[1]; return out; }

  // ---- the room: the wheelhouse, one mesh, every face turned to the side it is seen from ----
  function wheelFaces(out){ const save=[OUT,SEC]; OUT=out; SEC='wheel';
    const rk=WHEEL_GEO.rake*DEG, ax=[0,-Math.cos(rk),Math.sin(rk)], e1=[1,0,0], e2=v_cross(ax,e1), c=[WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z];
    ring(c,e1,e2,WHEEL_GEO.rimIn,WHEEL_GEO.rad,WHEEL_GEO.seg,'joinery',1.5,0.02,ax,1);
    ring(c,e1,e2,0,WHEEL_GEO.hubR+0.02,6,'steel',1.0,0.02,ax,1);
    OUT=save[0]; SEC=save[1]; return out; }
  (function buildRoom(){ OUT=RF;
    const xi=HW-LIN, y0=HY0+LIN, zf=DECK+0.012, zc=HT-0.02, fy=(z)=>frontY(z)-LIN;
    SEC='room_floor';
    face([[-xi,y0,zf],[xi,y0,zf],[xi,fy(DECK),zf],[-xi,fy(DECK),zf]],'sole',0,0,[0,0,1]);
    SEC='room_lining';
    for(const side of [-1,1]){ const x=side*xi, n=[-side,0,0];
      face([[x,y0,zf],[x,fy(DECK),zf],[x,fy(WS0),WS0],[x,fy(zc),zc],[x,y0,zc]],'lining',-0.3,0,n);
      for(const [ya,yb] of W_SIDE) face([[x-side*0.004,ya,1.95],[x-side*0.004,yb,1.95],[x-side*0.004,yb,2.60],[x-side*0.004,ya,2.60]],'glass',2.2,0.01,n); }
    face([[-xi,fy(DECK),zf],[xi,fy(DECK),zf],[xi,fy(WS0),WS0],[-xi,fy(WS0),WS0]],'lining',-0.3,0,[0,-1,0]);
    face([[-xi,fy(WS0),WS0],[xi,fy(WS0),WS0],[xi,fy(zc),zc],[-xi,fy(zc),zc]],'lining',-0.3,0,[0,-1,-0.3]);
    { const P=(x,t)=>[x,fy(WS0+(zc-WS0)*t)-0.004,WS0+(zc-WS0)*t];
      for(const [xa,xb] of W_FRONT) face([P(xa,0.10),P(xb,0.10),P(xb,0.86),P(xa,0.86)],'glass',2.2,0.01,[0,-1,-0.3]); }
    { const n=[0,1,0];
      face([[-xi,y0,zf],[DOOR.x0,y0,zf],[DOOR.x0,y0,zc],[-xi,y0,zc]],'lining',-0.3,0,n);
      face([[DOOR.x1,y0,zf],[xi,y0,zf],[xi,y0,zc],[DOOR.x1,y0,zc]],'lining',-0.3,0,n);
      face([[DOOR.x0,y0,DOOR.z1],[DOOR.x1,y0,DOOR.z1],[DOOR.x1,y0,zc],[DOOR.x0,y0,zc]],'lining',-0.3,0,n);
      face(aftPane(y0+0.004),'glass',2.2,0.01,n);
      SEC='room_fit';
      face([[-0.92,y0+0.03,DECK+0.75],[-0.52,y0+0.03,DECK+0.75],[-0.52,y0+0.03,DECK+1.12],[-0.92,y0+0.03,DECK+1.12]],'gear',0.5,0.02,n); }   // oilskins on their hook
    // the helm console across the starboard forward corner, its screen, the wheel on its aft face
    SEC='room_fit';
    { const c=CONSOLE; box([(c.x0+c.x1)/2,(c.y0+c.y1)/2,(DECK+c.z)/2+0.006],[(c.x1-c.x0)/2,(c.y1-c.y0)/2,(c.z-DECK)/2-0.006],'console',0.5,0);
      face([[c.x0+0.10,c.y0+0.10,c.z+0.004],[c.x0+0.46,c.y0+0.10,c.z+0.004],[c.x0+0.46,c.y1-0.08,c.z+0.004],[c.x0+0.10,c.y1-0.08,c.z+0.004]],'screen',0.5,0.02,[0,0,1]); }
    wheelFaces(RF);
    // the helm chair: a pedestal, the seat, its back
    SEC='room_fit';
    box([HELM_SEAT.x,HELM_SEAT.y,(DECK+HELM_SEAT.z-0.10)/2+0.006],[0.06,0.06,(HELM_SEAT.z-0.10-DECK)/2-0.006],'steel',-0.5,0);
    box([HELM_SEAT.x,HELM_SEAT.y,HELM_SEAT.z-0.05],[0.22,0.21,0.05],'cushion',0.4,0);
    box([HELM_SEAT.x,HELM_SEAT.y-0.25,HELM_SEAT.z+0.22],[0.22,0.045,0.27],'cushion',0.4,0);
    // the bench along the port side: a locker box under a cushion
    { const b=BENCH; box([(b.x0+b.x1)/2,(b.y0+b.y1)/2,(DECK+b.z)/2+0.006],[(b.x1-b.x0)/2,(b.y1-b.y0)/2,(b.z-DECK)/2-0.006],'joinery',0,0);
      box([(b.x0+b.x1)/2,(b.y0+b.y1)/2,b.z+b.cush/2],[(b.x1-b.x0)/2-0.02,(b.y1-b.y0)/2-0.02,b.cush/2],'cushion',0.4,0); }
    OUT=F;
  })();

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
    opts=norm(opts); const s=stateOf(opts);
    return _toRGBA(_paint(faceList(opts).concat(doorFaces(s.door)), Object.assign({}, opts, {dir}), matsFor(opts), true));   // the leaf: doorFaces(t)
  }
  // the screen box of everything she can draw (every state at both ends), at a facing and a rock frame
  function bounds(dir, opts){
    opts=Object.assign({}, norm(opts), {dir}); const B=camBasis(opts);
    let x0=1e9,y0=1e9,x1=-1e9,y1=-1e9;
    for(const st of [{boom:0,backbone:true},{boom:1,backbone:true}]) for(const f of faceList(st).concat(doorFaces(0),doorFaces(1))) for(const p of f.v){
      const q=projVert(p[0],p[1],p[2],B); if(q.sx<x0)x0=q.sx; if(q.sx>x1)x1=q.sx; if(q.sy<y0)y0=q.sy; if(q.sy>y1)y1=q.sy; }
    return { x0, y0, x1, y1 };
  }

  // ==================================================================================================
  // THE HULL LAYOUT (docs/art/hull-layout-spec.md). faceList() gives the faces in build order with the spec's
  // tags, from the section each was drawn in.
  // ==================================================================================================
  const HULL_ID = 'mussel_boat', RIG_FILE = 'musselBoatIsoRig.js', EXPORT_SYMBOL = 'MusselBoatIso', LABEL = 'Mussel boat 34';
  const LV = { hull: 0, main_deck: 1, house: 2, bridge: 3, below: 4, rigging: 5, foredeck: 6, top: 7 };
  const RO = { shell: 0, wall: 1, roof: 2, lining: 3, part: 4, floor: 5, fit: 6, tall: 7, trim: 8, rig: 9 };
  const GHOST_ROLES = ['shell', 'wall', 'roof', 'lining', 'part', 'tall', 'trim'];
  // the build's sections: [level, role]
  const SECTIONS = { hull: ['hull', 'shell'], transom: ['hull', 'shell'], stem: ['hull', 'shell'], lining: ['hull', 'lining'], cap: ['hull', 'trim'], rub: ['hull', 'trim'],
    scupper: ['hull', 'trim'], rail_fit: ['hull', 'fit'], fender: ['hull', 'fit'],
    deck: ['main_deck', 'floor'], step: ['main_deck', 'floor'], bulkhead: ['main_deck', 'wall'], crane_base: ['main_deck', 'tall'], declumper: ['main_deck', 'tall'],
    conveyor: ['main_deck', 'tall'], bag: ['main_deck', 'fit'], tote: ['main_deck', 'fit'], buoy: ['main_deck', 'fit'], coil: ['main_deck', 'fit'],
    fdeck: ['foredeck', 'floor'], fdeck_fit: ['foredeck', 'fit'],
    house: ['house', 'wall'], glass: ['house', 'wall'], house_fit: ['house', 'fit'], leaf: ['house', 'wall'],
    roof: ['top', 'roof'], roof_fit: ['top', 'fit'],
    boom: ['rigging', 'rig'], backbone: ['rigging', 'rig'],
    room_floor: ['house', 'floor'], room_lining: ['house', 'lining'], room_fit: ['house', 'fit'], wheel: ['house', 'fit'] };
  const ORDER = ['N','NE','E','SE','S','SW','W','NW'];
  const FRAME = 'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  // the walker: radius = the largest collider of character rig 10.3's cast (0.23 m), stepTol = v3's, as on every layout hull
  const WALK = { radius: 0.23, stepTol: 0.34 };
  const RULE = 'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. ' +
    'Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; ' +
    'cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';
  const COCKPIT_Z = DECK, LOA = L;
  const ROOF_Z = q3(HT + ROOF_T), CEIL_Z = HT;

  // ---- WEAR MARKS (docs/art/boat-wear-and-upkeep.md). The deck's marks lie on the deck's own plane (one flat
  // surface, one normal, one bias), each a flat shape with slanted ends, proud of it by WEAR_LIFT in depth only. The
  // topsides' marks lie on the twisted quads of the topsides band (wMark), lifted toward the sea.
  (function buildWear(){
    const put = (f, sec) => { f.sec = sec; WF.push(f); };
    const dz = DECK, dk = (mat, poly) => put({ v: facing(poly.map((p) => [p[0], p[1], dz]), [0,0,1]), mat, b: 0, db: WEAR_LIFT }, 'deck');
    // used: mud in the two working lanes, and abaft the hopper where the socks are stripped
    dk('dmud', [[1.10,-3.42],[1.70,-3.50],[1.70,-1.98],[1.10,-1.90]]);
    dk('dmud', [[-1.50,-3.32],[-0.70,-3.40],[-0.70,-2.68],[-1.50,-2.60]]);
    // dirty: byssus and weed trodden in by the working rail, where the socks come aboard
    dk('dweed', [[1.10,-1.52],[1.90,-1.60],[1.90,-0.88],[1.10,-0.80]]);
    // the topsides band: per segment, a patch from share t0 to t1 of the band's height, from y0 to y1
    function hpiece(side, mat, y0, y1, t0, t1){ const out=[side,0.15,-0.2];
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, a=Math.max(uOf(y0),u0), b=Math.min(uOf(y1),u1); if(b-a<1e-6) continue;
        const z0=bandsAt(u0), z1=bandsAt(u1);
        const raw=[skinZ(side,u0,z0[1]),skinZ(side,u1,z1[1]),skinZ(side,u1,z1[2]),skinZ(side,u0,z0[2])], v=facing(raw,out), rev=v!==raw;
        const sa=(a-u0)/(u1-u0), sb=(b-u0)/(u1-u0), st=[[sa,t0],[sb,t0],[sb,t1],[sa,t1]].map(([s,t])=>[s, rev ? 1-t : t]);
        put(wMark({ v, b: BAND_B[1], db: 0 }, st, mat, out), 'hull'); } }
    // dirty: the scum line over the boot, amidships both sides
    hpiece( 1,'hscum',-3.25,-0.25,0.06,0.46); hpiece(-1,'hscum',-3.00,-1.50,0.06,0.46);
    // worn: scuffs on the topsides, the port side where she lies alongside, the starboard under the working rail
    // (between the freeing ports, which cut the band at deck level)
    hpiece(-1,'scuff',-2.98,-2.22,0.52,0.94); hpiece(-1,'scuff',-1.78,-1.10,0.52,0.94);
    hpiece( 1,'scuff',-1.78,-1.02,0.52,0.94); hpiece( 1,'scuff',-0.58, 0.18,0.52,0.94);
  })();

  // state: { boom 0..1, backbone true|false }; doorOpen is render's (the leaf is doorFaces(t)); wear is opt-in
  function stateOf(o) { o = (o && typeof o === 'object') ? o : {};
    return { boom: clamp01(+o.boom || 0), backbone: o.backbone === true, door: clamp01(+(o.doorOpen != null ? o.doorOpen : o.door) || 0), wear: o.wear != null && o.wear !== false }; }
  function tagged(f, it) { const t = SECTIONS[f.sec]; const o = { v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, lv: LV[t[0]], ro: RO[t[1]], it: !!it };
    if (f.tag) o.tag = f.tag; return o; }
  const _boomCache = {};
  function faceList(state, tower) { const s = stateOf(state), out = [];
    for (const f of F) out.push(tagged(f));
    const bk = String(s.boom); if (!_boomCache[bk]) _boomCache[bk] = boomFaces(s.boom, []);
    for (const f of _boomCache[bk]) out.push(tagged(f));
    if (s.backbone) for (const f of backboneFaces(s.boom, [])) out.push(tagged(f));
    if (s.wear) for (const f of WF) out.push(tagged(f));                                          // the wear marks, last
    return out; }
  function partFaces(id, state) { const s = stateOf(state);
    if (id === 'door') return doorFaces(state);
    if (id === 'boom') return boomFaces(s.boom, []).map((f) => tagged(f));
    if (id === 'backbone') return backboneFaces(s.boom, []).map((f) => tagged(f));
    if (id === 'wheel') return RF.filter((f) => f.tag === 1).map((f) => tagged(f, true));
    return []; }
  function interiorFaces() { return RF.map((f) => tagged(f, true)); }
  // the leaf: shut at t 0; t 0..1 swings it aft about its port jamb through DOOR.maxDeg. t is a number, or a
  // state with doorOpen (or door)
  function doorFaces(t) { if (t && typeof t === 'object') t = t.doorOpen != null ? t.doorOpen : t.door;
    return leafFaces(clamp01(+t || 0), []).map((f) => tagged(f)); }
  // the room against the house's shell: every vertex inside the walls, abaft the raked front, over the deck and
  // under the roof's underside
  function fitCheck(tol) { tol = tol == null ? 0.01 : tol; let worst = 0, at = null, outside = 0, nv = 0;
    for (const f of RF) for (const p of f.v) { nv++;
      const e = Math.max(Math.abs(p[0]) - HW, HY0 - p[1], p[1] - frontY(p[2]), DECK - p[2], p[2] - CEIL_Z);
      if (e > tol) outside++; if (e > worst) { worst = e; at = v3(p); } }
    return { tol, faces: RF.length, vertices: nv, outside, worst: q3(worst), worstAt: at }; }
  const CUTAWAY = { ghost: { deck: [], house: ['top', 'house'] }, gate: { deck: [], house: ['top', 'house'] }, shows: { deck: null, house: 'house' },
    note: 'gate lists are complete lift sets in ghost’s vocabulary (whole levels). deck lifts nothing. Under house the top and the house lift: the roof and the walls come back as ghost, ' +
      'the radar, mast, floods, life rings, sidelights and hose reel (fit) do not; the wheelhouse room shows.' };
  function doorGeo() { const R = WALK.radius, w = DOOR.x1 - DOOR.x0, yh = HY0;
    // clear when the walker, at the doorway's starboard limit (x1 - R), passes the leaf's free edge
    const clearAt = q3(Math.acos(Math.max(-1, Math.min(1, (w - 2 * R) / w))) / DEG / DOOR.maxDeg);
    const keepClear = [[q3(DOOR.x0), q3(yh)]]; for (let k = 0; k <= 8; k++) { const a = k / 8 * DOOR.maxDeg * DEG; keepClear.push([q3(DOOR.x0 + w * Math.cos(a)), q3(yh - w * Math.sin(a))]); }
    return { id: 'wheelhouse_door', kind: 'hinge', face: 'aft', y: q3(HY0), x0: DOOR.x0, x1: DOOR.x1, z0: q3(DOOR.z0), z1: q3(DOOR.z1), sillZ: q3(DECK),
      hinge: { x: DOOR.x0, y: q3(yh), z0: q3(DOOR.z0), z1: q3(DOOR.z1), side: 'port' }, maxDeg: DOOR.maxDeg, swings: 'aft', opensTo: 'aft',
      clearAt, keepClear, leaf: 'doorFaces(t)', lv: 'house', ro: 'wall',
      clear: { width: q3(w), height: q3(DOOR.z1 - DOOR.z0) },
      note: 'the wheelhouse door, in its aft wall on the working deck: at the port end of it: hinged on its port jamb, painted the rail’s colour, swinging aft and on round to hook back against the wall, where it stands out past the house’s port side. Shut until opened; E opens it. No coaming: the sill is the deck. ' +
        'keepClear is the swept arc: the leaf’s collider.' }; }
  function levels() { return [
    { id: 'main_deck', deck: 'working_deck', sole: DECK, ceil: null, kind: 'open', soleZ: DECK, ceilingZ: null,
      ceiling: { kind: 'open', lid: null, note: 'the working deck, the side decks beside the house and the steps to the foredeck: under the sky' } },
    { id: 'house', deck: 'wheelhouse', sole: DECK, ceil: q3(CEIL_Z), kind: 'hard', soleZ: DECK, ceilingZ: q3(CEIL_Z),
      ceiling: { kind: 'hard', lid: 'top', z: q3(CEIL_Z), of: 'the wheelhouse roof (level top): its underside ' + q3(CEIL_Z) + ', ' + q3(CEIL_Z - DECK) + ' m clear over the sole. It lifts under cut key house.' } },
    { id: 'foredeck', deck: 'foredeck', sole: FDZ, ceil: null, kind: 'open', soleZ: FDZ, ceilingZ: null,
      ceiling: { kind: 'open', lid: null, note: 'the raised foredeck ahead of the house, flat, inside a bulwark that grows from ' + q3(sheerZ(U_FD) - FDZ) + ' m at the break to ' + q3(sheerZ(1) - FDZ) + ' m at the stem' } },
    { id: 'top', deck: 'wheelhouse_roof', sole: ROOF_Z, ceil: null, kind: 'open', soleZ: ROOF_Z, ceilingZ: null,
      ceiling: { kind: 'open', lid: null, note: 'the wheelhouse roof: not a standing surface (see _excluded wheelhouse_roof)' } },
  ]; }
  function geometry() { const g1 = boomGeo(1), g0 = boomGeo(0);
    return {
      schema: 'hidden-harbours/hull-geometry@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, units: 'metres', frame: FRAME,
      ids: Object.assign({}, LV), roles: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice(), dwlZ: DWL,
      levels: levels(),
      cutaway: JSON.parse(JSON.stringify(CUTAWAY)),
      door: doorGeo(),
      parts: [
        { id: 'boom', group: 'state', state: 'boom', lv: 'rigging', ro: 'rig', pedestal: v3([CRANE.x, CRANE.y, DECK + CRANE.baseH]), slewAxis: [0, 0, 1], slewDeg: CRANE.slew.slice(),
          mainDeg: CRANE.mainDeg.slice(), jibDeg: CRANE.jibDeg.slice(), head: v3(g0.head), tipStowed: v3(g0.tip), tipOut: v3(g1.tip), hookOut: v3(g1.hook),
          note: 'the knuckle boom: boom 0..1 slews the column from pointing aft to pointing to starboard, raises the main boom and opens the jib. partFaces(\'boom\', state) gives it alone; the pedestal stays (main_deck, tall)' },
        { id: 'backbone', group: 'state', state: 'backbone', lv: 'rigging', ro: 'rig', rollers: ROLLERS.map((y) => v3([station(uOf(y)).ws - 0.045, y, capZ(uOf(y)) + 0.18])),
          note: 'the lease’s backbone line over the starboard rail between the two rollers, its socks hanging outboard, a float on each leg; with boom over 0.5 its bight hangs from the hook. partFaces(\'backbone\', state)' },
        { id: 'wheel', group: 'tag', tag: 1, lv: 'house', ro: 'fit', room: true, hub: v3([WHEEL_HUB.x, WHEEL_HUB.y, WHEEL_HUB.z]),
          axis: v3([0, -Math.cos(WHEEL_GEO.rake * DEG), Math.sin(WHEEL_GEO.rake * DEG)]), rake_deg: WHEEL_GEO.rake, radius: WHEEL_GEO.rad,
          note: 'the wheel is in the room (interiorFaces, tag 1): it turns about axis through hub. partFaces(\'wheel\') gives it alone' },
        { id: 'door', group: 'doorFaces', lv: 'house', ro: 'wall', kind: 'hinge', maxDeg: DOOR.maxDeg, opensTo: 'aft', note: 'doorFaces(t): see door' },
      ],
      states: { boom: '0..1 (0 stowed along the starboard side, 1 swung out over the working rail)', backbone: 'true|false: the backbone line over the starboard rail',
        doorOpen: '0..1 (render option; the leaf is doorFaces(t))' },
    };
  }
  // renderCut(dir, key, opts): the gate's lift set dropped (whole levels, or level:role); the shown level's room drawn,
  // its front faces only, moved toward the camera by the hull's bounding diagonal, its own db kept on top
  function renderCut(dir, key, opts) { opts = norm(opts);
    if (!Object.prototype.hasOwnProperty.call(CUTAWAY.gate, key)) throw new Error('renderCut: no cut key ' + key);
    const whole = new Set(), roles = new Map();
    for (const e of CUTAWAY.gate[key]) { const k = e.indexOf(':'); if (k < 0) { whole.add(LV[e]); continue; }
      const l = LV[e.slice(0, k)]; if (!roles.has(l)) roles.set(l, new Set()); roles.get(l).add(RO[e.slice(k + 1)]); }
    const lifted = (f) => whole.has(f.lv) || (roles.has(f.lv) && roles.get(f.lv).has(f.ro));
    const s = stateOf(opts), all = faceList(opts), ext = all.concat(doorFaces(s.door)).filter((f) => !lifted(f)), room = [];
    const shown = CUTAWAY.shows[key] != null ? LV[CUTAWAY.shows[key]] : null;
    if (shown != null) { const B = camBasis(Object.assign({}, opts, { dir }));
      let x0 = Infinity, y0 = Infinity, z0 = Infinity, x1 = -Infinity, y1 = -Infinity, z1 = -Infinity;
      for (const f of all) for (const p of f.v) { if (p[0] < x0) x0 = p[0]; if (p[0] > x1) x1 = p[0]; if (p[1] < y0) y0 = p[1]; if (p[1] > y1) y1 = p[1]; if (p[2] < z0) z0 = p[2]; if (p[2] > z1) z1 = p[2]; }
      const shift = Math.hypot(x1 - x0, y1 - y0, z1 - z0);
      for (const f of interiorFaces()) { if (f.lv !== shown) continue;
        const rv = f.v.map((p) => projVert(p[0], p[1], p[2], B)); let ny = 0, nz = 0;
        for (let i = 0; i < rv.length; i++) { const a = rv[i], b = rv[(i + 1) % rv.length]; ny += (a.zr - b.zr) * (a.xr + b.xr); nz += (a.xr - b.xr) * (a.yr + b.yr); }
        if (-ny * B.ce + nz * B.se < 0) continue;   // turned away from the camera
        room.push(Object.assign({}, f, { db: (f.db || 0) + shift })); } }
    return _toRGBA(_paint(ext.concat(room), Object.assign({}, opts, { dir }), matsFor(opts), true)); }

  // ---- the walk: written to her walk file by the hull-walk writer, never by hand ----
  function wPip(p, poly) { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const a = poly[i], b = poly[j];
      if ((a[1] > p[1]) !== (b[1] > p[1]) && p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]) c = !c; } return c; }
  function wEdgeD(p, poly) { let d = Infinity; for (let i = 0; i < poly.length; i++) { const a = poly[i], b = poly[(i + 1) % poly.length], dx = b[0] - a[0], dy = b[1] - a[1], L2 = dx * dx + dy * dy;
      const t = L2 ? Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / L2)) : 0; d = Math.min(d, Math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy)); } return d; }
  // a deck's edge in plan: the bulwark's inside at the deck's height, stern to bow, both sides (CCW)
  function deckEdge(z, uA, uB, n) { const rt = [], lt = [];
    for (let i = 0; i <= n; i++) { const u = uA + (uB - uA) * i / n, p = skinZ(1, u, z, TH); rt.push([p[0], p[1]]); lt.unshift([-p[0], p[1]]); }
    return rt.concat(lt); }
  const MD_EDGE = (() => { const e = deckEdge(DECK, 0, U_FD, 64); e[0][1] = e[e.length - 1][1] = -HALF + TH; return e; })();
  const FD_EDGE = deckEdge(FDZ, U_FD, 0.999, 48);
  const discFits = (x, y, edge) => wPip([x, y], edge) && wEdgeD([x, y], edge) >= WALK.radius - 1e-9;
  // the widest half-breadth (mm) at which the walker's disc fits inside an edge on row y
  function halfFit(edge, y) { if (!discFits(0, y, edge)) return 0; let h = 0; while (h < 4000 && discFits((h + 1) / 1000, y, edge)) h++; return h / 1000; }
  const rect = (x0, y0, x1, y1) => [[q3(x0), q3(y0)], [q3(x1), q3(y0)], [q3(x1), q3(y1)], [q3(x0), q3(y1)]];
  const grow = (x0, y0, x1, y1) => rect(x0 - WALK.radius, y0 - WALK.radius, x1 + WALK.radius, y1 + WALK.radius);   // a fitting's footprint, grown by the walker
  function walk() {
    const R = WALK.radius;
    // ---- the working deck: one area, U-shaped round the house, the gear cut out of it
    const yA = q3(-HALF + TH + R), yB = q3(HY0 - R), yS = STEP.y0, xin = q3(HW + R);
    const rowsA = [], rowsB = [];
    for (let y = yA; y < yB - 1e-6; y += 0.25) rowsA.push(q3(y)); rowsA.push(yB);
    for (let y = yB; y < yS - 1e-6; y += 0.25) rowsB.push(q3(y)); rowsB.push(yS);
    const hd = (y) => Math.floor((halfFit(MD_EDGE, y) - 0.002) * 1000) / 1000;
    const star = rowsA.concat(rowsB.slice(1)).map((y) => [hd(y), y]);
    const deckPoly = star.concat([[xin, yS], [xin, yB], [-xin, yB], [-xin, yS]], star.slice().reverse().map((p) => [-p[0], p[1]]));
    const toteX = TOTES[0].x + TOTE.hx, dy0 = BAGS[0].y - BAG;
    const holes = [
      grow(-0.45, dy0, 0.45, HOPPER.y1),                                                        // the declumper, the conveyor and the bag it fills
      grow(CRANE.x - CRANE.base - 0.12, CRANE.y - CRANE.base, CRANE.x + CRANE.base, CRANE.y + CRANE.base),   // the boom's pedestal and its controls
      grow(-2.30, TOTES[2].y - TOTE.hy, toteX, COIL.y + COIL.ro),                               // the totes, the buoys and the coil along the port bulwark
      grow(-2.30, -5.30, BAGS[1].x + BAG, BAGS[1].y + BAG),                                     // the port quarter's bulk bag
      grow(BAGS[2].x - BAG, -5.30, 2.30, BAGS[2].y + BAG),                                      // the starboard quarter's
    ];
    const deck = { id: 'deck', cut: 'deck', z: DECK, poly: deckPoly, holes,
      note: 'the working deck, transom to the house, and the two side decks beside the house as far as the steps: one floor, flat. The engine hatch is flush and walked over. ' +
        'Holes: the declumper with its conveyor and bag, the boom’s pedestal, the totes, buoys and coil to port, a bulk bag in each quarter (each grown by the walker’s radius).' };
    // ---- the steps and the foredeck
    const stepHalf = Math.floor((Math.min(skinZ(1, uOf(STEP.y0), DECK, TH)[0], skinZ(1, uOf(STEP.y1), DECK, TH)[0]) - R) * 1000) / 1000;
    const stepArea = (side) => {
      const p = side > 0 ? rect(xin, STEP.y0, stepHalf, STEP.y1) : rect(-stepHalf, STEP.y0, -xin, STEP.y1);
      return { id: side > 0 ? 'step_star' : 'step_port', cut: 'deck', z: STEPZ, poly: p, holes: [],
        note: 'the step between the house and the bulwark: ' + q3(STEPZ - DECK) + ' m up from the side deck, ' + q3(FDZ - STEPZ) + ' m under the foredeck' }; };
    const fdRows = []; const yF0 = HY1, yF1 = q3(HY1 + R);
    const hf = (y) => Math.floor((halfFit(FD_EDGE, y) - 0.002) * 1000) / 1000;
    let yEnd = yF1; while (yEnd < HALF && hf(q3(yEnd + 0.05)) >= 0.05) yEnd = q3(yEnd + 0.05);
    for (let y = yF1; y < yEnd - 1e-6; y += 0.25) fdRows.push(q3(y)); fdRows.push(yEnd);
    // The step supports the back half of the foot disc at the break. Testing the
    // foredeck alone here returns zero and folds both entry edges across the house.
    const fStar = [[stepHalf, yF0]].concat(fdRows.map((y) => [hf(y), y]));
    const fdPoly = [[xin, yF0]].concat(fStar, fStar.slice().reverse().map((p) => [-p[0], p[1]]), [[-xin, yF0], [-xin, yF1], [xin, yF1]]);
    const foredeck = { id: 'foredeck', cut: 'deck', z: FDZ, poly: fdPoly,
      holes: [grow(-0.20, POST.y - 0.07, 0.20, POST.y + 0.07), grow(0.22, 4.06, 0.62, 4.78)],
      note: 'the raised foredeck, from the house’s front to where the bow closes in. The locker hatch is walked over. Holes: the samson post, the anchor.' };
    // ---- the wheelhouse: the sole between the bench, the chair and the console; the doorway
    const hxm = q3(-(HW - LIN - R)), hx0 = q3(BENCH.x1 + R), hx1 = q3(HW - LIN - R), hy0 = q3(HY0 + LIN + R), hy1 = q3(HY1 - LIN - R);
    const house = { id: 'house', cut: 'house', z: DECK, headroom: q3(CEIL_Z - DECK), poly: rect(hxm, hy0, hx1, hy1),
      holes: [rect(hxm, BENCH.y0 - R, hx0, hy1), rect(CONSOLE.x0 - R, CONSOLE.y0 - R, hx1, hy1), grow(HELM_SEAT.x - 0.22, HELM_SEAT.y - 0.30, HELM_SEAT.x + 0.22, HELM_SEAT.y + 0.21)],
      note: 'the wheelhouse sole, from the door at the port end of the aft wall: ' + q3(CEIL_Z - DECK) + ' m under the roof. Holes: the bench to port, the helm console, the helm chair.' };
    const doorway = { id: 'doorway', cut: 'deck', z: DECK, door: 'wheelhouse_door', poly: rect(DOOR.x0 + R, yB, DOOR.x1 - R, hy0), holes: [],
      note: 'through the wheelhouse door: ' + q3(DOOR.x1 - DOOR.x0) + ' m between the jambs, the walker’s centre in the middle ' + q3(DOOR.x1 - DOOR.x0 - 2 * R) + ' m. Open only when the leaf is clear (house.door.clearAt).' };
    const areas = [deck, stepArea(1), stepArea(-1), foredeck, doorway, house];
    const byId = {}; areas.forEach((a) => { byId[a.id] = a; });
    const onA = (a, x, y) => wPip([x, y], a.poly) && !a.holes.some((h) => wPip([x, y], h));
    const on = (id, x, y) => { const a = byId[id]; if (!onA(a, x, y)) throw new Error(RIG_FILE + ': walk: ' + q3(x) + ', ' + q3(y) + ' is not on ' + id); return { x: q3(x), y: q3(y), z: a.z }; };
    const spawn = { x: 0.9, y: -0.9, area: 'deck' }; on('deck', spawn.x, spawn.y);
    // ---- anchors
    const g0 = boomGeo(0), g1 = boomGeo(1), ym = (ROLLERS[0] + ROLLERS[1]) / 2, um = uOf(ym);
    const RAIL = [station(um).ws - 0.045, ym, capZ(um)];
    const PILOT = [HELM_SEAT.x, HELM_SEAT.y + 0.02, DECK];
    const cleatPos = (c) => { const u = uOf(c.y); return [q4(c.s * (station(u).ws - 0.045)), q4(c.y), q4(capZ(u) + 0.07)]; };
    const benchSeat = [(BENCH.x0 + BENCH.x1) / 2, (BENCH.y0 + BENCH.y1) / 2, BENCH.z + BENCH.cush];
    const door = doorGeo();
    const _excluded = [
      { id: 'wheelhouse_roof', of: 'area', z: ROOF_Z, reason: 'the wheelhouse roof: the radar, the mast, the deck floods, the aerial and the exhaust; no way up, not a standing surface.' },
      { id: 'rail', of: 'area', z: q3(capZ(um)), reason: 'the bulwark’s rail cap: ' + q3(TH + 0.07) + ' m wide, ' + q3(capZ(um) - DECK) + ' m over the working deck and ' + q3(capZ(um) - DWL) +
        ' m over the water. Stepped over to board, worked over, not walked. She has no ladder: a swimmer comes aboard over it (ladderOn).', waitsOn: ['ladderOn'] },
      { id: 'declumper', of: 'area', z: DECK, reason: 'the centreline of the working deck from the hopper to the bulk bag (y ' + q3(dy0) + ' .. ' + HOPPER.y1 + ', 0.9 m wide): the declumper, the conveyor and the bag fill it.' },
      { id: 'port_stowage', of: 'area', z: DECK, reason: 'along the port bulwark (y ' + q3(TOTES[2].y - TOTE.hy) + ' .. ' + q3(COIL.y + COIL.ro) + '): the tote stacks, the lease buoys and the coil of rope.' },
      { id: 'quarters', of: 'area', z: DECK, reason: 'the two quarters abaft y ' + q3(BAGS[1].y + BAG) + ': a full one-tonne bulk bag stands in each.' },
      { id: 'cuddy', of: 'room', reason: 'under the foredeck: ' + q3(FDZ - DECK) + ' m between the hull’s floor and the foredeck, a rope and gear locker reached through the foredeck hatch. Too low for a room, so none is drawn.' },
      { id: 'helm_chair', of: 'seat', at: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), reason: 'the helm chair (interact.helm.seat): the seated helmsman’s place, ' + q3(HELM_SEAT.z - DECK) + ' m over the sole.' },
      { id: 'bench', of: 'seat', at: xyz(benchSeat), reason: 'the bench along the port side of the wheelhouse, ' + q3(BENCH.y1 - BENCH.y0) + ' x ' + q3(BENCH.x1 - BENCH.x0) + ' m, its cushion ' + q3(BENCH.z + BENCH.cush - DECK) +
        ' m over the sole: the crew’s seat on passage. Sitting waits on sit.', waitsOn: ['sit'] },
    ];
    const interact = [
      { id: 'helm', action: 'helm', label: 'Helm', prompt: 'Take the wheel', at: xyz([WHEEL_HUB.x, WHEEL_HUB.y, WHEEL_HUB.z]), reach: on('house', 0.05, 1.70), area: 'house',
        seat: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]) },
      { id: 'wheelhouse_door', action: 'open_close', label: 'Wheelhouse door', prompt: 'Open · shut', state: 'doorOpen', clearAt: door.clearAt,
        at: xyz([(DOOR.x0 + DOOR.x1) / 2, HY0, DECK + 1.0]), reach: on('deck', -0.57, 0.40), area: 'deck' },
      { id: 'boom', action: 'boom', label: 'Boom', prompt: 'Swing out · stow', state: 'boom', at: xyz([CRANE.x - CRANE.base - 0.06, CRANE.y, DECK + 0.62]), reach: on('deck', 1.15, -0.55), area: 'deck' },
      { id: 'working_rail', action: 'haul_backbone', label: 'Working rail', prompt: 'Lift the backbone', state: 'backbone', at: xyz(RAIL), reach: on('deck', 1.70, ym), area: 'deck',
        note: 'the starboard rail between the two rollers: where the backbone comes aboard and the socks are cut free' },
      { id: 'declumper', action: 'strip_socks', label: 'Declumper', prompt: 'Strip the socks', at: xyz([HOPPER.x, (HOPPER.y0 + HOPPER.y1) / 2, HOPPER.zt]), reach: on('deck', 0.90, -0.95), area: 'deck' },
      { id: 'grader', action: 'grade_bag', label: 'Grader', prompt: 'Grade · bag the crop', at: xyz([BELT.x, -3.60, lerp(BELT.z0, BELT.z1, 0.55)]), reach: on('deck', 0.85, -3.60), area: 'deck' },
      { id: 'totes', action: 'stow', label: 'Mussel totes', prompt: 'Stow · take a tote', at: xyz([toteX, TOTES[1].y, DECK + TOTE.h * 2]), reach: on('deck', -0.95, TOTES[1].y), area: 'deck' },
      { id: 'hose', action: 'wash_down', label: 'Washdown hose', prompt: 'Wash down', at: xyz([REEL.x, HY0 - 0.13, REEL.z]), reach: on('deck', REEL.x, 0.55), area: 'deck' },
      { id: 'anchor', action: 'anchor', label: 'Anchor', prompt: 'Let go · weigh', at: xyz([0, POST.y, FDZ + POST.h]), reach: on('foredeck', 0, 3.75), area: 'foredeck' },
      { id: 'locker', action: 'storage', label: 'Cuddy locker', prompt: 'Open the locker', at: xyz([0, (FHATCH.y0 + FHATCH.y1) / 2, FDZ + 0.08]), reach: on('foredeck', -FHATCH.x-R, (FHATCH.y0+FHATCH.y1)/2), area: 'foredeck' },
      { id: 'seat_bench', action: 'enter_ride', label: 'Bench', prompt: 'Sit', at: xyz(benchSeat), reach: on('house', hx0 + 0.01, 2.10), area: 'house', waitsOn: ['sit'] },
    ];
    const cleats = CLEATS.map((c) => ({ id: c.id, type: 'cleat', pos: cleatPos(c), note: 'on the rail cap' }))
      .concat([{ id: 'bow_post', type: 'cleat', pos: [0, q4(POST.y), q4(FDZ + POST.h - 0.09)], note: 'the samson post on the foredeck: the bow line and the anchor rode' }]);
    const washboard = (side) => { const pts = []; for (let y = HY0; y <= STEP.y0 + 1e-6; y += 0.325) pts.push(v3([side * skinZ(1, uOf(y), DECK, TH)[0], y, DECK]));
      const wA = skinZ(1, uOf(HY0), DECK, TH)[0] - HW, wB = skinZ(1, uOf(STEP.y0), DECK, TH)[0] - HW;
      return { side: side > 0 ? 'starboard' : 'port', width_m: q3(Math.max(wA, wB)), pinch_m: q3(Math.min(wA, wB)), outer_edge: pts,
        note: 'the side deck between the house and the bulwark, at the working deck’s height: the way forward to the step and the foredeck' }; };
    const g = geometry();
    const decks = {}; for (const l of g.levels) { const d = { deck: l.deck, kind: l.kind, soleZ: l.sole, ceilZ: l.ceil }; if (l.kind === 'open') d.open = true; decks[l.id] = d; }
    return {
      schema: 'hidden-harbours/hull-walk@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, label: LABEL, kind: 'cabin',
      units: 'metres', frame: FRAME,
      loa_m: q3(LOA), beam_m: q3(2 * Math.max.apply(null, T.map((t) => t[0]))), draught_m: DWL, DWL, cockpitZ: COCKPIT_Z,
      cell: { W, H, pivot: { x: cx, y: cy }, pxPerM: PX, defaultElev: DEFAULT_ELEV, order: ORDER.slice() },
      tags: { lv: Object.assign({}, LV), ro: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice() },
      walk: { radius: R, stepTol: WALK.stepTol, rule: RULE, spawn, areas },
      house: { door, levels: g.levels.filter((l) => l.kind === 'hard').map((l) => l.id), decks },
      // The player stands beside the chair at the wheel. The seat itself is a solid obstruction.
      anchors: { helm: interact.find(i => i.id === 'helm').reach, helmSeat: xyz([HELM_SEAT.x, HELM_SEAT.y, HELM_SEAT.z]), wheel: xyz([WHEEL_HUB.x, WHEEL_HUB.y, WHEEL_HUB.z]), pilot: xyz(PILOT),
        seats: [Object.assign({ id: 'bench' }, xyz(benchSeat))],
        nav: { port: xyz([NAV.port.x, NAV.port.y, NAV.port.z]), star: xyz([NAV.star.x, NAV.star.y, NAV.star.z]), stern: xyz([NAV.stern.x, NAV.stern.y, NAV.stern.z]), mast: xyz([NAV.mast.x, NAV.mast.y, NAV.mast.z]) },
        floods: [-1, 1].map((sx) => Object.assign({ id: sx < 0 ? 'port' : 'star' }, xyz([sx * 0.70, ROOF.y0 + 0.08, ROOF_Z + 0.20]))),
        boom: { pedestal: xyz([CRANE.x, CRANE.y, DECK + CRANE.baseH]), head: xyz(g0.head), tipStowed: xyz(g0.tip), tipOut: xyz(g1.tip), hookStowed: xyz(g0.hook), hookOut: xyz(g1.hook), controls: xyz([CRANE.x - CRANE.base - 0.06, CRANE.y, DECK + 0.62]) },
        hauler: xyz([station(uOf(ROLLERS[0])).ws - 0.045, ROLLERS[0], capZ(uOf(ROLLERS[0])) + 0.18]),
        rollers: ROLLERS.map((y, i) => Object.assign({ id: i ? 'aft' : 'forward' }, xyz([station(uOf(y)).ws - 0.045, y, capZ(uOf(y)) + 0.18]))),
        workingRail: xyz(RAIL),
        declumper: { hopper: xyz([0, (HOPPER.y0 + HOPPER.y1) / 2, HOPPER.zt]), drum: xyz([0, (DRUM.y0 + DRUM.y1) / 2, DRUM.z]), head: xyz([0, BELT.y1, BELT.z1]) },
        totes: TOTES.map((t, i) => Object.assign({ id: 'stack_' + (i + 1), count: t.n }, xyz([t.x, t.y, DECK]))),
        tubs: [Object.assign({ id: 'star_lane' }, xyz([1.05, -1.95, DECK])), Object.assign({ id: 'port_lane' }, xyz([-0.90, -3.40, DECK]))],
        bags: BAGS.map((b) => Object.assign({ id: b.id }, xyz([b.x, b.y, DECK]))),
        hose: xyz([REEL.x, HY0 - 0.13, REEL.z]), engineHatch: xyz([0, (HATCH.y0 + HATCH.y1) / 2, DECK]), lockerHatch: xyz([0, (FHATCH.y0 + FHATCH.y1) / 2, FDZ + 0.08]),
        painter: xyz([0, POST.y, FDZ + POST.h - 0.09]), sternEyes: [xyz(cleatPos(CLEATS[0])), xyz(cleatPos(CLEATS[1]))] },
      interact, cleats, washboards: [washboard(-1), washboard(1)], _excluded,
      rock: Object.assign({}, ROCK),
      qa: { fitCheck: fitCheck() },
    };
  }

  const _at=(P,dir,opts)=>{ const o=Object.assign({}, norm(opts), {dir}); const p=projVert(P.x,P.y,P.z,camBasis(o)); return { x:p.sx, y:p.sy }; };
  function navMounts(dir, opts){ return { port:_at(NAV.port,dir,opts), star:_at(NAV.star,dir,opts), stern:_at(NAV.stern,dir,opts), mast:_at(NAV.mast,dir,opts) }; }
  function helmSeat(dir, opts){ return _at(HELM_SEAT,dir,opts); }

  const HOUSE = {
    soleZ:DECK, door:DOOR, hx:HW, yAft:HY0, yFwd:HY1, roofZ:ROOF_Z, eaveZ:HT,
    front:{ yBot:HY1, yTop:frontY(HT), zBot:WS0,
            glass:{ z0:WS0+0.10*(HT-WS0), z1:WS0+0.86*(HT-WS0), panes:W_FRONT } },
    sideGlass:{ z0:1.95, z1:2.60, runs:W_SIDE }, aftGlass:W_AFT
  };
  const HULL_OBJ = { id: HULL_ID, label: LABEL, kind: 'cabin', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor, walk, fitCheck, render, renderCut, bounds,
    GAIN, BIAS, LN, BAYER, PX, W, H, pivot: { x: cx, y: cy }, defaultElev: DEFAULT_ELEV, KEYLINE_DEFAULT, KEY,
    cell: { W, H, pivot: { x: cx, y: cy }, PX, defaultElev: DEFAULT_ELEV },
    schemeIds: SCHEMES.map((p) => p.id), defaultScheme: DEFAULT_SCHEME, DWL, cockpitZ: COCKPIT_Z, loa: LOA,
    DIRS: 8, order: ORDER.slice(), ROCK, rock: rockMotion, navMounts, NAV, HOUSE, helmSeat, HELM: HELM_SEAT, WHEEL_GEO, WHEEL_HUB, station,
    PAINTS: SCHEMES, SCHEMES, LV, RO, GHOST_ROLES,
    WEAR: wearModel(hullMatsOf(DEFAULT_SCHEME), musselWearSpec(DEFAULT_SCHEME)), wearFaces: () => WF.map((f) => tagged(f)),
    wearMats: (id, wear) => wearMatsFor(id, wear || {}) };
  // the global carries the default hull's members under the same names
  root.MusselBoatIso = Object.assign({ hullIds: [HULL_ID], defaultHull: HULL_ID }, HULL_OBJ);
  root.MusselBoatIso.byId = (id) => (id === HULL_ID ? root.MusselBoatIso : null);
})(typeof globalThis!=='undefined'?globalThis:window);
