  // ==== CORE for aircraft: the frame a flying machine is drawn in ==================================================
  // metres; +x starboard, +y nose, +z up; origin on the ground under the mast. She has no floors to walk, no shell of a hull.
  const DOORS=[], WATER=[], leafOf=()=>[], L=LEN, DWL=0;
  // a body from sections along her length. Each section: y, z0 (belly), z1 (back), w (half breadth), p (2 round .. 4 boxy), x (off the centreline).
  // n points round, the first at the belly, going up the starboard side. paint(i of n, k, mid point, way it faces) -> [paint, tone, push] or null for a hole
  function sect(s,n){ const o=[], c=(s.z0+s.z1)/2, h=(s.z1-s.z0)/2, e=2/(s.p||2.4); for(let i=0;i<n;i++){ const a=-Math.PI/2+2*Math.PI*i/n, C=Math.cos(a), S=Math.sin(a); o.push([(s.x||0)+Math.sign(C)*Math.pow(Math.abs(C),e)*s.w,s.y+(s.rake||0)*S,c+Math.sign(S)*Math.pow(Math.abs(S),e)*h]); } return o; }
  function pod(secs,n,paint_,o){ o=o||{}; const f=[], R=secs.map(s=>sect(s,n)); for(let k=0;k+1<R.length;k++) for(let i=0;i<n;i++){ const j=(i+1)%n, v=[R[k][i],R[k][j],R[k+1][j],R[k+1][i]], m=[0,1,2].map(q=>(v[0][q]+v[1][q]+v[2][q]+v[3][q])/4), c=(secs[k].z0+secs[k].z1+secs[k+1].z0+secs[k+1].z1)/4, w=[m[0]-((secs[k].x||0)+(secs[k+1].x||0))/2,0,m[2]-c], M=paint_(i,k,m,w); if(M) fc(f,v,M[0],M[1],M[2]||o.db,w); }
    if(o.capA!==0&&secs[0].w>0.03){ const M=paint_(-1,0,[0,secs[0].y,0],[0,-1,0]); if(M) fc(f,R[0],M[0],M[1],0,[0,-1,0]); } if(o.capB!==0&&secs[secs.length-1].w>0.03){ const M=paint_(-1,secs.length-1,[0,secs[secs.length-1].y,0],[0,1,0]); if(M) fc(f,R[R.length-1],M[0],M[1],0,[0,1,0]); } return f; }
  // ---- the rotor: three separate layers of one thing. still: the blades as they are; slow: the blades with the ground they have just swept
  // drawn behind them as thinning slivers; fast: broken rings, no blades. All solid: nothing is half seen through -------------------------------
  let ROTOR=null; const _layer={};
  // o: c hub centre, r tip radius, n blades, w chord, root (where a blade starts), droop at rest (m at the tip), mat, tip (paint of the last tenth), hub(f): what turns with it
  function rotor(o){ o=Object.assign({ root:0.35, droop:0.12, mat:'iron', tip:'line', th:0.05 },o); ROTOR=o; const [x,y,z]=o.c, P=(a,q,s,dz)=>[x+Math.sin(a)*q+Math.cos(a)*s,y+Math.cos(a)*q-Math.sin(a)*s,z+dz], drop=(q,d)=>-d*Math.pow(q/o.r,2);
    const blade=(f,a,d,w)=>{ const Q=[o.root,o.r*0.5,o.r*0.9,o.r]; for(let k=0;k<3;k++){ const p=Q[k], q=Q[k+1], m=k===2?o.tip:o.mat, A=drop(p,d), B=drop(q,d), h=(w||o.w)/2; fc(f,[P(a,p,-h,A+o.th/2),P(a,p,h,A+o.th/2),P(a,q,h,B+o.th/2),P(a,q,-h,B+o.th/2)],m,0.7,0.02,[0,0,1]); fc(f,[P(a,p,-h,A-o.th/2),P(a,p,h,A-o.th/2),P(a,q,h,B-o.th/2),P(a,q,-h,B-o.th/2)],m,-1,0,[0,0,-1]); for(const s of [-h,h]) fc(f,[P(a,p,s,A-o.th/2),P(a,q,s,B-o.th/2),P(a,q,s,B+o.th/2),P(a,p,s,A+o.th/2)],m,-0.3,0,[Math.cos(a)*s,-Math.sin(a)*s,0]); } };
    const hub=(f,a)=>{ if(o.hub) f.push(...moved(o.hub(),turnZ([x,y],-a))); };
    // still: at angle a (radians, clockwise from the nose)
    o.still=(a)=>{ const f=[]; for(let k=0;k<o.n;k++) blade(f,a+2*Math.PI*k/o.n,o.droop); hub(f,a); return f; };
    const slab=(f,a0,a1,q0,q1,m,b,dz)=>{ const n=Math.max(1,Math.ceil(Math.abs(a1-a0)/0.2)); for(let i=0;i<n;i++){ const u=lerp(a0,a1,i/n), v=lerp(a0,a1,(i+1)/n); fc(f,[P(u,q0,0,dz),P(u,q1,0,dz),P(v,q1,0,dz),P(v,q0,0,dz)],m,b,0.01,[0,0,1]); } };
    // slow: 8 frames to a blade's step; behind each blade three slivers, each shorter and thinner
    o.slow=(k)=>{ const f=[], st=2*Math.PI/o.n, a0=st*(k%8)/8; for(let i=0;i<o.n;i++){ const a=a0+st*i; blade(f,a,o.droop*0.35,o.w*1.05); [[0.09,0.30,0.97,0.05],[0.18,0.48,0.95,0.035],[0.27,0.66,0.93,0.022]].forEach(([d,q,p,t])=>slab(f,a-d-t,a-d,o.r*q,o.r*p,o.mat,1.2,-0.01)); } hub(f,a0); return f; };
    // fast: 4 frames; broken rings that jump round, and the tips' own ring
    o.fast=(k)=>{ const f=[], st=2*Math.PI/o.n, a0=st*(k%4)/4; [[0.985,0.10,0.62,o.tip],[0.80,0.07,0.40,o.mat],[0.60,0.07,0.34,o.mat],[0.40,0.06,0.28,o.mat]].forEach(([q,w,len,m],j)=>{ for(let i=0;i<o.n;i++){ const a=a0+st*i+j*0.55; slab(f,a,a+st*len,o.r*q-w,o.r*q,m,j?1.0:0.4,0.02); } }); hub(f,a0*3); return f; };
    part({ id:'rotor', lv:'top', ro:'rig', pivot:[x,y,z], axis:[0,0,1], range:[0,360], note:'the main rotor at rest; one of three layers: layerFaces(\'rotor\', \'still\' | \'slow\' | \'fast\', frame)', build:(t)=>o.still((o.rest||0)+2*Math.PI*t) }); return o; }
  // the tail's small rotor, seen edge on or inside its ring; kinds as above. o: c, r, n, w, s (the side it stands on), mat, ring (true: it turns inside a duct)
  let TAILROTOR=null;
  function tailRotor(o){ TAILROTOR=o=Object.assign({ w:0.10, mat:'iron', s:1 },o); const [x,y,z]=o.c, P=(a,q,s)=>[x,y+Math.cos(a)*q-Math.sin(a)*s,z+Math.sin(a)*q+Math.cos(a)*s], one=(f,a,w,b)=>{ for(const d of [-1,1]) fc(f,[P(a,o.r*0.16,-w/2),P(a,o.r*0.16,w/2),P(a,o.r,w/2),P(a,o.r,-w/2)].map(p=>[p[0]+d*0.012,p[1],p[2]]),o.mat,b,0.02,[d,0,0]); };
    const bl=(a0,w,b)=>{ const f=[]; for(let k=0;k<o.n;k++) one(f,a0+2*Math.PI*k/o.n,w,b); f.push(...cyl([x-0.05,y,z],[x+0.05,y,z],o.r*0.2,o.r*0.2,8,'steel',0.2,{ caps:2 })); return f; }; o.still=()=>bl(0.3,o.w,0.8); o.slow=(k)=>bl(0.3+(k%8)*0.35,o.w*1.3,1.0);
    o.fast=(k)=>{ const f=[]; for(const [q,w] of [[0.98,0.05],[0.62,0.04]]) for(let i=0;i<5;i++){ const a=i*2*Math.PI/5+(k%4)*0.3; for(const d of [-1,1]) fc(f,[P(a,o.r*q,0),P(a+0.7,o.r*q,0),P(a+0.7,o.r*q-w,0),P(a,o.r*q-w,0)].map(p=>[p[0]+d*0.012,p[1],p[2]]),o.mat,1.4,0.02,[d,0,0]); } f.push(...cyl([x-0.05,y,z],[x+0.05,y,z],o.r*0.2,o.r*0.2,8,'steel',0.2,{ caps:2 })); return f; };
    part({ id:'tailRotor', lv:'top', ro:'rig', pivot:[x,y,z], axis:[1,0,0], note:'the tail rotor at rest; the same three layers', build:()=>o.still() }); return o; }
