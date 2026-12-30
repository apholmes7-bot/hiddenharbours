/* Parametric ISO SAILING DINGHY, on the hull layout (docs/art/hull-layout-spec.md). One hull:

     sailing_dinghy   4.2 m x 1.4 m, a UNA rig: one sail on an unstayed mast stepped through the foredeck. A foredeck
                      over the bow tank, a side deck over a buoyancy tank down each side, an aft deck over the stern
                      tank, an open cockpit between them with a false floor, a centreboard in a trunk under a thwart,
                      a transom-hung rudder with a kick-up blade, a tiller and its extension, toe straps. Crew 1 or 2.
                      A generic boat: no class, no insignia, no number on the sail.

   An OPEN boat in the layout's sense: no room (interiorFaces() is empty), no door leaf, no house.
     levels  main_deck  the cockpit sole and what stands on it (the trunk, the thwart, the toe straps)
             hull       shell, decks, tanks, the rubbing strake, the rudder and tiller (tag 7), the board (tag 8)
             rigging    mast, boom, sail, sheet and kicker (the boom and all it carries are tag 9)
     cut     'deck'     nothing lifts
     state   hoist      0..1: the sail up the mast. 0 (THE DEFAULT) is lowered and rolled on the boom
             main       0..1: the sheet, 0 eased, 1 hardened. Boom limit = 4 + 82*(1-main) degrees
             awa, aws   the apparent wind: degrees (+ = over the starboard bow, the sail sets to port) and knots
             boom       degrees, signed (+ to starboard): the boom put there, whatever the wind says
             board      0..1: the centreboard, 0 up (its head stands out of the trunk), 1 down
             rudder     -1..1: the helm, 35 degrees a side. The tiller and its extension follow
             rudderUp   0..1: the blade kicked up astern
             heelDeg    degrees, signed (+ to starboard), held to 25 either way: the heel put there. Absent, she
                        heels by the pose law; heel:false holds her upright
             underbody  true|false: the blade and the board under the water are drawn (afloat the water hides them)
             frame      0..7: the cloth's flutter and, with rock:true, the wave
     THE SAIL IS POSE, NOT PIXELS, by the law the fleet's sloops use (sail-rig-kit), cut to one sail: sailPose()
             boom  = min(sheet limit, |awa| - 6)        aoa = |awa| - boom
             fill  = clamp((aoa-5)/13) * clamp(aws/6)   luff = clamp((8-aoa)/8); in irons (|awa| < 25) she flogs
             heel  = min(20, 0.08*aws^2*k(awa)*drive) degrees to leeward; k = 1 to 100 degrees, 0.35 dead downwind
     paint   PAINTS / matsFor(scheme). Every paint's dith is 0.
     wear    opts.wear {grime, finish, paint} (docs/art/boat-wear-and-upkeep.md): opt-in and additive, the shared
             block copied verbatim from doryIsoRig.js. Without it every face and table is what it was.

   Cell W x H below, pivot (cx, cy), 8 dirs in 45 degree steps, the 40 degree camera, upper-left key, flat stepped
   tones, no dither, no keyline, no AA. 32 px = 1 m. Origin amidships, keel bottom, centreline. The camera and its
   turn are doryIsoRig.js's own, so the facing convention is the dory's; the bake measures it, as for every rig.
   The walk is written to gameplay/dinghyIsoRig.sailing_dinghy.walk.json by the hull-walk writer, and the sailing
   sidecar to gameplay/dinghyIsoRig.sailing.json by checks/sailing-sidecar.mjs. */
