/* Parametric ISO paddle craft: a touring SEA KAYAK and an open CANOE, on the hull layout
   (docs/art/hull-layout-spec.md). One rig, two hulls, through byId:

     sea_kayak   5.2 m x 0.55 m. A closed deck peaked forward of one cockpit, a coaming round it, a seat and back
                 band, a round bow hatch, a round day hatch and an oval stern hatch, deck straps, carry toggles, a
                 flip-up rudder, and a double-bladed paddle. Crew 1.
     canoe       4.9 m x 0.90 m. Canvas over cedar: painted outside, varnished ribs and planking inside, ash
                 gunwales, a deck at each end, two caned seats, a carrying yoke amidships and a thwart, a painter
                 ring and coil, two single-bladed paddles. Crew 2.

   Both are OPEN boats in the layout's sense: no room (interiorFaces() is empty), no door leaf, no house.
     levels  main_deck  the sole a figure's feet stand on (the kayak's cockpit, the canoe's bottom) and what stands on it
             hull       shell, deck, coaming, gunwales, hatches, straps, the rudder
             rigging    the paddle
     cut     'deck'     nothing lifts
     state   paddle     true|false: the paddle aboard. false drops it (the group is tag 6; partFaces('paddle'))
             stroke     0..1: given, the paddle is drawn in hand at that phase of the stroke; absent, it lies stowed
             paddleSide (canoe) -1..1: the side the stroke is on
             rudder     (kayak) -1..1: the blade's helm, 30 degrees a side
             rudderUp   (kayak) 0..1: the blade flipped up over the stern onto the aft deck (the group is tag 7)
     paint   PAINTS / matsFor(scheme). Every paint's dith is 0.
     wear    opts.wear {grime, finish, paint} (docs/art/boat-wear-and-upkeep.md): opt-in and additive, the shared
             block copied verbatim from doryIsoRig.js. Without it every face and table is what it was.

   THERE IS NO PADDLE PROPULSION IN THE GAME (a hull is driven by Oars, Engine or Sail). So the paddle is published
   as a part group with its grips and its stroke arc (geometry().parts, anchors.paddle in the walk) for a later clip
   to hold, and nothing here pretends to move the boat.

   One cell for both hulls (the layout keeps one cell on a rig's global): 192 x 164, pivot (96, 94), 8 dirs in
   45 degree steps, the 40 degree camera, upper-left key, flat stepped tones, no dither, no keyline, no AA.
   32 px = 1 m. Origin amidships, keel bottom, centreline. The camera and its turn are doryIsoRig.js's own, so
   the facing convention is the dory's; the bake measures it, as it does for every rig.
   The walks are written to gameplay/paddleCraftIsoRig.<hull id>.walk.json by the hull-walk writer. */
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
  const RIG_FILE = 'paddleCraftIsoRig.js', EXPORT_SYMBOL = 'PaddleCraftIso';
  const CELL = { W: 192, H: 164, cx: 96, cy: 94 };
  const ROCK = { frames: 8, rollA: 5.0, pitchA: 2.0, heaveA: 1.4, period: 2.2 };   // light and quick: she answers every ripple
  const rockMotion = rockOf(ROCK);

  // ---- ramps, dark to light. Every one is the fleet's own, copied value for value; none is new. ----
  const WOOD  = ['#33271b','#473627','#5e4630','#6b4f35','#8a6a48','#9a7853','#a98352'];   // doryIsoRig.js RAMP: oiled wood (cedar inside the canoe)
  const IRON  = ['#20180f','#2a2014','#3a2c1c'];                                           // doryIsoRig.js IRON
  const PINE  = ['#4f4130','#665540','#7d6950','#937d60','#a89172','#b9a384','#c8b496'];   // doryIsoRig.js PINE: the canoe's ribs
  const OAK   = ['#4b3925','#675030','#846940','#a18453','#b99b67','#ccb17d','#ddc695'];   // doryIsoRig.js OAK: ash gunwales, the paddles
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // doryIsoRig.js ROPE: line, cane
  const BUFF  = ['#5f4b22','#7e652c','#9d8038','#ba9b48','#d0b35e','#e0c779','#ebd897'];   // doryIsoRig.js dory-buff paint
  const GREEN = ['#12261a','#183524','#20472f','#2b5b3c','#39714c','#4c8760','#659c78'];   // doryIsoRig.js dory-buff trim
  const WHITE = ['#5f6a6e','#808c8e','#a4afae','#c3ccc7','#dde3dc','#eeefe8','#f7f7f1'];   // doryIsoRig.js harbour-white paint
  const RED   = ['#3e1610','#5a2218','#7a3022','#96402c','#a8452f','#bd5d45','#d07c63'];   // doryIsoRig.js harbour-white trim
  const GREY  = ['#33393f','#444c53','#586169','#6d777f','#848e95','#9ca5aa','#b5bcbf'];   // doryIsoRig.js squall-grey paint
  const BLACK = ['#0b0c0e','#121417','#1a1d21','#24282d','#2f353b','#3d444b','#4f575e'];   // doryIsoRig.js tar-black paint
  const OCHRE = ['#5c4a1e','#7a6228','#987c34','#b59644','#cdae5a','#dec274','#ead492'];   // doryIsoRig.js tar-black trim
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];   // sloopIsoRig.js MOTO: rubber, foam, dark fittings
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];             // sloopIsoRig.js STEEL: the rudder blade
  const BLUE  = ['#16242e','#1e3a4c','#1e3a4c','#2f6079','#2f6079','#4a8aa6','#4a8aa6'];   // the master palette's sea ramp, its four darker tones in order
  const ALL_RAMPS = [WOOD, IRON, PINE, OAK, ROPE, BUFF, GREEN, WHITE, RED, GREY, BLACK, OCHRE, MOTO, STEEL, BLUE];
  let _pool = null; const pool = () => _pool || (_pool = wPool(ALL_RAMPS));

  /* one hull from its description D:
       id, label, L, loft, DWL, cockpitZ, PAINTS, defaultScheme, mats(P) -> MATS, wearSpec(schemeId),
       build(B) (static faces, once), dynamic(B, state) (the parts that move), marks(B) (wear marks, once),
       SECTIONS { sec: [level, role] }, states, parts(), levels(), walk() */
  function makeHull(D) {
    const PAINT_BY = {}; D.PAINTS.forEach((p) => { PAINT_BY[p.id] = p; });
    const _mc = {}, _wc = {};
    function matsFor(id) {
      let wear = null;
      if (id && typeof id === 'object') { if (id.wear != null && id.wear !== false) wear = id.wear === true ? {} : id.wear;
        id = id.scheme != null ? id.scheme : id.paint; }
      const key = PAINT_BY[id] ? id : D.defaultScheme;
      if (wear) { const ck = key + '|' + wearKey(wear); if (_wc[ck]) return _wc[ck];
        const T = tableOf(wearTable(matsFor(key).MATS, wear, D.wearSpec(key), pool())); T.scheme = key; T.wear = wearKey(wear); return (_wc[ck] = T); }
      if (_mc[key]) return _mc[key];
      const T = tableOf(D.mats(PAINT_BY[key])); T.scheme = key; return (_mc[key] = T);
    }
    const SB = Builder(); D.build(SB); const F = SB.out;
    const WB = Builder(); D.marks(WB); const WF = WB.out;
    const stateOf = (o) => { o = (o && typeof o === 'object') ? o : {}; return Object.assign({}, o, { wear: o.wear != null && o.wear !== false }); };
    function tagged(f) { const t = D.SECTIONS[f.sec]; if (!t) throw new Error(RIG_FILE + ': no section ' + f.sec);
      const o = { v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, lv: LV[t[0]], ro: RO[t[1]], it: false }; if (f.tag != null) o.tag = f.tag; return o; }
    function dyn(s) { const B = Builder(); D.dynamic(B, s); return B.out; }
    function faceList(state, tower) { const s = stateOf(state), out = F.map(tagged);
      for (const f of dyn(s)) out.push(tagged(f));
      if (s.wear) for (const f of WF) out.push(tagged(f));           // the wear marks, last
      return out; }
    function partFaces(id, state) { const p = D.partTags[id]; if (p == null) return [];
      return dyn(Object.assign(stateOf(state), { paddle: true })).filter((f) => f.tag === p).map(tagged); }
    const interiorFaces = () => [], doorFaces = (t) => [];
    const fitCheck = (tol) => ({ tol: tol == null ? 0.01 : tol, faces: 0, outside: 0, worst: 0, note: 'an open boat: no room faces to check' });
    const CUTAWAY = { ghost: { deck: [] }, gate: { deck: [] }, shows: { deck: null },
      note: 'gate lists are complete lift sets in ghost’s vocabulary (whole levels, or level:role). deck lifts nothing: an open boat with nothing over her.' };
    function geometry() {
      return { schema: 'hidden-harbours/hull-geometry@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: D.id, units: 'metres', frame: FRAME,
        ids: Object.assign({}, LV), roles: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice(), dwlZ: D.DWL,
        levels: D.levels(), cutaway: JSON.parse(JSON.stringify(CUTAWAY)), parts: D.parts(), states: Object.assign({}, D.states) };
    }
    const poseOf = (opts) => { const rk = opts.rock ? rockMotion(opts.frame || 0) : { roll: 0, pitch: 0, heave: 0 };
      return Object.assign({}, opts, { roll: (opts.roll || 0) + rk.roll, pitch: (opts.pitch || 0) + rk.pitch, heave: (opts.heave || 0) + rk.heave }); };
    function render(dir, opts) { opts = (typeof opts === 'number') ? { elev: opts } : (opts || {});
      const FL = opts.dropMat ? faceList(opts).filter((f) => f.mat !== opts.dropMat) : faceList(opts);   // dropMat: a proof option, the picture without one paint's faces
      return _toRGBA(_paint(FL, Object.assign(poseOf(opts), { dir }), matsFor(opts), CELL), CELL); }
    function renderCut(dir, key, opts) { opts = (typeof opts === 'number') ? { elev: opts } : (opts || {});
      if (!Object.prototype.hasOwnProperty.call(CUTAWAY.gate, key)) throw new Error('renderCut: no cut key ' + key);
      const lifted = liftSet(CUTAWAY.gate[key]);
      return _toRGBA(_paint(faceList(opts).filter((f) => !lifted(f)), Object.assign(poseOf(opts), { dir }), matsFor(opts), CELL), CELL); }
    const H = { W: CELL.W, H: CELL.H, PX, DIRS: 8, pivot: { x: CELL.cx, y: CELL.cy }, defaultElev: DEFAULT_ELEV, KEYLINE_DEFAULT, order: ORDER.slice(),
      id: D.id, label: D.label, kind: 'open', LV, RO, GHOST_ROLES, ROCK, rock: rockMotion,
      PAINTS: D.PAINTS, matsFor, schemeIds: D.PAINTS.map((p) => p.id), defaultScheme: D.defaultScheme,
      WEAR: wearModel(matsFor(D.defaultScheme).MATS, D.wearSpec(D.defaultScheme)), wearFaces: () => WF.map(tagged),
      wearMats: (id, wear) => matsFor({ scheme: id, wear: wear || {} }),
      faceList, partFaces, interiorFaces, doorFaces, geometry, walk: D.walk, fitCheck, render, renderCut,
      DWL: D.DWL, cockpitZ: D.cockpitZ, loa: D.L, GAIN, BIAS, LN, BAYER, loft: D.loft, hydro: D.loft.hydro, paddlePose: D.paddlePose, PADDLE: D.PADDLE,
      cell: { W: CELL.W, H: CELL.H, pivot: { x: CELL.cx, y: CELL.cy }, PX, defaultElev: DEFAULT_ELEV } };
    return H;
  }
  // a paddle's faces. A square shaft (half side 0.018 m: the fleet's pixel and a little) and flat blades in two
  // windings. P: { a, b: the shaft's ends, blades: [{ at: its outer end, dir: unit, along the shaft toward the tip,
  // w: unit, across the blade, len, half }], grip: a T-grip's centre and its axis, or null }
  function paddleFaces(B, P) {
    B.bar(P.a, P.b, 0.018, 'shaft', 0.2, 0.01);
    for (const bl of P.blades) { const tip = bl.at, root0 = v_sub(tip, v_mul(bl.dir, bl.len)), sh = v_sub(tip, v_mul(bl.dir, bl.len * 0.3));
      const n = v_norm(v_cross(bl.dir, bl.w)), e = (p, k) => v_add(p, v_mul(bl.w, k));
      // throat, shoulders, a squared tip: six corners, convex
      B.plate([e(root0, -0.03), e(sh, -bl.half), e(tip, -bl.half * 0.8), e(tip, bl.half * 0.8), e(sh, bl.half), e(root0, 0.03)], 'blade', 0.3, 0.012, n, -0.3); }
    if (P.grip) B.bar(v_sub(P.grip.at, v_mul(P.grip.axis, 0.06)), v_add(P.grip.at, v_mul(P.grip.axis, 0.06)), 0.022, 'shaft', 0.3, 0.012);
  }
  // a walk strip down the centreline, row by row, as the dory cuts hers: fits(x, y) is the hull's own rule
  function centreStrip(fits, yStart, laneHalf, END, ROW) {
    const mm = (v) => Math.round(v * 1000);
    const half = (y) => { let h = 0; while (h < 1000 && fits((h + 1) / 1000, y)) h++; return fits(0, y) ? h / 1000 : 0; };
    let ya = mm(yStart), yb = ya; while (ya > -4000 && half((ya - 1) / 1000) >= END) ya--; while (yb < 4000 && half((yb + 1) / 1000) >= END) yb++;
    const n = Math.max(1, Math.ceil((yb - ya) / 1000 / ROW)), rows = [];
    for (let i = 0; i <= n; i++) { const y = (ya + (yb - ya) * i / n) / 1000, yq = q3(y); rows.push([Math.max(END, Math.min(laneHalf, Math.floor((half(yq) - 0.002) * 1000 + 1e-6) / 1000)), yq]); }
    const poly = rows.map((r) => [r[0], r[1]]).concat(rows.slice().reverse().map((r) => [-r[0], r[1]]));
    for (let i = 0; i < poly.length; i++) { const p = poly[i], q = poly[(i + 1) % poly.length], m = Math.max(1, Math.ceil(Math.hypot(q[0] - p[0], q[1] - p[1]) / 0.002));
      for (let k = 0; k <= m; k++) { const x = p[0] + (q[0] - p[0]) * k / m, y = p[1] + (q[1] - p[1]) * k / m;
        if (!fits(x, y)) throw new Error(RIG_FILE + ': walk: the strip leaves the floor at ' + q3(x) + ', ' + q3(y)); } }
    return { poly, rows, widest: Math.max.apply(null, rows.map((r) => r[0])) };
  }
  const walkBase = (D, o) => Object.assign({ schema: 'hidden-harbours/hull-walk@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: D.id, label: D.label, kind: 'open',
    units: 'metres', frame: FRAME, loa_m: q3(D.L), beam_m: q3(2 * Math.max.apply(null, D.loft.T.map((t) => t[0]))), DWL: D.DWL, cockpitZ: D.cockpitZ,
    cell: { W: CELL.W, H: CELL.H, pivot: { x: CELL.cx, y: CELL.cy }, pxPerM: PX, defaultElev: DEFAULT_ELEV, order: ORDER.slice() },
    tags: { lv: Object.assign({}, LV), ro: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice() } }, o);
  const TAG_PADDLE = 6, TAG_RUDDER = 7;

  // ==================================================================================================
  // THE SEA KAYAK
  // ==================================================================================================
  const KAYAK = (function () {
    const L = 5.2, TH = 0.012;
    // stern (0) -> bow (8): [sheer half, chine half, depth, keel z, chine rise]. 0.55 m of beam just abaft amidships,
    // a shallow vee, a little rocker, the bow swept up to 0.40 m and the stern to 0.31
    const X = Loft([
      [0.015, 0.008, 0.21, 0.10, 0.10],
      [0.150, 0.105, 0.21, 0.03, 0.08],
      [0.225, 0.170, 0.22, 0.01, 0.075],
      [0.265, 0.205, 0.23, 0.00, 0.07],
      [0.275, 0.215, 0.25, 0.00, 0.07],
      [0.262, 0.200, 0.265, 0.00, 0.07],
      [0.215, 0.155, 0.27, 0.015, 0.075],
      [0.135, 0.085, 0.27, 0.05, 0.085],
      [0.015, 0.008, 0.25, 0.15, 0.10],
    ], L, TH, 0.45);
    // she floats 0.125 m deep with 115 kg aboard (the boat 25, a paddler 80, gear 10): hydro(DWL) gives that weight
    const DWL = 0.125, SOLE = 0.04, COCKPIT_Z = SOLE;
    X.DWL = DWL;
    const CROWN = [[0, 0.02], [0.35, 0.03], [0.45, 0.05], [0.58, 0.075], [0.80, 0.06], [1, 0.03]];   // the deck's peak over the sheer
    const deckZ = (u, x) => { const st = X.station(u); return st.kz + st.dep + interp(CROWN, u) * (1 - Math.min(1, Math.abs(x) / Math.max(0.004, st.ws))); };
    const dz = (x, y) => deckZ(X.uOf(y), x);
    // the cockpit: an oval hole 0.80 x 0.40 m, its coaming 0.045 m wide and 0.035 m proud
    const CK = { yc: -0.10, a: 0.20, b: 0.40, rimW: 0.045, rimH: 0.035 };
    const xin = (y) => { const k = (y - CK.yc) / CK.b; return Math.abs(k) >= 1 ? 0 : CK.a * Math.sqrt(1 - k * k); };
    const xout = (y) => { const k = (y - CK.yc) / (CK.b + CK.rimW); return Math.abs(k) >= 1 ? 0 : (CK.a + CK.rimW) * Math.sqrt(1 - k * k); };
    const WELL = { y0: -0.60, y1: 0.85 };                 // the bulkheads either end of the cockpit's room
    const SEAT = { y0: -0.40, y1: -0.06, half: 0.15, z: 0.10, backY: -0.42, backHalf: 0.10, backTop: 0.30 };
    const HATCHES = [{ id: 'bow_hatch', x: 0, y: 1.55, rx: 0.12, ry: 0.12 }, { id: 'day_hatch', x: 0.085, y: -0.92, rx: 0.095, ry: 0.095 }, { id: 'stern_hatch', x: 0, y: -1.52, rx: 0.14, ry: 0.20 }];
    const STRAPS = [0.52, 0.80, -0.66];                    // deck straps: two before the cockpit, one abaft it
    const RUDDER = { pivot: [0, -L / 2 + 0.05, 0], len: 0.45, chord: 0.12, maxDeg: 30 };
    RUDDER.pivot[2] = deckZ(0.01, 0) + 0.04;
    const PADDLE = { length: 2.20, blade: 0.46, bladeHalf: 0.075, gripsFromCentre: 0.36, centre: [0, 0.22, 0.60], yawDeg: 20, tiltDeg: 38,
      stow: { a: [0, 0.40, 0], b: [0, 2.60, 0] } };
    PADDLE.stow.a[2] = dz(0, 0.40) + 0.035; PADDLE.stow.b[2] = dz(0, 2.60) + 0.035;
    // the paddle in hand at phase t: the shaft turns about its centre, before the paddler's chest. From t 0 the
    // starboard blade is forward at the catch, goes under and sweeps aft to t 0.5; then the port blade does the same
    function paddlePose(t) { const a = 2 * Math.PI * ((((t || 0) % 1) + 1) % 1), yaw = PADDLE.yawDeg * DEG * Math.cos(a), tilt = PADDLE.tiltDeg * DEG * Math.sin(a);
      const d = [Math.cos(tilt) * Math.cos(yaw), Math.cos(tilt) * Math.sin(yaw), -Math.sin(tilt)], C = PADDLE.centre, h = PADDLE.length / 2;
      return { centre: C, dir: d, a: v_sub(C, v_mul(d, h)), b: v_add(C, v_mul(d, h)), grips: [v_sub(C, v_mul(d, PADDLE.gripsFromCentre)), v_add(C, v_mul(d, PADDLE.gripsFromCentre))] }; }
    function paddleOf(s) { let a, b, w;
      if (s.stroke != null && s.stroke !== false) { const p = paddlePose(+s.stroke); a = p.a; b = p.b; w = v_norm(v_cross(p.dir, [0, 1, 0])); }
      else { a = PADDLE.stow.a; b = PADDLE.stow.b; w = [1, 0, 0]; }
      const d = v_norm(v_sub(b, a));
      return { a, b, grip: null, blades: [{ at: b, dir: d, w, len: PADDLE.blade, half: PADDLE.bladeHalf }, { at: a, dir: v_mul(d, -1), w, len: PADDLE.blade, half: PADDLE.bladeHalf }] }; }

    const NSEG = 20, US = (function () { const ck = []; for (let k = 0; k <= 14; k++) ck.push(X.uOf(CK.yc - (CK.b + CK.rimW) + 2 * (CK.b + CK.rimW) * k / 14));
      ck.push(X.uOf(CK.yc - CK.b), X.uOf(CK.yc + CK.b));
      const all = ck.slice(); for (let i = 0; i <= NSEG; i++) { const u = i / NSEG; if (!ck.some((c) => Math.abs(c - u) < 0.006)) all.push(u); }
      return all.sort((p, q) => p - q).filter((u, i, A) => i === 0 || u - A[i - 1] > 1e-6); })();
    const DECK = {};   // the deck's faces by side and segment, for the wear marks
    function build(B) {
      const yOf = (u) => X.station(u).y;
      for (const side of [-1, 1]) for (let i = 0; i + 1 < US.length; i++) { const u0 = US[i], u1 = US[i + 1], y0 = yOf(u0), y1 = yOf(u1);
        B.sec = 'shell';
        B.face([X.skin(side, u0, 0), X.skin(side, u1, 0), X.skin(side, u1, X.FC), X.skin(side, u0, X.FC)], 'hull', -0.9, 0, [side * 0.3, 0, -1]);
        B.face([X.skin(side, u0, X.FC), X.skin(side, u1, X.FC), X.skin(side, u1, 1), X.skin(side, u0, 1)], 'hull', 0, 0, [side, 0, -0.2]);
        B.sec = 'deck';
        const i0 = xin(y0), i1 = xin(y1);
        DECK[side + ':' + i] = B.face([X.skin(side, u0, 1), X.skin(side, u1, 1), [side * i1, y1, deckZ(u1, i1)], [side * i0, y0, deckZ(u0, i0)]], 'deck', 0, 0, [0, 0, 1]);
        // the coaming: its top, its outer wall and its inner wall down to the deck
        const o0 = xout(y0), o1 = xout(y1);
        if (o0 > 0 || o1 > 0) { B.sec = 'coaming';
          const r0 = deckZ(u0, i0) + CK.rimH, r1 = deckZ(u1, i1) + CK.rimH, mid = [side * (o0 + o1) / 2, (y0 + y1) / 2 - CK.yc, 0], out = v_norm([mid[0], mid[1] * 0.5, 0.15]);
          B.face([[side * i0, y0, r0], [side * o0, y0, r0], [side * o1, y1, r1], [side * i1, y1, r1]], 'rim', 0.3, 0.004, [0, 0, 1]);
          B.face([[side * o0, y0, r0], [side * o1, y1, r1], [side * o1, y1, r1 - CK.rimH - 0.02], [side * o0, y0, r0 - CK.rimH - 0.02]], 'rim', -0.5, 0.004, out);
          if (i0 > 0 || i1 > 0) B.face([[side * i0, y0, r0], [side * i1, y1, r1], [side * i1, y1, r1 - CK.rimH - 0.03], [side * i0, y0, r0 - CK.rimH - 0.03]], 'rim', -1.2, 0.004, [-out[0], -out[1], 0.15]); }
        // the cockpit's room: the inner skin between the two bulkheads
        if (y1 > WELL.y0 - 1e-6 && y0 < WELL.y1 + 1e-6) { B.sec = 'well';
          B.face([X.skin(side, u0, 0, 1), X.skin(side, u1, 0, 1), X.skin(side, u1, X.FC, 1), X.skin(side, u0, X.FC, 1)], 'inner', -1.3, 0, [-side * 0.3, 0, 1]);
          B.face([X.skin(side, u0, X.FC, 1), X.skin(side, u1, X.FC, 1), X.skin(side, u1, 1, 1), X.skin(side, u0, 1, 1)], 'inner', -1.6, 0, [-side, 0, 0.2]); } }
      // the stems: the two skins close on a narrow face at each end
      B.sec = 'shell';
      for (const [u, ny] of [[0, -1], [1, 1]]) { B.face([X.skin(-1, u, X.FC), X.skin(1, u, X.FC), X.skin(1, u, 1), X.skin(-1, u, 1)], 'hull', -0.2, 0, [0, ny, 0]);
        B.face([X.skin(-1, u, 0), X.skin(1, u, X.FC), X.skin(-1, u, X.FC)], 'hull', -0.6, 0, [0, ny, -0.5]); }
      // the bulkheads, the sole, the seat and its back band
      B.sec = 'well';
      for (const [y, ny] of [[WELL.y0, 1], [WELL.y1, -1]]) { const u = X.uOf(y);
        B.face([X.skin(-1, u, 0, 1), X.skin(1, u, X.FC, 1), X.skin(1, u, 1, 1), [0, y, deckZ(u, 0) - 0.01], X.skin(-1, u, 1, 1), X.skin(-1, u, X.FC, 1)], 'inner', -1.4, 0, [0, ny, 0]); }
      B.sec = 'sole';
      { const N = 6; for (let k = 0; k < N; k++) { const ya = lerp(WELL.y0 + 0.02, WELL.y1 - 0.02, k / N), yb = lerp(WELL.y0 + 0.02, WELL.y1 - 0.02, (k + 1) / N);
          const ha = X.halfAtZ(X.uOf(ya), SOLE, 1) - 0.004, hb = X.halfAtZ(X.uOf(yb), SOLE, 1) - 0.004;
          SOLEF.push(B.face([[-ha, ya, SOLE], [ha, ya, SOLE], [hb, yb, SOLE], [-hb, yb, SOLE]], 'sole', -1.0, 0.004, [0, 0, 1])); } }
      B.sec = 'seat';
      B.face([[-SEAT.half, SEAT.y0, SEAT.z], [SEAT.half, SEAT.y0, SEAT.z], [SEAT.half, SEAT.y1, SEAT.z], [-SEAT.half, SEAT.y1, SEAT.z]], 'foam', -0.4, 0.008, [0, 0, 1]);
      B.face([[-SEAT.half, SEAT.y1, SEAT.z], [SEAT.half, SEAT.y1, SEAT.z], [SEAT.half, SEAT.y1, SEAT.z - 0.04], [-SEAT.half, SEAT.y1, SEAT.z - 0.04]], 'foam', -1.2, 0.008, [0, 1, 0]);
      B.box([0, SEAT.backY, (SEAT.z + SEAT.backTop) / 2], [SEAT.backHalf, 0.025, (SEAT.backTop - SEAT.z) / 2], 'foam', -0.2, 0.008);
      // hatches: a rubber lid a little proud of the deck, with its skirt
      B.sec = 'hatch';
      for (const h of HATCHES) { const zt = dz(h.x, h.y) + 0.022, N = 10, top = [];
        for (let k = 0; k < N; k++) { const t = 2 * Math.PI * (k + 0.5) / N; top.push([h.x + h.rx * Math.cos(t), h.y + h.ry * Math.sin(t), zt]); }
        B.face(top, 'rubber', 0.2, 0.02, [0, 0, 1]);
        for (let k = 0; k < N; k++) { const p = top[k], q = top[(k + 1) % N]; B.face([p, q, [q[0], q[1], zt - 0.05], [p[0], p[1], zt - 0.05]], 'rubber', -0.6, 0.02, [(p[0] + q[0]) / 2 - h.x, (p[1] + q[1]) / 2 - h.y, 0]); } }
      // deck straps: bands of shock cord across the deck, 0.06 m wide so they hold a pixel at every heading
      B.sec = 'strap';
      for (const y of STRAPS) for (const side of [-1, 1]) { const w = X.station(X.uOf(y)).ws - 0.02, xs = [0.0, w * 0.5, w];
        for (let k = 0; k + 1 < xs.length; k++) { const xa = side * xs[k], xb = side * xs[k + 1];
          B.face([[xa, y - 0.03, dz(xa, y - 0.03) + 0.008], [xb, y - 0.03, dz(xb, y - 0.03) + 0.008], [xb, y + 0.03, dz(xb, y + 0.03) + 0.008], [xa, y + 0.03, dz(xa, y + 0.03) + 0.008]], 'line', 0.2, 0.015, [0, 0, 1]); } }
      // carry toggles at the stem and the stern
      B.sec = 'toggle';
      B.box([0, L / 2 - 0.16, dz(0, L / 2 - 0.16) + 0.02], [0.035, 0.05, 0.022], 'rim', 0, 0.01);
      B.box([0, -L / 2 + 0.30, dz(0, -L / 2 + 0.30) + 0.02], [0.035, 0.05, 0.022], 'rim', 0, 0.01);
    }
    const SOLEF = [];
    function dynamic(B, s) {
      // the rudder: a head on the stern, a blade that hangs under it, steers 30 degrees a side, and flips up over
      // the stern to lie along the aft deck
      B.sec = 'rudder'; B.tag = TAG_RUDDER;
      { const P = RUDDER.pivot, up = clamp01(s.rudderUp == null ? 0 : +s.rudderUp), steer = Math.max(-1, Math.min(1, s.rudder == null ? 0 : +s.rudder)) * RUDDER.maxDeg * DEG * (1 - up);
        const al = (-100 - 268 * up) * DEG, d0 = [0, Math.cos(al), Math.sin(al)], c0 = [0, -Math.sin(al), Math.cos(al)];
        const rz = (p) => [p[0] * Math.cos(steer) - p[1] * Math.sin(steer), p[0] * Math.sin(steer) + p[1] * Math.cos(steer), p[2]];
        const d = rz(d0), c = rz(c0), x = rz([1, 0, 0]);
        B.box(v_add(P, v_mul(d, RUDDER.len / 2)), [0.016, RUDDER.len / 2, RUDDER.chord / 2], 'blade_r', 0, 0.01, x, d, c);
        B.box([P[0], P[1], P[2] - 0.01], [0.03, 0.045, 0.035], 'rim', 0.2, 0.012); }
      B.tag = null;
      if (s.paddle !== false) { B.sec = 'paddle'; B.tag = TAG_PADDLE; paddleFaces(B, paddleOf(s)); B.tag = null; }
    }
    // wear: the finish dulls and chalks on the deck and the hull; scuffs where the paddle, the spray deck and boots
    // rub the deck; dried salt on the foredeck; muck on the cockpit sole. Each mark takes one deck face whole
    // (0.2 m and more a side: six pixels), so none is a speck.
    function marks(B) { const up = [0, 0, 1], sq = [[0.08, 0.1], [0.92, 0.1], [0.92, 0.9], [0.08, 0.9]];
      const seg = (y) => { for (let i = 0; i + 1 < US.length; i++) if (X.station(US[i]).y <= y && X.station(US[i + 1]).y > y) return i; return 0; };
      const put = (side, y, mat) => { const f = DECK[side + ':' + seg(y)]; if (!f) return; const m = wMark({ v: f.v, b: f.b, db: f.db }, sq, mat, up, 'bias'); m.sec = 'deck'; B.out.push(m); };
      put(1, 0.62, 'scuff'); put(-1, 0.40, 'scuff'); put(1, -0.75, 'scuff'); put(-1, 1.20, 'scuff');
      put(-1, 0.90, 'salt'); put(1, 1.25, 'salt'); put(1, 1.80, 'salt'); put(-1, -1.15, 'salt');
      for (const k of [1, 3]) { const f = SOLEF[k]; if (!f) continue; const m = wMark({ v: f.v, b: f.b, db: f.db }, [[0, 0], [1, 0], [1, 1], [0, 1]], 'muck', up, 'bias'); m.sec = 'sole'; B.out.push(m); }
    }
    const PAINTS = [
      { id: 'lobster-red', label: 'LOBSTER RED', note: 'A red deck over a white hull, white blades.', deck: RED, hull: WHITE, blade: WHITE },
      { id: 'oilskin-yellow', label: 'OILSKIN YELLOW', note: 'A yellow deck over a white hull, black blades.', deck: OCHRE, hull: WHITE, blade: BLACK },
      { id: 'sea-glass', label: 'SEA GLASS', note: 'A green deck over a white hull, white blades.', deck: GREEN, hull: WHITE, blade: WHITE },
      { id: 'atlantic-blue', label: 'ATLANTIC BLUE', note: 'A sea-blue deck over a white hull, yellow blades.', deck: BLUE, hull: WHITE, blade: OCHRE },
      { id: 'harbour-white', label: 'HARBOUR WHITE', note: 'White all over, red blades: the outfitter’s rental boat.', deck: WHITE, hull: WHITE, blade: RED },
      { id: 'squall-grey', label: 'SQUALL GREY', note: 'A grey deck over a black hull, yellow blades.', deck: GREY, hull: BLACK, blade: OCHRE },
    ];
    const mats = (P) => ({ hull: { ramp: P.hull, off: 0, dith: 0 }, deck: { ramp: P.deck, off: 0, dith: 0 }, inner: { ramp: P.hull, off: -3, dith: 0 }, sole: { ramp: MOTO, off: 0, dith: 0 },
      rim: { ramp: MOTO, off: -2, dith: 0 }, rubber: { ramp: MOTO, off: -1, dith: 0 }, foam: { ramp: MOTO, off: 2, dith: 0 }, line: { ramp: ROPE, off: -1, dith: 0 },
      shaft: { ramp: MOTO, off: -1, dith: 0 }, blade: { ramp: P.blade, off: 0, dith: 0 }, blade_r: { ramp: STEEL, off: -1, dith: 0 } });
    const MARKS = [
      { mat: 'scuff', track: 'paint', from: 1, over: 'deck', note: 'scuffs on the deck: before the cockpit where the paddle shaft and the spray deck rub, abaft it where she is climbed aboard, forward where gear is strapped down',
        stain: (s, O) => wScuff(O.deck.ramp, pool(), s, false) },
      { mat: 'salt', track: 'grime', from: 1, over: 'deck', note: 'dried salt on the deck, where spray dries between trips',
        stain: (s, O) => wTint(O.deck.ramp, pool(), 'salt', WEAR_RULE.film.salt[s - 1]) },
      { mat: 'muck', track: 'grime', from: 2, over: 'sole', note: 'sand and muck on the cockpit sole, off her paddler’s boots',
        stain: (s, O) => wTint(O.sole.ramp, pool(), 'muck', WEAR_RULE.film.muck[s - 1]) },
    ];
    const wearSpec = () => ({ own: { hull: ['finish', 'paint'], deck: ['finish', 'paint'] }, marks: MARKS });
    const SECTIONS = { shell: ['hull', 'shell'], deck: ['hull', 'shell'], coaming: ['hull', 'trim'], well: ['hull', 'lining'], sole: ['main_deck', 'floor'], seat: ['main_deck', 'fit'],
      hatch: ['hull', 'fit'], strap: ['hull', 'fit'], toggle: ['hull', 'fit'], rudder: ['hull', 'part'], paddle: ['rigging', 'rig'] };
    const D = { id: 'sea_kayak', label: 'SEA KAYAK', L, loft: X, DWL, cockpitZ: COCKPIT_Z, PAINTS, defaultScheme: 'lobster-red', mats, wearSpec, build, dynamic, marks, SECTIONS,
      partTags: { paddle: TAG_PADDLE, rudder: TAG_RUDDER }, paddlePose, PADDLE,
      states: { paddle: 'true|false: the paddle aboard (false drops its group, tag ' + TAG_PADDLE + ')',
        stroke: '0..1: given, the paddle is in hand at this phase of the stroke (0 the starboard catch, 0.5 the port catch); absent, it lies stowed on the foredeck under the straps',
        rudder: '-1..1: the rudder blade, ' + RUDDER.maxDeg + ' degrees a side (-1 port)', rudderUp: '0..1: the blade flipped up over the stern onto the aft deck' },
      levels: () => [{ id: 'main_deck', deck: 'cockpit_sole', sole: COCKPIT_Z, ceil: null, kind: 'open', soleZ: COCKPIT_Z, ceilingZ: null,
        ceiling: { kind: 'open', lid: null, note: 'the cockpit is open to the sky (a spray deck is not drawn)' } }],
      parts: () => { const arc = []; for (let k = 0; k < 8; k++) { const p = paddlePose(k / 8); arc.push({ t: k / 8, centre: v3(p.centre), dir: v3(p.dir), grips: p.grips.map(v3), blades: [v3(p.a), v3(p.b)] }); }
        return [
          { id: 'paddle', group: 'tag', tag: TAG_PADDLE, state: 'paddle', lv: 'rigging', ro: 'rig', kind: 'double-bladed', length: PADDLE.length, blade: PADDLE.blade, bladeWidth: q3(2 * PADDLE.bladeHalf),
            gripsFromCentre: PADDLE.gripsFromCentre, stowed: { a: v3(PADDLE.stow.a), b: v3(PADDLE.stow.b) }, strokeArc: arc,
            note: 'partFaces(\'paddle\', { stroke }) gives it alone. The stroke arc is the shaft turning about its centre before the paddler’s chest: yaw ' + PADDLE.yawDeg + ' and tilt ' + PADDLE.tiltDeg +
              ' degrees either way, a quarter cycle apart. grips are the two hands, ' + PADDLE.gripsFromCentre + ' m either side of the centre. No clip holds it yet and no propulsion uses it.' },
          { id: 'rudder', group: 'tag', tag: TAG_RUDDER, state: 'rudder', lv: 'hull', ro: 'part', pivot: v3(RUDDER.pivot), axis: [0, 0, 1], maxDeg: RUDDER.maxDeg, length: RUDDER.len, chord: RUDDER.chord,
            note: 'the blade steers about the vertical through its pivot (state rudder) and flips up about the athwartships axis through it (state rudderUp)' },
        ]; },
      walk: null };
    // the walk. A figure does not walk a kayak: he steps into the cockpit and sits. The one area is where his feet
    // stand while he does: the sole between the seat and the forward end of the opening, his centre within 0.02 m of
    // the centreline. It is cut by the feet (a boot's half width, 0.06 m, inside the opening), not by the walker's disc:
    // his body is above the deck there, and the deck is 0.55 m wide.
    const FOOT = 0.06;
    const fits = (x, y) => y >= SEAT.y1 + 0.10 && y <= CK.yc + CK.b - 0.06 && Math.abs(x) + FOOT <= Math.min(xin(y), X.halfAtZ(X.uOf(y), SOLE, 1));
    D.walk = function () {
      const strip = centreStrip(fits, 0.12, 0.02, 0.01, 0.06), cockpit = { id: 'cockpit', cut: 'deck', z: COCKPIT_Z, poly: strip.poly, holes: [],
        note: 'the cockpit sole before the seat: where a figure’s feet stand as he steps in and sits. ' + q3(strip.rows[strip.rows.length - 1][1] - strip.rows[0][1]) + ' m long, ' + q3(2 * strip.widest) +
          ' m of centre room. Cut by his feet (a boot’s half width, ' + FOOT + ' m, inside the opening and on the sole), not by the walker’s disc: his body is above the deck there.' };
      const seat = [0, (SEAT.y0 + SEAT.y1) / 2, SEAT.z], stand = [0, 0.12, COCKPIT_Z], P0 = paddlePose(0);
      const bowT = [0, L / 2 - 0.16, dz(0, L / 2 - 0.16) + 0.045], sternT = [0, -L / 2 + 0.30, dz(0, -L / 2 + 0.30) + 0.045];
      const deckMid = q3(deckZ(0.5, 0));
      return walkBase(D, {
        walk: { radius: WALK.radius, stepTol: WALK.stepTol, rule: RULE, spawn: { x: 0, y: 0.12, area: 'cockpit' }, areas: [cockpit] },
        house: null,
        anchors: { helm: xyz(seat), pilot: xyz(stand), seats: [Object.assign({ id: 'cockpit_seat' }, xyz(seat))],
          paddle: { kind: 'double-bladed', length: PADDLE.length, stowed: { a: xyz(PADDLE.stow.a), b: xyz(PADDLE.stow.b) }, centre: xyz(P0.centre), grips: P0.grips.map(xyz),
            note: 'the stroke arc, phase by phase, is geometry().parts[paddle].strokeArc' },
          rudder: xyz(RUDDER.pivot), hatches: HATCHES.map((h) => Object.assign({ id: h.id }, xyz([h.x, h.y, dz(h.x, h.y) + 0.022]))),
          painter: xyz(bowT), sternEye: xyz(sternT), rodRest: xyz([0.20, 0.52, dz(0.20, 0.52) + 0.01]) },
        interact: [
          { id: 'helm', action: 'enter_helm', label: 'Paddle', prompt: 'Take the paddle', at: xyz(seat), reach: { x: 0, y: 0.12, z: COCKPIT_Z }, area: 'cockpit', seat: xyz(seat), stand: xyz(stand),
            waitsOn: ['sit', 'paddle'], note: 'she is steered and driven from her one seat. Sitting waits on sit; the paddle in hand waits on a paddle clip and on a paddling propulsion the game does not have.' },
          { id: 'rudder_lift', action: 'toggle_part', label: 'Rudder', prompt: 'Lift the rudder', at: xyz(RUDDER.pivot), reach: { x: 0, y: 0.12, z: COCKPIT_Z }, area: 'cockpit', state: 'rudderUp',
            note: 'the rudder is lifted and dropped by its haul line from the cockpit' },
          { id: 'day_hatch', action: 'open_locker', label: 'Day hatch', prompt: 'Open the day hatch', at: xyz([HATCHES[1].x, HATCHES[1].y, dz(HATCHES[1].x, HATCHES[1].y)]), reach: { x: 0, y: 0.12, z: COCKPIT_Z }, area: 'cockpit',
            waitsOn: ['sit'], note: 'the small hatch abaft the seat, reached from it: her lunch and her tackle' },
        ],
        cleats: [
          { id: 'bow_1', type: 'eye', pos: [q4(bowT[0]), q4(bowT[1]), q4(bowT[2])], note: 'the bow carry toggle’s eye: her painter is made fast here' },
          { id: 'stern_1', type: 'eye', pos: [q4(sternT[0]), q4(sternT[1]), q4(sternT[2])], note: 'the stern carry toggle’s eye' },
        ],
        washboards: [],
        _excluded: [
          { id: 'deck', of: 'area', z: deckMid, reason: 'the closed deck, ' + q3(2 * 0.275) + ' m wide at its widest and peaked: nobody stands on it. She is boarded from a beach or a float, one foot into the cockpit.' },
          { id: 'cockpit_seat', of: 'seat', at: xyz(seat), reason: 'the one seat, ' + q3(SEAT.z - COCKPIT_Z) + ' m over the sole, legs forward under the deck: the paddler’s place (anchors.helm). Sitting waits on sit, the stroke on paddle.', waitsOn: ['sit', 'paddle'] },
          { id: 'from_the_water', of: 'area', z: q3(deckZ(0.42, 0)), reason: 'she has no ladder: a swimmer comes back aboard over the aft deck, ' + q3(deckZ(0.42, 0) - DWL) + ' m above the water (ladderOn).', waitsOn: ['ladderOn'] },
          { id: 'washboards', of: 'washboards', reason: 'a decked kayak: no side deck to work along.' },
          { id: 'deck_straps', of: 'cleat', reason: 'the deck straps hold a chart, a pump and the spare paddle, not a mooring line. She lies to her bow toggle (bow_1).' },
          { id: 'nav_lamps', of: 'note', reason: 'she carries no fixed lamps: a hand torch after dark, which the game’s light draws, not this rig.' },
          { id: 'paddling', of: 'note', reason: 'the game has no paddle propulsion. The paddle is a part group (tag ' + TAG_PADDLE + ') with its grips and stroke arc published; moving the boat by it is new work.', waitsOn: ['paddle'] },
        ],
        rock: Object.assign({}, ROCK),
        qa: { fitCheck: { tol: 0.01, faces: 0, outside: 0, worst: 0, note: 'an open boat: no room faces to check' },
          flotation: Object.assign({ designKg: 115, note: 'the boat 25 kg, a paddler 80, gear 10: the loft under DWL, sea water' }, X.hydro(DWL)) },
      });
    };
    return makeHull(D);
  })();

  // ==================================================================================================
  // THE CANOE
  // ==================================================================================================
  const CANOE = (function () {
    const L = 4.9, TH = 0.02;
    // stern (0) -> bow (24), the same both ends, 0.204 m apart: [sheer half, chine half, depth, keel z, chine rise].
    // Her ends: the sheer sweeps up 0.26 m to the stem heads, and each stem is recurved: its head stands 0.2 m
    // inboard of her extreme end, which is half way down, and the forefoot rounds back under to the keel.
    // Her sides stand near plumb over a firm bilge, so her canvas shows from above.
    const HALF = [[0.012, 0.008, 0.24, 0.20, 0.10], [0.050, 0.030, 0.55, 0.05, 0.22], [0.130, 0.095, 0.485, 0.015, 0.17], [0.210, 0.170, 0.43, 0.00, 0.14], [0.280, 0.240, 0.39, 0.00, 0.12],
      [0.335, 0.300, 0.365, 0.00, 0.11], [0.375, 0.342, 0.35, 0.00, 0.10], [0.405, 0.373, 0.343, 0.00, 0.10], [0.425, 0.393, 0.34, 0.00, 0.10], [0.440, 0.408, 0.34, 0.00, 0.10],
      [0.447, 0.415, 0.34, 0.00, 0.10], [0.450, 0.418, 0.34, 0.00, 0.10], [0.450, 0.418, 0.34, 0.00, 0.10]];
    const X = Loft(HALF.concat(HALF.slice(0, 12).reverse()), L, TH, 0.40);
    // she floats 0.13 m deep with 212 kg aboard (the boat 32, two paddlers 160, gear 20): hydro(DWL) gives that weight
    const DWL = 0.13, FLOOR = 0.05, COCKPIT_Z = FLOOR;
    X.DWL = DWL;
    // Her inside planking stands clear of the canvas everywhere. Its bottom is the outer bottom itself, drawn in to
    // LIN_Q of its breadth and lifted LINING_FOOT: corner for corner the same faces, so each lies over the outer
    // triangle it covers however a segment twists, never less than LINING_FOOT above it. (The loft's own inner skin
    // sat 0.016 m over the keel and crossed the canvas in the twisted segments by the stems.) Up the sides it runs
    // to TH inside the sheer. It stops two segments short of each stem, where a face closes it under the end deck.
    const LINING_FOOT = 0.048, LIN_Q = 0.88, LIN_U0 = 2 / 24, LIN_U1 = 22 / 24;
    function linSect(u) { const st = X.station(u), kz = st.kz + LINING_FOOT; return { ws: Math.max(0.002, st.ws - TH), ch: st.ch * LIN_Q, kz, cz: st.kz + st.cd + LINING_FOOT, sz: st.kz + st.dep - 0.004, y: st.y }; }
    function lin(side, u, frac) { const s = linSect(u);
      if (frac <= X.FC) { const q = frac / X.FC; return [side * lerp(0, s.ch, q), s.y, lerp(s.kz, s.cz, q)]; }
      const q = (frac - X.FC) / (1 - X.FC); return [side * lerp(s.ch, s.ws, q), s.y, lerp(s.cz, s.sz, q)]; }
    function linHalfAtZ(u, z) { const s = linSect(u); if (z <= s.kz) return 0;
      if (z <= s.cz) return s.ch * (z - s.kz) / (s.cz - s.kz);
      return lerp(s.ch, s.ws, Math.max(0, Math.min(1, (z - s.cz) / Math.max(1e-6, s.sz - s.cz)))); }
    const SEATS = { stern: { y: -1.50, z: 0.25, d: 0.28 }, bow: { y: 1.05, z: 0.25, d: 0.30 } };
    const YOKE = { y: 0, z: 0.325 }, THWART = { y: -0.80, z: 0.325 };
    const RIBS = []; for (let y = -1.95; y <= 1.951; y += 0.30) RIBS.push(q3(y));
    const END_DECK = 0.09;                                  // each end deck's share of her length
    const RING = { bow: [0, L / 2 - 0.30, 0], stern: [0, -L / 2 + 0.30, 0] };
    RING.bow[2] = X.sheerZ(X.uOf(RING.bow[1])) + 0.03; RING.stern[2] = X.sheerZ(X.uOf(RING.stern[1])) + 0.03;
    const PADDLE = { length: 1.45, blade: 0.50, bladeHalf: 0.085, lowerHand: 0.62, top: [0.30, -1.15, 1.02],
      stow: { a: [0.17, -0.68, 0.13], b: [0.17, 0.77, 0.13] }, spare: { a: [-0.17, 1.30, 0.13], b: [-0.17, -0.15, 0.13] } };
    // the stern paddler's stroke at phase t, on side s: the top hand over the gunwale, the blade forward at the catch
    // (t 0), under and aft to t 0.5, then carried forward clear of the water
    function paddlePose(t, s) { s = s < 0 ? -1 : 1; const a = 2 * Math.PI * ((((t || 0) % 1) + 1) % 1), sw = 25 * DEG * Math.cos(a), lift = Math.max(0, -Math.sin(a));
      const G = [s * PADDLE.top[0], PADDLE.top[1], PADDLE.top[2] + 0.06 * lift], d = v_norm([s * (0.32 + 0.9 * lift), Math.sin(sw), -(1 - 0.75 * lift) * Math.cos(sw)]);
      return { top: G, dir: d, tip: v_add(G, v_mul(d, PADDLE.length)), grips: [G, v_add(G, v_mul(d, PADDLE.lowerHand))], side: s }; }
    function paddleOf(a, b, flatW) { const d = v_norm(v_sub(b, a)), w = flatW || v_norm(v_cross(d, [0, 1, 0]));
      return { a, b, grip: { at: a, axis: w }, blades: [{ at: b, dir: d, w, len: PADDLE.blade, half: PADDLE.bladeHalf }] }; }
    const NSEG = 24, INNER = {};   // the inner skin's side faces by side and segment, for the wear marks
    const BOTTOM = {};
    function build(B) {
      const capIn = (u) => Math.max(0, X.station(u).ws - 0.05);
      for (const side of [-1, 1]) for (let i = 0; i < NSEG; i++) { const u0 = i / NSEG, u1 = (i + 1) / NSEG;
        B.sec = 'shell';
        const oB = [X.skin(side, u0, 0), X.skin(side, u1, 0), X.skin(side, u1, X.FC), X.skin(side, u0, X.FC)], oS = [X.skin(side, u0, X.FC), X.skin(side, u1, X.FC), X.skin(side, u1, 1), X.skin(side, u0, 1)];
        const fB = B.face(oB, 'hull', -0.9, 0, [side * 0.3, 0, -1]), fS = B.face(oS, 'hull', 0, 0, [side, 0, -0.2]);
        if (u0 >= LIN_U0 - 1e-9 && u1 <= LIN_U1 + 1e-9) { B.sec = 'lining';
          // each piece of planking is cut on the same diagonal as the outer face it covers (a twisted quad is two
          // triangles, and the other diagonal would cross the outer skin in the segments by the stems)
          const over = (f, o, l, b, n) => { const v = f.v.map((p) => l[o.findIndex((q) => Math.abs(q[0] - p[0]) + Math.abs(q[1] - p[1]) + Math.abs(q[2] - p[2]) < 1e-9)]);
            const t = B.face([v[0], v[1], v[2]], 'inner', b, 0, n); B.face([v[0], v[2], v[3]], 'inner', b, 0, n);
            // the wear marks' parent: the same two triangles as one quad, wound as the painter wound them
            const k = t.v.indexOf(v[0]), kept = t.v[(k + 1) % 3] === v[1]; return { v: kept ? v : [v[0], v[3], v[2], v[1]], b, db: 0 }; };
          BOTTOM[side + ':' + i] = over(fB, oB, [lin(side, u0, 0), lin(side, u1, 0), lin(side, u1, X.FC), lin(side, u0, X.FC)], -0.3, [-side * 0.3, 0, 1]);
          INNER[side + ':' + i] = over(fS, oS, [lin(side, u0, X.FC), lin(side, u1, X.FC), lin(side, u1, 1), lin(side, u0, 1)], -0.8, [-side, 0, 0.2]); }
        // the gunwale: a cap over the sheer, the outwale's face outboard, the inwale's inboard
        B.sec = 'gunwale';
        const s0 = X.station(u0), s1 = X.station(u1), z0 = X.sheerZ(u0) + 0.012, z1 = X.sheerZ(u1) + 0.012;
        const o0 = side * (s0.ws + 0.015), o1 = side * (s1.ws + 0.015), n0 = side * capIn(u0), n1 = side * capIn(u1);
        B.face([[o0, s0.y, z0], [o1, s1.y, z1], [n1, s1.y, z1], [n0, s0.y, z0]], 'gunwale', 0.5, 0.02, [0, 0, 1]);
        B.face([[o0, s0.y, z0], [o1, s1.y, z1], [o1, s1.y, z1 - 0.05], [o0, s0.y, z0 - 0.05]], 'gunwale', -0.9, 0.015, [side, 0, 0]);
        B.face([[n0, s0.y, z0], [n1, s1.y, z1], [n1, s1.y, z1 - 0.04], [n0, s0.y, z0 - 0.04]], 'gunwale', -0.7, 0.015, [-side, 0, 0]); }
      // the lining's ends, closed under the end decks
      B.sec = 'lining';
      for (const [u, ny] of [[LIN_U0, 1], [LIN_U1, -1]]) { B.face([lin(-1, u, X.FC), lin(1, u, X.FC), lin(1, u, 1), lin(-1, u, 1)], 'inner', -0.9, 0, [0, ny, 0]);
        B.face([lin(1, u, 0), lin(1, u, X.FC), lin(-1, u, X.FC)], 'inner', -0.9, 0, [0, ny, 0]); }
      B.sec = 'shell';
      for (const [u, ny] of [[0, -1], [1, 1]]) { B.face([X.skin(-1, u, X.FC), X.skin(1, u, X.FC), X.skin(1, u, 1), X.skin(-1, u, 1)], 'hull', -0.2, 0, [0, ny, 0]);
        B.face([X.skin(-1, u, 0), X.skin(1, u, X.FC), X.skin(-1, u, X.FC)], 'hull', -0.6, 0, [0, ny, -0.5]); }
      // the end decks: a wooden plate closing each end inside the gunwales
      B.sec = 'end_deck';
      for (const [ua, ub] of [[0, END_DECK], [1 - END_DECK, 1]]) { const N = 3;
        for (let k = 0; k < N; k++) { const u0 = lerp(ua, ub, k / N), u1 = lerp(ua, ub, (k + 1) / N), y0 = X.station(u0).y, y1 = X.station(u1).y, w0 = capIn(u0) + 0.004, w1 = capIn(u1) + 0.004;
          B.face([[-w0, y0, X.sheerZ(u0) + 0.006], [w0, y0, X.sheerZ(u0) + 0.006], [w1, y1, X.sheerZ(u1) + 0.006], [-w1, y1, X.sheerZ(u1) + 0.006]], 'gunwale', 0.1, 0.012, [0, 0, 1]); } }
      // ribs: a band across the inside every 0.30 m, proud of the planking
      B.sec = 'ribs';
      for (const y of RIBS) for (const side of [-1, 1]) { const u = X.uOf(y), w = 0.028 / L, P = (uu, f) => { const p = lin(side, uu, f); return [p[0] - side * 0.008, p[1], p[2] + 0.004]; };
        B.face([P(u - w, 0.02), P(u + w, 0.02), P(u + w, X.FC), P(u - w, X.FC)], 'rib', -0.1, 0.012, [-side * 0.3, 0, 1]);
        B.face([P(u - w, X.FC), P(u + w, X.FC), P(u + w, 0.97), P(u - w, 0.97)], 'rib', -0.5, 0.012, [-side, 0, 0.2]); }
      // the seats: a caned panel in an ash frame, hung under the gunwales
      for (const k of ['stern', 'bow']) { const st = SEATS[k], y0 = st.y - st.d / 2, y1 = st.y + st.d / 2, hx = Math.min(X.halfAtZ(X.uOf(y0), st.z - 0.03, 1), X.halfAtZ(X.uOf(y1), st.z - 0.03, 1)) - 0.008, r = 0.055;
        B.sec = 'seat_' + k;
        B.face([[-hx, y0 + r, st.z], [hx, y0 + r, st.z], [hx, y1 - r, st.z], [-hx, y1 - r, st.z]], 'cane', 0.2, 0.004, [0, 0, 1]);
        for (const [ya, yb] of [[y0, y0 + r], [y1 - r, y1]]) B.face([[-hx, ya, st.z], [hx, ya, st.z], [hx, yb, st.z], [-hx, yb, st.z]], 'gunwale', 0.3, 0.004, [0, 0, 1]);
        B.face([[-hx, y1, st.z], [hx, y1, st.z], [hx, y1, st.z - 0.035], [-hx, y1, st.z - 0.035]], 'gunwale', -0.6, 0.004, [0, 1, 0]);
        B.face([[hx, y0, st.z], [-hx, y0, st.z], [-hx, y0, st.z - 0.035], [hx, y0, st.z - 0.035]], 'gunwale', -0.9, 0.004, [0, -1, 0]); }
      // the yoke (the centre thwart she is carried by: waisted at the ends, broad over the shoulders) and a thwart
      B.sec = 'yoke';
      { const hx = X.halfAtZ(0.5, YOKE.z - 0.03, 1) - 0.006, z = YOKE.z, e = 0.04, m = 0.075;
        for (const s of [-1, 1]) B.face([[s * hx, -e, z], [s * 0.10, -m, z], [s * 0.10, m, z], [s * hx, e, z]], 'gunwale', 0.6, 0.006, [0, 0, 1]);
        B.face([[-0.10, -m, z], [0.10, -m, z], [0.10, m, z], [-0.10, m, z]], 'gunwale', 0.6, 0.006, [0, 0, 1]);
        B.face([[-hx, e, z], [hx, e, z], [hx, e, z - 0.03], [-hx, e, z - 0.03]], 'gunwale', -0.6, 0.006, [0, 1, 0]);
        B.face([[hx, -e, z], [-hx, -e, z], [-hx, -e, z - 0.03], [hx, -e, z - 0.03]], 'gunwale', -0.9, 0.006, [0, -1, 0]); }
      B.sec = 'thwart';
      { const u = X.uOf(THWART.y), hx = X.halfAtZ(u, THWART.z - 0.03, 1) - 0.006; B.box([0, THWART.y, THWART.z - 0.015], [hx, 0.04, 0.015], 'gunwale', 0.1, 0.006); }
      // the painter: an iron ring on each end deck, and her line coiled on the bottom abaft the bow deck
      B.sec = 'rings';
      for (const k of ['bow', 'stern']) B.box([RING[k][0], RING[k][1], RING[k][2] - 0.012], [0.035, 0.035, 0.014], 'iron', 0.4, 0.02);
      B.sec = 'painter';
      { const cy0 = 1.62, cz = X.station(X.uOf(1.62)).kz + 0.10, N = 8, ro = 0.115, ri = 0.045;
        for (let i = 0; i < N; i++) { const a = 2 * Math.PI * i / N, b = 2 * Math.PI * (i + 1) / N, P = (r, t) => [r * Math.cos(t), cy0 + r * Math.sin(t), cz];
          B.face([P(ri, a), P(ro, a), P(ro, b), P(ri, b)], 'rope', (i % 2) ? 0.4 : -0.2, 0.03, [0, 0, 1]); } }
      // the bow paddler's paddle, lying along the port bilge: a fit, not the part
      B.sec = 'spare'; paddleFaces(B, paddleOf(PADDLE.spare.a, PADDLE.spare.b, [1, 0, 0]));
    }
    function dynamic(B, s) {
      if (s.paddle === false) return;
      B.sec = 'paddle'; B.tag = TAG_PADDLE;
      if (s.stroke != null && s.stroke !== false) { const p = paddlePose(+s.stroke, s.paddleSide == null ? 1 : +s.paddleSide); paddleFaces(B, paddleOf(p.top, p.tip)); }
      else paddleFaces(B, paddleOf(PADDLE.stow.a, PADDLE.stow.b, [1, 0, 0]));
      B.tag = null;
    }
    // wear: the finish dulls and chalks on the canvas, the gunwales and the varnish inside; chafe on the inside
    // planking beside each seat, where knees and paddle shafts rub; sand and muck on the bottom between the ribs; a
    // tide line of scum low on the inside. Each mark takes a face of the inner skin whole between two ribs.
    function marks(B) { const sq = [[0.12, 0.08], [0.88, 0.08], [0.88, 0.92], [0.12, 0.92]], seg = (y) => Math.max(0, Math.min(NSEG - 1, Math.floor(X.uOf(y) * NSEG)));
      const put = (T, side, y, mat, st) => { const f = T[side + ':' + seg(y)]; if (!f) return; const m = wMark({ v: f.v, b: f.b, db: f.db }, st || sq, mat, [-side * 0.5, 0, 1], 'bias'); m.sec = 'lining'; B.out.push(m); };
      put(INNER, 1, -1.20, 'chafe'); put(INNER, -1, 0.70, 'chafe'); put(INNER, -1, -1.00, 'chafe');
      put(BOTTOM, 1, -0.45, 'muck'); put(BOTTOM, -1, 0.30, 'muck'); put(BOTTOM, 1, 0.55, 'muck'); put(BOTTOM, -1, -1.10, 'muck');
      const low = [[0.05, 0.0], [0.95, 0.0], [0.95, 0.45], [0.05, 0.45]];
      put(INNER, 1, 0.30, 'scum', low); put(INNER, -1, -0.45, 'scum', low); put(INNER, 1, -0.75, 'scum', low);
    }
    const PAINTS = [
      { id: 'canvas-green', label: 'CANVAS GREEN', note: 'Green canvas, ash gunwales, varnished cedar inside: the camp canoe.', hull: GREEN },
      { id: 'canvas-red', label: 'CANVAS RED', note: 'Red canvas, ash gunwales, varnished cedar inside.', hull: RED },
      { id: 'cedar-strip', label: 'CEDAR STRIP', note: 'Varnished cedar outside as well as in.', hull: WOOD },
      { id: 'dory-buff', label: 'DORY BUFF', note: 'Buff canvas, the colour of the schooner’s dories.', hull: BUFF },
      { id: 'harbour-white', label: 'HARBOUR WHITE', note: 'White canvas.', hull: WHITE },
      { id: 'squall-grey', label: 'SQUALL GREY', note: 'Grey canvas.', hull: GREY },
    ];
    const mats = (P) => ({ hull: { ramp: P.hull, off: 0, dith: 0 }, inner: { ramp: WOOD, off: 0, dith: 0 }, gunwale: { ramp: OAK, off: 0, dith: 0 }, rib: { ramp: PINE, off: -1, dith: 0 },
      cane: { ramp: ROPE, off: 0, dith: 0 }, rope: { ramp: ROPE, off: -1, dith: 0 }, iron: { ramp: IRON, off: -2, dith: 0 }, shaft: { ramp: OAK, off: 1, dith: 0 }, blade: { ramp: OAK, off: 1, dith: 0 } });
    const MARKS = [
      { mat: 'chafe', track: 'paint', from: 1, over: 'inner', note: 'chafe on the inside planking beside each seat, where knees and paddle shafts rub the varnish through',
        stain: (s, O) => wScuff(O.inner.ramp, pool(), s, true) },
      { mat: 'muck', track: 'grime', from: 1, over: 'inner', note: 'sand and muck on the bottom between the ribs, off boots and the portage',
        stain: (s, O) => wTint(O.inner.ramp, pool(), 'muck', WEAR_RULE.film.muck[s - 1]) },
      { mat: 'scum', track: 'grime', from: 2, over: 'inner', note: 'a tide line of bilge-water scum low on the inside planking',
        stain: (s, O) => wTint(O.inner.ramp, pool(), 'scum', WEAR_RULE.film.scum[s - 1]) },
    ];
    const wearSpec = (key) => ({ own: { hull: ['finish', key === 'cedar-strip' ? 'wood' : 'paint'], gunwale: ['finish', 'wood'], inner: ['finish', 'wood'] }, marks: MARKS });
    const SECTIONS = { shell: ['hull', 'shell'], lining: ['hull', 'lining'], gunwale: ['hull', 'trim'], end_deck: ['hull', 'trim'], ribs: ['hull', 'fit'], seat_stern: ['main_deck', 'fit'], seat_bow: ['main_deck', 'fit'],
      yoke: ['main_deck', 'fit'], thwart: ['main_deck', 'fit'], rings: ['hull', 'fit'], painter: ['main_deck', 'fit'], spare: ['main_deck', 'fit'], paddle: ['rigging', 'rig'] };
    const D = { id: 'canoe', label: 'CANOE', L, loft: X, DWL, cockpitZ: COCKPIT_Z, PAINTS, defaultScheme: 'canvas-green', mats, wearSpec, build, dynamic, marks, SECTIONS,
      partTags: { paddle: TAG_PADDLE }, paddlePose, PADDLE,
      states: { paddle: 'true|false: the stern paddler’s paddle aboard (false drops its group, tag ' + TAG_PADDLE + ')',
        stroke: '0..1: given, the paddle is in the stern paddler’s hands at this phase of the stroke (0 the catch, 0.5 the exit); absent, it lies stowed along the starboard bilge',
        paddleSide: '-1..1: the side the stroke is on (-1 port; 0 reads as starboard)' },
      levels: () => [{ id: 'main_deck', deck: 'bottom', sole: COCKPIT_Z, ceil: null, kind: 'open', soleZ: COCKPIT_Z, ceilingZ: null,
        ceiling: { kind: 'open', lid: null, note: 'an open boat: her bottom is under the sky' } }],
      parts: () => { const arc = []; for (let k = 0; k < 8; k++) { const p = paddlePose(k / 8, 1); arc.push({ t: k / 8, top: v3(p.top), dir: v3(p.dir), tip: v3(p.tip), grips: p.grips.map(v3) }); }
        return [{ id: 'paddle', group: 'tag', tag: TAG_PADDLE, state: 'paddle', lv: 'rigging', ro: 'rig', kind: 'single-bladed', length: PADDLE.length, blade: PADDLE.blade, bladeWidth: q3(2 * PADDLE.bladeHalf),
          lowerHandFromTop: PADDLE.lowerHand, stowed: { a: v3(PADDLE.stow.a), b: v3(PADDLE.stow.b) }, strokeArc: arc,
          note: 'partFaces(\'paddle\', { stroke, paddleSide }) gives it alone. The arc is the stern paddler’s, on the starboard side (mirror x for port): the top hand on the grip over the gunwale, the lower hand ' +
            PADDLE.lowerHand + ' m down the shaft. The bow paddler’s paddle is drawn stowed only (section spare). No clip holds it yet and no propulsion uses it.' }]; },
      walk: null };
    // the walk, as the dory's: a centre point fits where it is over the bottom and the walker's disc is inside the
    // planking at seat height; the seats, the thwart and the yoke are stepped over
    const outline = (half) => { const rt = [], lt = []; for (let i = 0; i <= 48; i++) { const u = 0.01 + 0.98 * i / 48, y = X.station(u).y, w = half(u); rt.push([w, y]); lt.unshift([-w, y]); } return rt.concat(lt); };
    const FLOOR_POLY = outline((u) => Math.max(0, linHalfAtZ(u, X.station(u).kz + LINING_FOOT + 0.03) + 0.06));
    const HIP_POLY = outline((u) => X.halfAtZ(u, X.station(u).kz + SEATS.stern.z, 1));
    const fits = (x, y) => { const p = [x, y]; return wPip(p, FLOOR_POLY) && wPip(p, HIP_POLY) && wEdgeD(p, HIP_POLY) >= WALK.radius - 1e-9; };
    D.walkFits = fits;
    D.walk = function () {
      const strip = centreStrip(fits, 0.4, 0.10, 0.02, 0.25), n = strip.rows.length - 1;
      const bottom = { id: 'bottom', cut: 'deck', z: COCKPIT_Z, poly: strip.poly, holes: [],
        note: 'her bottom along the centreline, stern seat to bow seat and a little past each: ' + q3(strip.rows[n][1] - strip.rows[0][1]) + ' m long, ' + q3(2 * strip.widest) + ' m of centre room. Whole: the seats (' +
          q3(SEATS.stern.z - FLOOR) + ' m over the bottom), the thwart and the yoke (' + q3(YOKE.z - FLOOR) + ' m) cross it and are stepped over, under stepTol. A figure keeps to her centreline, as anyone does in a canoe.' };
      const seatS = [0, SEATS.stern.y, SEATS.stern.z], seatB = [0, SEATS.bow.y, SEATS.bow.z], standS = [0, SEATS.stern.y + 0.45, COCKPIT_Z], standB = [0, SEATS.bow.y - 0.45, COCKPIT_Z], P0 = paddlePose(0, 1);
      const sheer = X.sheerZ(0.5);
      return walkBase(D, {
        walk: { radius: WALK.radius, stepTol: WALK.stepTol, rule: RULE, spawn: { x: 0, y: 0.4, area: 'bottom' }, areas: [bottom] },
        house: null,
        anchors: { helm: xyz(seatS), pilot: xyz(standS), seats: [Object.assign({ id: 'stern_seat' }, xyz(seatS)), Object.assign({ id: 'bow_seat' }, xyz(seatB))],
          yoke: xyz([0, YOKE.y, YOKE.z]),
          paddle: { kind: 'single-bladed', length: PADDLE.length, stowed: { a: xyz(PADDLE.stow.a), b: xyz(PADDLE.stow.b) }, top: xyz(P0.top), grips: P0.grips.map(xyz),
            note: 'the stroke arc, phase by phase, is geometry().parts[paddle].strokeArc' },
          sparePaddle: { a: xyz(PADDLE.spare.a), b: xyz(PADDLE.spare.b) },
          painter: xyz(RING.bow), sternEye: xyz(RING.stern), rodRest: xyz([X.station(0.5).ws, 0.35, sheer + 0.012]) },
        interact: [
          { id: 'helm', action: 'enter_helm', label: 'Paddle', prompt: 'Take the stern paddle', at: xyz(seatS), reach: { x: 0, y: q3(standS[1]), z: COCKPIT_Z }, area: 'bottom', seat: xyz(seatS), stand: xyz(standS),
            waitsOn: ['sit', 'paddle'], note: 'she is steered from the stern seat. Sitting waits on sit; the paddle in hand waits on a paddle clip and on a paddling propulsion the game does not have.' },
          { id: 'seat_bow', action: 'enter_ride', label: 'Bow seat', prompt: 'Ride', at: xyz(seatB), reach: { x: 0, y: q3(standB[1]), z: COCKPIT_Z }, area: 'bottom', seat: xyz(seatB), waitsOn: ['sit'] },
        ],
        cleats: [
          { id: 'bow_1', type: 'eye', pos: [q4(RING.bow[0]), q4(RING.bow[1]), q4(RING.bow[2])], note: 'the iron ring on the bow deck: the painter lives on it' },
          { id: 'stern_1', type: 'eye', pos: [q4(RING.stern[0]), q4(RING.stern[1]), q4(RING.stern[2])], note: 'the ring on the stern deck: the stern line when she lies alongside' },
        ],
        washboards: [],
        _excluded: [
          { id: 'gunwales', of: 'area', z: q3(sheer), reason: 'the gunwales: ' + q3(sheer - COCKPIT_Z) + ' m over the bottom and ' + q3(sheer - DWL) + ' m over the water. Stepped over to board, never stood on. She has no ladder: a swimmer comes aboard over them (ladderOn).', waitsOn: ['ladderOn'] },
          { id: 'ends', of: 'area', z: COCKPIT_Z, reason: 'beyond each seat she draws in under her end deck: no centre point fits.' },
          { id: 'stern_seat', of: 'seat', at: xyz(seatS), reason: 'the stern seat, caned, ' + q3(SEATS.stern.z - FLOOR) + ' m over the bottom: the steering paddler’s place (anchors.helm). Sitting waits on sit, the stroke on paddle.', waitsOn: ['sit', 'paddle'] },
          { id: 'bow_seat', of: 'seat', at: xyz(seatB), reason: 'the bow seat, caned: the second paddler, or a passenger. Sitting waits on sit.', waitsOn: ['sit'] },
          { id: 'washboards', of: 'washboards', reason: 'an open canoe: no side deck. The gunwales are stepped over, not walked (gunwales).' },
          { id: 'yoke', of: 'cleat', reason: 'the yoke and the thwart carry her and brace her; a line is never made fast to them. She lies to the ring on her bow deck (bow_1).' },
          { id: 'nav_lamps', of: 'note', reason: 'she carries no fixed lamps: a lantern after dark, which the game’s light draws, not this rig.' },
          { id: 'paddling', of: 'note', reason: 'the game has no paddle propulsion. The paddle is a part group (tag ' + TAG_PADDLE + ') with its grips and stroke arc published; moving the boat by it is new work.', waitsOn: ['paddle'] },
        ],
        rock: Object.assign({}, ROCK),
        qa: { fitCheck: { tol: 0.01, faces: 0, outside: 0, worst: 0, note: 'an open boat: no room faces to check' },
          flotation: Object.assign({ designKg: 212, note: 'the boat 32 kg, two paddlers 160, gear 20: the loft under DWL, sea water' }, X.hydro(DWL)) },
      });
    };
    return makeHull(D);
  })();

  const HULLS = { sea_kayak: KAYAK, canoe: CANOE };
  root.PaddleCraftIso = Object.assign({}, KAYAK, { hullIds: ['sea_kayak', 'canoe'], defaultHull: 'sea_kayak', HULLS, byId: (id) => HULLS[id] || null,
    TAGS: { paddle: TAG_PADDLE, rudder: TAG_RUDDER }, RAMPS: ALL_RAMPS });
})(typeof globalThis !== 'undefined' ? globalThis : window);
