/* Parametric ISO Cape boat, 12.8 m, on the hull layout (docs/art/hull-layout-spec.md): hull id 'cape_islander'.
   The boat a player saves for: a wooden inshore boat, low aft and high at the bow, a tall house set forward with its
   old brow leaning out over the foredeck, a mast and boom over the working deck. Her offsets, house, windows, helm,
   hauler, lamps and mooring points are those of docs/art/rigs/capeIslanderIsoRig.js. New: long planks on a rounded
   bilge, brown washboards you can walk with steps up to them, a hinged wheelhouse door, a furnished room, two berths
   in the cuddy, lamps in real fittings, wear.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 456x420, pivot (228,258), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 456, H = 420, cx = 228, cy = 258;
  const ROCK = { frames: 8, rollA: 2.6, pitchA: 1.5, heaveA: 1.1, period: 3.4 };
  // ==== THE SHARED CORE (src/parts/core.js, put into every boat by checks/build.cjs) ====
  const PX = 32, S = 32;                 // px per metre / projection scale
  const DEG = Math.PI / 180;
  const DEFAULT_ELEV = 40;               // camera elevation, degrees above the horizon
  const KEYLINE_DEFAULT = false;         // ADR 0031: no outline ring
  const ORDER = ['N','NE','E','SE','S','SW','W','NW'];
  const GAIN = 3.0, BIAS = 2.7;
  // light (screen basis: right, up, toward-camera): upper-left key, a touch frontal
  const LN = (() => { const v=[-0.42,0.72,0.52]; const m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER = [[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));   // exported for the contract; no paint dithers
  function rockOf(ROCK){ return function(i, frames){ frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2), heave: ROCK.heaveA*Math.sin(a) }; }; }
  const lerp = (a,b,t)=>a+(b-a)*t, clamp01 = (v)=>v<0?0:v>1?1:v;
  const q3 = (v) => Math.round(v * 1000) / 1000, q4 = (v) => Math.round(v * 10000) / 10000, v3 = (p) => [q3(p[0]), q3(p[1]), q3(p[2])];
  const xyz = (p) => ({ x: q4(p[0]), y: q4(p[1]), z: q4(p[2]) });
  const v_sub=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], v_add=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]];
  const v_mul=(a,s)=>[a[0]*s,a[1]*s,a[2]*s], v_norm=(a)=>{const m=Math.hypot(a[0],a[1],a[2])||1;return [a[0]/m,a[1]/m,a[2]/m];};
  const v_cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  // the corners in the order that turns the face's normal along n (the painter lights a face by its winding)
  function facing(v,n){
    const a=v[0],b=v[1],c=v[2], ux=b[0]-a[0],uy=b[1]-a[1],uz=b[2]-a[2], vx=c[0]-a[0],vy=c[1]-a[1],vz=c[2]-a[2];
    const nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
    return (nx*n[0]+ny*n[1]+nz*n[2])<0 ? v.slice().reverse() : v;
  }

  // ---- paint tables ----
  const slot = (r, off) => ({ ramp: r, off: off == null ? (r.length < 7 ? -1 : 0) : off, dith: 0 });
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

  // ---- the level and role tags of the hull layout (docs/art/hull-layout-spec.md) ----
  const LV = { hull: 0, main_deck: 1, house: 2, bridge: 3, below: 4, rigging: 5, foredeck: 6, top: 7 };
  const RO = { shell: 0, wall: 1, roof: 2, lining: 3, part: 4, floor: 5, fit: 6, tall: 7, trim: 8, rig: 9 };
  const GHOST_ROLES = ['shell', 'wall', 'roof', 'lining', 'part', 'tall', 'trim'];
  const FRAME = 'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  // the walker: radius = the largest collider of character rig 10.3's cast (0.23 m), stepTol = v3's, as on every layout hull
  const WALK = { radius: 0.23, stepTol: 0.34 };
  const RULE = 'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. ' +
    'Ramps interpolate z along their axis (x or y) between a0 and a1, and hold z0 / z1 beyond them. cut = the cutaway key while standing there; ' +
    'cutHi / cutLo replace it above / below zMid (stairs and ladders). Polygons are player-centre: already inset by radius, so the reader never insets them again.';

  // ---- the shipwright's tools: a pen that writes faces, each tagged with the level and role of its section ----
  // at(lv, ro) sets the section; out(list) sends the faces elsewhere (the room, a moving part).
  const THIN = 0.036;   // a bar under 2.3 px across is painted ONE tone: four sides a pixel wide each would scatter lone pixels
  function penOf(){
    const pen = { F: [], cur: { lv: 0, ro: 0, it: false } };
    let OUT = pen.F;
    pen.at = (lv, ro) => { pen.cur = { lv: LV[lv], ro: RO[ro], it: pen.cur.it }; return pen; };
    pen.into = (list, it) => { const old = [OUT, pen.cur]; OUT = list; pen.cur = Object.assign({}, pen.cur, { it: !!it }); return () => { OUT = old[0]; pen.cur = old[1]; }; };
    const face = pen.face = (v,mat,b,db,n,extra) => { const f = Object.assign({ v: n ? facing(v,n) : v, mat, b: b||0, db: db||0 }, pen.cur, extra||{}); OUT.push(f); return f; };
    pen.block = (c,h,mat,b,db,extra) => {           // axis-aligned solid, outward winding
      const P=(sx,sy,sz)=>[c[0]+sx*h[0], c[1]+sy*h[1], c[2]+sz*h[2]], f=(v)=>face(v,mat,b,db,null,extra);
      f([P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1)]); f([P(-1,1,-1),P(1,1,-1),P(1,-1,-1),P(-1,-1,-1)]);
      f([P(-1,1,1),P(1,1,1),P(1,1,-1),P(-1,1,-1)]); f([P(1,-1,1),P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1)]);
      f([P(1,1,1),P(1,-1,1),P(1,-1,-1),P(1,1,-1)]); f([P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1)]); };
    pen.span = (x0,x1,y0,y1,z0,z1,mat,b,db,extra) => pen.block([(x0+x1)/2,(y0+y1)/2,(z0+z1)/2],[Math.abs(x1-x0)/2,Math.abs(y1-y0)/2,Math.abs(z1-z0)/2],mat,b,db,extra);
    // an n-sided prism from A to B (radius to its corners; r1 tapers the far end), capped at both ends
    pen.prism = (A,B,r,n,mat,b,db,r1,extra) => {
      const ax=v_norm(v_sub(B,A)), up=Math.abs(ax[2])>0.9?[0,1,0]:[0,0,1], e1=v_norm(v_cross(ax,up)), e2=v_cross(e1,ax);
      const loop=(P,rad)=>{ const o=[]; for(let k=0;k<n;k++){ const a=2*Math.PI*(k+0.5)/n; o.push(v_add(P,v_add(v_mul(e1,rad*Math.cos(a)),v_mul(e2,rad*Math.sin(a))))); } return o; };
      const r0=loop(A,r), r2=loop(B,r1==null?r:r1);
      for(let k=0;k<n;k++){ const k2=(k+1)%n, mid=v_mul(v_add(r0[k],r0[k2]),0.5); face([r0[k],r0[k2],r2[k2],r2[k]],mat,b,db,v_sub(mid,A),extra); }
      face(r2.slice(),mat,b,db,ax,extra); face(r0.slice(),mat,b,db,v_mul(ax,-1),extra); };
    pen.bar = (A,B,hw,mat,b,db,extra) => pen.prism(A,B,hw*Math.SQRT2,4,mat,hw<=THIN?((b||0)>=0.5?9:-9):b,db,null,extra);
    // a flat ring lying in a plane: centre c, unit axes e1 and e2, radii ri..ro, n pieces
    pen.ring = (c,e1,e2,ri,ro,n,mat,b,db,nrm,extra) => { for(let i=0;i<n;i++){ const a=2*Math.PI*i/n, a2=2*Math.PI*(i+1)/n, P=(r,t)=>v_add(c,v_add(v_mul(e1,r*Math.cos(t)),v_mul(e2,r*Math.sin(t))));
      const m=typeof mat==='function'?mat(i):mat;
      if(ri<=0) face([c,P(ro,a),P(ro,a2)],m,b,db,nrm,extra); else face([P(ri,a),P(ro,a),P(ro,a2),P(ri,a2)],m,b,db,nrm,extra); } };
    return pen;
  }

  // ---- the shapes dirt and wear take ----
  // On a floor, dirt follows the boards: a run of strips side by side, each with its own length, a darker heart in the
  // middle ones and a short piece broken off the end. Returns [x0,x1,y0,y1,heart].
  const wHash = (i,seed) => { const s=Math.sin(i*12.9898+seed*78.233)*43758.5453; return s-Math.floor(s); };
  function stainStrips(x0,x1,ya,yb,w,seed){ const n=Math.max(2,Math.round((x1-x0)/w)), o=[], d=(x1-x0)/n, L=yb-ya;
    for(let i=0;i<n;i++){ const t=(i+0.5)/n*2-1, env=Math.sqrt(Math.max(0.12,1-t*t*0.92)), a=ya+L*(0.5-0.5*env+0.22*wHash(i,seed)), b=yb-L*(0.5-0.5*env+0.22*wHash(i+31,seed)); if(b-a<0.1) continue;
      const u=x0+i*d, v=u+d; o.push([u,v,a,b,false]); if(env>0.8 && b-a>0.4) o.push([u,v,lerp(a,b,0.22+0.12*wHash(i+7,seed)),lerp(a,b,0.62+0.2*wHash(i+9,seed)),true]);
      if(i===(n>>1)-1 || (n>5 && i===n-2)) o.push([u,v,b+0.10,b+0.10+0.12+0.1*wHash(i+3,seed),false]); }
    return o; }
  // Along a topside. q runs 0..1 along the mark, the answer is [low, high] across its band; null where there is none.
  const SCUM=[0.06,0.42,0.80,0.66,1,0.74,0.90,0.52,0.70,0.30,0.05];                                             // a tide line: uneven, thinning out at both ends
  const scumAt = (t0,t1) => (q) => { const f=clamp01(q)*10, i=Math.min(9,Math.floor(f)); return [t0,t0+(t1-t0)*lerp(SCUM[i],SCUM[i+1],f-i)+0.03]; };
  const RUBS=[[0,0.40,0.80,0.085],[0.26,0.80,0.50,0.10],[0.64,1,0.20,0.085]];                                     // three long rubs, one under another, each a sliver
  const rubAt = (k) => (q) => { const [a,b,m,h]=RUBS[k]; if(q<a-1e-9||q>b+1e-9) return null; const t=(q-a)/(b-a), s=h*Math.pow(Math.max(0.02,4*t*(1-t)),0.5); return [m-s,m+s]; };
  // cut [a,b] at n equal steps and at the segment ends, so a mark bends with the planking
  function alongCuts(a,b,n,NS){ const c=[a,b]; for(let i=1;i<n;i++) c.push(lerp(a,b,i/n)); for(let i=1;i<NS;i++) if(i/NS>a&&i/NS<b) c.push(i/NS); return c.sort((p,q)=>p-q).filter((v,i,A)=>!i||v-A[i-1]>1e-6); }

  // ---- the painter: z-buffered flat faces, clean band edges, depth-edge darkening, the tidy pass ----
  function normal(a,b,c){
    const ux=b.xr-a.xr,uy=b.yr-a.yr,uz=b.zr-a.zr, vx=c.xr-a.xr,vy=c.yr-a.yr,vz=c.zr-a.zr;
    let nx=uy*vz-uz*vy, ny=uz*vx-ux*vz, nz=ux*vy-uy*vx;
    const m=Math.hypot(nx,ny,nz)||1; return [nx/m,ny/m,nz/m];
  }
  function shadeOf(n, se, ce){ return n[0]*LN[0] + (n[1]*se+n[2]*ce)*LN[1] + (-n[1]*ce+n[2]*se)*LN[2]; }
  function camBasis(opts){
    const dir=opts.dir||0, th=dir*Math.PI/4, e=(opts.elev!=null?opts.elev:DEFAULT_ELEV)*DEG, roll=(opts.roll||0)*DEG, pitch=(opts.pitch||0)*DEG, yaw=(opts.yaw||0)*DEG;
    return { cw:Math.cos(yaw), sw:Math.sin(yaw), ct:Math.cos(th), stt:Math.sin(th), se:Math.sin(e), ce:Math.cos(e), cr:Math.cos(roll), sr:Math.sin(roll), cq:Math.cos(pitch), sq:Math.sin(pitch), heave:(opts.heave||0) };
  }
  const normOpts=(o)=>(typeof o==='number') ? {elev:o} : (o||{});
  function painterOf(W, H, cx, cy, KEY){
    function projVert(x,y,z,B){
      if(B.sw){ const t=x*B.cw-y*B.sw; y=x*B.sw+y*B.cw; x=t; }   // yaw about her own z, first
      const x1=x*B.cr+z*B.sr, z1=-x*B.sr+z*B.cr;      // roll about fore-aft (Y)
      const y2=y*B.cq - z1*B.sq, z2=y*B.sq + z1*B.cq;  // pitch about beam (X)
      const xr=x1*B.ct - y2*B.stt, yr=x1*B.stt + y2*B.ct, zr=z2;
      return { xr,yr,zr, sx:cx+xr*S, sy:cy-(yr*B.se+zr*B.ce)*S - B.heave, d:(yr*B.ce-zr*B.se) };
    }
    // opts.edge false: no depth-edge darkening; opts.tidy false: no tidy pass; opts.outline true: the retired outline ring
    // (all three are for comparison). opts.lit true: a lamp's lens (a face with lit) takes its burning colour.
    function paint(faces, opts, T){
      const MATS=T.MATS, RINDEX=T.RINDEX, B=camBasis(opts), DFLT=MATS[Object.keys(MATS)[0]];
      const zbuf=new Float32Array(W*H).fill(Infinity), dep=new Float32Array(W*H), col=new Array(W*H).fill(null);
      for(const f of faces){
        const rv=f.v.map((p)=>projVert(p[0],p[1],p[2],B));
        const n=normal(rv[0],rv[1],rv[2]);
        let sh=shadeOf(n, B.se, B.ce); if(sh<0 && ((f.b||0)<=-1)) sh=shadeOf([-n[0],-n[1],-n[2]], B.se, B.ce)*0.9;
        const M=MATS[f.mat]||DFLT, ramp=M.ramp, rl=ramp.length-1, fidx=sh*GAIN+BIAS+(f.b||0), base=Math.floor(fidx), i0=base+(fidx-base>0.5?1:0)+M.off;
        const tone=(opts.lit && f.lit) ? f.lit : ramp[i0<0?0:i0>rl?rl:i0], bias=f.db||0;
        for(let t=1;t+1<rv.length;t++){ const a=rv[0], b=rv[t], c=rv[t+1];
          const minX=Math.max(0,Math.floor(Math.min(a.sx,b.sx,c.sx))), maxX=Math.min(W-1,Math.ceil(Math.max(a.sx,b.sx,c.sx)));
          const minY=Math.max(0,Math.floor(Math.min(a.sy,b.sy,c.sy))), maxY=Math.min(H-1,Math.ceil(Math.max(a.sy,b.sy,c.sy)));
          const area=(b.sx-a.sx)*(c.sy-a.sy)-(c.sx-a.sx)*(b.sy-a.sy);
          if(Math.abs(area)<1e-6) continue;
          for(let y=minY;y<=maxY;y++) for(let x=minX;x<=maxX;x++){
            const px=x+0.5, py=y+0.5;
            const w0=((b.sx-px)*(c.sy-py)-(c.sx-px)*(b.sy-py))/area, w1=((c.sx-px)*(a.sy-py)-(a.sx-px)*(c.sy-py))/area, w2=1-w0-w1;
            if(w0<-0.001||w1<-0.001||w2<-0.001) continue;
            const d=w0*a.d+w1*b.d+w2*c.d, i=y*W+x;
            if(d-bias<zbuf[i]){ zbuf[i]=d-bias; dep[i]=d; col[i]=tone; }
          } }
      }
      if(opts.zbuf) opts.zbuf.set(zbuf);   // opt-in, for the wear checks (each pixel's effective depth)
      const out=col.slice();
      if(opts.edge!==false) for(let y=0;y<H;y++) for(let x=0;x<W;x++){   // darken the farther side of a big depth step
        const i=y*W+x; if(!col[i]) continue;
        for(const [dx,dy] of [[1,0],[0,1]]){ const nx=x+dx, ny=y+dy; if(nx>=W||ny>=H) continue; const j=ny*W+nx; if(!col[j]) continue;
          if(Math.abs(dep[i]-dep[j])>0.30){ const far=dep[i]>dep[j]?i:j, e=RINDEX[col[far]]; if(e && e.i>0) out[far]=e.r[Math.max(0,e.i-2)]; } } }
      // THE TIDY PASS (the art rule: no single isolated pixels), the mussel boat's: a pixel none of whose eight neighbours
      // has its tone takes the tone most of them have; one with no opaque neighbour is cleared. At most six passes.
      if(opts.tidy!==false){ const NB=[[0,-1],[-1,0],[1,0],[0,1],[-1,-1],[1,-1],[-1,1],[1,1]];
        for(let pass=0;pass<6;pass++){ const src=out.slice(); let moved=0;
          for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x, c=src[i]; if(!c) continue;
            let lone=true, best=null, bn=0; const cnt={};
            for(const [dx,dy] of NB){ const nx=x+dx, ny=y+dy; if(nx<0||ny<0||nx>=W||ny>=H) continue; const q=src[ny*W+nx]; if(!q) continue;
              if(q===c){ lone=false; break; } const k=(cnt[q]=(cnt[q]||0)+1); if(k>bn){ bn=k; best=q; } }
            if(lone){ out[i]=best; moved++; } }
          if(!moved) break; } }
      if(opts.outline===true || (opts.outline==null && KEYLINE_DEFAULT)) for(let y=0;y<H;y++) for(let x=0;x<W;x++){ const i=y*W+x; if(out[i]) continue;
        for(const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]){ const nx=x+dx, ny=y+dy; if(nx>=0&&nx<W&&ny>=0&&ny<H&&col[ny*W+nx]){ out[i]=KEY; break; } } }
      return out;
    }
    function toRGBA(out){ const rgba=new Uint8ClampedArray(W*H*4);
      for(let i=0;i<W*H;i++){ const c=out[i]; if(!c) continue;
        rgba[i*4]=parseInt(c.slice(1,3),16); rgba[i*4+1]=parseInt(c.slice(3,5),16); rgba[i*4+2]=parseInt(c.slice(5,7),16); rgba[i*4+3]=255; }
      return rgba; }
    const at=(P,dir,opts)=>{ const o=Object.assign({}, normOpts(opts), {dir}), p=projVert(P[0],P[1],P[2],camBasis(o)); return { x:p.sx, y:p.sy }; };
    return { projVert, paint, toRGBA, at };
  }

  // ---- the layout members every boat has, made from its own parts ----
  // spec: { cell, painter, faceList(state), doorFaces(t), interiorFaces(), matsFor(id), CUTAWAY, doorOf(state) }
  function layoutOf(spec){
    const { painter, CUTAWAY } = spec, P = painter;
    const doorT = (o) => clamp01(+(o.doorOpen != null ? o.doorOpen : o.door) || 0);
    function render(dir, opts){ opts=normOpts(opts);
      return P.toRGBA(P.paint(spec.faceList(opts).concat(spec.doorFaces(doorT(opts))), Object.assign({}, opts, {dir}), spec.matsFor(opts))); }
    // renderCut(dir, key, opts): the gate's lift set dropped (whole levels, or level:role); the shown level's room drawn, its
    // front faces only, moved toward the camera by the hull's bounding diagonal, its own db kept on top
    function renderCut(dir, key, opts){ opts=normOpts(opts);
      if(!Object.prototype.hasOwnProperty.call(CUTAWAY.gate, key)) throw new Error('renderCut: no cut key ' + key);
      const whole=new Set(), roles=new Map();
      for(const e of CUTAWAY.gate[key]){ const k=e.indexOf(':'); if(k<0){ whole.add(LV[e]); continue; }
        const l=LV[e.slice(0,k)]; if(!roles.has(l)) roles.set(l,new Set()); roles.get(l).add(RO[e.slice(k+1)]); }
      const lifted=(f)=>whole.has(f.lv)||(roles.has(f.lv)&&roles.get(f.lv).has(f.ro));
      const all=spec.faceList(opts), ext=all.concat(spec.doorFaces(doorT(opts))).filter((f)=>!lifted(f)), room=[];
      const shown=CUTAWAY.shows[key]!=null?LV[CUTAWAY.shows[key]]:null;
      if(shown!=null){ const B=camBasis(Object.assign({},opts,{dir})), lo=[Infinity,Infinity,Infinity], hi=[-Infinity,-Infinity,-Infinity];
        for(const f of all) for(const p of f.v) for(let k=0;k<3;k++){ if(p[k]<lo[k]) lo[k]=p[k]; if(p[k]>hi[k]) hi[k]=p[k]; }
        const shift=Math.hypot(hi[0]-lo[0],hi[1]-lo[1],hi[2]-lo[2]);
        for(const f of spec.interiorFaces()){ if(f.lv!==shown) continue;
          const rv=f.v.map((p)=>P.projVert(p[0],p[1],p[2],B)); let ny=0, nz=0;
          for(let i=0;i<rv.length;i++){ const a=rv[i], b=rv[(i+1)%rv.length]; ny+=(a.zr-b.zr)*(a.xr+b.xr); nz+=(a.xr-b.xr)*(a.yr+b.yr); }
          if(-ny*B.ce+nz*B.se<0) continue;   // turned away from the camera
          room.push(Object.assign({},f,{db:(f.db||0)+shift})); } }
      return P.toRGBA(P.paint(ext.concat(room), Object.assign({},opts,{dir}), spec.matsFor(opts))); }
    return { render, renderCut };
  }

  // ---- the walk's polygon sums ----
  function wPip(p, poly) { let c = false; for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) { const a = poly[i], b = poly[j];
      if ((a[1] > p[1]) !== (b[1] > p[1]) && p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]) c = !c; } return c; }
  const rect = (x0, y0, x1, y1) => [[q3(x0), q3(y0)], [q3(x1), q3(y0)], [q3(x1), q3(y1)], [q3(x0), q3(y1)]];
  const grow = (x0, y0, x1, y1) => rect(x0 - WALK.radius, y0 - WALK.radius, x1 + WALK.radius, y1 + WALK.radius);   // a fitting's footprint, grown by the walker
  // clip a polygon to lo <= p[ax] <= hi (it stays convex); null where nothing is left
  function clipTo(P, ax, lo, hi){ for(const [lim,sg] of [[lo,1],[hi,-1]]){ const Q=[];
      for(let i=0;i<P.length;i++){ const a=P[i], b=P[(i+1)%P.length], ia=(a[ax]-lim)*sg>=0, ib=(b[ax]-lim)*sg>=0;
        if(ia) Q.push(a); if(ia!==ib){ const k=(lim-a[ax])/(b[ax]-a[ax]); Q.push(a.map((v,j)=>v+(b[j]-v)*k)); } }
      P=Q.filter((q,i)=>{ const r=Q[(i+1)%Q.length]; return Q.length<2||q.reduce((s,v,j)=>s+Math.abs(v-r[j]),0)>1e-9; }); if(P.length<3) return null; }
    return P; }
  // ==== END OF THE SHARED CORE ====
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
  const rockMotion = rockOf(ROCK), painter = painterOf(W, H, cx, cy, KEY);
  // ==== HER PAINT TABLES (src/parts/tables.js): the hull's slots, the room's, and the wear marks laid on them ====
  const GRN = ['#0c2a1c','#14422b','#1f6340','#2f8a58','#58b57d'];        // the starboard lamp's glass
  const HEMP = ['#5b4a33','#7a6547','#9a835c','#bba476','#d6c398','#e8dcba'];
  // an exact tone, from the wear rules' own colour space
  function labHex(q){ const l=Math.pow(q[0]+0.3963377774*q[1]+0.2158037573*q[2],3), m=Math.pow(q[0]-0.1055613458*q[1]-0.0638541728*q[2],3), s=Math.pow(q[0]-0.0894841775*q[1]-1.2914855480*q[2],3);
    return '#'+[4.0767416621*l-3.3077115913*m+0.2309699292*s,-1.2684380046*l+2.6097574011*m-0.3413193965*s,-0.0041960863*l-0.7034186147*m+1.7076147010*s].map((u)=>{ u=clamp01(u); u=u<=0.0031308?12.92*u:1.055*Math.pow(u,1/2.4)-0.055; return ('0'+Math.round(u*255).toString(16)).slice(-2); }).join(''); }
  // spec: { ids, def, hull(id) -> slots, room(id) -> slots, custom(paint) -> slots, own, over:{sole,hull}, wood, W, H, pivot, KEY }
  function tablesOf(spec){
    const ROOM = Object.keys(spec.room(spec.def)), memo = {}; let pool = null;
    const poolOf = () => { if (pool) return pool; const rs = []; for (const id of spec.ids) { const M = spec.hull(id); for (const k in M) rs.push(M[k].ramp);
        // and the faded tones of her own paints, so that old paint keeps its colour as it goes pale
        for (const k in spec.own) if (spec.own[k][0]==='finish') for (const [Lt,by,c] of [WEAR_RULE.dull, WEAR_RULE.chalk[spec.own[k][1]]]) rs.push(M[k].ramp.map((h) => { const q=wLab(h); return labHex([q[0]+(Lt-q[0])*by, q[1]*c, q[2]*c]); })); } return (pool = wPool(rs)); };
    // dirt is dull: a film never snaps to a bright paint, only to tones of little colour
    const dullPool = () => poolOf().filter((p) => Math.hypot(p.lab[1], p.lab[2]) < 0.055 && p.lab[0] > 0.40);
    const S = spec.over, marks = [
      { mat:'dmuck', track:'grime', from:1, over:S.sole, note:'muck trodden into the deck: under the hauler and along the port side, where the pots come in and the bait is cut',
        stain:(s,O)=>wTint(O[S.sole].ramp, dullPool(), 'muck', WEAR_RULE.film.muck[s-1]) },
      { mat:'dweed', track:'grime', from:2, over:S.sole, note:'weed and shell where the water stands: across the after end of the deck and in the starboard quarter',
        stain:(s,O)=>wTint(O[S.sole].ramp, dullPool(), 'weed', WEAR_RULE.film.weed[s-1]) },
      { mat:'hscum', track:'grime', from:2, over:S.hull, note:'the scum line along the topsides over the boot, heaviest amidships and under the hauler',
        stain:(s,O)=>wTint(O[S.hull].ramp, poolOf(), 'scum', WEAR_RULE.film.scum[s-1]) },
      { mat:'scuff', track:'paint', from:1, over:S.hull, note:'scuffs on the topsides: under the hauler where the pots bang, to port where she lies against the wharf, the starboard bow',
        stain:(s,O)=>wScuff(O[S.hull].ramp, poolOf(), s, spec.wood) } ].filter((m)=>!(spec.skip||[]).includes(m.mat));
    if (spec.notes) for (const m of marks) if (spec.notes[m.mat]) m.note = spec.notes[m.mat];
    const wspec = { own: spec.own, marks };
    function matsFor(o){
      let id = o, wear = null, custom = null;
      if (o && typeof o === 'object') { if (o.wear != null && o.wear !== false) wear = o.wear === true ? {} : o.wear;
        if (o.paint && typeof o.paint === 'object') custom = o.paint; id = o.scheme != null ? o.scheme : o.paint; }
      const key = spec.ids.indexOf(id) >= 0 ? id : spec.def, ck = custom ? null : key + '|' + (wear ? wearKey(wear) : '');
      if (ck && memo[ck]) return memo[ck];
      const base = custom && spec.custom ? spec.custom(custom) : spec.hull(key);
      const T = tableOf(Object.assign({}, wear ? wearTable(base, wear, wspec, poolOf()) : base, spec.room(key)));
      T.scheme = custom ? 'custom' : key; if (wear) T.wear = wearKey(wear); T.roomMats = ROOM.slice();
      if (ck) memo[ck] = T; return T; }
    return { matsFor, W:spec.W, H:spec.H, pivot:spec.pivot, KEY:spec.KEY, schemeIds:spec.ids.slice(), defaultScheme:spec.def, WEAR:wearModel(spec.hull(spec.def), wspec) };
  }
  // ==== A CABIN WORKBOAT (src/parts/cabin.js): the Cape boat and the eighteen lobster boats are drawn by this one text ====
  // V carries the boat: her offsets and today's numbers, her house, her windows, her gear. Every point the game uses
  // is worked out from the same numbers as before; what is new is how she is planked, fitted and furnished.
  const LIN = 0.05;                                      // the thickness of the house's lining
  const LIT = { port: '#ff6a52', star: '#57f0a0', white: '#fff2c8', cabin: '#ffdc93' };   // a lamp's lens, burning
  const WHEEL_GEO = { rad: 0.19, rimIn: 0.13, rake: -20, seg: 12, hubR: 0.05 };           // the fleet's wheel for a man in his chair
  function cabinBoat(V, painter, tables){
    const { L, TH, DECK, DWL } = V, HALF = L/2, pen = penOf(), F = pen.F, RF = [], WF = [], R = WALK.radius;
    const NSEG = 40, M = V.mat;
    // ---- the hull's shape: today's offsets, faired; the sides rounded at the bilge aft and hollowed at the bow ----
    const T = V.T, wsMax = Math.max.apply(null, T.map((t) => t[0]));
    function fair(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)];
      const cr=(k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t);
      return { ws: Math.min(wsMax, cr(0)), wb: Math.min(cr(0)-0.01, cr(1)), dep: cr(2), kz: Math.max(0, cr(3)), y: -HALF+u*L }; }
    const full = (u) => { const t = clamp01((u-0.45)/0.5), s = t*t*(3-2*t); return lerp(0.60, 1.22, s); };
    const fracOf = (st,z) => clamp01((z-st.kz)/st.dep);
    const halfU = (u,z) => { const st=fair(u); return st.wb+(st.ws-st.wb)*Math.pow(fracOf(st,z), full(u)); };
    const skin = (side,u,z,inset) => { const st=fair(u), f=fracOf(st,z); return [ side*Math.max(0, halfU(u,z)-(inset||0)), st.y+V.bowRake(u,f), z ]; };
    const sheerU = (u) => { const st=fair(u); return st.kz+st.dep; };
    // the same by where along her length (y) at a height: the raked bow moves a station
    const uAt = (y,f) => { let u=(y+HALF)/L; for(let k=0;k<6;k++) u=(y-V.bowRake(clamp01(u), f==null?1:f)+HALF)/L; return clamp01(u); };
    const sheer = (y) => sheerU(uAt(y));
    const half = (y,z) => { let u=(y+HALF)/L; for(let k=0;k<6;k++) u=clamp01((y-V.bowRake(u, fracOf(fair(u),z))+HALF)/L); return halfU(u,z); };
    const fdZ = (y) => sheer(y)-V.fdDrop, wbZ = (y) => sheer(y)-0.02;
    const { HYaft, yFront, HX, HXat, HZ1, ROOFZ, win, door } = V;
    let FD0 = V.FYb; for(let k=0;k<20;k++) FD0 = yFront(fdZ(FD0));                  // where the foredeck meets the house front
    const washIn = V.washIn, CEIL = HZ1-0.02, YSTERN = -HALF+TH;
    const yTip = V.yTip, rowsOf = (a,b,n) => { const o=[]; for(let i=0;i<=n;i++) o.push(lerp(a,b,i/n)); return o; };

    // ---- the paint and the planks up her side, by height: [top of the band, material, bias] from the keel up ----
    function bandsAt(u){ const st=fair(u), zs=st.kz+st.dep, zb=Math.max(st.kz+0.02, Math.min(DWL+0.09, zs-0.5)), out=[];
      let z=st.kz; const to=(z1,mat,b)=>{ out.push([z, Math.max(z,z1), mat, b]); z=Math.max(z,z1); };
      to(lerp(st.kz,zb,0.35),'boot',-0.3); to(zb,'boot',-0.1); to(zb+V.lineH, V.lineH>0?M.cove:'hull', 0.2+(V.hullTone||0));
      const c0=zs-V.cove[0], c1=zs-V.cove[1], z0=z, n=V.seams;
      for(let k=1;k<=n;k++){ const q=lerp(z0,c0,k/(n+1)); to(q-0.027,'hull',V.hullTone||0); to(q+0.027,'hull',(V.hullTone||0)-0.98); }
      to(c0,'hull',V.hullTone||0); to(c1,M.cove,0.3); to(zs,'hull',0.2+(V.hullTone||0)); return out; }

    (function hull(){
      for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, A=bandsAt(u0), B=bandsAt(u1);
        for(const side of [-1,1]){ const out=[side,0.15,-0.1];
          pen.at('hull','shell');
          for(let k=0;k<A.length;k++){ if(A[k][1]-A[k][0]<1e-6 && B[k][1]-B[k][0]<1e-6) continue;
            pen.face([skin(side,u0,A[k][0]),skin(side,u1,B[k][0]),skin(side,u1,B[k][1]),skin(side,u0,A[k][1])],A[k][2],A[k][3],0,out); }
          // the rub rail: a bar bolted along the sheer strake
          pen.at('hull','trim');
          const s0=sheerU(u0), s1=sheerU(u1), G=(u,z)=>{ const p=skin(side,u,z); return [p[0]+side*0.045,p[1],p[2]]; };
          pen.face([G(u0,s0-0.10),G(u1,s1-0.10),G(u1,s1),G(u0,s0)],M.rail,V.railTone,0,out);
          pen.face([skin(side,u0,s0-0.10),skin(side,u1,s1-0.10),G(u1,s1-0.10),G(u0,s0-0.10)],M.rail,V.railTone-1.5,0,[0,0,-1]);
          // the covering board and, on it, the toe rail
          const cb=(u,a,z)=>{ const p=skin(side,u,sheerU(u)); return [p[0]+side*a,p[1],p[2]+z]; };
          const w0=Math.min(0.24,halfU(u0,s0)), w1=Math.min(0.24,halfU(u1,s1));
          pen.face([cb(u0,0.045,0),cb(u1,0.045,0),cb(u1,-w1,0),cb(u0,-w0,0)],M.cap,V.capTone,0.012,[0,0,1]);
          const t0=Math.min(0.08,halfU(u0,s0)), t1=Math.min(0.08,halfU(u1,s1)), h=0.055;
          pen.face([cb(u0,0.046,h),cb(u1,0.046,h),cb(u1,-t1+0.02,h),cb(u0,-t0+0.02,h)],M.rail,V.railTone+0.9,0.014,[0,0,1]);
          pen.face([cb(u0,0.046,0),cb(u1,0.046,0),cb(u1,0.046,h),cb(u0,0.046,h)],M.rail,V.railTone+0.3,0.014,out);
          pen.face([cb(u0,-t0+0.02,0),cb(u1,-t1+0.02,0),cb(u1,-t1+0.02,h),cb(u0,-t0+0.02,h)],M.rail,V.railTone-0.6,0.014,[-side,0,0.1]);
          // the washboard inboard of it, with its coaming, and the bulwark's lining under it, the cockpit's length
          const y0=fair(u0).y, y1=fair(u1).y;
          if(y0<FD0){ const ya=y0, yb=Math.min(y1,FD0+0.10), W=(y)=>[side*(y>HYaft-1e-6?Math.min(washIn(y),HX-0.06):washIn(y)),y,wbZ(y)], O=(y)=>[side*(half(y,sheer(y))-0.05),y,wbZ(y)];
            pen.at('hull','floor'); for(const [a,b] of (ya<HYaft&&yb>HYaft?[[ya,HYaft],[HYaft,yb]]:[[ya,yb]])) pen.face([W((a+1e-7)),O(a),O(b),W(b)],M.wash,V.washTone,0,[0,0,1]);
            if(ya<HYaft){ const yc=Math.min(yb,HYaft), lip=(y,d)=>[side*washIn(y),y,wbZ(y)-d];
              pen.at('hull','trim'); pen.face([lip(ya,0),lip(yc,0),lip(yc,0.13),lip(ya,0.13)],'cream',-0.7,0,[-side,0,0.15]); }
            if(ya<HYaft+0.1){ const yc=Math.min(y1,HYaft+0.1), I=(y,z)=>[side*(half(y,z)-TH),Math.max(y,YSTERN),z], zt=(y)=>sheer(y)-0.05, zm=(y)=>lerp(DECK,zt(y),0.5);
              pen.at('hull','lining');
              pen.face([I(ya,DECK),I(yc,DECK),I(yc,zm(yc)),I(ya,zm(ya))],'cream',-1.6,0,[-side,0,0.15]);
              pen.face([I(ya,zm(ya)),I(yc,zm(yc)),I(yc,zt(yc)),I(ya,zt(ya))],'cream',-1.6,0,[-side,0,0.15]); } } }
        pen.at('hull','shell'); pen.face([skin(-1,u0,A[0][0]),skin(-1,u1,B[0][0]),skin(1,u1,B[0][0]),skin(1,u0,A[0][0])],'boot',-1.0,0,[0,0,-1]);
      }
      // the transom, its planks carried across, the taffrail and the inside of it
      pen.at('hull','shell');
      for(const [z0,z1,mat,b] of bandsAt(0)) if(z1-z0>1e-6) pen.face([skin(-1,0,z0),skin(1,0,z0),skin(1,0,z1),skin(-1,0,z1)],mat,b-0.3,0.004,[0,-1,0]);
      { const zs=sheerU(0), w=halfU(0,zs), y=-HALF; pen.at('hull','trim');
        pen.span(-w-0.045,w+0.045,y-0.045,y,zs-0.10,zs,M.rail,V.railTone,0);
        pen.face([[-w,y-0.045,zs],[w,y-0.045,zs],[w,y+0.24,zs],[-w,y+0.24,zs]],M.cap,V.capTone,0.013,[0,0,1]);
        pen.span(-w-0.02,w+0.02,y-0.046,y+0.06,zs,zs+0.055,M.rail,V.railTone+0.7,0.014);
        pen.face([[-w+0.1,y+0.24,zs],[w-0.1,y+0.24,zs],[w-0.1,y+0.24,zs-0.13],[-w+0.1,y+0.24,zs-0.13]],'cream',-0.7,0,[0,1,0.15]);
        pen.at('hull','lining'); const a=halfU(0,DECK)-TH, b=halfU(0,zs-0.05)-TH;
        pen.face([[-a,YSTERN,DECK],[a,YSTERN,DECK],[b,YSTERN,zs-0.05],[-b,YSTERN,zs-0.05]],'cream',-0.9,0,[0,1,0.15]); }
      // the stem
      pen.at('hull','shell');
      for(const [z0,z1,mat,b] of bandsAt(1)) if(z1-z0>1e-6) pen.face([skin(-1,1,z0),skin(1,1,z0),skin(1,1,z1),skin(-1,1,z1)],mat,b,0.004,[0,1,-0.2]);
      pen.at('hull','trim');
      { const zs=sheerU(1), p=skin(1,1,zs), y=p[1]; pen.span(-p[0]-0.045,p[0]+0.045,y-0.10,y+0.03,zs-0.10,zs+0.055,M.rail,V.railTone+0.5,0.014); }
      // freeing ports at the deck's edge
      for(const side of [-1,1]) for(const f of [0.12,0.40,0.68]){ const y=lerp(-HALF,HYaft,f), P=(yy,z)=>{ const p=[side*(half(yy,z)+0.005),yy,z]; return p; };
        pen.face([P(y,DECK+0.02),P(y+0.34,DECK+0.02),P(y+0.34,DECK+0.13),P(y,DECK+0.13)],'iron',-3,0.02,[side,0,0]); }
    })();

    const flat = (y,z) => half(y,z)-TH+0.004;       // a deck's half-width: out to the lining
    (function decks(){
      // the working deck: one level floor, transom to the house (and on under it)
      const ys=rowsOf(YSTERN, V.FYb-0.02, 30);
      pen.at('main_deck','floor');
      for(let i=0;i<30;i++){ const a=flat(ys[i],DECK), b=flat(ys[i+1],DECK); pen.face([[-a,ys[i],DECK],[a,ys[i],DECK],[b,ys[i+1],DECK],[-b,ys[i+1],DECK]],M.margin,V.marginTone,0,[0,0,1]); }
      const line=(x,ya,yb,z,mat,b)=>pen.face([[x-0.016,ya,z],[x+0.016,ya,z],[x+0.016,yb,z],[x-0.016,yb,z]],mat,b,0.012,[0,0,1]);
      const y1=HYaft-0.02;
      if(V.solePlanks){ for(let x=-1.68;x<1.7;x+=0.21){ let a=null,b=null; for(let y=YSTERN+0.02;y<y1;y+=0.05) if(flat(y,DECK)>Math.abs(x)+0.05){ if(a==null) a=y; b=y; } if(a!=null&&b-a>0.4) line(x,a,b,DECK+0.004,M.sole,V.soleTone-1.15); } }
      else { const m=0.20*V.bK, g=rowsOf(YSTERN+0.28*V.lK, HYaft-0.16, 14);
        for(let i=0;i<14;i++){ const a=flat(g[i],DECK)-m, b=flat(g[i+1],DECK)-m; pen.face([[-a,g[i],DECK+0.004],[a,g[i],DECK+0.004],[b,g[i+1],DECK+0.004],[-b,g[i+1],DECK+0.004]],M.sole,V.soleTone,0.01,[0,0,1]); } }
      // hatches: a coaming about each, the lid in it, a ring to lift it by
      for(const h of V.hatches){ pen.at('main_deck','fit'); const {x,y,w,l,z}=h, hh=z||0.035;
        pen.block([x,y,DECK+hh/2],[w,l,hh/2],M.hatch,V.solePlanks?-2.1:-0.5,0); const e=0.06;
        pen.face([[x-w+e,y-l+e,DECK+hh],[x+w-e,y-l+e,DECK+hh],[x+w-e,y+l-e,DECK+hh],[x-w+e,y+l-e,DECK+hh]],M.lid,V.lidTone,0.01,[0,0,1]);
        for(const [a,b,c,d] of [[x-w+e-0.018,x-w+e+0.018,y-l+e,y+l-e],[x+w-e-0.018,x+w-e+0.018,y-l+e,y+l-e],[x-w+e,x+w-e,y-l+e-0.018,y-l+e+0.018],[x-w+e,x+w-e,y+l-e-0.018,y+l-e+0.018]]) pen.face([[a,c,DECK+hh+0.003],[b,c,DECK+hh+0.003],[b,d,DECK+hh+0.003],[a,d,DECK+hh+0.003]],M.hatch,V.solePlanks?-4.6:-2.2,0.014,[0,0,1]);   // the gap round the lid: it holds when the paint has gone
        if(w>0.4){ line(x,y-l+e,y+l-e,DECK+hh+0.003,M.lid,V.lidTone-1.6); }
        pen.block([x+(w>0.4?0.16:0),y-l+0.16,DECK+hh+0.015],[0.07,0.03,0.015],'iron',1.0,0.02); }
      // the foredeck, following the sheer
      const fr=rowsOf(FD0-0.05, yTip, 16), fh=(y)=>Math.max(0.02, half(y,sheer(y))-0.05);
      pen.at('foredeck','floor');
      for(let i=0;i<16;i++){ const a=fh(fr[i]), b=fh(fr[i+1]), za=fdZ(fr[i]), zb=fdZ(fr[i+1]);
        pen.face([[-a,fr[i],za],[a,fr[i],za],[b,fr[i+1],zb],[-b,fr[i+1],zb]],M.fore,V.foreTone,0,[0,0,1]);
        if(M.nonskid && a>0.42 && i>0){ const c=a-0.24, d=Math.max(0.04,b-0.24); pen.face([[-c,fr[i],za+0.003],[c,fr[i],za+0.003],[d,fr[i+1],zb+0.003],[-d,fr[i+1],zb+0.003]],M.nonskid,-0.2,0.01,[0,0,1]); } }
      if(V.solePlanks) for(let x=-1.47;x<1.5;x+=0.21) for(let i=0;i<16;i++){ if(fh(fr[i+1])<Math.abs(x)+0.06) break;
        pen.face([[x-0.016,fr[i],fdZ(fr[i])+0.004],[x+0.016,fr[i],fdZ(fr[i])+0.004],[x+0.016,fr[i+1],fdZ(fr[i+1])+0.004],[x-0.016,fr[i+1],fdZ(fr[i+1])+0.004]],M.fore,V.foreTone-1.15,0.012,[0,0,1]); }
      // the bulkhead under the foredeck's after edge
      pen.at('main_deck','wall'); { const y=FD0-0.06, a=flat(y,DECK), b=flat(y,fdZ(y)); pen.face([[-a,y,DECK],[a,y,DECK],[b,y,fdZ(y)-0.03],[-b,y,fdZ(y)-0.03]],'cream',-1.6,0,[0,-1,0]); }
      // the short bulkheads that close the space beside the house, under the washboards
      for(const side of [-1,1]){ const y=HYaft, z1=wbZ(y)-0.01, i0=Math.min(HX,flat(y,DECK)); pen.face([[side*(i0-0.02),y,DECK],[side*flat(y,DECK),y,DECK],[side*flat(y,z1),y,z1],[side*(HX-0.02),y,z1]],'cream',-1.0,0,[0,-1,0]); }
      // on the foredeck: the post, the hatch to the store, the anchor in its chocks, a mooring coil
      pen.at('foredeck','fit');
      const B=V.P.bow, zp=fdZ(B[1]);
      pen.span(-0.055,0.055,B[1]-0.055,B[1]+0.055,zp,B[2]+0.13,'iron',1.0,0); pen.span(-0.17,0.17,B[1]-0.03,B[1]+0.03,B[2]+0.01,B[2]+0.065,'iron',1.4,0);
      { const ya=FD0+0.32*V.lK+0.10, l=0.24, w=Math.min(0.28,fh(ya+2*l)-0.25), y=ya+l, z=fdZ(ya+2*l)+0.05;
        if(w>0.12){ V.foreHatch=[0,y,z]; pen.span(-w,w,ya,ya+2*l,fdZ(ya)-0.02,z,M.hatch,V.solePlanks?-2.1:-0.4,0); pen.face([[-w+0.05,ya+0.05,z],[w-0.05,ya+0.05,z],[w-0.05,ya+2*l-0.05,z],[-w+0.05,ya+2*l-0.05,z]],M.lid,V.lidTone,0.01,[0,0,1]); }
        const ax=Math.min(0.62,fh(y)-0.2); if(ax>0.3){ const za=fdZ(y+0.3)+0.04; pen.bar([ax,y-0.32,za],[ax,y+0.36,za+0.05],0.04,'iron',1.2,0); pen.bar([ax-0.17,y-0.28,za+0.02],[ax+0.17,y-0.28,za+0.02],0.04,'iron',1.2,0);
          pen.ring([-ax,y,fdZ(y+0.12)+0.045],[1,0,0],[0,0.999,0.03],0.06,0.17,8,'rope',0.4,0.02,[0,0,1]); } }
      // the stern cleats, each on its pad
      pen.at('hull','fit');
      for(const c of V.P.stern){ pen.block([c[0],c[1],c[2]-0.02],[0.035,0.05,0.03],'iron',0.6,0.02); pen.block([c[0],c[1],c[2]+0.025],[0.035,0.13,0.02],'iron',1.6,0.02); }
      // the way up to the washboard: two wooden treads in the port forward corner of the deck
      const yb=HYaft-0.05, ya=yb-0.56, ym=(ya+yb)/2, wi=Math.min(washIn(ya),washIn(HYaft-0.06)), top=wbZ(ym), rise=(top-DECK)/3;
      V.steps={ ya, yb, ym, wi, top, rise };
      pen.at('main_deck','floor');
      pen.span(-wi-0.01,-(wi-0.26),ya,yb,DECK,DECK+2*rise,M.step,V.stepTone,0); pen.span(-(wi-0.26),-(wi-0.52),ya,yb,DECK,DECK+rise,M.step,V.stepTone,0);
      for(const [x,z] of [[-(wi-0.26),DECK+2*rise],[-(wi-0.52),DECK+rise]]) pen.face([[x-0.05,ya,z],[x,ya,z],[x,yb,z],[x-0.05,yb,z]],'iron',0.4,0.003,[0,0,1]);
    })();

    // ---- the house: her sides, the screen, the after wall about a real doorway, the glass, the roof ----
    const frontAt = (x,z,pr) => { const nz=(yFront(z+0.01)-yFront(z))/0.01, m=Math.hypot(1,nz); return [x, yFront(z)+(pr||0)/m, z-(pr||0)*nz/m]; };
    const pane = (P, n, a0,a1,z0,z1) => { const e=0.045;      // a light: the dark trim, the glass in it
      pen.face([P(a0-e,z0-e,0.012),P(a1+e,z0-e,0.012),P(a1+e,z1+e,0.012),P(a0-e,z1+e,0.012)],'iron',0.2,0.01,n);
      pen.face([P(a0,z0,0.018),P(a1,z0,0.018),P(a1,z1,0.018),P(a0,z1,0.018)],'glas',0.7,0.02,n);
    };
    (function house(){
      const lowS=(y)=>wbZ(y)-0.10, zT=HZ1, nY=V.noseY, HXf=V.HXf;
      pen.at('house','wall');
      for(const side of [-1,1]){ const x=side*HX, n=[side,0,0], P=(y,z,pr)=>[side*(HXat(y)+pr),y,z];
        const yn=nY==null?null:nY;
        if(yn==null){ const zb=lowS(HYaft), zf=lowS(FD0); pen.face([[x,HYaft,zb],[x,yFront(zf),zf],[x,yFront(zT),zT],[x,HYaft,zT]],'cream',0,0,n); }
        else { pen.face([[x,HYaft,lowS(HYaft)],[x,yn,lowS(yn)],[x,yn,zT],[x,HYaft,zT]],'cream',0,0,n);
          const zf=lowS(FD0); pen.face([[x,yn,lowS(yn)],[side*HXf,yFront(zf),zf],[side*HXf,yFront(zT),zT],[x,yn,zT]],'cream',0,0,[side,0.2,0]); }
        for(const w of win.side) pane(P,n,w.y0,w.y1,win.sill,win.head);
        const ye=yn==null?yFront(win.sill-0.13):yn;           // the belt moulding under the glass, and the hand rail over it
        pen.face([P(HYaft,win.sill-0.15,0.01),P(ye,win.sill-0.15,0.01),P(ye,win.sill-0.115,0.01),P(HYaft,win.sill-0.115,0.01)],'cream',-1.3,0.01,n);
        const zr=lerp(win.head+0.045,zT,0.55), yr=(yn==null?yFront(zr)-0.2:yn-0.05); pen.at('house','fit');
        pen.bar([side*(HX+0.06),HYaft+0.10,zr],[side*(HX+0.06),yr,zr],0.02,M.hand,V.handTone,0.01); pen.at('house','wall'); }
      const n=[0,1,-0.1], zf=lowS(FD0), fx=V.HXf;
      pen.face([[-fx,yFront(zf),zf],[fx,yFront(zf),zf],[fx,yFront(zT),zT],[-fx,yFront(zT),zT]],'cream',0.1,0,n);
      for(const [a,b] of win.front.panes) pane((x,z,pr)=>frontAt(x,z,pr),n,a,b,win.front.z0,win.front.z1);
      { const z=win.front.z0-0.115, P=(x,q)=>frontAt(x,q,0.01); if(z-0.04>fdZ(FD0)) pen.face([P(-fx,z-0.035),P(fx,z-0.035),P(fx,z),P(-fx,z)],'cream',-1.3,0.01,n); }
      const y=HYaft, na=[0,-1,0], D=door, A=(x,z,pr)=>[x,y-pr,z];
      const wall=(x0,x1,z0,z1)=>pen.face([[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1]],'cream',0,0,na);
      const dk=Math.min(HX,flat(HYaft,DECK));                 // under the washboard the wall stops at the bulwark
      const lowW=(x0,x1)=>pen.face([[x0,y,DECK],[x1,y,DECK],[x1<0?x1:HX,y,lowS(y)],[x1<0?-HX:x1<HX?x1:x0,y,lowS(y)]],'cream',0,0,na);
      pen.face([[-dk,y,DECK],[D.x0,y,DECK],[D.x0,y,lowS(y)],[-HX,y,lowS(y)]],'cream',0,0,na); wall(-HX,D.x0,lowS(y),zT);
      pen.face([[D.x1,y,DECK],[dk,y,DECK],[HX,y,lowS(y)],[D.x1,y,lowS(y)]],'cream',0,0,na); wall(D.x1,HX,lowS(y),zT);
      wall(D.x0,D.x1,D.z1,zT);
      pen.face([[D.x0,y+0.30,DECK],[D.x1,y+0.30,DECK],[D.x1,y+0.30,D.z1],[D.x0,y+0.30,D.z1]],'iron',-3,0,na);   // the dark of the room through the doorway
      pane((x,z,pr)=>A(x,z,pr),na,win.aft.x0,win.aft.x1,win.aft.z0,win.aft.z1);
      pen.at('house','fit');                                  // the door's casing and its sill
      for(const x of [D.x0-0.03,D.x1+0.03]) pen.span(x-0.028,x+0.028,y-0.03,y,DECK,D.z1+0.05,M.casing,V.casingTone,0.01);
      pen.span(D.x0-0.058,D.x1+0.058,y-0.03,y,D.z1,D.z1+0.055,M.casing,V.casingTone,0.01);
      pen.span(D.x0,D.x1,y-0.05,y+0.02,DECK,DECK+0.03,'iron',1.2,0.01);
      // the roof
      const Q=V.roof; pen.at('top','roof');
      if(Q.cove){ pen.span(-Q.hx-0.02,Q.hx+0.02,Q.y0-0.02,Q.y1+0.02,ROOFZ-0.004,ROOFZ+0.064,M.cove,0.3,0); pen.span(-Q.hx+0.03,Q.hx-0.03,Q.y0+0.03,Q.y1-0.03,ROOFZ+0.06,Q.top,'cream',0,0); }
      else pen.span(-Q.hx,Q.hx,Q.y0,Q.y1,Q.bot,Q.top,'cream',0,0);
      const e=0.15, w=0.032, zq=Q.top+0.002, X=Q.hx-e, Y0=Q.y0+e, Y1=Q.y1-e, ln=(a,b,c,d)=>pen.face([[a,b,zq],[c,b,zq],[c,d,zq],[a,d,zq]],'cream',-1.1,0.01,[0,0,1]);   // the moulded edge of the roof
      ln(-X,Y0,X,Y0+w); ln(-X,Y1-w,X,Y1); ln(-X,Y0,-X+w,Y1); ln(X-w,Y0,X,Y1);
      if(V.extAft!=null){ const yr=Q.y0+0.42*V.lK; ln(-X,yr,X,yr+w);        // where the hard top begins, and the grab bar under its lip
        pen.at('top','fit'); pen.bar([-(Q.hx-0.12),Q.y0+0.10*V.lK,ROOFZ-0.06],[(Q.hx-0.12),Q.y0+0.10*V.lK,ROOFZ-0.06],0.03,'steel',0.6,0);
        for(const s of [-1,1]) pen.bar([s*(HX-0.05),HYaft-0.02,ROOFZ-0.42],[s*(HX-0.02),HYaft-0.55*V.lK,ROOFZ-0.03],0.035,'cream',0.6,0); }  // the brackets that carry it
    })();

    // ---- her lamps, every one bolted to something ----
    const LAMPS = [];
    const lens=(id,kind,pos,mount,draw)=>{ LAMPS.push({ id, kind, pos, mount }); draw(pos); };
    (function lamps(){
      const N=V.P.nav, E=0.04;
      for(const side of [-1,1]){ const nm=side<0?'port':'star', mat=side<0?'safe':'grn';
        lens(nm,'sidelight',[side*Math.abs(N.port[0]),N.port[1],N.port[2]],'a dark hood on a wooden chock bolted to the covering board',(p)=>{
          const zc=sheer(p[1]), c=(dx,dy,dz,hx,hy,hz,m,b)=>pen.block([p[0]+side*dx,p[1]+dy,p[2]+dz],[hx,hy,hz],m,b,0.02);
          pen.at('hull','fit'); pen.span(p[0]-0.05,p[0]+0.05,p[1]-0.09,p[1]+0.09,zc-0.02,p[2]-0.045,M.step,0.2,0.02);
          c(-0.055,-0.01,0.015,0.02,0.10,0.065,'iron',0.3); c(-0.01,-0.09,0.015,0.055,0.02,0.065,'iron',0.3); c(0,0,0.075,0.06,0.10,0.016,'iron',1.4);
          pen.block([p[0],p[1],p[2]],[0.045,0.07,0.055],mat,0.9,0.03,{lit:LIT[nm],lamp:nm}); }); }
      lens('stern','stern',N.stern,'a short post stepped on the taffrail',(p)=>{ const zc=sheerU(0); pen.at('hull','fit');
        pen.span(-0.03,0.03,p[1]-0.03,p[1]+0.03,zc,p[2]-0.04,'iron',0.8,0.02); pen.block([0,p[1],p[2]],[0.05,0.05,0.045],'steel',2,0.03,{lit:LIT.white,lamp:'stern'}); pen.block([0,p[1],p[2]+0.06],[0.06,0.06,0.018],'iron',1.4,0.03); });
      lens('mast','masthead',N.mast,V.mastMount,(p)=>{ pen.at('rigging','rig');
        pen.block([p[0],p[1],p[2]-0.065],[0.06,0.06,0.02],'iron',0.8,0.02); pen.block(p,[0.05,0.05,0.05],'steel',2,0.03,{lit:LIT.white,lamp:'mast'}); pen.block([p[0],p[1],p[2]+0.065],[0.06,0.06,0.018],'iron',1.4,0.03); });
      lens('search','searchlight',V.P.search,'a pedestal through the front of the roof',(p)=>{ pen.at('top','fit');
        pen.prism([0,p[1]-0.03,V.roof.top],[0,p[1]-0.03,p[2]-0.05],0.05,6,'iron',0.6,0); pen.prism([0,p[1]-0.14,p[2]+0.03],[0,p[1],p[2]+0.03],0.085,8,'steel',-0.4,0);
        pen.ring([0,p[1]+0.004,p[2]+0.03],[1,0,0],[0,0,1],0,0.07,8,'steel',3,0.02,[0,1,0],{lit:LIT.white,lamp:'search'}); });
      const ds=[0,V.roof.y0+0.11,V.roof.bot-0.075];
      lens('deck','deck',ds,'a flat back against the underside of the roof’s after edge',(p)=>{ pen.at('top','fit');
        pen.block([0,p[1],p[2]+0.045],[0.13,0.075,0.03],'iron',0.6,0); pen.block([0,p[1],p[2]],[0.10,0.055,0.02],'steel',2,0.01,{lit:LIT.white,lamp:'deck'}); });
    })();

    // ---- the working gear at the starboard rail: the hauler on its table ----
    (function hauler(){ const [hx,hy,hz]=V.P.hauler, z=hz-0.14, xo=washIn(hy)+0.10, len=V.potLen, x0=hx-0.15, ya=hy-0.16-len, yb=hy+0.18;
      V.potTable={ x0, x1:xo, ya, yb:hy-0.16, z:z+0.03 };
      pen.at('hull','fit');
      pen.span(x0,xo,ya,yb,z-0.03,z+0.03,'steel',-1.9,0.01);                                        // the table: a plate from the washboard inboard
      pen.span(x0,x0+0.035,ya,hy-0.16,z+0.03,z+0.075,'steel',-0.6,0.012); pen.span(x0,xo,ya,ya+0.035,z+0.03,z+0.075,'steel',-0.6,0.012);   // its lip
      for(const y of [ya+0.10,yb-0.10]) pen.bar([x0+0.06,y,z-0.03],[washIn(y)+0.06,y,z-0.42],0.03,'steel',0.4,0);   // the braces under it
      pen.span(hx+0.02,hx+0.16,hy-0.11,hy+0.11,z+0.03,z+0.25,'iron',0.6,0);                          // the hydraulic motor
      pen.prism([hx-0.05,hy,hz+0.02],[hx+0.03,hy,hz+0.02],0.17,10,'steel',0,0);                     // the two plates the line runs between
      pen.prism([hx-0.07,hy,hz+0.02],[hx-0.05,hy,hz+0.02],0.06,6,'iron',0.6,0);
      if(V.davit){ const px=hx+0.22, py=hy-0.02, up=z+0.92; pen.at('hull','fit'); /* the hauler's own arm stands on the deck table: it stays when the roof and the mast on it lift */
        pen.bar([px,py,z],[px,py,up],0.036,'steel',0.6,0); pen.bar([px,py,up],[px+0.46,py,up+0.10],0.034,'steel',0.6,0); pen.block([px+0.46,py,up-0.02],[0.045,0.06,0.08],'iron',1.0,0); }
    })();
    V.gear(pen, { half, sheer, fdZ, wbZ, HX, washIn });

    // ---- the door's leaf, hinged on the port jamb, swinging aft over the deck ----
    const HINGE_DEG = V.doorDeg;
    function doorFaces(t){ if(t && typeof t==='object') t=t.doorOpen!=null?t.doorOpen:t.door; t=clamp01(+t||0);
      const list=[], back=pen.into(list,false); pen.at('house','wall');
      const D=door, a=t*HINGE_DEG*DEG, w=D.x1-D.x0, d=[Math.cos(a),-Math.sin(a)], n=[-Math.sin(a),-Math.cos(a)], th=0.04, z0=DECK+0.03, z1=D.z1;
      const P=(s,k,z)=>[D.x0+d[0]*w*s+n[0]*k, HYaft+d[1]*w*s+n[1]*k, z], n3=[n[0],n[1],0], d3=[d[0],d[1],0];
      pen.face([P(0,th,z0),P(1,th,z0),P(1,th,z1),P(0,th,z1)],M.leaf,V.leafTone,0,n3); pen.face([P(0,0,z0),P(1,0,z0),P(1,0,z1),P(0,0,z1)],M.leaf,V.leafTone-0.6,0,v_mul(n3,-1));
      pen.face([P(1,0,z0),P(1,th,z0),P(1,th,z1),P(1,0,z1)],M.leaf,V.leafTone-0.4,0,d3); pen.face([P(0,0,z1),P(1,0,z1),P(1,th,z1),P(0,th,z1)],M.leaf,V.leafTone+0.4,0,[0,0,1]);
      const G=(s0,s1,za,zb,mat,b,k)=>{ for(const [kk,nn] of [[th+k,n3],[-k,v_mul(n3,-1)]]) pen.face([P(s0,kk,za),P(s1,kk,za),P(s1,kk,zb),P(s0,kk,zb)],mat,b,0.01+k,nn); };
      const zg0=z0+(z1-z0)*0.60, zg1=z1-0.14; G(0.17,0.83,zg0-0.04,zg1+0.04,'iron',0.2,0.005); G(0.24,0.76,zg0,zg1,'glas',0.7,0.009);
      const pz0=z0+0.14, pz1=zg0-0.16, l=0.05; G(0.17,0.83,pz0,pz0+0.034,M.leaf,V.leafTone-1.3,0.004); G(0.17,0.83,pz1-0.034,pz1,M.leaf,V.leafTone-1.3,0.004); G(0.17,0.17+l,pz0,pz1,M.leaf,V.leafTone-1.3,0.004); G(0.83-l,0.83,pz0,pz1,M.leaf,V.leafTone-1.3,0.004);
      for(const zh of [z0+0.22,z1-0.24]) pen.block([D.x0-0.005,HYaft-0.05,zh],[0.028,0.028,0.055],'iron',1.2,0.02);   // the two hinges on the jamb
      const hz=z0+(z1-z0)*0.5; G(0.86,0.95,hz-0.06,hz+0.06,V.pullMat,1.2,0.012);
      back(); return list; }

    // ---- the room behind the glass ----
    const HXz=(y,z)=>V.noseY==null||y<=V.noseY?HXat(y):Math.min(HXat(y),lerp(HX,V.HXf,clamp01((y-V.noseY)/(yFront(z)-V.noseY))));   // the wall's half width at a height, forward where it draws in
    const inner=(y,z)=>{ const hw=HXz(y,z)-LIN; return z<sheer(y)-0.05 ? Math.min(hw, half(y,z)-TH-0.012) : hw; };
    const yIn=(z)=>yFront(z)-LIN, Y0=HYaft+LIN, ZF=DECK+0.012;
    const U=V.fit(inner);                                         // where the furniture stands
    let CUD=null;
    (function room(){
      const back=pen.into(RF,true);
      const zs=[ZF, DECK+0.40, Math.max(DECK+0.5,sheer(HYaft)-0.20), win.sill-0.06, CEIL], NT=8;
      pen.at('house','floor');
      for(let i=0;i<NT;i++){ const a=lerp(Y0,yIn(ZF),i/NT), b=lerp(Y0,yIn(ZF),(i+1)/NT); pen.face([[-inner(a,ZF),a,ZF],[inner(a,ZF),a,ZF],[inner(b,ZF),b,ZF],[-inner(b,ZF),b,ZF]],'sole',0,0,[0,0,1]); }
      if(V.solePlanks) for(let x=-1.05;x<1.1;x+=0.21){ const ye=yIn(ZF)-0.05; if(inner(ye,ZF)>Math.abs(x)+0.04) pen.face([[x-0.016,Y0,ZF+0.002],[x+0.016,Y0,ZF+0.002],[x+0.016,ye,ZF+0.002],[x-0.016,ye,ZF+0.002]],'sole',-1.2,0.01,[0,0,1]); }
      pen.at('house','lining');
      for(let k=0;k+1<zs.length;k++){ const za=zs[k], zb=zs[k+1];
        for(const side of [-1,1]) for(let i=0;i<NT;i++){ const y=(t,z)=>lerp(Y0,yIn(z),t/NT), P=(t,z)=>[side*inner(y(t,z),z),y(t,z),z];
          pen.face([P(i,za),P(i+1,za),P(i+1,zb),P(i,zb)],'lining',k===2?-1.0:-0.3,0,[-side,0,0]); }
        const O=V.cuddy, f=(x0,x1,z0,z1)=>{ if(z1-z0<1e-6) return; const X=(x,z)=>Math.max(-inner(yIn(z),z),Math.min(inner(yIn(z),z),x)); pen.face([[X(x0,z0),yIn(z0),z0],[X(x1,z0),yIn(z0),z0],[X(x1,z1),yIn(z1),z1],[X(x0,z1),yIn(z1),z1]],'lining',k===2?-1.0:-0.3,0,[0,-1,0]); };
        if(O && za<O.z1){ const zc=Math.min(zb,O.z1); f(-9,O.x0,za,zc); f(O.x1,9,za,zc); f(-9,9,zc,zb); } else f(-9,9,za,zb); }
      for(const side of [-1,1]) for(const w of win.side){ const x=side*(HX-LIN-0.004); pen.face([[x,w.y0,win.sill],[x,w.y1,win.sill],[x,w.y1,win.head],[x,w.y0,win.head]],'glas',2.2,0.01,[-side,0,0]); }
      for(const [a,b] of win.front.panes){ const P=(x,z)=>frontAt(x,z,-LIN-0.004); pen.face([P(a,win.front.z0),P(b,win.front.z0),P(b,win.front.z1),P(a,win.front.z1)],'glas',2.2,0.01,[0,-1,0.1]); }
      { const n=[0,1,0], iw=inner(Y0,ZF), hw=HX-LIN, zk=zs[2], D=door, q=(P)=>pen.face(P.map(([x,z])=>[x,Y0,z]),'lining',-0.3,0,n);
        const im=inner(Y0,zk-0.001);
        q([[-iw,ZF],[D.x0,ZF],[D.x0,zk],[-im,zk]]); q([[-hw,zk],[D.x0,zk],[D.x0,CEIL],[-hw,CEIL]]); q([[D.x1,ZF],[iw,ZF],[im,zk],[D.x1,zk]]); q([[D.x1,zk],[hw,zk],[hw,CEIL],[D.x1,CEIL]]); q([[D.x0,D.z1],[D.x1,D.z1],[D.x1,CEIL],[D.x0,CEIL]]);
        const g=win.aft; pen.face([[g.x0,Y0+0.004,g.z0],[g.x1,Y0+0.004,g.z0],[g.x1,Y0+0.004,g.z1],[g.x0,Y0+0.004,g.z1]],'glas',2.2,0.01,n); }
      pen.at('house','fit');
      const on=(o)=>({ x0:o.x0,x1:o.x1,y0:o.y0,y1:o.y1 }), put=(o,h,mat,b,z0)=>pen.span(o.x0,o.x1,o.y0,o.y1,(z0==null?ZF:z0),DECK+h,mat,b||0,0);
      // the helm: the console across her, the wheel on its after face, the chair
      const c=U.console, hub=V.hub, seat=V.seat, zt=DECK+c.h, w=c.x1-c.x0;
      V.drawConsole(pen, c, hub, zt, DECK);
      { const rk=WHEEL_GEO.rake*DEG, ax=[0,-Math.cos(rk),Math.sin(rk)], e1=[1,0,0], e2=v_cross(ax,e1), t={tag:1};
        pen.ring(hub,e1,e2,WHEEL_GEO.rimIn,WHEEL_GEO.rad,WHEEL_GEO.seg,V.wheelMat,1.6,0.02,ax,t); pen.ring(hub,e1,e2,0,WHEEL_GEO.hubR+0.02,6,'steel',0.4,0.02,ax,t);
        for(const a of [90,210,330]){ const u=[Math.cos(a*DEG),Math.sin(a*DEG)], q=(r,s)=>v_add(hub,v_add(v_mul(e1,r*u[0]-s*u[1]),v_mul(e2,r*u[1]+s*u[0]))); pen.face([q(0.05,-0.017),q(0.14,-0.017),q(0.14,0.017),q(0.05,0.017)],'steel',0.8,0.02,ax,t); }
        if(V.knob){ const k=v_add(hub,v_add(v_mul(e2,0.16),v_mul(ax,0.04))); pen.block(k,[0.03,0.03,0.03],'joinery',1.4,0.02,t); } }
      if(!V.jumpSeat) pen.span(seat[0]-0.05,seat[0]+0.05,seat[1]-0.05,seat[1]+0.05,ZF,seat[2]-0.10,'steel',-0.5,0); else pen.span(U.stove.x1,seat[0]-V.seatHalf+0.02,seat[1]-0.05,seat[1]+0.05,seat[2]-0.14,seat[2]-0.09,'steel',0.5,0); pen.block([seat[0],seat[1],seat[2]-0.05],[V.seatHalf,0.20,0.05],'cushion',0.3,0); pen.block([seat[0],seat[1]-0.23,seat[2]+0.20],[V.seatHalf,0.04,0.25],'cushion',0.3,0);
      // the stove and its counter to port, the prep board at its forward end, the store cupboard under it
      { const s=U.stove; put(s,0.86,'joinery',0); pen.span(s.x0,s.x1,s.y0,s.y1,DECK+0.86,DECK+0.90,'steel',-0.3,0);
        const ym=lerp(s.y0,s.y1,0.34), xm=(s.x0+s.x1)/2; pen.span(xm-0.17,xm+0.17,ym-0.17,ym+0.17,DECK+0.90,DECK+0.93,'console',0.4,0); pen.ring([xm,ym,DECK+0.934],[1,0,0],[0,1,0],0,0.10,8,'safe',0,0.01,[0,0,1]);
        const yp=lerp(s.y0,s.y1,0.80); pen.span(xm-0.16,xm+0.16,yp-0.11,yp+0.11,DECK+0.90,DECK+0.925,'joinery',1.6,0);
        pen.face([[s.x1+0.003,lerp(s.y0,s.y1,0.08),DECK+0.12],[s.x1+0.003,lerp(s.y0,s.y1,0.46),DECK+0.12],[s.x1+0.003,lerp(s.y0,s.y1,0.46),DECK+0.74],[s.x1+0.003,lerp(s.y0,s.y1,0.08),DECK+0.74]],'joinery',1.2,0.01,[1,0,0]); }
      // the locker to starboard, the cooler, the bunk
      if(!U.locker.under){ const k=U.locker, x=k.x0-0.003, y=lerp(k.y0,k.y1,0.5); put(k,k.h,'joinery',0.2); pen.face([[x,y-0.015,DECK+0.08],[x,y+0.015,DECK+0.08],[x,y+0.015,DECK+k.h-0.08],[x,y-0.015,DECK+k.h-0.08]],'joinery',-1.6,0.01,[-1,0,0]); }
      { const k=U.cooler; put(k,0.36,'cushion',0.2); pen.span(k.x0-0.01,k.x1+0.01,k.y0-0.01,k.y1+0.01,DECK+0.36,DECK+0.43,'lining',0.4,0); }
      if(U.bunk){ const k=U.bunk; put(k,0.36,'joinery',0); pen.span(k.x0+0.02,k.x1-0.02,k.y0+0.02,k.y1-0.02,DECK+0.36,DECK+0.46,'cushion',0.4,0); pen.span(k.x0+0.06,k.x1-0.06,k.y0+0.05,k.y0+0.34,DECK+0.46,DECK+0.53,'lining',0.8,0);
        if(k.drawers){ const x=k.x0-0.003, m=(k.y0+U.cooler.y0)/2; for(const [a,b] of [[k.y0+0.05,m-0.03],[m+0.03,U.cooler.y0-0.05]]){ pen.face([[x,a,DECK+0.07],[x,b,DECK+0.07],[x,b,DECK+0.31],[x,a,DECK+0.31]],'joinery',1.2,0.01,[-1,0,0]); pen.face([[x-0.002,(a+b)/2-0.06,DECK+0.18],[x-0.002,(a+b)/2+0.06,DECK+0.18],[x-0.002,(a+b)/2+0.06,DECK+0.21],[x-0.002,(a+b)/2-0.06,DECK+0.21]],'joinery',-1.6,0.014,[-1,0,0]); } } }
      // the second berth, across the house under the windscreen: a box to the hull's sides, a mattress, the pillow to port
      if(U.berth){ const b=U.berth, zt=DECK+b.h, zb=ZF, P=(x,y,z)=>[x,y,z], A=(z)=>inner(b.y0,z), B=(z)=>inner(b.y1,z), zm=(zb+zt)/2;
        for(const [z0,z1] of [[zb,zm],[zm,zt]]) pen.face([P(-A(z0),b.y0,z0),P(A(z0),b.y0,z0),P(A(z1),b.y0,z1),P(-A(z1),b.y0,z1)],'joinery',0,0,[0,-1,0]);
        for(const x of [-0.30,0.30]) pen.face([P(x-0.24,b.y0-0.003,zb+0.10),P(x+0.24,b.y0-0.003,zb+0.10),P(x+0.24,b.y0-0.003,zt-0.08),P(x-0.24,b.y0-0.003,zt-0.08)],'joinery',1.2,0.01,[0,-1,0]);
        const t=zt+0.10, a=Math.min(A(zt),A(t)), c=Math.min(B(zt),B(t)); pen.face([P(-a,b.y0,t),P(a,b.y0,t),P(c,b.y1,t),P(-c,b.y1,t)],'cushion',0.4,0,[0,0,1]); pen.face([P(-a,b.y0,zt),P(a,b.y0,zt),P(a,b.y0,t),P(-a,b.y0,t)],'cushion',0,0,[0,-1,0]);
        pen.span(-c+0.02,-c+0.30,b.y0+0.08,b.y1-0.06,t,t+0.07,'lining',0.8,0); }
      // the cabin lamp on the deckhead
      { const p=V.P.cabin; lens('cabin','cabin',p,'a brass gimbal screwed to a beam under the roof',()=>{ pen.at('top','fit'); /* it hangs from the roof and lifts with it */ pen.span(-0.30,0.30,p[1]-0.035,p[1]+0.035,CEIL-0.06,CEIL-0.005,'joinery',0,0);
          pen.span(-0.02,0.02,p[1]-0.02,p[1]+0.02,p[2]+0.05,CEIL-0.05,'steel',0,0); pen.prism([0,p[1],p[2]-0.05],[0,p[1],p[2]+0.05],0.08,8,'steel',2,0,0.05,{lit:LIT.cabin,lamp:'cabin'}); }); }
      // the cuddy, a step down forward: the Cape boat has a berth a side, the lobster boats one across the bow
      if(V.cuddy){ const O=V.cuddy, zf=O.soleZ, ya=O.y0+0.02, top=(y)=>fdZ(y)-0.06, hw=(y,z)=>half(y,z)-TH-0.012; pen.at('below','floor');
        let ye=ya; while(ye<O.y1 && fair(uAt(ye+0.05,0)).kz+0.05<zf) ye+=0.05; const n=10, yy=rowsOf(ya,ye,n), E=O.y1, ys=rowsOf(ya,E,14), stemAt=(z)=>HALF+V.bowRake(1,fracOf(fair(1),z)), base=(y)=>{ let z=Math.max(zf,fair(uAt(y,0)).kz+0.06); while(z<top(y)-0.3 && stemAt(z)<y+0.14) z+=0.02; return z; };
        for(let i=0;i<n;i++){ const a=hw(yy[i],zf), b=hw(yy[i+1],zf); pen.face([[-a,yy[i],zf],[a,yy[i],zf],[b,yy[i+1],zf],[-b,yy[i+1],zf]],'sole',0,0,[0,0,1]); }
        pen.at('below','lining');
        for(const side of [-1,1]) for(let i=0;i<14;i++) for(let k=0;k<6;k++){ const P=(y,q)=>{ const z=lerp(base(y),top(y),q/6); return [side*Math.max(0.02,hw(y,z)),y,z]; };
          pen.face([P(ys[i],k),P(ys[i+1],k),P(ys[i+1],k+1),P(ys[i],k+1)],'lining',-0.4,0,[-side,0,0.1]); }
        { const a=hw(E,base(E)), b=hw(E,top(E)); pen.face([[-a,E,base(E)],[a,E,base(E)],[b,E,top(E)],[-b,E,top(E)]],'lining',-0.6,0,[0,-1,0]); }
        { const y=ya, w0=hw(y,zf), w1=hw(y,top(y)), zt=Math.min(O.z1,top(y)), n1=[0,1,0], at=(z)=>hw(y,z);      // the after bulkhead about the companionway
          const zs=rowsOf(zf,top(y),8); for(let i=0;i<8;i++){ const a=zs[i], b=zs[i+1], cuts=a<zt&&b>zt?[a,zt,b]:[a,b]; for(let k=0;k+1<cuts.length;k++){ const p=cuts[k], q=cuts[k+1], A=at(p), B=at(q);
            if(p>=zt-1e-9) pen.face([[-A,y,p],[A,y,p],[B,y,q],[-B,y,q]],'lining',-0.6,0,n1);
            else for(const s of [-1,1]){ const e=(w)=>Math.min(w,s<0?-O.x0:O.x1); pen.face([[s*e(A),y,p],[s*A,y,p],[s*B,y,q],[s*e(B),y,q]],'lining',-0.6,0,n1); } } } }
        pen.at('below','fit'); const zb=zf+(O.h||0.45), b0=O.b0, b1=O.b1, inn=(y)=>O.single?0:lerp(0.30,0.05,(y-b0)/(b1-b0)), berths=[];
        for(const side of [-1,1]){ const out=(y,z)=>Math.max(inn(y)+0.05,hw(y,z)-0.01), P=(y,x,z)=>[side*x,y,z], m=6, r=rowsOf(b0,b1,m);
          for(let i=0;i<m;i++){ const a=r[i], b=r[i+1];
            pen.face([P(a,inn(a),zb+0.08),P(a,out(a,zb),zb+0.08),P(b,out(b,zb),zb+0.08),P(b,inn(b),zb+0.08)],'cushion',0.4,0,[0,0,1]);
            if(!O.single) pen.face([P(a,inn(a),zb),P(b,inn(b),zb),P(b,inn(b),zb+0.08),P(a,inn(a),zb+0.08)],'cushion',0,0,[-side,0,0]);
            const za=Math.max(zf,base(a)), zc=Math.max(zf,base(b)); if(zb-za>0.02 && !O.single) pen.face([P(a,inn(a),za),P(b,inn(b),Math.min(zc,zb)),P(b,inn(b),zb),P(a,inn(a),zb)],'joinery',0,0,[-side,0,0]); }
          { const z0=Math.max(zf,base(b0)), zz=rowsOf(z0,zb+0.08,5), X=(z)=>Math.max(inn(b0)+0.005,hw(b0,z)-0.01); for(let i=0;i<5;i++) pen.face([P(b0,inn(b0),zz[i]),P(b0,X(zz[i]),zz[i]),P(b0,X(zz[i+1]),zz[i+1]),P(b0,inn(b0),zz[i+1])],'joinery',0.2,0,[0,-1,0]); }
          const px=(inn(b0)+out(b0,zb))/2; if(!O.single) pen.span(side*px-0.19,side*px+0.19,b0+0.05,b0+0.32,zb+0.08,zb+0.15,'lining',0.9,0); else if(side>0) pen.span(-Math.min(0.24,px),Math.min(0.24,px),b0+0.04,b0+0.24,zb+0.08,zb+0.14,'lining',0.9,0);
          const poly=r.map((y)=>[q3(side*inn(y)),q3(y)]), o2=r.slice().reverse().map((y)=>[q3(side*out(y,zb)),q3(y)]), ring=poly.concat(o2); const ym=(b0+b1)/2-(O.single?0:0.2), xm=(inn(ym)+out(ym,zb))/2; berths.push({ side, poly: side<0?ring:ring.reverse(), corners:(side>0?[[inn(b0),b0],[out(b0,zb),b0],[out(b1,zb),b1],[inn(b1),b1]]:[[-out(b0,zb),b0],[-inn(b0),b0],[-inn(b1),b1],[-out(b1,zb),b1]]).map((p)=>p.map(q3)), at:[O.single?0:side*xm,ym,zb+0.08] }); }
        if(O.single) berths.length=1;
        pen.at('house','fit'); const rz=(DECK-zf)/2;                                       // the companionway's steps: one tread between the soles
        pen.at('below','floor'); { const w=hw(Math.min(ye,ya+0.30),zf)-0.01; pen.span(Math.max(O.x0+0.02,-w),Math.min(O.x1-0.02,w),ya+0.02,Math.min(ye,ya+0.30),zf,zf+rz,'joinery',0.6,0); }
        CUD={ ya, ye, hw, zf, zb:zb+0.08, berths, top:zf+rz, b0, headroom:q3(top(ya)-zf) }; }
      back();
    })();
    for(const p of RF) p.it=true;

    // ---- wear marks (docs/art/boat-wear-and-upkeep.md) ----
    (function wear(){
      const put=(f,lv,ro)=>{ WF.push(Object.assign(f,{lv:LV[lv],ro:RO[ro],it:false})); };
      const dz=V.solePlanks?DECK:DECK+0.004, base=V.solePlanks?0:0.01, sTone=V.solePlanks?V.marginTone:V.soleTone;
      let seed=1; const w0=V.solePlanks?0.21:0.13;
      const dk=(mat,xa,xb,ya,yb)=>{ if(V.solePlanks){ xa=-1.68+0.21*Math.round((xa+1.68)/0.21); xb=xa+0.21*Math.max(2,Math.round((xb-xa)/0.21)); }   // on a planked deck a stain keeps to its boards
        for(const [x0,x1,a,b,heart] of stainStrips(xa,xb,ya,yb,w0,seed++)){ const lim=(y)=>flat(y,DECK)-(V.solePlanks?0.06:0.20*V.bK+0.02), m=Math.min(lim(a),lim(b)); if(Math.abs((x0+x1)/2)+0.03>m) continue; const X=(x)=>Math.max(-m,Math.min(m,x)), yb2=Math.min(b,HYaft-0.05);
          put({ v:facing([[X(x0),a,dz],[X(x1),a,dz],[X(x1),yb2,dz],[X(x0),yb2,dz]],[0,0,1]), mat, b:sTone-(heart?0.75:0), db:base+WEAR_LIFT+(heart?0.002:0) },'main_deck','floor'); } };
      const cy=(f)=>lerp(YSTERN,HYaft,f), k=V.bK, h=V.P.hauler, xm=Math.min(1.25*k,flat(cy(0.3),DECK)-0.24*k-0.05);
      dk('dmuck',0.62*k,xm,h[1]-1.05*V.lK,h[1]+0.35*V.lK); dk('dmuck',-xm,-0.62*k,cy(0.22),cy(0.50));
      dk('dweed',-0.58*k,0.40*k,cy(0.035),cy(0.125)); dk('dweed',0.62*k,xm,cy(0.09),cy(0.27));
      // on her sides: the band between the waterline and the first seam, and between two seams
      const bandIx=(n)=>{ const B=bandsAt(0.5); let c=0; for(let i=0;i<B.length;i++) if(B[i][2]==='hull' && B[i][3]===(V.hullTone||0) && c++===n) return i; };
      const hp=(side,mat,ya,yb,band,at)=>{ const out=[side,0.15,-0.1], ix=bandIx(band), a0=(ya+HALF)/L, b0=(yb+HALF)/L, C=alongCuts(a0,b0,14,NSEG);
        for(let j=0;j+1<C.length;j++){ const a=C[j], b=C[j+1], qa=at((a-a0)/(b0-a0)), qb=at((b-a0)/(b0-a0)); if(!qa||!qb) continue;
          const i=Math.min(NSEG-1,Math.floor((a+b)/2*NSEG)), u0=i/NSEG, u1=(i+1)/NSEG, A=bandsAt(u0)[ix], B=bandsAt(u1)[ix];
          const raw=[skin(side,u0,A[0]),skin(side,u1,B[0]),skin(side,u1,B[1]),skin(side,u0,A[1])], v=facing(raw,out), rev=v!==raw, sa=clamp01((a-u0)/(u1-u0)), sb=clamp01((b-u0)/(u1-u0));
          put(wMark({v,b:V.hullTone||0,db:0},[[sa,qa[0]],[sb,qb[0]],[sb,qb[1]],[sa,qa[1]]].map(([s,t])=>[s,rev?1-t:t]),mat,out),'hull','shell'); } };
      const m=lerp(-HALF,HALF,0.40), rubs=(side,ya,yb)=>{ for(let r=0;r<3;r++) hp(side,'scuff',ya,yb,1,rubAt(r)); };
      hp(1,'hscum',m-0.20*L,m+0.12*L,0,scumAt(0.02,0.62)); hp(-1,'hscum',m-0.24*L,m+0.02*L,0,scumAt(0.02,0.62)); hp(-1,'hscum',m+0.05*L,m+0.17*L,0,scumAt(0.02,0.42));
      rubs(1,h[1]-1.1*V.lK,h[1]+0.35*V.lK); rubs(-1,m-0.18*L,m-0.05*L); rubs(-1,m,m+0.12*L); rubs(1,0.20*L,0.32*L);
    })();

    // ==== the hull layout ====
    const LAMP_BY={}; LAMPS.forEach((l)=>{ LAMP_BY[l.id]=l; });
    function faceList(state){ const w=state && state.wear!=null && state.wear!==false; return w ? F.concat(WF) : F.slice(); }
    const interiorFaces=()=>RF.slice();
    function partFaces(id,state){ if(id==='door') return doorFaces(state); if(id==='wheel') return RF.filter((f)=>f.tag===1);
      if(id==='rigging') return F.filter((f)=>f.lv===LV.rigging); if(id==='lamps') return F.filter((f)=>f.lamp); return []; }
    function fitCheck(tol){ tol=tol==null?0.01:tol; let worst=0, at=null, outside=0, nv=0;
      for(const f of RF) for(const p of f.v){ nv++; const y=p[1], z=p[2], fwd=y>yFront(Math.max(z,DECK))-0.001, zs=sheer(y);
        const e=(f.lv===LV.below) ? Math.max(Math.abs(p[0])-half(y,z), z-(zs-V.fdDrop), fair(uAt(y,0)).kz-z) : Math.max(Math.abs(p[0])-(z<zs?half(y,z):HXat(y)), Math.abs(p[0])-HXz(y,z), HYaft-y, y-yFront(z), DECK-z, z-HZ1);
        if(e>tol) outside++; if(e>worst){ worst=e; at=v3(p); } }
      return { tol, faces:RF.length, vertices:nv, outside, worst:q3(worst), worstAt:at }; }
    const CUTAWAY={ ghost:{ deck:[], house:['top','house','rigging'] }, gate:{ deck:[], house:['top','house','rigging'] }, shows:{ deck:null, house:'house' },
      note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). deck lifts nothing. house lifts the roof, the house and the mast and gear that stand on the roof.' };
    if(V.cuddy){ CUTAWAY.ghost.below=['top','house','foredeck','rigging']; CUTAWAY.gate.below=['top','house','foredeck','rigging']; CUTAWAY.shows.below='below'; CUTAWAY.note+=' below lifts the foredeck too, and shows the cuddy.'; }
    const { render, renderCut }=layoutOf({ painter, CUTAWAY, faceList, doorFaces, interiorFaces, matsFor:tables.matsFor });
    function doorGeo(){ const D=door, w=D.x1-D.x0, z1=D.z1; const clearAt=q3(Math.min(1,Math.acos(Math.max(-1,Math.min(1,(w-2*R)/w)))/DEG/HINGE_DEG));
      const keep=[[q3(D.x0),q3(HYaft)]]; for(let k=0;k<=8;k++){ const a=k/8*HINGE_DEG*DEG; keep.push([q3(D.x0+w*Math.cos(a)),q3(HYaft-w*Math.sin(a))]); }
      return { id:'wheelhouse_door', kind:'hinge', face:'aft', y:q3(HYaft), x0:q3(D.x0), x1:q3(D.x1), z0:q3(DECK), z1:q3(z1), sillZ:q3(DECK),
        hinge:{ x:q3(D.x0), y:q3(HYaft), z0:q3(DECK), z1:q3(z1), side:'port' }, maxDeg:HINGE_DEG, swings:'aft', opensTo:'aft', clearAt, keepClear:keep, leaf:'doorFaces(t)', lv:'house', ro:'wall',
        clear:{ width:q3(w), height:q3(z1-DECK) },
        note:'the wheelhouse door in its after wall: hinged on the port jamb, swinging aft over the deck to stand fore and aft. Shut until opened. keepClear is the swept arc, the leaf’s collider. Before this rig it slid.' }; }
    const zFA=q3(fdZ(FD0)), roofTop=q3(V.roof.top);
    function levels(){ const o=[
      { id:'main_deck', deck:'cockpit', sole:DECK, ceil:null, kind:'open', soleZ:DECK, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:V.extAft==null?'the open working deck; the washboards beside the house and the step up to them are its way forward':'the working deck: open, but for the hard top over its forward end (from y '+q3(V.extAft)+' to the house, its underside '+q3(V.roof.bot)+')' } },
      { id:'house', deck:'house_sole', sole:DECK, ceil:q3(CEIL), kind:'hard', soleZ:DECK, ceilingZ:q3(CEIL), ceiling:{ kind:'hard', lid:'top', z:q3(CEIL), of:'the underside of the wheelhouse roof (level top); it lifts under cut key house' } },
      { id:'foredeck', deck:'foredeck', sole:zFA, ceil:null, kind:'open', soleZ:zFA, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'raked: it follows the sheer, '+q3(V.fdDrop)+' m under it, from '+zFA+' at the house to '+q3(fdZ(yTip))+' at the bow' } },
      { id:'top', deck:'wheelhouse_roof', sole:roofTop, ceil:null, kind:'open', soleZ:roofTop, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'not a standing surface (see _excluded wheelhouse_roof)' } } ];
      if(CUD) o.push({ id:'below', deck:'cuddy_sole', sole:q3(CUD.zf), ceil:q3(CUD.zf+CUD.headroom), kind:'hard', soleZ:q3(CUD.zf), ceilingZ:q3(CUD.zf+CUD.headroom), ceiling:{ kind:'raked', lid:'foredeck', z:q3(CUD.zf+CUD.headroom), of:'the foredeck’s underside, rising toward the bow; the figure is at the companionway, the lowest' } });
      return o; }
    const lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.mount }));
    function geometry(){ return { schema:'hidden-harbours/hull-geometry@1', rig:V.rig, exportSymbol:V.sym, hull:V.id, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:levels(), cutaway:JSON.parse(JSON.stringify(CUTAWAY)), door:doorGeo(), lamps:lampRows(),
      parts:[ { id:'wheel', group:'tag', tag:1, lv:'house', ro:'fit', room:true, hub:v3(V.hub), axis:v3([0,-Math.cos(WHEEL_GEO.rake*DEG),Math.sin(WHEEL_GEO.rake*DEG)]), rake_deg:WHEEL_GEO.rake, radius:WHEEL_GEO.rad, note:'the wheel is in the room (interiorFaces, tag 1): it turns about axis through hub' },
        { id:'door', group:'doorFaces', lv:'house', ro:'wall', kind:'hinge', maxDeg:HINGE_DEG, opensTo:'aft', note:'doorFaces(t): see door' } ],
      states:{ doorOpen:'0..1 (render option; the leaf is doorFaces(t))' } }; }

    // ---- the walk: written to her walk file by checks/hull-walk.mjs, never by hand ----
    const mm=(v)=>Math.floor(v*1000)/1000, clear=(x,y)=>x;
    const way=(y)=>mm(Math.min(washIn(y)-R, half(y,DECK)-TH-0.02)), wayS=(y)=>{ const p=V.potTable; return (y>p.ya-R && y<V.P.hauler[1]+0.18+R) ? mm(Math.min(way(y),p.x0-R)) : way(y); };
    function walk(){
      const yA=q3(YSTERN+0.24-0.05+R), yB=q3(HYaft-R), ys=[], st=V.steps, P=V.potTable, brk=[P.ya-R-0.001,P.ya-R+0.001,V.P.hauler[1]+0.18+R-0.001,V.P.hauler[1]+0.18+R+0.001].map(q3);
      for(let y=yA;y<yB-1e-6;y+=0.4) ys.push(q3(y)); ys.push(yB); for(const b of brk) if(b>yA+0.01&&b<yB-0.01) ys.push(b); ys.sort((a,b)=>a-b);
      const holes=V.solids.map((s)=>grow(s[0],s[1],s[2],s[3])), sx=q3(-(st.wi-0.52-R)); holes.push(rect(-(st.wi+0.1),st.ya-R,sx,HYaft));
      const cockpit={ id:'cockpit', cut:'deck', z:DECK, poly:ys.map((y)=>[wayS(y),y]).concat(ys.slice().reverse().map((y)=>[-way(y),y])), holes,
        note:'the working deck from the taffrail to the house, one floor. Its edge is the washboards’ coaming; to starboard the hauler’s table stands in over it.' };
      // up two treads in the port forward corner to the washboard
      const a0=sx, a1=q3(-(st.wi+0.05)), steps={ id:'washboard_steps', kind:'stair', cut:'deck', cutHi:'deck', cutLo:'deck', zMid:q3((DECK+st.top)/2), ramp:{ axis:'x', a0, a1, z0:DECK, z1:q3(st.top) }, poly:rect(q3(a1-0.08),st.ya+0.10,q3(a0+0.02),HYaft-R), holes:[],
        treads:2, rise_m:q3(st.rise), going_m:0.26, note:'two wooden treads against the bulwark: '+q3(st.rise)+' m a rise, deck to washboard' };
      // the washboards, in lengths that follow the sheer, and the foredeck
      const wx=(y)=>{ const o=half(y,sheer(y)), hi=o-0.06-0.11, lo=(y>HYaft-0.02?HXat(y)+R-0.03:washIn(y)+0.05); return hi-lo<0.06 ? [ (y>HYaft-0.02?(HXat(y)+o-0.06)/2:(lo+hi)/2)-0.03, (y>HYaft-0.02?(HXat(y)+o-0.06)/2:(lo+hi)/2)+0.03 ] : [lo,hi]; };
      const fy0=q3(FD0+R), fhalf=(y)=>half(y,sheer(y))-0.08-R; let yE=fy0; while(yE<HALF && fhalf(yE+0.05)>=0.05) yE+=0.05; if(fhalf(V.P.bow[1])<0.45) yE=Math.min(yE,V.P.bow[1]-0.055-R); yE=q3(yE);
      const wyA=q3(YSTERN+0.10), rows=[]; const nW=8; for(let i=0;i<=nW;i++) rows.push(q3(lerp(wyA,FD0,i/nW)));
      const wash=[]; for(const side of [1,-1]) for(let i=0;i<=nW;i++){ const last=i===nW, ya=rows[i], yb=last?fy0:rows[i+1], A=wx(ya), B=last?[Math.max(0,fhalf(fy0)-0.30),fhalf(fy0)]:wx(yb);
        const q=[[A[0],ya],[A[1],ya],[B[1],yb],[B[0],yb]].map((p)=>[q3(side*p[0]),p[1]]), z0=q3(wbZ(ya)), z1=q3(last?fdZ(yb):wbZ(yb));
        wash.push({ id:(side>0?'washboard_starboard_':'washboard_port_')+(i+1), cut:'deck', ramp:{ axis:'y', a0:ya, a1:yb, z0, z1 }, poly:side>0?q:q.slice().reverse(), holes:[], note:'the '+(side>0?'starboard':'port')+' washboard, following the sheer: the way forward past the house' }); }
      const fr=rowsOf(fy0,yE,3).map(q3), fore=[]; const bow=V.P.bow, fhole=(a,b)=>[grow(-0.17,bow[1]-0.055,0.17,bow[1]+0.055)].filter((h)=>h[0][1]<b && h[2][1]>a).map((h)=>[[h[0][0],Math.max(h[0][1],a)],[h[1][0],Math.max(h[1][1],a)],[h[2][0],Math.min(h[2][1],b)],[h[3][0],Math.min(h[3][1],b)]]);
      for(let i=0;i<3;i++){ const a=mm(fhalf(fr[i])), b=mm(fhalf(fr[i+1])); if(fr[i+1]-fr[i]<0.02) continue;
        fore.push({ id:'foredeck'+(i?'_'+(i+1):''), cut:'deck', ramp:{ axis:'y', a0:fr[i], a1:fr[i+1], z0:q3(fdZ(fr[i])), z1:q3(fdZ(fr[i+1])) }, poly:[[-a,fr[i]],[a,fr[i]],[b,fr[i+1]],[-b,fr[i+1]]], holes:fhole(fr[i],fr[i+1]), note:'the foredeck, rising with the sheer; the hatch is walked over, the post is not' }); }
      // the wheelhouse
      const hy0=q3(HYaft+LIN+R), hw=(y)=>mm(Math.min(inner(y,DECK+0.45)-R, half(y,DECK)-TH-0.03)), hyFwd=q3(yIn(DECK+0.3)-R), hyCon=U.console.y1+R,
        hy1=(hyCon<hyFwd && hw(hyCon)<=Math.min(-U.console.x0,U.console.x1)+R)?q3(hyCon-0.05):hyFwd, /* no floor ahead of a console nobody can pass */ hr=rowsOf(hy0,hy1,8).map(q3);
      const D=door, D0=q3(D.x0+R), D1=q3(D.x1-R), lim=hw(hy0), g=(o)=>grow(o.x0,o.y0,o.x1,o.y1), sG=grow(V.seat[0]-0.05,V.seat[1]-0.05,V.seat[0]+0.05,V.seat[1]+0.05), cG=g(U.console), wall=hy1+R, ahead=[];
      // a crack between the chair and the console is no floor: nobody stands in it, and a long step could leave him there
      if(!V.jumpSeat && cG[0][1]>sG[2][1] && cG[0][1]-sG[2][1]<0.10) sG[2][1]=sG[3][1]=q3(cG[0][1]+0.01);
      // nor is what is left before the console, where the way below does not start from there
      if(CUD && V.cuddy.x1-R<=cG[0][0]) ahead.push(rect(cG[0][0],U.console.y1,hw(hy1)+R,wall));
      const house={ id:'house', cut:'house', z:DECK, headroom:q3(CEIL-DECK), poly:hr.map((y)=>[hw(y),y]).concat(hr.slice().reverse().map((y)=>[-hw(y),y])), holes:[g(U.console)].concat(ahead,V.jumpSeat?[]:[sG],[g(U.stove),g(U.locker),g(U.cooler)]).concat(U.bunk?[g(U.bunk)]:[],U.berth?[grow(-HX,U.berth.y0,HX,U.berth.y1)]:[]),
        note:'the wheelhouse sole, '+q3(CEIL-DECK)+' m under the roof. Holes: the console, '+(V.jumpSeat?'(no hole for the chair: it is carried on an arm from the counter and folds up against it)':'the post of the chair (it swings aside as he squeezes past)')+', the stove counter, the locker, the cooler'+(U.bunk?', the bunk'+(U.berth?', the berth across the house.':'.'):'.') };
      // the floor between the jambs; a man of radius R rounds a jamb's corner, so its mouths are cut back to the corner's tangent (0.586 R),
      // no wider than the door's own band, a circle of half its width about the sill, or he slides past the jamb without ever having come in
      const Dr=Math.max(D1,D0+0.04), mouth=(y)=>q3(Math.max(0,Math.min(R*0.586,Math.sqrt(Math.max(0,Math.pow((D.x1-D.x0)/2,2)-(y-HYaft)*(y-HYaft)))-0.015-(Dr-D0)/2))), cA=mouth(yB), cF=mouth(hy0),
        dw=[[D0-cA,yB],[Dr+cA,yB],[Dr,yB+cA],[Dr,hy0-cF],[Dr+cF,hy0],[D0-cF,hy0],[D0,hy0-cF],[D0,yB+cA]].map((p)=>p.map(q3));
      const doorway={ id:'doorway', cut:'deck', z:DECK, door:'wheelhouse_door', poly:dw, holes:[], note:'through the wheelhouse door, open only when the leaf is clear (house.door.clearAt)' };
      const areas=[cockpit,steps].concat(wash,fore,[doorway,house]);
      if(CUD){ const O=V.cuddy, y1=q3(CUD.ya+0.34), hwC=(y)=>mm(Math.min(CUD.hw(y,CUD.zf+0.35)-R, CUD.hw(y,CUD.zf))), yb=q3(CUD.b0-R);
        areas.push({ id:'companionway', kind:'stair', cut:'house', cutHi:'house', cutLo:'below', zMid:q3((DECK+CUD.zf)/2), ramp:{ axis:'y', a0:q3(hy1-0.02), a1:y1, z0:DECK, z1:q3(CUD.zf) }, poly:rect(O.x0+R,hy1-0.02,O.x1-R,y1), holes:[], headroom:q3(O.z1-CUD.zf), treads:1, note:'one step down through the bulkhead to the cuddy, '+q3(O.x1-O.x0)+' m wide: stoop' });
        const cr=[y1,yb].map(q3); areas.push({ id:'cuddy', cut:'below', z:q3(CUD.zf), headroom:CUD.headroom, poly:[[-hwC(cr[0]),cr[0]],[hwC(cr[0]),cr[0]],[hwC(cr[1]),cr[1]],[-hwC(cr[1]),cr[1]]], holes:[], note:'the cuddy’s sole between the companionway and the berths' }); }
      const byId={}; areas.forEach((a)=>{ byId[a.id]=a; });
      const zOf=(a,x,y)=>{ if(a.z!=null) return a.z; const r=a.ramp, v=r.axis==='x'?x:y, t=clamp01((v-r.a0)/(r.a1-r.a0)); return q3(r.z0+(r.z1-r.z0)*t); };
      const ok=(a,x,y)=>wPip([x,y],a.poly) && !a.holes.some((h)=>wPip([x,y],h));
      // the free spot of an area nearest a point (searched on a 2 cm net, always the same way)
      const met=(()=>{ const a=house, seen=new Set(), go=[], add=(i,j)=>{ const k=i+','+j; if(!seen.has(k) && ok(a,i/50,j/50)){ seen.add(k); go.push([i,j]); } }; for(let i=Math.ceil(D0*50);i<=Math.max(D1,D0+0.04)*50;i++) for(let j=0;j<3;j++) add(i,Math.ceil(hy0*50+0.01)+j); while(go.length){ const [i,j]=go.pop(); add(i+1,j); add(i-1,j); add(i,j+1); add(i,j-1); } return seen; })();   // the floor he can come to from the door
      const near=(id,x,y)=>{ const a=byId[id]; let best=null, bd=Infinity; const xs=a.poly.map((p)=>p[0]), yy=a.poly.map((p)=>p[1]);
        for(let i=Math.ceil(Math.min(...xs)*50);i<=Math.max(...xs)*50;i++) for(let j=Math.ceil(Math.min(...yy)*50);j<=Math.max(...yy)*50;j++){ const px=i/50, py=j/50; if(!ok(a,px,py) || (id==='house' && !met.has(i+','+j))) continue; const d=(px-x)*(px-x)+(py-y)*(py-y); if(d<bd-1e-9){ bd=d; best=[px,py]; } }
        if(!best) throw new Error(V.id+': no free spot on '+id); return { x:q3(best[0]), y:q3(best[1]), z:zOf(a,best[0],best[1]) }; };
      const mid=(o,z)=>[(o.x0+o.x1)/2,(o.y0+o.y1)/2,z], H=V.P.hauler, at=(o)=>xyz(o);
      const table=[(P.x0+P.x1)/2,(P.ya+P.yb)/2,P.z], bait=V.P.bait, pots=V.P.pots;
      // cupboard, stove, board and chair are taken from places 0.17 m apart, so the nearest prompt is never in doubt
      const cy=[Math.max(hy0,lerp(U.stove.y0,U.stove.y1,0.2))]; for(const y of [lerp(U.stove.y0,U.stove.y1,0.34),lerp(U.stove.y0,U.stove.y1,0.80),V.seat[1]]) cy.push(Math.max(y,cy[cy.length-1]+0.17));
      const interact=[
        { id:'helm', action:'enter_helm', label:'Helm', prompt:'Take the wheel', at:at(V.hub), reach:near('house',V.P.helm[0],V.P.helm[1]), area:'house', seat:at(V.seat) },
        { id:'wheelhouse_door', action:'open_close', label:'Wheelhouse door', prompt:'Open · shut', state:'doorOpen', clearAt:doorGeo().clearAt, at:at([(D.x0+D.x1)/2,HYaft,DECK+1]), reach:near('cockpit',D.x1,HYaft-0.6), area:'cockpit' },
        { id:'hauler', action:'haul', label:'Hauler', prompt:'Haul the pot', at:at(H), reach:near('cockpit',H[0],H[1]), area:'cockpit' },
        { id:'pot_table', action:'work_pot', label:'Pot table', prompt:'Empty · bait · band', at:at(table), reach:near('cockpit',table[0],table[1]), area:'cockpit' },
        { id:'bait', action:'bait', label:'Bait', prompt:'Take bait', at:at(bait), reach:near('cockpit',bait[0],bait[1]+0.7), area:'cockpit', note:'the bait bin and crates stand here when they are aboard; nothing of them is drawn into the hull' },
        { id:'stowed_pots', action:'stow', label:'Stowed pots', prompt:'Stow · take a pot', at:at(pots), reach:near('cockpit',pots[0]+0.7,pots[1]), area:'cockpit', note:'where the pot stack stands on the deck' },
        { id:'stove', action:'cook', label:'Stove', prompt:'Cook', at:at([(U.stove.x0+U.stove.x1)/2,lerp(U.stove.y0,U.stove.y1,0.34),DECK+0.93]), reach:near('house',U.stove.x1+R,cy[1]), area:'house' },
        { id:'prep', action:'prep', label:'Prep board', prompt:'Prepare food', at:at([(U.stove.x0+U.stove.x1)/2,lerp(U.stove.y0,U.stove.y1,0.80),DECK+0.92]), reach:near('house',U.stove.x1+R,cy[2]), area:'house' },
        { id:'pantry_locker', action:'food_storage', kitchen_storage:'kitchen_storage.pantry_locker', label:'Cupboard', prompt:'Open', at:at([U.stove.x1,lerp(U.stove.y0,U.stove.y1,0.27),DECK+0.45]), reach:near('house',U.stove.x1+R,cy[0]), area:'house' },
        { id:'locker', action:'storage', label:'Locker', prompt:'Open the locker', at:at(mid(U.locker,DECK+(U.locker.under?0.2:1))), reach:near('house',U.locker.x0-R,U.locker.under?U.locker.y1-0.12:(U.locker.y0+U.locker.y1)/2), area:'house' },
        { id:'cooler', action:'food_storage', kitchen_storage:'kitchen_storage.cooler', label:'Cooler', prompt:'Open', at:at(mid(U.cooler,DECK+0.43)), reach:near('house',U.cooler.x0-R,U.berth?Math.min((U.cooler.y0+U.cooler.y1)/2,U.console.y0-R-0.11):(U.cooler.y0+U.cooler.y1)/2), area:'house' },   // with a berth across the house: a step aft of the berth's own place
        { id:'seat', action:'sit', furniture:rect(V.seat[0]-V.seatHalf,V.seat[1]-V.seatHalf,V.seat[0]+V.seatHalf,V.seat[1]+V.seatHalf).map((p)=>p.map(q3)), label:'Chair', prompt:'Sit', at:at(V.seat), reach:near('house',V.seat[0]-0.5,cy[3]), area:'house', waitsOn:['sit'] },
        { id:'anchor', action:'anchor', label:'Anchor', prompt:'Let go · weigh', at:at(bow), reach:near('foredeck',0,bow[1]-0.5), area:'foredeck' } ];
      const _excluded=[
        { id:'wheelhouse_roof', of:'area', z:roofTop, reason:'the wheelhouse roof: the mast, the lamps and the gear stand on it; no way up, not a standing surface.' },
        { id:'toe_rail', of:'area', z:q3(sheer(0)), reason:'the toe rail about her: stepped over to board, '+q3(sheer(0)-DWL)+' m over the water amidships. She has no ladder: a swimmer comes aboard over it (ladderOn).', waitsOn:['ladderOn'] },
        { id:'helm_chair', of:'seat', at:at(V.seat), reason:'the helm chair (interact.helm.seat): the helmsman’s place, sitting.' },
        { id:'fore_store', of:'room', reason:CUD?'forward of the berths the bow closes in: rope and spare warp.':'under the foredeck: a store for rope and spare warp, reached by the foredeck hatch. Too short and too low for a room: none is drawn.' } ];
      const berths=[], BERTH_REACH=0.3;   /* in one small room the shared arm's length would offer sleep at the door and the wheel too */
      if(U.bunk){ const k=U.bunk, c=U.cooler, over=c&&c.x0<k.x1&&c.x1>k.x0&&c.y0<k.y1&&c.y1>k.y0;   // a berth over the cooler is taken from its after end: two prompts, two places
        interact.push({ id:CUD||U.berth?'bunk_bench':'bunk', action:'sleep', label:'Bench berth', prompt:'Sleep', at:at(mid(k,DECK+0.46)), reach:near('house',k.x0-R,k.drawers?HYaft+0.55:over?k.y0-R:(k.y0+k.y1)/2), area:'house', length_m:q3(k.y1-k.y0) }); if(!CUD) interact[interact.length-1].reach_m=k.drawers?0.2:BERTH_REACH;   /* its side runs from the door to the wheel: the shorter reach keeps clear of both */ }
      if(U.berth){ const b=U.berth, z=DECK+b.h+0.10, y=(b.y0+b.y1)/2; interact.push({ id:'bunk', action:'sleep', label:'Berth', prompt:'Sleep', at:at([0,y,z]), reach:near('house',U.stove.x1+R,U.console.y0-R-0.02), reach_m:BERTH_REACH, area:'house', length_m:q3(2*inner(y,z)), note:'across the house under the windscreen; he goes in past the console on its port side' }); }
      if(CUD) CUD.berths.forEach((b)=>{ const id=b.side<0?'bunk':'bunk_starboard'; interact.push(Object.assign({ id, action:'sleep' }, V.cuddy.single?{}:{ mattress:true }, { label:'Berth', prompt:'Sleep', at:at(b.at), reach:near('cuddy',V.cuddy.single?0:b.side*0.3,CUD.b0-R), area:'cuddy' }));
        if(!V.cuddy.single) berths.push({ id:id+'_mattress', interact:id, kind:'bow_berth', at:at(b.at), topZ:q3(b.at[2]), head:'aft', deckheadZ:q3(CUD.zf+CUD.headroom), poly:b.corners }); });
      const cleats=[ { id:'bow_1', type:'samson_post', pos:v3(bow), note:'the post on the foredeck: the bow line and the anchor rode' }, { id:'stern_port', type:'cleat', pos:v3(V.P.stern[0]), note:'on the covering board' }, { id:'stern_star', type:'cleat', pos:v3(V.P.stern[1]), note:'on the covering board' } ];
      const washboard=(side)=>{ const pts=[]; let pinch=Infinity, wide=0; for(let i=0;i<=10;i++){ const y=lerp(-HALF,FD0,i/10), o=half(y,sheer(y)), w=o-0.06-washIn(y); pts.push(v3([side*o,y,sheer(y)])); pinch=Math.min(pinch,w); wide=Math.max(wide,w); }
        return { side:side>0?'starboard':'port', width_m:q3(V.WB), pinch_m:q3(pinch), outer_edge:pts, note:'transom quarter to foredeck, '+q3(pinch)+' to '+q3(wide)+' m clear: the way forward, inside the toe rail' }; };
      const g2=geometry(), decks={}; for(const l of g2.levels){ const d={ deck:l.deck, kind:l.kind, soleZ:l.sole, ceilZ:l.ceil }; if(l.kind==='open') d.open=true; decks[l.id]=d; }
      const lampAt={}; for(const l of LAMPS) lampAt[l.id]=at(l.pos);
      lampAt.searchlight=lampAt.search; lampAt.deckFloods=[lampAt.deck];
      return { schema:'hidden-harbours/hull-walk@1', rig:V.rig, exportSymbol:V.sym, hull:V.id, label:V.label, kind:'cabin', units:'metres', frame:FRAME,
        loa_m:q3(L), beam_m:q3(2*wsMax), draught_m:DWL, DWL, cockpitZ:DECK, cell:{ W:tables.W, H:tables.H, pivot:tables.pivot, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() },
        tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
        walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(near('cockpit',-0.5,lerp(YSTERN,HYaft,0.55)),{area:'cockpit'}), areas },
        house:{ door:doorGeo(), levels:g2.levels.filter((l)=>l.kind==='hard').map((l)=>l.id), decks },
        anchors:{ helm:at([V.P.helm[0],V.P.helm[1],V.P.helm[2]+0.02]), helmSeat:at(V.seat), helmStand:at(V.P.helm), wheel:at(V.hub), pilot:at(V.P.helm), hauler:at(H), haulerStation:near('cockpit',H[0],H[1]), potTable:at(table), bait:at(bait), stowedPots:at(pots), tubs:V.P.tubs.map((p)=>at(p)), nav:{ port:lampAt.port, star:lampAt.star, stern:lampAt.stern, mast:lampAt.mast }, lamps:lampAt, cabinGlow:at(V.P.glow), painter:at(bow), sternEyes:V.P.stern.map((p)=>at(p)), berths },
        interact, cleats, washboards:[washboard(-1),washboard(1)], _excluded, rock:Object.assign({},V.ROCK), qa:{ fitCheck:fitCheck() } };
    }
    // the house as the window and lamp probes read it: her own walls and glass, in one flat record
    const HOUSE = { kind:'wheelhouse', soleZ:DECK, eaveZ:HZ1, roofZ:V.roof.top, yAft:HYaft, yFwd:V.FYb, hxAt:(y)=>HXat(y), door:{ x0:door.x0, x1:door.x1, z1:door.z1 },
      front:{ yBot:yFront(DECK), yTop:yFront(HZ1), zBot:DECK, glass:{ z0:win.front.z0, z1:win.front.z1, panes:win.front.panes.map((p)=>p.slice()) } },
      sideGlass:{ z0:win.sill, z1:win.head, runs:win.side.map((r)=>[r.y0,r.y1]) }, aftGlass:Object.assign({},win.aft) };
    return { id:V.id, HOUSE, loft:{ L, TH, DECK, station:V.station, sheerZ:sheer, halfAtZ:half }, label:V.label, kind:'cabin', faceList, partFaces, interiorFaces, doorFaces, geometry, matsFor:tables.matsFor, walk, fitCheck, render, renderCut, GAIN, BIAS, LN, BAYER, PX, W:tables.W, H:tables.H, pivot:tables.pivot, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, KEY:tables.KEY,
      cell:{ W:tables.W, H:tables.H, pivot:tables.pivot, PX, defaultElev:DEFAULT_ELEV }, schemeIds:tables.schemeIds, defaultScheme:tables.defaultScheme, DWL, cockpitZ:DECK, loa:L, beam:2*wsMax, DIRS:8, order:ORDER.slice(), ROCK:V.ROCK, WHEEL_GEO, WHEEL_HUB:xyz(V.hub), HELM_SEAT:xyz(V.seat), LAMPS:lampRows(), LV, RO, GHOST_ROLES,
      navMounts:(dir,o)=>{ const N=V.P.nav, at=(p)=>painter.at(p,dir,o); return { port:at(N.port), star:at([-N.port[0],N.port[1],N.port[2]]), stern:at(N.stern), mast:at(N.mast) }; },
      WEAR:tables.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>tables.matsFor({ scheme:id, wear:wear||{} }), halfAt:half, sheerAt:sheer, V, bandsAt };
  }
  const STEEL = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  const hullOf = (o) => { const M = palette(o).mats; return { hull:M.hull, boot:M.boot, cream:M.cream, wood:M.wood, glas:M.glas, gold:M.gold, iron:M.iron, steel:flatM(STEEL), rope:flatM(HEMP), safe:flatM(['#4a100e','#7a1c16','#a82c20','#cf4531','#e2573c']), grn:flatM(GRN) }; };
  const roomMats = (id) => { const h = palette({ scheme:id }).ramps.hull; return { sole:flatM(['#4a3a2b','#5f4b37','#786247','#917a5a','#a9926f','#c0aa86']), lining:flatM(['#8f8974','#a9a28a','#c2bca1','#d5cfb7','#e3ddcb','#efe9d7','#f6f1e3']),
    joinery:flatM(['#3f2a1b','#583c26','#735032','#906a45','#ad865c','#c6a27a']), cushion:flatM([h[0],h[1],h[2],h[3],h[4]]), console:flatM(['#0f1317','#1a2026','#272f36','#38424a','#4b565e']) }; };
  const TABLES = tablesOf({ ids:Object.keys(SCHEMES), def:DEFAULT_SCHEME, hull:(id)=>hullOf({ scheme:id }), custom:(p)=>hullOf({ paint:p }), room:roomMats, own:{ hull:['finish','paint'], gold:['finish','metal'], cream:['finish','paint'], wood:['finish','wood'], glas:['grime','salt'] },
    over:{ sole:'wood', hull:'hull' }, wood:true, W, H, pivot:{ x:cx, y:cy }, KEY });

  // ---- today's numbers ----
  const L = 12.8, TH = 0.05, DECK = 0.72, NSEG = 24, HX = 1.32, HY0 = 0.5, HZ1 = 2.98, ROOFZ = 3.02, ROOF_AFT = 0.26, FYb = 2.54, FYt = 3.10, WB = 0.42;
  const T = [[1.55,1.02,1.34,0.05],[1.86,1.30,1.36,0.01],[2.02,1.44,1.42,0.00],[2.10,1.48,1.50,0.00],[2.10,1.44,1.62,0.00],[2.00,1.28,1.80,0.02],[1.74,0.96,2.06,0.09],[1.18,0.52,2.42,0.24],[0.10,0.05,2.86,0.50]];
  function station(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, A=T[i], B=T[i+1]; return { ws:lerp(A[0],B[0],t), wb:lerp(A[1],B[1],t), dep:lerp(A[2],B[2],t), kz:lerp(A[3],B[3],t), y:-L/2+u*L }; }
  const HELM = { x:0, y:1.35, z:DECK+0.02 }, HAULER = (()=>{ const st=station(0.30); return { x:1.30, y:st.y, z:st.kz+st.dep+0.14 }; })();
  const TUBS = [{x:-0.78,y:-1.9,z:DECK},{x:0.78,y:-1.9,z:DECK},{x:-0.78,y:-3.4,z:DECK},{x:0.78,y:-3.4,z:DECK},{x:0,y:-4.8,z:DECK}];
  const LIFERING = { x:-0.83, z:1.72, r0:0.17, r1:0.30, n:16 };

  // her dash: a cork board in a dark wood frame, red breakers, brass dials, the lever beside the wheel
  function corkConsole(pen, c, hub, zt, DECK){ const w=c.x1-c.x0, y0=c.y0;
    pen.span(c.x0,c.x1,y0,c.y1,DECK+0.012,zt-0.03,'joinery',0.2,0); pen.span(c.x0-0.02,c.x1+0.02,y0-0.02,c.y1+0.01,zt-0.03,zt,'joinery',1.4,0);
    const za=DECK+0.52, zb=zt-0.07, q=(xa,xb,z0,z1,mat,b,p)=>pen.face([[xa,y0-p,z0],[xb,y0-p,z0],[xb,y0-p,z1],[xa,y0-p,z1]],mat,b,0.01+p,[0,-1,0]);
    q(c.x0+0.04,c.x1-0.04,za,zb,'joinery',-1.2,0.003); q(c.x0+0.08,c.x1-0.08,za+0.04,zb-0.04,'sole',1.2,0.006);                // the frame, the cork in it
    q(c.x0+0.13,c.x0+0.29,zb-0.26,zb-0.10,'console',0,0.010); q(c.x1-0.29,c.x1-0.13,zb-0.26,zb-0.10,'console',0,0.010); q(c.x0+0.12,c.x0+0.30,za+0.08,za+0.16,'safe',0.6,0.010);
    pen.block([c.x1-0.22,lerp(y0,c.y1,0.55),zt+0.06],[0.13,0.09,0.06],'console',0.6,0); pen.face([[c.x1-0.31,lerp(y0,c.y1,0.55)-0.092,zt+0.02],[c.x1-0.13,lerp(y0,c.y1,0.55)-0.092,zt+0.02],[c.x1-0.13,lerp(y0,c.y1,0.55)-0.092,zt+0.10],[c.x1-0.31,lerp(y0,c.y1,0.55)-0.092,zt+0.10]],'glas',1.6,0.01,[0,-1,0]);
    const xl=c.x1-0.14; pen.bar([xl,y0-0.02,zt-0.24],[xl,y0-0.10,zt-0.02],0.02,'steel',0.6,0.01); pen.block([xl,y0-0.10,zt],[0.035,0.035,0.035],'joinery',1.4,0.01);
    pen.bar([0,hub[1]+0.02,hub[2]-0.01],[0,y0+0.02,hub[2]+0.03],0.03,'steel',0,0); }

  // the engine casing on the working deck: its lid (what a thing stands on) and how far the lid hangs over the sides
  const ENGINE_CASING={ x0:-0.66, x1:0.66, y0:-2.01, y1:-0.49, h:0.45, lid:0.05, over:0.04 };
  function gear(pen, K){ const t=ROOFZ+0.105, tube=(A,B,r,m,b,db)=>pen.bar(A,B,r,m,b,db||0);
    pen.at('main_deck','fit');                                                             // the engine casing, its lid, two hinges
    const E=ENGINE_CASING; pen.span(E.x0+E.over,E.x1-E.over,E.y0+E.over,E.y1-E.over,DECK,DECK+E.h-E.lid,'cream',-0.2,0); pen.span(E.x0,E.x1,E.y0,E.y1,DECK+E.h-E.lid,DECK+E.h,'wood',0.6,0);
    pen.face([[-0.016,-2.01,DECK+0.453],[0.016,-2.01,DECK+0.453],[0.016,-0.49,DECK+0.453],[-0.016,-0.49,DECK+0.453]],'wood',-1,0.01,[0,0,1]);
    for(const y of [-1.65,-0.85]) pen.block([-0.67,y,DECK+0.41],[0.02,0.06,0.03],'iron',1.2,0.01);
    pen.face([[-0.40,-1.975,DECK+0.12],[0.40,-1.975,DECK+0.12],[0.40,-1.975,DECK+0.28],[-0.40,-1.975,DECK+0.28]],'iron',0.2,0.01,[0,-1,0]);    // its louvre
    pen.at('rigging','rig');                                                               // the exhaust: it stands before the open house, so it lifts with the mast
    pen.prism([0.86,0.32,DECK],[0.86,0.32,2.40],0.085,8,'steel',-1.0,0); pen.prism([0.86,0.32,1.0],[0.86,0.32,1.9],0.115,8,'iron',0.8,0); pen.block([0.86,0.32,2.44],[0.11,0.11,0.03],'iron',1.0,0); tube([0.86,0.32,1.6],[0.86,0.50,1.6],0.02,'iron',0);
    pen.at('house','fit');                                                                 // the life ring on its bracket
    for(let i=0;i<LIFERING.n;i++){ const a0=2*Math.PI*i/16, a1=2*Math.PI*(i+1)/16, R=LIFERING, y=HY0-0.075, P=(r,a,yy)=>[R.x+r*Math.cos(a),yy,R.z+r*Math.sin(a)], m=(i%4===1)?'cream':'safe', am=(a0+a1)/2;
      pen.face([P(R.r0,a0,y),P(R.r1,a0,y),P(R.r1,a1,y),P(R.r0,a1,y)],m,1.2,0.02,[0,-1,0]); pen.face([P(R.r1,a0,y),P(R.r1,a1,y),P(R.r1,a1,HY0),P(R.r1,a0,HY0)],m,0,0.02,[Math.cos(am),0,Math.sin(am)]); }
    pen.block([LIFERING.x,HY0-0.05,LIFERING.z+LIFERING.r1+0.03],[0.05,0.05,0.025],'iron',1.0,0.02);
    pen.at('rigging','rig');                                                               // a two-legged mast, the searchlight standing between its legs
    for(const s of [-1,1]){ pen.block([s*0.40,2.46,t+0.015],[0.08,0.08,0.015],'iron',1,0); tube([s*0.40,2.46,t],[0,2.39,3.86],0.045,'wood',0.6); }
    tube([0,2.40,3.74],[0,2.36,4.375],0.05,'wood',0.6); tube([-0.42,2.42,3.94],[0.42,2.42,3.94],0.035,'wood',0.2); for(const s of [-1,1]) tube([s*0.40,2.42,3.94],[0,2.37,4.30],0.016,'iron',1);
    tube([0,2.40,3.86],[0,0.10,3.08+0.30],0.045,'wood',0.8); tube([0,2.37,4.32],[0,0.14,3.42],0.016,'iron',1);
    pen.block([0,0.14,3.27],[0.05,0.06,0.075],'iron',0.8,0); tube([0,0.14,3.20],[0,0.14,2.96],0.018,'rope',0.6); pen.block([0,0.14,2.93],[0.035,0.035,0.05],'iron',1.2,0);
    tube([0,2.36,4.34],[0,5.42,K.fdZ(5.42)+0.06],0.016,'iron',1); }

  const V = { id:'cape_islander', label:'Cape boat', rig:'capeIslanderIsoRig.js', sym:'CapeIslanderIso', L, TH, DECK, DWL:0.53, T, ROCK, WB, station, bK:1.12, lK:1.05, dK:1,
    mat:{ cove:'gold', rail:'wood', cap:'wood', wash:'wood', margin:'wood', sole:'wood', hatch:'wood', lid:'wood', fore:'wood', nonskid:null, step:'wood', hand:'wood', casing:'wood', leaf:'cream' },
    // the stem keeps its height and reach; only the forefoot is cut back under the water
    hullTone:0.9, bowRake:(u,f)=>{ const t=clamp01((u-0.66)/0.34), s=t*t*(3-2*t); return -0.24*s*Math.pow(1-clamp01(f),1.8); },
    fdDrop:0.05, HYaft:HY0, yFront:(z)=>FYb+(FYt-FYb)*(z-DECK)/(HZ1-DECK), HX, HXf:HX, HXat:()=>HX, noseY:null, HZ1, ROOFZ, FYb, FYt, extAft:null,
    washIn:(y)=>{ const s=station(clamp01((y+L/2)/L)); return y>HY0-0.05 ? Math.max(s.ws-TH-WB,HX+0.02) : s.ws-TH-WB; }, yTip:station(0.985).y,
    solePlanks:true, seams:2, lineH:0, cove:[0.215,0.145], railTone:-2.6, capTone:-3.2, washTone:-3.0, marginTone:-0.4, soleTone:-0.4, lidTone:0.2, foreTone:0.3, stepTone:-1.2, handTone:-1.5, casingTone:-1.4, leafTone:0,
    wheelMat:'steel', knob:true, pullMat:'gold', doorDeg:96, davit:false, potLen:0.95,
    win:{ side:[{ y0:0.76, y1:1.42 },{ y0:1.62, y1:2.36 }], sill:1.98, head:2.44, front:{ panes:[[-1.04,-0.50],[-0.34,0.34],[0.50,1.04]], z0:1.98, z1:2.58 }, aft:{ x0:0.62, x1:1.18, z0:2.36, z1:2.68 } }, door:{ x0:-0.34, x1:0.40, z1:2.34 },
    roof:{ hx:HX+0.11, y0:HY0-ROOF_AFT, y1:FYt+0.11, bot:ROOFZ-0.005, top:ROOFZ+0.105, cove:false },
    hatches:[{ x:0, y:-3.35, w:0.55, l:0.45 },{ x:0, y:-5.35, w:0.42, l:0.36 }],
    P:{ bow:[0,5.55,station(0.965).kz+station(0.965).dep-0.05+0.05], stern:[[-(1.55-0.22),-6.05,1.42],[1.55-0.22,-6.05,1.42]], nav:{ port:[-0.3024,5.752,3.224], stern:[0,-6.35,1.49], mast:[0,2.36,4.46] }, search:[0,2.4,3.206],
      hauler:[HAULER.x,HAULER.y,HAULER.z], glow:[0,1.52,2.21], cabin:[0,1.52,2.72], helm:[0,1.35,DECK], tubs:TUBS.map((p)=>[p.x,p.y,p.z]), bait:[-1.05,-5.0,DECK], pots:[-0.25,-5.9,DECK] },
    seat:[0,1.18,DECK+0.51], hub:[0,1.60,DECK+0.79], seatHalf:0.21, mastMount:'the head of the mast on the wheelhouse roof',
    solids:[[ENGINE_CASING.x0,ENGINE_CASING.y0,ENGINE_CASING.x1,ENGINE_CASING.y1],[0.74,0.20,0.98,0.44]],
    fit:(inner)=>{ const w=(a,b)=>Math.min(inner(a,DECK+0.02),inner(b,DECK+0.02))-0.012, wn=w(1.58,2.40);
      return { console:{ x0:-0.50, x1:0.50, y0:1.70, y1:2.06, h:1.10 }, stove:{ x0:-w(0.60,1.18), x1:-w(0.60,1.18)+0.40, y0:0.60, y1:1.18 }, locker:{ x0:w(0.7,1.48)-0.40, x1:w(0.7,1.48), y0:0.70, y1:1.48, h:1.14 }, cooler:{ x0:wn-0.32, x1:wn, y0:1.56, y1:2.02 }, bunk:null }; },
    /* the way below is clear of the console, ahead of the port aisle: a man coming up meets the stove if he walks straight aft, and passes it walking aft and to starboard */ cuddy:{ x0:-1.20, x1:-0.60, z1:1.80, y0:FYb, y1:5.55, soleZ:0.30, single:false, b0:3.40, b1:5.30 },
    drawConsole:corkConsole, gear };

  const BOAT = cabinBoat(V, painter, TABLES), walkOf=BOAT.walk, mm=(v)=>Math.round(v*1000)/1000;
  // what stands on the working deck and nothing may be stowed through; the lid must be free wherever the engine is ever opened
  BOAT.walk=()=>Object.assign(walkOf(),{ casings:[{ id:'engine_casing', kind:'engine', min:[ENGINE_CASING.x0,ENGINE_CASING.y0,DECK], max:[ENGINE_CASING.x1,ENGINE_CASING.y1,mm(DECK+ENGINE_CASING.h)], note:'the engine under its lid: pots may stand on it, and it must be free if the engine is ever opened there' }] });
  const byId = (id)=>id===V.id?BOAT:null, _o=(o)=>(typeof o==='number'?{elev:o}:(o||{})), at=(P,dir,o)=>painter.at(P,dir,o), DOOR=BOAT.geometry().door;
  root.CapeIslanderIso = Object.assign({}, BOAT, { DIRS:8, order:ORDER.slice(), HULL, BOOT, CREAM, WOOD, GLAS, GOLD, IRON, MOTO, KEY, SCHEMES, palette, rampFrom, chipWall, C_CAP,
    byId, hullIds:[V.id], defaultHull:V.id, rock:rockMotion, HELM, HAULER, TUBS, DOOR,
    helmSeat:(dir,o)=>at([HELM.x,HELM.y,HELM.z],dir,o), haulerMount:(dir,o)=>at([HAULER.x,HAULER.y,HAULER.z],dir,o), tubMounts:(dir,o)=>TUBS.map((p)=>at([p.x,p.y,p.z],dir,o)),
    navMounts:(dir,o)=>{ const N=V.P.nav; return { port:at(N.port,dir,o), star:at([-N.port[0],N.port[1],N.port[2]],dir,o), stern:at(N.stern,dir,o), mast:at(N.mast,dir,o) }; },
    doorMount:(dir,o)=>{ const op=_o(o), t=clamp01(+(op.doorOpen!=null?op.doorOpen:0)), a=t*DOOR.maxDeg*DEG, w=DOOR.x1-DOOR.x0; return Object.assign(at([(DOOR.x0+DOOR.x1)/2,DOOR.y-0.03,DECK],dir,o),{ lead:at([DOOR.x0+w*Math.cos(a),DOOR.y-w*Math.sin(a),DOOR.z0],dir,o), open:t, clear:t>=DOOR.clearAt }); },
    faces:(o)=>BOAT.faceList(o) });
})(typeof globalThis!=='undefined'?globalThis:window);
