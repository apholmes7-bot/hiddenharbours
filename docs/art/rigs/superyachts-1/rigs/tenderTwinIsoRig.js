/* TENDER, TWIN-HULLED FAST BOAT, 7.0 M: the 58 m yacht's own. Two slim hulls with upright cut bows and a dark tunnel between them, faceted sides with a
   black stripe let in, a flat deck from bow to bow, blue lounges fore and aft, the wheel amidships under a small flat dark roof on two raked struts.
   For the garage the struts swing down and the roof lies flat over the wheel.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y bow, +z up; origin amidships at the keels' bottom, on the centreline between the hulls. */
(function (root) {
  'use strict';
  const L=7.0, UL=7.0, BEAM=2.70, DWL=0.42, ZT=1.17, PX=32, W=312, H=272, cx=156, cy=156;
  // the outer side of either hull: [u, at the bottom, at the water, at the edge of the fold, at ZT, keel z]
  const TAB=[[0,0.90,1.14,1.24,1.21,0.10],[0.13,0.90,1.21,1.34,1.27,0.04],[0.30,0.90,1.22,1.35,1.28,0.01],[0.50,0.90,1.22,1.35,1.28,0],[0.66,0.90,1.20,1.35,1.28,0.01],[0.80,0.91,1.10,1.26,1.20,0.04],[0.92,0.92,0.99,1.10,1.05,0.09],[1,0.90,0.925,0.965,0.945,0.16]];
  const KNUCK=[[0,0.64],[0.17,0.665],[0.87,0.785],[1,0.80]];
  const HULL={ stem:(z)=>z>0.495?-0.20*(z-0.495):-0.6*(0.495-z), stemFrom:0.78, stern:(z)=>Math.max(0,0.25*(z-0.495)), b:0.35, p0:1, p1:1, rows:[], hdb:0.15 };
  const SHEER=(y)=>_sheer(y), sheerTab=[[-3.5,0.62],[-2.76,0.62],[-2.40,1.02],[0,1.08],[1.9,1.14],[3.10,1.10],[3.5,0.96]];
  const PALE=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], BONE=['#645f54','#837d6f','#a29b8b','#bdb6a5','#d5cfbf','#e8e3d5','#f5f2e8'], TEAKS=['#4f3a22','#6d5230','#8b6b42','#a88657','#c0a072','#d2b68c','#e3cda8'];
  const INK=['#0e1114','#171b21','#232a32','#333c46','#4a555f'], STONE=['#8e877a','#a29b8b','#b5ad9c','#c6beac','#d5cfbf'];                       // the stripe in her side: black, but stone on a dark hull, where black is lost
  const WEARS={
    'storm-white':{ name:'Storm and White', hull:'#7d8a93', boot:'#2f8f92', line:PALE, shell:PALE, accent:'#2b3a46', crown:PALE, teak:TEAKS, cush:'#dcd9cf', cush2:'#4f7f98', padg:'#54626c', wool:'#b5492f', oil:'#d9a13a', note:'her mother’s own colours: storm grey, white, blue seats' },
    'graphite-amber':{ name:'Graphite and Amber', hull:'#343b42', boot:'#d08b32', line:BONE, shell:BONE, accent:'#d08b32', crown:BONE, teak:TEAKS, cush:'#dad3c4', cush2:'#c0843c', padg:'#4c5257', wool:'#4a6f80', oil:'#5c8a86', band:STONE, note:'graphite with an amber line and amber seats' },
    'ice-navy':{ name:'Ice and Navy', hull:'#c9d6dc', boot:'#20385a', line:PALE, shell:PALE, accent:'#20385a', crown:PALE, teak:TEAKS, cush:'#dfe0da', cush2:'#2f527c', padg:'#4a5c6e', wool:'#b5492f', oil:'#d9a13a', note:'ice blue with navy line and seats' },
    'sand-ink':{ name:'Sand and Ink', hull:'#b9a88c', boot:'#2a3440', line:BONE, shell:BONE, accent:'#2a3440', crown:BONE, teak:TEAKS, cush:'#e2dccd', cush2:'#3d4c5c', padg:'#555a5c', wool:'#a8452f', oil:'#d9a13a', note:'sand and bone with ink line and seats' },
    'moss-bone':{ name:'Moss and Bone', hull:'#5c6b52', boot:'#8a5a34', line:BONE, shell:BONE, accent:'#8a5a34', crown:BONE, teak:TEAKS, cush:'#ded6c4', cush2:'#8a5a34', padg:'#525a50', wool:'#4f7a8c', oil:'#d9a13a', note:'moss and bone with leather seats' },
  };
  const EXTRA_MATS={ band:INK, wool:'#b5492f', oil:'#d9a13a' }, ROCK_={ frames:8, rollA:2.0, pitchA:1.4, heaveA:1.4, period:2.4 };
  const META={ rig:'tenderTwinIsoRig', sym:'TenderTwinIso', hull:'tender_twin_70', label:'Twin-hulled fast boat, 7.0 m', kind:'open', sole:0.49, spawn:[0.80,-2.12,0.49], helm:{ x:0.26, y:0.12, z:1.00 }, rock:ROCK_,
    spec:{ loa:7.0, beam:2.70, draught:0.42, heightRaised:2.80, heightStowed:1.55, seats:11, belongsTo:'superyacht_58' },
    cuts:[['cockpit','the way in, right aft, and the bathing steps',[]],['deck','the bow deck',[]],['cabin','the lounges and the wheel: the roof lifts off',['top']]],
    craft:{ stow:{ roof:1 }, height:{ up:2.80, stowed:1.55 }, floatsAt:0.42 } };
  // >>>> boat core
  // ==== YARD CORE, part 1: numbers, solids, plans. The same text in every rig of this kit (checks/build.mjs copies it in) ====
  const DEG=Math.PI/180, DEFAULT_ELEV=40, GAIN=3.0, BIAS=2.7;
  const LN=(()=>{ const v=[-0.42,0.72,0.52], m=Math.hypot(...v); return v.map(c=>c/m); })();
  const BAYER=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]].map(r=>r.map(v=>(v+0.5)/16));   // carried for the readers: every paint here is flat
  const lerp=(a,b,t)=>a+(b-a)*t, clamp01=(v)=>v<0?0:v>1?1:v, sm=(a,b,x)=>{ const t=clamp01((x-a)/(b-a)); return t*t*(3-2*t); };
  const q3=(v)=>{ const r=Math.round(v*1000)/1000; return r===0?0:r; };
  // levels 0..7 are the fleet's own numbers; a yacht has more floors than any ship so far, so 8..10 are new: one level a floor
  const LV={ hull:0, main_deck:1, house:2, bridge:3, below:4, rigging:5, foredeck:6, top:7, upper:8, sun:9, crown:10 };
  const RO={ shell:0, wall:1, roof:2, lining:3, part:4, floor:5, fit:6, tall:7, trim:8, rig:9 };
  const GHOST_ROLES=['shell','wall','roof','lining','part','tall','trim'];

  // ---- vectors and solids. fc(out, corners, paint, tone, depth push, the way it must face) ------------------
  const vs=(a,b)=>[a[0]-b[0],a[1]-b[1],a[2]-b[2]], va=(a,b)=>[a[0]+b[0],a[1]+b[1],a[2]+b[2]], vm=(a,s)=>[a[0]*s,a[1]*s,a[2]*s];
  const vn=(a)=>{ const m=Math.hypot(a[0],a[1],a[2])||1; return [a[0]/m,a[1]/m,a[2]/m]; };
  const vx=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
  function nrm(v){ let x=0,y=0,z=0; for(let i=0;i<v.length;i++){ const a=v[i], b=v[(i+1)%v.length]; x+=(a[1]-b[1])*(a[2]+b[2]); y+=(a[2]-b[2])*(a[0]+b[0]); z+=(a[0]-b[0])*(a[1]+b[1]); } return [x,y,z]; }
  function tidyV(v){ const o=[]; for(const p of v){ const q=o[o.length-1]; if(!q||Math.hypot(p[0]-q[0],p[1]-q[1],p[2]-q[2])>1e-5) o.push(p); } while(o.length>1&&Math.hypot(...vs(o[0],o[o.length-1]))<=1e-5) o.pop(); return o; }
  function fc(out,v,mat,b,db,want){ v=tidyV(v); if(v.length<3) return out; const n=nrm(v); if(Math.hypot(...n)<1e-9) return out; if(want&&n[0]*want[0]+n[1]*want[1]+n[2]*want[2]<0) v=v.slice().reverse(); out.push({ v, mat, b:b||0, db:db||0 }); return out; }
  const pX=(o,s,x,y0,y1,z0,z1,m,b,db)=>fc(o,[[x,y0,z0],[x,y1,z0],[x,y1,z1],[x,y0,z1]],m,b,db,[s,0,0]);
  const pY=(o,s,y,x0,x1,z0,z1,m,b,db)=>fc(o,[[x0,y,z0],[x1,y,z0],[x1,y,z1],[x0,y,z1]],m,b,db,[0,s,0]);
  const pZ=(o,s,z,x0,x1,y0,y1,m,b,db)=>fc(o,[[x0,y0,z],[x1,y0,z],[x1,y1,z],[x0,y1,z]],m,b,db,[0,0,s]);
  // a block: no underside unless bot. bt / bs: the top's and the sides' tone; mt: another paint on top
  function box(x0,x1,y0,y1,z0,z1,m,o){ o=o||{}; const s=o.bs||0, t=o.bt==null?s:o.bt, d=o.db||0, f=[];
    pZ(f,1,z1,x0,x1,y0,y1,o.mt||m,t,d); if(o.bot) pZ(f,-1,z0,x0,x1,y0,y1,m,s,d);
    pX(f,-1,x0,y0,y1,z0,z1,m,s,d); pX(f,1,x1,y0,y1,z0,z1,m,s,d); pY(f,-1,y0,x0,x1,z0,z1,m,s,d); pY(f,1,y1,x0,x1,z0,z1,m,s,d); return f; }
  // a block with its upright corners cut by c
  function cbox(x0,x1,y0,y1,z0,z1,c,m,o){ o=o||{}; const s=o.bs||0, t=o.bt==null?s:o.bt, P=rrect(x0,x1,y0,y1,Math.min(c,(x1-x0)/2-0.001,(y1-y0)/2-0.001)), f=[]; fc(f,P.map(p=>[p[0],p[1],z1]),o.mt||m,t,o.db,[0,0,1]); if(o.bot) fc(f,P.map(p=>[p[0],p[1],z0]),m,s,o.db,[0,0,-1]);
    for(let i=0;i<P.length;i++){ const a=P[i], b=P[(i+1)%P.length]; fc(f,[[...a,z0],[...b,z0],[...b,z1],[...a,z1]],m,s,o.db,[b[1]-a[1],a[0]-b[0],0]); } return f; }
  function frame(A,B){ const ax=vn(vs(B,A)), up=Math.abs(ax[2])>0.9?[0,1,0]:[0,0,1], r=vn(vx(ax,up)); return { ax, r, u:vx(r,ax) }; }
  function beam(A,B,w,h,m,b,o){ o=o||{}; const K=frame(A,B), w2=o.w2==null?w:o.w2, h2=o.h2==null?h:o.h2, f=[];
    const ring=(P,a,c)=>[[-1,-1],[1,-1],[1,1],[-1,1]].map(([i,j])=>va(va(P,vm(K.r,i*a/2)),vm(K.u,j*c/2)));
    const p=ring(A,w,h), q=ring(B,w2,h2), nn=[vm(K.u,-1),K.r,K.u,vm(K.r,-1)];
    for(let k=0;k<4;k++){ const j=(k+1)%4; fc(f,[p[k],p[j],q[j],q[k]],m,b,o.db,nn[k]); }
    if(o.caps!==0){ fc(f,p,m,b,o.db,vm(K.ax,-1)); fc(f,q,m,b,o.db,K.ax); } return f; }
  function cyl(A,B,r0,r1,n,m,b,o){ o=o||{}; const R=Math.max(r0,r1); n=R<0.13?Math.min(n,5):R<0.30?Math.min(n,8):n; const K=frame(A,B), f=[], d=(a)=>va(vm(K.r,Math.cos(a)),vm(K.u,Math.sin(a))), p=[], q=[];
    for(let k=0;k<n;k++){ const e=d(2*Math.PI*(k+0.5)/n); p.push(va(A,vm(e,r0))); q.push(va(B,vm(e,r1))); }
    for(let k=0;k<n;k++){ const j=(k+1)%n; fc(f,[p[k],p[j],q[j],q[k]],m,b,o.db,d(2*Math.PI*(k+1)/n)); }
    const c=o.caps==null?1:o.caps; if(c&&r1>0.001) fc(f,q,o.mc||m,o.bc==null?b:o.bc,o.db,K.ax); if(c>1) fc(f,p,o.mc||m,o.bc==null?b:o.bc,o.db,vm(K.ax,-1)); return f; }
  // a ball or an egg: r across, h tall from z
  function ball(c,r,h,m,b,o){ o=o||{}; const f=[], N=o.n||8, R=o.rows||4, z0=o.half?0.5:0; for(let i=0;i<R;i++) for(let k=0;k<N;k++){ const P=(i_,k_)=>{ const t=lerp(z0,1,i_/R)*Math.PI, a=2*Math.PI*k_/N; return [c[0]+Math.sin(t)*Math.cos(a)*r,c[1]+Math.sin(t)*Math.sin(a)*r,c[2]+(0.5-Math.cos(t)*0.5)*h]; }; const v=[P(i,k),P(i,k+1),P(i+1,k+1),P(i+1,k)], q=[0,1,2].map(j=>(v[0][j]+v[2][j])/2); fc(f,v,m,b,o.db,[q[0]-c[0],q[1]-c[1],q[2]-c[2]-h/2]); } return f; }
  // a thin bar is three-sided with a flat top; a thick one square
  const tube=(A,B,r,m,b,db)=>{ if(r>0.065) return beam(A,B,r*2,r*2,m,b,{caps:0,db}); const K=frame(A,B), f=[], d=[Math.PI/2+1.047,Math.PI/2-1.047,-Math.PI/2].map(a=>va(vm(K.r,Math.cos(a)*r*1.3),vm(K.u,Math.sin(a)*r*1.3))); for(let k=0;k<3;k++){ const j=(k+1)%3; fc(f,[va(A,d[k]),va(A,d[j]),va(B,d[j]),va(B,d[k])],m,b,db||0,va(d[k],d[j])); } return f; };
  const ngon=(n,r,map)=>{ const p=[]; for(let k=0;k<n;k++){ const a=2*Math.PI*(k+0.5)/n; p.push(map(r*Math.cos(a),r*Math.sin(a))); } return p; };
  const rrect=(a,b,c,d,k)=>[[a+k,c],[b-k,c],[b,c+k],[b,d-k],[b-k,d],[a+k,d],[a,d-k],[a,c+k]];
  const moved=(fs,fn)=>fs.map(f=>Object.assign({},f,{ v:f.v.map(fn) }));
  const turnZ=(c,a)=>{ const C=Math.cos(a), S=Math.sin(a); return (p)=>[c[0]+(p[0]-c[0])*C-(p[1]-c[1])*S,c[1]+(p[0]-c[0])*S+(p[1]-c[1])*C,p[2]]; };
  const turnY=(cx_,cz,a)=>{ const C=Math.cos(a), S=Math.sin(a); return (p)=>[cx_+(p[0]-cx_)*C-(p[2]-cz)*S,p[1],cz+(p[0]-cx_)*S+(p[2]-cz)*C]; };   // about a bar that runs fore and aft
  const turnX=(cy_,cz,a)=>{ const C=Math.cos(a), S=Math.sin(a); return (p)=>[p[0],cy_+(p[1]-cy_)*C-(p[2]-cz)*S,cz+(p[1]-cy_)*S+(p[2]-cz)*C]; };   // about a bar that runs across

  // ---- the outside list, stamped with level and role as it is built -------------------------------------------
  const F=[]; let cLV='hull', cRO='shell';
  const at=(lv,ro)=>{ if(!(lv in LV)||!(ro in RO)) throw new Error('tag '+lv+'/'+ro); cLV=lv; cRO=ro; };
  const stamp=(fs,lv,ro,it,tag)=>{ for(const f of fs){ f.lv=LV[lv]; f.ro=RO[ro]; f.it=!!it; if(tag) f.tag=tag; } return fs; };
  const add=(fs)=>{ stamp(fs,cLV,cRO,false); for(const f of fs) F.push(f); return fs; };
  // the parts that move: build(t) at t 0 (rest) .. 1; each has its own tag number and its own state key
  const PARTS=[]; let _tag=1;
  function part(o){ o.tag=++_tag; o.state=o.state||o.id; const raw=o.build; o.build=(t)=>stamp(raw(t),o.lv||'hull',o.ro||'part',false,o.tag); PARTS.push(o); return o; }

  // ---- plans: half an outline, from the after end on the centreline round the starboard side to the fore end -----
  // a corner is drawn on a unit square: [across, along], from the centreline [0,0] to the side [1,1]
  const arc=(n,p)=>Array.from({ length:n+1 },(_,k)=>{ const a=k/n*Math.PI/2; return [Math.pow(Math.sin(a),2/p),1-Math.pow(Math.cos(a),2/p)]; }).map((q,k)=>k===0?[0,0]:k===n?[1,1]:q);
  const flatArc=(f,n,p)=>[[0,0]].concat(arc(n,p).map(([x,y])=>[f+(1-f)*x,y]));                 // a flat middle f wide, then a round corner
  // o: y0,y1 the ends; w or w0..w1 the half breadth aft..fore; ra, rf how long the after and the fore corner are; A, B their shapes; mid: more [y, w] between
  function plan(o){ const A=o.A||arc(6,2.4), B=o.B||arc(8,2.2), w0=o.w0==null?o.w:o.w0, w1=o.w1==null?o.w:o.w1, H=A.map(([x,y])=>[x*w0,o.y0+y*o.ra]);
    for(const m of o.mid||[]) H.push(m.length===2?[m[1],m[0]]:m); for(const [x,y] of B.slice().reverse()) H.push([x*w1,o.y1-y*o.rf]); return H; }
  const halfNormals=(H)=>H.map((p,i)=>{ if(i===0) return [0,-1]; if(i===H.length-1) return [0,1]; const a=H[i-1], b=H[i+1], e=(u,v)=>{ const x=v[1]-u[1], y=u[0]-v[0], m=Math.hypot(x,y)||1; return [x/m,y/m]; }, n1=e(a,p), n2=e(p,b); let x=n1[0]+n2[0], y=n1[1]+n2[1]; const m=Math.hypot(x,y)||1; x/=m; y/=m; const k=1/Math.max(0.5,x*n1[0]+y*n1[1]); return [x*k,y*k]; });
  const offs=(H,d)=>{ const N=halfNormals(H); return H.map((p,i)=>{ const k=typeof d==='function'?d(p[1],i):d; return [Math.max(0,p[0]+N[i][0]*k),p[1]+N[i][1]*k]; }); };
  const ringOf=(H,z)=>{ const Z=(p,i)=>typeof z==='function'?z(p[1],i,p[0]):z, n=H.length, r=H.map((p,i)=>[p[0],p[1],Z(p,i)]); for(let i=n-2;i>0;i--) r.push([-H[i][0],H[i][1],Z(H[i],i)]); return r; };
  // skins between rings of one count; rings listed up the outside, over the top and down the inside face the right way by themselves
  function loft(rings,mats,o){ o=o||{}; const f=[], n=rings[0].length, m2=n/2; for(let k=0;k+1<rings.length;k++){ const M=mats[Math.min(k,mats.length-1)]; if(!M) continue; for(let i=0;i<n;i++){ const j=(i+1)%n, hi=i<m2?i:n-1-i; if(o.skip&&o.skip(hi,k,i)) continue; const a=rings[k][i], b=rings[k][j], c=rings[k+1][j], d=rings[k+1][i];
      const mm=typeof M==='function'?M(hi,(a[1]+b[1])/2,i<m2?1:-1):M; if(mm) fc(f,[a,b,c,d],mm[0],mm[1],mm[2]); } } return f; }
  const hwOf=(H)=>{ const S=H.map(p=>[p[1],p[0]]); return (y)=>{ let w=0; for(let i=0;i+1<S.length;i++){ const [a,p]=S[i], [b,q]=S[i+1], lo=Math.min(a,b), hi=Math.max(a,b); if(y<lo-1e-9||y>hi+1e-9) continue; w=Math.max(w,hi-lo<1e-9?Math.max(p,q):lerp(p,q,(y-a)/(b-a))); } return w; }; };
  const planOf=(fn,y0,y1,n)=>{ const H=[[0,y0]]; for(let i=0;i<=n;i++){ const y=lerp(y0,y1,i/n); H.push([fn(y),y]); } H.push([0,y1]); return H; };
  const areaOf=(H)=>{ let s=0; const r=ringOf(H,0); for(let i=0;i<r.length;i++){ const a=r[i], b=r[(i+1)%r.length]; s+=a[0]*b[1]-b[0]*a[1]; } return s/2; };
  // points along a line of points, `step` apart
  function along(P,step){ const o=[P[0]]; for(let i=0;i+1<P.length;i++){ const a=P[i], b=P[i+1], d=Math.hypot(b[0]-a[0],b[1]-a[1],b[2]-a[2]), n=Math.max(1,Math.round(d/step)); for(let k=1;k<=n;k++) o.push([lerp(a[0],b[0],k/n),lerp(a[1],b[1],k/n),lerp(a[2],b[2],k/n)]); } return o; }
  // a smooth line through a table: monotone cubic, so it never overshoots
  function curve(T){ const x=T.map(r=>r[0]), y=T.map(r=>r[1]), n=x.length, h=[], d=[], m=[]; for(let i=0;i<n-1;i++){ h[i]=x[i+1]-x[i]; d[i]=(y[i+1]-y[i])/h[i]; }
    m[0]=d[0]; m[n-1]=d[n-2]; for(let i=1;i<n-1;i++) m[i]=d[i-1]*d[i]<=0?0:3*(h[i-1]+h[i])/((2*h[i]+h[i-1])/d[i-1]+(h[i]+2*h[i-1])/d[i]);
    return (u)=>{ if(u<=x[0]) return y[0]; if(u>=x[n-1]) return y[n-1]; let i=0; while(i<n-2&&u>x[i+1]) i++; const t=(u-x[i])/h[i], t2=t*t, t3=t2*t; return y[i]*(2*t3-3*t2+1)+h[i]*m[i]*(t3-2*t2+t)+y[i+1]*(-2*t3+3*t2)+h[i]*m[i+1]*(t3-t2); }; }
  const broken=(T)=>(u)=>{ if(u<=T[0][0]) return T[0][1]; for(let i=0;i+1<T.length;i++) if(u<=T[i+1][0]) return lerp(T[i][1],T[i+1][1],(u-T[i][0])/(T[i+1][0]-T[i][0])); return T[T.length-1][1]; };

  // ==== YARD CORE, part 2: the hull =================================================================================
  // ---- the hull. TAB: [u, half breadth of the flat bottom, at the water, at the knuckle, at ZT, keel z]; the sheer only cuts this surface -----
  const _c=[1,2,3,4,5].map(c=>curve(TAB.map(r=>[r[0],r[c]]))), _zk=curve(KNUCK), _st=new Map();
  function station(u){ u=clamp01(u); let s=_st.get(u); if(!s){ s={ u, wb:_c[0](u), ww:_c[1](u), wk:_c[2](u), wt:_c[3](u), kz:_c[4](u), zk:_zk(u), y:-L/2+u*UL }; _st.set(u,s); } return s; }
  function xAt(u,z){ const s=station(u); if(z<=DWL){ const t=clamp01((z-s.kz)/Math.max(0.01,DWL-s.kz)); return s.wb+(s.ww-s.wb)*(1-Math.pow(1-t,3)); }
    if(z<=s.zk) return lerp(s.ww,s.wk,Math.pow((z-DWL)/(s.zk-DWL),HULL.p0||1.15)); return s.wk+(s.wt-s.wk)*Math.pow(clamp01((z-s.zk)/(ZT-s.zk)),HULL.p1||1.3); }
  // the stem: how far forward of u=1 the bow stands at a height; the stern's own lean is HULL.stern(z)
  const yAtU=(u,z)=>station(u).y+HULL.stem(z)*sm(HULL.stemFrom||0.62,1,u)+(HULL.stern?HULL.stern(z)*(1-sm(0,0.08,u)):0);
  const uAt=(y,z)=>{ if(yAtU(1,z)<=y) return 1; if(yAtU(0,z)>=y) return 0; let a=0,b=1; for(let i=0;i<34;i++){ const m=(a+b)/2; if(yAtU(m,z)<y) a=m; else b=m; } return (a+b)/2; };
  const half=(y,z)=>xAt(uAt(y,z),z);
  const hp=(s,u,z,off)=>[s*(xAt(u,z)+(off||0)),yAtU(u,z),z];
  // the point of the skin at y, z, pushed `off` out along the skin's own level normal
  const skin=(s,y,z,off)=>{ const x=half(y,z); if(!off) return [s*x,y,z]; const d=(half(y+0.05,z)-half(y-0.05,z))/0.1, k=Math.hypot(1,d); return [s*(x+off/k),y-off*d/k,z]; };
  const TH=HULL.th||0.16, Z_BOOT=DWL+(HULL.boot||0.20), Z_LINE=Z_BOOT+(HULL.line||0.13);
  const HDB=HULL.hdb==null?1:HULL.hdb;                                                          // how hard a mark is pushed out over the flats of a big hull; a small craft wants almost none
  // a mark laid on the skin, bent with it: corners by (y, z), z may slope
  function onSkin(s,y0,y1,z0,z1,off,m,b,db,o){ o=o||{}; const n=Math.max(1,Math.ceil(Math.abs(y1-y0)/(o.step||1.6))), f=[], a=(t)=>typeof z0==='function'?z0(lerp(y0,y1,t)):z0, c=(t)=>typeof z1==='function'?z1(lerp(y0,y1,t)):z1, sl=o.slant||0;
    for(let i=0;i<n;i++){ const t0=i/n, t1=(i+1)/n, Y0=lerp(y0,y1,t0), Y1=lerp(y0,y1,t1); fc(f,[skin(s,Y0,a(t0),off),skin(s,Y1,a(t1),off),skin(s,Y1+sl,c(t1),off),skin(s,Y0+sl,c(t0),off)],m,b,(db==null?0.03:db)+0.14*HDB,[s,0,0]); } return f; }
  // a pane let into the side, its corners cut
  function port(s,y0,y1,z0,z1,m,b,o){ o=o||{}; const k=Math.min(o.k==null?0.14:o.k,(z1-z0)*0.45,(y1-y0)*0.45), f=[], fr=(g,off,mm,bb,d)=>{ const n=Math.max(1,Math.ceil((y1-y0-2*k)/1.6)), ys=[y0-g]; for(let i=0;i<=n;i++) ys.push(lerp(y0+k-g*0.4,y1-k+g*0.4,i/n)); ys.push(y1+g); for(let i=0;i+1<ys.length;i++){ const e0=i===0?k:0, e1=i+2===ys.length?k:0; fc(f,[skin(s,ys[i],z0-g+e0,off),skin(s,ys[i+1],z0-g+e1,off),skin(s,ys[i+1],z1+g-e1,off),skin(s,ys[i],z1+g-e0,off)],mm,bb,d,[s,0,0]); } };
    if(o.frame!==0) fr(o.g||0.07,0.012,o.fm||'hull',o.fb==null?-1.1:o.fb,0.03+0.17*HDB); fr(0,0.024,m||'glas',b||0,0.05+0.19*HDB); return f; }
  // ---- the shell: columns by u, rows by level lines; doors in the side are cut out of it and given to their parts ----
  const COLS=(()=>{ const a=[0,0.004,0.010,0.018,0.030,0.046,0.066,0.090]; for(let u=0.115;u<0.60;u+=(HULL.col||2.2)/L) a.push(u); const n=HULL.bow||15, q=HULL.bowP||1.45; for(let i=0;i<=n;i++) a.push(0.60+0.40*(1-Math.pow(1-i/n,q))); return a; })();
  const HOLES=[];                                                                              // [side, y0, y1, z0, z1, id]
  const HB=HULL.b==null?0.55:HULL.b;
  function shellFaces(want){ const out=[]; const us=COLS.slice(); for(const h of HOLES) for(const y of [h[1],h[2]]) us.push(uAt(y,(h[3]+h[4])/2)); const U=us.sort((a,b)=>a-b).filter((u,i,a)=>!i||u-a[i-1]>0.0006);
    const sheer=(u)=>{ let z=ZT; for(let i=0;i<8;i++) z=SHEER(yAtU(u,z)); return z; };
    for(const s of [-1,1]) for(let i=0;i+1<U.length;i++){ const a=U[i], b=U[i+1], sa=sheer(a), sb=sheer(b), lo=Math.min(sa,sb), ym=(yAtU(a,DWL)+yAtU(b,DWL))/2, H_=HOLES.filter(h=>h[0]===s&&ym>h[1]&&ym<h[2]), zka=station(a).zk, zkb=station(b).zk;
      const A=station(a), B=station(b), rows=[[A.kz,B.kz],[lerp(A.kz,DWL,0.4),lerp(B.kz,DWL,0.4)],[Z_BOOT,Z_BOOT],[Z_LINE,Z_LINE]]; const mid=[]; if(Math.min(zka,zkb)>Z_LINE+0.15&&Math.max(zka,zkb)<lo-0.1) mid.push([zka,zkb]); for(const f of HULL.rows||[]) if(f>Z_LINE+0.1&&f<lo-0.1) mid.push([f,f]);
      for(const h of H_) for(const z of [h[3],h[4]]) if(z<lo-0.04) mid.push([z,z]); mid.sort((p,q)=>p[0]-q[0]); for(const m of mid){ const l=rows[rows.length-1]; if(m[0]-l[0]>0.03&&m[1]-l[1]>0.03) rows.push(m); } rows.push([sa,sb]);
      for(let k=0;k+1<rows.length;k++){ const r=rows[k], q=rows[k+1], zm=(r[0]+r[1]+q[0]+q[1])/4, hole=H_.find(h=>zm>h[3]&&zm<h[4]), id=hole?hole[5]:null; if(want!==id) continue;
        const m=k<2?['boot',k?0:-0.4]:k===2?['line',0.2]:['hull',HB+(HULL.up&&zm>(zka+zkb)/2?HULL.up:0)]; fc(out,[hp(s,a,r[0]),hp(s,b,r[1]),hp(s,b,q[1]),hp(s,a,q[0])],m[0],m[1],0,[s,0,0.001]); } }
    return out; }
  const sheerU=(u)=>{ let z=ZT; for(let i=0;i<8;i++) z=SHEER(yAtU(u,z)); return z; };
  // the columns of the rail on one side, less its gates
  const capCols=(s,want)=>{ const G_=HOLES.filter(h=>h[0]===s&&h[4]>50), U=COLS.concat(G_.flatMap(h=>[uAt(h[1],h[3]),uAt(h[2],h[3])])).sort((a,b)=>a-b).filter((u,i,a)=>!i||u-a[i-1]>0.0004), o=[]; for(let i=0;i+1<U.length;i++){ const y=(yAtU(U[i],DWL)+yAtU(U[i+1],DWL))/2, g=G_.find(h=>y>h[1]&&y<h[2]); if((want||null)===(g?g[5]:null)) o.push([U[i],U[i+1]]); } return o; };
  // the rest of the hull: bottom, stern cap, the bulwark's inside and its cap, the stem bar, seams
  const LINES=[];                                                                               // a seam that runs across a door in her side goes with the door
  let _floorAt=null;                                                                            // the height of the open deck inside her rail, for whoever lines her
  function buildHull(o){ o=o||{}; _floorAt=o.floor; at('hull','shell'); add(shellFaces(null));
    for(let i=0;i+1<COLS.length;i++){ const a=COLS[i], b=COLS[i+1], A=station(a), B=station(b); add(fc([],[hp(-1,a,A.kz),hp(1,a,A.kz),hp(1,b,B.kz),hp(-1,b,B.kz)],'boot',-1.0,0,[0,0,-1])); }
    { const zs=[station(0).kz,lerp(station(0).kz,DWL,0.4),Z_BOOT,Z_LINE,o.sternTop], mt=[['boot',-0.3],['boot',0],['line',0.2],['hull',HB]]; for(let k=0;k<4;k++) add(fc([],[hp(-1,0,zs[k]),hp(1,0,zs[k]),hp(1,0,zs[k+1]),hp(-1,0,zs[k+1])],mt[k][0],mt[k][1],0,[0,-1,0])); }
    const cap=o.cap||'hull', cw=o.capW||0.26, cb=o.capB==null?1.0:o.capB;
    for(const s of [-1,1]) for(const [a,b] of capCols(s)){ const sa=sheerU(a), sb=sheerU(b), ya=yAtU(a,sa), yb=yAtU(b,sb), m=(ya+yb)/2, z=o.floor(m); if(o.noCap&&o.noCap(m)) continue;
      const I=(u,zz,w)=>{ const p=hp(s,u,zz); return [s*Math.max(0,Math.abs(p[0])-w),p[1],zz]; };
      if(Math.max(sa,sb)-z>0.06){ at('hull','lining'); add(fc([],[I(a,Math.min(sa,z-0.02),cw),I(b,Math.min(sb,z-0.02),cw),I(b,sb,cw),I(a,sa,cw)],o.inMat||'shell',o.inB==null?-0.7:o.inB,0,[-s,0,0])); }
      at('hull','trim'); const O=(u,zz)=>{ const p=hp(s,u,zz,0.03); return [p[0],p[1],zz+0.05]; }, N=(u,zz)=>{ const p=I(u,zz,cw+0.03); return [p[0],p[1],zz+0.05]; };
      add(fc([],[O(a,sa),O(b,sb),N(b,sb),N(a,sa)],cap,cb,0.02,[0,0,1])); add(fc([],[O(a,sa),O(b,sb),hp(s,b,sb-0.05,0.03),hp(s,a,sa-0.05,0.03)],cap,cb-0.8,0.02,[s,0,0])); }
    at('hull','trim'); { const zt=sheerU(1), n=7; for(let i=0;i<n;i++){ const z0=lerp(DWL-0.4,zt,i/n), z1=lerp(DWL-0.4,zt,(i+1)/n), w=0.10; const p=(s,z)=>[s*(xAt(1,z)+0.02),yAtU(1,z),z], q=(z)=>[0,yAtU(1,z)+w,z]; for(const s of [-1,1]) add(fc([],[p(s,z0),q(z0),q(z1),p(s,z1)],z1<Z_BOOT?'boot':'hull',HB+0.5,0,[s,1,0])); }
      if(!o.noCap||!o.noCap(yAtU(1,zt)-0.3)){ const w=xAt(1,zt), zf=o.floor(yAtU(1,zt)); at('hull','lining'); if(zt-zf>0.06) add(fc([],[[-w,yAtU(1,zf)-0.04,zf-0.02],[w,yAtU(1,zf)-0.04,zf-0.02],[w,yAtU(1,zt)-0.04,zt],[-w,yAtU(1,zt)-0.04,zt]],o.inMat||'shell',o.inB==null?-0.7:o.inB,0.02,[0,-1,0])); at('hull','trim'); }
      add(fc([],[[xAt(1,zt)+0.03,yAtU(1,zt)-0.02,zt+0.05],[0,yAtU(1,zt)+0.12,zt+0.05],[-xAt(1,zt)-0.03,yAtU(1,zt)-0.02,zt+0.05]],cap,cb,0.02,[0,0,1])); }
    // seams: a level line or two and staggered butts, so a long smooth side is never empty
    for(const s of [-1,1]){ for(const [z,y0,y1,b] of o.lines||[]){ const fn=typeof z==='function'; let R=[[y0,y1]]; if(!fn) for(const h of HOLES) if(h[0]===s&&z>h[3]&&z<h[4]){ R=R.flatMap(([a,c])=>[[a,Math.min(c,h[1])],[Math.max(a,h[2]),c]]).filter(([a,c])=>c-a>0.05); LINES.push([s,z,Math.max(y0,h[1]),Math.min(y1,h[2]),HB+(b==null?-1:b),h[5]]); } for(const [a,c] of R) add(onSkin(s,a,c,fn?(y)=>z(y)-0.02:z-0.02,fn?(y)=>z(y)+0.02:z+0.02,0.010,'hull',HB+(b==null?-1:b),0.02)); }
      for(const [y,z0,z1] of o.butts||[]) add(fc([],[skin(s,y-0.02,z0,0.01),skin(s,y+0.02,z0,0.01),skin(s,y+0.02,z1,0.01),skin(s,y-0.02,z1,0.01)],'hull',HB-1,0.02,[s,0,0])); } }
  // ==== CORE, part 2b: what every craft of the kit carries: lamps and the wheel ==================================
  // kinds: down (in a ceiling), step (low in a wall), post, pool, under (below the water), pad, flood, side, mast, stern, anchor, room
  const LAMPS=[]; const LAMP_COL={ down:'warm', step:'warm', post:'warm', pool:'pool', under:'sea', pad:'green', flood:'white', port:'red', star:'green', mast:'white', stern:'white', anchor:'white', room:'warm', steam:'white' }, LAMP_R={ down:3.4, step:1.6, post:2.6, pool:3.0, under:5.0, pad:0.9, flood:10, port:0.8, star:0.8, mast:0.8, stern:0.8, anchor:0.8, room:4.2 };
  function lamp(id,kind,p,o){ o=Object.assign({ lv:cLV, dir:[0,0,-1], colour:LAMP_COL[kind], reach:LAMP_R[kind]||2 },o); const f=[], [x,y,z]=p, g=o.glow||'glow'; if(o.dk&&kind!=='down') ob(o.dk,x-0.16,x+0.16,y-0.16,y+0.16);
    if(kind==='down'){ f.push(...box(x-0.11,x+0.11,y-0.11,y+0.11,z,z+0.04,'steel',{ bot:1 })); pZ(f,-1,z-0.004,x-0.07,x+0.07,y-0.07,y+0.07,g,1,0.02); }
    else if(kind==='step'){ const n=o.n||[0,-1,0], u=[-n[1],n[0],0]; const q=(a,c,e)=>[x+u[0]*a+n[0]*e,y+u[1]*a+n[1]*e,z+c]; fc(f,[q(-0.12,-0.06,0.015),q(0.12,-0.06,0.015),q(0.12,0.06,0.015),q(-0.12,0.06,0.015)],'steel',0,0.03,n); fc(f,[q(-0.09,-0.035,0.02),q(0.09,-0.035,0.02),q(0.09,0.035,0.02),q(-0.09,0.035,0.02)],g,1,0.05,n); }
    else if(kind==='post'){ f.push(...cyl([x,y,z-(o.h||0.7)],[x,y,z-0.06],0.05,0.04,5,'steel',0)); f.push(...cbox(x-0.07,x+0.07,y-0.07,y+0.07,z-0.08,z+0.08,0.03,g,{ bs:1, bt:0.4 })); }
    else if(kind==='pool'||kind==='under'){ const n=vn(o.n||[0,1,0]), K=frame([0,0,0],n), q=(r,e)=>ngon(8,r,(a,b)=>va(va([x,y,z],vm(n,e)),va(vm(K.r,a),vm(K.u,b)))); fc(f,q(0.13,0.012),'steel',0,0.03,n); fc(f,q(0.09,0.02),kind==='under'?'tile':g,kind==='under'?4:1,0.05,n); }
    else if(kind==='pad'){ f.push(...cyl([x,y,z-0.05],[x,y,z],0.10,0.09,8,'steel',-0.2)); f.push(...cyl([x,y,z],[x,y,z+0.05],0.06,0.05,6,o.glow||'glowN',9)); }
    else if(kind==='flood'){ const n=vn(o.dir); f.push(...cbox(x-0.13,x+0.13,y-0.10,y+0.10,z-0.10,z+0.12,0.03,'iron',{ bs:0.4, bt:1 })); const K=frame([0,0,0],n); fc(f,ngon(6,0.08,(a,b)=>va(va([x,y,z],vm(n,0.15)),va(vm(K.r,a),vm(K.u,b)))),g,1,0.06,n); }
    else { const c={ port:'glowN', star:'glowN' }[kind]||'glow', cb={ port:-9, star:9 }[kind]; f.push(...cbox(x-0.09,x+0.09,y-0.09,y+0.09,z-0.12,z-0.05,0.03,'iron',{ bs:0.6, bt:1 })); f.push(...cbox(x-0.06,x+0.06,y-0.06,y+0.06,z-0.05,z+0.09,0.02,c,{ bs:cb||1, bt:cb||0.5 })); }
    const lv=o.lv; stamp(f,lv,'trim',false); for(const q of f) F.push(q); LAMPS.push({ id, kind, x, y, z, dir:o.dir, lv, colour:o.colour, reach:o.reach, part:o.part||null, faces:f.length }); return f; }
  const WHEEL_GEO={ rad:0.19, rimIn:0.158, rake:-20, seg:16, hubR:0.05, spokes:[0,180,270], col:0.10 };   // the fleet's wheel, seated fit 30 of 30
  function wheelFaces(H_){ const G=WHEEL_GEO, r=G.rake*DEG, v=[0,Math.sin(-r),Math.cos(r)], n=[0,-Math.cos(r),Math.sin(r)], o=[], c=[H_.x,H_.y,H_.z], P=(a,b,d)=>[c[0]+a,c[1]+b*v[1]+d*n[1],c[2]+b*v[2]+d*n[2]];
    for(let k=0;k<G.seg;k++){ const a=2*Math.PI*k/G.seg, b=2*Math.PI*(k+1)/G.seg, Q=(t,rr,d)=>P(Math.cos(t)*rr,Math.sin(t)*rr,d); fc(o,[Q(a,G.rimIn,0.015),Q(a,G.rad,0.015),Q(b,G.rad,0.015),Q(b,G.rimIn,0.015)],'rm_dark',2,0.02,n); fc(o,[Q(a,G.rad,0.015),Q(b,G.rad,0.015),Q(b,G.rad,-0.015),Q(a,G.rad,-0.015)],'rm_dark',1,0.02,[Math.cos(a),0,Math.sin(a)]); }
    for(const s of G.spokes){ const a=s*DEG, C=Math.cos(a), S=Math.sin(a), w=0.018; fc(o,[P(-S*w,C*w,0.012),P(C*G.rimIn-S*w,S*G.rimIn+C*w,0.012),P(C*G.rimIn+S*w,S*G.rimIn-C*w,0.012),P(S*w,-C*w,0.012)],'rm_metal',0.5,0.03,n); }
    fc(o,ngon(8,G.hubR,(a,b)=>P(a,b,0.02)),'rm_metal',1,0.04,n); o.push(...tube(P(0,0,0),P(0,0,-0.36),0.03,'rm_metal',-0.2)); return o; }
  // ==== YARD CORE, part 3: decks, terraces, storeys, doors, stairs, rails, water, lamps =========================
  const R_=0.23, STEP=0.34;                                                                    // the walker: his radius, and the step he takes without a stair
  // every floor out of doors: its outline, height, what stands on it. key: the picture shown while one stands there
  const DECKS={}, HOUSES={};
  function deck(id,o){ o=Object.assign({ id, holes:[], obs:[], z:0, inset:0.0 },o); o.hw=hwOf(o.H); DECKS[id]=o; return o; }
  const ob=(id,x0,x1,y0,y1)=>DECKS[id].obs.push([Math.min(x0,x1),Math.max(x0,x1),Math.min(y0,y1),Math.max(y0,y1)]);
  const obPoly=(id,H)=>DECKS[id].obs.push({ poly:H });
  // a deck plate: strips across the ship inside the outline H, cut round holes [x0,x1,y0,y1]; o.mat a paint or fn(y) -> [paint, tone]
  function plate(H,z,o){ o=o||{}; const hw=hwOf(H), holes=o.holes||[], ys=new Set(), M=typeof o.mat==='function'?o.mat:()=>[o.mat||'teak',o.b==null?0:o.b], y0=H[0][1], y1=H[H.length-1][1]; for(const p of H) ys.add(p[1]); for(const h of holes){ ys.add(h[2]); ys.add(h[3]); } for(const y of o.ys||[]) ys.add(y);
    const Y=[...ys].filter(y=>y>=y0-1e-9&&y<=y1+1e-9).sort((a,b)=>a-b).filter((y,i,a)=>!i||y-a[i-1]>0.004), out=[], zf=typeof z==='function'?z:()=>z;
    for(let i=0;i+1<Y.length;i++){ const a=Y[i], b=Y[i+1], c=(a+b)/2, wa=hw(a+1e-6), wb=hw(b-1e-6), [m,t]=M(c); let l0=-wa, l1=-wb; const Q=(p,q,r,s)=>fc(out,[[p,a,zf(a)],[r,a,zf(a)],[s,b,zf(b)],[q,b,zf(b)]],m,t,0,[0,0,1]);
      for(const h of holes.filter(h=>c>h[2]&&c<h[3]).sort((p,q)=>p[0]-q[0])){ if(h[0]>Math.max(l0,l1)) Q(l0,l1,h[0],h[0]); l0=l1=Math.max(l0,h[1]); } if(l0<wa||l1<wb) Q(l0,l1,wa,wb); }
    // planks: fine level lines fore and aft, and one round the edge
    if(o.plank!==0){ const st=o.plank||0.62, w=hw((y0+y1)/2), xs=[]; let mx=0; for(const y of Y) mx=Math.max(mx,hw(y)); for(let x=st/2;x<mx;x+=st) xs.push(x,-x); const pm=(y)=>{ const [m,t]=M(y); return m==='teak'?t:null; };
      for(const x of xs){ let run=null; const N=Math.ceil((y1-y0)/0.25); const ok=(y)=>pm(y)!=null&&hw(y)>Math.abs(x)+0.14&&!holes.some(h=>x>h[0]-0.06&&x<h[1]+0.06&&y>h[2]-0.06&&y<h[3]+0.06)&&!(o.under&&o.under(x,y));
        for(let i=0;i<=N;i++){ const y=lerp(y0,y1,i/N), k=i<N&&ok(y); if(k&&run==null) run=y; if(!k&&run!=null){ const e=lerp(y0,y1,(i-1)/N); if(e-run>0.5){ const t=pm((run+e)/2); fc(out,[[x-0.016,run,zf(run)+0.006],[x+0.016,run,zf(run)+0.006],[x+0.016,e,zf(e)+0.006],[x-0.016,e,zf(e)+0.006]],'teak',(t||0)-1,0.01,[0,0,1]); } run=null; } } } }
    return out; }
  // the edge of a floor drawn as one moulding: prof = [[out, up, k]..] from under the floor round to the inside; k x h(y) is how much of it follows the bulwark's height
  function moulding(H,z,prof,mats,h,o){ const hh=typeof h==='function'?h:()=>h||0; const rings=prof.map(([d,u,k])=>ringOf(offs(H,d),(y)=>z+u+(k||0)*hh(y))); return loft(rings,mats,o); }
  // a flat or slightly domed lid on a plan
  function lid(H,z,m,b,o){ o=o||{}; if(!o.rise) return fc([],ringOf(H,z),m,b,o.db,[0,0,1]); const n=o.n||3, rings=[]; for(let i=0;i<=n;i++){ const t=i/n; rings.push(ringOf(H.map((p)=>{ const c=(H[0][1]+H[H.length-1][1])/2, k=1-t*(o.to==null?0.55:o.to); return [p[0]*k,c+(p[1]-c)*k]; }),z+o.rise*(1-Math.pow(1-t,2)))); } const f=loft(rings,[[m,b]]); const last=rings[n]; return fc(f,last,m,b,o.db,[0,0,1]); }
  // a column of plans one above the other: masts, funnels, fairings. S = [[z, plan]..]
  const stack=(S,mats,o)=>{ const f=loft(S.map(([z,H])=>ringOf(H,z)),mats); const t=S[S.length-1]; if(!o||o.cap!==0) fc(f,ringOf(t[1],t[0]),(o&&o.top)||mats[mats.length-1][0],o&&o.tb!=null?o.tb:0.6,0,[0,0,1]); return f; };

  // ---- rails: posts, a top bar and wires between; P = the line it stands on, top: height over it or a level ----------------------
  function rail(P,o){ o=o||{}; const f=[], T=(p)=>o.topZ!=null?o.topZ:p[2]+(o.h||1.05), m=o.mat||'steel', pts=along(P,o.step||1.5); for(let i=0;i<pts.length;i++){ const p=pts[i]; if(T(p)-p[2]<0.12) continue; if(!(o.closed&&i===pts.length-1)) f.push(...tube(p,[p[0],p[1],T(p)],0.022,m,0.2)); }
    for(let i=0;i+1<P.length;i++){ const a=P[i], b=P[i+1]; if(Math.hypot(a[0]-b[0],a[1]-b[1])<0.01) continue; f.push(...tube([a[0],a[1],T(a)],[b[0],b[1],T(b)],0.034,o.bar||'steel',1.0)); const w=o.wires==null?2:o.wires; for(let k=1;k<=w;k++){ const za=lerp(a[2],T(a),k/(w+1)), zb=lerp(b[2],T(b),k/(w+1)); if(T(a)-a[2]>0.25*(w)) f.push(...tube([a[0],a[1],za],[b[0],b[1],zb],0.012,m,0.4)); } } return f; }
  // the part of a plan's outline between two heights along y, as a line of points (both sides are asked for apart)
  const sideLine=(H,y0,y1,s,z)=>H.filter(p=>p[1]>=y0-1e-6&&p[1]<=y1+1e-6&&p[0]>0.001).map(p=>[s*p[0],p[1],typeof z==='function'?z(p[1]):z]);
  // round the after end from port to starboard, as far forward as yTo
  const aftLine=(H,yTo,z)=>{ const h=H.filter(p=>p[1]<=yTo+1e-6), hw=hwOf(H), Z=typeof z==='function'?z:()=>z, st=h.map(p=>[p[0],p[1],Z(p[1])]); if(h.length&&h[h.length-1][1]<yTo-0.05) st.push([hw(yTo),yTo,Z(yTo)]); return st.slice(1).reverse().map(p=>[-p[0],p[1],p[2]]).concat(st); };

  // ---- a storey: glass between a sill and a head, all round a plan; the after wall flat, with sliding doors ---------------
  // o: id, lv, H (at the floor), T (at the ceiling, the same count of points), z0, z1, sill, head, mat, glass(y,side) -> paint or null, mull (a post every ..)
  function storey(o){ const n=o.H.length, T=o.T||o.H, mix_=(z)=>o.H.map((p,i)=>{ const t=clamp01((z-o.z0)/(o.z1-o.z0)); return [lerp(p[0],T[i][0],t),lerp(p[1],T[i][1],t)]; }), S=(z)=>ringOf(mix_(z),z), zs=[o.z0,o.z0+o.sill,o.z0+o.head,o.z1], m=o.mat||'shell', B=o.b==null?0:o.b, G=o.glass||(()=>'win'), flat=o.flat!==0;
    const skip=(hi)=>flat&&hi===0; const f=loft(zs.map(S),[(hi,y,s)=>[m,B-0.2],(hi,y,s)=>{ const g=G(y,s,hi); return g?[g,0.1]:[m,B]; },(hi)=>[o.head_||m,B-0.5]],{ skip });
    // posts between the panes
    const R0=S(zs[1]), R1=S(zs[2]), mm=o.mull||1.7; for(const s of [1,-1]){ let acc=mm*0.5; for(let i=flat?1:0;i+1<n;i++){ const k=s>0?i:(2*n-2-i)%(2*n-2), j=s>0?i+1:(2*n-2-(i+1))%(2*n-2), a=R0[k], b=R0[j], c=R1[j], d=R1[k], len=Math.hypot(b[0]-a[0],b[1]-a[1]); if(len<1e-6) continue; const nx=s*(b[1]-a[1])/len, ny=-(b[0]-a[0])/len*s*s*(1), N=[nx,(a[0]-b[0])*s/len,0]; let at_=mm-acc; while(at_<len){ const t=at_/len, w=0.045/len, L0=(u,v,t_)=>[lerp(u[0],v[0],t_)+N[0]*0.02,lerp(u[1],v[1],t_)+N[1]*0.02,lerp(u[2],v[2],t_)]; if(G(lerp(a[1],b[1],t),s,i)&&t-w>0&&t+w<1) fc(f,[L0(a,b,t-w),L0(a,b,t+w),L0(d,c,t+w),L0(d,c,t-w)],o.post||m,B-0.6,0.03,N); at_+=mm; } acc=(acc+len)%mm; } }
    at(o.lv,'wall'); add(f); if(flat){ const w=o.H[1][0], y=o.H[0][1], y2=T[0][1]; if(!o.noAft) add(glassWall(y,w,o.z0,o.z1,o.sillA==null?0.06:o.sillA,o.headA||o.head,m,B,o.aftGlass||'win',o.mullA||1.15,(y2-y)/(o.z1-o.z0))); }
    HOUSES[o.id]=Object.assign({},o); if(o.dk) obPoly(o.dk,offs(o.H,0.02)); return f; }
  // a flat wall of glass that looks aft, w wide each way
  function glassWall(y,w,z0,z1,sill,head,m,B,g,mull,lean){ const f=[], Y=(z)=>y+(lean||0)*(z-z0), q=(x0,x1,a,b,mt,t,d,off)=>fc(f,[[x0,Y(a)-(off||0),a],[x1,Y(a)-(off||0),a],[x1,Y(b)-(off||0),b],[x0,Y(b)-(off||0),b]],mt,t,d||0,[0,-1,0]); q(-w,w,z0,z0+sill,m,B-0.3); q(-w,w,z0+sill,z0+head,g,0); q(-w,w,z0+head,z1,m,B-0.4); const n=Math.max(2,Math.round(2*w/mull)); for(let i=0;i<=n;i++){ const x=lerp(-w,w,i/n); q(Math.max(-w,x-0.045),Math.min(w,x+0.045),z0+sill,z0+head,m,B-0.7,0.02,0.02); } return f; }

  // ---- doors: leaves that slide along their wall. face: the way one goes out -------------------------------------------------
  const DN={ aft:[0,-1], fwd:[0,1], port:[-1,0], star:[1,0] }, SIDE_AX=(d)=>d.face==='port'||d.face==='star', DOORS=[];
  function door(o){ o=Object.assign({ kind:'slide', z1:o.z0+2.12, leaves:1, m:'win' },o); DOORS.push(o); const f=[]; const P=(u,z,e)=>SIDE_AX(o)?[o.at+DN[o.face][0]*e,u,z]:[u,o.at+DN[o.face][1]*e,z], N=[...DN[o.face],0];
    fc(f,[P(o.a,o.z0,0.03),P(o.b,o.z0,0.03),P(o.b,o.z1,0.03),P(o.a,o.z1,0.03)],o.dark||'glas',-1.2,0.04,N);      // the opening itself, dark
    for(const [u0,u1,z0,z1] of [[o.a-0.07,o.a,o.z0,o.z1+0.07],[o.b,o.b+0.07,o.z0,o.z1+0.07],[o.a,o.b,o.z1,o.z1+0.07]]) fc(f,[P(u0,z0,0.06),P(u1,z0,0.06),P(u1,z1,0.06),P(u0,z1,0.06)],o.fr||'steel',0,0.06,N); at(o.lv,'wall'); add(f); return o; }
  function leafOf(d,t){ const f=[], P=(u,z,e)=>SIDE_AX(d)?[d.at+DN[d.face][0]*e,u,z]:[u,d.at+DN[d.face][1]*e,z], N=[...DN[d.face],0], w=d.b-d.a, n=d.leaves, lw=w/n; for(let i=0;i<n;i++){ const dir=n===1?(d.to==='lo'?-1:1):(i<n/2?-1:1), rank=n===1?1:(i<n/2?1:1), u0=d.a+i*lw+dir*t*lw*rank*0.96*(n>2?1:1), u1=u0+lw; const q=(a,b,z0,z1,m,b_,e,db)=>fc(f,[P(a,z0,e),P(b,z0,e),P(b,z1,e),P(a,z1,e)],m,b_,db,N);
      q(u0,u1,d.z0+0.02,d.z1,d.fr||'steel',0.2,0.08,0.07); q(u0+0.07,u1-0.07,d.z0+0.12,d.z1-0.08,d.m,0.4,0.09,0.08); q(dir>0?u0+0.09:u1-0.13,dir>0?u0+0.13:u1-0.09,d.z0+0.85,d.z0+1.25,'steel',1.6,0.10,0.09); }
    stamp(f,d.lv,'wall',false,1); return f; }

  // ---- stairs out of doors: treads and two strings; a climb for the walk; ax the way they run --------------------------------
  const CLIMBS=[];
  function stair(o){ o=Object.assign({ ax:'y', mat:'teak', side:'shell', lv:'main_deck', ro:'fit', kind:'stair', rail:1 },o); CLIMBS.push(o); const f=[], n=Math.max(3,Math.round(Math.abs(o.zb-o.za)/0.20)), M=(u,v,z)=>o.ax==='y'?[v,u,z]:[u,v,z], up=Math.sign(o.b-o.a), run=(o.b-o.a)/n; const V0=o.v0, V1=o.v1, Nm=(u,v,z)=>o.ax==='y'?[v,u,z]:[u,v,z];
    for(let i=0;i<n;i++){ const u0=o.a+run*i, u1=o.a+run*(i+1), z=lerp(o.za,o.zb,(i+1)/n), z_=lerp(o.za,o.zb,i/n); fc(f,[M(u0,V0,z),M(u0,V1,z),M(u1+run*0.12,V1,z),M(u1+run*0.12,V0,z)],o.mat,0.1,0,[0,0,1]); if(o.open!==1||1) fc(f,[M(u0,V0,z_),M(u0,V1,z_),M(u0,V1,z),M(u0,V0,z)],o.riser||o.side,o.riserB==null?-0.6:o.riserB,0,Nm(-up,0,0)); }
    for(const [v,s] of [[V0,-1],[V1,1]]){ const w=0.05, g=(q)=>[M(o.a,q,o.za-0.02),M(o.a,q,o.za+0.24),M(o.b,q,o.zb+0.06),M(o.b,q,o.zb-0.30)], outN=Nm(0,s*Math.sign(V1-V0),0); if(o.solid) fc(f,[M(o.a,v+s*w,o.za),M(o.a,v+s*w,o.za+0.24),M(o.b,v+s*w,o.zb+0.06),M(o.b,v+s*w,o.za)],o.side,-0.1,0.01,outN); else fc(f,g(v+s*w),o.side,-0.1,0.01,outN); fc(f,g(v),o.side,-0.5,0.01,vm(outN,-1)); fc(f,[M(o.a,v,o.za+0.24),M(o.a,v+s*w,o.za+0.24),M(o.b,v+s*w,o.zb+0.06),M(o.b,v,o.zb+0.06)],o.side,0.5,0.01,[0,0,1]); }
    if(!o.solid) fc(f,[M(o.a,V0,o.za-0.02),M(o.a,V1,o.za-0.02),M(o.b,V1,o.zb-0.30),M(o.b,V0,o.zb-0.30)],o.side,-1,0,[0,0,-1]);
    at(o.lv,o.ro); add(f); const sd=o.rail===1?[V0,V1]:o.rail===2?[V0]:o.rail===3?[V1]:[]; for(const v of sd) add(rail([M(o.a,v,o.za+0.1),M(o.b,v,o.zb+0.0)],{ h:0.95, step:1.3, wires:1 })); return o; }
  // the bounds of a stair on the plan: [x0,x1,y0,y1]
  const stairBox=(o)=>o.ax==='y'?[Math.min(o.v0,o.v1),Math.max(o.v0,o.v1),Math.min(o.a,o.b),Math.max(o.a,o.b)]:[Math.min(o.a,o.b),Math.max(o.a,o.b),Math.min(o.v0,o.v1),Math.max(o.v0,o.v1)];
  // the hole a stair needs in the floor it comes up through: head room 2 m
  function stairWell(o,extra){ const b=stairBox(o), hi=Math.max(o.za,o.zb), lo=Math.min(o.za,o.zb), need=clamp01((hi-0.35-2.0-lo)/(hi-lo)), up=o.zb>o.za, t0=up?need:0, t1=up?1:1-need, u0=lerp(o.a,o.b,t0), u1=lerp(o.a,o.b,t1), e=extra||0.06; return o.ax==='y'?[b[0]-e,b[1]+e,Math.min(u0,u1),Math.max(u0,u1)]:[Math.min(u0,u1),Math.max(u0,u1),b[2]-e,b[3]+e]; }
  // a rail round a well, open at the side one steps off: open 'n','s','e','w'
  function wellRail(w,z,open,o){ const c={ sw:[w[0],w[2],z], se:[w[1],w[2],z], ne:[w[1],w[3],z], nw:[w[0],w[3],z] }, S={ s:[c.sw,c.se], e:[c.se,c.ne], n:[c.ne,c.nw], w:[c.nw,c.sw] }, f=[]; for(const k of ['s','e','n','w']) if(!open.includes(k)) f.push(...rail(S[k],Object.assign({ h:1.0, step:1.1, wires:1 },o))); return f; }

  // ---- water: every sheet of water is a layer of its own, drawn over the basin it lies in -------------------------------------
  const WATER=[], COVERS=[]; const BASINS=[];
  const wat=(id,lv,fs)=>{ stamp(fs,lv,'floor',false); for(const f of fs){ f.water=id; WATER.push(f); } };
  // a square pool standing z0..zt, its water 0.12 under the edge. steps: which end they are at ('s','n','e','w'). It stands proud of the deck: outside treads too
  function pool(o){ const {id,lv,x0,x1,y0,y1,zt,zb}=o, e=o.edge||0.32, wz=zt-0.12, f=[], g=(a,b,c,d,z,m,t,db)=>pZ(f,1,z,a,b,c,d,m,t,db); BASINS.push(Object.assign({ water:wz },o)); at(lv,'floor');
    g(x0,x1,y0,y1,zb,'tile',-0.5); pX(f,1,x0,y0,y1,zb,zt,'tile',-0.2); pX(f,-1,x1,y0,y1,zb,zt,'tile',-0.2); pY(f,1,y0,x0,x1,zb,zt,'tile',-0.2); pY(f,-1,y1,x0,x1,zb,zt,'tile',0.4);
    // the edge one sits on
    for(const [a,b,c,d] of [[x0-e,x1+e,y0-e,y0],[x0-e,x1+e,y1,y1+e],[x0-e,x0,y0,y1],[x1,x1+e,y0,y1]]) g(a,b,c,d,zt,o.edgeMat||'shell',0.9); if(o.z0<zt-0.02) for(const [s,ax] of [[-1,'y'],[1,'y'],[-1,'x'],[1,'x']]) ax==='y'?pY(f,s,s<0?y0-e:y1+e,x0-e,x1+e,o.z0,zt,o.face||'shell',-0.2):pX(f,s,s<0?x0-e:x1+e,y0-e,y1+e,o.z0,zt,o.face||'shell',-0.2);
    // steps down into the water at one end, four treads a person can use
    const k=o.steps||'n', n=4, D=o.tread||0.34; for(let i=0;i<n;i++){ const zz=wz-0.10-i*(wz-0.10-zb)/n, a=i*D, b=(i+1)*D, sw=o.stepW; if(k==='n'||k==='s'){ const X0=sw?sw[0]:x0, X1=sw?sw[1]:x1, Y=(v)=>k==='n'?y1-v:y0+v; f.push(...box(X0,X1,Math.min(Y(a),Y(b)),Math.max(Y(a),Y(b)),zb,zz,'tile',{ bt:0.7, bs:0.1 })); } else { const Y0=sw?sw[0]:y0, Y1=sw?sw[1]:y1, X=(v)=>k==='e'?x1-v:x0+v; f.push(...box(Math.min(X(a),X(b)),Math.max(X(a),X(b)),Y0,Y1,zb,zz,'tile',{ bt:0.7, bs:0.1 })); } }
    add(f); at(lv,'fit'); { const s=(k==='n'||k==='s'), Yk=k==='n'?y1:y0, Xk=k==='e'?x1:x0, d=(k==='n'||k==='e')?-1:1, q=o.stepW?o.stepW[1]:s?x1:y1; const p=(u,z)=>s?[q-0.12,Yk-d*0.24+u*d,z]:[Xk-d*0.24+u*d,q-0.12,z]; add(tube(p(0,zt),p(0,zt+0.8),0.03,'steel',0.8)); add(tube(p(0,zt+0.8),p(1.3,zt+0.25),0.03,'steel',0.9)); add(tube(p(1.3,zt+0.25),p(1.3,zb+0.3),0.03,'steel',0.2)); }
    const w=[]; pZ(w,1,wz,x0,x1,y0,y1,'pool',0.1); // a few long glints
    const Lx=x1-x0, Ly=y1-y0; for(const [u,v,l] of [[0.16,0.22,0.22],[0.52,0.36,0.28],[0.26,0.58,0.3],[0.6,0.76,0.24],[0.12,0.86,0.2]]) pZ(w,1,wz+0.004,x0+u*Lx,x0+(u+l)*Lx,y0+v*Ly,y0+v*Ly+0.05,'pool',1.4,0.01); wat(id,lv,w);
    part({ id:id+'Cover', group:'covers', lv, ro:'fit', pivot:[(x0+x1)/2,y0,zt], axis:[0,1,0], note:'the cover over '+id+': slats run out over the water', build:(t)=>{ const o2=[], L_=y1-y0+2*e*0.6, n=Math.max(4,Math.round(L_/0.42)), m=Math.round(n*t); for(let i=0;i<m;i++){ const a=y0-e*0.6+i*L_/n; o2.push(...box(x0-0.12,x1+0.12,a+0.02,a+L_/n-0.02,zt+0.005,zt+0.06,'cush',{ bt:(i&1)?0.2:0.7, bs:-0.4 })); } return o2; } });
    if(o.dk) ob(o.dk,x0-e,x1+e,y0-e,y1+e); return o; }
  // a round tub: seat ring, water, cover
  function tub(o){ const {id,lv,x,y,r,z0,zt}=o, wz=zt-0.10, zb=o.zb==null?zt-0.95:o.zb, N=o.n||16, f=[], C=(rr,z)=>ngon(N,rr,(a,b)=>[x+a,y+b,z]); BASINS.push(Object.assign({ water:wz, zb, round:1 },o)); const wall=(r0,z0_,r1,z1_,m,b,s)=>{ const p=C(r0,z0_), q=C(r1,z1_); for(let k=0;k<N;k++){ const j=(k+1)%N, c=[(p[k][0]+p[j][0])/2-x,(p[k][1]+p[j][1])/2-y]; fc(f,[p[k],p[j],q[j],q[k]],m,b,0,[c[0]*s,c[1]*s,s===1||s===-1?0.0001:0]); } }, flat=(r0,r1,z,m,b)=>{ const p=C(r0,z), q=C(r1,z); for(let k=0;k<N;k++){ const j=(k+1)%N; fc(f,[p[k],p[j],q[j],q[k]],m,b,0,[0,0,1]); } };
    const e=o.edge||0.30; if(z0<zt-0.02) wall(r+e,z0,r+e,zt,o.face||'shell',-0.1,1); flat(r+e,r,zt,o.edgeMat||'shell',0.9); wall(r,zt,r,wz-0.34,'tile',0,-1); flat(r,r-0.42,wz-0.34,'tile',0.8); wall(r-0.42,wz-0.34,r-0.42,zb,'tile',-0.2,-1); fc(f,C(r-0.42,zb),'tile',-0.4,0,[0,0,1]); at(lv,'floor'); add(f);
    const w=[]; fc(w,C(r,wz),'pool',0.3,0,[0,0,1]); for(const [a,b] of [[-0.3,0.35],[0.35,0.1],[-0.1,-0.4]]) fc(w,ngon(8,r*0.16,(p,q)=>[x+a*r+p,y+b*r+q*0.7,wz+0.004]),'pool',1.5,0.01,[0,0,1]); wat(id,lv,w);
    part({ id:id+'Cover', group:'covers', lv, ro:'fit', pivot:[x,y,zt], axis:[0,0,1], note:'the lid of '+id, build:(t)=>{ if(t<0.02) return []; const s=[], n=8; for(let k=0;k<n*t;k++){ const a=k/n*2*Math.PI, b=(k+1)/n*2*Math.PI, q=(g,rr,z)=>[x+Math.cos(g)*rr,y+Math.sin(g)*rr,z]; fc(s,[[x,y,zt+0.16],q(a,r+0.1,zt+0.06),q((a+b)/2,r+0.1,zt+0.06),q(b,r+0.1,zt+0.06)],'cush',k&1?0.1:0.6,0.02,[0,0,1]); fc(s,[q(a,r+0.1,zt),q(b,r+0.1,zt),q(b,r+0.1,zt+0.06),q(a,r+0.1,zt+0.06)],'cush',-0.4,0.02,[Math.cos(a+0.3),Math.sin(a+0.3),0]); } return s; } });
    if(o.dk) obPoly(o.dk,null), DECKS[o.dk].obs[DECKS[o.dk].obs.length-1]={ ring:ngon(12,r+e,(a,b)=>[x+a,y+b]) }; return o; }

  // ---- lamps: every light has a drawn fitting, and the place in the data is the fitting's own lens -------------------------------
  // a line of light tucked under an edge: a strip of the lit paint; a glow, not a lamp that throws a pool
  const glowLine=(P,h,out,m)=>{ const f=[]; for(let i=0;i+1<P.length;i++){ const a=P[i], b=P[i+1], n=[b[1]-a[1],a[0]-b[0],0]; fc(f,[a,b,[b[0],b[1],b[2]+h],[a[0],a[1],a[2]+h]],m||'glow',0.6,0.03,vm(n,out||1)); } return f; };

  // ---- doors in her side: a piece of the shell on a hinge. up: hinged along its top, lifts like a wing; down: along its foot, a terrace --------
  const SHELLDOORS=[];
  function shellDoor(o){ HOLES.push([o.s,o.y0,o.y1,o.z0,o.z1,o.id]); SHELLDOORS.push(o); const s=o.s, deg=o.deg||(o.hinge==='up'?96:90), hx=()=>s*(half((o.y0+o.y1)/2,o.hinge==='up'?o.z1:o.z0)), hz=o.hinge==='up'?o.z1:o.z0;
    part({ id:o.id, group:o.group, lv:'hull', ro:'part', pivot:[hx(),(o.y0+o.y1)/2,hz], axis:[0,1,0], range:[0,deg], note:o.note||'', build:(t)=>{ const f=shellFaces(o.id).map(q=>Object.assign({},q)), n=Math.max(1,Math.round((o.y1-o.y0)/1.6)), w=0.14, inn=(y,z)=>{ const p=skin(s,y,z); return [p[0]-s*w,p[1],p[2]]; }, im=o.inner||'shell';
        for(let i=0;i<n;i++){ const a=lerp(o.y0,o.y1,i/n), b=lerp(o.y0,o.y1,(i+1)/n); fc(f,[inn(a,o.z0),inn(b,o.z0),inn(b,o.z1),inn(a,o.z1)],im,o.innerB==null?-0.2:o.innerB,0,[-s,0,0]); fc(f,[skin(s,a,o.z1),skin(s,b,o.z1),inn(b,o.z1),inn(a,o.z1)],'hull',0.2,0,[0,0,1]); fc(f,[skin(s,a,o.z0),skin(s,b,o.z0),inn(b,o.z0),inn(a,o.z0)],'hull',-0.6,0,[0,0,-1]); }
        for(const [y,d] of [[o.y0,-1],[o.y1,1]]) fc(f,[skin(s,y,o.z0),skin(s,y,o.z1),inn(y,o.z1),inn(y,o.z0)],'hull',-0.4,0,[0,d,0]);
        // the gap round a shut door, and planks or ribs on its inner face
        for(const [a,b,c,d] of [[o.y0,o.y0+0.05,o.z0,o.z1],[o.y1-0.05,o.y1,o.z0,o.z1],[o.y0,o.y1,o.z1-0.045,o.z1],[o.y0,o.y1,o.z0,o.z0+0.045]]) f.push(...onSkin(s,a,b,c,d,0.008,'hull',HB-1.6,0.02));
        for(const l of LINES) if(l[5]===o.id&&l[3]-l[2]>0.05) f.push(...onSkin(s,l[2],l[3],l[1]-0.02,l[1]+0.02,0.010,'hull',l[4],0.02));
        if(im==='teak') for(let z=o.z0+0.45;z<o.z1-0.2;z+=0.5) fc(f,[va(inn(o.y0+0.1,z-0.016),[-s*0.006,0,0]),va(inn(o.y1-0.1,z-0.016),[-s*0.006,0,0]),va(inn(o.y1-0.1,z+0.016),[-s*0.006,0,0]),va(inn(o.y0+0.1,z+0.016),[-s*0.006,0,0])],'teak',-1,0.01,[-s,0,0]); else for(let y=o.y0+1;y<o.y1-0.5;y+=1.5) fc(f,[va(inn(y-0.05,o.z0+0.1),[-s*0.02,0,0]),va(inn(y+0.05,o.z0+0.1),[-s*0.02,0,0]),va(inn(y+0.05,o.z1-0.1),[-s*0.02,0,0]),va(inn(y-0.05,o.z1-0.1),[-s*0.02,0,0])],im,-1.2,0.02,[-s,0,0]);
        const a=(o.hinge==='up'?1:-1)*s*deg*DEG*t, T=turnY(hx(),hz,a); let g=moved(f,T); if(t>0.02&&o.hinge==='up') for(const y of [o.y0+0.5,o.y1-0.5]){ const p=T(inn(y,lerp(o.z0,o.z1,0.35))), r=inn(y,o.z1-0.1); g.push(...tube([r[0]-s*0.25,r[1],o.z1-0.5],p,0.05,'steel',0.4)); } if(t>0.02&&o.hinge!=='up') for(const y of [o.y0+0.12,o.y1-0.12]){ const p=T(inn(y,lerp(o.z0,o.z1,0.8))), r=[hx()-s*0.12,y,o.z1-0.1]; g.push(...tube(r,p,0.025,'steel',0.4)); } return g; } });
    return o; }
  // a gate in the rail: a piece of the bulwark that swings in; the hull is told of it before it is built
  function railGate(o){ HOLES.push([o.s,o.y0,o.y1,o.z,99,o.id]); const s=o.s, hx=()=>s*(half(o.y1,o.z+0.5)-0.1); part({ id:o.id, group:'gates', lv:'hull', ro:'part', pivot:[hx(),o.y1,o.z], axis:[0,0,1], range:[0,100], note:'a gate in the rail; it swings inboard', build:(t)=>{ const f=shellFaces(o.id).map(q=>Object.assign({},q)), cw=0.2; for(const [a,b] of capCols(s,o.id)){ const sa=sheerU(a), sb=sheerU(b), I=(u,z)=>{ const p=hp(s,u,z); return [p[0]-s*cw,p[1],z]; }; fc(f,[I(a,o.z+0.05),I(b,o.z+0.05),I(b,sb),I(a,sa)],'shell',-0.5,0,[-s,0,0]); fc(f,[hp(s,a,sa+0.05,0.03),hp(s,b,sb+0.05,0.03),I(b,sb+0.05),I(a,sa+0.05)],'teak',0.9,0.02,[0,0,1]); } for(const [y,d] of [[o.y0,-1],[o.y1,1]]){ const z1=SHEER(y); fc(f,[skin(s,y,o.z+0.05),skin(s,y,z1),va(skin(s,y,z1),[-s*cw,0,0]),va(skin(s,y,o.z+0.05),[-s*cw,0,0])],'shell',-0.5,0,[0,d,0]); f.push(...onSkin(s,y-0.025,y+0.025,o.z,z1,0.012,'hull',HB-1.5,0.03)); } return t>0?moved(f,turnZ([hx(),o.y1],-s*100*DEG*t)):f; } }); return o; }
  // the boarding stair along her side, let down from a gate to a landing just over the water; and a gangway straight out from it
  function sideStair(o){ const s=o.s, X0=()=>s*(half(o.y,o.z)+0.12), W_=0.9, dirY=o.dirY||-1, len=o.len||4.2, ang=Math.asin((o.z-(DWL+0.45))/len); part({ id:o.id, group:'sideStairs', lv:'hull', ro:'part', pivot:[X0(),o.y,o.z], axis:[1,0,0], range:[0,q3(ang/DEG)], note:'the boarding stair: 0 stowed, 1 down to a landing 0.45 m over the water', build:(t)=>{ if(t<0.02) return []; const f=[], a=ang*t, L_=len*lerp(0.3,1,Math.min(1,t*1.6)), n=Math.max(3,Math.round(12*L_/len)), P=(u,v,h)=>[X0()+s*v,o.y+dirY*(0.5+u*Math.cos(a)),o.z-u*Math.sin(a)+(h||0)]; f.push(...box(Math.min(X0(),X0()+s*W_),Math.max(X0(),X0()+s*W_),o.y-0.5,o.y+0.5,o.z-0.1,o.z,'steel',{ mt:'teak', bot:1, bt:0.2 })); for(let i=0;i<n;i++){ const u0=L_*i/n, u1=L_*(i+0.8)/n, z=P(L_*(i+0.5)/n,0)[2]; fc(f,[[P(u0,0)[0],P(u0,0)[1],z],[P(u0,W_)[0],P(u0,0)[1],z],[P(u1,W_)[0],P(u1,0)[1],z],[P(u1,0)[0],P(u1,0)[1],z]],'teak',0.2,0,[0,0,1]); } for(const v of [0,W_]) f.push(...beam(P(0,v,-0.05),P(L_,v,-0.05),0.05,0.16,'steel',0.2)); for(const v of [W_]) { const q=[]; for(let i=0;i<=4;i++) q.push(P(L_*i/4,v,0)); f.push(...rail(q,{ h:0.95, step:9, wires:1 })); } if(t>0.95){ const e=P(L_,0), y=e[1]; f.push(...box(Math.min(e[0],e[0]+s*1.2),Math.max(e[0],e[0]+s*1.2),Math.min(y,y+dirY*1.2),Math.max(y,y+dirY*1.2),e[2]-0.12,e[2],'steel',{ mt:'teak', bot:1, bt:0.2 })); } return f; } }); return o; }
  function gangway(o){ const s=o.s, X0=()=>s*(half(o.y,o.z)-0.1); part({ id:o.id, group:'gangways', lv:'hull', ro:'part', pivot:[X0(),o.y,o.z], axis:[1,0,0], range:[0,o.len||4.5], note:'a gangway run straight out through the gate to a wharf; the number is metres', build:(t)=>{ if(t<0.02) return []; const x1=X0()+s*(o.len||4.5)*t, z1=o.z-(o.drop||0.5)*t, f=[], w=0.45; f.push(...beam([X0(),o.y,o.z],[x1,o.y,z1],w*2,0.09,'steel',0.2)); fc(f,[[X0(),o.y-w+0.05,o.z+0.05],[X0(),o.y+w-0.05,o.z+0.05],[x1,o.y+w-0.05,z1+0.05],[x1,o.y-w+0.05,z1+0.05]],'teak',0.2,0.01,[0,0,1]); for(const d of [-w,w]) f.push(...rail([[X0(),o.y+d,o.z+0.05],[x1,o.y+d,z1+0.05]],{ h:0.95, step:1.4, wires:1 })); return f; } }); return o; }
  // what one sees behind an open door in her side: floor, back, ends, ceiling; back paint may be glass
  function alcove(s,y0,y1,z0,z1,depth,o){ o=o||{}; const f=[], X=(y,z,d)=>s*(half(y,z)-d), n=Math.max(1,Math.round((y1-y0)/2)), xb=s*(Math.min(half(y0,z0),half(y1,z0))-depth), m=o.mat||'shell'; for(let i=0;i<n;i++){ const a=lerp(y0,y1,i/n), b=lerp(y0,y1,(i+1)/n); fc(f,[[X(a,z0,0.06),a,z0],[X(b,z0,0.06),b,z0],[xb,b,z0],[xb,a,z0]],o.floor||'teak',o.floorB||0,0,[0,0,1]); }                                  // no ceiling: this camera never sees one
    pX(f,s,xb,y0,y1,z0,z1,o.back||m,o.backB==null?-0.4:o.backB); for(const [y,d] of [[y0,1],[y1,-1]]) fc(f,[[X(y,z0,0.06),y,z0],[xb,y,z0],[xb,y,z1],[X(y,z1,0.06),y,z1]],m,-0.6,0,[0,d,0]); if(o.back==='win'||o.back==='glas') for(let y=y0+0.02;y<=y1;y+=1.2) pX(f,s,xb+s*0.02,y-0.04,y+0.04,z0,z1,m,-0.8,0.03); return f; }

  // ---- small ship's gear --------------------------------------------------------------------------------------------------------
  const MOOR=[];
  function bitts(x,y,z,lv,o){ o=o||{}; at(lv,'fit'); const f=box(x-0.13,x+0.13,y-0.34,y+0.34,z,z+0.05,'steel',{ bs:-0.4 }); for(const d of [-0.2,0.2]) f.push(...cyl([x,y+d,z+0.05],[x,y+d,z+0.42],0.085,0.10,8,'steel',0.6,{ bc:1.2 })); add(f); MOOR.push({ type:'bollard', pos:[x,y,z+0.3] }); if(o.dk) ob(o.dk,x-0.16,x+0.16,y-0.38,y+0.38); }
  function capstan(x,y,z,lv,dk){ at(lv,'fit'); add(cyl([x,y,z],[x,y,z+0.1],0.34,0.32,10,'steel',-0.3)); add(cyl([x,y,z+0.1],[x,y,z+0.45],0.20,0.16,10,'steel',0.4)); add(cyl([x,y,z+0.45],[x,y,z+0.60],0.26,0.24,10,'steel',0.9)); if(dk) ob(dk,x-0.34,x+0.34,y-0.34,y+0.34); }
  function fairlead(s,y,dz){ const z=SHEER(y)-(dz||0.28), f=onSkin(s,y-0.30,y+0.30,z-0.16,z+0.12,0.02,'steel',0.4,0.05); f.push(...onSkin(s,y-0.20,y+0.20,z-0.09,z+0.05,0.03,'iron',-0.6,0.07)); at('hull','trim'); add(f); }
  // an anchor let into a pocket of the bow
  function anchor(s,y,z){ at('hull','trim'); const f=onSkin(s,y-0.62,y+0.62,z-0.72,z+0.70,0.012,'steel',-0.9,0.04); f.push(...onSkin(s,y-0.08,y+0.08,z-0.36,z+0.62,0.07,'iron',1.2,0.07)); f.push(...onSkin(s,y-0.44,y+0.44,z-0.52,z-0.34,0.08,'iron',1.6,0.08)); for(const d of [-1,1]) f.push(...onSkin(s,y+d*0.36-0.08,y+d*0.36+0.08,z-0.5,z-0.02,0.08,'iron',1.4,0.08)); add(f); }
  // a blank plate for the name the player gives, across the stern
  const namePlate=(y,z,w,h,lv,m)=>{ at(lv||'hull','trim'); add(pY([],-1,y-0.02,-w/2,w/2,z,z+h,m||'hull',0.6,0.03)); for(const [a,b] of [[z,z+0.03],[z+h-0.03,z+h]]) add(pY([],-1,y-0.03,-w/2,w/2,a,b,'line',0.4,0.05)); };
  // the marked round a helicopter sets down on: ring, cross bars, lamps round it
  function pad(o){ const {x,y,z,r,lv}=o, f=[], N=o.n||28, Q=(r0,r1,m,b,dz)=>{ for(let k=0;k<N;k++){ const a=2*Math.PI*k/N, c=2*Math.PI*(k+1)/N, p=(g,rr)=>[x+Math.cos(g)*rr,y+Math.sin(g)*rr,z+dz]; fc(f,[p(a,r0),p(a,r1),p(c,r1),p(c,r0)],m,b,0.09,[0,0,1]); } }; fc(f,ngon(N,r,(a,b)=>[x+a,y+b,z+0.006]),'padg',o.b==null?0:o.b,0.07,[0,0,1]); Q(r-0.22,r,'padl',0.6,0.012); Q(r*0.60-0.12,r*0.60,'padl',0.6,0.012);
    const h=r*0.26, w=0.16; for(const s of [-1,1]) pZ(f,1,z+0.014,x+s*h*0.7-w,x+s*h*0.7+w,y-h,y+h,'padl',0.8,0.09); pZ(f,1,z+0.014,x-h*0.7+w,x+h*0.7-w,y-w,y+w,'padl',0.8,0.09); at(lv,'floor'); add(f); for(let k=0;k<(o.lamps||8);k++){ const a=2*Math.PI*(k+0.5)/(o.lamps||8); lamp(o.id+'_edge_'+(k+1),'pad',[x+Math.cos(a)*(r+0.18),y+Math.sin(a)*(r+0.18),z+0.05],{ lv, dir:[0,0,1] }); }
    const ties=[]; for(const [a,b] of [[-1,-1],[1,-1],[1,1],[-1,1]]){ const p=[x+a*r*0.42,y+b*r*0.42,z+0.02]; ties.push(p); fc(F,ngon(6,0.09,(u,v)=>[p[0]+u,p[1]+v,p[2]]),'steel',-0.4,0.10,[0,0,1]); stamp([F[F.length-1]],lv,'floor'); } PADS.push({ id:o.id, x, y, z, r, ties }); return o; }
  const PADS=[];
  // ==== YARD CORE, part 4: paint, states, pictures ===============================================================
  const s2l=(c)=>c<=0.04045?c/12.92:Math.pow((c+0.055)/1.055,2.4), l2s=(c)=>c<=0.0031308?c*12.92:1.055*Math.pow(c,1/2.4)-0.055;
  function hex2lch(h){ const [r,g,b]=[1,3,5].map(i=>s2l(parseInt(h.slice(i,i+2),16)/255)), l=Math.cbrt(0.4122214708*r+0.5363325363*g+0.0514459929*b), m=Math.cbrt(0.2119034982*r+0.6806995451*g+0.1073969566*b), s=Math.cbrt(0.0883024619*r+0.2817188376*g+0.6299787005*b);
    const A=1.9779984951*l-2.4285922050*m+0.4505937099*s, B=0.0259040371*l+0.7827717662*m-0.8086757660*s; return [0.2104542553*l+0.7936177850*m-0.0040720468*s,Math.hypot(A,B),(Math.atan2(B,A)/DEG+360)%360]; }
  function lch2hex(L_,C,h){ const lin=(c)=>{ const a=c*Math.cos(h*DEG), b=c*Math.sin(h*DEG), l=Math.pow(L_+0.3963377774*a+0.2158037573*b,3), m=Math.pow(L_-0.1055613458*a-0.0638541728*b,3), s=Math.pow(L_-0.0894841775*a-1.2914855480*b,3); return [4.0767416621*l-3.3077115913*m+0.2309699292*s,-1.2684380046*l+2.6097574011*m-0.3413193965*s,-0.0041960863*l-0.7034186147*m+1.7076147010*s]; };
    let c=C; for(let i=0;i<14&&!lin(c).every(x=>x>=-0.002&&x<=1.002);i++) c*=0.9; return '#'+lin(c).map(x=>('0'+Math.round(clamp01(l2s(clamp01(x)))*255).toString(16)).slice(-2)).join(''); }
  // a ramp of n steps dark to light round one paint: the shadows cooler, the lights warmer, as the fleet's mixer has it
  function mix(hex,n,o){ n=n||7; o=o||{}; const [l,c0,h]=hex2lch(hex), an=o.an==null?0.62:o.an, c=Math.min(c0,o.cap||0.15), lo=Math.max(0.17,l*(o.lo||0.52)), hi=Math.min(0.985,l+(1-l)*(o.hi||0.42)), out=[]; for(let i=0;i<n;i++){ const t=i/(n-1), k=t-an, L_=k<0?lerp(lo,l,Math.pow(t/an,0.9)):lerp(l,hi,k/(1-an)), d=((((k<0?258:92)-h+540)%360)-180)*Math.min(0.12,Math.abs(k)*0.18); out.push(lch2hex(L_,Math.max(0.003,c*(k<0?Math.pow(L_/l,0.75):1-0.5*k)),(h+d+360)%360)); } return out; }
  // the fleet's own ramps where a yacht has the same thing: glass, steel, iron, whites, teak
  const GLAS=['#10181d','#1a282f','#263841','#35505c','#4d7482','#7ba4ae','#bfd6d8'], STEEL=['#3a4148','#565f66','#7a858c','#9fabb1','#c3ced2','#dde5e7'], IRON=['#0e1114','#171b21','#232a32','#333c46','#4a555f'];
  const WHITE=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], CREAM=['#6f6a5e','#8d8674','#a99f89','#c4b99f','#d9cfb6','#e9e1cb','#f5efde'], TEAK=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'];
  const R7=(v)=>Array.isArray(v)?v:mix(v);
  // what is the same in every coat of paint
  // at most 16 ramps a coat outside and 24 inside (hull-layout-spec A7), so some paints share one: the side lamps are the two ends of one short ramp
  const FIXED={ glas:GLAS, win:GLAS, steel:STEEL, iron:IRON, tile:mix('#6fb6bd') };
  // at night: the glass of lit rooms, the lamps' own lenses, the water over its lamps
  const NIGHT={ win:['#8a5a26','#a87331','#c78f42','#dfab59','#efc677','#f8dc9c','#fdebc0'], glow:['#e8b45c','#f2c873','#f9da94','#fde9b8','#fff4d6'], glowN:['#ff5a44','#5fe89a'], tile:['#2f8fa6','#46aabf','#63c3d2','#86d9e2','#aeeaee','#d2f6f6','#effdfd'] };
  const DAY={ glow:['#9a958a','#b3aea2','#cbc6ba','#dedacf','#eeebe2'], glowN:['#a8332a','#2f8a5b'] };
  // the water in the pools: a layer of its own, day and lit
  const POOLW={ day:['#1c6f80','#268899','#38a3b0','#5fbfc6','#93d8d9','#cdeeea'], night:['#1a8aa8','#27a9c4','#49c8da','#7ee0ea','#b6f2f3','#e6fdfa'], alpha:0.66 };
  const ROOM_RAMPS={ rm_wood:mix('#8a5f3c'), rm_pale:mix('#c9b08a'), rm_wall:mix('#e3ddcf'), rm_wain:mix('#b59b78'), rm_cap:mix('#f1ede2'), rm_oak:mix('#a98458'), rm_rug:mix('#7f8f99'), rm_rug2:mix('#b7a68d'), rm_marble:mix('#cfd0ca'), rm_tile:mix('#8fb0b5'), rm_steel:mix('#6b7378'), rm_linen:mix('#e2ddd0'), rm_blanket:mix('#3f6480'), rm_seat:mix('#c8bca6'), rm_seat2:mix('#8a5140'), rm_metal:mix('#9aa5aa'), rm_dark:IRON, rm_engine:mix('#5b8a6f'), rm_red:mix('#b5492f'), rm_green:mix('#4c7a52'), rm_brass:mix('#b88f45'), rm_screen:['#0f2027','#17353f','#20505c','#2f7480','#58a3a8','#a5d6d0'] };
  const SCHEMES={}; for(const [id,s] of Object.entries(WEARS)) SCHEMES[id]=Object.assign({ id },s); const schemeIds=Object.keys(SCHEMES), defaultScheme=schemeIds[0], _pal={};
  function paintOf(id,night){ id=SCHEMES[id]?id:defaultScheme; const key=id+(night?'|n':''); if(_pal[key]) return _pal[key]; const s=SCHEMES[id], M={}, put=(k,r,o)=>{ M[k]=Object.assign({ ramp:R7(r), off:0, dith:0 },o); };
    for(const k of ['hull','boot','line','shell','accent','crown','teak','cush','cush2','padg']) if(s[k]) put(k,s[k]); for(const k in FIXED) put(k,s[k]||FIXED[k]); for(const k in DAY) put(k,DAY[k]); if(night) for(const k in NIGHT) put(k,NIGHT[k]); put('padl',s.padl||s.line); for(const k in ROOM_RAMPS) put(k,(s.rooms||{})[k]||ROOM_RAMPS[k]); put('pool',night?POOLW.night:POOLW.day,{ alpha:POOLW.alpha, water:1 }); for(const k in EXTRA_MATS) put(k,s[k]||EXTRA_MATS[k]);
    return _pal[key]=M; }
  function matsFor(o,o2){ const id=o&&typeof o==='object'?o.scheme:o, night=(o&&typeof o==='object'&&o.night)||(o2&&o2.night), k=SCHEMES[id]?id:defaultScheme, MATS=paintOf(k,night), ramps=[], at_={}, M={}; for(const n of Object.keys(MATS)){ const r=MATS[n].ramp, q=r.join(','); if(at_[q]==null){ at_[q]=ramps.length; ramps.push(r.slice()); } M[n]={ ramp:at_[q], off:0 }; } return { scheme:k, night:!!night, MATS, ramps, M, roomMats:Object.keys(ROOM_RAMPS) }; }

  // ---- states and lists -------------------------------------------------------------------------------------------
  const tOf=(p,s)=>clamp01(+(s[p.id]!=null?s[p.id]:s[p.state]!=null?s[p.state]:p.group&&s[p.group]!=null?s[p.group]:0)||0), _asm=new Map();
  function faceList(state){ const s=state&&typeof state==='object'?state:{}, k=PARTS.map(p=>q3(tOf(p,s))).join('|'); if(_asm.has(k)) return _asm.get(k); const out=F.slice(); for(const p of PARTS) for(const f of p.build(tOf(p,s))) out.push(f); _asm.set(k,out); if(_asm.size>6) _asm.delete(_asm.keys().next().value); return out; }
  function doorFaces(t){ if(t&&typeof t==='object') t=t.doorOpen!=null?t.doorOpen:t.door; const o=[]; for(const d of DOORS) o.push(...leafOf(d,clamp01(+t||0))); return o; }
  const interiorFaces=()=>buildRooms(), waterFaces=()=>WATER.slice();
  function partFaces(id,state){ if(id==='door'||id==='doors') return doorFaces(state); if(id==='wheel'){ buildRooms(); return _wheel; } const s=typeof state==='number'?{ [id]:state }:(state||{}), o=[]; for(const p of PARTS) if(p.id===id||p.group===id) o.push(...p.build(tOf(p,s))); return o; }
  function camera(o){ const th=(o.dir||0)*Math.PI/4, e=(o.elev==null?DEFAULT_ELEV:o.elev)*DEG, r=(o.roll||0)*DEG, p=(o.pitch||0)*DEG; return { ct:Math.cos(th), st:Math.sin(th), se:Math.sin(e), ce:Math.cos(e), cr:Math.cos(r), sr:Math.sin(r), cq:Math.cos(p), sq:Math.sin(p), hv:o.heave||0 }; }
  function project(p,B){ const x=p[0]*B.cr+p[2]*B.sr, z=-p[0]*B.sr+p[2]*B.cr, y2=p[1]*B.cq-z*B.sq, z2=p[1]*B.sq+z*B.cq, xr=x*B.ct-y2*B.st, yr=x*B.st+y2*B.ct; return [cx+xr*PX,cy-(yr*B.se+z2*B.ce)*PX-B.hv,yr*B.ce-z2*B.se,xr,yr,z2]; }
  // the pictures, for review: flat tones, nothing the faces do not carry; the water last, thinned, over what lies under it
  function paint(lists,o){ const B=camera(o), M=paintOf(o.scheme,o.night), rgba=new Uint8ClampedArray(W*H*4), C=new Uint32Array(rgba.buffer), Z=new Float32Array(W*H).fill(Infinity), hex={};
    for(const [faces,push,front] of lists) for(const f of faces){ const v=f.v.map(p=>project(p,B)), a=v[0], b=v[1], c=v[2], ux=b[3]-a[3],uy=b[4]-a[4],uz=b[5]-a[5],wx=c[3]-a[3],wy=c[4]-a[4],wz=c[5]-a[5]; let nx=uy*wz-uz*wy, ny=uz*wx-ux*wz, nz=ux*wy-uy*wx; const l=Math.hypot(nx,ny,nz)||1; nx/=l;ny/=l;nz/=l;
      if(front&&-ny*B.ce+nz*B.se<=1e-6) continue; const lit=(s)=>s*(nx*LN[0]+(ny*B.se+nz*B.ce)*LN[1]+(-ny*B.ce+nz*B.se)*LN[2]); let sh=lit(1); if(sh<0&&(f.b||0)<=-1) sh=lit(-1)*0.9; const t=sh*GAIN+BIAS+(f.b||0), m=M[f.mat]; if(!m) throw new Error('no paint '+f.mat); const i=Math.max(0,Math.min(m.ramp.length-1,Math.floor(t+0.5)+m.off)), h=m.ramp[i], n=parseInt(h.slice(1),16), al=m.alpha, col=(0xff000000|(n&255)<<16|(n>>8&255)<<8|n>>16)>>>0, db=(f.db||0)+push;
      for(let k=1;k+1<v.length;k++){ const p=v[0],q=v[k],r=v[k+1], ar=(q[0]-p[0])*(r[1]-p[1])-(r[0]-p[0])*(q[1]-p[1]); if(Math.abs(ar)<1e-6) continue; const x0=Math.max(0,Math.floor(Math.min(p[0],q[0],r[0]))), x1=Math.min(W-1,Math.ceil(Math.max(p[0],q[0],r[0]))), y0=Math.max(0,Math.floor(Math.min(p[1],q[1],r[1]))), y1=Math.min(H-1,Math.ceil(Math.max(p[1],q[1],r[1])));
        for(let y=y0;y<=y1;y++){ const py=y+0.5; for(let x=x0;x<=x1;x++){ const px=x+0.5, w0=((q[0]-px)*(r[1]-py)-(r[0]-px)*(q[1]-py))/ar; if(w0<-0.001) continue; const w1=((r[0]-px)*(p[1]-py)-(p[0]-px)*(r[1]-py))/ar; if(w1<-0.001) continue; const w2=1-w0-w1; if(w2<-0.001) continue; const d=w0*p[2]+w1*q[2]+w2*r[2]-db, j=y*W+x; if(d<Z[j]){ Z[j]=d; if(al&&C[j]){ const e=C[j], mx=(s)=>Math.round(((e>>s)&255)*(1-al)+((col>>s)&255)*al); C[j]=(0xff000000|mx(16)<<16|mx(8)<<8|mx(0))>>>0; } else C[j]=col; } } } } }
    return rgba; }
  const optsOf=(o)=>typeof o==='number'?{ elev:o }:(o||{});
  function render(dir,o){ o=Object.assign({},optsOf(o),{ dir }); return paint([[faceList(o),0],[doorFaces(o),0],[waterFaces(o),0]],o); }
  // ==== CRAFT CORE: what the small craft share: seats, a dash, data, the global. For boats (after decks.js) and aircraft (after air.js) ============
  const buildRooms=()=>[], AREAS=[], SEATS=[], ACTS=[], CLEATS=[], EXCL=[], P3_=(p)=>({ x:q3(p[0]), y:q3(p[1]), z:q3(p[2]) }), rect=(x0,y0,x1,y1)=>[[q3(x0),q3(y0)],[q3(x1),q3(y0)],[q3(x1),q3(y1)],[q3(x0),q3(y1)]];
  let _wheel=[];
  const inside=(x,y,poly)=>{ let c=false; for(let i=0,j=poly.length-1;i<poly.length;j=i++){ const a=poly[i], b=poly[j]; if((a[1]>y)!==(b[1]>y)&&x<(b[0]-a[0])*(y-a[1])/(b[1]-a[1])+a[0]) c=!c; } return c; };
  // a soft block: a cushion with cut corners
  const soft=(x0,x1,y0,y1,z0,z1,m,b,c)=>cbox(x0,x1,y0,y1,z0,z1,c==null?0.06:c,m,{ bs:(b||0)-0.4, bt:(b||0)+0.6 });
  // a bench: a box, a cushion, a back on the side(s) named. seats: how many sit. z the floor it stands on
  function bench(o){ o=Object.assign({ h:0.42, bh:0.42, back:'s', c:'cush', base:'shell', seats:2, bt:0.12 },o); const {x0,x1,y0,y1,z}=o, f=[]; f.push(...cbox(x0,x1,y0,y1,z,z+o.h-0.12,0.05,o.base,{ bs:-0.3, bt:0 })); let a=x0,b=x1,c=y0,d=y1; for(const s of o.back){ const q=s==='s'?[x0,x1,y0,y0+o.bt]:s==='n'?[x0,x1,y1-o.bt,y1]:s==='w'?[x0,x0+o.bt,y0,y1]:[x1-o.bt,x1,y0,y1]; f.push(...soft(...q,z+o.h-0.12,z+o.h+o.bh,o.c,-0.1,0.04)); if(s==='s') c=y0+o.bt; if(s==='n') d=y1-o.bt; if(s==='w') a=x0+o.bt; if(s==='e') b=x1-o.bt; }
    const W_=(b-a)>=(d-c), n=o.seats; for(let i=0;i<n;i++){ const g=0.012, q=W_?[lerp(a,b,i/n)+g,lerp(a,b,(i+1)/n)-g,c,d]:[a,b,lerp(c,d,i/n)+g,lerp(c,d,(i+1)/n)-g]; f.push(...soft(...q,z+o.h-0.12,z+o.h,o.c,0.2,0.04)); SEATS.push({ id:(o.id||'seat')+(n>1?'_'+(i+1):''), x:(q[0]+q[1])/2, y:(q[2]+q[3])/2, z:z+o.h, face:{ s:0, n:180, w:90, e:270 }[o.back[0]]||0 }); } return f; }
  // one chair on a post; face: 1 looks at the bow
  function chair(o){ o=Object.assign({ w:0.52, d:0.50, h:0.48, bh:0.55, face:1, c:'cush', post:1 },o); const {x,y,z,w,d,h}=o, f=[], s=o.face; if(o.post) f.push(...cyl([x,y,z],[x,y,z+h-0.12],0.07,0.07,6,'steel',0)); else f.push(...cbox(x-w/2+0.03,x+w/2-0.03,y-d/2+0.03,y+d/2-0.03,z,z+h-0.12,0.05,'shell',{ bs:-0.4 })); f.push(...soft(x-w/2,x+w/2,y-d/2,y+d/2,z+h-0.12,z+h,o.c,0.2)); const y0=s>0?y-d/2:y+d/2-0.12; f.push(...soft(x-w/2,x+w/2,y0,y0+0.12,z+h,z+h+o.bh,o.c,-0.1,0.04)); if(o.id) SEATS.push({ id:o.id, x, y, z:z+h, face:s>0?0:180 }); return f; }
  // a dash that leans to the one who sits aft of it: x0..x1, y the after face's foot, z floor; screens lit
  function dash(o){ o=Object.assign({ d:0.45, h:0.92, lean:0.22, m:'shell', n:2 },o); const {x0,x1,y,z,h,d,lean}=o, f=[], q=(x,yy,zz)=>[x,yy,zz]; fc(f,[q(x0,y,z),q(x1,y,z),q(x1,y,z+h-lean),q(x0,y,z+h-lean)],o.m,-0.5,0,[0,-1,0]); fc(f,[q(x0,y,z+h-lean),q(x1,y,z+h-lean),q(x1,y+d*0.7,z+h),q(x0,y+d*0.7,z+h)],'iron',0.8,0,[0,-1,1]); fc(f,[q(x0,y+d*0.7,z+h),q(x1,y+d*0.7,z+h),q(x1,y+d,z+h-0.04),q(x0,y+d,z+h-0.04)],o.m,0.5,0,[0,0,1]); fc(f,[q(x0,y+d,z),q(x1,y+d,z),q(x1,y+d,z+h-0.04),q(x0,y+d,z+h-0.04)],o.m,-0.3,0,[0,1,0]); for(const [x,s] of [[x0,-1],[x1,1]]) fc(f,[q(x,y,z),q(x,y+d,z),q(x,y+d,z+h-0.04),q(x,y+d*0.7,z+h),q(x,y,z+h-lean)],o.m,-0.2,0,[s,0,0]);
    const w=(x1-x0)/o.n; for(let i=0;i<o.n;i++){ const a=x0+w*i+w*0.14, b=x0+w*(i+1)-w*0.14, L_=(x,t)=>[x,y+d*0.7*t,z+h-lean+lean*t+0.006]; fc(f,[L_(a,0.22),L_(b,0.22),L_(b,0.86),L_(a,0.86)],'glas',2.2,0.03,[0,-1,1]); } return f; }
  // a raked pane from P (foot) to Q (head), solid as all the fleet's glass is; frame round it
  function pane(a,b,c,d,o){ o=o||{}; const f=[], want=o.want; fc(f,[a,b,c,d],o.m||'win',o.b||0.4,0.01,want); const E=[[a,b],[b,c],[c,d],[d,a]]; for(const [p,q] of E) f.push(...tube(p,q,o.r||0.018,o.fm||'steel',0.6)); return f; }
  // a small mooring cleat; a fender; a coiled line
  function cleat(id,x,y,z){ const f=[]; for(const d of [-0.05,0.05]) f.push(...tube([x,y+d,z],[x,y+d,z+0.05],0.012,'steel',0.4)); f.push(...tube([x,y-0.11,z+0.055],[x,y+0.11,z+0.055],0.014,'steel',1)); add(f); CLEATS.push({ id, type:'cleat', pos:[x,y,z+0.05].map(q3) }); }
  function setWheel(w){ META.wheel=w; _wheel=wheelFaces(w).map(f=>Object.assign(f,{ mat:({ rm_metal:'steel', rm_dark:'iron', rm_wood:'iron' })[f.mat]||'iron' })); stamp(_wheel,'hull','fit',false,1); for(const f of _wheel) F.push(f); }
  // ---- the data and the global: same names as a ship's -----------------------------------------------------------
  const AIR_=META.kind==='aircraft', FRAME=AIR_?'metres; +x starboard, +y nose, +z up; origin on the ground under the mast; polygons counter-clockwise seen from above':'metres; +x starboard, +y bow, +z up; origin amidships, keel bottom, centreline; polygons counter-clockwise seen from above';
  let _geo=null, _walk=null;
  function geometry(){ if(_geo) return _geo; const gate={}, shows={}; for(const [k,,lift] of META.cuts||[['cockpit','',[]]]){ gate[k]=lift.slice(); shows[k]=null; } const states={}; for(const p of PARTS) states[p.group||p.state]='0..1 ('+(p.note||p.id)+')';
    const r=WHEEL_GEO.rake*DEG, Wh=META.wheel; return _geo={ schema:'hidden-harbours/hull-geometry@1', rig:META.rig+'.js', exportSymbol:META.sym, hull:META.hull, units:'metres', frame:FRAME, ids:Object.assign({},LV), roles:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice(), dwlZ:DWL, levels:META.levels||[{ id:'hull', deck:Object.keys(gate)[0], lv:'hull', sole:q3(META.sole||0), ceil:null, kind:'open', soleZ:q3(META.sole||0), ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'open' } }],
      cutaway:{ ghost:JSON.parse(JSON.stringify(gate)), gate, shows, note:(AIR_?'an aircraft':'an open craft')+': a key that lifts nothing has only sky over it; one that lifts top takes the roof off' }, parts:(Wh?[{ id:'wheel', group:'room', tag:1, lv:'hull', ro:'fit', hub:[Wh.x,Wh.y,Wh.z].map(q3), axis:[0,-Math.cos(r),Math.sin(r)].map(q3), rake_deg:WHEEL_GEO.rake, radius:WHEEL_GEO.rad, note:'partFaces(\'wheel\') gives its faces' }]:[]).concat(PARTS.map(p=>{ const o={ id:p.id, group:'tag', of:p.group||null, tag:p.tag, state:p.group||p.state, lv:p.lv||'hull', ro:p.ro||'part', pivot:p.pivot.map(q3), axis:p.axis.map(q3), note:p.note||'' }; if(p.range) o.range=p.range; return o; })), states }; }
  const fitCheck=(tol)=>({ tol:tol==null?0.01:tol, faces:0, vertices:0, outside:0, worst:0, worstAt:null, note:(AIR_?'an aircraft':'an open craft')+': no room faces to check' });
  function walk(){ if(_walk) return _walk; const A=AREAS.map(a=>Object.assign({ holes:[] },a,{ poly:a.poly.map(p=>[q3(p[0]),q3(p[1])]) })), zA=(a,x,y)=>{ if(a.z!=null) return a.z; const r=a.ramp, t=clamp01(((r.axis==='x'?x:y)-r.a0)/(r.a1-r.a0)); return lerp(r.z0,r.z1,t); }, find=(x,y,z)=>A.find(a=>!a.kind&&inside(x,y,a.poly)&&!a.holes.some(h=>inside(x,y,h))&&(z==null||Math.abs(zA(a,x,y)-z)<0.4));
    const miss=[], act=(id,action,label,prompt,at_,more)=>{ let best=null; for(const a of A) if(!a.kind) for(const p of [[at_[0],at_[1]]].concat(a.poly)) for(const t of [0,0.02,0.1,0.25,0.5,0.75]) { const c=a.poly.reduce((s,q)=>[s[0]+q[0]/a.poly.length,s[1]+q[1]/a.poly.length],[0,0]), x=q3(lerp(p[0],c[0],t)), y=q3(lerp(p[1],c[1],t)); if(!inside(x,y,a.poly)||a.holes.some(h=>inside(x,y,h))) continue; const d=Math.hypot(x-at_[0],y-at_[1]); if(!best||d<best.d) best={ d, x, y, a }; } if(!best||best.d>(META.reach||1.3)){ miss.push(id); return null; } return Object.assign({ id, action, label, prompt, at:P3_(at_), reach:{ x:best.x, y:best.y, z:q3(zA(best.a,best.x,best.y)) }, area:best.a.id },more||{}); };
    const I=[]; const H=META.helm, Wh=META.wheel; if(H) I.push(act('helm','enter_helm',H.label||'Helm',H.prompt||'Take the wheel',Wh?[Wh.x,Wh.y,Wh.z]:[H.x,H.y,H.z],{ seat:P3_([H.x,H.y,H.z]) })); for(const s of SEATS) if(s.id!=='helm') I.push(act('seat_'+s.id,'enter_ride',s.label||'Seat','Ride',[s.x,s.y,s.z])); for(const a of ACTS) I.push(act(a.id,a.action,a.label,a.prompt,a.at,a.more));
    const sp=META.spawn, sa=find(sp[0],sp[1],sp[2]), lamps=LAMPS.map(l=>({ id:l.id, kind:l.kind, lv:l.lv, x:q3(l.x), y:q3(l.y), z:q3(l.z), dir:l.dir.map(q3), colour:l.colour, reach:l.reach, pool:!/^(port|star|mast|stern|anchor|pad)$/.test(l.kind) }));
    return _walk={ schema:'hidden-harbours/hull-walk@1', rig:META.rig+'.js', exportSymbol:META.sym, hull:META.hull, label:META.label, kind:META.kind||'open', units:'metres', frame:FRAME, loa_m:q3(L), beam_m:BEAM, DWL, cockpitZ:q3(META.sole), cell:{ W, H:H_CELL, pivot:{ x:cx, y:cy }, pxPerM:PX, defaultElev:DEFAULT_ELEV, order:['N','NE','E','SE','S','SW','W','NW'] }, tags:{ lv:Object.assign({},LV), ro:Object.assign({},RO), ghostRoles:GHOST_ROLES.slice() },
      walk:{ radius:0.23, stepTol:0.34, rule:'A step is legal when the target point is inside an area polygon and outside its holes, and |area z - player z| < stepTol. Ramps interpolate z along their axis between a0 and a1. Polygons are player-centre: already inset by radius. An area with `when` exists only while that part is at its open end.', spawn:{ x:q3(sp[0]), y:q3(sp[1]), area:sa?sa.id:null }, areas:A },
      anchors:Object.assign({ helm:H?P3_([H.x,H.y,H.z]):null, wheel:Wh?P3_([Wh.x,Wh.y,Wh.z]):null, pilot:H?P3_([H.x,(Wh?Wh.y-0.06:H.y+0.3),META.sole]):null, seats:SEATS.map(s=>({ id:s.id, x:q3(s.x), y:q3(s.y), z:q3(s.z), face:s.face })), lamps, nav:Object.fromEntries(lamps.filter(l=>['port','star','mast','stern','anchor'].includes(l.kind)).map(l=>[l.id,{ x:l.x, y:l.y, z:l.z }])) },META.anchors||{}),
      interact:I.filter(Boolean), cleats:CLEATS, washboards:[], _excluded:[{ id:'washboards', of:'washboards', reason:AIR_?'none: an aircraft; one boards by her doors':'none: her side deck is narrower than the walker; one boards over it, or by the ways named in interact' }].concat(EXCL), rock:Object.assign({ frames:8, rollA:3.2, pitchA:1.8, heaveA:1.4, period:3.0 },META.rock), qa:{ fitCheck:fitCheck(), unreached:miss } }; }
  // one layer of a rotor: which 'rotor' | 'tailRotor', mode 'still' | 'slow' | 'fast', frame k
  function layerFaces(which,mode,k){ const R=which==='rotor'?(typeof ROTOR==='undefined'?null:ROTOR):(typeof TAILROTOR==='undefined'?null:TAILROTOR); if(!R) return []; const f=mode==='still'?R.still(which==='rotor'?(R.rest||0)+2*Math.PI*(k||0):0):R[mode](k||0); const p=PARTS.find(q=>q.id===which); return stamp(f,p.lv,p.ro,false,p.tag); }
  // state.spin: 'slow' | 'fast' with state.frame puts the turning layers in the place of the blades at rest; 'none' leaves them off
  function faces_(s){ s=s&&typeof s==='object'?s:{}; let l=faceList(s); if(s.spin){ const T=new Set(PARTS.filter(p=>p.id==='rotor'||p.id==='tailRotor').map(p=>p.tag)); l=l.filter(f=>!T.has(f.tag)); if(s.spin!=='none') l=l.concat(layerFaces('rotor',s.spin,s.frame),layerFaces('tailRotor',s.spin,s.frame)); } return l; }
  function renderCut(dir,key,o){ o=Object.assign({},optsOf(o),{ dir }); const g=geometry().cutaway.gate[key]; if(!g) throw new Error('renderCut: no cut key '+key); const S=new Set(g.map(l=>LV[l])); return paint([[faces_(o).filter(f=>!S.has(f.lv)),0]],o); }
  function cutFaces(key,o){ const S=new Set(geometry().cutaway.gate[key].map(l=>LV[l])); return { outside:faces_(o).filter(f=>!S.has(f.lv)), rooms:[], water:[] }; }
  const H_CELL=H;
  function finish(extra){ const ROCK=Object.assign({ frames:8, rollA:3.2, pitchA:1.8, heaveA:1.4, period:3.0 },META.rock), rock=(i,n)=>{ n=n||ROCK.frames; const a=2*Math.PI*(((i%n)+n)%n)/n; return { roll:ROCK.rollA*Math.sin(a), pitch:ROCK.pitchA*Math.sin(a+Math.PI/2), heave:ROCK.heaveA*Math.sin(a) }; };
    const hull={ id:META.hull, label:META.label, kind:META.kind||'open', faceList:faces_, layerFaces, partFaces, interiorFaces, doorFaces, waterFaces, geometry, matsFor, walk, fitCheck, render:(dir,o)=>{ o=Object.assign({},optsOf(o),{ dir }); return paint([[faces_(o),0]],o); }, renderCut, cutFaces, GAIN, BIAS, LN, BAYER, PX, W, H, pivot:{ x:cx, y:cy }, defaultElev:DEFAULT_ELEV, cell:{ W, H, pivot:{ x:cx, y:cy }, PX, defaultElev:DEFAULT_ELEV }, schemeIds, defaultScheme, DWL, cockpitZ:META.sole, loa:L, DIRS:8, ROCK, rock, SPEC:META.spec };
    const HULLS={ [META.hull]:hull }; root[META.sym]=Object.assign({},hull,{ byId:(i)=>HULLS[i]||null, HULLS, hullIds:[META.hull], defaultHull:META.hull, order:['N','NE','E','SE','S','SW','W','NW'], LV, RO, LEVEL_IDS:LV, GHOST_ROLES, KEYLINE_DEFAULT:false, SCHEMES, WHEEL_GEO, HELM:META.helm, faces:()=>F.concat(...PARTS.map(p=>p.build(0))), YARD:{ META, PARTS, LAMPS, SEATS, AREAS, CLEATS, L, BEAM, half:typeof half==='function'?half:null, SHEER:typeof SHEER==='function'?SHEER:null, Z:{ DWL } }, CRAFT:META.craft||null },extra||{}); }
  // <<<< boat core
  const _sheer=broken(sheerTab), S2=[-1,1], SOLE=META.sole, STEPZ=0.62, BRZ=0.84, Y0=-2.50, Y1=2.50;
  // ==== a hull of two: each has its outer side from the table above and a flat inner side of its own ====
  const INN=broken([[0,0.62],[0.13,0.57],[0.72,0.57],[0.87,0.66],[1,0.885]]), inn=(y)=>INN((y+L/2)/UL), wi=broken([[-2.5,1.10],[1.6,1.10],[2.5,0.98]]);
  const YK=[-3.5,-3.12,-2.76,-2.50,-2.40,-2.30,-2.05,-1.2,0,1.12,1.9,2.2,2.5,2.6,3.10,3.30,3.5], UK=YK.map(y=>(y+L/2)/UL), YC=2.92, YE=3.10;   // the frames; the bow deck's edge at the centre and at the hulls
  const bandLo=(u)=>station(u).zk, bandHi=(y,u)=>bandLo(u)+(y<=-2.299||y>=2.599?0:lerp(0.15,0.095,(y+2.3)/4.9));                                      // the black stripe: tall aft, a blade forward
  const bandIn=(y)=>y<=-2.299||y>=2.599?0:0.035;
  const topZ=(u)=>{ let z=ZT; for(let i=0;i<8;i++) z=SHEER(yAtU(u,z)); return z; };
  const IN=(s,u,z,off)=>[s*(INN(u)-(off||0)),yAtU(u,z),z];
  at('hull','shell');
  for(const s of S2) for(let i=0;i+1<UK.length;i++){ const a=UK[i], b=UK[i+1], ya=YK[i], yb=YK[i+1], za=topZ(a), zb=topZ(b), A=station(a), B=station(b), Zb=DWL+0.075;
    const q=(z0a,z0b,z1a,z1b,m,t,o0,o1)=>{ z0a=Math.min(z0a,za); z1a=Math.min(z1a,za); z0b=Math.min(z0b,zb); z1b=Math.min(z1b,zb); add(fc([],[hp(s,a,z0a,-(o0?o0[0]:0)),hp(s,b,z0b,-(o0?o0[1]:0)),hp(s,b,z1b,-(o1?o1[1]:0)),hp(s,a,z1a,-(o1?o1[0]:0))],m,t,0,[s,0,0.001])); };
    const ka=A.kz, kb=B.kz, ma=lerp(ka,DWL,0.5), mb=lerp(kb,DWL,0.5), d=[bandIn(ya),bandIn(yb)], l0=[bandLo(a),bandLo(b)], h0=[bandHi(ya,a),bandHi(yb,b)];
    q(ka,kb,ma,mb,'boot',-0.4); q(ma,mb,Zb,Zb,'boot',1); q(Zb,Zb,l0[0],l0[1],'hull',HB);
    if(d[0]||d[1]){ q(l0[0],l0[1],h0[0],h0[1],'band',-2.2,null,d); q(h0[0],h0[1],h0[0]+0.001,h0[1]+0.001,'band',-2,d,null); }
    q(h0[0],h0[1],za,zb,'hull',HB+0.1);
    // the inner side: up to the deck forward and aft, up to the well's floor between; what lies back in the tunnel is dark
    const ym=(ya+yb)/2, mouth=ym>YC-0.10||ym<-2.95, ta=ym>YC-0.3?za:ym<Y0?Math.min(za,STEPZ):SOLE-0.03, tb=ym>YC-0.3?zb:ym<Y0?Math.min(zb,STEPZ):SOLE-0.03, w=[-s,0,0.001], Zi=mouth?Zb:DWL, M=mouth?'hull':'iron', t=mouth?HB-0.6:-2.5;
    add(fc([],[IN(s,a,Zi),IN(s,b,Zi),IN(s,b,tb),IN(s,a,ta)],M,t,0,w)); add(fc([],[IN(s,a,ma),IN(s,b,mb),IN(s,b,Zi),IN(s,a,Zi)],mouth?'boot':'iron',mouth?-0.6:-2.5,0,w)); add(fc([],[hp(s,a,ka),hp(s,b,kb),IN(s,b,mb),IN(s,a,ma)],'boot',-0.8,0,[-s,0,-0.5])); }
  for(const s of S2){ const zt=topZ(1), zs=[station(1).kz,DWL-0.05,DWL+0.075,station(1).zk,zt], zq=[station(0).kz,DWL-0.05,DWL+0.075,STEPZ];                               // the cut bow, the flat stern
    for(let k=0;k<4;k++) add(fc([],[IN(s,1,zs[k]),hp(s,1,zs[k]),hp(s,1,zs[k+1]),IN(s,1,zs[k+1])],k<2?'boot':'hull',HB+0.8,0,[0,1,0])); for(let k=0;k<3;k++) add(fc([],[IN(s,0,zq[k]),hp(s,0,zq[k]),hp(s,0,zq[k+1]),IN(s,0,zq[k+1])],k<2?'boot':'hull',k<2?0:HB,0,[0,-1,0])); }
  // ==== the tunnel: its dark mouths, and its roof ====
  const DK=(y)=>SHEER(y), ye=(x)=>lerp(YC,YE,Math.abs(x)/inn(YE)), xE=inn(YE);
  at('hull','shell'); for(const s of S2){ const f=(o,z)=>[[0,YC-o,DK(YC)-z],[s*(xE+o*0.2),YE-o,DK(YE)-z]], A=f(0,0), B=f(0,0.11), C=f(0.09,0.11), D=[[0,YC-0.09,DWL+0.02],[s*xE,YE-0.09,DWL+0.02]];
    add(fc([],[A[0],A[1],B[1],B[0]],'shell',0.1,0.01,[0,1,0])); add(fc([],[B[0],B[1],C[1],C[0]],'iron',-2.5,0,[0,0,-1])); add(fc([],[C[0],C[1],D[1],D[0]],'iron',-4,0,[0,1,0])); }
  const BY=-3.00; add(pY([],-1,BY,-0.62,0.62,BRZ-0.10,BRZ,'shell',0.1,0.01)); add(pZ([],-1,BRZ-0.10,-0.62,0.62,BY,BY+0.08,'iron',-2.5)); add(pY([],-1,BY+0.08,-0.62,0.62,DWL+0.02,BRZ-0.10,'iron',-4)); add(pZ([],-1,SOLE-0.04,-0.60,0.60,BY+0.08,YC-0.09,'iron',-3));
  // ==== decks: the bow deck from hull to hull, the horns, the sides, the bathing steps and the bridge between them ====
  at('hull','floor');
  for(const s of S2){ const o=(y)=>[s*half(y,DK(y)),y,DK(y)], n=(y)=>[s*inn(y),y,DK(y)]; add(fc([],[[0,Y1,DK(Y1)],o(Y1),o(YE),n(YE),[0,YC,DK(YC)]],'shell',0.2,0,[0,0,1]));
    const uh=(YE+L/2)/UL, hz=(u,f)=>{ const z=topZ(u); return f?hp(s,u,z):IN(s,u,z); }; const U=UK.filter(u=>u>=uh-1e-6); add(fc([],[o(YE),hz(U[1],1),hz(U[1],0),n(YE)],'shell',0.6,0,[0,0,1])); for(let i=1;i+1<U.length;i++) add(fc([],[hz(U[i],1),hz(U[i+1],1),hz(U[i+1],0),hz(U[i],0)],'shell',0.6,0,[0,0,1]));
    // the side deck, one flat plane folded down at the quarter
    const ys=[-2.76,-2.40,-1.2,0,1.12,1.9,Y1]; for(let i=0;i+1<ys.length;i++){ const a=ys[i], b=ys[i+1]; add(fc([],[o(a),o(b),[s*wi(b),b,DK(b)-0.015],[s*wi(a),a,i?DK(a)-0.015:STEPZ]],'shell',i?0.2:0.5,0,[0,0,1])); if(i) add(fc([],[[s*wi(a),a,DK(a)-0.015],[s*wi(b),b,DK(b)-0.015],[s*wi(b),b,SOLE],[s*wi(a),a,SOLE]],'shell',-0.7,0,[-s,0,0])); }
    add(fc([],[[s*wi(-2.4),-2.40,DK(-2.4)-0.015],[s*wi(-2.4),-2.76,STEPZ],[s*wi(-2.4),Y0,STEPZ],[s*wi(-2.4),Y0,SOLE],[s*wi(-2.4),-2.40,SOLE]],'shell',-0.6,0,[-s,0,0]));
    // the bathing step: teak in a pale rim
    const st=(y,d)=>[s*(half(y,STEPZ)-d),y,STEPZ], si=(y,d)=>[s*(inn(y)+d),y,STEPZ]; add(fc([],[hp(s,0,STEPZ),st(-3.12,0),st(-2.76,0),[s*half(-2.76,STEPZ),Y0,STEPZ],si(Y0,0),si(-2.76,0),IN(s,0,STEPZ)],'shell',0.2,0,[0,0,1]));
    const e=0.004; add(fc([],[[s*(half(-3.38,STEPZ)-0.07),-3.38,STEPZ+e],[s*(half(-2.8,STEPZ)-0.07),-2.80,STEPZ+e],[s*(inn(-2.8)+0.07),-2.80,STEPZ+e],[s*(inn(-3.38)+0.07),-3.38,STEPZ+e]],'teak',0,0.01,[0,0,1])); }
  add(pZ([],1,BRZ,-0.62,0.62,BY,Y0,'shell',0.2)); add(pY([],1,Y0,-0.62,0.62,STEPZ,BRZ,'shell',-0.4)); add(pZ([],1,BRZ+0.004,-0.54,0.54,BY+0.07,Y0-0.03,'teak',0,0.01)); for(const s of S2) add(pX([],s,s*0.62,BY,Y0,STEPZ,BRZ,'shell',-0.2));
  // the well
  add(fc([],[[-wi(Y0),Y0,SOLE],[wi(Y0),Y0,SOLE],[wi(1.6),1.6,SOLE],[wi(Y1),Y1,SOLE],[-wi(Y1),Y1,SOLE],[-wi(1.6),1.6,SOLE]],'teak',-0.1,0,[0,0,1])); for(let i=-3;i<=3;i++) add(pZ([],1,SOLE+0.004,i*0.28-0.024,i*0.28+0.024,Y0,Y1,'teak',-1.0,0.01));
  at('hull','lining'); add(pY([],1,Y0,-1.10,1.10,SOLE,STEPZ,'shell',-0.4)); add(pY([],-1,Y1,-wi(Y1),wi(Y1),SOLE,DK(Y1),'shell',-0.7));
  // ==== lounges ====
  // a solid between two outlines of one count; a cushion with its edge folded over
  const slab=(P,z0,Q_,z1,m,bs,bt,o)=>{ const f=[], n=P.length, c=[0,1].map(k=>P.reduce((t,p)=>t+p[k]/n,0)); for(let i=0;i<n;i++){ const j=(i+1)%n, a=P[i], b=P[j]; let w=[b[1]-a[1],a[0]-b[0],0]; if(w[0]*((a[0]+b[0])/2-c[0])+w[1]*((a[1]+b[1])/2-c[1])<0) w=vm(w,-1); fc(f,[[...a,z0],[...b,z0],[...Q_[j],z1],[...Q_[i],z1]],m,bs,o&&o.db,w); } fc(f,Q_.map(p=>[...p,z1]),(o&&o.mt)||m,bt,o&&o.db,[0,0,1]); return f; };
  const inset=(P,d)=>{ const n=P.length, c=[0,1].map(k=>P.reduce((t,p)=>t+p[k]/n,0)); return P.map(p=>{ const v=[c[0]-p[0],c[1]-p[1]]; return [p[0]+Math.sign(v[0])*Math.min(d,Math.abs(v[0])*0.6),p[1]+Math.sign(v[1])*Math.min(d,Math.abs(v[1])*0.6)]; }); };
  const cushion=(P,z0,z1,m,b)=>{ const Q_=inset(P,0.035); return slab(P,z0,P,z1-0.035,m,b-0.5,b).concat(slab(P,z1-0.035,Q_,z1,m,b+0.2,b+0.6)); };
  const R4=(x0,x1,y0,y1)=>[[x0,y0],[x1,y0],[x1,y1],[x0,y1]], SEAT=SOLE+0.42, BACK=1.23, seat=(id,x,y,face,label)=>SEATS.push({ id, x, y, z:SEAT, face, label });
  at('hull','fit');
  { // aft: an L, across the stern and up the port side, and a small table one can walk round
    const c='cush2'; add(slab(R4(-1.10,0.44,Y0,-1.98),SOLE,R4(-1.10,0.44,Y0,-1.94),SEAT-0.11,'shell',-0.4,0)); add(slab(R4(-1.10,-0.60,-1.98,-0.86),SOLE,R4(-1.10,-0.56,-1.98,-0.82),SEAT-0.11,'shell',-0.4,0));
    add(cushion(R4(-0.96,-0.50,-2.34,-1.93),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.48,-0.03,-2.34,-1.93),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.01,0.44,-2.34,-1.93),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.96,-0.55,-1.91,-1.37),SEAT-0.11,SEAT,c,0.2)); add(cushion(R4(-0.96,-0.55,-1.35,-0.81),SEAT-0.11,SEAT,c,0.2));
    for(const [a,b] of [[-1.10,-0.48],[-0.48,0.44]]) add(slab(R4(a,b,-2.50,-2.32),SEAT-0.08,R4(a+0.02,b-0.02,-2.50,-2.40),BACK,c,-0.1,0.5)); for(const [a,b] of [[-2.32,-1.58],[-1.58,-0.84]]) add(slab(R4(-1.12,-0.94,a,b),SEAT-0.08,R4(-1.13,-1.02,a+0.02,b-0.06),BACK,c,-0.1,0.5));
    add(pY([],-1,Y0-0.004,-1.10,0.46,STEPZ,1.06,'shell',0)); add(slab(R4(0.44,0.49,Y0,-1.92),SOLE,R4(0.44,0.49,Y0,-1.95),1.06,'shell',0,0.4));
    const T=[[-0.02,-1.36],[0.08,-1.44],[0.36,-1.44],[0.36,-1.00],[0.26,-0.92],[-0.02,-0.92]]; add(cyl([0.17,-1.18,SOLE],[0.17,-1.18,SOLE+0.42],0.05,0.05,5,'steel',0)); add(slab(T,SOLE+0.42,T,SOLE+0.46,'iron',0.6,0)); add(slab(inset(T,0.03),SOLE+0.46,inset(T,0.03),SOLE+0.462,'shell',0,0,{ db:0.01 }));
    seat('aft_1',-0.73,-2.12,0,'After seat'); seat('aft_2',-0.255,-2.12,0,'After seat'); seat('aft_3',0.215,-2.12,0,'After seat'); seat('side_1',-0.75,-1.64,90,'Side seat'); seat('side_2',-0.75,-1.08,90,'Side seat'); }
  { // forward: a U that opens to the wheel; its back is left out in the middle, the way up to the bow deck
    const c='cush2', g=0.33; for(const s of S2){ const m=(P)=>P.map(p=>[s*p[0],p[1]]);
      add(slab(m([[0.64,1.55],[1.10,1.55],[1.10,1.95],[0.64,1.95]]),SOLE,m([[0.60,1.51],[1.10,1.51],[1.10,1.95],[0.60,1.95]]),SEAT-0.11,'shell',-0.4,0));
      add(cushion(m([[0.59,1.50],[0.97,1.50],[0.95,1.92],[0.59,1.92]]),SEAT-0.11,SEAT,c,0.2)); add(cushion(m([[g+0.02,1.94],[0.95,1.94],[0.90,2.36],[g+0.02,2.36]]),SEAT-0.11,SEAT,c,0.2));
      add(slab(m([[0.95,1.52],[1.12,1.52],[1.06,2.03],[0.91,2.03]]),SEAT-0.08,m([[1.03,1.60],[1.13,1.60],[1.08,2.03],[1.00,2.03]]),BACK+0.03,c,-0.1,0.5)); add(slab(m([[0.91,2.05],[1.06,2.05],[1.00,2.53],[0.84,2.34]]),SEAT-0.08,m([[1.00,2.05],[1.08,2.05],[1.01,2.54],[0.91,2.44]]),BACK+0.03,c,-0.1,0.5));
      add(slab(m([[g+0.02,2.34],[0.84,2.34],[0.98,2.53],[g+0.02,2.53]]),SEAT-0.08,m([[g+0.04,2.44],[0.915,2.44],[1.012,2.54],[g+0.04,2.54]]),BACK+0.03,c,-0.1,0.5));
      const id=s<0?'port':'star'; seat('fore_'+id+'_1',s*0.77,1.71,s<0?90:270,'Fore seat'); seat('fore_'+id+'_2',s*0.62,2.15,180,'Fore seat'); }
    add(slab(R4(-0.96,0.96,1.98,Y1),SOLE,R4(-0.96,0.96,1.94,Y1),SEAT-0.11,'shell',-0.4,0)); add(cushion(R4(-g,g,1.94,2.30),SEAT-0.11,SEAT,c,0.2)); add(box(-g-0.03,g+0.03,2.30,Y1,SEAT-0.11,SEAT,'padg',{ bs:-0.4, bt:0 })); }
  // ==== amidships: two chairs, a low folded console, the wheel ====
  for(const [id,x] of [['mate',-0.26],['helm',0.26]]){ const z=SOLE, y=0.12; add(cbox(x-0.13,x+0.13,y-0.12,y+0.14,z,z+0.03,0.04,'iron',{ bs:0, bt:-0.6 })); add(cyl([x,y,z+0.03],[x,y,z+0.36],0.06,0.05,5,'steel',0)); add(slab(R4(x-0.16,x+0.16,y-0.16,y+0.16),z+0.33,R4(x-0.225,x+0.225,y-0.22,y+0.22),z+0.40,'iron',0.4,0.5));
    add(cushion(R4(x-0.23,x+0.23,y-0.17,y+0.24),z+0.39,z+0.51,'cush2',0.2)); const B=(w0,w1,a,b,c,d,z0,z1,m,bs,bt)=>add(slab(R4(x-w0,x+w0,y-a,y-b),z+z0,R4(x-w1,x+w1,y-c,y-d),z+z1,m,bs,bt)); B(0.225,0.225,0.25,0.13,0.31,0.21,0.42,0.75,'cush2',-0.1,-0.1); B(0.225,0.16,0.31,0.21,0.35,0.26,0.75,0.95,'cush2',0,0.6); B(0.18,0.18,0.275,0.25,0.335,0.31,0.36,0.72,'iron',0.6,1);
    SEATS.push({ id, x, y, z:z+0.51, face:0, label:id==='mate'?'Second chair':'Helm' }); }
  { const R0=[[0,0.58],[0.47,0.58],[0.52,0.72],[0.32,1.01],[0,1.01]], R2=[[0,0.80],[0.42,0.80],[0.475,0.82],[0.30,0.965],[0,0.965]], zt=1.255; add(loft([ringOf(R0,SOLE),ringOf(R0,1.07),ringOf(R2,zt)],[['shell',-0.3],(i)=>i===0?['iron',0.7]:['shell',0.3]])); add(lid(R2,zt,'iron',-1.2));
    const D=(x,t)=>[x,lerp(0.58,0.80,t),lerp(1.07,zt,t)+0.005]; for(const [a,b] of [[-0.40,-0.06],[0.06,0.12],[0.40,0.46]]) add(fc([],[D(a,0.24),D(b,0.24),D(b,0.84),D(a,0.84)],'glas',2.2,0.03,[0,-1,1]));
    add(pY([],1,1.014,-0.30,0.30,0.80,0.85,'accent',0.6,0.01)); add(pY([],1,1.014,-0.22,0.22,0.56,0.74,'iron',0.4,0.01)); }
  for(const s of S2) add(box(Math.min(s*0.505,s*0.60),Math.max(s*0.505,s*0.60),0.52,0.96,SOLE,SOLE+0.03,'iron',{ bs:0, bt:-1 }));                     // the plates the struts stand on
  setWheel({ x:0.26, y:0.54, z:SOLE+0.79 });
  // what shows in the seams between the backs: their own colour, darker, not the white behind
  at('hull','fit'); add(pY([],1,-2.46,-1.08,0.42,SEAT,BACK-0.01,'cush2',-1.0)); add(pX([],1,-1.07,-2.32,-0.92,SEAT,BACK-0.01,'cush2',-1.0)); for(const s of S2) add(pX([],-s,s*1.045,1.94,2.14,SEAT,BACK+0.02,'cush2',-1.0));
  // ==== people's things ====
  { // a striped blanket over the back of the after seat
    const f=[], y0=-2.512, zt=BACK+0.012, B=(a,b,m,o)=>{ fc(f,[[a,y0-o,0.93],[b,y0-o,0.93],[b,y0-o,zt+o],[a,y0-o,zt+o]],m,0.3,0.01+o,[0,-1,0]); fc(f,[[a,y0-o,zt+o],[b,y0-o,zt+o],[b,-2.39+o,zt+o],[a,-2.39+o,zt+o]],m,0,0.01+o,[0,0,1]); fc(f,[[a,-2.39+o,zt+o],[b,-2.39+o,zt+o],[b,-2.335+o,0.98],[a,-2.335+o,0.98]],m,0.3,0.01+o,[0,1,0.2]); }; B(0.08,0.41,'wool',0); B(0.14,0.20,'cush',0.006); B(0.29,0.35,'cush',0.006); add(f); }
  { // a chart and two mugs on the table
    const z=SOLE+0.466, Q4=(P,m,b,d)=>add(fc([],P.map(p=>[p[0],p[1],z+d]),m,b,0.01+d,[0,0,1])); Q4([[0.02,-1.38],[0.26,-1.41],[0.28,-1.13],[0.04,-1.10]],'cush',-0.6,0); Q4([[0.02,-1.38],[0.17,-1.40],[0.12,-1.24],[0.03,-1.22]],'cush2',0.4,0.004);
    add(cyl([0.27,-1.02,z],[0.27,-1.02,z+0.10],0.055,0.055,5,'wool',0.6,{ bc:0.6 })); add(cyl([0.06,-1.00,z],[0.06,-1.00,z+0.10],0.055,0.055,5,'wool',0.6,{ bc:0.6 })); }
  // an oilskin over the back of the second chair
  add(slab(R4(-0.47,-0.05,-0.25,-0.05),SOLE+0.56,R4(-0.42,-0.10,-0.27,-0.12),SOLE+0.965,'oil',0,0.2));
  // ==== the roof: t 1 swings the struts down, the roof lies flat over the wheel and the screen folds forward ====
  const HR=[[0,-0.94],[0.72,-1.06],[0.97,-0.40],[0.78,0.96],[0,1.20]], FT=[0.80,0.94], ZR=2.40, ZS=1.476, a0=Math.atan2(ZR-FT[1],-0.02-FT[0]), LS=Math.hypot(ZR-FT[1],-0.02-FT[0]), a1=Math.PI-Math.asin((ZS-FT[1])/LS);
  const lens=(x,y,z,w,d,h,m,b)=>cbox(x-w/2,x+w/2,y-d/2,y+d/2,z,z+h,0.015,m,{ bs:b, bt:b });
  part({ id:'roof', lv:'top', ro:'roof', pivot:[0,FT[0],FT[1]], axis:[1,0,0], range:[0,q3((a1-a0)/DEG)], note:'the roof, its two struts and the screen: 0 up, 1 swung down flat over the wheel for the garage', build:(t)=>{ const f=[], an=lerp(a0,a1,t), hy=FT[0]+Math.cos(an)*LS, zr=FT[1]+Math.sin(an)*LS, dy=-0.10*t, G=HR.map(p=>[p[0],p[1]+dy]), z1=zr+0.056, P2=(s,l)=>l.map(p=>[s*p[0],p[1]+dy,z1+(p[2]||0.002)]);
      for(const s of S2){ const P=(y,z,x)=>[s*x,y,z], a=[P(FT[0]-0.24,SOLE+0.02,0.520),P(FT[0]+0.12,SOLE+0.02,0.520),P(hy+0.15,zr+0.01,0.67),P(hy-0.15,zr+0.01,0.67)], b=a.map(p=>[p[0]+s*0.065,p[1],p[2]]); fc(f,a,'iron',0,0,[-s,0,0]); fc(f,b,'iron',0.6,0,[s,0,0]); fc(f,[a[1],a[2],b[2],b[1]],'iron',1.0,0,[0,1,0.4]); fc(f,[a[0],a[3],b[3],b[0]],'iron',3.2,0,[0,-1,-0.4]); }
      f.push(...loft([[-0.14,0],[0,0.018],[0,0.042],[-0.06,0.056]].map(([o,u])=>ringOf(offs(G,o),zr+u)),[['iron',-1],['iron',1.4],['iron',0]])); f.push(...lid(offs(G,-0.13),zr,'iron',-1)); f.push(...lid(offs(G,-0.06),z1,'iron',-2.4));
      // two long dark panes with a spine between them
      for(const s of S2){ fc(f,P2(s,[[0.07,-0.76],[0.58,-0.845],[0.755,-0.38],[0.61,0.76],[0.07,0.93]]),'glas',-4.0,0.01,[0,0,1]); }
      // the white light on its stalk (it folds aft); two small lamps under the roof
      { const y=-0.94+dy, q=t*Math.PI/2, e=[0,y-0.02-Math.sin(q)*0.24,zr+0.028+Math.cos(q)*0.30]; f.push(...tube([0,y+0.06,zr+0.03],[0,y-0.02,zr+0.03],0.02,'steel',0.4),...tube([0,y-0.02,zr+0.03],e,0.018,'steel',0.6)); f.push(...lens(0,e[1],e[2]-(t>0.5?0.03:0),0.09,0.09,0.075,'glow',1)); }
      for(const s of S2){ f.push(...box(s*0.34-0.07,s*0.34+0.07,0.25+dy,0.39+dy,zr-0.012,zr,'steel',{ bot:1 })); fc(f,[[s*0.34-0.05,0.27+dy,zr-0.014],[s*0.34+0.05,0.27+dy,zr-0.014],[s*0.34+0.05,0.37+dy,zr-0.014],[s*0.34-0.05,0.37+dy,zr-0.014]],'glow',1,0.02,[0,0,-1]); }
      return f; } });
  part({ id:'screen', group:'roof', state:'roof', lv:'hull', ro:'part', pivot:[0,0.95,1.26], axis:[1,0,0], range:[0,-120], note:'the screen, folded forward with the roof', build:(t)=>{ const f=[], z0=1.250, A=[[0,0.965],[0.30,0.965],[0.475,0.82],[0.49,0.56]], up=[[0,0.70,1.54],[0.27,0.70,1.54],[0.42,0.53,1.47],[0.49,0.56,z0]], dn=[[0,1.24,1.21],[0.30,1.24,1.21],[0.50,1.04,1.23],[0.49,0.56,z0]], B=up.map((p,i)=>[0,1,2].map(k=>lerp(p[k],dn[i][k],t)));
      for(const s of S2){ const m=(p)=>[s*p[0],p[1],p[2]==null?z0:p[2]]; fc(f,[A[0],A[1],B[1],B[0]].map(m),'glas',-1.8,0.02,[0,1,0.4]); fc(f,[A[1],A[2],B[2],B[1]].map(m),'glas',-1.6,0.02,[s,1,0.4]); fc(f,[A[2],A[3],B[2]].map(m),'glas',-1.4,0.02,[s,0,0.4]); f.push(...tube(m(B[0]),m(B[1]),0.014,'steel',1,0.03),...tube(m(B[1]),m(B[2]),0.014,'steel',1,0.03),...tube(m(B[2]),m(B[3]),0.014,'steel',0.6,0.03),...tube(m(A[1]),m(B[1]),0.012,'steel',0.2,0.03)); } return f; } });
  // ==== fittings ====
  at('hull','floor');
  // the bow deck's grey tread, cut to the notch, and the locker's lid in the middle of it
  for(const s of S2){ const Z=(x,y)=>[s*x,y,DK(y)+0.004]; add(fc([],[Z(0.30,2.60),Z(0.90,2.60),Z(0.93,2.72),Z(0.87,2.97),Z(0.30,2.88)],'padg',0,0.01,[0,0,1])); add(fc([],[Z(0,2.60),Z(0.24,2.60),Z(0.24,2.84),Z(0,2.80)],'shell',-0.8,0.01,[0,0,1])); }
  { const x=-0.62, y=2.77, z=DK(y)+0.004, k=0.14; at('hull','fit'); add(cyl([x,y,z],[x,y,z+0.06],k,k*0.92,10,'cush',-0.5,{ bc:-0.2 })); add(fc([],ngon(8,k*0.46,(a,b)=>[x+a,y+b,z+0.064]),'teak',-2.2,0.02,[0,0,1])); }                     // a coiled line by the port bow cleat
  for(const s of S2){ const n=s<0?'port':'star', base=(x,y,z)=>add(cbox(x-0.05,x+0.05,y-0.15,y+0.15,z,z+0.012,0.03,'iron',{ bs:0, bt:-1.4, db:0.005 }));
    at('hull','trim'); for(const [id,x,y] of [['bow_',0.965,2.99],['spring_',1.19,0.45],['quarter_',1.19,-2.18]]){ base(s*x,y,DK(y)); cleat(id+n,s*x,y,DK(y)+0.012); }
    add(onSkin(s,-2.40,3.30,(y)=>SHEER(y)-0.075,(y)=>SHEER(y),0.006,'accent',0.5,0,{ step:0.6 }));
    // a grey tread on the side deck, where one steps over the side
    { const a=-0.80, b=-0.12, e=0.004; add(fc([],[[s*1.14,a,DK(a)+e-0.004],[s*1.25,a,DK(a)+e],[s*1.25,b,DK(b)+e],[s*1.14,b,DK(b)+e-0.004]],'padg',0,0.015,[0,0,1])); }
    // the outlet of the drive in each stern
    add(pY([],-1,-3.504,s<0?-1.06:0.74,s<0?-0.74:1.06,0.50,0.585,'iron',-2,0.02)); }
  // lamps: the side lights stand on the hulls, the white light on the roof
  { const nav=(id,k,p,d,m,b,o)=>{ at('hull','trim'); if(!o) add(lens(p[0],p[1],p[2]-0.035,0.09,0.15,0.075,m,b)); LAMPS.push(Object.assign({ id, kind:k, x:p[0], y:p[1], z:p[2], dir:d, lv:'hull', colour:LAMP_COL[k], reach:LAMP_R[k], part:null },o)); };
    nav('nav_port','port',[-1.09,2.32,DK(2.32)+0.035],[-1,0.4,0],'glowN',-9); nav('nav_star','star',[1.09,2.32,DK(2.32)+0.035],[1,0.4,0],'glowN',9); nav('nav_stern','stern',[0,-2.53,1.02],[0,-1,0],'glow',1); nav('nav_mast','mast',[0,-0.96,ZR+0.365],[0,1,0],'glow',1,{ lv:'top', part:'roof' }); for(const s of S2) nav('roof_'+(s<0?'port':'star'),'down',[s*0.34,0.32,ZR-0.02],[0,0,-1],'glow',1,{ lv:'top', part:'roof', reach:2.6 });
    for(const s of S2){ const n=s<0?'port':'star'; lamp('foot_'+n,'step',[s*0.618,1.72,SOLE+0.17],{ lv:'hull', n:[-s,0,0], dir:[-s,0,-0.4], reach:1.0 }); lamp('step_'+n,'step',[s*0.82,Y0-0.004,s<0?STEPZ+0.16:SOLE+0.07],{ lv:'hull', n:[0,s<0?-1:1,0], dir:[0,s<0?-1:1,-0.4], reach:1.0 }); } lamp('foot_aft','step',[-0.20,-1.955,SOLE+0.17],{ lv:'hull', n:[0,1,0], dir:[0,1,-0.4], reach:1.0 }); }
  // where one walks
  const stepP=(s)=>[[0.85,-3.27],[1.00,-3.27],[1.00,-2.95],[0.87,-2.80],[0.87,s>0?-2.45:-2.73]].concat(s>0?[[0.72,-2.45],[0.72,-2.73]]:[],[[0.64,-2.73],[0.64,-2.77],[0.85,-2.77]]), flip=(P)=>P.map(p=>[-p[0],p[1]]).reverse();
  AREAS.push({ id:'way_in', cut:'cockpit', z:SOLE, poly:rect(0.72,-2.48,0.87,-1.68), note:'inside the gap at the starboard quarter' },
    { id:'well_aft', cut:'cabin', z:SOLE, headroom:1.9, poly:[[-0.32,-1.70],[0.87,-1.70],[0.87,-0.47],[-0.87,-0.47],[-0.87,-0.58],[-0.32,-0.58]], holes:[rect(-0.23,-1.65,0.58,-0.70)], note:'the floor of the after lounge, round the table and behind the chairs' },
    { id:'pass_star', cut:'cabin', z:SOLE, headroom:1.9, poly:rect(0.80,-0.50,0.87,1.26), note:'past the wheel to starboard' }, { id:'pass_port', cut:'cabin', z:SOLE, headroom:1.9, poly:rect(-0.87,-0.50,-0.80,1.26), note:'past the wheel to port' },
    { id:'well_fore', cut:'cabin', z:SOLE, poly:[[-0.87,1.23],[0.87,1.23],[0.87,1.27],[0.36,1.27],[0.36,1.71],[-0.36,1.71],[-0.36,1.27],[-0.87,1.27]], note:'before the wheel, in among the fore seats' },
    { id:'bow_step', cut:'cabin', kind:'stair', ramp:{ axis:'y', a0:1.62, a1:2.52, z0:SOLE, z1:q3(DK(2.6)) }, zMid:q3((SOLE+DK(2.6))/2), cutLo:'cabin', cutHi:'deck', poly:rect(-0.10,1.60,0.10,2.58), note:'up over the middle of the fore seat, where its back is left out' },
    { id:'bow_deck', cut:'deck', z:q3(DK(2.6)), poly:[[-0.16,2.54],[0.16,2.54],[0.36,2.67],[0.86,2.74],[0.80,2.86],[0.62,2.82],[0,2.69],[-0.24,2.74],[-0.26,2.61]], note:'the flat deck from bow to bow' },
    { id:'step_star', cut:'cockpit', z:STEPZ, poly:stepP(1), note:'the starboard bathing step: the way aboard' }, { id:'step_port', cut:'cockpit', z:STEPZ, poly:flip(stepP(-1)), note:'the port bathing step' }, { id:'bridge', cut:'cockpit', z:BRZ, poly:rect(-0.66,-2.77,0.66,-2.73), note:'the bridge over the tunnel, from step to step' });
  ACTS.push({ id:'board_star', action:'board', label:'Starboard bathing step', prompt:'Step across', at:[0.94,-3.5,STEPZ] },{ id:'board_port', action:'board', label:'Port bathing step', prompt:'Step across', at:[-0.94,-3.5,STEPZ] },{ id:'board_side_star', action:'board', label:'Over the starboard side', prompt:'Step ashore', at:[1.28,-0.45,q3(DK(-0.45))] },{ id:'board_side_port', action:'board', label:'Over the port side', prompt:'Step ashore', at:[-1.28,-0.45,q3(DK(-0.45))] },{ id:'board_bow', action:'board', label:'Bow deck', prompt:'Step ashore', at:[0,YC,q3(DK(YC))] });
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
