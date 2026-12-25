/* HELICOPTER, PILOT AND FOUR, 9.5 M: the 78 m yacht's own. The soft one, like her mother: one smooth pale shell with a low band of dark glass swept round
   its nose, a cowl like a pebble over the engine, a waist, a slim boom, and the small tail rotor turning inside a round shroud in the fin.
   Four doors that open like a book, front and back. Slim curved skids. Three blades.
   Built from docs/art/rigs/superyachts-1/src by checks/build.mjs. Frame and layout: docs/art/hull-layout-spec.md.
   Metres; +x starboard, +y nose, +z up; origin on the ground under the mast. */
(function (root) {
  'use strict';
  const LEN=9.5, BEAM=2.15, PX=32, W=440, H=380, cx=220, cy=222, FLOOR=0.52;
  const PEARL=['#5f6a70','#7d888c','#9aa5a7','#b7c0c0','#d0d7d4','#e4e9e4','#f3f5ef'], STONE=['#5d5b55','#79766e','#97938a','#b3aea3','#cbc6ba','#dfdacf','#f0ece2'], SAND=['#695b45','#887758','#a8946f','#c2ae88','#d6c5a3','#e6d9bd','#f3ead5'], TEAKS=['#4a3018','#66451f','#835b2e','#a07442','#b98d5a','#cda574','#dfbd90'];
  const WEARS={
    'midnight-pearl':{ name:'Midnight and Pearl', hull:'#22365c', boot:'#7c2f28', line:PEARL, shell:PEARL, accent:'#c9b07a', crown:PEARL, teak:TEAKS, cush:'#d9d2c2', cush2:'#3f6480', padg:'#4a5a66', note:'her mother’s own colours: a pearl shell, a midnight belly, a gold line' },
    'spruce-cream':{ name:'Spruce and Cream', hull:'#1f4a40', boot:'#5a3428', line:SAND, shell:SAND, accent:'#b88f45', crown:SAND, teak:TEAKS, cush:'#e4dcc8', cush2:'#8a5a34', padg:'#55605a', note:'cream over spruce, leather seats' },
    'oxblood-ivory':{ name:'Oxblood and Ivory', hull:'#5e2430', boot:'#23303f', line:PEARL, shell:STONE, accent:'#c9b07a', crown:STONE, teak:TEAKS, cush:'#dcd5c6', cush2:'#7c3b42', padg:'#565a60', note:'ivory over oxblood, wine seats' },
    'fog-copper':{ name:'Fog and Copper', hull:'#93a5a9', boot:'#33424a', line:'#a9603a', shell:PEARL, accent:'#a9603a', crown:PEARL, teak:TEAKS, cush:'#cfd3cf', cush2:'#a9603a', padg:'#46545c', note:'pearl over fog grey with a copper line' },
    'white-seaglass':{ name:'White and Sea Glass', hull:'#dfe5e0', boot:'#2f7f80', line:'#5fa8a2', shell:PEARL, accent:'#5fa8a2', crown:PEARL, teak:TEAKS, cush:'#e2ddd0', cush2:'#5fa8a2', padg:'#4a6268', note:'white all over with a sea-glass line' },
  };
  const EXTRA_MATS={ oil:'#d3a035' }, SEAT=0.22, ROCK_={ frames:12, rollA:1.4, pitchA:0.9, heaveA:1.0, period:4.2 };       // SEAT: her seats are low, so that heads stay under the roof. ROCK_: the sway of her while she hangs in the air; on the deck she stands still
  const META={ rig:'heliShroudIsoRig', sym:'HeliShroudIso', hull:'heli_shroud', label:'Helicopter, pilot and four, 9.5 m', kind:'aircraft', sole:FLOOR, spawn:[1.60,1.55,0], reach:1.75, rock:ROCK_,
    helm:{ x:0.36, y:1.62, z:FLOOR+SEAT, label:'Pilot’s seat', prompt:'Take the controls' },
    spec:{ loa:9.5, beam:2.15, bodyBeam:1.73, height:2.84, rotorDiameter:10.0, blades:3, engines:1, seats:5, belongsTo:'superyacht_78' },
    levels:[{ id:'hull', deck:'ground', lv:'hull', sole:0, ceil:null, kind:'open', soleZ:0, ceilingZ:null, ceiling:{ kind:'open', lid:null, note:'she stands on the ground or on her pad' } }],
    cuts:[['ground','she stands whole',[]],['cabin','roof, glass and rotor lifted: the seats',['top']]],
    craft:{ rotorR:5.0, tailR:6.2, skidR:2.55, discLow:2.60, hub:[0,0,2.725], length:9.5, height:2.84, seats:5, ties:[[-1.554,-1.554],[1.554,-1.554],[1.554,1.554],[-1.554,1.554]] } };
  // >>>> air core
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

  // ==== CORE for aircraft: the frame a flying machine is drawn in ==================================================
  // metres; +x starboard, +y nose, +z up; origin on the ground under the mast. She has no floors to walk, no shell of a hull.
  const DOORS=[], WATER=[], leafOf=()=>[], L=LEN, DWL=0;
  // ---- a smooth body drawn from her lines. Every line is a table [[y, value] ..] (tail first), a function of y, or one number:
  // top, bot: heights of crown and belly; wide: half breadth; mid: height of the widest place; pu, pl: how boxy above and below it (2 round .. 4 square).
  // A place on it is (y, a): a -1 the middle of the belly, 0 the widest place, 1 the crown.
  function bodyOf(o){ const ln=(f,d)=>f==null?()=>d:typeof f==='function'?f:Array.isArray(f)?curve(f):()=>f, T=ln(o.top), U=ln(o.bot), W_=ln(o.wide), M=ln(o.mid), pu=ln(o.pu,2.4), pl=ln(o.pl,2.4), B={ top:T, bot:U, wide:W_, mid:M };
    B.sec=(y,a)=>{ const m=M(y), up=a>=0, h=Math.max(0,up?T(y)-m:m-U(y)), e=2/(up?pu(y):pl(y)), t=Math.min(1,Math.abs(a))*Math.PI/2; return [Math.max(0,W_(y))*Math.pow(Math.max(0,Math.cos(t)),e),m+(up?1:-1)*h*Math.pow(Math.sin(t),e)]; };
    // the place at a height z; the place on the upper side at x off the centreline
    B.aZ=(y,z)=>{ const m=M(y), up=z>=m, h=up?T(y)-m:m-U(y); if(h<1e-6) return up?1:-1; return (up?1:-1)*2/Math.PI*Math.asin(Math.pow(clamp01(Math.abs(z-m)/h),(up?pu(y):pl(y))/2)); };
    B.aX=(y,x)=>2/Math.PI*Math.acos(Math.pow(clamp01(Math.abs(x)/Math.max(1e-6,W_(y))),pu(y)/2));
    B.x=(y,z)=>B.sec(y,B.aZ(y,z))[0];
    // a point of the skin on side s, pushed out by off along the way the skin faces
    B.p=(s,y,a,off)=>{ const q=B.sec(y,a); if(!off) return [s*q[0],y,q[1]]; const e=0.02, f=(yy,aa)=>{ const r=B.sec(yy,aa); return [r[0],yy,r[1]]; }, da=vs(f(y,Math.min(0.999,a+e)),f(y,Math.max(-0.999,a-e))), dy=vs(f(y+e,a),f(y-e,a)); let n=vx(dy,da); if(Math.hypot(...n)<1e-9) n=[0,0,a<0?-1:1]; n=vn(n); if(n[0]*q[0]+n[2]*(q[1]-M(y))<0) n=vm(n,-1); return [s*Math.max(0,q[0]+n[0]*off),y+n[1]*off,q[1]+n[2]*off]; };
    B.q=(s,y,z,off)=>B.p(s,y,B.aZ(y,z),off);
    // the skin as a net. cols: [y where the line crosses the height zr (1.0), lean in metres of y per metre up]; rows: a(y) from the belly up, each held above the last.
    // tell(k,i,s,mid) says what one mesh of it is: [paint, tone, push, list] or null for a hole; i runs 0 .. rows-2 up the side, -1 is the strip along the belly, rows-1 the strip along the crown (s 0).
    // o.off pushes the whole net out (a cloth) or in (a lining: with o.inw its faces look inward). Returns { lists, P } : faces by list name ('body' unless told), and the corners P[k][i] = [y, a]
    B.net=(cols,rows,tell,o)=>{ o=o||{}; const zr=o.zr==null?1:o.zr, off=o.off||0, lists={}, P=cols.map(([Y,rk])=>{ let last=-1; return rows.map(r=>{ let y=Y, a=0; for(let n=0;n<(rk?8:1);n++){ a=Math.max(-1,Math.min(1,r(y))); if(rk) y=Y+rk*(B.sec(y,a)[1]-zr); } a=Math.max(last,a); last=a; return [y,a]; }); });
      const put=(v,m,w)=>{ if(!m) return; fc(lists[m[3]||'body']||(lists[m[3]||'body']=[]),v,m[0],m[1],m[2]||0,o.inw?vm(w,-1):w); }, C=(s,c)=>B.p(s,c[0],c[1],off), md=(v)=>[0,1,2].map(j=>v.reduce((t,p)=>t+p[j],0)/v.length);
      const out_=(v,m)=>{ const y=m[1], n=[m[0],0,m[2]-(M(y))], d=(W_(y-0.05)-W_(y+0.05))/0.1; return [n[0],Math.hypot(n[0],n[2])*Math.max(-4,Math.min(4,d)),n[2]]; };
      for(let k=0;k+1<cols.length;k++){ for(const s of [-1,1]) for(let i=0;i+1<rows.length;i++){ const v=[C(s,P[k][i]),C(s,P[k+1][i]),C(s,P[k+1][i+1]),C(s,P[k][i+1])], m=md(v); put(v,tell(k,i,s,m),out_(v,m)); }
        for(const [i,j,d] of [[0,-1,-1],[rows.length-1,rows.length-1,1]]){ const v=[C(-1,P[k][i]),C(1,P[k][i]),C(1,P[k+1][i]),C(-1,P[k+1][i])]; put(v,tell(k,j,0,md(v)),[0,0,d]); } }
      return { lists, P }; };
    // lines and marks laid on the skin: a line w broad through points [y, z] on one side; a patch with corners [y, z]; a band across her at a station from place a0 to a1
    B.line=(s,pts,w,m,b,db,off)=>{ const f=[], N=pts.map((p,i)=>{ const a=pts[Math.max(0,i-1)], c=pts[Math.min(pts.length-1,i+1)], d=Math.hypot(c[0]-a[0],c[1]-a[1])||1; return [-(c[1]-a[1])/d*w/2,(c[0]-a[0])/d*w/2]; }), q=(i,g)=>B.q(s,pts[i][0]+g*N[i][0],pts[i][1]+g*N[i][1],off==null?0.006:off); for(let i=0;i+1<pts.length;i++) fc(f,[q(i,-1),q(i+1,-1),q(i+1,1),q(i,1)],m,b,db==null?0.03:db,[s,0,0.01]); return f; };
    B.mark=(s,pts,m,b,db,off)=>fc([],pts.map(([y,z])=>B.q(s,y,z,off==null?0.008:off)),m,b,db==null?0.04:db,[s,0,0.01]);
    B.over=(pts,m,b,db,off)=>fc([],pts.map(([x,y])=>B.p(x<0?-1:1,y,B.aX(y,x),off==null?0.008:off)),m,b,db==null?0.04:db,[0,0,1]);
    // a long rounded patch that bends with the skin (an intake, a grille): from y0 to y1, about the place a, h places high each way; it lies in many small pieces, so nothing of the skin shows through it
    B.slot=(s,y0,y1,a,h,m,b,db,off)=>{ const f=[], n=8, H=(t)=>h*Math.pow(Math.max(0,1-Math.pow(Math.abs(2*t-1),2.6)),0.5), q=(t,g)=>B.p(s,lerp(y0,y1,t),a+g*H(t),off==null?0.012:off); for(let i=0;i<n;i++) for(const [g,e] of [[-1,0],[0,1]]) fc(f,[q(i/n,g),q((i+1)/n,g),q((i+1)/n,e),q(i/n,e)],m,b,db==null?0.01:db,[s,0,0.4]); return f; };
    B.hoop=(s,y,a0,a1,w,m,b,db,off,lean)=>{ const f=[], n=Math.max(1,Math.ceil(Math.abs(a1-a0)/0.12)), Y=typeof y==='function'?y:()=>y; for(let i=0;i<n;i++){ const a=lerp(a0,a1,i/n), c=lerp(a0,a1,(i+1)/n), q=(t,g)=>B.p(s,Y(t)+g*w/2,t,off==null?0.006:off); fc(f,[q(a,-1),q(a,1),q(c,1),q(c,-1)],m,b,db==null?0.03:db,[s,0,(a+c)/2]); } return f; };
    // the seam along one column of a net between two of its rows; the edge of a cut-out: the strips from the skin to off t inside it (way 1: the leaf's own edge, -1: the frame's)
    B.seam=(s,P,k,i0,i1,w,m,b,db)=>{ const f=[]; for(let i=i0;i<i1;i++){ const q=(j,g)=>B.p(s,P[k][j][0]+g*w/2,P[k][j][1],0.005); if(P[k][i+1][1]-P[k][i][1]<1e-4) continue; fc(f,[q(i,-1),q(i,1),q(i+1,1),q(i+1,-1)],m,b,db==null?0.03:db,[s,0,0.01]); } return f; };
    B.edge=(s,P,k0,k1,i0,i1,t,m,b,way)=>{ const f=[], q=(k,i,o_)=>B.p(s,P[k][i][0],P[k][i][1],o_), run=(A,D,w)=>fc(f,[q(...A,0),q(...D,0),q(...D,-t),q(...A,-t)],m,b,0,vm(w,way)); for(let k=k0;k<k1;k++){ run([k,i0],[k+1,i0],[0,0,-1]); run([k,i1],[k+1,i1],[0,0,1]); } for(let i=i0;i<i1;i++){ run([k0,i],[k0,i+1],[0,-1,0]); run([k1,i],[k1,i+1],[0,1,0]); } return f; };
    // a window: one flat pane over the meshes k0..k1, i0..i1 of a net's corners P (leave those meshes out of the net), in a frame g broad that follows the skin; the back of both too. o: fm, fb the frame's paint and tone, b the glass's tone
    B.pane=(s,P,k0,k1,i0,i1,g,o)=>{ o=Object.assign({ fm:'shell', fb:0.45 },o); const zP=(k,i)=>[P[k][i][0],B.sec(...P[k][i])[1]], c=[...rng(k0,k1).map(k=>[k,i0]),...rng(i0+1,i1).map(i=>[k1,i]),...rng(k1-1,k0).map(k=>[k,i1]),...rng(i1-1,i0+1).map(i=>[k0,i])], O=c.map(([k,i])=>B.p(s,...P[k][i])), v=c.map(([k,i])=>{ const [y,z]=zP(k,i), h=zP(k,i1)[1]-zP(k,i0)[1], e=Math.min(g*0.6,h*0.25); return B.q(s,y+(k===k0?g:k===k1?-g:0),i===i0?z+e:i===i1?z-e:z); }), f=[]; for(let i=0;i<c.length;i++){ const j=(i+1)%c.length, q=[O[i],O[j],v[j],v[i]], w=[s,0,0.4]; fc(f,q,o.fm,o.fb,0.004,w); fc(f,q.map(p=>[p[0]-s*0.025,p[1],p[2]]),'crown',-1.0,0,vm(w,-1)); } return f.concat(glassPane(v,[s,0,0.5],o.b)); };
    // her cross section at y, from place a0 on one side over the crown to the other: for a wall across her
    B.wall=(y,a0,off,n)=>{ const o_=[]; n=n||8; for(let i=0;i<=n;i++) o_.push(B.p(1,y,lerp(a0,1,i/n),off)); for(let i=n-1;i>=0;i--) o_.push(B.p(-1,y,lerp(a0,1,i/n),off)); return o_; };
    return B; }
  // whole numbers from a to b, either way; one pane of glass of any outline v, seen from both sides, facing w
  const rng=(a,b)=>Array.from({ length:Math.max(0,Math.abs(b-a)+1) },(_,n)=>a+(b>a?n:-n)), glassPane=(v,w,b)=>{ const n=vn(nrm(v)), d=n[0]*w[0]+n[1]*w[1]+n[2]*w[2]<0?1:-1; return fc([],v,'glas',b==null?-1.5:b,0.012,w).concat(fc([],[v[0]].concat(v.slice(1).reverse()).map(p=>va(p,vm(n,0.03*d))),'glas',-1.2,0,vm(w,-1))); };
  // a quicker body from a few sections along her length. Each section: y, z0 (belly), z1 (back), w (half breadth), p (2 round .. 4 boxy), x (off the centreline).
  // n points round, the first at the belly, going up the starboard side. paint(i of n, k, mid point, way it faces) -> [paint, tone, push] or null for a hole
  function sect(s,n){ const o=[], c=(s.z0+s.z1)/2, h=(s.z1-s.z0)/2, e=2/(s.p||2.4); for(let i=0;i<n;i++){ const a=-Math.PI/2+2*Math.PI*i/n, C=Math.cos(a), S=Math.sin(a); o.push([(s.x||0)+Math.sign(C)*Math.pow(Math.abs(C),e)*s.w,s.y+(s.rake||0)*S,c+Math.sign(S)*Math.pow(Math.abs(S),e)*h]); } return o; }
  function pod(secs,n,paint_,o){ o=o||{}; const f=[], R=secs.map(s=>sect(s,n)); for(let k=0;k+1<R.length;k++) for(let i=0;i<n;i++){ const j=(i+1)%n, v=[R[k][i],R[k][j],R[k+1][j],R[k+1][i]], m=[0,1,2].map(q=>(v[0][q]+v[1][q]+v[2][q]+v[3][q])/4), c=(secs[k].z0+secs[k].z1+secs[k+1].z0+secs[k+1].z1)/4, w=[m[0]-((secs[k].x||0)+(secs[k+1].x||0))/2,0,m[2]-c], M=paint_(i,k,m,w); if(M) fc(f,v,M[0],M[1],M[2]||o.db,w); }
    if(o.capA!==0&&secs[0].w>0.03){ const M=paint_(-1,0,[0,secs[0].y,0],[0,-1,0]); if(M) fc(f,R[0],M[0],M[1],0,[0,-1,0]); } if(o.capB!==0&&secs[secs.length-1].w>0.03){ const M=paint_(-1,secs.length-1,[0,secs[secs.length-1].y,0],[0,1,0]); if(M) fc(f,R[R.length-1],M[0],M[1],0,[0,1,0]); } return f; }
  // a line bent through points, as a round bar in short lengths; r one thickness or a function of 0..1 along it
  const bar=(P,r,m,b,db)=>{ const f=[]; for(let i=0;i+1<P.length;i++) f.push(...tube(P[i],P[i+1],typeof r==='function'?r((i+0.5)/(P.length-1)):r,m,b,db)); return f; };
  const bow3=(a,b,c,n)=>Array.from({ length:n+1 },(_,i)=>{ const t=i/n, u=1-t; return [0,1,2].map(j=>u*u*a[j]+2*u*t*b[j]+t*t*c[j]); });    // a bend from a to c, drawn toward b
  // a flat plate seen from the side with a round hole in it: a fin with a duct. c [x,y,z] the hole's middle, r its radius, line: the outline [[y,z] ..] all in sight of the middle,
  // lip: a ring round the hole this broad, th: half thickness at the hole's edge, tl: at the lip's outer edge, te: at the outline. mat(y,z) -> [paint, tone] of the plate; ring, wall: paints of the lip and of the inside
  function duct(o){ const f=[], [x,y0,z0]=o.c, A=[]; for(let i=0;i<o.line.length;i++){ const a=o.line[i], b=o.line[(i+1)%o.line.length], n=Math.max(1,Math.ceil(Math.hypot(b[0]-a[0],b[1]-a[1])/(o.step||0.16))); for(let k=0;k<n;k++) A.push([lerp(a[0],b[0],k/n),lerp(a[1],b[1],k/n)]); }
    const an=A.map(p=>Math.atan2(p[1]-z0,p[0]-y0)), C=(i,r,h)=>[x+h,y0+Math.cos(an[i])*r,z0+Math.sin(an[i])*r], E=(i,h)=>[x+h,A[i][0],A[i][1]], N=A.length, rl=o.r+(o.lip||0.06); for(let i=0;i<N;i++){ const j=(i+1)%N, w=[0,A[i][0]+A[j][0]-2*y0,A[i][1]+A[j][1]-2*z0]; for(const s of [-1,1]){ const m=o.mat((A[i][0]+A[j][0])/2,(A[i][1]+A[j][1])/2); fc(f,[C(i,o.r,s*o.th),C(j,o.r,s*o.th),C(j,rl,s*o.tl),C(i,rl,s*o.tl)],...o.ring,0.01,[s,0,0]); fc(f,[C(i,rl,s*o.tl),C(j,rl,s*o.tl),E(j,s*o.te),E(i,s*o.te)],m[0],m[1],0,[s,0,0]); }
      fc(f,[C(i,o.r,-o.th),C(j,o.r,-o.th),C(j,o.r,o.th),C(i,o.r,o.th)],...o.wall,0,vm(w,-1)); const m=o.mat((A[i][0]+A[j][0])/2,(A[i][1]+A[j][1])/2); fc(f,[E(i,-o.te),E(j,-o.te),E(j,o.te),E(i,o.te)],m[0],m[1]+(o.edge||0),0,w); } return f; }
  // two skids: x their middle off the centreline, y0..y1 the straight, toe [y, z] the turned-up end, r, legs [[y, x at the body, z there] ..]
  function skids(o){ const f=[], zc=o.r*1.3; for(const s of [-1,1]){ const x=s*o.x, T=[[x,o.y0-0.10,zc+0.05],[x,o.y0,zc],[x,o.y1,zc]].concat(bow3([x,o.y1,zc],[x,lerp(o.y1,o.toe[0],0.62),zc],[x*0.985,o.toe[0],o.toe[1]],5).slice(1)); f.push(...bar(T,o.r,o.mat||'steel',o.b||0.2,0.01)); for(const [y,hx,hz,dy] of o.legs) f.push(...bar(bow3([s*hx,y,hz],[s*lerp(hx,o.x,0.86),y,hz-0.01],[x,y+(dy||0),zc],6),o.leg||o.r,o.lm||o.mat||'steel',o.lb==null?0:o.lb)); } return f; }
  // a small flush lamp: a lens on a foot. n: the way it stands out from the skin; hx, hy, hz half sizes of the lens
  function airLamp(id,kind,p,o){ o=Object.assign({ lv:cLV, dir:[0,0,-1], hx:0.045, hy:0.07, hz:0.045 },o); const [x,y,z]=p, g={ port:'glowN', star:'glowN' }[kind]||'glow', b={ port:-9, star:9 }[kind]; const f=cbox(x-o.hx,x+o.hx,y-o.hy,y+o.hy,z-o.hz,z+o.hz,0.015,g,{ bs:b||0.8, bt:b||0.4, bot:1, db:o.db==null?0.03:o.db }); if(o.foot) f.push(...cbox(x-o.hx-0.02,x+o.hx+0.02,y-o.hy-0.02,y+o.hy+0.02,z-o.hz-o.foot,z-o.hz,0.02,o.fm||'iron',{ bs:0.4, bt:0.8 })); if(!o.bare){ stamp(f,o.lv,o.ro||'trim',false); for(const q of f) F.push(q); } LAMPS.push({ id, kind, x, y, z, dir:o.dir, lv:o.lv, colour:LAMP_COL[kind], reach:o.reach||LAMP_R[kind], part:o.part||null, faces:f.length }); return f; }
  // ---- the rotor: three separate layers of one thing. still: the blades as they are; slow: the blades with the ground they have just swept
  // drawn behind them as thinning slivers; fast: broken rings, no blades. All solid: nothing is half seen through -------------------------------
  let ROTOR=null; const _layer={};
  // o: c hub centre, r tip radius, n blades, w chord, root (where a blade starts), droop at rest (m at the tip), mat, tip (paint of the last tenth), hub(f): what turns with it
  function rotor(o){ o=Object.assign({ root:0.35, droop:0.12, mat:'iron', tip:'line', th:0.05 },o); ROTOR=o; const [x,y,z]=o.c, P=(a,q,s,dz)=>[x+Math.sin(a)*q+Math.cos(a)*s,y+Math.cos(a)*q-Math.sin(a)*s,z+dz], drop=(q,d)=>-d*Math.pow(q/o.r,2);
    const chord=(q,w)=>lerp(w,o.wt==null?w:o.wt*w/o.w,clamp01((q-o.root)/(o.r-o.root)));
    const blade=(f,a,d,w)=>{ const Q=[o.root,o.r*0.35,o.r*0.65,o.r*0.92,o.r]; w=w||o.w; for(let k=0;k+1<Q.length;k++){ const p=Q[k], q=Q[k+1], e=k+2===Q.length, m=e?o.tip:o.mat, A=drop(p,d), B=drop(q,d), h=chord(p,w)/2, g=chord(q,w)/2, le=e?-g*0.2:-g; fc(f,[P(a,p,-h,A+o.th/2),P(a,p,h,A+o.th/2),P(a,q,g,B+o.th/2),P(a,q,le,B+o.th/2)],m,0.7,0.02,[0,0,1]); fc(f,[P(a,p,-h,A-o.th/2),P(a,p,h,A-o.th/2),P(a,q,g,B-o.th/2),P(a,q,le,B-o.th/2)],m,2.4,0,[0,0,-1]); for(const [u,v] of [[-h,le],[h,g]]) fc(f,[P(a,p,u,A-o.th/2),P(a,q,v,B-o.th/2),P(a,q,v,B+o.th/2),P(a,p,u,A+o.th/2)],m,1.3,0,[Math.cos(a)*u,-Math.sin(a)*u,0]); if(e) fc(f,[P(a,q,le,B-o.th/2),P(a,q,g,B-o.th/2),P(a,q,g,B+o.th/2),P(a,q,le,B+o.th/2)],m,0,0,[Math.sin(a),Math.cos(a),0]); } };
    const hub=(f,a)=>{ if(o.hub) f.push(...moved(o.hub(),turnZ([x,y],-a))); };
    // still: at angle a (radians, clockwise from the nose)
    o.still=(a)=>{ const f=[]; for(let k=0;k<o.n;k++) blade(f,a+2*Math.PI*k/o.n,o.droop); hub(f,a); return f; };
    // a streak: a thin curved band at q from the hub, broad at its head a and drawn out to a line len behind it
    const streak=(f,a,len,q,w,m,b,dz)=>{ const n=Math.max(2,Math.ceil(len/0.14)), W2=(t)=>lerp(w,Math.min(w,0.05),t); for(let i=0;i<n;i++){ const t=i/n, u=(i+1)/n, A=a-len*t, B=a-len*u; fc(f,[P(A,q-W2(t)/2,0,dz),P(A,q+W2(t)/2,0,dz),P(B,q+W2(u)/2,0,dz),P(B,q-W2(u)/2,0,dz)],m,b,0.01,[0,0,1]); } };
    // slow: 8 frames to a blade's step; the blades, and behind each three streaks that thin away
    o.slow=(k)=>{ const f=[], st=2*Math.PI/o.n, a0=(o.rest||0)+st*(k%8)/8; for(let i=0;i<o.n;i++){ const a=a0+st*i; blade(f,a,o.droop*0.35,o.w); [[0.965,0.62,0.13,o.tip],[0.76,0.52,0.11,o.mat],[0.54,0.42,0.09,o.mat]].forEach(([q,len,w,m])=>streak(f,a-0.02,len*3/o.n,o.r*q,w,m,m===o.mat?1.2:0.5,-o.droop*0.35*q*q)); } hub(f,a0); return f; };
    // fast: 4 frames; no blades, only their streaks: the tips nearly close their ring, the inner ones stand in a spiral
    o.fast=(k)=>{ const f=[], st=2*Math.PI/o.n, a0=(o.rest||0)+st*(k%4)/4; [[0.98,0.86,0.17,o.tip],[0.82,0.64,0.17,o.mat],[0.64,0.60,0.15,o.mat],[0.47,0.56,0.13,o.mat],[0.30,0.50,0.11,o.mat]].forEach(([q,len,w,m],j)=>{ for(let i=0;i<o.n;i++) streak(f,a0+st*i-j*0.34,st*len,o.r*q,w,m,m===o.mat?1.2:0.5,0.02); }); hub(f,a0*3); return f; };
    part({ id:'rotor', lv:'top', ro:'rig', pivot:[x,y,z], axis:[0,0,1], range:[0,360], note:'the main rotor at rest; one of three layers: layerFaces(\'rotor\', \'still\' | \'slow\' | \'fast\', frame)', build:(t)=>o.still((o.rest||0)+2*Math.PI*t) }); return o; }
  // the tail's small rotor, seen edge on or inside its ring; kinds as above. o: c, r, n, w, s (the side it stands on), mat, ring (true: it turns inside a duct)
  let TAILROTOR=null;
  function tailRotor(o){ TAILROTOR=o=Object.assign({ w:0.10, mat:'iron', s:1 },o); const [x,y,z]=o.c, P=(a,q,s)=>[x,y+Math.cos(a)*q-Math.sin(a)*s,z+Math.sin(a)*q+Math.cos(a)*s], one=(f,a,w,b)=>{ const u=o.w0==null?w:o.w0*w/o.w; for(const d of [-1,1]) fc(f,[P(a,o.r*0.16,-u/2),P(a,o.r*0.16,u/2),P(a,o.r,w/2),P(a,o.r,-w/2)].map(p=>[p[0]+d*0.012,p[1],p[2]]),o.mat,b,0.02,[d,0,0]); };
    // back: a paint for a dark disc in the middle of the ring, so that the blades read clear of whatever lies beyond her
    const plate=(f)=>{ if(o.back) for(const d of [-1,1]) fc(f,ngon(20,o.r,(a,b)=>[x,y+a,z+b]),o.back,o.bb==null?0:o.bb,0,[d,0,0]); return f; }, bl=(a0,w,b)=>{ const f=plate([]); for(let k=0;k<o.n;k++) one(f,a0+2*Math.PI*k/o.n,w,b); f.push(...cyl([x-0.05,y,z],[x+0.05,y,z],o.r*0.2,o.r*0.2,8,'steel',0.2,{ caps:2 })); return f; }; o.still=()=>bl(0.3,o.w,0.8); o.slow=(k)=>bl(0.3+(k%8)*0.35,o.w*1.3,1.0);
    o.fast=(k)=>{ const f=plate([]); for(const [q,w,b] of [[0.97,0.13,1.2],[0.62,0.11,0.6]]) for(let i=0;i<3;i++){ const a=i*2*Math.PI/3+(k%4)*0.52+(q<0.9?1:0), n=7, len=1.55; for(let t=0;t<n;t++){ const u=a+len*t/n, v=a+len*(t+1)/n, w0=o.r*w*(0.25+0.75*t/n), w1=o.r*w*(0.25+0.75*(t+1)/n), r=o.r*q; for(const d of [-1,1]) fc(f,[P(u,r,0),P(v,r,0),P(v,r-w1,0),P(u,r-w0,0)].map(p=>[p[0]+d*0.012,p[1],p[2]]),o.mat,b,0.02,[d,0,0]); } } f.push(...cyl([x-0.05,y,z],[x+0.05,y,z],o.r*0.2,o.r*0.2,8,'steel',0.2,{ caps:2 })); return f; };
    part({ id:'tailRotor', lv:'hull', ro:'rig', pivot:[x,y,z], axis:[1,0,0], note:'the tail rotor at rest; the same three layers', build:()=>o.still() }); return o; }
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
  // <<<< air core
  const S2=[-1,1], YB=0.10;                                                                       // YB: the wall behind the seats
  // ==== her lines ====
  const YF=2.92;                                                                                 // where the glass ends on the nose
  const body=bodyOf({ top:[[-5.3,1.60],[-4.5,1.575],[-3.5,1.57],[-2.6,1.60],[-1.9,1.67],[-1.0,1.83],[0,1.96],[0.8,2.00],[1.3,1.96],[1.7,1.86],[2.2,1.64],[2.6,1.42],[2.92,1.24],[3.12,1.11],[3.24,0.99],[3.3,0.82]],
    bot:[[-5.3,1.30],[-4.5,1.24],[-3.5,1.13],[-2.6,0.98],[-1.9,0.76],[-1.2,0.52],[-0.5,0.40],[0.5,0.36],[1.8,0.37],[2.4,0.41],[2.8,0.48],[3.1,0.60],[3.24,0.70],[3.3,0.82]],
    mid:[[-5.3,1.45],[-3.5,1.35],[-2.6,1.28],[-1.6,1.10],[-0.6,0.92],[0.5,0.86],[2,0.84],[3.3,0.82]],
    wide:[[-5.3,0.13],[-4.5,0.155],[-3.5,0.19],[-2.6,0.25],[-1.9,0.40],[-1.2,0.62],[-0.5,0.79],[0.3,0.865],[1.2,0.86],[1.9,0.81],[2.4,0.725],[2.8,0.58],[3.05,0.42],[3.18,0.29],[3.25,0.18],[3.3,0]], pu:[[-3,2.0],[-1,2.4],[1.5,2.5],[3,2.2]], pl:[[-3,2.0],[0,2.7],[3,2.2]] });
  // the accent line: low along the cabin, then up over the waist, so that the dark of the belly takes the boom and runs into the fin
  const zAcc=curve([[-5.3,1.60],[-4.5,1.54],[-3.5,1.42],[-2.4,1.24],[-1.2,1.00],[0,0.86],[1.5,0.80],[2.6,0.80],[3.3,0.82]]), zSill=curve([[-5.3,1.62],[-4.5,1.57],[-3.5,1.50],[-2.4,1.42],[-1.2,1.35],[-0.72,1.29],[0,1.16],[1,1.07],[3.3,1.04]]), zEave=curve([[-5.3,1.63],[-3.5,1.55],[-2.4,1.54],[-1.2,1.50],[-0.72,1.50],[0,1.60],[0.8,1.67],[1.6,1.70],[3.3,1.70]]);
  // the lower edge of the glass runs level along her sides, then round over the nose
  const aSill=(y)=>{ const a=body.aZ(y,Math.min(zSill(y),body.top(y))), t=clamp01((y-1.55)/(YF-1.55)); return y>=YF-1e-6?1:lerp(a,1,1-Math.pow(1-Math.pow(t,2.6),1/2.0)); }, aEave=(y)=>Math.max(aSill(y),body.aZ(y,zEave(y)));
  const aA=(d)=>(y)=>body.aZ(y,Math.min(body.top(y),zAcc(y)+d*(0.55+0.45*sm(-4.2,-1.6,y)))), ROWS=[()=>-0.82,()=>-0.60,()=>-0.44,(y)=>body.aZ(y,0.57),(y)=>lerp(body.aZ(y,0.57),aA(-0.05)(y),0.5),aA(-0.05),aA(0.05),(y)=>lerp(aA(0.05)(y),aSill(y),0.5),aSill,(y)=>lerp(aSill(y),aEave(y),0.5),aEave].concat([0.22,0.42,0.60,0.76,0.90].map(t=>(y)=>lerp(aEave(y),1,t))), R_={ door:3, a0:5, a1:6, sill:8, eave:10, top:15 };
  const lean=broken([[0,0],[1.08,-0.10],[1.60,-0.30],[2.10,-0.55],[2.5,-0.28],[2.8,0]]), COLS=[-5.05,-4.7,-4.35,-4.0,-3.65,-3.3,-3.0,-2.7,-2.4,-2.1,-1.85,-1.6,-1.35,-1.1,-0.9,-0.72,-0.5,-0.2,YB,0.34,0.58,0.83,1.08,1.34,1.60,1.85,2.10,2.36,2.58,2.74,2.86,YF,3.0,3.08,3.16,3.22,3.27,3.3].map(y=>[y,lean(y)]);
  const K=(y)=>COLS.findIndex(c=>Math.abs(c[0]-y)<1e-6), KB=K(YB), KD=K(1.08), KA=K(2.10), KQ=K(-0.72), KS=K(2.74), KF=K(YF);
  const isGlass=(k,i)=>i>=R_.sill&&(k>=KA?k<KF:k>=KQ&&i<R_.eave), DOOR=(k,i)=>i>=R_.door&&i<R_.eave&&k>=KB&&k<KA?(k>=KD?'F':'A'):null;
  const HULLB=0.5, SHB=0.25, GLB=-1.5;
  // the panes at her sides are painted as the yachts' lit rooms are: dark by day, amber at night while someone is aboard. The windscreen stays dark, and so does a leaf's inner side
  const UNLIT=[], warm=(l)=>{ const f=l.find(q=>q.mat==='glas'&&q.db>0.01); if(f){ UNLIT.push(Object.assign({},f,{ db:f.db+0.01 })); f.mat='win'; } return l; };
  // a leaf that stands open no longer hangs before the lit room
  const dark=(l)=>l.map(f=>f.mat==='win'?Object.assign({},f,{ mat:'glas' }):f);
  const herPaint=(k,i)=>i>=R_.a0&&i<R_.a1?['accent',0.5]:i<R_.a0&&i>=-1?['hull',HULLB]:['shell',SHB];
  const where=(k,i,s)=>{ const d=s?DOOR(k,i):null, up=k>=KB&&i>=R_.sill; return d?d+(s<0?'P':'S')+(up?'g':'l'):up?'roof':'body'; }, screen=(k,i)=>k>=KA&&k<KF&&i>=R_.sill;
  const net=body.net(COLS,ROWS,(k,i,s)=>{ if(isGlass(k,i)) return null; const m=herPaint(k,i); return [m[0],m[1],0,where(k,i,s)]; }), NP=net.P, zP=(k,i)=>[NP[k][i][0],body.sec(...NP[k][i])[1]];
  at('hull','shell'); add(net.lists.body); at('top','roof'); add(net.lists.roof);
  // the windscreen: three broad panes, one before and one round each corner, their edges on her lines
  { const g=(s,k,i,o)=>body.p(s,NP[k][i][0],NP[k][i][1],o), SP=12; const pane_=(o)=>[...S2.map(s=>[...rng(KA,KS).map(k=>g(s,k,R_.sill,o)),...rng(SP,R_.sill+1).map(i=>g(s,KA,i,o))]),[...rng(KS,KF).map(k=>g(1,k,R_.sill,o)),...rng(KF-1,KS).map(k=>g(-1,k,R_.sill,o)),...rng(SP,R_.top).map(i=>g(-1,KA,i,o)),...rng(R_.top,SP).map(i=>g(1,KA,i,o))]];
    at('top','roof'); const dir=[[-1,0.6,0.8],[1,0.6,0.8],[0,1,1]]; pane_(0).forEach((v,i)=>add(glassPane(v,dir[i]))); for(const s of S2){ const a=g(s,KS,R_.sill,0.004), b=g(s,KA,SP,0.004), h=0.024; add(fc([],[[a[0]-h,a[1],a[2]],[a[0]+h,a[1],a[2]],[b[0]+h,b[1],b[2]],[b[0]-h,b[1],b[2]]],'steel',0.2,0.03,[0,0.5,1])); } }
  // the inside: a lining under the skin, the floor, the wall behind the seats
  const TH=0.045, lin=body.net(COLS.slice(KB),ROWS,(k,i,s)=>{ k+=KB; if((i<R_.door-1&&COLS[k][0]<2.3)||screen(k,i)) return null; if(isGlass(k,i)) return null; return [i>=R_.sill?'crown':'cush',-1.0,0,where(k,i,s)]; },{ off:-TH, inw:1 });
  at('hull','lining'); add(lin.lists.body); at('top','lining'); add(lin.lists.roof);
  { const Y=[YB,0.6,1.2,1.7,2.1,2.4,2.62,2.78,2.88], w=(y)=>Math.max(0.05,body.x(y,FLOOR)-0.012); at('hull','floor'); add(fc([],Y.map(y=>[w(y),y,FLOOR]).concat(Y.slice().reverse().map(y=>[-w(y),y,FLOOR])),'padg',0.4,0,[0,0,1])); }
  // ==== the cowl over the engine: a pebble on her back ====
  const cowl=bodyOf({ top:[[-2.9,1.56],[-2.3,1.77],[-1.5,2.06],[-0.7,2.25],[0,2.30],[0.5,2.25],[0.9,2.15],[1.2,2.03],[1.38,1.92],[1.45,1.82]], bot:1.40, mid:[[-2.9,1.44],[-1.5,1.60],[0,1.74],[1.45,1.80]], wide:[[-2.9,0.10],[-2.3,0.22],[-1.5,0.37],[-0.6,0.47],[0,0.48],[0.5,0.45],[0.9,0.37],[1.2,0.25],[1.38,0.13],[1.45,0]], pu:2.3 });
  const CROWS=[-0.1,0.14,0.30,0.45,0.60,0.75,0.90].map(a=>()=>a), CCOLS=[-2.9,-2.65,-2.4,-2.15,-1.9,-1.65,-1.4,-1.15,-0.9,-0.65,-0.4,-0.15,YB,0.3,0.5,0.7,0.88,1.04,1.18,1.29,1.38,1.43,1.45].map(y=>[y,0]), cn=cowl.net(CCOLS,CROWS,(k,i)=>i===-1?null:['shell',SHB+0.1,0,CCOLS[k][0]>=YB-1e-6?'roof':'body']);
  at('hull','shell'); add(cn.lists.body); at('top','roof'); add(cn.lists.roof);
  at('hull','wall'); add(fc([],body.wall(YB,body.aZ(YB,FLOOR),-0.03,8),'cush',-0.7,0,[0,1,0])); add(fc([],cowl.wall(YB,-0.1,-0.03,5),'iron',0.2,0.01,[0,1,0]));
  at('hull','shell'); for(const s of S2) add(warm(body.pane(s,NP,KQ,KB,R_.sill,R_.eave,0.03,{ fb:SHB+0.2 })));                 // the small fixed window behind the doors
  // ==== the doors: two leaves a side that open like a book ====
  // the edge of an opening: up its two sides and along its foot or its head, nothing across it at the height of the sill
  const DT=0.05, reveal=(s,k0,k1,i0,i1,top)=>{ const f=[], q=(k,i,o)=>body.p(s,NP[k][i][0],NP[k][i][1],o), run=(a,b,w)=>fc(f,[q(...a,0),q(...b,0),q(...b,-TH),q(...a,-TH)],'shell',-0.9,0,w); for(let k=k0;k<k1;k++) run([k,top?i1:i0],[k+1,top?i1:i0],[0,0,top?-1:1]); for(let i=i0;i<i1;i++){ run([k0,i],[k0,i+1],[0,1,0]); run([k1,i],[k1,i+1],[0,-1,0]); } return f; };
  for(const s of S2) for(const d of ['F','A']){ const q=d+(s<0?'P':'S'), k0=d==='F'?KD:KB, k1=d==='F'?KA:KD, f=d==='F', py=f?NP[KA][R_.door][0]:YB, px=body.x(py,0.80)-0.03, ang=s*(f?68:-78)*DEG, id='door'+(f?'Fore':'Back')+(s<0?'Port':'Star');
    at('hull','lining'); add(reveal(s,k0,k1,R_.door,R_.sill,0)); at('top','lining'); add(reveal(s,k0,k1,R_.sill,R_.eave,1));
    for(const up of [0,1]){ const r0=up?R_.sill:R_.door, r1=up?R_.eave:R_.sill, L_=(net.lists[q+(up?'g':'l')]||[]).concat(lin.lists[q+(up?'g':'l')]||[],body.edge(s,NP,k0,k1,r0,r1,DT,'shell',-0.6,1));
      if(up) L_.push(...warm(body.pane(s,NP,k0,k1,r0,r1,0.045,{ fb:SHB+0.2 }))); for(let i=r0;i<r1;i++) for(const k of [k0,k1]){ const m=herPaint(k0,i); L_.push(...body.seam(s,NP,k,i,i+1,0.036,m[0],m[1]-1.2)); }
      if(!up) for(let k=k0;k<k1;k++) L_.push(...body.line(s,[zP(k,r0),zP(k+1,r0)],0.034,'hull',HULLB-1.3));
      if(!up){ const hy=f?1.18:0.98, h2=hy+(f?0.19:-0.19), hz=(y)=>zSill(y)-0.10; L_.push(...body.mark(s,[[hy,hz(hy)],[h2,hz(h2)],[h2,hz(h2)+0.05],[hy,hz(hy)+0.05]],'iron',1.2)); }
      part({ id:id+(up?'Glass':''), group:'doors', lv:up?'top':'hull', ro:'part', pivot:[s*px,py,0.6], axis:[0,0,1], range:[0,Math.round(ang/DEG)], note:(f?'the pilot’s row':'the back row')+', '+(s<0?'port':'starboard')+(up?': the glass of the leaf':': the leaf below its glass'), build:(t)=>t<=0?moved(L_,p=>p):moved(dark(L_),turnZ([s*px,py],ang*t)) }); } }
  // ==== the seats and what the pilot holds ====
  at('hull','fit'); for(const [id,x] of [['helm',0.36],['mate',-0.36]]) add(chair({ id, x, y:1.62, z:FLOOR, w:0.50, d:0.50, h:SEAT, bh:0.56, c:'cush2', post:0 })); add(bench({ id:'back', x0:-0.72, x1:0.72, y0:0.16, y1:0.70, z:FLOOR, back:'s', c:'cush2', seats:3, h:SEAT, bh:0.56 }));
  add(dash({ x0:-0.50, x1:0.50, y:2.24, z:FLOOR, d:0.36, h:0.50, lean:0.18, n:3, m:'iron' })); add(cbox(-0.09,0.09,1.42,2.26,FLOOR,FLOOR+0.24,0.03,'iron',{ bs:0.4, bt:1.2 }));
  add(bar([[0.36,2.02,FLOOR],[0.36,1.98,0.78],[0.36,1.91,0.92]],0.018,'iron',0.6)); add(cbox(0.325,0.395,1.87,1.93,0.90,1.00,0.015,'iron',{ bs:1, bt:2 })); add(bar([[0.13,1.36,0.62],[0.12,1.80,0.82]],0.018,'iron',1)); for(const x of [0.27,0.45]) add(box(x-0.05,x+0.05,2.16,2.19,FLOOR+0.05,FLOOR+0.20,'steel',{ bs:0 }));
  // what her people leave in her: a headset on the pilot's seat, a folded chart between the seats, a soft bag on the floor, an oilskin over one end of the bench and a striped blanket over the other
  { const T=FLOOR+SEAT+0.56, y=1.43, h=0.36, B=[0,0.98,FLOOR]; add(bar(bow3([h-0.105,y,T+0.07],[h,y,T+0.32],[h+0.105,y,T+0.07],6),0.022,'iron',1.6)); for(const s of S2) add(cbox(h+s*0.11-0.035,h+s*0.11+0.035,y-0.05,y+0.05,T,T+0.12,0.015,'iron',{ bs:1, bt:2 }));
    add(cbox(-0.12,0.08,1.86,2.14,FLOOR+0.24,FLOOR+0.265,0.01,'cush',{ bs:0, bt:1.2 })); add(cbox(B[0]-0.23,B[0]+0.23,B[1]-0.11,B[1]+0.11,B[2],B[2]+0.23,0.07,'teak',{ bs:-0.6, bt:0.5 })); for(const s of S2) add(cbox(B[0]+s*0.12-0.025,B[0]+s*0.12+0.025,B[1]-0.118,B[1]+0.118,B[2],B[2]+0.242,0.05,'teak',{ bs:-2.4, bt:-1.6 }));
    const over=(x0,x1,d,m,b)=>cbox(x0,x1,0.145,0.30,T-d,T+0.03,0.03,m,{ bs:b, bt:b+0.9 }); add(over(0.30,0.60,0.30,'oil',0)); add(cbox(0.53,0.61,0.295,0.34,T-0.42,T-0.02,0.02,'oil',{ bs:-0.9 })); add(over(-0.64,-0.28,0.24,'cush',0)); for(const x of [-0.56,-0.36]) add(cbox(x-0.03,x+0.03,0.14,0.306,T-0.243,T+0.036,0.02,'accent',{ bs:0.2, bt:1 })); }
  // a warm lamp high on the wall behind the bench
  airLamp('cabin','room',[0,YB+0.045,1.66],{ dir:[0,0.45,-0.89], hx:0.12, hy:0.035, hz:0.04, reach:2.2 }); add(cbox(-0.14,0.14,YB+0.004,YB+0.095,1.70,1.725,0.01,'steel',{ bt:0.6, bot:1 }));
  // ==== the tail: a slim boom, a plate across it with turned-up ends, the fin with the small rotor inside its ring ====
  at('hull','shell'); const TC=[0,-5.55,1.45], TR=0.47;
  add(duct({ c:TC, r:TR, lip:0.09, th:0.13, tl:0.17, te:0.035, line:[[-4.80,1.26],[-4.98,1.02],[-5.28,0.83],[-5.6,0.75],[-5.9,0.82],[-6.12,1.07],[-6.2,1.42],[-6.16,1.78],[-6.12,2.05],[-6.17,2.44],[-6.10,2.55],[-5.86,2.53],[-5.5,2.27],[-5.15,1.93],[-4.80,1.66]], mat:()=>['hull',HULLB], ring:['accent',0.6], wall:['iron',0.6], edge:0.3 }));
  { const yL=(x)=>-4.05-0.22*Math.abs(x), ch=(x)=>0.44-0.12*Math.abs(x), Z=1.46, w=0.92; const f=[]; for(const s of S2){ const q=(x,t,z)=>[s*x,yL(x)-ch(x)*t,Z+z]; fc(f,[q(0.1,0,0),q(w,0,0),q(w,0.35,0.028),q(0.1,0.35,0.035)],'shell',0.4,0,[0,0,1]); fc(f,[q(0.1,0.35,0.035),q(w,0.35,0.028),q(w,1,0),q(0.1,1,0)],'shell',0.1,0,[0,0,1]); fc(f,[q(0.1,0,0),q(w,0,0),q(w,1,-0.01),q(0.1,1,-0.01)],'shell',-0.9,0,[0,0,-1]);
      const E=(y,z,h)=>[s*(w+h),y,z], y0=yL(w)+0.04, P=[[y0-0.02,1.36],[y0-0.40,1.30],[y0-0.52,1.80],[y0-0.30,1.84]]; for(const h of [0.022,-0.022]) fc(f,P.map(([y,z])=>E(y,z,h)),'hull',HULLB,0.01,[s*h,0,0]); for(let i=0;i<4;i++){ const a=P[i], b=P[(i+1)%4]; fc(f,[E(...a,-0.022),E(...b,-0.022),E(...b,0.022),E(...a,0.022)],'hull',HULLB+0.3,0,[0,b[1]-a[1],a[0]-b[0]]); } } add(f); }
  // ==== the skids ====
  at('hull','fit'); add(skids({ x:1.03, y0:-1.05, y1:1.68, toe:[2.30,0.38], r:0.040, leg:0.040, mat:'iron', b:1.4, lb:1.7, legs:[[1.32,0.30,0.40,0.05],[-0.50,0.30,0.42,-0.05]] }));
  // ==== the rotors ====
  rotor({ c:[0,0,2.725], r:5.0, n:3, w:0.27, wt:0.20, root:0.60, droop:0.10, rest:Math.PI, mat:'iron', tip:'accent', th:0.05, hub:()=>{ const f=[]; f.push(...cyl([0,0,2.20],[0,0,2.64],0.075,0.065,6,'steel',0)); f.push(...cyl([0,0,2.64],[0,0,2.76],0.17,0.17,8,'iron',0.6)); f.push(...cyl([0,0,2.76],[0,0,2.84],0.16,0.09,8,'steel',-0.3)); for(let k=0;k<3;k++){ const a=k*2*Math.PI/3, d=[Math.sin(a),Math.cos(a)]; f.push(...beam([d[0]*0.12,d[1]*0.12,2.72],[d[0]*0.66,d[1]*0.66,2.725],0.17,0.10,'steel',-1.5,{ w2:0.12, h2:0.07 })); } return f; } });
  // the small rotor in its ring. Behind it, across the ring, one flat dark plate, the same tone from both sides, so that the blades read clear of whatever lies beyond her
  { const T=tailRotor({ c:TC, r:TR-0.03, n:6, w:0.17, w0:0.07, mat:'steel' }), [x,y,z]=TC, r=TR-0.03, P=(a,q,u,h)=>[x+h,y+Math.cos(a)*q-Math.sin(a)*u,z+Math.sin(a)*q+Math.cos(a)*u], hub=()=>cyl([x-0.07,y,z],[x+0.07,y,z],0.10,0.10,8,'steel',0.2,{ caps:2 });
    at('hull','trim'); for(const d of S2) add(fc([],ngon(20,TR,(a,b)=>[x+d*0.004,y+a,z+b]),'iron',-9,0,[d,0,0]));
    const fan=(a0,w,b)=>{ const f=hub(); for(let k=0;k<6;k++) for(const d of S2){ const a=a0+k*Math.PI/3; fc(f,[P(a,0.07,-0.04,d*0.04),P(a,0.07,0.04,d*0.04),P(a,r,w/2,d*0.04),P(a,r,-w/2,d*0.04)],'steel',b,0,[d,0,0]); } return f; };
    T.still=()=>fan(0.3,0.15,0.8); T.slow=(k)=>fan(0.3+(k%8)*0.35,0.20,0.8);
    // at speed: three broad arcs near the rim and three nearer the hub, each drawn out thin behind
    T.fast=(k)=>{ const f=hub(), n=8; for(const [q,w0,w1,len,o] of [[r,0.05,0.13,1.45,0],[r*0.60,0.05,0.10,1.30,1.05]]) for(let i=0;i<3;i++){ const a=o+i*2*Math.PI/3+(k%4)*Math.PI/6; for(let t=0;t<n;t++){ const u=a+len*t/n, v=a+len*(t+1)/n, A=lerp(w0,w1,t/n), B=lerp(w0,w1,(t+1)/n); for(const d of S2) fc(f,[P(u,q,0,d*0.04),P(v,q,0,d*0.04),P(v,q-B,0,d*0.04),P(u,q-A,0,d*0.04)],'steel',0.4,0,[d,0,0]); } } return f; }; }
  // ==== what makes her a machine: intakes, the pipe, seams, the ring at the mast, steps ====
  at('top','roof'); for(const s of S2){ add(cowl.slot(s,0.38,1.14,0.21,0.17,'shell',-1.1,0.006,0.008)); add(cowl.slot(s,0.45,1.09,0.21,0.125,'iron',-0.6,0.010,0.016)); }
  add(cyl([0,0,2.24],[0,0,2.42],0.23,0.12,10,'shell',0.1,{ bc:0.4 }));
  const EX=[[0,-1.62,1.93],[0,-2.12,2.00]]; at('hull','fit'); add(cyl(EX[0],EX[1],0.13,0.125,10,'iron',0.8,{ caps:0 })); add(cyl([0,EX[1][1]+0.05,EX[1][2]-0.007],EX[1],0.145,0.145,10,'iron',2.2,{ mc:'iron', bc:-2 }));
  at('hull','trim'); for(const s of S2){ add(body.hoop(s,-2.42,0.02,1,0.040,'shell',-0.7)); add(cowl.slot(s,-1.42,-0.86,0.30,0.075,'iron',0.4)); add(cowl.hoop(s,-0.62,0.02,1,0.040,'shell',-0.7));
    const c=[[-1.0,1.10],[-0.98,1.26],[-1.52,1.34],[-1.56,1.18]]; for(let i=0;i<4;i++){ const a=c[i], b=c[(i+1)%4]; add(body.line(s,[a,[(a[0]+b[0])/2,(a[1]+b[1])/2],b],0.040,'shell',-0.75)); } }      // the locker for bags behind the cabin
  at('hull','fit'); for(const s of S2){ const x=0.88, y=1.10; add(cbox(s*x-0.08,s*x+0.08,y-0.25,y+0.25,0.245,0.275,0.03,'iron',{ bs:0.4, bt:1.6, bot:1 })); }
  // ==== her lamps ====
  at('hull','trim'); add(body.over([[-0.10,3.262],[0.10,3.262],[0.19,3.215],[0.215,3.13],[0.17,3.05],[-0.17,3.05],[-0.215,3.13],[-0.19,3.215]],'iron',0.4,0.020,0.010)); for(const s of S2){ const id=s<0?'port':'star'; add(body.over([[s*0.012,3.215],[s*0.075,3.213],[s*0.125,3.18],[s*0.135,3.135],[s*0.10,3.10],[s*0.012,3.10]],'glow',0.8,0.042,0.016)); const p=body.p(s,3.155,body.aX(3.155,0.075),0.02); LAMPS.push({ id:'landing_'+id, kind:'flood', x:p[0], y:p[1], z:p[2], dir:[s*0.08,0.80,-0.59], lv:'hull', colour:LAMP_COL.flood, reach:9, part:null });
    airLamp('nav_'+id,id,[s*0.965,-4.62,1.845],{ dir:[s,0.3,0], hx:0.045, hy:0.075, hz:0.04 }); }
  airLamp('nav_tail','stern',[0,-6.155,1.86],{ dir:[0,-1,0], hx:0.04, hy:0.045, hz:0.05 }); airLamp('beacon','mast',[0,-5.97,2.575],{ dir:[0,0,1], hx:0.035, hy:0.07, hz:0.035, reach:1.2 });
  // ==== nobody aboard at night ====
  part({ id:'unlit', lv:'top', ro:'part', pivot:[0,0,0], axis:[0,0,1], note:'0 someone aboard: at night the panes at her sides are lit; 1 nobody aboard: they are dark. Doors shut; by day the two are the same', build:(t)=>t<=0?[]:UNLIT.map(f=>Object.assign({},f)) });
  // ==== tied down for the night: a fitted cloth over the glass and the engine, a bung in the pipe, socks on the blades and straps to four rings ====
  part({ id:'cover', lv:'top', ro:'part', pivot:[0,0,0], axis:[0,0,1], note:'0 nothing; 1 tied down: cloth over glass and engine, the blades strapped to four rings in the deck. Doors shut and rotors still', build:(t)=>{ if(t<=0) return []; const f=[], G=0.05, C='cush2', y0=-0.98, y1=3.17, hem=(y)=>{ const z=lerp(1.0,0.90,sm(1.5,3,y))+0.16*sm(0.6,-1.0,y), a=body.aZ(y,Math.min(z,body.top(y))), u=clamp01((y-2.6)/(y1-2.6)); return y>=y1-1e-6?1:lerp(a,1,1-Math.sqrt(1-Math.pow(u,3))); };
      const YS=[y0,-0.72,-0.45,-0.2,0.1,0.4,0.7,1.0,1.3,1.6,1.9,2.15,2.4,2.6,2.78,2.92,3.03,3.11,3.15,y1], rows=[0,0.12,0.24,0.36,0.48,0.60,0.72,0.84,0.94].map(q=>(y)=>lerp(hem(y),1,q)), N_=body.net(YS.map(y=>[y,0]),rows,(k,i)=>i===-1?null:[C,i===0?-0.55:0.1],{ off:G }); f.push(...N_.lists.body);
      const M_=cowl.net([-1.55,-1.3,-1.05,-0.8,-0.5,-0.2,0.1,0.4,0.7,0.9,1.06,1.2,1.3,1.38,1.43,1.45].map(y=>[y,0]),CROWS,(k,i)=>i===-1?null:[C,0.1],{ off:G }); f.push(...M_.lists.body); f.push(...cyl([0,0,2.30],[0,0,2.48],0.28,0.155,10,C,-0.2,{ bc:0.2 })); f.push(...cyl([0,EX[1][1]+0.02,EX[1][2]],[0,EX[1][1]-0.05,EX[1][2]+0.01],0.16,0.13,10,'accent',0.4,{ bc:0.6 }));
      for(const s of S2){ for(const y of [0.55,1.62]) f.push(...body.hoop(s,y,hem(y),0.96,0.03,C,-0.95,0.02,G+0.006)); f.push(...cowl.hoop(s,-0.55,0.05,0.97,0.03,C,-0.95,0.02,G+0.006)); f.push(...cowl.hoop(s,-1.53,0,1,0.06,'cush',0,0.02,G+0.006)); f.push(...body.hoop(s,y0+0.02,hem(y0),0.70,0.06,'cush',0,0.02,G+0.006)); for(const y of [1.15,-0.15]) f.push(...body.hoop(s,y,-0.95,hem(y),0.05,'iron',0.8,0.02,0.012)); }
      // the blades: a sock on each tip, straps from the socks down to the rings
      const Z=(q)=>2.725-0.10*Math.pow(q/5,2), tip=(k,q,u)=>{ const a=Math.PI+k*2*Math.PI/3; return [Math.sin(a)*q+Math.cos(a)*(u||0),Math.cos(a)*q-Math.sin(a)*(u||0)]; }, ties=META.craft.ties, eye=(p)=>{ for(const [a,b] of [[-0.05,0],[0.05,0]]) f.push(...tube([p[0]+a,p[1],0.01],[p[0]+a*0.4,p[1],0.09],0.018,'steel',0.4)); };
      for(let k=0;k<3;k++){ const a=tip(k,4.42), b=tip(k,5.03); f.push(...beam([...a,Z(4.42)],[...b,Z(5.0)],0.29,0.10,C,0.5,{ w2:0.27, db:0.03 })); }
      const st=(k,q,j)=>{ const a=tip(k,q), p=ties[j]; f.push(...tube([a[0],a[1],Z(q)-0.04],[p[0],p[1],0.08],0.024,C,-9)); }; st(0,4.5,0); st(0,4.5,1); st(1,4.5,3); st(2,4.5,2); ties.forEach(eye); return f; } });
  // ==== where one stands to board her, what one can do ====
  for(const s of S2) AREAS.push({ id:'ground_'+(s<0?'port':'star'), cut:'ground', z:0, poly:s<0?rect(-2.30,-0.55,-1.30,2.30):rect(1.30,-0.55,2.30,2.30), note:'the ground beside her doors, '+(s<0?'port':'starboard') });
  for(const s of S2) for(const [q,y] of [['fore',1.65],['back',0.62]]) ACTS.push({ id:'board_'+q+'_'+(s<0?'port':'star'), action:'board', label:q==='fore'?(s>0?'Pilot’s door':'Front door'):'Back door', prompt:'Climb in', at:[s*0.86,y,FLOOR+0.05] });
  EXCL.push({ id:'cabin_floor', of:'area', z:FLOOR, reason:'one sits in her: '+q3(body.top(1)-0.05-FLOOR)+' m from floor to roof, too low to stand; the seats are entered from the ground' });
  for(const s of S2) for(const [q,y] of [['fore',1.37],['aft',-0.55]]) CLEATS.push({ id:'skid_'+q+'_'+(s<0?'port':'star'), type:'tie', pos:[s*1.03,y,0.06].map(q3) });
  // people aboard are flat upright pictures, taller on the screen than the room under any roof of hers: so this rule goes with her
  META.anchors={ aboard:{ behind:'top', seenThrough:'doors', cut:'cabin', rule:'While her roof is on, people aboard are drawn behind her roof and glass: they are seen only through a door that stands open, their picture cut to that opening, and with the doors shut not at all. In the cut named here the roof is lifted and they are drawn whole' } };
  finish();
})(typeof globalThis !== 'undefined' ? globalThis : this);
