/* Parametric ISO lobster boats, eighteen hulls from one family: three lengths (8.6, 12.0 and 14.6 m), two tops
   (open, hardtop) and three regions, each a hull id through byId, on the hull layout (docs/art/hull-layout-spec.md).
   Every offset, window and point comes from the same axes as docs/art/rigs/lobsterBoatVariantsIsoRig.js, so the
   length, beam, draught, helm, hauler, lamps and mooring points are the ones the game has today. New: long planks on
   a rounded bilge, a washboard way forward with steps to it, a hinged wheelhouse door, a furnished room and a berth
   forward, lamps in real fittings, wear.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 480x420, pivot (240,232), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 480, H = 420, cx = 240, cy = 232;
  const ROCK = { frames: 8, rollA: 2.8, pitchA: 1.6, heaveA: 1.2, period: 3.2 };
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
  const rockMotion = rockOf(ROCK), KEY_OF = '#0d1418', painter = painterOf(W, H, cx, cy, KEY_OF);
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
  // today’s lamp points and furniture places of the eighteen, metres: lamps [port, stern, mast, cabin glow, search]; furniture [x0, x1, y0, y1]
  const TODAY = {
    inshore_open_northumberland: { port:[-0.3416,3.8124,2.4114], stern:[0,-4.25,1.1472], mast:[0,0.5177,3.6772], glow:[0,1.6125,2.2435], search:[0,2.913,2.865],
      helm_console:[-0.39,0.39,1.96,2.32], helm_seat:[-0.24,0.24,1.06,1.54], stove_counter:[-0.91,-0.35,0.63,1.35], locker:[0.39,0.93,0.46,1.1], bench:[0.46,0.93,1.44,2.26], v_berth:[-0.9,0.9,3.273,3.626] },
    inshore_open_fundy: { port:[-0.396,3.7678,2.4958], stern:[0,-4.25,1.3496], mast:[0,1.075,5.0281], glow:[0,1.935,2.299], search:[0,2.612,2.934],
      helm_console:[-0.36,0.36,2.13,2.49], helm_seat:[-0.24,0.24,1.23,1.71], stove_counter:[-0.82,-0.26,1.38,2.09], locker:[0.3,0.84,1.28,1.92], bench:[0.37,0.84,1.84,2.66], v_berth:[-0.9,0.9,2.972,3.512] },
    inshore_open_newfoundland: { port:[-0.4024,3.7404,2.26], stern:[0,-4.25,1.244], mast:[-0.4853,0.8428,3.5474], glow:[0,1.7415,2.192], search:[0,2.784,2.779],
      helm_console:[-0.45,0.45,2.03,2.39], helm_seat:[-0.24,0.24,1.13,1.61], stove_counter:[-1.05,-0.49,0.94,1.65], locker:[0.53,1.07,0.8,1.43], bench:[0.6,1.07,1.6,2.42], v_berth:[-0.9,0.9,3.144,3.577] },
    inshore_hardtop_northumberland: { port:[-0.3416,3.8124,2.4114], stern:[0,-4.25,1.1472], mast:[0,1.4185,3.73], glow:[0,1.6125,2.2435], search:[0,2.913,2.865],
      helm_console:[-0.39,0.39,1.96,2.32], helm_seat:[-0.24,0.24,1.06,1.54], stove_counter:[-0.91,-0.35,0.63,1.35], locker:[0.39,0.93,0.46,1.1], bench:[0.46,0.93,1.44,2.26], v_berth:[-0.9,0.9,3.273,3.626] },
    inshore_hardtop_fundy: { port:[-0.396,3.7678,2.4958], stern:[0,-4.25,1.3496], mast:[0,1.075,5.0281], glow:[0,1.935,2.299], search:[0,2.612,2.934],
      helm_console:[-0.36,0.36,2.13,2.49], helm_seat:[-0.24,0.24,1.23,1.71], stove_counter:[-0.82,-0.26,1.38,2.09], locker:[0.3,0.84,1.28,1.92], bench:[0.37,0.84,1.84,2.66], v_berth:[-0.9,0.9,2.972,3.512] },
    inshore_hardtop_newfoundland: { port:[-0.4024,3.7404,2.26], stern:[0,-4.25,1.244], mast:[0,1.5733,3.6442], glow:[0,1.7415,2.192], search:[0,2.784,2.779],
      helm_console:[-0.45,0.45,2.03,2.39], helm_seat:[-0.24,0.24,1.13,1.61], stove_counter:[-1.05,-0.49,0.94,1.65], locker:[0.53,1.07,0.8,1.43], bench:[0.6,1.07,1.6,2.42], v_berth:[-0.9,0.9,3.144,3.577] },
    standard_open_northumberland: { port:[-0.452,5.3196,2.732], stern:[0,-5.95,1.29], mast:[0,0.7224,4.1704], glow:[0,2.25,2.567], search:[0,4.12,3.25],
      helm_console:[-0.5,0.5,2.73,3.23], helm_seat:[-0.24,0.24,1.6,2.08], stove_counter:[-1.19,-0.63,0.88,1.86], locker:[0.67,1.21,0.64,1.52], bench:[0.74,1.21,2.01,3.14], v_berth:[-0.9,0.9,4.4799999999999995,5.107] },
    standard_open_fundy: { port:[-0.52,5.2574,2.828], stern:[0,-5.95,1.52], mast:[0,1.5,5.6988], glow:[0,2.7,2.625], search:[0,3.7,3.329],
      helm_console:[-0.45,0.45,2.97,3.33], helm_seat:[-0.24,0.24,2.08,2.56], stove_counter:[-1.07,-0.51,1.92,2.64], locker:[0.55,1.09,1.79,2.43], bench:[0.62,1.09,2.56,3.39], v_berth:[-0.9,0.9,4.06,4.9479999999999995] },
    standard_open_newfoundland: { port:[-0.528,5.2191,2.56], stern:[0,-5.95,1.4], mast:[-0.6116,1.176,4.0673], glow:[0,2.43,2.513], search:[0,3.94,3.197],
      helm_console:[-0.57,0.57,2.83,3.23], helm_seat:[-0.24,0.24,1.85,2.33], stove_counter:[-1.37,-0.81,1.31,2.11], locker:[0.85,1.39,1.11,1.83], bench:[0.92,1.39,2.23,3.16], v_berth:[-0.9,0.9,4.3,5.039] },
    standard_hardtop_northumberland: { port:[-0.452,5.3196,2.732], stern:[0,-5.95,1.29], mast:[0,1.999,4.2304], glow:[0,2.25,2.567], search:[0,4.12,3.25],
      helm_console:[-0.5,0.5,2.73,3.23], helm_seat:[-0.24,0.24,1.6,2.08], stove_counter:[-1.19,-0.63,0.88,1.86], locker:[0.67,1.21,0.64,1.52], bench:[0.74,1.21,2.01,3.14], v_berth:[-0.9,0.9,4.4799999999999995,5.107] },
    standard_hardtop_fundy: { port:[-0.52,5.2574,2.828], stern:[0,-5.95,1.52], mast:[0,1.5,5.6988], glow:[0,2.7,2.625], search:[0,3.7,3.329],
      helm_console:[-0.45,0.45,2.97,3.33], helm_seat:[-0.24,0.24,2.08,2.56], stove_counter:[-1.07,-0.51,1.92,2.64], locker:[0.55,1.09,1.79,2.43], bench:[0.62,1.09,2.56,3.39], v_berth:[-0.9,0.9,4.06,4.9479999999999995] },
    standard_hardtop_newfoundland: { port:[-0.528,5.2191,2.56], stern:[0,-5.95,1.4], mast:[0,2.215,4.1773], glow:[0,2.43,2.513], search:[0,3.94,3.197],
      helm_console:[-0.57,0.57,2.83,3.23], helm_seat:[-0.24,0.24,1.85,2.33], stove_counter:[-1.37,-0.81,1.31,2.11], locker:[0.85,1.39,1.11,1.83], bench:[0.92,1.39,2.23,3.16], v_berth:[-0.9,0.9,4.3,5.039] },
    offshore_open_northumberland: { port:[-0.5293,6.4722,2.9992], stern:[0,-7.25,1.409], mast:[0,0.8789,4.5814], glow:[0,2.7375,2.86], search:[0,5.043,3.571],
      helm_console:[-0.58,0.58,3.32,3.92], helm_seat:[-0.24,0.24,2,2.48], stove_counter:[-1.39,-0.83,1.07,2.26], locker:[0.87,1.41,0.78,1.84], bench:[0.94,1.41,2.44,3.82], v_berth:[-0.9,0.9,5.403,6.24] },
    offshore_open_fundy: { port:[-0.6068,6.3965,3.1048], stern:[0,-7.25,1.662], mast:[0,1.825,6.2577], glow:[0,3.285,2.917], search:[0,4.532,3.658],
      helm_console:[-0.52,0.52,3.62,3.98], helm_seat:[-0.24,0.24,2.72,3.2], stove_counter:[-1.24,-0.68,2.34,3.05], locker:[0.72,1.26,2.18,2.81], bench:[0.79,1.26,3.12,3.94], v_berth:[-0.9,0.9,4.8919999999999995,6.046] },
    offshore_open_newfoundland: { port:[-0.6159,6.35,2.81], stern:[0,-7.25,1.53], mast:[-0.7,1.4308,4.7152], glow:[0,2.9565,2.8135], search:[0,4.824,3.76],
      helm_console:[-0.6,0.6,3.44,3.93], helm_seat:[-0.24,0.24,2.3,2.78], stove_counter:[-1.59,-1.03,1.59,2.57], locker:[1.07,1.61,1.35,2.23], bench:[1.14,1.61,2.72,3.85], v_berth:[-0.9,0.9,5.184,6.157] },
    offshore_hardtop_northumberland: { port:[-0.5293,6.4722,2.9992], stern:[0,-7.25,1.409], mast:[0,2.443,4.6474], glow:[0,2.7375,2.86], search:[0,5.043,3.571],
      helm_console:[-0.58,0.58,3.32,3.92], helm_seat:[-0.24,0.24,2,2.48], stove_counter:[-1.39,-0.83,1.07,2.26], locker:[0.87,1.41,0.78,1.84], bench:[0.94,1.41,2.44,3.82], v_berth:[-0.9,0.9,5.403,6.24] },
    offshore_hardtop_fundy: { port:[-0.6068,6.3965,3.1048], stern:[0,-7.25,1.662], mast:[0,1.825,6.2577], glow:[0,3.285,2.917], search:[0,4.532,3.658],
      helm_console:[-0.52,0.52,3.62,3.98], helm_seat:[-0.24,0.24,2.72,3.2], stove_counter:[-1.24,-0.68,2.34,3.05], locker:[0.72,1.26,2.18,2.81], bench:[0.79,1.26,3.12,3.94], v_berth:[-0.9,0.9,4.8919999999999995,6.046] },
    offshore_hardtop_newfoundland: { port:[-0.6159,6.35,2.81], stern:[0,-7.25,1.53], mast:[0,2.7058,4.8362], glow:[0,2.9565,2.8135], search:[0,4.824,3.76],
      helm_console:[-0.6,0.6,3.44,3.93], helm_seat:[-0.24,0.24,2.3,2.78], stove_counter:[-1.59,-1.03,1.59,2.57], locker:[1.07,1.61,1.35,2.23], bench:[1.14,1.61,2.72,3.85], v_berth:[-0.9,0.9,5.184,6.157] },
  };
  const DRAUGHT = { inshore: 0.44, standard: 0.50, offshore: 0.55 };      // resting draught, as the game has it
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  const hullMats = (id) => { const p = paintRamps(id); return { hull:flatM(p.top), boot:flatM(p.boot), cream:flatM(p.house), deck:flatM(DECKF), grip:flatM(GRIP), glas:flatM(GLAS),
    blue:flatM(p.stripe), steel:flatM(STEEL), iron:flatM(IRON), rope:flatM(HEMP), safe:flatM(['#4a100e','#7a1c16','#a82c20','#cf4531','#e2573c']), grn:flatM(GRN) }; };
  const roomMats = (id) => { const p = paintRamps(id); return { sole:flatM(['#3d4346','#4d5458','#5f676a','#727a7c','#868e8f']), lining:flatM(['#9a9b92','#b3b4aa','#c9cabf','#dadbd1','#e7e8df','#f1f2ea','#f8f8f2']),
    joinery:flatM(['#4b3423','#67492f','#85623f','#a37d52','#bf9a6c','#d5b88b']), cushion:flatM([p.stripe[0],p.stripe[1],p.stripe[2],p.stripe[3],p.stripe[4]]), console:flatM(['#0b0d10','#14181c','#1f252b','#2d353c','#3e484f']) }; };
  const TABLES = tablesOf({ ids:PAINTS.map((p)=>p.id), def:'gelcoat', hull:hullMats, room:roomMats, own:{ hull:['finish','paint'], blue:['finish','paint'], cream:['finish','paint'], glas:['grime','salt'] },
    over:{ sole:'grip', hull:'hull' }, wood:false, W, H, pivot:{ x:cx, y:cy }, KEY:KEY_OF });

  // the lobster boat's console: one white moulding, its dials sunk in dark squares, a plotter, rockers, the lever
  function whiteConsole(pen, c, hub, zt, DECK){ const w = c.x1-c.x0, y0 = c.y0, ys = lerp(c.y0,c.y1,0.45);
    pen.span(c.x0,c.x1,y0,c.y1,DECK+0.012,zt-0.22,'lining',0.2,0);
    const P=(x,t,p)=>[x,lerp(y0,ys,t)-(p||0)*0.8,lerp(zt-0.22,zt,t)+(p||0)*0.6], q=(xa,xb,ta,tb,mat,b,p)=>pen.face([P(xa,ta,p),P(xb,ta,p),P(xb,tb,p),P(xa,tb,p)],mat,b,0.01+p,[0,-0.8,0.6]);
    q(c.x0,c.x1,0,1,'lining',0.5,0); pen.face([[c.x0,ys,zt],[c.x1,ys,zt],[c.x1,c.y1,zt],[c.x0,c.y1,zt]],'lining',0.9,0,[0,0,1]);
    pen.span(c.x0,c.x1,ys,c.y1,zt-0.22,zt-0.001,'lining',0,0); for(const x of [c.x0,c.x1]) pen.face([[x,y0,zt-0.22],[x,ys,zt-0.22],[x,ys,zt]],'lining',0,0,[x<0?-1:1,0,0]);
    q(c.x0+0.05*w,c.x0+0.30*w,0.22,0.86,'console',0.6,0.004); q(c.x0+0.36*w,c.x0+0.64*w,0.22,0.86,'console',0.2,0.004); q(c.x0+0.70*w,c.x0+0.95*w,0.22,0.86,'console',0.6,0.004);
    q(c.x0+0.40*w,c.x0+0.60*w,0.34,0.76,'glas',1.2,0.008);
    const xl=c.x1-0.10; pen.bar([xl,hub[1]+0.10,zt-0.20],[xl,hub[1]+0.02,zt-0.02],0.02,'steel',0.6,0.01); pen.block([xl,hub[1]+0.02,zt],[0.035,0.035,0.035],'safe',0.8,0.01);
    pen.bar([0,hub[1]+0.02,hub[2]-0.01],[0,y0+0.02,zt-0.14],0.03,'steel',0,0); }

  // what stands on her roof and rails: each region its own signature, each size its own fit-out, as today
  function gearOf(V, P){ return function(pen, K){
    const { dK, gK, lK, bK, HX, HYaft, ROOFZ } = V, Z = V.size, t = V.roof.top, hy = V.hy, cyf = V.cy, tube=(A,B,r,m,b)=>pen.bar(A,B,r,m,b,0);
    pen.at('rigging','rig');
    if (V.region.sig==='roofrail') { const rx=V.roof.hx-0.16, y0=hy(0.06), y1=hy(0.60), rz=ROOFZ+0.30*dK;
      for (const s of [-1,1]) { for (const y of [y0,y1]) tube([s*rx,y,t],[s*rx,y,rz],0.026,'steel',0.6); tube([s*rx,y0,rz],[s*rx,y1,rz],0.026,'steel',1); tube([s*rx,y0,rz],[s*(rx+0.10),y0-0.16*lK,ROOFZ+1.75*dK],0.022,'steel',0.6); }
      tube([-rx,y0,rz],[rx,y0,rz],0.026,'steel',1);
      if (!V.style.arch) tube([0,P.nav.mast[1]+0.02,t],[0,P.nav.mast[1],P.nav.mast[2]-0.085],0.04,'steel',0.4); }
    if (V.region.sig==='mastboom') { const A=[0,HYaft+0.24*lK,t-0.01], M=[0,P.nav.mast[1],P.nav.mast[2]-0.085], zg=ROOFZ+0.52*dK, k=(zg-A[2])/(M[2]-A[2]), G=[0,lerp(A[1],M[1],k),zg], T=[0,cyf(0.34),ROOFZ+1.10*dK];
      pen.block([A[0],A[1],t+0.03],[0.14,0.14,0.03],'iron',0.8,0); tube(A,M,0.065*gK,'steel',0.4); tube(G,T,0.046*gK,'steel',0.7);
      tube(M,T,0.018,'iron',1); tube(M,[0,V.fy(0.90),V.fz(0.90)+0.06],0.018,'iron',1);
      pen.block([T[0],T[1],T[2]-0.08],[0.05,0.06,0.08],'iron',0.8,0); tube([0,T[1],T[2]-0.15],[0,T[1],T[2]-0.42*dK],0.02,'rope',0.6); pen.block([0,T[1],T[2]-0.45*dK],[0.035,0.035,0.05],'iron',1.2,0);
      pen.block([0,V.fy(0.90),V.fz(0.90)+0.04],[0.04,0.06,0.04],'iron',0.8,0.01); }
    if (V.region.sig==='stack') { const x=0.52*HX, y=HYaft+0.30*lK, zs=ROOFZ+(Z.id==='inshore'?0.68:0.95)*dK; pen.at('top','fit');
      pen.block([x,y,t+0.02],[0.15*gK,0.15*gK,0.02],'iron',0.8,0); pen.prism([x,y,t],[x,y,zs],0.10*gK,8,'iron',0.6,0); pen.prism([x,y,zs-0.16],[x,y,zs-0.08],0.112*gK,8,'blue',0.6,0.01); pen.prism([x,y,zs+0.05],[x,y,zs+0.09],0.15*gK,8,'iron',1.2,0); tube([x,y,zs],[x,y,zs+0.05],0.03,'iron',0.4);
      if (!V.style.arch) { pen.at('rigging','rig'); tube([P.nav.mast[0],P.nav.mast[1]+0.03,t],[P.nav.mast[0],P.nav.mast[1],P.nav.mast[2]-0.085],0.04,'steel',0.4); } }
    if (V.style.arch) { const az=ROOFZ+0.96*dK, ay=hy(V.region.sig==='mastboom'?0.58:0.45), xl=HX-0.06, xt=0.68*HX, a2=ay+0.55*lK; pen.at('rigging','rig');
      for (const s of [-1,1]) { tube([s*xl,ay,t-0.01],[s*xt,ay-0.05,az],0.052*gK,'steel',0.5); tube([s*(xl-0.02),a2,t-0.01],[s*(xt-0.04),ay-0.03,az-0.03],0.036,'steel',0.6); pen.block([s*xl,ay,t+0.015],[0.08,0.08,0.015],'iron',1,0); }
      tube([-xt-0.03,ay-0.05,az],[xt+0.03,ay-0.05,az],0.052*gK,'steel',1);
      if (Z.floods) { tube([-0.94*gK,ay-0.13,az-0.02],[0.94*gK,ay-0.13,az-0.02],0.03,'iron',0.6); for (const x of [-0.6,-0.2,0.2,0.6]) { pen.block([x*gK,ay-0.18,az-0.03],[0.08,0.04,0.055],'iron',0.6,0); pen.face([[x*gK-0.06,ay-0.225,az-0.07],[x*gK+0.06,ay-0.225,az-0.07],[x*gK+0.06,ay-0.225,az+0.01],[x*gK-0.06,ay-0.225,az+0.01]],'steel',2.4,0.01,[0,-1,0]); } }
      const my=V.mastOnArch?ay+0.16:ay-0.05;
      if (Z.radar) { const dy=ay+0.20, dz=az+0.04; pen.block([0,dy,dz-0.05],[0.10,0.24,0.02],'steel',0.2,0); pen.prism([0,dy,dz],[0,dy,dz+0.16],0.29*gK,10,'cream',0.2,0); pen.prism([0,dy,dz+0.16],[0,dy,dz+0.22],0.29*gK,10,'cream',0.6,0,0.17*gK); }
      if (Z.pods) for (const x of [-0.66,0.66]) pen.prism([x*gK,ay-0.05,az+0.03],[x*gK,ay-0.05,az+0.20],0.11*gK,8,'cream',0.4,0,0.07*gK);
      for (const s of [-1,1]) tube([s*0.80*gK,ay-0.05,az],[s*1.00*gK,ay-0.34,az+(Z.pods?1.72:2.03)*dK],0.022,'steel',0.6);
      if (Z.pods) for (const s of [-1,1]) tube([s*0.52*gK,ay-0.05,az],[s*0.60*gK,ay-0.50,az+1.55*dK],0.022,'steel',0.6);
      if (Z.raft) { const y=hy(0.24); pen.at('top','fit'); for (const s of [-1,1]) pen.block([s*0.30*gK,y,t+0.03],[0.03,0.17,0.03],'iron',0.6,0); pen.prism([-0.46*gK,y,t+0.21],[0.46*gK,y,t+0.21],0.17*gK,10,'cream',0.3,0); for (const s of [-1,1]) pen.prism([s*0.30*gK-0.03,y,t+0.21],[s*0.30*gK+0.03,y,t+0.21],0.18*gK,10,'iron',0.8,0.01); } }
    pen.at('hull','trim');
    if (Z.rails) for (const s of [-1,1]) { const ya=HYaft-0.95*lK, yb=V.station(0.06).y, n=Math.max(3,Math.round((ya-yb)/1.35)); let p=null;
      for (let i=0;i<=n;i++) { const y=ya+(yb-ya)*i/n, x=s*(K.half(y,K.sheer(y))-0.07), z=K.sheer(y); if (s>0 && Math.abs(y-P.hauler[1]+0.3)<0.9) { p=null; continue; } tube([x,y,z],[x,y,z+0.50*dK],0.024,'steel',0.6); const q=[x,y,z+0.50*dK]; if(p) tube(p,q,0.026,'steel',1); p=q; } }
    if (Z.exhaust && V.region.sig!=='stack') { pen.at('house','fit'); const y=HYaft+0.22*lK, z=Math.max(V.DECK+0.6*dK, K.wbZ(y)+0.12); pen.prism([HX-0.01,y,z],[HX+0.12,y,z],0.075,8,'iron',0.8,0.01); }
  }; }

  function makeV(v){
    const V = resolve(v), id = ['lobster',V.size.id,V.style.id,V.region.id].join('_'), D = TODAY[id.slice(8)], PL = windowPlan(V), { dK, lK, bK, L, DECK, HX, HYaft } = V;
    const st = (y)=>V.station(V.uOf(y)), s0 = V.station(0), yh = V.cy(0.313), sh = st(yh), stack = V.region.sig==='stack';
    V.id = id; V.label = V.size.label[0]+V.size.label.slice(1).toLowerCase()+' lobster boat, '+V.style.label.toLowerCase()+', '+({ northumberland:'the Strait', fundy:'Fundy', newfoundland:'Newfoundland' })[V.region.id]; V.rig = 'lobsterBoatVariantsIsoRig.js'; V.sym = 'LobsterBoatVariantsIso';
    V.TH = TH; V.DWL = DRAUGHT[V.size.id]; V.ROCK = ROCK; V.solePlanks = false; V.seams = V.size.id==='inshore'?1:2; V.lineH = 0.05; V.cove = [0.20,0.13]; V.fdDrop = 0.05*dK; V.yTip = V.fy(0.985); V.noseY = V.noseY;
    V.mat = { cove:'blue', rail:'iron', cap:'deck', wash:'hull', margin:'cream', sole:'grip', hatch:'deck', lid:'deck', fore:'hull', nonskid:'deck', step:'deck', hand:'steel', casing:'cream', leaf:'cream' };
    V.railTone = 0.2; V.capTone = -0.8; V.washTone = -0.5; V.marginTone = -0.9; V.soleTone = -0.2; V.lidTone = -1.5; V.foreTone = 0.2; V.stepTone = 0; V.handTone = 0.6; V.casingTone = -1.0; V.leafTone = -0.4;
    V.wheelMat = 'steel'; V.knob = false; V.pullMat = 'steel'; V.doorDeg = 96; V.davit = true; V.potLen = 0.92*Math.min(1.05,lK+0.10);
    V.washIn = (y)=>{ const s=st(y); return y>HYaft-0.05 ? Math.min(s.ws-TH-0.10, V.HXat(y)) : s.ws-TH-V.WB; };
    const w = Math.max(0.33, 0.247*HX), dc = -0.02*HX; V.door = { x0:dc-w, x1:dc+w, z1:PL.aft.doorTop };
    V.win = { side:PL.side, sill:PL.sill, head:PL.head, front:PL.front, aft:{ x0:Math.max(PL.aft.x[0]*HX, V.door.x1+0.13), x1:PL.aft.x[1]*HX, z0:PL.aft.z0, z1:PL.aft.z1 } };
    V.roof = { hx:V.extAft==null?HX+0.10:HX+0.14*bK, y0:V.extAft==null?HYaft-0.26:V.extAft, y1:V.FYt+V.region.house.visor*lK, bot:stack?V.ROOFZ-0.004:V.ROOFZ-0.005, top:stack?V.ROOFZ+0.113:V.ROOFZ+0.095, cove:stack };
    V.hatches = []; const hf=[0.26,0.47,0.69]; for (let i=0;i<V.size.hatches;i++) V.hatches.push({ x:0, y:V.cy(hf[i]), w:0.50*bK*(i===2?0.89:1), l:0.42*lK*(i===2?0.95:1) });
    if (V.size.hatches>=3) V.hatches.push({ x:-1.02*bK, y:V.cy(0.52), w:0.24*bK, l:0.30*lK });
    // where the skipper stands to take the wheel, given to a boat when she comes into play: just abaft the chair. Halfway to the
    // door, where it was, the wheel was the nearer thing to work from every spot at the shut door and she could not be let out.
    const STEP_OFF={ lobster_inshore_hardtop_northumberland:0.98, lobster_inshore_open_northumberland:0.98 };
    const S=0.79, seatY=(D.helm_seat[2]+D.helm_seat[3])/2; V.seat=[0,seatY,DECK+0.51]; V.hub=[0,seatY+0.42,DECK+S]; V.seatHalf=V.size.id==='inshore'?0.17:0.21;
    V.P = { bow:[0,V.fy(0.93),V.fz(0.93)+0.09], stern:[[-(s0.ws-0.22*bK),s0.y+0.28*lK,s0.kz+s0.dep+0.03],[s0.ws-0.22*bK,s0.y+0.28*lK,s0.kz+s0.dep+0.03]], nav:{ port:D.port, stern:D.stern, mast:D.mast }, search:[0,D.search[1],V.roof.top+0.08],
      hauler:[0.60*sh.ws,yh,sh.kz+sh.dep+0.14], glow:D.glow, cabin:[0,D.glow[1],V.HZ1-0.26], helm:[0,STEP_OFF[id]||V.hy(0.16),DECK], tubs:[[-0.38,0.450],[0.38,0.450],[-0.38,0.649],[0.38,0.649],[0,0.847]].map(([a,b])=>{ const y=V.cy(b); return [a*st(y).ws,y,DECK]; }),
      bait:[0.42*s0.ws,-L/2+0.62*Math.max(1,lK),DECK], pots:[-0.42*st(V.cy(0.60)).ws,V.cy(0.60),DECK] };
    V.mastOnArch = V.style.arch && V.region.sig!=='mastboom';
    V.mastMount = V.style.arch && V.region.sig!=='mastboom' ? 'the crossbar of the arch over the roof' : V.region.sig==='mastboom' ? 'the head of the hauling mast' : 'the head of the light pole on the roof';
    V.jumpSeat = V.seat[1]-V.HYaft < 0.56; V.solids = [];
    // every boat one can sleep on has two berths apart. She has no forward cabin, so the second lies across the house ahead of
    // the console, where nobody walks; none where that space is under half a metre deep (her fit must find another place)
    const berthOf=(y0)=>{ const y1=Math.min(V.yFront(DECK+0.70)-0.06,y0+0.70); return V.size.id==='offshore'||y1-y0<0.5 ? null : { y0, y1, h:0.56 }; };
    const BUNK={ w:0.45, l:1.62 };
    V.fit = (inner)=>{ const wall=(a,b)=>Math.min(inner(a,DECK+0.02),inner(b,DECK+0.02))-0.012, dMax=(a,b)=>wall(a,b)-(V.seatHalf+2*WALK.radius+0.04);
      const s=D.stove_counter, k=D.locker, n=D.bench, c=D.helm_console, ws=wall(s[2],s[3]), sd=Math.min(s[1]-s[0],Math.max(0.24,dMax(s[2],s[3]))), kd=Math.min(0.42,Math.max(0.27,dMax(k[2],k[3]))), wk=wall(k[2],k[3]);
      const ny1=Math.max(n[3], Math.min(n[2]+1.86, V.FYb-0.85)), wn=wall(n[2],ny1), nd=Math.min(n[1]-n[0],Math.max(0.36,dMax(n[2],ny1)));
      const cl=Math.min(k[2]-0.06,HYaft+LIN+0.02+0.36); const cooler = k[2]-HYaft>0.42 ? { x0:wk-Math.min(0.40,kd), x1:wk, y0:HYaft+LIN+0.02, y1:cl } : null;
      const sy1=V.size.id==='offshore'?Math.min(s[3],Math.min(c[2],V.hub[1]+0.12)-2*WALK.radius-0.08):s[3]; const bh=berthOf(Math.max(c[3]+0.04,ny1+0.02));
        // a one-room boat with a berth across her: the other bed is a full length bunk along the starboard side, the locker drawers under it
        const by=HYaft+LIN+0.06, bx=wall(by,by+BUNK.l), bk=bh&&V.size.id==='inshore'?{ x0:bx-BUNK.w, x1:bx, y0:by, y1:by+BUNK.l, drawers:true }:null;
        return { console:{ x0:c[0], x1:c[1], y0:Math.min(c[2],V.hub[1]+0.12), y1:c[3], h:1.06 }, stove:{ x0:-ws, x1:-ws+sd, y0:s[2], y1:sy1 }, locker:bk?{ x0:bk.x0, x1:bk.x1, y0:k[2], y1:k[3], h:0.36, under:true }:{ x0:wk-kd, x1:wk, y0:k[2], y1:k[3], h:Math.min(1.6,PL.sill-DECK-0.10) },
        cooler: bk ? { x0:bk.x0-0.02, x1:bk.x0+0.22, y0:bk.y1-0.42, y1:bk.y1-0.02 } : cooler || { x0:wn-nd-0.02, x1:wn-nd+0.22, y0:n[2]+0.06, y1:n[2]+0.46 }, bunk:bk||{ x0:wn-nd, x1:wn, y0:n[2], y1:ny1 }, berth:bh }; };
    { const small=V.size.id==='inshore', y0=V.FYb, soleZ=DECK-0.30*dK; if(V.size.id==='offshore') V.cuddy = { x0:-0.36, x1:0.36, z1:DECK+1.42*dK, y0, soleZ, single:true, h:0.98, b0:y0+0.64, b1:L/2-0.42*lK-0.05, y1:L/2-0.42*lK }; }
    V.drawConsole = whiteConsole; V.gear = gearOf(V, V.P);
    return V;
  }

  const BOATS = {}, HULL_IDS = [];
  for (const s of SIZES) for (const y of STYLES) for (const r of REGIONS) HULL_IDS.push(['lobster',s.id,y.id,r.id].join('_'));
  function byIdHull(id){ if (HULL_IDS.indexOf(id)<0) return null; if (!BOATS[id]) { const p=id.split('_'); BOATS[id]=cabinBoat(makeV({ size:p[1], style:p[2], region:p[3] }), painter, TABLES); } return BOATS[id]; }
  // the family's own calls, as today: a boat picked by { size, style, region, paint }
  const _opt=(o)=>(typeof o==='number'?{elev:o}:(o||{})), boatOf=(o)=>{ const V=resolve(_opt(o)); return byIdHull(['lobster',V.size.id,V.style.id,V.region.id].join('_')); };
  const paintOpt=(o)=>{ o=Object.assign({},_opt(o)); if(o.scheme==null && typeof o.paint==='string') o.scheme=o.paint; return o; };
  const at=(P,dir,o)=>painter.at(P,dir,o);
  const xy=(P)=>({ x:+P[0].toFixed(3), y:+P[1].toFixed(3), z:+P[2].toFixed(3) });
  const DEF = 'lobster_inshore_hardtop_northumberland';
  root.LobsterBoatVariantsIso = { W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, order:ORDER.slice(), GAIN, BIAS, LN, BAYER, KEY:KEY_OF, LV, RO, GHOST_ROLES, WHEEL_GEO,
    SIZES, STYLES, REGIONS, PAINTS, resolve, hullMeta, paintRamps, windowPlan, glazingCheck, glazingReport, DECKF, GRIP, GLAS, STEEL, IRON,
    byId:byIdHull, hullIds:HULL_IDS.slice(), defaultHull:DEF, ROCK, rock:rockMotion, schemeIds:TABLES.schemeIds.slice(), defaultScheme:TABLES.defaultScheme, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR,
    render:(dir,o)=>boatOf(o).render(dir,paintOpt(o)), renderCut:(dir,key,o)=>boatOf(o).renderCut(dir,key,paintOpt(o)), geometry:(o)=>boatOf(o).geometry(), faces:(o)=>boatOf(o).faceList(o), doorFaces:(o)=>boatOf(o).doorFaces(_opt(o)),
    anchors:(o)=>{ const P=boatOf(o).V.P; return { helm:xy([P.helm[0],P.helm[1],P.helm[2]+0.02]), hauler:xy(P.hauler), tubs:P.tubs.map(xy), mast:xy(P.nav.mast) }; },
    helmSeat:(dir,o)=>{ const p=boatOf(o).V.P.helm; return at([p[0],p[1],p[2]+0.02],dir,o); }, haulerMount:(dir,o)=>at(boatOf(o).V.P.hauler,dir,o), tubMounts:(dir,o)=>boatOf(o).V.P.tubs.map((p)=>at(p,dir,o)),
    navMounts:(dir,o)=>{ const N=boatOf(o).V.P.nav; return { port:at(N.port,dir,o), star:at([-N.port[0],N.port[1],N.port[2]],dir,o), stern:at(N.stern,dir,o), mast:at(N.mast,dir,o) }; },
    doorMount:(dir,o)=>{ const b=boatOf(o), d=b.geometry().door, op=_opt(o), t=clamp01(+(op.doorOpen!=null?op.doorOpen:0)), a=t*d.maxDeg*DEG, w=d.x1-d.x0; return Object.assign(at([(d.x0+d.x1)/2,d.y,d.z0],dir,o),{ lead:at([d.x0+w*Math.cos(a),d.y-w*Math.sin(a),d.z0],dir,o), open:t, clear:t>=d.clearAt }); } };
})(typeof globalThis!=='undefined'?globalThis:window);
