/* Parametric ISO centre-console skiff, 7.0 m, on the hull layout (docs/art/hull-layout-spec.md): hull id
   'console_iso', an OPEN boat. A workboat's open hull: a long strake line, a painted sheer and a cove line, a planked
   sole and foredeck, a plain console standing on the boards with a hinged locker door, a low framed screen and one lever,
   a pedestal seat, a bench across the stern, a canvas awning on four legs. Her offsets, tubs, motor clamp, mooring
   points and sidelights are those of docs/art/rigs/consoleIsoRig.js; the seat is 0.10 m nearer the wheel, so that hands
   reach the rim, and the wheel, on the same hub, is tipped the other way; the awning is 0.38 m higher, so that everybody
   stands under it, and the lantern on it has gone up with it; the wheel is a layer in the same cell.
   Written by checks/build.cjs from src/parts; change the parts, then build. Cell 244x216, pivot (122,120), 8 headings,
   45 degree steps, 40 degree camera, light from the upper left, flat stepped tones, no outline ring, 32 px = 1 m. */
(function (root) {
  'use strict';
  const W = 244, H = 216, cx = 122, cy = 120;
  const ROCK = { frames: 8, rollA: 3.4, pitchA: 1.9, heaveA: 1.3, period: 2.8 };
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
  // paint ramps dark->light (KTC: fleet scheme — teal #2ba39a / white #eef0ea / gold #e0b13a)
  const PAINT = ['#5d6a70','#7e8c90','#a3b0b1','#c2cdca','#dde5df','#eef0ea','#f7f8f3'];  // white topsides + console
  const TRIM  = ['#0d3f3c','#14554e','#1c7367','#2ba39a','#49b8aa'];                      // teal sheer band + bottom + rails
  const GOLD  = ['#7a5a1c','#a8842a','#e0b13a'];                                          // cove pinstripe
  const CANV  = ['#2a5750','#3d7469','#559182','#74ad97','#97c6ab'];                      // sun-faded canopy canvas
  const GLAS  = ['#16333c','#24505a','#3a7680','#5fa3a6','#8fc9c4'];                      // windscreen glass
  const WOOD  = ['#33271b','#473627','#5e4630','#6b4f35','#8a6a48','#9a7853','#a98352'];  // sole + seats (dory ramp)
  const IRON  = ['#20180f','#2a2014','#3a2c1c'];
  const MOTO  = ['#101317','#1d2127','#2b323a','#3d454e','#525c63','#6b767b','#8a9499'];  // canopy legs, wheel, rails
  const KEY   = '#101a19';

  // ---- paint mixer (OKLCH): any base colour -> a fleet-legal ramp -------------------------------
  // The rig owns the ramp SHAPE (lightness curve, chroma ceiling, hue rotation); the caller only
  // picks base colours. That is what keeps a free colour choice from going off-model. Shared
  // envelope with puntIsoRig.js so the two boats stay in the same fleet.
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
  // First six are the punt's canon schemes, value for value, so a harbour of mixed boats still reads
  // as one fleet. The last three are skiff-only — they use the two slots the punt hasn't got.
  const SCHEMES = {
    'harbour-white': { name:'Harbour White', hull:'#eef0ea', trim:'#2ba39a', cove:'#e0b13a', canopy:'#74ad97',
                       ramps:{ hull:PAINT, trim:TRIM, cove:GOLD, canopy:CANV, console:PAINT }, // hand-tuned pass-1 bake, kept exact
                       note:'the fleet scheme — matches her buoy' },
    'dory-buff':     { name:'Dory Buff',    hull:'#e3d1a4', trim:'#8f3527', cove:'#3b3a33', canopy:'#c8b58c',
                       note:'cream topsides, oxblood rail, bare sole' },
    'bottle-green':  { name:'Bottle Green', hull:'#31694c', trim:'#e2dcc7', cove:'#e0b13a', bottom:'#8c3f2c',
                       interior:'#cdb98d', canopy:'#e2dcc7', note:'dark green, cream sheer, buff sole' },
    'squall-grey':   { name:'Squall Grey',  hull:'#8a99a1', trim:'#22354a', cove:'#c9ccc4', bottom:'#7c3a2a',
                       interior:'#909c99', canopy:'#5d6f7a', note:'workaday grey-blue, deck-grey sole' },
    'cranberry':     { name:'Cranberry',    hull:'#a8452f', trim:'#e6ddc6', cove:'#e0b13a', canopy:'#e6ddc6',
                       note:'bog red, cream boot top' },
    'tar-black':     { name:'Tar Black',    hull:'#2a2f33', trim:'#2ba39a', cove:'#e0b13a', canopy:'#2ba39a',
                       note:'tarred topsides, teal rail and awning' },
    'sand-canvas':   { name:'Sand Canvas',  hull:'#eef0ea', trim:'#22354a', cove:'#e0b13a', canopy:'#d9c79a',
                       note:'skiff only — navy sheer under a sand awning' },
    'spruce-shade':  { name:'Spruce Shade', hull:'#31694c', trim:'#e2dcc7', cove:'#e0b13a', bottom:'#8c3f2c',
                       interior:'#cdb98d', canopy:'#2a4a3c', console:'#e2dcc7',
                       note:'skiff only — cream console in deep spruce shade' },
    'teal-console':  { name:'Teal Console', hull:'#eef0ea', trim:'#2ba39a', cove:'#e0b13a', canopy:'#e6ddc6',
                       console:'#2ba39a', note:'skiff only — teal console, bone awning' },
  };
  const DEFAULT_SCHEME='harbour-white';

  const _pal={}; let _palOrder=[];
  function palette(o){
    o=o||{};
    const DF=SCHEMES[DEFAULT_SCHEME];
    const base = o.paint || SCHEMES[o.scheme] || DF;
    const hull=base.hull||DF.hull, trim=base.trim||DF.trim, cove=base.cove||DF.cove;
    const bottom=base.bottom||trim, interior=base.interior||null;
    const canopy=base.canopy||DF.canopy, cons=base.console||hull;
    const key=[hull,trim,cove,bottom,interior||'bare',canopy,cons,base.ramps?'baked':'mix'].join('|');
    if(_pal[key]) return _pal[key];
    const R=base.ramps||{};
    const hullR=R.hull||rampFrom(hull,7), trimR=R.trim||rampFrom(trim,5,{anchor:0.75}),
          coveR=R.cove||rampFrom(cove,3,{anchor:0.85}),
          canvR=R.canopy||rampFrom(canopy,5,{anchor:0.72}),
          consR=(cons===hull ? hullR : (R.console||rampFrom(cons,7)));
    const botR = bottom===trim ? trimR : rampFrom(bottom,5,{anchor:0.75});
    const intR = interior ? rampFrom(interior,7,{anchor:0.72}) : null;
    const linerR = intR || hullR;                 // painted liner: interior slot, else the topside white
    const soleR  = intR || WOOD;                  // sole + hatch: interior slot, else bare wood
    // dith = ordered-dither weight. 1 = full 4x4 Bayer, so a flat facet landing between two ramp
    // steps becomes a 50% checkerboard across the whole panel; 0 = round to the nearest step, i.e.
    // crisp banded paint at the same brightness. Painted areas are crisp; the sole and the bare wood
    // keep a little grain, where the pattern reads as texture rather than noise.
    const mats = { paint:{ramp:hullR,off:0,dith:0},   trim:{ramp:trimR,off:-1,dith:0},
                   gold:{ramp:coveR,off:-3,dith:0},   bottom:{ramp:botR,off:-1,dith:0},
                   liner:{ramp:linerR,off:0,dith:0}, sole:{ramp:soleR,off:0,dith:0},
                   cons:{ramp:consR,off:0,dith:0},    canv:{ramp:canvR,off:0,dith:0},
                   wood:{ramp:WOOD,off:0,dith:0},  glas:{ramp:GLAS,off:0,dith:0},
                   iron:{ramp:IRON,off:-2,dith:0},    moto:{ramp:MOTO,off:0,dith:0},
                   blk:{ramp:MOTO,off:-2,dith:0} };
    const rindex={};
    [hullR,trimR,coveR,botR,linerR,soleR,consR,canvR,WOOD,GLAS,IRON,MOTO,PAINT].forEach(r=>r.forEach((c,i)=>{ if(!rindex[c]) rindex[c]={r,i}; }));
    const out={ key, id:o.paint?'custom':(SCHEMES[o.scheme]?o.scheme:DEFAULT_SCHEME), name:base.name||'Custom',
                base:{hull,trim,cove,bottom,interior,canopy,console:cons}, note:base.note||'',
                ramps:{hull:hullR,trim:trimR,cove:coveR,bottom:botR,interior:soleR,canopy:canvR,console:consR},
                mats, rindex };
    _pal[key]=out; _palOrder.push(key);
    if(_palOrder.length>24){ delete _pal[_palOrder.shift()]; }
    return out;
  }
  const rockMotion = rockOf(ROCK), P2 = painterOf(W, H, cx, cy, KEY);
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
  const hullOf = (o) => { const M = palette(o).mats; return { paint:M.paint, trim:M.trim, gold:M.gold, bottom:M.bottom, liner:M.liner, sole:M.sole, cons:M.cons, canv:M.canv, wood:M.wood, glas:M.glas, moto:M.moto, blk:M.blk, iron:M.iron, red:flatM(RED,-1), grn:flatM(GRN) }; };
  const TABLES = tablesOf({ ids:Object.keys(SCHEMES), def:DEFAULT_SCHEME, hull:(id)=>hullOf({ scheme:id }), custom:(p)=>hullOf({ paint:p }), room:()=>({}), own:{ paint:['finish','paint'], trim:['finish','paint'], liner:['finish','paint'], cons:['finish','paint'], canv:['finish','paint'], sole:['finish','wood'], wood:['finish','wood'] },
    over:{ sole:'sole', hull:'paint' }, wood:false, skip:['dweed'], W, H, pivot:{ x:cx, y:cy }, KEY,
    notes:{ dmuck:'bait and muck trodden into the boards: where the tubs stand and behind the seat', hscum:'the scum line along her side at the waterline', scuff:'the paint rubbed off where she lies against the wharf' } });

  // ---- today's numbers ----
  const L = 7.0, TH = 0.045, DECK = 0.28, DWL = 0.21, FORE_U = 0.80, NSEG = 28;
  const T = [[0.92,0.74,0.66,0.06],[1.05,0.84,0.64,0.01],[1.12,0.90,0.63,0.00],[1.15,0.92,0.62,0.00],[1.13,0.89,0.62,0.00],[1.06,0.80,0.64,0.02],[0.90,0.62,0.68,0.07],[0.62,0.34,0.74,0.16],[0.07,0.03,0.82,0.30]];
  function station(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, A=T[i], B=T[i+1]; return { ws:lerp(A[0],B[0],t), wb:lerp(A[1],B[1],t), dep:lerp(A[2],B[2],t), kz:lerp(A[3],B[3],t), y:-L/2+u*L }; }
  // the same offsets, faired
  function fair(u){ const f=Math.max(0,Math.min(8,u*8)), i=Math.min(7,Math.floor(f)), t=f-i, a=T[Math.max(0,i-1)], b=T[i], c=T[i+1], d=T[Math.min(8,i+2)], q=(k)=>0.5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t);
    return { ws:Math.min(1.15,q(0)), wb:Math.min(0.92,q(1)), dep:q(2), kz:Math.max(0,q(3)), y:-L/2+u*L }; }
  const uY=(y)=>clamp01((y+L/2)/L), sheer=(u)=>{ const s=fair(u); return s.kz+s.dep; };
  const skin=(side,u,f,o)=>{ const s=fair(u); return [side*Math.max(0.012,lerp(s.wb,s.ws,f)+(o||0)), s.y, s.kz+s.dep*f]; };
  const inAt=(u,z)=>{ const s=fair(u); return lerp(s.wb-TH*0.6,s.ws-TH,clamp01((z-s.kz)/(s.dep-0.02))); }, half=(y)=>inAt(uY(y),DECK);
  const HULL_ID='console_iso', Y0=-L/2;
  const MOUNT={ x:0, y:-L/2-0.03, z:T[0][3]+T[0][2] }, HELM={ x:0, y:-0.76, z:0.68 }, WHEEL_HUB={ x:0, y:-0.31, z:0.95 }, PILOT={ x:0, y:-0.55, z:DECK };
  const PAINTER=(()=>{ const s=station(0.988); return { x:0, y:s.y-0.05, z:s.kz+s.dep*0.42 }; })(), STERN_EYE={ x:0, y:-L/2+0.02, z:T[0][3]+T[0][2]*0.35 };
  const TUBS=[{x:-0.48,y:-1.95,z:DECK},{x:0.48,y:-1.95,z:DECK},{x:0,y:1.30,z:DECK}];
  const NAV={ sideU:0.80, inset:0.08, rise:0.05, white:{ x:0, y:-1.02 }, ridgeZ:2.415, pole:0.22, poleHalf:0.018, foot:0.18 };
  const navLens=(kind,side)=>{ if(kind==='white') return [NAV.white.x,NAV.white.y,NAV.ridgeZ+NAV.pole+NAV.foot]; const s=station(NAV.sideU); return [side*(s.ws-NAV.inset),s.y,s.kz+s.dep+NAV.rise]; };
  const BOW_CLEAT=[0,3.10,station(0.94).kz+station(0.94).dep+0.033], QUARTER=(()=>{ const s=station(0.11); return [s.ws-TH*1.5,s.y,s.kz+s.dep+0.035]; })();
  const SEAT_Y=-0.76, BENCH_Y=-3.10, COOL={ y:0.82, hx:0.32, hy:0.18, h:0.42 };

  const pen=penOf(), F=pen.F, WF=[], LAMPS=[], seam=seamOf(pen);
  (function build(){
    // ---- her side: bottom paint to a level line, white topsides with a strake line, the cove line, the painted sheer ----
    const lv=(u)=>clamp01((0.15-fair(u).kz)/fair(u).dep), hT=0.7;
    for(const side of [-1,1]) for(let i=0;i<NSEG;i++){ const u0=i/NSEG, u1=(i+1)/NSEG, out=[side,0.1,-0.1], q=(f0,f1,o0,o1,m,b,db)=>pen.face([skin(side,u0,f0,o0),skin(side,u1,f0,o0),skin(side,u1,f1,o1),skin(side,u0,f1,o1)],m,b,db||0,out);
      pen.at('hull','shell'); q(0,0.79,0,0,'paint',hT);
      if(lv(u0)+lv(u1)>0.01) pen.face([skin(side,u0,0,0.003),skin(side,u1,0,0.003),skin(side,u1,lv(u1),0.003),skin(side,u0,lv(u0),0.003)],'bottom',0.2,0.004,out);
      q(0.50,0.61,0.006,0.006,'paint',hT-0.98,0.006);
      q(0.79,0.86,0.002,0.002,'gold',0.3,0.004); pen.at('hull','trim'); q(0.86,1,0.002,0.002,'trim',0.3,0.004);
      { const a=(u,o,z)=>{ const p=skin(side,u,0.95,o); return [p[0],p[1],p[2]+z]; }; pen.face([a(u0,0.030,-0.028),a(u1,0.030,-0.028),a(u1,0.030,0.020),a(u0,0.030,0.020)],'moto',-1.2,0.012,out); }   // the rubbing strake
      pen.at('hull','shell'); pen.face([skin(-1,u0,0),skin(-1,u1,0),skin(1,u1,0),skin(1,u0,0)],'bottom',-1.0,0,[0,0,-1]);
      // inside: the painted liner, a stringer line along it
      pen.at('hull','lining'); const I=(u,z,o)=>[side*Math.max(0.01,inAt(u,z)-(o||0)),Math.max(fair(u).y,Y0+0.010),z], zt=(u)=>sheer(u)-0.02, inn=[-side,0,0.2];
      if(u1<=FORE_U+0.02){ const zm=(u)=>lerp(DECK,zt(u),0.52); pen.face([I(u0,DECK),I(u1,DECK),I(u1,zt(u1)),I(u0,zt(u0))],'liner',-0.9,0,inn); pen.face([I(u0,zm(u0)-0.016,0.006),I(u1,zm(u1)-0.016,0.006),I(u1,zm(u1)+0.016,0.006),I(u0,zm(u0)+0.016,0.006)],'liner',-2,0.006,inn); }
      // the rail
      pen.at('hull','trim'); const cp=(u,a)=>{ const p=skin(side,u,1); return [side*Math.max(0,Math.abs(p[0])+a),p[1],p[2]+0.012]; };
      pen.face([cp(u0,0.030),cp(u1,0.030),cp(u1,-0.075),cp(u0,-0.075)],'trim',0.7,0.02,[0,0,1]); }
    // ---- the sole: long boards, a margin board against the liner, darker under the awning ----
    pen.at('main_deck','floor'); const yF=station(FORE_U).y, N=18, ys=[]; for(let i=0;i<=N;i++) ys.push(lerp(Y0+0.010,yF,i/N));
    const strip=(ya,yb,ia,ib,mat,b,z,db)=>pen.face([[-ia,ya,z],[ia,ya,z],[ib,yb,z],[-ib,yb,z]],mat,b,db,[0,0,1]);
    for(let i=0;i<N;i++) strip(ys[i],ys[i+1],half(ys[i])+0.003,half(ys[i+1])+0.003,'sole',0,DECK,0);
    const SH=[-0.68,0.36,-1.18,0.62];                                                          // the awning's shade, thrown down the light
    { let y=SH[2]; while(y<SH[3]-1e-6){ const y1=Math.min(SH[3],y+0.3), m=(v)=>Math.max(SH[0],-half(v)+0.01); pen.face([[m(y),y,DECK+0.002],[SH[1],y,DECK+0.002],[SH[1],y1,DECK+0.002],[m(y1),y1,DECK+0.002]],'sole',-0.98,0.003,[0,0,1]); y=y1; } }
    for(let x=-0.90;x<=0.91;x+=0.18) for(let i=0;i<N;i++) if(Math.min(half(ys[i]),half(ys[i+1]))>Math.abs(x)+0.05) seam(x,ys[i],x,ys[i+1],DECK+0.003,0.034,'sole',-1.6,0.006);
    lidOf(pen,seam,-0.27,0.27,-2.18,-1.56,DECK,'sole',0.6,-2.4,'moto');
    // ---- the transom, its motor board and its inner panel; the stem ----
    pen.at('hull','shell'); const tp=(s,f)=>skin(s,0,f), sf=lv(0);
    for(const [f0,f1,m,b] of [[0,0.79,'paint',-0.1],[0.79,0.86,'gold',0],[0.86,1,'trim',-0.1]]) pen.face([tp(-1,f0),tp(1,f0),tp(1,f1),tp(-1,f1)],m,b,0.005,[0,-1,0]);
    pen.face([tp(-1,0),tp(1,0),tp(1,sf),tp(-1,sf)],'bottom',-0.3,0.008,[0,-1,0]);
    { const z=(f)=>fair(0).kz+fair(0).dep*f; for(const f of [0.56]) pen.face([[-tp(1,f)[0]+0.02,Y0-0.004,z(f)-0.014],[tp(1,f)[0]-0.02,Y0-0.004,z(f)-0.014],[tp(1,f)[0]-0.02,Y0-0.004,z(f)+0.016],[-tp(1,f)[0]+0.02,Y0-0.004,z(f)+0.016]],'paint',-1.1,0.008,[0,-1,0]); }
    pen.at('hull','lining'); { const y=Y0+0.010, z1=sheer(0)-0.02, a=inAt(0,DECK)-0.004, b=inAt(0,z1)-0.004; pen.face([[-a,y,DECK],[a,y,DECK],[b,y,z1],[-b,y,z1]],'liner',-0.8,0,[0,1,0]); }
    pen.at('hull','trim'); pen.span(-tp(1,1)[0]+0.01,tp(1,1)[0]-0.01,Y0-0.012,Y0+0.06,sheer(0),sheer(0)+0.014,'trim',0.6,0.022);
    pen.at('hull','fit'); { const zt=sheer(0); pen.span(-0.18,0.18,Y0-0.045,Y0,zt-0.38,zt+0.018,'wood',0.2,0.02); pen.span(-0.18,0.18,Y0+0.010,Y0+0.075,zt-0.02,zt+0.020,'wood',0.6,0.024); for(const x of [-0.12,0.12]) pen.block([x,Y0-0.05,zt-0.28],[0.02,0.01,0.02],'moto',-1.6,0.03); }
    pen.block([0,PAINTER.y+0.055,PAINTER.z],[0.034,0.022,0.030],'moto',-0.8,0.04);                              // the towing eye on her stem
    pen.block([STERN_EYE.x,Y0-0.018,STERN_EYE.z],[0.040,0.018,0.026],'moto',-0.6,0.03);
    // ---- the foredeck: planked, flush at the rail, its bulkhead with a locker door, the hatch to the anchor ----
    const fz=(u)=>sheer(u)-0.012, fw=(u)=>Math.max(0.02,fair(u).ws-0.075), FN=8, fu=(i)=>FORE_U+0.188*i/FN;
    pen.at('foredeck','floor'); for(let i=0;i<FN;i++){ const a=fu(i), b=fu(i+1); pen.face([[-fw(a),fair(a).y,fz(a)],[fw(a),fair(a).y,fz(a)],[fw(b),fair(b).y,fz(b)],[-fw(b),fair(b).y,fz(b)]],'wood',0.4,0,[0,0,1]);
      for(const x of [-0.54,-0.36,-0.18,0.18,0.36,0.54]) if(fw(b)>Math.abs(x)+0.04) seam(x,fair(a).y,x,fair(b).y,fz(a)+0.003,0.034,'wood',-1.0,0.006,fz(b)+0.003);
      }
    pen.at('foredeck','fit'); { const y0=yF+0.17, y1=yF+0.60, hx=0.24, u0=uY(y0), u1=uY(y1), z=(u)=>fz(u)+0.012; pen.face([[-hx,y0,z(u0)],[hx,y0,z(u0)],[hx,y1,z(u1)],[-hx,y1,z(u1)]],'wood',1.0,0.02,[0,0,1]);
      for(const [a,b,c,d] of [[-hx,y0,hx,y0],[hx,y0,hx,y1],[hx,y1,-hx,y1],[-hx,y1,-hx,y0]]) seam(a,b,c,d,z(uY(b))+0.003,0.034,'wood',-2.4,0.026,z(uY(d))+0.003); pen.block([0,y0+0.10,z(u0)+0.012],[0.05,0.024,0.012],'moto',-0.6,0.03); }
    pen.at('main_deck','wall'); { const y=yF, zt=fz(FORE_U), xt=fw(FORE_U), xb=half(y); pen.face([[-xb,y,DECK],[xb,y,DECK],[xt,y,zt],[-xt,y,zt]],'liner',-1.2,0,[0,-1,0]);
      const D=(x0,x1,z0,z1,b,db)=>pen.face([[x0,y-0.006,z0],[x1,y-0.006,z0],[x1,y-0.006,z1],[x0,y-0.006,z1]],'liner',b,db,[0,-1,0]); D(-0.21,0.21,DECK+0.07,zt-0.10,-2.6,0.01); D(-0.18,0.18,DECK+0.10,zt-0.13,-0.6,0.016);
      for(const z of [DECK+0.17,zt-0.20]) pen.block([-0.19,y-0.018,z],[0.030,0.012,0.022],'moto',-0.6,0.03); pen.block([0.14,y-0.018,(DECK+zt)/2],[0.020,0.012,0.028],'moto',0.2,0.03);
      pen.at('hull','trim'); pen.span(-xt,xt,y-0.012,y+0.055,zt-0.035,zt+0.012,'trim',0.6,0.02); }
    // cleats: one on the foredeck, one on each quarter
    const cleat=(x,y,z,ax)=>{ pen.block([x,y,z-0.018],ax?[0.022,0.045,0.022]:[0.045,0.022,0.022],'moto',-1.2,0.03); pen.block([x,y,z+0.012],ax?[0.022,0.100,0.014]:[0.100,0.022,0.014],'moto',0.4,0.035); };
    pen.at('foredeck','fit'); cleat(...BOW_CLEAT,1); pen.at('hull','fit'); for(const s of [-1,1]) cleat(s*QUARTER[0],QUARTER[1],QUARTER[2],1);
    // rod holders let into the rail, two a side
    for(const s of [-1,1]) for(const u of [0.17,0.25]){ const st=fair(u), x=s*(st.ws-TH*0.7), z=st.kz+st.dep; pen.block([x,st.y,z+0.018],[0.050,0.050,0.010],'moto',0.8,0.04); pen.block([x,st.y,z+0.030],[0.026,0.026,0.004],'moto',-3,0.05); }

    // ---- the console: a plain box on the boards, its corners square to the wheel ----
    pen.at('main_deck','fit');
    { const X0=0.34, XT=0.30, A0=-0.25, B0=0.55, BT=0.40, ZF=1.16, ZA=1.20, C=(x,y,z)=>[x,y,z], c='cons', k=(z)=>(z-DECK)/(ZA-DECK), xs=(z)=>lerp(X0,XT,k(z)), yb=(z)=>lerp(B0,BT,k(z)*1.05);
      pen.face([C(-X0,B0,DECK),C(X0,B0,DECK),C(XT,BT,ZF),C(-XT,BT,ZF)],c,0.2,0,[0,1,0.2]); pen.face([C(-X0,A0,DECK),C(X0,A0,DECK),C(XT,A0,ZA),C(-XT,A0,ZA)],c,0,0,[0,-1,0]);
      for(const s of [-1,1]){ pen.face([C(s*X0,A0,DECK),C(s*X0,B0,DECK),C(s*XT,BT,ZF),C(s*XT,A0,ZA)],c,0,0,[s,0,0]);
        const st=(z0,z1,m,b)=>pen.face([C(s*(xs(z0)+0.004),A0+0.004,z0),C(s*(xs(z0)+0.004),yb(z0)-0.004,z0),C(s*(xs(z1)+0.004),yb(z1)-0.004,z1),C(s*(xs(z1)+0.004),A0+0.004,z1)],m,b,0.012,[s,0,0]); st(0.84,0.91,'trim',0.2); st(DECK,DECK+0.05,c,-1.4); }
      pen.face([C(-xs(0.84),yb(0.84)+0.004,0.84),C(xs(0.84),yb(0.84)+0.004,0.84),C(xs(0.91),yb(0.91)+0.004,0.91),C(-xs(0.91),yb(0.91)+0.004,0.91)],'trim',0.2,0.012,[0,1,0.2]);
      pen.face([C(-XT,A0,ZA),C(XT,A0,ZA),C(XT,BT,ZF),C(-XT,BT,ZF)],c,0.6,0,[0,0,1]);
      // the dash: a dark panel let into the top, two round gauges and a row of switches
      pen.face([C(-0.25,A0+0.05,ZA+0.003),C(0.17,A0+0.05,ZA+0.003),C(0.17,0.14,ZA-0.012),C(-0.25,0.14,ZA-0.012)],'moto',-1.2,0.012,[0,0,1]);
      for(const x of [-0.17,0.0]) pen.ring([x,0.03,ZA+0.006],[1,0,0],[0,1,0],0,0.052,8,'glas',2.4,0.02,[0,0,1]); pen.face([C(-0.20,A0+0.08,ZA+0.006),C(0.10,A0+0.08,ZA+0.006),C(0.10,A0+0.115,ZA+0.006),C(-0.20,A0+0.115,ZA+0.006)],'moto',2.4,0.02,[0,0,1]);
      // the locker door in the after face, on two hinges, shut with a turn-button
      const D=(x0,x1,z0,z1,b,db)=>pen.face([C(x0,A0-0.006,z0),C(x1,A0-0.006,z0),C(x1,A0-0.006,z1),C(x0,A0-0.006,z1)],c,b,db,[0,-1,0]); D(-0.23,0.23,0.36,0.80,-2.0,0.012); D(-0.20,0.20,0.39,0.77,-0.1,0.018);
      for(const z of [0.46,0.70]) pen.block([-0.21,A0-0.016,z],[0.030,0.012,0.022],'moto',-0.4,0.03); pen.block([0.155,A0-0.016,0.58],[0.022,0.012,0.022],'moto',0.6,0.03);
      // the low screen in its frame, a grab rail across its head
      const G=(x,t)=>[x*lerp(0.27,0.225,t)/0.27,lerp(BT+0.005,0.26,t),lerp(ZF+0.005,1.44,t)]; pen.face([G(-0.27,0),G(0.27,0),G(0.27,1),G(-0.27,1)],'glas',0.9,0.012,[0,1,0.3]); pen.face([G(-0.27,0),G(0.27,0),G(0.27,1),G(-0.27,1)].map((p)=>[p[0],p[1]-0.02,p[2]]),'glas',0.9,0.012,[0,-1,-0.3]);
      for(const s of [-1,1]) pen.bar(G(s*0.27,0),G(s*0.27,1),0.017,'moto',0,0.02); pen.bar(G(-0.29,1.03),G(0.29,1.03),0.024,'moto',0.8,0.02);
      // the column the wheel hangs on, and the one lever on the starboard side
      pen.block([0,A0-0.028,0.90],[0.050,0.028,0.090],'moto',-0.6,0.01);
      pen.block([0.245,0.06,1.215],[0.052,0.095,0.045],'moto',-1.4,0.02); pen.bar([0.245,0.05,1.25],[0.245,-0.055,1.40],0.022,'moto',0.8,0.03); pen.block([0.245,-0.066,1.412],[0.034,0.030,0.030],'moto',-2,0.04);
      pen.bar([-X0-0.012,-0.12,0.99],[-X0-0.012,0.30,0.99],0.020,'moto',0.8,0.02); }
    // ---- the helm seat on its box (its back 0.10 m nearer the wheel than today, its front edge where it was), the cooler seat before the console, the bench across the stern ----
    const seat=(y,hx,hy,z0,z1,bx,back)=>{ pen.span(-bx,bx,y-hy+0.03,y+hy-0.03,z0,z1-0.05,'cons',-0.2,0); pen.span(-hx,hx,y-hy,y+hy,z1-0.05,z1,'wood',0.6,0); seam(-hx+0.02,y,hx-0.02,y,z1+0.003,0.030,'wood',-1.0,0.008); if(back){ for(const s of [-1,1]) pen.bar([s*(hx-0.07),y-hy+0.02,z1-0.02],[s*(hx-0.07),y-hy-0.02,z1+0.26],0.022,'moto',0,0); pen.span(-hx+0.01,hx-0.01,y-hy-0.045,y-hy+0.005,z1+0.10,z1+0.28,'wood',0.2,0.01); } };
    seat(SEAT_Y-0.05,0.30,0.135,DECK,0.68,0.24,true); seat(BENCH_Y,0.70,0.155,DECK,0.607,0.62,false);
    { const C=COOL, t=DECK+C.h; pen.span(-C.hx,C.hx,C.y-C.hy,C.y+C.hy,DECK,t-0.045,'canv',-0.2,0); pen.span(-C.hx-0.014,C.hx+0.014,C.y-C.hy-0.014,C.y+C.hy+0.014,t-0.045,t,'liner',0.4,0); for(const s of [-1,1]) pen.block([s*C.hx*0.55,C.y+C.hy+0.018,t-0.07],[0.026,0.010,0.028],'moto',0.6,0.02); for(const s of [-1,1]) pen.bar([s*(C.hx+0.018),C.y-0.08,t-0.13],[s*(C.hx+0.018),C.y+0.08,t-0.13],0.018,'moto',0.6,0.02); }
    // ---- the awning: four legs, two hoops, canvas with its seams and a short valance ----
    pen.at('rigging','fit');
    for(const s of [-1,1]) for(const [ya,yt] of [[-0.88,-0.94],[0.50,0.56]]){ pen.bar([s*0.44,ya,DECK],[s*0.385,yt,2.28],0.026,'moto',0.8,0); pen.block([s*0.44,ya,DECK+0.012],[0.055,0.055,0.012],'moto',-0.6,0.01); }
    pen.at('rigging','roof');
    { const Ya=-1.12, Yf=0.70, X=0.52, XM=0.29, ZE=2.26, ZM=2.365, ZR=2.415, ZS=ZE-0.045, c='canv', up=[0,0,1];
      for(const [xa,za,xb,zb,b] of [[-X,ZE,-XM,ZM,0.3],[-XM,ZM,0,ZR,0.5],[0,ZR,XM,ZM,0.3],[XM,ZM,X,ZE,0.1]]){ pen.face([[xa,Ya,za],[xb,Ya,zb],[xb,Yf,zb],[xa,Yf,za]],c,b,0,up); pen.face([[xa,Ya,za-0.02],[xb,Ya,zb-0.02],[xb,Yf,zb-0.02],[xa,Yf,za-0.02]],c,-1.4,0,[0,0,-1]);
        for(const y of [Ya+0.10,-0.52,0.10,Yf-0.10]) pen.face([[xa,y-0.017,za+0.003],[xb,y-0.017,zb+0.003],[xb,y+0.017,zb+0.003],[xa,y+0.017,za+0.003]],c,b-1,0.01,up); }
      for(const [y,n] of [[Ya,-1],[Yf,1]]) pen.face([[-X,y,ZS],[X,y,ZS],[X,y,ZE],[XM,y,ZM],[0,y,ZR],[-XM,y,ZM],[-X,y,ZE]],c,-0.5,0.004,[0,n,0]);
      for(const s of [-1,1]) pen.face([[s*X,Ya,ZS],[s*X,Yf,ZS],[s*X,Yf,ZE],[s*X,Ya,ZE]],c,-0.4,0.004,[s,0,0]); }
    // ---- her lamps ----
    pen.at('hull','fit'); for(const s of [-1,1]) sidelight(pen,LAMPS,s,navLens('side',s),sheer(NAV.sideU),'wood','moto','a dark hood on a wooden block screwed to the inside of the rail');
    pen.at('rigging','fit'); lantern(pen,LAMPS,navLens('white'),NAV.ridgeZ,'moto','moto','paint','a pole stepped in a plate on the ridge of the awning, over its after hoop');
  })();
  (function wear(){ const dirt=dirtOf(WF,(y)=>half(y)-0.03), mark=markOf(WF,skin,NSEG), z=DECK+0.004;
    dirt('dmuck',-0.90,-0.36,-2.45,-1.42,0.18,z,0,0.005); dirt('dmuck',0.36,0.90,-2.30,-1.45,0.18,z,0,0.005); dirt('dmuck',-0.36,0.18,1.02,1.75,0.18,z,0,0.005); dirt('dmuck',0.54,0.90,-0.65,0.20,0.18,z,0,0.005);
    for(const s of [-1,1]){ mark(s,'hscum',s<0?0.06:0.16,s<0?0.44:0.60,0,0.40,0.7,0.005,scumAt(0.52,0.94)); for(let k=0;k<3;k++){ mark(s,'scuff',s<0?0.30:0.36,s<0?0.46:0.50,0.60,0.79,0.7,0,rubAt(k)); mark(s,'scuff',s<0?0.62:0.70,s<0?0.76:0.84,0.34,0.53,0.7,0,rubAt(k)); } }
    mark(-1,'hscum',0.52,0.70,0,0.40,0.7,0.005,scumAt(0.52,0.94)); })();

  // ==== the hull layout: an open boat ====
  function faceList(state){ const w=state && state.wear!=null && state.wear!==false; return w ? F.concat(WF) : F.slice(); }
  const interiorFaces=()=>[], doorFaces=()=>[], partFaces=(id)=>id==='lamps'?F.filter((f)=>f.lamp):id==='awning'?F.filter((f)=>f.lv===LV.rigging):[], COCKPIT_Z=DECK;
  const fitCheck=(tol)=>({ tol:tol==null?0.01:tol, faces:0, outside:0, worst:0, note:'an open boat: no room faces to check' });
  const CUTAWAY={ ghost:{ deck:[], cockpit:['rigging'] }, gate:{ deck:[], cockpit:['rigging'] }, shows:{ deck:null, cockpit:null }, note:'gate lists are complete lift sets in the ghost’s vocabulary (whole levels). cockpit lifts the awning, its legs and the lantern on it; deck lifts nothing.' };
  const { render, renderCut }=layoutOf({ painter:P2, CUTAWAY, faceList, doorFaces, interiorFaces, matsFor:TABLES.matsFor });
  const lampRows=()=>LAMPS.map((l)=>({ id:l.id, kind:l.kind, pos:v3(l.pos), on:l.on }));
  function geometry(){ return { schema:'hidden-harbours/hull-geometry@1', rig:'consoleIsoRig.js', exportSymbol:'ConsoleIso', hull:HULL_ID, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL,
    levels:[{ id:'main_deck', deck:'sole', sole:COCKPIT_Z, ceil:null, kind:'open', soleZ:COCKPIT_Z, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'an open boat; the awning over the console is canvas, its valance '+q3(2.215-DECK)+' m over the sole' } }],
    cutaway:JSON.parse(JSON.stringify(CUTAWAY)), lamps:lampRows(),
    parts:[{ id:'wheel', group:'layer', mount:v3([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), note:'the wheel is its own layer in her cell (renderWheel, wheelFaces), on the console’s after face' },{ id:'motor', group:'layer', mount:v3([MOUNT.x,MOUNT.y,MOUNT.z]), note:'the outboard is another rig’s layer, clamped to the motor board' },{ id:'awning', group:'level', note:'the awning and its legs are the level rigging: cut key cockpit lifts them' }], states:{} }; }
  function walk(){ const R=WALK.radius, Z=COCKPIT_Z, on=(x,y)=>({ x:q3(x), y:q3(y), z:Z }), sh=sheer(0.5), ys=[-2.71,-2.4,-2.0,-1.5,-1.0,-0.5,0,0.5,1.0,1.4,1.72];
    const holes=[rect(-0.44-0.05-R,-1.10-R,0.44+0.05+R,-0.82+R),rect(-0.352-R,-0.25-R,0.352+R,1.014+R)].map((h)=>h); holes[0]=grow(-0.30,-0.99,0.30,-0.675); holes[1]=grow(-0.358,-0.25,0.358,0.55); holes.push(grow(-0.338,0.55,0.338,1.014));
    const legs=[]; for(const s of [-1,1]) for(const y of [-0.89,0.51]) legs.push(grow(s*0.44-0.026,y-0.03,s*0.44+0.026,y+0.03));
    const all=holes.concat(legs), sole={ id:'cockpit', cut:'cockpit', z:Z, poly:solePoly(half,ys), holes:all, note:'the sole from the stern bench to the foredeck, one floor all round the console. The boots’ centre point is held 0.15 m inside the liner; the shoulders pass over the rail, '+q3(sh-Z)+' m up. Beside the console and its awning legs a man goes through with little to spare.' };
    const helmX={ id:'helm_stand', of:'area', z:Z, reason:'the standing room at the wheel, '+q3(-0.25-(-0.675))+' m between the seat and the console: narrower than the walker’s 0.46 m. The helm is taken from beside the seat (interact helm); the pilot stands here (anchors.pilot).' };
    return { schema:'hidden-harbours/hull-walk@1', rig:'consoleIsoRig.js', exportSymbol:'ConsoleIso', hull:HULL_ID, label:'Console skiff', kind:'open', units:'metres', frame:FRAME, loa_m:L, beam_m:2.3, draught_m:DWL, DWL, cockpitZ:Z,
      cell:{ W, H, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:ORDER.slice() }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:R, stepTol:WALK.stepTol, rule:RULE, spawn:Object.assign(on(0,-1.75),{ area:'cockpit' }), areas:[sole] }, house:null,
      anchors:{ helm:xyz([PILOT.x,PILOT.y,PILOT.z]), helmSeat:xyz([HELM.x,HELM.y,HELM.z]), wheel:xyz([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), pilot:xyz([PILOT.x,PILOT.y,PILOT.z]), seats:[Object.assign({ id:'helm_seat' },xyz([0,SEAT_Y,0.68])),Object.assign({ id:'cooler_seat' },xyz([0,COOL.y,DECK+COOL.h])),Object.assign({ id:'stern_bench' },xyz([0,BENCH_Y,0.607]))],
        tubs:TUBS.map((t)=>xyz([t.x,t.y,t.z])), painter:xyz([PAINTER.x,PAINTER.y,PAINTER.z]), sternEye:xyz([STERN_EYE.x,STERN_EYE.y,STERN_EYE.z]), driveMounts:[xyz([MOUNT.x,MOUNT.y,MOUNT.z])], nav:{ port:xyz(navLens('side',-1)), star:xyz(navLens('side',1)), mast:xyz(navLens('white')) } },
      interact:[{ id:'helm', action:'enter_helm', label:'Helm', prompt:'Take the wheel', at:xyz([WHEEL_HUB.x,WHEEL_HUB.y,WHEEL_HUB.z]), reach:on(0,-1.36), area:'cockpit', seat:xyz([HELM.x,HELM.y,HELM.z]), stand:xyz([PILOT.x,PILOT.y,PILOT.z]) },
        { id:'console_locker', action:'open_locker', label:'Locker', prompt:'Open the locker', at:xyz([0,-0.26,0.58]), reach:on(0,-1.36), area:'cockpit', note:'the hinged door in the console’s after face' },
        { id:'seat_cooler', action:'enter_ride', label:'Cooler seat', prompt:'Ride', at:xyz([0,COOL.y,DECK+COOL.h]), reach:on(0,1.28), area:'cockpit', waitsOn:['sit'] },
        { id:'seat_stern_bench', action:'enter_ride', label:'Stern bench', prompt:'Ride', at:xyz([0,BENCH_Y,0.607]), reach:on(0,-2.69), area:'cockpit', waitsOn:['sit'] },
        { id:'bow_line', action:'work_line', label:'Bow line', prompt:'Take the bow line', at:xyz(BOW_CLEAT), reach:on(0,1.70), area:'cockpit' }],
      cleats:[{ id:'bow_1', type:'cleat', pos:v3(BOW_CLEAT), note:'on the foredeck, centreline' },{ id:'quarter_port', type:'cleat', pos:v3([-QUARTER[0],QUARTER[1],QUARTER[2]]) },{ id:'quarter_star', type:'cleat', pos:v3(QUARTER) }], washboards:[],
      _excluded:[helmX,{ id:'foredeck', of:'area', z:q3(sheer(FORE_U)-0.012), reason:'the foredeck, '+q3(sheer(FORE_U)-0.012-Z)+' m over the sole, over the walker’s step: mooring is a cast line and nobody stands at the bow cleat, as today.' },
        { id:'gunwales', of:'area', z:q3(sh), reason:'the rail, '+q3(sh-Z)+' m over the sole and '+q3(sh-DWL)+' m over the water: stepped over to board, not walked. She has no ladder (ladderOn).', waitsOn:['ladderOn'] },
        { id:'motor_well', of:'area', z:Z, reason:'behind the stern bench: 0.2 m, for the outboard’s cables and tank.' },
        { id:'helm_seat', of:'seat', at:xyz([0,SEAT_Y,0.68]), reason:'the seat at the wheel.' },{ id:'cooler_seat', of:'seat', at:xyz([0,COOL.y,DECK+COOL.h]), reason:'the cooler before the console: a seat, not a step.', waitsOn:['sit'] },{ id:'stern_bench', of:'seat', at:xyz([0,BENCH_Y,0.607]), reason:'the bench across the stern.', waitsOn:['sit'] },
        { id:'washboards', of:'washboards', reason:'an open boat: no side deck.' }],
      rock:Object.assign({},ROCK), qa:{ fitCheck:fitCheck() } }; }

  // ---- the wheel: its own layer in her cell, as today ----
  const WHEEL_GEO = { rad:0.175, rimIn:0.146, rake:-12, knobs:8, spokes:8, seg:14, hubR:0.052 };
  const WHEEL_LOCK = 1.5;                                        // turns each way, matching wheelRig
  function wheelFaces(deg){
    const G=WHEEL_GEO, r=G.rake*DEG, out=[];
    const P0=[WHEEL_HUB.x, WHEEL_HUB.y, WHEEL_HUB.z];
    const n=[0,-Math.cos(r),Math.sin(r)];                        // axis: aft and a touch up
    const e1=[1,0,0], e2=[0,Math.sin(r),Math.cos(r)];            // in-plane basis
    const at=(rho,th,off)=>[ P0[0]+rho*(Math.cos(th)*e1[0]+Math.sin(th)*e2[0])+n[0]*off,
                             P0[1]+rho*(Math.cos(th)*e1[1]+Math.sin(th)*e2[1])+n[1]*off,
                             P0[2]+rho*(Math.cos(th)*e1[2]+Math.sin(th)*e2[2])+n[2]*off ];
    const push=(v,mat,b,db)=>out.push({v,mat,b:b||0,db:db==null?0.30:db,tag:1});
    const th0=(deg||0)*DEG + Math.PI/2;   // 0 deg = king spoke straight up
    // rim: front annulus + outer edge, segment by segment
    for(let k=0;k<G.seg;k++){
      const a0=th0+2*Math.PI*k/G.seg, a1=th0+2*Math.PI*(k+1)/G.seg;
      push([at(G.rimIn,a0,0.016),at(G.rad,a0,0.016),at(G.rad,a1,0.016),at(G.rimIn,a1,0.016)],'blk',0.55);
      push([at(G.rad,a0,0.016),at(G.rad,a0,-0.012),at(G.rad,a1,-0.012),at(G.rad,a1,0.016)],'blk',-0.35);
    }
    // spokes, king spoke in cove gold so the angle reads at 11 px
    for(let k=0;k<G.spokes;k++){
      const a=th0+2*Math.PI*k/G.spokes, w=0.019;
      const ta=a+Math.PI/2, wx=w*(Math.cos(ta)*e1[0]+Math.sin(ta)*e2[0]),
            wy=w*(Math.cos(ta)*e1[1]+Math.sin(ta)*e2[1]), wz=w*(Math.cos(ta)*e1[2]+Math.sin(ta)*e2[2]);
      const A=at(G.hubR*0.8,a,0.012), B=at(G.rimIn+0.004,a,0.012);
      const off=(p,s)=>[p[0]+wx*s,p[1]+wy*s,p[2]+wz*s];
      push([off(A,1),off(B,1),off(B,-1),off(A,-1)], k===0?'gold':'moto', k===0?0.7:0.45);
      // turned knob on the rim
      const K=at(G.rad+0.030,a,0.006), kw=0.024;
      push([off(K,1),[K[0]+n[0]*0.026+wx,K[1]+n[1]*0.026+wy,K[2]+n[2]*0.026+wz],
            [K[0]+n[0]*0.026-wx,K[1]+n[1]*0.026-wy,K[2]+n[2]*0.026-wz],off(K,-1)], k===0?'gold':'blk', 0.1);
      void kw;
    }
    // hub boss
    for(let k=0;k<8;k++){
      const a0=th0+2*Math.PI*k/8, a1=th0+2*Math.PI*(k+1)/8;
      push([P0,at(G.hubR,a0,0.020),at(G.hubR,a1,0.020),P0],'moto',0.8);
    }
    return out;
  }
  function wheelDeg(o){
    o=o||{};
    if(o.deg!=null) return o.deg;
    const turns=o.turns==null?WHEEL_LOCK:o.turns;
    return Math.max(-1,Math.min(1,o.steer||0))*turns*360;
  }
  function renderWheel(dir,opts){ const o=Object.assign({},normOpts(opts),{ dir }); return layerOf(P2,W,H,faceList(o),wheelFaces(wheelDeg(o)),o,TABLES.matsFor(o)); }
  const at3=(P)=>(dir,o)=>P2.at([P.x,P.y,P.z],dir,o), tubMounts=(dir,o)=>TUBS.map((m)=>P2.at([m.x,m.y,m.z],dir,o));
  const navMounts=(dir,o)=>({ port:P2.at(navLens('side',-1),dir,o), star:P2.at(navLens('side',1),dir,o), mast:P2.at(navLens('white'),dir,o) });
  const BOAT={ W, H, PX, DIRS:8, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, KEYLINE_DEFAULT, order:ORDER.slice(), GAIN, BIAS, LN, BAYER, PAINT, TRIM, GOLD, CANV, GLAS, WOOD, IRON, MOTO, KEY,
    id:HULL_ID, label:'Console skiff', kind:'open', hullIds:[HULL_ID], defaultHull:HULL_ID, LV, RO, GHOST_ROLES, render, renderCut, faceList, partFaces, interiorFaces, doorFaces, geometry, walk, fitCheck, matsFor:TABLES.matsFor, WEAR:TABLES.WEAR, wearFaces:()=>WF.slice(), wearMats:(id,wear)=>TABLES.matsFor({ scheme:id, wear:wear||{} }), LAMPS:lampRows(),
    DWL, cockpitZ:COCKPIT_Z, loa:L, beam:2.3, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV }, ROCK, rock:rockMotion, motorMount:at3(MOUNT), MOUNT, helmSeat:at3(HELM), HELM, wheelHub:at3(WHEEL_HUB), WHEEL_HUB, painter:at3(PAINTER), PAINTER, sternEye:at3(STERN_EYE), STERN_EYE,
    renderWheel, wheelFaces, WHEEL_GEO, WHEEL_LOCK, TUBS, tubMounts, PILOT, pilotStand:at3(PILOT), NAV, navMounts, SCHEMES, schemeIds:Object.keys(SCHEMES), defaultScheme:DEFAULT_SCHEME, palette, rampFrom, chipWall, C_CAP };
  BOAT.byId=(id)=>id===HULL_ID?BOAT:null; root.ConsoleIso=BOAT;
})(typeof globalThis!=='undefined'?globalThis:window);
