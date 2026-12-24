/* Parametric ISO rescue inflatables on the hull layout (docs/art/hull-layout-spec.md): two builds of one rig, hull ids
   'zodiac_hurricane' (7.28 m over the tubes, four jockey seats, twin motors) and 'zodiac_frc' (6.66 m, a bench, one
   motor, the lifting beam). OPEN boats: an orange moulded vee under a round collar in fabric, its fender, three bright
   bands and one lifeline drawn along it; a grey sole with its seams; a narrow console with a small three-spoke wheel; an
   arch with the dome, an upright aerial, the blue lamp and the bracket of the searchlight. Offsets, collar, motor
   clamps, mooring points, lamps and poses are those of docs/art/rigs/zodiacIsoRig.js; the blue lamp's flash and the
   searchlight are the same layers in the same cell. Written by checks/build.cjs from src/parts; change the parts, then
   build. Cell 272x248, pivot (136,138), 8 headings, 45 degree steps, 40 degree camera, light from the upper left, flat
   stepped tones, no outline ring, 32 px = 1 m. The wheel is in line with the helmsman: before the starboard jockey
   seat on the larger build, before the middle of the bench on the smaller. */
(function (root) {
  'use strict';
  const W = 272, H = 248, cx = 136, cy = 138;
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
  // ---- poses -----------------------------------------------------------------------------------
  // Wide tubes make her stiff in roll and light in pitch — the opposite of the dory's signature.
  const ROCK = { frames: 8, rollA: 2.4, pitchA: 2.6, heaveA: 1.5, period: 2.4 };
  function rockMotion(i, frames){
    frames = frames || ROCK.frames;
    const a = 2*Math.PI*(((i%frames)+frames)%frames)/frames;
    return { roll: ROCK.rollA*Math.sin(a), pitch: ROCK.pitchA*Math.sin(a+Math.PI/2),
             heave: ROCK.heaveA*Math.sin(a), yaw: 0 };
  }
  // planing trim: bow climbs through the hump around t=0.45, then settles as she gets on top of it
  const PLANE = { frames: 6, humpAt: 0.45, humpPitch: 11.5, cruisePitch: 6.6, lift: 9 };
  function planeMotion(t){
    t = Math.max(0, Math.min(1, t));
    const hump = Math.sin(Math.PI*Math.min(1, t/PLANE.humpAt)) * (t<PLANE.humpAt ? 1 : Math.max(0,1-(t-PLANE.humpAt)/(1-PLANE.humpAt)));
    const pitch = PLANE.cruisePitch*t + (PLANE.humpPitch-PLANE.cruisePitch)*hump;
    return { roll: 0, pitch, heave: PLANE.lift*t*t - 3.2*t*(1-t), yaw: 0 };
  }
  // hard-over: she banks INTO the turn and the bow yaws inside the track — set-and-drift made visible
  const TURN = { maxRoll: 13.5, maxYaw: 8.5, pitch: 5.6, heave: 4 };
  function turnMotion(s){
    s = Math.max(-1, Math.min(1, s||0));
    return { roll: s*TURN.maxRoll, pitch: TURN.pitch, heave: TURN.heave, yaw: -s*TURN.maxYaw };
  }
  const posesAdd = (a,b)=>({ roll:(a.roll||0)+(b.roll||0), pitch:(a.pitch||0)+(b.pitch||0),
                             heave:(a.heave||0)+(b.heave||0), yaw:(a.yaw||0)+(b.yaw||0) });
  const HULL = ['#471a0d','#6a2610','#903414','#b8461a','#d75e26','#ee7c3e','#fb9d63'];  // GRP topsides
  const TUBE = ['#3f180d','#5f2412','#833218','#a8441f','#c65a2b','#dd7644','#ee9464'];  // collar fabric, matte
  const BOOT = ['#12161a','#1b2126','#262e34','#333d44','#434e56'];                      // bottom below the chine
  const RUB  = ['#0d1012','#161a1d','#212830','#2f383f'];                                // D-fender + wear patch
  const SOLEG= ['#2b3237','#3a4348','#4b565b','#5d6a70','#727e83','#8a959a'];            // grey non-skid sole
  const SILV = ['#6e7e85','#93a3a8','#b8c5c8','#dbe4e4','#f2f7f5'];                      // retroreflective tape
  const PAINT= ['#5d6a70','#7e8c90','#a3b0b1','#c2cdca','#dde5df','#eef0ea','#f7f8f3'];  // fleet white — radome, cowls
  const ALU  = ['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#e6edee'];            // arch tube, rails
  const MOTO = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];  // fleet dark gear
  const GLAS = ['#16333c','#24505a','#3a7680','#5fa3a6','#8fc9c4'];                      // windscreen
  const BLU  = ['#0b1c4a','#123078','#1c4fb4','#3d7ee6','#7db4ff'];                      // beacon lens, blue
  const NRED = ['#3e1610','#5a2218','#7a3022','#96402c','#bd5d45'];                      // port sidelight lens, unlit
  const NGRN = ['#12261a','#183524','#20472f','#2b5b3c','#4c8760'];                      // starboard sidelight lens, unlit
  const AMB  = ['#5a3103','#8f5406','#c8800f','#efb02c','#ffd870'];                      // beacon lens, amber
  const KEY  = '#101a19';

  // dith = ordered-dither weight (1 = full 4x4 Bayer, 0 = round to the nearest ramp step). Painted
  // GRP and the tube fabric are crisp; the non-skid sole keeps grain, where it reads as texture.
  const MATS = {
    hull:{ramp:HULL,off:0,dith:0},   tube:{ramp:TUBE,off:0,dith:0},
    tubed:{ramp:TUBE,off:-1,dith:0}, boot:{ramp:BOOT,off:0,dith:0},
    rub:{ramp:RUB,off:0,dith:0},     liner:{ramp:HULL,off:-1,dith:0},
    sole:{ramp:SOLEG,off:0,dith:0},silv:{ramp:SILV,off:0,dith:0},
    white:{ramp:PAINT,off:0,dith:0}, alu:{ramp:ALU,off:0,dith:0},
    moto:{ramp:MOTO,off:0,dith:0},   blk:{ramp:MOTO,off:-2,dith:0},
    glas:{ramp:GLAS,off:0,dith:0},   blu:{ramp:BLU,off:0,dith:0},
    blulit:{ramp:BLU,off:2,dith:0},  amb:{ramp:AMB,off:0,dith:0},
    amblit:{ramp:AMB,off:2,dith:0},  seat:{ramp:MOTO,off:-1,dith:0},
    navr:{ramp:NRED,off:0,dith:0},   navg:{ramp:NGRN,off:0,dith:0},
  };
  const BUILDS = {
    hurricane: { id:'hurricane', name:'7.3 m Hurricane', L:7.00, kb:1.00, kz:1.00,
                 archZ:2.34, seats:4, engines:2, davit:false, loa:7.28,
                 note:'four jockey seats, full arch, twin outboards' },
    frc:       { id:'frc',       name:'6.5 m FRC',       L:6.40, kb:0.93, kz:0.96,
                 archZ:2.06, seats:0, engines:1, davit:true,  loa:6.66,
                 note:'bench, open aft deck for a casualty, davit lifting eye, single outboard' },
  };
  const DEFAULT_BUILD = 'hurricane';
  const buildOf = (o)=>BUILDS[(o&&o.build)||DEFAULT_BUILD] || BUILDS[DEFAULT_BUILD];

  // ---- offsets table: transom(0) -> stem(8). [sheerHalf, chineHalf, chineZ, sheerZ, keelZ] (m) ----
  // Warped deep-V: 18deg deadrise at the transom opening to 34deg forward, hard chine with a spray
  // rail all the way. Authored for the hurricane; kb/kz scale it for the FRC.
  const T = [
    [1.10, 1.06, 0.38, 0.72, 0.02],   // transom — sheerZ 0.72 IS skiffMotorRig's clamp height
    [1.14, 1.09, 0.42, 0.74, 0.00],
    [1.16, 1.10, 0.47, 0.76, 0.00],
    [1.15, 1.08, 0.53, 0.78, 0.00],
    [1.11, 1.01, 0.60, 0.81, 0.01],
    [1.03, 0.90, 0.68, 0.85, 0.05],
    [0.89, 0.73, 0.77, 0.90, 0.14],
    [0.64, 0.47, 0.88, 0.97, 0.32],
    [0.09, 0.05, 0.99, 1.06, 0.62],   // raked stem
  ];
  // ---- her shape and her moving lamps, as today (docs/art/rigs/zodiacIsoRig.js) ----
  function station(u, B){
    const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), fr=f-i;
    const A=T[i], C=T[i+1];
    return { ws:lerp(A[0],C[0],fr)*B.kb, wc:lerp(A[1],C[1],fr)*B.kb,
             zc:lerp(A[2],C[2],fr)*B.kz, zs:lerp(A[3],C[3],fr)*B.kz, kz:lerp(A[4],C[4],fr)*B.kz,
             y:(-0.5+u)*B.L };
  }
  // f: 0 = keel, 0.5 = chine, 1 = sheer — one parameter across the whole rigid section
  function skinPt(u, f, B, inset){
    const st=station(u,B), k=inset?0.972:1;
    if(f<=0.5){ const t=f/0.5; return [st.wc*t*k, st.y, st.kz+(st.zc-st.kz)*t]; }
    const t=(f-0.5)/0.5; return [(st.wc+(st.ws-st.wc)*t)*k, st.y, st.zc+(st.zs-st.zc)*t];
  }
  function hullHalf(u, z, B){
    const st=station(u,B);
    if(z<=st.zc) return st.wc*clamp01((z-st.kz)/Math.max(1e-4,st.zc-st.kz));
    return st.wc+(st.ws-st.wc)*clamp01((z-st.zc)/Math.max(1e-4,st.zs-st.zc));
  }
  const soleZ = (B)=>0.42*B.kz;
  const soleHalf = (u,B)=>Math.max(0.02, hullHalf(u, soleZ(B), B)-0.035);

  // ---- collar: the swept inflatable tube ---------------------------------------------------------
  // v = 0 at the aft cone tip, 1 at the bow tip. The path rides just outboard of the sheer, lifts
  // and converges to the stem forward, and overhangs the transom aft.
  const TUBE_R = 0.270, RING = 12;
  function tubePath(v, B){
    const u = -0.026 + v*1.032;
    const uu = clamp01(u), st = station(uu, B);
    const cvg = u>0.885 ? Math.pow((u-0.885)/0.147, 1.45) : 0;         // tubes close on the stem
    const x = (st.ws + 0.055) * (1 - Math.min(1, cvg)*0.965);
    const y = (-0.5 + u)*B.L;
    const lift = u>0.86 ? (u-0.86)*0.95 : 0;                            // the bow tube rides up
    const drop = u<0 ? u*0.22 : 0;                                      // aft cone tucks down a touch
    return [x, y, st.zs + 0.135*B.kz + lift + drop];
  }
  function tubeRad(v){
    if(v < 0.085) return TUBE_R*(0.26 + 0.74*(v/0.085));                // aft cone
    if(v < 0.735) return TUBE_R;
    return TUBE_R*(1 - 0.66*Math.pow((v-0.735)/0.265, 1.25));           // bow taper
  }
  function tubeFrame(v, B){
    const e=0.004, P=tubePath(v,B);
    const Tg=v_norm(v_sub(tubePath(Math.min(1,v+e),B), tubePath(Math.max(0,v-e),B)));
    const R=v_norm(v_cross(Tg,[0,0,1])), U=v_cross(R,Tg);
    return { P, R, U };
  }
  // th: 0 = straight outboard, +PI/2 = up, -PI/2 = down
  function tubePt(v, th, B, k){
    const fr=tubeFrame(v,B), r=tubeRad(v)*(k==null?1:k);
    return [ fr.P[0]+r*(Math.cos(th)*fr.R[0]+Math.sin(th)*fr.U[0]),
             fr.P[1]+r*(Math.cos(th)*fr.R[1]+Math.sin(th)*fr.U[1]),
             fr.P[2]+r*(Math.cos(th)*fr.R[2]+Math.sin(th)*fr.U[2]) ];
  }
  // Chamber seams are a whisper, not a division. One ramp step, one facet wide: any stronger and the
  // collar reads as a string of sausages instead of one inflated tube.
  function tubeOf(A,B2,rad,mat,b,sides){
    sides=sides||6;
    const P0=A, P1=B2, ax=v_norm(v_sub(P1,P0));
    let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
    const r=v_norm(v_cross(ax,up)), u=v_cross(r,ax), out=[];
    const ring=(P)=>{ const o=[]; for(let k=0;k<sides;k++){ const a=2*Math.PI*k/sides;
      o.push(v_add(P, v_add(v_mul(r,rad*Math.cos(a)), v_mul(u,rad*Math.sin(a))))); } return o; };
    const r0=ring(P0), r1=ring(P1);
    for(let k=0;k<sides;k++){ const k2=(k+1)%sides; out.push({v:[r0[k],r0[k2],r1[k2],r1[k]],mat,b:b||0,db:-0.12}); }
    return out;
  }
  // mirror a face list across the centreline; reversing the winding keeps the outward normal
  const NAV = { y:0.10, z:1.12, board:[0.008,0.10,0.055], lens:[0.010,0.055,0.032], lensFwd:0.02,
                white:{ x:-0.30, seat:0.084 } };
  function navGeo(B){
    const S0=soleZ(B), wall=0.34-(0.34-0.30)*(NAV.z-S0)/(1.30-S0);
    return Object.assign({}, NAV, { wall, y:0.115*B.L+NAV.y });
  }
  function navLens(kind, side, B){
    if(kind==='white'){ const g=lampGeo(B); return [NAV.white.x, g.AY+0.10, g.AZ+0.042+NAV.white.seat]; }
    const N=navGeo(B); return [side*(N.wall+2*N.board[0]+2*N.lens[0]), N.y+N.lensFwd, N.z];
  }
  function lampGeo(B){
    const AZ=B.archZ, AY=0.115*B.L-1.95, ATOPX=0.60;
    return { beacon:[ATOPX-0.10, AY+0.10, AZ+0.105], light:[0, AY+0.44, AZ-0.02], AY, AZ, ATOPX };
  }
  const BEACON = { frames:6, pattern:[1,0,1,0,0,0], colours:['blue','amber'] };
  const beaconFrame=(i)=>({ on: !!BEACON.pattern[((i|0)%BEACON.frames+BEACON.frames)%BEACON.frames] });
  function beaconFaces(B, colour){
    const g=lampGeo(B), lit=colour==='amber'?'amblit':'blulit', dim=colour==='amber'?'amb':'blu';
    const P=g.beacon, out=[];
    const push=(fs,mat,b)=>fs.forEach(f=>out.push(Object.assign({},f,{mat,b:b==null?f.b:b,db:0.42,tag:2})));
    push(tubeOf(P,[P[0],P[1],P[2]+0.085],0.046,lit,0.9), lit, 0.9);
    push(tubeOf([P[0],P[1],P[2]+0.085],[P[0],P[1],P[2]+0.105],0.030,lit,1.2), lit, 1.2);
    // halo: a small camera-facing puff one ramp step down, so the flash blooms 2 px instead of 0
    push(tubeOf([P[0],P[1],P[2]+0.04],[P[0],P[1],P[2]+0.05],0.082,dim,0.6), lit, 0.35);
    return out;
  }
  const LIGHT = { panMax:170, tiltMin:-12, tiltMax:38, r:0.105, len:0.20 };
  function lightFaces(B, opts){
    const g=lampGeo(B), P=g.light;
    const pan=Math.max(-LIGHT.panMax,Math.min(LIGHT.panMax,opts.pan||0))*DEG;
    const tilt=Math.max(LIGHT.tiltMin,Math.min(LIGHT.tiltMax,opts.tilt==null?4:opts.tilt))*DEG;
    const ax=[Math.sin(pan)*Math.cos(tilt), Math.cos(pan)*Math.cos(tilt), Math.sin(tilt)];
    const back=[P[0]-ax[0]*LIGHT.len*0.45, P[1]-ax[1]*LIGHT.len*0.45, P[2]-ax[2]*LIGHT.len*0.45];
    const front=[P[0]+ax[0]*LIGHT.len*0.55, P[1]+ax[1]*LIGHT.len*0.55, P[2]+ax[2]*LIGHT.len*0.55];
    const on = opts.on!==false;
    const out=[];
    tubeOf(back,front,LIGHT.r,'white',0.2,10).forEach(f=>out.push(Object.assign({},f,{db:0.40,tag:3})));
    // lens face
    const fr=[]; for(let k=0;k<10;k++){
      const a=2*Math.PI*k/10;
      let up=[0,0,1]; if(Math.abs(ax[2])>0.9) up=[0,1,0];
      const r1=v_norm(v_cross(ax,up)), u1=v_cross(r1,ax);
      fr.push(v_add(front, v_add(v_mul(r1,LIGHT.r*0.92*Math.cos(a)), v_mul(u1,LIGHT.r*0.92*Math.sin(a)))));
    }
    for(let k=1;k+1<10;k++) out.push({v:[fr[0],fr[k],fr[k+1]], mat:on?'silv':'glas', b:on?1.4:0.2, db:0.46, tag:3});
    return out;
  }
  const MOUNT=(B)=>({ x:0, y:-B.L/2-0.07, z:station(0,B).zs });
  // the helmsman sits behind the wheel: the starboard jockey seat, or the middle of the bench
  const HELM =(B)=>B.seats ? ({ x:0.36, y:0.115*B.L-0.62, z:soleZ(B)+0.69 }) : ({ x:0, y:0.115*B.L-0.80, z:soleZ(B)+0.55 });
  const PILOT=(B)=>({ x:HELM(B).x, y:0.115*B.L-0.30, z:soleZ(B) });
  const PAINTER=(B)=>({ x:0, y:station(0.985,B).y+0.02, z:station(0.985,B).kz+(station(0.985,B).zs-station(0.985,B).kz)*0.55 });
  const STERN_EYE=(B)=>({ x:0, y:-B.L/2+0.04, z:station(0,B).zs-0.14 });
  const BRIDLE=(B)=>({ x:0, y:station(0.115,B).y, z:soleZ(B)+0.30 });
  function seatsOf(B){
    if(!B.seats) return [{x:0, y:0.115*B.L-0.80, z:soleZ(B)+0.55}];
    const out=[];
    for(const ry of [0.115*B.L-0.62, 0.115*B.L-1.42]) for(const sx of [0.36,-0.36]) out.push({x:sx,y:ry,z:soleZ(B)+0.69});
    return out;
  }
  const SKIFF_MOTOR = { axisY:-3.57, clampZ:0.72, cell:{W:272,H:216}, pivot:{x:136,y:120},
                        variant:'guard', mounts:{ single:[0], twin:[-0.34,0.34] } };
  const P2 = painterOf(W, H, cx, cy, KEY);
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
  // ==== WHAT THE OPEN SKIFFS SHARE (src/parts/open.js): lamps on their brackets, dirt on the sole, marks on the side, a moving layer ====
  const RED = ['#4a100e','#7c1a15','#a8241b','#cf3626','#e2573c'], LIT = { port:'#ff6a52', star:'#57f0a0', white:'#fff2c8' };
  const flatM = (ramp, off) => ({ ramp, off: off || 0, dith: 0 });
  // a thin line laid on a level: a seam, a gap round a lid
  const seamOf = (pen) => (x0,y0,x1,y1,z,w,mat,b,db,z1) => { const dx=x1-x0, dy=y1-y0, m=Math.hypot(dx,dy)||1, a=-dy/m*w/2, c=dx/m*w/2, zb=z1==null?z:z1; pen.face([[x0-a,y0-c,z],[x0+a,y0+c,z],[x1+a,y1+c,zb],[x1-a,y1-c,zb]],mat,b,db==null?0.008:db,[0,0,1]); };
  // a lid let into a floor: the gap round it, the lid, two hinges and a ring
  function lidOf(pen, seam, x0,x1,y0,y1,z,mat,b,gap,iron){ pen.face([[x0,y0,z+0.004],[x1,y0,z+0.004],[x1,y1,z+0.004],[x0,y1,z+0.004]],mat,b,0.010,[0,0,1]);
    for(const [a,c,d,e] of [[x0,y0,x1,y0],[x1,y0,x1,y1],[x1,y1,x0,y1],[x0,y1,x0,y0]]) seam(a,c,d,e,z+0.006,0.034,mat,gap,0.014);
    pen.block([(x0+x1)/2,y0+0.09,z+0.012],[0.045,0.022,0.010],iron,0.8,0.02); }
  // a sidelight: a bracket off the rail, a dark hood round three sides of the glass
  function sidelight(pen, LAMPS, side, p, zr, base, hood, on){ const nm=side<0?'port':'star', x=p[0]; LAMPS.push({ id:nm, kind:'sidelight', pos:p, on });
    pen.span(x-side*0.05,x+side*0.055,p[1]-0.075,p[1]+0.075,zr-0.045,zr+0.012,base,0.3,0.02);
    pen.block([x-side*0.045,p[1],p[2]+0.012],[0.014,0.07,0.05],hood,-1.2,0.03); pen.block([x,p[1]-0.06,p[2]+0.012],[0.045,0.014,0.05],hood,-1.2,0.03); pen.block([x,p[1],p[2]+0.062],[0.055,0.07,0.012],hood,-0.6,0.03);
    pen.block(p,[0.035,0.048,0.046],side<0?'red':'grn',1.2,0.04,{ lit:LIT[nm], lamp:nm }); }
  // the all-round white: a pole from z0 up to its lantern at p
  function lantern(pen, LAMPS, p, z0, pole, hood, glass, on){ LAMPS.push({ id:'mast', kind:'masthead', pos:p, on });
    pen.span(p[0]-0.05,p[0]+0.05,p[1]-0.05,p[1]+0.05,z0,z0+0.035,hood,-0.5,0.02); pen.bar([p[0],p[1],z0+0.02],[p[0],p[1],p[2]-0.07],0.022,pole,0.6,0.03);
    pen.block([p[0],p[1],p[2]-0.06],[0.045,0.045,0.018],hood,-1.2,0.03); pen.block(p,[0.038,0.038,0.045],glass,9,0.04,{ lit:LIT.white, lamp:'mast' }); pen.block([p[0],p[1],p[2]+0.058],[0.045,0.045,0.015],hood,-1.2,0.03); }
  // dirt trodden into a level floor, in strips along her; half(y) is how far out it may lie
  function dirtOf(WF, half){ let seed=1; return (mat,x0,x1,ya,yb,w,z,b,db)=>{ for(const [p,q,a,c,heart] of stainStrips(x0,x1,ya,yb,w,seed++)){ const m=Math.min(half(a),half(c)); if(Math.abs((p+q)/2)+0.02>m) continue; const X=(x)=>Math.max(-m,Math.min(m,x));
      WF.push({ v:facing([[X(p),a,z],[X(q),a,z],[X(q),c,z],[X(p),c,z]],[0,0,1]), mat, b:b-(heart?0.75:0), db:db+(heart?0.002:0), lv:LV.main_deck, ro:RO.floor, it:false }); } }; }
  // scum and rubs along one strake: skin(side,u,f), the strake from f0 to f1, painted at tone b
  function markOf(WF, skin, NS){ return (side,mat,ua,ub,f0,f1,b,db,at,n)=>{ const out=[side,0.1,-0.1], C=alongCuts(ua,ub,n||14,NS);
    for(let j=0;j+1<C.length;j++){ const a=C[j], c=C[j+1], qa=at((a-ua)/(ub-ua)), qb=at((c-ua)/(ub-ua)); if(!qa||!qb) continue; const i=Math.min(NS-1,Math.floor((a+c)/2*NS)), u0=i/NS, u1=(i+1)/NS;
      const raw=[skin(side,u0,f0),skin(side,u1,f0),skin(side,u1,f1),skin(side,u0,f1)], v=facing(raw,out), rev=v!==raw, sa=clamp01((a-u0)*NS), sb=clamp01((c-u0)*NS);
      WF.push(Object.assign(wMark({ v, b, db },[[sa,qa[0]],[sb,qb[0]],[sb,qb[1]],[sa,qa[1]]].map(([p,t])=>[p,rev?1-t:t]),mat,out),{ lv:LV.hull, ro:RO.shell, it:false })); } }; }
  // a moving part drawn in the hull's own cell: she hides it where she is nearer the eye, and only its own pixels are kept
  function layerOf(P, W, H, base, layer, o, T){ const z0=new Float32Array(W*H), z1=new Float32Array(W*H); P.paint(base,Object.assign({},o,{ zbuf:z0 }),T); const out=P.paint(base.concat(layer),Object.assign({},o,{ zbuf:z1 }),T);
    for(let i=0;i<W*H;i++) if(!(z1[i]<z0[i])) out[i]=null; return P.toRGBA(out); }
  // the walker's room on a sole between raking sides: boots 0.15 m either side of the centre stay on it; the shoulders pass over the rail
  const STANCE = 0.15, solePoly = (half, ys) => { const r=ys.map((y)=>[q3(Math.max(0.02,Math.floor((half(y)-STANCE)*1000)/1000)),y]); return r.concat(r.slice().reverse().map((p)=>[-p[0],p[1]])); };
  const stripPoly = (side, ys, inner, half) => { const r=ys.map((y)=>[q3(side*inner),y]), s=ys.slice().reverse().map((y)=>[q3(side*Math.floor((half(y)-STANCE)*1000)/1000),y]), p=side>0?s.reverse().concat(r.reverse()):r.reverse().concat(s.reverse()); let a=0; p.forEach((q,i)=>{ const n=p[(i+1)%p.length]; a+=q[0]*n[1]-n[0]*q[1]; }); return a<0?p.reverse():p; };
  const hullOf = () => ({ hull:MATS.hull, tube:MATS.tube, boot:MATS.boot, rub:MATS.rub, sole:MATS.sole, silv:MATS.silv, alu:MATS.alu, moto:MATS.moto, glas:MATS.glas, blu:MATS.blu, red:flatM(RED,-1), grn:flatM(GRN) });
  const TABLES = tablesOf({ ids:['service'], def:'service', hull:hullOf, custom:hullOf, room:()=>({}), own:{ hull:['finish','paint'], tube:['finish','paint'], sole:['finish','paint'] },
    over:{ sole:'sole', hull:'tube' }, wood:false, skip:['dweed'], W, H, pivot:{ x:cx, y:cy }, KEY,
    notes:{ dmuck:'mud and salt trodden into the sole: the open deck aft and the step in at the seats', hscum:'a scum line low on the collar', scuff:'the collar rubbed where boats and wharves lie against it' } });
  const layerMats = (o) => tableOf(Object.assign({}, MATS, TABLES.matsFor(o).MATS)), ID = (B) => 'zodiac_' + B.id, TW = 0.135, WHEEL_GEO = { rad:0.17, rimIn:0.132, rake:-12, spokes:3, seg:16, hubR:0.042 };
  const WHEEL_HUB = (B) => ({ x:HELM(B).x, y:0.115*B.L-0.385, z:B.seats?1.10:1.14 });

  // the same offsets, faired, for the drawing only
  function fair(u,B){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)], q=(k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t);
    return { ws:Math.min(1.16,q(0))*B.kb, wc:Math.min(1.10,q(1))*B.kb, zc:q(2)*B.kz, zs:q(3)*B.kz, kz:Math.max(0,q(4))*B.kz, y:(-0.5+u)*B.L }; }
  const skinF=(u,f,B,k)=>{ const s=fair(u,B); k=k||1; if(f<=0.5){ const t=f/0.5; return [s.wc*t*k,s.y,s.kz+(s.zc-s.kz)*t]; } const t=(f-0.5)/0.5; return [(s.wc+(s.ws-s.wc)*t)*k,s.y,s.zc+(s.zs-s.zc)*t]; };
  const halfF=(u,z,B)=>{ const s=fair(u,B); return z<=s.zc?s.wc*clamp01((z-s.kz)/Math.max(1e-4,s.zc-s.kz)):s.wc+(s.ws-s.wc)*clamp01((z-s.zc)/Math.max(1e-4,s.zs-s.zc)); };
  const pathF=(v,B)=>{ const P=tubePath(v,B), u=clamp01(-0.026+v*1.032), a=station(u,B), b=fair(u,B), g=v>0.885?1-Math.min(1,Math.pow((v-0.885)/0.115,1.45)):1; return [P[0]+(b.ws-a.ws)*g,P[1],P[2]+b.zs-a.zs]; };
  const TUBE_N=40, FACETS=12, thOf=(k)=>-Math.PI+2*Math.PI*k/FACETS;
  function collarPt(v,th,B,k){ const e=0.012, P=pathF(v,B), Tg=v_norm(v_sub(pathF(Math.min(1,v+e),B),pathF(Math.max(0,v-e),B))), R=v_norm(v_cross(Tg,[0,0,1])), U=v_cross(R,Tg), r=tubeRad(v)*(k||1), c=Math.cos(th)*r, s=Math.sin(th)*r; return [P[0]+c*R[0]+s*U[0],P[1]+c*R[1]+s*U[1],P[2]+c*R[2]+s*U[2]]; }
  const roundTone=(tm)=>Math.sin(tm)*0.82+Math.cos(tm)*0.16;

  function make(B){
    const pen=penOf(), F=pen.F, WF=[], LAMPS=[], seam=seamOf(pen), L=B.L, SOLE=soleZ(B), HULL_ID=ID(B), CY=0.115*L, Y0=-L/2, FWD=0.80, uY=(y)=>clamp01((y+L/2)/L), half=(y)=>Math.max(0.02,halfF(uY(y),SOLE,B)-0.035), g=lampGeo(B), AY=g.AY+0.10, AZ=g.AZ, AX=g.ATOPX, m=(s,p)=>[s*p[0],p[1],p[2]];
    // ---- the moulded vee: black under water, orange over the chine ----
    const NSEG=26; for(const s of [-1,1]) for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, out=[s,0.1,-0.2], q=(f0,f1,M,b,db)=>pen.face([m(s,skinF(u0,f0,B)),m(s,skinF(u1,f0,B)),m(s,skinF(u1,f1,B)),m(s,skinF(u0,f1,B))],M,b,db||0,out);
      pen.at('hull','shell'); q(0,0.5,'boot',0); q(0.5,0.56,'rub',0.2,0.01); q(0.56,1,'hull',0.1);
      pen.at('hull','lining'); const zt=fair(u0,B).zs, zu=fair(u1,B).zs, I=(u,z)=>[s*halfF(u,z,B)*0.972,Math.max(Y0+0.01,fair(u,B).y),z]; if(zt>SOLE+0.02&&u0<=FWD){ const c0=Math.max(SOLE,fair(u0,B).zc), c1=Math.max(SOLE,fair(u1,B).zc); pen.face([I(u0,SOLE),I(u1,SOLE),I(u1,c1),I(u0,c0)],'hull',-1.5,0.004,[-s,0,0.3]); pen.face([I(u0,c0),I(u1,c1),I(u1,zu),I(u0,zt)],'hull',-1.2,0.004,[-s,0,0.3]); }
      { const K=(u)=>m(s,pathF((u+0.026)/1.032,B)); pen.at('hull','shell'); pen.face([m(s,skinF(u0,1,B)),m(s,skinF(u1,1,B)),K(u1),K(u0)],'hull',-0.6,-0.01,out); pen.face([m(s,skinF(u0,1,B)),m(s,skinF(u1,1,B)),K(u1),K(u0)],'hull',-1.3,-0.01,[-s,0,0.3]); }   // the lacing strip that closes the hull to the collar
      pen.at('hull','trim'); pen.face([m(s,skinF(u0,1,B)),m(s,skinF(u1,1,B)),m(s,skinF(u1,1,B,0.95)),m(s,skinF(u0,1,B,0.95))],'hull',0.35,0.02,[0,0,1]); }
    pen.at('hull','shell'); { const A=(f)=>skinF(0,f,B); for(const [a,b,M,t] of [[0,0.5,'boot',-0.2],[0.5,1,'hull',-0.2]]) pen.face([m(-1,A(a)),A(a),A(b),m(-1,A(b))],M,t,0.005,[0,-1,0]); const zs=station(0,B).zs; pen.at('hull','fit'); pen.span(-0.46,0.46,Y0-0.022,Y0,zs-0.30,zs,'moto',-0.8,0.02); pen.span(-0.46,0.46,Y0-0.022,Y0+0.10,zs-0.012,zs+0.012,'moto',0.4,0.02); pen.block([0,Y0-0.03,station(0,B).zs-0.14],[0.045,0.02,0.03],'alu',0.6,0.04); }
    // ---- the collar: twelve flats round, the fender along its shoulder, its seams, three bright bands ----
    for(const s of [-1,1]){ pen.at('hull','rig'); for(let i=0;i<TUBE_N;i++) for(let k=0;k<FACETS;k++){ const v0=i/TUBE_N, v1=(i+1)/TUBE_N, a=thOf(k), b=thOf(k+1), tm=(a+b)/2, rub=(tm<-0.10&&tm>-0.66)||(tm<-1.20&&tm>-2.00), c=m(s,pathF((v0+v1)/2,B)), P=[[v0,a],[v1,a],[v1,b],[v0,b]].map(([v,t])=>m(s,collarPt(v,t,B))), mid=v_mul(v_add(P[0],P[2]),0.5); pen.face(P,rub?'rub':'tube',rub?0.6:roundTone(tm),0,v_sub(mid,c)); }
      for(const [v,inv] of [[0,-1],[1,1]]){ const c=m(s,pathF(v,B)); for(let k=0;k<FACETS;k++) pen.face([c,m(s,collarPt(v,thOf(k),B)),m(s,collarPt(v,thOf(k+1),B))],'tube',inv<0?-0.7:0.4,0,[0,inv,0]); }
      const band=(v0,v1,k0,k1,M,bf,db)=>{ for(let k=k0;k<k1;k++){ const c=m(s,pathF(v0,B)), P=[[v0,thOf(k)],[v1,thOf(k)],[v1,thOf(k+1)],[v0,thOf(k+1)]].map(([v,t])=>m(s,collarPt(v,t,B,1.012))); pen.face(P,M,bf(k),db,v_sub(v_mul(v_add(P[0],P[2]),0.5),c)); } };
      for(const v of [0.19,0.40,0.60,0.80]) band(v-0.0032,v+0.0032,6,12,'tube',(k)=>roundTone((thOf(k)+thOf(k+1))/2)-1.3,0.03);
      for(const v of [0.30,0.50,0.70]) band(v-0.022,v+0.022,6,8,'silv',()=>0.4,0.04);
      // the lifeline: one rope along the collar's back, held at seven patches
      const RP=(v)=>{ const p=m(s,collarPt(v,1.15,B,1.0)); return [p[0],p[1],p[2]+0.012]; }; for(let i=0;i<18;i++) pen.bar(RP(0.13+0.70*i/18),RP(0.13+0.70*(i+1)/18),0.017,'rub',-0.5,0.05);
      for(let i=0;i<7;i++){ const p=RP(0.15+i*0.11); pen.block([p[0],p[1],p[2]+0.004],[0.030,0.050,0.014],'rub',0.4,0.055); } }
    // ---- the sole: grey, its margin and cross seams drawn, the arch's shade on it ----
    pen.at('main_deck','floor'); const yF=station(FWD,B).y, N=18, ys=[]; for(let i=0;i<=N;i++) ys.push(lerp(Y0+0.01,yF,i/N));
    for(let i=0;i<N;i++){ const a=ys[i], b=ys[i+1], p=half(a)+0.02, q=half(b)+0.02; pen.face([[-p,a,SOLE],[p,a,SOLE],[q,b,SOLE],[-q,b,SOLE]],'sole',-0.7,0,[0,0,1]); if(i>0&&i<N-1) for(const s of [-1,1]) seam(s*(p-0.12),a,s*(q-0.12),b,SOLE+0.003,0.034,'sole',-1.8,0.006); }
    for(const y of [ys[1],AY-1.05,AY-0.12,ys[N-1]]) seam(-half(y)+0.10,y,half(y)-0.10,y,SOLE+0.003,0.034,'sole',-1.8,0.006);
    { const a=AY-0.15, b=CY-0.34, x0=-0.60, x1=0.30; pen.face([[x0,a,SOLE+0.002],[x1,a,SOLE+0.002],[x1,b,SOLE+0.002],[Math.max(x0,-half(b)+0.14),b,SOLE+0.002]],'sole',-1.4,0.003,[0,0,1]); }
    // ---- the bow: a bulkhead and a short deck ----
    { const zt=(u)=>fair(u,B).zs-0.10, wt=(u)=>halfF(u,zt(u),B)*0.97, xb=half(yF), z=zt(FWD), xt=wt(FWD); pen.at('main_deck','wall'); { const zc=Math.min(z,fair(FWD,B).zc), xc=halfF(FWD,zc,B)*0.97; pen.face([[-xb,yF,SOLE],[xb,yF,SOLE],[xc,yF,zc],[xt,yF,z],[-xt,yF,z],[-xc,yF,zc]],'hull',-1.2,0,[0,-1,0]); } pen.at('foredeck','floor'); for(let i=0;i<5;i++){ const a=FWD+0.19*i/5, b=FWD+0.19*(i+1)/5; pen.face([[-wt(a),fair(a,B).y,zt(a)],[wt(a),fair(a,B).y,zt(a)],[wt(b),fair(b,B).y,zt(b)],[-wt(b),fair(b,B).y,zt(b)]],'hull',0.35,0,[0,0,1]); }
      pen.at('foredeck','trim'); pen.span(-xt,xt,yF-0.012,yF+0.05,z-0.02,z+0.010,'hull',0.9,0.02); pen.at('main_deck','fit'); { const x=Math.min(0.17,xb*0.6), D=(k,t,e)=>pen.face([[-x-k,yF-0.006,SOLE+0.08-k],[x+k,yF-0.006,SOLE+0.08-k],[x+k,yF-0.006,z-0.10+k],[-x-k,yF-0.006,z-0.10+k]],'hull',t,e,[0,-1,0]); D(0.028,-2.6,0.01); D(0,-0.6,0.016); pen.block([x*0.7,yF-0.018,(SOLE+z)/2],[0.02,0.012,0.03],'alu',0.6,0.03); } }
    pen.at('hull','fit'); { const P=PAINTER(B); pen.block([P.x,P.y,P.z],[0.034,0.028,0.030],'alu',0.5,0.03); }
    const PADS=[]; for(const [n,u] of [['quarter',0.075],['aft',0.20],['mid',0.62]]) for(const s of [-1,1]){ const x=n==='quarter'?soleHalf(u,B)*0.94:soleHalf(u,B)*0.98, st=station(u,B), z=n==='quarter'?st.zs+0.02:st.zs-0.03; pen.block([s*x,st.y,z],[0.028,0.075,0.028],'alu',0.4,0.04); PADS.push([n,s,[s*x,st.y,z]]); }
    // ---- aft on the sole: the towing post, the rail before the motors, the kit box ----
    pen.at('main_deck','fit'); { const y=station(0.115,B).y; pen.block([0,y,SOLE+0.14],[0.050,0.050,0.14],'alu',0.3,0.01); pen.block([0,y,SOLE+0.29],[0.075,0.030,0.022],'alu',1.0,0.02); const st=station(0.055,B), x=soleHalf(0.10,B)*0.9; pen.bar([-x,st.y+0.10,st.zs+0.05],[x,st.y+0.10,st.zs+0.05],0.022,'alu',0.8,0.01); for(const s of [-1,1]) pen.bar([s*x*0.96,st.y+0.10,SOLE],[s*x*0.96,st.y+0.10,st.zs+0.05],0.022,'alu',0.6,0.01);
      const by=station(0.16,B).y; pen.span(-0.46,-0.14,by-0.16,by+0.16,SOLE,SOLE+0.085,'moto',0.2,0.005); pen.span(-0.475,-0.125,by-0.175,by+0.175,SOLE+0.085,SOLE+0.115,'silv',0.2,0.006); }
    // ---- the console, narrow, a windscreen on it, the small wheel, the lever to starboard ----
    { const X0=0.34, XT=0.30, A0=CY-0.30, B0=CY+0.34, BT=CY+0.20, ZF=1.30, ZA=1.36, c='hull'; pen.face([[-X0,B0,SOLE],[X0,B0,SOLE],[XT,BT,ZF],[-XT,BT,ZF]],c,0.3,0,[0,1,0.2]); pen.face([[-X0,A0,SOLE],[X0,A0,SOLE],[XT,A0,ZA],[-XT,A0,ZA]],c,-0.2,0,[0,-1,0]); for(const s of [-1,1]) pen.face([[s*X0,A0,SOLE],[s*X0,B0,SOLE],[s*XT,BT,ZF],[s*XT,A0,ZA]],c,0,0,[s,0,0]);
      pen.face([[-XT,A0,ZA],[XT,A0,ZA],[XT,BT,ZF],[-XT,BT,ZF]],'moto',-1.0,0,[0,0,1]); pen.face([[-0.21,A0+0.05,ZA+0.003],[0.05,A0+0.05,ZA+0.003],[0.05,BT-0.12,ZF+0.022],[-0.21,BT-0.12,ZF+0.022]],'glas',1.2,0.012,[0,0,1]);
      const D=(x,z0,z1,t,e)=>pen.face([[-x,A0-0.006,z0],[x,A0-0.006,z0],[x,A0-0.006,z1],[-x,A0-0.006,z1]],c,t,e,[0,-1,0]); D(0.23,SOLE+0.06,SOLE+0.38,-2.2,0.012); D(0.20,SOLE+0.09,SOLE+0.35,-0.2,0.018); pen.block([0.14,A0-0.016,SOLE+0.22],[0.022,0.012,0.026],'alu',0.6,0.03);
      const S=(o,db)=>pen.face([[-0.27,BT-0.01+o,ZF],[0.27,BT-0.01+o,ZF],[0.24,BT+0.01+o,1.58],[-0.24,BT+0.01+o,1.58]],'glas',0.9,0.012,[0,db,0.2]); S(0.01,1); S(-0.01,-1); pen.bar([-0.255,BT+0.015,1.60],[0.255,BT+0.015,1.60],0.022,'alu',0.8,0.02); for(const s of [-1,1]) pen.bar([s*0.275,BT,ZF],[s*0.245,BT+0.012,1.60],0.018,'alu',0.6,0.02);
      pen.span(-0.16,0.16,B0-0.03,B0+0.10,SOLE+0.52,SOLE+0.74,'moto',-0.4,0.01);
      const h=WHEEL_HUB(B), r=WHEEL_GEO.rake*DEG, e2=[0,Math.sin(r),Math.cos(r)], n=[0,-Math.cos(r),Math.sin(r)], c3=[h.x,h.y,h.z]; if(h.x>0){ const x0=0.27, x1=h.x+0.20, y1=A0+0.23, za=h.z-0.21, zb=h.z+0.17; pen.face([[x0,A0,za],[x1,A0,za],[x1,A0,zb],[x0,A0,zb]],c,-0.2,0.004,[0,-1,0]); pen.face([[x1,A0,za],[x1,y1,za+0.06],[x1,y1,zb],[x1,A0,zb]],c,0,0.004,[1,0,0]); pen.face([[x0,y1,za+0.06],[x1,y1,za+0.06],[x1,y1,zb],[x0,y1,zb]],c,0.3,0.004,[0,1,0]); pen.face([[x0,A0,zb],[x1,A0,zb],[x1,y1,zb],[x0,y1,zb]],'moto',-1.0,0.004,[0,0,1]); pen.face([[x0,A0,za],[x1,A0,za],[x1,y1,za+0.06],[x0,y1,za+0.06]],c,-2,0,[0,0,-1]); }   // the wheel's own housing on the console's starboard shoulder
      pen.bar([h.x,A0,h.z],[h.x,h.y+0.01,h.z],0.040,'moto',-0.4,0.01); pen.ring(c3,[1,0,0],e2,WHEEL_GEO.rimIn,WHEEL_GEO.rad+0.012,16,'moto',4.4,0.03,n); for(let k=0;k<3;k++){ const a=Math.PI/2+k*2*Math.PI/3; pen.bar(c3,v_add(c3,v_add([0.135*Math.cos(a),0,0],v_mul(e2,0.135*Math.sin(a)))),0.016,'moto',-1.2,0.03); } pen.ring(v_add(c3,v_mul(n,0.02)),[1,0,0],e2,0,WHEEL_GEO.hubR,8,'moto',-1.2,0.04,n);
      const lx=h.x>0?0.13:0.30; pen.span(lx-0.065,lx+0.065,CY-0.17,CY+0.02,1.18,h.x>0?1.36:1.275,'moto',-0.8,0.02); pen.bar([lx,CY-0.10,1.26],[lx,CY-0.22,1.43],0.020,'alu',0.8,0.03); pen.block([lx,CY-0.225,1.44],[0.034,0.030,0.030],'moto',-2,0.04);
      for(const s of [-1,1]){ const p=navLens('side',s,B), nm=s<0?'port':'star', w=navGeo(B).wall; LAMPS.push({ id:nm, kind:'sidelight', pos:p, on:'a dark board screwed to the console’s side, the glass before it' }); pen.block([s*(w+0.006),p[1]-0.02,p[2]],[0.012,0.11,0.065],'moto',-1.6,0.02); pen.block([s*(w+0.032),p[1]-0.075,p[2]],[0.026,0.014,0.055],'moto',-1.6,0.03); pen.block([p[0]-s*0.012,p[1],p[2]],[0.026,0.055,0.040],s<0?'red':'grn',1.2,0.04,{ lit:LIT[nm], lamp:nm }); } }
    // ---- seats ----
    if(B.seats){ for(const y of [CY-0.62,CY-1.42]) for(const s of [-1,1]){ const x=s*0.36; pen.span(x-0.165,x+0.165,y-0.235,y+0.235,SOLE,SOLE+0.575,'moto',-1.0,0); pen.span(x-0.19,x+0.19,y-0.26,y+0.26,SOLE+0.575,SOLE+0.655,'moto',0.6,0); seam(x,y-0.22,x,y+0.25,SOLE+0.658,0.03,'moto',-0.8,0.01); pen.span(x-0.18,x+0.18,y-0.317,y-0.233,SOLE+0.64,SOLE+1.02,'hull',-0.1,0); pen.bar([x-0.17,y-0.30,SOLE+1.04],[x+0.17,y-0.30,SOLE+1.04],0.022,'alu',0.8,0.01); pen.span(x-0.11,x+0.11,y+0.235,y+0.30,SOLE+0.05,SOLE+0.13,'alu',-0.2,0.01); } }
    else { const y=CY-0.80; pen.span(-0.52,0.52,y-0.16,y+0.16,SOLE,SOLE+0.477,'moto',-1.0,0); pen.span(-0.60,0.60,y-0.20,y+0.20,SOLE+0.477,SOLE+0.553,'moto',0.6,0); for(const x of [-0.2,0.2]) seam(x,y-0.18,x,y+0.18,SOLE+0.556,0.03,'moto',-0.8,0.01); pen.span(-0.58,0.58,y-0.355,y-0.285,SOLE+0.56,SOLE+0.88,'hull',-0.1,0); for(const s of [-1,1]) pen.bar([s*0.48,y-0.32,SOLE],[s*0.48,y-0.32,SOLE+0.58],0.022,'alu',0.6,0); }
    // ---- the arch, and what is bolted on it ----
    pen.at('rigging','fit'); const LX=soleHalf(0.30,B)*0.92; for(const s of [-1,1]){ pen.bar([s*LX,AY-0.20,SOLE],[s*AX,AY,AZ],0.042,'moto',0.3,0); pen.bar([s*LX*0.92,AY-0.16,SOLE+0.62],[s*(AX-0.02),AY+0.52,AZ-0.30],0.030,'moto',0.6,0); pen.bar([s*(AX-0.02),AY+0.52,AZ-0.30],[s*AX,AY,AZ-0.26],0.028,'moto',0.6,0); pen.block([s*LX,AY-0.20,SOLE+0.012],[0.07,0.07,0.012],'alu',0,0.01); }
    pen.bar([-AX,AY,AZ],[AX,AY,AZ],0.040,'moto',0.6,0); pen.bar([-AX+0.02,AY,AZ-0.26],[AX-0.02,AY,AZ-0.26],0.030,'moto',0.6,0); pen.block([0,AY,AZ-0.42],[0.22,0.10,0.11],'moto',-0.8,0.01);
    pen.prism([0,AY,AZ+0.03],[0,AY,AZ+0.09],0.10,8,'moto',-0.6,0.01); pen.prism([0,AY,AZ+0.09],[0,AY,AZ+0.23],0.170,12,'silv',0.2,0.01,0.145); pen.ring([0,AY,AZ+0.233],[1,0,0],[0,1,0],0,0.11,12,'silv',0.9,0.02,[0,0,1]);
    pen.block([-AX+0.06,AY,AZ+0.05],[0.036,0.036,0.045],'moto',-0.8,0.01); pen.bar([-AX+0.06,AY,AZ+0.08],[-AX+0.06,AY,AZ+1.00],0.022,'silv',0.8,0.01);
    { const b=g.beacon; pen.block([b[0],b[1],b[2]-0.040],[0.055,0.055,0.045],'moto',-0.8,0.01); pen.prism(b,[b[0],b[1],b[2]+0.085],0.056,8,'blu',0.2,0.02,null,{ lit:'#7db4ff', lamp:'beacon' }); LAMPS.push({ id:'beacon', kind:'beacon', pos:[b[0],b[1],b[2]+0.045], on:'a dark foot bolted on the arch’s top bar, starboard; the flash is the layer renderBeacon' }); }
    { const w=navLens('white',0,B); LAMPS.push({ id:'mast', kind:'masthead', pos:w, on:'a short stem bolted on the arch’s top bar, to port of the dome' }); pen.block([w[0],w[1],AZ+0.055],[0.050,0.050,0.018],'moto',-1.2,0.02); pen.block(w,[0.040,0.040,0.050],'silv',9,0.04,{ lit:LIT.white, lamp:'mast' }); pen.block([w[0],w[1],w[2]+0.062],[0.048,0.048,0.014],'moto',-1.2,0.03); }
    { const l=g.light; pen.bar([0,AY,AZ-0.02],[0,l[1],l[2]-0.135],0.024,'moto',0.6,0.01); pen.block([0,l[1],l[2]-0.125],[0.070,0.070,0.018],'moto',-0.6,0.01); }                    // the searchlight's bracket: its drum is a layer
    if(B.davit){ const y=CY-0.55; pen.bar([-0.32,y,AZ-0.02],[0.32,y,AZ-0.02],0.036,'moto',0.6,0); for(const s of [-1,1]) pen.bar([s*(AX-0.06),AY,AZ-0.06],[s*0.30,y,AZ-0.02],0.030,'moto',0.6,0); pen.block([0,y,AZ-0.09],[0.040,0.040,0.060],'silv',0.8,0.01); }
    // ---- wear ----
    { const dirt=dirtOf(WF,(y)=>half(y)-0.14), z=SOLE+0.005; const a=AY-0.25; dirt('dmuck',-0.72,-0.12,a-0.95,a-0.10,0.12,z,-0.7,0.012); dirt('dmuck',0.12,0.84,a-1.35,a-0.45,0.12,z,-0.7,0.012); dirt('dmuck',-0.24,0.24,CY-1.25,CY-0.55,0.12,z,-0.7,0.012); dirt('dmuck',-0.36,0.36,CY+0.45,CY+0.95,0.12,z,-0.7,0.012);
      for(const s of [-1,1]) for(const [k,M,list] of [[7,'scuff',s<0?[[0.33,0.47],[0.62,0.74]]:[[0.36,0.50],[0.73,0.86]]],[6,'hscum',s<0?[[0.10,0.29],[0.52,0.68]]:[[0.18,0.29],[0.32,0.49]]]]){ const a=thOf(k), b=thOf(k+1), mk=markOf(WF,(side,v,f)=>m(side,collarPt(v,lerp(a,b,f),B)),TUBE_N); for(const [p,q] of list){ if(M==='scuff') for(let j=0;j<3;j++) mk(s,M,p,q,0,1,roundTone((a+b)/2),0.02,rubAt(j)); else mk(s,M,p,q,0,1,roundTone((a+b)/2),0.02,scumAt(0,0.62)); } } }

    // ==== the hull layout: an open boat ====
    const faceList=(state)=>{ const w=state && state.wear!=null && state.wear!==false; return w?F.concat(WF):F.slice(); }, none=()=>[], partFaces=(id)=>id==='lamps'?F.filter((f)=>f.lamp):id==='arch'?F.filter((f)=>f.lv===LV.rigging):[];
    const fitCheck=(tol)=>({ tol:tol==null?0.01:tol, faces:0, outside:0, worst:0, note:'an open boat: no room faces to check' }), DWL=B.id==='frc'?0.30:0.32, beam=B.id==='frc'?2.76:2.96;
    const CUTAWAY={ ghost:{ deck:[], cockpit:['rigging'] }, gate:{ deck:[], cockpit:['rigging'] }, shows:{ deck:null, cockpit:null }, note:'gate lists are complete lift sets in the ghost’s vocabulary (whole levels). cockpit lifts the arch and all that is bolted on it; deck lifts nothing.' };
    const { render, renderCut }=layoutOf({ painter:P2, CUTAWAY, faceList, doorFaces:none, interiorFaces:none, matsFor:TABLES.matsFor }), lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.on }));
    const geometry=()=>({ schema:'hidden-harbours/hull-geometry@1', rig:'zodiacIsoRig.js', exportSymbol:'ZodiacIso', hull:HULL_ID, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
      levels:[{ id:'main_deck', deck:'sole', sole:q3(SOLE), ceil:null, kind:'open', soleZ:q3(SOLE), ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'an open boat; the instrument box on the arch is '+q3(AZ-0.53-SOLE)+' m over the sole' } }], cutaway:JSON.parse(JSON.stringify(CUTAWAY)), lamps:lampRows(),
      parts:[{ id:'searchlight', group:'layer', mount:v3(g.light), note:'the drum is its own layer (renderLight: pan, tilt, on), on a bracket forward off the arch' },{ id:'beacon', group:'layer', mount:v3(g.beacon), note:'the flash is its own layer (renderBeacon: frame, colour) over the unlit glass' },{ id:'motor', group:'layer', mount:v3([MOUNT(B).x,MOUNT(B).y,MOUNT(B).z]), note:'the outboards are another rig’s layer (motorOffset, engines)' },{ id:'arch', group:'level', note:'the arch is the level rigging: cut key cockpit lifts it' }], states:{} });
    function walk(){ const R=WALK.radius, Z=q3(SOLE), on=(x,y)=>({ x:q3(x), y:q3(y), z:Z }), y1=q3(AY-0.10-0.05-R), y0=q3(station(0.055,B).y+0.10+0.03+R), P=PAINTER(B), h=HELM(B), pl=PILOT(B), hub=WHEEL_HUB(B), st=STERN_EYE(B), py=station(0.115,B).y, by=station(0.16,B).y, ys2=[0,1,2,3,4,5].map((i)=>q3(lerp(y0,y1,i/5))), sh=pathF(0.45,B)[2]+TUBE_R;
      const sole={ id:'aft_deck', cut:'cockpit', z:Z, poly:solePoly(half,ys2), holes:[grow(-0.475,by-0.175,-0.125,by+0.175),grow(-0.075,py-0.05,0.075,py+0.05)], note:'the open sole aft of the arch, from the rail before the motors to the arch. The boots’ centre point is held 0.15 m inside the liner; the shoulders pass over the collar, '+q3(sh-Z)+' m up.' }, seats=seatsOf(B);
      return { schema:'hidden-harbours/hull-walk@1', rig:'zodiacIsoRig.js', exportSymbol:'ZodiacIso', hull:HULL_ID, label:B.id==='frc'?'Rescue inflatable, 6.5 m':'Rescue inflatable, 7.3 m', kind:'open', units:'metres', frame:FRAME, loa_m:B.loa, beam_m:beam, draught_m:DWL, DWL, cockpitZ:Z, cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
        walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(on(0.35,y1-0.15),{ area:'aft_deck' }), areas:[sole] }, house:null,
        anchors:{ helm:xyz([h.x,h.y,B.seats?1.035:0.918]), helmSeat:xyz([h.x,h.y,h.z]), wheel:xyz([hub.x,hub.y,hub.z]), pilot:xyz([pl.x,pl.y,pl.z]), seats:seats.map((s,i)=>Object.assign({ id:'seat_'+(i+1) },xyz([s.x,s.y,s.z]))), painter:xyz([P.x,P.y,P.z]), sternEye:xyz([st.x,st.y,st.z]), towBridle:xyz([BRIDLE(B).x,BRIDLE(B).y,BRIDLE(B).z]), driveMounts:[xyz([MOUNT(B).x,MOUNT(B).y,MOUNT(B).z])], nav:{ port:xyz(navLens('side',-1,B)), star:xyz(navLens('side',1,B)), mast:xyz(navLens('white',0,B)) } },
        interact:[{ id:'helm', action:'enter_helm', label:'Helm', prompt:'Take the wheel', at:xyz([hub.x,hub.y,hub.z]), reach:on(0,y1-0.01), area:'aft_deck', seat:xyz([h.x,h.y,h.z]), stand:xyz([pl.x,pl.y,pl.z]), note:'taken from behind the arch: between the seats there is no room for the walker' },
          { id:'ride', action:'enter_ride', label:B.seats?'Jockey seat':'Bench', prompt:'Ride', at:xyz([seats[seats.length-1].x,seats[seats.length-1].y,seats[seats.length-1].z]), reach:on(-0.36,y1-0.01), area:'aft_deck', waitsOn:['sit'] },
          { id:'tow_post', action:'work_line', label:'Towing post', prompt:'Take the tow line', at:xyz([BRIDLE(B).x,BRIDLE(B).y,BRIDLE(B).z]), reach:on(0.35,py), area:'aft_deck' }],
        cleats:PADS.map(([n,s,p])=>({ id:n+(s<0?'_port':'_star'), type:'cleat', pos:v3(p) })).concat([{ id:'tow_post', type:'post', pos:v3([0,py,SOLE+0.29]) }]), washboards:[],
        _excluded:[{ id:'seats_and_console', of:'area', z:Z, reason:'forward of the arch: the sole is 1.0 to 1.4 m wide there and the '+(B.seats?'seats leave 0.34 m between them':'bench fills it')+', and the arch’s lower bar is '+q3(AZ-0.29-SOLE)+' m over the sole. The crew are in their seats there, not walking.' },{ id:'bow_well', of:'area', z:Z, reason:'before the console: shut off by the console and the seats.' },{ id:'foredeck', of:'area', z:q3(station(FWD,B).zs-0.10), reason:'the short bow deck between the closing tubes: '+q3(station(FWD,B).zs-0.10-Z)+' m over the sole, over the walker’s step.' },{ id:'collar', of:'area', z:q3(sh), reason:'the collar: stepped over to board, never walked. She has no ladder (ladderOn).', waitsOn:['ladderOn'] },
          { id:'seats', of:'seat', at:xyz([h.x,h.y,h.z]), reason:'the seats.', waitsOn:['sit'] },{ id:'washboards', of:'washboards', reason:'an open boat: no side deck.' }], rock:Object.assign({},ROCK), qa:{ fitCheck:fitCheck() } }; }
    return { id:HULL_ID, build:B.id, label:B.name, kind:'open', hullIds:[HULL_ID], defaultHull:HULL_ID, W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEY, GAIN, BIAS, LN, BAYER, LV, RO, GHOST_ROLES, render, renderCut, faceList, partFaces, interiorFaces:none, doorFaces:none, geometry, walk, fitCheck, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>TABLES.matsFor({ wear:wear||{} }), LAMPS:lampRows(), DWL, cockpitZ:q3(SOLE), loa:B.loa, beam, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV }, ROCK, rock:rockMotion, WHEEL_HUB:WHEEL_HUB(B), WHEEL_GEO, schemeIds:['service'], defaultScheme:'service' };
  }
  const _cache={}, boat=(o)=>{ const B=buildOf(typeof o==='object'?o:{}); return _cache[B.id]||(_cache[B.id]=make(B)); }, empty=()=>P2.toRGBA(new Array(W*H).fill(null));
  function layer(dir,opts,faces){ const o=Object.assign({},normOpts(opts),{ dir }), b=boat(o); return layerOf(P2,W,H,b.faceList(o),faces(buildOf(o),o),o,layerMats(o)); }
  function renderBeacon(dir,opts){ const o=normOpts(opts); if(o.on===false||(o.frame!=null&&!beaconFrame(o.frame).on)) return empty(); return layer(dir,o,(B)=>beaconFaces(B,o.colour||'blue')); }
  const renderLight=(dir,opts)=>layer(dir,opts,lightFaces);
  const at=(p,dir,o)=>P2.at([p.x,p.y,p.z],dir,o), mk=(fn)=>(dir,o)=>at(fn(buildOf(normOpts(o))),dir,o), lamp=(k,dz)=>(B)=>{ const p=lampGeo(B)[k]; return { x:p[0], y:p[1], z:p[2]+dz }; };
  const navMounts=(dir,o)=>{ const B=buildOf(normOpts(o)); return { port:P2.at(navLens('side',-1,B),dir,o), star:P2.at(navLens('side',1,B),dir,o), mast:P2.at(navLens('white',0,B),dir,o) }; };
  const jockeySeats=(dir,o)=>seatsOf(buildOf(normOpts(o))).map((p)=>at(p,dir,o));
  function collarPoints(dir,o){ const B=buildOf(normOpts(o)), out=[]; for(const v of [0.20,0.40,0.60,0.80]) for(const s of [1,-1]){ const p=tubePt(v,1.05,B); out.push(P2.at([s*p[0],p[1],p[2]],dir,o)); } return out; }
  function motorOffset(dir,o){ const B=buildOf(normOpts(o)), M=MOUNT(B), a=P2.at([0,SKIFF_MOTOR.axisY,SKIFF_MOTOR.clampZ],dir,o), b=P2.at([0,M.y,M.z],dir,o); return { dx:Math.round(b.x-a.x)+(cx-SKIFF_MOTOR.pivot.x), dy:Math.round(b.y-a.y)+(cy-SKIFF_MOTOR.pivot.y) }; }
  const enginesOf=(o)=>buildOf(o).engines===2?SKIFF_MOTOR.mounts.twin:SKIFF_MOTOR.mounts.single;
  const BOAT={ W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, order:ORDER.slice(), KEYLINE_DEFAULT, GAIN, BIAS, LN, BAYER, BUILDS, buildIds:Object.keys(BUILDS), defaultBuild:DEFAULT_BUILD, hullIds:Object.keys(BUILDS).map((k)=>'zodiac_'+k), defaultHull:'zodiac_'+DEFAULT_BUILD, LV, RO, GHOST_ROLES,
    render:(dir,o)=>boat(o).render(dir,o), renderCut:(dir,key,o)=>boat(o).renderCut(dir,key,o), faceList:(o)=>boat(o).faceList(o), partFaces:(id,o)=>boat(o).partFaces(id), interiorFaces:()=>[], doorFaces:()=>[], geometry:(o)=>boat(o).geometry(), walk:(o)=>boat(o).walk(), fitCheck:(t)=>boat().fitCheck(t), matsFor:TABLES.matsFor, WEAR:TABLES.WEAR, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV },
    renderBeacon, renderLight, ROCK, rock:rockMotion, PLANE, plane:planeMotion, TURN, turn:turnMotion, addPose:posesAdd, BEACON, beaconFrame, LIGHT, motorMount:mk(MOUNT), helmSeat:mk(HELM), pilotStand:mk(PILOT), painter:mk(PAINTER), sternEye:mk(STERN_EYE), towBridle:mk(BRIDLE), beaconHead:mk(lamp('beacon',0.05)), lightHead:mk(lamp('light',0)), jockeySeats, collarPoints, NAV, navGeo, navLens, navMounts,
    MOUNT, HELM, PILOT, PAINTER, STERN_EYE, BRIDLE, WHEEL_HUB, WHEEL_GEO, seatsOf, SKIFF_MOTOR, motorOffset, engines:enginesOf, station, soleZ, soleHalf, tubePath, tubeRad, TUBE_R, HULL, TUBE, BOOT, RUB, SOLEG, SILV, PAINT, ALU, MOTO, GLAS, BLU, AMB, KEY };
  BOAT.byId=(id)=>{ const k=String(id).replace(/^zodiac_/,''); return BUILDS[k]&&('zodiac_'+k===id)?boat({ build:k }):null; };
  root.ZodiacIso=BOAT;
})(typeof globalThis!=='undefined'?globalThis:window);
