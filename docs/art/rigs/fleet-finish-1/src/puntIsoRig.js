/* Parametric ISO punt, 5.2 m, on the hull layout (docs/art/hull-layout-spec.md): hull id 'punt_iso', an OPEN boat.
   The player's first boat of his own: lapped planks, ribs, a square painted transom with a motor board, three
   thwarts on square knees, a grating of floorboards, oarlocks, her painter coiled forward. Her offsets, thwarts,
   oarlocks, motor clamp, mooring rings and lamp points are those of docs/art/rigs/puntIsoRig.js; the outboard and
   the oars are the same moving parts, laid over her in the same cells.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 184x168, pivot (92,94), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 184, H = 168, cx = 92, cy = 94;
  const ROCK = { frames: 8, rollA: 4.2, pitchA: 2.4, heaveA: 1.5, period: 2.6 };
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
  // paint ramps dark->light (KTC: keyed to the fleet Punt scheme — teal #2ba39a / white #eef0ea / gold #e0b13a)
  const PAINT = ['#5d6a70','#7e8c90','#a3b0b1','#c2cdca','#dde5df','#eef0ea','#f7f8f3'];  // white topsides
  const TRIM  = ['#0d3f3c','#14554e','#1c7367','#2ba39a','#49b8aa'];                      // teal sheer band + bottom
  const GOLD  = ['#7a5a1c','#a8842a','#e0b13a'];                                          // cove pinstripe + cowling
  const WOOD  = ['#33271b','#473627','#5e4630','#6b4f35','#8a6a48','#9a7853','#a98352'];  // bare interior (dory ramp)
  const IRON  = ['#20180f','#2a2014','#3a2c1c'];
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];  // engine grey-blacks
  const RED   = ['#4a100e','#7c1a15','#a8241b','#cf3626','#e2573c'];                      // upgrade stripe/decals
  const ROPE  = ['#6f6040','#8d7b53','#a99567','#c3af7f','#d7c699'];                       // hemp painter (the dory's)
  const TIN   = ['#33393b','#474f53','#5e676c','#78828a','#949da3'];                       // the bailer (the dory's)
  const KEY   = '#101a19';

  // ---- paint mixer (OKLCH): any base colour -> a fleet-legal ramp -------------------------------
  // The rig owns the ramp SHAPE (lightness curve, chroma ceiling, hue rotation); the caller only
  // picks base colours. That is what keeps a free colour choice from going off-model.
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
  function _lin(L,C,h){
    const a=C*Math.cos(h*DEG), b=C*Math.sin(h*DEG);
    const l_=L+0.3963377774*a+0.2158037573*b, m_=L-0.1055613458*a-0.0638541728*b, s_=L-0.0894841775*a-1.2914855480*b;
    const l=l_*l_*l_, m=m_*m_*m_, s=s_*s_*s_;
    return [ 4.0767416621*l-3.3077115913*m+0.2309699292*s,
            -1.2684380046*l+2.6097574011*m-0.3413193965*s,
            -0.0041960863*l-0.7034186147*m+1.7076147010*s ];
  }
  function oklch2hex(L,C,h){                 // gamut-fit by walking chroma down, so hue/value survive
    let c=C;
    for(let i=0;i<14;i++){ const v=_lin(L,c,h); if(v.every(x=>x>=-0.002&&x<=1.002)) break; c*=0.9; }
    const v=_lin(L,c,h).map(x=>('0'+Math.round(clamp01(l2s(x))*255).toString(16)).slice(-2));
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
  const SCHEMES = {
    'harbour-white': { name:'Harbour White', hull:'#eef0ea', trim:'#2ba39a', cove:'#e0b13a',
                       ramps:{ hull:PAINT, trim:TRIM, cove:GOLD },      // hand-tuned pass-1 bake, kept exact
                       note:'the fleet scheme — matches her buoy' },
    'dory-buff':     { name:'Dory Buff',    hull:'#e3d1a4', trim:'#8f3527', cove:'#3b3a33', note:'cream topsides, oxblood rail, bare interior' },
    'bottle-green':  { name:'Bottle Green', hull:'#31694c', trim:'#e2dcc7', cove:'#e0b13a', bottom:'#8c3f2c', interior:'#cdb98d', note:'dark green, cream sheer, buff-painted interior' },
    'squall-grey':   { name:'Squall Grey',  hull:'#8a99a1', trim:'#22354a', cove:'#c9ccc4', bottom:'#7c3a2a', interior:'#909c99', note:'workaday grey-blue, deck-grey interior' },
    'cranberry':     { name:'Cranberry',    hull:'#a8452f', trim:'#e6ddc6', cove:'#e0b13a', note:'bog red, cream boot top' },
    'tar-black':     { name:'Tar Black',    hull:'#2a2f33', trim:'#2ba39a', cove:'#e0b13a', note:'tarred topsides, teal rail' },
  };
  const DEFAULT_SCHEME='harbour-white';

  // ---- sport-motor colourways: the upgrade's cosmetic axis (cowl shell / flash decals / pan) ----
  // ONLY the 'upgraded' motor build reads these mats (cowl / red / blk) — the basic starter is one
  // weathered colourway by design, so its sheet never changes. Same mixer, same envelope as the hull.
  const MOTOR_SCHEMES = {
    'regatta-white': { name:'Regatta White', cowl:'#eef0ea', accent:'#cf3626',
                       ramps:{ cowl:PAINT, accent:RED, pan:MOTO },   // hand-tuned pass-2 bake, kept exact
                       note:'stock sport paint \u2014 white shell, red wrap' },
    'harbour-teal':  { name:'Harbour Teal',  cowl:'#2ba39a', accent:'#eef0ea', note:'fleet teal, white flash' },
    'signal-gold':   { name:'Signal Gold',   cowl:'#e0b13a', accent:'#2a2f33', note:'cove gold, charcoal flash' },
    'oxblood':       { name:'Oxblood',       cowl:'#8f3527', accent:'#e3d1a4', note:'deep red, cream flash' },
    'midnight':      { name:'Midnight',      cowl:'#22354a', accent:'#e0b13a', note:'navy shell, gold flash' },
    'spruce':        { name:'Spruce',        cowl:'#31694c', accent:'#e6ddc6', note:'bottle green, bone flash' },
  };
  const DEFAULT_MOTOR_SCHEME='regatta-white', PAN_BASE='#2b323a';

  const _pal={}; let _palOrder=[];
  function palette(o){
    o=o||{};
    const base = o.paint || SCHEMES[o.scheme] || SCHEMES[DEFAULT_SCHEME];
    const hull=base.hull||SCHEMES[DEFAULT_SCHEME].hull, trim=base.trim||SCHEMES[DEFAULT_SCHEME].trim,
          cove=base.cove||SCHEMES[DEFAULT_SCHEME].cove, bottom=base.bottom||trim, interior=base.interior||null;
    const MD = MOTOR_SCHEMES[DEFAULT_MOTOR_SCHEME];
    const mbase = o.motor || MOTOR_SCHEMES[o.motorScheme] || MD;
    const cowl=mbase.cowl||MD.cowl, accent=mbase.accent||MD.accent, pan=mbase.pan||PAN_BASE;
    const key=[hull,trim,cove,bottom,interior||'bare',base.ramps?'baked':'mix',
               cowl,accent,pan,mbase.ramps?'baked':'mix'].join('|');
    if(_pal[key]) return _pal[key];
    const R=base.ramps||{}, MR=mbase.ramps||{};
    const cowlR=MR.cowl||rampFrom(cowl,7), accR=MR.accent||rampFrom(accent,5,{anchor:0.75}),
          panR=MR.pan||rampFrom(pan,7,{anchor:0.72});
    const hullR=R.hull||rampFrom(hull,7), trimR=R.trim||rampFrom(trim,5,{anchor:0.75}),
          coveR=R.cove||rampFrom(cove,3,{anchor:0.85});
    const botR = bottom===trim ? trimR : rampFrom(bottom,5,{anchor:0.75});
    const intR = interior ? rampFrom(interior,7,{anchor:0.72}) : WOOD;
    const mats = { paint:{ramp:hullR,off:0}, trim:{ramp:trimR,off:-1}, gold:{ramp:coveR,off:-3},
                   bottom:{ramp:botR,off:-1}, wood:{ramp:intR,off:0}, oar:{ramp:WOOD,off:0},
                   iron:{ramp:IRON,off:-2}, moto:{ramp:MOTO,off:0}, blk:{ramp:panR,off:-2},
                   red:{ramp:accR,off:-1}, cowl:{ramp:cowlR,off:0},
                   rope:{ramp:ROPE,off:-1}, tin:{ramp:TIN,off:-1} };   // appended: painter and bailer (the dory's ramps)
    const rindex={};
    [hullR,trimR,coveR,botR,intR,cowlR,accR,panR,WOOD,IRON,MOTO,RED,PAINT,ROPE,TIN].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id:o.paint?'custom':(SCHEMES[o.scheme]?o.scheme:DEFAULT_SCHEME), name:base.name||'Custom',
                base:{hull,trim,cove,bottom,interior}, note:base.note||'',
                ramps:{hull:hullR,trim:trimR,cove:coveR,bottom:botR,interior:intR}, mats, rindex,
                motor:{ id:o.motor?'custom':(MOTOR_SCHEMES[o.motorScheme]?o.motorScheme:DEFAULT_MOTOR_SCHEME),
                        name:mbase.name||'Custom', note:mbase.note||'', base:{cowl,accent,pan},
                        ramps:{cowl:cowlR,accent:accR,pan:panR} } };
    _pal[key]=out; _palOrder.push(key);
    if(_palOrder.length>24){ delete _pal[_palOrder.shift()]; }
    return out;
  }
  const rockMotion = rockOf(ROCK), painter2 = painterOf(W, H, cx, cy, KEY);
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
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  const hullOf = (o) => { const M = palette(o).mats; return { paint:M.paint, trim:M.trim, gold:M.gold, bottom:M.bottom, wood:M.wood, iron:M.iron, moto:M.moto, rope:M.rope, tin:M.tin, red:flatM(RED,-1), grn:flatM(GRN) }; };
  const TABLES = tablesOf({ ids:Object.keys(SCHEMES), def:DEFAULT_SCHEME, hull:(id)=>hullOf({ scheme:id }), custom:(p)=>hullOf({ paint:p }), room:()=>({}), own:{ paint:['finish','paint'], trim:['finish','paint'], wood:['finish','wood'] },
    over:{ sole:'wood', hull:'paint' }, wood:true, W, H, pivot:{ x:cx, y:cy }, KEY,
    notes:{ dmuck:'bait and muck on the floorboards between the thwarts', dweed:'weed and bilge scum on the boards aft and forward', hscum:'the scum line along her side at the waterline', scuff:'the paint knocked off where the oars and the wharf rub her' } });

  // ---- today's numbers ----
  const L = 5.2, TH = 0.035, FLOOR = 0.06, SEAT = 0.30, DWL = 0.19, OARLOCK_U = 0.42, NSEG = 24;
  const T = [[0.62,0.46,0.48,0.08],[0.72,0.52,0.46,0.02],[0.77,0.55,0.45,0.00],[0.79,0.56,0.44,0.00],[0.78,0.55,0.44,0.00],[0.74,0.51,0.45,0.01],[0.64,0.42,0.47,0.05],[0.45,0.26,0.51,0.12],[0.06,0.03,0.56,0.24]];
  function station(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, A=T[i], B=T[i+1]; return { ws:lerp(A[0],B[0],t), wb:lerp(A[1],B[1],t), dep:lerp(A[2],B[2],t), kz:lerp(A[3],B[3],t), y:-L/2+u*L }; }
  // the same offsets, faired
  function fair(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)], q=(k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t);
    return { ws:Math.min(0.79,q(0)), wb:Math.min(0.56,q(1)), dep:q(2), kz:Math.max(0,q(3)), y:-L/2+u*L }; }
  const uY=(y)=>clamp01((y+L/2)/L), sheer=(u)=>{ const s=fair(u); return s.kz+s.dep; }, bow=(f)=>0.84;
  const skin=(side,u,f,o)=>{ const s=fair(u); return [side*Math.max(0.01,s.wb+(s.ws-s.wb)*Math.pow(clamp01(f),bow(f))+(o||0)), s.y, s.kz+s.dep*f]; };
  const FT = FLOOR+0.028, inHalf=(u,f)=>skin(1,u,f)[0]-TH, inAt=(u,h)=>inHalf(u,h/fair(u).dep);          // the inner skin; by height over the keel
  const HULL_ID='punt_iso', HELM=(()=>{ const s=station(0.15); return { x:0, y:s.y, z:s.kz+SEAT }; })(), ROW_SEAT=(()=>{ const s=station(0.48); return { x:0, y:s.y, z:s.kz+SEAT }; })(), BOW_SEAT=(()=>{ const s=station(0.74); return { x:0, y:s.y, z:s.kz+SEAT }; })();
  const PAINTER=(()=>{ const s=station(0.962); return { x:0, y:s.y, z:s.kz+s.dep+0.05 }; })(), STERN_EYE={ x:-0.42, y:-L/2+0.20, z:T[0][3]+T[0][2]+0.028 }, MOUNT={ x:0, y:-L/2, z:T[0][3]+T[0][2] };
  const PILOT={ x:0, y:-1.25 }, TUBS=[{x:0,y:-1.00},{x:0,y:0.60}].map((m)=>({ x:m.x, y:m.y, z:station(uY(m.y)).kz+FLOOR }));
  const SIDELIGHT={ u:0.80, inset:0.08, rise:0.05 }, LANTERN={ x:0.50, y:-2.48, step:[0.035,0.035,0.026], stepRise:0.04, pole:0.62, poleHalf:0.018, foot:0.18 };
  const sidelightAt=(side)=>{ const s=station(SIDELIGHT.u); return [side*(s.ws-SIDELIGHT.inset), s.y, s.kz+s.dep+SIDELIGHT.rise]; }, lanternLens=()=>[LANTERN.x, LANTERN.y, T[0][3]+T[0][2]+LANTERN.stepRise+LANTERN.pole+LANTERN.foot];
  const THWARTS=[['stern_bench',0.15,0.34],['rowing_thwart',0.48,0.20],['forward_thwart',0.74,0.20]];

  const pen=penOf(), F=pen.F, WF=[], LAMPS=[], LIT={ port:'#ff6a52', star:'#57f0a0', white:'#fff2c8' };
  // three lapped strakes a side, then the cove line and the painted sheer strake: [f0, f1, material, tone, lap]
  const LAPS=[[0,1/3,'paint',1.1],[1/3,0.60,'paint',1.1],[0.60,0.79,'paint',1.1]], LAP=0.016;
  (function build(){
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, out=[side,0.1,-0.1], q=(f0,f1,o0,o1,mat,b,db)=>pen.face([skin(side,u0,f0,o0),skin(side,u1,f0,o0),skin(side,u1,f1,o1),skin(side,u0,f1,o1)],mat,b,db||0,out);
      pen.at('hull','shell');
      LAPS.forEach(([f0,f1,m,b],k)=>{ q(f0,f1,k?LAP:0,0,m,b,0); if(k) q(f0-0.075,f0+0.005,0.004,0.004,m,b-0.98,0.006); });   // the shadow under each lap
      q(0.79,0.86,LAP*0.6,LAP*0.5,'gold',0.3,0); pen.at('hull','trim'); q(0.86,1,LAP*1.4,LAP*1.4,'trim',0.2,0);
      pen.at('hull','shell'); pen.face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'bottom',-1.0,0,[0,0,-1]);
      const h0=skin(side,u0,DWL*0.62/fair(u0).dep), h1=skin(side,u1,DWL*0.62/fair(u1).dep);                                   // her bottom paint, carried up to a level line
      const lv=(u)=>clamp01((0.115-fair(u).kz)/fair(u).dep); if(lv(u0)+lv(u1)>0.01) q(0,0,0,0,'bottom',0,0), pen.face([skin(side,u0,0,0.003),skin(side,u1,0,0.003),skin(side,u1,lv(u1),0.003),skin(side,u0,lv(u0),0.003)],'bottom',0,0.004,out);
      // inside: the lining in three strakes, foot on the floorboards
      pen.at('hull','lining'); const I=(u,f)=>{ const p=skin(side,u,f); return [side*Math.max(0.005,Math.abs(p[0])-TH),Math.max(p[1],-L/2+0.012),p[2]-(f>0.98?0.01:0)]; }, inn=[-side,0,0.2], foot=(u)=>0.050/fair(u).dep;
      const G=[0,0.40,0.70,1]; for(let k=0;k<3;k++){ const a=(u)=>k?G[k]:foot(u); pen.face([I(u0,a(u0)),I(u1,a(u1)),I(u1,G[k+1]),I(u0,G[k+1])],'wood',-0.7,0,inn); if(k) pen.face([I(u0,G[k]-0.075),I(u1,G[k]-0.075),I(u1,G[k]),I(u0,G[k])],'wood',-0.99,0.012,inn); }
      // the rail: a painted cap with the inwale inside it
      pen.at('hull','trim'); const cp=(u,a)=>{ const p=skin(side,u,1); return [side*Math.max(0,Math.abs(p[0])+a),p[1],p[2]+0.012]; };
      pen.face([cp(u0,LAP*1.6),cp(u1,LAP*1.6),cp(u1,-0.050),cp(u0,-0.050)],'trim',0.7,0.02,[0,0,1]); pen.face([cp(u0,-0.048),cp(u1,-0.048),cp(u1,-0.085),cp(u0,-0.085)],'wood',0.5,0.02,[0,0,1]); }
    // the ribs
    pen.at('hull','fit');
    for(const u of [0.07,0.26,0.36,0.58,0.67,0.84]) for(const side of [-1,1]){ const s=fair(u), w=0.022, P=(f,dy,o)=>{ const p=skin(side,u,f); return [side*(Math.abs(p[0])-TH-o),p[1]+dy,p[2]]; }, f0=0.07/s.dep, fs=[f0,0.4,0.7,0.97];
      for(let k=0;k<3;k++) pen.face([P(fs[k],-w,0.022),P(fs[k],w,0.022),P(fs[k+1],w,0.022),P(fs[k+1],-w,0.022)],'wood',0.5,0.014,[-side,0,0.2]); }
    // the transom: the planks' bands carried across it, square, painted; the motor board on it, a doubler inside
    pen.at('hull','shell'); const tp=(s,f)=>skin(s,0,f), y0=-L/2;
    for(const [f0,f1,m,b] of [[0,0.79,'paint',0.5],[0.79,0.86,'gold',0],[0.86,1,'trim',-0.1]]) pen.face([tp(-1,f0),tp(1,f0),tp(1,f1),tp(-1,f1)],m,b,0.005,[0,-1,0]);
    pen.face([tp(-1,0),tp(1,0),tp(1,0.075),tp(-1,0.075)],'bottom',-0.3,0.008,[0,-1,0]);
    { const z=(f)=>fair(0).kz+fair(0).dep*f, h=(f)=>tp(1,f)[0]; pen.face([[-h(0.42),y0-0.004,z(0.40)],[h(0.42),y0-0.004,z(0.40)],[h(0.42),y0-0.004,z(0.47)],[-h(0.42),y0-0.004,z(0.47)]],'paint',-0.5,0.008,[0,-1,0]); }
    pen.at('hull','lining'); { const y=y0+0.012, a=inAt(0,0.05), b=inHalf(0,1), zb=fair(0).kz+0.05, zt=sheer(0)-0.01; pen.face([[-a,y,zb],[a,y,zb],[b,y,zt],[-b,y,zt]],'wood',-0.5,0,[0,1,0]); }
    pen.at('hull','trim'); pen.span(-0.60,0.60,y0-0.012,y0+0.045,sheer(0),sheer(0)+0.022,'trim',0.7,0.022);
    pen.at('hull','fit'); { const zt=sheer(0); pen.span(-0.16,0.16,y0-0.045,y0,zt-0.30,zt+0.024,'wood',0.4,0.02); pen.span(-0.16,0.16,y0+0.012,y0+0.05,zt-0.26,zt+0.024,'wood',0.2,0.02); for(const x of [-0.11,0.11]) pen.block([x,y0-0.048,zt-0.22],[0.018,0.01,0.018],'iron',2,0.03); }
    // the stem
    pen.at('hull','shell'); for(const [f0,f1,m] of [[0,0.79,'paint'],[0.79,0.86,'gold'],[0.86,1.03,'trim']]) pen.face([[-0.075,L/2+0.005,fair(1).kz+0.56*f0],[0.075,L/2+0.005,fair(1).kz+0.56*f0],[0.075,L/2+0.005,fair(1).kz+0.56*f1],[-0.075,L/2+0.005,fair(1).kz+0.56*f1]],m,0,0.005,[0,1,0]);
    // the floorboards: five wide boards with the gaps between them, run fore and aft
    pen.at('main_deck','floor'); const N=16, row=(i)=>{ const u=lerp(0.004,0.92,i/N), s=fair(u); return { y:Math.max(s.y,y0+0.012), z:s.kz+FT, w:Math.max(0.02,inAt(u,FT)+0.004) }; };
    for(let i=0;i<N;i++){ const a=row(i), b=row(i+1); pen.face([[-a.w,a.y,a.z],[a.w,a.y,a.z],[b.w,b.y,b.z],[-b.w,b.y,b.z]],'wood',0,0,[0,0,1]);
      for(const x of [-0.36,-0.12,0.12,0.36]) if(Math.min(a.w,b.w)>Math.abs(x)+0.05) pen.face([[x-0.018,a.y,a.z+0.002],[x+0.018,a.y,a.z+0.002],[x+0.018,b.y,b.z+0.002],[x-0.018,b.y,b.z+0.002]],'wood',-1.6,0.008,[0,0,1]); }
    // the thwarts, a stringer under their ends, a square knee each side
    pen.at('main_deck','fit');
    for(const [id,u,bd] of THWARTS){ const s=station(u), zt=s.kz+SEAT, y=s.y, ya=y-bd/2, yb=y+bd/2, h=Math.min(inAt(uY(ya),SEAT-0.05),inAt(uY(yb),SEAT-0.05))-0.004;
      pen.span(-h,h,ya,yb,zt-0.045,zt,'wood',1.0,0); if(bd>0.3) pen.face([[-h,y-0.016,zt+0.002],[h,y-0.016,zt+0.002],[h,y+0.016,zt+0.002],[-h,y+0.016,zt+0.002]],'wood',-0.4,0.008,[0,0,1]);
      for(const sx of [-1,1]) pen.span(sx*(h-0.075),sx*h,y-Math.min(0.075,bd/2-0.02),y+Math.min(0.075,bd/2-0.02),zt,zt+0.085,'wood',0.2,0); }
    { const y=fair(0.918).y, z0=fair(0.918).kz+0.05, a=inAt(0.918,0.06)+0.01, b=inHalf(0.918,1)+0.01; pen.at('hull','lining'); pen.face([[-a,y,z0],[a,y,z0],[b,y,sheer(0.918)],[-b,y,sheer(0.918)]],'wood',-0.9,0.02,[0,-1,0]); }
    // breasthook, quarter knees, the two mooring rings
    pen.at('hull','fit');
    { const a=skin(1,0.92,1), z=sheer(0.95)+0.016; pen.face([[-a[0]+0.03,a[1],z],[a[0]-0.03,a[1],z],[0.05,L/2-0.02,sheer(1)+0.014],[-0.05,L/2-0.02,sheer(1)+0.014]],'wood',1.0,0.03,[0,0,1]); }
    for(const side of [-1,1]){ const c=skin(1,0,1)[0]-0.04, z=sheer(0)+0.024; pen.face([[side*c,y0+0.03,z],[side*c,y0+0.40,sheer(0.077)+0.018],[side*0.30,y0+0.03,z]],'wood',1.0,0.03,[0,0,1]); }
    const ring=(x,y,z,r)=>{ pen.block([x,y,z-0.012],[r,r,0.010],'iron',0.4,0.03); pen.ring([x,y,z+0.004],[1,0,0],[0,1,0],r*0.42,r,8,'tin',1.4,0.035,[0,0,1]); };
    ring(0,PAINTER.y,PAINTER.z,0.052); ring(STERN_EYE.x,STERN_EYE.y,STERN_EYE.z+0.01,0.046);
    // oarlocks on their chocks
    for(const side of [-1,1]){ const s=station(OARLOCK_U), x=side*(s.ws-TH*0.6), z=s.kz+s.dep; pen.span(x-0.03,x+0.03,s.y-0.09,s.y+0.09,z,z+0.03,'wood',0.6,0.03); for(const d of [-1,1]) pen.span(x-0.018,x+0.018,s.y+d*0.036-0.014,s.y+d*0.036+0.014,z+0.03,z+0.12,'tin',0.6,0.04); }
    // the painter, from the ring down to its coil; the bailer; the outboard's tank
    pen.at('main_deck','fit');
    { const cu=0.835, c=fair(cu), cz=c.kz+FT+0.02, w=0.024, run=[[PAINTER.y-0.05,PAINTER.z+0.004],[fair(0.93).y,sheer(0.93)+0.02],[fair(0.90).y,fair(0.90).kz+FT+0.02],[c.y+0.17,cz]];
      for(let i=0;i<3;i++) pen.face([[-w,run[i][0],run[i][1]],[w,run[i][0],run[i][1]],[w,run[i+1][0],run[i+1][1]],[-w,run[i+1][0],run[i+1][1]]],'rope',1.2,0.04,[0,0.2,1]);
      pen.ring([0,c.y,cz],[1,0,0],[0,1,0],0.065,0.19,10,'rope',1.0,0.02,[0,0,1]); pen.ring([0,c.y,cz+0.03],[1,0,0],[0,1,0],0.065,0.13,10,'rope',1.9,0.02,[0,0,1]); }
    { const z=station(uY(-0.36)).kz+FT; pen.span(0.24,0.36,-0.445,-0.275,z,z+0.085,'tin',0.9,0.01); pen.span(0.285,0.315,-0.54,-0.44,z+0.05,z+0.07,'tin',0.4,0.01); pen.face([[0.262,-0.42,z+0.087],[0.338,-0.42,z+0.087],[0.338,-0.30,z+0.087],[0.262,-0.30,z+0.087]],'tin',-2,0.015,[0,0,1]); }
    { const z=station(uY(-1.40)).kz+FT; pen.span(0.21,0.43,-1.55,-1.25,z,z+0.18,'red',0,0.01); pen.span(0.29,0.35,-1.35,-1.29,z+0.18,z+0.21,'iron',2,0.01); pen.bar([0.25,-1.47,z+0.20],[0.39,-1.47,z+0.20],0.02,'iron',2,0.01); }
    // her lamps: red and green on brackets off the rail, the all-about white on its pole at the quarter
    pen.at('hull','fit');
    for(const side of [-1,1]){ const p=sidelightAt(side), nm=side<0?'port':'star', x=p[0], zc=sheer(SIDELIGHT.u); LAMPS.push({ id:nm, kind:'sidelight', pos:p, on:'a dark hood on a wooden block screwed to the inside of the rail' });
      pen.span(x-side*0.05,x+side*0.055,p[1]-0.075,p[1]+0.075,zc-0.045,zc+0.012,'wood',0.6,0.02); pen.block([x-side*0.045,p[1],p[2]+0.012],[0.014,0.07,0.05],'iron',1.4,0.03); pen.block([x,p[1]-0.06,p[2]+0.012],[0.045,0.014,0.05],'iron',1.4,0.03); pen.block([x,p[1],p[2]+0.062],[0.055,0.07,0.012],'iron',2,0.03);
      pen.block(p,[0.035,0.048,0.046],side<0?'red':'grn',1.2,0.04,{ lit:LIT[nm], lamp:nm }); }
    { const p=lanternLens(), z0=sheer(0)+0.02; LAMPS.push({ id:'mast', kind:'masthead', pos:p, on:'an aluminium pole stepped in a block on the starboard quarter knee' });
      pen.span(p[0]-0.05,p[0]+0.05,p[1]-0.05,p[1]+0.05,z0,z0+0.06,'wood',0.6,0.03); pen.bar([p[0],p[1],z0+0.04],[p[0],p[1],p[2]-0.07],0.022,'moto',1,0.03);
      pen.block([p[0],p[1],p[2]-0.06],[0.045,0.045,0.018],'iron',2,0.03); pen.block(p,[0.038,0.038,0.045],'paint',9,0.04,{ lit:LIT.white, lamp:'mast' }); pen.block([p[0],p[1],p[2]+0.058],[0.045,0.045,0.015],'iron',2,0.03); }
  })();

  // ---- wear: muck and weed on the boards, scum and scuffs on her side ----
  (function wear(){
    const put=(f,lv,ro)=>WF.push(Object.assign(f,{ lv:LV[lv], ro:RO[ro], it:false }));
    let seed=3; const zB=(y)=>{ const f=clamp01((uY(y)-0.004)/0.916)*16, k=Math.min(15,Math.floor(f)), Z=(j)=>fair(lerp(0.004,0.92,j/16)).kz+FT; return lerp(Z(k),Z(k+1),f-k); }, wB=(y)=>inAt(uY(y),FT)-0.02;
    // half a board wide each, edge to edge with the boards
    const boards=(mat,x0,x1,ya,yb)=>{ for(const [p,q,a0,b0,heart] of stainStrips(x0,x1,ya,yb,0.12,seed++)){ const n=Math.max(1,Math.round((b0-a0)/0.3)); for(let i=0;i<n;i++){ const a=lerp(a0,b0,i/n), b=lerp(a0,b0,(i+1)/n), m=Math.min(wB(a),wB(b)); if(Math.abs((p+q)/2)+0.02>m) continue; const X=(x)=>Math.max(-m,Math.min(m,x));
        put({ v:facing([[X(p),a,zB(a)],[X(q),a,zB(a)],[X(q),b,zB(b)],[X(p),b,zB(b)]],[0,0,1]), mat, b:heart?-0.75:0, db:heart?0.006:0.004 },'main_deck','floor'); } } };
    boards('dmuck',-0.36,0.12,-1.00,-0.42); boards('dmuck',0,0.36,0.14,0.68); boards('dweed',-0.48,-0.12,-1.72,-1.10); boards('dweed',0.12,0.48,-0.98,-0.55); boards('dweed',-0.36,0,0.55,1.08);
    const side=(s,mat,ua,ub,k,at)=>{ const [f0,f1]=LAPS[k], out=[s,0.1,-0.1], C=alongCuts(ua,ub,12,NSEG); for(let j=0;j+1<C.length;j++){ const a=C[j], b=C[j+1], qa=at((a-ua)/(ub-ua)), qb=at((b-ua)/(ub-ua)); if(!qa||!qb) continue; const i=Math.min(NSEG-1,Math.floor((a+b)/2*NSEG)), u0=i/NSEG, u1=(i+1)/NSEG;
        const raw=[skin(s,u0,f0,k?LAP:0),skin(s,u1,f0,k?LAP:0),skin(s,u1,f1),skin(s,u0,f1)], v=facing(raw,out), rev=v!==raw, sa=clamp01((a-u0)*NSEG), sb=clamp01((b-u0)*NSEG);
        put(wMark({ v, b:0.6, db:0 },[[sa,qa[0]],[sb,qb[0]],[sb,qb[1]],[sa,qa[1]]].map(([p,t])=>[p,rev?1-t:t]),mat,out),'hull','shell'); } };
    const wide=(k)=>(q)=>{ const r=rubAt(k)(q); return r&&[r[0]-0.10,r[1]+0.10]; };   // her strakes are narrow: the rubs are drawn a little fatter
    for(const s of [-1,1]){ side(s,'hscum',s<0?0.10:0.20,s<0?0.46:0.60,0,scumAt(0.36,0.98)); for(let k=0;k<3;k++){ side(s,'scuff',0.31,0.47,2,wide(k)); side(s,'scuff',s<0?0.58:0.68,s<0?0.72:0.84,1,wide(k)); } }
    side(-1,'hscum',0.62,0.76,0,scumAt(0.36,0.98));
  })();

  // ==== the hull layout: an open boat ====
  function faceList(state){ const w=state && state.wear!=null && state.wear!==false; return w ? F.concat(WF) : F.slice(); }
  const interiorFaces=()=>[], doorFaces=()=>[], partFaces=(id)=>id==='lamps'?F.filter((f)=>f.lamp):[], COCKPIT_Z=q3(FT);
  const fitCheck=(tol)=>({ tol:tol==null?0.01:tol, faces:0, outside:0, worst:0, note:'an open boat: no room faces to check' });
  const CUTAWAY={ ghost:{ deck:[] }, gate:{ deck:[] }, shows:{ deck:null }, note:'gate lists are complete lift sets in ghost’s vocabulary (whole levels). deck lifts nothing: an open boat with nothing over her.' };
  const { render, renderCut }=layoutOf({ painter:painter2, CUTAWAY, faceList, doorFaces, interiorFaces, matsFor:TABLES.matsFor });
  const lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.on }));
  function geometry(){ return { schema:'hidden-harbours/hull-geometry@1', rig:'puntIsoRig.js', exportSymbol:'PuntIso', hull:HULL_ID, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
    levels:[{ id:'main_deck', deck:'floorboards', sole:COCKPIT_Z, ceil:null, kind:'open', soleZ:COCKPIT_Z, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'an open boat: the floorboards are under the sky' } }],
    cutaway:JSON.parse(JSON.stringify(CUTAWAY)), lamps:lampRows(),
    parts:[{ id:'motor', group:'layer', mount:v3([MOUNT.x,MOUNT.y,MOUNT.z]), note:'the outboard is its own layer (renderMotor, motorFaces), clamped to the motor board; it steers and tilts about MOUNT' },{ id:'oars', group:'layer', note:'the oars are their own layer (renderOars, oarFaces), in the locks at OARLOCK_U' }], states:{} }; }
  function walk(){ const R=WALK.radius, ys=[-2.05,-1.65,-1.25,-0.85,-0.35,0.10,0.55,0.95,1.35], rows=ys.map((y)=>[q3(Math.max(0.03,Math.floor((inAt(uY(y),FT)-0.045)*1000)/1000-0.15)),y]);
    // the shoulders pass over the rail, 0.38 m up: it is the boots, 0.15 m either side of the centre, that must stay on the boards
    const floor={ id:'floor', cut:'deck', z:COCKPIT_Z, poly:rows.concat(rows.slice().reverse().map((r)=>[-r[0],r[1]])), holes:[], note:'the floorboards, stern bench to bow thwart. Whole: the three thwarts cross it '+q3(SEAT-FT)+' m up and are stepped over. The boots’ centre point is held 0.15 m inside the planking; the shoulders pass over the rail. z is the boards amidships; they rise with her rocker, '+q3(station(0.106).kz)+' m aft and '+q3(station(0.76).kz)+' m forward.' };
    const on=(x,y)=>({ x:q3(x), y:q3(y), z:COCKPIT_Z }), sh=sheer(0.5), seats=[HELM,ROW_SEAT,BOW_SEAT];
    const lock=(side)=>{ const s=station(OARLOCK_U); return xyz([side*(s.ws-TH*0.2),s.y,s.kz+s.dep+0.078]); };
    return { schema:'hidden-harbours/hull-walk@1', rig:'puntIsoRig.js', exportSymbol:'PuntIso', hull:HULL_ID, label:'Punt', kind:'open', units:'metres', frame:FRAME, loa_m:L, beam_m:1.58, draught_m:DWL, DWL, cockpitZ:COCKPIT_Z,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(on(PILOT.x,PILOT.y),{ area:'floor' }), areas:[floor] }, house:null,
      anchors:{ helm:xyz([HELM.x,HELM.y,HELM.z]), pilot:xyz([PILOT.x,PILOT.y,station(uY(PILOT.y)).kz+FT]), rowSeat:xyz([ROW_SEAT.x,ROW_SEAT.y,ROW_SEAT.z]), seats:THWARTS.map((t,i)=>Object.assign({ id:t[0] },xyz([seats[i].x,seats[i].y,seats[i].z]))), oarlocks:[lock(-1),lock(1)], tubs:TUBS.map((t)=>xyz([t.x,t.y,t.z])), painter:xyz([PAINTER.x,PAINTER.y,PAINTER.z]), sternEye:xyz([STERN_EYE.x,STERN_EYE.y,STERN_EYE.z]), driveMounts:[xyz([MOUNT.x,MOUNT.y,MOUNT.z])],
        nav:{ port:xyz(sidelightAt(-1)), star:xyz(sidelightAt(1)), mast:xyz(lanternLens()) }, bailer:xyz([0.30,-0.36,COCKPIT_Z]) },
      interact:[{ id:'helm', action:'enter_helm', label:'Outboard', prompt:'Take the tiller', at:xyz([HELM.x,HELM.y,HELM.z]), reach:on(PILOT.x,PILOT.y), area:'floor', seat:xyz([HELM.x,HELM.y,HELM.z]) },
        { id:'row_seat', action:'row', label:'Oars', prompt:'Take the oars', at:xyz([ROW_SEAT.x,ROW_SEAT.y,ROW_SEAT.z]), reach:on(0,0.32), area:'floor' },
        { id:'seat_forward_thwart', action:'enter_ride', label:'Forward thwart', prompt:'Ride', at:xyz([BOW_SEAT.x,BOW_SEAT.y,BOW_SEAT.z]), reach:on(0,0.90), area:'floor', waitsOn:['sit'] }],
      cleats:[{ id:'bow_1', type:'ring_bolt', pos:v3([PAINTER.x,PAINTER.y,PAINTER.z]), note:'the ring through the breasthook: the painter lives on it' },{ id:'stern_port', type:'ring_bolt', pos:v3([STERN_EYE.x,STERN_EYE.y,STERN_EYE.z]), note:'the ring on the port quarter knee' }], washboards:[],
      _excluded:[{ id:'gunwales', of:'area', z:q3(sh), reason:'the rail, '+q3(sh-FT)+' m over the boards and '+q3(sh-DWL)+' m over the water: stepped over to board, not walked. She has no ladder (ladderOn).', waitsOn:['ladderOn'] },
        { id:'bow', of:'area', z:COCKPIT_Z, reason:'forward of the bow thwart the planking draws in: no centre point fits. The painter is worked from the thwart.' },
        { id:'stern_bench', of:'seat', at:xyz([HELM.x,HELM.y,HELM.z]), reason:'the bench at the tiller; stepped over, not stood on.' },{ id:'rowing_thwart', of:'seat', at:xyz([ROW_SEAT.x,ROW_SEAT.y,ROW_SEAT.z]), reason:'the rowing place.' },{ id:'forward_thwart', of:'seat', at:xyz([BOW_SEAT.x,BOW_SEAT.y,BOW_SEAT.z]), reason:'a passenger’s place.', waitsOn:['sit'] },
        { id:'washboards', of:'washboards', reason:'an open boat: no side deck.' },{ id:'oarlocks', of:'cleat', reason:'they hold the oars, not a mooring line.' }],
      rock:Object.assign({},ROCK), qa:{ fitCheck:fitCheck() } }; }

  // ---- the moving parts, as today: the outboard and the oars, each its own layer ----
  const ID=(p)=>p, painterM=painterOf(212, 168, 106, 94, KEY), P_OF=(G)=>G?painterM:painter2;
  const _paint=(faces,o,edge,G)=>{ const p=palette(o); return P_OF(G).paint(faces,Object.assign({ edge },o),{ MATS:p.mats, RINDEX:p.rindex }); }, _toRGBA=(out,PW)=>(PW===212?painterM:painter2).toRGBA(out), projVert=(x,y,z,B,G)=>P_OF(G).projVert(x,y,z,B);
  const tubMounts=(dir,o)=>TUBS.map((m)=>painter2.at([m.x,m.y,m.z],dir,o)), motorMount=(dir,o)=>painter2.at([MOUNT.x,MOUNT.y-0.03,MOUNT.z],dir,o);
  // ---- outboard motor (separate pivoting layer; own wider cell, pivot-aligned to the hull) ----
  const MG = { W:212, H:168, cx:106, cy:94 };   // motor cell geometry
  const MOTOR = { steerFrames:9, maxSteer:32, tiltMax:40, behind:[3,4,5], parts:['upper','lower'], variants:['basic','upgraded'],
    colourVariant:'upgraded', schemes:MOTOR_SCHEMES, schemeIds:Object.keys(MOTOR_SCHEMES), defaultScheme:DEFAULT_MOTOR_SCHEME,
    W:MG.W, H:MG.H, pivot:{x:MG.cx, y:MG.cy},
    angle:(f)=>-32 + (64*f)/8 };                // sheet col f (0..8) -> steer degrees
  const YA = -L/2 - 0.06, ZT = MOUNT.z;         // swivel axis (just aft of transom) / clamp height
  // motor-local frame: origin on the swivel axis at keel height; +y forward (inboard), z absolute.
  // steer: rotation about the vertical axis (+steer = tiller to port, prop to starboard -> boat turns starboard).
  // tilt: rotation about the lateral axis at clamp height (leg swings aft-up, tiller drops inboard).
  function mxform(opts){
    const sd = opts.steerDeg!=null ? opts.steerDeg : Math.max(-1,Math.min(1,opts.steer||0))*MOTOR.maxSteer;
    const sa=sd*DEG, ta=Math.max(0,Math.min(MOTOR.tiltMax,opts.tilt||0))*DEG;
    const cs=Math.cos(sa), ss=Math.sin(sa), ct2=Math.cos(ta), st2=Math.sin(ta);
    return (p)=>{
      let [x,y,z]=p;
      const y1 = y*ct2 + (z-ZT)*st2, z1 = ZT - y*st2 + (z-ZT)*ct2;   // tilt
      const x2 = x*cs - y1*ss, y2 = x*ss + y1*cs;                      // steer
      return [x2, YA+y2, z1];
    };
  }
  function box(c,h,mat,b,db,xf){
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
    const P0=xf(A), P1=xf(B2);
    const ax=v_norm(v_sub(P1,P0)); let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax);
    const ring=(P)=>[ v_add(v_add(P,v_mul(r,rad)),v_mul(u,rad)), v_add(v_add(P,v_mul(r,-rad)),v_mul(u,rad)),
                      v_add(v_add(P,v_mul(r,-rad)),v_mul(u,-rad)), v_add(v_add(P,v_mul(r,rad)),v_mul(u,-rad)) ];
    const r0=ring(P0), r1=ring(P1), out=[];
    for(let k=0;k<4;k++){ const k2=(k+1)%4; out.push({v:[r0[k],r0[k2],r1[k2],r1[k]],mat,b:b||0,db:-0.15}); }
    return out;
  }
  const GRIP_L = [0, 0.685, 0.627];   // tiller grip centre, motor-local
  // parts: 'upper' = bracket/cowl/tiller (above the sheer — ALWAYS composites over the hull);
  //        'lower' = leg/plate/skeg/prop (goes UNDER the hull for stern-away headings, MOTOR.behind)
  // ---- cowling: lofted 8-sided shell (chamfered cross-section, domed crown, aft-leaned) ----
  // profile slices [z, halfWidth, halfLength, yCentre]; two builds off one recipe:
  // 'basic'    — weathered grey/black starter (scuffs + pan rust);
  // 'upgraded' — ~15% larger, gloss-black pan, white top, red wrap stripe + side flash decals.
  function ringOf(s, SZ, ycS){
    const z=s[0], hx=s[1]*SZ, hy=s[2]*SZ, yc=s[3]*ycS, kx=0.55, ky=0.60;
    return [[hx,-hy*ky],[hx,hy*ky],[hx*kx,hy],[-hx*kx,hy],[-hx,hy*ky],[-hx,-hy*ky],[-hx*kx,-hy],[hx*kx,-hy]]
      .map(([x,y])=>[x, y+yc, z]);
  }
  function cowlFaces(X, up_){
    const SZ=up_?1.16:1, ycS=up_?1.06:1, zb=0.665, ZS=up_?1.22:1, Z=(z)=>zb+(z-zb)*ZS;
    const prof = [ [zb,.150,.175,-.130],[Z(.705),.158,.183,-.130],[Z(.735),.150,.172,-.135] ]
      .concat(up_?[[Z(.795),.147,.167,-.138]]:[])          // extra slice bounds the red stripe band
      .concat([[Z(.860),.143,.160,-.145],[Z(.925),.112,.126,-.155],[Z(.958),.062,.072,-.163]]);
    const bands = up_
      ? [['blk',-.3],['blk',-.12],['red',.18],['cowl',.12],['cowl',.28],['cowl',.42]]
      : [['moto',-.5],['moto',-.3],['moto',.02],['moto',.14],['moto',.26]];
    const cap = up_?['cowl',.5]:['moto',.34];
    const rings = prof.map(s=>ringOf(s,SZ,ycS).map(X));
    const fs=[];
    for(let i=0;i<rings.length-1;i++){
      const lo=rings[i], hi=rings[i+1], [mat,b]=bands[i];
      for(let k=0;k<8;k++){ const k2=(k+1)%8; fs.push({v:[lo[k],lo[k2],hi[k2],hi[k]],mat,b,db:0}); }
    }
    fs.push({v:rings[rings.length-1].slice(),mat:cap[0],b:cap[1],db:0});                 // crown cap
    fs.push({v:rings[0].slice().reverse(),mat:bands[0][0],b:bands[0][1]-0.3,db:0});      // pan underside
    const topZ = prof[prof.length-1][0];
    return fs.concat(box([0,-0.14,topZ+0.013],[0.05,0.04,0.013], up_?'blk':'moto', up_?0.2:-0.15, -0.02, X)); // lift handle
  }
  function cowlDecals(X, up_){
    const fs=[], q=(x0,y0,z0,y1,z1,mat,b)=>{   // proud side quad at constant x, outward-facing
      const v = x0<0 ? [[x0,y1,z0],[x0,y0,z0],[x0,y0,z1],[x0,y1,z1]] : [[x0,y0,z0],[x0,y1,z0],[x0,y1,z1],[x0,y0,z1]];
      fs.push({v:v.map(X),mat,b,db:-0.02});
    };
    if(up_){
      q( 0.172,-0.240,0.835,-0.070,0.895,'red',.3);    // side flash decals in the white band
      q(-0.172,-0.240,0.835,-0.070,0.895,'red',.3);
    } else {
      q( 0.154,-0.205,0.762,-0.115,0.792,'moto',1.5);  // worn-paint scuffs
      q(-0.154,-0.095,0.748,-0.030,0.775,'moto',1.3);
      q( 0.1605,-0.200,0.672,-0.150,0.700,'iron',0.4); // pan rust
      q(-0.1605,-0.115,0.668,-0.060,0.695,'iron',0.3);
    }
    return fs;
  }
  function motorFaces(opts){
    const X=mxform(opts), I=(p)=>[p[0], YA+p[1], p[2]];
    const up_ = opts.variant==='upgraded';
    const part=opts.part||'all', up=part!=='lower', lo=part!=='upper';
    const legS = up_?1.12:1, legM = up_?'blk':'moto';
    let fs=[];
    if(up){
      fs=fs.concat(box([0,0.05,0.545],[0.085,0.095,0.06],'moto',-0.45,0,I));   // clamp bracket (fixed to transom)
      fs=fs.concat(cowlFaces(X,up_)).concat(cowlDecals(X,up_));
      fs=fs.concat(tube([0,0.02,0.76],[0,0.60,0.645],0.030, up_?'moto':'iron', up_?0.3:0.15, X));  // tiller arm
      fs=fs.concat(tube([0,0.58,0.648],[0,0.79,0.606],0.044, up_?'blk':'wood', up_?0.05:0.35, X)); // tiller grip
    }
    if(lo){
      fs=fs.concat(box([0,-0.14,0.36],[0.05*legS,0.06*legS,0.33],legM,-0.3,0,X));        // mid leg
      fs=fs.concat(box([0,-0.14,0.085],[0.095*legS,0.11*legS,0.014],legM,-0.15,0,X));    // cavitation plate
      fs=fs.concat(box([0,-0.17*legS,0.02],[0.018,0.08*legS,0.05],legM,-0.4,0,X));       // skeg
      fs=fs.concat(box([0,-0.235*legS,0.085],[0.013,0.045*legS,0.048],'moto', up_?0.6:-0.55,0,X)); // prop
      if(!up_) fs=fs.concat(box([0,-0.203,0.30],[0.014,0.004,0.035],'iron',0.35,-0.02,X)); // rust streak on leg
    }
    return fs;
  }
  function renderMotor(dir, opts){
    opts = (typeof opts==='number') ? {elev:opts} : (opts||{});
    return _toRGBA(_paint(motorFaces(opts), Object.assign({}, opts, {dir}), false, MG), MG.W, MG.H);
  }
  function tillerGrip(dir, opts){   // grip centre in MOTOR-cell coords, for the operator's aft hand
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const g=mxform(opts)(GRIP_L), p=projVert(g[0],g[1],g[2],camBasis(opts),MG);
    return { x:p.sx, y:p.sy };
  }

  // ---- oars (third overlay layer — HULL cell + pivot, so it stacks straight onto either build) ----
  const OAR = { rowFrames:8, states:['row','shipped','trailing'], W, H, pivot:{x:cx,y:cy} };
  const O_LOUT=1.62, O_LIN=0.80, O_TS=0.032, O_BLEN=0.54, O_BW=0.115, O_BT=0.011;
  function oarlockPt(side){ const st=station(OARLOCK_U); return [ side*(st.ws-TH*0.2), st.y, st.kz+st.dep+0.078 ]; }
  function oarDir(side, sweepDeg, dipDeg){ const f=sweepDeg*DEG, p=dipDeg*DEG;
    return [ side*Math.cos(f)*Math.cos(p), -Math.sin(f)*Math.cos(p), -Math.sin(p) ]; }
  function oarPose(state, t){
    // shipped: not in the locks — slid aft along their own axis and canted inboard, lying across the thwarts
    if(state==='shipped'||state==='resting') return { sweep:-86, dip:-3, slide:-0.62, dx:-0.30, dz:-0.10 };
    if(state==='trailing') return { sweep: 74, dip: 13 };                    // dragging aft in the water
    const tt=(((t||0)%1)+1)%1, a=2*Math.PI*tt;                               // pulling: blade traces an ellipse
    return { sweep: 32*Math.sin(a), dip: 9 + 13*Math.cos(a) };   // catch 22deg down .. recovery 4deg clear of the water
  }
  function slab(quad, n, t, mat, b){       // flat board from 4 corners + thickness along n
    const o=v_mul(n,t), A=quad.map(p=>v_add(p,o)), Bq=quad.map(p=>v_sub(p,o)), fs=[];
    fs.push({v:A,mat,b:b||0,db:0});
    fs.push({v:[Bq[3],Bq[2],Bq[1],Bq[0]],mat,b:(b||0)-1.0,db:0});
    for(let k=0;k<4;k++){ const k2=(k+1)%4; fs.push({v:[A[k],A[k2],Bq[k2],Bq[k]],mat,b:(b||0)-0.5,db:0}); }
    return fs;
  }
  function oarSeat(side, pose){            // where the loom sits: the lock when pulling, shifted when shipped
    const O=oarlockPt(side), d=oarDir(side,pose.sweep,pose.dip);
    const P=[ O[0]+(pose.dx||0)*side, O[1], O[2]+(pose.dz||0) ];
    return { P: v_add(P, v_mul(d, pose.slide||0)), d };
  }
  function buildOar(side, pose){
    const seat=oarSeat(side,pose), P=seat.P, d=seat.d;
    const hand=v_sub(P, v_mul(d,O_LIN));                    // inboard end (the grip)
    const thr=v_add(P, v_mul(d,O_LOUT-O_BLEN));             // blade throat
    const tip=v_add(P, v_mul(d,O_LOUT));
    let lat=v_cross(d,[0,0,1]); if(Math.hypot(lat[0],lat[1],lat[2])<1e-4) lat=[1,0,0];
    lat=v_norm(lat); const nrm=v_norm(v_cross(lat,d));
    const fs=[];
    fs.push(...tube(hand, thr, O_TS, 'oar', 0.15, ID));                                     // loom
    fs.push(...tube(hand, v_add(hand, v_mul(d,0.17)), O_TS*1.22, 'oar', -0.35, ID));        // grip
    fs.push(...tube(v_sub(P,v_mul(d,0.055)), v_add(P,v_mul(d,0.055)), O_TS*1.4, 'iron', 0.05, ID)); // leather collar at the lock
    const w0=O_BW*0.42, w1=O_BW;
    fs.push(...slab([ v_add(thr,v_mul(lat,w0)), v_add(tip,v_mul(lat,w1)),
                      v_sub(tip,v_mul(lat,w1)), v_sub(thr,v_mul(lat,w0)) ], nrm, O_BT, 'oar', 0.45));
    return fs;
  }
  function sidePose(opts, side){ const o=(side<0?opts.port:opts.star)||{};
    return oarPose(o.state||opts.state||'row', (o.t!==undefined?o.t:opts.t)||0); }
  function oarFaces(opts){ const ss = opts.side==='port'?[-1]:opts.side==='star'?[1]:[-1,1];
    return ss.reduce((f,s)=>f.concat(buildOar(s,sidePose(opts,s))),[]); }
  function renderOars(dir, opts){
    opts = (typeof opts==='number') ? {elev:opts} : (opts||{});
    return _toRGBA(_paint(oarFaces(opts), Object.assign({}, opts, {dir}), false));
  }
  function oarHandles(dir, opts){          // per-side grip position (hull-cell px) for a rower's hands
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), res=[];
    for(const side of [-1,1]){
      const pose=sidePose(opts,side), seat=oarSeat(side,pose);
      const Hp=v_sub(seat.P, v_mul(seat.d,O_LIN)), p=projVert(Hp[0],Hp[1],Hp[2],B);
      res.push({ side:side<0?'port':'star', x:p.sx, y:p.sy });
    }
    return res;
  }

  // ---- anchors (hull-cell px; pass rock(i) so they ride the wave) ----
  function _anchor(P){ return function(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const p=projVert(P.x, P.y, P.z, camBasis(opts)); return { x:p.sx, y:p.sy };
  }; }
  const rowSeat=_anchor(ROW_SEAT), helmSeat=_anchor(HELM), painter=_anchor(PAINTER), sternEye=_anchor(STERN_EYE);

  // pilot foot-contact on the floor just forward of the stern bench (works the tiller) — rides the wave
  function pilotStand(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const st=station((PILOT.y+L/2)/L), B=camBasis(opts), p=projVert(PILOT.x, PILOT.y, st.kz+FLOOR, B);
    return { x:p.sx, y:p.sy };
  }
  // running lights, hull-cell px: red and green on the bow topsides, the all-about white on its quarter pole
  function navMounts(dir, opts){
    opts = Object.assign({}, (typeof opts==='number'?{elev:opts}:opts||{}), {dir});
    const B=camBasis(opts), pt=(v)=>{ const p=projVert(v[0],v[1],v[2],B); return {x:p.sx,y:p.sy}; };
    return { port: pt(sidelightAt(-1)), star: pt(sidelightAt(1)), mast: pt(lanternLens()) };
  }
  const BOAT={ W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, order:ORDER.slice(), GAIN, BIAS, LN, BAYER, PAINT, TRIM, GOLD, WOOD, IRON, MOTO, RED, KEY,
    id:HULL_ID, label:'Punt', kind:'open', hullIds:[HULL_ID], defaultHull:HULL_ID, LV, RO, GHOST_ROLES, render, renderCut, faceList, partFaces, interiorFaces, doorFaces, geometry, walk, fitCheck, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>TABLES.matsFor({ scheme:id, wear:wear||{} }), LAMPS:lampRows(),
    DWL, cockpitZ:COCKPIT_Z, loa:L, beam:1.58, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV }, ROCK, rock:rockMotion, MOTOR, renderMotor, motorFaces, tillerGrip, motorMount, MOUNT, TUBS, tubMounts, PILOT, pilotStand,
    MOTOR_SCHEMES, motorSchemeIds:Object.keys(MOTOR_SCHEMES), defaultMotorScheme:DEFAULT_MOTOR_SCHEME, OAR, OARLOCK_U, renderOars, oarFaces, oarHandles, oarPose, ROW_SEAT, rowSeat, HELM, helmSeat, PAINTER, painter, STERN_EYE, sternEye, LANTERN, SIDELIGHT, navMounts,
    SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, palette, rampFrom, chipWall, C_CAP };
  BOAT.byId=(id)=>id===HULL_ID?BOAT:null; root.PuntIso=BOAT;
})(typeof globalThis!=='undefined'?globalThis:window);
