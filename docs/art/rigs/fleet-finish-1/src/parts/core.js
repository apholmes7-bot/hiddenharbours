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

  //@@WEAR@@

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
