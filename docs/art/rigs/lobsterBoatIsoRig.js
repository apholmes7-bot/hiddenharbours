/* Hidden Harbours — parametric ISO Lobster Boat (M2 bake recipe, ADR-0006 — same pipeline as
   capeIslanderIsoRig.js / sportSkiffIsoRig.js / consoleIsoRig.js). PASS 1: full hull + aft wheelhouse +
   extended hardtop + radar arch. Tier 3, the shellfish specialist: ~12.0 m LOA modern Northumberland-Strait
   lobster boat ("Knuckles & Claws"). The NEW-generation lines, deliberately more modern than the Cape
   Islander: a beamy semi-displacement hull with a SLIGHTLY RAKED bow (stemhead carried forward of the
   forefoot), a springy CURVED sheer with a low hauling freeboard aft, an aft-set glassy wheelhouse with a
   near-vertical windscreen, and — the signatures — a CABIN ROOF EXTENDED AFT over the open working deck on
   two posts (a hardtop), and a STAINLESS ROOF ARCH carrying the radar dome, GPS pods, whip aerials and a
   light bar. White gelcoat topsides + near-black boot, twin blue stripes (waterline + cove), black rubrail,
   sea-grey glass, grey non-skid deck, stainless hardware — palette-clamped (KTC) to the Knuckles & Claws slice.
   Fixed 3/4 turntable camera (elev 40deg default, adjustable), 45deg steps, flat-facet shading from a fixed
   upper-left key, z-buffered, ordered dither, 1px keyline post-pass, NO AA. 32 px = 1 m.

   Single cell 456x420, pivot (228,258) = boat origin (amidships, keel bottom, centreline), pinned every
   heading so a direction swap never shifts placement. No outboard (inboard diesel). Deck anchors baked from
   day one: helmSeat(dir,opts) -> wheelhouse operator; haulerMount(dir,opts) -> starboard hauling block;
   tubMounts(dir,opts) -> cockpit crate anchors; navMounts(dir,opts) -> {port,star,stern,mast} nav-light
   points for the night bake. Pass the hull's rock(i) so overlays ride the wave.
   PAINT (#497): the hull colour is a parameter, not a constant. render(dir,{paint:'harbour'}) swaps the
   topsides / boot / stripe / house ramps for one of 12 schemes lifted verbatim from
   lobsterBoatVariantsIsoRig.js — OKLCH-generated on the same lightness/chroma discipline as the sampled KTC
   gelcoat, which stays the DEFAULT and bakes pixel-identical to the pre-paint rig. Nothing else moves:
   geometry, cell, pivot, camera, rock and every deck anchor are untouched, so all 12 schemes share one
   silhouette and one face list and a scheme swap costs a re-raster, not a rebuild. The four shared ramps
   (deck, grip, glass, stainless, iron) are paint-independent — non-skid, sea-grey glass and stainless do not
   take a colour.

   PASS 2 — THE DOOR AND THE PUBLISHED LOFT. The aft doorway is now a REAL opening (wall built as
   bands around it, dim vestibule inside) closed by a SLIDING leaf on an exterior stainless track —
   opts.doorOpen 0..1 poses it (0 = closed, the fleet default; travel +x, parks over the stbd aft
   wall; no swept arc — a slider's virtue). doorMount(dir,opts) -> threshold + leading-edge anchors
   with open/clear state for the enter cue. The loft is PUBLISHED (camperIsoRig precedent) so
   boatInteriorRig.js measures the room from these exact functions — a re-derived profile is how an
   interior drifts off its hull.

   PASS 3 — CUTAWAY DATA (upstream ask 2026-08-26, the owner-ruled cutaway composite).
   ASK B: every face DECLARES its level in `lv` — an authoring cursor set at each build section,
   nothing derived from geometry; bake via geometry().ids (TexCoord1.x). ASK A: geometry()
   publishes soleZ + ceilingZ (or an EXPLICIT open-above — an absent field and an open sky must
   never look the same) per walkable level. faces() hands the tagged static mesh to the extractor;
   doorFaces(opts) is the posed leaf (lv:'house'); render(dir,{cullLevels:['house']}) is the
   reference cut. Outside the new fields the mesh, ramps and pixels are byte-identical to pass 2 —
   adjudicated against qa/cutaway-baseline/ in qa/Boat Cutaway QA.dc.html.
   Exposes globalThis.LobsterBoatIso = { W,H,PX,DIRS,pivot,order,ROCK,rock(i),render(dir,opts),
   PAINTS,paintRamps(id),defaultPaint,
   helmSeat,HELM, haulerMount,HAULER, tubMounts,TUBS, navMounts, doorMount,DOOR,HOUSE,loft,
   HULL,BOOT,CREAM,DECKF,GRIP,GLAS,BLUE,STEEL,IRON,KEY } — pass 3 adds geometry,faces,doorFaces,LEVEL_IDS;
   pass 4 adds WEAR, wearFaces, wearMats.

   PASS 4 — WEAR (docs/art/boat-wear-and-upkeep.md). Three upkeep tracks — grime (clean), finish (buff),
   paint (repaint) — over the same face list. OPT-IN and additive: without opts.wear, render(), faces(),
   matsFor(id) and every anchor are byte-identical to pass 3. render(dir,{paint,wear:{grime,finish,paint}})
   draws the boat in that condition: the slots a track owns take a ramp DERIVED BY RULE from the scheme's own
   (snapped to the rig's palette pool — no tone invented), and five MARK materials (scuff, grime, crust, weed,
   weedx) are appended after `dark`, so the eleven existing slots keep their order and the table holds all 16
   of the facet shader's 16. The grime films (scum, dry salt, weed) are tinted from the ramp of the surface
   they lie on (hull or stripe), never one fixed colour. wearFaces() are the marks' faces, each lifted
   WEAR_LIFT off its parent face along the parent's normal (a twisted parent's far triangle takes a hinged fan
   so the mark still shades as its parent): at a clean step a mark copies its parent's ramp and is not there
   (measured: render with wear:{} equals render without it, byte for byte, every scheme and heading, apart
   from exact depth ties within WEAR_LIFT). opts.flat draws flat tones (the game's FlatTones),
   opts.outline:false drops the keyline, opts.zbuf (a Float32Array W*H) receives each pixel's effective depth
   — all three for tools/rig-recipes/boat-wear.mjs; absent, nothing moves.

   THIS FILE IS A THREE-WAY MERGE (2026-08-26 cutaway import). Base = the intake ledger's axis-B
   baseline d8bb0caa (docs/art/rigs/boat-interiors-intake/s0-verdicts.json); OURS = root canon
   (base + the PAINT kit); THEIRS = the cutaway kit's pass 3 (base + pass 2 + lv + geometry), which
   descends from the kit-bundled pass-2 copy 77a2e16f, never from root. Both features survive whole:
   the default 'gelcoat' scheme renders byte-identical to the kit's pass 3, and all 12 schemes share
   one face stream — proven by tools/rig-recipes/cutaway-intake.mjs.
*/
(function (root) {
  const PX = 32, S = 32;
  const W = 456, H = 420, cx = 228, cy = 258;   // cell + pivot (projection of boat origin)
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;
  const ROCK = { frames: 8, rollA: 2.8, pitchA: 1.6, heaveA: 1.2, period: 3.2 };  // beamy semi-displacement — livelier than the Cape but still weighty
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) };
  }
  const L = 12.0, TH = 0.05, DECK = 0.50;   // lower sole -> deeper cockpit / taller washboards
  const NSEG = 24;
  const RAKE = 0.50;   // forward rake of the bow (stemhead carried forward of the forefoot)

  // ---- palette ramps dark->light (KTC: sampled from the Knuckles & Claws slice) ----
  const HULL  = ['#7c848a','#9aa2a6','#b7bfbf','#d0d7d4','#e4e9e3','#f0f3ed','#f9fbf5'];  // white gelcoat topsides
  const BOOT  = ['#0a0d12','#10141b','#171d27','#212836','#2c3444'];                       // near-black boot / bottom
  const CREAM = ['#868e93','#a2aaae','#bfc6c6','#d6dbd7','#e8ebe5','#f2f4ee','#fbfcf6'];  // wheelhouse gelcoat (cooler white)
  const DECKF = ['#5f655f','#767c73','#8d9289','#a2a79d','#b6bbb0','#c8ccc2'];             // grey non-skid deck / washboards
  const GRIP  = ['#33372f','#3f4339','#4b4f44','#575b4f','#63675a','#6f7365'];             // darker grippy cockpit sole
  const GLAS  = ['#131c21','#213039','#33434e','#48657a','#6b91a1'];                       // window glass (sea-grey)
  const BLUE  = ['#0f2f57','#194d84','#2668a9','#3a81c6','#579ad9'];                       // waterline + cove stripes (accent)
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];             // stainless: arch, rails, aerials
  const IRON  = ['#0e1114','#171b21','#232a32','#333c46'];                                 // dark fittings
  const KEY   = '#0d1418';
  // ---- PAINT: 12 schemes over the same hull (ramps only — no vertex moves) ----------------------------
  // OKLCH ramp generation, identical to lobsterBoatVariantsIsoRig.js so the two rigs bake the same colours.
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
  // n-step ramp dark->light at fixed hue, chroma easing off toward the light end so the top steps stay paint
  function mkRamp(n, L0, L1, C, h){
    const out = [];
    for(let i=0;i<n;i++){ const t = n===1?0:i/(n-1);
      out.push(oklchHex(L0+(L1-L0)*t, C*(1-0.12*t), h)); }
    return out;
  }
  /* spec = [Ldark, Llight, chroma, hue]; topsides/house 7 steps, boot/stripe 5.
     Roles: top = topsides paint · boot = boot-top + bottom · stripe = waterline + cove accent
            house = wheelhouse gelcoat + inner bulwark liner + cockpit sole margin.
     Calibration note: flat-facet shading (GAIN 3.0 / BIAS 2.7) lands most lit hull faces on ramp steps 3-5,
     so a dark paint needs a COMPRESSED, low L range — otherwise navy renders as pale blue-grey. The L range
     is chosen so step 4 sits on the paint's true value and step 6 is only its highlight. */
  const PAINTS = [
    { id:'gelcoat',  label:'WHITE GELCOAT',  note:'The canonical Knuckles & Claws slice — white topsides, near-black boot, twin blue stripes.',
      literal:{ top:HULL, boot:BOOT, stripe:BLUE, house:CREAM } },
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
  // material table + reverse ramp index, per paint. The face list is paint-independent: mats are named,
  // so one bake of F serves every scheme and only the lookup tables change.
  const _matCache = {};
  function matsFor(id, wear){
    if(wear!=null && wear!==false) return wearMatsFor(id, wear===true ? {} : wear);   // PASS 4: the wear axis (absent -> the table it always was)
    const key = PAINT_BY[id] ? id : 'gelcoat';
    if(_matCache[key]) return _matCache[key];
    const R = paintRamps(key);
    const MATS = { hull:{ramp:R.top,off:0}, boot:{ramp:R.boot,off:0}, cream:{ramp:R.house,off:0},
                   deck:{ramp:DECKF,off:0}, grip:{ramp:GRIP,off:0}, glas:{ramp:GLAS,off:0},
                   blue:{ramp:R.stripe,off:0}, steel:{ramp:STEEL,off:0}, iron:{ramp:IRON,off:0},
                   blk:{ramp:R.boot,off:-1}, dark:{ramp:R.boot,off:-2} };
    const RINDEX = {};
    [R.top,R.boot,R.house,DECKF,GRIP,GLAS,R.stripe,STEEL,IRON].forEach(r=>r.forEach((c,i)=>{ RINDEX[c]={r,i}; }));
    return (_matCache[key] = { MATS, RINDEX });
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
  // ---- PASS 4: WEAR. Which slots each track owns, and the five marks, appended after `dark` in this order ----
  const LOBSTER_WEAR = {
    own: { hull:['finish','paint'], cream:['finish','paint'], blue:['finish','paint'], steel:['finish','metal'],
           deck:['grime','dirt'], grip:['grime','dirt'], glas:['grime','salt'] },   // the boot, iron and the blk/dark aliases never change
    // waterline grime is not a slot swapped (a boot swap reads as a painted boot-top): it is three films laid as ragged
    // pieces up the topsides, each the colour of the surface it lies on moved toward its grime tone, and the weed laid
    // twice, once over the white and once over the stripes, in one flat tone, so a weed run crosses a stripe unbroken
    marks: [
      { mat:'scuff', track:'paint', from:1, over:'hull',  note:'scuffs and bare patches high on the topsides: where the pots come over the rail, where she lies to the wharf, the transom quarter',
        stain:(s,O)=>wScuff(O.hull.ramp, lobsterPool(), s, false) },
      { mat:'grime', track:'grime', from:1, over:'hull',  note:'green-brown scum from the waterline up: ragged patches, higher at the quarters and amidships, drips from the hauler and the stern cleat',
        stain:(s,O)=>wTint(O.hull.ramp, lobsterPool(), 'scum', WEAR_RULE.film.scum[s-1]) },
      { mat:'crust', track:'grime', from:2, over:'hull',  note:'the dry salt: tongues over the scum climbing to the rail, and dry patches between',
        stain:(s,O)=>wTint(O.hull.ramp, lobsterPool(), 'salt', WEAR_RULE.film.salt[s-1]) },
      { mat:'weed',  track:'grime', from:3, over:'hull',  group:'weed', note:'weed at the wet edge in the gaps the scum left, and dark runs from the rail to the water',
        stain:(s,O)=>wFlat(wTone(O.hull.ramp, lobsterPool(), 'weed', WEAR_RULE.film.weed[s-1]), O.hull.ramp.length) },
      { mat:'weedx', track:'grime', from:3, over:'blue',  group:'weed', note:'the same weed where it crosses the boot-top and cove stripes',
        stain:(s,O)=>wFlat(wTone(O.hull.ramp, lobsterPool(), 'weed', WEAR_RULE.film.weed[s-1]), O.blue.ramp.length) },
    ],
  };
  let _lPool = null;
  function lobsterPool(){ if(_lPool) return _lPool;
    const rs=[HULL,BOOT,CREAM,DECKF,GRIP,GLAS,BLUE,STEEL,IRON];
    for(const p of PAINTS){ const r=paintRamps(p.id); rs.push(r.top, r.boot, r.stripe, r.house); }
    return (_lPool = wPool(rs)); }
  const _wearCache = {};
  function wearMatsFor(id, wear){
    const key = PAINT_BY[id] ? id : 'gelcoat', ck = key+'|'+wearKey(wear);
    if(_wearCache[ck]) return _wearCache[ck];
    const MATS = wearTable(matsFor(key).MATS, wear, LOBSTER_WEAR, lobsterPool());
    const RINDEX = {};   // the depth-edge lookup, built in matsFor's own order, then any tone only a mark carries
    [MATS.hull.ramp,MATS.boot.ramp,MATS.cream.ramp,MATS.deck.ramp,MATS.grip.ramp,MATS.glas.ramp,MATS.blue.ramp,MATS.steel.ramp,MATS.iron.ramp]
      .forEach(r=>r.forEach((c,i)=>{ RINDEX[c]={r,i}; }));
    for(const mk of LOBSTER_WEAR.marks){ const r=MATS[mk.mat].ramp; r.forEach((c,i)=>{ if(!RINDEX[c]) RINDEX[c]={r,i}; }); }
    return (_wearCache[ck] = { MATS, RINDEX });
  }
  const GAIN = 3.0, BIAS = 2.7;
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));

  // ---- offsets table: stern(0) -> bow(8). [sheerHalf, bottomHalf, depth, keelZ] (m) ----
  // beamy hull, broad flat-ish transom aft; springy CURVED sheer (dips just fwd of the transom, sweeps up
  // to a high raked bow). sheerZ = keelZ+depth: 1.19,1.14,1.19,1.30,1.45,1.67,2.01,2.42,2.84
  const T = [
    [1.80,1.48,1.14,0.05],   // 0 transom (broad, near-flat run)
    [2.06,1.62,1.13,0.01],   // 1 (lowest freeboard — springy sheer)
    [2.18,1.66,1.19,0.00],   // 2
    [2.22,1.62,1.30,0.00],   // 3
    [2.20,1.50,1.45,0.00],   // 4 amidships (max beam)
    [2.04,1.24,1.66,0.01],   // 5
    [1.74,0.88,1.95,0.06],   // 6
    [1.20,0.44,2.24,0.18],   // 7 bow shoulder (flare)
    [0.12,0.05,2.44,0.40],   // 8 stem
  ];
  const lerp = (a,b,t)=>a+(b-a)*t;
  function station(u){
    const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), fr=f-i;
    const A=T[i], B=T[i+1];
    return { ws:lerp(A[0],B[0],fr), wb:lerp(A[1],B[1],fr), dep:lerp(A[2],B[2],fr),
             kz:lerp(A[3],B[3],fr), y:-L/2+u*L };
  }
  // forward bow rake: shifts the forward hull forward (positive y), more near the top (frac->1) so the
  // stemhead leans out over the forefoot. Zero aft of u~0.60, so house/cockpit/transom are untouched.
  function bowRake(u,frac){ const t=Math.max(0,(u-0.60)/0.40), s=t*t*(3-2*t); return RAKE*s*(0.30+0.70*frac); }
  function skin(side,u,frac,inset){
    const st=station(u);
    const ws=st.ws-(inset?TH:0), wb=st.wb-(inset?TH*0.6:0), dep=st.dep-(inset?0.02:0);
    return [ side*lerp(wb,ws,frac), st.y+bowRake(u,frac), st.kz+lerp(0,dep,frac) ];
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
  /* PASS 3 — every face DECLARES its level (ASK B). LV is an authoring cursor: each build section
     states its level before emitting. The stamp rides F.push, so every emission path (face / boxF /
     tubeF / direct push) carries it. `hull` = the exterior silhouette, never culled; `rigging` = a
     DEDICATED class for arch/aerials so a cut can never take them with a room; the rest are
     walkable level ids (geometry().ids is the bake table). */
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
  // outer paint scheme, frac 0(keel)->1(sheer): near-black boot, blue waterline stripe, white topsides,
  // blue cove stripe, black rubrail at the sheer
  const OB = [ [0,0.27,'boot',-0.2,0], [0.27,0.315,'blue',0.2,0.01], [0.315,0.90,'hull',0,0],
               [0.90,0.945,'blue',0.28,0.01], [0.945,1,'dark',-0.25,0.006] ];

  // wheelhouse envelope: set well FORWARD, tapered inboard toward the bow, taller so windows clear the sheer
  const HYaft = 0.55, HYfwd = 3.60, HZ0 = DECK, HZ1 = 2.90;    // aft y, fwd y, floor, eaves (widths in build)
  const ROOFZ = 2.96;
  const EXT_AFT = -1.55;   // hardtop extends aft to here over the cockpit
  // house plan taper — module scope since pass 2: the door, the anchors and the published loft read it
  const HXa=1.50, HXf=1.08;
  const HXat=(y)=>{ const t=Math.max(0,Math.min(1,(y-HYaft)/(HYfwd-HYaft))); return HXa+(HXf-HXa)*t; };
  const AY=HYaft-0.03;
  // the sliding wheelhouse door — aft face, slides to starboard on an exterior track.
  // clearAt: open fraction where the gap first reads 0.55 m (leaf x0 -0.46 + 0.86t vs opening x0+0.55)
  const DOOR = { kind:'slide', face:'aft', y:AY, x0:-0.40, x1:0.34, z0:DECK+0.02, z1:2.36,
                 leaf:{ x0:-0.46, x1:0.40, z1:2.42 }, travel:0.86, dir:+1, clearAt:0.71 };

  (function build(){
    lv('hull');                                   // hull shell + bulwark liner + bottom + rail caps
    // ---- hull shell ----
    for(const side of [-1,1]){
      for(let i=0;i<NSEG;i++){
        const u0=i/NSEG, u1=(i+1)/NSEG;
        for(const [f0,f1,mat,b,db] of OB)
          face([skin(side,u0,f0),skin(side,u1,f0),skin(side,u1,f1),skin(side,u0,f1)],mat,b,db);
        // inner bulwark liner (white), deck line -> sheer, cockpit only (aft of the house front)
        const sa=station(u0), sb=station(u1), fa=dfrac(sa), fb=dfrac(sb);
        if(sa.y <= HYaft+0.2){
          const LT=0.95;
          for(let k=0;k<2;k++){
            const g0a=fa+(LT-fa)*k/2, g1a=fa+(LT-fa)*(k+1)/2;
            const g0b=fb+(LT-fb)*k/2, g1b=fb+(LT-fb)*(k+1)/2;
            face([skin(side,u1,g0b,1),skin(side,u0,g0a,1),skin(side,u0,g1a,1),skin(side,u1,g1b,1)],'cream',-1.5,-0.03);
          }
        }
        // bottom (boot)
        face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'boot',-1.0);
        // covering board — light grey rail cap, runs the full sheer both sides
        const oa=skin(side,u0,1),ob=skin(side,u1,1),ia=skin(side,u0,1,1),ib=skin(side,u1,1,1);
        const inb=(p)=>[p[0]-side*0.30,p[1],p[2]-0.004];
        face([oa,ob,inb(ib),inb(ia)],'deck',-1.2,0.03);
      }
    }
    lv('cockpit');                                // the working deck and everything standing on it
    // ---- cockpit sole: white margin (full width) + darker grippy non-skid panel inset from the walls ----
    const SOLE_U = 0.80;
    const DSEG=20, BORD=0.24;
    const dw=(u)=>{ const st=station(u); return (lerp(st.wb,st.ws,dfrac(st))-TH)*0.96; };
    for(let i=0;i<DSEG;i++){
      const u0=SOLE_U*i/DSEG, u1=SOLE_U*(i+1)/DSEG;
      face([[-dw(u0),station(u0).y,DECK],[dw(u0),station(u0).y,DECK],[dw(u1),station(u1).y,DECK],[-dw(u1),station(u1).y,DECK]],'cream',-0.3);   // white border base
    }
    const gA=station(0).y+0.34, gF=HYaft-0.12;                 // grippy panel: transom -> house, inset for a white border
    for(let i=0;i<DSEG;i++){
      const u0=SOLE_U*i/DSEG, u1=SOLE_U*(i+1)/DSEG, y0=station(u0).y, y1=station(u1).y;
      if(y1<gA || y0>gF) continue;
      const w0=Math.max(0,dw(u0)-BORD), w1=Math.max(0,dw(u1)-BORD);
      face([[-w0,y0,DECK+0.006],[w0,y0,DECK+0.006],[w1,y1,DECK+0.006],[-w1,y1,DECK+0.006]],'grip',-0.25,0.02);
    }
    // flush in-floor stainless deck hatches: dark deck-mounted frame + two-tone brushed lid + lift handle
    const hatch=(x,y,w,l,handle)=>{
      const z=DECK;
      face([[x-w,y-l,z+0.008],[x+w,y-l,z+0.008],[x+w,y+l,z+0.008],[x-w,y+l,z+0.008]],'iron',0.0,0.03);   // frame ring mounted to the deck
      const iw=w-0.05, il=l-0.05;
      face([[x-iw,y-il,z+0.014],[x,y-il,z+0.014],[x,y+il,z+0.014],[x-iw,y+il,z+0.014]],'steel',-3.5,0.05); // lid — darker brushed stainless, half A
      face([[x,y-il,z+0.014],[x+iw,y-il,z+0.014],[x+iw,y+il,z+0.014],[x,y+il,z+0.014]],'steel',-2.7,0.05);  // lid — darker brushed stainless, half B
      if(handle) boxF([x, y-il+0.07, z+0.03],[0.12,0.022,0.022],'steel',-1.7,0.07);                         // stainless lift handle (catch light)
    };
    hatch(0,-1.15,0.56,0.44,true); hatch(0,-2.55,0.56,0.44,true); hatch(0,-3.95,0.50,0.42,true);
    hatch(-1.00,-1.85,0.30,0.32,false); hatch(1.00,-1.85,0.30,0.32,false);
    lv('hull');                                   // washboards + side decks are hull structure
    // side decks: continuous the full length — washboards around the cockpit, narrowing to the house wall
    // alongside the house, then meeting the foredeck so there is no gap at the wheelhouse front
    const WB=0.44;
    const innerX=(st)=>{ if(st.y > HYaft-0.05) return Math.min(st.ws-TH-0.10, HXat(st.y)); return st.ws-TH-WB; };
    for(const side of [-1,1]){
      for(let i=0;i<DSEG;i++){
        const u0=SOLE_U*i/DSEG, u1=SOLE_U*(i+1)/DSEG;
        const sa=station(u0), sb=station(u1);
        const xo0=side*(sa.ws-TH), xi0=side*innerX(sa), z0=sa.kz+sa.dep-0.02;
        const xo1=side*(sb.ws-TH), xi1=side*innerX(sb), z1=sb.kz+sb.dep-0.02;
        const q = side>0 ? [[xi0,sa.y,z0],[xo0,sa.y,z0],[xo1,sb.y,z1],[xi1,sb.y,z1]]
                         : [[xo0,sa.y,z0],[xi0,sa.y,z0],[xi1,sb.y,z1],[xo1,sb.y,z1]];
        face(q,'hull',-0.6);
      }
    }
    // ---- transom: paint bands carried across ----
    const tp=(s,f)=>skin(s,0,f);
    for(const [f0,f1,mat,b] of OB)
      face([tp(-1,f1),tp(1,f1),tp(1,f0),tp(-1,f0)], mat, (b||0)-0.8, 0.005);
    (function(){ const s0=station(0), zt=s0.kz+s0.dep, wsx=s0.ws-TH;   // covering board across the transom top
      face([[-wsx,s0.y,zt],[wsx,s0.y,zt],[wsx,s0.y+0.26,zt-0.004],[-wsx,s0.y+0.26,zt-0.004]],'deck',-0.9,0.03); })();
    lv('foredeck');                               // the cuddy's lid — a walkable level of its own
    // ---- foredeck (white gelcoat), following the raked sheer, forward of the house ----
    const FSEG=8, DROP=0.05, FCAP=0.985;
    const fz=(u)=>{ const st=station(u); return st.kz+st.dep-DROP; };
    const fw=(u)=>{ const st=station(u); return Math.max(0.02, st.ws-0.30); };   // full-width flush foredeck (to the covering board)
    const fy=(u)=> station(u).y + bowRake(u,1);
    for(let i=0;i<FSEG;i++){
      const u0=SOLE_U+(FCAP-SOLE_U)*i/FSEG, u1=SOLE_U+(FCAP-SOLE_U)*(i+1)/FSEG;
      face([[-fw(u0),fy(u0),fz(u0)],[fw(u0),fy(u0),fz(u0)],[fw(u1),fy(u1),fz(u1)],[-fw(u1),fy(u1),fz(u1)]],'hull',0.5,-0.02);
    }
    (function(){ const u=SOLE_U, wv=fw(u), z=fz(u), y=station(u).y, yF=fy(u), st=station(u);   // bulkhead riser + flat bridge — closes the gap between the raked foredeck aft edge and the windscreen base
      const hw=(zz)=>{ const fr=Math.max(0,Math.min(1,(zz-st.kz)/st.dep)); return lerp(st.wb,st.ws,fr)-TH; };  // hull half-width at this station, per height
      const wTop=Math.min(wv,hw(z)), wDeck=hw(DECK);   // V-taper: narrow at the sole, wider at the sheer — stays inside the hull
      lv('house');                                // the V bulkhead is the base of the house front
      face([[-wTop,y,z],[wTop,y,z],[wDeck,y,DECK],[-wDeck,y,DECK]],'cream',-1.4,-0.03);   // V bulkhead face at the house front
      lv('foredeck');
      face([[-wv,y-0.36,z],[wv,y-0.36,z],[wv,yF,z],[-wv,yF,z]],'hull',0.5,-0.03); // flat foredeck bridge — reaches aft under the windscreen base
    })();
    // ---- small samson post at the stem (no pulpit rail — clean Novi foredeck) ----
    (function(){ const u=0.93, y=fy(u), z=fz(u);
      boxF([0, y, z+0.09],[0.035,0.05,0.09],'iron',0.15,-0.02); })();   // samson post / bow bitt
    // ---- (engine box removed — flat working deck with the flush hatches above) ----
    lv('hull');
    // ---- stern cleats ----
    for(const s of [-1,1]) boxF([s*(station(0).ws-0.22),-5.72,station(0).kz+station(0).dep+0.03],[0.05,0.09,0.05],'iron',0.15,-0.02);

    lv('house');                                  // walls, glazing, vestibule, door furniture — cuts with the room
    // ---- WHEELHOUSE: tapered inboard (HXat, defined at the top of build), reclined windscreen, raised ----
    const FYb=HYfwd, FYt=HYfwd-0.52;                           // front wall bottom vs top y (reclined)
    const SWZa=1.38, SWZf=2.02;                                // wall bottom line: tucked just under the side decks / foredeck so nothing hangs below the sheer
    const FYf=FYb+(FYt-FYb)*(SWZf-HZ0)/(HZ1-HZ0);              // front-bottom y kept on the windscreen recline plane
    const AL=[-HXa,HYaft,HZ0], AR=[HXa,HYaft,HZ0], ALt=[-HXa,HYaft,HZ1], ARt=[HXa,HYaft,HZ1];
    const ALs=[-HXa,HYaft,SWZa], ARs=[HXa,HYaft,SWZa];
    const FLb=[-HXf,FYf,SWZf], FRb=[HXf,FYf,SWZf], FLt=[-HXf,FYt,HZ1], FRt=[HXf,FYt,HZ1];
    face([ALs,ALt,FLt,FLb],'cream',-0.1);                      // port wall (tapered, bottom rides the deck line)
    face([ARs,FRb,FRt,ARt],'cream',-1.0);                      // starboard wall (tapered, shaded)
    face([FLt,FRt,FRb,FLb],'cream',0.4);                       // front wall — windscreen band standing on the foredeck
    // aft wall (into cockpit) — bands around a REAL door opening since pass 2
    face([AL,[DOOR.x0,HYaft,HZ0],[DOOR.x0,HYaft,HZ1],ALt],'cream',-0.7);                       // port of the doorway
    face([[DOOR.x1,HYaft,HZ0],AR,ARt,[DOOR.x1,HYaft,HZ1]],'cream',-0.7);                       // stbd of the doorway
    face([[DOOR.x0,HYaft,DOOR.z1],[DOOR.x1,HYaft,DOOR.z1],[DOOR.x1,HYaft,HZ1],[DOOR.x0,HYaft,HZ1]],'cream',-0.7);  // header
    const _rny=(HZ1-HZ0), _rnz=(FYb-FYt), _rn=Math.hypot(_rny,_rnz), nY=_rny/_rn, nZ=_rnz/_rn;
    const yFront=(z)=> FYb + (FYt-FYb)*(z-HZ0)/(HZ1-HZ0);
    // three-pane reclined windscreen (sits above the raised foredeck it butts onto)
    for(const [xa,xb] of [[-0.98,-0.48],[-0.32,0.32],[0.48,0.98]])
      glaze((pr)=>((x,z)=>[x, yFront(z)+nY*pr, z+nZ*pr]), [0,nY,nZ], xa,xb, 2.16,2.74, 0.5, 0.05);
    // side windows — FORWARD trapezoid (leading edge sloped parallel to the windscreen, straight top/bottom,
    // vertical trailing edge) + two RECTANGULAR aft lights; sills sit above the sheer so the hull never crops
    // them. pts=[y,z] corners on the tapered wall (x from HXat(y)); glass sits proud of a dark trim frame.
    const sideWin=(side, pts, glassB)=>{
      const cyg=pts.reduce((s,p)=>s+p[0],0)/pts.length, czg=pts.reduce((s,p)=>s+p[1],0)/pts.length;
      const trimPts=pts.map(([y,z])=>[y+(y-cyg)*0.12, z+(z-czg)*0.12]);
      F.push(faceO(trimPts.map(([y,z])=>[side*(HXat(y)+0.03), y, z]), [side,0,0], 'iron', -0.15, DBP));
      F.push(faceO(pts.map(([y,z])=>[side*(HXat(y)+0.065), y, z]),    [side,0,0], 'glas', glassB, DBP));
    };
    for(const side of [-1,1]){
      const b0=side<0?-0.15:-1.05;
      sideWin(side, [[3.16,2.14],[3.05,2.66],[2.36,2.66],[2.36,2.14]], b0);   // fwd trapezoid (sloped front)
      sideWin(side, [[2.20,2.14],[1.66,2.14],[1.66,2.66],[2.20,2.66]], b0);   // aft light 1 — tall, top level with the canopy line
      sideWin(side, [[1.52,2.14],[0.98,2.14],[0.98,2.66],[1.52,2.66]], b0);   // aft light 2 — equal size, same band
    }
    // through the opening: a dim vestibule (sole strip + far bulkhead) so an open door has depth
    face([[DOOR.x0,HYaft,HZ0+0.012],[DOOR.x1,HYaft,HZ0+0.012],[DOOR.x1,HYaft+0.85,HZ0+0.012],[DOOR.x0,HYaft+0.85,HZ0+0.012]],'grip',-2.4,-0.02);
    F.push(backPanel(HYaft+0.88,DOOR.x0-0.05,DOOR.x1+0.05, HZ0,2.40,'dark',-0.9));
    glaze((pr)=>((x,z)=>[x, AY-pr, z]), [0,-1,0], 0.56,HXa-0.14, 1.95,2.55, -0.25, 0.05);  // small aft light
    // sliding-door hardware: stainless overhead track to the pocket side + low guide strip
    tubeF([DOOR.x0-0.10, AY-0.10, DOOR.z1+0.10],[DOOR.x1+DOOR.travel+0.14, AY-0.10, DOOR.z1+0.10],0.028,'steel',0.25);
    F.push(backPanel(AY-0.02, DOOR.x0-0.06, DOOR.x1+DOOR.travel+0.10, HZ0+0.015, HZ0+0.05,'iron',-0.6));

    // ---- EXTENDED HARDTOP: roof slab reaches aft over the cockpit, on two posts ----
    const RHX = HXa+0.28;                                      // roof half-width (overhangs the gunwale to cover the posts)
    const RYf = FYt+0.16, RYa = EXT_AFT;                        // roof fwd lip (fwd of the reclined brow) -> aft over cockpit
    boxF([0,(RYf+RYa)/2,ROOFZ+0.045],[RHX,(RYf-RYa)/2,0.05],'cream',0.6,-0.01);   // main roof slab (extends aft)
    boxF([0,RYf-0.02,ROOFZ-0.02],[RHX-0.04,0.05,0.05],'cream',0.2);               // front visor lip
    // two VERTICAL support posts at the aft corners of the hardtop — feet planted on the washboard cap
    (function(){ const pst=station((EXT_AFT+0.12+L/2)/L); const capZ=pst.kz+pst.dep-0.02;
      const footX=(pst.ws-TH)-0.40;   // inner washboard, tucked under the roof overhang
      for(const s of [-1,1]) tubeF([s*footX, EXT_AFT+0.12, capZ],[s*footX, EXT_AFT+0.12, ROOFZ],0.055,'steel',0.1); })();
    // aft edge grab rail under the hardtop
    tubeF([-(RHX-0.12), EXT_AFT+0.10, ROOFZ-0.06],[ (RHX-0.12), EXT_AFT+0.10, ROOFZ-0.06],0.035,'steel',0.2);

    lv('rigging');                                // DEDICATED class — never welded to the cullable house
    // ---- STAINLESS ROOF ARCH (radar + aerials + nav gear) mounted at the aft of the house roof ----
    const ARY = HYaft+1.30;                                    // arch fore-aft station — centred over the wheelhouse cabin roof
    const ALX = HXa-0.06, ATX = 1.02, ATZ = 3.92;              // leg foot x, top x, top z
    tubeF([-ALX, ARY, ROOFZ+0.02],[-ATX, ARY-0.05, ATZ],0.06,'steel',0.15);   // port leg (rakes in + slightly aft)
    tubeF([ ALX, ARY, ROOFZ+0.02],[ ATX, ARY-0.05, ATZ],0.06,'steel',-0.4);   // starboard leg (shaded)
    tubeF([-ATX, ARY-0.05, ATZ],[ ATX, ARY-0.05, ATZ],0.055,'steel',0.25);    // top crossbar
    tubeF([-ATX+0.04, ARY-0.05, ATZ-0.02],[-ATX+0.04, ARY+0.55, ATZ-0.24],0.04,'steel',0.1);  // port fore stay
    tubeF([ ATX-0.04, ARY-0.05, ATZ-0.02],[ ATX-0.04, ARY+0.55, ATZ-0.24],0.04,'steel',-0.3); // stbd fore stay
    // light bar across the front of the arch, a little lower
    tubeF([-0.94, ARY+0.16, 3.52],[0.94, ARY+0.16, 3.52],0.045,'steel',0.2);
    for(const x of [-0.6,-0.2,0.2,0.6]) boxF([x, ARY+0.20, 3.52],[0.07,0.03,0.05],'glas',0.4,-0.05);  // flood lenses
    // radar dome (squat drum) centred on the crossbar
    tubeF([0, ARY-0.05, ATZ+0.03],[0, ARY-0.05, ATZ+0.22],0.33,'cream',0.15);
    boxF([0, ARY-0.05, ATZ+0.24],[0.33,0.26,0.03],'cream',0.5);
    // GPS / satcom pods flanking the dome
    for(const x of [-0.66,0.66]) tubeF([x, ARY-0.05, ATZ+0.02],[x, ARY-0.05, ATZ+0.16],0.10,'cream',0.3);
    // whip aerials — tall thin stainless rods, splayed slightly out and aft
    tubeF([-0.80, ARY-0.02, ATZ],[-1.00, ARY-0.34, 5.95],0.033,'steel',0.3);
    tubeF([ 0.80, ARY-0.02, ATZ],[ 1.00, ARY-0.34, 5.95],0.033,'steel',0.3);
    boxF([0, ARY-0.05, ATZ+0.02],[0.05,0.05,0.05],'iron',0.2,-0.02);   // masthead anchor light base

    lv('house');
    // ---- small stainless side exhaust at the starboard aft corner of the house ----
    tubeF([HXa-0.02, HYaft+0.20, 1.10],[HXa+0.16, HYaft+0.20, 1.10],0.055,'steel',0.2);
    lv('cockpit');                                // worked from the cockpit — rises from its level
    // ---- hauling block on the starboard washboard, just aft of the house ----
    (function(){ const st=station((-1.5+L/2)/L), z=st.kz+st.dep; boxF([1.34,st.y,z+0.10],[0.10,0.12,0.10],'iron',0.2);
      tubeF([1.22,st.y,z+0.14],[1.46,st.y,z+0.14],0.05,'steel',0.3); })();  // roller
  })();

  /* ---- PASS 4: WEAR MARKS — opt-in: render(dir,{wear}) draws them, wearFaces() hands them to a mesh bake. ----
     Each mark lies on its parent face, inside it, WEAR_LIFT proud on the outside, with the parent's own b and db; at
     its track's clean step it copies the parent's ramp, so it is not there. Marks never overlap one another (two
     coplanar marks would z-fight, and the rig and the GPU break that tie opposite ways); neighbouring films share an
     edge. Placed where the wear happens on this boat: the hauling side to starboard, the wharf side to port, the
     quarters where she squats and slops, the transom. */
  const WF = [];
  (function buildWear(){
    const uY=(y)=>(y+L/2)/L, lin=(uA,uB,v0,v1)=>(u)=>v0+(v1-v0)*((u-uA)/((uB-uA)||1));
    const put=(f,lvId)=>{ f.lv=lvId; WF.push(f); };
    const hullPar=(side,i,k)=>({ v:[skin(side,i/NSEG,OB[k][0]),skin(side,(i+1)/NSEG,OB[k][0]),skin(side,(i+1)/NSEG,OB[k][1]),skin(side,i/NSEG,OB[k][1])], b:OB[k][3], db:OB[k][4] });
    // a mark on hull band k between uA and uB, height fraction gA(u)..gB(u): one face per hull segment it crosses
    function hullMark(side, k, uA, uB, gA, gB, mat){
      const f0=OB[k][0], f1=OB[k][1], tt=(g)=>(g-f0)/(f1-f0);
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG; if(u1<=uA||u0>=uB) continue;
        const a=Math.max(uA,u0), c=Math.min(uB,u1), s0=(a-u0)/(u1-u0), s1=(c-u0)/(u1-u0);
        put(wMark(hullPar(side,i,k), [[s0,tt(gA(a))],[s1,tt(gA(c))],[s1,tt(gB(c))],[s0,tt(gB(a))]], mat, [side,0,0]), 'hull'); } }
    // FILMS. One convex piece on hull band k from yA to yB, its foot g bA->bB and its top g tA->tB, cut at every hull
    // segment it crosses; a zero-height end makes it a wedge
    function piece(side, k, yA, yB, bA, bB, tA, tB, mat){
      const f0=OB[k][0], f1=OB[k][1], tt=(g)=>(g-f0)/(f1-f0), at=(y,p,q)=>p+(q-p)*((y-yA)/(yB-yA)), SL=L/NSEG;
      for(let i=0;i<NSEG;i++){ const y0=-L/2+i*SL, y1=y0+SL; if(y1<=yA+1e-9||y0>=yB-1e-9) continue;
        const a=Math.max(yA,y0), c=Math.min(yB,y1), sa=(a-y0)/SL, sc=(c-y0)/SL;
        let st=[[sa,tt(at(a,bA,bB))],[sc,tt(at(c,bA,bB))],[sc,tt(at(c,tA,tB))],[sa,tt(at(a,tA,tB))]];
        st=st.filter((p,j)=>{ const q=st[(j+1)%st.length]; return Math.hypot(p[0]-q[0],p[1]-q[1])>1e-9; });
        if(st.length<3) continue;
        try { put(wMark(hullPar(side,i,k), st, mat, [side,0,0]), 'hull'); }
        catch(e){ throw new Error(e.message+' (side '+side+', band '+k+', y '+a.toFixed(2)+'..'+c.toFixed(2)+')'); } } }
    // a stack of films up one side: pts [[y, g1, g2, ...]], film j from g(j) (g0 = the topsides' foot, the top edge of
    // the boot-top stripe) to g(j+1); 'clean' lays nothing. Neighbouring points make one column; a point repeated at
    // one y is a step
    const GF=OB[2][0];
    function stack(side, mats, pts){
      for(let c=0;c+1<pts.length;c++){ const A=pts[c], B=pts[c+1]; if(B[0]-A[0]<1e-6) continue;
        for(let j=0;j<mats.length;j++){ if(mats[j]==='clean') continue;
          const bA=j?A[j]:GF, bB=j?B[j]:GF, tA=A[j+1], tB=B[j+1];
          if(tA-bA<1e-6 && tB-bB<1e-6) continue;
          piece(side, 2, A[0], B[0], bA, bB, Math.max(bA,tA), Math.max(bB,tB), mats[j]); } } }
    // weed across a stripe: the boot-top (band 1) from its foot to its top edge, or the cove (band 3)
    const EIN=0.0006;   // a stripe crossing stops this far (of the hull's depth, ~1 mm) short of the stripe's edges, so the lift
                        // cannot carry it over an edge pixel its stripe does not cover
    const across=(side, k, yA, yB)=>piece(side, k, yA, yB, OB[k][0]+EIN, OB[k][0]+EIN, OB[k][1]-EIN, OB[k][1]-EIN, 'weedx');
    // the transom: band k, s port->starboard, the same films (a flat face: no diagonal to mind)
    const tp=(s,f)=>skin(s,0,f), tpar=(k)=>({ v:[tp(-1,OB[k][1]),tp(1,OB[k][1]),tp(1,OB[k][0]),tp(-1,OB[k][0])], b:(OB[k][3]||0)-0.8, db:0.005 });
    function tpiece(k, sA, sB, bA, bB, tA, tB, mat){ const f0=OB[k][0], f1=OB[k][1], tq=(g)=>(f1-g)/(f1-f0);
      put(wMark(tpar(k), [[sA,tq(bA)],[sB,tq(bB)],[sB,tq(tB)],[sA,tq(tA)]], mat, [0,-1,0]), 'hull'); }
    function tstack(mats, pts){
      for(let c=0;c+1<pts.length;c++){ const A=pts[c], B=pts[c+1]; if(B[0]-A[0]<1e-6) continue;
        for(let j=0;j<mats.length;j++){ if(mats[j]==='clean') continue;
          const bA=j?A[j]:GF, bB=j?B[j]:GF, tA=A[j+1], tB=B[j+1];
          if(tA-bA<1e-6 && tB-bB<1e-6) continue;
          tpiece(2, A[0], B[0], bA, bB, Math.max(bA,tA), Math.max(bB,tB), mats[j]); } } }

    // PAINT — chafe and bare patches, high on the topsides over a gap the grime leaves clean (marks never overlap): each a
    // wedge, not a box (a run of boxes at even spacing reads as a row of ports), its thin end still 3 px tall at the
    // stern-quarter headings, where a side is 8 px tall aft and 6 px abreast the house
    const GR=0.885;
    const S=(side,yA,yB,gA0,gB0,gA1,gB1)=>{ const a=uY(yA), b=uY(yB);
      hullMark(side, 2, a, b, lin(a,b,gA0,gA1==null?gA0:gA1), lin(a,b,gB0,gB1==null?gB0:gB1), 'scuff'); };
    S( 1,-2.36,-1.90, 0.60,GR, 0.64,0.87);         // the hauling side: where the pots come over the rail
    S( 1,-4.40,-3.90, 0.63,0.87, 0.59,GR);
    S( 1, 0.66, 1.24, 0.50,0.87, 0.54,GR);         // the fender on the wharf, starboard
    S(-1, 0.66, 1.24, 0.52,GR, 0.50,0.87);         // the fender on the wharf, port
    S(-1,-2.40,-1.92, 0.62,GR, 0.59,0.87);
    S(-1,-4.36,-4.02, 0.59,0.87, 0.62,GR);
    tpiece(2, 0.74, 0.94, 0.70, 0.72, 0.88, 0.86, 'scuff');   // the starboard quarter of the transom: backing onto the wharf

    // GRIME — the waterline. Never a band: patches with ragged tops (a kink every 0.2 m or less, ~6 px at game scale),
    // gaps of clean paint down to the water, higher at the quarters where she squats and slops and amidships where the
    // catch comes aboard, heavier aft, not the same on the two sides, nothing forward of the house's front third (the
    // bow wave keeps it clean, and from astern the bow is a 3-5 px sliver). used: scum patches and a drip or two.
    // dirty: the dry salt caps them and climbs in tongues, dry patches join some of them, pale runs hang from the rail.
    // filthy: weed fills gaps at the wet edge and crosses the boot-top stripe, dark runs come down across the cove
    // stripe. Every piece is 3 px tall at the stern-quarter heading: a side is 8 px tall there aft of amidships
    // (0.073 of the band a pixel), 6 px abreast the house
    // STARBOARD — the hauling side: heaviest amidships, where the pots come aboard
    stack( 1, ['grime','crust'], [                  // the starboard quarter, aft of the stern cleat; the salt climbs in a tongue
      [-5.96,0.60,0.60],[-5.84,0.66,0.66],[-5.80,0.62,0.62],[-5.80,0.62,0.90],[-5.68,0.61,0.90],[-5.58,0.62,0.90],[-5.50,0.60,0.90],[-5.50,0.60,0.60],
      [-5.42,0.63,0.63] ]);
    stack( 1, ['weed'], [[-5.42,0.56],[-5.34,0.60],[-5.34,0.90],[-5.14,0.90],[-5.14,0.59],[-5.06,0.55]]);   // the stern cleat's run, rail to water
    across(1, 3, -5.34, -5.14); across(1, 1, -5.40, -5.08);
    stack( 1, ['grime','crust'], [                  // forward of the cleat
      [-5.06,0.58,0.58],[-5.00,0.61,0.61],[-5.00,0.61,0.90],[-4.88,0.60,0.90],[-4.78,0.62,0.90],[-4.70,0.60,0.90],[-4.70,0.60,0.60],
      [-4.58,0.61,0.61] ]);
    stack( 1, ['crust'], [[-3.82,0.57],[-3.70,0.62],[-3.58,0.58],[-3.46,0.63],[-3.30,0.58]]);   // a dry patch
    stack( 1, ['weed'], [[-3.26,0.55],[-3.18,0.59],[-3.18,0.80],[-2.98,0.80],[-2.98,0.58],[-2.90,0.55]]);   // a run, two thirds up
    across(1, 1, -3.24, -2.92);
    stack( 1, ['grime','crust'], [                  // abaft the hauler; the salt climbs to the rail
      [-2.86,0.58,0.58],[-2.74,0.63,0.63],[-2.70,0.61,0.61],[-2.70,0.61,0.90],[-2.58,0.60,0.90],[-2.46,0.62,0.90] ]);
    stack( 1, ['grime','crust'], [                  // under the hauler and its drip
      [-1.86,0.60,0.60],[-1.72,0.64,0.64],[-1.72,0.90,0.90],[-1.54,0.90,0.90],[-1.54,0.65,0.65],[-1.42,0.60,0.60],[-1.30,0.64,0.64],
      [-1.24,0.61,0.61],[-1.24,0.61,0.90],[-1.12,0.60,0.90],[-1.00,0.61,0.90],[-0.94,0.58,0.90],[-0.94,0.58,0.58],[-0.82,0.62,0.62],[-0.70,0.58,0.58],
      [-0.66,0.59,0.59] ]);
    stack( 1, ['weed'], [[-0.62,0.56],[-0.54,0.60],[-0.54,0.90],[-0.36,0.90],[-0.36,0.59],[-0.24,0.55]]);   // a run, rail to water
    across(1, 3, -0.54, -0.36); across(1, 1, -0.60, -0.26);
    stack( 1, ['grime'], [[-0.20,0.60],[-0.08,0.64],[0.04,0.66],[0.16,0.70],[0.28,0.66],[0.40,0.69],[0.50,0.66]]);
    // PORT — the wharf side: heaviest at the quarter, light amidships, gaps that stay clean
    stack(-1, ['grime','crust'], [                  // the port quarter, the stern cleat's drip, two salt tongues
      [-5.96,0.62,0.62],[-5.84,0.68,0.68],[-5.76,0.64,0.64],[-5.76,0.90,0.90],[-5.58,0.90,0.90],[-5.58,0.66,0.66],[-5.46,0.70,0.70],
      [-5.34,0.62,0.62],[-5.34,0.62,0.90],[-5.22,0.61,0.90],[-5.10,0.62,0.90],[-5.02,0.60,0.90],[-5.02,0.60,0.60],[-4.92,0.66,0.66],
      [-4.82,0.61,0.61],[-4.62,0.62,0.62],[-4.48,0.63,0.63] ]);
    stack(-1, ['weed'], [[-3.98,0.56],[-3.90,0.60],[-3.90,0.90],[-3.70,0.90],[-3.70,0.59],[-3.60,0.55]]);   // a run, rail to water
    across(-1, 3, -3.90, -3.70); across(-1, 1, -3.96, -3.62);
    stack(-1, ['crust'], [                          // dry along the waist
      [-3.60,0.57],[-3.46,0.62],[-3.34,0.58],[-3.20,0.64],[-3.08,0.59],[-2.96,0.63],[-2.84,0.58],[-2.72,0.61],[-2.60,0.57],[-2.52,0.57] ]);
    stack(-1, ['grime','crust'], [                  // the salt climbs to the rail
      [-1.80,0.58,0.58],[-1.68,0.63,0.63],[-1.56,0.59,0.59],[-1.44,0.64,0.64],[-1.32,0.60,0.60],[-1.26,0.61,0.61],[-1.26,0.61,0.90],
      [-1.12,0.60,0.90],[-0.98,0.59,0.90],[-0.98,0.59,0.59],[-0.94,0.58,0.58] ]);
    stack(-1, ['crust'], [[-0.94,0.58],[-0.84,0.62],[-0.74,0.59],[-0.66,0.58]]);   // a dry patch joins it to the next
    stack(-1, ['grime'], [[-0.66,0.58],[-0.54,0.62],[-0.42,0.58],[-0.30,0.63],[-0.18,0.59],[-0.06,0.63],[0.06,0.66],[0.18,0.70],[0.30,0.67]]);
    stack(-1, ['weed'], [[0.30,0.64],[0.36,0.68],[0.36,0.82],[0.56,0.82],[0.56,0.66],[0.62,0.64]]); across(-1, 1, 0.32, 0.60);   // a run
    // the transom: scum along its foot, high at the quarters, a dry cap, weed between
    tstack(['grime','crust'], [[0.03,0.58,0.74],[0.11,0.64,0.80],[0.19,0.60,0.80],[0.27,0.66,0.82],[0.35,0.60,0.76],[0.42,0.58,0.74]]);
    tstack(['weed'], [[0.42,0.56],[0.50,0.60],[0.58,0.57],[0.64,0.55]]); tpiece(1, 0.43, 0.63, 0.2706, 0.2706, 0.3144, 0.3144, 'weedx');
    tstack(['grime'], [[0.66,0.60],[0.74,0.64],[0.82,0.60],[0.90,0.66],[0.97,0.62]]);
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
  function _paint(faces, opts, doEdge, G, MAT){
    const PW=G?G.W:W, PH=G?G.H:H;
    MAT = MAT || matsFor('gelcoat');
    const MATS=MAT.MATS, RINDEX=MAT.RINDEX;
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
            const thr=(opts.flat || (M.dith!=null && M.dith<=0)) ? 0.5 : (M.dith==null || M.dith===1) ? BAYER[x&3][y&3] : 0.5+(BAYER[x&3][y&3]-0.5)*M.dith;
            let idx=base+((fidx-base)>thr?1:0)+M.off;
            col[i]=M.ramp[Math.max(0,Math.min(M.ramp.length-1,idx))];
          }
        }
      }
    }
    const out=new Array(PW*PH).fill(null); out.dep=dep;   // depth rides along for the cutaway composite (boatCutawayRig.js)
    if(opts.zbuf) opts.zbuf.set(zbuf);   // PASS 4: opt-in, for tools/rig-recipes/boat-wear.mjs (each pixel's effective depth)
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
    if(opts.outline!==false) for(let y=0;y<PH;y++) for(let x=0;x<PW;x++){   // the keyline; opts.outline:false = ringless (PASS 4 proofs)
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
    out.push({v:[[x1-0.06,y-0.012,z0+0.82],[x0+0.06,y-0.012,z0+0.82],[x0+0.06,y-0.012,z0+0.10],[x1-0.06,y-0.012,z0+0.10]],mat:'cream',b:-0.85,db:DBP+0.03});  // recessed lower panel
    out.push(winRR(mk(0.0),  [0,-1,0], x0+0.12,x1-0.16, 1.90,2.32, 0.12,'iron',-0.15));                     // window trim
    out.push(winRR(mk(0.012),[0,-1,0], x0+0.17,x1-0.21, 1.96,2.26, 0.09,'glas',-0.30));                     // leaf glass
    for(const hx of [x0+0.10, x1-0.10])                                                                     // top hangers
      out.push({v:[[hx+0.035,y-0.015,DOOR.z1+0.12],[hx-0.035,y-0.015,DOOR.z1+0.12],[hx-0.035,y-0.015,z1-0.03],[hx+0.035,y-0.015,z1-0.03]],mat:'steel',b:0.3,db:DBP+0.03});
    out.push.apply(out, tube([x0+0.07,y-0.045,1.02],[x0+0.07,y-0.045,1.46],0.021,'steel',0.35));            // pull bar, leading edge
    for(const f of out) f.lv='house';             // the leaf is house enclosure — it cuts with the room
    return out;
  }
  function render(dir, opts){
    opts = (typeof opts==='number') ? {elev:opts} : (opts||{});
    const wear = (opts.wear!=null && opts.wear!==false) ? (opts.wear===true ? {} : opts.wear) : null;   // PASS 4: absent -> byte-identical
    let fl = F.concat(doorFaces(opts)); if(wear) fl = fl.concat(WF);
    if(opts.cullLevels && opts.cullLevels.length){ const cut=new Set(opts.cullLevels); fl=fl.filter(f=>!cut.has(f.lv)); }   // pass-3 reference cut; absent → byte-identical
    if(opts.cutaway && root.BoatCutaway) fl=root.BoatCutaway.filter(fl, root.LobsterBoatIso, Object.assign({}, opts, {dir}));   // the depth-correct section — boatCutawayRig.js owns the rule set; absent → byte-identical
    return _toRGBA(_paint(fl, Object.assign({}, opts, {dir}), true, null, matsFor(opts.paint, wear)));
  }

  // ---- deck anchors (cell coords; pass rock(i) so they ride the wave) ----
  const HELM = { x:0, y:1.05, z:DECK+0.02 };                  // skipper at the wheel, forward in the house
  function helmSeat(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), p=projVert(HELM.x, HELM.y, HELM.z, B);
    return { x:p.sx, y:p.sy };
  }
  const HAULER = (function(){ const st=station((-1.5+L/2)/L); return { x:1.34, y:st.y, z:st.kz+st.dep+0.14 }; })();
  function haulerMount(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), p=projVert(HAULER.x, HAULER.y, HAULER.z, B);
    return { x:p.sx, y:p.sy };
  }
  // cockpit crate anchors (boat-local; two rows aft of the house + one at the transom quarter)
  const TUBS = [ {x:-0.82,y:-2.4,z:DECK}, {x:0.82,y:-2.4,z:DECK},
                 {x:-0.82,y:-3.7,z:DECK}, {x:0.82,y:-3.7,z:DECK}, {x:0,y:-5.0,z:DECK} ];
  function tubMounts(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts);
    return TUBS.map(m=>{ const p=projVert(m.x,m.y,m.z,B); return {x:p.sx, y:p.sy}; });
  }
  // nav-light points for the night bake: bow port/star sidelights, stern light, masthead (top of arch)
  function navMounts(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), s7=station(0.95), s0=station(0);
    const pt=(x,y,z)=>{ const p=projVert(x,y,z,B); return {x:p.sx,y:p.sy}; };
    return {
      port:  pt(-(s7.ws-0.10), s7.y+bowRake(0.95,1)-0.2, s7.kz+s7.dep+0.06),
      star:  pt( (s7.ws-0.10), s7.y+bowRake(0.95,1)-0.2, s7.kz+s7.dep+0.06),
      stern: pt(0, s0.y+0.05, s0.kz+s0.dep+0.10),
      mast:  pt(0, HYaft+1.30, 3.92),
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
    yAft:HYaft, yFwd:HYfwd, hxAft:HXa, hxFwd:HXf, hxAt:HXat,
    front:{ kind:'recline', yBot:HYfwd, yTop:HYfwd-0.52, zBot:2.02,
            glass:{ z0:2.16, z1:2.74, panes:[[-0.98,-0.48],[-0.32,0.32],[0.48,0.98]] } },
    sideGlass:{ z0:2.14, z1:2.66, runs:[[2.36,3.16],[1.66,2.20],[0.98,1.52]] },
    aftGlass:{ x0:0.56, x1:HXa-0.14, z0:1.95, z1:2.55 },
    door:DOOR,
    cuddy:{ y0:HYfwd, y1:5.30, soleZ:0.24, opening:{ x0:-0.35, x1:0.35, z0:DECK, z1:1.92 },
            step:{ riser:0.26, treads:1 } },
  };
  /* PASS 3 — ASK A: geometry(). One record per WALKABLE level: soleZ + the ceiling, DECLARED from
     the same constants the mesh is built from (never re-measured off it). An open sky is an
     explicit {kind:'open'} — an absent field and an open sky must never look the same. `ids` is
     the TexCoord1.x bake table shared by the face tags and these level records. */
  const LEVEL_IDS = { hull:0, cockpit:1, foredeck:2, house:3, cuddy:4, rigging:5 };
  function geometry(){
    const C=HOUSE.cuddy;
    const cl=(y)=>+(sheerZ(y)-0.16).toFixed(3);   // cuddy ceiling law — the foredeck underside boatInteriorRig dresses
    const fs=(y)=>+(sheerZ(y)-0.05).toFixed(3);   // foredeck walking surface (fz: kz+dep-DROP)
    return {
      schema:'hidden-harbours/hull-geometry@1', hull:'lobsterBoatIsoRig', units:'m',
      frame:'+x stbd, +y bow, +z up; origin amidships, keel bottom, centreline',
      ids:Object.assign({}, LEVEL_IDS),
      riggingClass:'rigging — arch, dome, aerials: tagged by CLASS, never welded to a cullable room',
      levels:[
        { id:'house', deck:'house_sole', soleZ:DECK, ceilingZ:HZ1,
          ceiling:{ kind:'hard', lid:null, z:HZ1, of:'wheelhouse eave — the deckhead the interior dresses; the roof slab above is exterior cladding' } },
        { id:'cuddy', deck:'cuddy_sole', soleZ:C.soleZ, ceilingZ:cl(C.y0),
          ceiling:{ kind:'raked', lid:'foredeck', zAft:cl(C.y0), zFwd:cl(C.y1), y0:C.y0, y1:C.y1,
                    of:'foredeck underside = sheerZ(y)-0.16, rising toward the bow; ceilingZ is the honest minimum at the companionway' } },
        { id:'cockpit', deck:'cockpit', soleZ:DECK, ceilingZ:null,
          ceiling:{ kind:'open', lid:null, partial:{ z:+(ROOFZ+0.045-0.05).toFixed(3), y0:EXT_AFT, y1:HYaft,
                    of:'extended-hardtop underside over the FORWARD cockpit only — aft of y '+EXT_AFT+' is sky' } } },
        { id:'foredeck', deck:'foredeck', soleZ:fs(HYfwd), ceilingZ:null,
          sole:{ kind:'raked', zAft:fs(HYfwd), zFwd:fs(5.82), follows:'sheer - 0.05 over y 3.60..5.82' },
          ceiling:{ kind:'open', lid:null } },
      ],
    };
  }
  function faces(){ return F; }   // the static TAGGED mesh; the posed leaf is doorFaces(opts)
  root.LobsterBoatIso = { W, H, PX, DIRS:8, pivot:{x:cx,y:cy}, defaultElev:DEFAULT_ELEV,
    order:['N','NE','E','SE','S','SW','W','NW'], HULL, BOOT, CREAM, DECKF, GRIP, GLAS, BLUE, STEEL, IRON, KEY,
    PAINTS, paintRamps, defaultPaint:'gelcoat',
    render, ROCK, rock:rockMotion, helmSeat, HELM, haulerMount, HAULER, tubMounts, TUBS, navMounts,
    doorMount, DOOR, HOUSE, geometry, faces, doorFaces, LEVEL_IDS,
    WEAR: wearModel(matsFor('gelcoat').MATS, LOBSTER_WEAR), wearFaces: ()=>WF, wearMats: (id, wear)=>matsFor(id, wear||{}),
    loft:{ station, skin, dfrac, bowRake, halfAtZ, sheerZ, L, TH, DECK, SOLE_U:0.80, NSEG,
           house:HOUSE, shade:{ GAIN, BIAS, LN, BAYER, KEY, EDGE:0.30 }, cell:{ W, H, cx, cy, S } } };
})(typeof globalThis!=='undefined'?globalThis:window);
