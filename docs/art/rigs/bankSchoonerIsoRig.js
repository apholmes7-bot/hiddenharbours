/* Parametric ISO BANKS SCHOONER, on the hull layout (docs/art/hull-layout-spec.md). One hull, a SHIP:

     banks_schooner   40 m on deck, 8 m of beam, 4.5 m of draught. A two-masted gaff fishing schooner of the offshore
                      banks: a black hull with a coloured sheer stripe, a long bowsprit, a raised fo'c'sle head, a fish
                      hold under one hatch, eight dories nested four and four on deck between the masts, a wheel and a
                      binnacle abaft a low cabin trunk with a skylight. A generic vessel: she carries no name.

     levels  main_deck  open   the working deck, stern to the break, and what stands on it
             top        open   the fo'c'sle head, forward of the break, with the windlass and the scuttle
             house      hard   THE AFTER CABIN, under the trunk: berths, a table, a stove
             foredeck   hard   THE FO'C'SLE, under the fo'c'sle head: berths in the bows
             below      hard   THE FISH HOLD, under the main deck: pens, salt and fish
             hull              shell, bulwarks, rail
             rigging           masts, booms and gaffs, furled sails, bowsprit, standing rigging, lamps
     cut     deck     nothing lifts
             cabin    the trunk's roof (house:roof) lifts; the after cabin is drawn
             focsle   the fo'c'sle head (top) lifts; the fo'c'sle is drawn
             hold     the hatch and the dories (main_deck:part) lift; the fish hold is drawn
     doors   cabin_companion an opening in the trunk's aft wall with no lintel, under a slide in the trunk's top
             focsle_scuttle  a box on the fo'c'sle head, open aft with no lintel, its top a slide
             doorFaces(t) runs both slides forward and takes the drop boards out; opts.doorOpen 0..1 draws them there.
             With a slide open a figure walks in upright: nobody ducks. Each has a ladder under it.
     state   dory     0..1: the port nest's top dory, 0 nested, 1 swung out and hanging over the side on its
                      two falls, a little above the water (the group is tag 8; partFaces('dory'))
     THE SAILS ARE DRAWN FURLED ONLY: foresail and mainsail rolled on their booms under their gaffs, the jumbo on its
     boom, the jib on the bowsprit. There is no set-sail state and no sail pose in this rig.

   paint   PAINTS / matsFor(scheme). Every paint's dith is 0. No wear model on this hull.

   Cell W x H below, pivot (cx, cy), 8 dirs in 45 degree steps, the 40 degree camera, upper-left key, flat stepped
   tones, no dither, no keyline, no AA. 32 px = 1 m. Origin amidships, keel bottom, centreline. The camera and its
   turn are doryIsoRig.js's own. The dories' lines are doryIsoRig.js's offsets table, copied value for value.
   The walk is written to gameplay/bankSchoonerIsoRig.banks_schooner.walk.json by the hull-walk writer. */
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
  const RIG_FILE = 'bankSchoonerIsoRig.js', EXPORT_SYMBOL = 'BankSchoonerIso', HULL_ID = 'banks_schooner', LABEL = 'BANKS SCHOONER';
  const CELL = { W: 1920, H: 1376, cx: 960, cy: 1000 };
  const ROCK = { frames: 8, rollA: 1.6, pitchA: 0.8, heaveA: 1.0, period: 5.0 };
  const rockMotion = rockOf(ROCK);

  // ---- ramps, dark to light. Every one is the fleet's own, copied value for value; none is new. ----
  const IRON  = ['#20180f','#2a2014','#3a2c1c'];                                           // doryIsoRig.js IRON
  const PINE  = ['#4f4130','#665540','#7d6950','#937d60','#a89172','#b9a384','#c8b496'];   // doryIsoRig.js PINE: scrubbed deck planking
  const OAK   = ['#4b3925','#675030','#846940','#a18453','#b99b67','#ccb17d','#ddc695'];   // doryIsoRig.js OAK: spars, rail cap
  const WOOD  = ['#33271b','#473627','#5e4630','#6b4f35','#8a6a48','#9a7853','#a98352'];   // doryIsoRig.js RAMP: oiled wood below
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // doryIsoRig.js ROPE
  const BUFF  = ['#5f4b22','#7e652c','#9d8038','#ba9b48','#d0b35e','#e0c779','#ebd897'];   // doryIsoRig.js dory-buff paint: the dories
  const GREEN = ['#12261a','#183524','#20472f','#2b5b3c','#39714c','#4c8760','#659c78'];   // doryIsoRig.js dory-buff trim
  const WHITE = ['#5f6a6e','#808c8e','#a4afae','#c3ccc7','#dde3dc','#eeefe8','#f7f7f1'];   // doryIsoRig.js harbour-white paint
  const RED   = ['#3e1610','#5a2218','#7a3022','#96402c','#a8452f','#bd5d45','#d07c63'];   // doryIsoRig.js harbour-white trim: the bottom
  const GREY  = ['#33393f','#444c53','#586169','#6d777f','#848e95','#9ca5aa','#b5bcbf'];   // doryIsoRig.js squall-grey paint
  const BLACK = ['#0b0c0e','#121417','#1a1d21','#24282d','#2f353b','#3d444b','#4f575e'];   // doryIsoRig.js tar-black paint
  const OCHRE = ['#5c4a1e','#7a6228','#987c34','#b59644','#cdae5a','#dec274','#ead492'];   // doryIsoRig.js tar-black trim
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];   // sloopIsoRig.js MOTO: wire, tarred rigging
  const CREAM = ['#868e93','#a2aaae','#bfc6c6','#d6dbd7','#e8ebe5','#f2f4ee','#fbfcf6'];   // sloopIsoRig.js CREAM: furled canvas
  const GLAS  = ['#101c27','#1b2d3c','#2b4354','#486477','#78929e'];                       // sloopIsoRig.js GLAS: the skylight
  const ALL_RAMPS = [IRON, PINE, OAK, WOOD, ROPE, BUFF, GREEN, WHITE, RED, GREY, BLACK, OCHRE, MOTO, CREAM, GLAS];
  const TAG_DORY = 8;

  const L = 40, TH = 0.15;
  // stern (0) -> bow (16), 2.5 m apart: [sheer half, chine half, depth, keel z, chine rise]. A long counter clear of
  // the water, the keel deepest abaft amidships (a banker's drag), a raked stem curving up out of a cutaway
  // forefoot, and a sheer that is lowest abaft amidships and rises 1.9 m to the stem head. She floats on 32.4 m.
  const X = Loft([
    [1.50, 0.90, 1.00, 5.75, 0.50],
    [2.45, 1.60, 1.33, 5.35, 0.60],
    [3.10, 2.10, 1.88, 4.75, 0.80],
    [3.55, 2.50, 5.00, 1.60, 2.60],
    [3.85, 2.80, 6.13, 0.50, 3.00],
    [4.00, 3.00, 6.50, 0.10, 3.10],
    [4.00, 3.00, 6.60, 0.00, 3.15],
    [4.00, 3.00, 6.52, 0.10, 3.10],
    [4.00, 2.95, 6.41, 0.25, 3.00],
    [3.95, 2.80, 6.29, 0.45, 2.90],
    [3.80, 2.55, 6.16, 0.70, 2.80],
    [3.55, 2.20, 6.05, 1.00, 2.70],
    [3.15, 1.80, 5.90, 1.40, 2.60],
    [2.60, 1.35, 5.63, 1.95, 2.30],
    [1.90, 0.85, 5.08, 2.80, 1.50],
    [1.05, 0.40, 3.80, 4.40, 0.60],
    [0.10, 0.05, 0.60, 7.90, 0.30]], L, TH, 0.5);
  const DWL = 4.5; X.DWL = DWL;
  const DECK = 5.95, FDECK = 7.0, BREAK_Y = 9.0, COCKPIT_Z = DECK;
  const ROOM = { cabin: { y0: -12.3, y1: -6.3, sole: 4.6, ceil: 5.83, top: 6.85, cap: 2.4 }, focsle: { y0: 9.3, y1: 16.0, sole: 4.7, ceil: 6.88, cap: 2.6 }, hold: { y0: -3.5, y1: 8.6, sole: 3.9, ceil: 5.83, cap: 3.1 } };
  const TRUNK = { x: 1.75, y0: -12.4, y1: -6.2, top: DECK + 1.0 };
  const HATCH = { x: 0.9, y0: 4.2, y1: 6.2, h: 0.36 };
  const SCUT = { x: 0.45, y0: 10.0, y1: 11.0, h: 0.8, open: 0.35, sill: 0.1, travel: 0.9 };
  const COMP = { x0: 0.45, x1: 1.15, sill: 0.1, slot: 0.85, travel: 0.8 };   // the cabin companion: an opening in the trunk's aft wall, a slot in its top over the ladder
  const STAND = 2.0;   // the height a companion is published clear to: with its slide run forward there is nothing over the opening
  const GALLEY = { x: 1.25, y: 9.72 };
  const KIDS = { x: 0.7, y0: 3.0, y1: 3.95, h: 0.45 };
  const FIFE = 0.6;
  const MASTS = { fore: { y: 7.8, head: 27.5, truck: 33.0, boom: 10.2, boomZ: DECK + 2.3 }, main: { y: -4.5, head: 29.5, truck: 36.5, boom: 16.6, boomZ: DECK + 2.4 } };
  const NEST = { x: 1.4, y: 0.15, z: DECK + 0.14, rise: 0.21, n: 4 };
  const WHEEL = { y: -15.35, z: DECK + 0.85, r: 0.5, box: { y0: -16.3, y1: -15.5, x: 0.5, h: 0.62 } };
  const BINN = { y: -13.3, r: 0.17, h: 1.05 };
  const QBITT = { x: 1.45, y: -17.0 };
  const BSPRIT = { a: [0, 16.8, FDECK + 1.2], b: [0, 29.0, 10.7] };
  const sheerAt = (y) => X.sheerZ(X.uOf(y)), wsAt = (y) => X.station(X.uOf(y)).ws;
  const deckHalf = (y, z) => Math.max(0.03, X.halfAtZ(X.uOf(y), z, 1) - 0.02);
  const hullIn = (R, y, z) => Math.min(R.cap, X.halfAtZ(X.uOf(y), z, 1) - 0.12);
  const roomHalf = (R) => (y) => Math.max(0.2, hullIn(R, y, R.sole));
  const HALF = { cabin: roomHalf(ROOM.cabin), focsle: roomHalf(ROOM.focsle), hold: roomHalf(ROOM.hold) };
  // doryIsoRig.js's offsets table, stern -> bow: [sheer half, bottom half, depth, keel z]; her length 4.5 m
  const DORY_T = [[0.34,0.10,0.56,0.14],[0.60,0.30,0.50,0.06],[0.70,0.37,0.47,0.02],[0.74,0.40,0.46,0.00],[0.75,0.39,0.46,0.00],[0.72,0.35,0.47,0.01],[0.63,0.27,0.49,0.05],[0.45,0.15,0.53,0.14],[0.05,0.025,0.60,0.26]], DORY_L = 4.5;

  // ---- the entrances: two companions, each an opening with no lintel under a slide. Nobody ducks ----------------
  function doorSpecs() { const cw = COMP.x1 - COMP.x0;
    return [
      { id: 'cabin_companion', kind: 'slide', face: 'aft', y: TRUNK.y0, x0: COMP.x0, x1: COMP.x1, z0: q3(DECK + COMP.sill), z1: q3(DECK + COMP.sill + STAND), sillZ: q3(DECK + COMP.sill), travel: COMP.travel, slides: 'forward', clearAt: 0.8,
        openAbove: true, wallTopZ: q3(TRUNK.top), slot: { x0: COMP.x0, x1: COMP.x1, y0: TRUNK.y0, y1: q3(TRUNK.y0 + COMP.slot) },
        leaf: 'doorFaces(t)', lv: 'house', ro: 'roof', clear: { width: q3(cw), height: STAND },
        note: 'the cabin companion, to starboard of the binnacle: an opening in the trunk’s aft wall from a ' + COMP.sill + ' m sill to the trunk’s top, with NO lintel, and over it a slot ' + COMP.slot +
          ' m long in the trunk’s top, shut by a slide. The slide runs forward and the drop boards come out: a figure then walks in upright, its head in the open slot, and goes down the ladder; it is under the trunk’s top only once the ladder has taken it ' +
          'below it. z1 is not a lintel: it is the sill plus the ' + STAND + ' m published clear (wallTopZ is where the wall stops, ' + q3(TRUNK.top - DECK - COMP.sill) + ' m over the sill). doorFaces(t) moves both of the ship’s slides.' },
      { id: 'focsle_scuttle', kind: 'slide', face: 'aft', y: SCUT.y0, x0: -SCUT.open, x1: SCUT.open, z0: q3(FDECK + SCUT.sill), z1: q3(FDECK + SCUT.sill + STAND), sillZ: q3(FDECK + SCUT.sill), travel: SCUT.travel, slides: 'forward', clearAt: 0.8,
        openAbove: true, wallTopZ: q3(FDECK + SCUT.h), slot: { x0: -SCUT.x, x1: SCUT.x, y0: SCUT.y0, y1: SCUT.y1 },
        leaf: 'doorFaces(t)', lv: 'top', ro: 'wall', clear: { width: q3(2 * SCUT.open), height: STAND },
        note: 'the fo’c’sle scuttle on the fo’c’sle head: a box ' + SCUT.h + ' m high whose whole top is a slide and whose aft face is open from a ' + SCUT.sill + ' m sill to the top, with no lintel. Slide forward and boards out, a figure walks in upright and goes down the ladder. z1 as for the cabin companion.' }];
  }
  function leafFaces(B, t) { t = clamp01(t || 0);
    B.sec = 'cabin_leaf';
    { const s = t * COMP.travel, cx = (COMP.x0 + COMP.x1) / 2, hw = (COMP.x1 - COMP.x0) / 2, h = (TRUNK.top - DECK - COMP.sill) * (1 - t);
      B.box([cx, TRUNK.y0 + COMP.slot / 2 + s, TRUNK.top + 0.04], [hw + 0.07, COMP.slot / 2 + 0.05, 0.04], 'door', 0.2, 0.03);
      if (h > 0.03) B.box([cx, TRUNK.y0 - 0.02, DECK + COMP.sill + h / 2], [hw, 0.025, h / 2], 'door', -0.3, 0.03); }   // the drop boards, coming out from the top
    B.sec = 'scuttle_leaf';
    { const s = t * SCUT.travel, h = (SCUT.h - SCUT.sill) * (1 - t);
      B.box([0, (SCUT.y0 + SCUT.y1) / 2 + s, FDECK + SCUT.h + 0.03], [SCUT.x + 0.04, (SCUT.y1 - SCUT.y0) / 2 + 0.03, 0.03], 'door', 0.2, 0.03);
      if (h > 0.03) B.box([0, SCUT.y0 - 0.02, FDECK + SCUT.sill + h / 2], [SCUT.open, 0.025, h / 2], 'door', -0.3, 0.03); }
  }

  // ---- a dory, by the dory rig's own lines: O its keel amidships. inner: the top of a nest, seen into ----
  function doryFaces(B, O, inner) { const N = 8, st = (i) => { const T = DORY_T[i]; return { ws: T[0], bh: T[1], dep: T[2], kz: T[3], y: -DORY_L / 2 + DORY_L * i / N }; };
    const P = (x, y, z) => [O[0] + x, O[1] + y, O[2] + z];
    for (let i = 0; i < N; i++) { const a = st(i), b = st(i + 1);
      for (const s of [-1, 1]) {
        B.face([P(s * a.bh, a.y, a.kz), P(s * b.bh, b.y, b.kz), P(s * b.ws, b.y, b.kz + b.dep), P(s * a.ws, a.y, a.kz + a.dep)], 'dory', -0.2, 0.01, [s, 0, -0.3]);
        B.face([P(s * (a.ws + 0.02), a.y, a.kz + a.dep + 0.01), P(s * (b.ws + 0.02), b.y, b.kz + b.dep + 0.01), P(s * (b.ws - 0.06), b.y, b.kz + b.dep + 0.01), P(s * (a.ws - 0.06), a.y, a.kz + a.dep + 0.01)], 'dory_gun', 0.3, 0.02, [0, 0, 1]);
        if (inner) B.face([P(s * (a.bh - 0.02), a.y, a.kz + 0.03), P(s * (b.bh - 0.02), b.y, b.kz + 0.03), P(s * (b.ws - 0.05), b.y, b.kz + b.dep), P(s * (a.ws - 0.05), a.y, a.kz + a.dep)], 'dory_in', -0.7, 0.012, [-s, 0, 0.3]); }
      if (inner) B.face([P(-a.bh, a.y, a.kz + 0.03), P(a.bh, a.y, a.kz + 0.03), P(b.bh, b.y, b.kz + 0.03), P(-b.bh, b.y, b.kz + 0.03)], 'dory_in', 0, 0.012, [0, 0, 1]);
      else B.face([P(-a.bh, a.y, a.kz), P(a.bh, a.y, a.kz), P(b.bh, b.y, b.kz), P(-b.bh, b.y, b.kz)], 'dory', -1.0, 0.01, [0, 0, -1]); }
    const t0 = st(0); B.face([P(-t0.bh, t0.y, t0.kz), P(t0.bh, t0.y, t0.kz), P(t0.ws, t0.y, t0.kz + t0.dep), P(-t0.ws, t0.y, t0.kz + t0.dep)], 'dory', -0.4, 0.01, [0, -1, 0]);
  }
  const nestAt = (side, k) => [side * NEST.x, NEST.y, NEST.z + k * NEST.rise];
  // the port nest's top dory on its way over the side: up off the nest, out over the rail, down to the water
  function doryOut(t) { t = clamp01(t); const a = nestAt(-1, NEST.n - 1), up = [a[0], a[1], DECK + 2.3], out = [-(wsAt(NEST.y) + 1.25), a[1], DECK + 2.3], dn = [-(wsAt(NEST.y) + 1.25), a[1], DWL + 0.45];
    const seg = t < 0.25 ? [a, up, t / 0.25] : t < 0.6 ? [up, out, (t - 0.25) / 0.35] : [out, dn, (t - 0.6) / 0.4];
    return [0, 1, 2].map((i) => lerp(seg[0][i], seg[1][i], seg[2])); }
  // the dory tackles: two blocks on pendants from the spring stay, on the centreline between the masts and clear of both sets of shrouds
  const FALLS = [[0, -2.6, DECK + 12.0], [0, 5.9, DECK + 12.0]];
  const springZ = (y) => lerp(MASTS.main.head - 0.5, MASTS.fore.head - 0.5, (y - MASTS.main.y) / (MASTS.fore.y - MASTS.main.y));

  // =================================================================================================================
  // THE EXTERIOR
  // =================================================================================================================
  // a round bar of n sides from p0 to p1 (radius r0 at p0, r1 at p1): each side takes its tone from its own normal
  function tube(B, p0, p1, r0, r1, n, mat, b, db) { const a = v_norm(v_sub(p1, p0)), up = Math.abs(a[2]) > 0.9 ? [0, 1, 0] : [0, 0, 1], e1 = v_norm(v_cross(a, up)), e2 = v_cross(e1, a);
    const dir = (t) => [e1[0] * Math.cos(t) + e2[0] * Math.sin(t), e1[1] * Math.cos(t) + e2[1] * Math.sin(t), e1[2] * Math.cos(t) + e2[2] * Math.sin(t)];
    const P = (c, r, k) => { const d = dir(2 * Math.PI * (k + 0.5) / n); return [c[0] + d[0] * r, c[1] + d[1] * r, c[2] + d[2] * r]; }, c0 = [], c1 = [];
    for (let k = 0; k < n; k++) { B.face([P(p0, r0, k), P(p0, r0, k + 1), P(p1, r1, k + 1), P(p1, r1, k)], mat, b || 0, db, dir(2 * Math.PI * (k + 1) / n)); c0.push(P(p0, r0, k)); c1.push(P(p1, r1, k)); }
    B.face(c0, mat, (b || 0) - 0.3, db, [-a[0], -a[1], -a[2]]); B.face(c1, mat, b || 0, db, a); }
  const coil = (B, x, y, z, r) => { B.prism([x, y], r, z, z + 0.05, 8, 'rope', 0, 0.006); B.prism([x, y], r * 0.45, z + 0.05, z + 0.07, 6, 'deck', -0.6, 0.008); };
  const barrel = (B, x, y, z) => { B.prism([x, y], [0.27, 0.3], z, z + 0.42, 8, 'wood', -0.2, 0.01, false); B.prism([x, y], [0.3, 0.26], z + 0.42, z + 0.86, 8, 'wood', -0.2, 0.01); B.prism([x, y], 0.31, z + 0.38, z + 0.46, 8, 'iron', 0.5, 0.012, false); };
  const shroudFeet = (M, s) => [-1.5, -0.6, 0.3].map((dy) => { const yc = M.y + dy; return [s * (wsAt(yc) + 0.03), yc, sheerAt(yc) + 0.03]; });
  const hounds = (M, s) => [s * 0.22, M.y, M.head - 2.3];

  // =================================================================================================================
  // THE EXTERIOR
  // =================================================================================================================
  function build(B) {
    const NSEG = 80, NPL = 8;
    for (const side of [-1, 1]) for (let i = 0; i < NSEG; i++) { const u0 = i / NSEG, u1 = (i + 1) / NSEG, s0 = X.station(u0), s1 = X.station(u1);
      const fz = (st, z) => Math.max(X.FC, X.fracAtZ(st, z, 0)), szA = s0.kz + s0.dep, szB = s1.kz + s1.dep;
      const band = (fa, fb, mat, b, db) => B.face([X.skin(side, u0, fa[0], 0), X.skin(side, u1, fa[1], 0), X.skin(side, u1, fb[1], 0), X.skin(side, u0, fb[0], 0)], mat, b, db, [side, 0, -0.15]);
      B.sec = 'shell';
      const low = (X.skin(side, u0, X.FC, 0)[2] + X.skin(side, u1, X.FC, 0)[2] + s0.kz + s1.kz) / 4 < DWL;
      B.face([X.skin(side, u0, 0, 0), X.skin(side, u1, 0, 0), X.skin(side, u1, X.FC, 0), X.skin(side, u0, X.FC, 0)], low ? 'bottom' : 'hull', -0.8, 0, [side * 0.4, 0, -1]);
      const fw = [fz(s0, DWL), fz(s1, DWL)], fa = [fz(s0, szA - 1.25), fz(s1, szB - 1.25)], f1 = [fz(s0, szA - 0.62), fz(s1, szB - 0.62)], f2 = [fz(s0, szA - 0.42), fz(s1, szB - 0.42)];
      // bottom paint to the waterline, the topsides, the wale (a strake one tone up), the sheer stripe, the bulwark
      band([X.FC, X.FC], fw, 'bottom', -0.2, 0); band(fw, [Math.max(fw[0], fa[0]), Math.max(fw[1], fa[1])], 'hull', 0, 0); band([Math.max(fw[0], fa[0]), Math.max(fw[1], fa[1])], f1, 'wale', 0, 0.004); band(f1, f2, 'stripe', 0, 0.01); band(f2, [1, 1], 'hull', 0, 0);
      // the rail cap
      B.sec = 'rail';
      B.face([[side * (s0.ws + 0.05), s0.y, szA + 0.03], [side * (s1.ws + 0.05), s1.y, szB + 0.03], [side * Math.max(0, s1.ws - TH - 0.07), s1.y, szB + 0.03], [side * Math.max(0, s0.ws - TH - 0.07), s0.y, szA + 0.03]], 'rail', 0.3, 0.02, [0, 0, 1]);
      B.face([[side * (s0.ws + 0.05), s0.y, szA + 0.03], [side * (s1.ws + 0.05), s1.y, szB + 0.03], [side * (s1.ws + 0.05), s1.y, szB - 0.06], [side * (s0.ws + 0.05), s0.y, szA - 0.06]], 'rail', -0.6, 0.02, [side, 0, 0]);
      // the deck and the bulwark's inside: the main deck abaft the break, the fo'c'sle head before it. Where the
      // stem has risen over the deck's height there is no deck
      const dz = (s0.y + s1.y) / 2 < BREAK_Y ? DECK : FDECK; if (Math.max(s0.kz, s1.kz) > dz - 0.15) continue;
      const h0 = deckHalf(s0.y, dz), h1 = deckHalf(s1.y, dz);
      B.sec = 'bulwark';
      // at the taffrail the bulwark's inside stops 0.03 m short of the transom's plane, so it never lies against it
      { const off = i === 0 ? 0.03 : 0, t0 = X.skin(side, u0, 1, 1);
        B.face([[side * h0, s0.y + off, dz], [side * h1, s1.y, dz], X.skin(side, u1, 1, 1), [t0[0], t0[1] + off, t0[2]]], 'bulwark', -0.4, 0.004, [-side, 0, 0.1]); }
      B.sec = dz === DECK ? 'deck' : 'fdeck';
      for (let k = 0; k < NPL; k++) { const a = k / NPL, b = (k + 1) / NPL;   // the planks run with her sides; every other strake a tone apart
        B.face([[side * h0 * a, s0.y, dz], [side * h0 * b, s0.y, dz], [side * h1 * b, s1.y, dz], [side * h1 * a, s1.y, dz]], (k % 2) ? 'deck' : 'deck2', 0, 0, [0, 0, 1]); } }
    B.sec = 'shell';
    B.face([X.skin(-1, 0, 0, 0), X.skin(1, 0, X.FC, 0), X.skin(1, 0, 1, 0), X.skin(-1, 0, 1, 0), X.skin(-1, 0, X.FC, 0)], 'hull', -0.3, 0, [0, -1, 0]);
    B.face([X.skin(-1, 1, 0, 0), X.skin(1, 1, X.FC, 0), X.skin(1, 1, 1, 0), X.skin(-1, 1, 1, 0), X.skin(-1, 1, X.FC, 0)], 'hull', -0.2, 0, [0, 1, 0]);
    { const st = X.station(0), w = deckHalf(st.y + 0.02, DECK); B.sec = 'bulwark';   // the taffrail's inside
      B.face([[-w, st.y + TH, DECK], [w, st.y + TH, DECK], [st.ws - TH, st.y + TH, st.kz + st.dep], [-(st.ws - TH), st.y + TH, st.kz + st.dep]], 'bulwark', -0.2, 0.004, [0, 1, 0]); }
    // the break of the fo'c'sle: a bulkhead across the deck, and a flight of steps up it on each side
    B.sec = 'fbreak';
    // Follow the flare down to the narrower main deck so the pale corners stay inside the shell.
    { const w = deckHalf(BREAK_Y, FDECK), foot = deckHalf(BREAK_Y, DECK);
      B.face([[-foot, BREAK_Y, DECK], [foot, BREAK_Y, DECK], [w, BREAK_Y, FDECK], [-w, BREAK_Y, FDECK]], 'bulwark', -0.5, 0.004, [0, -1, 0]); }
    B.sec = 'stairs';
    { const rise = (FDECK - DECK) / 5; for (const s of [-1, 1]) for (let k = 0; k < 4; k++) B.box([s * 1.6, BREAK_Y - 0.12 - 0.24 * (3 - k), DECK + (k + 1) * rise / 2], [0.36, 0.12, (k + 1) * rise / 2], 'wood', 0.1, 0.01); }
    // the fish hatch: a coaming and a tarpaulined cover; abaft it the gurry kids, two open pens for the dressing
    B.sec = 'hatch';
    B.box([0, (HATCH.y0 + HATCH.y1) / 2, DECK + HATCH.h / 2], [HATCH.x, (HATCH.y1 - HATCH.y0) / 2, HATCH.h / 2], 'wood', -0.2, 0.01);
    B.box([0, (HATCH.y0 + HATCH.y1) / 2, DECK + HATCH.h + 0.035], [HATCH.x + 0.05, (HATCH.y1 - HATCH.y0) / 2 + 0.05, 0.035], 'canvas', 0, 0.012);
    B.sec = 'deckfit';
    for (const s of [-1, 1]) { const cx = s * KIDS.x / 2, cy = (KIDS.y0 + KIDS.y1) / 2, hx = KIDS.x / 2 - 0.02, hy = (KIDS.y1 - KIDS.y0) / 2;
      B.box([cx, cy, DECK + 0.03], [hx, hy, 0.03], 'iron', 0.8, 0.008);
      for (const e of [-1, 1]) { B.box([cx + e * hx, cy, DECK + KIDS.h / 2], [0.03, hy, KIDS.h / 2], 'wood', -0.1, 0.01); B.box([cx, cy + e * hy, DECK + KIDS.h / 2], [hx, 0.03, KIDS.h / 2], 'wood', -0.1, 0.01); } }
    // the dories: two nests of four, bows forward, on chocks. The port nest's top dory is the part (dynamic)
    B.sec = 'dory';
    for (const side of [-1, 1]) { for (let k = 0; k < NEST.n; k++) if (!(side === -1 && k === NEST.n - 1)) doryFaces(B, nestAt(side, k), side === 1 && k === NEST.n - 1);
      for (const y of [-1.3, 1.6]) B.box([side * NEST.x, NEST.y + y, DECK + 0.07], [0.55, 0.08, 0.07], 'wood', -0.3, 0.01); }
    // the cabin trunk: walls, then (role roof) its top in three pieces round the companion's slot, the skylight, the stove pipe
    B.sec = 'trunk';
    { const cy = (TRUNK.y0 + TRUNK.y1) / 2, z0 = DECK, z1 = TRUNK.top - 0.06, x = TRUNK.x;
      B.face([[-x, TRUNK.y1, z0], [x, TRUNK.y1, z0], [x, TRUNK.y1, z1], [-x, TRUNK.y1, z1]], 'house', -0.2, 0.004, [0, 1, 0]);
      for (const s of [-1, 1]) B.face([[s * x, TRUNK.y0, z0], [s * x, TRUNK.y1, z0], [s * x, TRUNK.y1, z1], [s * x, TRUNK.y0, z1]], 'house', s > 0 ? -0.3 : 0, 0.004, [s, 0, 0]);
      const yw = TRUNK.y0, wall = (xa, xb, za, zb) => B.face([[xa, yw, za], [xb, yw, za], [xb, yw, zb], [xa, yw, zb]], 'house', -0.5, 0.004, [0, -1, 0]);
      wall(-x, COMP.x0, z0, z1); wall(COMP.x1, x, z0, z1); wall(COMP.x0, COMP.x1, z0, DECK + COMP.sill);   // no lintel: the opening runs to the top
      for (const s of [-1, 1]) for (const py of [-10.9, -9.3, -7.7]) B.box([s * (x + 0.012), py, DECK + 0.58], [0.012, 0.19, 0.13], 'glass', 0, 0.03);   // the trunk's lights
      B.sec = 'trunk_roof';
      const top = (xa, xb, ya, yb) => B.box([(xa + xb) / 2, (ya + yb) / 2, TRUNK.top - 0.03], [(xb - xa) / 2, (yb - ya) / 2, 0.03], 'canvas', 0, 0.006);
      top(-x - 0.07, COMP.x0 - 0.05, TRUNK.y0 - 0.07, TRUNK.y1 + 0.07); top(COMP.x1 + 0.05, x + 0.07, TRUNK.y0 - 0.07, TRUNK.y1 + 0.07); top(COMP.x0 - 0.05, COMP.x1 + 0.05, TRUNK.y0 + COMP.slot, TRUNK.y1 + 0.07);
      B.box([0, -8.4, TRUNK.top + 0.14], [0.62, 0.78, 0.14], 'wood', 0.1, 0.01); B.box([0, -8.4, TRUNK.top + 0.29], [0.52, 0.68, 0.012], 'glass', 0.4, 0.016);
      B.prism([-1.2, -11.85], 0.09, TRUNK.top, TRUNK.top + 0.9, 6, 'iron', 0.6, 0.012); void cy; }
    // the wheel box, the wheel on its fore side, the binnacle, the bitts, the boom crutch, barrels, coils
    B.sec = 'deckfit';
    { const W = WHEEL.box; B.box([0, (W.y0 + W.y1) / 2, DECK + W.h / 2], [W.x, (W.y1 - W.y0) / 2, W.h / 2], 'wood', 0, 0.01);
      const N = 8, hub = [0, WHEEL.y, WHEEL.z]; let prev = null;
      for (let k = 0; k <= N; k++) { const a = 2 * Math.PI * k / N, p = [hub[0] + WHEEL.r * Math.cos(a), hub[1], hub[2] + WHEEL.r * Math.sin(a)];
        if (prev) B.bar(prev, p, 0.03, 'wood', 0.3, 0.03, false); if (k < N && k % 2 === 0) B.bar(hub, [hub[0] + (WHEEL.r + 0.1) * Math.cos(a), hub[1], hub[2] + (WHEEL.r + 0.1) * Math.sin(a)], 0.025, 'wood', 0.3, 0.03, false); prev = p; }
      B.bar(hub, [0, W.y0, WHEEL.z], 0.05, 'iron', 0.5, 0.02);
      B.prism([0, BINN.y], [BINN.r, BINN.r * 0.8], DECK, DECK + BINN.h, 6, 'wood', 0.2, 0.012, 'brass');
      for (const s of [-1, 1]) { B.box([s * QBITT.x, QBITT.y, DECK + 0.3], [0.09, 0.09, 0.3], 'wood', 0, 0.012); B.box([s * 3.1, 0.2, DECK + 0.25], [0.08, 0.08, 0.25], 'wood', 0, 0.012); }
      B.box([0, -18.0, DECK + 0.55], [0.08, 0.08, 0.55], 'wood', 0, 0.012); B.box([0, -18.0, DECK + 1.2], [0.5, 0.09, 0.1], 'wood', 0.2, 0.012);   // the boom crutch
      for (const x of [-1.25, -0.6, 0.6, 1.25]) barrel(B, x, TRUNK.y1 + 0.36, DECK);                                                             // bait and water, lashed to the trunk's fore end
      // a fife rail round each mast's foot: four posts and a rail, the halyards belayed and coiled down by it
      for (const k of ['fore', 'main']) { const M = MASTS[k], r = FIFE - 0.08;
        for (const sx of [-1, 1]) for (const sy of [-1, 1]) B.box([sx * r, M.y + sy * r, DECK + 0.4], [0.06, 0.06, 0.4], 'wood', 0, 0.012);
        for (const sy of [-1, 1]) B.box([0, M.y + sy * r, DECK + 0.82], [r + 0.08, 0.07, 0.04], 'wood', 0.2, 0.014);
        for (const sx of [-1, 1]) B.box([sx * r, M.y, DECK + 0.82], [0.07, r + 0.08, 0.04], 'wood', 0.2, 0.014); }
      for (const [x, y] of [[2.6, -3.2], [-2.6, -3.2], [2.7, 6.9], [-2.7, 6.9], [1.5, -14.2], [-1.6, -16.6], [3.0, -8.6], [-3.0, -8.6]]) coil(B, x, y, DECK, 0.3); }
    // the fo'c'sle head: the scuttle (its slide and boards are the leaf), the galley's stove pipe, the windlass, the pawl bitt
    B.sec = 'scuttle';
    { const z0 = FDECK, z1 = FDECK + SCUT.h, x = SCUT.x;
      B.face([[-x, SCUT.y1, z0], [x, SCUT.y1, z0], [x, SCUT.y1, z1], [-x, SCUT.y1, z1]], 'wood', -0.2, 0.01, [0, 1, 0]);
      for (const s of [-1, 1]) B.face([[s * x, SCUT.y0, z0], [s * x, SCUT.y1, z0], [s * x, SCUT.y1, z1], [s * x, SCUT.y0, z1]], 'wood', s > 0 ? -0.3 : 0, 0.01, [s, 0, 0]);
      const wall = (xa, xb, za, zb) => B.face([[xa, SCUT.y0, za], [xb, SCUT.y0, za], [xb, SCUT.y0, zb], [xa, SCUT.y0, zb]], 'wood', -0.5, 0.01, [0, -1, 0]);
      wall(-x, -SCUT.open, z0, z1); wall(SCUT.open, x, z0, z1); wall(-SCUT.open, SCUT.open, z0, FDECK + SCUT.sill); }
    B.sec = 'ffit';
    B.prism([GALLEY.x, GALLEY.y], 0.09, FDECK, FDECK + 1.0, 6, 'iron', 0.6, 0.012); B.prism([GALLEY.x, GALLEY.y], 0.15, FDECK + 1.0, FDECK + 1.12, 6, 'iron', 0.8, 0.014);
    tube(B, [-0.95, 14.9, FDECK + 0.5], [0.95, 14.9, FDECK + 0.5], 0.2, 0.2, 8, 'iron', 0.4, 0.012);
    for (const s of [-1, 1]) { B.box([s * 1.05, 14.9, FDECK + 0.4], [0.09, 0.14, 0.4], 'wood', 0, 0.012); B.box([s * 0.5, 14.9, FDECK + 0.5], [0.05, 0.26, 0.26], 'iron', 0.7, 0.014); }
    B.box([0, 16.4, FDECK + 0.55], [0.13, 0.13, 0.55], 'wood', 0, 0.012);
    for (const s of [-1, 1]) B.box([s * (wsAt(16.9) - 0.2), 16.9, sheerAt(16.9) - 0.1], [0.5, 0.1, 0.1], 'wood', 0, 0.012);   // the catheads
    for (const [x, y] of [[1.4, 13.2], [-1.4, 13.2], [-1.5, 11.6]]) coil(B, x, y, FDECK, 0.28);
    // ---- aloft: masts and topmasts, booms and gaffs with their sails furled, the bowsprit, the standing rigging ----
    for (const k of ['fore', 'main']) { const M = MASTS[k];
      B.sec = 'mast';
      B.prism([0, M.y], [0.29, 0.2], DECK, M.head, 8, 'spar', 0.2, 0.012);
      B.box([0, M.y + 0.1, M.head - 2.2], [0.45, 0.4, 0.05], 'spar', -0.3, 0.014);                               // the trestle trees
      B.prism([0, M.y + 0.34], [0.14, 0.08], M.head - 2.4, M.truck, 6, 'spar', 0.2, 0.016);
      for (let j = 0; j < 7; j++) B.prism([0, M.y], 0.33, M.boomZ + 0.9 + j * 0.42, M.boomZ + 0.98 + j * 0.42, 8, 'wood', 0.2, 0.014, false);   // the mast hoops, bunched over the furled sail
      // the boom, its jaws at the mast; the sail rolled along it; the gaff lowered on the roll, its jaws at the mast too
      B.sec = 'spar';
      const r = k === 'main' ? 0.17 : 0.14, g = [0, M.y - 0.35, M.boomZ], e = [0, M.y - 0.35 - M.boom, M.boomZ + 0.1];
      tube(B, g, e, r, r * 0.8, 8, 'spar', 0.1, 0.014);
      for (const s of [-1, 1]) B.box([s * 0.32, M.y - 0.2, M.boomZ], [0.05, 0.3, 0.09], 'spar', -0.2, 0.016);
      const rr = k === 'main' ? 0.3 : 0.25, a0 = [0, g[1] - 0.5, g[2] + r + rr * 0.9], a1 = [0, e[1] + 1.6, e[2] + r * 0.8 + rr * 0.65], gl = M.boom * 0.62;
      const g0 = [0, M.y - 0.4, a0[2] + rr + 0.16], g1 = [0, M.y - 0.4 - gl, lerp(a0[2], a1[2], gl / (a0[1] - a1[1])) + rr * 0.8 + 0.2];
      tube(B, g0, [0, g1[1] - 0.9, g1[2] + 0.12], 0.12, 0.08, 8, 'spar', 0.3, 0.022);
      for (const s of [-1, 1]) B.box([s * 0.32, M.y - 0.22, g0[2]], [0.05, 0.28, 0.08], 'spar', -0.2, 0.022);
      B.sec = 'sailroll';
      tube(B, a0, a1, rr, rr * 0.7, 10, 'sail', 0, 0.016);
      const n = k === 'main' ? 9 : 6; for (let j = 0; j < n; j++) { const f = (j + 0.5) / n, c = [0, lerp(a0[1], a1[1], f), lerp(a0[2], a1[2], f)], q = lerp(rr, rr * 0.7, f) + 0.015;
        tube(B, [c[0], c[1] - 0.05, c[2]], [c[0], c[1] + 0.05, c[2]], q, q, 10, 'rope', 0, 0.022); }   // the gaskets
      // the shrouds, three a side, hounds to deadeyes at the rail; ratlines across them; lanyards between the deadeyes
      for (const s of [-1, 1]) { const top = hounds(M, s), feet = shroudFeet(M, s), at = (j, t) => [0, 1, 2].map((i) => lerp(feet[j][i], top[i], t));
        B.sec = 'wire';
        for (let j = 0; j < 3; j++) { B.bar(at(j, 0.06), top, 0.03, 'wire', 0, 0.02, false);
          B.box(at(j, 0.012), [0.085, 0.085, 0.1], 'iron', 0.3, 0.024); B.box(at(j, 0.052), [0.085, 0.085, 0.1], 'iron', 0.3, 0.024); B.bar(at(j, 0.012), at(j, 0.052), 0.03, 'rope', -0.5, 0.022, false); }
        B.box([s * (wsAt(M.y - 0.6) + 0.12), M.y - 0.6, sheerAt(M.y - 0.6) - 0.1], [0.14, 1.15, 0.04], 'wood', -0.2, 0.014);                     // the channel
        B.sec = 'ratline';
        const span = top[2] - feet[0][2]; for (let h = 1.7; h < span * 0.86; h += 0.42) { const t = h / span; B.bar(at(0, t), at(2, t), 0.018, 'ratline', 0, 0.018, false); } } }
    B.sec = 'spar';
    tube(B, BSPRIT.a, BSPRIT.b, 0.24, 0.12, 8, 'spar', 0.2, 0.014);
    { const jb0 = [0, 16.2, FDECK + 1.5], jb1 = [0, 9.3, FDECK + 1.95]; tube(B, jb0, jb1, 0.1, 0.09, 6, 'spar', 0.1, 0.016);    // the jumbo's boom
      B.sec = 'sailroll';
      tube(B, [0, 15.8, FDECK + 1.76], [0, 10.4, FDECK + 2.12], 0.18, 0.14, 8, 'sail', 0, 0.018);
      const p = (f) => [0, lerp(BSPRIT.a[1], BSPRIT.b[1], f), lerp(BSPRIT.a[2], BSPRIT.b[2], f)]; const j0 = p(0.36), j1 = p(0.9); j0[2] += 0.38; j1[2] += 0.26;
      tube(B, j0, j1, 0.17, 0.12, 8, 'sail', 0, 0.018);
      for (const f of [0.2, 0.5, 0.8]) { const c = [0, lerp(j0[1], j1[1], f), lerp(j0[2], j1[2], f)], q = lerp(0.17, 0.12, f) + 0.015; tube(B, [0, c[1] - 0.05, c[2] - 0.012], [0, c[1] + 0.05, c[2] + 0.012], q, q, 8, 'rope', 0, 0.022); } }
    B.sec = 'wire';
    { const F = MASTS.fore, M = MASTS.main, end = BSPRIT.b;
      B.bar([0, F.y + 0.3, F.head - 2.2], [0, lerp(BSPRIT.a[1], BSPRIT.b[1], 0.3), lerp(BSPRIT.a[2], BSPRIT.b[2], 0.3) + 0.2], 0.03, 'wire', 0, 0.02, false);   // the forestay (the jumbo's)
      B.bar([0, F.y + 0.3, F.head - 0.6], [0, end[1] - 0.4, end[2] + 0.1], 0.03, 'wire', 0, 0.02, false);                                                        // the jib stay
      B.bar([0, F.y + 0.34, F.truck - 0.3], [0, end[1] - 0.1, end[2] + 0.1], 0.03, 'wire', 0, 0.02, false);                                                      // the fore topmast stay
      B.bar([0, F.y, F.head - 0.5], [0, M.y, M.head - 0.5], 0.03, 'wire', 0, 0.02, false);                                                                       // the spring stay
      B.bar([0, M.y + 0.34, M.truck - 0.3], [0, F.y + 0.3, F.head - 0.3], 0.03, 'wire', 0, 0.02, false);                                                         // the main topmast stay
      B.bar([0, end[1] - 0.3, end[2] - 0.12], [0, 17.9, 5.05], 0.035, 'iron', 0.5, 0.02, false);                                                                 // the bobstay
      for (const s of [-1, 1]) B.bar([0, end[1] - 0.5, end[2]], [s * (wsAt(16.9) + 0.25), 16.9, sheerAt(16.9) - 0.1], 0.03, 'wire', 0, 0.02, false); }           // the bowsprit shrouds, to the catheads
    // the lamps: the sidelights in the fore rigging, a stern lamp on the crutch
    B.sec = 'lamp';
    for (const s of [-1, 1]) B.box(LAMPS[s < 0 ? 'port' : 'starboard'], [0.1, 0.16, 0.14], s < 0 ? 'lamp_red' : 'lamp_green', 0.5, 0.03);
    B.box(LAMPS.stern, [0.09, 0.09, 0.12], 'brass', 0.5, 0.03);
  }
  const LAMPS = (() => { const yc = MASTS.fore.y - 0.6, f = 0.18, top = [0.22, MASTS.fore.y, MASTS.fore.head - 2.3], foot = [wsAt(yc) + 0.03, yc, sheerAt(yc) + 0.03];
    const at = (s) => [s * (lerp(foot[0], top[0], f) + 0.08), lerp(foot[1], top[1], f), lerp(foot[2], top[2], f)];
    return { port: at(-1), starboard: at(1), stern: [0, -18.0, DECK + 1.45] }; })();
  function dynamic(B, s) {
    B.sec = 'dory_out'; B.tag = TAG_DORY;
    const t = clamp01(s.dory == null ? 0 : +s.dory), O = t > 0 ? doryOut(t) : nestAt(-1, NEST.n - 1);
    doryFaces(B, O, true);
    if (t > 0.02) for (const [k, f] of [[0, -1.7], [1, 1.7]]) { B.bar([0, FALLS[k][1], springZ(FALLS[k][1])], FALLS[k], 0.03, 'wire', 0, 0.02, false); B.box(FALLS[k], [0.07, 0.07, 0.1], 'wood', 0, 0.03); B.bar(FALLS[k], [O[0], O[1] + f, O[2] + 0.5], 0.03, 'rope', 0, 0.02, false); }
    B.tag = null;
  }

  // =================================================================================================================
  // THE ROOMS (interiorFaces): every face's normal points to where it is seen from
  // =================================================================================================================
  // a room's shell. zs are heights from its sole to its deckhead: between zs[k] and zs[k+1] the room is as wide as the
  // planking's inside at zs[k], so it steps out as the ship flares and every ledge is a place for a bunk
  const stepHalf = (R, zs, k) => (y) => { let w = 0.2; for (let j = 0; j <= k; j++) w = Math.max(w, hullIn(R, y, zs[j])); return w; };
  function roomShell(B, pre, R, half, n, zs) { zs = zs || [R.sole, R.ceil];
    for (let k = 0; k + 1 < zs.length; k++) { const hk = zs.length > 2 ? stepHalf(R, zs, k) : half, hn = k + 2 < zs.length ? stepHalf(R, zs, k + 1) : null;
      for (let i = 0; i < n; i++) { const ya = lerp(R.y0, R.y1, i / n), yb = lerp(R.y0, R.y1, (i + 1) / n), wa = hk(ya), wb = hk(yb);
        if (k === 0) { B.sec = pre + '_floor'; B.face([[-wa, ya, R.sole], [wa, ya, R.sole], [wb, yb, R.sole], [-wb, yb, R.sole]], 'r_sole', (i % 2) ? 0 : 0.15, 0, [0, 0, 1]); }
        B.sec = pre + '_lining';
        for (const s of [-1, 1]) { B.face([[s * wa, ya, zs[k]], [s * wb, yb, zs[k]], [s * wb, yb, zs[k + 1]], [s * wa, ya, zs[k + 1]]], 'r_wall', -0.3, 0, [-s, 0, 0]);
          if (hn) B.face([[s * wa, ya, zs[k + 1]], [s * wb, yb, zs[k + 1]], [s * hn(yb), yb, zs[k + 1]], [s * hn(ya), ya, zs[k + 1]]], 'r_wall', 0.2, 0, [0, 0, 1]); } }
      B.sec = pre + '_lining';
      const w0 = hk(R.y0), w1 = hk(R.y1);
      B.face([[-w0, R.y0, zs[k]], [w0, R.y0, zs[k]], [w0, R.y0, zs[k + 1]], [-w0, R.y0, zs[k + 1]]], 'r_wall', 0, 0, [0, 1, 0]);
      B.face([[-w1, R.y1, zs[k]], [w1, R.y1, zs[k]], [w1, R.y1, zs[k + 1]], [-w1, R.y1, zs[k + 1]]], 'r_wall', -0.6, 0, [0, -1, 0]); }
  }
  const BERTHS = [];   // { id, room, level, side, y0, y1, x0, x1, top, deckhead }
  // a berth: a box (or, in a tier, a board on the ship's side), a mattress, a pillow at its head. along 'y' it lies
  // fore and aft with its head forward; along 'x' it lies athwartships with its head to port
  function berth(B, pre, id, R, xa, xb, y0, y1, top, deckhead, along, slab) {
    B.sec = pre + '_fit';
    if (slab) B.box([(xa + xb) / 2, (y0 + y1) / 2, top - 0.13], [(xb - xa) / 2, (y1 - y0) / 2, 0.03], 'r_wood', -0.2, 0.004);
    else B.box([(xa + xb) / 2, (y0 + y1) / 2, (R.sole + top - 0.1) / 2], [(xb - xa) / 2, (y1 - y0) / 2, (top - 0.1 - R.sole) / 2], 'r_wood', -0.2, 0.004);
    B.box([(xa + xb) / 2, (y0 + y1) / 2, top - 0.05], [(xb - xa) / 2 - 0.03, (y1 - y0) / 2 - 0.03, 0.05], 'r_cloth', 0.2, 0.008);
    if (along === 'x') B.box([xa + 0.25, (y0 + y1) / 2, top + 0.04], [0.16, (y1 - y0) / 2 - 0.1, 0.04], 'r_pillow', 0.3, 0.012);
    else B.box([(xa + xb) / 2, y1 - 0.25, top + 0.04], [Math.max(0.08, (xb - xa) / 2 - 0.1), 0.16, 0.04], 'r_pillow', 0.3, 0.012);
    if (!BERTHS.some((b) => b.id === id)) BERTHS.push({ id, pre, x0: q3(xa), x1: q3(xb), y0, y1, top, deckhead, along, tier: slab ? (top - R.sole > 1 ? 'upper' : 'lower') : null }); }
  // the fo'c'sle's bunks: two tiers down each side, each against the planking at its own height
  const FOC_Z = [ROOM.focsle.sole, ROOM.focsle.sole + 0.32, ROOM.focsle.sole + 1.12, ROOM.focsle.ceil], TIER = { lower: 0.5, upper: 1.3, width: 0.68, y0: 10.25, len: 1.85, gap: 0.05, n: 3 };
  const bunkOut = (ya, yb, top) => Math.min(hullIn(ROOM.focsle, ya, top - 0.16), hullIn(ROOM.focsle, yb, top - 0.16)) - 0.02;
  const bunkIn = (ya, yb, top) => Math.max(0.1, bunkOut(ya, yb, top) - TIER.width);
  function tierBerth(B, id, side, ya, yb, top, deckhead, board) { const R = ROOM.focsle, xo = bunkOut(ya, yb, top), xi = bunkIn(ya, yb, top);
    berth(B, 'focsle', id, R, side > 0 ? xi : -xo, side > 0 ? xo : -xi, ya, yb, top, deckhead, 'y', true);
    if (board) B.box([side * (xi + 0.02), (ya + yb) / 2, top - 0.02], [0.02, (yb - ya) / 2, 0.14], 'r_wood', 0.1, 0.006); }   // the bunk board
  function ladder(B, pre, x, yTop, yFoot, zTop, zFoot) { B.sec = pre + '_fit';
    for (const s of [-1, 1]) B.bar([x + s * 0.22, yTop, zTop], [x + s * 0.22, yFoot, zFoot + 0.05], 0.03, 'r_wood', 0, 0.02);
    for (let k = 1; k <= 4; k++) { const f = k / 5; B.box([x, lerp(yTop, yFoot, f), lerp(zTop, zFoot, f)], [0.22, 0.07, 0.02], 'r_wood', 0.3, 0.02); } }
  function buildRooms(B) {
    // ---- the after cabin: under the side decks its full width, and up into the trunk ----
    { const R = ROOM.cabin, h = HALF.cabin; roomShell(B, 'cabin', R, h, 4);
      B.sec = 'cabin_lining';
      const x = TRUNK.x - 0.1, ya = TRUNK.y0 + 0.1, yb = TRUNK.y1 - 0.1, z0 = R.ceil, z1 = R.top;
      for (const s of [-1, 1]) B.face([[s * x, ya, z0], [s * x, yb, z0], [s * x, yb, z1], [s * x, ya, z1]], 'r_white', -0.2, 0, [-s, 0, 0]);
      B.face([[-x, ya, z0], [x, ya, z0], [x, ya, z1], [-x, ya, z1]], 'r_white', 0, 0, [0, 1, 0]); B.face([[-x, yb, z0], [x, yb, z0], [x, yb, z1], [-x, yb, z1]], 'r_white', -0.5, 0, [0, -1, 0]);
      { const w = h(-7.1) - 0.02; berth(B, 'cabin', 'berth_cabin_port', R, -w, -0.2, -7.12, -6.34, R.sole + 0.6, R.ceil, 'x'); berth(B, 'cabin', 'berth_cabin_star', R, 0.2, w, -7.12, -6.34, R.sole + 0.6, R.ceil, 'x'); }
      B.sec = 'cabin_fit';
      B.box([0, -9.1, R.sole + 0.36], [0.05, 0.05, 0.36], 'r_wood', -0.3, 0.004); B.box([0, -9.1, R.sole + 0.74], [0.35, 0.7, 0.025], 'r_wood', 0.3, 0.008);   // the table
      B.box([-1.2, -11.85, R.sole + 0.35], [0.3, 0.26, 0.35], 'r_iron', 0.6, 0.006); B.prism([-1.2, -11.85], 0.07, R.sole + 0.7, R.top - 0.02, 6, 'r_iron', 0.6, 0.008, false);   // the stove and its pipe
      { const w = Math.min(h(-11.2), h(-7.6)) - 0.02; for (const s of [-1, 1]) B.box([s * (w - 0.3), -9.4, R.sole + 0.22], [0.3, 1.8, 0.22], 'r_wood', -0.1, 0.004); }   // the settee lockers down each side
      ladder(B, 'cabin', (COMP.x0 + COMP.x1) / 2, -12.2, -11.6, DECK - 0.15, R.sole); }
    // ---- the fo'c'sle: the galley at its after end, twelve bunks in two tiers down the sides, the scuttle's ladder ----
    { const R = ROOM.focsle; roomShell(B, 'focsle', R, null, 12, FOC_Z);
      for (const s of [-1, 1]) for (let j = 0; j < TIER.n; j++) { const ya = TIER.y0 + j * (TIER.len + TIER.gap), yb = ya + TIER.len, nm = 'berth_focsle_' + (s < 0 ? 'port' : 'star') + '_' + (j + 1);
        tierBerth(B, nm + '_lower', s, ya, yb, R.sole + TIER.lower, R.sole + TIER.upper - 0.16, false); tierBerth(B, nm + '_upper', s, ya, yb, R.sole + TIER.upper, R.ceil, true); }
      B.sec = 'focsle_fit';
      B.box([GALLEY.x, GALLEY.y, R.sole + 0.4], [0.3, 0.28, 0.4], 'r_iron', 0.6, 0.006); B.box([GALLEY.x, GALLEY.y, R.sole + 0.82], [0.33, 0.31, 0.02], 'r_iron', 1.2, 0.008);   // the galley stove
      B.prism([GALLEY.x, GALLEY.y + 0.12], 0.07, R.sole + 0.84, R.ceil - 0.02, 6, 'r_iron', 0.6, 0.008, false);
      B.box([GALLEY.x - 0.05, GALLEY.y - 0.1, R.sole + 0.93], [0.12, 0.12, 0.09], 'r_iron', 1.6, 0.01);                                                                          // the kettle
      B.box([-GALLEY.x, GALLEY.y, R.sole + 0.45], [0.32, 0.28, 0.45], 'r_wood', -0.1, 0.006); B.box([-GALLEY.x, GALLEY.y, R.sole + 0.92], [0.34, 0.3, 0.02], 'r_pine', 0.3, 0.008); // the cook's dresser
      ladder(B, 'focsle', 0, SCUT.y0 + 0.15, 11.05, FDECK - 0.15, R.sole); }
    // ---- the fish hold: pens of pound boards either side of a centre alley, salt and fish in them, the foremast ----
    { const R = ROOM.hold, h = HALF.hold; roomShell(B, 'hold', R, h, 8);
      B.sec = 'hold_fit';
      const ys = [-3.5, -1.1, 1.3, 3.7, 6.1, 8.6];
      for (let i = 0; i + 1 < ys.length; i++) { const ya = ys[i], yb = ys[i + 1], w = Math.min(h(ya), h(yb)) - 0.03;
        for (const s of [-1, 1]) { B.box([s * 0.55, (ya + yb) / 2, R.sole + 0.5], [0.035, (yb - ya) / 2, 0.5], 'r_pine', -0.2, 0.004);
          if (i > 0) B.box([s * (0.55 + w) / 2, ya, R.sole + 0.5], [(w - 0.55) / 2, 0.035, 0.5], 'r_pine', 0, 0.004);
          const fill = [['r_salt', 0.75], ['r_fish', 0.55], ['r_salt', 0.35], ['r_fish', 0.8], ['r_salt', 0.6]][(i + (s > 0 ? 2 : 0)) % 5];
          B.box([s * (0.59 + w - 0.02) / 2, (ya + yb) / 2, R.sole + fill[1] / 2], [(w - 0.02 - 0.59) / 2, (yb - ya) / 2 - 0.05, fill[1] / 2], fill[0], 0.2, 0.002); } }
      B.prism([0, MASTS.fore.y], 0.3, R.sole, R.ceil, 8, 'r_wood', 0.3, 0.006, false);
      ladder(B, 'hold', 0, 5.9, 5.3, R.ceil - 0.02, R.sole); }
  }

  const PAINTS = [
    { id: 'banker-black', label: 'BANKER BLACK', note: 'A black hull, a yellow sheer stripe, a red bottom, white bulwarks and trunk, buff dories.', hull: BLACK, stripe: OCHRE, bottom: RED, inside: WHITE, dory: BUFF, dgun: GREEN },
    { id: 'white-stripe', label: 'WHITE STRIPE', note: 'A black hull with a white stripe, a green bottom, buff bulwarks.', hull: BLACK, stripe: WHITE, bottom: GREEN, inside: BUFF, dory: BUFF, dgun: GREEN },
    { id: 'squall-grey', label: 'SQUALL GREY', note: 'A grey hull, a white stripe, a red bottom: a banker in her old age.', hull: GREY, stripe: WHITE, bottom: RED, inside: WHITE, dory: BUFF, dgun: RED },
    { id: 'spruce-green', label: 'SPRUCE GREEN', note: 'A dark green hull, a yellow stripe, a red bottom, white inside, white dories.', hull: GREEN, stripe: OCHRE, bottom: RED, inside: WHITE, dory: WHITE, dgun: GREEN },
  ];
  const mats = (P) => ({ hull: { ramp: P.hull, off: 0, dith: 0 }, stripe: { ramp: P.stripe, off: 1, dith: 0 }, bottom: { ramp: P.bottom, off: 0, dith: 0 }, bulwark: { ramp: P.inside, off: 0, dith: 0 }, house: { ramp: P.inside, off: 0, dith: 0 },
    rail: { ramp: OAK, off: 0, dith: 0 }, deck: { ramp: PINE, off: 1, dith: 0 }, deck2: { ramp: PINE, off: 0, dith: 0 }, wale: { ramp: P.hull, off: 1, dith: 0 }, ratline: { ramp: MOTO, off: 0, dith: 0 }, wood: { ramp: OAK, off: -1, dith: 0 }, door: { ramp: OAK, off: 0, dith: 0 }, canvas: { ramp: GREY, off: 1, dith: 0 }, glass: { ramp: GLAS, off: 0, dith: 0 },
    spar: { ramp: OAK, off: 1, dith: 0 }, sail: { ramp: CREAM, off: -2, dith: 0 }, rope: { ramp: ROPE, off: -1, dith: 0 }, wire: { ramp: MOTO, off: -1, dith: 0 }, iron: { ramp: IRON, off: -2, dith: 0 }, brass: { ramp: OCHRE, off: 1, dith: 0 },
    dory: { ramp: P.dory, off: 0, dith: 0 }, dory_in: { ramp: P.dory, off: -1, dith: 0 }, dory_gun: { ramp: P.dgun, off: 1, dith: 0 }, lamp_red: { ramp: RED, off: 2, dith: 0 }, lamp_green: { ramp: GREEN, off: 2, dith: 0 },
    r_sole: { ramp: WOOD, off: 0, dith: 0 }, r_wall: { ramp: WOOD, off: 1, dith: 0 }, r_white: { ramp: WHITE, off: 0, dith: 0 }, r_wood: { ramp: OAK, off: -1, dith: 0 }, r_pine: { ramp: PINE, off: 0, dith: 0 }, r_cloth: { ramp: GREY, off: 1, dith: 0 },
    r_pillow: { ramp: CREAM, off: 0, dith: 0 }, r_iron: { ramp: IRON, off: -2, dith: 0 }, r_salt: { ramp: WHITE, off: -1, dith: 0 }, r_fish: { ramp: GREY, off: 2, dith: 0 } });
  const SECTIONS = { shell: ['hull', 'shell'], bulwark: ['hull', 'lining'], rail: ['hull', 'trim'], deck: ['main_deck', 'floor'], stairs: ['main_deck', 'fit'], hatch: ['main_deck', 'part'], dory: ['main_deck', 'part'], dory_out: ['main_deck', 'part'],
    trunk: ['house', 'wall'], trunk_roof: ['house', 'roof'], cabin_leaf: ['house', 'roof'], deckfit: ['main_deck', 'fit'], fdeck: ['top', 'floor'], fbreak: ['top', 'wall'], scuttle: ['top', 'wall'], scuttle_leaf: ['top', 'wall'], ffit: ['top', 'fit'],
    mast: ['rigging', 'rig'], spar: ['rigging', 'rig'], sailroll: ['rigging', 'rig'], wire: ['rigging', 'rig'], ratline: ['rigging', 'rig'], lamp: ['rigging', 'fit'],
    cabin_floor: ['house', 'floor'], cabin_lining: ['house', 'lining'], cabin_fit: ['house', 'fit'], focsle_floor: ['foredeck', 'floor'], focsle_lining: ['foredeck', 'lining'], focsle_fit: ['foredeck', 'fit'],
    hold_floor: ['below', 'floor'], hold_lining: ['below', 'lining'], hold_fit: ['below', 'fit'] };
  const STATES = { dory: '0..1: the port nest’s top dory: 0 nested, 0.25 lifted off the nest, 0.6 swung out over the rail, 1 hanging on its falls just over the water (tag ' + TAG_DORY + ')',
    doorOpen: '0..1 (render option; the leaves are doorFaces(t)): the cabin door swings, the fo’c’sle slide runs forward' };

  const PAINT_BY = {}; PAINTS.forEach((p) => { PAINT_BY[p.id] = p; });
  const DEFAULT_SCHEME = 'banker-black', _mc = {};
  function matsFor(id) { if (id && typeof id === 'object') id = id.scheme != null ? id.scheme : id.paint;
    const key = PAINT_BY[id] ? id : DEFAULT_SCHEME; if (_mc[key]) return _mc[key];
    const T = tableOf(mats(PAINT_BY[key])); T.scheme = key; return (_mc[key] = T); }
  const SB = Builder(); build(SB); const F = SB.out;
  const RB = Builder(); buildRooms(RB); const RF = RB.out;
  function tagged(f, it) { const t = SECTIONS[f.sec]; if (!t) throw new Error(RIG_FILE + ': no section ' + f.sec);
    const o = { v: f.v.map((p) => p.slice()), mat: f.mat, b: f.b, db: f.db, lv: LV[t[0]], ro: RO[t[1]], it: !!it }; if (f.tag != null) o.tag = f.tag; return o; }
  const stateOf = (o) => (o && typeof o === 'object') ? o : {};
  function dyn(s) { const B = Builder(); dynamic(B, s); return B.out; }
  const _F = F.map((f) => tagged(f, false)), _R = RF.map((f) => tagged(f, true));
  function faceList(state, tower) { const out = _F.map((f) => Object.assign({}, f, { v: f.v.map((p) => p.slice()) })); for (const f of dyn(stateOf(state))) out.push(tagged(f, false)); return out; }
  function partFaces(id, state) { if (id === 'spars') return _F.filter((f) => f.lv === LV.rigging).map((f) => Object.assign({}, f, { v: f.v.map((p) => p.slice()) }));
    return id === 'dory' ? dyn(stateOf(state)).filter((f) => f.tag === TAG_DORY).map((f) => tagged(f, false)) : []; }
  const interiorFaces = () => _R.map((f) => Object.assign({}, f, { v: f.v.map((p) => p.slice()) }));
  function doorFaces(t) { const B = Builder(); leafFaces(B, t); return B.out.map((f) => tagged(f, false)); }
  // every room vertex inside the shell: inside the planking at its height, over the keel, and under its own deckhead
  // (the trunk's inside for the cabin's upper part)
  function fitCheck(tol) { tol = tol == null ? 0.01 : tol; let outside = 0, worst = 0, worstAt = null, vertices = 0;
    for (const f of _R) { const lvl = f.lv === LV.house ? 'cabin' : f.lv === LV.foredeck ? 'focsle' : 'hold', R = ROOM[lvl];
      for (const p of f.v) { vertices++; const u = X.uOf(p[1]); let over = 0;
        const top = lvl === 'cabin' ? R.top : R.ceil;
        over = Math.max(over, p[2] - top, R.sole - p[2] - 0.001);
        if (lvl === 'cabin' && p[2] > R.ceil + 1e-9) over = Math.max(over, Math.abs(p[0]) - (TRUNK.x - 0.05), (TRUNK.y0 + 0.05) - p[1], p[1] - (TRUNK.y1 - 0.05));
        else over = Math.max(over, Math.abs(p[0]) - X.halfAtZ(u, p[2], 1), (lvl === 'cabin' ? R.y0 : R.y0) - p[1] - 0.001, p[1] - R.y1 - 0.001);
        if (over > tol) outside++; if (over > worst) { worst = over; worstAt = v3(p); } } }
    return { tol, faces: _R.length, vertices, outside, worst: q4(Math.max(0, worst)), worstAt: worst > tol ? worstAt : null }; }
  const CUTAWAY = { ghost: { deck: [], cabin: ['house:roof'], focsle: ['top'], hold: ['main_deck:part'] }, gate: { deck: [], cabin: ['house:roof'], focsle: ['top'], hold: ['main_deck:part'] },
    shows: { deck: null, cabin: 'house', focsle: 'foredeck', hold: 'below' },
    note: 'gate lists are complete lift sets in ghost’s vocabulary (whole levels, or level:role). Under cabin the trunk’s top lifts with its skylight, slide and stove pipe, and the after cabin is drawn. Under focsle the fo’c’sle head lifts ' +
      'with the windlass and the scuttle, and the fo’c’sle is drawn. Under hold the hatch and the dories lift and the fish hold is drawn under the deck. The hull, the decks, the masts and everything aloft never lift: a room is drawn over them.' };
  const LEVELS = [
    { id: 'main_deck', deck: 'deck', sole: DECK, ceil: null, kind: 'open', soleZ: DECK, ceilingZ: null, ceiling: { kind: 'open', lid: null, note: 'the working deck, stern to the break of the fo’c’sle at y ' + BREAK_Y + ': sky, under the booms' } },
    { id: 'top', deck: 'focsle_head', sole: FDECK, ceil: null, kind: 'open', soleZ: FDECK, ceilingZ: null, ceiling: { kind: 'open', lid: null, note: 'the fo’c’sle head, ' + q3(FDECK - DECK) + ' m over the deck: sky' } },
    { id: 'house', deck: 'cabin', sole: ROOM.cabin.sole, ceil: ROOM.cabin.top, kind: 'hard', soleZ: ROOM.cabin.sole, ceilingZ: ROOM.cabin.top,
      ceiling: { kind: 'hard', lid: 'house:roof', z: ROOM.cabin.top, of: 'the trunk’s top: ' + q3(ROOM.cabin.top - ROOM.cabin.sole) + ' m clear under it, ' + q3(ROOM.cabin.ceil - ROOM.cabin.sole) + ' m under the side decks, where the berths are' } },
    { id: 'foredeck', deck: 'focsle', sole: ROOM.focsle.sole, ceil: ROOM.focsle.ceil, kind: 'hard', soleZ: ROOM.focsle.sole, ceilingZ: ROOM.focsle.ceil,
      ceiling: { kind: 'hard', lid: 'top', z: ROOM.focsle.ceil, of: 'the fo’c’sle head’s beams: ' + q3(ROOM.focsle.ceil - ROOM.focsle.sole) + ' m clear' } },
    { id: 'below', deck: 'hold', sole: ROOM.hold.sole, ceil: ROOM.hold.ceil, kind: 'hard', soleZ: ROOM.hold.sole, ceilingZ: ROOM.hold.ceil,
      ceiling: { kind: 'hard', lid: 'main_deck', z: ROOM.hold.ceil, of: 'the main deck’s beams: ' + q3(ROOM.hold.ceil - ROOM.hold.sole) + ' m clear. The deck does not lift; the hold is drawn over it under cut key hold' } }];
  function geometry() { const doors = doorSpecs();
    return { schema: 'hidden-harbours/hull-geometry@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, units: 'metres', frame: FRAME,
      ids: Object.assign({}, LV), roles: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice(), dwlZ: DWL,
      levels: JSON.parse(JSON.stringify(LEVELS)), cutaway: JSON.parse(JSON.stringify(CUTAWAY)), door: doors[0], doors,
      parts: [{ id: 'dory', group: 'tag', tag: TAG_DORY, state: 'dory', lv: 'main_deck', ro: 'part', nested: v3(nestAt(-1, NEST.n - 1)), over: v3(doryOut(1)), falls: FALLS.map(v3), length: DORY_L,
        note: 'the port nest’s top dory and, once it has left the nest, its two falls. Her lines are doryIsoRig.js’s. Seven more lie nested: three under her and four to starboard (fixed).' },
        { id: 'spars', group: 'level', level: 'rigging', lv: 'rigging', ro: 'rig', note: 'everything aloft: partFaces(\'spars\') is the rigging level whole, render(dir, { only: \'spars\' }) paints it alone and { only: \'hull\' } paints her without it. No face of it moves.' },
        { id: 'wheel', group: 'fixed', lv: 'main_deck', ro: 'fit', hub: v3([0, WHEEL.y, WHEEL.z]), axis: [0, 1, 0], radius: WHEEL.r, note: 'the wheel on the fore side of the wheel box. Fixed: there is no steer state.' }],
      states: Object.assign({}, STATES),
      spars: { masts: { fore: MASTS.fore, main: MASTS.main }, bowsprit: { heel: v3(BSPRIT.a), end: v3(BSPRIT.b) }, sails: 'furled only: foresail, mainsail, jumbo, jib', lamps: { port: v3(LAMPS.port), starboard: v3(LAMPS.starboard), stern: v3(LAMPS.stern) } } };
  }
  const poseOf = (opts) => { const rk = opts.rock ? rockMotion(opts.frame || 0) : { roll: 0, pitch: 0, heave: 0 };
    return Object.assign({}, opts, { roll: (opts.roll || 0) + rk.roll, pitch: (opts.pitch || 0) + rk.pitch, heave: (opts.heave || 0) + rk.heave }); };
  // opts.only: 'hull' draws her without the rigging level, 'spars' the rigging level alone (masts, spars, furled
  // sails, standing rigging, lamps): the two pictures a bake can take if it carries her spars as a part of their own
  function render(dir, opts) { opts = (typeof opts === 'number') ? { elev: opts } : (opts || {});
    let faces = faceList(opts).concat(doorFaces(opts.doorOpen || 0));
    if (opts.only === 'hull') faces = faces.filter((f) => f.lv !== LV.rigging); else if (opts.only === 'spars') faces = faces.filter((f) => f.lv === LV.rigging);
    return _toRGBA(_paint(faces, Object.assign(poseOf(opts), { dir }), matsFor(opts), CELL), CELL); }
  // the cutaway: the exterior less what the key lifts, and the level it shows drawn over it. A room face is kept
  // when the camera is on the side its normal points to: the near walls drop out and the room is seen into
  function renderCut(dir, key, opts) { opts = (typeof opts === 'number') ? { elev: opts } : (opts || {});
    if (!Object.prototype.hasOwnProperty.call(CUTAWAY.gate, key)) throw new Error('renderCut: no cut key ' + key);
    const lifted = liftSet(CUTAWAY.gate[key]), P = Object.assign(poseOf(opts), { dir }), shows = CUTAWAY.shows[key];
    let faces = faceList(opts).concat(doorFaces(opts.doorOpen || 0)).filter((f) => !lifted(f));
    if (shows != null) { const Bc = camBasis(P), lv = LV[shows];
      for (const f of _R) { if (f.lv !== lv) continue; const rv = f.v.map(([x, y, z]) => projVert(x, y, z, Bc, CELL)), n = normal(rv[0], rv[1], rv[2]);
        if (-n[1] * Bc.ce + n[2] * Bc.se <= 1e-6) continue; faces.push(Object.assign({}, f, { near: 90 })); } }
    return _toRGBA(_paint(faces, P, matsFor(opts), CELL), CELL); }

  // ---- the walk -----------------------------------------------------------------------------------------------
  const walkOf = function () {
    const R = WALK.radius, mm = (v) => Math.floor(v * 1000 + 1e-6) / 1000, rect = (x0, x1, y0, y1) => [[q3(x0), q3(y0)], [q3(x1), q3(y0)], [q3(x1), q3(y1)], [q3(x0), q3(y1)]];
    const grow = (x0, x1, y0, y1) => rect(x0 - R, x1 + R, y0 - R, y1 + R);
    const outline = (ya, yb, n, half) => { const rows = []; for (let i = 0; i <= n; i++) { const y = q3(ya + (yb - ya) * i / n); rows.push([Math.max(0.05, mm(half(y))), y]); }
      return rows.map((r) => [r[0], r[1]]).concat(rows.slice().reverse().map((r) => [-r[0], r[1]])); };
    const inset = (z) => (y) => Math.min(deckHalf(y - R, z), deckHalf(y, z), deckHalf(y + R, z)) - R - 0.02;
    const doors = doorSpecs(), cdx = (COMP.x0 + COMP.x1) / 2, AFT = -18.2;
    const main = { id: 'main_deck', cut: 'deck', z: DECK, poly: outline(AFT, BREAK_Y - R - 0.02, 28, inset(DECK)),
      holes: [grow(-WHEEL.box.x, WHEEL.box.x, WHEEL.box.y0, WHEEL.y + 0.05), grow(-BINN.r, BINN.r, BINN.y - BINN.r, BINN.y + BINN.r), grow(-TRUNK.x, TRUNK.x, TRUNK.y0, MASTS.main.y + FIFE),
        grow(NEST.x - 0.8, NEST.x + 0.8, NEST.y - DORY_L / 2, NEST.y + DORY_L / 2), grow(-NEST.x - 0.8, -NEST.x + 0.8, NEST.y - DORY_L / 2, NEST.y + DORY_L / 2), grow(-HATCH.x, HATCH.x, KIDS.y0, HATCH.y1),
        grow(-FIFE, FIFE, MASTS.fore.y - FIFE, MASTS.fore.y + FIFE)],
      note: 'the working deck inside the bulwarks, from abaft the wheel to the break of the fo’c’sle. Holes, aft to forward: the wheel and its box; the binnacle; the cabin trunk with the barrels at its fore end and the mainmast’s fife rail (one hole); ' +
        'the two dory nests (a ' + q3(2 * (NEST.x - 0.8 - R)) + ' m lane between them); the gurry kids and the fish hatch (one hole); the foremast’s fife rail. The coils of line lie flat and are walked over. The booms are ' +
        q3(MASTS.fore.boomZ - DECK) + ' m and more over the deck: clear of a standing figure.' };
    const head = { id: 'focsle_head', cut: 'deck', z: FDECK, poly: outline(BREAK_Y + R + 0.02, 14.2, 8, inset(FDECK)), holes: [grow(-SCUT.x, SCUT.x, SCUT.y0, SCUT.y1), grow(GALLEY.x - 0.09, GALLEY.x + 0.09, GALLEY.y - 0.09, GALLEY.y + 0.09)],
      note: 'the fo’c’sle head from the break to the windlass. Holes: the scuttle; the galley’s stove pipe.' };
    const stair = (id, s) => ({ id, cut: 'deck', kind: 'stair', ramp: { axis: 'y', a0: q3(BREAK_Y - 0.96), a1: BREAK_Y, z0: DECK, z1: FDECK }, zMid: q3((DECK + FDECK) / 2), cutHi: 'deck', cutLo: 'deck',
      poly: s > 0 ? rect(1.48, 1.72, BREAK_Y - 1.2, BREAK_Y + 0.4) : rect(-1.72, -1.48, BREAK_Y - 1.2, BREAK_Y + 0.4), holes: [],
      note: 'four steps up the break to the fo’c’sle head, on the ' + (s > 0 ? 'starboard' : 'port') + ' side: the ramp carries the walker; the feet on the treads wait on the stair clips' });
    const cabinDoorway = { id: 'cabin_companion', cut: 'deck', z: DECK, poly: rect(cdx - 0.12, cdx + 0.12, TRUNK.y0 - R - 0.1, TRUNK.y0 + 0.2), holes: [], door: 'cabin_companion',
      note: 'into the cabin companion: a wall while the slide is shut, passable from doorOpen ' + doors[0].clearAt + ' (interact cabin_companion). There is no lintel and the slot is open overhead: the walker goes in upright over a ' + COMP.sill + ' m sill.' };
    const cabinLadder = { id: 'cabin_ladder', cut: 'cabin', kind: 'ladder', ramp: { axis: 'y', a0: q3(TRUNK.y0 + 0.2), a1: -11.6, z0: DECK, z1: ROOM.cabin.sole }, zMid: q3((DECK + ROOM.cabin.sole) / 2), cutHi: 'deck', cutLo: 'cabin',
      poly: rect(cdx - 0.12, cdx + 0.12, TRUNK.y0 + 0.15, -11.45), holes: [], note: 'the companion ladder down into the after cabin, descending forward under the open slot: the walker’s head is below the trunk’s top before the slot ends. ' +
        q3(ROOM.cabin.top - ROOM.cabin.sole) + ' m clear at its foot. The ramp carries the walker; the rungs wait on a ladder clip' };
    const cabinSole = { id: 'cabin_sole', cut: 'cabin', z: ROOM.cabin.sole, headroom: q3(ROOM.cabin.top - ROOM.cabin.sole), poly: rect(-1.35, 1.35, -11.45, -7.37), holes: [grow(-0.35, 0.35, -9.8, -8.4)],
      note: 'the after cabin’s sole between the berths and lockers, under the trunk: ' + q3(ROOM.cabin.top - ROOM.cabin.sole) + ' m clear. Hole: the table.' };
    const scutDoorway = { id: 'focsle_scuttle', cut: 'deck', z: FDECK, poly: rect(-0.12, 0.12, SCUT.y0 - R - 0.1, SCUT.y0 + 0.15), holes: [], door: 'focsle_scuttle',
      note: 'into the scuttle: a wall while the slide is shut, passable from doorOpen ' + doors[1].clearAt + ' (interact focsle_scuttle). No lintel, the top open: the walker goes in upright over a ' + SCUT.sill + ' m sill.' };
    const focLadder = { id: 'focsle_ladder', cut: 'focsle', kind: 'ladder', ramp: { axis: 'y', a0: q3(SCUT.y0 + 0.15), a1: 11.05, z0: FDECK, z1: ROOM.focsle.sole }, zMid: q3((FDECK + ROOM.focsle.sole) / 2), cutHi: 'deck', cutLo: 'focsle',
      poly: rect(-0.12, 0.12, SCUT.y0 + 0.1, 11.2), holes: [], note: 'the scuttle’s ladder down into the fo’c’sle, descending forward under the open scuttle. ' + q3(ROOM.focsle.ceil - ROOM.focsle.sole) + ' m clear at its foot' };
    const FOC_FWD = 13.9, lowIn = (y) => bunkIn(y, y, ROOM.focsle.sole + TIER.lower), focHalf = (y) => (y < TIER.y0 - R ? GALLEY.x - 0.33 : Math.min(lowIn(y - R), lowIn(y), lowIn(y + R))) - R;
    const focSole = { id: 'focsle_sole', cut: 'focsle', z: ROOM.focsle.sole, headroom: q3(ROOM.focsle.ceil - ROOM.focsle.sole), poly: outline(ROOM.focsle.y0 + R + 0.05, FOC_FWD, 9, (y) => Math.max(0.06, focHalf(y))), holes: [],
      note: 'the fo’c’sle’s sole: between the stove and the dresser at its after end, then the lane between the bunk boards, narrowing into the bows. ' + q3(ROOM.focsle.ceil - ROOM.focsle.sole) + ' m clear under the beams' };
    const areas = [main, stair('break_steps_star', 1), stair('break_steps_port', -1), head, cabinDoorway, cabinLadder, cabinSole, scutDoorway, focLadder, focSole];
    const helm = [0.85, WHEEL.y + 0.05, DECK];
    const berths = BERTHS.map((b) => Object.assign({ id: b.id, interact: b.id, room: b.pre, topZ: q3(b.top), deckheadZ: q3(b.deckhead), poly: rect(b.x0, b.x1, b.y0, b.y1) },
      b.along === 'x' ? { kind: 'midberth', head: 'port', lies: 'athwartships' } : { kind: 'side', head: 'fwd', lies: 'fore and aft', tier: b.tier }));
    const reachOf = (b) => { const side = (b.x0 + b.x1) / 2 > 0 ? 1 : -1, ym = (b.y0 + b.y1) / 2;
      if (b.pre === 'cabin') return { area: 'cabin_sole', p: { x: q3(side * 0.9), y: -7.37, z: ROOM.cabin.sole } };
      const y = Math.min(FOC_FWD - 0.1, ym); return { area: 'focsle_sole', p: { x: q3(side * Math.max(0, focHalf(y) - 0.02)), y: q3(y), z: ROOM.focsle.sole } }; };
    const decks = {}; for (const l of LEVELS) decks[l.id] = Object.assign({ deck: l.deck, kind: l.kind, soleZ: l.sole, ceilZ: l.ceil }, l.kind === 'open' ? { open: true } : {});
    const fc = fitCheck();
    return { schema: 'hidden-harbours/hull-walk@1', rig: RIG_FILE, exportSymbol: EXPORT_SYMBOL, hull: HULL_ID, label: LABEL, kind: 'ship',
      units: 'metres', frame: FRAME, loa_m: q3(L), beam_m: q3(2 * Math.max.apply(null, X.T.map((t) => t[0]))), DWL, cockpitZ: COCKPIT_Z,
      cell: { W: CELL.W, H: CELL.H, pivot: { x: CELL.cx, y: CELL.cy }, pxPerM: PX, defaultElev: DEFAULT_ELEV, order: ORDER.slice() },
      tags: { lv: Object.assign({}, LV), ro: Object.assign({}, RO), ghostRoles: GHOST_ROLES.slice() },
      walk: { radius: WALK.radius, stepTol: WALK.stepTol, rule: RULE, spawn: { x: 2.9, y: -3.6, area: 'main_deck' }, areas },
      house: { door: doors[0], doors, rooms: [{ level: 'house', name: 'the after cabin', soleZ: ROOM.cabin.sole, ceilingZ: ROOM.cabin.top }, { level: 'foredeck', name: 'the fo’c’sle', soleZ: ROOM.focsle.sole, ceilingZ: ROOM.focsle.ceil },
        { level: 'below', name: 'the fish hold', soleZ: ROOM.hold.sole, ceilingZ: ROOM.hold.ceil }], fitCheck: 'qa.fitCheck', levels: LEVELS.filter((l) => l.kind === 'hard').map((l) => l.id), decks },
      anchors: { helm: xyz(helm), pilot: xyz(helm), wheelHub: xyz([0, WHEEL.y, WHEEL.z]), binnacle: xyz([0, BINN.y, DECK + BINN.h]), berths,
        navLamps: [Object.assign({ id: 'port', colour: 'red' }, xyz(LAMPS.port)), Object.assign({ id: 'starboard', colour: 'green' }, xyz(LAMPS.starboard)), Object.assign({ id: 'stern', colour: 'white' }, xyz(LAMPS.stern))],
        doryNests: [xyz(nestAt(-1, 0)), xyz(nestAt(1, 0))], doryOver: xyz(doryOut(1)), masts: { fore: xyz([0, MASTS.fore.y, DECK]), main: xyz([0, MASTS.main.y, DECK]) }, bowspritEnd: xyz(BSPRIT.b),
        painter: xyz([0, 16.4, FDECK + 1.1]), sternEye: xyz([QBITT.x, QBITT.y, DECK + 0.6]), galleyStove: xyz([GALLEY.x, GALLEY.y, ROOM.focsle.sole + 0.84]) },
      interact: [
        { id: 'helm', action: 'enter_helm', label: 'Helm', prompt: 'Take the wheel', at: xyz([0, WHEEL.y, WHEEL.z]), reach: xyz(helm), area: 'main_deck', stand: xyz(helm),
          note: 'she is steered standing beside the wheel, on its starboard side, facing forward. The wheel is drawn fixed.' },
        { id: 'cabin_companion', action: 'open_close', label: 'Cabin companion', prompt: 'Open · shut', state: 'doorOpen', clearAt: doors[0].clearAt, at: xyz([cdx, TRUNK.y0, DECK + 0.6]), reach: { x: q3(cdx), y: q3(TRUNK.y0 - R - 0.06), z: DECK }, area: 'cabin_companion' },
        { id: 'focsle_scuttle', action: 'open_close', label: 'Fo’c’sle scuttle', prompt: 'Open · shut', state: 'doorOpen', clearAt: doors[1].clearAt, at: xyz([0, SCUT.y0, FDECK + 0.45]), reach: { x: 0, y: q3(SCUT.y0 - R - 0.06), z: FDECK }, area: 'focsle_scuttle' },
        { id: 'galley_stove', action: 'cook', label: 'Galley stove', prompt: 'Cook', at: xyz([GALLEY.x, GALLEY.y, ROOM.focsle.sole + 0.84]), reach: { x: q3(GALLEY.x - 0.33 - R - 0.03), y: q3(GALLEY.y), z: ROOM.focsle.sole }, area: 'focsle_sole' },
        { id: 'dory_falls', action: 'launch_dory', label: 'Dory tackles', prompt: 'Swing a dory out', state: 'dory', drives: 'dory', at: xyz(nestAt(-1, NEST.n - 1)), reach: { x: q3(-(NEST.x + 0.8 + R + 0.05)), y: q3(NEST.y), z: DECK }, area: 'main_deck' },
        { id: 'fish_hatch', action: 'stow_catch', label: 'Fish hatch', prompt: 'Strike the catch below', at: xyz([0, HATCH.y0, DECK + HATCH.h]), reach: { x: q3(HATCH.x + R + 0.06), y: q3((HATCH.y0 + HATCH.y1) / 2), z: DECK }, area: 'main_deck' },
      ].concat(BERTHS.map((b) => { const r = reachOf(b); return { id: b.id, action: 'sleep', label: 'Berth', prompt: 'Turn in', at: xyz([(b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2, b.top]), reach: r.p, area: r.area }; })),
      cleats: [
        { id: 'bow_1', type: 'samson_post', pos: [0, 16.4, q4(FDECK + 1.1)], note: 'the pawl bitt on the fo’c’sle head' },
        { id: 'mid_port', type: 'bitt', pos: [-3.1, 0.2, q4(DECK + 0.5)] }, { id: 'mid_star', type: 'bitt', pos: [3.1, 0.2, q4(DECK + 0.5)] },
        { id: 'quarter_port', type: 'bitt', pos: [-QBITT.x, QBITT.y, q4(DECK + 0.6)] }, { id: 'quarter_star', type: 'bitt', pos: [QBITT.x, QBITT.y, q4(DECK + 0.6)] }],
      washboards: [],
      _excluded: [
        { id: 'fish_hold', of: 'area', z: ROOM.hold.sole, headroom: q3(ROOM.hold.ceil - ROOM.hold.sole), reason: 'the fish hold: pens of salt and fish either side of a ' + q3(2 * 0.55) + ' m alley, reached by a ladder under the hatch when the cover is off. Drawn (cut key hold), not walked: the hatch is drawn battened down.' },
        { id: 'trunk_top', of: 'area', z: TRUNK.top, reason: 'the cabin trunk’s top: the skylight, the slide and the stove pipe, under the main boom. Not a standing surface.' },
        { id: 'bows', of: 'area', z: FDECK, reason: 'the fo’c’sle head before y 14.2: the windlass, the pawl bitt, the catheads and the bowsprit’s heel fill it.' },
        { id: 'stern', of: 'area', z: DECK, reason: 'the deck abaft y -18.2, round the boom crutch: it draws in over the counter.' },
        { id: 'bowsprit', of: 'area', reason: 'the bowsprit, ' + q3(BSPRIT.b[1] - L / 2) + ' m beyond the stem: worked from footropes the rig does not draw. Not walked.' },
        { id: 'aloft', of: 'climb', kind: 'ladder', reason: 'the shrouds carry no ratlines in this rig: nobody goes aloft.' },
        { id: 'dory_over_the_side', of: 'note', reason: 'state dory swings one dory out and lowers it to just over the water. Boarding it, and the dory leaving the ship as its own boat, are the game’s.' },
        { id: 'sails', of: 'note', reason: 'the sails are drawn furled only. There is no set-sail state, no sail pose and no sailing sidecar for this hull.' },
        { id: 'washboards', of: 'washboards', reason: 'a full-width deck inside bulwarks: no side deck to work along.' },
        { id: 'boarding', of: 'note', reason: 'she has no ladder over the side. Her rail is ' + q3(sheerAt(0) - DWL) + ' m over the water amidships: boarding is from a wharf or from a dory alongside.' },
      ],
      rock: Object.assign({}, ROCK),
      qa: { fitCheck: fc, flotation: Object.assign({ designKg: 358000, note: 'the loft under DWL, sea water: a deep, heavy-displacement banker, loaded' }, X.hydro(DWL)) } };
  };

  // Project the three drawn boxes with the same camera and rock as render.
  // There is no masthead lamp on this rig.
  function navMounts(dir, opts) {
    const basis = camBasis(Object.assign(poseOf(opts || {}), { dir }));
    const at = ([x, y, z]) => {
      const p = projVert(x, y, z, basis, CELL);
      return { x:p.sx, y:p.sy };
    };
    return { port:at(LAMPS.port), star:at(LAMPS.starboard), stern:at(LAMPS.stern) };
  }
  const H = { W: CELL.W, H: CELL.H, PX, DIRS: 8, pivot: { x: CELL.cx, y: CELL.cy }, defaultElev: DEFAULT_ELEV, KEYLINE_DEFAULT, order: ORDER.slice(),
    id: HULL_ID, label: LABEL, kind: 'ship', LV, RO, GHOST_ROLES, ROCK, rock: rockMotion, navMounts,
    PAINTS, matsFor, schemeIds: PAINTS.map((p) => p.id), defaultScheme: DEFAULT_SCHEME,
    faceList, partFaces, interiorFaces, doorFaces, geometry, walk: walkOf, fitCheck, render, renderCut,
    DWL, cockpitZ: COCKPIT_Z, loa: L, L, GAIN, BIAS, LN, BAYER, loft: X, hydro: X.hydro, HOUSE: { trunk: TRUNK, rooms: ROOM }, TAGS: { dory: TAG_DORY }, RAMPS: ALL_RAMPS,
    cell: { W: CELL.W, H: CELL.H, pivot: { x: CELL.cx, y: CELL.cy }, PX, defaultElev: DEFAULT_ELEV } };
  const HULLS = {}; HULLS[HULL_ID] = H;
  root.BankSchoonerIso = Object.assign({}, H, { hullIds: [HULL_ID], defaultHull: HULL_ID, HULLS, byId: (id) => HULLS[id] || null });
})(typeof globalThis !== 'undefined' ? globalThis : window);