(function (root) {
  // ==== HULL KIT — shared block, v1. The same text sits in paddleCraftIsoRig.js, dinghyIsoRig.js and
  // ==== bankSchoonerIsoRig.js between this line and its END line (checks/extra-checks.mjs fails if the copies part).
  /* The camera, the light, the painter and the tags, value for value from doryIsoRig.js (PX, the 40 degree camera,
     GAIN, BIAS, LN, BAYER, projVert, the fan fill and its -0.001 barycentric edge, the b <= -1 back-light rescue,
     tableOf, LV, RO, GHOST_ROLES, FRAME, WALK, RULE). Three things differ, all by the lead's ruling for these hulls:
       no dither     every paint's dith is 0, so every band edge is a clean half step (BAYER is still exported);
       no keyline    KEYLINE_DEFAULT = false (ADR 0031); opts.outline === true draws the old ring for a comparison;
       no depth edge the dory's inner depth-edge darkening is not carried: it is a 1 px line the mesh bake never had.
     And one thing is added to the PICTURE only (never to a face): opts.despeckle !== false gives a pixel that has no
     neighbour of its own tone (8 neighbours) the tone of the neighbour that wins most of them, so a proof has no
     single isolated pixel. checks/extra-checks.mjs counts them with it on and off. */
  const PX = 32, S = 32, DEG = Math.PI / 180, DEFAULT_ELEV = 40;
  const KEYLINE_DEFAULT = false, KEY = '#1c140d';
  const GAIN = 3.0, BIAS = 2.7;
  // light (screen basis: right, up, toward-camera): upper-left key, a touch frontal
  const LN = (() => { const v = [-0.42, 0.72, 0.52]; const m = Math.hypot(...v); return v.map((c) => c / m); })();
  const BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]].map((r) => r.map((v) => (v + 0.5) / 16));
  const LV = { hull: 0, main_deck: 1, house: 2, bridge: 3, below: 4, rigging: 5, foredeck: 6, top: 7 };
  const RO = { shell: 0, wall: 1, roof: 2, lining: 3, part: 4, floor: 5, fit: 6, tall: 7, trim: 8, rig: 9 };
  const GHOST_ROLES = ['shell', 'wall', 'roof', 'lining', 'part', 'tall', 'trim'];
  const ORDER = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
  const FRAME = 'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  // the walker: radius = the largest collider of character rig 10.3's cast (0.23 m), stepTol = v3's, as on every layout hull
  const WALK = { radius: 0.23, stepTol: 0.34 };
  const RULE = 'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. ' +
    'Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; ' +
    'cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';
  const q3 = (v) => Math.round(v * 1000) / 1000, q4 = (v) => Math.round(v * 10000) / 10000, v3 = (p) => [q3(p[0]), q3(p[1]), q3(p[2])];
  const xyz = (p) => ({ x: q4(p[0]), y: q4(p[1]), z: q4(p[2]) });
  const lerp = (a, b, t) => a + (b - a) * t, clamp01 = (v) => Math.max(0, Math.min(1, v));
  const v_sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], v_add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]];
  const v_mul = (a, s) => [a[0] * s, a[1] * s, a[2] * s], v_norm = (a) => { const m = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / m, a[1] / m, a[2] / m]; };
  const v_cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
  const v_dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  // a table of [x, value] rows, linear between them, held beyond the ends
  const interp = (tab, x) => { if (x <= tab[0][0]) return tab[0][1];
    for (let i = 1; i < tab.length; i++) { const a = tab[i - 1], b = tab[i]; if (x <= b[0]) return a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]); }
    return tab[tab.length - 1][1]; };
  function rockOf(ROCK) { return function (i, frames) { frames = frames || ROCK.frames;
    const a = 2 * Math.PI * (((i % frames) + frames) % frames) / frames;
    return { roll: ROCK.rollA * Math.sin(a), pitch: ROCK.pitchA * Math.sin(a + Math.PI / 2), heave: ROCK.heaveA * Math.sin(a) }; }; }
  // a paint table from { name: { ramp, off, dith } } (doryIsoRig.js tableOf, verbatim)
  function tableOf(MATS) {
    const RINDEX = {}; for (const k in MATS) MATS[k].ramp.forEach((c, i) => { if (!RINDEX[c]) RINDEX[c] = { r: MATS[k].ramp, i }; });
    const ramps = [], at = {}, M = {};
    for (const k in MATS) { const r = MATS[k].ramp, s = r.join(','); if (at[s] == null) { at[s] = ramps.length; ramps.push(r.slice()); }
      M[k] = { ramp: at[s], off: MATS[k].off, dith: MATS[k].dith }; }
    return { MATS, RINDEX, ramps, M, roomMats: [] };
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
  // ---- faces. A builder writes into `out`; every face carries the section it was drawn in (its level and role) ----
  // the corners in the order that turns the face's normal along n (the painter lights a face by its winding)
  function facing(v, n) {
    const a = v[0], b = v[1], c = v[2], ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2];
    const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    return (nx * n[0] + ny * n[1] + nz * n[2]) < 0 ? v.slice().reverse() : v;
  }
  function polyArea3(v) { let ax = 0, ay = 0, az = 0; for (let i = 1; i + 1 < v.length; i++) { const c = v_cross(v_sub(v[i], v[0]), v_sub(v[i + 1], v[0])); ax += c[0]; ay += c[1]; az += c[2]; }
    return Math.hypot(ax, ay, az) / 2; }
  // drop corners that repeat the one before (a quad whose edge has closed to a point becomes a triangle)
  function tidy(v) { const o = []; for (let i = 0; i < v.length; i++) { const p = v[i], q = v[(i + v.length - 1) % v.length];
      if (Math.abs(p[0] - q[0]) + Math.abs(p[1] - q[1]) + Math.abs(p[2] - q[2]) > 1e-7) o.push(p); } return o; }
  function Builder() {
    const B = { out: [], sec: 'hull', tag: null };
    // face(v, mat, b, db, n): n is the side it is seen from. A face that has closed to a line is not written
    B.face = (v, mat, b, db, n, ex) => { v = tidy(v); if (v.length < 3 || polyArea3(v) < 1e-7) return null;
      const f = { v: n ? facing(v, n) : v, mat, b: b || 0, db: db || 0, sec: B.sec }; if (B.tag != null) f.tag = B.tag; if (ex) Object.assign(f, ex); B.out.push(f); return f; };
    // both windings: a thin plate (a blade, a sail) seen from either side by a mesh that culls back faces
    B.plate = (v, mat, b, db, n, bBack) => { B.face(v, mat, b, db, n); B.face(v, mat, bBack == null ? b : bBack, db, [-n[0], -n[1], -n[2]]); };
    // an oriented block: centre c, half sizes h along the unit axes ax, ay, az (default the hull's own)
    B.box = (c, h, mat, b, db, ax, ay, az, bs) => { ax = ax || [1, 0, 0]; ay = ay || [0, 1, 0]; az = az || [0, 0, 1]; bs = bs || {};
      const P = (sx, sy, sz) => [c[0] + sx * h[0] * ax[0] + sy * h[1] * ay[0] + sz * h[2] * az[0], c[1] + sx * h[0] * ax[1] + sy * h[1] * ay[1] + sz * h[2] * az[1], c[2] + sx * h[0] * ax[2] + sy * h[1] * ay[2] + sz * h[2] * az[2]];
      const neg = (a) => [-a[0], -a[1], -a[2]], bb = b || 0;
      B.face([P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1)], mat, bb + (bs.top == null ? 0.5 : bs.top), db, az);
      B.face([P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), P(-1, -1, -1)], mat, bb - 1.2, db, neg(az));
      B.face([P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1)], mat, bb - 0.2, db, ay);
      B.face([P(1, -1, 1), P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1)], mat, bb - 0.5, db, neg(ay));
      B.face([P(1, 1, 1), P(1, -1, 1), P(1, -1, -1), P(1, 1, -1)], mat, bb - 0.3, db, ax);
      B.face([P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1)], mat, bb, db, neg(ax)); };
    // a square bar from p0 to p1, half side r (r may be [r at p0, r at p1]): spars, shafts, wires. One fleet pixel is
    // 1/32 m: a bar whose side is under it breaks into single pixels at some heading, so nothing here is thinner
    B.bar = (p0, p1, r, mat, b, db, caps) => { const ra = Array.isArray(r) ? r[0] : r, rb = Array.isArray(r) ? r[1] : r;
      const a = v_norm(v_sub(p1, p0)), up = Math.abs(a[2]) > 0.9 ? [0, 1, 0] : [0, 0, 1], e1 = v_norm(v_cross(a, up)), e2 = v_cross(e1, a);
      const ring = (P, rad) => [[1, 1], [-1, 1], [-1, -1], [1, -1]].map(([s, t]) => [P[0] + (e1[0] * s + e2[0] * t) * rad, P[1] + (e1[1] * s + e2[1] * t) * rad, P[2] + (e1[2] * s + e2[2] * t) * rad]);
      const r0 = ring(p0, ra), r1 = ring(p1, rb), ns = [e2, [-e1[0], -e1[1], -e1[2]], [-e2[0], -e2[1], -e2[2]], e1];
      // a bar about a pixel thick has no room for a lit side and a dark one: its sides share one tone bias, so it does not break into odd pixels
      const bs = Math.max(ra, rb) <= 0.036 ? [0, 0, 0, 0] : [0.5, 0, -0.9, -0.3];
      for (let k = 0; k < 4; k++) { const k2 = (k + 1) % 4; B.face([r0[k], r0[k2], r1[k2], r1[k]], mat, (b || 0) + bs[k], db, ns[k]); }
      if (caps !== false) { B.face(r0, mat, (b || 0) - 0.4, db, [-a[0], -a[1], -a[2]]); B.face(r1, mat, (b || 0) - 0.1, db, a); } };
    // an upright prism of n sides (a mast, a barrel, a hatch lid): radius r (or [r at the foot, r at the head])
    B.prism = (c, r, z0, z1, n, mat, b, db, lid) => { const ra = Array.isArray(r) ? r[0] : r, rb = Array.isArray(r) ? r[1] : r;
      const P = (k, rad, z) => { const t = 2 * Math.PI * (k + 0.5) / n; return [c[0] + rad * Math.cos(t), c[1] + rad * Math.sin(t), z]; };
      for (let k = 0; k < n; k++) { const t = 2 * Math.PI * (k + 1) / n; B.face([P(k, ra, z0), P(k + 1, ra, z0), P(k + 1, rb, z1), P(k, rb, z1)], mat, b || 0, db, [Math.cos(t), Math.sin(t), 0]); }
      if (lid !== false) { const top = []; for (let k = 0; k < n; k++) top.push(P(k, rb, z1)); B.face(top, typeof lid === 'string' ? lid : mat, (b || 0) + 0.5, db, [0, 0, 1]); } };
    return B;
  }
  // ---- the painter (doryIsoRig.js _paint, on a cell given per rig) ----
  function normal(a, b, c) {
    const ux = b.xr - a.xr, uy = b.yr - a.yr, uz = b.zr - a.zr, vx = c.xr - a.xr, vy = c.yr - a.yr, vz = c.zr - a.zr;
    const nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    const m = Math.hypot(nx, ny, nz) || 1; return [nx / m, ny / m, nz / m];
  }
  function shadeOf(n, se, ce) { return n[0] * LN[0] + (n[1] * se + n[2] * ce) * LN[1] + (-n[1] * ce + n[2] * se) * LN[2]; }
  function camBasis(opts) {
    const dir = opts.dir || 0, th = dir * Math.PI / 4;
    const e = (opts.elev != null ? opts.elev : DEFAULT_ELEV) * DEG;
    const roll = (opts.roll || 0) * DEG, pitch = (opts.pitch || 0) * DEG;
    return { ct: Math.cos(th), stt: Math.sin(th), se: Math.sin(e), ce: Math.cos(e),
      cr: Math.cos(roll), sr: Math.sin(roll), cq: Math.cos(pitch), sq: Math.sin(pitch), heave: (opts.heave || 0) };
  }
  function projVert(x, y, z, B, CELL) {
    const x1 = x * B.cr + z * B.sr, z1 = -x * B.sr + z * B.cr;      // roll about fore-aft (Y)
    const y2 = y * B.cq - z1 * B.sq, z2 = y * B.sq + z1 * B.cq;     // pitch about beam (X)
    const xr = x1 * B.ct - y2 * B.stt, yr = x1 * B.stt + y2 * B.ct, zr = z2;
    return { xr, yr, zr, sx: CELL.cx + xr * S, sy: CELL.cy - (yr * B.se + zr * B.ce) * S - B.heave, d: (yr * B.ce - zr * B.se) };
  }
  // _paint(faces, opts, MAT, CELL) -> a list of '#rrggbb' or null per pixel. A face with `near` (metres) is drawn that
  // much nearer the camera on top of its own db: renderCut's room, as the interior bake moves it
  function _paint(faces, opts, MAT, CELL) {
    const W = CELL.W, H = CELL.H, MATS = MAT.MATS, DFLT = MATS[Object.keys(MATS)[0]];
    const B = camBasis(opts);
    const zbuf = new Float32Array(W * H).fill(Infinity), col = new Array(W * H).fill(null);
    for (const f of faces) {
      const rv = f.v.map(([x, y, z]) => projVert(x, y, z, B, CELL));
      const n = normal(rv[0], rv[1], rv[2]);
      let sh = shadeOf(n, B.se, B.ce); if (sh < 0 && ((f.b || 0) <= -1)) sh = shadeOf([-n[0], -n[1], -n[2]], B.se, B.ce) * 0.9;   // interior two-sided
      const fidx = sh * GAIN + BIAS + (f.b || 0);
      const M = MATS[f.mat] || DFLT, dith = M.dith == null ? 0 : M.dith, ramp = M.ramp, rl = ramp.length - 1;
      const base = Math.floor(fidx), fr = fidx - base, bias = (f.db || 0) + (f.near || 0);
      for (let t = 1; t + 1 < rv.length; t++) {
        const a = rv[0], b = rv[t], c = rv[t + 1];
        const minX = Math.max(0, Math.floor(Math.min(a.sx, b.sx, c.sx))), maxX = Math.min(W - 1, Math.ceil(Math.max(a.sx, b.sx, c.sx)));
        const minY = Math.max(0, Math.floor(Math.min(a.sy, b.sy, c.sy))), maxY = Math.min(H - 1, Math.ceil(Math.max(a.sy, b.sy, c.sy)));
        const area = (b.sx - a.sx) * (c.sy - a.sy) - (c.sx - a.sx) * (b.sy - a.sy);
        if (Math.abs(area) < 1e-6) continue;
        for (let y = minY; y <= maxY; y++) for (let x = minX; x <= maxX; x++) {
          const px = x + 0.5, py = y + 0.5;
          const w0 = ((b.sx - px) * (c.sy - py) - (c.sx - px) * (b.sy - py)) / area;
          const w1 = ((c.sx - px) * (a.sy - py) - (a.sx - px) * (c.sy - py)) / area;
          const w2 = 1 - w0 - w1;
          if (w0 < -0.001 || w1 < -0.001 || w2 < -0.001) continue;
          const deff = w0 * a.d + w1 * b.d + w2 * c.d - bias, i = y * W + x;
          if (deff < zbuf[i]) {
            zbuf[i] = deff;
            const thr = (opts.flat || dith <= 0) ? 0.5 : 0.5 + (BAYER[x & 3][y & 3] - 0.5) * dith;
            const idx = base + (fr > thr ? 1 : 0) + M.off;
            col[i] = ramp[idx < 0 ? 0 : idx > rl ? rl : idx];
          }
        }
      }
    }
    if (opts.zbuf) opts.zbuf.set(zbuf);
    if (opts.despeckle !== false) despeckle(col, W, H);
    if (opts.outline === true || (opts.outline == null && KEYLINE_DEFAULT)) {
      const ring = []; for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x; if (col[i]) continue;
        for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) { const nx = x + dx, ny = y + dy; if (nx >= 0 && nx < W && ny >= 0 && ny < H && col[ny * W + nx]) { ring.push(i); break; } } }
      for (const i of ring) col[i] = KEY;
    }
    return col;
  }
  // the picture's tidy: a pixel with no neighbour of its own tone takes the tone most of its painted neighbours have
  // (the first met wins a tie, clockwise from the pixel above). The silhouette never changes: no pixel is added or removed
  const NB8 = [[0, -1], [1, -1], [1, 0], [1, 1], [0, 1], [-1, 1], [-1, 0], [-1, -1]];
  function despeckle(col, W, H) {
    for (let pass = 0; pass < 4; pass++) { const fix = [];
      for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const i = y * W + x, c = col[i]; if (!c) continue;
        let own = false; const seen = [], cnt = [];
        for (const [dx, dy] of NB8) { const nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue; const d = col[ny * W + nx]; if (!d) continue;
          if (d === c) { own = true; break; } const k = seen.indexOf(d); if (k < 0) { seen.push(d); cnt.push(1); } else cnt[k]++; }
        if (own || !seen.length) continue; let best = 0; for (let k = 1; k < seen.length; k++) if (cnt[k] > cnt[best]) best = k; fix.push([i, seen[best]]); }
      if (!fix.length) break; for (const [i, c] of fix) col[i] = c; }
  }
  function _toRGBA(out, CELL) {
    const n = CELL.W * CELL.H, rgba = new Uint8ClampedArray(n * 4);
    for (let i = 0; i < n; i++) { const c = out[i]; if (!c) { rgba[i * 4 + 3] = 0; continue; }
      rgba[i * 4] = parseInt(c.slice(1, 3), 16); rgba[i * 4 + 1] = parseInt(c.slice(3, 5), 16); rgba[i * 4 + 2] = parseInt(c.slice(5, 7), 16); rgba[i * 4 + 3] = 255; }
    return rgba;
  }
  // the gate's lift set, from a cutaway table: whole levels and level:role pairs (doryIsoRig.js renderCut)
  function liftSet(list) { const whole = new Set(), roles = new Map();
    for (const e of list) { const k = e.indexOf(':'); if (k < 0) { whole.add(LV[e]); continue; }
      const l = LV[e.slice(0, k)]; if (!roles.has(l)) roles.set(l, new Set()); roles.get(l).add(RO[e.slice(k + 1)]); }
    return (f) => whole.has(f.lv) || (roles.has(f.lv) && roles.get(f.lv).has(f.ro)); }
  // point in polygon, and the distance from a point to a polygon's outline (the walk's own tests, as the dory's)
  function wPip(p, poly) { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const a = poly[i], b = poly[j];
      if ((a[1] > p[1]) !== (b[1] > p[1]) && p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]) c = !c; } return c; }
  function wEdgeD(p, poly) { let d = Infinity; for (let i = 0; i < poly.length; i++) { const a = poly[i], b = poly[(i + 1) % poly.length], dx = b[0] - a[0], dy = b[1] - a[1], L2 = dx * dx + dy * dy;
      const t = L2 ? Math.max(0, Math.min(1, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / L2)) : 0; d = Math.min(d, Math.hypot(p[0] - a[0] - t * dx, p[1] - a[1] - t * dy)); } return d; }
  /* a loft from an offsets table, stern (row 0) to bow (last row): [sheer half, chine half, depth, keel z, chine rise]
     in metres. A section is the keel line, the chine and the sheer; FC is the chine's share of the girth parameter.
     skin(side, u, frac, inset): frac 0 the keel, FC the chine, 1 the sheer; inset = the inner skin, th inboard */
  function Loft(T, L, th, FC) {
    const N = T.length - 1;
    function station(u) { const f = Math.max(0, Math.min(N, u * N)), i = Math.min(N - 1, Math.floor(f)), fr = f - i, A = T[i], B = T[i + 1];
      return { ws: lerp(A[0], B[0], fr), ch: lerp(A[1], B[1], fr), dep: lerp(A[2], B[2], fr), kz: lerp(A[3], B[3], fr), cd: lerp(A[4], B[4], fr), y: -L / 2 + u * L }; }
    function sect(st, inset) { const t = inset ? th : 0;
      return { ws: Math.max(0.002, st.ws - t), ch: Math.max(0.001, st.ch - t), kz: st.kz + t * 0.8, cz: st.kz + st.cd + t * 0.4, sz: st.kz + st.dep - (inset ? 0.004 : 0) }; }
    function skin(side, u, frac, inset) { const st = station(u), s = sect(st, inset);
      if (frac <= FC) { const q = frac / FC; return [side * lerp(0, s.ch, q), st.y, lerp(s.kz, s.cz, q)]; }
      const q = (frac - FC) / (1 - FC); return [side * lerp(s.ch, s.ws, q), st.y, lerp(s.cz, s.sz, q)]; }
    function fracAtZ(st, z, inset) { const s = sect(st, inset);
      if (z <= s.cz) return FC * clamp01((z - s.kz) / Math.max(1e-6, s.cz - s.kz));
      return FC + (1 - FC) * clamp01((z - s.cz) / Math.max(1e-6, s.sz - s.cz)); }
    function halfAtZ(u, z, inset) { const st = station(u), s = sect(st, inset); if (z <= s.kz) return 0;
      if (z <= s.cz) return s.ch * (z - s.kz) / Math.max(1e-6, s.cz - s.kz);
      return lerp(s.ch, s.ws, clamp01((z - s.cz) / Math.max(1e-6, s.sz - s.cz))); }
    const sheerZ = (u) => { const st = station(u); return st.kz + st.dep; };
    const uOf = (y) => (y + L / 2) / L;
    // the canoe body under a waterline z: trapezoids over 120 stations x 24 waterlines, sea water 1025 kg/m3
    function hydro(zw) { const NU = 120, NZ = 24; let vol = 0, pA = null, y0 = null, y1 = null, bwl = 0;
      for (let i = 0; i <= NU; i++) { const u = i / NU, st = station(u); let A = 0;
        if (st.kz < zw) { let px = null; for (let k = 0; k <= NZ; k++) { const z = st.kz + (zw - st.kz) * k / NZ, x = halfAtZ(u, z, 0); if (px != null) A += (px + x) / 2 * (zw - st.kz) / NZ; px = x; } A *= 2;
          if (y0 == null) y0 = st.y; y1 = st.y; bwl = Math.max(bwl, halfAtZ(u, zw, 0)); }
        if (pA != null) vol += (pA + A) / 2 * (L / NU); pA = A; }
      return { draft_m: q3(zw), volume_m3: q4(vol), displacement_kg: Math.round(vol * 1025), lwl_m: y0 == null ? 0 : q3(y1 - y0), bwl_m: q3(2 * bwl) }; }
    return { T, L, th, FC, station, skin, fracAtZ, halfAtZ, sheerZ, uOf, hydro };
  }
  // ==== END HULL KIT
  const RIG_FILE = 'dinghyIsoRig.js', EXPORT_SYMBOL = 'DinghyIso';
  const CELL = { W: 256, H: 288, cx: 128, cy: 214 };
  const ROCK = { frames: 8, rollA: 4.0, pitchA: 1.8, heaveA: 1.4, period: 2.4 };
  const rockMotion = rockOf(ROCK);

  // ---- ramps, dark to light. Every one is the fleet's own, copied value for value; none is new. ----
  const IRON  = ['#20180f','#2a2014','#3a2c1c'];                                           // doryIsoRig.js IRON
  const OAK   = ['#4b3925','#675030','#846940','#a18453','#b99b67','#ccb17d','#ddc695'];   // doryIsoRig.js OAK: spars, thwart, tiller, rubbing strake
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // doryIsoRig.js ROPE
  const BUFF  = ['#5f4b22','#7e652c','#9d8038','#ba9b48','#d0b35e','#e0c779','#ebd897'];   // doryIsoRig.js dory-buff paint
  const GREEN = ['#12261a','#183524','#20472f','#2b5b3c','#39714c','#4c8760','#659c78'];   // doryIsoRig.js dory-buff trim
  const WHITE = ['#5f6a6e','#808c8e','#a4afae','#c3ccc7','#dde3dc','#eeefe8','#f7f7f1'];   // doryIsoRig.js harbour-white paint
  const RED   = ['#3e1610','#5a2218','#7a3022','#96402c','#a8452f','#bd5d45','#d07c63'];   // doryIsoRig.js harbour-white trim
  const GREY  = ['#33393f','#444c53','#586169','#6d777f','#848e95','#9ca5aa','#b5bcbf'];   // doryIsoRig.js squall-grey paint
  const BLACK = ['#0b0c0e','#121417','#1a1d21','#24282d','#2f353b','#3d444b','#4f575e'];   // doryIsoRig.js tar-black paint
  const OCHRE = ['#5c4a1e','#7a6228','#987c34','#b59644','#cdae5a','#dec274','#ead492'];   // doryIsoRig.js tar-black trim
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];   // sloopIsoRig.js MOTO: webbing, dark fittings
  const DECKF = ['#6a7069','#848a82','#9ca29a','#b4bab0','#cad0c5'];                       // sloopIsoRig.js DECKF: the non-skid sole
  const CREAM = ['#868e93','#a2aaae','#bfc6c6','#d6dbd7','#e8ebe5','#f2f4ee','#fbfcf6'];   // sloopIsoRig.js CREAM: sailcloth
  const BLUE  = ['#16242e','#1e3a4c','#1e3a4c','#2f6079','#2f6079','#4a8aa6','#4a8aa6'];   // the master palette's sea ramp, its four darker tones in order
  const SAILCLOTH = [CREAM[4], CREAM[4]];   // the sail is one flat tone at every heading: a bellied sail shaded face by face breaks into patches. Its seams, reef band and battens give it its shape
  const ALL_RAMPS = [IRON, OAK, ROPE, BUFF, GREEN, WHITE, RED, GREY, BLACK, OCHRE, MOTO, DECKF, CREAM, BLUE];
  let _pool = null; const pool = () => _pool || (_pool = wPool(ALL_RAMPS));
  const TAG_RUDDER = 7, TAG_BOARD = 8, TAG_SAIL = 9;

  const L = 4.2, TH = 0.012;
  // stern (0) -> bow (8): [sheer half, chine half, depth, keel z, chine rise]. 1.4 m of beam a little abaft
  // amidships, a flat run aft for planing, a firm chine, the forefoot lifting to a plumb stem
  const X = Loft([
    [0.560, 0.460, 0.47, 0.03, 0.10],
    [0.640, 0.520, 0.49, 0.01, 0.10],
    [0.690, 0.560, 0.50, 0.00, 0.10],
    [0.700, 0.560, 0.52, 0.00, 0.11],
    [0.680, 0.520, 0.54, 0.00, 0.12],
    [0.600, 0.430, 0.56, 0.01, 0.14],
    [0.460, 0.290, 0.58, 0.03, 0.17],
    [0.260, 0.130, 0.60, 0.07, 0.22],
    [0.020, 0.010, 0.62, 0.14, 0.30]], L, TH, 0.45);
  // she floats DWL deep at 250 kg (the boat 85, two aboard 150, gear 15): hydro(DWL) gives that weight
  const DWL = 0.14, SOLE = 0.11, COCKPIT_Z = SOLE;
  X.DWL = DWL;
  const SD = 0.24;                                         // side deck (and tank) width
  const U_A = 0.075, U_F = 0.75, Y_A = X.station(U_A).y, Y_F = X.station(U_F).y;   // the aft and fore bulkheads
  const hi = (u) => Math.max(0.02, X.station(u).ws - SD);  // the tank's inner face
  // Where the bottom rises under the sole's edge (forward, and a little aft), the sole stops BILGE_CLEAR over the
  // outer skin and a bilge panel climbs from its edge to the tank's foot, which stands the same clear of the skin.
  // A flat sole run out to the tank everywhere came through the bottom forward of amidships.
  const BILGE_CLEAR = 0.03;
  const outerZ = (u, x) => { const st = X.station(u); return x <= st.ch ? st.kz + st.cd * x / Math.max(1e-6, st.ch) : st.kz + st.cd + (st.dep - st.cd) * (x - st.ch) / Math.max(1e-6, st.ws - st.ch); };
  const soleHalf = (u) => Math.min(hi(u), X.halfAtZ(u, SOLE - BILGE_CLEAR, 0));
  const footZ = (u) => Math.max(SOLE, outerZ(u, hi(u)) + BILGE_CLEAR);
  const FS = 0.84;                                         // the sheer stripe starts here up the topsides
  const MAST = { y: 1.30, r: [0.046, 0.034], head: 6.15 };
  MAST.deck = X.sheerZ(X.uOf(MAST.y));
  const GZ = 1.20;                                         // the gooseneck: the boom's height
  const BOOM = { len: 2.75, r: 0.034 };
  const SAILP = { P: MAST.head - 0.12 - (GZ + 0.05), E: 2.60, head: 0.10, roach: 0.20 };
  const TRUNK = { y0: -0.02, y1: 0.82, half: 0.04, top: 0.40 };
  const THWART = { y: 0.55, half: 0.09, z: 0.40 };
  const SHEET_BLOCK = [0, TRUNK.y0 + 0.06, TRUNK.top + 0.03];
  const RUD = { y: -L / 2 - 0.035, pivotZ: 0.22, headZ: X.sheerZ(0) + 0.14, blade: 0.72, chord: 0.24, maxDeg: 35, tiller: 1.10, ext: 0.75 };
  const EYES = { bow_1: [0, L / 2 - 0.16, X.sheerZ(X.uOf(L / 2 - 0.16)) + 0.02], stern_1: [0.36, -L / 2 + 0.10, X.sheerZ(0.02) + 0.02], stern_2: [-0.36, -L / 2 + 0.10, X.sheerZ(0.02) + 0.02] };
  const HEEL_MAX = 20, HEEL_K = 0.08, HEEL_HOLD = 25, HEEL_EMPTY = 6;   // HEEL_EMPTY: all she leans with nobody aboard (opts.crew 0, the default)
  const CO = []; for (let k = 0; k <= 9; k++) CO.push(q3(U_A + (U_F - U_A) * k / 9));    // the cockpit's stations
  const FO = [U_F, 0.83, 0.91, 1];                                                       // the foredeck's

  // ---- the pose law --------------------------------------------------------------------------------------------
  function sailPose(o) { o = o || {};
    let awa = (o.awa == null ? 60 : +o.awa); awa = ((awa + 180) % 360 + 360) % 360 - 180;
    const aws = Math.max(0, o.aws == null ? 10 : +o.aws), main = clamp01(o.main == null ? 0.7 : +o.main), hoist = clamp01(o.hoist == null ? 0 : +o.hoist);
    const a = Math.abs(awa), up = hoist > 0.02, calm = aws <= 0.5, irons = up && a < 25 && !calm, limit = 4 + 82 * (1 - main);
    let side = awa >= 0 ? -1 : 1, boom = up ? Math.max(0, Math.min(limit, a - 6)) : 0;        // wind over starboard: the sail sets to port
    if (irons) { boom = 6 * Math.abs(Math.sin(2 * Math.PI * ((o.frame || 0) + 0.5) / 8)); side = Math.sin(2 * Math.PI * ((o.frame || 0) + 0.5) / 8) >= 0 ? 1 : -1; }
    if (o.boom != null) { boom = Math.min(88, Math.abs(+o.boom)); side = +o.boom >= 0 ? 1 : -1; }
    const aoa = irons ? 0 : a - boom, fill = up && !irons ? clamp01((aoa - 5) / 13) * clamp01(aws / 6) : 0, luff = !up || calm ? 0 : irons ? 1 : clamp01((8 - aoa) / 8), stall = up && aoa > 40;
    const k = a <= 100 ? 1 : 1 - 0.65 * (a - 100) / 80, drive = hoist * (0.25 + 0.75 * fill);
    const crew = Math.max(0, o.crew == null ? 0 : +o.crew || 0), heelCap = crew > 0 ? HEEL_MAX : HEEL_EMPTY;   // nobody sitting her out: she is not shown pressed
    const heelDeg = up ? Math.min(heelCap, HEEL_K * aws * aws * k * drive) * (irons ? 0.15 : 1) : 0;
    const mode = !up ? 'stowed' : calm ? 'becalmed' : irons ? 'in irons' : luff > 0.5 ? 'luffing' : stall ? 'stalled' : 'drawing';
    return { awa, aws, main, hoist, side, limit, boom, boomSigned: side * boom, aoa, aoaMain: aoa, fill, fillMain: fill, luff, luffMain: luff, stall, irons, crew, heelCap, heelDeg, heel: side * heelDeg, mode };
  }
  // the sail's surface: s up the luff (0 the tack, 1 the head), t along the chord (0 the luff, 1 the leech)
  function sailPoint(p, frame, s, t) { const hoist = p.hoist, luffLen = SAILP.P * hoist, z = GZ + 0.05 + s * luffLen;
    const chord = (SAILP.head + (SAILP.E - SAILP.head) * Math.pow(1 - s, 0.9) + SAILP.roach * Math.sin(Math.PI * Math.pow(s, 0.8)) * 1.0) * (0.35 + 0.65 * hoist);
    const ang = p.boomSigned * (1 + 0.22 * s * t) * DEG, sg = p.side;
    const d = [Math.sin(ang), -Math.cos(ang), 0], n = [sg * Math.cos(ang), sg * Math.sin(ang), 0];
    const belly = p.fill * 0.11 * chord * Math.sin(Math.PI * Math.pow(t, 0.8)) * Math.min(1, s * 5 + 0.15);
    const flog = p.luff * 0.045 * chord * Math.sin(2 * Math.PI * (frame || 0) / 8 + 5 * t + 3 * s) * Math.sin(Math.PI * t);
    const c = chord * t, o = belly + flog, droop = -0.03 * t * (1 - s);
    return [d[0] * c + n[0] * o, MAST.y - 0.045 + d[1] * c + n[1] * o, z + droop]; }
  const NS = 8, NT = 4;
  const SAIL_MAKE = { seams: [0.125, 0.375, 0.5, 0.625], reef: 0.24, battens: [0.33, 0.56, 0.72] };   // heights up the luff, 0 the tack, 1 the head
  function sailArea() { const p = { hoist: 1, boomSigned: 0, side: 1, fill: 0, luff: 0 }; let A = 0;
    for (let i = 0; i < NS; i++) for (let j = 0; j < NT; j++) A += polyArea3([sailPoint(p, 0, i / NS, j / NT), sailPoint(p, 0, i / NS, (j + 1) / NT), sailPoint(p, 0, (i + 1) / NS, (j + 1) / NT), sailPoint(p, 0, (i + 1) / NS, j / NT)]);
    return A; }
  const boomEnd = (p, f) => { const a = p.boomSigned * DEG; return [Math.sin(a) * f * BOOM.len, MAST.y - Math.cos(a) * f * BOOM.len, GZ]; };
  // the helm: the rudder's turn about its pintles. aft and across are unit vectors of the turned blade
  function helmOf(s) { const d = Math.max(-1, Math.min(1, +s.rudder || 0)) * RUD.maxDeg * DEG; return { d, aft: [Math.sin(d), -Math.cos(d), 0], across: [Math.cos(d), Math.sin(d), 0] }; }
  function tillerOf(s, p) { const h = helmOf(s), fwd = v_mul(h.aft, -1), a = [0, RUD.y, RUD.headZ - 0.03], b = v_add(a, v_add(v_mul(fwd, RUD.tiller), [0, 0, 0.05]));
    const up = p.hoist > 0.02, hs = -p.side;                               // the helm sits to windward
    const e = up ? v_add(b, v_mul(v_norm([hs * 0.75, 0.45, 0.10]), RUD.ext)) : v_add(b, v_add(v_mul(fwd, -RUD.ext), [0, 0, 0.035]));
    return { a, b, e, helmSide: up ? hs : 0 }; }

  const SIDEF = {}, SOLEF = {}, FOREF = {};
  function build(B) {
    const NSEG = 20, SZ = (u) => X.sheerZ(u), Y = (u) => X.station(u).y;
    for (const side of [-1, 1]) for (let i = 0; i < NSEG; i++) { const u0 = i / NSEG, u1 = (i + 1) / NSEG;
      B.sec = 'shell';
      B.face([X.skin(side, u0, 0), X.skin(side, u1, 0), X.skin(side, u1, X.FC), X.skin(side, u0, X.FC)], 'hull', -0.9, 0, [side * 0.3, 0, -1]);
      B.face([X.skin(side, u0, X.FC), X.skin(side, u1, X.FC), X.skin(side, u1, FS), X.skin(side, u0, FS)], 'hull', 0, 0, [side, 0, -0.2]);
      B.face([X.skin(side, u0, FS), X.skin(side, u1, FS), X.skin(side, u1, 1), X.skin(side, u0, 1)], 'stripe', 0, 0.004, [side, 0, -0.2]);
      // the rubbing strake: a wooden strip proud of the sheer
      B.sec = 'rub';
      const s0 = X.station(u0), s1 = X.station(u1), z0 = SZ(u0) + 0.006, z1 = SZ(u1) + 0.006, o0 = side * (s0.ws + 0.016), o1 = side * (s1.ws + 0.016);
      B.face([[o0, s0.y, z0], [o1, s1.y, z1], [o1, s1.y, z1 - 0.045], [o0, s0.y, z0 - 0.045]], 'rub', -0.6, 0.016, [side, 0, 0]);
      B.face([[o0, s0.y, z0], [o1, s1.y, z1], [side * (s1.ws - 0.02), s1.y, z1], [side * (s0.ws - 0.02), s0.y, z0]], 'rub', 0.4, 0.016, [0, 0, 1]); }
    B.sec = 'shell';
    B.face([X.skin(-1, 0, 0), X.skin(1, 0, X.FC), X.skin(1, 0, 1), X.skin(-1, 0, 1), X.skin(-1, 0, X.FC)], 'hull', -0.3, 0, [0, -1, 0]);
    B.face([X.skin(-1, 1, X.FC), X.skin(1, 1, X.FC), X.skin(1, 1, 1), X.skin(-1, 1, 1)], 'hull', -0.2, 0, [0, 1, 0]);
    B.face([X.skin(-1, 1, 0), X.skin(1, 1, X.FC), X.skin(-1, 1, X.FC)], 'hull', -0.6, 0, [0, 1, -0.5]);
    // the side decks, bow to stern, and the tank under each: its inner face down to the sole
    const SU = [0].concat(CO);
    for (const side of [-1, 1]) for (let i = 0; i + 1 < SU.length; i++) { const u0 = SU[i], u1 = SU[i + 1], w0 = X.station(u0).ws, w1 = X.station(u1).ws;
      B.sec = 'deck';
      SIDEF[side + ':' + i] = B.face([[side * w0, Y(u0), SZ(u0)], [side * w1, Y(u1), SZ(u1)], [side * hi(u1), Y(u1), SZ(u1)], [side * hi(u0), Y(u0), SZ(u0)]], 'deck', 0.2, 0.004, [0, 0, 1]);
      if (i === 0) continue;
      B.sec = 'tank';
      B.face([[side * hi(u0), Y(u0), footZ(u0)], [side * hi(u1), Y(u1), footZ(u1)], [side * hi(u1), Y(u1), SZ(u1)], [side * hi(u0), Y(u0), SZ(u0)]], 'tank', -0.5, 0.002, [-side, 0, 0]);
      { const a0 = [side * soleHalf(u0), Y(u0), SOLE], a1 = [side * soleHalf(u1), Y(u1), SOLE], b0 = [side * hi(u0), Y(u0), footZ(u0)], b1 = [side * hi(u1), Y(u1), footZ(u1)];
        B.face([a0, a1, b1], 'tank', -0.3, 0.002, [-side * 0.5, 0, 1]); B.face([a0, b1, b0], 'tank', -0.3, 0.002, [-side * 0.5, 0, 1]); }
      B.sec = 'sole';
      SOLEF[side + ':' + i] = B.face([[0, Y(u0), SOLE], [side * soleHalf(u0), Y(u0), SOLE], [side * soleHalf(u1), Y(u1), SOLE], [0, Y(u1), SOLE]], 'sole', 0, 0, [0, 0, 1]); }
    // the aft deck over the stern tank and its bulkhead; the foredeck over the bow tank and its bulkhead
    B.sec = 'deck';
    B.face([[-hi(0), Y(0), SZ(0)], [hi(0), Y(0), SZ(0)], [hi(U_A), Y_A, SZ(U_A)], [-hi(U_A), Y_A, SZ(U_A)]], 'deck', 0.2, 0.004, [0, 0, 1]);
    for (let i = 0; i + 1 < FO.length; i++) for (const side of [-1, 1]) { const u0 = FO[i], u1 = FO[i + 1];
      FOREF[side + ':' + i] = B.face([[0, Y(u0), SZ(u0)], [side * X.station(u0).ws, Y(u0), SZ(u0)], [side * X.station(u1).ws, Y(u1), SZ(u1)], [0, Y(u1), SZ(u1)]], 'deck', 0.2, 0.004, [0, 0, 1]); }
    B.sec = 'tank';
    B.face([[-soleHalf(U_A), Y_A, SOLE], [soleHalf(U_A), Y_A, SOLE], [hi(U_A), Y_A, footZ(U_A)], [hi(U_A), Y_A, SZ(U_A)], [-hi(U_A), Y_A, SZ(U_A)], [-hi(U_A), Y_A, footZ(U_A)]], 'tank', -0.1, 0.002, [0, 1, 0]);
    B.face([[-soleHalf(U_F), Y_F, SOLE], [soleHalf(U_F), Y_F, SOLE], [hi(U_F), Y_F, footZ(U_F)], [hi(U_F), Y_F, SZ(U_F)], [-hi(U_F), Y_F, SZ(U_F)], [-hi(U_F), Y_F, footZ(U_F)]], 'tank', -0.8, 0.002, [0, -1, 0]);
    // the centreboard trunk, capped in wood, and the thwart across it from tank to tank
    B.sec = 'trunk';
    { const c = [0, (TRUNK.y0 + TRUNK.y1) / 2, (SOLE + TRUNK.top - 0.02) / 2], h = [TRUNK.half, (TRUNK.y1 - TRUNK.y0) / 2, (TRUNK.top - 0.02 - SOLE) / 2];
      B.box(c, h, 'tank', 0, 0.006); B.box([0, c[1], TRUNK.top - 0.01], [TRUNK.half + 0.012, h[1] + 0.012, 0.01], 'wood', 0.2, 0.008); }
    B.sec = 'thwart';
    { const hx = hi(X.uOf(THWART.y)); B.box([0, THWART.y, THWART.z - 0.016], [hx, THWART.half, 0.016], 'wood', 0.3, 0.01); }
    // toe straps, a pair down the sole abaft the trunk
    B.sec = 'straps';
    for (const s of [-1, 1]) B.box([s * 0.13, (Y_A + 0.15 + TRUNK.y0 - 0.06) / 2, SOLE + 0.012], [0.03, (TRUNK.y0 - 0.06 - Y_A - 0.15) / 2, 0.012], 'strap', 0.2, 0.012);
    // the sheet block on the trunk, the mooring eyes, the mast's deck collar
    B.sec = 'fittings';
    B.box([SHEET_BLOCK[0], SHEET_BLOCK[1], SHEET_BLOCK[2] - 0.015], [0.035, 0.035, 0.02], 'iron', 0.4, 0.014);
    for (const k of Object.keys(EYES)) B.box([EYES[k][0], EYES[k][1], EYES[k][2] - 0.008], [0.035, 0.035, 0.012], 'iron', 0.4, 0.014);
    B.box([0, MAST.y, MAST.deck + 0.012], [0.075, 0.075, 0.012], 'wood', 0.2, 0.01);
    // the mast: unstayed, tapered, stepped through the foredeck
    B.sec = 'mast';
    B.prism([0, MAST.y], MAST.r, MAST.deck, MAST.head, 6, 'spar', 0.2, 0.012);
  }
  function dynamic(B, s) {
    const p = sailPose(s), frame = s.frame || 0;
    // ---- the rudder: stock, kick-up blade, tiller and extension ----
    B.sec = 'rudder'; B.tag = TAG_RUDDER;
    { const h = helmOf(s), O = [0, RUD.y, 0], P = (aft, across, z) => [O[0] + h.aft[0] * aft + h.across[0] * across, O[1] + h.aft[1] * aft + h.across[1] * across, z];
      // the stock: two cheeks from under the tiller to the blade's pivot
      B.box(P(0.085, 0, (RUD.headZ + RUD.pivotZ - 0.06) / 2), [0.026, 0.085, (RUD.headZ - RUD.pivotZ + 0.06) / 2], 'wood', -0.2, 0.012, h.across, h.aft, [0, 0, 1]);
      const up = clamp01(+s.rudderUp || 0), phi = up * 100 * DEG, piv = P(0.10, 0, RUD.pivotZ);
      const along = [h.aft[0] * Math.sin(phi), h.aft[1] * Math.sin(phi), -Math.cos(phi)], chordV = [h.aft[0] * Math.cos(phi), h.aft[1] * Math.cos(phi), Math.sin(phi)];
      let len = RUD.blade; if (!s.underbody && Math.cos(phi) > 0.05) len = Math.min(len, Math.max(0.05, (RUD.pivotZ - DWL - 0.01) / Math.cos(phi)));
      const c = v_add(piv, v_add(v_mul(along, len / 2 - 0.04), v_mul(chordV, 0.02)));
      B.box(c, [0.02, RUD.chord / 2, len / 2 + 0.04], 'blade', 0, 0.01, h.across, chordV, v_mul(along, -1));
      const t = tillerOf(s, p);
      B.bar(t.a, t.b, [0.026, 0.02], 'wood', 0.3, 0.014);
      B.bar(t.b, t.e, 0.017, 'spar', 0.2, 0.016); }
    // ---- the centreboard: its head stands out of the trunk when it is up ----
    B.sec = 'board'; B.tag = TAG_BOARD;
    { const dn = clamp01(s.board == null ? 0 : +s.board), hgt = 0.03 + 0.30 * (1 - dn);
      B.box([0, 0.36, TRUNK.top + hgt / 2], [0.02, 0.22 - 0.06 * dn, hgt / 2], 'blade', 0.1, 0.012);
      if (s.underbody && dn > 0.02) B.box([0, 0.30, -0.45 * dn], [0.02, 0.17, 0.45 * dn], 'blade', -0.2, 0.01); }
    // ---- the boom and all it carries ----
    B.sec = 'sail'; B.tag = TAG_SAIL;
    const e = boomEnd(p, 1), g = [0, MAST.y - 0.045, GZ];
    B.bar(g, e, [BOOM.r, BOOM.r * 0.85], 'spar', 0.1, 0.012);
    const sn = [p.side * Math.cos(p.boomSigned * DEG), p.side * Math.sin(p.boomSigned * DEG), 0.05];
    if (p.hoist > 0.02) {
      for (let i = 0; i < NS; i++) for (let j = 0; j < NT; j++) { const s0 = i / NS, s1 = (i + 1) / NS, t0 = j / NT, t1 = (j + 1) / NT;
        const q = [sailPoint(p, frame, s0, t0), sailPoint(p, frame, s0, t1), sailPoint(p, frame, s1, t1), sailPoint(p, frame, s1, t0)];
        B.plate(q, i >= NS - 2 ? 'sailtop' : 'sail', 0.5, 0.02, sn, 0.1); }
      // the cloth's make: panel seams across it, a reef band low down, three battens in from the leech. Each is one flat tone
      const strip = (s0, s1, t0, t1, mat) => { const M = NT * 2; for (let j = 0; j < M; j++) { const ta = lerp(t0, t1, j / M), tb = lerp(t0, t1, (j + 1) / M);
        B.plate([sailPoint(p, frame, s0, ta), sailPoint(p, frame, s0, tb), sailPoint(p, frame, s1, tb), sailPoint(p, frame, s1, ta)], mat, 0, 0.04, sn); } };
      for (const sk of SAIL_MAKE.seams) strip(sk - 0.006, sk + 0.006, 0, 1, 'sailseam');
      strip(SAIL_MAKE.reef - 0.012, SAIL_MAKE.reef + 0.012, 0, 1, 'sailseam');
      for (const sk of SAIL_MAKE.battens) strip(sk - 0.008, sk + 0.008, 0.52, 1, 'batten'); }
    if (p.hoist < 0.98) {   // what is not up the mast lies rolled on the boom, tied
      const r = 0.035 + 0.05 * (1 - p.hoist), a0 = boomEnd(p, 0.06), a1 = boomEnd(p, 0.94); a0[2] += BOOM.r + r; a1[2] += BOOM.r + r * 0.8;
      B.bar(a0, a1, [r, r * 0.8], 'sail', 0.2, 0.018);
      for (const f of [0.22, 0.5, 0.78]) { const c = boomEnd(p, f); c[2] += BOOM.r + r * 0.9; const a = p.boomSigned * DEG;
        B.box(c, [r + 0.012, 0.03, r + 0.012], 'rope', 0, 0.022, [Math.cos(a), Math.sin(a), 0], [Math.sin(a), -Math.cos(a), 0], [0, 0, 1]); } }
    // the sheet, boom to the block on the trunk; the kicker, mast foot to boom
    B.bar(boomEnd(p, 0.52), SHEET_BLOCK, 0.016, 'rope', 0, 0.02, false);
    { const k = boomEnd(p, 0.24); k[2] -= BOOM.r; B.bar([0, MAST.y - 0.05, MAST.deck + 0.10], k, 0.016, 'rope', -0.2, 0.02, false); }
    B.tag = null;
  }
  // wear: the finish dulls and chalks on the paint and the varnish; scuffs on the side decks where the crew sit
  // out and on the foredeck round the mast; dried salt on the decks; sand and muck on the sole
  function marks(B) { const sq = [[0.12, 0.10], [0.88, 0.10], [0.88, 0.90], [0.12, 0.90]], up = [0, 0, 1];
    const put = (T, key, mat, sec) => { const f = T[key]; if (!f) return; const m = wMark({ v: f.v, b: f.b, db: f.db }, sq, mat, up, 'bias'); m.sec = sec; B.out.push(m); };
    put(SIDEF, '1:4', 'scuff', 'deck'); put(SIDEF, '-1:4', 'scuff', 'deck'); put(SIDEF, '1:6', 'scuff', 'deck'); put(SIDEF, '-1:2', 'scuff', 'deck'); put(FOREF, '1:0', 'scuff', 'deck');
    put(SIDEF, '1:8', 'salt', 'deck'); put(SIDEF, '-1:7', 'salt', 'deck'); put(FOREF, '-1:1', 'salt', 'deck'); put(SIDEF, '1:1', 'salt', 'deck');
    put(SOLEF, '1:2', 'muck', 'sole'); put(SOLEF, '-1:3', 'muck', 'sole'); put(SOLEF, '1:5', 'muck', 'sole'); put(SOLEF, '-1:7', 'muck', 'sole');
  }
  const PAINTS = [
    { id: 'harbour-white', label: 'HARBOUR WHITE', note: 'A white hull, a red sheer stripe and sail head, buff decks.', hull: WHITE, trim: RED, deck: BUFF },
    { id: 'lobster-red', label: 'LOBSTER RED', note: 'A red hull, a white stripe, white decks, a red sail head.', hull: RED, trim: WHITE, deck: WHITE, top: RED },
    { id: 'atlantic-blue', label: 'ATLANTIC BLUE', note: 'A sea-blue hull, a white stripe, white decks, a blue sail head.', hull: BLUE, trim: WHITE, deck: WHITE, top: BLUE },
    { id: 'sea-glass', label: 'SEA GLASS', note: 'A green hull, a yellow stripe and sail head, buff decks.', hull: GREEN, trim: OCHRE, deck: BUFF },
    { id: 'oilskin-yellow', label: 'OILSKIN YELLOW', note: 'A yellow hull, a black stripe and sail head, white decks.', hull: OCHRE, trim: BLACK, deck: WHITE },
    { id: 'squall-grey', label: 'SQUALL GREY', note: 'A grey hull, a black stripe, grey decks, a red sail head: the club boat.', hull: GREY, trim: BLACK, deck: GREY, top: RED },
    { id: 'tar-black', label: 'TAR BLACK', note: 'A black hull, a yellow stripe and sail head, buff decks.', hull: BLACK, trim: OCHRE, deck: BUFF },
  ];
  const mats = (P) => ({ hull: { ramp: P.hull, off: 0, dith: 0 }, stripe: { ramp: P.trim, off: 0, dith: 0 }, deck: { ramp: P.deck, off: 0, dith: 0 }, tank: { ramp: P.deck, off: -1, dith: 0 },
    sole: { ramp: DECKF, off: 0, dith: 0 }, rub: { ramp: OAK, off: 0, dith: 0 }, wood: { ramp: OAK, off: 0, dith: 0 }, spar: { ramp: OAK, off: 1, dith: 0 }, blade: { ramp: OAK, off: -1, dith: 0 },
    sail: { ramp: SAILCLOTH, off: 0, dith: 0 }, sailseam: { ramp: [CREAM[2], CREAM[2]], off: 0, dith: 0 }, batten: { ramp: [CREAM[1], CREAM[1]], off: 0, dith: 0 }, sailtop: { ramp: P.top || P.trim, off: 0, dith: 0 }, rope: { ramp: ROPE, off: -1, dith: 0 }, strap: { ramp: MOTO, off: 0, dith: 0 }, iron: { ramp: IRON, off: -2, dith: 0 } });
  const MARKS = [
    { mat: 'scuff', track: 'paint', from: 1, over: 'deck', note: 'scuffs on the side decks where the crew sit out, and on the foredeck beside the mast',
      stain: (s, O) => wScuff(O.deck.ramp, pool(), s, false) },
    { mat: 'salt', track: 'grime', from: 1, over: 'deck', note: 'dried salt on the decks, where spray dries between sails',
      stain: (s, O) => wTint(O.deck.ramp, pool(), 'salt', WEAR_RULE.film.salt[s - 1]) },
    { mat: 'muck', track: 'grime', from: 2, over: 'sole', note: 'sand and muck on the cockpit sole, off the slipway',
      stain: (s, O) => wTint(O.sole.ramp, pool(), 'muck', WEAR_RULE.film.muck[s - 1]) },
  ];
  const wearSpec = () => ({ own: { hull: ['finish', 'paint'], deck: ['finish', 'paint'], rub: ['finish', 'wood'], wood: ['finish', 'wood'] }, marks: MARKS });
  const SECTIONS = { shell: ['hull', 'shell'], rub: ['hull', 'trim'], deck: ['hull', 'shell'], tank: ['hull', 'lining'], sole: ['main_deck', 'floor'], trunk: ['main_deck', 'fit'], thwart: ['main_deck', 'fit'],
    straps: ['main_deck', 'fit'], fittings: ['hull', 'fit'], mast: ['rigging', 'rig'], rudder: ['hull', 'part'], board: ['hull', 'part'], sail: ['rigging', 'rig'] };
  const PART_TAGS = { rudder: TAG_RUDDER, board: TAG_BOARD, sail: TAG_SAIL };
  const STATES = {
    hoist: '0..1: the sail up the mast. 0 (the default) is lowered and rolled on the boom; between, the luff is P*hoist and the rest lies on the boom',
    main: '0..1: the sheet, 0 eased, 1 hardened: the boom’s limit is 4 + 82*(1-main) degrees',
    awa: 'degrees, wrapped to -180..180: the apparent wind, + over the starboard bow (the sail sets to port). Read only with the sail up',
    aws: 'knots: the apparent wind’s speed. Fill saturates at 6, heel at ' + q3(Math.sqrt(HEEL_MAX / HEEL_K)),
    boom: 'degrees, signed (+ to starboard), to 88: the boom put there whatever the wind says',
    board: '0..1: the centreboard, 0 up (its head stands 0.33 m out of the trunk), 1 down (flush; the board is under her, drawn with underbody)',
    rudder: '-1..1: the helm, ' + RUD.maxDeg + ' degrees a side; the tiller and its extension follow',
    rudderUp: '0..1: the blade kicked up astern',
    crew: 'how many are aboard, 0 by default. With nobody aboard she never leans past ' + HEEL_EMPTY + ' degrees, by the pose law or by heelDeg: an empty dinghy is not shown pressed over',
    heelDeg: 'degrees, signed (+ to starboard), held to ' + HEEL_HOLD + ' either way with crew aboard and to ' + HEEL_EMPTY + ' with none: the heel put there. Absent, the pose law’s heel; heel:false holds her upright',
    underbody: 'true|false: the rudder blade and the centreboard under the waterline are drawn (afloat the water hides them)',
  };

  const PAINT_BY = {}; PAINTS.forEach((p) => { PAINT_BY[p.id] = p; });
  const DEFAULT_SCHEME = 'harbour-white', _mc = {}, _wc = {};
  function matsFor(id) {
    let wear = null;
    if (id && typeof id === 'object') { if (id.wear != null && id.wear !== false) wear = id.wear === true ? {} : id.wear;
      id = id.scheme != null ? id.scheme : id.paint; }
    const key = PAINT_BY[id] ? id : DEFAULT_SCHEME;
    if (wear) { const ck = key + '|' + wearKey(wear); if (_wc[ck]) return _wc[ck];
      const T = tableOf(wearTable(matsFor(key).MATS, wear, wearSpec(key), pool())); T.scheme = key; T.wear = wearKey(wear); return (_wc[ck] = T); }
    if (_mc[key]) return _mc[key];
    const T = tableOf(mats(PAINT_BY[key])); T.scheme = key; return (_mc[key] = T);
  }
  const SB = Builder(); build(SB); const F = SB.out;
  const WB = Builder(); marks(WB); const WF = WB.out;
  const stateOf = (o) => { o = (o && typeof o === 'object') ? o : {}; return Object.assign({}, o, { wear: o.wear != null && o.wear !== false }); };
  function tagged(f) { const t = SECTIONS[f.sec]; if (!t) throw new Error(RIG_FILE + ': no section ' + f.sec);
    const o = { v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, lv: LV[t[0]], ro: RO[t[1]], it: false }; if (f.tag != null) o.tag = f.tag; return o; }
  function dyn(s) { const B = Builder(); dynamic(B, s); return B.out; }
  function faceList(state, tower) { const s = stateOf(state), out = F.map(tagged);
    for (const f of dyn(s)) out.push(tagged(f));
    if (s.wear) for (const f of WF) out.push(tagged(f));           // the wear marks, last
    return out; }
  function partFaces(id, state) { const p = PART_TAGS[id]; if (p == null) return []; return dyn(stateOf(state)).filter((f) => f.tag === p).map(tagged); }
  const interiorFaces = () => [], doorFaces = (t) => [];
  const fitCheck = (tol) => ({ tol: tol == null ? 0.01 : tol, faces: 0, outside: 0, worst: 0, note: 'an open boat: no room faces to check' });
  const CUTAWAY = { ghost: { deck: [] }, gate: { deck: [] }, shows: { deck: null },
    note: 'gate lists are complete lift sets in ghost’s vocabulary (whole levels, or level:role). deck lifts nothing: an open boat with nothing over her.' };
  const SAIL_AREA = q3(sailArea());
  const SAIL = { rig: 'una rig: one sail on an unstayed, tapered mast stepped through the foredeck; a boom on a gooseneck, a kicker, a centre mainsheet to a block on the centreboard trunk',
    main: { area_m2: SAIL_AREA, P_m: q3(SAILP.P), E_m: SAILP.E, note: 'the area is the drawn sail’s own, summed over its mesh, flat: a triangle with ' + SAILP.roach + ' m of roach and a ' + SAILP.head + ' m head' },
    jib: null, mast: { y: MAST.y, deck_z: q3(MAST.deck), head_z: MAST.head, unstayed: true },
    boom: { length_m: BOOM.len, gooseneck_z: GZ, clearance_over_cockpit_sole_m: q3(GZ - BOOM.r - SOLE), end_over: 'the cockpit, ' + q3(MAST.y - BOOM.len - Y_A) + ' m before the aft deck' },
    pose_law: { boom_deg: 'min(4 + 82*(1-main), |awa| - 6), to leeward', aoa_deg: '|awa| - boom', fill: 'clamp((aoa-5)/13) * clamp(aws/6)', luff: 'clamp((8-aoa)/8); in irons under |awa| 25',
      heel_deg: 'min(cap, ' + HEEL_K + '*aws^2*k*drive) to leeward; cap = ' + HEEL_MAX + ' with crew aboard (opts.crew > 0), ' + HEEL_EMPTY + ' with nobody aboard; k = 1 to 100 deg, 0.35 dead downwind; 15% in irons; drive = hoist*(0.25+0.75*fill)',
      note: 'the look only. The polar and the drive are the game’s.' } };
  function geometry() {
    const arc = [-1, 0, 1].map((r) => { const t = tillerOf({ rudder: r }, { hoist: 1, side: -1 }); return { rudder: r, tillerEnd: v3(t.b), extensionEnd: v3(t.e) }; });
    return { schema: 'hidden-harbours/hull-geometry@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: 'sailing_dinghy', units: 'metres', frame: FRAME,
      ids: Object.assign({}, LV), roles: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice(), dwlZ: DWL,
      levels: [{ id: 'main_deck', deck: 'cockpit', sole: COCKPIT_Z, ceil: null, kind: 'open', soleZ: COCKPIT_Z, ceilingZ: null,
        ceiling: { kind: 'open', lid: null, note: 'an open cockpit under the sky; the boom sweeps ' + q3(GZ - BOOM.r - SOLE) + ' m over the sole' } }],
      cutaway: JSON.parse(JSON.stringify(CUTAWAY)),
      parts: [
        { id: 'rudder', group: 'tag', tag: TAG_RUDDER, state: 'rudder', lv: 'hull', ro: 'part', pivot: v3([0, RUD.y, RUD.pivotZ]), axis: [0, 0, 1], maxDeg: RUD.maxDeg, kickUp: 'rudderUp 0..1, 100 degrees about the blade’s pivot bolt',
          tiller: { length: RUD.tiller, extension: RUD.ext, poses: arc }, note: 'stock, blade, tiller and extension. With the sail up the extension reaches to the windward side deck, where the helm sits; lowered, it lies folded along the tiller.' },
        { id: 'board', group: 'tag', tag: TAG_BOARD, state: 'board', lv: 'hull', ro: 'part', trunk: { y0: TRUNK.y0, y1: TRUNK.y1, top: TRUNK.top }, draught_down_m: 0.9, note: 'the centreboard’s head over the trunk. Down, the board draws 0.9 m under her (underbody).' },
        { id: 'sail', group: 'tag', tag: TAG_SAIL, state: 'hoist', lv: 'rigging', ro: 'rig', gooseneck: v3([0, MAST.y - 0.045, GZ]), boom: BOOM.len, sheetBlock: v3(SHEET_BLOCK),
          note: 'the boom, the sail (set, or rolled on the boom), the sheet and the kicker. The mast is not in the group: it never moves.' }],
      states: Object.assign({}, STATES), SAIL: JSON.parse(JSON.stringify(SAIL)) };
  }
  const heelOf = (o) => { if (o.heel === false) return 0; const hold = (+o.crew || 0) > 0 ? HEEL_HOLD : HEEL_EMPTY; return o.heelDeg != null ? Math.max(-hold, Math.min(hold, +o.heelDeg)) : sailPose(o).heel; };
  const poseOf = (opts) => { const rk = opts.rock ? rockMotion(opts.frame || 0) : { roll: 0, pitch: 0, heave: 0 };
    return Object.assign({}, opts, { roll: (opts.roll || 0) + rk.roll + heelOf(opts), pitch: (opts.pitch || 0) + rk.pitch, heave: (opts.heave || 0) + rk.heave }); };
  function render(dir, opts) { opts = (typeof opts === 'number') ? { elev: opts } : (opts || {});
    const FL = opts.dropMat ? faceList(opts).filter((f) => f.mat !== opts.dropMat) : faceList(opts);   // dropMat: a proof option, the picture without one paint's faces
    return _toRGBA(_paint(FL, Object.assign(poseOf(opts), { dir }), matsFor(opts), CELL), CELL); }
  function renderCut(dir, key, opts) { opts = (typeof opts === 'number') ? { elev: opts } : (opts || {});
    if (!Object.prototype.hasOwnProperty.call(CUTAWAY.gate, key)) throw new Error('renderCut: no cut key ' + key);
    const lifted = liftSet(CUTAWAY.gate[key]);
    return _toRGBA(_paint(faceList(opts).filter((f) => !lifted(f)), Object.assign(poseOf(opts), { dir }), matsFor(opts), CELL), CELL); }
  // the sail states the proofs and the checks walk through
  const sailStates = () => [
    { id: 'lowered', opts: { hoist: 0 } },
    { id: 'beam_reach_starboard_tack', opts: { hoist: 1, awa: 90, aws: 12, main: 0.45 } },
    { id: 'close_hauled_port_tack', opts: { hoist: 1, awa: -38, aws: 16, main: 1 } },
    { id: 'run_boom_out', opts: { hoist: 1, awa: 172, aws: 14, main: 0 } },
    { id: 'in_irons', opts: { hoist: 1, awa: 4, aws: 12, main: 1, frame: 2 } },
    { id: 'heel_held_25', opts: { hoist: 1, awa: -80, aws: 22, main: 0.3, heelDeg: 25, crew: 1 } },
    { id: 'half_hoist', opts: { hoist: 0.5, awa: 60, aws: 8 } },
  ];

  // ---- the walk -----------------------------------------------------------------------------------------------
  const walkOf = function () {
    const mm = (v) => Math.floor(v * 1000 + 1e-6) / 1000, R = WALK.radius;
    const y0 = q3(Y_A + R + 0.002), y1 = q3(Y_F - R - 0.002), N = 8, rows = [];
    for (let i = 0; i <= N; i++) { const y = q3(y0 + (y1 - y0) * i / N); let h = Infinity; for (const d of [-R, -R / 2, 0, R / 2, R]) h = Math.min(h, hi(X.uOf(Math.max(Y_A, Math.min(Y_F, y + d)))));
      rows.push([Math.max(0.02, mm(h - R - 0.002)), y]); }
    const poly = rows.map((r) => [r[0], r[1]]).concat(rows.slice().reverse().map((r) => [-r[0], r[1]]));
    const widest = Math.max.apply(null, rows.map((r) => r[0]));
    const cockpit = { id: 'cockpit', cut: 'deck', z: COCKPIT_Z, poly, holes: [],
      note: 'the cockpit sole between the side tanks, aft bulkhead to fore bulkhead: ' + q3(y1 - y0) + ' m long, ' + q3(2 * widest) + ' m of centre room at its widest. Whole: the centreboard trunk and the thwart (' +
        q3(TRUNK.top - SOLE) + ' m over the sole) stand in it and are stepped over, under stepTol. The boom sweeps ' + q3(GZ - BOOM.r - SOLE) + ' m over the sole: a standing figure is taller than that, so under sail the crew sit (sit).' };
    const sz = (y) => X.sheerZ(X.uOf(y)), seatAt = (side, y) => [side * q3(hi(X.uOf(y)) + SD / 2), y, q3(sz(y))];
    const seats = [['helm_port', seatAt(-1, -0.95)], ['helm_stbd', seatAt(1, -0.95)], ['crew_port', seatAt(-1, 0.10)], ['crew_stbd', seatAt(1, 0.10)], ['thwart', [0.22, THWART.y, THWART.z]]];
    const til = tillerOf({}, { hoist: 0, side: -1 }), helmStand = [0, -0.95, COCKPIT_Z], sheer = X.sheerZ(0.4);
    const reach = (x, y) => ({ x, y, z: COCKPIT_Z });
    return { schema: 'hidden-harbours/hull-walk@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: 'sailing_dinghy', label: 'SAILING DINGHY', kind: 'open',
      units: 'metres', frame: FRAME, loa_m: q3(L), beam_m: q3(2 * Math.max.apply(null, X.T.map((t) => t[0]))), DWL, cockpitZ: COCKPIT_Z,
      cell: { W: CELL.W, H: CELL.H, pivot: { x: CELL.cx, y: CELL.cy }, pxPerM: PX, defaultElev: DEFAULT_ELEV, order: ORDER.slice() },
      tags: { lv: Object.assign({}, LV), ro: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice() },
      walk: { radius: WALK.radius, stepTol: WALK.stepTol, rule: RULE, spawn: { x: 0, y: -0.6, area: 'cockpit' }, areas: [cockpit] },
      house: null,
      anchors: { helm: xyz(seats[1][1]), pilot: xyz(helmStand), tiller: xyz(til.b), tillerExtension: xyz(til.e), seats: seats.map(([id, p]) => Object.assign({ id }, xyz(p))),
        mast: xyz([0, MAST.y, MAST.deck]), gooseneck: xyz([0, MAST.y - 0.045, GZ]), sheetBlock: xyz(SHEET_BLOCK), boardHead: xyz([0, 0.36, TRUNK.top]),
        rudderHead: xyz([0, RUD.y, RUD.headZ]), painter: xyz(EYES.bow_1), sternEye: xyz(EYES.stern_1) },
      interact: [
        { id: 'helm', action: 'enter_helm', label: 'Helm', prompt: 'Take the tiller', at: xyz(til.b), reach: reach(0, -0.95), area: 'cockpit', seat: xyz(seats[1][1]), stand: xyz(helmStand), waitsOn: ['sit'],
          note: 'steered from the windward side deck with the tiller extension in hand; anchors.helm is the starboard seat, helm_port its twin. Sitting waits on sit; until then the helm stands at stand.' },
        { id: 'mainsheet', action: 'trim_main', label: 'Mainsheet', prompt: 'Trim', at: xyz(SHEET_BLOCK), reach: reach(0, -0.35), area: 'cockpit', drives: 'main' },
        { id: 'halyard', action: 'hoist_main', label: 'Halyard', prompt: 'Hoist', at: xyz([0, MAST.y - 0.06, MAST.deck + 0.3]), reach: reach(0, q3(y1 - 0.02)), area: 'cockpit', drives: 'hoist' },
        { id: 'centreboard', action: 'toggle_centreboard', label: 'Centreboard', prompt: 'Lower the board', at: xyz([0, 0.36, TRUNK.top]), reach: reach(0.08, 0.20), area: 'cockpit', drives: 'board' },
        { id: 'rudder_lift', action: 'toggle_rudder', label: 'Rudder', prompt: 'Drop the blade', at: xyz([0, RUD.y, RUD.headZ]), reach: reach(0, q3(y0 + 0.02)), area: 'cockpit', drives: 'rudderUp' },
      ],
      cleats: [
        { id: 'bow_1', type: 'eye', pos: EYES.bow_1.map(q4), note: 'the eye on the foredeck at the stem: the painter lives on it' },
        { id: 'stern_1', type: 'eye', pos: EYES.stern_1.map(q4), note: 'the starboard eye on the aft deck' },
        { id: 'stern_2', type: 'eye', pos: EYES.stern_2.map(q4), note: 'the port eye on the aft deck' },
      ],
      washboards: [],
      _excluded: [
        { id: 'side_decks', of: 'area', z: q3(sheer), reason: 'the side decks, ' + SD + ' m wide over the tanks: sat on, never walked. ' + q3(sheer - COCKPIT_Z) + ' m over the sole and ' + q3(sheer - DWL) +
          ' m over the water; stepped over to board. She has no ladder: a swimmer comes aboard over the side deck or the transom (ladderOn).', waitsOn: ['ladderOn'] },
        { id: 'foredeck', of: 'area', z: q3(X.sheerZ(0.85)), reason: 'the foredeck: ' + q3(L / 2 - Y_F) + ' m long, drawing in to the stem round the mast. Not stood on afloat; the painter is reached from the cockpit or the dock.' },
        { id: 'aft_deck', of: 'area', z: q3(X.sheerZ(0.03)), reason: 'the aft deck over the stern tank, ' + q3(Y_A + L / 2) + ' m long, under the tiller: not stood on.' },
      ].concat(seats.map(([id, p]) => ({ id, of: 'seat', at: xyz(p), reason: (id === 'thwart' ? 'the thwart across the trunk' : 'the ' + (id.indexOf('helm') === 0 ? 'helm’s' : 'crew’s') + ' place on the ' + (p[0] < 0 ? 'port' : 'starboard') + ' side deck') +
        '. Sitting waits on sit.', waitsOn: ['sit'] })), [
        { id: 'washboards', of: 'washboards', reason: 'her side decks are seats, ' + SD + ' m wide: nobody works along them (side_decks).' },
        { id: 'nav_lamps', of: 'note', reason: 'she carries no fixed lamps: a torch after dark, which the game’s light draws, not this rig.' },
        { id: 'boom', of: 'note', reason: 'the boom crosses the cockpit ' + q3(GZ - BOOM.r - SOLE) + ' m over the sole on every tack and gybe. No clip ducks under it yet.', waitsOn: ['sit'] },
      ]),
      rock: Object.assign({}, ROCK),
      qa: { fitCheck: { tol: 0.01, faces: 0, outside: 0, worst: 0, note: 'an open boat: no room faces to check' },
        flotation: Object.assign({ designKg: 250, note: 'the boat 85 kg, two aboard 150, gear 15: the loft under DWL, sea water' }, X.hydro(DWL)) } };
  };

  const H = { W: CELL.W, H: CELL.H, PX, DIRS: 8, pivot: { x: CELL.cx, y: CELL.cy }, defaultElev: DEFAULT_ELEV, KEYLINE_DEFAULT, order: ORDER.slice(),
    id: 'sailing_dinghy', label: 'SAILING DINGHY', kind: 'open', LV, RO, GHOST_ROLES, ROCK, rock: rockMotion,
    PAINTS, matsFor, schemeIds: PAINTS.map((p) => p.id), defaultScheme: DEFAULT_SCHEME,
    WEAR: wearModel(matsFor(DEFAULT_SCHEME).MATS, wearSpec(DEFAULT_SCHEME)), wearFaces: () => WF.map(tagged), wearMats: (id, wear) => matsFor({ scheme: id, wear: wear || {} }),
    faceList, partFaces, interiorFaces, doorFaces, geometry, walk: walkOf, fitCheck, render, renderCut,
    DWL, cockpitZ: COCKPIT_Z, loa: L, L, GAIN, BIAS, LN, BAYER, loft: X, hydro: X.hydro, sailPose, poseOf, sailStates, SAIL, RIG: { mast: { y: MAST.y, head: MAST.head, deck: MAST.deck }, boom: BOOM, gooseneck: GZ },
    HEEL: { max: HEEL_MAX, k: HEEL_K, hold: HEEL_HOLD, empty: HEEL_EMPTY }, TAGS: PART_TAGS, RAMPS: ALL_RAMPS,
    cell: { W: CELL.W, H: CELL.H, pivot: { x: CELL.cx, y: CELL.cy }, PX, defaultElev: DEFAULT_ELEV } };
  const HULLS = { sailing_dinghy: H };
  root.DinghyIso = Object.assign({}, H, { hullIds: ['sailing_dinghy'], defaultHull: 'sailing_dinghy', HULLS, byId: (id) => HULLS[id] || null });
})(typeof globalThis !== 'undefined' ? globalThis : window);
